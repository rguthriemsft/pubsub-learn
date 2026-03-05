# Feature Specification: Jobs Service

**Status**: Draft
**Created**: 2026-03-04
**Last Updated**: 2026-03-04
**Governing Specs**: `specs/system.md`, `specs/constitution.md`

---

## Clarifications

### Session 2026-03-04

- Q: Should UpdateStateAsync use atomic concurrency control for the read-validate-write sequence? → A: Yes, use WATCH/MULTI/EXEC optimistic locking with up to 3 internal retries on conflict. Throw ConcurrentStateTransitionException after retry exhaustion.
- Q: Should GetJobAsync handle partial SQL rows (mid-write by worker)? → A: No. Workers MUST write SQL rows atomically (single INSERT/UPDATE). The Jobs Service assumes every SQL row is complete.
- Q: Should the NuGet package expose Polly retry policy helpers, or is retry the caller's responsibility? → A: Retry is entirely the caller's responsibility. Removed step 7 from DI registration. The only internal retry is WATCH/MULTI/EXEC concurrency conflict retry.
- Q: Should the JobRecord.Source field be exposed to callers or kept internal? → A: Keep exposed for diagnostics and caller logic, but callers MUST NOT expose Source to external API clients.
- Q: Should TryDeleteAsync check job state before deleting? → A: No. Delete regardless of state. Best-effort cleanup should be simple; the worker handles missing keys gracefully.

## 1. Overview

The Jobs Service is a shared C# library distributed as a NuGet package
that provides the sole interface for managing job lifecycle state in
Redis. It is consumed by the Operation API layer, Worker Functions
layer, and Status API via dependency injection.

The Jobs Service creates, reads, and updates job records in Redis and
provides a SQL fallback read for job records that have expired from
Redis. It enforces the job state machine and encapsulates all Redis
and SQL access for job state — no other component MAY access Redis
or SQL directly for job state operations.

## 2. Responsibilities

The Jobs Service is responsible for:

1. Creating a job record in Redis with state `Submitted`, a unique
   job ID (GUID v4), `jobType`, timestamps, operation parameters,
   and correlation ID.
2. Reading job state from Redis by job ID.
3. Updating job state in Redis with enforced state transitions
   and timestamp updates.
4. Providing a fallback read that queries SQL when a job ID is not
   found in Redis (for completed or failed jobs whose TTL has
   expired).
5. Best-effort deletion of a job record from Redis (used by the
   API layer on Event Grid publish failure).
6. Setting a configurable TTL on all Redis job records (default
   24 hours per system.md §7.4).

The Jobs Service MUST NOT:

- Publish events to Event Grid.
- Execute file operations (move, create, upload, delete).
- Access Azure Blob Storage.
- Have knowledge of or dependencies on Worker Functions or
  Operation API handler logic.
- Write to SQL. SQL writes are the Worker Functions' responsibility
  (system.md §6.3). The Jobs Service only reads from SQL as a
  fallback.

## 3. Technology

| Concern    | Technology                          | Reference        |
| ---------- | ----------------------------------- | ---------------- |
| Language   | C# / .NET 10                        | system.md §5     |
| Packaging  | Shared NuGet package                | system.md §6.2   |
| DI         | Built-in DI framework               | constitution §6.2|
| Cache      | Azure Cache for Redis (Basic C0)    | system.md §5     |
| Fallback   | Azure SQL Database (Serverless)     | system.md §5     |
| Resilience | Polly (exponential backoff)         | system.md §7.2   |
| Logging    | ILogger (structured)                | constitution §6.4|

## 4. Consumers

The Jobs Service has three distinct consumers. Each consumer uses a
different subset of the interface.

### 4.1. Operation API Handlers

Called during the HTTP request handling workflow (system.md §6.1):

| Method | Purpose | On Failure |
|--------|---------|------------|
| `CreateJobAsync` | Create job with state `Submitted` | Exception propagated; API returns 500 |
| `TryDeleteAsync` | Best-effort cleanup on Event Grid publish failure | Returns false; API logs and returns 500 regardless |

See: `specs/api/file-operations/contracts/jobs-service-consumed.md`

### 4.2. Worker Functions

Called during event processing (system.md §6.3):

