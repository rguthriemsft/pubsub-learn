# Implementation Plan: Integration Testing

**Branch**: `retro/action-items` | **Date**: 2026-03-13 | **Spec**: `specs/integration-testing/spec.md`
**Input**: Feature specification from `specs/integration-testing/spec.md`

## Summary

Extend the Portal Job System's test coverage from 294 existing tests across four
categories (unit, contract, integration, E2E) to close 11 identified gaps. The
primary gaps are Worker-to-Redis integration, SQL persistence validation, SQL
fallback reads, full-pipeline E2E, event schema contracts, and observability
verification. All new tests run locally using Docker/Testcontainers with no Azure
subscription — extending the proven `IAsyncLifetime` + `RedisContainer` pattern
already used in `tests/integration/JobsService/`. CI pipeline changes add
dedicated integration and E2E stages with Docker support.

## Technical Context

**Language/Version**: C# 14 / .NET 10 (net10.0 TFM)
**Primary Dependencies**:
- ASP.NET Web API + FastEndpoints 8.0.1 (API layer)
- Azure Functions Worker 2.51.0 + EventGrid Extensions 3.4.3 (Worker layer)
- StackExchange.Redis (Redis client)
- Dapper + Microsoft.Data.SqlClient (SQL persistence)
- .NET Aspire 13.1.2 (orchestration, ServiceDefaults, Testcontainers)
- Polly via Microsoft.Extensions.Resilience 10.3.0 (retry policies)

**Storage**:
- Redis (transient job state — Hash per job, `job:{jobId}` key scheme, 24h TTL)
- SQL Server (durable persistence — `[dbo].[Jobs]` table via `infra/sql/init-jobs-table.sql`)

**Testing**:
- xUnit 2.9.3 (test framework, `IAsyncLifetime` for container lifecycle)
- Testcontainers.Redis + Testcontainers.MsSql (both already referenced in JobsService integration .csproj)
- Microsoft.AspNetCore.Mvc.Testing 10.0.3 (`WebApplicationFactory<Program>`)
- NSubstitute 5.3.0 (mocking)
- Playwright (E2E, Chromium, `page.route()` mocking)
- coverlet.collector 6.0.4 (coverage)

**Target Platform**: GitHub Actions (ubuntu-latest, Docker available natively)
**Project Type**: Integration/E2E test suite extension for distributed system
**Performance Goals**: Total new + existing test suite < 5 minutes, max 8 minutes (spec §6.3)
**Constraints**: No Azure subscription, all containers via Docker, spec §5 exclusions apply
**Scale/Scope**: ~50–80 new test cases across 6 new test projects/files

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Constitution Section | Requirement | Status |
|---------------------|-------------|--------|
| §2.3 — No impl details in specs | Spec defines WHAT/WHY, plan provides HOW | ✅ PASS — spec contains acceptance scenarios only; this plan provides implementation guidance as permitted |
| §8.1 — Spec-first workflow | Spec approved before implementation | ✅ PASS — spec.md exists at Draft v2, plan generated from spec |
| §10.5 — Test location | All tests in `tests/` directory tree | ✅ PASS — all new tests placed under `tests/integration/` and `tests/e2e/` |
| §4.5 — Idempotency | Event consumers must be idempotent | ✅ ADDRESSED — spec §4.1 includes idempotency test scenarios |
| §6.4 — Observability | OTel required for all components | ✅ ADDRESSED — spec §4.6 defines observability validation tests |
| §7.6 — Local dev parity | Containerized equivalents via Aspire | ✅ PASS — Testcontainers for Redis/SQL, Aspire.Hosting.Testing for E2E |
| §10.1 — Contract validation | API + event schema contract tests | ✅ ADDRESSED — spec §4.8 defines event schema contract tests |
| §10.2 — Event handler tests | Correct processing, idempotency, malformed events | ✅ ADDRESSED — spec §4.1 + §2.12 |
| §6.5 — Code standards | .NET 10, nullable enabled, XML docs on public API | ✅ WILL ENFORCE — all new test infrastructure classes follow standards |

