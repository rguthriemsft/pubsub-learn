# Tasks: Integration Testing

**Input**: Design documents from `specs/integration-testing/`
**Prerequisites**: plan.md ✅, spec.md ✅, research.md ✅, data-model.md ✅, quickstart.md ✅
**Spec**: `specs/integration-testing/spec.md` (Draft v2)
**Plan**: `specs/integration-testing/plan.md` (Branch: `retro/action-items`)
**Date**: 2026-03-13

**Tests**: This feature IS a testing feature — all deliverables are test code and test infrastructure. Every user story phase produces executable test files.

**Organization**: Tasks map to plan phases 2.0–2.9 and spec gap analysis §2.1–§2.12. Each phase is independently testable via `dotnet test` on the target project.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files/projects, no dependencies on incomplete tasks)
- **[Story]**: Which user story this task belongs to (US1–US9, maps to plan phases 2.1–2.9)
- Exact file paths reference the project structure defined in plan.md §Project Structure

## Path Conventions

- **Integration tests**: `tests/integration/{Component}/`
- **Contract tests**: `tests/contract/FileOperations/`
- **E2E tests**: `tests/e2e/`
- **Worker source**: `backend/workers/`
- **Shared library**: `shared/JobsService/`
- **Solution file**: `PortalJobSystem.slnx`
- **CI workflow**: `.github/workflows/ci.yml`
- **SQL schema**: `infra/sql/init-jobs-table.sql`

---

## Phase 1: Setup (Project Creation)

**Purpose**: Create new test project directories, .csproj files, and register them in the solution — plan phase 2.0 deliverable 3 (InternalsVisibleTo) plus project scaffolding.

