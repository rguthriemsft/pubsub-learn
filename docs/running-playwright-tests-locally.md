# Running Playwright E2E Tests Locally

This guide explains how to run the Playwright end-to-end tests for the Portal Job System with .NET Aspire orchestration.

## Prerequisites

Ensure you have the following installed:

- **.NET 10 SDK** — Required for Aspire AppHost
- **Node.js** (v18+) — For Portal frontend and Playwright
- **Docker Desktop** — Required for Aspire containers (Redis, SQL Server, Azure Storage Emulator)

## Test Modes

The project supports two test execution modes:

1. **Mocked API Tests** (`chromium` project) — Fast isolated tests with intercepted API calls
2. **Real Backend Tests** (`real-backend` project) — Full integration tests against live Aspire services

## Quick Start

### 1. Start Aspire AppHost

From the team root, start all services:

```bash
cd aspire/AppHost
dotnet run
```

This orchestrates:
- Redis (no HTTPS)
- SQL Server (portaldb) with auto-initialized jobs table
- Azure Storage Emulator
- File Operations API (HTTPS port 7031)
- File Workers
- Portal (HTTP port 5173)

Wait until all services show as running in the Aspire dashboard (typically opens at `http://localhost:15001`).

### 2. Running Mocked Tests (Fast)

Mocked tests use intercepted API responses and run independently of the backend:

```bash
cd tests/e2e
npm test
```

These tests:
- Run on the `chromium` project
- Exclude `@real-backend` tagged tests
- Use the custom `mockApi` fixture for API interception
- Auto-start the Portal dev server if not running

### 3. Running Real Backend Tests (Integration)

Real backend tests validate the full stack against live Aspire services:

```bash
cd tests/e2e
npx playwright test --project=real-backend
```

These tests:
- Only run tests tagged with `@real-backend`
- Require all Aspire services to be running
- Use 60-second timeouts
- Capture video and trace on failure for debugging

### 4. Running in Headed Mode

To see the browser during test execution:

```bash
npm run test:headed
```

Or for real-backend tests:

```bash
npx playwright test --project=real-backend --headed
```

## Viewing Test Reports

After test execution, view the HTML report:

```bash
npm run test:report
```

This opens an interactive report with:
- Test results and timings
- Failed test screenshots
- Video recordings (real-backend tests)
- Trace files for debugging

## Test Files Overview

Located in `tests/e2e/tests/`:

- **accessibility.spec.ts** — Axe-based accessibility validation
- **error-handling.spec.ts** — Error scenario coverage
- **job-polling.spec.ts** — Job status polling workflows
- **navigation.spec.ts** — Portal navigation flows
- **operations.spec.ts** — File operation UI interactions
- **real-backend-smoke.spec.ts** — Full integration smoke tests (`@real-backend` tag)

## VS Code DevTunnel Tasks

Real end-to-end testing requires file operations to trigger Event Grid events that reach the Workers through a public tunnel. VS Code tasks automate the setup and teardown of this infrastructure.

### The 4 DevTunnel Tasks

Four tasks are defined in `.vscode/tasks.json`:

1. **devtunnel-start** — Starts an ephemeral devtunnel on port 7071 (Azure Functions Workers port). Runs as a background task.
2. **devtunnel-eventgrid-subscribe** — Creates an Azure Event Grid subscription pointing to the tunnel URL. Webhook endpoint: `{TUNNEL_URL}/runtime/webhooks/EventGrid?functionName=FileOperationFunction`
3. **devtunnel-teardown** — Deletes the Event Grid subscription and cleans up all tunnels.
4. **devtunnel-setup** — Composite task that runs tasks #1 and #2 sequentially (one-command full setup).

### Prerequisites for Event Grid Testing

Before using the devtunnel tasks, ensure:

- **devtunnel CLI** installed: 
  ```bash
  curl -sL https://aka.ms/DevTunnelCliInstall | bash
  devtunnel login
  ```
- **Azure CLI** installed and logged in: `az login`
- Azure Event Grid topic `portaljobs-dev` exists in resource group `pubsub`
- **Aspire AppHost** is running (Workers listening on port 7071)

### How to Use

#### Option A: One-Command Setup (Recommended)

1. Start Aspire AppHost first:
   ```bash
   cd aspire/AppHost
   dotnet run
   ```

2. Open VS Code Command Palette: **Ctrl+Shift+P** → "Tasks: Run Task" → select **devtunnel-setup**
   - This starts the tunnel AND creates the Event Grid subscription automatically
   - Watch the terminal output for the tunnel URL

