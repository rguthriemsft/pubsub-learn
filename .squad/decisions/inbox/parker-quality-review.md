# Parker — Quality Gate Review

**Branch:** `features/file-operations-spec`
**Date:** 2025-07-16
**Reviewer:** Parker (Quality Gate)
**Verdict:** 🚫 HOLD — Fix top 5 before merge

---

## Executive Summary

I read every `.cs` file across `shared/JobsService/`, `backend/api/`, and `tests/`. 56 files total. The architecture is sound — state machine, optimistic locking, SQL fallback, proper validator composition — but the implementation has real bugs that will bite you in production. Two memory leaks, a broken cancellation contract, a race condition in Redis, and a NullReferenceException time bomb across all four endpoints.

The test coverage is actually good. Thorough state machine matrix, contract tests for every endpoint, integration tests with Testcontainers. But the production code they're testing has problems the tests can't catch.

---

## ⭐ TOP 5 — Fix Before Merge

### #1: 🔴 CRITICAL — JsonDocument memory leak in every read path
**File:** `shared/JobsService/Redis/RedisJobRepository.cs:169-180`
**Also:** `shared/JobsService/Sql/SqlJobFallbackReader.cs:54,60-62`
**What:** `JsonDocument.Parse()` returns a disposable object. You call `.RootElement` and drop the parent `JsonDocument` on the floor — no `using`, no dispose. `JsonElement` holds a reference to the parent's pooled memory, but the document itself is never returned to the pool.
**Why it matters:** Under sustained load, this leaks pooled memory buffers from `ArrayPool<byte>`. You'll see Gen2 GC pressure climbing, then LOH fragmentation, then OOM. Every single `GetJobAsync` and `MapToJobRecord` call leaks. Every SQL fallback read leaks. This is a production memory leak.
**Fix:** Clone the `RootElement` so the document can be disposed:
```csharp
using var doc = JsonDocument.Parse(dict["parameters"]);
// Use .Clone() to detach the element from the disposable document
Parameters = doc.RootElement.Clone(),
```
Apply to all six `JsonDocument.Parse()` sites in `MapToJobRecord` and all three in `SqlJobFallbackReader.GetAsync`.

---

### #2: 🔴 CRITICAL — CancellationToken accepted but never propagated to Redis
**File:** `shared/JobsService/Redis/RedisJobRepository.cs:36-63,69-81,88-140,145-153`
**What:** Every method in `RedisJobRepository` accepts a `CancellationToken` parameter. None of them pass it to any StackExchange.Redis call. `HashSetAsync`, `HashGetAllAsync`, `HashGetAsync`, `KeyDeleteAsync`, `KeyExpireAsync`, `ExecuteAsync` — zero cancellation propagation.
**Why it matters:** The entire async call chain from endpoint → JobsService → RedisJobRepository advertises cancellation support. It's a lie. If a client disconnects or the request times out, the Redis operations continue executing. Under load with slow Redis, this means threads are pinned waiting on operations nobody cares about anymore. Your callers *think* they can cancel; they can't.
**Fix:** StackExchange.Redis doesn't natively accept `CancellationToken` on most async methods (it uses its own timeout mechanism). You have two options: (1) wrap calls with `cancellationToken.ThrowIfCancellationRequested()` before each Redis call, or (2) use `Task.WhenAny` with a cancellation task. At minimum, check cancellation *between* Redis calls in multi-step operations like `UpdateStateAsync` where there are multiple round-trips. Document the limitation.

---

### #3: 🟡 WARNING — Non-atomic HashSet + KeyExpire in CreateAsync is a race condition
**File:** `shared/JobsService/Redis/RedisJobRepository.cs:59-61`
**What:** `CreateAsync` issues `db.HashSetAsync(key, entries)` followed by `db.KeyExpireAsync(key, _ttl)` as two independent commands. If the process crashes, gets killed, or the connection drops between these two calls, the key exists in Redis with **no TTL**.
**Why it matters:** Orphaned keys without TTL persist forever. Over time (especially with retries, deployments, and crashes), you accumulate immortal keys that consume Redis memory. You already use transactions in `UpdateStateAsync` for state changes — `CreateAsync` deserves the same treatment.
**Fix:** Wrap both operations in a transaction:
```csharp
var tran = db.CreateTransaction();
_ = tran.HashSetAsync(key, entries);
_ = tran.KeyExpireAsync(key, _ttl);
await tran.ExecuteAsync();
```

---

### #4: 🟡 WARNING — Null-forgiving operator on CorrelationId across all endpoints
**File:** `backend/api/Endpoints/CreateEndpoint.cs:55`
**Also:** `UploadEndpoint.cs:54`, `MoveEndpoint.cs:54`, `DeleteEndpoint.cs:54`
**What:** All four endpoints use `(string)HttpContext.Items["CorrelationId"]!` — the `!` null-forgiving operator. This blindly assumes the correlation ID middleware ran and populated the item. If middleware ordering changes, if someone adds a short-circuit, or if `Items` is cleared, you get a `NullReferenceException` with no diagnostic context.
**Why it matters:** The NRE stack trace will point at the cast, not at the middleware ordering problem. You'll be debugging the wrong layer. Per checklist item §6: "No null! or suppression without justification." There's no justification comment here.
**Fix:** Extract it safely and fail with a meaningful error:
```csharp
var correlationId = HttpContext.Items["CorrelationId"] as string
    ?? throw new InvalidOperationException("CorrelationId not set by middleware. Check middleware registration order.");
```
Better yet, create a shared extension method once and call it from all four endpoints.

