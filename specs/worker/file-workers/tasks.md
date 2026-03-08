# Tasks: File Workers

**Input**: Design documents from `specs/worker/file-workers/`
**Prerequisites**: plan.md (required), file-workers.spec.md (required)

**Tests**: REQUIRED — spec §11 defines 26 acceptance scenarios, each requiring an automated test (unit or integration).

**Organization**: Tasks are grouped into implementation phases. Tests-first within each phase.

## Format: `[ID] [P?] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- Exact file paths included in every task description

## Spec Scenario Coverage

| Scenario Group | Spec Section | Scenarios | Phase |
|----------------|-------------|-----------|-------|
| Happy Path | §11.1 | 1–4 | Phase 3, 7 |
| Idempotency | §11.2 | 5–8 | Phase 2, 7 |
| Validation | §11.3 | 9–12 | Phase 2, 7 |
| Operation Errors | §11.4 | 13–19 | Phase 3, 7 |
| Infrastructure Errors | §11.5 | 20–24 | Phase 4, 6, 7 |
| Observability | §11.6 | 25–26 | Phase 6, 7 |

---

## Phase 1: Project Scaffold + DI

**Purpose**: Azure Functions project, NuGet packages, folder structure, DI wiring, Aspire integration

- [ ] T001 Create Azure Functions isolated worker project with `dotnet new func --worker-runtime dotnet-isolated -n PortalJobSystem.Workers -o backend/PortalJobSystem.Workers` targeting .NET 10 per spec §3 and ADR-001 | **Prerequisites**: none | **Complexity**: S
- [ ] T002 Add NuGet packages to backend/PortalJobSystem.Workers/PortalJobSystem.Workers.csproj: Microsoft.Azure.Functions.Worker.Extensions.EventGrid, Azure.Messaging.EventGrid, Azure.Storage.Blobs, Microsoft.Extensions.Http.Polly (Polly v8), Microsoft.Data.SqlClient, and project reference to shared/JobsService/ per spec §3 and §4.3 | **Prerequisites**: T001 | **Complexity**: S
- [ ] T003 [P] Create folder structure: backend/PortalJobSystem.Workers/Functions/, backend/PortalJobSystem.Workers/Pipeline/, backend/PortalJobSystem.Workers/Handlers/, backend/PortalJobSystem.Workers/Models/, backend/PortalJobSystem.Workers/Resilience/ per plan.md project structure | **Prerequisites**: T001 | **Complexity**: S
- [ ] T004 [P] Enable nullable reference types and configure project settings in backend/PortalJobSystem.Workers/PortalJobSystem.Workers.csproj: `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>` per constitution §6.5 and spec §14.3 | **Prerequisites**: T001 | **Complexity**: S
- [ ] T005 Configure Program.cs in backend/PortalJobSystem.Workers/Program.cs: register IJobsService (via AddJobsService extension), register IEventGridPublisher, register BlobServiceClient, register IFileOperationHandler implementations (keyed by jobType), register Polly ResiliencePipeline, configure ILogger per spec §14.4 and plan.md research R2/R4 | **Prerequisites**: T002 | **Complexity**: M
- [ ] T006 [P] Create host.json in backend/PortalJobSystem.Workers/host.json with extensions configuration for Event Grid trigger and logging per spec §12.1 | **Prerequisites**: T001 | **Complexity**: S
- [ ] T007 [P] Create local.settings.json in backend/PortalJobSystem.Workers/local.settings.json with placeholder connection strings for Redis, SQL, Storage, and EventGrid per spec §13.1; ensure file is in .gitignore per spec §13.3 | **Prerequisites**: T001 | **Complexity**: S
- [ ] T008 Add PortalJobSystem.Workers project to the solution file PortalJobSystem.slnx and add to Aspire AppHost in aspire/AppHost/Program.cs per spec §12.3 | **Prerequisites**: T005 | **Complexity**: S

**Checkpoint**: Worker project compiles, is registered in Aspire AppHost, DI resolves all dependencies.

---

## Phase 2: Core Processing Pipeline

**Purpose**: Event Grid trigger function, event validation, idempotency check, operation routing

