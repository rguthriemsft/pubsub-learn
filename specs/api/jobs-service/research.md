# Research: Jobs Service

**Feature**: Jobs Service
**Date**: 2026-03-04
**Spec**: [specs/api/jobs-service.spec.md](../jobs-service.spec.md)

---

## R1. StackExchange.Redis Hash Operations

**Decision**: Use StackExchange.Redis (`IConnectionMultiplexer` +
`IDatabase`) for all Redis interactions. Use Hash operations
(`HashSet`, `HashGet`, `HashGetAll`, `KeyDelete`, `KeyExpire`) for
the `job:{jobId}` keys.

**Rationale**: StackExchange.Redis is the standard .NET Redis client.
It provides native async support, connection multiplexing (singleton-safe),
and direct Hash operation methods. The `IDatabase` interface maps 1:1
to Redis commands.

**Alternatives considered**:
- `Microsoft.Extensions.Caching.StackExchangeRedis` — wraps Redis as
  `IDistributedCache` with string-only get/set. No Hash support;
  would require serializing the entire job record as a JSON string,
  losing the ability to read/update individual fields.
- `FreeRedis` — less mature ecosystem, fewer .NET integrations.

**Key patterns**:

```csharp
// Singleton registration (thread-safe)
services.AddSingleton<IConnectionMultiplexer>(sp =>
    ConnectionMultiplexer.Connect(configuration["ConnectionStrings:Redis"]!));

// Hash write (CreateJobAsync)
var db = _multiplexer.GetDatabase();
var entries = new HashEntry[]
{
    new("jobId", jobId.ToString()),
    new("state", "Submitted"),
    new("jobType", jobType),
    // ... other fields
};
await db.HashSetAsync($"job:{jobId}", entries);
await db.KeyExpireAsync($"job:{jobId}", TimeSpan.FromHours(ttlHours));

// Hash read single field (UpdateStateAsync WATCH check)
var state = await db.HashGetAsync($"job:{jobId}", "state");

// Hash read all (GetJobAsync)
var entries = await db.HashGetAllAsync($"job:{jobId}");
```

**NuGet package**: `StackExchange.Redis` (latest stable, currently 2.8.x)

---

## R2. WATCH/MULTI/EXEC Optimistic Locking

**Decision**: Use StackExchange.Redis' `CreateTransaction()` with
`AddCondition()` for the optimistic locking pattern in `UpdateStateAsync`.
This is the StackExchange.Redis equivalent of WATCH/MULTI/EXEC.

**Rationale**: The spec (§5.3 clarification) mandates WATCH/MULTI/EXEC
for atomic state transitions. StackExchange.Redis abstracts this as
`ITransaction` with `AddCondition(Condition.HashEqual(...))` — when
the condition fails, `ExecuteAsync()` returns `false`.

**Alternatives considered**:
- Lua scripting (`ScriptEvaluateAsync`) — atomic on the server, simpler
  retry logic, but harder to debug and test. The spec explicitly chose
  WATCH/MULTI/EXEC over Lua.
- No concurrency control — rejected in clarify session.

**Key pattern**:

```csharp
const int MaxRetries = 3;
for (int attempt = 0; attempt < MaxRetries; attempt++)
{
    var db = _multiplexer.GetDatabase();
    var currentState = await db.HashGetAsync(key, "state");

    // Validate transition
    if (!IsValidTransition(currentState, newState))
        throw new InvalidStateTransitionException(currentState, newState);

    var tran = db.CreateTransaction();
    tran.AddCondition(Condition.HashEqual(key, "state", currentState));
    _ = tran.HashSetAsync(key, updatedFields);
    _ = tran.KeyExpireAsync(key, ttl);

    if (await tran.ExecuteAsync())
        return; // Success
}
throw new ConcurrentStateTransitionException(jobId, MaxRetries);
```

**ADR candidate**: ADR-001 documents this decision.

---

## R3. Dapper vs EF Core for SQL Fallback

**Decision**: Use Dapper for the SQL fallback read in `GetJobAsync`.

**Rationale**: The Jobs Service performs a single read-only query by
primary key (`SELECT ... FROM Jobs WHERE JobId = @JobId`). Dapper is
ideal for this:
- Lightweight — no DbContext, no migration tracking, no change tracker.
- Direct SQL control — maps cleanly to a single `QuerySingleOrDefaultAsync`.
- No write operations — no need for EF Core's change tracking or migration
  features.
