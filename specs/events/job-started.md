# Event Specification: JobStarted

**Status**: Approved
**Created**: 2026-03-01
**Last Updated**: 2026-03-01
**Governing Specs**: `specs/system.md`, `specs/constitution.md`

---

## 1. Overview

The `JobStarted` event signals that a Worker Function has received a
`JobCreated` event and begun executing the requested file operation.
This event represents a fact — the job record in Redis has
transitioned from state `Submitted` to state `Processing`.

Publishing this event enables the Status API and Portal SPA to show
real-time progress feedback, distinguishing between jobs that are
queued (Submitted) and jobs that are actively running (Processing).

## 2. Event Identity

| Field          | Value                                              |
| -------------- | -------------------------------------------------- |
| Event Name     | `JobStarted`                                       |
| Event Type     | `PortalJobSystem.Jobs.JobStarted`                  |
| Source          | The Worker Function that began executing the       |
|                | operation                                          |
| Data Version   | `1.0`                                              |
| Producer       | Worker Functions (Azure Functions — EventGrid      |
|                | trigger / Durable Functions)                       |
| Consumer(s)    | Status API (cache invalidation), Portal SPA        |
|                | (via polling), audit/logging systems               |

## 3. Trigger Condition

This event is published when ALL of the following conditions are met:

1. A Worker Function has received and acknowledged a `JobCreated`
   event.
2. The Worker Function has validated the event payload and confirmed
   the job is not a duplicate (idempotency check passes).
3. The job state in Redis has been updated from `Submitted` to
   `Processing`.

The event MUST NOT be published if:

- The idempotency check determines the job has already been started,
  completed, or failed.
- The Redis state update from `Submitted` to `Processing` fails.

## 4. Event Schema

The event uses the Azure Event Grid event schema. The `data` property
carries the domain-specific payload.

### 4.1. Envelope (Event Grid Standard)

```json
{
  "id": "<globally-unique-event-id>",
  "eventType": "PortalJobSystem.Jobs.JobStarted",
  "subject": "/jobs/<jobId>",
  "eventTime": "<ISO-8601-timestamp>",
  "dataVersion": "1.0",
  "data": { ... }
}
```

| Field        | Type   | Required | Description                              |
| ------------ | ------ | -------- | ---------------------------------------- |
| `id`         | string | MUST     | Globally unique event identifier (GUID). |
| `eventType`  | string | MUST     | `PortalJobSystem.Jobs.JobStarted`        |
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
  "startedAt": "2026-03-01T10:15:02.000Z",
  "workerInstance": "worker-func-01",
  "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

| Field            | Type   | Required | Description                                   |
| ---------------- | ------ | -------- | --------------------------------------------- |
| `jobId`          | string | MUST     | Unique job identifier (GUID). Matches the     |
|                  |        |          | `jobId` from the originating `JobCreated`      |
|                  |        |          | event.                                         |
| `jobType`        | string | MUST     | The file operation being executed. One of:     |
|                  |        |          | `move-file`, `move-folder`, `create-file`,     |
|                  |        |          | `upload-file`, `delete-file`.                  |
| `source`         | string | MUST     | The API endpoint that originated the job.      |
| `startedAt`      | string | MUST     | ISO 8601 UTC timestamp of when the worker      |
|                  |        |          | began processing.                              |
| `workerInstance`  | string | MAY      | Identifier of the worker function instance     |
|                  |        |          | handling this job. Useful for diagnostics.     |
| `correlationId`  | string | MUST     | Correlation identifier for end-to-end tracing. |
|                  |        |          | Carried forward from the `JobCreated` event.   |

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
|                 | start signal MUST use a different event `id`.          |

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
|                                | event type (`JobStarted.v2`). Deprecate  |
|                                | current version with migration period.   |
| Change field type              | Treat as major version change.           |
| Change `eventType` string      | Treat as a new event type entirely.      |

Current version: **1.0**

## 8. Consumer Obligations

Any consumer subscribing to `JobStarted` MUST:

1. Be idempotent (see Section 5).
2. Tolerate unknown fields in the `data` payload.
3. NOT assume event ordering.
4. Complete processing within the Event Grid delivery timeout.
5. Return a success status code to acknowledge receipt.
6. Log the `correlationId` in all related operations.

## 9. Relationship to Other Events

| Event          | Relationship                                         |
| -------------- | ---------------------------------------------------- |
| `JobCreated`   | Precedes `JobStarted`. Every `JobStarted` MUST       |
|                | reference a `jobId` from a prior `JobCreated` event. |
| `JobCompleted` | Follows `JobStarted` on success. A job that has      |
|                | started will end with exactly one of `JobCompleted`  |
|                | or `JobFailed`.                                      |
| `JobFailed`    | Follows `JobStarted` on failure. A job that has      |
|                | started will end with exactly one of `JobCompleted`  |
|                | or `JobFailed`.                                      |

## 10. Example: Complete Event

```json
{
  "id": "d4e5f6a7-b8c9-0123-defa-234567890123",
  "eventType": "PortalJobSystem.Jobs.JobStarted",
  "subject": "/jobs/3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "eventTime": "2026-03-01T10:15:02.000Z",
  "dataVersion": "1.0",
  "data": {
    "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "jobType": "move-file",
    "source": "/api/files/move",
    "startedAt": "2026-03-01T10:15:02.000Z",
    "workerInstance": "worker-func-01",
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
| Event: JobCompleted          | `specs/events/job-completed.md`     |
| Event: JobFailed             | `specs/events/job-failed.md`        |
| Feature: File Workers        | `specs/worker/file-workers.spec.md` |
