# Read Operations Specification

**Version**: 1.0.0 | **Status**: Draft | **Created**: 2026-03-10

## §1 Overview

This specification extends the File Operations API with read endpoints for
job listing and system status. This is a brownfield evolution — adding
capabilities to an existing, tested API without breaking existing contracts.

All existing endpoints, response shapes, and behaviors MUST remain unchanged.
New endpoints MUST follow the same patterns established by the existing
`GET /api/jobs/{id}/status` endpoint.

Key words: RFC 2119 — "MUST", "MUST NOT", "SHALL", "SHOULD", "MAY".

## §2 Endpoints

### §2.1 GET /api/jobs — List Recent Jobs

Returns a paginated list of recent jobs sorted by creation time descending.

#### Request

| Parameter | Type   | Location | Required | Default | Constraints              |
| --------- | ------ | -------- | -------- | ------- | ------------------------ |
| page      | int    | query    | No       | 1       | MUST be >= 1             |
| pageSize  | int    | query    | No       | 20      | MUST be >= 1 and <= 100  |
| state     | string | query    | No       | null    | MUST be a valid JobState value (Submitted, Processing, Completed, Failed) or omitted |

#### Response 200 OK

```json
{
  "items": [JobStatusResponse],
  "totalCount": 42,
  "page": 1,
  "pageSize": 20
}
```

- `items` MUST be an array of `JobStatusResponse` objects (same shape as
  `GET /api/jobs/{id}/status` response).
- Items MUST be sorted by `createdAt` descending (newest first).
- `totalCount` MUST reflect the total matching jobs (before pagination).
- `page` and `pageSize` MUST echo the effective values used.
- Internal fields (`source`, `parameters`, `correlationId`) MUST NOT appear
  in item payloads.
- Header: `Cache-Control: no-cache` (results change frequently).

#### Response 400 Bad Request

Returned when query parameters fail validation. Body MUST conform to
RFC 9457 Problem Details format.

### §2.2 GET /api/files/status — System Health Summary

Returns aggregate counts of jobs by state and system uptime.

#### Request

No parameters.

#### Response 200 OK

```json
{
  "totalJobs": 42,
  "byState": {
    "Submitted": 10,
    "Processing": 5,
    "Completed": 25,
    "Failed": 2
  },
  "uptime": "01:30:45"
}
```

- `totalJobs` MUST be the sum of all job counts.
- `byState` MUST include all four `JobState` values, even when zero.
- `uptime` MUST be a duration string in `hh:mm:ss` format.
- Header: `Cache-Control: no-cache`.

## §3 IJobsService Extension

The following methods MUST be added to the `IJobsService` interface:

### §3.1 ListJobsAsync

```csharp
Task<(IReadOnlyList<JobRecord> Items, int TotalCount)> ListJobsAsync(
    int page, int pageSize, string? stateFilter, CancellationToken ct);
```

- MUST return jobs sorted by `CreatedAt` descending.
- MUST apply state filter when `stateFilter` is non-null.
- MUST return the correct `TotalCount` reflecting filtered results.
- Page indexing is 1-based.

### §3.2 GetJobCountsByStateAsync

```csharp
Task<Dictionary<JobState, int>> GetJobCountsByStateAsync(CancellationToken ct);
```

- MUST return counts for all four `JobState` values.
- States with zero jobs MUST still appear with value `0`.

## §4 Validation Rules

- `page` MUST be >= 1. Values less than 1 MUST result in 400 Bad Request.
  Default: 1.
- `pageSize` MUST be >= 1 and <= 100. Values outside this range MUST result
  in 400 Bad Request. Default: 20.
- `state` MUST be a valid `JobState` enum value (`Submitted`, `Processing`,
  `Completed`, `Failed`) or null/omitted. Invalid values MUST result in
  400 Bad Request.

## §5 Non-Functional Requirements

- New endpoints MUST NOT degrade existing endpoint performance.
- All new public types MUST include XML documentation comments (constitution §6.5).
- All new endpoints MUST use structured logging with semantic templates
  (constitution §6.4.2).
- Duration metrics MUST be recorded for each request (constitution §6.4.4).

## §6 Contract Tests

Contract tests MUST verify:

- Response shapes conform to §2.1 and §2.2.
- Pagination defaults are applied correctly.
- State filter produces correct subsets.
- Empty result sets return valid responses with zero counts.
- Invalid parameters return 400 with Problem Details.
