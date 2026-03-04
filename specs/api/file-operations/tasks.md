# Tasks: File Operations API

**Input**: Design documents from `specs/api/file-operations/`
**Prerequisites**: plan.md (required), spec.md (required), research.md, data-model.md, contracts/

**Tests**: REQUIRED — spec §10 defines 19 acceptance scenarios, each requiring an automated test (contract or integration).

**Organization**: Tasks are grouped by user story derived from spec acceptance scenarios.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2)
- Exact file paths included in every task description

## User Story Map

| Story | Title | Priority | Spec Scenarios |
|-------|-------|----------|----------------|
| US1 | Successful Job Creation | P1 (MVP) | §10.1, §10.19 |
| US2 | Input Validation | P1 | §10.2–§10.4, §10.13–§10.18 |
| US3 | Error Handling | P1 | §10.5–§10.6 |
| US4 | HTTP Protocol Compliance | P2 | §10.7, §10.9–§10.12 |
| US5 | Correlation ID Propagation | P2 | §10.8 |

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization, NuGet packages, and folder structure

- [ ] T001 Create .NET 10 web project with `dotnet new web -n FileOperationsApi -o backend/api`
- [ ] T002 Add NuGet packages: FastEndpoints, FastEndpoints.Swagger, Azure.Messaging.EventGrid, Azure.Identity in backend/api/FileOperationsApi.csproj
- [ ] T003 [P] Create folder structure: backend/api/Endpoints/, backend/api/Models/Requests/, backend/api/Models/Responses/, backend/api/Validators/, backend/api/Services/ per plan.md project structure
- [ ] T004 [P] Create test projects: tests/contract/FileOperations/, tests/integration/FileOperations/, tests/unit/FileOperations/ with xUnit and Microsoft.AspNetCore.Mvc.Testing per plan.md project structure
- [ ] T005 Enable nullable reference types in backend/api/FileOperationsApi.csproj per constitution §6.5

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Shared models, constants, DI, and middleware that ALL user stories depend on

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [ ] T006 Create shared response model JobAcceptedResponse.cs in backend/api/Models/Responses/ with JobId, JobType, Status, StatusUrl properties per data-model §2.1
- [ ] T007 [P] Create validation constants class PathRules.cs in backend/api/Validators/ with MaxPathLength, AllowedCharsPattern, TraversalPattern, LeadingSlashPattern, TrailingSlashPattern, ReservedNames per data-model §3
- [ ] T008 [P] Create validation constants class BlobReferenceRules.cs in backend/api/Validators/ with MaxLength, AllowedCharsPattern, TraversalPattern per data-model §3 and spec §7.3
- [ ] T009 Create shared path validation helper PathValidator.cs in backend/api/Validators/ implementing reusable FluentValidation rules for all path fields per research R4
- [ ] T010 Create IJobsService stub interface in backend/api/Services/IJobsService.cs with CreateJobAsync and TryDeleteAsync signatures per contracts/jobs-service-consumed.md
- [ ] T011 Create mock IJobsService implementation in backend/api/Services/MockJobsService.cs that generates GUIDs and returns success, for use until the real Jobs Service NuGet package is available
- [ ] T012 Configure Program.cs in backend/api/Program.cs: register FastEndpoints with UseProblemDetails(), register EventGridPublisherClient singleton, register IJobsService, configure CORS per spec §8.3 and research R2/R3
- [ ] T013 [P] Create ContentTypePreProcessor.cs in backend/api/Middleware/ as a global FastEndpoints pre-processor that returns 415 for non-application/json Content-Type per spec §5.4 and research R4
- [ ] T014 [P] Create EmptyBodyPreProcessor.cs in backend/api/Middleware/ as a global pre-processor that returns 400 with "Request Body Required" for zero-byte bodies per spec §5.7 and research R4
- [ ] T015 Configure exception handler in backend/api/Program.cs to catch JsonException and return 400 "Malformed Request Body" per spec §5.6 and research R4
- [ ] T016 [P] Configure Cache-Control: no-store header for error responses and suppress X-Powered-By header per spec §5.9
- [ ] T017 Create FileOperationsGroup.cs in backend/api/Endpoints/ defining the /api/files route prefix group per research R2

