# Integration Testing Specification

**Status**: Draft v2 — Rewrite
**Author**: Ash (Spec Writer)
**Requested By**: Richard Guthrie
**Created**: 2026-03-12
**Last Updated**: 2026-03-13
**Governs**: `tests/integration/`, `tests/e2e/`, CI pipeline test stages

---

## Executive Summary

This specification defines the strategy for extending integration and E2E
test coverage in the Portal Job System. The system already has a solid
testing foundation — 294 automated tests across four test projects — including
40 integration tests, 85 contract tests, 143 unit tests, and 26 Playwright
E2E tests.

The existing tests validate the JobsService-to-Redis boundary (via
Testcontainers), API handler error paths (via WebApplicationFactory), API
contracts, and Portal UI behavior (via Playwright with mocked APIs). However,
significant gaps remain in **Worker-to-infrastructure integration**,
**SQL persistence**, **full-pipeline E2E flows**, and **observability
validation**. This spec identifies those gaps and defines what additional
tests are needed and why — without prescribing implementation details,
per Constitution §2.3.

---

## 1. Current State — Honest Inventory

### 1.1 Integration Tests (`tests/integration/`) — 40 tests, 6 files

**JobsService Integration** (`tests/integration/JobsService/`) — 30 tests,
5 files:

Uses `Testcontainers.Redis` with `RedisContainer` (redis:7-alpine) and
real `RedisJobRepository`. Each test class manages its own container
lifecycle via `IAsyncLifetime`.

| File | Tests | Validates |
| ---- | ----- | --------- |
| CreateJobAsyncIntegrationTests.cs | 5 | Job creation writes Redis hash with all fields, sets TTL, concurrent creates produce unique IDs |
| GetJobAsyncIntegrationTests.cs | 3 | Job retrieval from Redis by ID |
| UpdateStateAsyncIntegrationTests.cs | 12 | State machine transitions (Submitted to Processing to Completed/Failed) in Redis |
| TryDeleteAsyncIntegrationTests.cs | 7 | Job deletion from Redis, cleanup behavior |
| FailureHandlingIntegrationTests.cs | 3 | Error paths when Redis operations fail |

**FileOperations Integration** (`tests/integration/FileOperations/`) —
10 tests, 1 file:

Uses `WebApplicationFactory<Program>` with `NSubstitute` mocks for
`IJobsService` and `IEventGridPublisher`. Tests handler error paths per
system spec §7.2.

| File | Tests | Validates |
| ---- | ----- | --------- |
| HandlerWorkflowTests.cs | 10 | Redis failure returns 500 and no event published; Event Grid failure returns 500 and triggers cleanup; correlation ID propagation and generation; health check endpoints |

### 1.2 Contract Tests (`tests/contract/`) — 85 tests, 12 files

Uses `WebApplicationFactory` via `TestApiFactory`. Validates HTTP protocol
compliance, endpoint contracts, and error response shapes per Constitution
§10.1 and §10.3.

| File | Tests | Validates |
| ---- | ----- | --------- |
| MoveEndpointContractTests.cs | 14 | Move endpoint request/response shapes, status codes |
| JobStatusEndpointContractTests.cs | 15 | Status API contract, 404 handling |
| ListJobsEndpointContractTests.cs | 9 | Pagination, filtering |
| HttpProtocolComplianceTests.cs | 8 | Content negotiation, method restrictions |
| CreateEndpointContractTests.cs | 7 | Create endpoint contract |
| UploadEndpointContractTests.cs | 7 | Upload endpoint contract |
| SecurityHardeningContractTests.cs | 7 | Input validation, injection prevention |
| DeleteEndpointContractTests.cs | 6 | Delete endpoint contract |
| HealthCheckContractTests.cs | 4 | Health endpoint response shape |
| ClearAllJobsEndpointContractTests.cs | 3 | Clear-all endpoint contract |
| SystemStatusEndpointContractTests.cs | 3 | System status endpoint |
| MoveEndpointFailurePathTests.cs | 2 | Move failure scenarios |

### 1.3 Unit Tests (`tests/unit/`) — 143 tests, 21 files

