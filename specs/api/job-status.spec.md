# Feature Specification: Job Status API

**Status**: Draft
**Created**: 2026-03-05
**Last Updated**: 2026-03-05
**Governing Specs**: `specs/system.md`, `specs/constitution.md`

---

## 1. Overview

The Job Status API provides a single GET endpoint that returns the
current state of a job by ID. It is the Portal SPA's polling target
— the portal calls this endpoint repeatedly to track job progress
from `Submitted` through `Processing` to a terminal state
(`Completed` or `Failed`).

The endpoint reads job state exclusively through the Jobs Service
(`IJobsService.GetJobAsync`). It MUST NOT access Redis or SQL
directly, and it MUST NOT write to any data store (system.md §6.4).

This endpoint is co-hosted in the same ASP.NET Web API +
FastEndpoints project as the Operation API endpoints.

## 2. Responsibilities

The Job Status API is responsible for:

1. Accepting GET requests at `/api/jobs/{id}/status` with a job ID
   path parameter.
2. Validating that the `{id}` path parameter is a valid GUID v4.
3. Calling `IJobsService.GetJobAsync(jobId)` to read the job state.
4. If found: mapping the `JobRecord` to a status response (stripping
   internal fields) and returning 200 OK.
5. If not found (`null`): returning 404 Not Found.

The Job Status API MUST NOT:

- Write to Redis or SQL (system.md §6.4).
- Publish events to Event Grid.
- Execute file operations.
- Have knowledge of or dependencies on Worker Functions
  (system.md §4.2).
- Expose the `JobRecord.Source` field to API clients
  (jobs-service.spec.md §9).
- Expose the `JobRecord.Parameters` field to API clients
  (operation parameters are an internal concern — the caller
  already knows what they submitted).

## 3. Technology

| Concern    | Technology                      | Reference        |
| ---------- | ------------------------------- | ---------------- |
| Framework  | ASP.NET Web API + FastEndpoints | system.md §5     |
| Language   | C# / .NET 10                    | system.md §5     |
| DI         | Built-in DI framework           | constitution §6.2|
| Jobs       | Jobs Service (NuGet package)    | system.md §6.2   |

## 4. Endpoint Contract

### 4.1. GET /api/jobs/{id}/status

| Attribute   | Value                              |
| ----------- | ---------------------------------- |
| Endpoint    | `GET /api/jobs/{id}/status`        |
| Method      | GET                                |
| Description | Retrieve the current status of a job |

#### Path Parameter

| Parameter | Type   | Required | Constraints                      |
| --------- | ------ | -------- | -------------------------------- |
| `id`      | string | MUST     | Valid GUID in dashed format (36 characters). Invalid format returns 400. |

#### Success Response (200 OK)

Returned when the job is found via the Jobs Service.

```json
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "jobType": "move",
  "state": "Processing",
  "createdAt": "2026-03-05T10:00:00.000Z",
  "updatedAt": "2026-03-05T10:00:05.000Z"
}
```

For terminal states (`Completed` or `Failed`), additional fields
are included:

**Completed response**:

```json
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "jobType": "move",
  "state": "Completed",
  "createdAt": "2026-03-05T10:00:00.000Z",
  "updatedAt": "2026-03-05T10:00:45.000Z",
  "completedAt": "2026-03-05T10:00:45.000Z",
  "result": {
    "destinationPath": "/archive/2026/report.pdf",
    "bytesProcessed": 1048576
  }
}
```

**Failed response**:

```json
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "jobType": "delete",
  "state": "Failed",
  "createdAt": "2026-03-05T10:00:00.000Z",
  "updatedAt": "2026-03-05T10:00:12.000Z",
  "failedAt": "2026-03-05T10:00:12.000Z",
  "error": {
    "code": "FILE_NOT_FOUND",
    "message": "Source file does not exist.",
    "category": "validation",
    "retryable": false
  }
}
```

#### Response Fields

| Field        | Type           | Present When       | Description                       |
| ------------ | -------------- | ------------------ | --------------------------------- |
| `jobId`      | string         | Always             | GUID v4, lowercase dashed         |
| `jobType`    | string         | Always             | `move` \| `create` \| `upload` \| `delete` |
| `state`      | string         | Always             | `Submitted` \| `Processing` \| `Completed` \| `Failed` |
| `createdAt`  | string         | Always             | ISO 8601 UTC timestamp            |
| `updatedAt`  | string         | Always             | ISO 8601 UTC timestamp            |
| `completedAt`| string         | Completed only     | ISO 8601 UTC timestamp            |
| `failedAt`   | string         | Failed only        | ISO 8601 UTC timestamp            |
| `result`     | object         | Completed only     | Operation-specific result data (opaque JSON pass-through from worker — see file-workers.spec.md §9) |
| `error`      | object         | Failed only        | Structured error details (opaque JSON pass-through from worker — see file-workers.spec.md §9) |

The following `JobRecord` fields MUST NOT appear in the response:

- `Source` — internal implementation detail (jobs-service.spec.md §9)
- `Parameters` — the caller already knows the operation parameters
  they submitted; returning them adds payload size without value
