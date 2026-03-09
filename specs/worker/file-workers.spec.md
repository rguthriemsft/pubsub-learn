# Feature Specification: File Workers

**Status**: Draft
**Created**: 2025-07-25
**Last Updated**: 2025-07-25
**Governing Specs**: `specs/system.md`, `specs/constitution.md`

---

## 1. Overview

File Workers are Azure Functions that subscribe to `JobCreated` events from Azure Event Grid and execute the requested file operation. Each worker invocation receives a single event, routes to the appropriate operation handler based on `jobType`, manages job state transitions through the shared Jobs Service, persists durable results to Azure SQL, and publishes lifecycle events (`JobStarted`, `JobCompleted`, `JobFailed`) back to Event Grid.

Workers are the **only** component in the system that executes file operations. They bridge the asynchronous gap between the Operation API (which accepts requests and returns 202 Accepted) and the eventual completion or failure of the underlying storage operation.

### 1.1 Scope

This specification covers:

- Event consumption and routing logic
- Operation-specific handling for `move`, `create`, `upload`, and `delete`
- Job state machine transitions
- Idempotency guarantees
- Error handling and retry strategy
- Observability requirements
- Deployment and configuration

This specification does **not** cover:

- The Operation API that publishes `JobCreated` events (see `specs/api/file-operations.spec.md`)
- The Jobs Service internals (see `specs/api/jobs-service.spec.md`)
- Event Grid infrastructure (see `specs/infrastructure.md`)
- The Status API or Portal SPA

---

## 2. Responsibilities

### 2.1 Workers MUST

1. Subscribe to `PortalJobSystem.Jobs.JobCreated` events via Event Grid trigger
2. Validate the incoming event envelope and data payload
3. Route to the correct operation handler based on `jobType`
4. Call `IJobsService.UpdateStateAsync()` for every state transition
5. Execute the file operation against Azure Storage
6. Persist operation results or error details to Azure SQL
7. Publish `JobStarted`, `JobCompleted`, or `JobFailed` events via `IEventGridPublisher`
8. Be idempotent — safely handle duplicate event delivery
9. Propagate the `correlationId` from the incoming event through all logs, state updates, and published events
10. Complete within the Azure Functions Consumption Plan timeout (10 minutes)

### 2.2 Workers MUST NOT

- Communicate directly with Redis — all state access goes through `IJobsService`
- Communicate directly with Azure SQL for job state — use `IJobsService`
- Know about the Operation API, Status API, or Portal SPA
- Execute operations for `jobType` values they do not recognize
- Expose HTTP endpoints or accept direct HTTP requests
- Retry the file operation itself — a failed operation transitions to `Failed` state
- Modify or reinterpret the `correlationId` from the incoming event

---

## 3. Technology

| Concern | Technology |
|---------|------------|
| Runtime | .NET 10, C# 14 |
| Host model | Azure Functions (Isolated Worker) |
| Hosting plan | Consumption Plan |
| Trigger | Event Grid trigger binding |
| File storage | Azure Storage Account (Standard LRS) |
| Transient state | Redis Cache via `IJobsService` |
| Durable state | Azure SQL (Serverless) via `IJobsService` |
| Messaging | Azure Event Grid (Custom Topic) |
| Retry policy | Polly (exponential backoff) |
| DI framework | Azure Functions built-in DI |
| Observability | `ILogger` structured logging, OpenTelemetry via Aspire ServiceDefaults |

---

## 4. Inputs and Outputs

### 4.1 Events Consumed

| Event Type | Source | Trigger |
|------------|--------|---------|
| `PortalJobSystem.Jobs.JobCreated` | Operation API | Event Grid trigger |

Full schema: `specs/events/job-created.md`

### 4.2 Events Produced

| Event Type | Condition | Schema Reference |
|------------|-----------|------------------|
| `PortalJobSystem.Jobs.JobStarted` | Worker begins processing | `specs/events/job-started.md` |
| `PortalJobSystem.Jobs.JobCompleted` | File operation succeeds | `specs/events/job-completed.md` |
| `PortalJobSystem.Jobs.JobFailed` | File operation or infrastructure fails | `specs/events/job-failed.md` |

### 4.3 Service Dependencies