- The Jobs Service MUST NOT write to SQL (spec §2), making EF Core's
  primary value proposition (change tracking + migrations) irrelevant.

**Alternatives considered**:
- EF Core — overkill for one read-only query. Adds ~2MB of dependencies,
  migration infrastructure, and DbContext lifecycle management for zero
  write benefit.
- Raw `SqlCommand` / `SqlDataReader` — viable but Dapper provides the same
  thin mapping with less boilerplate.

**Key pattern**:

```csharp
using var connection = new SqlConnection(_connectionString);
var row = await connection.QuerySingleOrDefaultAsync<JobSqlRow>(
    "SELECT JobId, JobType, State, Parameters, CorrelationId, " +
    "CreatedAt, UpdatedAt, CompletedAt, FailedAt, Result, Error " +
    "FROM Jobs WHERE JobId = @JobId",
    new { JobId = jobId });
```

**NuGet package**: `Dapper` (latest stable, currently 2.1.x) +
`Microsoft.Data.SqlClient`

---

## R4. DI Extension Method Pattern

**Decision**: Implement `AddJobsService(IConfiguration)` as an extension
method on `IServiceCollection` in the NuGet package.

**Rationale**: This is the standard .NET library DI registration pattern
used by Microsoft's own packages (e.g., `AddStackExchangeRedisCache`,
`AddDbContext`). It encapsulates dependency registration and configuration
reading in one call.

**Key pattern**:

```csharp
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddJobsService(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConn = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Redis connection string required");
        var sqlConn = configuration.GetConnectionString("SqlDatabase")
            ?? throw new InvalidOperationException("SQL connection string required");
        var ttlHours = configuration.GetValue("JobsService:RedisTtlHours", 24);

        services.AddSingleton<IConnectionMultiplexer>(
            _ => ConnectionMultiplexer.Connect(redisConn));
        services.AddScoped<IJobsService>(sp =>
            new JobsService(
                sp.GetRequiredService<IConnectionMultiplexer>(),
                sqlConn,
                ttlHours,
                sp.GetRequiredService<ILogger<JobsService>>()));

        return services;
    }
}
```

---

## R5. System.Text.Json Serialization

**Decision**: Use `System.Text.Json` with default options for serializing
`parameters`, `result`, and `error` Hash fields.

**Rationale**: System.Text.Json is the .NET 10 default serializer. No
external dependency needed. The spec (§7.5) explicitly requires it.
Default options provide camelCase property naming (matching the JSON
conventions in event specs and API contracts).

**Key patterns**:
- `JsonSerializer.Serialize(parameters)` for write.
- `JsonSerializer.Deserialize<T>(hashValue)` for read.
- Timestamp format: `DateTimeOffset.UtcNow.ToString("O")` for ISO 8601.

---

## R6. NuGet Package Packaging

**Decision**: Build as a class library project with `<IsPackable>true</IsPackable>`.
The package is consumed locally via project reference during development
and can be published to a NuGet feed for production.

**Rationale**: System.md §6.2 requires the Jobs Service to be a NuGet
package for independent deployability. During the learning project,
local project references are sufficient. The `.csproj` should be
configured for eventual NuGet publishing.

**Key `.csproj` settings**:

```xml
<PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <IsPackable>true</IsPackable>
    <PackageId>PortalJobSystem.JobsService</PackageId>
    <Version>1.0.0</Version>
</PropertyGroup>
```

---

## R7. Testing Strategy

**Decision**: Unit tests for state machine logic and mapping; integration
tests with Redis testcontainers and SQL LocalDB for I/O operations.

**Rationale**: The state machine validation (§6) and JobRecord mapping
are pure logic — unit-testable without Redis. The WATCH/MULTI/EXEC
concurrency behavior and SQL fallback require real storage — integration
tests with testcontainers provide reliable, isolated test environments.

**Testing layers**:
| Layer | Tool | What It Tests |
|-------|------|---------------|
| Unit | xUnit + Moq | State machine transitions, JobRecord mapping, serialization |
| Integration (Redis) | xUnit + Testcontainers.Redis | HSET/HGET, TTL, WATCH/MULTI/EXEC concurrency |
| Integration (SQL) | xUnit + SQL LocalDB or Testcontainers.MsSql | Fallback query, missing job returns null |
