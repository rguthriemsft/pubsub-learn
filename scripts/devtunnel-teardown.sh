#!/bin/bash
set -euo pipefail

# ============================================================================
# Dev Tunnel Teardown Script
# Cleans up Event Grid subscription and dev tunnels
# ============================================================================

SUBSCRIPTION_NAME="local-functions-sub"
TOPIC_NAME="portaljobs-dev"
RESOURCE_GROUP="pubsub"

echo "============================================================================"
echo "Dev Tunnel Teardown"
echo "============================================================================"

# Delete Event Grid subscription
echo "Deleting Event Grid subscription..."
TOPIC_RESOURCE_ID=$(az eventgrid topic show \
    --name "$TOPIC_NAME" \
    --resource-group "$RESOURCE_GROUP" \
    --query id \
    --output tsv 2>/dev/null || echo "")

if [[ -n "$TOPIC_RESOURCE_ID" ]]; then
    # Check if subscription exists
    EXISTING_SUB=$(az eventgrid event-subscription show \
        --name "$SUBSCRIPTION_NAME" \
        --source-resource-id "$TOPIC_RESOURCE_ID" \
        --query id --output tsv 2>/dev/null || echo "")
    
    if [[ -n "$EXISTING_SUB" ]]; then
        az eventgrid event-subscription delete \
            --name "$SUBSCRIPTION_NAME" \
            --source-resource-id "$TOPIC_RESOURCE_ID"
        echo "✓ Event Grid subscription deleted"
    else
        echo "  No subscription found (already deleted or never created)"
    fi
else
    echo "  Warning: Could not find Event Grid topic '$TOPIC_NAME'"
    echo "  Skipping subscription deletion"
fi

echo ""

# Delete all dev tunnels
echo "Deleting all dev tunnels..."
if command -v devtunnel &> /dev/null; then
    # Check if any tunnels exist
    TUNNEL_COUNT=$(devtunnel list --output json 2>/dev/null | grep -c '"tunnelId"' || echo "0")
    
    if [[ "$TUNNEL_COUNT" -gt 0 ]]; then
        devtunnel delete-all
        echo "✓ All dev tunnels deleted"
    else
        echo "  No dev tunnels found (already deleted or never created)"
    fi
else
    echo "  devtunnel CLI not found, skipping tunnel deletion"
fi

echo ""
echo "============================================================================"
echo "Teardown Complete"
echo "============================================================================"