| Dependency | Interface | Purpose |
|------------|-----------|---------|
| Jobs Service | `IJobsService` | State transitions, job reads |
| Event Grid Publisher | `IEventGridPublisher` | Publish lifecycle events |
| Azure Storage | Azure.Storage.Blobs SDK | Execute file operations |
| Azure SQL | Via `IJobsService` | Durable result/error persistence |

---

## 5. Supported Operations

### 5.1 Move

**jobType**: `move`

**Parameters**:

| Field | Type | Required | Constraints |
|-------|------|----------|-------------|
| `sourcePath` | string | MUST | Valid file path per `file-operations.spec.md` §7.1 |
| `destinationPath` | string | MUST | Valid file path; MUST differ from `sourcePath` |

**Behavior**:

1. Verify source blob exists → `FILE_NOT_FOUND` if absent
2. Verify destination blob does not exist → `PATH_CONFLICT` if present
3. Copy source to destination
4. Delete source
5. Record `destinationPath` and `bytesProcessed` in result

**Partial failure (copy succeeds, delete fails)**: If step 4 fails after
step 3 succeeds, the file exists at both locations. The worker MUST:
- Log the partial failure at `Error` level with both paths
- Transition to `Failed` with error code `PARTIAL_MOVE_FAILURE`
- Include both `sourcePath` and `destinationPath` in the error details
- The duplicate file at the destination is NOT cleaned up automatically
  (cleanup requires human intervention to avoid data loss)

> **Note**: This is a known limitation of non-atomic blob operations.
> For the learning project, operations are simulated (ADR-003), so
> partial failure handling is implemented as structured error reporting
> rather than actual blob cleanup.

**Result payload** (for `JobCompleted`):

```json
{
  "destinationPath": "/archive/2026/report.pdf",
  "bytesProcessed": 1048576
}
```

### 5.2 Create

**jobType**: `create`

**Parameters**:

| Field | Type | Required | Constraints |
|-------|------|----------|-------------|
| `path` | string | MUST | Valid file path per `file-operations.spec.md` §7.1 |
| `content` | string | MAY | Defaults to empty string if omitted or null |

**Behavior**:

1. Verify blob does not exist at `path` → `PATH_CONFLICT` if present
2. Create blob with provided content (or empty content)
3. Record `path` and `bytesWritten` in result

**Result payload**:

```json
{
  "path": "/documents/new-file.txt",
  "bytesWritten": 256
}
```

### 5.3 Upload

**jobType**: `upload`

**Parameters**:

| Field | Type | Required | Constraints |
|-------|------|----------|-------------|
| `destinationPath` | string | MUST | Valid file path per `file-operations.spec.md` §7.1 |
| `blobReference` | string | MUST | Valid blob reference per `file-operations.spec.md` §7.3 |

**Behavior**:

1. Verify staging blob exists at `blobReference` → `FILE_NOT_FOUND` if absent
2. Verify destination blob does not exist → `PATH_CONFLICT` if present
3. Copy staging blob to destination path
4. Delete staging blob (cleanup after successful copy)
5. Record `destinationPath` and `bytesUploaded` in result

**`blobReference` validation**: The `blobReference` MUST be a relative
path within the designated staging container. It MUST NOT contain `..`
path segments or absolute URIs. The Storage SDK client MUST be scoped
to the staging container only.

**Staging blob lifecycle**:
- **Success**: Worker deletes the staging blob after successful copy (step 4).
  If the staging blob delete fails, log at `Warning` level but report the
  job as `Completed` (the primary operation succeeded).
- **Failure**: If the copy fails, the staging blob is NOT deleted. Orphaned
  staging blobs are cleaned up by a storage lifecycle policy (TTL-based,
  defined in infrastructure specification).
- **Orphan case**: If the API creates a staging blob but the `JobCreated`
  event is never delivered, the same lifecycle policy handles cleanup.

> **Note**: For the learning project, operations are simulated (ADR-003).
> Staging blob lifecycle is documented for completeness but not
> exercised in the current implementation.

**Result payload**:

```json
{
  "destinationPath": "/uploads/image.png",
  "bytesUploaded": 2097152
}
```

### 5.4 Delete

**jobType**: `delete`

**Parameters**:

