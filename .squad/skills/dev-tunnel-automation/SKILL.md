---
name: "dev-tunnel-automation"
description: "Automated Azure dev tunnel setup for local Event Grid webhook testing with ephemeral tunnels"
domain: "local-dev"
confidence: "high"
source: "earned"
---

## Context

Azure Event Grid requires publicly accessible HTTPS endpoints for webhook subscriptions. In local development, Azure Functions Workers run on localhost and cannot receive Event Grid events without a tunnel. Dev tunnels provide secure public URLs, but pre-created tunnels frequently fail to forward traffic. This skill documents the battle-tested ephemeral tunnel approach.

## Patterns

### Ephemeral Tunnels Are 100% Reliable

After 4+ hours of debugging, the team discovered:
- **Pre-created tunnels FAIL**: `devtunnel create` + `devtunnel port create` + `devtunnel host` creates tunnels that connect to relay but don't forward traffic
- **Ephemeral tunnels WORK**: `devtunnel host -p PORT --allow-anonymous` creates and hosts in one step, 100% reliable across multiple test iterations

```bash
# RELIABLE — Ephemeral tunnel (creates + hosts atomically)
devtunnel host -p 7071 --allow-anonymous

# UNRELIABLE — Pre-created tunnel (frequently fails to forward)
devtunnel create --allow-anonymous
devtunnel port create -p 7071
devtunnel host
```

### URL Parsing Strategy

Ephemeral tunnels output URL in human-readable format, NOT JSON:

```bash
# Parse from "Connect via browser:" line
TUNNEL_URL=$(devtunnel host -p 7071 --allow-anonymous 2>&1 | \
    grep "Connect via browser:" | \
    awk '{print $NF}')

# Write to temp file for other scripts
echo "$TUNNEL_URL" > /tmp/devtunnel-url.txt
```

### Event Grid Webhook Validation Flow

Azure Event Grid performs validation before accepting subscriptions:
1. Azure POSTs to webhook URL with `aeg-event-type: SubscriptionValidation` header
2. Payload contains `validationCode` field
3. Functions runtime auto-responds with `{"validationResponse": "<code>"}`
4. Azure completes subscription creation

**Critical**: Pre-flight health check ensures Functions endpoint is ready before creating subscription. Without this, validation request times out and subscription fails.

```bash
# Pre-flight health check (30s with retries)
for i in {1..30}; do
    if curl -sf "$TUNNEL_URL/api/health" > /dev/null 2>&1; then
        break
    fi
    sleep 1
done
```

### Webhook URL Format

Azure Functions Event Grid trigger webhook URL:
```
http://host:port/runtime/webhooks/EventGrid?functionName=FileOperationFunction
```

- Path: `/runtime/webhooks/EventGrid` (Functions runtime convention)
- Query param: `functionName=<FunctionName>` (routes to specific trigger)
- Header: `aeg-event-type: Notification` for event delivery (NOT validation)

### Cleanup Pattern

Use `devtunnel delete-all -f` for cleanup. Ephemeral tunnels don't persist, but force deletion ensures no stale state:

```bash
# Clean up tunnels
devtunnel delete-all -f

# Clean up Event Grid subscription
az eventgrid event-subscription delete \
    --name local-dev-webhook \
    --source-resource-id <topic-resource-id>
```

### VS Code Integration

Three tasks automate the workflow:
1. **devtunnel-start** (background task): Hosts tunnel, problem matcher tracks URL
2. **devtunnel-eventgrid-subscribe**: Creates/updates Event Grid subscription
3. **devtunnel-teardown**: Cleans up subscription and tunnels
4. **devtunnel-setup** (compound): One-click setup (start + subscribe)

```json
{
  "label": "devtunnel-start",
  "type": "shell",
  "command": "${workspaceFolder}/scripts/devtunnel-start.sh",
  "isBackground": true,
  "problemMatcher": {
    "pattern": {
      "regexp": "^Tunnel URL: (.*)$",
      "message": 1
    },
    "background": {
      "activeOnStart": true,
      "beginsPattern": "^Starting dev tunnel",
      "endsPattern": "^Tunnel URL:"
    }
  }
}
```

