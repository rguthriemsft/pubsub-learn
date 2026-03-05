# Contract: JobRecord Read Model

**Feature**: Jobs Service
**Spec Reference**: §9

---

## Definition

```csharp
/// <summary>
/// Represents a job's current state, sourced from Redis or SQL fallback.
/// Callers MUST NOT expose the Source field to external API clients.
/// </summary>
public sealed record JobRecord
{
    public required Guid JobId { get; init; }
    public required string JobType { get; init; }
    public required JobState State { get; init; }
    public required JsonElement Parameters { get; init; }
    public required Guid CorrelationId { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; init; }
    public DateTimeOffset? FailedAt { get; init; }
    public JsonElement? Result { get; init; }
    public JsonElement? Error { get; init; }

    /// <summary>
    /// Data source: "redis" or "sql-fallback".
    /// Internal diagnostic field — MUST NOT be exposed to API clients.
    /// </summary>
    public required string Source { get; init; }
}
```

## Source Differences

| Aspect | Redis Source | SQL Fallback Source |
|--------|-------------|---------------------|
| `State` | Any (Submitted, Processing, Completed, Failed) | Terminal only (Completed or Failed) |
| `Result`/`Error` | Present only for terminal states | Always present |
| `Source` value | `"redis"` | `"sql-fallback"` |
| Data freshness | Live state | Historical (TTL-expired) |
