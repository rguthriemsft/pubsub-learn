# Event Specification: JobFailed

**Status**: Approved
**Created**: 2026-02-28
**Last Updated**: 2026-02-28
**Governing Specs**: `specs/system.md`, `specs/constitution.md`

---

## 1. Overview

The `JobFailed` event signals that a Worker Function was unable to
complete a file operation. This event represents a fact — the job
record in Redis has transitioned to state `Failed` and the error has
been recorded in SQL.

Failure may occur during operation execution, during persistence of
results, or due to infrastructure errors. The event carries structured
error information to support diagnostics and user-facing messaging.

## 2. Event Identity

| Field          | Value                                              |
| -------------- | -------------------------------------------------- |
| Event Name     | `JobFailed`                                        |
| Event Type     | `PortalJobSystem.Jobs.JobFailed`                   |
| Source          | The Worker Function that attempted the operation    |
| Data Version   | `1.0`                                              |
| Producer       | Worker Functions (Azure Functions — EventGrid      |
|                | trigger / Durable Functions)                       |
| Consumer(s)    | Status API (cache invalidation), Portal SPA        |
|                | (via polling), audit/logging systems               |

## 3. Trigger Condition

This event is published when ANY of the following conditions are met
during job processing:

1. The file operation itself fails (e.g., file not found, permission
   denied, path conflict).
2. The operation succeeds but SQL persistence of the result fails.
3. An infrastructure error prevents processing (e.g., timeout,
   transient Azure service failure after retries exhausted).
4. Parameter validation fails in the Worker Function (malformed or
   missing parameters that passed API validation).

The Worker Function MUST:

- Update the job state to `Failed` in Redis before publishing.
- Record the error in SQL before publishing.
- Publish this event only once per failure (after all retries within
  the worker are exhausted).

## 4. Event Schema

The event uses the Azure Event Grid event schema. The `data` property
carries the domain-specific payload.

### 4.1. Envelope (Event Grid Standard)

```json
{
  "id": "<globally-unique-event-id>",
  "eventType": "PortalJobSystem.Jobs.JobFailed",
  "subject": "/jobs/<jobId>",
  "eventTime": "<ISO-8601-timestamp>",
  "dataVersion": "1.0",
  "data": { ... }
}
```

| Field        | Type   | Required | Description                              |
| ------------ | ------ | -------- | ---------------------------------------- |
| `id`         | string | MUST     | Globally unique event identifier (GUID). |
| `eventType`  | string | MUST     | `PortalJobSystem.Jobs.JobFailed`         |
| `subject`    | string | MUST     | `/jobs/{jobId}`                           |
| `eventTime`  | string | MUST     | ISO 8601 UTC timestamp of publication.   |
| `dataVersion`| string | MUST     | `1.0`                                    |
| `data`       | object | MUST     | Domain payload (see Section 4.2).        |

### 4.2. Data Payload

