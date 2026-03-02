# Feature Specification: File Operations API

**Status**: Draft
**Created**: 2026-03-01
**Last Updated**: 2026-03-02
**Governing Specs**: `specs/system.md`, `specs/constitution.md`

---

## 1. Overview

The File Operations API provides four dedicated HTTP endpoints — one
per file operation — that accept user requests, validate input,
create jobs via the Jobs Service, publish `JobCreated` events to
Event Grid, and return a job ID for status polling.

These endpoints form the system's command surface. They initiate
asynchronous work but MUST NOT execute file operations directly
(system.md §4.1, §6.1).

## Clarifications

### Session 2026-03-02

- Q: Should the spec define a rate-limiting requirement for the Operation API endpoints? → A: Define as a non-functional requirement; defer enforcement to infrastructure spec.
- Q: Should the handler attempt to clean up the Redis job record when Event Grid publish fails? → A: Yes, attempt best-effort Redis delete on publish failure; log if delete also fails.
- Q: Should the Delete endpoint use `DELETE` or `POST` HTTP method? → A: Change to `POST /api/files/delete` for consistency with all other operation endpoints and universal request body support.
- Q: How should acceptance criteria be verified — automated tests, manual, or deferred? → A: Each acceptance criterion MUST be verified by an automated test (contract or integration). Manual testing is supplementary only.
- Q: Should the API layer deduplicate concurrent identical requests? → A: No. The API layer creates a new job for every valid request. Deduplication is the worker layer's responsibility via idempotency keys.

## 2. Responsibilities

The File Operations API layer is responsible for:

1. Receiving HTTP requests from the Portal SPA.
2. Validating request payloads against operation-specific contracts.
3. Calling the Jobs Service to create a job record in Redis with
   state `Submitted`.
4. Publishing a `JobCreated` event to Event Grid with the job ID,
   `jobType`, and operation parameters.
5. Returning 202 Accepted with the job ID to the caller.

The File Operations API layer MUST NOT:

- Execute file operations (move, create, upload, delete).
- Read or write job state directly in Redis (MUST use Jobs Service).
- Subscribe to or consume events.
- Access SQL Database.
- Have knowledge of or dependencies on Worker Functions (§4.2).

## 3. Technology

| Concern    | Technology                      | Reference        |
| ---------- | ------------------------------- | ---------------- |
| Framework  | ASP.NET Web API + FastEndpoints | system.md §5     |
| Language   | C# / .NET 10                    | system.md §5     |
| DI         | Built-in DI framework           | constitution §6.2|
| Jobs       | Jobs Service (NuGet package)    | system.md §6.2   |
| Messaging  | Azure Event Grid (Custom Topic) | system.md §5     |

## 4. Endpoint Contracts

All endpoints are hosted under the `/api` path prefix. Each endpoint
maps to exactly one `jobType`. Every endpoint follows the same
handler pattern defined in system.md §6.1.

### 4.1. Move

| Attribute   | Value                              |
| ----------- | ---------------------------------- |
| Endpoint    | `POST /api/files/move`             |
| `jobType`   | `move`                             |
| Description | Move a file or folder to a new location |

#### Request Body

```json
{
  "sourcePath": "/documents/report.pdf",
  "destinationPath": "/archive/2026/report.pdf"
}
```

| Field             | Type   | Required | Constraints                      |
| ----------------- | ------ | -------- | -------------------------------- |
| `sourcePath`      | string | MUST     | Non-empty. Valid path format.    |
|                   |        |          | MUST NOT equal `destinationPath`.|
| `destinationPath` | string | MUST     | Non-empty. Valid path format.    |

#### Success Response

```
HTTP/1.1 202 Accepted
Content-Type: application/json
```

```json
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "jobType": "move",
  "status": "Submitted",
  "statusUrl": "/api/jobs/3fa85f64-5717-4562-b3fc-2c963f66afa6/status"
}
```

### 4.2. Create

| Attribute   | Value                              |
| ----------- | ---------------------------------- |
| Endpoint    | `POST /api/files/create`           |
| `jobType`   | `create`                           |
| Description | Create a new file with content     |

#### Request Body

```json
{
  "path": "/documents/notes.txt",
  "content": "Initial file content"
}
```