3. The tunnel URL is saved to `/tmp/devtunnel-url.txt` and printed in the terminal

4. Run real-backend Playwright tests:
   ```bash
   cd tests/e2e
   npx playwright test --project=real-backend
   ```

5. When done, run task **devtunnel-teardown** to clean up

#### Option B: Individual Tasks

If you prefer manual control, run the tasks separately:

1. Run **devtunnel-start** first (keep it running in the terminal)
2. In another terminal, run **devtunnel-eventgrid-subscribe**
3. Run your tests
4. Run **devtunnel-teardown** to clean up

### Direct Shell Script Usage

You can also run the scripts directly from your terminal:

```bash
# Start tunnel (blocks — run in separate terminal)
./scripts/devtunnel-start.sh

# In another terminal, create Event Grid subscription
./scripts/devtunnel-subscribe.sh

# When done, clean up
./scripts/devtunnel-teardown.sh
```

### Important Notes

- **Ephemeral tunnels** (`devtunnel host`) are used, not persistent tunnels — ephemeral tunnels are more reliable for traffic forwarding
- The tunnel **must stay running** for the entire test session
- Event Grid subscription name: `local-functions-sub`
- Verify tunnel is working: `curl {TUNNEL_URL}` should return "No function route found for /"
- File operations in the Portal UI will trigger Event Grid events that are delivered through the tunnel to your local Workers

## Troubleshooting

### Portal won't start

Ensure port 5173 is available:

```bash
lsof -ti:5173 | xargs kill -9  # Kill existing process
```

### Aspire services not running

Check Docker Desktop is running and containers are healthy:

```bash
docker ps
```

Restart Aspire AppHost if services fail to start.

### Tests timing out

For real-backend tests, verify all Aspire services are fully initialized:
- Check the Aspire dashboard shows all services as "Running"
- API should respond at `https://localhost:7031/health` (if health endpoint exists)
- Portal should load at `http://localhost:5173`

### Database initialization issues

SQL Server init script (`init-jobs-table.sql`) runs automatically on startup. If tables are missing:
1. Stop Aspire AppHost
2. Remove the SQL container: `docker rm -f <container-name>`
3. Restart Aspire to recreate and reinitialize

### API intercept conflicts

If mocked tests fail with network errors, ensure:
- The `mockApi` fixture is properly imported from `fixtures/test-fixtures.ts`
- No real backend is being called unintentionally

### Webhook validation handshake failed

If Event Grid subscription creation fails:
- Ensure the tunnel is running and visible in the terminal output
- Verify Workers are listening on port 7071 (check Aspire dashboard)
- Check that the tunnel URL is accessible: `curl {TUNNEL_URL}`

### Tunnel connected but traffic not forwarding

If the tunnel starts but requests don't reach your local services:
- Delete pre-created tunnels: `devtunnel delete-all`
- Restart with ephemeral tunnel: run **devtunnel-teardown** then **devtunnel-setup** again
- Ephemeral tunnels (`devtunnel host`) are more reliable than persistent tunnels for development

### Jobs stuck in Submitted state

If jobs don't progress after file operations:
- Verify Event Grid subscription endpoint matches current tunnel URL (tunnels change on restart)
- Re-run **devtunnel-setup** to create a fresh subscription with the new tunnel URL
- Check that Workers are running: `curl https://localhost:7031/health` (if health endpoint exists)

## Pre-Demo Health Check

Run the smoke test script to validate the full stack:

```bash
./scripts/smoke-test.sh
```

This performs automated health checks across all services before demonstrations.

## Configuration

Playwright configuration is in `tests/e2e/playwright.config.ts`:

- **baseURL**: `http://localhost:5173`
- **Web server**: Auto-starts Portal via `npm run dev` from `../../portal`
- **Retries**: 0 (disabled for deterministic results)
- **Trace/Video**: Captured on failure for real-backend tests

## Additional Commands

Run specific test file:

```bash
npx playwright test operations.spec.ts
```

Run tests matching pattern:

```bash
npx playwright test --grep "should upload"
```

Debug a specific test:

```bash
npx playwright test --debug operations.spec.ts
```

Update snapshots (if using visual regression):

```bash
npx playwright test --update-snapshots
```

---

**Need help?** Check the Playwright documentation at https://playwright.dev or review test fixtures in `tests/e2e/fixtures/test-fixtures.ts`.
