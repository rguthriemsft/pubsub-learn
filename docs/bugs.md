# Bug Bash — Portal Job System

**Date**: 2026-03-10 (updated from 2026-03-09 original)
**Scope**: Full codebase audit after all phases (Features 1-7, Infrastructure, Brownfield)
**Status**: Identified — fix as part of next sprint

---

## Critical Bugs

### ~~BUG-001: CORS allows localhost fallback in all environments ✅ FIXED
**File**: `backend/api/Program.cs:12-21`
**Description**: When `Cors:AllowedOrigins` config section is missing, CORS falls back to `http://localhost:5173`. In production this should be empty or deny-all.
**Impact**: Any origin could make cross-origin requests if config is missing.
**Fix**: Default to empty array; fail fast in non-development environments.
**Constitution**: Violates secure-by-default principles.

### ~~BUG-002: EventGrid publisher uses hardcoded fallback credentials ✅ FIXED
**File**: `backend/api/Program.cs:27-35`
**Description**: EventGrid publisher falls back to `https://localhost` endpoint and `not-configured` key when config is missing. Jobs are created but events never reach workers.
**Impact**: Jobs stuck in "Submitted" state forever with no error indication.
**Fix**: Fail fast on startup if EventGrid config is missing in non-development environments.
**Constitution**: §7 requires Managed Identity, not access keys.

### ~~BUG-003: MockJobsService always returns null for GetJobAsync~~ ✅ FIXED
**File**: `backend/api/Services/MockJobsService.cs`
**Description**: Fixed during brownfield phase — MockJobsService now uses ConcurrentDictionary.
**Resolution**: Jobs created via CreateJobAsync are now stored and returned by GetJobAsync.

---

## High Bugs

### BUG-004: OperationForm doesn't clean up polling on unmount
**File**: `portal/src/components/OperationForm.tsx`
**Description**: If user navigates away while polling, the hook's internal cleanup may race with state updates. No explicit `useEffect(() => () => polling.stopPolling(), [])` in OperationForm.
**Impact**: "Can't perform a React state update on an unmounted component" warnings; potential memory leaks.
**Fix**: Add cleanup useEffect that calls stopPolling on unmount.

### BUG-005: JobStatusCard renders raw JSON for result/error
**File**: `portal/src/components/JobStatusCard.tsx:151-162`
**Description**: `JSON.stringify(status.error)` and `JSON.stringify(status.result)` render raw JSON strings. No null guard before stringify. Complex nested objects display as unreadable text.
**Impact**: Poor UX, potential crash on unexpected shapes.
**Fix**: Add null guards and a structured error/result display component.

### BUG-006: API client doesn't validate response content-type
**File**: `portal/src/services/apiClient.ts:36-50`
**Description**: `response.json()` called without checking Content-Type. HTML error pages from reverse proxies cause cryptic "Unexpected token <" errors.
**Impact**: Cryptic errors instead of meaningful messages.
**Fix**: Check Content-Type header before parsing; fall back to text body.

### BUG-007: useJobPolling resetForm dependency triggers re-render loop
**File**: `portal/src/components/OperationForm.tsx:80-81`
**Description**: `resetForm` depends on `polling.stopPolling` which changes reference on every render since `useJobPolling` returns new object. The `useCallback` dep array includes `polling.stopPolling` but this isn't stable.
**Impact**: Potential infinite re-render loop under certain conditions.
**Fix**: Memoize stopPolling with useCallback in the hook, or use useRef for the dependency.

---

## Medium Bugs

### BUG-008: Middleware ordering — CORS after exception handler
**File**: `backend/api/Program.cs`
**Description**: CORS middleware is registered after the exception handler. If the exception handler returns a response, CORS headers may not be applied, causing browser errors on error responses.
**Impact**: Frontend AJAX error handling may fail silently due to missing CORS headers.
**Fix**: Move `app.UseCors()` before exception handler.

### BUG-009: Health check only tests Redis, not SQL or EventGrid
**File**: `aspire/ServiceDefaults/Extensions.cs`
**Description**: Default health checks only include basic liveness. No deep check for SQL connectivity or EventGrid reachability.
**Impact**: `/health` returns healthy even when critical dependencies are down.
**Fix**: Add SQL and EventGrid health check implementations.

