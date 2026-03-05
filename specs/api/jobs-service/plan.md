# Implementation Plan: Jobs Service

**Branch**: `features/file-operations-spec` | **Date**: 2026-03-04 | **Spec**: [specs/api/jobs-service.spec.md](../jobs-service.spec.md)
**Input**: Feature specification from `specs/api/jobs-service.spec.md`

## Summary

The Jobs Service is a shared C# NuGet package library that provides
`IJobsService` — the sole interface for managing job lifecycle state
in Redis with SQL read fallback. It exposes 4 methods (`CreateJobAsync`,
`GetJobAsync`, `UpdateStateAsync`, `TryDeleteAsync`) consumed by 3 layers
(Operation APIs, Worker Functions, Status API) via dependency injection.

The technical approach uses StackExchange.Redis with Hash data structures,
WATCH/MULTI/EXEC optimistic locking for atomic state transitions,
Dapper for SQL fallback reads, and a DI extension method pattern for
NuGet package registration.

## Technical Context

**Language/Version**: C# / .NET 10
**Primary Dependencies**: StackExchange.Redis, Dapper, System.Text.Json
**Storage**: Azure Cache for Redis (Hash), Azure SQL Database (read-only fallback)
**Testing**: xUnit, unit tests + integration tests with Redis testcontainers
**Target Platform**: Shared NuGet package (class library, no hosting)
**Project Type**: library
**Performance Goals**: Single-digit millisecond Redis ops at learning-project scale
**Constraints**: All I/O async/await; no synchronous blocking; nullable reference types enabled; no SQL writes
**Scale/Scope**: 4 methods × 3 consumers; learning project, single environment

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| # | Rule | Source | Status | Notes |
|---|------|--------|--------|-------|
| 1 | Spec is source of truth | Constitution §1.1 | ✅ PASS | Spec defines all contracts and behavior |
| 2 | No behavioral change without spec change | Constitution §1.3 | ✅ PASS | Spec exists, clarified, pending checklist |
| 3 | Feature spec defines responsibilities, I/O, constraints, scenarios | Constitution §2.3 | ✅ PASS | Spec §2, §5, §12, §13 cover all |
| 4 | Feature spec MUST NOT contain implementation details | Constitution §2.3 | ✅ PASS | Spec defines contracts; Redis Hash is a data structure choice |
| 5 | All I/O async/await | Constitution §6.1 | ✅ PASS | Spec §11.1 requires async |
| 6 | Built-in DI; no direct instantiation | Constitution §6.2 | ✅ PASS | Spec §10 defines DI registration |
| 7 | Retry-safe handlers | Constitution §6.3 | ✅ PASS | WATCH/MULTI/EXEC handles concurrency; callers handle infrastructure retry |
| 8 | Structured logging via ILogger | Constitution §6.4 | ✅ PASS | Spec §11.2 defines logging requirements |
| 9 | .NET 10, nullable refs, XML docs, no magic strings | Constitution §6.5 | ✅ PASS | Spec §3, §12 align |
| 10 | Consumption/serverless SKUs | Constitution §7.1 | ✅ PASS | Redis Basic C0, SQL Serverless per spec §3 |
| 11 | Tests for all public methods | Constitution §10 | ✅ PASS | Spec §13 defines 16 acceptance scenarios |
| 12 | Specs and source in separate trees | Constitution §9.1 | ✅ PASS | Plan artifacts in specs/, code in shared/ or backend/ |

**Gate result**: ✅ All gates pass. No violations requiring justification.

**Post-design re-evaluation (Phase 1)**: ✅ All gates still pass. Design
decisions (StackExchange.Redis singleton, Dapper for SQL reads,
WATCH/MULTI/EXEC for atomicity) introduce no constitution violations.

## Project Structure

### Documentation (this feature)

```text
specs/api/jobs-service/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/           # Phase 1 output
│   ├── ijobs-service.md
│   ├── job-record.md
│   ├── exceptions.md
│   └── adr-001-watch-multi-exec.md
└── tasks.md             # Phase 2 output (/speckit.tasks command)
```

### Source Code (repository root)

```text
shared/
└── JobsService/
    ├── JobsService.csproj
    ├── IJobsService.cs
    ├── JobsService.cs
    ├── Models/
    │   ├── JobRecord.cs
    │   ├── JobState.cs
    │   └── JobParameters/
    │       ├── MoveParameters.cs
    │       ├── CreateParameters.cs
    │       ├── UploadParameters.cs
    │       └── DeleteParameters.cs
    ├── Exceptions/
    │   ├── InvalidStateTransitionException.cs
    │   └── ConcurrentStateTransitionException.cs
    ├── Redis/
    │   ├── RedisJobRepository.cs
    │   └── RedisConstants.cs
    ├── Sql/
    │   ├── SqlJobFallbackReader.cs
    │   └── SqlConstants.cs
    └── Extensions/
        └── ServiceCollectionExtensions.cs
tests/
├── unit/
│   └── JobsService/
│       ├── StateMachineTests.cs
│       ├── JobRecordMappingTests.cs
│       └── SerializationTests.cs
└── integration/
    └── JobsService/
        ├── RedisJobRepositoryTests.cs
        ├── SqlFallbackReaderTests.cs
        └── ConcurrencyTests.cs
```

**Structure Decision**: Library project in `shared/JobsService/` (not
`backend/api/` — this is a NuGet package consumed by multiple projects).
Tests in `tests/` organized by type per constitution §10.5.

## Complexity Tracking

No constitution violations detected. No justifications required.