| Method | Purpose | On Failure |
|--------|---------|------------|
| `GetJobAsync` | Read job state for idempotency check | Exception; worker logs and acknowledges event |
| `UpdateStateAsync` (→ Processing) | Transition from Submitted | Retry with Polly; on exhaustion, worker publishes JobFailed |
| `UpdateStateAsync` (→ Completed) | Transition from Processing with result | Retry with Polly; on exhaustion, worker publishes JobFailed |
| `UpdateStateAsync` (→ Failed) | Transition from Processing with error | Retry with Polly; on exhaustion, worker logs and terminates |

### 4.3. Status API

Called during status polling (system.md §6.4):

| Method | Purpose | On Failure |
|--------|---------|------------|
| `GetJobAsync` | Read job state (Redis first, SQL fallback) | Exception; Status API returns 500 |

## 5. Interface Contract

### 5.1. CreateJobAsync

Creates a new job record in Redis with state `Submitted`.

```csharp
Task<Guid> CreateJobAsync(
    string jobType,
    object parameters,
    Guid correlationId,
    CancellationToken cancellationToken = default);
```

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `jobType` | string | MUST | One of: `move`, `create`, `upload`, `delete` |
| `parameters` | object | MUST | Operation-specific parameters (serialized to Redis) |
| `correlationId` | Guid | MUST | Correlation ID for end-to-end tracing |
| `cancellationToken` | CancellationToken | MAY | Cancellation token |

**Returns**: `Guid` — the assigned job ID (GUID v4, lowercase dashed).

**Behavior**:
1. Generate a new GUID v4 as the job ID.
2. Construct a job record with state `Submitted`, the provided
   `jobType`, `parameters`, `correlationId`, and timestamps
   (`createdAt`, `updatedAt` set to `DateTime.UtcNow`).
3. Write the record to Redis using the key pattern `job:{jobId}`.
4. Set TTL on the Redis key (configurable, default 24 hours).
5. Return the job ID.

**On failure**: Throw. The caller (API handler) catches and returns 500.

### 5.2. GetJobAsync

Reads job state by ID. Checks Redis first; falls back to SQL if
not found in Redis.

```csharp
Task<JobRecord?> GetJobAsync(
    Guid jobId,
    CancellationToken cancellationToken = default);
```

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `jobId` | Guid | MUST | The job ID to look up |
| `cancellationToken` | CancellationToken | MAY | Cancellation token |

**Returns**: `JobRecord?` — the job record, or `null` if not found
in either Redis or SQL.

**Behavior**:
1. Look up `job:{jobId}` in Redis.
2. If found, deserialize and return the `JobRecord`.
3. If not found in Redis, query SQL for the job ID.
4. If found in SQL, construct a `JobRecord` from the SQL row and
   return it. The `source` field is `"sql-fallback"` to indicate
   the data came from SQL, not Redis.
5. If not found in either, return `null`.

**On failure**: Throw. The caller handles the exception.

### 5.3. UpdateStateAsync

Updates job state in Redis with state machine enforcement.

```csharp
Task UpdateStateAsync(
    Guid jobId,
    JobState newState,
    object? stateData = null,
    CancellationToken cancellationToken = default);
```

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `jobId` | Guid | MUST | The job ID to update |
| `newState` | JobState | MUST | Target state: `Processing`, `Completed`, or `Failed` |
| `stateData` | object? | MAY | Result data (for Completed) or error data (for Failed) |
| `cancellationToken` | CancellationToken | MAY | Cancellation token |

**Behavior**:
1. Read the current job record from Redis (`job:{jobId}`).
2. Validate the state transition (see §6 State Machine).
3. If the transition is invalid, throw `InvalidStateTransitionException`
   with the current state and requested state.
4. If the transition is valid, update the record:
   - Set `state` to `newState`.
   - Set `updatedAt` to `DateTime.UtcNow`.
   - If `newState` is `Completed`: set `completedAt` and `result`.
   - If `newState` is `Failed`: set `failedAt` and `error`.
5. Write the updated record back to Redis.
6. Refresh the TTL on the Redis key.

The read-validate-write sequence MUST use Redis optimistic locking
(WATCH/MULTI/EXEC) to prevent concurrent transitions. The sequence
is:

1. `WATCH job:{jobId}` — monitor the key for changes.
2. `HGET job:{jobId} state` — read current state.
3. Validate the transition in application code.
4. `MULTI` — begin transaction.
5. `HSET` the updated fields + `EXPIRE` to refresh TTL.
6. `EXEC` — execute atomically.