### BUG-010: No absolute timeout on job polling
**File**: `portal/src/hooks/useJobPolling.ts`
**Description**: maxAttempts=60 with exponential backoff (1s → 10s max) means polling can run for ~10 minutes. No wall-clock timeout.
**Impact**: User sees spinning indicator for 10 minutes if job is stuck.
**Fix**: Add wall-clock timeout (e.g., 5 minutes) in addition to max attempts.

### BUG-011: No retry logic in API client
**File**: `portal/src/services/apiClient.ts`
**Description**: Single fetch call with no retry. Network blips cause permanent failures.
**Impact**: Transient network errors cause user-facing errors with no recovery.
**Fix**: Add 1-2 retries with exponential backoff for 5xx and network errors.

### BUG-012: Sidebar collapsed state not persisted
**File**: `portal/src/components/Sidebar.tsx:130`
**Description**: `useState(true)` resets to expanded on every page load. User preference is lost.
**Impact**: Sidebar resets on refresh — annoying for users who prefer collapsed.
**Fix**: Persist to localStorage.

### BUG-013: DeleteRequest type mismatch — path vs sourcePath
**File**: `portal/src/types/api.ts:37-39` vs `backend/api/Models/Requests/DeleteRequest.cs`
**Description**: Frontend `DeleteRequest` uses `path` but the API expects `sourcePath` (or vice versa depending on spec version). This may cause 400 errors.
**Impact**: Delete operations may fail with validation errors.
**Fix**: Align frontend types with API contract.

### BUG-014: No loading skeleton on initial page render
**File**: `portal/src/pages/HomePage.tsx`
**Description**: No skeleton/shimmer on initial load. Cards appear instantly (no data fetching) but if API health check or initial state load is added, there's no loading pattern.
**Impact**: Future features that add data fetching will have janky loading experience.
**Fix**: Add Fluent UI Skeleton component pattern for future use.

### BUG-015: Breadcrumb doesn't update on keyboard navigation
**File**: `portal/src/components/Breadcrumb.tsx`
**Description**: Breadcrumb uses array index as key (`key={i}`). Using array indices as keys prevents React from correctly reusing DOM nodes when segments change.
**Impact**: Potential stale breadcrumb display after rapid navigation.
**Fix**: Use segment text as key or generate stable IDs.

### BUG-016: Aspire AppHost portal path is relative
**File**: `aspire/AppHost/Program.cs`
**Description**: `AddNpmApp("portal", "../../portal", "dev")` uses a relative path that breaks if the working directory changes.
**Impact**: Aspire fails to start portal if run from unexpected directory.
**Fix**: Use Path.Combine with a well-known root or project-relative path.

### BUG-017: ListJobsEndpoint page/pageSize not bound from query string
**File**: `backend/api/Endpoints/ListJobsEndpoint.cs`
**Description**: FastEndpoints binds from route by default. Query parameters need explicit `[QueryParam]` attribute or `BindFrom` configuration.
**Impact**: Pagination parameters may always use defaults regardless of query string.
**Fix**: Add `[QueryParam]` attributes to request properties or configure binding.

### BUG-018: SystemStatusEndpoint uptime calculation is process-level
**File**: `backend/api/Endpoints/SystemStatusEndpoint.cs`
**Description**: Uptime uses `Process.GetCurrentProcess().StartTime` which resets on every deployment or restart. Not meaningful for "system" uptime.
**Impact**: Misleading uptime metric that resets frequently.
**Fix**: Consider using a persistent uptime counter or removing the field.

### ~~NEW-B001: Workers EventGrid fail-fast — hardcoded fallback still present~~ ✅ FIXED
**File**: `backend/workers/Program.cs`
**Description**: Workers still used hardcoded "not-configured" fallback for EventGrid configuration. Jobs failed silently with no error indication when EventGrid was misconfigured.
**Impact**: Jobs stuck in "Submitted" state forever with no error indication in worker layer.
**Resolution**: Applied same fail-fast pattern as API — throws InvalidOperationException in non-development environments when EventGrid config is missing.

### NEW-B002: JobsService.ListJobsAsync throws NotImplementedException
**File**: `shared/JobsService/JobsService.cs`
**Description**: The method `ListJobsAsync` is not implemented — throws NotImplementedException. Blocks production cutover.
**Impact**: `/api/jobs` endpoint returns 500 errors; brownfield read operations feature cannot be deployed.
**Fix**: Implement pagination logic using Redis SCAN with fallback to SQL query.

