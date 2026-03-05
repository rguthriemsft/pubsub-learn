# Tasks: Jobs Service

**Input**: Design documents from `specs/api/jobs-service/`
**Prerequisites**: plan.md (required), spec.md (required), research.md, data-model.md, contracts/

**Tests**: REQUIRED — spec §13 defines 16 acceptance scenarios, each requiring an automated unit or integration test.

**Organization**: Tasks are grouped by user story derived from spec acceptance scenarios.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2)
- Exact file paths included in every task description

## User Story Map

| Story | Title | Priority | Spec Scenarios |
|-------|-------|----------|----------------|
| US1 | Job Creation | P1 (MVP) | §13.1, §13.16 |
| US2 | Job Read (Redis + SQL Fallback) | P1 | §13.2, §13.3, §13.4 |
| US3 | State Transitions | P1 | §13.5, §13.6, §13.7 |
| US4 | State Machine Enforcement | P1 | §13.8, §13.9 |
| US5 | Best-Effort Delete | P2 | §13.13, §13.14, §13.15 |
| US6 | Failure Handling | P2 | §13.10, §13.11, §13.12 |

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Class library project, NuGet packages, folder structure

- [ ] T001 Create .NET 10 class library with `dotnet new classlib -n PortalJobSystem.JobsService -o shared/JobsService`
- [ ] T002 Add NuGet packages: StackExchange.Redis, Dapper, Microsoft.Data.SqlClient, Microsoft.Extensions.DependencyInjection.Abstractions, Microsoft.Extensions.Configuration.Abstractions, Microsoft.Extensions.Logging.Abstractions in shared/JobsService/PortalJobSystem.JobsService.csproj
- [ ] T003 [P] Enable nullable reference types and set IsPackable=true, PackageId=PortalJobSystem.JobsService in shared/JobsService/PortalJobSystem.JobsService.csproj per constitution §6.5 and research R6
- [ ] T004 [P] Create folder structure: shared/JobsService/Models/, shared/JobsService/Exceptions/, shared/JobsService/Redis/, shared/JobsService/Sql/, shared/JobsService/Extensions/ per plan.md project structure
- [ ] T005 [P] Create test projects: tests/unit/JobsService/ with xUnit and tests/integration/JobsService/ with xUnit + Testcontainers per plan.md project structure
- [ ] T006 [P] Add Testcontainers.Redis and Testcontainers.MsSql packages to tests/integration/JobsService/ project

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Models, enums, constants, exceptions, and DI registration that ALL user stories depend on

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [ ] T007 Create JobState enum in shared/JobsService/Models/JobState.cs with Submitted, Processing, Completed, Failed per spec §6 and data-model §2
- [ ] T008 Create JobRecord sealed record in shared/JobsService/Models/JobRecord.cs with all fields using JsonElement for Parameters/Result/Error per contracts/job-record.md and data-model §1
- [ ] T009 [P] Create RedisConstants class in shared/JobsService/Redis/RedisConstants.cs with RedisKeyPrefix, DefaultTtlHours, MaxWatchRetries, RedisSource per data-model §6
- [ ] T010 [P] Create SqlConstants class in shared/JobsService/Sql/SqlConstants.cs with SqlFallbackSource, fallback query string per data-model §6 and spec §8.4
- [ ] T011 [P] Create InvalidStateTransitionException in shared/JobsService/Exceptions/InvalidStateTransitionException.cs with JobId, CurrentState, RequestedState per contracts/exceptions.md
- [ ] T012 [P] Create ConcurrentStateTransitionException in shared/JobsService/Exceptions/ConcurrentStateTransitionException.cs with JobId, AttemptsExhausted per contracts/exceptions.md
- [ ] T013 Create IJobsService interface in shared/JobsService/IJobsService.cs with XML docs for all 4 methods per contracts/ijobs-service.md
- [ ] T014 Create state transition validation helper method (static, pure logic) in shared/JobsService/Models/JobState.cs or separate StateMachine.cs — takes currentState + newState, returns bool per spec §6 state machine matrix
- [ ] T015 Create ServiceCollectionExtensions.AddJobsService in shared/JobsService/Extensions/ServiceCollectionExtensions.cs per spec §10 and research R4 — register IConnectionMultiplexer (Singleton), SQL connection (Scoped), IJobsService (Scoped), read TTL config
- [ ] T016 [P] Create RedisJobRepository internal class in shared/JobsService/Redis/RedisJobRepository.cs as the Redis data access layer (used by JobsService.cs, not exposed publicly) — constructor takes IConnectionMultiplexer + TTL config
- [ ] T017 [P] Create SqlJobFallbackReader internal class in shared/JobsService/Sql/SqlJobFallbackReader.cs as the SQL read-only data access layer — constructor takes SQL connection string