**Checkpoint**: Foundation ready — shared models, DI, middleware, and validation infrastructure in place

---

## Phase 3: User Story 1 — Successful Job Creation (Priority: P1) 🎯 MVP

**Goal**: All 4 endpoints accept valid requests, create jobs via IJobsService, publish JobCreated events, and return 202 Accepted

**Independent Test**: POST valid JSON to each endpoint → receive 202 with jobId, jobType, status, statusUrl

### Tests for User Story 1

> **Write these tests FIRST — ensure they FAIL before implementation**

- [ ] T018 [P] [US1] Contract test for move endpoint success path in tests/contract/FileOperations/MoveEndpointContractTests.cs: valid request → 202, response shape matches spec §5.1
- [ ] T019 [P] [US1] Contract test for create endpoint success path in tests/contract/FileOperations/CreateEndpointContractTests.cs: valid request → 202
- [ ] T020 [P] [US1] Contract test for upload endpoint success path in tests/contract/FileOperations/UploadEndpointContractTests.cs: valid request → 202
- [ ] T021 [P] [US1] Contract test for delete endpoint success path in tests/contract/FileOperations/DeleteEndpointContractTests.cs: valid request → 202
- [ ] T022 [US1] Contract test for content omitted defaults to empty string in tests/contract/FileOperations/CreateEndpointContractTests.cs per spec §10.19

### Implementation for User Story 1

- [ ] T023 [P] [US1] Create MoveRequest.cs in backend/api/Models/Requests/ with SourcePath and DestinationPath per data-model §1.1
- [ ] T024 [P] [US1] Create CreateRequest.cs in backend/api/Models/Requests/ with Path and Content per data-model §1.2
- [ ] T025 [P] [US1] Create UploadRequest.cs in backend/api/Models/Requests/ with DestinationPath and BlobReference per data-model §1.3
- [ ] T026 [P] [US1] Create DeleteRequest.cs in backend/api/Models/Requests/ with Path per data-model §1.4
- [ ] T027 [US1] Create MoveEndpoint.cs in backend/api/Endpoints/ implementing Endpoint<MoveRequest, JobAcceptedResponse> with handler workflow: extract correlationId → CreateJobAsync → SendEventAsync → return 202 per spec §6
- [ ] T028 [US1] Create CreateEndpoint.cs in backend/api/Endpoints/ with same handler pattern; default Content to "" when null per spec §7.4
- [ ] T029 [US1] Create UploadEndpoint.cs in backend/api/Endpoints/ with same handler pattern
- [ ] T030 [US1] Create DeleteEndpoint.cs in backend/api/Endpoints/ with same handler pattern
- [ ] T031 [US1] Add structured ILogger logging to all endpoints: Information level with endpoint path, jobType, jobId, duration per spec §8.2

**Checkpoint**: All 4 endpoints return 202 for valid requests. Tests T018–T022 pass.

---

## Phase 4: User Story 2 — Input Validation (Priority: P1)

**Goal**: All path and field validation rules reject invalid input with RFC 7807 400 responses listing all failing fields

**Independent Test**: POST invalid JSON fields → receive 400 with correct error messages in errors object

### Tests for User Story 2

- [ ] T032 [P] [US2] Unit test for PathValidator in tests/unit/FileOperations/PathValidatorTests.cs covering: empty, too long (>1024), disallowed chars, traversal (..), missing leading /, trailing /, reserved names per spec §7.1
- [ ] T033 [P] [US2] Unit test for BlobReferenceValidator in tests/unit/FileOperations/BlobReferenceValidatorTests.cs covering: empty, too long (>1024), spaces, traversal (..) per spec §7.3
- [ ] T034 [P] [US2] Contract test for missing required field in tests/contract/FileOperations/MoveEndpointContractTests.cs per spec §10.2
- [ ] T035 [P] [US2] Contract test for path traversal rejection in tests/contract/FileOperations/MoveEndpointContractTests.cs per spec §10.3
- [ ] T036 [P] [US2] Contract test for source equals destination in tests/contract/FileOperations/MoveEndpointContractTests.cs per spec §10.4
- [ ] T037 [P] [US2] Contract test for path exceeds max length in tests/contract/FileOperations/MoveEndpointContractTests.cs per spec §10.13
- [ ] T038 [P] [US2] Contract test for disallowed path characters in tests/contract/FileOperations/MoveEndpointContractTests.cs per spec §10.14
- [ ] T039 [P] [US2] Contract test for missing leading slash in tests/contract/FileOperations/MoveEndpointContractTests.cs per spec §10.15
- [ ] T040 [P] [US2] Contract test for trailing slash in tests/contract/FileOperations/MoveEndpointContractTests.cs per spec §10.16
- [ ] T041 [P] [US2] Contract test for reserved file name in tests/contract/FileOperations/MoveEndpointContractTests.cs per spec §10.17
- [ ] T042 [P] [US2] Contract test for invalid blobReference in tests/contract/FileOperations/UploadEndpointContractTests.cs per spec §10.18