| Field | Type | Required | Constraints |
|-------|------|----------|-------------|
| `path` | string | MUST | Valid file path per `file-operations.spec.md` §7.1 |

**Behavior**:

1. Verify blob exists at `path` → `FILE_NOT_FOUND` if absent
2. Delete blob
3. Record `path` in result

**Result payload**:

```json
{
  "path": "/documents/old-report.pdf"
}
```

---

## 6. Processing Pipeline

The worker follows a deterministic pipeline for every `JobCreated` event. Each step either succeeds and proceeds to the next, or short-circuits to the failure path.

```
┌─────────────────────────────────────────────────────────────────────┐
│  1. Receive JobCreated event via Event Grid trigger                 │
│  2. Validate event envelope and data payload                       │
│  3. Idempotency check — read job state via IJobsService            │
│  4. Transition state: Submitted → Processing                       │
│  5. Publish JobStarted event                                       │
│  6. Route to operation handler by jobType                          │
│  7. Execute file operation against Azure Storage                   │
│  8. Persist result to Azure SQL via IJobsService                   │
│  9. Transition state: Processing → Completed                       │
│ 10. Publish JobCompleted event                                     │
└─────────────────────────────────────────────────────────────────────┘

On failure at any step ≥ 4:
  → Persist error to Azure SQL via IJobsService
  → Transition state: Processing → Failed (or Submitted → Failed)
  → Publish JobFailed event
```

### 6.1 Step Details

**Step 1 — Receive Event**
The Azure Functions runtime deserializes the Event Grid event and invokes the function. The function signature MUST accept the Event Grid event model.

**Step 2 — Validate Event**
The worker MUST validate:

- `eventType` equals `PortalJobSystem.Jobs.JobCreated`
- `dataVersion` equals `1.0`
- `data.jobId` is a non-empty GUID
- `data.jobType` is one of: `move`, `create`, `upload`, `delete`
- `data.correlationId` is a non-empty GUID
- `data.parameters` is present and non-null

If validation fails, the worker MUST log at `Warning` level and return successfully (to prevent Event Grid retries for permanently invalid events).

**Step 3 — Idempotency Check**
See §7 (Idempotency).

**Step 4 — Transition to Processing**
Call `IJobsService.UpdateStateAsync(jobId, JobState.Processing)`.

If this call fails:

- If Redis is unavailable: retry with Polly (see §8.2)
- If retries exhausted: persist error to SQL, publish `JobFailed` with code `REDIS_WRITE_FAILED`, return

**Step 5 — Publish JobStarted**
Call `IEventGridPublisher.SendEventAsync()` with a `JobStarted` event.

If publish fails: log at `Error` level but continue processing. `JobStarted` is informational; failure to publish MUST NOT abort the operation.

**Step 6 — Route to Handler**
Select the operation handler based on `data.jobType`. If the `jobType` is unrecognized (should not happen after step 2 validation), transition to `Failed` with code `INVALID_PARAMETERS`.

**Step 7 — Execute File Operation**
Invoke the operation handler (§5). The handler interacts with Azure Storage and returns a result object or throws an exception mapped to a standard error code.

**Steps 8+9 — Persist Result and Transition to Completed**
These are a single call: `IJobsService.UpdateStateAsync(jobId, JobState.Completed, resultData)`.
The Jobs Service atomically updates the Redis state to `Completed` and stores `resultData`
(which contains the operation result) in the Redis hash's `stateData` field. SQL persistence
of completed results is handled by the Jobs Service internally when the job reaches a terminal
state. The worker MUST NOT call SQL directly.

On failure during the UpdateStateAsync call: log at `Error` level, publish `JobFailed` with
code `SQL_WRITE_FAILED` if the SQL portion fails, or `REDIS_WRITE_FAILED` if the Redis portion
fails.

**Step 10 — Publish JobCompleted**
Call `IEventGridPublisher.SendEventAsync()` with a `JobCompleted` event including duration and operation-specific result.

If publish fails: log at `Error` level. The job state in Redis/SQL is already `Completed`; the event is best-effort.

---

## 7. State Transitions

### 7.1 State Machine

```
          ┌──────────┐
          │ Submitted │
          └─────┬─────┘
                │ Worker picks up event
                ▼
          ┌────────────┐
          │ Processing  │
          └──┬──────┬───┘
             │      │
    success  │      │  failure
             ▼      ▼
     ┌───────────┐ ┌────────┐
     │ Completed │ │ Failed │
     └───────────┘ └────────┘
```

