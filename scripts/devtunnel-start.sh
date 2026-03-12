#!/bin/bash
set -euo pipefail

# ============================================================================
# Dev Tunnel Start Script
# Creates and starts a dev tunnel on port 7071 for Azure Functions
# ============================================================================

TUNNEL_PORT=7071
TUNNEL_NAME="local-functions-tunnel"

# Check if devtunnel CLI is installed
if ! command -v devtunnel &> /dev/null; then
    echo "Error: devtunnel CLI not found. Install with:"
    echo "  curl -sL https://aka.ms/DevTunnelCliInstall | bash"
    echo "Then run: devtunnel login"
    exit 1
fi

# Check if already logged in
if ! devtunnel user show &> /dev/null; then
    echo "Error: Not logged in to devtunnel. Run: devtunnel login"
    exit 1
fi

echo "============================================================================"
echo "Starting Dev Tunnel for Azure Functions"
echo "============================================================================"

# Check if a tunnel already exists
EXISTING_TUNNEL=$(devtunnel list --output json 2>/dev/null | grep -o '"tunnelId":"[^"]*"' | head -1 | cut -d'"' -f4 || echo "")

if [[ -n "$EXISTING_TUNNEL" ]]; then
    echo "Found existing tunnel: $EXISTING_TUNNEL"
    TUNNEL_ID="$EXISTING_TUNNEL"
    
    # Check if port 7071 is already configured
    TUNNEL_DETAILS=$(devtunnel show "$TUNNEL_ID" --output json 2>/dev/null || echo "{}")
    if echo "$TUNNEL_DETAILS" | grep -q "\"portNumber\":$TUNNEL_PORT"; then
        echo "Port $TUNNEL_PORT already configured on tunnel"
    else
        echo "Adding port $TUNNEL_PORT to existing tunnel..."
        devtunnel port create "$TUNNEL_ID" -p "$TUNNEL_PORT"
    fi
else
    echo "Creating new tunnel with anonymous access..."
    TUNNEL_OUTPUT=$(devtunnel create --allow-anonymous --output json)
    TUNNEL_ID=$(echo "$TUNNEL_OUTPUT" | grep -o '"tunnelId":"[^"]*"' | cut -d'"' -f4)
    
    if [[ -z "$TUNNEL_ID" ]]; then
        echo "Error: Failed to create tunnel"
        exit 1
    fi
    
    echo "Created tunnel: $TUNNEL_ID"
    echo "Adding port $TUNNEL_PORT..."
    devtunnel port create "$TUNNEL_ID" -p "$TUNNEL_PORT"
fi

# Get the tunnel URL
TUNNEL_URL=$(devtunnel show "$TUNNEL_ID" --output json 2>/dev/null | grep -o '"uri":"[^"]*"' | head -1 | cut -d'"' -f4)

if [[ -n "$TUNNEL_URL" ]]; then
    # Extract base URL and construct port-specific URL
    TUNNEL_BASE=$(echo "$TUNNEL_URL" | sed 's|https://||')
    TUNNEL_WITH_PORT="https://${TUNNEL_ID}-${TUNNEL_PORT}.${TUNNEL_BASE#*-*.}"
    echo ""
    echo "============================================================================"
    echo "Tunnel URL: $TUNNEL_WITH_PORT"
    echo "============================================================================"
    echo ""
fi

echo "Starting tunnel host (this will run in the background)..."
echo "Press Ctrl+C to stop the tunnel"
echo ""

# Host the tunnel (this blocks)
devtunnel host "$TUNNEL_ID"
