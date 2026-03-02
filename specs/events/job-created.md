# Event Specification: JobCreated

**Status**: Approved
**Created**: 2026-02-28
**Last Updated**: 2026-02-28
**Governing Specs**: `specs/system.md`, `specs/constitution.md`

---

## 1. Overview

The `JobCreated` event signals that an Operation API handler has
accepted a file operation request, created a job via the Jobs Service
in Redis, and is requesting asynchronous processing. This event
represents a fact — a job record exists in Redis with state
`Submitted` — not a command.

Each supported file operation (move file, move folder, create file,
upload file, delete file) produces a `JobCreated` event. The
`jobType` field identifies which operation the worker must execute.

## 2. Event Identity

| Field          | Value                                              |
| -------------- | -------------------------------------------------- |
| Event Name     | `JobCreated`                                       |
| Event Type     | `PortalJobSystem.Jobs.JobCreated`                  |
| Source          | The Operation API endpoint that handled the request|
|                | (e.g., `/api/files/move`, `/api/files/upload`)     |
| Data Version   | `1.0`                                              |
| Producer       | Operation API handlers (Azure Functions — HTTP)    |
| Consumer(s)    | Worker Functions (Azure Functions — EventGrid      |
|                | trigger / Durable Functions)                       |

## 3. Trigger Condition

This event is published when ALL of the following conditions are met:

1. An Operation API handler receives a valid request for a file
   operation.
2. Input validation passes.
3. The handler calls the Jobs Service, which assigns a unique job ID
   (GUID) and writes initial state (`Submitted`) to Redis.
4. The Redis write succeeds.

The event MUST NOT be published if validation fails or if the Redis
state write fails.

## 4. Event Schema

The event uses the Azure Event Grid event schema. The `data` property
carries the domain-specific payload.

### 4.1. Envelope (Event Grid Standard)

```json
{
  "id": "<globally-unique-event-id>",
  "eventType": "PortalJobSystem.Jobs.JobCreated",
  "subject": "/jobs/<jobId>",
  "eventTime": "<ISO-8601-timestamp>",
  "dataVersion": "1.0",
  "data": { ... }
}
```

| Field        | Type   | Required | Description                              |
| ------------ | ------ | -------- | ---------------------------------------- |
| `id`         | string | MUST     | Globally unique event identifier (GUID). |
| `eventType`  | string | MUST     | `PortalJobSystem.Jobs.JobCreated`        |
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
  "submittedAt": "2026-02-28T14:30:00.000Z",
  "submittedBy": "portal-user",
  "parameters": {
    "sourcePath": "/documents/report.pdf",
    "destinationPath": "/archive/2026/report.pdf"
  },
  "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

| Field            | Type   | Required | Description                                   |
| ---------------- | ------ | -------- | --------------------------------------------- |
| `jobId`          | string | MUST     | Unique job identifier (GUID). Assigned by      |
|                  |        |          | the Jobs Service at creation time.             |
| `jobType`        | string | MUST     | Identifies which file operation to execute.    |
|                  |        |          | One of: `move-file`, `move-folder`,            |
|                  |        |          | `create-file`, `upload-file`, `delete-file`.   |
| `source`         | string | MUST     | The API endpoint that originated this event.   |
| `submittedAt`    | string | MUST     | ISO 8601 UTC timestamp of job creation.        |
| `submittedBy`    | string | MUST     | Identifier of the submitting actor.            |
| `parameters`     | object | MUST     | Operation-specific parameters. Structure       |
|                  |        |          | varies by `jobType` (see Section 4.3).         |
| `correlationId`  | string | MUST     | Correlation identifier for end-to-end tracing. |
|                  |        |          | Defaults to `jobId` if not provided by caller. |

### 4.3. Operation-Specific Parameters

Each `jobType` defines a required parameter shape. Workers MUST
validate parameters before executing the operation.

#### `move-file`

| Parameter         | Type   | Required | Description                    |
| ----------------- | ------ | -------- | ------------------------------ |
| `sourcePath`      | string | MUST     | Current file path.             |
| `destinationPath` | string | MUST     | Target file path.              |