| Field     | Type   | Required | Constraints                          |
| --------- | ------ | -------- | ------------------------------------ |
| `path`    | string | MUST     | Non-empty. Valid path format.        |
| `content` | string | MAY      | Defaults to empty string if omitted. |

#### Success Response

Same structure as §4.1 with `"jobType": "create"`.

### 4.3. Upload

| Attribute   | Value                                |
| ----------- | ------------------------------------ |
| Endpoint    | `POST /api/files/upload`             |
| `jobType`   | `upload`                             |
| Description | Upload a file to a target location   |

#### Request Body

```json
{
  "destinationPath": "/uploads/image.png",
  "blobReference": "staging/abc123/image.png"
}
```

| Field             | Type   | Required | Constraints                        |
| ----------------- | ------ | -------- | ---------------------------------- |
| `destinationPath` | string | MUST     | Non-empty. Valid path format.      |
| `blobReference`   | string | MUST     | Non-empty. References an existing  |
|                   |        |          | blob in staging storage.           |

#### Success Response

Same structure as §4.1 with `"jobType": "upload"`.

### 4.4. Delete

| Attribute   | Value                                 |
| ----------- | ------------------------------------- |
| Endpoint    | `POST /api/files/delete`              |
| `jobType`   | `delete`                              |
| Description | Delete a file or folder at a given path |

#### Request Body

```json
{
  "path": "/documents/old-report.pdf"
}
```

| Field  | Type   | Required | Constraints                   |
| ------ | ------ | -------- | ----------------------------- |
| `path` | string | MUST     | Non-empty. Valid path format. |

#### Success Response

Same structure as §4.1 with `"jobType": "delete"`.

## 5. Common Response Contracts

All four endpoints share the same response structures for success
and error cases.

### 5.1. Success Response (202 Accepted)

Returned when the job is created successfully.

```json
{
  "jobId": "<GUID>",
  "jobType": "<operation-type>",
  "status": "Submitted",
  "statusUrl": "/api/jobs/<jobId>/status"
}
```

| Field       | Type   | Always Present | Description                       |
| ----------- | ------ | -------------- | --------------------------------- |
| `jobId`     | string | MUST           | GUID v4 assigned by the Jobs Service. Lowercase, dashed format: `xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx` (36 characters). |
| `jobType`   | string | MUST           | One of the four operation types   |
| `status`    | string | MUST           | Always `Submitted` at this point  |
| `statusUrl` | string | MUST           | Relative URL to poll for status. Constructed using the template `/api/jobs/{jobId}/status` where `{jobId}` is substituted with the literal `jobId` value. No URL encoding is required (GUID characters are URL-safe). MUST NOT be an absolute URL. |

### 5.2. Validation Error Response (400 Bad Request)

Returned when the request payload fails validation.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation Failed",
  "status": 400,
  "errors": {
    "sourcePath": ["sourcePath is required."],
    "destinationPath": ["destinationPath must not equal sourcePath."]
  }
}
```

| Field    | Type   | Description                                     |
| -------- | ------ | ----------------------------------------------- |
| `type`   | string | RFC 9110 reference for 400 status               |
| `title`  | string | Human-readable error summary                    |
| `status` | int    | HTTP status code (400)                          |
| `errors` | object | Map of field names to validation error messages |

This follows the [RFC 7807 Problem Details](https://www.rfc-editor.org/rfc/rfc7807)
format used by ASP.NET by default.

### 5.3. Internal Server Error Response (500)

Returned when an unrecoverable error occurs during job creation
(e.g., Redis unavailable, Event Grid publish failure).

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Internal Server Error",
  "status": 500
}
```

Error details MUST NOT be exposed to the caller (system.md §7.2).
The error MUST be logged via `ILogger` with sufficient context for
diagnosis (constitution §6.4.4).

### 5.4. Unsupported Media Type Response (415)

Returned when the request `Content-Type` header is present and is
not `application/json`.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.16",
  "title": "Unsupported Media Type",
  "status": 415
}
```

| Field    | Type   | Description                                     |
| -------- | ------ | ----------------------------------------------- |
| `type`   | string | RFC 9110 reference for 415 status               |
| `title`  | string | Human-readable error summary                    |
| `status` | int    | HTTP status code (415)                          |

### 5.5. Method Not Allowed Response (405)

Returned when a request uses an HTTP method other than `POST`
(e.g., `GET`, `PUT`, `DELETE`, `PATCH`) on any operation endpoint.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.6",
  "title": "Method Not Allowed",
  "status": 405
}
```

