---
name: "eventgrid-webhook-format"
description: "Azure Event Grid webhook URL format and header requirements for EventGridTrigger functions"
domain: "event-driven"
confidence: "medium"
source: "earned"
---

## Context

Azure Functions with EventGridTrigger bindings can receive events via webhook HTTP POST. The Functions runtime provides a webhook endpoint that handles Event Grid validation and event delivery. This skill documents the URL format, required headers, and validation flow.

## Patterns

### Webhook URL Structure

EventGridTrigger webhook URL follows this format:
```
http://host:port/runtime/webhooks/EventGrid?functionName=FunctionName
```

Components:
- **Host/Port**: Functions host address (e.g., `localhost:7071` or dev tunnel URL)
- **Path**: `/runtime/webhooks/EventGrid` (Functions runtime convention, NOT custom route)
- **Query**: `functionName=<FunctionName>` (routes to specific trigger function)

Example:
```
http://localhost:7071/runtime/webhooks/EventGrid?functionName=FileOperationFunction
```

### Required Headers

#### Event Delivery

For delivering events to the webhook:
```http
POST /runtime/webhooks/EventGrid?functionName=FileOperationFunction
Content-Type: application/json
aeg-event-type: Notification

[...event array...]
```

**Critical**: `aeg-event-type: Notification` header tells Functions runtime this is an event delivery, not a validation request.

Without this header, Functions returns 400 Bad Request.

#### Subscription Validation

Azure Event Grid sends validation request when creating subscriptions:
```http
POST /runtime/webhooks/EventGrid?functionName=FileOperationFunction
Content-Type: application/json
aeg-event-type: SubscriptionValidation

{
  "validationCode": "12345678-abcd-1234-abcd-123456789012",
  "validationUrl": "https://..."
}
```

Functions runtime automatically responds with:
```json
{
  "validationResponse": "12345678-abcd-1234-abcd-123456789012"
}
```

**Critical**: Validation must complete within 30 seconds or Event Grid subscription creation fails.

### Event Array Structure

Events are delivered as JSON array (even for single event):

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

### Event Types for This Project

Defined in `backend/workers/Models/EventTypes.cs`:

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

### Function Declaration

Azure Functions EventGridTrigger binding:

```csharp
[Function("FileOperationFunction")]
public async Task Run(
    [EventGridTrigger] EventGridEvent eventGridEvent,
    CancellationToken ct)
{
    _logger.LogInformation("Received event: {EventType}", eventGridEvent.EventType);
    
    // Handle event based on eventType
    if (eventGridEvent.EventType == EventTypes.JobCreated)
    {
        // Process job creation
    }
}
```

## Examples

### Creating Event Grid Subscription

```bash
# Azure CLI — create webhook subscription
az eventgrid event-subscription create \
    --name local-dev-webhook \
    --source-resource-id /subscriptions/.../providers/Microsoft.EventGrid/topics/portal-events \
    --endpoint "https://abc123.devtunnels.ms/runtime/webhooks/EventGrid?functionName=FileOperationFunction" \
    --endpoint-type webhook
```

### Testing Webhook Locally with curl

```bash
# Send test event
curl -X POST http://localhost:7071/runtime/webhooks/EventGrid?functionName=FileOperationFunction \
  -H "Content-Type: application/json" \
  -H "aeg-event-type: Notification" \
  -d '[
    {
      "id": "test-123",
      "subject": "jobs/test",
      "eventType": "PortalJobSystem.Jobs.JobCreated",
      "dataVersion": "1.0",
      "eventTime": "2025-03-12T10:30:00Z",
      "data": {"jobId": "test", "jobType": "move"}
    }
  ]'
```

### Testing Validation Flow

```bash
# Send validation request (simulate Event Grid)
curl -X POST http://localhost:7071/runtime/webhooks/EventGrid?functionName=FileOperationFunction \
  -H "Content-Type: application/json" \
  -H "aeg-event-type: SubscriptionValidation" \
  -d '{
    "validationCode": "test-validation-code-12345",
    "validationUrl": "https://example.com"
  }'

# Expected response:
# {"validationResponse": "test-validation-code-12345"}
```

## Anti-Patterns

- **Don't use custom routes** — EventGridTrigger uses `/runtime/webhooks/EventGrid`, not `/api/...`
- **Don't omit `aeg-event-type` header** — Functions runtime requires this to differentiate validation vs delivery
- **Don't send single object** — Event Grid always sends array `[...]`, even for one event
- **Don't hardcode function names** — Use constants or configuration to avoid typos
- **Don't skip pre-flight health check** — Validation must complete within 30s; ensure Functions is ready

## Gotchas

- **Validation timeout**: Event Grid has 30s timeout for validation response. If Functions isn't ready, subscription creation fails.
- **Case sensitivity**: `aeg-event-type` header is case-sensitive; use exact casing
- **Query parameter**: `functionName` query parameter is required; omitting it returns 404
- **Local dev vs production**: Local dev uses dev tunnels; production uses public HTTPS endpoints
- **No retry logic**: Functions runtime doesn't retry failed event deliveries; implement your own retry/DLQ

## References

- Event types: `backend/workers/Models/EventTypes.cs`
- Functions trigger: `backend/workers/Functions/FileOperationFunction.cs`
- Webhook delivery: `backend/api/Services/WebhookEventGridPublisher.cs`
- Azure docs: https://learn.microsoft.com/azure/event-grid/webhook-event-delivery
- Functions webhook docs: https://learn.microsoft.com/azure/azure-functions/functions-bindings-event-grid-trigger