Organized by component: `JobsService/` (7 test classes + 1 helper,
53 tests), `FileOperations/` (2 files, 16 tests), `Workers/` (12 files,
74 tests). Validates business logic, state machine rules, validators,
dispatchers, error mapping, and idempotency guards in isolation.

### 1.4 E2E Tests (`tests/e2e/`) — 26 tests, 5 spec files

Playwright suite targeting `localhost:5173` with Chromium. Uses custom
fixtures (`fixtures/test-fixtures.ts`) that mock all API endpoints via
`page.route()`. The `webServer` config starts the Portal dev server from
`../../portal`.

| File | Tests | Validates |
| ---- | ----- | --------- |
| operations.spec.ts | 9 | Submit move/create/upload/delete, form validation, reset |
| navigation.spec.ts | 9 | Sidebar links, header, default page, page navigation, collapse/expand |
| accessibility.spec.ts | 3 | axe-core WCAG 2.0 AA violations, keyboard navigation |
| error-handling.spec.ts | 3 | API 500/400 errors, network failure display |
| job-polling.spec.ts | 2 | Progressive status updates (Submitted to Processing to Completed), polling indicator |

### 1.5 CI Pipeline

A comprehensive CI/CD workflow exists at `.github/workflows/ci.yml` with
spec-first gate (Constitution §8.1 compliance), .NET build/test stages,
React build, and Bicep validation. Integration tests are included in
the `dotnet test` step but share the pipeline with unit and contract tests.

---

## 2. Gap Analysis

The following gaps are ordered by risk — highest first. Each gap references
the constitution or system spec section that mandates the missing coverage.

### 2.1 Worker-to-Redis Integration (HIGH)

**Constitution §10.2** requires tests that verify event handlers correctly
process valid events and behave idempotently. **System spec §6.3** defines
that Workers call the Jobs Service to update Redis state to Processing,
then Completed or Failed.

**What is missing**: No tests validate that Worker Functions can read and
update job state in a real Redis instance. All Worker tests are unit
tests with mocked `IJobsService`. The existing Testcontainers.Redis
pattern in `tests/integration/JobsService/` can be extended for this.

### 2.2 SQL Persistence (HIGH)

**System spec §6.3** requires Workers to persist results to SQL on success
and record errors in SQL on failure. **System spec §7.4** defines SQL as
the authoritative source for completed job results.

**What is missing**: No test project validates SQL writes or reads. No
Testcontainers.MsSql usage exists in the codebase. The SQL init script
at `infra/sql/init-jobs-table.sql` defines the schema but no test
exercises it against a real database.

### 2.3 SQL Fallback Read Path (HIGH)

**System spec §6.4** specifies that the Status API falls back to SQL
when a job ID is not found in Redis (TTL expiry). **System spec §7.4**
confirms this behavior.

**What is missing**: No integration test verifies the Redis-miss to SQL-
fallback path with real infrastructure. Contract tests mock this behavior
but do not validate the actual data flow.

### 2.4 Full-Pipeline E2E (MEDIUM)

**System spec §3** defines the high-level workflow: Portal to API to Event
Grid to Worker to Redis/SQL to Portal polling. No test validates this
end-to-end with real (containerized) services.

**What is missing**: The Playwright E2E suite mocks all API responses via
`page.route()`. No test exercises the real API, real Redis, or real
Worker. An Aspire-orchestrated E2E test (per Constitution §7.6 local
development parity) would validate the full pipeline using containerized
dependencies.

### 2.5 Event Grid Trigger Reception (MEDIUM)

**System spec §6.3** requires Workers to subscribe to `JobCreated`
events via EventGrid trigger. **Constitution §10.2** requires tests for
correct event processing.

**What is missing**: No test validates that Worker Functions can receive
and deserialize EventGrid-formatted events through their trigger binding.
Event Grid has no official local emulator, so this gap requires either
Aspire webhook URL override or direct HTTP invocation of the function
endpoint with an EventGrid-shaped payload.

### 2.6 Worker Idempotency with Real State (MEDIUM)

**Constitution §4.5** and **system spec §4.3** require idempotent
processing — same event processed twice produces same observable outcome.

**What is missing**: `IdempotencyGuardTests.cs` exists in unit tests but
uses mocked dependencies. No test validates that duplicate event delivery
results in the same Redis state and SQL records when running against real
infrastructure.

