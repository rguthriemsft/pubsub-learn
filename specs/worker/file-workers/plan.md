# Implementation Plan: File Workers

**Branch**: `features/file-workers` | **Date**: 2025-07-25 | **Spec**: [specs/worker/file-workers.spec.md](../file-workers.spec.md)
**Input**: Feature specification from `specs/worker/file-workers.spec.md`

## Summary

File Workers are Azure Functions (Isolated Worker Model, .NET 10) that subscribe
to `PortalJobSystem.Jobs.JobCreated` events via Event Grid, execute the requested
file operation (`move`, `create`, `upload`, `delete`), manage job state transitions
through the shared `IJobsService`, persist results/errors to Azure SQL, and publish
lifecycle events (`JobStarted`, `JobCompleted`, `JobFailed`) back to Event Grid.

Workers are the **only** component that executes file operations. They bridge the
asynchronous gap between the Operation API (which returns 202 Accepted) and eventual
completion or failure of the underlying storage operation.

The technical approach uses Azure Functions Isolated Worker with Event Grid trigger,
built-in DI for `IJobsService` and `IEventGridPublisher`, Polly for transient
infrastructure retries, and a handler-per-operation dispatch pattern.

## Technical Context

**Language/Version**: C# / .NET 10
**Primary Dependencies**: Azure Functions (Isolated Worker), Azure.Messaging.EventGrid, Azure.Storage.Blobs, Polly, PortalJobSystem.JobsService (shared NuGet)
**Storage**: Azure Storage Account (file operations), Redis + SQL (via IJobsService)
**Testing**: xUnit, unit tests + integration tests
**Target Platform**: Linux container (Azure Functions Consumption Plan)
**Project Type**: azure-functions
**Performance Goals**: < 30 seconds total processing time per job at learning-project scale (10–99 jobs/min per system.md §7.5)
**Constraints**: All I/O async/await; no synchronous blocking; nullable reference types enabled; no direct Redis/SQL access (use IJobsService)
**Scale/Scope**: 4 operation handlers × 1 trigger function; learning project, single environment

## Constitution Check

*GATE: Must pass before implementation begins.*

| # | Rule | Source | Status | Notes |
|---|------|--------|--------|-------|
| 1 | Spec is source of truth for behavior | Constitution §1.1 | ✅ PASS | Spec defines all contracts, pipeline, and error handling |
| 2 | No behavioral change without spec change | Constitution §1.3 | ✅ PASS | Feature spec exists and is complete |
| 3 | Feature spec defines responsibilities, I/O, constraints, acceptance scenarios | Constitution §2.3 | ✅ PASS | Spec §2, §4, §5, §6, §11 cover all |
| 4 | Feature spec MUST NOT contain implementation details | Constitution §2.3 | ✅ PASS | Spec defines contracts and behavior; §12.2 project structure is guidance |
| 5 | All I/O async/await; no synchronous blocking | Constitution §6.1 | ✅ PASS | Spec §14.2 requires async Storage SDK, CancellationToken propagation |
| 6 | Built-in DI; no direct instantiation | Constitution §6.2 | ✅ PASS | Spec §14.4 mandates constructor injection via Azure Functions DI |
| 7 | Retry-safe handlers; idempotent writes | Constitution §6.3 | ✅ PASS | Spec §8 defines idempotency via job state check before processing |
| 8 | Structured logging via ILogger | Constitution §6.4 | ✅ PASS | Spec §10.2 defines semantic message templates |
| 9 | .NET 10, nullable refs, XML docs, no magic strings | Constitution §6.5 | ✅ PASS | Spec §3, §14.3 align |
| 10 | Consumption/serverless SKUs | Constitution §7.1 | ✅ PASS | Spec §12.1 specifies Consumption Plan |
| 11 | Contract tests for all endpoints/scenarios | Constitution §10.1 | ✅ PASS | Spec §11 defines 26 acceptance scenarios requiring automated tests |
| 12 | Agents have bounded responsibility | Constitution §5.1 | ✅ PASS | Workers only execute file operations; no API surface |

**Gate result**: ✅ All gates pass. No violations requiring justification.

## Project Structure

### Documentation (this feature)

```text
specs/worker/file-workers/
├── plan.md              # This file
└── tasks.md             # Implementation tasks
```

### Source Code (repository root)

```text
backend/
  PortalJobSystem.Workers/
    PortalJobSystem.Workers.csproj
    Program.cs                          // Host builder, DI registration
    host.json                           // Function host configuration
    local.settings.json                 // Local dev settings (git-ignored)
    Functions/
      FileOperationFunction.cs          // Event Grid trigger entry point
    Pipeline/
      EventValidator.cs                 // Step 2: validate event envelope
      IdempotencyGuard.cs               // Step 3: check job state
      OperationDispatcher.cs            // Step 6: route to handler
    Handlers/
      IFileOperationHandler.cs          // Handler interface
      MoveFileHandler.cs
      CreateFileHandler.cs
      UploadFileHandler.cs
      DeleteFileHandler.cs
    Models/
      OperationResult.cs                // Success result wrapper
      OperationError.cs                 // Structured error model (§9.1)
      ErrorCodes.cs                     // Standard error code constants (§9.2)
    Resilience/
      ResiliencePolicies.cs             // Polly pipeline configuration (§9.4)
tests/
  unit/
    Workers/
      EventValidatorTests.cs
      IdempotencyGuardTests.cs
      OperationDispatcherTests.cs
      MoveFileHandlerTests.cs
      CreateFileHandlerTests.cs
      UploadFileHandlerTests.cs
      DeleteFileHandlerTests.cs
      ErrorMappingTests.cs
      StateTransitionTests.cs
  integration/
    Workers/
      FileOperationFunctionTests.cs
```

