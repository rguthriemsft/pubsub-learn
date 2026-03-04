# Research: File Operations API

**Feature**: File Operations API  
**Date**: 2026-03-04  
**Spec**: [specs/api/file-operations.spec.md](../file-operations.spec.md)

---

## R1. Async Request-Reply Pattern

**Decision**: Implement the [Async Request-Reply pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/async-request-reply)
as defined in the spec — endpoints return 202 Accepted with a `statusUrl`
for polling. The `statusUrl` is a relative path (`/api/jobs/{jobId}/status`),
not an absolute URL.

**Rationale**: This is the standard Azure cloud design pattern for
long-running operations. The spec's handler workflow (§6) matches the
pattern exactly: accept request → create job → publish event → return
202 with status location. The Status API (separate spec) implements the
polling endpoint.

**Alternatives considered**:
- Webhooks (caller provides callback URL) — more complex, requires
  caller infrastructure, not suitable for SPA polling.
- WebSocket/SignalR push — explicitly out of scope (system.md §10),
  deferred to Phase 9 evolution exercise.

**Reference**: [Azure Cloud Design Patterns](https://learn.microsoft.com/en-us/azure/architecture/patterns/)

---

## R2. FastEndpoints Endpoint Pattern

**Decision**: Use `Endpoint<TRequest, TResponse>` (REPR pattern) with
`Post()` route configuration, `Validator<TRequest>` for FluentValidation,
and `SendAsync()` with status code 202 for success responses. Use a
`Group` class for the `/api/files` route prefix.

**Rationale**: FastEndpoints follows the REPR (Request-Endpoint-Response)
pattern — each endpoint is a self-contained class. Validators are
auto-discovered and auto-registered. Performance is on par with Minimal
APIs. The Group class provides a clean shared route prefix and shared
OpenAPI metadata for all four operation endpoints.

**Alternatives considered**:
- Minimal APIs — lighter but no built-in validation pipeline, requires
  manual wiring for FluentValidation.
- MVC Controllers — heavier, attribute-driven, slower in benchmarks.
- Carter — similar REPR concept but smaller ecosystem.

**Key patterns**:
- Shared `JobAcceptedResponse` model across all four endpoints.
- Each endpoint has its own request model and validator.
- `SendAsync(response, 202)` for the 202 Accepted return.
- `app.UseFastEndpoints(c => c.Errors.UseProblemDetails())` for
  RFC 7807 error responses.

---

## R3. Azure Event Grid SDK

**Decision**: Use `Azure.Messaging.EventGrid` NuGet package (v5.x stable)
with `EventGridPublisherClient`. Register as a singleton in DI. Use
`EventGridEvent` (standard schema, not CloudEvents). Authenticate with
`DefaultAzureCredential` for production, `AzureKeyCredential` for local dev.

**Rationale**: Official Azure SDK (track 2). Supports `EventGridEvent`
natively, has built-in retry via `Azure.Core` (exponential backoff,
3 retries by default), is thread-safe by design. The spec requires
standard Event Grid schema (constitution §4.7, event spec §4.1).

**Alternatives considered**:
- `Azure.Messaging.EventGrid.Namespaces` — for Event Grid Namespaces
  with pull delivery, different topology than Custom Topics.
- `Microsoft.Azure.EventGrid` (v3.x, legacy track 1) — deprecated.
- CloudEvents schema — viable but spec and event definitions use
  standard EventGridEvent schema.
- Direct REST calls — no retry, no auth helpers.

**Key patterns**:
- Singleton DI registration (thread-safe per SDK docs).
- `EventGridEvent(subject, eventType, dataVersion, data)` constructor.
- `SendEventAsync(event, ct)` for publishing.
- `RequestFailedException` on failure (check `.Status` for HTTP code).

**Failure handling** (per spec §6.1):
1. Catch `RequestFailedException` after retries are exhausted.
2. Log at Error level with jobId.
3. Best-effort delete of Redis job record via Jobs Service.
4. Return 500.

---

## R4. Input Validation Design

**Decision**: Use FluentValidation validators with regex for path format
validation. FastEndpoints collects all errors simultaneously by default
(all-at-once, not first-failure). Handle 415/405/empty-body via
pre-processors and exception handlers.

**Rationale**: FastEndpoints validators run all rules and return all
failures in a single response. This matches the spec requirement (§5.2)
that all failing fields appear in the `errors` object. Regex-based
path validation is declarative and testable as a shared constant.

**Alternatives considered**:
- Manual character-by-character validation — more verbose, harder to
  maintain.
- `CascadeMode.Stop` (first-failure-only) — forces multiple round-trips.
- Custom model binder for empty body — unnecessary complexity.

**Key patterns**:

Shared path validation constant:
```csharp
public static class PathRules
{
    public const int MaxLength = 1024;
    public const string AllowedCharsPattern = @"^[a-zA-Z0-9/\-_. ]+$";
    public const string LeadingSlashPattern = @"^/";
    public const string TraversalPattern = @"\.\.";
    public const string TrailingSlashPattern = @"/$";
}
```

Pre-validation gates (spec §6 steps 1a–1d):
| Gate | Mechanism |
|------|-----------|
| 405 Method Not Allowed | ASP.NET routing (automatic — POST-only endpoint) |
| 415 Unsupported Media Type | Global pre-processor checking `Content-Type` |
| Empty body (400) | Exception handler catching null model / `JsonException` |
| Malformed JSON (400) | Exception handler catching `JsonException` |
| Field validation (400) | FluentValidation via `Validator<TRequest>` |

---

## R5. Jobs Service Interface

**Decision**: The Jobs Service is consumed as a DI-injected interface
(`IJobsService`). The file operations API calls `CreateJobAsync()` which
returns a `JobId`. The API layer does NOT access Redis directly.

**Rationale**: System.md §6.2 and spec §2 are explicit — handlers MUST
use the Jobs Service for all Redis interactions. The Jobs Service is a
shared NuGet package (system.md §6.2) providing `CreateJobAsync`,
`TryDeleteAsync`, and state management methods.

**Open question (deferred to `jobs-service.spec.md`)**:
- Exact `IJobsService` method signatures.
- `CreateJobAsync` parameter shape (job type, parameters, correlation ID).
- Return type (job ID only, or full job record?).
- Thread safety guarantees.

**Decision for this plan**: Define the methods this feature *calls* in
the contracts (see `contracts/jobs-service-consumed.md`). The full
interface is owned by the `jobs-service.spec.md` — this feature spec
defines only what it consumes.

---

## R6. Correlation ID Handling

**Decision**: Extract `X-Correlation-ID` header in each endpoint handler.
If present, non-empty, and a valid GUID v4, use it as `correlationId`
in the `JobCreated` event. Otherwise, use the `jobId`.

**Rationale**: Spec §6.2 defines the behavior precisely. GUID format
validation uses `Guid.TryParse()` with dashed lowercase check.

**Key pattern**:
```csharp
var correlationId = request.Headers.TryGetValue("X-Correlation-ID", out var values)
    && Guid.TryParse(values.FirstOrDefault(), out var parsed)
    ? parsed
    : jobId;
```

---

## R7. Event Grid Publish Failure + Redis Cleanup

**Decision**: On Event Grid publish failure, attempt best-effort Redis
delete via `IJobsService.TryDeleteAsync(jobId)`. Log both failures.
Return 500.

**Rationale**: Spec §6.1 defines this sequence explicitly. The intent
is zero observable side effects on 500 — if cleanup succeeds, no orphan
exists; if cleanup fails, TTL expiry handles it (system.md §7.4,
24-hour default).

**ADR candidate**: This is a design decision worth recording — see
ADR-001 in the contracts directory.