If `EXEC` returns `null` (another client modified the key between
WATCH and EXEC), the operation MUST retry from step 1. A maximum
of 3 retries MUST be attempted before throwing a
`ConcurrentStateTransitionException`. This retry is internal to
the Jobs Service (distinct from the caller's Polly retry for Redis
unavailability).

**On failure**: Throw. The caller (Worker) retries with Polly
(exponential backoff per system.md §7.2).

### 5.4. TryDeleteAsync

Best-effort deletion of a job record from Redis.

```csharp
Task<bool> TryDeleteAsync(
    Guid jobId,
    CancellationToken cancellationToken = default);
```

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `jobId` | Guid | MUST | The job ID to delete |
| `cancellationToken` | CancellationToken | MAY | Cancellation token |

**Returns**: `true` if the record was deleted; `false` if delete
failed or record was not found.

**Behavior**:
1. Attempt to delete `job:{jobId}` from Redis.
2. If the key existed and was deleted, return `true`.
3. If the key did not exist, return `false`.
4. If Redis is unavailable, log at Error level and return `false`.

`TryDeleteAsync` deletes the key regardless of the job's current
state. It does not read or validate state before deleting. If a
worker has already transitioned the job to `Processing` in the
narrow race window between job creation and cleanup, the delete
removes the key and the worker handles the missing key gracefully
(logs Warning and acknowledges per system.md §6.3).

**MUST NOT throw**. This is a best-effort operation. Failures are
logged but not propagated to the caller.

## 6. State Machine

The Jobs Service enforces the following state transitions. All other
transitions MUST be rejected with `InvalidStateTransitionException`.

```
Submitted → Processing → Completed
                       → Failed
```

| Current State | Allowed Target States | Disallowed |
|---------------|----------------------|------------|
| `Submitted` | `Processing` | `Completed`, `Failed`, `Submitted` |
| `Processing` | `Completed`, `Failed` | `Submitted`, `Processing` |
| `Completed` | (none — terminal) | All |
| `Failed` | (none — terminal) | All |

State values:

```csharp
public enum JobState
{
    Submitted,
    Processing,
    Completed,
    Failed
}
```

## 7. Redis Data Model

### 7.1. Key Pattern

All job records use the key pattern `job:{jobId}` where `{jobId}`
is the lowercase dashed GUID (e.g., `job:3fa85f64-5717-4562-b3fc-2c963f66afa6`).

### 7.2. Data Structure

Job records are stored as Redis Hash fields. A Hash is chosen over
a JSON String because:

- Individual fields can be read and updated without deserializing
  the entire record.
- State transition checks can read only the `state` field.
- Redis Hash operations (`HSET`, `HGET`, `HGETALL`) are atomic
  per field.

### 7.3. Hash Fields

| Field | Type | Set By | Description |
|-------|------|--------|-------------|
| `jobId` | string | CreateJobAsync | GUID v4, lowercase dashed |
| `jobType` | string | CreateJobAsync | `move` \| `create` \| `upload` \| `delete` |
| `state` | string | CreateJobAsync / UpdateStateAsync | Current state (enum name) |
| `parameters` | string | CreateJobAsync | JSON-serialized operation parameters |
| `correlationId` | string | CreateJobAsync | Correlation ID for tracing |
| `createdAt` | string | CreateJobAsync | ISO 8601 UTC timestamp |
| `updatedAt` | string | CreateJobAsync / UpdateStateAsync | ISO 8601 UTC timestamp (updated on every state change) |
| `completedAt` | string | UpdateStateAsync (→ Completed) | ISO 8601 UTC timestamp |
| `failedAt` | string | UpdateStateAsync (→ Failed) | ISO 8601 UTC timestamp |
| `result` | string | UpdateStateAsync (→ Completed) | JSON-serialized result data |
| `error` | string | UpdateStateAsync (→ Failed) | JSON-serialized error data |

### 7.4. TTL

All job keys MUST have a TTL set on creation and refreshed on every
state update. The default TTL is 24 hours (system.md §7.4). The TTL
value MUST be configurable via application settings.

Configuration key: `JobsService:RedisTtlHours` (default: `24`).

### 7.5. Serialization

