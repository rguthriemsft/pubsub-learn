# Data Model: Jobs Service

**Feature**: Jobs Service
**Date**: 2026-03-04
**Spec**: [specs/api/jobs-service.spec.md](../jobs-service.spec.md)

---

## 1. JobRecord (Read Model)

The primary entity returned by `GetJobAsync`. Represents a job's
current state regardless of source (Redis or SQL).

| Field | C# Type | Nullable | Source | Spec Reference |
|-------|---------|----------|--------|----------------|
| `JobId` | `Guid` | No | Both | §9 |
| `JobType` | `string` | No | Both | §9 |
| `State` | `JobState` | No | Both | §9 |
| `Parameters` | `JsonElement` | No | Both | §9 |
| `CorrelationId` | `Guid` | No | Both | §9 |
| `CreatedAt` | `DateTimeOffset` | No | Both | §9 |
| `UpdatedAt` | `DateTimeOffset` | No | Both | §9 |
| `CompletedAt` | `DateTimeOffset?` | Yes | Both | §9 |
| `FailedAt` | `DateTimeOffset?` | Yes | Both | §9 |
| `Result` | `JsonElement?` | Yes | Both | §9 |
| `Error` | `JsonElement?` | Yes | Both | §9 |
| `Source` | `string` | No | Set by service | §9 |

**Note on `Parameters`, `Result`, `Error` types**: The spec defines
these as `object` but for the read model they should be `JsonElement`
(or `JsonDocument`) to avoid deserializing into unknown types. Callers
deserialize to their known parameter types as needed.

---

## 2. JobState (Enum)

```csharp
public enum JobState
{
    Submitted,
    Processing,
    Completed,
    Failed
}
```

State transition matrix (spec §6):

| From \ To | Submitted | Processing | Completed | Failed |
|-----------|-----------|------------|-----------|--------|
| Submitted | ❌ | ✅ | ❌ | ❌ |
| Processing | ❌ | ❌ | ✅ | ✅ |
| Completed | ❌ | ❌ | ❌ | ❌ |
| Failed | ❌ | ❌ | ❌ | ❌ |

---

## 3. Redis Hash → JobRecord Mapping

| Redis Hash Field | C# Property | Conversion |
|-----------------|-------------|------------|
| `jobId` | `JobId` | `Guid.Parse(value)` |
| `jobType` | `JobType` | Direct string |
| `state` | `State` | `Enum.Parse<JobState>(value)` |
| `parameters` | `Parameters` | `JsonDocument.Parse(value).RootElement` |
| `correlationId` | `CorrelationId` | `Guid.Parse(value)` |
| `createdAt` | `CreatedAt` | `DateTimeOffset.Parse(value)` |
| `updatedAt` | `UpdatedAt` | `DateTimeOffset.Parse(value)` |
| `completedAt` | `CompletedAt` | `DateTimeOffset.Parse(value)` or null |
| `failedAt` | `FailedAt` | `DateTimeOffset.Parse(value)` or null |
| `result` | `Result` | `JsonDocument.Parse(value).RootElement` or null |
| `error` | `Error` | `JsonDocument.Parse(value).RootElement` or null |
| (set by service) | `Source` | `"redis"` |

---

## 4. SQL Row → JobRecord Mapping

| SQL Column | C# Property | Notes |
|-----------|-------------|-------|
| `JobId` | `JobId` | `uniqueidentifier` PK |
| `JobType` | `JobType` | `nvarchar(20)` |
| `State` | `State` | `nvarchar(20)` — always `Completed` or `Failed` |
| `Parameters` | `Parameters` | `nvarchar(max)` — JSON string |
| `CorrelationId` | `CorrelationId` | `uniqueidentifier` |
| `CreatedAt` | `CreatedAt` | `datetimeoffset` |
| `UpdatedAt` | `UpdatedAt` | `datetimeoffset` |
| `CompletedAt` | `CompletedAt` | `datetimeoffset` — always present in SQL |
| `FailedAt` | `FailedAt` | `datetimeoffset` — always present in SQL |
| `Result` | `Result` | `nvarchar(max)` — JSON string, null for Failed |
| `Error` | `Error` | `nvarchar(max)` — JSON string, null for Completed |
| (set by service) | `Source` | `"sql-fallback"` |

The SQL table schema is owned by `specs/worker/file-workers.spec.md`.
The Jobs Service depends on it but does not create or migrate it.

---

## 5. Exceptions

| Exception | Thrown By | When |
|-----------|----------|------|
| `InvalidStateTransitionException` | `UpdateStateAsync` | State transition violates §6 rules |
| `ConcurrentStateTransitionException` | `UpdateStateAsync` | WATCH/MULTI/EXEC failed after 3 retries |

Both exceptions include `JobId`, `CurrentState`, and `RequestedState`
properties for diagnostic logging.

---

## 6. Constants

| Constant | Value | Source |
|----------|-------|--------|
| `RedisKeyPrefix` | `"job:"` | Spec §7.1 |
| `DefaultTtlHours` | `24` | Spec §7.4 |
| `MaxWatchRetries` | `3` | Spec §5.3 clarification |
| `RedisSource` | `"redis"` | Spec §9 |
| `SqlFallbackSource` | `"sql-fallback"` | Spec §9 |
| `ConfigKeyTtl` | `"JobsService:RedisTtlHours"` | Spec §7.4 |
| `ConfigKeyRedisConn` | `"ConnectionStrings:Redis"` | Spec §10 |
| `ConfigKeySqlConn` | `"ConnectionStrings:SqlDatabase"` | Spec §10 |

---

## 7. Configuration

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| `ConnectionStrings:Redis` | string | (required) | Redis connection string |
| `ConnectionStrings:SqlDatabase` | string | (required) | SQL connection string |
| `JobsService:RedisTtlHours` | int | 24 | TTL for Redis job keys in hours |
