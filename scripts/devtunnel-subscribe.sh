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
TUNNEL_URL_FILE="/tmp/devtunnel-url.txt"

echo "============================================================================"
echo "Creating Event Grid Subscription"
echo "============================================================================"

# Check if az CLI is installed
if ! command -v az &> /dev/null; then
    echo "Error: Azure CLI not found. Install from https://aka.ms/azure-cli"
    exit 1
fi

# Check if devtunnel CLI is installed
if ! command -v devtunnel &> /dev/null; then
    echo "Error: devtunnel CLI not found. Install with:"
    echo "  curl -sL https://aka.ms/DevTunnelCliInstall | bash"
    exit 1
fi

# Check if logged in to Azure
if ! az account show &> /dev/null; then
    echo "Error: Not logged in to Azure. Run: az login"
    exit 1
fi

# Get tunnel URL from command line argument or file
if [[ $# -ge 1 ]]; then
    TUNNEL_URL="$1"
    echo "Using tunnel URL from command line: $TUNNEL_URL"
elif [[ -f "$TUNNEL_URL_FILE" ]]; then
    TUNNEL_URL=$(cat "$TUNNEL_URL_FILE")
    echo "Using tunnel URL from file: $TUNNEL_URL"
else
    echo "Error: No tunnel URL found."
    echo "Either:"
    echo "  1. Pass the tunnel URL as an argument: $0 <tunnel-url>"
    echo "  2. Run devtunnel-start.sh first and copy the URL from its output"
    exit 1
fi

# Validate the tunnel URL format
if [[ ! "$TUNNEL_URL" =~ ^https:// ]]; then
    echo "Error: Invalid tunnel URL format. Expected URL starting with https://"
    exit 1
fi

WEBHOOK_ENDPOINT="${TUNNEL_URL}/runtime/webhooks/EventGrid?functionName=${FUNCTION_NAME}"

echo "Tunnel URL: $TUNNEL_URL"
echo "Webhook Endpoint: $WEBHOOK_ENDPOINT"
echo ""

# Pre-check: Verify Workers are responding on the tunnel URL
echo "Verifying Workers are reachable through the tunnel..."
if curl -s -f -m 10 "$TUNNEL_URL" > /dev/null 2>&1; then
    echo "✓ Workers are responding through the tunnel"
else
    echo ""
    echo "WARNING: Could not reach Workers through the tunnel URL"
    echo "This may cause the Event Grid subscription validation to fail."
    echo ""
    echo "Troubleshooting steps:"
    echo "  1. Ensure devtunnel-start.sh is running in another terminal"
    echo "  2. Ensure Aspire is running (Workers on port 7071)"
    echo "  3. Test locally: curl http://localhost:7071"
    echo "  4. Test tunnel: curl $TUNNEL_URL"
    echo ""
    read -p "Continue anyway? (y/N) " -n 1 -r
    echo
    if [[ ! $REPLY =~ ^[Yy]$ ]]; then
        exit 1
    fi
fi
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