**Gate result**: PASS — no violations, no justifications needed.

## Project Structure

### Documentation (this feature)

```text
specs/integration-testing/
├── spec.md              # Approved feature specification
├── plan.md              # This file
├── research.md          # Phase 0: Technology decisions and patterns
├── data-model.md        # Phase 1: Test entity model and fixture patterns
├── quickstart.md        # Phase 1: Developer quick-start for running tests
├── analysis.md          # Pre-existing gap analysis
└── README.md            # Pre-existing feature overview
```

### Source Code (repository root)

```text
tests/
├── integration/
│   ├── JobsService/                          # EXISTING — 30 tests, Redis Testcontainers
│   │   ├── PortalJobSystem.JobsService.IntegrationTests.csproj
│   │   ├── CreateJobAsyncIntegrationTests.cs
│   │   ├── GetJobAsyncIntegrationTests.cs
│   │   ├── UpdateStateAsyncIntegrationTests.cs
│   │   ├── TryDeleteAsyncIntegrationTests.cs
│   │   └── FailureHandlingIntegrationTests.cs
│   ├── FileOperations/                       # EXISTING — 10 tests, WebApplicationFactory
│   │   ├── FileOperations.Integration.Tests.csproj
│   │   └── HandlerWorkflowTests.cs
│   ├── Workers/                              # NEW — Worker-to-Redis, error recovery
│   │   ├── PortalJobSystem.Workers.IntegrationTests.csproj
│   │   ├── WorkerRedisIntegrationTests.cs           # §4.1 Worker-to-Redis
│   │   ├── WorkerIdempotencyIntegrationTests.cs     # §4.1 Idempotency with real state
│   │   ├── WorkerSqlPersistenceTests.cs             # §4.2 SQL persistence
│   │   ├── WorkerErrorRecoveryTests.cs              # §4.4 Redis failure, Polly retry
│   │   └── WorkerMalformedEventTests.cs             # §2.12 Malformed events via HTTP
│   ├── SqlFallback/                          # NEW — SQL fallback read path
│   │   ├── PortalJobSystem.SqlFallback.IntegrationTests.csproj
│   │   └── SqlFallbackReadTests.cs                  # §4.2/§4.3 Redis-miss → SQL
│   ├── Api/                                  # NEW — API with real infrastructure
│   │   ├── PortalJobSystem.Api.IntegrationTests.csproj
│   │   ├── ApiRealRedisIntegrationTests.cs          # §4.3 API with real Redis
│   │   ├── ApiSqlFallbackIntegrationTests.cs        # §4.3 Status API SQL fallback
│   │   └── HealthCheckIntegrationTests.cs           # §2.9 Health with real Redis
│   ├── Pipeline/                             # NEW — Full-pipeline E2E
│   │   ├── PortalJobSystem.Pipeline.IntegrationTests.csproj
│   │   └── FullPipelineTests.cs                     # §4.5 Aspire-orchestrated E2E
│   └── Observability/                        # NEW — OTel validation
│       ├── PortalJobSystem.Observability.IntegrationTests.csproj
│       └── TelemetryValidationTests.cs              # §4.6 OTel spans, metrics
├── contract/
│   └── FileOperations/                       # EXISTING — 85 tests
│       ├── FileOperations.Contract.Tests.csproj     # MODIFIED — add event schema tests
│       └── EventSchemaContractTests.cs              # NEW — §4.8 Event schema validation
├── e2e/                                      # EXISTING — 26 Playwright tests
│   ├── playwright.config.ts                         # MODIFIED — add real-backend project
│   ├── fixtures/test-fixtures.ts                    # EXISTING — mock API fixtures
│   └── tests/
│       └── real-backend-smoke.spec.ts               # NEW — §4.7 Playwright with real API
└── unit/                                     # EXISTING — 143 tests (no changes)
```