#### `move-folder`

| Parameter         | Type   | Required | Description                    |
| ----------------- | ------ | -------- | ------------------------------ |
| `sourcePath`      | string | MUST     | Current folder path.           |
| `destinationPath` | string | MUST     | Target folder path.            |

#### `create-file`

| Parameter         | Type   | Required | Description                    |
| ----------------- | ------ | -------- | ------------------------------ |
| `path`            | string | MUST     | Path for the new file.         |
| `content`         | string | MAY      | Initial file content. Empty    |
|                   |        |          | string if omitted.             |

#### `upload-file`

| Parameter         | Type   | Required | Description                    |
| ----------------- | ------ | -------- | ------------------------------ |
| `destinationPath` | string | MUST     | Target path for uploaded file. |
| `blobReference`   | string | MUST     | Reference to the uploaded blob |
|                   |        |          | in staging storage.            |

#### `delete-file`

| Parameter         | Type   | Required | Description                    |
| ----------------- | ------ | -------- | ------------------------------ |
| `path`            | string | MUST     | Path of the file to delete.    |

## 5. Idempotency

| Aspect          | Rule                                                  |
| --------------- | ----------------------------------------------------- |
| Idempotency Key | `id` (the Event Grid envelope `id` field)             |
| Consumer Rule   | The Worker Function MUST check whether a job with the |
|                 | given `jobId` is already in state `Processing`,       |
|                 | `Completed`, or `Failed` in Redis before executing.   |
|                 | If so, the event MUST be acknowledged without         |
|                 | re-processing.                                        |
| Producer Rule   | The Operation API handler MUST generate a unique `id` |
|                 | per event publication. Re-publishing the same logical  |
|                 | job MUST use a different event `id`.                   |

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
|                                | event type (`JobCreated.v2`). Deprecate  |
|                                | current version with migration period.   |
| Change field type              | Treat as major version change.           |
| Change `eventType` string      | Treat as a new event type entirely.      |

Current version: **1.0**

## 8. Consumer Obligations

Any consumer subscribing to `JobCreated` MUST:

1. Be idempotent (see Section 5).
2. Tolerate unknown fields in the `data` payload.
3. NOT assume event ordering.
4. Complete processing within the Event Grid delivery timeout.
5. Return a success status code to acknowledge receipt.
6. Log the `correlationId` in all related operations.

## 9. Example: Complete Event

```json
{
  "id": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "eventType": "PortalJobSystem.Jobs.JobCreated",
  "subject": "/jobs/3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "eventTime": "2026-02-28T14:30:00.000Z",
  "dataVersion": "1.0",
  "data": {
    "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "jobType": "move-file",
    "source": "/api/files/move",
    "submittedAt": "2026-02-28T14:30:00.000Z",
    "submittedBy": "portal-user",
    "parameters": {
      "sourcePath": "/documents/report.pdf",
      "destinationPath": "/archive/2026/report.pdf"
    },
    "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
  }
}
```

## 10. Relationship to Other Events

| Event          | Relationship                                         |
| -------------- | ---------------------------------------------------- |
| `JobStarted`   | Follows `JobCreated`. The worker publishes            |
|                | `JobStarted` after transitioning the job to           |
|                | `Processing`.                                         |
| `JobCompleted` | Terminal success state following `JobStarted`.         |
| `JobFailed`    | Terminal failure state following `JobStarted`.         |

## 11. Governing References

| Document                     | Location                            |
| ---------------------------- | ----------------------------------- |
| Engineering Constitution     | `specs/constitution.md`             |
| System Specification         | `specs/system.md`                   |
| Infrastructure Specification | `specs/infrastructure.md`           |
| Feature: File Operations API | `specs/api/file-operations.spec.md` |
| Feature: Jobs Service        | `specs/api/jobs-service.spec.md`    |
| Feature: File Workers        | `specs/worker/file-workers.spec.md` |
