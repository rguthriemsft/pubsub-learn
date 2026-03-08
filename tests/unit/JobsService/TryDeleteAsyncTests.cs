using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using PortalJobSystem.JobsService.Redis;
using PortalJobSystem.JobsService.Sql;
using StackExchange.Redis;

namespace PortalJobSystem.JobsService.UnitTests;

public sealed class TryDeleteAsyncTests
{
    private readonly IConnectionMultiplexer _multiplexer;
    private readonly IDatabase _database;
    private readonly TestLogger<PortalJobSystem.JobsService.JobsService> _testLogger;
    private readonly IJobsService _sut;

    public TryDeleteAsyncTests()
    {
        _multiplexer = Substitute.For<IConnectionMultiplexer>();
        _database = Substitute.For<IDatabase>();
        _multiplexer.GetDatabase(Arg.Any<int>(), Arg.Any<object?>()).Returns(_database);

        var redisRepo = new RedisJobRepository(_multiplexer, new RedisJobRepository.Options(24));
        var sqlReader = new SqlJobFallbackReader(new SqlJobFallbackReader.Options("Server=fake"));
        _testLogger = new TestLogger<PortalJobSystem.JobsService.JobsService>();

        _sut = new PortalJobSystem.JobsService.JobsService(redisRepo, sqlReader, _testLogger);
    }

    [Fact]
    public async Task TryDeleteAsync_ExistingJob_ReturnsTrue()
    {
        var jobId = Guid.NewGuid();

        _database.KeyDeleteAsync(Arg.Is<RedisKey>(k => k.ToString() == $"job:{jobId}"), Arg.Any<CommandFlags>())
            .Returns(true);

        var result = await _sut.TryDeleteAsync(jobId);

        Assert.True(result);
    }

    [Fact]
    public async Task TryDeleteAsync_NonExistentJob_ReturnsFalse()
    {
        var jobId = Guid.NewGuid();

        _database.KeyDeleteAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .Returns(false);

        var result = await _sut.TryDeleteAsync(jobId);

        Assert.False(result);
    }

    [Fact]
    public async Task TryDeleteAsync_RedisUnavailable_ReturnsFalseWithoutThrowing()
    {
        var jobId = Guid.NewGuid();

        _database.KeyDeleteAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Connection refused"));

        var result = await _sut.TryDeleteAsync(jobId);

        Assert.False(result);
    }

    [Fact]
    public async Task TryDeleteAsync_RedisTimeout_ReturnsFalseWithoutThrowing()
    {
        var jobId = Guid.NewGuid();

        _database.KeyDeleteAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .ThrowsAsync(new RedisTimeoutException("Timeout", CommandStatus.Unknown));

        var result = await _sut.TryDeleteAsync(jobId);

        Assert.False(result);
    }

    [Fact]
    public async Task TryDeleteAsync_SuccessfulDelete_LogsInformation()
    {
        var jobId = Guid.NewGuid();

        _database.KeyDeleteAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .Returns(true);

        await _sut.TryDeleteAsync(jobId);

        var infoEntry = Assert.Single(
            _testLogger.Entries.Where(e => e.Level == LogLevel.Information));
        Assert.Contains(jobId.ToString(), infoEntry.Message);
        Assert.Contains("Deleted", infoEntry.Message);
    }

    [Fact]
    public async Task TryDeleteAsync_NotFound_LogsInformation()
    {
        var jobId = Guid.NewGuid();

        _database.KeyDeleteAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .Returns(false);

        await _sut.TryDeleteAsync(jobId);

        var infoEntry = Assert.Single(
            _testLogger.Entries.Where(e => e.Level == LogLevel.Information));
        Assert.Contains(jobId.ToString(), infoEntry.Message);
        Assert.Contains("not found", infoEntry.Message);
    }

    [Fact]
    public async Task TryDeleteAsync_RedisFailure_LogsErrorWithJobId()
    {
        var jobId = Guid.NewGuid();

        _database.KeyDeleteAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Connection refused"));

        await _sut.TryDeleteAsync(jobId);

        var errorEntry = Assert.Single(
            _testLogger.Entries.Where(e => e.Level == LogLevel.Error));
        Assert.Contains(jobId.ToString(), errorEntry.Message);
    }

    [Fact]
    public async Task TryDeleteAsync_CallsKeyDeleteAsyncWithCorrectKey()
    {
        var jobId = Guid.NewGuid();

        _database.KeyDeleteAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .Returns(true);

        await _sut.TryDeleteAsync(jobId);

        await _database.Received(1).KeyDeleteAsync(
            Arg.Is<RedisKey>(k => k.ToString() == $"job:{jobId}"),
            Arg.Any<CommandFlags>());
    }
}