### Implementation for User Story 2

- [ ] T043 [US2] Create MoveRequestValidator.cs in backend/api/Validators/ using PathValidator for both SourcePath and DestinationPath + source≠destination rule (case-insensitive) per spec §4.1, §7.2
- [ ] T044 [P] [US2] Create CreateRequestValidator.cs in backend/api/Validators/ using PathValidator for Path per spec §4.2
- [ ] T045 [P] [US2] Create UploadRequestValidator.cs in backend/api/Validators/ using PathValidator for DestinationPath + BlobReferenceRules for BlobReference per spec §4.3, §7.3
- [ ] T046 [P] [US2] Create DeleteRequestValidator.cs in backend/api/Validators/ using PathValidator for Path per spec §4.4
- [ ] T047 [US2] Add Warning-level structured logging for validation failures with field name and violation per spec §8.2

**Checkpoint**: All validation rules enforced. 400 responses include all failing fields. Tests T032–T042 pass.

---

## Phase 5: User Story 3 — Error Handling (Priority: P1)

**Goal**: Redis failures and Event Grid publish failures return 500 with proper logging and cleanup

**Independent Test**: Inject IJobsService/EventGrid failures → receive 500, verify logging and Redis cleanup

### Tests for User Story 3

- [ ] T048 [P] [US3] Integration test for Redis failure during job creation in tests/integration/FileOperations/HandlerWorkflowTests.cs: mock IJobsService.CreateJobAsync to throw → verify 500, no event published per spec §10.5
- [ ] T049 [P] [US3] Integration test for Event Grid publish failure in tests/integration/FileOperations/HandlerWorkflowTests.cs: mock EventGridPublisherClient to throw RequestFailedException → verify 500, TryDeleteAsync called, Error-level log per spec §10.6

### Implementation for User Story 3

- [ ] T050 [US3] Add try/catch for IJobsService.CreateJobAsync failure in all endpoint handlers: log at Error level, return 500 per spec §5.3
- [ ] T051 [US3] Add try/catch for EventGridPublisherClient.SendEventAsync failure in all endpoint handlers: log at Error level, call TryDeleteAsync for best-effort cleanup, log secondary failure if cleanup fails, return 500 per spec §6.1 and ADR-001

**Checkpoint**: All failure paths return 500 with structured logging. Redis cleanup on publish failure works. Tests T048–T049 pass.

---

## Phase 6: User Story 4 — HTTP Protocol Compliance (Priority: P2)

**Goal**: 415, 405, malformed body, empty body, and oversized body return correct RFC 7807 responses

**Independent Test**: Send malformed/empty/wrong-method/wrong-content-type requests → receive correct status codes

### Tests for User Story 4

- [ ] T052 [P] [US4] Contract test for unsupported Content-Type in tests/contract/FileOperations/MoveEndpointContractTests.cs: Content-Type: text/xml → 415 per spec §10.7
- [ ] T053 [P] [US4] Contract test for method not allowed in tests/contract/FileOperations/MoveEndpointContractTests.cs: GET → 405 with Allow: POST header per spec §10.9
- [ ] T054 [P] [US4] Contract test for malformed JSON body in tests/contract/FileOperations/MoveEndpointContractTests.cs: invalid JSON → 400 "Malformed Request Body" per spec §10.10
- [ ] T055 [P] [US4] Contract test for empty request body in tests/contract/FileOperations/MoveEndpointContractTests.cs: zero-byte body → 400 "Request Body Required" per spec §10.11
- [ ] T056 [US4] Contract test for oversized request body in tests/contract/FileOperations/MoveEndpointContractTests.cs: >30MB → 413 per spec §10.12

