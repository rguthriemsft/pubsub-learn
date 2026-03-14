# System Specification: Portal Job Processing System

**Status**: Approved
**Created**: 2026-02-28
**Last Updated**: 2026-03-13
**Governs**: All feature, event, and infrastructure specifications

---

## 1. Purpose

The Portal Job Processing System is a file management portal that
exposes operation-specific API endpoints for long-running file
operations — operations that may take seconds to minutes,
exceeding typical synchronous response times — covering move,
create, upload, and delete. Each operation is
processed asynchronously through an event-driven pipeline backed by
Azure Functions. Job state is tracked in Redis and the portal polls
for status updates.

> **Terminology**: Throughout this specification, _file_ is a generic
> term that refers to either a file or a folder unless explicitly
> stated otherwise. Operations such as `move` and `delete` apply
> equally to files and folders.

The system serves as a reference implementation for spec-driven,
event-first development using AI-assisted engineering workflows.

## 2. Actors

| Actor              | Description                                          |
| ------------------ | ---------------------------------------------------- |
| Portal User        | Initiates file operations via the React SPA and      |
|                    | monitors job progress.                                |
| Operation APIs     | HTTP endpoints — one per file operation — that        |
|                    | validate requests, create jobs, and publish events.   |
| Jobs Service       | Shared C# library used by Operation APIs and Worker   |
|                    | Functions to create, read, and update job records     |
|                    | in Redis. Provides SQL read fallback for expired      |
|                    | Redis entries.                                        |
| Event Grid         | Message broker that routes operation events from      |
|                    | API handlers to worker functions.                     |
| Worker Functions   | Event-triggered Azure Functions that execute the      |
|                    | actual file operation and update job status on        |
|                    | completion.                                           |
| Status API         | HTTP endpoint that exposes current job status from    |
|                    | Redis.                                                |
| Redis Cache        | In-memory store for job state, optimized for fast     |
|                    | reads by the portal. Jobs live here from creation     |
|                    | until expiry.                                         |
| SQL Database       | Durable store for completed job records and audit     |
|                    | trail. Historical query requirements are deferred     |
|                    | to a future specification.                            |

## 3. High-Level Workflow

```
1. Portal User initiates a file operation via the React SPA
   (e.g., move, upload, delete).
2. SPA calls the corresponding Operation API endpoint
   (e.g., POST /api/files/move).
3. Operation API handler validates the request.
4. Handler calls the Jobs Service to create a new job.
   Jobs Service assigns a job ID (GUID) and writes initial
   state (Submitted) to Redis.
5. Handler publishes a JobCreated event to Event Grid
   containing the job ID, `jobType`, and parameters.
6. Handler returns 202 Accepted with the job ID.
7. Event Grid delivers the JobCreated event to the
   appropriate Worker Function.
8. Worker Function calls the Jobs Service to update job
   state to Processing in Redis.
9. Worker Function publishes a JobStarted event.
10. Worker Function executes the file operation.
11. On success:
    a. Worker persists the result to SQL.
    b. Worker calls the Jobs Service to update job state
       to Completed in Redis.
    c. Worker publishes a JobCompleted event.
12. On failure:
    a. Worker records the error in SQL.
    b. Worker calls the Jobs Service to update job state
       to Failed in Redis.
    c. Worker publishes a JobFailed event.
13. Portal User polls the Status API for job progress.
14. Status API reads current state from Redis and returns it.
```

### State Machine

A job progresses through exactly these states:

```
Submitted → Processing → Completed
                       → Failed
Submitted → Failed (infrastructure error before processing begins)
```

- `Submitted`: Job created by the Jobs Service; event published.
- `Processing`: Worker has received the event and begun execution.
- `Completed`: Worker finished successfully; result persisted.
- `Failed`: Worker encountered an unrecoverable error.

The `Submitted → Failed` transition covers cases where infrastructure
(Redis, SQL) is unavailable before the worker can begin processing.
No other states or transitions are permitted without a specification
amendment.

### Recovery

If a Worker Function crashes or is terminated after setting a job
to `Processing` but before recording a terminal state, the job
remains in `Processing` in Redis until the TTL expires (§7.4). No
active orphan detection mechanism is defined in the current
specification. Orphan detection and recovery (e.g., timeout-triggered
re-processing or forced failure) MAY be added via specification
amendment.