- [ ] T009 Create EventValidator.cs in backend/PortalJobSystem.Workers/Pipeline/ implementing event envelope validation: check eventType equals `PortalJobSystem.Jobs.JobCreated`, dataVersion equals `1.0`, data.jobId is non-empty GUID, data.jobType is one of [move, create, upload, delete], data.correlationId is non-empty GUID, data.parameters is present and non-null per spec §6.1 step 2 | **Prerequisites**: T003 | **Complexity**: M
- [ ] T010 Create IdempotencyGuard.cs in backend/PortalJobSystem.Workers/Pipeline/ implementing idempotency check: call IJobsService.GetJobAsync(jobId), evaluate state — Submitted → proceed, Processing/Completed/Failed → log and skip, not found → log warning and skip per spec §8.1 | **Prerequisites**: T003, T005 | **Complexity**: M
- [ ] T011 Create IFileOperationHandler.cs interface in backend/PortalJobSystem.Workers/Handlers/ with `string JobType { get; }` and `Task<OperationResult> ExecuteAsync(Guid jobId, JsonElement parameters, CancellationToken cancellationToken)` per plan.md research R5 | **Prerequisites**: T003 | **Complexity**: S
- [ ] T012 Create OperationDispatcher.cs in backend/PortalJobSystem.Workers/Pipeline/ that resolves the correct IFileOperationHandler by jobType from DI-injected dictionary; returns null for unrecognized types per spec §6.1 step 6 | **Prerequisites**: T011 | **Complexity**: S
- [ ] T013 Create FileOperationFunction.cs in backend/PortalJobSystem.Workers/Functions/ with Event Grid trigger: receive EventGridEvent, set correlationId logging scope, delegate to EventValidator → IdempotencyGuard → state transition to Processing → publish JobStarted → OperationDispatcher → persist result → state transition to Completed → publish JobCompleted; top-level try/catch for unhandled exceptions per spec §6.1 full pipeline and §9.5 | **Prerequisites**: T009, T010, T012, T005 | **Complexity**: L

**Checkpoint**: Function receives an event, validates, checks idempotency, routes to handler, manages full state lifecycle.

---

## Phase 3: Operation Handlers

**Purpose**: Individual file operation handlers (simulated for learning scope per ADR-003)

- [ ] T014 Create OperationResult.cs in backend/PortalJobSystem.Workers/Models/ as a record with `JsonElement Data` property to hold operation-specific result payload per spec §5.1–§5.4 | **Prerequisites**: T003 | **Complexity**: S
- [ ] T015 Create OperationError.cs in backend/PortalJobSystem.Workers/Models/ as a record with Code, Message, Category, Retryable, Details properties per spec §9.1 | **Prerequisites**: T003 | **Complexity**: S
- [ ] T016 Create ErrorCodes.cs in backend/PortalJobSystem.Workers/Models/ with static string constants for all standard error codes (FILE_NOT_FOUND, FOLDER_NOT_FOUND, PATH_CONFLICT, PERMISSION_DENIED, INVALID_PARAMETERS, STORAGE_UNAVAILABLE, SQL_WRITE_FAILED, REDIS_WRITE_FAILED, OPERATION_TIMEOUT, UNKNOWN_ERROR) per spec §9.2 | **Prerequisites**: T003 | **Complexity**: S
- [ ] T017 Create MoveFileHandler.cs in backend/PortalJobSystem.Workers/Handlers/ implementing IFileOperationHandler for jobType "move": (simulated) log operation details, return OperationResult with destinationPath and bytesProcessed per spec §5.1 and ADR-003 | **Prerequisites**: T011, T014, T015, T016 | **Complexity**: M
- [ ] T018 [P] Create CreateFileHandler.cs in backend/PortalJobSystem.Workers/Handlers/ implementing IFileOperationHandler for jobType "create": (simulated) log operation, return OperationResult with path and bytesWritten per spec §5.2 and ADR-003 | **Prerequisites**: T011, T014, T015, T016 | **Complexity**: M
- [ ] T019 [P] Create UploadFileHandler.cs in backend/PortalJobSystem.Workers/Handlers/ implementing IFileOperationHandler for jobType "upload": (simulated) log operation, return OperationResult with destinationPath and bytesUploaded per spec §5.3 and ADR-003 | **Prerequisites**: T011, T014, T015, T016 | **Complexity**: M
- [ ] T020 [P] Create DeleteFileHandler.cs in backend/PortalJobSystem.Workers/Handlers/ implementing IFileOperationHandler for jobType "delete": (simulated) log operation, return OperationResult with path per spec §5.4 and ADR-003 | **Prerequisites**: T011, T014, T015, T016 | **Complexity**: M