**Checkpoint**: Foundation ready — models, exceptions, interface, DI, and internal data access shells in place

---

## Phase 3: User Story 1 — Job Creation (Priority: P1) 🎯 MVP

**Goal**: CreateJobAsync generates a GUID, writes a Redis Hash with state Submitted, sets TTL, returns the job ID

**Independent Test**: Call CreateJobAsync with valid params → receive GUID, verify Redis Hash exists with correct fields

### Tests for User Story 1

- [ ] T018 [US1] Integration test for successful job creation in tests/integration/JobsService/RedisJobRepositoryTests.cs: valid params → GUID returned, Redis Hash at job:{id} has state=Submitted, all fields present, TTL set per spec §13.1
- [ ] T019 [P] [US1] Integration test for concurrent job creation in tests/integration/JobsService/ConcurrencyTests.cs: parallel CreateJobAsync calls → each returns unique GUID, separate Redis keys per spec §13.16

### Implementation for User Story 1

- [ ] T020 [US1] Implement RedisJobRepository.CreateAsync in shared/JobsService/Redis/RedisJobRepository.cs: generate GUID, build HashEntry array with all fields (jobId, jobType, state, parameters, correlationId, createdAt, updatedAt), call HashSetAsync + KeyExpireAsync per spec §5.1 and data-model §3
- [ ] T021 [US1] Implement JobsService.CreateJobAsync in shared/JobsService/JobsService.cs: delegate to RedisJobRepository.CreateAsync, log at Information level with jobId, jobType, correlationId per spec §11.2
- [ ] T022 [US1] Add serialization for parameters field using JsonSerializer.Serialize per spec §7.5 and research R5

**Checkpoint**: CreateJobAsync works end-to-end. Tests T018–T019 pass.

---

## Phase 4: User Story 2 — Job Read with SQL Fallback (Priority: P1)

**Goal**: GetJobAsync reads from Redis first, falls back to SQL, returns null if not found in either

**Independent Test**: Create a job in Redis → read it; insert a row in SQL (no Redis) → read it; provide unknown ID → receive null

### Tests for User Story 2

- [ ] T023 [US2] Integration test for read from Redis in tests/integration/JobsService/RedisJobRepositoryTests.cs: create job, call GetJobAsync → JobRecord with Source="redis", all fields match per spec §13.2
- [ ] T024 [US2] Integration test for SQL fallback in tests/integration/JobsService/SqlFallbackReaderTests.cs: insert row in SQL, no Redis entry, call GetJobAsync → JobRecord with Source="sql-fallback" per spec §13.3
- [ ] T025 [US2] Integration test for not found in tests/integration/JobsService/RedisJobRepositoryTests.cs: unknown jobId, no SQL row → GetJobAsync returns null per spec §13.4

### Implementation for User Story 2

- [ ] T026 [US2] Implement RedisJobRepository.GetAsync in shared/JobsService/Redis/RedisJobRepository.cs: HashGetAllAsync, map HashEntry[] to JobRecord with Source="redis" per data-model §3
- [ ] T027 [US2] Implement SqlJobFallbackReader.GetAsync in shared/JobsService/Sql/SqlJobFallbackReader.cs: Dapper QuerySingleOrDefaultAsync with SELECT by jobId PK, map to JobRecord with Source="sql-fallback" per spec §8.4, data-model §4, and research R3
- [ ] T028 [US2] Implement JobsService.GetJobAsync in shared/JobsService/JobsService.cs: try Redis first, if null try SQL, log at Information level per spec §5.2 and §11.2

**Checkpoint**: GetJobAsync works for Redis, SQL fallback, and not-found cases. Tests T023–T025 pass.

