#!/bin/bash
set -euo pipefail

# ============================================================================
# Dev Tunnel Teardown Script
# Cleans up Event Grid subscription and dev tunnels
# ============================================================================

SUBSCRIPTION_NAME="local-functions-sub"
TOPIC_NAME="portaljobs-dev"
RESOURCE_GROUP="pubsub"
TUNNEL_URL_FILE="/tmp/devtunnel-url.txt"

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
    # Force delete all tunnels without prompts
    devtunnel delete-all -f 2>/dev/null && echo "✓ All dev tunnels deleted" || echo "  No dev tunnels found (already deleted or never created)"
else
    echo "  devtunnel CLI not found, skipping tunnel deletion"
fi

echo ""

# Clean up tunnel URL file
if [[ -f "$TUNNEL_URL_FILE" ]]; then
    rm -f "$TUNNEL_URL_FILE"
    echo "✓ Cleaned up tunnel URL file"
fi

echo ""
echo "============================================================================"
echo "Teardown Complete"
echo "============================================================================"