**Checkpoint**: All four handlers respond correctly for simulated operations. Handler dispatch works end-to-end.

---

## Phase 4: State Management + Event Publishing

**Purpose**: Full state transition flow, lifecycle event publishing, Polly retry policy

- [ ] T021 Create ResiliencePolicies.cs in backend/PortalJobSystem.Workers/Resilience/ configuring Polly ResiliencePipeline with exponential backoff + jitter (max 3 retries, 500ms initial, 8s max, ±25% jitter) per spec §9.4 | **Prerequisites**: T002 | **Complexity**: M
- [ ] T022 Implement state transition flow in FileOperationFunction.cs: Submitted → Processing (step 4) with Polly retry wrapping IJobsService.UpdateStateAsync; on retries exhausted → persist error to SQL, publish JobFailed with REDIS_WRITE_FAILED, return per spec §6.1 step 4 and §9.4 exhaustion behavior | **Prerequisites**: T013, T021 | **Complexity**: M
- [ ] T023 Implement JobStarted event publishing in FileOperationFunction.cs (step 5): call IEventGridPublisher.SendEventAsync with JobStarted event data; on failure log at Error but continue processing per spec §6.1 step 5 | **Prerequisites**: T013 | **Complexity**: S
- [ ] T024 Implement JobCompleted event publishing in FileOperationFunction.cs (step 10): call IEventGridPublisher.SendEventAsync with JobCompleted event including duration and operation result; on failure log at Error per spec §6.1 step 10 | **Prerequisites**: T013 | **Complexity**: S
- [ ] T025 Implement JobFailed event publishing in FileOperationFunction.cs (failure path): call IEventGridPublisher.SendEventAsync with JobFailed event including structured error model (code, message, category, retryable, details) and duration; on failure log secondary failure at Error per spec §6.1 failure path and §9.1 | **Prerequisites**: T013, T015, T016 | **Complexity**: M
- [ ] T026 Wire Polly retry around IJobsService.GetJobAsync (idempotency check), IEventGridPublisher.SendEventAsync, and SQL write calls in the function pipeline per spec §9.4 scope table | **Prerequisites**: T021, T013 | **Complexity**: M

**Checkpoint**: Full state transition lifecycle works. Events published at each stage. Polly retries active for transient failures.

---

## Phase 5: SQL Persistence

**Purpose**: Persist operation results and errors to Azure SQL for durable storage

- [ ] T027 Create SQL data access for persisting operation results: write result JSON to the jobs table on successful completion (via IJobsService.UpdateStateAsync stateData parameter) per spec §6.1 step 8 | **Prerequisites**: T013, T005 | **Complexity**: M
- [ ] T028 Create SQL data access for persisting error details: write error JSON on failure (via IJobsService.UpdateStateAsync stateData parameter for Failed transitions); also handle the direct-SQL-write fallback when Redis retries are exhausted per spec §6.1 step 4 exhaustion and §9.4 | **Prerequisites**: T013, T005 | **Complexity**: M
- [ ] T029 Implement error handling for SQL write failures: if SQL persistence fails, log at Error, publish JobFailed with SQL_WRITE_FAILED code per spec §6.1 step 8 failure path and spec §11.5 scenario 21 | **Prerequisites**: T028, T025 | **Complexity**: M

**Checkpoint**: Results and errors persisted durably. SQL write failures handled gracefully.

---

## Phase 6: Error Handling + Observability

**Purpose**: Structured error codes, correlation ID propagation, structured logging, duration metrics