---

## Phase 5: User Story 3 — State Transitions (Priority: P1)

**Goal**: UpdateStateAsync transitions Submitted→Processing, Processing→Completed, Processing→Failed with WATCH/MULTI/EXEC

**Independent Test**: Create job → transition to Processing → verify state and updatedAt; transition to Completed with result data → verify completedAt and result fields

### Tests for User Story 3

- [ ] T029 [US3] Integration test for Submitted→Processing in tests/integration/JobsService/RedisJobRepositoryTests.cs: create job, UpdateStateAsync(Processing) → state updated, updatedAt refreshed, TTL refreshed per spec §13.5
- [ ] T030 [US3] Integration test for Processing→Completed in tests/integration/JobsService/RedisJobRepositoryTests.cs: transition to Processing, then UpdateStateAsync(Completed, resultData) → completedAt set, result serialized, updatedAt refreshed per spec §13.6
- [ ] T031 [US3] Integration test for Processing→Failed in tests/integration/JobsService/RedisJobRepositoryTests.cs: transition to Processing, then UpdateStateAsync(Failed, errorData) → failedAt set, error serialized, updatedAt refreshed per spec §13.7

### Implementation for User Story 3

- [ ] T032 [US3] Implement RedisJobRepository.UpdateStateAsync in shared/JobsService/Redis/RedisJobRepository.cs with WATCH/MULTI/EXEC pattern: CreateTransaction + AddCondition(HashEqual "state") + HashSetAsync (updated fields) + KeyExpireAsync per spec §5.3, research R2, and ADR-001
- [ ] T033 [US3] Add internal retry loop (max 3 attempts) in RedisJobRepository.UpdateStateAsync: on EXEC failure (transaction conflict), retry from WATCH; throw ConcurrentStateTransitionException after exhaustion per spec §5.3 clarification
- [ ] T034 [US3] Implement JobsService.UpdateStateAsync in shared/JobsService/JobsService.cs: validate state transition via StateMachine helper (T014), delegate to RedisJobRepository.UpdateStateAsync, log transition at Information level per spec §5.3 and §11.2
- [ ] T035 [US3] Add serialization for stateData (result/error) using JsonSerializer.Serialize per spec §7.5

**Checkpoint**: All valid state transitions work with atomic WATCH/MULTI/EXEC. Tests T029–T031 pass.

---

## Phase 6: User Story 4 — State Machine Enforcement (Priority: P1)

**Goal**: Invalid transitions throw InvalidStateTransitionException; terminal states reject all transitions

**Independent Test**: Create job in Submitted → try Completed → exception; create job in Completed → try any transition → exception

### Tests for User Story 4

- [ ] T036 [P] [US4] Unit test for state machine validation in tests/unit/JobsService/StateMachineTests.cs: test all 16 cells of the 4×4 state transition matrix (4 valid ✅, 12 invalid ❌) per spec §6 and data-model §2
- [ ] T037 [US4] Integration test for invalid transition in tests/integration/JobsService/RedisJobRepositoryTests.cs: create job (Submitted), call UpdateStateAsync(Completed) → InvalidStateTransitionException, Redis record unchanged per spec §13.8
- [ ] T038 [US4] Integration test for terminal state rejection in tests/integration/JobsService/RedisJobRepositoryTests.cs: transition to Completed, call UpdateStateAsync(Processing) → InvalidStateTransitionException per spec §13.9
- [ ] T039 [US4] Verify Warning-level log emitted on invalid transition with jobId, currentState, requestedState per spec §11.2

### Implementation for User Story 4

- [ ] T040 [US4] Add InvalidStateTransitionException throw in JobsService.UpdateStateAsync when StateMachine helper returns false per spec §5.3 step 3
- [ ] T041 [US4] Add Warning-level structured log for invalid transitions in JobsService.UpdateStateAsync per spec §11.2

**Checkpoint**: State machine fully enforced. All invalid transitions rejected. Tests T036–T039 pass.

---

## Phase 7: User Story 5 — Best-Effort Delete (Priority: P2)

**Goal**: TryDeleteAsync deletes Redis key regardless of state, never throws, returns bool

**Independent Test**: Create job → TryDeleteAsync → true, key gone; unknown ID → false; Redis down → false + Error log