**Assignees**: Kane (Platform Engineer), Lambert (C# Expert)

- [ ] T001 Create the Workers integration test project directory and .csproj at `tests/integration/Workers/PortalJobSystem.Workers.IntegrationTests.csproj` — target `net10.0`, reference `xunit 2.9.3`, `xunit.runner.visualstudio 3.1.4`, `Microsoft.NET.Test.Sdk 17.14.1`, `coverlet.collector 6.0.4`, `Testcontainers.Redis`, `Testcontainers.MsSql`, `StackExchange.Redis`, `Microsoft.Data.SqlClient`, `NSubstitute 5.3.0`, and project references to `backend/workers/PortalJobSystem.Workers.csproj` and `shared/JobsService/PortalJobSystem.JobsService.csproj`
- [ ] T002 [P] Create the SqlFallback integration test project directory and .csproj at `tests/integration/SqlFallback/PortalJobSystem.SqlFallback.IntegrationTests.csproj` — target `net10.0`, reference `xunit 2.9.3`, `xunit.runner.visualstudio 3.1.4`, `Microsoft.NET.Test.Sdk 17.14.1`, `coverlet.collector 6.0.4`, `Testcontainers.Redis`, `Testcontainers.MsSql`, `StackExchange.Redis`, `Microsoft.Data.SqlClient`, and project reference to `shared/JobsService/PortalJobSystem.JobsService.csproj`
- [ ] T003 [P] Create the Api integration test project directory and .csproj at `tests/integration/Api/PortalJobSystem.Api.IntegrationTests.csproj` — target `net10.0`, reference `xunit 2.9.3`, `xunit.runner.visualstudio 3.1.4`, `Microsoft.NET.Test.Sdk 17.14.1`, `coverlet.collector 6.0.4`, `Testcontainers.Redis`, `Testcontainers.MsSql`, `StackExchange.Redis`, `Microsoft.Data.SqlClient`, `Microsoft.AspNetCore.Mvc.Testing 10.0.3`, and project references to `backend/api/FileOperationsApi.csproj` and `shared/JobsService/PortalJobSystem.JobsService.csproj`
- [ ] T004 [P] Create the Pipeline integration test project directory and .csproj at `tests/integration/Pipeline/PortalJobSystem.Pipeline.IntegrationTests.csproj` — target `net10.0`, reference `xunit 2.9.3`, `xunit.runner.visualstudio 3.1.4`, `Microsoft.NET.Test.Sdk 17.14.1`, `coverlet.collector 6.0.4`, `Aspire.Hosting.Testing`, and project references to `aspire/AppHost/PortalJobSystem.AppHost.csproj`, `shared/JobsService/PortalJobSystem.JobsService.csproj`
- [ ] T005 [P] Create the Observability integration test project directory and .csproj at `tests/integration/Observability/PortalJobSystem.Observability.IntegrationTests.csproj` — target `net10.0`, reference `xunit 2.9.3`, `xunit.runner.visualstudio 3.1.4`, `Microsoft.NET.Test.Sdk 17.14.1`, `coverlet.collector 6.0.4`, `OpenTelemetry.Exporter.InMemory`, and project references to `backend/api/FileOperationsApi.csproj`, `backend/workers/PortalJobSystem.Workers.csproj`, `shared/JobsService/PortalJobSystem.JobsService.csproj`
- [ ] T006 Add all five new test projects to `PortalJobSystem.slnx` under `/tests/integration/{Component}/` folder nodes — Workers, SqlFallback, Api, Pipeline, Observability — matching the existing convention seen for JobsService and FileOperations integration projects

---

## Phase 2: Foundation (Shared Test Infrastructure) — Plan Phase 2.0

**Purpose**: Build reusable test helpers, data builders, and project accessibility required by ALL subsequent phases. MUST complete before any user story work begins.

**⚠️ CRITICAL**: No user story work (Phases 3–11) can begin until this phase is complete.

**Assignees**: Lambert (C# Expert), Kane (Platform Engineer)

- [ ] T007 Add `InternalsVisibleTo` attribute to `backend/workers/PortalJobSystem.Workers.csproj` exposing internals to `PortalJobSystem.Workers.IntegrationTests` — required so integration tests can directly instantiate `Pipeline/EventValidator.cs`, `Pipeline/IdempotencyGuard.cs`, `Pipeline/OperationDispatcher.cs`, and `Handlers/*.cs` classes per research decision R2 (spec §8.1)
- [ ] T008 [P] Create SQL container initialization helper at `tests/integration/Workers/Fixtures/SqlContainerFixture.cs` — implement `IAsyncLifetime`; start `MsSqlContainer` (image: `mcr.microsoft.com/mssql/server:2022-latest`); after container startup, read and execute `infra/sql/init-jobs-table.sql` to create the `portaldb` database and `[dbo].[Jobs]` table; expose `GetConnectionString()` returning a usable `SqlConnection` connection string — per research decision R1 and data-model §3.1
- [ ] T009 [P] Create Redis container fixture helper at `tests/integration/Workers/Fixtures/RedisContainerFixture.cs` — implement `IAsyncLifetime`; start `RedisContainer` (image: `redis:7-alpine`); expose `GetConnectionMultiplexer()` returning `IConnectionMultiplexer` and `CreateRedisJobRepository()` returning a configured `RedisJobRepository` with 24h TTL options — extending the existing pattern from `tests/integration/JobsService/` per research decision R2 and data-model §3.2
- [ ] T010 [P] Create EventGridEvent test data builder at `tests/integration/Workers/Builders/TestEventBuilder.cs` — implement factory methods: `CreateValidJobCreatedEvent(Guid jobId, string jobType, Guid correlationId)` returning valid `EventGridEvent` with all required envelope fields (id, eventType=`PortalJobSystem.Jobs.JobCreated`, subject, eventTime, dataVersion=`1.0`) and data payload matching `specs/events/job-created.md` schema; `CreateJobCreatedEventMissingField(string fieldName)` for each required field; `CreateEventWithWrongType()` returning unrecognized eventType; `CreateEventWithInvalidVersion()` returning dataVersion `2.0`; `CreateMalformedPayload()` returning invalid JSON string — per data-model §3.3 and plan phase 2.0 deliverable 2
- [ ] T011 [P] Create shared SQL container fixture for the SqlFallback project at `tests/integration/SqlFallback/Fixtures/SqlContainerFixture.cs` — same pattern as T008 but in the SqlFallback project; implement `IAsyncLifetime` with `MsSqlContainer` and `infra/sql/init-jobs-table.sql` initialization
- [ ] T012 [P] Create shared fixtures for the Api project at `tests/integration/Api/Fixtures/RealInfraFixture.cs` — implement `IAsyncLifetime`; start both `RedisContainer` and `MsSqlContainer`; expose connection strings; create a `WebApplicationFactory<Program>` override method that replaces DI-registered `IJobsService` (and `RedisJobRepository`/`SqlJobFallbackReader`) with real instances pointing to Testcontainers — per research §R2 and plan §1.1 (WebApplicationFactory with Real Infrastructure)

**Checkpoint**: All new .csproj files compile (`dotnet build`), fixtures are importable, `TestEventBuilder` methods return valid/invalid events.

---

## Phase 3: US1 — Event Schema Contract Tests (Priority: P1, HIGH) 🎯 MVP

**Goal**: Validate all four event types (JobCreated, JobStarted, JobCompleted, JobFailed) conform to `specs/events/*.md` schemas — closing spec gap §2.11 and satisfying Constitution §10.1.

**Plan Phase**: 2.1 | **Spec Section**: §4.8 | **Estimated Tests**: 12–16 | **Est. Time**: < 5s

**Independent Test**: `dotnet test tests/contract/FileOperations/ --filter "FullyQualifiedName~EventSchema"`

**Dependencies**: Phase 2 complete. No infrastructure containers needed (pure contract validation).

**Assignee**: Dallas (API Reviewer)

### Implementation

- [ ] T013 [US1] Create `tests/contract/FileOperations/EventSchemaContractTests.cs` — test class with no container dependencies. Add project references to `backend/api/FileOperationsApi.csproj` and `backend/workers/PortalJobSystem.Workers.csproj` in `tests/contract/FileOperations/FileOperations.Contract.Tests.csproj` if not present. Implement the following test methods per spec §4.8 acceptance scenarios and data-model §2.1–§2.5:
- [ ] T014 [P] [US1] In `EventSchemaContractTests.cs`: test `JobCreated_Event_ContainsAllRequiredEnvelopeFields` — construct a `JobCreated` event using the same code path as `backend/api/` production code; assert envelope fields `id` (non-empty GUID), `eventType` = `PortalJobSystem.Jobs.JobCreated`, `subject` (non-null), `eventTime` (valid ISO 8601), `dataVersion` = `1.0` are present — per Constitution §4.7
- [ ] T015 [P] [US1] In `EventSchemaContractTests.cs`: test `JobCreated_Data_MatchesSpecSchema` — assert data payload contains all required fields from `specs/events/job-created.md`: `jobId` (GUID), `jobType` (string), `source` (string), `submittedAt` (ISO 8601), `submittedBy` (string), `parameters` (object), `correlationId` (GUID) — per data-model §2.2
- [ ] T016 [P] [US1] In `EventSchemaContractTests.cs`: tests for `JobStarted`, `JobCompleted`, `JobFailed` events — construct each using Worker production code paths from `backend/workers/Services/EventGridPublisher.cs`; assert all required envelope and data fields match their respective `specs/events/*.md` schemas — per data-model §2.3, §2.4, §2.5
- [ ] T017 [P] [US1] In `EventSchemaContractTests.cs`: test `Event_DataVersion_MatchesSpecDeclaredVersion` — for all four event types, assert `dataVersion` equals `1.0` as declared in event specifications
- [ ] T018 [P] [US1] In `EventSchemaContractTests.cs`: test `Event_MissingRequiredField_FailsValidation` — for each required field in each event type, construct events with that field null/missing and assert validation rejects them
- [ ] T019 [P] [US1] In `EventSchemaContractTests.cs`: test `Event_UnknownFields_AreTolerated` — construct events with extra unknown fields and assert they pass validation without error — per Constitution §8.3

**Checkpoint**: `dotnet test tests/contract/FileOperations/ --filter "FullyQualifiedName~EventSchema"` passes. All four event types validated against spec schemas. 12–16 new contract tests added to the existing 85.

---

## Phase 4: US2 — Worker-to-Redis Integration Tests (Priority: P1, HIGH)

**Goal**: Validate Worker pipeline components correctly update job state in Redis through the full processing lifecycle — closing spec gap §2.1 and satisfying Constitution §10.2.

**Plan Phase**: 2.3 | **Spec Section**: §4.1 | **Estimated Tests**: 12–16 | **Est. Time**: 20–30s

**Independent Test**: `dotnet test tests/integration/Workers/ --filter "FullyQualifiedName~WorkerRedis or FullyQualifiedName~WorkerIdempotency or FullyQualifiedName~WorkerMalformed"`

**Dependencies**: Phase 2 complete (fixtures and builders).

**Assignee**: Bishop (Worker Engineer)

### Implementation

- [ ] T020 [US2] Create `tests/integration/Workers/WorkerRedisIntegrationTests.cs` — test class implementing `IAsyncLifetime` using `RedisContainerFixture` (T009) and `SqlContainerFixture` (T008). Directly instantiate Worker pipeline components (`EventValidator`, `IdempotencyGuard`, `OperationDispatcher`) with real `RedisJobRepository` and `SqlJobFallbackReader` connected to Testcontainers — per research decision R2. Use `NSubstitute` mock for `IEventGridPublisher` to capture published events. Implement these test methods per spec §4.1 acceptance scenarios:
- [ ] T021 [P] [US2] In `WorkerRedisIntegrationTests.cs`: test `Worker_ValidJobCreatedEvent_TransitionsRedisState_SubmittedToProcessingToCompleted` — pre-seed Redis with a job in `Submitted` state using `RedisJobRepository.CreateAsync()`; invoke the Worker pipeline with a valid `JobCreated` event from `TestEventBuilder`; assert Redis hash at `job:{jobId}` transitions through `Processing` to `Completed`; assert `completedAt` timestamp is set — per system spec §6.3 and data-model §4.1
- [ ] T022 [P] [US2] In `WorkerRedisIntegrationTests.cs`: test `Worker_FailedOperation_TransitionsRedisState_ToFailed` — pre-seed Redis with a `Submitted` job; invoke Worker pipeline with an event that causes a file operation failure (e.g., invalid path); assert Redis hash state = `Failed`, `failedAt` timestamp set, error details present in Redis hash — per data-model §4.2
- [ ] T023 [P] [US2] In `WorkerRedisIntegrationTests.cs`: test `Worker_ExpiredJob_NotInRedis_AcknowledgesWithoutProcessing` — do NOT pre-seed Redis (simulate TTL expiry); invoke Worker pipeline with a `JobCreated` event for a non-existent job ID; assert pipeline logs a warning and completes without error; assert no Redis state written — per system spec §6.3 recovery semantics
- [ ] T024 [US2] Create `tests/integration/Workers/WorkerIdempotencyIntegrationTests.cs` — test class using same fixtures as T020. Implement per spec §4.1 idempotency scenarios and Constitution §4.5:
- [ ] T025 [P] [US2] In `WorkerIdempotencyIntegrationTests.cs`: test `DuplicateEvent_IdempotencyGuardPreventsReprocessing_RedisStateUnchanged` — pre-seed Redis with `Submitted` job; invoke Worker pipeline with valid event; assert state = `Completed`; invoke pipeline again with same event (same `id`); assert Redis state still = `Completed`, `updatedAt` unchanged; assert `IEventGridPublisher` received `JobCompleted` event only once — per data-model §4.4
- [ ] T026 [P] [US2] In `WorkerIdempotencyIntegrationTests.cs`: test `DuplicateEvent_SqlRecordNotDuplicated` — after duplicate event processing, query SQL `[dbo].[Jobs]` by `JobId`; assert exactly one record exists — per spec §4.1 acceptance scenario
- [ ] T027 [US2] Create `tests/integration/Workers/WorkerMalformedEventTests.cs` — test class using same fixtures. Implement per spec §2.12 malformed event handling and Constitution §10.2:
- [ ] T028 [P] [US2] In `WorkerMalformedEventTests.cs`: test `MissingRequiredEventFields_ValidationRejects` — invoke `EventValidator` with events from `TestEventBuilder.CreateJobCreatedEventMissingField()` for each required field; assert validation returns failure result — per data-model §3.3
- [ ] T029 [P] [US2] In `WorkerMalformedEventTests.cs`: test `WrongEventType_ValidationRejects` — invoke `EventValidator` with `TestEventBuilder.CreateEventWithWrongType()`; assert validation rejects with appropriate error
- [ ] T030 [P] [US2] In `WorkerMalformedEventTests.cs`: test `InvalidDataVersion_ValidationRejects` — invoke `EventValidator` with `TestEventBuilder.CreateEventWithInvalidVersion()`; assert validation rejects
- [ ] T031 [P] [US2] In `WorkerMalformedEventTests.cs`: test `MalformedJsonPayload_GracefulErrorHandling` — invoke pipeline with `TestEventBuilder.CreateMalformedPayload()` string; assert deserialization fails gracefully without unhandled exception

**Checkpoint**: `dotnet test tests/integration/Workers/` passes. Worker state transitions, idempotency, and malformed event handling validated against real Redis. 12–16 tests.

---

## Phase 5: US3 — SQL Persistence & Fallback Tests (Priority: P1, HIGH)

**Goal**: Validate that completed/failed jobs persist to SQL correctly and that the SQL fallback read path works when Redis keys expire — closing spec gaps §2.2 and §2.3, satisfying system spec §6.3 and §7.4.

**Plan Phase**: 2.2 | **Spec Section**: §4.2 | **Estimated Tests**: 8–10 | **Est. Time**: 15–25s

**Independent Test**: `dotnet test tests/integration/Workers/ --filter "FullyQualifiedName~SqlPersistence"` and `dotnet test tests/integration/SqlFallback/`

**Dependencies**: Phase 2 complete (SQL and Redis fixtures).

**Assignees**: Lambert (C# Expert), Bishop (Worker Engineer)

### Implementation

- [ ] T032 [US3] Create `tests/integration/Workers/WorkerSqlPersistenceTests.cs` — test class implementing `IAsyncLifetime` using both `SqlContainerFixture` and `RedisContainerFixture`. Directly instantiate Worker pipeline with real `RedisJobRepository` and real `SqlJobFallbackReader`/Dapper-based SQL writer connected to Testcontainers. Implement per spec §4.2 acceptance scenarios:
- [ ] T033 [P] [US3] In `WorkerSqlPersistenceTests.cs`: test `CompletedJob_WritesSqlRecord_WithAllFields` — pre-seed Redis with `Submitted` job; invoke Worker pipeline to completion; query SQL `SELECT * FROM [dbo].[Jobs] WHERE JobId = @id`; assert record exists with `State = 'Completed'`, `JobType`, `Result` (non-null JSON), `CreatedAt`, `UpdatedAt`, `CompletedAt` all populated — per data-model §1.4
- [ ] T034 [P] [US3] In `WorkerSqlPersistenceTests.cs`: test `FailedJob_WritesSqlErrorRecord_WithErrorCodeAndMessage` — pre-seed Redis; invoke Worker with failure-causing event; query SQL; assert record has `State = 'Failed'`, `Error` JSON containing `code`, `message`, `category`, `retryable` fields, `FailedAt` set — per data-model §2.5 and spec §4.2
- [ ] T035 [P] [US3] In `WorkerSqlPersistenceTests.cs`: test `SqlRecord_QueryableByJobId_AfterWrite` — after completed job writes SQL; query by `JobId`; assert single record returned with correct field values matching what was in Redis hash
- [ ] T036 [US3] Create `tests/integration/SqlFallback/SqlFallbackReadTests.cs` — test class implementing `IAsyncLifetime` using both `SqlContainerFixture` (T011) and `RedisContainerFixture`. Instantiate `SqlJobFallbackReader` with real SQL connection. Implement per spec §4.2 SQL fallback scenarios and data-model §4.3:
- [ ] T037 [P] [US3] In `SqlFallbackReadTests.cs`: test `SqlFallbackReader_RetrievesCompletedJob_ById` — directly insert a completed job record into SQL `[dbo].[Jobs]`; call `SqlJobFallbackReader.GetJobAsync(jobId)`; assert returns `JobRecord` with `State = Completed`, `Source = "sql-fallback"`, all fields populated — per system spec §6.4
- [ ] T038 [P] [US3] In `SqlFallbackReadTests.cs`: test `SqlFallbackReader_RetrievesFailedJob_WithErrorDetails` — insert a failed job record with error JSON; call fallback reader; assert error code, message, category, retryable fields are deserialized correctly
- [ ] T039 [P] [US3] In `SqlFallbackReadTests.cs`: test `SqlFallbackReader_ReturnsNull_ForUnknownJobId` — call `SqlJobFallbackReader.GetJobAsync(Guid.NewGuid())`; assert returns null
- [ ] T040 [US3] In `SqlFallbackReadTests.cs`: test `EndToEnd_CreateInRedis_CompleteInRedis_ExpireRedis_FallbackReturnsFromSql` — create job in Redis; complete it (writes SQL record); manually delete Redis key (simulate TTL expiry); call `SqlJobFallbackReader.GetJobAsync(jobId)`; assert returns the completed record with `Source = "sql-fallback"` — per data-model §4.3

**Checkpoint**: `dotnet test tests/integration/Workers/ --filter "FullyQualifiedName~SqlPersistence"` and `dotnet test tests/integration/SqlFallback/` pass. SQL write and fallback read paths validated. 8–10 tests.

---

## Phase 6: US4 — API with Real Infrastructure Tests (Priority: P1, HIGH)

**Goal**: Validate API endpoints against real Redis and SQL containers rather than mocked services, catching serialization, connection, and configuration issues — closing spec gaps §2.3 (API path) and §2.9, satisfying spec §4.3.

**Plan Phase**: 2.4 | **Spec Section**: §4.3 | **Estimated Tests**: 8–10 | **Est. Time**: 15–25s

**Independent Test**: `dotnet test tests/integration/Api/`

**Dependencies**: Phase 2 complete (Api fixture T012).

**Assignee**: Dallas (API Reviewer)

### Implementation

- [ ] T041 [US4] Create `tests/integration/Api/ApiRealRedisIntegrationTests.cs` — test class implementing `IAsyncLifetime` using `RealInfraFixture` (T012). Use `WebApplicationFactory<Program>` with DI overrides to point at real Testcontainers. Use `NSubstitute` mock for `IEventGridPublisher` to prevent actual event publishing. Implement per spec §4.3 acceptance scenarios:
- [ ] T042 [P] [US4] In `ApiRealRedisIntegrationTests.cs`: test `PostFilesMove_CreatesRealRedisHash_Returns202WithJobId` — send `POST /api/files/move` with valid request body via `HttpClient`; assert response is `202 Accepted` with valid `jobId` GUID in response body; verify Redis hash exists at `job:{jobId}` with `state = Submitted`, `jobType = move`, `correlationId` set — per system spec §3 step 4–6
- [ ] T043 [P] [US4] In `ApiRealRedisIntegrationTests.cs`: test `GetJobStatus_ReadsRealRedisState_ReturnsCorrectRecord` — pre-seed Redis with a `Completed` job via `RedisJobRepository`; send `GET /api/jobs/{id}/status`; assert response is `200 OK` with correct `state`, `jobType`, `completedAt` fields — per system spec §6.4
- [ ] T044 [P] [US4] In `ApiRealRedisIntegrationTests.cs`: test `GetJobStatus_RedisHashFields_MatchExpectedSchema` — after `POST /api/files/move`, read Redis hash directly via `StackExchange.Redis`; assert all expected hash fields (`jobId`, `jobType`, `state`, `parameters`, `correlationId`, `createdAt`, `updatedAt`) are present with correct types
- [ ] T045 [US4] Create `tests/integration/Api/ApiSqlFallbackIntegrationTests.cs` — test class using `RealInfraFixture` with both Redis and SQL containers:
- [ ] T046 [P] [US4] In `ApiSqlFallbackIntegrationTests.cs`: test `GetJobStatus_ExpiredRedisKey_FallsBackToSql_Returns200` — insert a completed job record directly into SQL; do NOT seed Redis (simulate TTL expiry); send `GET /api/jobs/{id}/status`; assert response is `200 OK` with correct job data and `source = "sql-fallback"` — per system spec §6.4 and spec §4.3
- [ ] T047 [P] [US4] In `ApiSqlFallbackIntegrationTests.cs`: test `GetJobStatus_UnknownId_NotInRedisOrSql_Returns404` — send `GET /api/jobs/{newGuid}/status` for an ID not in Redis or SQL; assert response is `404 Not Found`
- [ ] T048 [US4] Create `tests/integration/Api/HealthCheckIntegrationTests.cs` — test class using `RealInfraFixture`:
- [ ] T049 [P] [US4] In `HealthCheckIntegrationTests.cs`: test `HealthCheck_RedisRunning_ReturnsHealthy` — with Redis container running; send `GET /health/redis`; assert response is `200 OK` with `"Healthy"` status — per spec §2.9 and plan phase 2.4
- [ ] T050 [P] [US4] In `HealthCheckIntegrationTests.cs`: test `HealthCheck_RedisStopped_ReturnsUnhealthy` — stop the Redis container; send `GET /health/redis`; assert response indicates unhealthy status; restart Redis container for cleanup

**Checkpoint**: `dotnet test tests/integration/Api/` passes. API endpoints validated against real Redis and SQL infrastructure. 8–10 tests.

---

## Phase 7: US5 — Observability Validation Tests (Priority: P2, MEDIUM)

**Goal**: Validate that OpenTelemetry instrumentation emits expected traces, metrics, and structured logs — closing spec gap §2.8 and satisfying Constitution §6.4 (six MUST-level observability requirements).

**Plan Phase**: 2.6 | **Spec Section**: §4.6 | **Estimated Tests**: 6–8 | **Est. Time**: < 5s

**Independent Test**: `dotnet test tests/integration/Observability/`

**Dependencies**: Phase 2 complete. No container infrastructure needed (in-memory OTel exporter).

**Assignee**: Lambert (C# Expert)

### Implementation

- [ ] T051 [US5] Create `tests/integration/Observability/TelemetryValidationTests.cs` — test class that configures `TracerProviderBuilder` and `MeterProviderBuilder` with `OpenTelemetry.Exporter.InMemory` to capture `Activity` spans into a `List<Activity>` and metric data points into a `List<Metric>`. Override OTel configuration to add in-memory exporter alongside default. Reference API's `ApiActivitySource`/`ApiMetrics` and Worker's `Diagnostics/WorkerActivitySource.cs` — per research decision R5:
- [ ] T052 [P] [US5] In `TelemetryValidationTests.cs`: test `JobCreation_EmitsTraceSpan_WithCorrelationIdTag` — invoke API job creation logic (directly or via `WebApplicationFactory`); assert captured `Activity` list contains a span with name matching job creation operation; assert span has tag `correlationId` with valid GUID value — per spec §4.6 and system spec §7.1
- [ ] T053 [P] [US5] In `TelemetryValidationTests.cs`: test `WorkerProcessing_EmitsDurationMetric_ForFileOperation` — invoke Worker pipeline processing with a valid event; assert captured metrics contain a duration measurement for the file operation execution — per spec §4.6 acceptance scenario 2
- [ ] T054 [P] [US5] In `TelemetryValidationTests.cs`: test `ErrorCondition_EmitsStructuredLogEntry_WithRequiredContext` — invoke Worker pipeline with a failure-causing scenario; assert structured log entries contain: `jobId`, `jobType`, `state`, `errorCode`, `componentName` — per Constitution §6.4.5 and spec §4.6 acceptance scenario 3
- [ ] T055 [P] [US5] In `TelemetryValidationTests.cs`: test `CorrelationId_PresentInTraceContext_AcrossServiceBoundaries` — set up an `Activity` context with a known correlation ID; invoke API then Worker pipeline; assert both emit spans sharing the same `TraceId` or containing the same `correlationId` tag — per system spec §7.1 and spec §4.6 acceptance scenario 4

**Checkpoint**: `dotnet test tests/integration/Observability/` passes. OTel spans, metrics, and structured error logging validated. 6–8 tests.

---

## Phase 8: US6 — Worker Error Recovery Tests (Priority: P2, MEDIUM)

**Goal**: Validate Worker behavior when infrastructure becomes unavailable during processing — Redis failure triggers Polly retry then SQL fallback and `JobFailed` event publication — closing spec gap §2.7 and satisfying system spec §7.2.

**Plan Phase**: 2.5 | **Spec Section**: §4.4 | **Estimated Tests**: 4–6 | **Est. Time**: 15–30s

**Independent Test**: `dotnet test tests/integration/Workers/ --filter "FullyQualifiedName~ErrorRecovery"`

**Dependencies**: Phase 4 (US2) — builds on Worker integration test infrastructure and fixtures from `tests/integration/Workers/`.

**Assignee**: Bishop (Worker Engineer)

### Implementation

- [ ] T056 [US6] Create `tests/integration/Workers/WorkerErrorRecoveryTests.cs` — test class implementing `IAsyncLifetime` using `RedisContainerFixture` and `SqlContainerFixture`. Configure Polly retry pipeline from `backend/workers/Resilience/ResiliencePolicies.cs` with shorter timeouts for test speed (e.g., 100ms delays instead of production values). Use `NSubstitute` mock for `IEventGridPublisher` to capture published events. Implement per spec §4.4 acceptance scenarios:
- [ ] T057 [US6] In `WorkerErrorRecoveryTests.cs`: test `RedisUnavailableMidProcessing_PollyRetries_ThenRecordsFailureToSql_PublishesJobFailed` — pre-seed Redis with `Submitted` job; start Worker pipeline processing; stop Redis container mid-operation (after initial state read but before completion write); assert Polly retries are attempted (verify via retry count or timing); assert after retries exhaust, job failure is recorded to SQL with `State = 'Failed'` and `Error.code = 'REDIS_WRITE_FAILED'`; assert `IEventGridPublisher` received `JobFailed` event with error code `REDIS_WRITE_FAILED` — per system spec §7.2 and data-model §4.5
- [ ] T058 [P] [US6] In `WorkerErrorRecoveryTests.cs`: test `SqlUnavailableDuringPersistence_WorkerHandlesGracefully_LogsStructuredError` — pre-seed Redis with `Submitted` job; stop SQL container before Worker attempts SQL write; invoke Worker pipeline; assert Worker handles the SQL failure gracefully (does not crash); assert structured error log contains: `correlationId`, `jobId`, `jobType`, `state`, `componentName` — per Constitution §6.4.5 and spec §4.4 acceptance scenario 2

**Checkpoint**: `dotnet test tests/integration/Workers/ --filter "FullyQualifiedName~ErrorRecovery"` passes. Polly retry and infrastructure failure recovery validated. 4–6 tests.

---

## Phase 9: US7 — Full-Pipeline E2E Tests (Priority: P2, MEDIUM)

**Goal**: Validate the complete job lifecycle from API submission through Worker processing to status polling, using real containerized services orchestrated by Aspire — closing spec gap §2.4 and satisfying system spec §3.

**Plan Phase**: 2.7 | **Spec Section**: §4.5 | **Estimated Tests**: 4–6 | **Est. Time**: 30–60s

**Independent Test**: `dotnet test tests/integration/Pipeline/`

**Dependencies**: Phase 4 (US2 — Worker-to-Redis) and Phase 5 (US3 — SQL Persistence) must be complete to ensure confidence in component-level tests before full-pipeline testing.

**Assignees**: Kane (Platform Engineer), Bishop (Worker Engineer)

### Implementation

- [ ] T059 [US7] Create `tests/integration/Pipeline/FullPipelineTests.cs` — test class using `Aspire.Hosting.Testing` with `DistributedApplicationTestingBuilder` to launch the AppHost topology from `aspire/AppHost/Program.cs`. Configure `WebhookUrl` to enable event delivery from API to Worker per research decision R3. Obtain `HttpClient` instances for API and Worker services from the `DistributedApplication`. Set explicit timeout (e.g., 60s) to ensure tests fail on timeout rather than hang indefinitely — per spec §4.5 and research decision R4:
- [ ] T060 [US7] In `FullPipelineTests.cs`: test `FullPipeline_SubmitJob_VerifyStateTransitions_ThroughCompletion` — send `POST /api/files/move` to API; poll `GET /api/jobs/{id}/status` until state = `Submitted`; deliver event to Worker (via webhook URL or direct HTTP POST); poll until state = `Processing` then `Completed`; verify SQL record exists via direct SQL query; verify final Status API response shows `state = Completed` — per spec §4.5 acceptance scenario 1 and data-model §4.1
- [ ] T061 [P] [US7] In `FullPipelineTests.cs`: test `FullPipeline_FailedJob_TransitionsToFailed_InRedisAndSql` — submit a job that will fail; deliver event to Worker; poll until state = `Failed`; verify both Redis hash and SQL record show `Failed` state with error details — per spec §4.5 acceptance scenario 2
- [ ] T062 [P] [US7] In `FullPipelineTests.cs`: test `FullPipeline_CorrelationId_PropagatesThroughEntirePipeline` — send `POST /api/files/move` with `X-Correlation-ID` header; verify the same correlation ID appears in Redis hash `correlationId` field, SQL record `CorrelationId` column, and Worker-published events — per spec §4.5 acceptance scenario 3 and system spec §7.1
- [ ] T063 [US7] In `FullPipelineTests.cs`: test `FullPipeline_EventDelivery_CompletesWithinTimeout` — submit a job and deliver event; assert the entire pipeline from submission to completion finishes within a configured timeout (e.g., 30s); assert test fails with clear timeout error if exceeded, not an indefinite hang — per spec §4.5 acceptance scenario 4

**Checkpoint**: `dotnet test tests/integration/Pipeline/` passes. Full end-to-end pipeline validated with Aspire-orchestrated real services. 4–6 tests.

---

## Phase 10: US8 — Playwright Real-Backend E2E Tests (Priority: P3, LOW)

**Goal**: Supplement existing mocked-API Playwright tests with smoke tests against a real running backend — closing spec gap §2.10.

**Plan Phase**: 2.8 | **Spec Section**: §4.7 | **Estimated Tests**: 2–4 | **Est. Time**: 15–30s

**Independent Test**: `cd tests/e2e && npx playwright test --project=real-backend`

**Dependencies**: Phase 9 (US7) — requires a running backend stack (Aspire-managed or manual Docker).

**Assignee**: Hudson (Frontend)

### Implementation

- [ ] T064 [US8] Update `tests/e2e/playwright.config.ts` — add a second project named `real-backend` alongside the existing `chromium` project. The `real-backend` project: targets API at Aspire-managed URL (e.g., `http://localhost:7031`); does NOT apply `page.route()` mocking from `fixtures/test-fixtures.ts`; uses a separate test directory or grep pattern to isolate from mocked tests; can be skipped when the full stack is unavailable — per research decision R7
- [ ] T065 [US8] Create `tests/e2e/tests/real-backend-smoke.spec.ts` — smoke test: navigate to the Portal operations page; submit a move operation through the real UI form (source path, destination path); assert the API returns a valid job ID (not a mocked response); poll the job status via the Portal UI (not direct API call); verify status transitions from `Submitted` to at least `Processing` — per spec §4.7 acceptance scenario 1
- [ ] T066 [P] [US8] In `real-backend-smoke.spec.ts`: test `JobHistoryPage_DisplaysRealJobs` — navigate to Job History page; assert the page displays job entries from the real backend; verify at least one job shows a valid state and timestamp — per spec §4.7 acceptance scenario 2

**Checkpoint**: `npx playwright test --project=real-backend` passes with Aspire stack running. 2–4 Playwright smoke tests.

---

## Phase 11: US9 — CI Pipeline Updates (Priority: P1, HIGH)

**Goal**: Add dedicated CI jobs for integration tests, real-backend Playwright, and full-pipeline E2E — satisfying spec §6.2 and §6.4 requirements for pipeline separation, test reporting, and merge blocking.

**Plan Phase**: 2.9 | **Spec Section**: §6.2 | **Dependencies**: Phases 3–7 (US1–US5) must be complete (tests must exist before CI runs them).

**Assignee**: Hicks (DevOps)

### Implementation

- [ ] T067 [US9] Add `integration-tests` job to `.github/workflows/ci.yml` — runs after `build-and-test` job; runs on `ubuntu-latest` (Docker available natively); executes `dotnet test --filter "FullyQualifiedName~Integration"` covering all integration test projects (Workers, SqlFallback, Api, Observability); Testcontainers manages Docker container lifecycle automatically — no manual service container setup; failed tests MUST block merge to `main` — per spec §6.2 and §6.4
- [ ] T068 [P] [US9] Add `e2e-real-backend` job to `.github/workflows/ci.yml` — optional job (not required for PR merge); runs after `build-and-test`; starts the Aspire AppHost to bring up the full stack; runs `npx playwright test --project=real-backend` in `tests/e2e/`; marks as `continue-on-error: true` for draft PRs — per spec §6.2 and plan phase 2.9 deliverable 2
- [ ] T069 [P] [US9] Add `pipeline-e2e` job to `.github/workflows/ci.yml` — runs Aspire-orchestrated full-pipeline tests from `tests/integration/Pipeline/`; required on pushes to `main`, optional on draft PRs per spec §6.2; uses `dotnet test tests/integration/Pipeline/`; set appropriate timeout (10 minutes) to account for container startup + test execution
- [ ] T070 [US9] Add test reporting configuration to all new CI jobs — surface test results in PR checks using `dorny/test-reporter` or equivalent GitHub Action; enable flaky test detection via xUnit retry counts (e.g., `xunit.runner.json` with `"maxRetries": 2`); ensure failed integration tests display clear failure attribution separate from unit test failures — per spec §6.4

**Checkpoint**: CI pipeline runs all new test categories on PR. Integration test failures block merge. Full-pipeline E2E runs on `main` merges. Test results visible in PR checks.

---

## Phase 12: Polish & Cross-Cutting Concerns

**Purpose**: Documentation, validation, and cleanup that spans multiple user stories.

**Assignee**: Parker (Quality Gate)

- [ ] T071 Update `specs/integration-testing/quickstart.md` to reflect actual test commands, container images used, and any deviations from estimated execution times — validate all commands in quickstart actually work
- [ ] T072 [P] Run full test suite (`dotnet test` from repo root) and verify total execution time stays under 5-minute target (8-minute maximum) per spec §6.3 — document actual baseline times for each test category
- [ ] T073 [P] Verify all new test files reside in `tests/` directory tree organized by type (`integration/`, `contract/`, `e2e/`) per Constitution §10.5 — no test files outside `tests/`
- [ ] T074 [P] Verify all new public test infrastructure classes (fixtures, builders) include XML documentation comments per Constitution §6.5 — `SqlContainerFixture`, `RedisContainerFixture`, `TestEventBuilder`, `RealInfraFixture`
- [ ] T075 [P] Verify nullable reference types are enabled in all new .csproj files per Constitution §6.5 — check `<Nullable>enable</Nullable>` is present
- [ ] T076 Run `dotnet build` for the full solution (`PortalJobSystem.slnx`) and verify zero warnings from new test projects
- [ ] T077 Validate spec gap coverage completeness — verify every gap from spec §2.1–§2.12 has at least one corresponding test in the new test suite; document the mapping in a PR description

---

## Dependencies & Execution Order

### Phase Dependencies

```
Phase 1: Setup (project creation) — no dependencies
    │
Phase 2: Foundation (shared infrastructure) — depends on Phase 1
    │
    ├── Phase 3:  US1 — Event Schema Contracts     [P] ─┐
    ├── Phase 4:  US2 — Worker-to-Redis             [P] ─┤
    ├── Phase 5:  US3 — SQL Persistence & Fallback  [P] ─┤
    ├── Phase 6:  US4 — API Real Infrastructure     [P] ─┤
    └── Phase 7:  US5 — Observability               [P] ─┤
                                                         │
    Phase 8:  US6 — Error Recovery ← depends on Phase 4  │
                                                         │
    Phase 9:  US7 — Full-Pipeline E2E ← depends on       │
              Phases 4 (Worker-Redis) + 5 (SQL)           │
                                                         │
    Phase 10: US8 — Playwright Real-Backend ←             │
              depends on Phase 9 (Pipeline)               │
                                                         │
    Phase 11: US9 — CI Pipeline ← depends on ────────────┘
              Phases 3–7 (tests must exist)
                                                         
    Phase 12: Polish ← depends on all above
```

### User Story Dependencies

| Story | Phase | Plan Phase | Can Start After | Independent of |
|-------|-------|------------|-----------------|----------------|
| US1 — Event Schema Contracts | 3 | 2.1 | Foundation (Phase 2) | US2–US9 |
| US2 — Worker-to-Redis | 4 | 2.3 | Foundation (Phase 2) | US1, US3, US4, US5 |
| US3 — SQL Persistence | 5 | 2.2 | Foundation (Phase 2) | US1, US2, US4, US5 |
| US4 — API Real Infra | 6 | 2.4 | Foundation (Phase 2) | US1, US2, US3, US5 |
| US5 — Observability | 7 | 2.6 | Foundation (Phase 2) | US1, US2, US3, US4 |
| US6 — Error Recovery | 8 | 2.5 | US2 (Phase 4) | US1, US3, US4, US5 |
| US7 — Full-Pipeline E2E | 9 | 2.7 | US2 (Phase 4) + US3 (Phase 5) | US1, US4, US5 |
| US8 — Playwright Real-Backend | 10 | 2.8 | US7 (Phase 9) | — |
| US9 — CI Pipeline | 11 | 2.9 | US1–US5 (Phases 3–7) | US8 |

### Within Each User Story

1. Create test file structure first (class, fixtures, `IAsyncLifetime`)
2. Implement test methods (all `[P]` methods within a story can be parallel)
3. Run and validate independently before moving to next story

### Parallel Opportunities

**After Foundation (Phase 2) completes, these 5 stories can run simultaneously:**
- US1 (Event Schema) — Dallas
- US2 (Worker-to-Redis) — Bishop
- US3 (SQL Persistence) — Lambert + Bishop
- US4 (API Real Infra) — Dallas
- US5 (Observability) — Lambert

**After US2 + US3 complete:**
- US6 (Error Recovery) — Bishop
- US7 (Full-Pipeline) — Kane + Bishop

---

## Parallel Example: Foundation Phase

```bash
# All fixture creation tasks can run simultaneously (T008–T012):
Lambert: "SQL container fixture at tests/integration/Workers/Fixtures/SqlContainerFixture.cs"
Lambert: "Redis container fixture at tests/integration/Workers/Fixtures/RedisContainerFixture.cs"
Lambert: "EventGridEvent test data builder at tests/integration/Workers/Builders/TestEventBuilder.cs"
Kane:    "SQL fixture for SqlFallback project at tests/integration/SqlFallback/Fixtures/"
Kane:    "Real infra fixture for Api project at tests/integration/Api/Fixtures/"
```

## Parallel Example: US2 (Worker-to-Redis)

```bash
# After T020 (class creation), all test method tasks can run in parallel:
Bishop: "Worker_ValidJobCreatedEvent_TransitionsRedisState (T021)"
Bishop: "Worker_FailedOperation_TransitionsRedisState (T022)"
Bishop: "Worker_ExpiredJob_NotInRedis (T023)"
Bishop: "DuplicateEvent_IdempotencyGuard (T025)"
```

---

## Implementation Strategy

### MVP First (US1 + US2 + US3 Only)

1. Complete Phase 1: Setup (project scaffolding)
2. Complete Phase 2: Foundation (fixtures, builders)
3. Complete Phase 3: US1 — Event Schema Contracts (12–16 tests)
4. Complete Phase 4: US2 — Worker-to-Redis (12–16 tests)
5. Complete Phase 5: US3 — SQL Persistence (8–10 tests)
6. **STOP and VALIDATE**: Run `dotnet test --filter "FullyQualifiedName~Integration or FullyQualifiedName~EventSchema"` — all HIGH-priority gaps covered
7. Deploy/demo: 32–42 new tests covering the three highest-risk gaps

### Incremental Delivery

1. Setup + Foundation → Infrastructure ready
2. Add US1 (Event Schema) → Constitution §10.1 gap closed → 12–16 tests
3. Add US2 (Worker-to-Redis) → Constitution §10.2 gap closed → +12–16 tests
4. Add US3 (SQL Persistence) → System spec §6.3/§7.4 gaps closed → +8–10 tests
5. Add US4 (API Real Infra) → Spec §4.3 gap closed → +8–10 tests
6. Add US5 (Observability) → Constitution §6.4 gap closed → +6–8 tests
7. Add US6 (Error Recovery) → System spec §7.2 gap closed → +4–6 tests
8. Add US7 (Full-Pipeline) → System spec §3 gap closed → +4–6 tests
9. Add US8 (Playwright) → Spec §4.7 gap closed → +2–4 tests
10. Add US9 (CI Pipeline) → Spec §6.2 satisfied → CI gates active
11. Polish → Quickstart verified, times baselined

### Parallel Team Strategy

With the full squad:

1. **Kane + Lambert** complete Setup + Foundation (Phases 1–2)
2. Once Foundation is done (simultaneously):
   - **Dallas**: US1 (Event Schema) + US4 (API Real Infra)
   - **Bishop**: US2 (Worker-to-Redis) → then US6 (Error Recovery)
   - **Lambert**: US3 (SQL Persistence) + US5 (Observability)
3. After US2 + US3 complete:
   - **Kane + Bishop**: US7 (Full-Pipeline E2E)
4. After US7:
   - **Hudson**: US8 (Playwright Real-Backend)
5. After US1–US5:
   - **Hicks**: US9 (CI Pipeline)
6. **Parker**: Polish phase (validation, quickstart, coverage mapping)

---

## Test Count Summary

| Phase | Story | Category | Est. Tests | Plan Phase |
|-------|-------|----------|-----------|------------|
| 3 | US1 | Event schema contracts | 12–16 | 2.1 |
| 4 | US2 | Worker-to-Redis + idempotency + malformed | 12–16 | 2.3 |
| 5 | US3 | SQL persistence + fallback | 8–10 | 2.2 |
| 6 | US4 | API real infrastructure | 8–10 | 2.4 |
| 7 | US5 | Observability validation | 6–8 | 2.6 |
| 8 | US6 | Worker error recovery | 4–6 | 2.5 |
| 9 | US7 | Full-pipeline E2E | 4–6 | 2.7 |
| 10 | US8 | Playwright real-backend | 2–4 | 2.8 |
| **Total new** | | | **56–76** | |
| **Existing** | | | **294** | |
| **Grand total** | | | **350–370** | |

---

## Notes

- [P] tasks = different files/projects, no dependencies on incomplete tasks
- [US#] label maps task to specific user story for traceability to plan phases
- Each user story is independently testable via `dotnet test` on its project
- Commit after each task or logical group
- Stop at any checkpoint to validate story independently
- All tests run locally with Docker only — no Azure subscription required (Constitution §7.6)
- Spec gap §2.5 (Event Grid trigger reception) is addressed by US7 (Full-Pipeline via Aspire) and US2 (direct Worker pipeline invocation) — per plan research R3
- Spec gap §2.6 (Worker idempotency with real state) is addressed by US2 tasks T025–T026
- Spec gap §2.12 (Malformed events) is addressed by US2 tasks T028–T031
