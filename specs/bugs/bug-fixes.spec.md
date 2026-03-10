# Bug Fix Sprint Specification

## Overview

Systematic remediation of 23 bugs identified during bug bash (see `docs/bugs.md`).
BUG-003 was fixed previously. This spec covers the remaining 22 bugs across backend,
portal, Aspire, and infrastructure.

## Scope

### Backend Critical/High (BUG-001, BUG-002, BUG-008)
- **BUG-001**: CORS must default to empty origins in non-dev; fail fast if missing in prod
- **BUG-002**: EventGrid must fail fast on missing config in non-dev environments
- **BUG-008**: Move `app.UseCors()` before exception handler to ensure CORS on errors

### Portal High (BUG-004, BUG-005, BUG-006, BUG-007)
- **BUG-004**: Add cleanup useEffect for polling on unmount
- **BUG-005**: Render error/result as structured display, not raw JSON
- **BUG-006**: Validate response Content-Type before parsing JSON
- **BUG-007**: Stabilize stopPolling reference (already partially fixed; verify)

### Portal Medium (BUG-010, BUG-011, BUG-012, BUG-013, BUG-015)
- **BUG-010**: Add wall-clock timeout (5 min) to polling in addition to max attempts
- **BUG-011**: Add retry with backoff for 5xx/network errors (max 2 retries)
- **BUG-012**: Persist sidebar collapsed state in localStorage
- **BUG-013**: Align frontend DeleteRequest with backend contract (uses `path`)
- **BUG-015**: Use segment text as breadcrumb key instead of array index

### Backend Medium (BUG-017, BUG-018)
- **BUG-017**: Add `[QueryParam]` binding for ListJobsRequest properties
- **BUG-018**: Use static `DateTimeOffset` for uptime instead of process start time

### Aspire/Infra (BUG-009, BUG-016, BUG-023)
- **BUG-009**: Health checks only include self; acceptable for learning project scope
- **BUG-016**: Use `Path.Combine` with project-relative root for portal path
- **BUG-023**: Remove default password value; require explicit override

### Portal Polish (BUG-014, BUG-019, BUG-020, BUG-021, BUG-022, BUG-024)
- **BUG-014**: Add Skeleton shimmer pattern for future data-fetching pages
- **BUG-019**: Replace Vite favicon with project-specific SVG
- **BUG-020**: Add vitest globals to ESLint config
- **BUG-021**: Add `.nvmrc` with `22`
- **BUG-022**: Add `engines` field to `package.json`
- **BUG-024**: Add minimal CSS reset for body margin/padding

## Non-Functional Requirements
- All existing tests must continue to pass
- No new dependencies unless required (ESLint plugin exception for BUG-020)
- Build must remain 0 warnings, 0 errors
