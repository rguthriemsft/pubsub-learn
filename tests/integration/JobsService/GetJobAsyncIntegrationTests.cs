using System.Text.Json;
using PortalJobSystem.JobsService.Exceptions;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace PortalJobSystem.JobsService.IntegrationTests;

public sealed class GetJobAsyncIntegrationTests : IAsyncLifetime
{
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();
    private IConnectionMultiplexer _multiplexer = null!;
    private RedisJobRepository _repository = null!;

    public async Task InitializeAsync()
    {
        await _redis.StartAsync();
        _multiplexer = await ConnectionMultiplexer.ConnectAsync(_redis.GetConnectionString());
        _repository = new RedisJobRepository(_multiplexer, new RedisJobRepository.Options(24));
    }

    public async Task DisposeAsync()
    {
        _multiplexer?.Dispose();
        await _redis.DisposeAsync();
    }

    [Fact]
    public async Task GetAsync_ExistingJob_ReturnsJobRecordWithRedisSource()
    {
        var correlationId = Guid.NewGuid();
        var parameters = new { source = "/files/doc.pdf", destination = "/archive" };
        var jobId = await _repository.CreateAsync("move", parameters, correlationId);

        var record = await _repository.GetAsync(jobId);

        Assert.NotNull(record);
        Assert.Equal(jobId, record.JobId);
        Assert.Equal("move", record.JobType);
        Assert.Equal(JobState.Submitted, record.State);
        Assert.Equal(correlationId, record.CorrelationId);
        Assert.Equal("redis", record.Source);
        Assert.Equal("/files/doc.pdf", record.Parameters.GetProperty("source").GetString());
    }

    [Fact]
    public async Task GetAsync_NonExistentJob_ReturnsNull()
    {
        var result = await _repository.GetAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_AfterCreate_AllFieldsMapped()
    {
        var correlationId = Guid.NewGuid();
        var before = DateTimeOffset.UtcNow;
        var jobId = await _repository.CreateAsync("upload", new { file = "test.txt" }, correlationId);
        var after = DateTimeOffset.UtcNow;

        var record = await _repository.GetAsync(jobId);

        Assert.NotNull(record);
        Assert.InRange(record.CreatedAt, before, after);
        Assert.InRange(record.UpdatedAt, before, after);
        Assert.Null(record.CompletedAt);
        Assert.Null(record.FailedAt);
        Assert.Null(record.Result);
        Assert.Null(record.Error);
    }
}
