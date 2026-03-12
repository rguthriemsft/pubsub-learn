using PortalJobSystem.JobsService.Models;

namespace PortalJobSystem.JobsService;

/// <summary>
/// Manages job lifecycle state in Redis with SQL read fallback.
/// Sole interface for job state operations — no component MAY
/// access Redis or SQL directly for job state.
/// </summary>
public interface IJobsService
{
    /// <summary>
    /// Creates a new job record in Redis with state Submitted.
    /// </summary>
    /// <param name="jobType">Operation type: move, create, upload, or delete.</param>
    /// <param name="parameters">Operation-specific parameters (serialized to Redis).</param>
    /// <param name="correlationId">Correlation ID for end-to-end tracing.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The assigned job ID (GUID v4).</returns>
    /// <exception cref="StackExchange.Redis.RedisConnectionException">Redis unavailable.</exception>
    Task<Guid> CreateJobAsync(
        string jobType,
        object parameters,
        Guid correlationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads job state by ID. Checks Redis first; falls back to SQL.
    /// </summary>
    /// <param name="jobId">The job ID to look up.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The job record, or <c>null</c> if not found in either store.</returns>
    Task<JobRecord?> GetJobAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates job state in Redis with state machine enforcement.
    /// Uses WATCH/MULTI/EXEC for atomic transitions.
    /// </summary>
    /// <param name="jobId">The job ID to update.</param>
    /// <param name="newState">Target state.</param>
    /// <param name="stateData">Result data (Completed) or error data (Failed). Null for Processing.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="Exceptions.InvalidStateTransitionException">
    /// Thrown when the requested transition violates the state machine rules.
    /// </exception>
    /// <exception cref="Exceptions.ConcurrentStateTransitionException">
    /// Thrown when the transition fails after exhausting retry attempts due to concurrent modifications.
    /// </exception>
    Task UpdateStateAsync(
        Guid jobId,
        JobState newState,
        object? stateData = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Best-effort deletion of a job record from Redis.
    /// Does not throw. Deletes regardless of state.
    /// </summary>
    /// <param name="jobId">The job ID to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> if deleted; <c>false</c> if not found or Redis unavailable.</returns>
    Task<bool> TryDeleteAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a paginated list of jobs, sorted by <see cref="Models.JobRecord.CreatedAt"/> descending.
    /// </summary>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Number of items per page (1–100).</param>
    /// <param name="stateFilter">Optional state filter; <c>null</c> returns all states.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A tuple of the page items and the total matching count (before pagination).</returns>
    Task<(IReadOnlyList<JobRecord> Items, int TotalCount)> ListJobsAsync(
        int page,
        int pageSize,
        string? stateFilter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the count of jobs grouped by <see cref="Models.JobState"/>.
    /// All four states are always present in the result, even if zero.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Dictionary mapping each <see cref="Models.JobState"/> to its count.</returns>
    Task<Dictionary<JobState, int>> GetJobCountsByStateAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes all job records. Best-effort; does not throw on infrastructure failure.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of jobs deleted, or 0 if the store was empty or unavailable.</returns>
    Task<int> ClearAllJobsAsync(CancellationToken cancellationToken = default);
}