### 2.7 Worker Error Recovery Paths (MEDIUM)

**System spec §7.2** specifies that when Redis is unavailable during
Worker processing, the Worker retries with Polly exponential backoff. If
retries exhaust, it records to SQL, publishes `JobFailed` with error
code `REDIS_WRITE_FAILED`, and terminates.

**What is missing**: No integration test validates this retry-then-fail
behavior against a real Redis instance that becomes unavailable mid-
operation.

### 2.8 Observability Validation (MEDIUM)

**Constitution §6.4** requires all components to use OpenTelemetry for
logging, tracing, and metrics — including 6 MUST-level statements (§6.4.1
through §6.4.6). **System spec §7.1** requires correlation ID propagation,
duration metrics, and structured error logging.

**What is missing**: No test asserts that OTel spans are emitted, that
correlation IDs appear in trace context, or that duration metrics are
recorded. The Aspire Dashboard (Constitution §6.4.6) provides visualization
but no automated validation exists.

### 2.9 Health Check with Real Redis (LOW)

**What is missing**: `HandlerWorkflowTests.cs` tests health endpoints with
mocked `IJobsService`. No test validates the health check against a real
Redis container — confirming the health probe detects actual Redis
availability and unavailability.

### 2.10 Playwright with Real Backend (LOW)

**What is missing**: All 26 Playwright tests use mocked APIs. No E2E test
exercises the Portal against a running API and Redis stack. This is a
lower priority because the mocked tests already validate UI behavior,
but a small set of smoke-level Playwright tests against real services
would increase confidence.

### 2.11 Event Schema Contract Tests (HIGH)

**Constitution §10.1** requires "Event payloads conform to the declared
schema" via contract tests. All 85 existing contract tests validate HTTP
endpoint contracts only. Zero tests validate the four event schemas
(`JobCreated`, `JobStarted`, `JobCompleted`, `JobFailed`) defined in
`specs/events/`.

**What is missing**: No contract test verifies that event payloads
produced by the API or Worker conform to the schemas in the event
specifications. Event metadata fields (`id`, `eventType`, `subject`,
`eventTime`, `dataVersion` per Constitution §4.7) are not validated
against actual emitted events.

### 2.12 Malformed Event Handling — Coverage Note

**Constitution §10.2** requires tests for "graceful handling of malformed
or unknown event types." The `EventValidatorTests.cs` unit tests
(12 tests) cover missing fields, wrong event types, and invalid data
versions at the unit level. Integration-level coverage through a real
trigger binding IS IN SCOPE: when Workers are tested via direct HTTP
invocation (§4.1), malformed payload tests MUST be included to verify
that the validation pipeline rejects bad input end-to-end.

---

## 3. Testing Strategy

### 3.1 Guiding Principles

1. **Build on what exists** — extend the Testcontainers.Redis pattern
   already proven in `tests/integration/JobsService/` rather than
   introducing new infrastructure abstractions.
2. **Specification-first** (Constitution §8.1) — this spec defines WHAT
   to test and WHY. Implementation follows after approval.
3. **No implementation details** (Constitution §2.3) — test descriptions
   define acceptance scenarios, not code.
4. **Local development parity** (Constitution §7.6) — all new tests
   MUST run locally using containerized dependencies managed by Docker.
   No Azure subscription required.
5. **Constitution §10.5** — all tests reside in the `tests/` directory
   tree, organized by test type.

### 3.2 Infrastructure Approach

New tests extend existing patterns:

| Pattern | Already Used In | Extend To |
| ------- | --------------- | --------- |
| Testcontainers.Redis | `tests/integration/JobsService/` | Worker-to-Redis tests |
| Testcontainers.MsSql | (not yet used) | SQL persistence, fallback reads |
| WebApplicationFactory | `tests/integration/FileOperations/`, `tests/contract/` | API with real Redis/SQL tests |
| Playwright + route mocks | `tests/e2e/` | Extend with real-backend smoke tests |
| Aspire.Hosting.Testing | (not yet used) | Full-pipeline E2E orchestration |

### 3.3 Test Isolation

- **Redis**: Each test class starts its own `RedisContainer` (existing
  pattern) or uses unique key prefixes within a shared container.
