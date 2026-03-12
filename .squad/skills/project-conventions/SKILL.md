---
name: "project-conventions"
description: "Core conventions and patterns for the Portal Job System codebase"
domain: "project-conventions"
confidence: "high"
source: "earned"
---

## Context

Portal Job System is an event-driven file operations platform built with
.NET 10, Azure Functions, Redis, SQL Server, and React 19. All development
follows the constitution at `specs/constitution.md`. This skill captures
the cross-cutting conventions that apply to every part of the codebase.

## Patterns

### Error Handling

- API endpoints use try/catch for `CreateJobAsync` (log + rethrow) and
  `SendEventAsync` (log + `TryDeleteAsync` cleanup + rethrow)
- Global exception handler in `Program.cs` returns RFC 9457 ProblemDetails
- Workers use Polly resilience pipelines with 3 retries and exponential backoff
- All error codes are constants in `backend/workers/Models/ErrorCodes.cs`

### Testing

- **Framework**: xUnit 2.9.3 (backend), Vitest (portal)
- **Mocking**: NSubstitute 5.3.0 for all .NET mocks
- **Test locations**: `tests/unit/`, `tests/contract/`, `tests/integration/`, `portal/src/__tests__/`
- **Build command**: `dotnet build`
- **Test command**: `dotnet test --filter "FullyQualifiedName!~Integration"`
- **Portal tests**: `cd portal && npm test`
- No "Arrange", "Act", "Assert" comments in test methods

### Code Style

- PascalCase for public members, camelCase for private fields
- File-scoped namespaces
- `is null` / `is not null` instead of `== null` / `!= null`
- XML doc comments on public APIs
- Semantic log message templates: `Log.Information("Created job {JobId}", jobId)`
- Event types use past tense: `JobCreated`, `JobCompleted`, `JobFailed`

### File Structure

```
backend/api/         → File Operations API (FastEndpoints)
backend/workers/     → Azure Functions workers
shared/JobsService/  → Shared job management library
portal/              → React 19 + Fluent UI portal
aspire/              → .NET Aspire orchestration
infra/               → Bicep infrastructure-as-code
specs/               → All specifications (constitution, features)
tests/               → All .NET test projects
docs/                → Documentation, retro, demo script
```

### Constitution Compliance

Every change must cite the relevant constitution section. Key rules:
- §6.1 Async-First: No `Task.Wait()`, no `.Result`
- §6.4 Observability: Every service calls `AddServiceDefaults()`
- §7 Cost Discipline: Only approved SKUs in the constitution's table
- §8.1 Spec-First: Spec before code, always
- §8.4 YOLO Prohibition: Agents refuse implementation without specs

## Examples

```csharp
// Endpoint pattern (FastEndpoints REPR)
public class MoveEndpoint : Endpoint<MoveFileRequest, FileOperationResponse>
{
    public override void Configure()
    {
        Post("/move");
        Group<FileOperationsGroup>();
        AllowAnonymous();
    }

    public override async Task HandleAsync(MoveFileRequest req, CancellationToken ct)
    {
        var job = await jobsService.CreateJobAsync("move", req.ToMetadata(), ct);
        var response = new FileOperationResponse { JobId = job.Id };
        await HttpContext.Response.SendAsync(response, 202, cancellation: ct);
    }
}
```

## Anti-Patterns

- **Blocking async calls** — `Task.Wait()`, `.Result`, `Task.GetAwaiter().GetResult()` are prohibited (§6.1)
- **Hardcoded connection strings** — Aspire injects them via service discovery
- **Hardcoded CSS colors** — Use Fluent UI design tokens (`tokens.colorNeutralBackground1`)
- **YOLO development** — Building before specifying. Constitution §8.4 prohibits this.
- **`SELECT *` queries** — Use explicit column projections for performance
