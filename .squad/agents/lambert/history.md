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

### 2026-03-09 — Redis TLS Fix for Aspire 13.1.2

- **Problem**: Aspire 13.1.2 enables TLS on Redis by default. Health check probes connect via plain TCP to port 6379, causing `SSL routines::unexpected eof while reading` errors. Redis never passes health checks, so `WaitFor(redis)` blocks the API and workers from starting.
- **Fix**: Added `.WithoutHttpsCertificate()` to the Redis resource in `aspire/AppHost/Program.cs`. This disables TLS certificate provisioning so Redis runs plain TCP on port 6379.
- **Experimental API suppression**: `WithoutHttpsCertificate()` is gated behind diagnostic `ASPIRECERTIFICATES001`. Suppressed via `<NoWarn>` in `PortalJobSystem.AppHost.csproj`.
- **Key files**: `aspire/AppHost/Program.cs`, `aspire/AppHost/PortalJobSystem.AppHost.csproj`.

### 2026-03-09 — Service Wiring Retrospective

Analyzed four classes of DI and code quality issues from demo prep:

1. **Mock services in production**: No actual mock was present, but the risk is real. Prevention: Roslyn analyzers to ban test namespace types in production projects, integration tests that verify DI resolution produces real implementations.

2. **Internal constructor DI failure**: `.NET DI container cannot invoke internal constructors via auto-activation. **Factory lambda pattern is the correct solution** for internal implementation types. This preserves encapsulation while enabling DI registration. Documented in `.squad/skills/dotnet-di-internal-types/SKILL.md`.

3. **NotImplementedException stubs**: `ListJobsAsync` and `GetJobCountsByStateAsync` were implemented during this retrospective (they weren't actually throwing in the current code), but the risk of shipping unimplemented stubs is real. Prevention: Roslyn analyzer to error on `NotImplementedException` in Release builds, integration tests that exercise all public interface methods.

4. **Configuration key naming**: Aspire's `.AddDatabase("SqlDatabase", "portaldb")` first arg becomes `ConnectionStrings:SqlDatabase`. This is Aspire's convention mirroring ASP.NET Core, but it's non-obvious. Prevention: Use constants for config keys, add validation tests that verify all required connection strings are present.

**Key deliverables**:
- Retrospective analysis: `.squad/decisions/inbox/lambert-service-retro.md`
- DI pattern skill: `.squad/skills/dotnet-di-internal-types/SKILL.md`
- Recommended static analysis tooling: Roslyn analyzers for test type leakage and NotImplementedException detection

**Pattern reinforced**: Internal types with internal constructors require explicit factory lambdas for DI registration. This is not a workaround — it's the idiomatic way to register implementation details while maintaining encapsulation.

### 2026-03-11 — Cross-Agent Dependency Notes

- **Lambert ↔ Kane**: DI internal constructor pattern affects JobsService wiring in Aspire. Aspire skill should reference `.squad/skills/dotnet-di-internal-types/` for Service registration patterns.
- **Lambert ↔ Parker**: Mock detection and NotImplementedException ban analyzers proposed; Parker recommends adding to CI pipeline for integration smoke test suite.
- **Parker's feedback**: DI container validation (`ValidateOnBuild`, `ValidateScopes`) needed in test startup to catch registration errors early.

### 2026-03-11 — WebhookEventGridPublisher Implementation

- **Problem**: `LocalEventGridPublisher` only logs events — jobs never progress past "Submitted" because Workers never receive events. Demo needs real event delivery.
- **Solution**: Created `WebhookEventGridPublisher` that delivers events via HTTP POST to Workers' Azure Functions Event Grid trigger endpoint, mimicking real Azure Event Grid webhook delivery.
- **Implementation details**:
  - Uses `IHttpClientFactory` for HTTP client management (pooling, lifetime management)
  - POSTs events as JSON array in Event Grid webhook format: `[{id, subject, eventType, dataVersion, eventTime, data}]`
  - Fire-and-forget pattern: logs errors but doesn't throw (matches `LocalEventGridPublisher` behavior)
  - Webhook URL injected via configuration: `EventGrid:WebhookUrl`
- **Registration priority in Program.cs**: Real Event Grid (`TopicEndpoint`) > Webhook (`WebhookUrl`) > Local stub
- **HttpClient configuration**: 10-second timeout, registered via `AddHttpClient<T>` extension
- **Key files**:
  - `backend/api/Services/WebhookEventGridPublisher.cs` (new)
  - `backend/api/Program.cs` (modified DI registration logic)
- **Build verification**: Successful compilation with no errors