### Tests for User Story 5

- [ ] T042 [P] [US5] Integration test for successful delete in tests/integration/JobsService/RedisJobRepositoryTests.cs: create job, TryDeleteAsync → true, key no longer exists per spec §13.13
- [ ] T043 [P] [US5] Integration test for delete not found in tests/integration/JobsService/RedisJobRepositoryTests.cs: unknown jobId, TryDeleteAsync → false, no exception per spec §13.14
- [ ] T044 [US5] Integration test for delete when Redis unavailable in tests/integration/JobsService/RedisJobRepositoryTests.cs: stop Redis container, TryDeleteAsync → false, Error-level log emitted, no exception per spec §13.15

### Implementation for User Story 5

- [ ] T045 [US5] Implement RedisJobRepository.DeleteAsync in shared/JobsService/Redis/RedisJobRepository.cs: KeyDeleteAsync, return bool per spec §5.4
- [ ] T046 [US5] Implement JobsService.TryDeleteAsync in shared/JobsService/JobsService.cs: wrap RedisJobRepository.DeleteAsync in try/catch (catch all), log Error on failure, return false per spec §5.4 — MUST NOT throw

**Checkpoint**: TryDeleteAsync works for all cases. Never throws. Tests T042–T044 pass.

---

## Phase 8: User Story 6 — Failure Handling (Priority: P2)

**Goal**: Redis failures propagate correctly; TTL expiry triggers SQL fallback

**Independent Test**: Stop Redis → CreateJobAsync throws; Stop Redis → UpdateStateAsync throws; Wait for TTL → GetJobAsync returns SQL fallback

### Tests for User Story 6

- [ ] T047 [P] [US6] Integration test for Redis failure during create in tests/integration/JobsService/RedisJobRepositoryTests.cs: stop Redis container, CreateJobAsync → exception propagated per spec §13.11
- [ ] T048 [P] [US6] Integration test for Redis failure during state update in tests/integration/JobsService/RedisJobRepositoryTests.cs: stop Redis container, UpdateStateAsync → exception propagated per spec §13.12
- [ ] T049 [US6] Integration test for TTL expiry in tests/integration/JobsService/RedisJobRepositoryTests.cs: create job with short TTL (1 second), wait, GetJobAsync → returns SQL fallback or null per spec §13.10

### Implementation for User Story 6

- [ ] T050 [US6] Verify CreateJobAsync and UpdateStateAsync propagate Redis exceptions without catching — no additional implementation needed, just validate behavior per spec §11.3
- [ ] T051 [US6] Add configurable TTL to CreateJobAsync and UpdateStateAsync Redis operations (already wired via T020/T032, this task validates the config path end-to-end) per spec §7.4

**Checkpoint**: All failure paths behave correctly. TTL expiry triggers fallback. Tests T047–T049 pass.

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: Documentation, code quality, and final validation

- [ ] T052 [P] Add XML documentation comments to all public types in shared/JobsService/ per constitution §6.5
- [ ] T053 [P] Verify no magic strings or numbers remain — all values reference RedisConstants, SqlConstants, or configuration per constitution §6.5 and data-model §6
- [ ] T054 [P] Unit test for Redis Hash → JobRecord mapping in tests/unit/JobsService/JobRecordMappingTests.cs: verify all field conversions per data-model §3
- [ ] T055 [P] Unit test for SQL row → JobRecord mapping in tests/unit/JobsService/JobRecordMappingTests.cs: verify all field conversions, Source="sql-fallback" per data-model §4
- [ ] T056 [P] Unit test for JSON serialization round-trip in tests/unit/JobsService/SerializationTests.cs: parameters, result, error serialize/deserialize correctly per spec §7.5
- [ ] T057 Run all tests: `dotnet test` from repository root — verify all 16+ tests pass
- [ ] T058 Run quickstart.md validation: follow specs/api/jobs-service/quickstart.md steps with local Docker Redis

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies — start immediately
- **Foundational (Phase 2)**: Depends on Setup — BLOCKS all user stories
- **US1 (Phase 3)**: Depends on Foundational — MVP, must complete first
- **US2 (Phase 4)**: Depends on Foundational + RedisJobRepository from US1 (T020)
- **US3 (Phase 5)**: Depends on Foundational + CreateJobAsync from US1 (T020–T021)
- **US4 (Phase 6)**: Depends on StateMachine helper (T014) + UpdateStateAsync from US3 (T032–T034)
- **US5 (Phase 7)**: Depends on Foundational only
- **US6 (Phase 8)**: Depends on US1 + US3 (needs create and update to test failures)
- **Polish (Phase 9)**: Depends on all user stories complete