- [ ] T030 Implement Storage SDK exception → error code mapping in a shared ErrorMapper utility class per spec §9.3: BlobNotFoundException → FILE_NOT_FOUND, ContainerNotFoundException → FOLDER_NOT_FOUND, HTTP 409 → PATH_CONFLICT, HTTP 403 → PERMISSION_DENIED, HTTP 503 → STORAGE_UNAVAILABLE, TaskCanceledException → OPERATION_TIMEOUT, any other → UNKNOWN_ERROR | **Prerequisites**: T016 | **Complexity**: M
- [ ] T031 Implement correlation ID propagation: extract correlationId from incoming event data, set as ILogger scope property at start of invocation so all log entries include it; propagate to all published events and state updates per spec §10.1 | **Prerequisites**: T013 | **Complexity**: M
- [ ] T032 Implement structured logging with semantic message templates at all required log points per spec §10.2: event received, state transition, operation completed, duplicate detected, invalid event, job not found, operation failed, infrastructure failure, event publish failure | **Prerequisites**: T013 | **Complexity**: M
- [ ] T033 Implement duration metrics: record Stopwatch from event receipt, include DurationMs in structured logs and ISO 8601 duration in JobCompleted/JobFailed events per spec §10.3 | **Prerequisites**: T024, T025 | **Complexity**: S
- [ ] T034 Implement top-level unhandled exception handler in FileOperationFunction.cs: catch all, log full exception at Error with correlationId/jobId, attempt Failed transition with UNKNOWN_ERROR, attempt JobFailed publish, return successfully per spec §9.5 | **Prerequisites**: T013, T025, T031 | **Complexity**: M

**Checkpoint**: All error codes mapped. Correlation ID flows through all logs/events. Duration tracked. Unhandled exceptions caught.

---

## Phase 7: Tests

**Purpose**: Unit and integration tests covering all 26 spec scenarios

### Unit Tests — Event Validation (spec §11.3)

- [ ] T035 [P] Unit tests for EventValidator in tests/unit/Workers/EventValidatorTests.cs: valid event passes; missing jobId fails (scenario 9); unknown jobType fails (scenario 10); unknown eventType fails (scenario 11); missing parameters fails (scenario 12); invalid dataVersion fails | **Prerequisites**: T009 | **Complexity**: M

### Unit Tests — Idempotency (spec §11.2)

- [ ] T036 [P] Unit tests for IdempotencyGuard in tests/unit/Workers/IdempotencyGuardTests.cs: Submitted state → proceed; Processing state → skip (scenario 5); Completed state → skip (scenario 6); Failed state → skip (scenario 7); job not found → skip with warning (scenario 8) | **Prerequisites**: T010 | **Complexity**: M

### Unit Tests — Operation Handlers (spec §11.1, §11.4)

- [ ] T037 [P] Unit tests for MoveFileHandler in tests/unit/Workers/MoveFileHandlerTests.cs: valid parameters → success result with destinationPath and bytesProcessed (scenario 1); source not found → FILE_NOT_FOUND error (scenario 13); destination exists → PATH_CONFLICT error (scenario 14) | **Prerequisites**: T017 | **Complexity**: M
- [ ] T038 [P] Unit tests for CreateFileHandler in tests/unit/Workers/CreateFileHandlerTests.cs: valid parameters → success result (scenario 2); path exists → PATH_CONFLICT error (scenario 15) | **Prerequisites**: T018 | **Complexity**: M
- [ ] T039 [P] Unit tests for UploadFileHandler in tests/unit/Workers/UploadFileHandlerTests.cs: valid parameters → success result (scenario 3); staging blob not found → FILE_NOT_FOUND error (scenario 16) | **Prerequisites**: T019 | **Complexity**: M
- [ ] T040 [P] Unit tests for DeleteFileHandler in tests/unit/Workers/DeleteFileHandlerTests.cs: valid parameters → success result (scenario 4); file not found → FILE_NOT_FOUND error (scenario 17) | **Prerequisites**: T020 | **Complexity**: M

### Unit Tests — Error Handling (spec §11.4, §11.5)

- [ ] T041 [P] Unit tests for ErrorMapper in tests/unit/Workers/ErrorMappingTests.cs: verify all SDK exception → error code mappings per spec §9.3; verify PERMISSION_DENIED (scenario 18); verify STORAGE_UNAVAILABLE (scenario 19) | **Prerequisites**: T030 | **Complexity**: M

### Unit Tests — State Transitions (spec §11.5)

- [ ] T042 [P] Unit tests for state transition logic in tests/unit/Workers/StateTransitionTests.cs: Submitted → Processing → Completed flow; Submitted → Processing → Failed flow; ConcurrentStateTransitionException handling (concurrent invocations); verify correct stateData passed | **Prerequisites**: T022 | **Complexity**: M

### Integration Tests — Full Pipeline (spec §11.1, §11.5)