The response MUST include an `Allow: POST` header.

| Field    | Type   | Description                                     |
| -------- | ------ | ----------------------------------------------- |
| `type`   | string | RFC 9110 reference for 405 status               |
| `title`  | string | Human-readable error summary                    |
| `status` | int    | HTTP status code (405)                          |

### 5.6. Malformed Request Body (400)

Returned when the request body is syntactically invalid JSON
(e.g., trailing commas, unquoted keys, truncated payload).

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Malformed Request Body",
  "status": 400,
  "errors": {
    "$": ["The JSON request body could not be parsed."]
  }
}
```

This is distinct from §5.2 (field-level validation). Deserialization
failures MUST be caught before field validation and returned using
the same Problem Details format.

### 5.7. Empty Request Body (400)

Returned when the request body is absent (zero-length body or
missing `Content-Length` header) on any operation endpoint.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Request Body Required",
  "status": 400,
  "errors": {
    "$": ["A non-empty JSON request body is required."]
  }
}
```

Empty bodies MUST NOT reach the field validation step.

### 5.8. Content Negotiation

- All endpoints MUST accept `application/json` request bodies.
- All endpoints MUST return `application/json` responses.
- Requests with unsupported `Content-Type` MUST return
  415 Unsupported Media Type (§5.4).
- Requests with unsupported HTTP methods MUST return
  405 Method Not Allowed (§5.5).

### 5.9. Response Headers

The following HTTP response headers MUST be included per response
type. Headers not listed here MUST NOT be relied upon by consumers.

| Status Code | Required Headers                                               |
| ----------- | -------------------------------------------------------------- |
| 202         | `Content-Type: application/json`                               |
| 400         | `Content-Type: application/json`                               |
| 405         | `Content-Type: application/json`, `Allow: POST`                |
| 415         | `Content-Type: application/json`                               |
| 500         | `Content-Type: application/json`                               |

- The 202 response does NOT include a `Location` header. The
  `statusUrl` field in the response body serves this purpose.
- Error responses (400, 405, 415, 500) SHOULD include
  `Cache-Control: no-store` to prevent caching of error responses.
- No `X-Powered-By` or server-identification headers SHOULD be
  emitted (security best practice).

### 5.10. Consumed Request Headers

The following HTTP request headers are inspected by the operation
endpoint handlers. Headers not listed here are ignored.

| Header             | Required | Purpose                                        | Reference |
| ------------------ | -------- | ---------------------------------------------- | --------- |
| `Content-Type`     | MUST     | MUST be `application/json`. Rejected otherwise with 415. | §5.4, §5.8 |
| `X-Correlation-ID` | MAY      | If present and non-empty, used as the `correlationId` in the `JobCreated` event. If absent, `jobId` is used instead. | §6.2 |
| `Content-Length`    | MAY      | Used implicitly to detect empty request bodies (§5.7). Not validated directly; the framework handles body presence detection. | §5.7 |
| `Accept`           | —        | Not inspected. All responses are `application/json` regardless of the `Accept` header value. | §5.8 |

### 5.11. Maximum Request Body Size

The maximum request body size is governed by the Kestrel server
default of approximately 28.6 MB (`MaxRequestBodySize` =
30,000,000 bytes). No additional application-level limit is
enforced for this learning project.

This default is sufficient given that:

- `move` and `delete` payloads are small fixed-structure JSON.
- `upload` payloads contain only a path and blob reference (not
  the file content itself).
- `create` payloads may include a `content` field with no
  application-level maximum (§7.4), but the Kestrel default
  provides an upper bound.

If a stricter limit is needed in the future, it SHOULD be enforced
via `KestrelServerOptions.Limits.MaxRequestBodySize` in the host
configuration or via an infrastructure-level policy (e.g., Azure
API Management), not in application handler code.

## 6. Handler Workflow

Every operation endpoint handler follows the same sequence. This
matches system.md §3 steps 2–6 and §6.1.