- **SQL**: Each test class uses a dedicated `MsSqlContainer` with the
  production schema applied from `infra/sql/`.
- **Parallel execution**: xUnit test classes run in parallel; container-
  per-class ensures no cross-test interference.
- **Cleanup**: Container disposal via `IAsyncLifetime.DisposeAsync()`
  (existing pattern).

---

## 4. Test Categories and Scope

### 4.1 Worker-to-Redis Integration Tests

**Purpose**: Validate that Worker Functions correctly update job state in
Redis through the full processing lifecycle.

**Acceptance scenarios**:

- Worker receives a valid `JobCreated` event, updates Redis state from
  `Submitted` to `Processing`, then to `Completed`.
- Worker receives a valid event for a failed operation, updates Redis
  state to `Failed` with error details.
- Worker receives a `JobCreated` event for a job ID not found in Redis
  (TTL expired) — logs warning and acknowledges without processing
  (system spec §6.3).
- Worker receives a duplicate event — idempotency guard prevents
  reprocessing; Redis state remains unchanged (Constitution §4.5).

**Infrastructure**: Testcontainers.Redis (extend existing pattern).

### 4.2 SQL Persistence Tests

**Purpose**: Validate that completed and failed jobs are persisted to SQL
with correct schema and queryable by job ID.

**Acceptance scenarios**:

- Successful job completion writes a record to SQL with job ID, type,
  result, and timestamps.
- Failed job writes error record to SQL with error code and message.
- SQL fallback reader retrieves completed job by ID when Redis returns
  no result.
- SQL fallback reader retrieves failed job by ID with error details.
- SQL fallback reader returns null for unknown job ID.

**Infrastructure**: Testcontainers.MsSql with production schema from
`infra/sql/init-jobs-table.sql`.

### 4.3 API with Real Infrastructure Tests

**Purpose**: Validate API endpoints against real Redis (and optionally SQL)
rather than mocked services, to catch serialization, connection, and
configuration issues.

**Acceptance scenarios**:

- `POST /api/files/move` creates a real Redis hash and returns 202
  with valid job ID.
- `GET /api/jobs/{id}/status` reads real Redis state and returns
  correct job record.
- `GET /api/jobs/{id}/status` for an expired Redis key falls back to
  SQL and returns the completed record.
- Health check endpoint returns healthy when Redis container is running
  and unhealthy when stopped.

**Infrastructure**: WebApplicationFactory with real Testcontainers
(replacing NSubstitute mocks for `IJobsService`).

### 4.4 Worker Error Recovery Tests

**Purpose**: Validate Worker behavior when infrastructure becomes
unavailable during processing (system spec §7.2).

**Acceptance scenarios**:

- Redis becomes unavailable mid-processing — Worker retries via Polly,
  then records failure to SQL and publishes `JobFailed` with
  `REDIS_WRITE_FAILED`.
- SQL unavailable during result persistence — Worker handles gracefully
  and logs structured error with sufficient diagnostic context
  (Constitution §6.4.5).

**Infrastructure**: Testcontainers with container stop/pause to simulate
failures.

### 4.5 Full-Pipeline E2E Tests

**Purpose**: Validate the complete job lifecycle from API submission through
Worker processing to status polling, using real containerized services.

**Acceptance scenarios**:

- Submit a job via API, verify Redis state is `Submitted`, deliver
  event to Worker, verify Redis state transitions to `Processing`
  then `Completed`, verify SQL persistence, verify Status API
  returns `Completed`.
- Submit a job that will fail, verify the pipeline correctly
  transitions to `Failed` state in both Redis and SQL.
- Correlation ID supplied in the initial API request propagates through
  to the Worker Redis updates and SQL records.
- Event delivery from API to Worker completes within a reasonable
  time bound (exact threshold deferred to implementation; test MUST
  fail on timeout rather than hang indefinitely).

**Infrastructure**: Aspire.Hosting.Testing or equivalent multi-service
orchestration per Constitution §7.6. Event delivery mechanism deferred to
implementation — options include Aspire webhook URL override or direct
HTTP invocation of Worker function endpoint. The implementation team
selects the approach per Constitution §2.3.

