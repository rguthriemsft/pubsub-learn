# Data Model: Integration Testing

**Feature**: Integration Testing
**Date**: 2026-03-13
**Purpose**: Define test entities, fixture patterns, and state transitions

---

## 1. Core Domain Entities Under Test

These entities already exist in the production codebase. Integration tests exercise
them against real infrastructure rather than mocks.

### 1.1 JobRecord

**Source**: `shared/JobsService/Models/`

| Field | Type | Storage | Notes |
|-------|------|---------|-------|
| JobId | Guid | Redis hash + SQL PK | Assigned at creation, immutable |
| JobType | string | Redis hash + SQL | One of: `move`, `create`, `upload`, `delete` |
| State | JobState (enum) | Redis hash + SQL | State machine enforced |
| Parameters | JsonElement | Redis hash (JSON string) + SQL (nvarchar(max)) | Operation-specific |
| CorrelationId | Guid | Redis hash + SQL | End-to-end tracing |
| CreatedAt | DateTimeOffset | Redis hash + SQL | ISO 8601 |
| UpdatedAt | DateTimeOffset | Redis hash + SQL | Updated on every state change |
| CompletedAt | DateTimeOffset? | Redis hash + SQL | Set when State = Completed |
| FailedAt | DateTimeOffset? | Redis hash + SQL | Set when State = Failed |
| Result | JsonElement? | Redis hash + SQL | Operation result (Completed only) |
| Error | JsonElement? | Redis hash + SQL | Error details (Failed only) |
| Source | string | Computed | `"redis"` or `"sql-fallback"` |

### 1.2 JobState Enum

**Source**: `shared/JobsService/Models/JobState.cs`

```
Submitted → Processing → Completed
                       → Failed
Submitted → Failed (infrastructure error)
```

### 1.3 Redis Key Scheme

- Key pattern: `job:{jobId}` (e.g., `job:a1b2c3d4-...`)
- Data structure: Redis Hash (field-value pairs)
- TTL: Configurable, default 24 hours
- Concurrency: WATCH/MULTI/EXEC transactions

### 1.4 SQL Schema

**Source**: `infra/sql/init-jobs-table.sql`

```sql
[dbo].[Jobs] (
    JobId          uniqueidentifier  NOT NULL  (PK),
    JobType        nvarchar(20)      NOT NULL,
    State          nvarchar(20)      NOT NULL,
    Parameters     nvarchar(max)     NOT NULL,
    CorrelationId  uniqueidentifier  NOT NULL,
    CreatedAt      datetimeoffset    NOT NULL,
    UpdatedAt      datetimeoffset    NOT NULL,
    CompletedAt    datetimeoffset    NULL,
    FailedAt       datetimeoffset    NULL,
    Result         nvarchar(max)     NULL,
    Error          nvarchar(max)     NULL
)
```

Indexes: `IX_Jobs_State` (State), `IX_Jobs_CreatedAt` (CreatedAt DESC)

---

## 2. Event Entities Under Test

### 2.1 Event Grid Envelope (all events)

**Source**: Constitution §4.7, Azure.Messaging.EventGrid SDK

| Field | Type | Required | Validation |
|-------|------|----------|------------|
| id | string (GUID) | YES | Globally unique |
| eventType | string | YES | `PortalJobSystem.Jobs.{EventName}` |
| subject | string | YES | Resource identifier |
| eventTime | string (ISO 8601) | YES | Event occurrence time |
| dataVersion | string | YES | Must match spec version (`1.0`) |
| data | object | YES | Event-specific payload |

### 2.2 JobCreated Data

**Source**: `specs/events/job-created.md`

| Field | Type | Required |
|-------|------|----------|
| jobId | GUID | YES |
| jobType | string | YES |
| source | string | YES |
| submittedAt | ISO 8601 | YES |
| submittedBy | string | YES |
| parameters | object | YES |
| correlationId | GUID | YES |

### 2.3 JobStarted Data

**Source**: `specs/events/job-started.md`

| Field | Type | Required |
|-------|------|----------|
| jobId | GUID | YES |
| jobType | string | YES |
| source | string | YES |
| startedAt | ISO 8601 | YES |
| workerInstance | string | MAY |
| correlationId | GUID | YES |

### 2.4 JobCompleted Data

**Source**: `specs/events/job-completed.md`

| Field | Type | Required |
|-------|------|----------|
| jobId | GUID | YES |
| jobType | string | YES |
| source | string | YES |
| completedAt | ISO 8601 | YES |
| duration | ISO 8601 | YES |
| result | object | YES |
| correlationId | GUID | YES |

### 2.5 JobFailed Data

**Source**: `specs/events/job-failed.md`

