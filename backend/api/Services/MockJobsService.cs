using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;

namespace FileOperationsApi.Services;

/// <summary>
/// Mock implementation of <see cref="IJobsService"/> for use until the real
/// Jobs Service is connected with Redis and SQL infrastructure.
/// Generates GUIDs and returns success for all operations.
/// </summary>
public sealed class MockJobsService : IJobsService
{
    /// <inheritdoc />
    public Task<Guid> CreateJobAsync(
        string jobType,
        object parameters,
        Guid correlationId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Guid.NewGuid());
    }

    /// <inheritdoc />
    public Task<JobRecord?> GetJobAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<JobRecord?>(null);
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
        return Task.FromResult(true);
    }
}