### Supported Operations

The following file operations are defined. Each has a dedicated API
endpoint and operation-specific parameters. _File_ is a generic term
covering both files and folders (see §1 Terminology note).

| Operation  | Description                                      |
| ---------- | ------------------------------------------------ |
| `move`     | Move a file or folder to a new location.         |
| `create`   | Create a new file with specified content.        |
| `upload`   | Upload a file to a target location.              |
| `delete`   | Delete a file or folder at a specified path.     |

Additional operations MAY be added via specification amendment.

## 4. Architectural Constraints

4.1. **Event-First**: All communication between the API layer and the
processing layer MUST occur through Event Grid events. Direct
invocation between these layers is prohibited.

4.2. **Producer Independence**: Event producers (Operation API
handlers) MUST NOT have knowledge of or dependencies on event
consumers (Worker Functions).

4.3. **Idempotent Processing**: Worker Functions MUST produce the same
observable outcome when processing the same event more than once.
The idempotency key is defined by the feature specification governing
each worker (see constitution §4.5). For file workers, the `jobId`
is the idempotency key because it maps to the domain-level job state.

4.4. **Async-First**: All I/O-bound operations MUST use async/await.
Synchronous blocking calls are prohibited in production code.

4.5. **Stateless Functions**: Azure Functions MUST NOT rely on
in-process state between invocations. All state MUST be externalized
to Redis (transient) or SQL (durable).

4.6. **Loose Coupling**: Each deployable unit (API Functions, Worker
Functions, Portal SPA) MUST be independently deployable without
requiring simultaneous deployment of other units.

4.7. **Contract-First**: API endpoints and event schemas are defined in
specifications before implementation. Code MUST conform to these
contracts.

## 5. Technology Stack

| Layer            | Technology                          | Justification                     |
| ---------------- | ----------------------------------- | --------------------------------- |
| Frontend         | React SPA + Fluent UI React v9       | Interactive portal UI, Microsoft  |
|                  |                                     | design system consistency         |
| Operation APIs   | ASP.NET Web API + FastEndpoints     | Structured endpoints, minimal API |
| Jobs Service     | Shared C# library (NuGet package)   | Job lifecycle management for API  |
|                  |                                     | and Worker layers                 |
| Messaging        | Azure Event Grid (Custom Topic)     | Native Azure event routing        |
| Worker Functions | Azure Functions (EventGrid trigger) | Event-driven serverless compute   |
| Status API       | ASP.NET Web API + FastEndpoints     | Fast reads, co-hosted with APIs   |
| Transient State  | Azure Cache for Redis (Basic C0)    | Low-latency job status reads      |
| Durable Storage  | Azure SQL Database (Serverless)     | Relational persistence, auto-pause|
|                  | Local dev: SQL Server container      | Aspire-managed, parity with Azure |
| Blob Storage     | Azure Storage Account (Standard LRS)| Function app storage and staging  |
|                  |                                     | container for upload operations   |
|                  | Local dev: Azurite emulator          | Aspire-managed, no Azure required |
| Observability    | OpenTelemetry (OTLP)                | Traces, metrics, logs to Aspire   |
|                  |                                     | Dashboard (local) / Azure Monitor |
|                  |                                     | (production)                      |
| Infrastructure   | Bicep                               | Declarative Azure IaC             |
| Language         | C# / .NET 10                        | Long-term support runtime         |
| Dev Tooling      | VS Code, GitHub Copilot             | AI-assisted development           |
| Dev Orchestration| .NET Aspire AppHost                 | Local dev orchestration of 6      |
|                  |                                     | services, service discovery,      |
|                  |                                     | OpenTelemetry dashboard           |
| Testing          | xUnit, Testcontainers, Vitest,      | Unit, integration, contract,      |
|                  | Playwright                          | pipeline-e2e, and browser E2E     |
| CI/CD            | GitHub Actions                      | Automated test pipeline with      |
|                  |                                     | unit, integration, contract,      |
|                  |                                     | pipeline-e2e, and Playwright jobs |
| Methodology      | GitHub Spec Kit + Squad             | Spec-driven multi-agent workflow  |

## 6. Component Boundaries

### 6.1. Operation APIs (ASP.NET Web API — FastEndpoints)

Each file operation has a dedicated HTTP endpoint. All operation
handlers follow the same pattern:

1. Validate the incoming request against the operation contract.
2. Call the Jobs Service to create a job in Redis (`Submitted`).
3. Publish a `JobCreated` event to Event Grid with the operation
   type and parameters.
4. Return 202 Accepted with the job ID.

Operation handlers MUST NOT execute the file operation directly.

| Endpoint                | Method | Operation  |
| ----------------------- | ------ | ---------- |
| `/api/files/move`       | POST   | `move`     |
| `/api/files/create`     | POST   | `create`   |
| `/api/files/upload`     | POST   | `upload`   |
| `/api/files/delete`     | POST   | `delete`   |

### 6.2. Jobs Service (Shared C# Library — NuGet Package)

- Packaged as a shared library consumed by both the Operation API
  project and the Worker Functions project via dependency injection.
- Creates a job record in Redis with state `Submitted`, a unique
  job ID (GUID), `jobType`, timestamps, and parameters.
- Provides methods to read and update job state in Redis (state
  transitions, timestamp updates).
- Provides a fallback read method that queries SQL for completed
  or failed job records when the job ID is not found in Redis.
- MUST NOT publish events or execute file operations.
- Because the API and Worker layers are independently deployable
  (§4.6), the Jobs Service is distributed as a shared NuGet package,
  not an in-process-only dependency.

### 6.3. Worker Functions (Azure Functions — EventGrid Trigger)

- Subscribe to `JobCreated` events.
- Route to the appropriate operation handler based on `jobType`.
- Call the Jobs Service to update job state to `Processing` in Redis.
- Publish a `JobStarted` event to signal processing has begun.
- Execute the file operation (move, create, upload, delete).
- On success: persist result to SQL, call the Jobs Service to update
  Redis state to `Completed`, publish `JobCompleted` event.
- On failure: record error in SQL, call the Jobs Service to update
  Redis state to `Failed`, publish `JobFailed` event.
- MUST be idempotent using `id` for duplicate detection.
- If a `JobCreated` event is received but the job record is not
  found in Redis (e.g., TTL expired or transient failure), the
  Worker MUST log the event at Warning level with the job ID and
  acknowledge it without processing. No state update or event
  is published.
- Workers MUST handle file-not-found and similar operational
  errors as failures — recording a structured error in SQL,
  transitioning Redis state to `Failed`, and publishing a
  `JobFailed` event.
- Azure Functions with EventGrid trigger is the baseline.
  Durable Functions were not used in the current implementation;
  all file operations are single-step. A feature specification
  MUST document the justification if Durable Functions are
  introduced for multi-step operations in the future.

### 6.4. Status API (ASP.NET Web API — FastEndpoints)

- Accepts job status requests (GET by job ID).
- Reads current state from Redis via the Jobs Service.
- If the job ID is not found in Redis, the Jobs Service falls
  back to SQL to retrieve the completed or failed job record.
- If the job ID is not found in either Redis or SQL, returns
  404 Not Found.
- Returns job status, including state, timestamps, and `jobType`.
- MUST NOT write to Redis or SQL.

### 6.5. Portal SPA (React + Fluent UI)

- Provides UI for initiating file operations (move, create, upload,
  delete).
- MUST use Microsoft Fluent UI React v9 (@fluentui/react-components)
  as the component library. All UI elements (buttons, inputs, dialogs,
  data grids, navigation) MUST use Fluent UI components rather than
  custom HTML or third-party UI libraries.
  - Storybook reference: https://storybooks.fluentui.dev/react/
  - GitHub: https://github.com/microsoft/fluentui
- Calls the appropriate Operation API endpoint for each action.
- Polls Status API for job progress.
- Displays job status and notifications to the user.
- MUST adopt the Azure Portal design aesthetic: dark sidebar
  navigation, breadcrumb headers, data grids for tabular content,
  and neutral/cool color palettes using Fluent UI theme tokens.
- MUST NOT communicate directly with Event Grid, Redis, or SQL.
- Polling interval, backoff strategy, maximum attempts, and
  timeout are defined in the Portal UI feature specification.

### 6.6. Event Grid (Custom Topic)

- Routes events between producers and consumers.
- Configured with event subscriptions per consumer.
- Retry policy and dead-letter configuration defined in the
  infrastructure specification.

## 7. Cross-Cutting Concerns

