# Implementation Plan: File Operations API

**Branch**: `features/file-operations-spec` | **Date**: 2026-03-04 | **Spec**: [specs/api/file-operations.spec.md](../file-operations.spec.md)
**Input**: Feature specification from `specs/api/file-operations.spec.md`

## Summary

The File Operations API provides four POST endpoints (`/api/files/move`,
`/api/files/create`, `/api/files/upload`, `/api/files/delete`) that accept
user requests, validate input, create jobs via the Jobs Service in Redis,
publish `JobCreated` events to Event Grid, and return 202 Accepted with a
job ID for status polling. The endpoints are the system's command surface —
they initiate asynchronous work but never execute file operations directly.

The technical approach uses ASP.NET Web API with FastEndpoints for routing
and validation, built-in DI for the Jobs Service and Event Grid publisher,
and a shared handler pattern across all four operations.

## Technical Context

**Language/Version**: C# / .NET 10  
**Primary Dependencies**: ASP.NET Web API, FastEndpoints, Azure.Messaging.EventGrid SDK  
**Storage**: Azure Cache for Redis (via Jobs Service — this feature does not access Redis directly)  
**Testing**: xUnit, contract tests + integration tests  
**Target Platform**: Linux container (Azure App Service or Azure Functions host)  
**Project Type**: web-service  
**Performance Goals**: Sub-second endpoint response time at learning-project scale (10–99 jobs/min per system.md §7.5)  
**Constraints**: All I/O async/await; no synchronous blocking; nullable reference types enabled  
**Scale/Scope**: 4 endpoints × 1 handler pattern; learning project, single environment

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| # | Rule | Source | Status | Notes |
|---|------|--------|--------|-------|
| 1 | Spec is source of truth for behavior | Constitution §1.1 | ✅ PASS | Spec defines all contracts, validation, and handler workflow |
| 2 | No behavioral change without spec change | Constitution §1.3 | ✅ PASS | Feature spec exists and is approved through checklist |
| 3 | Feature spec defines responsibilities, I/O, constraints, acceptance scenarios | Constitution §2.3 | ✅ PASS | Spec §2, §4, §9, §10 cover all |
| 4 | Feature spec MUST NOT contain implementation details | Constitution §2.3 | ✅ PASS | Spec defines contracts and behavior, not code |
| 5 | All I/O async/await; no synchronous blocking | Constitution §6.1 | ✅ PASS | Spec §8.1, §9 require async |
| 6 | Built-in DI; no direct instantiation | Constitution §6.2 | ✅ PASS | Spec §3 declares built-in DI |
| 7 | Retry-safe handlers; idempotent writes | Constitution §6.3 | ✅ PASS | Spec §8.4 documents handlers are NOT idempotent (each creates new job) — this is by design per system.md §4.3 |
| 8 | Structured logging via ILogger | Constitution §6.4 | ✅ PASS | Spec §8.2 defines logging requirements |
| 9 | .NET 10, nullable refs, XML docs, no magic strings | Constitution §6.5 | ✅ PASS | Spec §3, §9 align |
| 10 | Consumption/serverless SKUs | Constitution §7.1 | ✅ PASS | Deferred to infrastructure spec |
| 11 | Contract tests for all API endpoints | Constitution §10.1 | ✅ PASS | Spec §10 defines 19 acceptance scenarios, each requiring automated tests |
| 12 | Agents have bounded responsibility | Constitution §5.1 | ✅ PASS | API Engineer agent scope covers this feature |

**Gate result**: ✅ All gates pass. No violations requiring justification.

**Post-design re-evaluation (Phase 1)**: ✅ All gates still pass. Design
decisions (FastEndpoints REPR pattern, singleton EventGridPublisherClient,
IJobsService DI injection, shared validation constants) introduce no
constitution violations. Specs and plan artifacts remain in separate
directory trees from source code.

## Project Structure

### Documentation (this feature)

```text
specs/api/file-operations/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/           # Phase 1 output
│   ├── request-models.md
│   ├── response-models.md
│   ├── jobs-service-consumed.md
│   ├── event-grid-publisher.md
│   └── adr-001-publish-failure-cleanup.md
└── tasks.md             # Phase 2 output (/speckit.tasks command)
```

### Source Code (repository root)

```text
backend/
├── api/
│   ├── Endpoints/
│   │   ├── MoveEndpoint.cs
│   │   ├── CreateEndpoint.cs
│   │   ├── UploadEndpoint.cs
│   │   └── DeleteEndpoint.cs
│   ├── Models/
│   │   ├── Requests/
│   │   │   ├── MoveRequest.cs
│   │   │   ├── CreateRequest.cs
│   │   │   ├── UploadRequest.cs
│   │   │   └── DeleteRequest.cs
│   │   └── Responses/
│   │       ├── JobAcceptedResponse.cs
│   │       └── ProblemDetailsResponse.cs
│   ├── Validators/
│   │   ├── PathValidator.cs
│   │   ├── MoveRequestValidator.cs
│   │   ├── CreateRequestValidator.cs
│   │   ├── UploadRequestValidator.cs
│   │   └── DeleteRequestValidator.cs
│   ├── Services/
│   │   └── IEventGridPublisher.cs
│   └── Program.cs
tests/
├── contract/
│   └── FileOperations/
│       ├── MoveEndpointContractTests.cs
│       ├── CreateEndpointContractTests.cs
│       ├── UploadEndpointContractTests.cs
│       └── DeleteEndpointContractTests.cs
├── integration/
│   └── FileOperations/
│       └── HandlerWorkflowTests.cs
└── unit/
    └── FileOperations/
        ├── PathValidatorTests.cs
        └── BlobReferenceValidatorTests.cs
```

**Structure Decision**: Web application structure following constitution §9.
API code lives in `backend/api/`. All tests are in `tests/` organized by type.
The Jobs Service is a separate shared library (NuGet package per system.md §6.2)
consumed via DI — it is NOT part of this project structure.

## Complexity Tracking

No constitution violations detected. No justifications required.