| Field | Type | Required |
|-------|------|----------|
| jobId | GUID | YES |
| jobType | string | YES |
| source | string | YES |
| failedAt | ISO 8601 | YES |
| duration | ISO 8601 | YES |
| error.code | string | YES |
| error.message | string | YES |
| error.category | string | YES |
| error.retryable | boolean | YES |
| error.details | string | MAY |
| correlationId | GUID | YES |

---

## 3. Test Infrastructure Entities

These are new entities created for test support.

### 3.1 SQL Container Fixture

**Purpose**: Manage MsSqlContainer lifecycle for test classes

| Property | Value |
|----------|-------|
| Image | mcr.microsoft.com/mssql/server:2022-latest |
| Init Script | `infra/sql/init-jobs-table.sql` |
| Database | `portaldb` |
| Lifecycle | `IAsyncLifetime` per test class |
| Connection | `SqlConnection` from `GetConnectionString()` |

### 3.2 Redis Container Fixture (existing pattern)

**Purpose**: Manage RedisContainer lifecycle for test classes

| Property | Value |
|----------|-------|
| Image | redis:7-alpine |
| Lifecycle | `IAsyncLifetime` per test class |
| Connection | `IConnectionMultiplexer` from `GetConnectionString()` |
| Repository | `RedisJobRepository(multiplexer, Options(24))` |

### 3.3 Test Event Builder

**Purpose**: Create valid and invalid EventGridEvent objects for tests

| Method | Returns | Purpose |
|--------|---------|---------|
| `CreateValidJobCreatedEvent(...)` | `EventGridEvent` | Valid event with all required fields |
| `CreateJobCreatedEventMissingField(field)` | `EventGridEvent` | Event missing a specific field |
| `CreateEventWithWrongType()` | `EventGridEvent` | Event with unrecognized eventType |
| `CreateEventWithInvalidVersion()` | `EventGridEvent` | Event with wrong dataVersion |
| `CreateMalformedPayload()` | `string` | Invalid JSON for deserialization tests |

---

## 4. State Transitions Under Test

### 4.1 Happy Path (Completed)

```
1. API creates job      → Redis: job:{id} state=Submitted, TTL=24h
2. Worker receives event → Redis: job:{id} state=Processing
3. Worker executes op    → (file system operation)
4. Worker completes      → Redis: job:{id} state=Completed, completedAt set
                         → SQL: INSERT INTO Jobs (State='Completed', Result=...)
5. Status API reads      → Redis: returns Completed record
```

### 4.2 Failure Path

```
1. API creates job      → Redis: job:{id} state=Submitted
2. Worker receives event → Redis: job:{id} state=Processing
3. Worker fails          → Redis: job:{id} state=Failed, failedAt set
                         → SQL: INSERT INTO Jobs (State='Failed', Error=...)
4. Status API reads      → Redis: returns Failed record
```

### 4.3 SQL Fallback Path

```
1. Job completes normally → Redis: state=Completed + SQL: persisted
2. Redis TTL expires      → Redis: key deleted
3. Status API reads       → Redis: null → SQL: returns Completed record (Source="sql-fallback")
```

### 4.4 Idempotency Path

```
1. Worker processes event → Redis: Submitted → Processing → Completed
2. Same event redelivered → IdempotencyGuard detects duplicate → no state change
                          → SQL: no duplicate record
```

### 4.5 Redis Failure Path

```
1. Worker processes event → Redis: state=Processing
2. Redis becomes unavailable
3. Worker retries state update → Polly exponential backoff (N retries)
4. All retries exhausted → SQL: INSERT (State='Failed', Error=REDIS_WRITE_FAILED)
                         → Publishes JobFailed event with code REDIS_WRITE_FAILED
```

---

## 5. Relationship Map

```
                 ┌─────────────┐
                 │ EventGrid   │
                 │  Event      │
                 │ (envelope)  │
                 └──────┬──────┘
                        │ contains
                        ▼
                 ┌─────────────┐
                 │ Event Data  │
                 │ (JobCreated │
                 │  JobStarted │
                 │  etc.)      │
                 └──────┬──────┘
                        │ references
                        ▼
    ┌───────────────────────────────────────┐
    │              JobRecord                │
    │  ┌─────────┐  ┌──────────┐           │
    │  │  Redis   │  │   SQL    │           │
    │  │  (live)  │──│(durable) │           │
    │  └─────────┘  └──────────┘           │
    │     Primary      Fallback             │
    │     read/write   read-only            │
    └───────────────────────────────────────┘
                        │
                        │ tracked by
                        ▼
                 ┌─────────────┐
                 │  JobState   │
                 │  (enum)     │
                 │  Submitted  │
                 │  Processing │
                 │  Completed  │
                 │  Failed     │
                 └─────────────┘
```
