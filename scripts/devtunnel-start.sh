#!/bin/bash
set -euo pipefail

# ============================================================================
# Dev Tunnel Start Script
# Creates and starts an ephemeral dev tunnel on port 7071 for Azure Functions
# ============================================================================

TUNNEL_PORT=7071
TUNNEL_URL_FILE="/tmp/devtunnel-url.txt"

# Cleanup function to remove the tunnel URL file on exit
cleanup() {
    rm -f "$TUNNEL_URL_FILE"
    echo ""
    echo "Tunnel stopped and URL file cleaned up"
}

trap cleanup EXIT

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
echo "Starting Ephemeral Dev Tunnel for Azure Functions"
echo "============================================================================"
echo ""
echo "Using ephemeral tunnel (creates and hosts in one step)"
echo "This approach is more reliable than pre-created persistent tunnels"
echo ""

# Start the tunnel and capture output to extract the URL
# We run this in the foreground and let it block
echo "Starting tunnel on port $TUNNEL_PORT with anonymous access..."
echo "Look for the 'Connect via browser:' line to get the tunnel URL"
echo ""
echo "Press Ctrl+C to stop the tunnel"
echo ""
echo "============================================================================"

# Use devtunnel host with ephemeral tunnel - this command will block
# and the URL will be printed in its output
devtunnel host -p "$TUNNEL_PORT" --allow-anonymous | tee >(
    # Extract the tunnel URL from the output and save it to a file
    grep -o 'https://[^ ]*' | head -1 > "$TUNNEL_URL_FILE"
)
