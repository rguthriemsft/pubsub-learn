# Project Context

- **Owner:** Richard Guthrie
- **Project:** Portal job processing system — C#/.NET 10, ASP.NET FastEndpoints, Azure Event Grid, Redis, Azure SQL
- **Stack:** C# 14, .NET 10, FastEndpoints, Azure Event Grid, Redis, Azure SQL, GitHub Spec Kit
- **Created:** 2026-03-07

## Learnings

<!-- Append new learnings below. Each entry is something lasting about the project. -->

### 2026-03-07 — Jobs Service Phase 1 + Phase 2

- **Solution format**: .NET 10 uses `.slnx` (XML-based) by default, not `.sln`. The command `dotnet new sln` creates `PortalJobSystem.slnx`.
- **Project structure**: Class library at `shared/JobsService/`, unit tests at `tests/unit/JobsService/`, integration tests at `tests/integration/JobsService/`.
- **NuGet packages**: StackExchange.Redis, Dapper, Microsoft.Data.SqlClient, DI/Config/Logging abstractions, Configuration.Binder (needed for `GetValue<T>`).
- **Key types created**:
  - `JobState` enum: Submitted, Processing, Completed, Failed
  - `JobRecord` sealed record: uses `JsonElement` for Parameters/Result/Error fields
  - `StateMachine`: pure static validation — switch expression on (currentState, newState) tuple
  - `IJobsService`: 4 methods (Create, Get, UpdateState, TryDelete), all async with CancellationToken
  - `RedisJobRepository` / `SqlJobFallbackReader`: internal shells, not exposed publicly
  - `ServiceCollectionExtensions.AddJobsService`: DI registration using Options records
- **DI pattern**: RedisJobRepository and SqlJobFallbackReader use internal `Options` records for configuration injection. IConnectionMultiplexer is singleton. JobsService is scoped.
- **State machine matrix**: Submitted→Processing, Processing→Completed, Processing→Failed. Everything else is invalid. Completed and Failed are terminal.
- **ADR-001**: WATCH/MULTI/EXEC chosen over Lua scripting for debuggability. Max 3 retries.
- **No SQL writes**: Jobs Service only reads from SQL as fallback. Worker Functions own SQL writes.