### 7.2 Transition Guards

| From | To | Guard | Failure Action |
|------|----|-------|----------------|
| `Submitted` | `Processing` | Job exists and state is `Submitted` | See §7 (idempotency) |
| `Processing` | `Completed` | File operation succeeded; result persisted to SQL | — |
| `Processing` | `Failed` | File operation failed OR infrastructure error | Persist error to SQL |
| `Submitted` | `Failed` | Infrastructure error before operation starts | Persist error to SQL |

### 7.3 Invalid Transitions

The worker MUST NOT attempt these transitions:

- `Completed` → any state
- `Failed` → any state
- `Processing` → `Submitted`

If a job is already in `Completed` or `Failed` state, the worker MUST skip processing (see §7).

---

## 8. Idempotency

Event Grid guarantees at-least-once delivery (see `constitution.md` §4). Workers MUST handle duplicate events safely.

### 8.1 Detection Strategy

Before executing any operation, the worker MUST:

1. Call `IJobsService.GetJobAsync(jobId)` to read current job state
2. Evaluate the state:

| Current State | Action |
|---------------|--------|
| `Submitted` | Proceed with processing (normal path) |
| `Processing` | Log at `Information` level and return successfully — another instance is handling this job |
| `Completed` | Log at `Information` level and return successfully — already processed |
| `Failed` | Log at `Information` level and return successfully — already failed |
| Job not found | Log at `Warning` level and return successfully — job may have expired (Redis TTL) or was never created |

### 8.2 Concurrency Window

A narrow window exists between the idempotency check (step 3) and the state transition (step 4). Two concurrent invocations could both read `Submitted` and attempt to transition. The `IJobsService.UpdateStateAsync()` implementation MUST use optimistic concurrency or conditional updates to ensure only one invocation succeeds. The losing invocation MUST detect the conflict, log at `Information` level, and return successfully.

### 8.3 Event Grid `id` vs `jobId`

- Event Grid may redeliver the same event with the same `id` — the worker uses `jobId` (not the event `id`) for idempotency because `jobId` is the domain key that maps to the job state.
- The event `id` SHOULD be logged for traceability.

---

## 9. Error Handling

### 9.1 Error Model

All operation failures MUST produce a structured error object conforming to the `JobFailed` event schema (`specs/events/job-failed.md` §4.4):

```json
{
  "code": "FILE_NOT_FOUND",
  "message": "Source file '/documents/report.pdf' does not exist.",
  "category": "not-found",
  "retryable": false,
  "details": "Blob container: files, path: documents/report.pdf"
}
```

- `code`: Machine-readable error code from the standard set (§9.2)
- `message`: Human-readable description; MUST NOT contain stack traces or internal details
- `category`: Classification for downstream consumers
- `retryable`: Whether the caller MAY retry the same operation
- `details` (MAY): Technical context for diagnostics; MUST NOT be shown to end users

### 9.2 Standard Error Codes

| Code | Category | Retryable | Trigger |
|------|----------|-----------|---------|
| `FILE_NOT_FOUND` | not-found | false | Source file/blob does not exist |
| `FOLDER_NOT_FOUND` | not-found | false | Source folder/container does not exist |
| `PATH_CONFLICT` | conflict | false | Destination already exists |
| `PARTIAL_MOVE_FAILURE` | partial | false | Move copy succeeded but source delete failed |
| `PERMISSION_DENIED` | permission | false | Insufficient Azure Storage permissions |
| `INVALID_PARAMETERS` | validation | false | Parameters failed validation or unknown `jobType` |
| `STORAGE_UNAVAILABLE` | infrastructure | true | Azure Storage unreachable after retries |
| `SQL_WRITE_FAILED` | infrastructure | true | SQL persistence failed after retries |
| `REDIS_WRITE_FAILED` | infrastructure | true | Redis state update failed after retries |
| `OPERATION_TIMEOUT` | infrastructure | true | Operation exceeded configured timeout |
| `UNKNOWN_ERROR` | unknown | false | Unclassified exception |

### 9.3 Error Mapping

