# Job History Page — Implementation Spec

## Overview

Replace the placeholder `JobHistoryPage` with a fully functional page that lists all jobs
from Redis, supports time-based filtering, and provides a "Clear All Jobs" button.

## User Requirements

1. Display jobs from Redis via the existing `GET /api/jobs` endpoint
2. Time-based filter buttons: **Last 30 min**, **Last 60 min**, **All**
3. **Clear All Jobs** button that deletes every job from Redis
4. Simple, demo-friendly UI using Fluent UI (consistent with existing portal)

## Architecture

### Data Flow

```
JobHistoryPage → useJobHistory hook → apiClient.listJobs() → GET /api/jobs
                                    → apiClient.clearAllJobs() → DELETE /api/jobs
```

### Time Filtering Strategy

**Client-side filtering.** The dataset for a demo is small (<100 jobs). All jobs already include
`createdAt` timestamps. The frontend filters the full response by comparing `createdAt` against
`Date.now() - threshold`. This avoids backend changes for a demo feature.

### Clear All Jobs — Full Stack

New endpoint + service method required since no bulk delete exists today.

## Implementation Tasks

### 1. Backend: Add ClearAllJobs endpoint and service method

**IJobsService.cs** — Add:
```csharp
Task<int> ClearAllJobsAsync(CancellationToken cancellationToken = default);
```

**RedisJobRepository.cs** — Add `DeleteAllAsync()`:
- SCAN with `job:*` pattern (same as `GetAllAsync`)
- Pipeline batch DELETE all found keys
- Return count of deleted keys

**JobsService.cs** — Add `ClearAllJobsAsync()`:
- Delegate to `_redis.DeleteAllAsync()`
- Log the count
- Return count

**MockJobsService.cs** — Add matching method (clear internal dict).

**New endpoint: `ClearAllJobsEndpoint.cs`**
- `DELETE /api/jobs` in the `JobsGroup`
- Returns `{ deletedCount: int }`
- No request body needed
- Anonymous access (demo)

### 2. Frontend: API client methods

**apiClient.ts** — Add:
```typescript
export async function listJobs(page = 1, pageSize = 100, state?: string): Promise<ListJobsResponse>
export async function clearAllJobs(): Promise<{ deletedCount: number }>
```

**Types** (add to apiClient.ts or a types file):
```typescript
interface JobSummary {
  jobId: string;
  jobType: string;
  state: string;
  createdAt: string;
  updatedAt: string;
  completedAt?: string;
  failedAt?: string;
}

interface ListJobsResponse {
  items: JobSummary[];
  totalCount: number;
  page: number;
  pageSize: number;
}
```

### 3. Frontend: useJobHistory hook

New hook in `portal/src/hooks/useJobHistory.ts`:
- Fetches jobs via `listJobs()`
- Manages loading/error state
- Auto-refresh on a 5s interval (configurable)
- Provides `refresh()` and `clearAll()` actions
- Client-side time filtering (last 30m, 60m, all)

### 4. Frontend: JobHistoryPage component

Replace the placeholder with a real page:

**Layout:**
- Breadcrumb (existing pattern)
- Toolbar row: time filter buttons + refresh + clear all
- Job count summary
- Data table with columns: Job ID (short), Type, State, Created, Updated, Duration
- State shown as colored badges
- Empty state when no jobs match filter

**Fluent UI components:**
- `DataGrid` or `Table` for the job list
- `Button` / `ToggleButton` for filters
- `Dialog` for clear-all confirmation
- `Badge` for state indicators
- `Spinner` for loading state
- `MessageBar` for errors

### 5. Tests

**Contract test:** New test for `DELETE /api/jobs` endpoint
**Unit tests:** For `ClearAllJobsAsync` in JobsService

## Files to Create/Modify

| File | Action | Description |
|------|--------|-------------|
| `shared/JobsService/IJobsService.cs` | Modify | Add `ClearAllJobsAsync` |
| `shared/JobsService/JobsService.cs` | Modify | Implement `ClearAllJobsAsync` |
| `shared/JobsService/Redis/RedisJobRepository.cs` | Modify | Add `DeleteAllAsync` |
| `backend/api/Services/MockJobsService.cs` | Modify | Add `ClearAllJobsAsync` |
| `backend/api/Endpoints/ClearAllJobsEndpoint.cs` | Create | DELETE /api/jobs |
| `backend/api/Models/Responses/ClearAllJobsResponse.cs` | Create | Response model |
| `portal/src/services/apiClient.ts` | Modify | Add listJobs + clearAllJobs |
| `portal/src/hooks/useJobHistory.ts` | Create | Job history hook |
| `portal/src/pages/JobHistoryPage.tsx` | Modify | Full implementation |
| `tests/contract/FileOperations/ClearAllJobsEndpointTests.cs` | Create | Contract tests |

## Non-Goals

- SQL persistence (future work, not needed for demo)
- Server-side time filtering (overkill for demo data volume)
- Sorting controls (sort by createdAt desc, fixed)
- Real-time WebSocket updates (polling is sufficient)