**Structure Decision**: New test projects follow the existing convention of one project
per component boundary (`tests/integration/{Component}/`). The Workers integration
project is the largest new addition since it covers spec §4.1, §4.2, §4.4, and §2.12.
Event schema contract tests go in the existing contract project since they validate
contracts, not infrastructure integration. Full-pipeline tests get a separate project
due to Aspire.Hosting.Testing dependency.

## Complexity Tracking

No constitution violations requiring justification. All new test projects follow
existing patterns (Testcontainers + IAsyncLifetime, WebApplicationFactory).

---

## Phase 0: Research Findings

### R1: Testcontainers.MsSql Pattern for SQL Server

**Decision**: Use `Testcontainers.MsSql` with `MsSqlContainer` (mcr.microsoft.com/mssql/server:2022-latest)
and apply `infra/sql/init-jobs-table.sql` via container exec after startup.

**Rationale**: The `Testcontainers.MsSql` package is already referenced in the
`PortalJobSystem.JobsService.IntegrationTests.csproj` but not yet used. This follows
the established pattern of `Testcontainers.Redis` where each test class manages its
own container via `IAsyncLifetime`. SQL Server containers accept the production init
script, ensuring schema parity.

**Alternatives considered**:
- SQLite in-memory: Rejected — SQL Server-specific syntax (`sys.databases`, `GO` batches,
  `nvarchar(max)`, `datetimeoffset`) would require translation. Schema parity lost.
- Shared SQL container via xUnit collection fixture: Rejected for initial implementation —
  per-class containers match the existing Redis pattern. Can optimize later if startup
  time is excessive.

### R2: Worker Testability Outside Azure Functions Host

**Decision**: Test Worker pipeline components (EventValidator, IdempotencyGuard,
OperationDispatcher, file operation handlers) by direct class instantiation with
real Redis/SQL dependencies injected. Do not attempt to host the Azure Functions
runtime in tests.

**Rationale**: The Worker project at `backend/workers/` separates concerns cleanly:
`FileOperationFunction.cs` is the Azure Functions entry point, but the actual
processing pipeline (`Pipeline/EventValidator.cs`, `Pipeline/IdempotencyGuard.cs`,
`Pipeline/OperationDispatcher.cs`, `Handlers/*.cs`) uses standard DI. These classes
can be instantiated directly with real `RedisJobRepository` and `SqlJobFallbackReader`
instances connected to Testcontainers. The spec §8.1 constraint notes this dependency:
"Worker Functions being testable outside of the Azure Functions host — either via
direct class instantiation or via Aspire.Hosting.Testing."

**Alternatives considered**:
- Azure Functions Test Toolkit: No official .NET 10 test hosting exists for isolated
  worker model. Would require complex shims.
- Aspire.Hosting.Testing for all Worker tests: Overkill for component-level integration.
  Reserved for full-pipeline E2E (§4.5) where multi-service orchestration is required.

### R3: Event Grid Simulation for Full-Pipeline E2E

**Decision**: For full-pipeline E2E tests (spec §4.5), use direct HTTP POST to the
Worker's function endpoint with EventGrid-shaped payloads. The Worker project's
`FileOperationFunction.cs` accepts `EventGridEvent` via its trigger binding — in
Aspire.Hosting.Testing, the Worker runs as a real process and its HTTP endpoint
can receive events directly.

**Rationale**: Azure Event Grid has no local emulator. The Aspire AppHost already
includes a commented-out `WebhookUrl` configuration for local delivery. For
integration tests, direct HTTP invocation of the Worker function endpoint is
simpler and more deterministic than webhook routing. The spec §4.5 defers the
delivery mechanism: "Event delivery mechanism deferred to implementation."

**Alternatives considered**:
- Aspire WebhookUrl override: Viable but adds latency and failure modes for
  tests that need deterministic timing.
- In-process event simulation: Would bypass the HTTP trigger binding, losing
  coverage of the deserialization path.

### R4: Aspire.Hosting.Testing for Full-Pipeline Tests

**Decision**: Use `Aspire.Hosting.Testing` package to orchestrate the full
API + Worker + Redis + SQL stack for §4.5 full-pipeline tests. This leverages
the existing `AppHost/Program.cs` configuration.