```json
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "jobType": "move-file",
  "source": "/api/files/move",
  "failedAt": "2026-02-28T14:30:12.000Z",
  "duration": "PT12S",
  "error": {
    "code": "FILE_NOT_FOUND",
    "message": "Source file does not exist.",
    "category": "validation",
    "retryable": false
  },
  "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

| Field            | Type   | Required | Description                                   |
| ---------------- | ------ | -------- | --------------------------------------------- |
| `jobId`          | string | MUST     | Unique job identifier (GUID). Matches the     |
|                  |        |          | `jobId` from the originating `JobCreated`      |
|                  |        |          | event.                                         |
| `jobType`        | string | MUST     | The file operation that was attempted. One of: |
|                  |        |          | `move-file`, `move-folder`, `create-file`,     |
|                  |        |          | `upload-file`, `delete-file`.                  |
| `source`         | string | MUST     | The API endpoint that originated the job.      |
| `failedAt`       | string | MUST     | ISO 8601 UTC timestamp of failure.             |
| `duration`       | string | MUST     | ISO 8601 duration from Processing start to     |
|                  |        |          | failure.                                       |
| `error`          | object | MUST     | Structured error information                   |
|                  |        |          | (see Section 4.3).                             |
| `correlationId`  | string | MUST     | Correlation identifier for end-to-end tracing. |
|                  |        |          | Carried forward from the `JobCreated` event.   |

### 4.3. Error Object

The `error` object provides structured failure information for both
diagnostics and user-facing messaging.

| Field       | Type    | Required | Description                                |
| ----------- | ------- | -------- | ------------------------------------------ |
| `code`      | string  | MUST     | Machine-readable error code (see 4.4).     |
| `message`   | string  | MUST     | Human-readable error description. MUST     |
|             |         |          | NOT contain stack traces or internal        |
|             |         |          | implementation details.                     |
| `category`  | string  | MUST     | Error classification. One of:               |
|             |         |          | `validation`, `permission`, `not-found`,    |
|             |         |          | `conflict`, `infrastructure`, `unknown`.    |
| `retryable` | boolean | MUST     | Whether the operation may succeed on retry. |
| `details`   | string  | MAY      | Additional diagnostic context. MAY contain  |
|             |         |          | technical details for logging but MUST NOT  |
|             |         |          | be displayed to end users.                  |

### 4.4. Error Codes

Standard error codes used across all file operations:

| Code                    | Category         | Retryable | Description                    |
| ----------------------- | ---------------- | --------- | ------------------------------ |
| `FILE_NOT_FOUND`        | `not-found`      | false     | Source file does not exist.     |
| `FOLDER_NOT_FOUND`      | `not-found`      | false     | Source folder does not exist.   |
| `PATH_CONFLICT`         | `conflict`       | false     | Destination already exists.    |
| `PERMISSION_DENIED`     | `permission`     | false     | Insufficient permissions.      |
| `INVALID_PARAMETERS`    | `validation`     | false     | Parameters failed validation.  |
| `STORAGE_UNAVAILABLE`   | `infrastructure` | true      | Storage service unreachable.   |
| `SQL_WRITE_FAILED`      | `infrastructure` | true      | SQL persistence failed.        |
| `REDIS_WRITE_FAILED`    | `infrastructure` | true      | Redis state update failed.     |
| `OPERATION_TIMEOUT`     | `infrastructure` | true      | Operation exceeded time limit. |
| `UNKNOWN_ERROR`         | `unknown`        | false     | Unclassified failure.          |

## 5. Idempotency

| Aspect          | Rule                                                  |
| --------------- | ----------------------------------------------------- |
| Idempotency Key | `id` (the Event Grid envelope `id` field)             |
| Consumer Rule   | Consumers MUST check whether they have already        |
|                 | processed an event with the given `id` before acting. |
|                 | Duplicate events MUST be acknowledged without         |
|                 | re-processing.                                        |
| Producer Rule   | The Worker Function MUST generate a unique `id`       |
|                 | per event publication. Re-publishing the same          |
|                 | failure MUST use a different event `id`.               |

## 6. Delivery Guarantees

| Aspect              | Value                                             |
| -------------------- | ------------------------------------------------- |
| Delivery Semantics   | At-least-once (Event Grid default)                |
| Retry Policy         | Event Grid exponential backoff (default config).  |
|                      | Specific retry counts defined in infrastructure   |
|                      | specification.                                    |
| Dead-Letter          | Failed events MUST be routed to a dead-letter     |
|                      | storage container. Configuration defined in       |
|                      | infrastructure specification.                     |
| Ordering             | NOT guaranteed. Consumer MUST NOT depend on event |
|                      | arrival order.                                    |
| Max Event Size       | 1 MB (Event Grid limit).                          |

## 7. Versioning Strategy

| Version Change Type            | Action Required                          |
| ------------------------------ | ---------------------------------------- |
| New optional field in `data`   | Increment minor version (`1.0` → `1.1`). |
|                                | Existing consumers MUST tolerate unknown |
|                                | fields.                                  |
| Remove or rename field         | Increment major version. Introduce new   |
|                                | event type (`JobFailed.v2`). Deprecate   |
|                                | current version with migration period.   |
| Change field type              | Treat as major version change.           |
| New error codes                | Additive — no version change required.   |
|                                | Consumers MUST tolerate unknown codes.   |
| Change `eventType` string      | Treat as a new event type entirely.      |

Current version: **1.0**

## 8. Consumer Obligations

Any consumer subscribing to `JobFailed` MUST:

1. Be idempotent (see Section 5).
2. Tolerate unknown fields in the `data` payload.
3. Tolerate unknown error codes in `error.code`.
4. NOT assume event ordering.
5. Complete processing within the Event Grid delivery timeout.
6. Return a success status code to acknowledge receipt.
7. Log the `correlationId` in all related operations.
8. NOT expose `error.details` to end users.

## 9. Relationship to Other Events

| Event          | Relationship                                         |
| -------------- | ---------------------------------------------------- |
| `JobCreated`   | Precedes `JobFailed`. Every `JobFailed` MUST          |
|                | reference a `jobId` from a prior `JobCreated` event. |
| `JobStarted`   | Precedes `JobFailed`. The worker publishes            |
|                | `JobStarted` before beginning the operation that      |
|                | may lead to failure.                                  |
| `JobCompleted` | Mutually exclusive terminal state. A job ends with    |
|                | exactly one of `JobCompleted` or `JobFailed`.         |

## 10. Example: Complete Event

```json
{
  "id": "c3d4e5f6-a7b8-9012-cdef-123456789012",
  "eventType": "PortalJobSystem.Jobs.JobFailed",
  "subject": "/jobs/3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "eventTime": "2026-02-28T14:30:12.000Z",
  "dataVersion": "1.0",
  "data": {
    "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "jobType": "move-file",
    "source": "/api/files/move",
    "failedAt": "2026-02-28T14:30:12.000Z",
    "duration": "PT12S",
    "error": {
      "code": "FILE_NOT_FOUND",
      "message": "Source file does not exist.",
      "category": "not-found",
      "retryable": false
    },
    "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
  }
}
```

## 11. Governing References

| Document                     | Location                            |
| ---------------------------- | ----------------------------------- |
| Engineering Constitution     | `specs/constitution.md`             |
| System Specification         | `specs/system.md`                   |
| Infrastructure Specification | `specs/infrastructure.md`           |
| Event: JobCreated            | `specs/events/job-created.md`       |
| Event: JobStarted            | `specs/events/job-started.md`       |
| Event: JobCompleted          | `specs/events/job-completed.md`     |
| Feature: File Workers        | `specs/worker/file-workers.spec.md` |