- `parameters`, `result`, and `error` fields are JSON-serialized
  using `System.Text.Json` with default options.
- Timestamp fields use ISO 8601 UTC format (`yyyy-MM-ddTHH:mm:ss.fffZ`).

## 8. SQL Fallback

### 8.1. When It Activates

The SQL fallback is used only by `GetJobAsync` when the requested
job ID is not found in Redis. This occurs when:

- The Redis TTL has expired (job completed or failed more than
  24 hours ago).
- Redis data was lost due to a restart or failure.

### 8.2. What SQL Contains

SQL contains only completed and failed job records. Workers persist
results (on success) and errors (on failure) to SQL as part of their
processing workflow (system.md §6.3). The Jobs Service reads but
MUST NOT write to SQL.

Workers MUST write SQL rows atomically — a single INSERT or UPDATE
statement that includes all columns (jobId, jobType, state,
parameters, correlationId, timestamps, result/error). Partial rows
MUST NOT exist. The Jobs Service assumes every SQL row it reads is
complete and does not perform defensive null-checking on terminal
state fields.

### 8.3. Returned Fields

The SQL fallback returns a `JobRecord` with these differences from
a Redis-sourced record:

| Field | Redis | SQL Fallback |
|-------|-------|-------------|
| `state` | Current live state | Terminal state only (`Completed` or `Failed`) |
| `parameters` | Full parameters | Full parameters (stored by worker at persist time) |
| `result` / `error` | Present if terminal | Always present |
| `source` | `"redis"` | `"sql-fallback"` |

### 8.4. SQL Query

The fallback queries the jobs table by `jobId` (primary key). The
SQL table schema is owned by the Worker Functions specification
(`specs/worker/file-workers.spec.md`). The Jobs Service depends on
the table existing and containing columns for `jobId`, `jobType`,
`state`, `parameters`, `correlationId`, `createdAt`, `updatedAt`,
`completedAt`/`failedAt`, and `result`/`error`.

## 9. JobRecord Entity

The `JobRecord` is the read model returned by `GetJobAsync`. It
represents a job's current state regardless of whether the data
came from Redis or SQL.

| Field | Type | Always Present | Description |
|-------|------|----------------|-------------|
| `JobId` | Guid | MUST | Unique job identifier |
| `JobType` | string | MUST | `move` \| `create` \| `upload` \| `delete` |
| `State` | JobState | MUST | Current state |
| `Parameters` | object | MUST | Operation-specific parameters |
| `CorrelationId` | Guid | MUST | Correlation ID |
| `CreatedAt` | DateTimeOffset | MUST | When the job was created |
| `UpdatedAt` | DateTimeOffset | MUST | Last state change timestamp |
| `CompletedAt` | DateTimeOffset? | MAY | Set when state is `Completed` |
| `FailedAt` | DateTimeOffset? | MAY | Set when state is `Failed` |
| `Result` | object? | MAY | Result data (Completed jobs only) |
| `Error` | object? | MAY | Error data (Failed jobs only) |
| `Source` | string | MUST | `"redis"` or `"sql-fallback"` |

The `Source` field is intended for internal diagnostics, logging,
and caller-side logic (e.g., a `"sql-fallback"` result is guaranteed
to be a terminal state). Callers MUST NOT expose the `Source` field
to external API clients — it is an internal implementation detail
of the two-tier storage strategy and MUST be stripped before
constructing HTTP responses.

## 10. DI Registration

The Jobs Service MUST be registered via an extension method on
`IServiceCollection`, following the pattern for shared NuGet packages:

```csharp
builder.Services.AddJobsService(builder.Configuration);
```

The extension method MUST:

1. Read Redis connection string from configuration
   (`ConnectionStrings:Redis`).
2. Read SQL connection string from configuration
   (`ConnectionStrings:SqlDatabase`).
3. Read TTL configuration (`JobsService:RedisTtlHours`, default 24).
4. Register the Redis connection multiplexer as Singleton.
5. Register the SQL connection factory as Scoped.
6. Register `IJobsService` implementation as Scoped.

Retry policies for Redis failures (e.g., Polly exponential backoff
per system.md §7.2) are the caller's responsibility and MUST NOT
be configured by the Jobs Service package. The only internal retry
is the WATCH/MULTI/EXEC optimistic locking retry in
`UpdateStateAsync` (§5.3), which handles concurrency conflicts —
not infrastructure failures.

