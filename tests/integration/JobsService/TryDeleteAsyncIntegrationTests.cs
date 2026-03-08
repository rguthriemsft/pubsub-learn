using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace PortalJobSystem.JobsService.IntegrationTests;

public sealed class TryDeleteAsyncIntegrationTests : IAsyncLifetime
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
    public async Task DeleteAsync_ExistingJob_ReturnsTrueAndRemovesKey()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());

        var db = _multiplexer.GetDatabase();
        Assert.True(await db.KeyExistsAsync($"job:{jobId}"));

        var deleted = await _repository.DeleteAsync(jobId);

        Assert.True(deleted);
        Assert.False(await db.KeyExistsAsync($"job:{jobId}"));
    }

    [Fact]
    public async Task DeleteAsync_NonExistentJob_ReturnsFalse()
    {
        var result = await _repository.DeleteAsync(Guid.NewGuid());

        Assert.False(result);
    }

    [Fact]
    public async Task DeleteAsync_AfterDelete_GetReturnsNull()
    {
        var jobId = await _repository.CreateAsync("upload", new { file = "x.txt" }, Guid.NewGuid());

        await _repository.DeleteAsync(jobId);

        var record = await _repository.GetAsync(jobId);
        Assert.Null(record);
    }

    [Fact]
    public async Task DeleteAsync_DeletesRegardlessOfState_Submitted()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());

        var deleted = await _repository.DeleteAsync(jobId);

        Assert.True(deleted);
    }

    [Fact]
    public async Task DeleteAsync_DeletesRegardlessOfState_Processing()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());
        await _repository.UpdateStateAsync(jobId, JobState.Processing, null);

        var deleted = await _repository.DeleteAsync(jobId);

        Assert.True(deleted);
    }

    [Fact]
    public async Task DeleteAsync_DeletesRegardlessOfState_Completed()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());
        await _repository.UpdateStateAsync(jobId, JobState.Processing, null);
        await _repository.UpdateStateAsync(jobId, JobState.Completed, new { done = true });

        var deleted = await _repository.DeleteAsync(jobId);

        Assert.True(deleted);
    }

    [Fact]
    public async Task DeleteAsync_DeletesRegardlessOfState_Failed()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());
        await _repository.UpdateStateAsync(jobId, JobState.Processing, null);
        await _repository.UpdateStateAsync(jobId, JobState.Failed, new { error = "oops" });

        var deleted = await _repository.DeleteAsync(jobId);

        Assert.True(deleted);
    }
}