- [ ] T043 Integration test for full happy-path pipeline in tests/integration/Workers/FileOperationFunctionTests.cs: construct valid move EventGridEvent → invoke function → verify state transitions (Submitted → Processing → Completed), JobStarted + JobCompleted events published, result persisted; mock IJobsService and IEventGridPublisher per spec §11.1 scenarios 1–4 | **Prerequisites**: T013, T017–T020 | **Complexity**: L
- [ ] T044 [P] Integration test for Redis unavailable in tests/integration/Workers/FileOperationFunctionTests.cs: mock IJobsService.UpdateStateAsync to throw after Polly retries → verify error persisted to SQL, JobFailed published with REDIS_WRITE_FAILED per spec §11.5 scenario 20 | **Prerequisites**: T022, T025 | **Complexity**: M
- [ ] T045 [P] Integration test for EventGrid publish failure in tests/integration/Workers/FileOperationFunctionTests.cs: mock IEventGridPublisher.SendEventAsync to throw for JobStarted → verify processing continues; throw for JobCompleted → verify job state is still Completed per spec §11.5 scenarios 22–23 | **Prerequisites**: T023, T024 | **Complexity**: M
- [ ] T046 [P] Integration test for unhandled exception in tests/integration/Workers/FileOperationFunctionTests.cs: mock handler to throw unexpected exception → verify UNKNOWN_ERROR, JobFailed published, function returns successfully per spec §11.5 scenario 24 | **Prerequisites**: T034 | **Complexity**: M

### Observability Tests (spec §11.6)

- [ ] T047 [P] Unit test for correlation ID propagation in tests/unit/Workers/CorrelationIdTests.cs or inline in FileOperationFunctionTests: verify all log entries and published events include correlationId from incoming event per spec §11.6 scenario 25 | **Prerequisites**: T031 | **Complexity**: S
- [ ] T048 [P] Unit test for duration tracking in tests/unit/Workers/DurationTests.cs or inline: verify JobCompleted/JobFailed events include ISO 8601 duration field and logs include DurationMs per spec §11.6 scenario 26 | **Prerequisites**: T033 | **Complexity**: S

**Checkpoint**: All 26 spec scenarios covered. `dotnet test` passes from repository root.

---

## Phase 8: Configuration + Documentation

**Purpose**: Finalize configuration, documentation, and cross-cutting concerns

- [ ] T049 [P] Add XML documentation comments to all public types in backend/PortalJobSystem.Workers/ per constitution §6.5 and spec §14.3 | **Prerequisites**: all implementation phases | **Complexity**: S
- [ ] T050 [P] Verify no magic strings or numbers remain — all constants reference ErrorCodes, event type strings, configuration keys per constitution §6.5 | **Prerequisites**: all implementation phases | **Complexity**: S
- [ ] T051 Create README.md for the worker project in backend/PortalJobSystem.Workers/README.md covering: purpose, project structure, how to run locally, configuration settings, how to test, architecture decisions per plan.md | **Prerequisites**: all phases | **Complexity**: M
- [ ] T052 Verify Aspire AppHost integration: ensure worker starts alongside API and Redis/SQL in local dev via `dotnet run` from aspire/AppHost per spec §12.3 | **Prerequisites**: T008 | **Complexity**: S
- [ ] T053 Run all tests: `dotnet test` from repository root — verify all 26+ tests pass | **Prerequisites**: all test tasks | **Complexity**: S
- [ ] T054 Review all pipeline steps against spec §6.1 steps 1–10 for completeness; verify error paths against spec §9 | **Prerequisites**: all phases | **Complexity**: S

**Checkpoint**: Documentation complete. All tests pass. Worker integrates with Aspire AppHost.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1 (Scaffold + DI)**: No dependencies — start immediately
- **Phase 2 (Core Pipeline)**: Depends on Phase 1 — BLOCKS all subsequent phases
- **Phase 3 (Operation Handlers)**: Depends on Phase 2 (interface + models)
- **Phase 4 (State + Events)**: Depends on Phase 2 (function skeleton)
- **Phase 5 (SQL Persistence)**: Depends on Phase 2 + Phase 4 (error handling wiring)
- **Phase 6 (Error Handling + Observability)**: Depends on Phase 2 + Phase 4 (events)
- **Phase 7 (Tests)**: Each test group depends on its corresponding implementation phase
- **Phase 8 (Config + Docs)**: Depends on all implementation phases

### Parallel Opportunities

