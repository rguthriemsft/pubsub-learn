# Bug Bash — Portal Job System

**Date**: 2025-03-09
**Scope**: Full codebase audit after Features 1-5 completion
**Status**: Identified — none fixed yet

---

## Critical Bugs

### BUG-001: CORS allows localhost fallback in all environments
**File**: `backend/api/Program.cs:12-21`
**Description**: When `Cors:AllowedOrigins` config section is missing, CORS falls back to `http://localhost:5173`. In production this should be empty or deny-all.
**Impact**: Any origin could make cross-origin requests if config is missing.
**Fix**: Default to empty array; require explicit configuration for non-development environments.

### BUG-002: EventGrid publisher uses hardcoded fallback credentials
**File**: `backend/api/Program.cs:27-35`
**Description**: EventGrid publisher falls back to `https://localhost` endpoint and `not-configured` key when config is missing. This creates a silent failure — jobs are created but events never reach workers.
**Impact**: Jobs stuck in "Submitted" state forever with no error indication.
**Fix**: Fail fast on startup if EventGrid config is missing in non-development environments.

### BUG-003: MockJobsService always returns null for GetJobAsync
**File**: `backend/api/Services/MockJobsService.cs:30-34`
**Description**: The mock always returns `null`, meaning the job status endpoint always returns 404. The portal can submit jobs but can never poll their status successfully.
**Impact**: Portal polling always fails — the entire status workflow is broken in dev.
**Fix**: Implement in-memory dictionary storage in MockJobsService so jobs can be created and retrieved.

---

## High Bugs

### BUG-004: OperationForm doesn't clean up polling on unmount
**File**: `portal/src/components/OperationForm.tsx`
**Description**: If user navigates away while a job is polling, the polling continues. The `useJobPolling` hook has cleanup via `useEffect`, but `OperationForm` doesn't call `stopPolling` on unmount — it relies on the hook's internal cleanup which may race with state updates.
**Impact**: "Can't perform a React state update on an unmounted component" warnings; potential memory leaks.
**Fix**: Add explicit `useEffect(() => () => polling.stopPolling(), [])` in OperationForm.

### BUG-005: JobStatusCard renders raw JSON objects for result/error
**File**: `portal/src/components/JobStatusCard.tsx`
**Description**: If `status.result` or `status.error` is a complex object, `JSON.stringify` is used to display it. If the object contains HTML-like strings, this could cause display issues. More importantly, there's no null check before stringify.
**Impact**: Display corruption or crash if result/error is unexpected shape.
**Fix**: Add null guards and consider a structured error display component.

### BUG-006: API client doesn't validate response content-type
**File**: `portal/src/services/apiClient.ts`
**Description**: The `request()` function calls `response.json()` without checking if the response actually contains JSON. If the API returns HTML (e.g., from a reverse proxy error page), `json()` throws an unhandled error.
**Impact**: Cryptic "Unexpected token < in JSON" errors instead of meaningful messages.
**Fix**: Check `Content-Type` header before parsing; fall back to text body in error message.

### BUG-007: useJobPolling backoff calculation starts from initial, not current
**File**: `portal/src/hooks/useJobPolling.ts:76-77`
**Description**: `nextInterval = Math.min(interval * 1.5, maxIntervalMs)` — the `interval` parameter is passed through the recursive call, so backoff works correctly. However, if `startPolling` is called again (e.g., user resubmits), the backoff doesn't reset because `attemptRef` is reset but the first timer still uses `initialIntervalMs`. This is actually correct, but the naming is confusing.
**Impact**: Low — behavior is correct, but code readability issue.
**Fix**: Add comment clarifying the backoff chain.

---

## Medium Bugs

### BUG-008: Middleware ordering — CORS before exception handler
**File**: `backend/api/Program.cs`
**Description**: `UseCors()` is placed after `UseExceptionHandler()` setup. If exception handler returns a response, CORS headers may not be applied, causing the browser to hide the actual error.
**Impact**: Portal shows "Network error" instead of the real error message for 500s.
**Fix**: Move `UseCors()` before exception handler middleware.

