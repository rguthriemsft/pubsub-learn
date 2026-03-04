# Data Model: File Operations API

**Feature**: File Operations API  
**Date**: 2026-03-04  
**Spec**: [specs/api/file-operations.spec.md](../file-operations.spec.md)

---

## 1. Request Models

The API layer defines four request models — one per operation endpoint.
These are POCOs used by FastEndpoints for model binding and FluentValidation.

### 1.1. MoveRequest

| Field | Type | Required | Constraints | Spec Reference |
|-------|------|----------|-------------|----------------|
| `SourcePath` | `string` | MUST | Non-empty, valid path (§7.1), ≠ DestinationPath (§7.2) | §4.1 |
| `DestinationPath` | `string` | MUST | Non-empty, valid path (§7.1) | §4.1 |

### 1.2. CreateRequest

| Field | Type | Required | Constraints | Spec Reference |
|-------|------|----------|-------------|----------------|
| `Path` | `string` | MUST | Non-empty, valid path (§7.1) | §4.2 |
| `Content` | `string?` | MAY | Defaults to `""` if omitted or null (§7.4) | §4.2 |

### 1.3. UploadRequest

| Field | Type | Required | Constraints | Spec Reference |
|-------|------|----------|-------------|----------------|
| `DestinationPath` | `string` | MUST | Non-empty, valid path (§7.1) | §4.3 |
| `BlobReference` | `string` | MUST | Non-empty, valid blob ref (§7.3) | §4.3 |

### 1.4. DeleteRequest

| Field | Type | Required | Constraints | Spec Reference |
|-------|------|----------|-------------|----------------|
| `Path` | `string` | MUST | Non-empty, valid path (§7.1) | §4.4 |

---

## 2. Response Models

### 2.1. JobAcceptedResponse (shared)

Returned on 202 Accepted from all four endpoints.

| Field | Type | Always Present | Description | Spec Reference |
|-------|------|----------------|-------------|----------------|
| `JobId` | `string` | MUST | GUID v4, lowercase dashed (36 chars) | §5.1 |
| `JobType` | `string` | MUST | `move` \| `create` \| `upload` \| `delete` | §5.1 |
| `Status` | `string` | MUST | Always `"Submitted"` | §5.1 |
| `StatusUrl` | `string` | MUST | `/api/jobs/{jobId}/status` | §5.1 |

### 2.2. Error Responses

Error responses use the RFC 7807 Problem Details format via
FastEndpoints' `UseProblemDetails()` configuration. No custom
error model is needed — the framework generates:

| Status | `title` | `errors` | Spec Reference |
|--------|---------|----------|----------------|
| 400 | `"Validation Failed"` | Field → messages map | §5.2 |
| 400 | `"Malformed Request Body"` | `"$"` → parse error | §5.6 |
| 400 | `"Request Body Required"` | `"$"` → empty body | §5.7 |
| 405 | `"Method Not Allowed"` | — | §5.5 |
| 415 | `"Unsupported Media Type"` | — | §5.4 |
| 500 | `"Internal Server Error"` | — | §5.3 |

---

## 3. Validation Constants

Shared constants derived from spec §7.1–§7.4:

| Constant | Value | Source |
|----------|-------|--------|
| `MaxPathLength` | 1024 | §7.1 |
| `MaxBlobReferenceLength` | 1024 | §7.3 |
| `PathAllowedChars` | `a-zA-Z0-9 / - _ . space` | §7.1 |
| `BlobRefAllowedChars` | `a-zA-Z0-9 / - _ .` (no spaces) | §7.3 |
| `PathTraversalPattern` | `..` | §7.1 |
| `ReservedNames` | `CON, PRN, AUX, NUL, COM1–COM9, LPT1–LPT9` | §7.1 |

---

## 4. Consumed Interfaces

The file operations API consumes but does not own these interfaces:

| Interface | Method Called | Returns | Owner |
|-----------|-------------|---------|-------|
| `IJobsService` | `CreateJobAsync(jobType, parameters, correlationId)` | `Guid` (jobId) | `jobs-service.spec.md` |
| `IJobsService` | `TryDeleteAsync(jobId)` | `bool` | `jobs-service.spec.md` |
| `EventGridPublisherClient` | `SendEventAsync(event, ct)` | `Response` | Azure SDK |

---

## 5. Entity Relationships

```
MoveRequest ──┐
CreateRequest ─┤
UploadRequest ─┼──► Endpoint Handler ──► IJobsService.CreateJobAsync()
DeleteRequest ─┘          │                        │
                          │                        ▼
                          │                   JobId (GUID)
                          │                        │
                          ├──► EventGridPublisherClient.SendEventAsync()
                          │         │
                          │         ▼
                          │    JobCreated event (specs/events/job-created.md)
                          │
                          ▼
                   JobAcceptedResponse (202)
```

No database entities are defined by this feature. Redis and SQL are
accessed only through the Jobs Service (system.md §6.2).