**Structure Decision**: Azure Functions project in `backend/PortalJobSystem.Workers/`.
Tests in `tests/` organized by type per constitution §10.5. The Jobs Service is a
separate shared library consumed via DI — it is NOT part of this project structure.
Pipeline steps (validation, idempotency, dispatch) are extracted into separate classes
for testability.

## Research Notes

### R1: Isolated Worker vs In-Process Model

Azure Functions has two hosting models for .NET:

- **In-process** (deprecated, removed in .NET 9+): Function code runs in the same process as the Functions host.
- **Isolated Worker** (recommended): Function code runs in a separate worker process. This is the only supported model for .NET 10.

Decision: **Isolated Worker** — it is the only option for .NET 10 and provides full control over DI, middleware, and dependencies.

### R2: Event Grid Trigger in Isolated Worker

The `Microsoft.Azure.Functions.Worker.Extensions.EventGrid` package provides the Event Grid trigger binding for isolated worker functions. The function parameter is `EventGridEvent` from the `Azure.Messaging.EventGrid` SDK.

```csharp
[Function("FileOperationFunction")]
public async Task Run(
    [EventGridTrigger] EventGridEvent eventGridEvent,
    CancellationToken cancellationToken)
```

### R3: Local Event Grid Testing Strategy

For local development, Event Grid events can be simulated in several ways:

1. **HTTP endpoint + ngrok/Azurite**: Run the function as an HTTP trigger locally, send test events via curl. This requires a separate "dev" trigger or conditional routing.
2. **Azure Event Grid emulator**: Available in preview; integrates with Aspire.
3. **Unit tests with mock events**: Construct `EventGridEvent` objects in test code and invoke the function directly.
4. **Aspire integration**: Use the Aspire AppHost to wire up an Event Grid emulator or a test publisher.

Decision: For the learning project, **unit tests with mock events** are the primary testing strategy. Integration tests may use the Aspire-hosted Event Grid emulator if available. The function is designed so the `EventGridEvent` is parsed into a domain model early, making the rest of the pipeline testable without the Azure Functions runtime.

### R4: Polly v8 Resilience Pipeline

Polly v8 uses a `ResiliencePipeline` builder pattern:

```csharp
new ResiliencePipelineBuilder()
    .AddRetry(new RetryStrategyOptions
    {
        MaxRetryAttempts = 3,
        Delay = TimeSpan.FromMilliseconds(500),
        MaxDelay = TimeSpan.FromSeconds(8),
        BackoffType = DelayBackoffType.Exponential,
        UseJitter = true
    })
    .Build();
```

The pipeline wraps `IJobsService` calls, SQL writes, and Event Grid publishes — but NOT the file operation itself (spec §9.4).

### R5: Handler Interface Design

Each operation handler implements a common interface:

```csharp
public interface IFileOperationHandler
{
    string JobType { get; }
    Task<OperationResult> ExecuteAsync(
        Guid jobId,
        JsonElement parameters,
        CancellationToken cancellationToken);
}
```

The `OperationDispatcher` resolves handlers by `JobType` from a dictionary keyed on the job type string. Handlers throw `OperationException` (mapped from Storage SDK exceptions) which the pipeline catches and converts to `OperationError`.

### R6: Learning Scope — Simulated Operations

For the initial learning implementation, file operation handlers can simulate the actual storage operations:

- **Move**: Log the operation, return a mock result with `bytesProcessed: 0`
- **Create**: Log the operation, return mock result with `bytesWritten: content.Length`
- **Upload**: Log the operation, return mock result with `bytesUploaded: 0`
- **Delete**: Log the operation, return mock result

This allows the full pipeline (trigger → validate → idempotency → state transitions → events) to be built and tested without requiring an Azure Storage Account. Real Storage SDK integration can be added later.

## Data Model

### Event Data (consumed from JobCreated)

The worker consumes the `JobCreated` event data payload:

```json
{
  "jobId": "550e8400-e29b-41d4-a716-446655440000",
  "jobType": "move",
  "correlationId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "parameters": {
    "sourcePath": "/documents/report.pdf",
    "destinationPath": "/archive/2026/report.pdf"
  },
  "createdAt": "2026-03-04T12:00:00Z"
}
```

### Operation Result (produced on success)

Each handler returns an `OperationResult` containing a `JsonElement` with operation-specific data per spec §5.1–§5.4.

### Operation Error (produced on failure)

Structured error per spec §9.1:

```json
{
  "code": "FILE_NOT_FOUND",
  "message": "Source file '/documents/report.pdf' does not exist.",
  "category": "not-found",
  "retryable": false,
  "details": "Blob container: files, path: documents/report.pdf"
}
```

### State Interactions via IJobsService

| Method | When Called | Purpose |
|--------|------------|---------|
| `GetJobAsync(jobId)` | Step 3 — Idempotency | Read current state to detect duplicates |
| `UpdateStateAsync(jobId, Processing)` | Step 4 | Transition Submitted → Processing |
| `UpdateStateAsync(jobId, Completed, result)` | Step 9 | Transition Processing → Completed with result data |
| `UpdateStateAsync(jobId, Failed, error)` | Failure path | Transition to Failed with error data |

## API Contracts

### Events Consumed

| Event Type | Schema Reference |
|------------|------------------|
| `PortalJobSystem.Jobs.JobCreated` | `specs/events/job-created.md` |

### Events Produced

| Event Type | Condition | Schema Reference |
|------------|-----------|------------------|
| `PortalJobSystem.Jobs.JobStarted` | Worker begins processing | `specs/events/job-started.md` |
| `PortalJobSystem.Jobs.JobCompleted` | File operation succeeds | `specs/events/job-completed.md` |
| `PortalJobSystem.Jobs.JobFailed` | File operation or infrastructure fails | `specs/events/job-failed.md` |

### Service Dependencies Consumed

| Interface | Method | Purpose |
|-----------|--------|---------|
| `IJobsService` | `GetJobAsync` | Idempotency check |
| `IJobsService` | `UpdateStateAsync` | State transitions |
| `IEventGridPublisher` | `SendEventAsync` | Lifecycle event publishing |

## ADRs

### ADR-001: Why Azure Functions Isolated Worker Model

**Context**: Azure Functions supports two hosting models for .NET: in-process and isolated worker.

**Decision**: Use the Isolated Worker Model.

**Rationale**:
1. The in-process model is deprecated and not supported for .NET 9+. Since the project targets .NET 10, isolated worker is the only option.
2. Isolated worker provides full control over the DI container, middleware pipeline, and dependency versions.
3. It allows the worker to reference the same `PortalJobSystem.JobsService` NuGet package version as other components without version conflicts.
4. The isolated model supports custom middleware for cross-cutting concerns (logging scopes, correlation ID propagation).

**Consequences**:
- Slightly more ceremony in `Program.cs` setup (explicit `HostBuilder` configuration).
- `EventGridEvent` comes from `Azure.Messaging.EventGrid` SDK (not the legacy Functions binding model).
- Serialization is controlled by the worker, not the host.

### ADR-002: Local Event Grid Testing Strategy

**Context**: Event Grid triggers require an Event Grid subscription to deliver events. During local development and CI, no real Event Grid infrastructure is available.

**Decision**: Use a layered testing strategy:

1. **Unit tests (primary)**: Construct `EventGridEvent` objects in code and test each pipeline step independently (validator, idempotency guard, dispatcher, handlers).
2. **Integration tests**: Test the full pipeline by invoking the function method directly with constructed events, using mocked `IJobsService` and `IEventGridPublisher`.
3. **Aspire dev loop (optional)**: If the Aspire AppHost provides an Event Grid emulator, wire it up for end-to-end dev testing.

**Rationale**:
- The function is designed to parse the `EventGridEvent` into a domain model immediately, making 95% of the logic testable without the Azure Functions runtime.
- Unit tests are fast, deterministic, and run in CI without Docker dependencies.
- Integration tests validate the full pipeline wiring without requiring Event Grid infrastructure.
- This approach avoids the complexity of running a local Event Grid emulator for the learning project.

**Consequences**:
- The trigger function (`FileOperationFunction.cs`) is intentionally thin — it delegates to the pipeline immediately.
- Pipeline steps accept plain C# objects, not `EventGridEvent`, making them framework-agnostic.
- True end-to-end testing with Event Grid delivery requires a deployed environment or Aspire emulator.

### ADR-003: Simulated File Operations for Learning Scope

**Context**: Real file operations require an Azure Storage Account (or Azurite emulator). Setting up storage infrastructure adds complexity to the initial learning implementation.

**Decision**: Implement operation handlers with simulated (mock) behavior initially. Handlers log what they would do and return synthetic results. Real Azure Storage SDK integration is deferred to a follow-up iteration.

**Rationale**:
- The primary learning goal is the event-driven pipeline: Event Grid → validate → idempotency → state machine → events.
- Simulated handlers allow the full pipeline to be built, tested, and demonstrated without storage infrastructure.
- The handler interface (`IFileOperationHandler`) abstracts the operation execution, making it trivial to swap in real implementations later.

**Consequences**:
- `bytesProcessed`, `bytesWritten`, `bytesUploaded` values will be synthetic (0 or content length).
- No actual blob creation/deletion/movement occurs.
- The handler interface is designed for real implementations from the start — no refactoring needed when adding Storage SDK calls.

## Complexity Tracking

No constitution violations detected. No justifications required.