### Implementation for User Story 4

- [ ] T057 [US4] Verify ContentTypePreProcessor (T013) returns 415 with RFC 7807 body matching spec §5.4 response format
- [ ] T058 [US4] Verify EmptyBodyPreProcessor (T014) returns 400 with "Request Body Required" title per spec §5.7 response format
- [ ] T059 [US4] Verify exception handler (T015) returns 400 with "Malformed Request Body" title per spec §5.6 response format
- [ ] T060 [US4] Verify 405 response includes Allow: POST header — add middleware or FastEndpoints configuration if not automatic per spec §5.5

**Checkpoint**: All HTTP protocol edge cases handled. Tests T052–T056 pass.

---

## Phase 7: User Story 5 — Correlation ID Propagation (Priority: P2)

**Goal**: X-Correlation-ID header is extracted and propagated to JobCreated events when valid, defaulting to jobId otherwise

**Independent Test**: Send request with/without valid X-Correlation-ID header → verify event correlationId field

### Tests for User Story 5

- [ ] T061 [P] [US5] Integration test for correlation ID from header in tests/integration/FileOperations/HandlerWorkflowTests.cs: valid X-Correlation-ID → event correlationId matches header per spec §10.8
- [ ] T062 [P] [US5] Integration test for correlation ID default in tests/integration/FileOperations/HandlerWorkflowTests.cs: no header → event correlationId equals jobId per spec §10.8
- [ ] T063 [US5] Integration test for invalid correlation ID in tests/integration/FileOperations/HandlerWorkflowTests.cs: non-GUID header → event correlationId defaults to jobId per spec §6.2

### Implementation for User Story 5

- [ ] T064 [US5] Extract correlation ID logic into a shared helper method in backend/api/Services/CorrelationIdExtractor.cs: parse X-Correlation-ID header, validate GUID format, return parsed value or jobId fallback per spec §6.2 and research R6
- [ ] T065 [US5] Wire CorrelationIdExtractor into all four endpoint handlers, replacing any inline correlation logic per spec §6.2

**Checkpoint**: Correlation ID propagation works for all cases. Tests T061–T063 pass.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Documentation, code quality, and final validation

- [ ] T066 [P] Add XML documentation comments to all public types in backend/api/ per constitution §6.5
- [ ] T067 [P] Verify no magic strings or numbers remain — all constants reference PathRules, BlobReferenceRules, or named constants per constitution §6.5
- [ ] T068 Run all tests: `dotnet test` from repository root — verify all 19+ tests pass
- [ ] T069 Run quickstart.md validation: follow specs/api/file-operations/quickstart.md steps end-to-end with curl
- [ ] T070 Review all endpoints against spec §6 handler workflow steps 1–5 for completeness

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies — start immediately
- **Foundational (Phase 2)**: Depends on Setup — BLOCKS all user stories
- **US1 (Phase 3)**: Depends on Foundational — MVP, must complete first
- **US2 (Phase 4)**: Depends on Foundational + request models from US1 (T023–T026)
- **US3 (Phase 5)**: Depends on Foundational + endpoint handlers from US1 (T027–T030)
- **US4 (Phase 6)**: Depends on Foundational middleware (T013–T015)
- **US5 (Phase 7)**: Depends on US1 endpoint handlers (T027–T030)
- **Polish (Phase 8)**: Depends on all user stories complete

### User Story Dependencies

- **US1 (Successful Job Creation)**: Foundational only — can start after Phase 2
- **US2 (Input Validation)**: Needs request models from US1 but validators are independent files
- **US3 (Error Handling)**: Needs endpoint handlers from US1 to add try/catch
- **US4 (HTTP Protocol)**: Needs foundational middleware — mostly verification tasks
- **US5 (Correlation ID)**: Needs endpoint handlers from US1