---

### #5: 🟡 WARNING — All four endpoints are 90% copy-paste (DRY violation)
**File:** `backend/api/Endpoints/CreateEndpoint.cs`, `UploadEndpoint.cs`, `MoveEndpoint.cs`, `DeleteEndpoint.cs`
**What:** All four endpoints contain the same HandleAsync pattern: Stopwatch → get correlation ID → create job → build EventGridEvent → publish → catch/cleanup → log → respond. The `TryCleanupJobAsync` method is literally duplicated four times with identical implementations. The only differences are the job type string, parameter shape, and request type.
**Why it matters:** When you need to change the event schema, add a header, modify error handling, or update the response format, you must make the same change in four places. Miss one and you have inconsistent behavior. This is a maintenance bomb.
**Fix:** Extract a generic `FileOperationEndpointBase<TRequest>` that encapsulates the HandleAsync workflow and TryCleanupJobAsync. Each endpoint provides only its job type, parameter extraction, and Configure(). Alternatively, extract the workflow into a shared service.

---

## Additional Issues (Fix When Time Permits)

### #6: 🟠 MODERATE — Health check swallows all exceptions
**File:** `backend/api/Program.cs:116`
**What:** The health check uses a bare `catch` that catches everything — OOM, StackOverflow, ThreadAbort. It should catch specific types like `RedisConnectionException` and `RedisTimeoutException`.
**Why it matters:** A genuine runtime failure will be silently reported as "redis: failed" instead of crashing the process as it should.

### #7: 🟠 MODERATE — Global exception handler doesn't log the exception
**File:** `backend/api/Program.cs:82-91`
**What:** The 500 catch-all path in `UseExceptionHandler` returns a problem details response but never logs the exception. The `exceptionFeature?.Error` is available but unused in the else branch.
**Why it matters:** Unhandled exceptions in production will produce a 500 response with zero server-side diagnostic trail. You'll have no idea what went wrong.

### #8: 🟠 MODERATE — Regex.IsMatch called without precompilation or timeout
**File:** `backend/api/Validators/PathValidator.cs:30,32,34,54`
**What:** `Regex.IsMatch(path, pattern)` is called on every validation invocation. No compiled regex, no timeout. Each call parses and interprets the pattern from scratch.
**Why it matters:** Performance hit on every request (regex compilation), plus no ReDoS timeout protection. Use `[GeneratedRegex]` or static `Regex` instances with `RegexOptions.Compiled` and a timeout.

### #9: 🟠 MODERATE — EventGrid "submittedBy" hardcoded to "portal-user"
**File:** `backend/api/Endpoints/CreateEndpoint.cs:80` (and all other endpoints)
**What:** All Event Grid events hardcode `submittedBy = "portal-user"`. There's no auth context.
**Why it matters:** When you add authentication, this field will still say "portal-user" unless someone remembers to update four files. Combined with `AllowAnonymous()` on all endpoints, this is a security concern that needs a TODO at minimum.

### #10: 🔵 STYLE — AllowAnonymous() on every endpoint with no justification comment
**File:** `backend/api/Endpoints/*.cs`
**What:** All four endpoints call `AllowAnonymous()` with no comment explaining that this is temporary.
**Why it matters:** Future developers won't know if this was intentional design or a placeholder. Add a `// TODO: Add authentication per spec §X` comment.

### #11: 🔵 STYLE — Integration tests use `null!` for multiplexer initialization
**File:** `tests/integration/JobsService/*.cs` (all integration test files)
**What:** Integration tests declare `private IConnectionMultiplexer _multiplexer = null!;` and `private RedisJobRepository _repository = null!;` relying on `InitializeAsync` to set them.
**Why it matters:** This is standard xUnit `IAsyncLifetime` pattern so it's acceptable, but it violates checklist §6 (no null! without justification). The justification is implicit but should be documented.

### #12: 🔵 STYLE — `SqlJobFallbackReader.Options` ArgumentNullException message is misleading
**File:** `shared/JobsService/Sql/SqlJobFallbackReader.cs:26-27`
**What:** `?? throw new ArgumentNullException(nameof(options))` — if `options` is non-null but `options.ConnectionString` is null, the exception says "options" not "ConnectionString".
**Why it matters:** Minor misleading diagnostics. The person debugging will check the wrong parameter.

---

## What's Actually Good

Because I'm not a complete monster:

- **State machine** is clean, pure, and thoroughly tested with full transition matrix coverage.
- **Optimistic locking** with WATCH/MULTI/EXEC and retry logic is correctly implemented.
- **SQL fallback** pattern with specific Redis exception handling (ConnectionException, TimeoutException) is solid.
- **Validator composition** via `MustBeValidPath`/`MustBeValidBlobReference` extension methods eliminates duplication at the validation layer.
- **Test coverage** is impressive — unit, integration with Testcontainers, and contract tests with WebApplicationFactory. The test pyramid is correct.
- **Error responses** follow RFC 9110 problem details format consistently.
- **Correlation ID** flow through middleware → logging scope → response header is well designed.
- **PreProcessors** for Content-Type and empty body catch protocol violations early.

---

## Verdict

Fix #1 through #5 before merge. The memory leak (#1) and the Redis race condition (#3) are real production bugs. The broken cancellation contract (#2) is a correctness issue. The null suppression (#4) is an NRE waiting for the wrong middleware ordering. The code duplication (#5) will cause your first cross-cutting change to be a four-file ordeal.

The rest can be tracked as follow-up issues.

— Parker
