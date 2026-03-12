#!/bin/bash
set -euo pipefail

# ============================================================================
# Event Grid Subscription Script
# Creates Azure Event Grid subscription pointing to local dev tunnel
# ============================================================================

SUBSCRIPTION_NAME="local-functions-sub"
TOPIC_NAME="portaljobs-dev"
RESOURCE_GROUP="pubsub"
FUNCTION_NAME="FileOperationFunction"

echo "============================================================================"
echo "Creating Event Grid Subscription"
echo "============================================================================"

# Check if az CLI is installed
if ! command -v az &> /dev/null; then
    echo "Error: Azure CLI not found. Install from https://aka.ms/azure-cli"
    exit 1
fi

# Check if logged in to Azure
if ! az account show &> /dev/null; then
    echo "Error: Not logged in to Azure. Run: az login"
    exit 1
fi

# Get tunnel URL from running tunnel
echo "Looking for active dev tunnel..."
TUNNEL_LIST=$(devtunnel list --output json 2>/dev/null || echo "[]")
TUNNEL_ID=$(echo "$TUNNEL_LIST" | grep -o '"tunnelId":"[^"]*"' | head -1 | cut -d'"' -f4 || echo "")

if [[ -z "$TUNNEL_ID" ]]; then
    echo "Error: No active dev tunnel found. Run devtunnel-start task first."
    exit 1
fi

# Get tunnel details to construct URL
TUNNEL_DETAILS=$(devtunnel show "$TUNNEL_ID" --output json 2>/dev/null)
TUNNEL_URI=$(echo "$TUNNEL_DETAILS" | grep -o '"uri":"[^"]*"' | head -1 | cut -d'"' -f4)

if [[ -z "$TUNNEL_URI" ]]; then
    echo "Error: Could not retrieve tunnel URL"
    exit 1
fi

# Construct the full webhook URL with port 7071
TUNNEL_BASE=$(echo "$TUNNEL_URI" | sed 's|https://||')
TUNNEL_URL="https://${TUNNEL_ID}-7071.${TUNNEL_BASE#*-*.}"
WEBHOOK_ENDPOINT="${TUNNEL_URL}/runtime/webhooks/EventGrid?functionName=${FUNCTION_NAME}"

echo "Tunnel URL: $TUNNEL_URL"
echo "Webhook Endpoint: $WEBHOOK_ENDPOINT"
echo ""

# Get Event Grid topic resource ID
echo "Getting Event Grid topic resource ID..."
TOPIC_RESOURCE_ID=$(az eventgrid topic show \
    --name "$TOPIC_NAME" \
    --resource-group "$RESOURCE_GROUP" \
    --query id \
    --output tsv)

if [[ -z "$TOPIC_RESOURCE_ID" ]]; then
    echo "Error: Could not find Event Grid topic '$TOPIC_NAME' in resource group '$RESOURCE_GROUP'"
    exit 1
fi

echo "Topic Resource ID: $TOPIC_RESOURCE_ID"
echo ""

# Check if subscription already exists
echo "Checking for existing subscription..."
EXISTING_SUB=$(az eventgrid event-subscription show \
    --name "$SUBSCRIPTION_NAME" \
    --source-resource-id "$TOPIC_RESOURCE_ID" \
    --query id --output tsv 2>/dev/null || echo "")

if [[ -n "$EXISTING_SUB" ]]; then
    echo "Subscription '$SUBSCRIPTION_NAME' already exists. Updating..."
    az eventgrid event-subscription update \
        --name "$SUBSCRIPTION_NAME" \
        --source-resource-id "$TOPIC_RESOURCE_ID" \
        --endpoint "$WEBHOOK_ENDPOINT" \
        --endpoint-type webhook
    echo ""
    echo "✓ Subscription updated successfully"
else
    echo "Creating new subscription..."
    az eventgrid event-subscription create \
        --name "$SUBSCRIPTION_NAME" \
        --source-resource-id "$TOPIC_RESOURCE_ID" \
        --endpoint "$WEBHOOK_ENDPOINT" \
        --endpoint-type webhook
    echo ""
    echo "✓ Subscription created successfully"
fi

echo ""
echo "============================================================================"
echo "Event Grid subscription is ready!"
echo "Workers on port 7071 will receive events from topic '$TOPIC_NAME'"
echo "============================================================================"