**Rationale**: The Aspire AppHost at `aspire/AppHost/Program.cs` already defines
the complete service topology: Redis, SQL Server, API (port 7031), Workers, and
blob storage. `Aspire.Hosting.Testing` can launch this topology in a test process,
providing real URLs for each service. This matches Constitution §7.6 local dev
parity and avoids reimplementing the orchestration in test code.

**Alternatives considered**:
- Manual Docker Compose: Would duplicate the Aspire AppHost configuration and
  introduce drift risk.
- Individual Testcontainers per service: Too complex for full-pipeline; would
  need manual service discovery and connection wiring.

### R5: In-Memory OTel Exporter for Observability Tests

**Decision**: Use `OpenTelemetry.Exporter.InMemory` to capture traces, metrics,
and logs in test assertions. No containerized infrastructure required.

**Rationale**: Spec §4.6 states "In-memory OTel exporter or test collector.
Does not require containerized infrastructure." The in-memory exporter is the
standard pattern for OTel validation in .NET — it collects `Activity` spans and
metric data points in a `List<T>` that tests can query and assert against.

**Alternatives considered**:
- OTLP test collector container: Overkill — adds container startup time for
  simple telemetry assertions.
- Log parsing: Fragile — coupling to log format rather than structured telemetry.

### R6: Event Schema Contract Test Approach

**Decision**: Add event schema contract tests to the existing
`tests/contract/FileOperations/` project. Tests instantiate the real event
construction code from the API and Worker projects, serialize the events, and
validate field presence, types, and values against the schemas in
`specs/events/*.md`.

**Rationale**: Contract tests belong in the contract project per Constitution §10.1.
The existing 85 contract tests validate HTTP contracts; event schema tests extend
the same category. Event construction code lives in `backend/api/` (JobCreated
events) and `backend/workers/` (JobStarted, JobCompleted, JobFailed events).

**Alternatives considered**:
- JSON Schema validation: Would require maintaining parallel JSON Schema files.
  Direct assertion against spec-defined fields is simpler and spec-authoritative.
- Integration test category: Event schema validation doesn't need infrastructure,
  so it's a contract concern, not an integration concern.

### R7: Playwright Real-Backend Configuration

**Decision**: Add a second Playwright project in `playwright.config.ts` named
`real-backend` that targets the API at its Aspire-managed URL. Keep the existing
`chromium` project with mocked routes unchanged.

**Rationale**: Spec §4.7 specifies "a small set of smoke-level Playwright tests
against real services." The existing Playwright config supports multiple projects.
A separate project allows running mocked tests independently (fast) while
real-backend tests run only when the full stack is available.

**Alternatives considered**:
- Separate Playwright config file: Unnecessary complexity — Playwright's built-in
  project system handles this.
- Replace mocked tests: Spec explicitly keeps both: "Supplement existing mocked-API
  Playwright tests."

### R8: CI Pipeline Integration Test Stage

**Decision**: Add a dedicated `integration-tests` job to `.github/workflows/ci.yml`
that runs after `build-and-test`. This job runs `dotnet test` filtered to integration
test projects. Testcontainers manages Docker containers automatically — no manual
service container setup needed. The existing `build-and-test` job already filters
OUT integration tests (`FullyQualifiedName!~Integration`).

**Rationale**: Integration tests require Docker and take longer than unit/contract
tests. A separate CI job provides clear failure attribution, allows parallel
execution with other jobs, and enables the optional/required split for
full-pipeline tests per spec §6.2.

**Alternatives considered**:
- Merge into existing `build-and-test`: Would slow the fast-feedback loop for
  unit test failures.
- Docker Compose service containers: Testcontainers is already the project standard
  and manages lifecycle automatically.

---

## Phase 1: Design

### 1.1 Test Infrastructure Entities

The following shared infrastructure components are needed across multiple test projects:

#### SqlContainerFixture (shared pattern — replicated per project)

Each test project that needs SQL Server creates its own `MsSqlContainer` following
the established Redis pattern:

```
Container: mcr.microsoft.com/mssql/server:2022-latest
Init: Execute infra/sql/init-jobs-table.sql after container start
Lifecycle: IAsyncLifetime per test class
Connection: SqlConnection from container connection string
```

#### RedisContainerFixture (existing pattern — extended)

Already proven in `tests/integration/JobsService/`. Worker integration tests
reuse the same pattern:

```
Container: redis:7-alpine via RedisBuilder
Lifecycle: IAsyncLifetime per test class
Connection: IConnectionMultiplexer from container connection string
Repository: RedisJobRepository(multiplexer, options)
```

#### WebApplicationFactory with Real Infrastructure

Extends the existing pattern in `tests/integration/FileOperations/` but replaces
NSubstitute mocks with real Testcontainers:

```
Factory: WebApplicationFactory<Program>
Override: ConfigureTestServices replaces IJobsService registration
         with real Redis/SQL-backed instance pointing to Testcontainers
Container: RedisContainer + MsSqlContainer managed by test class
```

### 1.2 Test Entity Model

| Entity | Fields | Source |
|--------|--------|--------|
| JobRecord | JobId, JobType, State, Parameters, CorrelationId, CreatedAt, UpdatedAt, CompletedAt, FailedAt, Result, Error, Source | `shared/JobsService/Models/` |
| JobState | Submitted, Processing, Completed, Failed | `shared/JobsService/Models/JobState.cs` |
| EventGridEvent | Id, EventType, Subject, EventTime, DataVersion, Data | Azure.Messaging.EventGrid SDK |
| JobCreatedData | jobId, jobType, source, submittedAt, submittedBy, parameters, correlationId | `specs/events/job-created.md` |
| JobStartedData | jobId, jobType, source, startedAt, workerInstance, correlationId | `specs/events/job-started.md` |
| JobCompletedData | jobId, jobType, source, completedAt, duration, result, correlationId | `specs/events/job-completed.md` |
| JobFailedData | jobId, jobType, source, failedAt, duration, error, correlationId | `specs/events/job-failed.md` |
| OperationError | code, message, category, retryable, details | `specs/events/job-failed.md` |

### 1.3 State Transitions Under Test

```
Test creates job in Redis → Assert state = Submitted
Test invokes Worker pipeline → Assert state transitions to Processing
Test completes operation → Assert state = Completed + SQL record exists
Test fails operation → Assert state = Failed + SQL error record exists
Test sends duplicate event → Assert state unchanged (idempotency)
Test stops Redis mid-operation → Assert Polly retry + SQL fallback + JobFailed event
```

---

## Phase 2: Implementation Phases

### Phase 2.0: Shared Test Infrastructure

**Dependencies**: None (foundational)

**Deliverables**:
1. SQL container initialization helper — reusable method to start `MsSqlContainer`,
   apply `init-jobs-table.sql`, and return a connection string.
2. Test data builders — factory methods for creating `EventGridEvent` payloads
   with valid and invalid field combinations.
3. InternalsVisibleTo — ensure Worker project exposes pipeline classes to the
   new integration test project.

**Acceptance**: Helper methods compile and are importable by test projects.

---

### Phase 2.1: Event Schema Contract Tests (spec §4.8)

**Dependencies**: Phase 2.0
**Priority**: HIGH (Constitution §10.1 mandate)
**Project**: `tests/contract/FileOperations/`

**Deliverables**:
1. `EventSchemaContractTests.cs` — validates all four event types:
   - JobCreated event contains required fields: `id`, `eventType`, `subject`,
     `eventTime`, `dataVersion` (Constitution §4.7)
   - JobCreated.data matches `specs/events/job-created.md` schema
   - JobStarted, JobCompleted, JobFailed events match respective specs
   - `dataVersion` matches spec-declared version (`1.0`)
   - Events with missing required fields fail validation
   - Events with extra unknown fields are tolerated (Constitution §8.3)

**Estimated tests**: 12–16
**Estimated time**: < 5s (no containers)

---

