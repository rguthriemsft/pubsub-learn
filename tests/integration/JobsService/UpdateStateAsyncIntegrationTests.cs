using System.Text.Json;
using PortalJobSystem.JobsService.Exceptions;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace PortalJobSystem.JobsService.IntegrationTests;

public sealed class UpdateStateAsyncIntegrationTests : IAsyncLifetime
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
    public async Task UpdateStateAsync_SubmittedToProcessing_UpdatesStateAndTimestamp()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());

        await _repository.UpdateStateAsync(jobId, JobState.Processing, null);

        var record = await _repository.GetAsync(jobId);
        Assert.NotNull(record);
        Assert.Equal(JobState.Processing, record.State);
    }

    [Fact]
    public async Task UpdateStateAsync_ProcessingToCompleted_SetsCompletedAtAndResult()
    {
        var jobId = await _repository.CreateAsync("upload", new { file = "x.txt" }, Guid.NewGuid());
        await _repository.UpdateStateAsync(jobId, JobState.Processing, null);

        var resultData = new { url = "https://example.com/x.txt" };
        await _repository.UpdateStateAsync(jobId, JobState.Completed, resultData);

        var record = await _repository.GetAsync(jobId);
        Assert.NotNull(record);
        Assert.Equal(JobState.Completed, record.State);
        Assert.NotNull(record.CompletedAt);
        Assert.NotNull(record.Result);
        Assert.Equal("https://example.com/x.txt", record.Result.Value.GetProperty("url").GetString());
    }

    [Fact]
    public async Task UpdateStateAsync_ProcessingToFailed_SetsFailedAtAndError()
    {
        var jobId = await _repository.CreateAsync("delete", new { path = "/x" }, Guid.NewGuid());
        await _repository.UpdateStateAsync(jobId, JobState.Processing, null);

        var errorData = new { message = "Not found", code = 404 };
        await _repository.UpdateStateAsync(jobId, JobState.Failed, errorData);

        var record = await _repository.GetAsync(jobId);
        Assert.NotNull(record);
        Assert.Equal(JobState.Failed, record.State);
        Assert.NotNull(record.FailedAt);
        Assert.NotNull(record.Error);
        Assert.Equal("Not found", record.Error.Value.GetProperty("message").GetString());
    }

    [Fact]
    public async Task UpdateStateAsync_InvalidTransition_ThrowsInvalidStateTransitionException()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());

        var ex = await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _repository.UpdateStateAsync(jobId, JobState.Completed, null));

        Assert.Equal(jobId, ex.JobId);
        Assert.Equal(JobState.Submitted, ex.CurrentState);
        Assert.Equal(JobState.Completed, ex.RequestedState);
    }

    [Fact]
    public async Task UpdateStateAsync_InvalidTransition_LeavesRedisRecordUnchanged()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());
        var beforeRecord = await _repository.GetAsync(jobId);

        await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _repository.UpdateStateAsync(jobId, JobState.Completed, null));

        var afterRecord = await _repository.GetAsync(jobId);
        Assert.NotNull(beforeRecord);
        Assert.NotNull(afterRecord);
        Assert.Equal(beforeRecord.State, afterRecord.State);
        Assert.Equal(beforeRecord.UpdatedAt, afterRecord.UpdatedAt);
    }

    [Fact]
    public async Task UpdateStateAsync_TerminalStateCompleted_RejectsAllTransitions()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());
        await _repository.UpdateStateAsync(jobId, JobState.Processing, null);
        await _repository.UpdateStateAsync(jobId, JobState.Completed, new { done = true });

        await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _repository.UpdateStateAsync(jobId, JobState.Processing, null));
    }

    [Fact]
    public async Task UpdateStateAsync_TerminalStateFailed_RejectsAllTransitions()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());
        await _repository.UpdateStateAsync(jobId, JobState.Processing, null);
        await _repository.UpdateStateAsync(jobId, JobState.Failed, new { error = "oops" });

        await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _repository.UpdateStateAsync(jobId, JobState.Processing, null));
    }

    [Fact]
    public async Task UpdateStateAsync_RefreshesTtl()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());

        await _repository.UpdateStateAsync(jobId, JobState.Processing, null);

        var db = _multiplexer.GetDatabase();
        var ttl = await db.KeyTimeToLiveAsync($"job:{jobId}");
        Assert.NotNull(ttl);
        Assert.True(ttl.Value.TotalHours > 23);
    }

    [Fact]
    public async Task UpdateStateAsync_UpdatesUpdatedAtTimestamp()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());
        var beforeUpdate = DateTimeOffset.UtcNow;

        await Task.Delay(50);
        await _repository.UpdateStateAsync(jobId, JobState.Processing, null);

        var record = await _repository.GetAsync(jobId);
        Assert.NotNull(record);
        Assert.True(record.UpdatedAt >= beforeUpdate);
    }

    [Fact]
    public async Task UpdateStateAsync_NonExistentJob_ThrowsKeyNotFoundException()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _repository.UpdateStateAsync(Guid.NewGuid(), JobState.Processing, null));
    }

    [Fact]
    public async Task UpdateStateAsync_ConcurrentUpdates_OnlyOneSucceeds()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());

        var tasks = Enumerable.Range(0, 5)
            .Select(_ => Task.Run(async () =>
            {
                try
                {
                    await _repository.UpdateStateAsync(jobId, JobState.Processing, null);
                    return (Success: true, Exception: (Exception?)null);
                }
                catch (Exception ex) when (ex is InvalidStateTransitionException or ConcurrentStateTransitionException)
                {
                    return (Success: false, Exception: ex);
                }
            }))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        var successes = results.Count(r => r.Success);
        var failures = results.Count(r => !r.Success);

        Assert.Equal(1, successes);
        Assert.Equal(4, failures);

        var record = await _repository.GetAsync(jobId);
        Assert.NotNull(record);
        Assert.Equal(JobState.Processing, record.State);
    }

    [Fact]
    public async Task UpdateStateAsync_ReturnsFromState()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());

        var fromState = await _repository.UpdateStateAsync(jobId, JobState.Processing, null);

        Assert.Equal(JobState.Submitted, fromState);
    }
}