### User Story Dependencies

- **US1 (Job Creation)**: Foundational only — can start after Phase 2
- **US2 (Job Read)**: Needs RedisJobRepository shell from US1
- **US3 (State Transitions)**: Needs CreateJobAsync from US1 to create test jobs
- **US4 (State Machine)**: Needs UpdateStateAsync from US3 to test enforcement
- **US5 (Best-Effort Delete)**: Foundational only — can start after Phase 2 (parallel with US1)
- **US6 (Failure Handling)**: Needs US1 + US3

### Parallel Opportunities

- T003 + T004 + T005 + T006 (project config + folders + test projects)
- T009 + T010 + T011 + T012 (constants + exceptions — all independent files)
- T016 + T017 (Redis + SQL data access shells)
- T018 + T019 (creation tests)
- T036 (unit test for state machine — no Redis needed)
- T042 + T043 (delete tests — independent)
- T047 + T048 (failure tests — independent)
- T052 + T053 + T054 + T055 + T056 (polish tasks)

---

## Task-to-Scenario Traceability

| Spec Scenario | Test Task(s) | Implementation Task(s) |
|---------------|-------------|----------------------|
| §13.1 Successful Job Creation | T018 | T020–T022 |
| §13.2 Read Job from Redis | T023 | T026, T028 |
| §13.3 Read Job from SQL Fallback | T024 | T027, T028 |
| §13.4 Read Job Not Found | T025 | T028 |
| §13.5 Submitted → Processing | T029 | T032–T034 |
| §13.6 Processing → Completed | T030 | T032–T035 |
| §13.7 Processing → Failed | T031 | T032–T035 |
| §13.8 Invalid State Transition | T037 | T040–T041 |
| §13.9 Terminal State Rejected | T038 | T040 |
| §13.10 TTL Expiry | T049 | T051 |
| §13.11 Redis Failure (Create) | T047 | T050 |
| §13.12 Redis Failure (Update) | T048 | T050 |
| §13.13 Delete Succeeds | T042 | T045–T046 |
| §13.14 Delete Not Found | T043 | T045–T046 |
| §13.15 Delete Redis Unavailable | T044 | T046 |
| §13.16 Concurrent Creation | T019 | T020 |

---

## Implementation Strategy

### MVP First (US1 + US2 + US3 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL — blocks all stories)
3. Complete Phase 3: US1 — Job Creation
4. Complete Phase 4: US2 — Job Read with SQL Fallback
5. Complete Phase 5: US3 — State Transitions
6. **STOP and VALIDATE**: Jobs can be created, read, and transitioned through the state machine
7. This is a functional Jobs Service — consumers can integrate

### Incremental Delivery

1. Setup + Foundational → Foundation ready
2. US1 → Jobs can be created (API layer can start integration!)
3. US2 → Jobs can be read with fallback (Status API can start!)
4. US3 → Jobs can transition states (Workers can start!)
5. US4 → Invalid transitions enforced (safety net)
6. US5 → Best-effort delete works (API cleanup path)
7. US6 → Failure paths validated (resilience)

---

## Notes

- This is a class library (NuGet package), not a web project — no Program.cs, no hosting
- The JobsService class is the main implementation; RedisJobRepository and SqlJobFallbackReader are internal helpers
- IConnectionMultiplexer is a singleton (thread-safe per StackExchange.Redis docs)
- SQL connections are scoped (one per DI scope, closed at scope disposal)
- WATCH/MULTI/EXEC retries (max 3) are internal to the Jobs Service — distinct from caller Polly retries for Redis unavailability
- Integration tests require Docker for Redis (Testcontainers.Redis) and SQL (Testcontainers.MsSql or LocalDB)
- The SQL table schema is owned by the file-workers spec — the Jobs Service only reads from it