Connection strings MUST NOT appear in source code (constitution §6.5,
system.md §7.3).

## 11. Non-Functional Requirements

### 11.1. Performance

- All methods MUST use async/await for I/O operations
  (constitution §6.1).
- Redis operations (HSET, HGET, HGETALL, DEL, EXPIRE) are expected
  to complete in single-digit milliseconds at learning-project scale.
- SQL fallback queries target a single-row lookup by primary key.

### 11.2. Observability

- All methods MUST log at Information level with: method name,
  `jobId`, `jobType` (when available), and `correlationId`.
- State transitions MUST be logged at Information level with:
  `jobId`, `fromState`, `toState`.
- Invalid state transitions MUST be logged at Warning level with:
  `jobId`, `currentState`, `requestedState`.
- Redis failures MUST be logged at Error level with: `jobId`,
  operation name, and exception details.
- All log entries MUST use structured logging via `ILogger` with
  semantic message templates (constitution §6.4.1).
- All log entries MUST include the `correlationId` as a structured
  property (system.md §7.1).

### 11.3. Resilience

- `CreateJobAsync`: No retry. Failure propagates immediately to
  the API handler which returns 500.
- `GetJobAsync`: No retry. Failure propagates to the caller.
- `UpdateStateAsync`: Callers (Worker Functions) MUST configure
  Polly retry with exponential backoff for Redis failures
  (system.md §7.2). The Jobs Service itself does not retry —
  retry responsibility belongs to the caller.
- `TryDeleteAsync`: No retry. Best-effort only.

### 11.4. Thread Safety

The Jobs Service MUST be safe for concurrent calls. Multiple API
handlers and Worker Functions may call the service simultaneously.
The Redis connection multiplexer is inherently thread-safe
(StackExchange.Redis design). The SQL connection factory creates
per-scope connections.

### 11.5. Security

- Connection strings for Redis and SQL MUST be stored in Azure
  Key Vault or application settings (system.md §7.3).
- Connection strings MUST NOT appear in source code or
  configuration files committed to the repository.
- The Jobs Service SHOULD use Managed Identity for Redis and SQL
  connections where supported.

## 12. Constraints

- MUST NOT publish events to Event Grid (system.md §6.2).
- MUST NOT execute file operations (system.md §6.2).
- MUST NOT access Azure Blob Storage.
- MUST NOT write to SQL. SQL writes are the Worker Functions'
  responsibility (system.md §6.3).
- MUST enforce job state machine transitions (§6). Invalid
  transitions MUST be rejected.
- MUST use the built-in DI framework (constitution §6.2).
- Nullable reference types MUST be enabled (constitution §6.5).
- All public API surfaces MUST include XML documentation comments
  (constitution §6.5).
- Magic strings and numbers are prohibited — use constants or
  configuration (constitution §6.5).

## 13. Acceptance Scenarios

Every scenario below MUST be verified by at least one automated test
(unit test or integration test). Manual testing MAY supplement
automated coverage but MUST NOT be the sole verification method.

### 13.1. Successful Job Creation

**Given** valid `jobType`, `parameters`, and `correlationId`
**When** `CreateJobAsync` is called
**Then** a new GUID v4 is returned
**And** a Redis Hash exists at `job:{jobId}` with state `Submitted`
**And** the Hash contains `jobType`, `parameters`, `correlationId`,
`createdAt`, and `updatedAt`
**And** the key has a TTL set (default 24 hours)

### 13.2. Read Job from Redis

**Given** a job record exists in Redis at `job:{jobId}`
**When** `GetJobAsync` is called with that `jobId`
**Then** a `JobRecord` is returned with all fields populated
**And** `Source` is `"redis"`

### 13.3. Read Job from SQL Fallback

**Given** a job ID that does NOT exist in Redis
**And** a matching completed or failed job record exists in SQL
**When** `GetJobAsync` is called with that `jobId`
**Then** a `JobRecord` is returned with fields from the SQL row
**And** `Source` is `"sql-fallback"`

### 13.4. Read Job Not Found

**Given** a job ID that does NOT exist in Redis
**And** does NOT exist in SQL
**When** `GetJobAsync` is called with that `jobId`
**Then** `null` is returned

### 13.5. State Transition: Submitted → Processing