Operation handlers MUST catch exceptions from the Azure Storage SDK and map them to the appropriate error code:

| SDK Exception / Status | Error Code |
|------------------------|------------|
| `BlobNotFoundException` / HTTP 404 | `FILE_NOT_FOUND` |
| `ContainerNotFoundException` / HTTP 404 | `FOLDER_NOT_FOUND` |
| HTTP 409 Conflict | `PATH_CONFLICT` |
| HTTP 403 Forbidden | `PERMISSION_DENIED` |
| HTTP 503 / `RequestFailedException` (transient) | `STORAGE_UNAVAILABLE` |
| `TaskCanceledException` / `OperationCanceledException` | `OPERATION_TIMEOUT` |
| Any other exception | `UNKNOWN_ERROR` |

### 9.4 Retry Strategy

Workers use Polly for transient infrastructure failures. The retry policy applies to `IJobsService` calls (Redis) and Azure SQL writes — NOT to the file operation itself.

**Policy**:

| Setting | Value |
|---------|-------|
| Strategy | Exponential backoff with jitter |
| Max retries | 3 |
| Initial delay | 500ms |
| Max delay | 8s |
| Jitter | ±25% |

**Scope**:

| Operation | Retry? | Rationale |
|-----------|--------|-----------|
| `IJobsService.UpdateStateAsync()` | YES | Transient Redis failures |
| `IJobsService.GetJobAsync()` | YES | Transient Redis failures |
| Azure SQL writes | YES | Transient SQL failures |
| `IEventGridPublisher.SendEventAsync()` | YES | Transient network failures |
| File operation (Storage SDK) | NO | File operations are not idempotent for all types (e.g., delete) |

**Exhaustion behavior**: If all retries are exhausted for a Redis state update, the worker MUST:

1. Record the error to Azure SQL (direct write, bypassing Redis)
2. Publish a `JobFailed` event with the appropriate infrastructure error code
3. Return successfully from the function (to prevent Event Grid retries for an unrecoverable failure)

### 9.5 Unhandled Exceptions

Any exception not caught by operation handlers or retry logic MUST be caught by a top-level handler that:

1. Logs the full exception at `Error` level with `correlationId` and `jobId`
2. Attempts to transition the job to `Failed` with code `UNKNOWN_ERROR`
3. Attempts to publish a `JobFailed` event
4. Returns successfully from the function

If the state transition or event publish also fails, the worker MUST log the secondary failure and return. The job will remain in its current state; Redis TTL will eventually expire orphaned records.

---

## 10. Observability

### 10.1 Correlation ID Propagation

Every log entry, state update, and published event MUST include the `correlationId` from the incoming `JobCreated` event. The `correlationId` MUST be set as a logging scope property at the start of each invocation so all log entries within that invocation include it automatically.

### 10.2 Structured Logging

All logging MUST use `ILogger` with semantic message templates (not string interpolation).

**Required log points**:

| Level | When | Template (example) |
|-------|------|---------------------|
| `Information` | Event received | `"Processing {JobType} job {JobId} from event {EventId}"` |
| `Information` | State transition | `"Job {JobId} transitioned to {NewState}"` |
| `Information` | Operation completed | `"Job {JobId} completed in {DurationMs}ms"` |
| `Information` | Duplicate detected | `"Job {JobId} already in {CurrentState}, skipping"` |
| `Warning` | Invalid event | `"Invalid event received: {ValidationError}"` |
| `Warning` | Job not found | `"Job {JobId} not found, skipping"` |
| `Error` | Operation failed | `"Job {JobId} failed with {ErrorCode}: {ErrorMessage}"` |
| `Error` | Infrastructure failure | `"Failed to {Operation} for job {JobId}: {ExceptionMessage}"` |
| `Error` | Event publish failure | `"Failed to publish {EventType} for job {JobId}"` |

### 10.3 Duration Metrics

The worker MUST record the total processing duration (from event receipt to completion/failure) and include it in:

- The `duration` field of `JobCompleted` and `JobFailed` events (ISO 8601 duration format, e.g., `PT45S`)
- A structured log property `DurationMs` (milliseconds as long)

### 10.4 OpenTelemetry Integration

Workers SHOULD integrate with .NET Aspire ServiceDefaults for OpenTelemetry export. Activity/span context SHOULD propagate from the incoming event to all outbound calls (Storage, SQL, Event Grid).