### NEW-B003: JobsService.GetJobCountsByStateAsync throws NotImplementedException
**File**: `shared/JobsService/JobsService.cs`
**Description**: The method `GetJobCountsByStateAsync` is not implemented — throws NotImplementedException. Blocks production cutover.
**Impact**: `/api/files/status` endpoint returns 500 errors for job count stats.
**Fix**: Implement state counting logic using Redis and SQL aggregation.

---

## Low Priority / Polish

### BUG-019: No favicon
**File**: `portal/index.html`
**Description**: Uses default Vite SVG favicon. Should use a project-specific icon.
**Impact**: Browser tab shows generic icon.
**Fix**: Add a proper favicon.

### BUG-020: ESLint not configured for test files
**File**: `portal/eslint.config.js`
**Description**: ESLint config doesn't include vitest globals or testing-library rules. Test files may show false positive lint errors.
**Impact**: Linting noise in test files.
**Fix**: Add eslint-plugin-vitest and eslint-plugin-testing-library.

### BUG-021: No .nvmrc file
**File**: `portal/` (missing)
**Description**: No Node.js version pinning. Team members may use different Node versions.
**Impact**: "Works on my machine" issues with different Node versions.
**Fix**: Add `.nvmrc` with `22` to match CI.

### BUG-022: No engines field in package.json
**File**: `portal/package.json`
**Description**: No `engines` field to enforce Node.js version requirements.
**Impact**: Silent failures on old Node versions.
**Fix**: Add `"engines": { "node": ">=22" }`.

### BUG-023: Bicep parameter files use placeholder passwords
**File**: `infra/parameters/dev.bicepparam`
**Description**: SQL admin password is `REPLACE_IN_PIPELINE` — a string that could accidentally be used.
**Impact**: Insecure default password if someone deploys without overriding.
**Fix**: Use Key Vault reference or require parameter override at deploy time.

### BUG-024: No global CSS reset
**File**: `portal/src/main.tsx`
**Description**: No CSS reset applied. Fluent UI handles most of it via FluentProvider but body margin/padding may vary across browsers.
**Impact**: Inconsistent spacing across browsers.
**Fix**: Add minimal CSS reset for body margin/padding.

### ~~NEW-F001: Breadcrumb key uses array index in composite~~ ✅ FIXED
**File**: `portal/src/components/Breadcrumb.tsx`
**Description**: Breadcrumb used array index as part of composite key pattern. Array indices as keys can cause stale UI updates.
**Impact**: Potential stale breadcrumb display after rapid navigation.
**Resolution**: Changed key to use full path (`segments.slice(0, i + 1).join('/')`) for guaranteed uniqueness.

### ~~NEW-F002: HomePage cards lack aria-label for screen readers~~ ✅ FIXED
**File**: `portal/src/pages/HomePage.tsx`
**Description**: Interactive cards on HomePage did not include aria-label attributes for screen reader users.
**Impact**: Poor accessibility for users relying on assistive technologies.
**Resolution**: Added `aria-label={op.label}: ${op.description}` to each card component.

### ~~NEW-F003: ErrorBoundary doesn't reset on route change~~ ✅ FIXED
**File**: `portal/src/App.tsx`
**Description**: ErrorBoundary component state was not reset when user navigated to a different route.
**Impact**: User saw error screen even after navigating away from failed component.
**Resolution**: Added `key={activePage}` to ErrorBoundary so it resets on route change.

---

## Bug Summary

| Severity | Count | Fixed |
|----------|-------|-------|
| Critical | 3 | 3 (BUG-001, BUG-002, BUG-003) |
| High | 4 | 4 (BUG-004, BUG-005, BUG-006, BUG-007) |
| Medium | 14 | 10 (BUG-008, BUG-010, BUG-011, BUG-012, BUG-015, BUG-016, BUG-017, BUG-018, BUG-023, NEW-B001) |
| Low | 9 | 8 (BUG-019, BUG-020, BUG-021, BUG-022, BUG-024, NEW-F001, NEW-F002, NEW-F003) |
| **Total** | **30** | **26** |

**Remaining**:
- BUG-009 (health checks): Deferred — requires service-specific health check implementations
- BUG-013 (delete type mismatch): Verified not a bug — frontend and backend both use `path`
- BUG-014 (loading skeleton): Deferred — no data fetching on HomePage currently
- NEW-B002 (ListJobsAsync NotImplemented): Deferred — requires Redis SCAN / SQL pagination implementation
- NEW-B003 (GetJobCountsByStateAsync NotImplemented): Deferred — requires Redis/SQL aggregation implementation