**Given** a job record in Redis with state `Submitted`
**When** `UpdateStateAsync` is called with `newState: Processing`
**Then** the Redis record's `state` is updated to `Processing`
**And** `updatedAt` is refreshed
**And** the TTL is refreshed

### 13.6. State Transition: Processing → Completed

**Given** a job record in Redis with state `Processing`
**When** `UpdateStateAsync` is called with `newState: Completed`
and `stateData` containing result data
**Then** the Redis record's `state` is updated to `Completed`
**And** `completedAt` is set
**And** `result` is set to the serialized result data
**And** `updatedAt` is refreshed

### 13.7. State Transition: Processing → Failed

**Given** a job record in Redis with state `Processing`
**When** `UpdateStateAsync` is called with `newState: Failed`
and `stateData` containing error data
**Then** the Redis record's `state` is updated to `Failed`
**And** `failedAt` is set
**And** `error` is set to the serialized error data
**And** `updatedAt` is refreshed

### 13.8. Invalid State Transition Rejected

**Given** a job record in Redis with state `Submitted`
**When** `UpdateStateAsync` is called with `newState: Completed`
**Then** `InvalidStateTransitionException` is thrown
**And** the Redis record is NOT modified
**And** a Warning-level log entry is emitted with `jobId`,
`currentState: Submitted`, `requestedState: Completed`

### 13.9. Terminal State Transition Rejected

**Given** a job record in Redis with state `Completed`
**When** `UpdateStateAsync` is called with any `newState`
**Then** `InvalidStateTransitionException` is thrown
**And** the Redis record is NOT modified

### 13.10. Job TTL Expiry

**Given** a job record in Redis with a TTL of T seconds
**When** T seconds elapse without any state update
**Then** the Redis key is automatically deleted by Redis
**And** `GetJobAsync` returns the SQL fallback result (if the
worker persisted the record) or `null` (if the job was still
in a non-terminal state)

### 13.11. Redis Failure During Create

**Given** Redis is unavailable
**When** `CreateJobAsync` is called
**Then** an exception is thrown (not caught by the Jobs Service)
**And** the caller (API handler) receives the exception

### 13.12. Redis Failure During State Update

**Given** Redis is unavailable
**When** `UpdateStateAsync` is called
**Then** an exception is thrown
**And** the caller (Worker Function) retries with Polly
**And** after retry exhaustion, the Worker publishes a `JobFailed`
event per system.md §7.2

### 13.13. Best-Effort Delete Succeeds

**Given** a job record exists in Redis at `job:{jobId}`
**When** `TryDeleteAsync` is called with that `jobId`
**Then** the Redis key is deleted
**And** `true` is returned

### 13.14. Best-Effort Delete — Job Not Found

**Given** no job record exists in Redis for the given `jobId`
**When** `TryDeleteAsync` is called
**Then** `false` is returned
**And** no exception is thrown

### 13.15. Best-Effort Delete — Redis Unavailable

**Given** Redis is unavailable
**When** `TryDeleteAsync` is called
**Then** `false` is returned
**And** an Error-level log entry is emitted
**And** no exception is thrown

### 13.16. Concurrent Job Creation

**Given** multiple API handlers call `CreateJobAsync` simultaneously
**When** each call completes
**Then** each call returns a unique job ID
**And** each job has a separate Redis key with correct state

## 14. Cross-References

| Document                     | Relationship                              |
| ---------------------------- | ----------------------------------------- |
| `specs/system.md`            | Defines Jobs Service boundary (§6.2),     |
|                              | state machine (§3), data retention (§7.4),|
|                              | retry behavior (§7.2)                     |
| `specs/constitution.md`      | Governance rules for async, DI, logging,  |
|                              | and code standards (§6)                   |
| `specs/api/file-operations.spec.md` | Consumes CreateJobAsync and        |
|                              | TryDeleteAsync (§6, §6.1)                |
| `specs/api/file-operations/contracts/jobs-service-consumed.md` |  |
|                              | Documents the API layer's consumed        |
|                              | interface subset                          |
| `specs/api/job-status.spec.md` | Consumes GetJobAsync for status polls.  |
|                              | **Status: pending creation.**             |
| `specs/worker/file-workers.spec.md` | Consumes GetJobAsync and          |
|                              | UpdateStateAsync. Writes to SQL.          |
|                              | **Status: pending creation.**             |