### Within Each User Story

- Tests MUST be written and FAIL before implementation
- Models before validators
- Validators before endpoint handler updates
- Core implementation before logging/observability

### Parallel Opportunities

- T003 + T004 (folder structure + test projects)
- T007 + T008 (PathRules + BlobReferenceRules)
- T013 + T014 + T016 (pre-processors + headers)
- T023–T026 (all 4 request models)
- T032–T042 (all validation test files)
- T043–T046 (validators for different endpoints — partially, T043 first since it adds source≠dest)
- T048 + T049 (failure integration tests)
- T052–T055 (protocol compliance tests)
- T061 + T062 + T063 (correlation ID tests)

---

## Parallel Example: Phase 3 (US1)

```bash
# Write all contract tests in parallel:
T018: Contract test for move endpoint success (MoveEndpointContractTests.cs)
T019: Contract test for create endpoint success (CreateEndpointContractTests.cs)
T020: Contract test for upload endpoint success (UploadEndpointContractTests.cs)
T021: Contract test for delete endpoint success (DeleteEndpointContractTests.cs)

# Create all request models in parallel:
T023: MoveRequest.cs
T024: CreateRequest.cs
T025: UploadRequest.cs
T026: DeleteRequest.cs

# Implement endpoints sequentially (shared pattern, learn from first):
T027: MoveEndpoint.cs (first — establishes pattern)
T028: CreateEndpoint.cs (follows pattern + content default)
T029: UploadEndpoint.cs (follows pattern)
T030: DeleteEndpoint.cs (follows pattern)
```

---

## Implementation Strategy

### MVP First (US1 + US2 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL — blocks all stories)
3. Complete Phase 3: US1 — Successful Job Creation
4. Complete Phase 4: US2 — Input Validation
5. **STOP and VALIDATE**: 4 endpoints accept valid input, reject invalid input
6. Deploy/demo if ready — this is a functional API

### Incremental Delivery

1. Setup + Foundational → Foundation ready
2. US1 → Valid requests create jobs → Test independently (MVP!)
3. US2 → Invalid requests rejected → Test independently
4. US3 → Failures handled gracefully → Test independently
5. US4 → Protocol edge cases covered → Test independently
6. US5 → Correlation tracing works → Test independently
7. Each story adds resilience without breaking previous stories

---

## Task-to-Scenario Traceability

| Spec Scenario | Test Task(s) | Implementation Task(s) |
|---------------|-------------|----------------------|
| §10.1 Successful Job Creation | T018–T021 | T027–T030 |
| §10.2 Missing Required Field | T034 | T043–T046 |
| §10.3 Path Traversal | T035 | T009, T043 |
| §10.4 Source Equals Destination | T036 | T043 |
| §10.5 Redis Failure | T048 | T050 |
| §10.6 Event Grid Publish Failure | T049 | T051 |
| §10.7 Unsupported Content Type | T052 | T013, T057 |
| §10.8 Correlation ID | T061–T063 | T064–T065 |
| §10.9 Method Not Allowed | T053 | T060 |
| §10.10 Malformed Body | T054 | T015, T059 |
| §10.11 Empty Body | T055 | T014, T058 |
| §10.12 Oversized Body | T056 | (Kestrel default) |
| §10.13 Path Too Long | T037 | T009, T043 |
| §10.14 Disallowed Chars | T038 | T009, T043 |
| §10.15 Missing Leading Slash | T039 | T009, T043 |
| §10.16 Trailing Slash | T040 | T009, T043 |
| §10.17 Reserved File Name | T041 | T009, T043 |
| §10.18 Invalid blobReference | T042 | T045 |
| §10.19 Content Defaults Empty | T022 | T028 |

---

## Notes

- IJobsService is a mock until the jobs-service spec/NuGet package is created
- EventGridPublisherClient can be mocked in tests using a test double or Azure SDK's MockTransport
- All 4 endpoints follow the identical handler pattern — implement MoveEndpoint first to establish the pattern, then replicate
- Path validation is shared via PathValidator.cs — validators for each request model compose it with operation-specific rules
- Commit after each completed phase or user story checkpoint