### Phase 2.2: SQL Persistence Tests (spec §4.2)

**Dependencies**: Phase 2.0
**Priority**: HIGH (system spec §6.3, §7.4)
**Project**: `tests/integration/Workers/` (or `tests/integration/SqlFallback/`)

**Deliverables**:
1. `WorkerSqlPersistenceTests.cs`:
   - Completed job writes record to SQL with all fields (JobId, JobType,
     State=Completed, Result, timestamps)
   - Failed job writes error record to SQL with error code and message
   - SQL records are queryable by JobId after write

2. `SqlFallbackReadTests.cs`:
   - SQL fallback reader retrieves completed job by ID
   - SQL fallback reader retrieves failed job with error details
   - SQL fallback reader returns null for unknown JobId
   - End-to-end: create job in Redis → complete in Redis → expire Redis
     key → fallback read returns SQL record

**Estimated tests**: 8–10
**Infrastructure**: `MsSqlContainer` + `RedisContainer`
**Estimated time**: 15–25s

---

### Phase 2.3: Worker-to-Redis Integration Tests (spec §4.1)

**Dependencies**: Phase 2.0
**Priority**: HIGH (Constitution §10.2)
**Project**: `tests/integration/Workers/`

**Deliverables**:
1. `WorkerRedisIntegrationTests.cs`:
   - Worker processes valid JobCreated event → Redis state transitions:
     Submitted → Processing → Completed
   - Worker processes failed operation → Redis state transitions:
     Submitted → Processing → Failed with error details
   - Worker receives event for expired job (not in Redis) → logs warning,
     acknowledges without processing (system spec §6.3)

2. `WorkerIdempotencyIntegrationTests.cs`:
   - Duplicate event delivery → idempotency guard prevents reprocessing,
     Redis state unchanged
   - Duplicate event → SQL record not duplicated

3. `WorkerMalformedEventTests.cs`:
   - Missing required event fields → validation rejects
   - Wrong event type → validation rejects
   - Invalid data version → validation rejects
   - Malformed JSON payload → graceful error handling

**Estimated tests**: 12–16
**Infrastructure**: `RedisContainer` + `MsSqlContainer`
**Estimated time**: 20–30s

---

### Phase 2.4: API with Real Infrastructure Tests (spec §4.3)

**Dependencies**: Phase 2.0
**Priority**: HIGH
**Project**: `tests/integration/Api/`

**Deliverables**:
1. `ApiRealRedisIntegrationTests.cs`:
   - `POST /api/files/move` creates real Redis hash, returns 202 with job ID
   - `GET /api/jobs/{id}/status` reads real Redis state, returns correct record
   - Verify Redis hash fields match expected schema

2. `ApiSqlFallbackIntegrationTests.cs`:
   - `GET /api/jobs/{id}/status` for expired Redis key → SQL fallback → 200
   - `GET /api/jobs/{id}/status` for unknown ID → 404

3. `HealthCheckIntegrationTests.cs`:
   - `/health/redis` returns healthy when Redis container running
   - `/health/redis` returns unhealthy when Redis container stopped

**Estimated tests**: 8–10
**Infrastructure**: `WebApplicationFactory` + `RedisContainer` + `MsSqlContainer`
**Estimated time**: 15–25s

---

### Phase 2.5: Worker Error Recovery Tests (spec §4.4)

**Dependencies**: Phase 2.3 (builds on Worker integration test infrastructure)
**Priority**: MEDIUM
**Project**: `tests/integration/Workers/`

**Deliverables**:
1. `WorkerErrorRecoveryTests.cs`:
   - Redis becomes unavailable mid-processing → Worker retries via Polly
     exponential backoff → retries exhausted → records failure to SQL →
     publishes JobFailed with `REDIS_WRITE_FAILED` error code
   - SQL unavailable during result persistence → Worker handles gracefully,
     logs structured error with correlation ID, job ID, job type, state,
     and component name (Constitution §6.4.5)