### 4.6 Observability Validation Tests

**Purpose**: Validate that OTel instrumentation emits expected telemetry
(Constitution §6.4).

**Acceptance scenarios**:

- Job creation emits a trace span with correlation ID.
- Worker processing emits duration metrics for file operation execution.
- Error conditions include structured log entries with job ID, job
  type, state, error code, and component name (Constitution §6.4.5).
- Correlation IDs are present in trace context across service boundaries
  (system spec §7.1).

**Infrastructure**: In-memory OTel exporter or test collector. Does not
require containerized infrastructure.

### 4.7 Extended Playwright E2E Tests

**Purpose**: Supplement existing mocked-API Playwright tests with a small
set of smoke tests against a real running backend.

**Acceptance scenarios**:

- Submit a move operation via the Portal UI with a real API backend —
  verify job acceptance and status polling returns real state
  transitions.
- Job History page displays jobs from real backend data.

**Infrastructure**: Existing Playwright config extended with a second
project that targets a real API URL instead of mocked routes. Requires
API and Redis running (via Aspire or manual Docker).

### 4.8 Event Schema Contract Tests

**Purpose**: Validate that event payloads produced by the API and Worker
conform to the schemas defined in `specs/events/` (Constitution §10.1).
This addresses gap §2.11 — the existing 85 contract tests validate HTTP
endpoint contracts only and do not cover event payloads.

**Acceptance scenarios**:

- `JobCreated` event emitted by the API contains all required fields
  (`id`, `eventType`, `subject`, `eventTime`, `dataVersion`) per
  Constitution §4.7 and matches the schema in `specs/events/job-created.md`.
- `JobStarted`, `JobCompleted`, and `JobFailed` events emitted by the
  Worker contain all required fields and match their respective event
  specifications.
- Event `dataVersion` field matches the version declared in the event
  specification.
- Events with missing or extra required fields fail contract validation.

**Infrastructure**: No containerized infrastructure required. Tests
deserialize actual event objects produced by API and Worker code and
validate them against the event specification schemas.

---

## 5. What We Will NOT Test

1. **Real Azure cloud resources** — no tests against Azure Event Grid,
   Azure SQL, or Azure Functions in cloud. Local containers and emulators
   only (Constitution §7.6).
2. **Third-party library internals** — StackExchange.Redis, Dapper, and
   Azure SDK behavior are not our responsibility.
3. **Business logic already covered** — unit tests validate state machine
   rules, validators, dispatchers. Integration tests focus on boundaries.
4. **Performance and load testing** — separate effort, out of scope.
5. **Security penetration testing** — separate effort, out of scope.
6. **Infrastructure provisioning** — Bicep validation is covered by
   `az bicep build` in CI (Constitution §10.4), not by this spec.
7. **Durable Functions orchestration** — system spec §6.3 mentions Durable
   Functions as a future consideration. Until implemented, no tests are
   scoped for this feature.

---

## 6. CI/CD Integration

### 6.1 Current Pipeline

The existing `ci.yml` workflow runs on push to `main` and pull requests.
It executes `dotnet test` which includes unit, contract, and integration
tests in a single step. Playwright E2E tests are not yet integrated into
CI.

### 6.2 Required Pipeline Changes

**Integration test stage**: The CI pipeline MUST run integration tests
that require Docker containers (Testcontainers.Redis, Testcontainers.MsSql).
GitHub Actions runners support Docker natively, so Testcontainers will
manage container lifecycle automatically — no manual service container
configuration needed.

**E2E test stage**: Playwright tests MUST run as a separate CI job after
the build succeeds. The job installs Playwright browsers and runs against
either the built Portal or a preview deployment.

**Full-pipeline E2E**: Aspire-orchestrated E2E tests (§4.5) MAY run as a
separate, optional CI job due to longer execution time and Docker-in-Docker
requirements. These SHOULD be required on `main` merges but optional on
draft PRs.

### 6.3 Test Execution Time Targets

> **Note**: These time targets are initial estimates. Actual baselines
> MUST be established after first implementation and adjusted based on
> measured performance in CI. Targets will be revisited once real data
> is available.

