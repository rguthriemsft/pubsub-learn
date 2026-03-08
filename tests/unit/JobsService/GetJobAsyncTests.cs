using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using PortalJobSystem.JobsService.Sql;
using StackExchange.Redis;

namespace PortalJobSystem.JobsService.UnitTests;

public sealed class GetJobAsyncTests
{
    private readonly IConnectionMultiplexer _multiplexer;
    private readonly IDatabase _database;
    private readonly IJobsService _sut;

    public GetJobAsyncTests()
    {
        _multiplexer = Substitute.For<IConnectionMultiplexer>();
        _database = Substitute.For<IDatabase>();
        _multiplexer.GetDatabase(Arg.Any<int>(), Arg.Any<object?>()).Returns(_database);

        var redisRepo = new RedisJobRepository(_multiplexer, new RedisJobRepository.Options(24));
        var sqlReader = new SqlJobFallbackReader(new SqlJobFallbackReader.Options("Server=fake"));
        var logger = NullLogger<PortalJobSystem.JobsService.JobsService>.Instance;

        _sut = new PortalJobSystem.JobsService.JobsService(redisRepo, sqlReader, logger);
    }

    [Fact]
    public async Task GetJobAsync_ExistingRedisKey_ReturnsJobRecordWithRedisSource()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var parameters = JsonSerializer.Serialize(new { source = "/a" });

        var entries = new HashEntry[]
        {
            new("jobId", jobId.ToString()),
            new("jobType", "move"),
            new("state", "Submitted"),
            new("parameters", parameters),
            new("correlationId", correlationId.ToString()),
            new("createdAt", now.ToString("O")),
            new("updatedAt", now.ToString("O"))
        };

        _database.HashGetAllAsync(Arg.Is<RedisKey>(k => k.ToString() == $"job:{jobId}"), Arg.Any<CommandFlags>())
            .Returns(entries);

        var result = await _sut.GetJobAsync(jobId);

        Assert.NotNull(result);
        Assert.Equal(jobId, result.JobId);
        Assert.Equal("move", result.JobType);
        Assert.Equal(JobState.Submitted, result.State);
        Assert.Equal(correlationId, result.CorrelationId);
        Assert.Equal("redis", result.Source);
    }

    [Fact]
    public async Task GetJobAsync_NotFoundInRedis_ReturnsNullFromRedisRepository()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAllAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .Returns(Array.Empty<HashEntry>());

        var multiplexer = Substitute.For<IConnectionMultiplexer>();
        var db = Substitute.For<IDatabase>();
        multiplexer.GetDatabase(Arg.Any<int>(), Arg.Any<object?>()).Returns(db);
        db.HashGetAllAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .Returns(Array.Empty<HashEntry>());

        var repo = new RedisJobRepository(multiplexer, new RedisJobRepository.Options(24));
        var result = await repo.GetAsync(jobId);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetJobAsync_RedisKey_MapsAllFieldsCorrectly()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var createdAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        var updatedAt = DateTimeOffset.UtcNow.AddMinutes(-2);
        var completedAt = DateTimeOffset.UtcNow;
        var parameters = JsonSerializer.Serialize(new { file = "test.txt" });
        var result = JsonSerializer.Serialize(new { url = "https://example.com/test.txt" });

        var entries = new HashEntry[]
        {
            new("jobId", jobId.ToString()),
            new("jobType", "upload"),
            new("state", "Completed"),
            new("parameters", parameters),
            new("correlationId", correlationId.ToString()),
            new("createdAt", createdAt.ToString("O")),
            new("updatedAt", updatedAt.ToString("O")),
            new("completedAt", completedAt.ToString("O")),
            new("result", result)
        };

        _database.HashGetAllAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .Returns(entries);

        var record = await _sut.GetJobAsync(jobId);

        Assert.NotNull(record);
        Assert.Equal("upload", record.JobType);
        Assert.Equal(JobState.Completed, record.State);
        Assert.NotNull(record.CompletedAt);
        Assert.NotNull(record.Result);
        Assert.Null(record.FailedAt);
        Assert.Null(record.Error);
    }

    [Fact]
    public async Task GetJobAsync_FailedJob_MapsErrorAndFailedAtFields()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var parameters = JsonSerializer.Serialize(new { path = "/x" });
        var error = JsonSerializer.Serialize(new { message = "Not found" });

        var entries = new HashEntry[]
        {
            new("jobId", jobId.ToString()),
            new("jobType", "delete"),
            new("state", "Failed"),
            new("parameters", parameters),
            new("correlationId", correlationId.ToString()),
            new("createdAt", now.ToString("O")),
            new("updatedAt", now.ToString("O")),
            new("failedAt", now.ToString("O")),
            new("error", error)
        };

        _database.HashGetAllAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>())
            .Returns(entries);

        var record = await _sut.GetJobAsync(jobId);

        Assert.NotNull(record);
        Assert.Equal(JobState.Failed, record.State);
        Assert.NotNull(record.FailedAt);
        Assert.NotNull(record.Error);
        Assert.Null(record.CompletedAt);
        Assert.Null(record.Result);
    }
}