---

## 11. Testing Expectations

All scenarios below MUST be covered by automated tests per `constitution.md` §10.2.

### 11.1 Happy Path

| # | Scenario | Verification |
|---|----------|-------------|
| 1 | Valid `move` event processed | State transitions: Submitted → Processing → Completed; SQL result written; `JobStarted` + `JobCompleted` published |
| 2 | Valid `create` event processed | Same state flow; blob created with correct content |
| 3 | Valid `upload` event processed | Same state flow; staging blob copied to destination |
| 4 | Valid `delete` event processed | Same state flow; blob deleted |

### 11.2 Idempotency

| # | Scenario | Verification |
|---|----------|-------------|
| 5 | Same event delivered twice | Second invocation detects `Processing`/`Completed` state and returns without re-executing |
| 6 | Event for completed job | Worker logs and returns successfully; no state change |
| 7 | Event for failed job | Worker logs and returns successfully; no state change |
| 8 | Event for unknown job (expired TTL) | Worker logs warning and returns successfully |

### 11.3 Validation

| # | Scenario | Verification |
|---|----------|-------------|
| 9 | Malformed event (missing `jobId`) | Logged at Warning, function returns successfully |
| 10 | Unknown `jobType` | Logged at Warning, function returns successfully |
| 11 | Unknown `eventType` | Logged at Warning, function returns successfully |
| 12 | Missing `parameters` | Logged at Warning, function returns successfully |

### 11.4 Operation Errors

| # | Scenario | Verification |
|---|----------|-------------|
| 13 | Move: source file not found | State → Failed; error code `FILE_NOT_FOUND`; `JobFailed` published |
| 14 | Move: destination already exists | State → Failed; error code `PATH_CONFLICT`; `JobFailed` published |
| 15 | Create: path already exists | State → Failed; error code `PATH_CONFLICT`; `JobFailed` published |
| 16 | Upload: staging blob not found | State → Failed; error code `FILE_NOT_FOUND`; `JobFailed` published |
| 17 | Delete: file not found | State → Failed; error code `FILE_NOT_FOUND`; `JobFailed` published |
| 18 | Any operation: permission denied | State → Failed; error code `PERMISSION_DENIED`; `JobFailed` published |
| 19 | Any operation: storage unavailable | State → Failed; error code `STORAGE_UNAVAILABLE`; `JobFailed` published |

### 11.5 Infrastructure Errors

| # | Scenario | Verification |
|---|----------|-------------|
| 20 | Redis unavailable during state transition | Polly retries exhausted → error to SQL → `JobFailed` with `REDIS_WRITE_FAILED` |
| 21 | SQL write fails during result persist | `JobFailed` with `SQL_WRITE_FAILED` |
| 22 | Event Grid publish fails for `JobStarted` | Logged at Error; processing continues |
| 23 | Event Grid publish fails for `JobCompleted` | Logged at Error; job state is Completed in Redis/SQL |
| 24 | Unhandled exception in operation handler | Top-level catch → `UNKNOWN_ERROR` → `JobFailed` |

### 11.6 Observability

| # | Scenario | Verification |
|---|----------|-------------|
| 25 | Correlation ID propagated | All log entries and published events contain the `correlationId` from the incoming event |
| 26 | Duration recorded | `JobCompleted`/`JobFailed` events include `duration`; logs include `DurationMs` |

---

## 12. Deployment

### 12.1 Hosting Model

| Setting | Value |
|---------|-------|
| Runtime | Azure Functions v4, .NET 10 Isolated Worker |
| Plan | Consumption Plan |
| OS | Linux |
| Trigger | Event Grid trigger (Event Grid subscription on custom topic) |
| Scale | Auto-scale per Event Grid event volume (Consumption Plan managed) |
| Timeout | Default (10 minutes on Consumption Plan) |

### 12.2 Project Components

The workers project MUST include the following conceptual components.
Directory structure and filenames are implementation details and are
NOT prescribed by this specification (per constitution §2.3):

- An Event Grid trigger entry point for receiving `JobCreated` events
- An event validation component
- An idempotency guard component
- An operation dispatcher that routes by `jobType`
- Individual operation handlers for each supported file operation
- Host configuration and dependency injection setup
- Resilience pipeline configuration (Polly)