| Category | Target | Maximum |
| -------- | ------ | ------- |
| Existing integration tests | 30s | 60s |
| New Worker and SQL integration | 60s | 120s |
| Full-pipeline E2E | 90s | 180s |
| Playwright E2E (mocked) | 60s | 120s |
| **Total new and existing** | **< 5 min** | **8 min** |

Stretch goal after optimization: < 4 minutes total.

### 6.4 Test Reporting

Test results MUST be surfaced in pull request checks. Failed integration
tests MUST block merge to `main`. Flaky test detection SHOULD be enabled
via test retry counts in CI (distinguish genuine failures from
infrastructure flakiness).

---

## 7. Success Criteria

Integration testing coverage is complete when:

1. All gaps identified in §2 have corresponding test coverage.
2. Worker-to-Redis state transitions are validated against real Redis.
3. SQL persistence and fallback reads are validated against real SQL Server.
4. At least one full-pipeline E2E test validates the complete job
   lifecycle with containerized services.
5. Integration tests run in CI on every PR and block merge on failure.
6. Playwright E2E tests run in CI.
7. All tests pass locally with `dotnet test` and `npx playwright test`
   with no Azure subscription or manual setup beyond Docker.
8. Test execution time stays under 5 minutes for the full suite.
9. No test requires manual intervention, external services, or dev
   tunnels to run.

---

## 8. Dependencies and Constraints

### 8.1 Dependencies

- **Docker**: Required for Testcontainers and Playwright. All developers
  and CI runners MUST have Docker available.
- **Production schema scripts**: SQL tests depend on
  `infra/sql/init-jobs-table.sql` remaining the source of truth for
  the database schema.
- **Worker implementation**: Worker-to-Redis and Worker-to-SQL tests (§4.1,
  §4.2) depend on Worker Functions being testable outside of the Azure
  Functions host — either via direct class instantiation or via
  Aspire.Hosting.Testing.
- **Aspire.Hosting.Testing**: Full-pipeline E2E (§4.5) depends on this
  package being compatible with the project's .NET 10 and Aspire version.

### 8.2 Constraints

- **Constitution §2.3**: This spec defines WHAT and WHY. Implementation
  details (code, configuration) are determined during implementation.
- **Constitution §8.1**: Implementation MUST NOT begin until this spec
  is reviewed and approved.
- **Constitution §10.5**: All new test files MUST reside in `tests/`
  organized by type (`integration/`, `e2e/`).
- **System spec §10 (Out of Scope)**: CI/CD pipeline configuration is
  out of scope for the system spec. This integration testing spec defines
  test pipeline requirements, but pipeline implementation is a separate
  concern.
- **No Azure subscription required**: All tests MUST run against local
  containers only (Constitution §7.6).

---

## 9. Governing References

| Constitution Section | Relevance |
| -------------------- | --------- |
| §2.3 — Feature Specs | Specs MUST NOT contain implementation details |
| §4.5 — Idempotency | All event consumers MUST be idempotent |
| §6.4 — Observability | Components MUST use OTel; correlation IDs required |
| §7.6 — Local Dev Parity | Containerized equivalents via Aspire |
| §8.1 — Spec-First Workflow | Spec approved before implementation |
| §10.1 — Contract Validation | API and event schema contract tests |
| §10.2 — Event Handler Tests | Correct processing, idempotency, malformed events |
| §10.3 — API Boundary Tests | Input validation, error shapes |
| §10.4 — Infrastructure Tests | Bicep validation |
| §10.5 — Test Location | All tests in `tests/` directory tree |

| System Spec Section | Relevance |
| ------------------- | --------- |
| §3 — High-Level Workflow | Full pipeline: Portal to API to Event Grid to Worker to Redis/SQL |
| §4.3 — Idempotent Processing | Worker idempotency with jobId key |
| §6.3 — Worker Functions | Worker behavior, error paths, orphan handling |
| §6.4 — Status API | Redis read, SQL fallback |
| §7.1 — Observability | Correlation ID, duration metrics, structured errors |
| §7.2 — Error Handling | Polly retry, REDIS_WRITE_FAILED error code |
| §7.4 — Data Retention | Redis TTL, SQL durability, fallback semantics |

---

**Version**: 2.0.0 | **Rewritten**: 2026-03-13
