---
name: "webhook-eventgrid-publisher"
description: "3-tier Event Grid publisher pattern with webhook delivery for local dev via Aspire"
domain: "event-driven"
confidence: "medium"
source: "earned"
---

## Context

The API needs to publish job lifecycle events to Event Grid. In production, events go to Azure Event Grid topics. In local development, events must reach Azure Functions Workers running on localhost. This skill documents the 3-tier publisher pattern with webhook delivery as the preferred local dev approach.

## Patterns

### 3-Tier Publisher Registration

The API selects publisher implementation based on configuration priority:

1. **Webhook URL** (highest priority): Local dev via Aspire
2. **Topic Endpoint**: Production Azure Event Grid
3. **No configuration**: Local stub (logs only)

```csharp
// backend/api/Program.cs lines 65-101
var eventGridEndpoint = builder.Configuration["EventGrid:TopicEndpoint"];
var webhookUrl = builder.Configuration["EventGrid:WebhookUrl"];

if (!string.IsNullOrWhiteSpace(webhookUrl))
{
    // 1. Webhook delivery for local development (set by Aspire AppHost)
    builder.Services.AddSingleton<IEventGridPublisher>(sp => 
        new WebhookEventGridPublisher(httpClient, webhookUrl, logger));
}
else if (!string.IsNullOrWhiteSpace(eventGridEndpoint))
{
    // 2. Real Azure Event Grid topic (production)
    builder.Services.AddSingleton<IEventGridPublisher>(sp => 
        new EventGridPublisher(client));
}
else
{
    // 3. Local stub — logs events only
    builder.Services.AddSingleton<IEventGridPublisher, LocalEventGridPublisher>();
}
```

### Webhook Delivery Pattern

`WebhookEventGridPublisher` delivers events via HTTP POST to Workers' Functions endpoint:

```csharp
public class WebhookEventGridPublisher : IEventGridPublisher
{
    private readonly HttpClient _httpClient;
    private readonly string _webhookUrl;

    public async Task PublishAsync(EventGridEvent[] events, CancellationToken ct)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, _webhookUrl)
        {
            Content = JsonContent.Create(events)
        };
        
        // Required header for event delivery
        request.Headers.Add("aeg-event-type", "Notification");
        
        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }
}
```

### Webhook URL Format

Azure Functions Event Grid trigger expects:
- **Base URL**: `http://host:port` (Workers endpoint)
- **Path**: `/runtime/webhooks/EventGrid`
- **Query**: `?functionName=FileOperationFunction`
- **Header**: `aeg-event-type: Notification`

Example: `http://localhost:7071/runtime/webhooks/EventGrid?functionName=FileOperationFunction`

### Event Envelope Structure

Events are delivered as JSON array of EventGrid event objects:

```json
[
  {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "subject": "jobs/abc-123",
    "eventType": "PortalJobSystem.Jobs.JobCreated",
    "dataVersion": "1.0",
    "eventTime": "2025-03-12T10:30:00Z",
    "data": {
      "jobId": "abc-123",
      "jobType": "move",
      "status": "Submitted"
    }
  }
]
```

### Aspire Wiring with ReferenceExpression

Aspire passes dynamic Workers endpoint URL to API via environment variable:

```csharp
// aspire/AppHost/Program.cs
var workers = builder.AddProject<Projects.FileWorkers>("workers")
    .WithHttpEndpoint(name: "http");

var api = builder.AddProject<Projects.FileOperationsApi>("api")
    .WithEnvironment("EventGrid__WebhookUrl", 
        ReferenceExpression.Create(
            $"{workers.GetEndpoint("http")}/runtime/webhooks/EventGrid?functionName=FileOperationFunction"))
    .WithReference(redis)
    .WithReference(sql);
```

**Critical**: API does NOT use `.WaitFor(workers)` because failed webhook delivery during startup is acceptable. Workers may not be ready immediately, but API can start and queue events.

### Event Types Constants

Event types are defined in `backend/workers/Models/EventTypes.cs`:

```csharp
public static class EventTypes
{
    public const string JobCreated = "PortalJobSystem.Jobs.JobCreated";
    public const string JobStarted = "PortalJobSystem.Jobs.JobStarted";
    public const string JobCompleted = "PortalJobSystem.Jobs.JobCompleted";
    public const string JobFailed = "PortalJobSystem.Jobs.JobFailed";
    public const string DataVersion = "1.0";
}
```

## Examples

### Publishing an Event

```csharp
// In JobsService
var jobEvent = new EventGridEvent(
    subject: $"jobs/{job.Id}",
    eventType: EventTypes.JobCreated,
    dataVersion: EventTypes.DataVersion,
    data: new { jobId = job.Id, jobType = job.Type, status = job.Status }
);

await _eventGridPublisher.PublishAsync(new[] { jobEvent }, ct);
```

### Testing Webhook Delivery Locally

```bash
# Start Aspire (includes API and Workers)
dotnet run --project aspire/AppHost

# Submit a job via API
curl -X POST http://localhost:7031/api/jobs \
  -H "Content-Type: application/json" \
  -d '{"jobType": "move", "metadata": {...}}'

# Check Workers logs for event receipt
# Workers will process the JobCreated event and start the job
```

## Anti-Patterns

- **Don't hardcode webhook URLs** — Use Aspire `ReferenceExpression` for dynamic resolution
- **Don't forget `aeg-event-type: Notification` header** — Functions runtime requires this for event delivery
- **Don't use `.WaitFor(workers)` on API** — Webhook delivery failures are acceptable during startup
- **Don't mix event types** — Use constants from `EventTypes.cs` to avoid typos
- **Don't send single events** — Event Grid expects array `[...]` even for one event

## Gotchas

- **No validation flow**: Webhook delivery skips Azure Event Grid subscription validation (no `aeg-event-type: SubscriptionValidation`)
- **No retries**: `WebhookEventGridPublisher` doesn't retry failed deliveries; consider adding retry policy
- **Port allocation**: Aspire assigns dynamic ports; always use `ReferenceExpression` to resolve at runtime
- **Local stub fallback**: If neither webhook nor topic configured, events are logged but not delivered

## References

- Registration logic: `backend/api/Program.cs` lines 65-101
- Event types: `backend/workers/Models/EventTypes.cs`
- Aspire wiring: `aspire/AppHost/Program.cs`
- Kane's history: "Dynamic Webhook URL via ReferenceExpression" (2025-03-12)
- Spec: Constitution §9.1 (Event Grid integration)