```
1. Receive HTTP request.
1a. Reject unsupported HTTP methods → 405 Method Not Allowed (§5.5).
1b. Reject unsupported Content-Type → 415 Unsupported Media Type (§5.4).
1c. Reject empty request body → 400 Bad Request (§5.7).
1d. Reject malformed JSON → 400 Bad Request (§5.6).
2. Validate request body against the operation contract (§4.x).
   → On failure: return 400 Bad Request (§5.2).
3. Call Jobs Service to create job:
   - Jobs Service assigns job ID (GUID).
   - Jobs Service writes state `Submitted` to Redis with
     `jobType`, timestamps, and operation parameters.
   → On failure: return 500 Internal Server Error (§5.3).
4. Publish `JobCreated` event to Event Grid with:
   - `jobId`, `jobType`, `source` (endpoint path),
     `submittedAt`, `parameters`, `correlationId`.
   → On failure: log error, return 500 Internal Server Error.
5. Return 202 Accepted with job ID and status URL (§5.1).
```

### 6.1. Event Grid Publish Failure

If the `JobCreated` event fails to publish after the job is created
in Redis, the handler MUST:

1. Log the publish failure with the job ID and error details.
2. Attempt a best-effort delete of the job record from Redis via
   the Jobs Service. If the delete also fails, log the secondary
   failure at Error level but do not throw.
3. Return 500 Internal Server Error to the caller.

The intent is that a 500 response leaves no observable side effect.
If the Redis delete succeeds, no orphaned job exists. If the delete
fails, the job remains in Redis with state `Submitted` and will
expire via TTL (system.md §7.4).

### 6.2. Correlation ID

The `correlationId` in the `JobCreated` event defaults to the
`jobId` value. If the incoming HTTP request includes an
`X-Correlation-ID` header, that value MUST be used instead
(system.md §7.1).

## 7. Input Validation Rules

### 7.1. Path Validation

All path fields (`sourcePath`, `destinationPath`, `path`) MUST be
validated against these rules:

| Rule                     | Constraint                                  |
| ------------------------ | ------------------------------------------- |
| Required                 | MUST NOT be null or empty                   |
| Maximum length           | 1024 characters                             |
| Allowed characters       | Alphanumeric, `/`, `-`, `_`, `.`, spaces    |
| Path traversal           | MUST NOT contain `..` or start with `../`   |
| Leading slash            | MUST start with `/`                         |
| Trailing slash           | MUST NOT end with `/`                       |
| Reserved names           | MUST NOT match OS-reserved names (e.g.,     |
|                          | `CON`, `NUL`, `PRN` on Windows)             |

Path validation failures MUST return 400 Bad Request with a message
identifying the invalid field and the violated rule.

### 7.2. Source/Destination Equality

For `move`, `sourcePath` MUST NOT equal
`destinationPath` (case-insensitive comparison). Violation returns
400 Bad Request.

### 7.3. Blob Reference Validation (upload)

The `blobReference` field MUST:

- Be non-empty.
- Match the format of a valid Azure Blob Storage path segment.
- MUST NOT contain path traversal sequences (`..`).

Existence validation of the referenced blob is NOT performed at
the API layer. The Worker Function validates blob existence at
processing time.

### 7.4. Content Field (create)

The `content` field is optional. When omitted, the Jobs Service
records an empty string as the default. No maximum content length
is enforced at the API layer for this learning project.

## 8. Non-Functional Requirements

### 8.1. Performance

- Endpoint handlers SHOULD target sub-second response times for
  the expected workload. The handler workflow involves only two
  I/O operations (Redis write, Event Grid publish), both of which
  are low-latency at learning-project scale.
- Both I/O operations MUST use async/await (constitution §6.1).
- Request timeout is governed by the ASP.NET/Kestrel hosting
  configuration; no custom timeout is specified for this learning
  project.

### 8.2. Observability

- Every request MUST be logged with: endpoint path, `jobType`,
  `jobId` (after creation), and duration.
- Validation failures MUST be logged at Warning level with the
  field name and violation.
- Event Grid publish failures MUST be logged at Error level with
  the job ID and exception details.
- All log entries MUST use structured logging via `ILogger` with
  semantic message templates (constitution §6.4.1).

### 8.3. Security

- All input MUST be validated before processing to prevent
  injection attacks (system.md §7.3).
- Path traversal sequences MUST be rejected (§7.1).
- CORS MUST restrict origins to the Portal SPA domain
  (system.md §7.3).
- Connection strings and secrets MUST NOT appear in source code
  (constitution §6.5, system.md §7.3).

### 8.4. Idempotency