**Estimated tests**: 4–6
**Infrastructure**: `RedisContainer` (with stop/pause) + `MsSqlContainer`
**Estimated time**: 15–30s (includes Polly retry delays)

---

### Phase 2.6: Observability Validation Tests (spec §4.6)

**Dependencies**: Phase 2.0
**Priority**: MEDIUM
**Project**: `tests/integration/Observability/`

**Deliverables**:
1. `TelemetryValidationTests.cs`:
   - Job creation emits Activity span with correlation ID tag
   - Worker processing emits duration metric for file operation execution
   - Error conditions produce structured log entries with: job ID, job type,
     state, error code, component name (Constitution §6.4.5)
   - Correlation IDs propagate across API → Worker boundaries in trace context

**Estimated tests**: 6–8
**Infrastructure**: In-memory OTel exporter (`OpenTelemetry.Exporter.InMemory`)
**Estimated time**: < 5s (no containers)

---

### Phase 2.7: Full-Pipeline E2E Tests (spec §4.5)

**Dependencies**: Phase 2.2, Phase 2.3 (requires confidence in component-level tests)
**Priority**: MEDIUM
**Project**: `tests/integration/Pipeline/`

**Deliverables**:
1. `FullPipelineTests.cs`:
   - Submit job via API → verify Redis state = Submitted → deliver event to
     Worker → verify state transitions through Processing to Completed →
     verify SQL persistence → verify Status API returns Completed
   - Submit job that fails → verify pipeline transitions to Failed in both
     Redis and SQL
   - Correlation ID in initial API request propagates through Worker Redis
     updates and SQL records
   - Test fails on timeout rather than hanging indefinitely (spec §4.5)

**Estimated tests**: 4–6
**Infrastructure**: `Aspire.Hosting.Testing` (launches full AppHost topology)
**Estimated time**: 30–60s

---

### Phase 2.8: Extended Playwright E2E Tests (spec §4.7)

**Dependencies**: Phase 2.7 (requires running backend stack)
**Priority**: LOW
**Project**: `tests/e2e/`

**Deliverables**:
1. Updated `playwright.config.ts` with `real-backend` project
2. `real-backend-smoke.spec.ts`:
   - Submit move operation via Portal UI with real API → verify job acceptance
     and status polling returns real state transitions
   - Job History page displays jobs from real backend data

**Estimated tests**: 2–4
**Infrastructure**: Full backend stack (Aspire or manual Docker)
**Estimated time**: 15–30s

---

### Phase 2.9: CI Pipeline Updates (spec §6.2)

**Dependencies**: Phase 2.1–2.6 (tests must exist before CI runs them)
**Priority**: HIGH

**Deliverables**:
1. New `integration-tests` CI job:
   - Runs after `build-and-test`
   - Executes `dotnet test` filtered to integration test projects
   - Docker available natively on ubuntu-latest
   - Testcontainers manages container lifecycle
   - Failed tests block merge to `main`

2. Updated `e2e-tests` CI job:
   - Add `real-backend` Playwright project (optional, runs on main merges)

3. New `pipeline-e2e` CI job (optional):
   - Runs Aspire-orchestrated full-pipeline tests
   - Required on `main` merges, optional on draft PRs (spec §6.2)

4. Test reporting:
   - Surface results in PR checks
   - Enable flaky test detection via retry counts (spec §6.4)

---

## Dependency Graph

```
Phase 2.0: Shared Infrastructure (foundation)
    │
    ├── Phase 2.1: Event Schema Contracts (no infra deps)
    │
    ├── Phase 2.2: SQL Persistence
    │       │
    │       └── Phase 2.7: Full-Pipeline E2E ──→ Phase 2.8: Playwright Real-Backend
    │
    ├── Phase 2.3: Worker-to-Redis
    │       │
    │       ├── Phase 2.5: Error Recovery
    │       │
    │       └── Phase 2.7: Full-Pipeline E2E (also depends on 2.2)
    │
    ├── Phase 2.4: API Real Infrastructure
    │
    └── Phase 2.6: Observability (no infra deps)

Phase 2.9: CI Pipeline (depends on 2.1–2.6 for test existence)
```

