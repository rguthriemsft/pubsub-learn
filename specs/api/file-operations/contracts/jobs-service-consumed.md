# Contract: Jobs Service (Consumed Interface)

**Feature**: File Operations API  
**Spec Reference**: §2, §6, §6.1  
**Owner**: `specs/api/jobs-service.spec.md` (pending creation)

---

## Context

The file operations API consumes the Jobs Service but does not own it.
This contract documents the methods this feature *calls*. The full
`IJobsService` interface definition is owned by the Jobs Service spec.

---

## Methods Consumed

### CreateJobAsync

Creates a job record in Redis with state `Submitted`.

```csharp
/// <summary>
/// Creates a new job record in Redis with state Submitted.
/// </summary>
/// <param name="jobType">Operation type: move, create, upload, or delete.</param>
/// <param name="parameters">Operation-specific parameters (serialized to Redis).</param>
/// <param name="correlationId">Correlation ID for end-to-end tracing.</param>
/// <param name="cancellationToken">Cancellation token.</param>
/// <returns>The assigned job ID (GUID v4).</returns>
/// <exception cref="Exception">Thrown when Redis write fails.</exception>
Task<Guid> CreateJobAsync(
    string jobType,
    object parameters,
    Guid correlationId,
    CancellationToken cancellationToken = default);
```

**Called by**: All four endpoint handlers (spec §6, step 3).  
**On failure**: Handler returns 500 Internal Server Error (§5.3).

### TryDeleteAsync

Best-effort delete of a job record from Redis.

```csharp
/// <summary>
/// Attempts to delete a job record from Redis. Returns true if deleted.
/// Does not throw on failure — logs and returns false.
/// </summary>
/// <param name="jobId">The job ID to delete.</param>
/// <param name="cancellationToken">Cancellation token.</param>
/// <returns>True if the record was deleted; false if delete failed or record not found.</returns>
Task<bool> TryDeleteAsync(
    Guid jobId,
    CancellationToken cancellationToken = default);
```

**Called by**: Endpoint handlers on Event Grid publish failure (§6.1).  
**On failure**: Handler logs at Error level, returns 500 regardless.

---

## DI Registration

The Jobs Service MUST be registered in DI and injected into endpoint
handlers. The registration lifetime (Scoped vs Singleton) is defined
by the Jobs Service spec. The file operations API does not control this.

```csharp
// Expected DI registration (owned by Jobs Service project)
builder.Services.AddJobsService(builder.Configuration);
```