### 7.1. Observability

- All components MUST use OpenTelemetry for structured logging, distributed
  tracing, and metrics collection. The .NET Aspire ServiceDefaults project
  configures OpenTelemetry with OTLP export, making telemetry visible in
  the Aspire Dashboard during local development and routable to Azure
  Monitor / Application Insights in production.
- All Azure Functions MUST emit structured log entries via `ILogger`
  with semantic message templates. OpenTelemetry captures these
  automatically when `AddOpenTelemetry()` is configured on the logging
  pipeline.
- All operations MUST propagate a correlation ID across API calls,
  events, and database writes. The correlation ID defaults to the
  job ID (GUID). Callers MAY supply an external correlation ID via
  the `X-Correlation-ID` HTTP header (GUID v4 format). The
  correlation ID is carried in the `correlationId` field of all
  events and MUST be included as a structured log property in all
  log entries for that job.
- Key operations MUST record duration metrics: job creation
  (API handler), event publication, file operation execution
  (Worker), and status reads (Status API).
- Errors MUST be logged with sufficient context for diagnosis,
  including: correlation ID, job ID, job type, job state, error
  code or exception type, and component name.
- Local development: Aspire Dashboard provides real-time trace
  visualization, log aggregation, and metrics. No additional setup
  required — `AddServiceDefaults()` configures everything.
- Production: OTLP exporter sends telemetry to Azure Monitor.
  Connection string configured via `OTEL_EXPORTER_OTLP_ENDPOINT`.

### 7.2. Error Handling

- API validation errors return 400 Bad Request with a structured
  error response.
- Internal errors return 500 Internal Server Error; error details
  MUST NOT be exposed to callers.
- Worker failures MUST be recorded in SQL and reflected in Redis
  state. The worker MUST NOT throw unhandled exceptions that bypass
  state updates.
- If Redis is unavailable when a Worker attempts to update job
  state, the Worker MUST retry using Polly with exponential
  backoff. If all retries are exhausted, the Worker MUST record
  the error in SQL, publish a `JobFailed` event with error code
  `REDIS_WRITE_FAILED`, and terminate processing. The job's Redis
  state remains in its prior state and expires via TTL.

### 7.3. Security

- API endpoints MUST validate input to prevent injection attacks.
- Connection strings and secrets MUST be stored in Azure Key Vault
  or application settings; they MUST NOT appear in source code or
  Bicep parameter defaults.
- CORS policy on API endpoints MUST restrict origins to the
  portal SPA domain.
- Rate limiting for API endpoints is deferred to the
  infrastructure specification.

### 7.4. Data Retention

- Redis job state is transient. Entries MUST have a configurable
  TTL. The default TTL is 24 hours.
- If the Redis TTL expires before the Portal polls for a job's
  status, the Status API falls back to SQL (§6.4). The job's
  final outcome (completed or failed) remains in SQL; transient
  state (Submitted, Processing) is lost.
- SQL records are durable and MUST NOT be automatically deleted.
  Retention policy to be defined in a future specification if needed.
- Redis is the authoritative source for current job state. SQL
  is the authoritative source for completed job results and
  error records. If Redis state is lost (TTL expiry or failure),
  SQL records are the only remaining source of final job outcomes.

### 7.5. Performance Assumptions

- Expected peak throughput: 10–99 jobs per minute (learning
  project scale).
- No pre-warming or premium scaling is required at this scale.
- No formal latency SLA or availability target is defined for
  this learning project. Performance depends on underlying Azure
  service capabilities at the selected SKU tiers.
- These assumptions justify consumption-tier SKU selections.

### 7.6. Health Checks

- All API services expose health check endpoints via `AddServiceDefaults()`.
- .NET Aspire uses health checks for service readiness during orchestration.
- GitHub Actions CI uses health check endpoints to verify service availability
  before running integration and E2E tests.

### 7.7. Testing Infrastructure

- **Unit tests**: xUnit for .NET, Vitest for React — run without external
  dependencies.
- **Contract tests**: Validate API request/response contracts against specs.
- **Integration tests**: Testcontainers (Redis + SQL Server) provide
  disposable infrastructure. Tests use unique key prefixes for isolation.
- **Pipeline E2E tests**: Full job lifecycle (create → Event Grid → worker →
  status) using Testcontainers and mocked Event Grid.