## Risk Assessment

| Risk | Impact | Mitigation |
|------|--------|------------|
| SQL Server container startup time (30–45s) | Test suite exceeds 5-min target | Use xUnit collection fixtures to share SQL container across test classes within a project |
| Aspire.Hosting.Testing compatibility with .NET 10 | Full-pipeline tests may not work | Validate compatibility early in Phase 2.0; fallback to manual Testcontainers orchestration |
| Worker Azure Functions hosting in tests | Cannot exercise trigger binding | Phase 2.3 tests pipeline components directly; Phase 2.7 tests via Aspire which runs the real Worker process |
| Redis container pause/stop for error recovery tests | Flaky test behavior | Use deterministic container lifecycle controls; set explicit Polly timeout values in test configuration |
| CI Docker-in-Docker for Testcontainers | GitHub Actions compatibility | Testcontainers works natively on ubuntu-latest; no DinD needed |

## Solution File Changes

The following projects must be added to `PortalJobSystem.slnx`:

```xml
<Folder Name="/tests/integration/Workers/">
  <Project Path="tests/integration/Workers/PortalJobSystem.Workers.IntegrationTests.csproj" />
</Folder>
<Folder Name="/tests/integration/SqlFallback/">
  <Project Path="tests/integration/SqlFallback/PortalJobSystem.SqlFallback.IntegrationTests.csproj" />
</Folder>
<Folder Name="/tests/integration/Api/">
  <Project Path="tests/integration/Api/PortalJobSystem.Api.IntegrationTests.csproj" />
</Folder>
<Folder Name="/tests/integration/Pipeline/">
  <Project Path="tests/integration/Pipeline/PortalJobSystem.Pipeline.IntegrationTests.csproj" />
</Folder>
<Folder Name="/tests/integration/Observability/">
  <Project Path="tests/integration/Observability/PortalJobSystem.Observability.IntegrationTests.csproj" />
</Folder>
```

## Test Count Estimates

| Phase | Category | Est. Tests | Est. Time |
|-------|----------|-----------|-----------|
| 2.1 | Event schema contracts | 12–16 | < 5s |
| 2.2 | SQL persistence + fallback | 8–10 | 15–25s |
| 2.3 | Worker-to-Redis + idempotency + malformed | 12–16 | 20–30s |
| 2.4 | API real infrastructure | 8–10 | 15–25s |
| 2.5 | Worker error recovery | 4–6 | 15–30s |
| 2.6 | Observability validation | 6–8 | < 5s |
| 2.7 | Full-pipeline E2E | 4–6 | 30–60s |
| 2.8 | Playwright real-backend | 2–4 | 15–30s |
| **Total new** | | **56–76** | **~2–3.5 min** |
| **Existing** | | **294** | **~2 min** |
| **Grand total** | | **350–370** | **< 5 min** |

---

## Post-Phase 1 Constitution Re-Check

| Constitution Section | Status After Design |
|---------------------|---------------------|
| §2.3 — No impl details in specs | ✅ PASS — spec unchanged; plan provides implementation guidance |
| §8.1 — Spec-first workflow | ✅ PASS — plan derived from approved spec |
| §10.5 — Test location | ✅ PASS — all new paths under `tests/` |
| §4.5 — Idempotency | ✅ ADDRESSED — Phase 2.3 includes idempotency tests with real Redis |
| §6.4 — Observability | ✅ ADDRESSED — Phase 2.6 validates OTel with in-memory exporter |
| §7.6 — Local dev parity | ✅ PASS — Testcontainers + Aspire.Hosting.Testing |
| §10.1 — Contract validation | ✅ ADDRESSED — Phase 2.1 adds event schema contract tests |
| §10.2 — Event handler tests | ✅ ADDRESSED — Phase 2.3 covers processing, idempotency, malformed events |
| §6.5 — Code standards | ✅ WILL ENFORCE — .NET 10, nullable enabled, XML docs on public test infra |

**Post-design gate result**: PASS — no new violations introduced.
