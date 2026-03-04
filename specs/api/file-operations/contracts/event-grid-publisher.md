# Contract: Event Grid Publisher

**Feature**: File Operations API  
**Spec Reference**: §6, §6.1, §6.2, §6.3  
**Event Schema**: `specs/events/job-created.md`

---

## Published Event

Each endpoint handler publishes one `JobCreated` event per successful
job creation.

### Event Grid Event (Standard Schema)

```json
{
  "id": "<event-id-guid>",
  "eventType": "PortalJobSystem.Jobs.JobCreated",
  "subject": "/jobs/<jobId>",
  "eventTime": "2026-03-04T12:00:00.000Z",
  "dataVersion": "1.0",
  "data": {
    "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "jobType": "move",
    "source": "/api/files/move",
    "submittedAt": "2026-03-04T12:00:00.000Z",
    "submittedBy": "portal-user",
    "parameters": {
      "sourcePath": "/documents/report.pdf",
      "destinationPath": "/archive/2026/report.pdf"
    },
    "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
  }
}
```

### Field Mapping

| Event Field | Source | Notes |
|-------------|--------|-------|
| `id` | New GUID | Event-level unique ID (not the job ID) |
| `eventType` | Constant | `"PortalJobSystem.Jobs.JobCreated"` |
| `subject` | `/jobs/{jobId}` | Job-scoped subject |
| `eventTime` | `DateTime.UtcNow` | ISO 8601 UTC |
| `dataVersion` | `"1.0"` | Constant per event spec §4.1 |
| `data.jobId` | `IJobsService.CreateJobAsync()` return | GUID from Redis |
| `data.jobType` | Endpoint-specific constant | `move` / `create` / `upload` / `delete` |
| `data.source` | Endpoint route path | e.g., `/api/files/move` |
| `data.submittedAt` | `DateTime.UtcNow` | Same timestamp used for job creation |
| `data.submittedBy` | `"portal-user"` | Hardcoded until auth is implemented (§6) |
| `data.parameters` | Request body fields | Operation-specific (see event spec §4.3) |
| `data.correlationId` | Header or jobId | From `X-Correlation-ID` header or defaults to jobId (§6.2) |

### Publisher Interface

```csharp
// Azure SDK — registered as singleton in DI
EventGridPublisherClient _publisherClient;

var egEvent = new EventGridEvent(
    subject: $"/jobs/{jobId}",
    eventType: "PortalJobSystem.Jobs.JobCreated",
    dataVersion: "1.0",
    data: BinaryData.FromObjectAsJson(payload));

await _publisherClient.SendEventAsync(egEvent, cancellationToken);
```

### Failure Behavior (§6.1)

1. Azure SDK retries automatically (exponential backoff, 3 attempts).
2. On final failure (`RequestFailedException`):
   - Log at Error level with jobId and exception.
   - Call `IJobsService.TryDeleteAsync(jobId)` — best-effort cleanup.
   - If delete also fails, log secondary failure at Error level.
   - Return 500 Internal Server Error.
