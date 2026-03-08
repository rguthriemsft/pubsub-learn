# API Contract Review — File Operations API

**Reviewer:** Dallas (API Reviewer)
**Branch:** features/file-operations-spec
**Date:** 2025-07-24
**Requested by:** Richard Guthrie

## Verdict

The implementation is structurally sound — four endpoints follow the REPR pattern correctly, validators cover the full §7.1 path ruleset, and the pre-processor pipeline enforces the spec's gate ordering (415 → empty body → malformed JSON → field validation). Response shapes for 202 and 400 match the contract. That said, there are five findings that need attention before merge, ranked by impact.

---

## Top 5 Findings (Ranked by Impact)

### 1. CRITICAL — Missing Failure-Path Tests (§10.5, §10.6)

**What the spec says:** Every acceptance scenario in §10 MUST be verified by at least one automated test. §10.5 covers Redis failure during job creation (→ 500, no event published). §10.6 covers Event Grid publish failure (→ log error, best-effort job cleanup, 500).

**What's missing:** No contract test simulates a `IJobsService.CreateJobAsync` throwing an exception, and no test simulates `IEventGridPublisher.SendEventAsync` throwing. These are the two most important resilience paths in the entire handler workflow — the cleanup-on-publish-failure logic in every endpoint's `TryCleanupJobAsync` is completely untested.

**Why it matters:** The Event Grid failure path includes a compensating action (delete the orphaned job from Redis). If that logic regresses, orphaned jobs accumulate silently. Without a test, you can't prove the spec's §6.1 contract is met.

**Recommendation:** Add tests that configure `NSubstitute` mocks to throw on `CreateJobAsync` (verify 500, no event published) and on `SendEventAsync` (verify 500, verify `TryDeleteAsync` was called). Both scenarios exist in every endpoint — testing on one endpoint with a shared pattern is sufficient.

---

### 2. HIGH — Missing Correlation ID Propagation Tests (§10.8)

**What the spec says:** When `X-Correlation-ID` is a valid GUID, the event's `correlationId` field MUST match it. When absent or invalid, it MUST equal the `jobId`.

**What's implemented:** `CorrelationIdMiddleware` correctly extracts or generates the ID. Each endpoint reads it from `HttpContext.Items["CorrelationId"]` and passes it to `CreateJobAsync` and includes it in the Event Grid event payload.

**What's missing:** No test verifies the actual event payload's `correlationId` field. The middleware is tested indirectly (it runs), but the contract between the header value and the published event data is never asserted. A request without the header is also never tested to confirm fallback to `jobId`.

**Recommendation:** Add two tests — one sending `X-Correlation-ID: <known-guid>` and asserting the captured event payload contains that GUID, and one omitting the header and asserting the event's `correlationId` equals the returned `jobId`.

---

### 3. MEDIUM — Magic Strings Across All Endpoint Handlers (§9 Violation)

**What the spec says:** "Magic strings and numbers are prohibited — use constants (constitution §6.5)."

**What's in the code:** Every endpoint handler contains repeated hardcoded strings:

| String | Occurrences | Used In |
|---|---|---|
| `"create"` / `"move"` / etc. | 5× per endpoint | jobType arg, event payload, log messages |
| `"portal-user"` | 1× per endpoint | submittedBy in event |
| `"PortalJobSystem.Jobs.JobCreated"` | 1× per endpoint | Event Grid event type |
| `"1.0"` | 1× per endpoint | Event Grid data version |
| `"/api/jobs/{jobId}/status"` template | 1× per endpoint | statusUrl construction |

These are scattered across four files. If the event type string changes, you must find-and-replace in four places.

**Recommendation:** Extract a `FileOperationConstants` static class with `JobTypes`, `EventTypes`, `EventDataVersion`, `SubmittedByDefault`, and a `StatusUrlTemplate` method. This is a low-risk refactor that directly addresses a spec prohibition.

---

### 4. MEDIUM — Validation Error Field Name Casing Is Unverified

**What the spec says (§5.2):** The `errors` object uses camelCase keys: `"sourcePath"`, `"destinationPath"`.

**What's in the tests:** Every assertion uses `StringComparison.OrdinalIgnoreCase` — for example `Assert.Contains("SourcePath", body, StringComparison.OrdinalIgnoreCase)`. This means the tests pass whether the key is `"SourcePath"`, `"sourcePath"`, or `"SOURCEPATH"`.

**Why it matters:** API consumers parse the `errors` object keys to map validation failures to form fields. If FastEndpoints serializes the key as `"SourcePath"` (PascalCase, matching the C# property name) instead of `"sourcePath"` (camelCase, matching the spec and JSON convention), the SPA's error mapping breaks silently. The tests provide zero protection against this drift.

**Recommendation:** Add at least one test per endpoint that deserializes the 400 response and asserts the exact key casing in the `errors` dictionary — e.g., `Assert.True(errors.TryGetProperty("sourcePath", out _))` without case-insensitive comparison.

---

### 5. LOW — No CORS Configuration (§8.3)

**What the spec says:** "CORS MUST restrict origins to the Portal SPA domain. Allowed methods MUST include POST and OPTIONS. Allowed headers MUST include Content-Type and X-Correlation-ID."

**What's in Program.cs:** No `AddCors()` / `UseCors()` calls. No CORS policy is defined.

**Why it matters now:** Without CORS, the Portal SPA cannot call these endpoints from a browser. This is a MUST-level requirement in the spec. However, for a learning project that may not have a deployed SPA origin yet, this is the lowest-impact item on this list.

**Recommendation:** Add a CORS policy in `Program.cs` that reads the allowed origin from configuration (e.g., `Cors:AllowedOrigin`), allows POST + OPTIONS, and permits `Content-Type` and `X-Correlation-ID` headers. Use a placeholder default for local development.

---

## What Looks Good

- **REPR pattern:** All four endpoints correctly use `Endpoint<TRequest, TResponse>` with validators auto-wired by convention. Clean separation.
- **Pre-processor gate ordering:** ContentType (415) → EmptyBody (400) → malformed JSON (exception handler) → field validation. This matches the spec §6 step ordering.
- **Validator composition:** `PathValidator.MustBeValidPath()` and `MustBeValidBlobReference()` as extension methods on `IRuleBuilder` is a solid reuse pattern. All seven path rules from §7.1 are implemented.
- **Cleanup-on-failure pattern:** The `TryCleanupJobAsync` method in each endpoint correctly implements §6.1 best-effort delete with secondary error logging.
- **Response shape:** `JobAcceptedResponse` record matches §5.1 exactly. The `HttpContext.Response.SendAsync(..., 202)` pattern correctly returns 202 without a Location header, per §5.9.
- **OpenAPI:** All endpoints have `Summary()` with descriptions, example requests, and documented 202/400 responses.
- **Security headers:** `AddServerHeader = false` suppresses X-Powered-By. `Cache-Control: no-store` is set on error responses via middleware.
- **Test coverage for happy paths and validation rules:** §10.1–§10.4 and §10.13–§10.19 all have corresponding tests.