- T003 + T004 + T006 + T007 (folder structure + project config + host.json + local.settings)
- T014 + T015 + T016 (models — all independent files)
- T017 → T018 + T019 + T020 (MoveHandler first to establish pattern, then others in parallel)
- T023 + T024 + T025 (event publishing — independent steps)
- T035–T042 (all unit test files — independent)
- T044 + T045 + T046 (integration failure tests — independent)
- T047 + T048 (observability tests — independent)
- T049 + T050 (polish tasks — independent)

### Within Each Phase

- Models and interfaces before implementations
- Pipeline infrastructure (validator, guard, dispatcher) before the trigger function
- Handler interface before handler implementations
- Resilience policy before wiring into pipeline
- Implementation before tests (but tests written first within each phase if TDD)

---

## Task-to-Scenario Traceability

| Spec Scenario | Description | Test Task(s) | Implementation Task(s) |
|---------------|-------------|-------------|----------------------|
| §11.1 #1 | Valid move event | T037, T043 | T017, T013 |
| §11.1 #2 | Valid create event | T038, T043 | T018, T013 |
| §11.1 #3 | Valid upload event | T039, T043 | T019, T013 |
| §11.1 #4 | Valid delete event | T040, T043 | T020, T013 |
| §11.2 #5 | Duplicate event (Processing) | T036 | T010 |
| §11.2 #6 | Event for completed job | T036 | T010 |
| §11.2 #7 | Event for failed job | T036 | T010 |
| §11.2 #8 | Event for unknown job (expired) | T036 | T010 |
| §11.3 #9 | Missing jobId | T035 | T009 |
| §11.3 #10 | Unknown jobType | T035 | T009 |
| §11.3 #11 | Unknown eventType | T035 | T009 |
| §11.3 #12 | Missing parameters | T035 | T009 |
| §11.4 #13 | Move: source not found | T037 | T017 |
| §11.4 #14 | Move: destination exists | T037 | T017 |
| §11.4 #15 | Create: path exists | T038 | T018 |
| §11.4 #16 | Upload: staging blob not found | T039 | T019 |
| §11.4 #17 | Delete: file not found | T040 | T020 |
| §11.4 #18 | Permission denied | T041 | T030 |
| §11.4 #19 | Storage unavailable | T041 | T030 |
| §11.5 #20 | Redis unavailable | T044 | T022, T026 |
| §11.5 #21 | SQL write fails | T044 | T029 |
| §11.5 #22 | EventGrid publish fails (JobStarted) | T045 | T023 |
| §11.5 #23 | EventGrid publish fails (JobCompleted) | T045 | T024 |
| §11.5 #24 | Unhandled exception | T046 | T034 |
| §11.6 #25 | Correlation ID propagated | T047 | T031 |
| §11.6 #26 | Duration recorded | T048 | T033 |

---

## Implementation Strategy

### MVP First (Phase 1–4 Only)

1. Complete Phase 1: Scaffold + DI
2. Complete Phase 2: Core Pipeline (CRITICAL — blocks all stories)
3. Complete Phase 3: Operation Handlers (simulated)
4. Complete Phase 4: State Management + Event Publishing
5. **STOP and VALIDATE**: Events trigger full pipeline with state transitions and lifecycle events
6. This is a functional worker — all 4 operations route correctly

### Incremental Delivery

1. Scaffold + DI → Worker compiles and registers in Aspire
2. Core Pipeline → Events are received, validated, and routed
3. Operation Handlers → Simulated operations produce results
4. State + Events → Full lifecycle: Submitted → Processing → Completed/Failed with events
5. SQL Persistence → Results/errors written durably
6. Error Handling + Observability → Production-quality error codes, logging, metrics
7. Tests → All 26 scenarios verified
8. Config + Docs → Ready for team review

---

## Notes

- Operation handlers are simulated (log + return mock result) until Azure Storage SDK integration — per ADR-003
- IJobsService is consumed as a NuGet package from shared/JobsService/ — no direct Redis/SQL access
- IEventGridPublisher is the same interface used by the Operation API
- The trigger function is intentionally thin — it delegates to pipeline steps for testability
- Polly retries apply to IJobsService calls, SQL writes, and EventGrid publishes — NOT to file operations (spec §9.4)
- CancellationToken should be propagated through all async calls for graceful shutdown support
- Commit after each completed phase checkpoint
