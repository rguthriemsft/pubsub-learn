using System.Text.Json;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using PortalJobSystem.JobsService.Sql;
using StackExchange.Redis;

namespace PortalJobSystem.JobsService.UnitTests;

public sealed class ErrorHandlingTests
{
    private readonly IConnectionMultiplexer _multiplexer;
    private readonly IDatabase _database;
    private readonly ITransaction _transaction;
    private readonly TestLogger<PortalJobSystem.JobsService.JobsService> _testLogger;
    private readonly IJobsService _sut;

    public ErrorHandlingTests()
    {
        _multiplexer = Substitute.For<IConnectionMultiplexer>();
        _database = Substitute.For<IDatabase>();
        _transaction = Substitute.For<ITransaction>();
        _multiplexer.GetDatabase(Arg.Any<int>(), Arg.Any<object?>()).Returns(_database);
        _database.CreateTransaction(Arg.Any<object?>()).Returns(_transaction);
        _transaction.ExecuteAsync(Arg.Any<CommandFlags>()).Returns(true);

        var redisRepo = new RedisJobRepository(_multiplexer, new RedisJobRepository.Options(24));
        var sqlReader = new SqlJobFallbackReader(new SqlJobFallbackReader.Options("Server=fake"));
        _testLogger = new TestLogger<PortalJobSystem.JobsService.JobsService>();

        _sut = new PortalJobSystem.JobsService.JobsService(redisRepo, sqlReader, _testLogger);
    }

    [Fact]
    public async Task CreateJobAsync_RedisConnectionFailure_PropagatesException()
    {
        _transaction.ExecuteAsync(Arg.Any<CommandFlags>())
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Connection refused"));

        await Assert.ThrowsAsync<RedisConnectionException>(
            () => _sut.CreateJobAsync("move", new { source = "/a" }, Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateJobAsync_RedisTimeout_PropagatesException()
    {
        _transaction.ExecuteAsync(Arg.Any<CommandFlags>())
            .ThrowsAsync(new RedisTimeoutException("Timeout", CommandStatus.Unknown));

        await Assert.ThrowsAsync<RedisTimeoutException>(
            () => _sut.CreateJobAsync("move", new { source = "/a" }, Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdateStateAsync_RedisConnectionFailure_PropagatesException()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Connection refused"));

        await Assert.ThrowsAsync<RedisConnectionException>(
            () => _sut.UpdateStateAsync(jobId, JobState.Processing));
    }

    [Fact]
    public async Task UpdateStateAsync_RedisTimeout_PropagatesException()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .ThrowsAsync(new RedisTimeoutException("Timeout", CommandStatus.Unknown));

        await Assert.ThrowsAsync<RedisTimeoutException>(
            () => _sut.UpdateStateAsync(jobId, JobState.Processing));
    }

    [Fact]
    public async Task GetJobAsync_RedisConnectionFailure_FallsBackToSql()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAllAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Connection refused"));

        // SQL will also fail (fake connection string), but the key behavior
        // is that Redis failure is caught and logged, not propagated
        try
        {
            await _sut.GetJobAsync(jobId);
        }
        catch
        {
            // SQL failure is expected with fake connection string
        }

        var errorEntry = _testLogger.Entries
            .Where(e => e.Level == LogLevel.Error)
            .FirstOrDefault();
        Assert.NotNull(errorEntry);
        Assert.Contains(jobId.ToString(), errorEntry.Message);
        Assert.Contains("Redis connection failed", errorEntry.Message);
    }

    [Fact]
    public async Task GetJobAsync_RedisTimeout_FallsBackToSql()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAllAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .ThrowsAsync(new RedisTimeoutException("Timeout", CommandStatus.Unknown));

        try
        {
            await _sut.GetJobAsync(jobId);
        }
        catch
        {
            // SQL failure is expected with fake connection string
        }

        var errorEntry = _testLogger.Entries
            .Where(e => e.Level == LogLevel.Error)
            .FirstOrDefault();
        Assert.NotNull(errorEntry);
        Assert.Contains(jobId.ToString(), errorEntry.Message);
        Assert.Contains("Redis timeout", errorEntry.Message);
    }

    [Fact]
    public async Task GetJobAsync_RedisConnectionFailure_LogsErrorLevel()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAllAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Connection refused"));

        try
        {
            await _sut.GetJobAsync(jobId);
        }
        catch
        {
            // SQL failure expected
        }

        Assert.Contains(_testLogger.Entries, e => e.Level == LogLevel.Error);
    }
}