- `CorrelationId` — internal tracing field, not useful to the
  Portal SPA

#### Not Found Response (404)

Returned when the job ID is not found via the Jobs Service.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Job Not Found",
  "status": 404
}
```

This follows the RFC 9457 Problem Details format used by all other
endpoints in this project.

#### Bad Request Response (400)

Returned when the `{id}` path parameter is not a valid GUID.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Invalid Job ID",
  "status": 400,
  "errors": {
    "id": ["Job ID must be a valid GUID in lowercase dashed format."]
  }
}
```

#### Internal Server Error Response (500)

Returned when an unrecoverable error occurs (e.g., both Redis and
SQL are unavailable).

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Internal Server Error",
  "status": 500
}
```

Error details MUST NOT be exposed to the caller (system.md §7.2).

#### Method Not Allowed Response (405)

Returned when a request uses an HTTP method other than `GET`
(e.g., `POST`, `PUT`, `DELETE`) on the status endpoint.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.6",
  "title": "Method Not Allowed",
  "status": 405
}
```

The response MUST include an `Allow: GET` header.

## 5. Handler Workflow

```
1. Receive GET request at /api/jobs/{id}/status.
1a. Validate {id} is a valid GUID → on failure: return 400.
2. Call IJobsService.GetJobAsync(jobId).
3. If null: return 404 Not Found.
4. Map JobRecord to StatusResponse:
   - Include: jobId, jobType, state, createdAt, updatedAt.
   - If Completed: include completedAt, result.
   - If Failed: include failedAt, error.
   - Exclude: Source, Parameters, CorrelationId.
5. Set Cache-Control header (see §7).
6. Return 200 OK with StatusResponse.
```

## 6. Response Headers

### 6.1. Cache-Control

The Cache-Control header varies by job state to optimize polling:

| Job State    | Cache-Control Value          | Rationale                        |
| ------------ | ---------------------------- | -------------------------------- |
| `Submitted`  | `no-cache`                   | State will change soon           |
| `Processing` | `no-cache`                   | State will change soon           |
| `Completed`  | `max-age=3600, immutable`    | Terminal state — will never change |
| `Failed`     | `max-age=3600, immutable`    | Terminal state — will never change |

Terminal states are immutable — once a job reaches `Completed` or
`Failed`, it will never transition again (jobs-service.spec.md §6).
Setting `max-age=3600, immutable` for 1 hour allows the portal to
cache terminal status responses and stop polling.

For non-terminal states (`Submitted`, `Processing`), `no-cache`
ensures every poll hits the server for fresh data.

### 6.2. Content-Type

All responses MUST include `Content-Type: application/json`.

### 6.3. Response Headers Summary

| Status Code | Required Headers                                      |
| ----------- | ----------------------------------------------------- |
| 200         | `Content-Type: application/json`, `Cache-Control` (varies by state) |
| 400         | `Content-Type: application/json`                      |
| 404         | `Content-Type: application/json`                      |
| 405         | `Content-Type: application/json`, `Allow: GET`        |
| 500         | `Content-Type: application/json`                      |

Error responses (400, 404, 405, 500) SHOULD include
`Cache-Control: no-store` to prevent caching of error responses.

## 7. Input Validation

### 7.1. Job ID Format

The `{id}` path parameter MUST be validated as a well-formed GUID
in dashed format (`xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx`,
36 characters). If validation fails, the endpoint returns 400 Bad
Request (§4.1) without calling the Jobs Service.

### 7.2. No Request Body

GET requests MUST NOT have a request body. If a body is present,
it is ignored (standard HTTP GET behavior).

## 8. Non-Functional Requirements

### 8.1. Performance

- The endpoint involves a single I/O operation:
  `IJobsService.GetJobAsync` (Redis read with SQL fallback).
- Response time SHOULD be sub-second at learning-project scale.
- The I/O operation MUST use async/await (constitution §6.1).

### 8.2. Observability

- Every request MUST be logged at Information level with: endpoint
  path, `jobId`, `state` (after retrieval), and response status code.
- Requests for unknown job IDs MUST be logged at Information level
  (not Warning — polling for a recently created job is normal
  behavior, not an error).
- Redis/SQL failures MUST be logged at Error level with `jobId`
  and exception details.
- All log entries MUST use structured logging via `ILogger` with
  semantic message templates (constitution §6.4.1).
- Duration metrics MUST be recorded for each request
  (system.md §7.1). HTTP request duration is captured automatically
  by OpenTelemetry via `AddServiceDefaults()`. No additional custom
  duration metric is required for this endpoint.

### 8.3. Security

- CORS MUST restrict origins to the Portal SPA domain
  (system.md §7.3). The CORS policy is shared with the Operation
  API endpoints and configured once in Program.cs.
- Allowed methods for this endpoint: `GET`, `OPTIONS`.
- Allowed headers: `Content-Type`.
- No authentication or authorization (system.md §10 — out of scope).

### 8.4. Idempotency

GET requests are inherently idempotent and safe. Multiple identical
requests produce the same result without side effects.