## Examples

### Script: devtunnel-start.sh

```bash
#!/bin/bash
set -euo pipefail

echo "Starting dev tunnel on port 7071..."

# Ephemeral tunnel — creates and hosts atomically
TUNNEL_OUTPUT=$(devtunnel host -p 7071 --allow-anonymous 2>&1 | tee /dev/tty)

# Parse URL from output
TUNNEL_URL=$(echo "$TUNNEL_OUTPUT" | grep "Connect via browser:" | awk '{print $NF}')

# Write to temp file for subscribe script
echo "$TUNNEL_URL" > /tmp/devtunnel-url.txt

echo "Tunnel URL: $TUNNEL_URL"
echo "Tunnel ready. Press Ctrl+C to stop."

# Keep running (background task)
wait
```

### Script: devtunnel-subscribe.sh

```bash
#!/bin/bash
set -euo pipefail

# Read tunnel URL from temp file
TUNNEL_URL=$(cat /tmp/devtunnel-url.txt)
WEBHOOK_URL="$TUNNEL_URL/runtime/webhooks/EventGrid?functionName=FileOperationFunction"

# Pre-flight health check
echo "Waiting for Functions runtime..."
for i in {1..30}; do
    if curl -sf "$TUNNEL_URL/api/health" > /dev/null 2>&1; then
        echo "Functions runtime ready"
        break
    fi
    [ $i -eq 30 ] && echo "Timeout waiting for Functions runtime" && exit 1
    sleep 1
done

# Create/update Event Grid subscription
az eventgrid event-subscription create \
    --name local-dev-webhook \
    --source-resource-id /subscriptions/.../resourceGroups/.../providers/Microsoft.EventGrid/topics/portal-events \
    --endpoint "$WEBHOOK_URL" \
    --endpoint-type webhook
```

### Script: devtunnel-teardown.sh

```bash
#!/bin/bash
set -euo pipefail

echo "Cleaning up Event Grid subscription..."
az eventgrid event-subscription delete \
    --name local-dev-webhook \
    --source-resource-id <topic-resource-id>

echo "Cleaning up dev tunnels..."
devtunnel delete-all -f

echo "Teardown complete"
```

## Anti-Patterns

- **Don't use pre-created tunnels** — They frequently fail to forward traffic despite appearing healthy
- **Don't skip pre-flight health check** — Event Grid validation will timeout if Functions isn't ready
- **Don't parse JSON output** — Ephemeral tunnels output human-readable format; parse "Connect via browser:" line
- **Don't forget --allow-anonymous** — Tunnel requires anonymous access for Event Grid to POST validation requests
- **Don't rely on tunnel persistence** — Ephemeral tunnels are temporary; always recreate per session

## Gotchas

- **Prerequisites**: Users must run `devtunnel login` and `az login` once before first use
- **Port conflicts**: Ensure port 7071 isn't already in use (check with `lsof -i :7071`)
- **Validation timeout**: Event Grid has 30s timeout for validation response; ensure Functions runtime is healthy
- **Traffic forwarding**: If tunnel connects but no traffic flows, stop and recreate (ephemeral pattern avoids this)
- **Subscription cleanup**: Always delete subscriptions before deleting tunnels to avoid orphaned subscriptions

## References

- Scripts: `scripts/devtunnel-start.sh`, `scripts/devtunnel-subscribe.sh`, `scripts/devtunnel-teardown.sh`
- VS Code tasks: `.vscode/tasks.json` (devtunnel-start, devtunnel-eventgrid-subscribe, devtunnel-teardown, devtunnel-setup)
- Kane's history: "Ephemeral Dev Tunnels Are Reliable" (2025-03-12)
- Demo script: `docs/demo-script.md` (Steps 3-6 automated by these tasks)
