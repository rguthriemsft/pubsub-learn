# PortalJobSystem.Workers

Azure Functions isolated worker project that processes file operation jobs via Event Grid events.

## Architecture

```
EventGrid ─▶ FileOperationFunction
                    │
        ┌───────────┼───────────┐
        ▼           ▼           ▼
  EventValidator  Idempotency  OperationDispatcher
                   Guard        │
                          ┌─────┼─────┬─────────┐
                          ▼     ▼     ▼         ▼
                        Move  Create  Upload  Delete
                        Handler       Handler
```

### Processing Pipeline

1. **Validate** — `EventValidator` checks the Event Grid envelope (`eventType`, `dataVersion`) and payload (`jobId`, `jobType`, `correlationId`, `parameters`)
2. **Idempotency** — `IdempotencyGuard` reads job state via `IJobsService`; only processes jobs in `Submitted` state
3. **State → Processing** — Transitions job state with Polly retry; handles concurrent-transition races
4. **Publish JobStarted** — Best-effort Event Grid event (failure doesn't abort)
5. **Dispatch** — `OperationDispatcher` routes to the correct `IFileOperationHandler` by `jobType`
6. **Execute** — Handler runs the file operation (currently simulated per ADR-003)
7. **State → Completed / Failed** — Persists result or error via `IJobsService`
8. **Publish JobCompleted / JobFailed** — Event Grid lifecycle event with duration

### Key Design Decisions

- **Polly v8 resilience** on all infrastructure calls (Redis, SQL, Event Grid) — not on file operations
- **Correlation ID logging scope** on every request for end-to-end tracing
- **OpenTelemetry `ActivitySource`** in `WorkerActivitySource` for custom spans in the Aspire Dashboard
- **Best-effort event publishing** — failures are logged but never abort job processing
- **Simulated handlers** (ADR-003) — handlers log intent and return synthetic results; swap to real Azure Storage calls later

## Project Structure

```
backend/workers/
├── Diagnostics/
│   └── WorkerActivitySource.cs   # Custom OTel ActivitySource
├── Functions/
│   └── FileOperationFunction.cs  # Event Grid trigger + pipeline
├── Handlers/
│   ├── IFileOperationHandler.cs  # Handler interface
│   ├── CreateFileHandler.cs
│   ├── DeleteFileHandler.cs
│   ├── MoveFileHandler.cs
│   └── UploadFileHandler.cs
├── Models/
│   ├── ErrorCodes.cs             # Standard error code constants
│   ├── EventTypes.cs             # Event Grid event type constants
│   ├── OperationError.cs         # Structured error record
│   └── OperationResult.cs        # Successful result record
├── Pipeline/
│   ├── EventValidator.cs         # Envelope + payload validation
│   ├── IdempotencyGuard.cs       # Duplicate delivery protection
│   └── OperationDispatcher.cs    # jobType → handler routing
├── Resilience/
│   └── ResiliencePolicies.cs     # Polly retry pipeline (3 attempts, exponential backoff)
├── Services/
│   ├── IEventGridPublisher.cs    # Event publishing interface
│   └── EventGridPublisher.cs     # Azure SDK implementation
├── Program.cs                    # DI registration + Aspire ServiceDefaults
├── host.json                     # Azure Functions host configuration
└── local.settings.json           # Local development settings
```

## Running Locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Azure Functions Core Tools v4](https://learn.microsoft.com/azure/azure-functions/functions-run-local)
- Docker (for Aspire-managed Redis and SQL Server containers)

### With Aspire (recommended)

From the repo root, run the Aspire AppHost which orchestrates Redis, SQL Server, the API, and this workers project:

```bash
dotnet run --project aspire/AppHost/
```

The Aspire Dashboard (typically at `https://localhost:17220`) shows traces, logs, and metrics from all services.

### Standalone

```bash
cd backend/workers/
func start
```

Requires Redis at `localhost:6379` and SQL Server at the connection string in `local.settings.json`.

### Build

```bash
dotnet build backend/workers/ --nologo -v q
```

### Tests

```bash
dotnet test tests/unit/Workers/ --nologo -v q
```

64 unit tests cover validation, idempotency, dispatching, all four handlers, error mapping, correlation IDs, and duration formatting.

## Observability

- **OpenTelemetry** is configured via Aspire `ServiceDefaults` (traces, metrics, structured logs)
- **Custom spans** from `WorkerActivitySource` — `ProcessJobEvent` (full pipeline) and `Execute.{jobType}` (handler execution)
- **Structured logging** with `{CorrelationId}`, `{JobId}`, `{JobType}`, `{DurationMs}` properties
- **Polly retry events** are observable through the standard .NET resilience telemetry

## Configuration

| Setting | Description | Default |
|---------|-------------|---------|
| `ConnectionStrings:Redis` | Redis connection string | `localhost:6379` |
| `ConnectionStrings:SqlDatabase` | SQL Server connection string | See `local.settings.json` |
| `EventGrid:TopicEndpoint` | Event Grid topic endpoint URI | `https://localhost` |
| `EventGrid:TopicKey` | Event Grid topic access key | `not-configured` |
| `Storage:ConnectionString` | Azure Storage connection string | `UseDevelopmentStorage=true` |