## 9. Constraints

- MUST NOT write to Redis or SQL (system.md §6.4).
- MUST NOT publish events.
- MUST NOT execute file operations.
- MUST NOT have knowledge of Worker Functions (system.md §4.2).
- MUST NOT expose `JobRecord.Source` to API clients
  (jobs-service.spec.md §9).
- MUST use the Jobs Service for all job state reads
  (system.md §6.2).
- All I/O MUST be async (constitution §6.1).
- The request's `CancellationToken` MUST be propagated to all async
  service calls.
- Nullable reference types MUST be enabled (constitution §6.5).
- All public API surfaces MUST include XML documentation comments
  (constitution §6.5).
- Magic strings and numbers are prohibited — use constants
  (constitution §6.5).

## 10. Acceptance Scenarios

Every scenario below MUST be verified by at least one automated test
(contract test or integration test). Manual testing MAY supplement
automated coverage but MUST NOT be the sole verification method.

### 10.1. Successful Status Read — Submitted

**Given** a job record exists with state `Submitted`
**When** `GET /api/jobs/{id}/status` is called
**Then** the response is 200 OK
**And** the body contains `jobId`, `jobType`, `state: "Submitted"`,
`createdAt`, `updatedAt`
**And** `completedAt`, `failedAt`, `result`, `error` are absent
**And** `Cache-Control: no-cache` header is present

### 10.2. Successful Status Read — Processing

**Given** a job record exists with state `Processing`
**When** `GET /api/jobs/{id}/status` is called
**Then** the response is 200 OK
**And** `state` is `"Processing"`
**And** `Cache-Control: no-cache` header is present

### 10.3. Successful Status Read — Completed

**Given** a job record exists with state `Completed`
**When** `GET /api/jobs/{id}/status` is called
**Then** the response is 200 OK
**And** the body contains `completedAt` and `result`
**And** `failedAt` and `error` are absent
**And** `Cache-Control: max-age=3600, immutable` header is present

### 10.4. Successful Status Read — Failed

**Given** a job record exists with state `Failed`
**When** `GET /api/jobs/{id}/status` is called
**Then** the response is 200 OK
**And** the body contains `failedAt` and `error`
**And** `completedAt` and `result` are absent
**And** `Cache-Control: max-age=3600, immutable` header is present

### 10.5. Job Not Found

**Given** a job ID that does not exist in Redis or SQL
**When** `GET /api/jobs/{id}/status` is called
**Then** the response is 404 Not Found
**And** the body is an RFC 7807 Problem Details object with
`title: "Job Not Found"`

### 10.6. Invalid Job ID Format

**Given** a request with `{id}` set to `"not-a-guid"`
**When** `GET /api/jobs/not-a-guid/status` is called
**Then** the response is 400 Bad Request
**And** the `errors` object identifies the invalid ID format
**And** `IJobsService.GetJobAsync` is NOT called

### 10.7. SQL Fallback Status Read

**Given** a job ID that does NOT exist in Redis
**And** a matching completed job record exists in SQL
**When** `GET /api/jobs/{id}/status` is called
**Then** the response is 200 OK
**And** the body contains the job data from SQL
**And** the `Source` field is NOT present in the response

### 10.8. Method Not Allowed

**Given** a `POST` request to `/api/jobs/{id}/status`
**When** the handler checks the HTTP method
**Then** the response is 405 Method Not Allowed
**And** the response includes an `Allow: GET` header

### 10.9. Internal Fields Stripped

**Given** a job record exists in Redis
**When** `GET /api/jobs/{id}/status` is called
**Then** the response body does NOT contain `source`,
`parameters`, or `correlationId` fields

### 10.10. Redis Failure

**Given** both Redis and SQL are unavailable
**When** `GET /api/jobs/{id}/status` is called
**Then** the response is 500 Internal Server Error
**And** the error is logged at Error level with the job ID

### 10.11. Orphaned Job (TTL Expired, No SQL Record)

**Given** a job that was stuck in `Processing` and its Redis TTL
has expired
**And** no corresponding record exists in SQL
**When** `GET /api/jobs/{id}/status` is called
**Then** the response is 404 Not Found

> **Note**: This is a valid system state per system.md §3 Recovery.
> The Portal SPA should handle 404 for a previously-known job ID
> as an indication that the job's state is no longer available.

## 11. Cross-References

| Document                     | Relationship                              |
| ---------------------------- | ----------------------------------------- |
| `specs/system.md`            | Defines Status API boundary (§6.4),       |
|                              | endpoint (§9), constraints (§4)           |
| `specs/constitution.md`      | Governance rules for async, DI, logging,  |
|                              | and code standards (§6)                   |
| `specs/api/jobs-service.spec.md` | Provides `IJobsService.GetJobAsync`   |
|                              | and `JobRecord` entity (§5.2, §9)         |
| `specs/api/file-operations.spec.md` | Co-hosted endpoints; shared CORS |
|                              | policy and middleware configuration        |
| `specs/portal/portal-ui.spec.md` | Consumes this endpoint for polling.   |
|                              | **Status: pending creation.**             |
