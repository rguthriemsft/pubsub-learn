# Contract: IJobsService Interface

**Feature**: Jobs Service
**Spec Reference**: §5

---

## Interface Definition

```csharp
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
    /// <exception cref="RedisConnectionException">Redis unavailable.</exception>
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
    /// <returns>The job record, or null if not found in either store.</returns>
    Task<JobRecord?> GetJobAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates job state in Redis with state machine enforcement.
    /// Uses WATCH/MULTI/EXEC for atomic transitions.
    /// </summary>
    /// <param name="jobId">The job ID to update.</param>
    /// <param name="newState">Target state.</param>
    /// <param name="stateData">Result data (Completed) or error data (Failed).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="InvalidStateTransitionException">Invalid transition.</exception>
    /// <exception cref="ConcurrentStateTransitionException">Conflict after 3 retries.</exception>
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
    /// <returns>True if deleted; false if not found or Redis unavailable.</returns>
    Task<bool> TryDeleteAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);
}
```

## Method Summary

| Method | Callers | Throws | Returns |
|--------|---------|--------|---------|
| `CreateJobAsync` | API handlers | Yes (Redis failure) | `Guid` |
| `GetJobAsync` | Workers, Status API | Yes (Redis/SQL failure) | `JobRecord?` |
| `UpdateStateAsync` | Workers | Yes (invalid transition, concurrency, Redis failure) | `void` |
| `TryDeleteAsync` | API handlers | Never | `bool` |

## Compatibility with Upstream Contract

The `CreateJobAsync` and `TryDeleteAsync` signatures match
[specs/api/file-operations/contracts/jobs-service-consumed.md](../../file-operations/contracts/jobs-service-consumed.md)
exactly. `GetJobAsync` and `UpdateStateAsync` are new methods consumed
by Workers and Status API (specs pending creation).
