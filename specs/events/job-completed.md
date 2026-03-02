# Event Specification: JobCompleted

**Status**: Approved
**Created**: 2026-02-28
**Last Updated**: 2026-02-28
**Governing Specs**: `specs/system.md`, `specs/constitution.md`

---

## 1. Overview

The `JobCompleted` event signals that a Worker Function has
successfully executed a file operation and persisted the result. This
event represents a fact — the job record in Redis has transitioned to
state `Completed` and the result has been written to SQL.

This event is the terminal success state for any job in the system.

## 2. Event Identity

| Field          | Value                                              |
| -------------- | -------------------------------------------------- |
| Event Name     | `JobCompleted`                                     |
| Event Type     | `PortalJobSystem.Jobs.JobCompleted`                |
| Source          | The Worker Function that executed the operation     |
| Data Version   | `1.0`                                              |
| Producer       | Worker Functions (Azure Functions — EventGrid      |
|                | trigger / Durable Functions)                       |
| Consumer(s)    | Status API (cache invalidation), Portal SPA        |
|                | (via polling), audit/logging systems               |

## 3. Trigger Condition

This event is published when ALL of the following conditions are met:

1. A Worker Function has received and acknowledged a `JobCreated`
   event.
2. The Worker Function has successfully executed the file operation
   (move, create, upload, or delete).
3. The result has been persisted to SQL.
4. The job state in Redis has been updated to `Completed`.

The event MUST NOT be published if the SQL write fails or if the
Redis state update fails. If either persistence step fails after the
operation succeeds, the Worker MUST publish a `JobFailed` event
instead.

## 4. Event Schema

The event uses the Azure Event Grid event schema. The `data` property
carries the domain-specific payload.

### 4.1. Envelope (Event Grid Standard)

```json
{
  "id": "<globally-unique-event-id>",
  "eventType": "PortalJobSystem.Jobs.JobCompleted",
  "subject": "/jobs/<jobId>",
  "eventTime": "<ISO-8601-timestamp>",
  "dataVersion": "1.0",
  "data": { ... }
}
```

| Field        | Type   | Required | Description                                |
| ------------ | ------ | -------- | ------------------------------------------ |
| `id`         | string | MUST     | Globally unique event identifier (GUID).   |
| `eventType`  | string | MUST     | `PortalJobSystem.Jobs.JobCompleted`        |
| `subject`    | string | MUST     | `/jobs/{jobId}`                             |
| `eventTime`  | string | MUST     | ISO 8601 UTC timestamp of publication.     |
| `dataVersion`| string | MUST     | `1.0`                                      |
| `data`       | object | MUST     | Domain payload (see Section 4.2).          |

### 4.2. Data Payload

```json
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "jobType": "move-file",
  "source": "/api/files/move",
  "completedAt": "2026-02-28T14:30:45.000Z",
  "duration": "PT45S",
  "result": {
    "destinationPath": "/archive/2026/report.pdf",
    "bytesProcessed": 1048576
  },
  "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

| Field            | Type   | Required | Description                                   |
| ---------------- | ------ | -------- | --------------------------------------------- |
| `jobId`          | string | MUST     | Unique job identifier (GUID). Matches the     |
|                  |        |          | `jobId` from the originating `JobCreated`      |
|                  |        |          | event.                                         |
| `jobType`        | string | MUST     | The file operation that was executed. One of:  |
|                  |        |          | `move-file`, `move-folder`, `create-file`,     |
|                  |        |          | `upload-file`, `delete-file`.                  |
| `source`         | string | MUST     | The API endpoint that originated the job.      |
| `completedAt`    | string | MUST     | ISO 8601 UTC timestamp of completion.          |
| `duration`       | string | MUST     | ISO 8601 duration of the operation             |
|                  |        |          | (from Processing to Completed).                |
| `result`         | object | MUST     | Operation-specific result data. Structure      |
|                  |        |          | varies by `jobType` (see Section 4.3).         |
| `correlationId`  | string | MUST     | Correlation identifier for end-to-end tracing. |
|                  |        |          | Carried forward from the `JobCreated` event.   |

### 4.3. Operation-Specific Results

Each `jobType` defines a result shape describing what the operation
produced.

#### `move-file`

| Field              | Type    | Required | Description                      |
| ------------------ | ------- | -------- | -------------------------------- |
| `destinationPath`  | string  | MUST     | Final path of the moved file.    |
| `bytesProcessed`   | integer | MAY      | Size of the file in bytes.       |

#### `move-folder`

| Field              | Type    | Required | Description                      |
| ------------------ | ------- | -------- | -------------------------------- |
| `destinationPath`  | string  | MUST     | Final path of the moved folder.  |
| `itemCount`        | integer | MAY      | Number of items moved.           |

#### `create-file`

| Field              | Type    | Required | Description                      |
| ------------------ | ------- | -------- | -------------------------------- |
| `path`             | string  | MUST     | Path of the created file.        |
| `bytesWritten`     | integer | MAY      | Size of the created file.        |

#### `upload-file`

| Field              | Type    | Required | Description                      |
| ------------------ | ------- | -------- | -------------------------------- |
| `destinationPath`  | string  | MUST     | Final path of the uploaded file. |
| `bytesUploaded`    | integer | MAY      | Size of the uploaded file.       |

#### `delete-file`

| Field              | Type    | Required | Description                      |
| ------------------ | ------- | -------- | -------------------------------- |
| `path`             | string  | MUST     | Path of the deleted file.        |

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
|                 | completion MUST use a different event `id`.            |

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
|                                | event type (`JobCompleted.v2`). Deprecate|
|                                | current version with migration period.   |
| Change field type              | Treat as major version change.           |
| Change `eventType` string      | Treat as a new event type entirely.      |

Current version: **1.0**

## 8. Consumer Obligations

Any consumer subscribing to `JobCompleted` MUST:

1. Be idempotent (see Section 5).
2. Tolerate unknown fields in the `data` payload.
3. NOT assume event ordering.
4. Complete processing within the Event Grid delivery timeout.
5. Return a success status code to acknowledge receipt.
6. Log the `correlationId` in all related operations.

## 9. Relationship to Other Events

| Event        | Relationship                                         |
| ------------ | ---------------------------------------------------- |
| `JobCreated` | Precedes `JobCompleted`. Every `JobCompleted` MUST    |
|              | reference a `jobId` from a prior `JobCreated` event. |
| `JobStarted` | Precedes `JobCompleted`. The worker publishes         |
|              | `JobStarted` before beginning the operation that      |
|              | leads to completion.                                  |
| `JobFailed`  | Mutually exclusive terminal state. A job ends with    |
|              | exactly one of `JobCompleted` or `JobFailed`.         |

## 10. Example: Complete Event

```json
{
  "id": "b2c3d4e5-f6a7-8901-bcde-f12345678901",
  "eventType": "PortalJobSystem.Jobs.JobCompleted",
  "subject": "/jobs/3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "eventTime": "2026-02-28T14:30:45.000Z",
  "dataVersion": "1.0",
  "data": {
    "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "jobType": "move-file",
    "source": "/api/files/move",
    "completedAt": "2026-02-28T14:30:45.000Z",
    "duration": "PT45S",
    "result": {
      "destinationPath": "/archive/2026/report.pdf",
      "bytesProcessed": 1048576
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
| Event: JobFailed             | `specs/events/job-failed.md`        |
| Feature: File Workers        | `specs/worker/file-workers.spec.md` |
