using System.Collections.Concurrent;
using System.Text.Json;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;

namespace FileOperationsApi.Services;

/// <summary>
/// Mock implementation of <see cref="IJobsService"/> that stores jobs in memory.
/// Used until the real Jobs Service is connected with Redis and SQL infrastructure.
/// </summary>
public sealed class MockJobsService : IJobsService
{
    private readonly ConcurrentDictionary<Guid, JobRecord> _jobs = new();

    /// <inheritdoc />
    public Task<Guid> CreateJobAsync(
        string jobType,
        object parameters,
        Guid correlationId,
        CancellationToken cancellationToken = default)
    {
        var jobId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var record = new JobRecord
        {
            JobId = jobId,
            JobType = jobType,
            State = JobState.Submitted,
            Parameters = JsonSerializer.SerializeToElement(parameters),
            CorrelationId = correlationId,
            CreatedAt = now,
            UpdatedAt = now,
            Source = "mock"
        };

        _jobs[jobId] = record;
        return Task.FromResult(jobId);
    }

    /// <inheritdoc />
    public Task<JobRecord?> GetJobAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        _jobs.TryGetValue(jobId, out var record);
        return Task.FromResult(record);
    }

    /// <inheritdoc />
    public Task UpdateStateAsync(
        Guid jobId,
        JobState newState,
        object? stateData = null,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> TryDeleteAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_jobs.TryRemove(jobId, out _));
    }

    /// <inheritdoc />
    public Task<(IReadOnlyList<JobRecord> Items, int TotalCount)> ListJobsAsync(
        int page,
        int pageSize,
        string? stateFilter,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<JobRecord> query = _jobs.Values;

        if (stateFilter is not null && Enum.TryParse<JobState>(stateFilter, ignoreCase: false, out var state))
        {
            query = query.Where(j => j.State == state);
        }

        var ordered = query.OrderByDescending(j => j.CreatedAt).ToList();
        var totalCount = ordered.Count;
        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Task.FromResult<(IReadOnlyList<JobRecord> Items, int TotalCount)>((items, totalCount));
    }

    /// <inheritdoc />
    public Task<int> ClearAllJobsAsync(CancellationToken cancellationToken = default)
    {
        var count = _jobs.Count;
        _jobs.Clear();
        return Task.FromResult(count);
    }

    /// <inheritdoc />
    public Task<Dictionary<JobState, int>> GetJobCountsByStateAsync(
        CancellationToken cancellationToken = default)
    {
        var counts = new Dictionary<JobState, int>
        {
            [JobState.Submitted] = 0,
            [JobState.Processing] = 0,
            [JobState.Completed] = 0,
            [JobState.Failed] = 0
        };

        foreach (var job in _jobs.Values)
        {
            counts[job.State]++;
        }

        return Task.FromResult(counts);
    }
}