### BUG-009: Health check only tests Redis, not SQL
**File**: `backend/api/Program.cs:117-127`
**Description**: `/health/redis` endpoint only probes Redis via `GetJobAsync(Guid.Empty)`. No SQL health check exists despite the system using SQL for fallback reads.
**Impact**: SQL could be down without any health indication.
**Fix**: Add `/health/sql` endpoint or combine into `/health` with both checks.

### BUG-010: No absolute timeout on job polling
**File**: `portal/src/hooks/useJobPolling.ts`
**Description**: With `maxAttempts=60` and `maxIntervalMs=10000`, polling can run for up to ~10 minutes. If a job is stuck in "Processing" state (worker crashed), the user sees a spinner for 10 minutes before timeout.
**Impact**: Poor UX for stuck jobs.
**Fix**: Add `maxDurationMs` option (e.g., 120000) with elapsed time check.

### BUG-011: No retry logic in API client
**File**: `portal/src/services/apiClient.ts`
**Description**: If the initial POST request fails due to a transient network error, there's no retry. The user must manually resubmit.
**Impact**: Operations fail on brief network hiccups.
**Fix**: Add exponential backoff retry (1-2 attempts) for 5xx and network errors only.

### BUG-012: Sidebar collapsed state not persisted
**File**: `portal/src/components/Sidebar.tsx:130`
**Description**: `useState(true)` for `expanded` resets on every page navigation (since App.tsx re-renders). User's sidebar preference is lost.
**Impact**: Minor UX annoyance — sidebar collapses/expands unexpectedly.
**Fix**: Persist to `localStorage` or lift state to App.tsx.

### BUG-013: DeleteRequest type mismatch — portal uses `path` but form sends `sourcePath`
**File**: `portal/src/components/OperationForm.tsx:94`, `portal/src/types/api.ts:37`
**Description**: `DeleteRequest` type has `path` field, but `OperationForm` maps the "Source Path" input to `sourcePath` state, then passes `{ path: sourcePath }`. The naming is confusing — the form label says "Source Path" but the API field is `path`.
**Impact**: Works correctly but confusing to maintain.
**Fix**: Rename form label to "File Path" for delete operations.

### BUG-014: No loading skeleton on initial page render
**File**: `portal/src/App.tsx`
**Description**: When the app first loads, there's no loading indicator. If FluentProvider takes time to initialize themes, the user sees unstyled content briefly.
**Impact**: Flash of unstyled content (FOUC) on slow connections.
**Fix**: Add Suspense boundary with loading fallback.

### BUG-015: Breadcrumb doesn't update on page navigation
**File**: `portal/src/components/Breadcrumb.tsx`
**Description**: Breadcrumb receives static items prop. When navigating between operations, the breadcrumb should update to show "Home > Move File" etc., but the implementation details depend on how items are passed.
**Impact**: Breadcrumb may show stale navigation context.
**Fix**: Verify breadcrumb updates correctly on all navigation paths.

---

## Low Priority / Polish

### BUG-016: No favicon configured
**File**: `portal/index.html`
**Description**: Default Vite favicon was removed but no replacement added.
**Fix**: Add Portal Job System branded favicon.

### BUG-017: ESLint not configured for test files
**File**: `portal/eslint.config.js`
**Description**: ESLint config doesn't include vitest globals, so test files may show false positive lint errors.
**Fix**: Add vitest plugin to ESLint config.

### BUG-018: Package.json has no engines field
**File**: `portal/package.json`
**Description**: No `engines` field specifying required Node.js version (22+). Contributors may use incompatible versions.
**Fix**: Add `"engines": { "node": ">=22" }`.

### BUG-019: No .nvmrc file
**File**: Missing `portal/.nvmrc`
**Description**: No `.nvmrc` to auto-switch Node version when entering the portal directory.
**Fix**: Create `.nvmrc` with `22`.

### BUG-020: Aspire AppHost portal path is relative
**File**: `aspire/AppHost/Program.cs:18`
**Description**: `"../../portal"` is a relative path. If AppHost working directory changes, the path breaks.
**Impact**: Aspire fails to find portal in certain launch configurations.
**Fix**: Use a project-relative path or environment variable.