Operation API handlers are NOT idempotent. Each valid request
creates a new job with a unique job ID. If the Portal SPA submits
the same operation twice, two separate jobs are created. Duplicate
detection at the API layer is out of scope (system.md §10).

### 8.5. Rate Limiting

The Operation API endpoints MUST be protected by rate limiting to
prevent unbounded job creation from flooding Redis and Event Grid.
Specific limits (requests per second, per-client vs global) and
enforcement mechanism (e.g., Azure API Management throttling policy,
Functions host-level limits) are deferred to the infrastructure
specification (system.md §6.6). The API layer itself does not
implement rate-limiting middleware.

## 9. Constraints

- Handlers MUST NOT execute file operations directly (§2,
  system.md §4.1, §6.1).
- Handlers MUST NOT have knowledge of Worker Functions
  (system.md §4.2).
- Handlers MUST use the Jobs Service for all Redis interactions
  (system.md §6.2).
- All I/O MUST be async (constitution §6.1).
- Nullable reference types MUST be enabled (constitution §6.5).
- All public API surfaces MUST include XML documentation comments
  (constitution §6.5).
- Magic strings and numbers are prohibited — use constants
  (constitution §6.5).
- The API layer MUST NOT perform request deduplication. Each valid
  request creates a new job. Duplicate detection is the
  responsibility of the worker layer via idempotency keys
  (system.md §4.5).

## 10. Acceptance Scenarios

Every scenario below MUST be verified by at least one automated test
(contract test or integration test). Manual testing MAY supplement
automated coverage but MUST NOT be the sole verification method.

### 10.1. Successful Job Creation

**Given** a valid request body for any operation endpoint
**When** the handler processes the request
**Then** a job is created in Redis with state `Submitted`
**And** a `JobCreated` event is published to Event Grid
**And** the response is 202 Accepted with the job ID and status URL

### 10.2. Validation Failure — Missing Required Field

**Given** a request body missing a required field
**When** the handler validates the request
**Then** the response is 400 Bad Request
**And** the `errors` object identifies the missing field
**And** no job is created in Redis
**And** no event is published

### 10.3. Validation Failure — Path Traversal

**Given** a request body with a path containing `..`
**When** the handler validates the path
**Then** the response is 400 Bad Request
**And** the error message identifies the path traversal violation

### 10.4. Validation Failure — Source Equals Destination

**Given** a `move` request where `sourcePath` equals
`destinationPath` (case-insensitive)
**When** the handler validates the request
**Then** the response is 400 Bad Request
**And** the error message identifies the equality violation

### 10.5. Redis Failure During Job Creation

**Given** a valid request body
**When** the Jobs Service fails to write to Redis
**Then** the response is 500 Internal Server Error
**And** no event is published
**And** the error is logged at Error level

### 10.6. Event Grid Publish Failure

**Given** a valid request body and a job created in Redis
**When** the Event Grid publish operation fails
**Then** the failure is logged at Error level with the job ID
**And** the handler attempts a best-effort delete of the job from Redis
**And** the response is 500 Internal Server Error
**And** no observable side effect persists (job removed from Redis)

### 10.7. Unsupported Content Type

**Given** a request with `Content-Type: text/xml`
**When** the handler checks content negotiation
**Then** the response is 415 Unsupported Media Type

### 10.8. Correlation ID Propagation

**Given** a valid request with an `X-Correlation-ID` header
**When** the handler publishes the `JobCreated` event
**Then** the event's `correlationId` field matches the header value

**Given** a valid request without an `X-Correlation-ID` header
**When** the handler publishes the `JobCreated` event
**Then** the event's `correlationId` field equals the `jobId`

## 11. Cross-References

| Document                     | Relationship                              |
| ---------------------------- | ----------------------------------------- |
| `specs/system.md`            | Defines endpoints (§6.1, §9), workflow    |
|                              | (§3), and constraints (§4)                |
| `specs/constitution.md`      | Governance rules for async, DI, logging,  |
|                              | and code standards (§6)                   |
| `specs/events/job-created.md`| Event schema and parameters published     |
|                              | by these endpoints                        |
| `specs/api/jobs-service.spec.md` | Jobs Service contract consumed by     |
|                              | these handlers for job creation           |
| `specs/api/job-status.spec.md`   | Status API that reads job state       |
|                              | created by these handlers                 |