### 12.3 Integration with .NET Aspire

Workers SHOULD be orchestrated via the Aspire AppHost for local development, enabling:

- Automatic service discovery for Redis, SQL, and Event Grid emulator
- Dashboard observability (traces, logs, metrics)
- Unified startup of all system components

---

## 13. Configuration

### 13.1 Required Settings

| Setting | Description | Source |
|---------|-------------|--------|
| `EventGrid:TopicEndpoint` | Event Grid custom topic endpoint URL | App Settings / Key Vault |
| `EventGrid:TopicKey` | Event Grid access key | Key Vault |
| `ConnectionStrings:Redis` | Redis Cache connection string | App Settings / Key Vault |
| `ConnectionStrings:SqlDatabase` | Azure SQL connection string | App Settings / Key Vault |
| `ConnectionStrings:StorageAccount` | Azure Storage connection string | App Settings / Key Vault |

### 13.2 Optional Settings

| Setting | Default | Description |
|---------|---------|-------------|
| `Worker:MaxRetries` | `3` | Max Polly retry attempts for transient failures |
| `Worker:InitialRetryDelayMs` | `500` | Initial backoff delay in milliseconds |
| `Worker:MaxRetryDelayMs` | `8000` | Maximum backoff delay in milliseconds |
| `Worker:OperationTimeoutSeconds` | `300` | Timeout for individual file operations |

### 13.3 Secret Management

All connection strings and keys MUST be stored in Azure Key Vault or Azure App Configuration with Key Vault references. Secrets MUST NOT appear in source code, configuration files committed to version control, or log output.

---

## 14. Cross-Cutting Concerns

### 14.1 Security

- **Path validation**: Operation handlers MUST NOT trust paths from the event payload without validation. Paths MUST conform to the rules in `file-operations.spec.md` §7.1 (no `..`, no reserved names, allowed characters only). Although the API validates paths before publishing, defense-in-depth requires the worker to validate independently.
- **Blob access scope**: Storage SDK clients MUST be scoped to the designated container(s). Workers MUST NOT access arbitrary containers or storage accounts.
- **No secrets in code**: Per `constitution.md` §6 and §14.1, secrets MUST reside in Key Vault. Local development MAY use `local.settings.json` (git-ignored).
- **No user-controlled code execution**: Parameters from events MUST NOT be used in dynamic code execution, shell commands, or SQL construction.

### 14.2 Performance Assumptions

- File operations are I/O-bound; CPU usage is minimal.
- Azure Storage SDK operations are async and non-blocking.
- Redis round-trip latency: < 5ms (same region).
- Event Grid publish latency: < 100ms (same region).
- SQL write latency: < 50ms (same region, serverless warm).
- Total expected processing time per job: < 30 seconds for typical file sizes (< 100 MB).
- Workers SHOULD use `CancellationToken` propagation to support graceful shutdown.

### 14.3 Nullable Reference Types

Nullable reference types MUST be enabled (`<Nullable>enable</Nullable>`) per `constitution.md` §6.4. All public APIs MUST have XML documentation comments.

### 14.4 Dependency Injection

All dependencies (`IJobsService`, `IEventGridPublisher`, Storage SDK clients, `ILogger<T>`) MUST be injected via constructor injection using the Azure Functions built-in DI container. Workers MUST NOT use static state or service locator patterns.

---

## 15. Cross-References

| Document | Relevance |
|----------|-----------|
| `specs/system.md` | System architecture, component boundaries (§6), workflow (§3), event catalog (§8) |
| `specs/constitution.md` | Implementation rules (§6), event-driven principles (§4), testing (§10) |
| `specs/events/job-created.md` | Consumed event schema and delivery guarantees |
| `specs/events/job-started.md` | Published event schema |
| `specs/events/job-completed.md` | Published event schema and operation-specific results |
| `specs/events/job-failed.md` | Published event schema, error codes, and error object structure |
| `specs/api/file-operations.spec.md` | Path validation rules (§7), upstream behavior |
| `specs/api/jobs-service.spec.md` | `IJobsService` interface contract |
| `specs/infrastructure.md` | Event Grid subscription config, dead-letter policy |