- **Browser E2E tests**: Playwright tests against the running application
  via Aspire orchestration.
- **CI/CD**: GitHub Actions runs all test categories in parallel jobs.

## 8. Event Catalog

The system produces and consumes the following events. Full schemas
are defined in individual event specifications under `specs/events/`.

| Event Name     | Producer        | Consumer(s)      | Trigger                       |
| -------------- | --------------- | ---------------- | ----------------------------- |
| `JobCreated`   | Operation APIs  | Worker Functions              | Job created for any operation |
| `JobStarted`   | Worker Function | (no active consumer — see note)| Worker began executing job    |
| `JobCompleted` | Worker Function | (no active consumer — see note)| File operation succeeded      |
| `JobFailed`    | Worker Function | (no active consumer — see note)| File operation failed         |

**Note on event consumers**: `JobStarted`, `JobCompleted`, and
`JobFailed` events are published by Worker Functions but have no
active subscribers in the current system design. Status API reads
job state from Redis (updated by Workers via the Jobs Service) and
does not subscribe to events. Portal SPA polls the Status API. These
events exist to support future consumers (e.g., audit logging,
notification services, analytics) and to maintain a complete event
record on the Event Grid topic. Feature specifications MAY define
consumers for these events via specification amendment.

Events MUST conform to the Event Grid event schema with required
metadata fields: `id`, `eventType`, `subject`, `eventTime`, and
`dataVersion` (see Constitution Section 4.7).

## 9. API Surface Summary

Detailed contracts are defined in feature specifications under
`specs/api/`.

### Operation Endpoints

| Endpoint                | Method | Purpose                       | Response     |
| ----------------------- | ------ | ----------------------------- | ------------ |
| `/api/files/move`       | POST   | Move a file or folder         | 202 Accepted |
| `/api/files/create`     | POST   | Create a new file             | 202 Accepted |
| `/api/files/upload`     | POST   | Upload a file                 | 202 Accepted |
| `/api/files/delete`     | POST   | Delete a file or folder       | 202 Accepted |

### Status and Monitoring Endpoints

| Endpoint                  | Method | Purpose                     | Response |
| ------------------------- | ------ | --------------------------- | -------- |
| `/api/jobs/{id}/status`   | GET    | Retrieve current job status | 200 OK / 404 Not Found |
| `/api/jobs`               | GET    | List recent jobs with pagination | 200 OK |
| `/api/files/status`       | GET    | System status including job counts, uptime, environment info | 200 OK |

All operation endpoints return 400 Bad Request for validation
failures and 500 Internal Server Error for infrastructure failures.
Complete error response contracts are defined in the feature
specifications.

## 10. Out of Scope

The following capabilities are explicitly excluded from the current
system specification. Adding any of these requires a specification
amendment.

- User authentication and authorization.
- Push notifications (WebSocket/SignalR) — polling is sufficient
  at learning-project scale and simpler to implement, test, and
  debug.
- Job cancellation.
- Job queuing and prioritization.
- Multi-tenant isolation.
- Horizontal scaling beyond consumption-plan defaults.
- Concurrent file operation conflict detection (e.g., deleting
  a file while a move is in progress on the same path).
- API-layer request deduplication (each valid request creates a
  new job; duplicate detection is the worker layer's responsibility).

## 11. Governing References

| Document                         | Location                            |
| -------------------------------- | ----------------------------------- |
| Engineering Constitution         | `specs/constitution.md`             |
| Infrastructure Specification     | `specs/infra/spec.md`               |
| Integration Testing Spec         | `specs/integration-testing/spec.md` |
| Event: JobCreated                | `specs/events/job-created.md`       |
| Event: JobStarted                | `specs/events/job-started.md`       |
| Event: JobCompleted              | `specs/events/job-completed.md`     |
| Event: JobFailed                 | `specs/events/job-failed.md`        |
| Feature: File Operations API     | `specs/api/file-operations.spec.md` |
| Feature: Job Status API          | `specs/api/job-status.spec.md`      |
| Feature: Jobs Service            | `specs/api/jobs-service.spec.md`    |
| Feature: File Operation Workers  | `specs/worker/file-workers.spec.md` |
| Feature: Portal UI               | `specs/portal/spec.md`              |
| Learning Plan                    | `docs/learning-plan.md`            |
