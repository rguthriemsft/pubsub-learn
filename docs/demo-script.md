# Live Demo Script — Portal Job System

**Duration**: 20-25 minutes (comprehensive) or 8-10 minutes (quick version)
**Audience**: Developers learning spec-driven development with Spec Kit + Squad
**Prerequisites**: Docker running, Node.js 22+, .NET 10 SDK

---

## Pre-Demo Setup (Do This Before the Demo)

### 1. Build Everything

```bash
cd /home/richard/projects/pubsub-learn

# Pull Docker images first to avoid Aspire's container startup timeout.
# Aspire DCP has a 20-second timeout for container readiness. Pre-pulling ensures
# images are available before this timeout expires, preventing startup failures.
docker pull redis:7.4
docker pull mcr.microsoft.com/mssql/server:2022-latest
docker pull mcr.microsoft.com/dotnet/aspire-dashboard:latest

# Build the .NET solution
dotnet build

# Install portal dependencies
cd portal && npm ci && cd ..
```

### 2. Verify Tests Pass

```bash
# .NET tests (skip integration — they need Docker separately)
dotnet test --filter "FullyQualifiedName!~Integration" --nologo -v q

# Portal tests
cd portal && npm test && cd ..
```

**Expected**: 331 .NET tests + 27 Vitest tests + 27 Playwright E2E tests = 385 total, all passing.

### 3. Start the System

```bash
# This one command starts EVERYTHING:
#   - File Operations API (.NET 10 + FastEndpoints)
#   - File Workers (Azure Functions)
#   - Redis container (job state)
#   - SQL Server container (persistence)
#   - Portal (React + Vite dev server)
#   - Aspire Dashboard (OpenTelemetry)
dotnet run --project aspire/AppHost
```

**Wait 15-30 seconds** for all services to become healthy. The Aspire Dashboard will show each service's health status. Wait until all services show green checkmarks before proceeding.

Note the URLs:
- **Aspire Dashboard**: https://localhost:17275 (or the URL shown in output)
- **Portal**: http://localhost:5173
- **API**: https://localhost:7031

**Note**: Ports are pinned in the AppHost configuration for consistent URLs across runs:
- Portal: http://localhost:5173
- API: https://localhost:7031
- Aspire Dashboard: Check the URL shown in startup output (port varies)

### 4. Pre-Open Browser Tabs

Open these tabs before the demo starts:
1. Aspire Dashboard
2. Portal (http://localhost:5173)
3. API Swagger (https://localhost:7031/swagger)
4. VS Code with the project open

---

## The Demo

### Act 1: The Problem Statement (2 min)

> *"We're going to see a complete event-driven system built entirely through spec-driven development — every line of code traces to a specification, every specification traces to a constitution. The system processes file operations asynchronously: a portal submits jobs, an API validates and creates them, Event Grid routes events to workers, and workers execute the operations. All of it was built by AI agents following specifications that humans wrote and approved."*

**Show**: The learning plan (`docs/learning-plan.md`) briefly — point out the 7 phases, the pipeline diagram, and the feature table with all checkboxes checked.

**Key point**: *"This isn't a tutorial project where you follow steps. This is a methodology — spec-driven development — and the project teaches you the methodology by having you build a real system."*

### Act 2: The Constitution (2 min)

**Open**: `specs/constitution.md` in VS Code

> *"Everything starts here. This is the engineering constitution — 12 sections of RFC 2119 rules that govern how the system is built. MUST means mandatory, SHOULD means recommended, MAY means optional."*

**Highlight these sections** (scroll through briefly):
- **§4 Event-Driven Principles**: Past-tense event names, idempotent consumers, self-contained payloads
- **§6.1 Async-First**: No blocking calls — `Task.Wait()` is prohibited
- **§7 Azure Cost Discipline**: Every resource has a mandated SKU — Basic C0 Redis, Serverless SQL, Consumption Functions
- **§8.4 YOLO Prohibition**: *"This is new. We added this after Feature 5 was built without a spec. It took 2.4x longer and had 3x the bugs. The data proved spec-first is faster."*

**Key point**: *"The constitution is the answer to 'why did we do it this way?' for every decision in the codebase. It's not documentation — it's governance."*

### Act 3: The Spec Kit Pipeline (3 min)

**Open**: `specs/api/file-operations.spec.md`

> *"Every feature goes through the same pipeline: specify → clarify → checklist → plan → tasks → implement → review. Let me show you what each step produces."*

**Walk through quickly**:
1. **Spec** (`specs/api/file-operations.spec.md`): *"This defines WHAT the API does — endpoints, request/response shapes, status codes, validation rules. No implementation details."*
2. **Plan** (`specs/api/file-operations/plan.md`): *"This is HOW — research, data model, ADRs, contracts."*
3. **Tasks** (`specs/api/file-operations/tasks.md`): *"This is the ordered work — 70 tasks with dependencies. This is what the AI agents consume."*

**Key point**: *"The spec is the source of truth. The code conforms to the spec, not the other way around. When we violated this with Feature 5, Parker — our quality gate agent — found 11 critical issues."*

### Act 4: The Portal — Live (3 min)

**Switch to browser — Portal tab (http://localhost:5173)**

> *"This is the portal — built with React 19 and Fluent UI v9, styled after the Azure Portal. Dark sidebar, blue header, breadcrumbs, cards."*

**Demo flow**:
1. **Home page**: Show the four operation cards (Move, Create, Upload, Delete)
2. **Click "Create File"**: Fill in the form:
   - File Path: `/documents/demo-file.txt`
   - Content: `Hello from the demo!`
3. **Submit**: Show the "Job Accepted" response with Job ID and Status URL
4. **Watch polling**: Point out the JobStatusCard updating with exponential backoff
   - *"See the polling indicator? It starts at 1 second, backs off to 1.5x each time, maxes at 10 seconds. If the job completes or fails, polling stops automatically."*
5. **Show the sidebar**: Collapse/expand it. Point out the navigation.

**Key point**: *"Every component uses Fluent UI tokens for colors and spacing — no hardcoded CSS. Constitution §6.6 mandates this. Parker enforces it."*

### Act 5: The API — Swagger (2 min)

**Switch to Swagger tab (https://localhost:7031/swagger)**

> *"Seven endpoints, all following the FastEndpoints REPR pattern — Request, Endpoint, Response. Each endpoint is its own class, its own file, its own validator."*

**Show**:
1. **POST /api/files/move**: Show the request schema, the 202 Accepted response
2. **GET /api/jobs/{id}/status**: Show the status response shape
3. **GET /api/jobs**: *"This is new — we added this in the brownfield evolution phase. List all jobs with pagination. The spec was written FIRST, then the endpoint, then 12 contract tests."*
4. **GET /api/files/status**: System health summary

**Try a request**: POST /api/files/create with `{"path": "/demo/test.txt"}` — show the 202 response.

**Key point**: *"Every endpoint has contract tests that verify the HTTP status codes, response shapes, and validation errors match the spec. 331 .NET tests, all passing."*

### Act 6: The Aspire Dashboard — Observability (3 min)

**Switch to Aspire Dashboard tab**

> *"This is the killer feature for demos. One command started everything, and we get full distributed observability for free."*

**Show**:
1. **Resources**: Point out all running services — API, Workers, Redis, SQL, Portal
2. **Traces**: Find the trace from the Create File request you just submitted
   - Show the trace spanning API → Redis (CreateJobAsync) → EventGrid publish
   - *"Every operation is traced end-to-end. Correlation IDs propagate from the portal through the API to the workers."*
3. **Structured Logs**: Filter by the API service
   - Show the log entries with semantic templates: `POST /api/files/create — JobId={JobId}, Duration={Duration}ms`
4. **Metrics**: Show the default ASP.NET Core metrics — request rate, latency histogram

**Key point**: *"Constitution §6.4 mandates OpenTelemetry. Aspire ServiceDefaults gives us this with one line: `builder.AddServiceDefaults()`. Every new service automatically gets tracing, logging, and metrics."*

### Act 7: The Infrastructure (2 min)

**Switch to VS Code — open `infra/main.bicep`**

> *"The infrastructure is specification-driven too. Every Bicep module traces to the infrastructure spec, every SKU is justified against the constitution's cost discipline rules."*

**Show**:
1. **main.bicep**: Point out the module composition — identity → storage/redis/sql → appservice → functions → eventgrid
2. **A module** (open `infra/modules/redis.bicep`): Show the `@description` decorators, the constitution reference comment, the Basic C0 SKU
3. **Parameters** (open `infra/parameters/dev.bicepparam`): *"Environment-specific. Dev uses cheapest SKUs. Prod can override."*

**Key point**: *"Total estimated cost for dev: ~$35/month. Constitution §7 says consumption/serverless only. Every SKU has a justification."*

### Act 8: The Tests (2 min)

**Switch to terminal**

```bash
# Run all tests
dotnet test --filter "FullyQualifiedName!~Integration" --nologo -v q
```

> *"385 tests across 5 test suites: unit tests for business logic, contract tests for API endpoints, integration tests for Redis/SQL (need Docker), Vitest for the portal, and Playwright E2E for full user workflows."*

**Show a test file** — open `tests/contract/FileOperations/ListJobsEndpointContractTests.cs`:
- *"Contract tests use WebApplicationFactory — the real API pipeline with mocked dependencies. They test HTTP status codes, response shapes, headers, content types. Every endpoint has them."*

**Key point**: *"These tests ARE the specification enforcement. If the spec says 'returns 202 Accepted', there's a test that asserts `response.StatusCode == HttpStatusCode.Accepted`."*

### Act 9: The Safeguards — Lessons Learned (2 min)

**Open**: `.github/workflows/ci.yml` — show the spec-first gate job
**Open**: `.github/PULL_REQUEST_TEMPLATE.md` — show the constitution checklist
**Open**: `specs/constitution.md` — scroll to §8.4

> *"Feature 5 was built YOLO — code first, spec after. Parker found 11 criticals. It took 2.4x longer than spec-first features. So we added three safeguards:"*

1. **CI gate**: *"The pipeline checks that if you change code in backend/ or portal/, you MUST also change a spec. No spec, no merge."*
2. **PR template**: *"Every PR requires checking these boxes — spec exists, written before code, Parker reviewed."*
3. **§8.4**: *"The constitution now explicitly prohibits YOLO. Agents MUST refuse to implement without a spec."*

**Key point**: *"The learning plan teaches you to build safeguards for your own process. Spec-driven development isn't just about writing specs — it's about enforcing them."*

### Act 10: What's Next (1 min)

> *"The system works and has real security hardening, observability with custom metrics, and Playwright E2E tests. The next phases are: performance baseline → real Azure deployment → CI/CD pipeline. Each one follows the same pipeline — spec first, implement second, review always."*

**Show**: `docs/next-features.md` briefly — the priority order.

**Close with**: *"Spec-driven development with Spec Kit and Squad isn't just about AI writing code. It's about humans defining intent through specifications, AI implementing against those specifications, and automated safeguards ensuring nobody takes shortcuts. The data from this project proves it works — 2.5 hours per feature, 385 tests, zero regressions."*

---

## Quick Version (8-10 minutes)

If time is short, do Acts 1, 4, 6, and 9 only:

1. **Problem + Constitution** (2 min): Show the constitution, explain spec-first
2. **Portal Live** (3 min): Submit a job, watch polling, show the UI
3. **Aspire Dashboard** (2 min): Show the trace from the job you just submitted
4. **YOLO Lesson** (2 min): Show §8.4 and the CI gate — explain why

---

## Deploying Infrastructure to Azure

This section walks through provisioning the full Azure environment using the Bicep
templates in `infra/`. Follow these steps to deploy the system to a real Azure subscription.

### Prerequisites

- **Azure CLI** 2.64+ installed: `az --version`
- **Bicep CLI** 0.30+ installed: `az bicep version` (or `az bicep install`)
- **Azure subscription** with Contributor access
- **Logged in**: `az login`

### Step 1: Create the Resource Group

```bash
# Dev environment
az group create \
  --name rg-portaljobs-dev \
  --location eastus2 \
  --tags project=PortalJobSystem environment=dev managedBy=bicep
```

### Step 2: Validate the Template (Dry Run)

Always validate before deploying — this catches parameter errors, SKU availability,
and naming conflicts without creating any resources:

```bash
az deployment group validate \
  --resource-group rg-portaljobs-dev \
  --template-file infra/main.bicep \
  --parameters infra/parameters/dev.bicepparam \
  --parameters sqlAdminPassword='YourSecureP@ssw0rd!'
```

**Expected output**: `"provisioningState": "Succeeded"` — no resources created.

### Step 3: Preview Changes (What-If)

See exactly what Azure will create before committing:

```bash
az deployment group what-if \
  --resource-group rg-portaljobs-dev \
  --template-file infra/main.bicep \
  --parameters infra/parameters/dev.bicepparam \
  --parameters sqlAdminPassword='YourSecureP@ssw0rd!'
```

Review the output — you should see 9 resources being created:
1. User-Assigned Managed Identity
2. Storage Account (general-purpose)
3. Azure Cache for Redis (Basic C0)
4. SQL Server + Serverless Database
5. App Service Plan (B1) + Web App
6. Function App (Consumption) + Storage Account
7. Event Grid Custom Topic + Subscription

### Step 4: Deploy

```bash
az deployment group create \
  --name deploy-portaljobs-$(date +%Y%m%d-%H%M%S) \
  --resource-group rg-portaljobs-dev \
  --template-file infra/main.bicep \
  --parameters infra/parameters/dev.bicepparam \
  --parameters sqlAdminPassword='YourSecureP@ssw0rd!'
```

**Deployment takes ~5-8 minutes.** Redis is the slowest resource to provision.

> **Security note**: Never commit real passwords. In CI/CD, pass `sqlAdminPassword`
> as a pipeline secret. For production, use Entra-only authentication (the Bicep
> templates support this — SQL module configures the managed identity as Entra admin).

### Step 5: Verify Deployment

```bash
# Check deployment status
az deployment group show \
  --resource-group rg-portaljobs-dev \
  --name deploy-portaljobs-<timestamp> \
  --query properties.provisioningState

# List all created resources
az resource list \
  --resource-group rg-portaljobs-dev \
  --output table

# Get key outputs (API hostname, Redis, SQL, Event Grid)
az deployment group show \
  --resource-group rg-portaljobs-dev \
  --name deploy-portaljobs-<timestamp> \
  --query properties.outputs
```

### Step 6: Deploy Application Code

After infrastructure is provisioned, deploy the application:

```bash
# Publish the API
dotnet publish backend/api/ -c Release -o ./publish/api

# Deploy to App Service
az webapp deploy \
  --resource-group rg-portaljobs-dev \
  --name app-portaljobs-<unique-suffix> \
  --src-path ./publish/api \
  --type zip

# Publish the Functions
dotnet publish backend/workers/ -c Release -o ./publish/workers
cd publish/workers && zip -r ../workers.zip . && cd ../..

# Deploy to Function App
az functionapp deployment source config-zip \
  --resource-group rg-portaljobs-dev \
  --name func-portaljobs-<unique-suffix> \
  --src ./publish/workers.zip
```

> **Tip**: The `<unique-suffix>` is a 13-character hash from `uniqueString(resourceGroup().id)`.
> Get it from the deployment outputs: `az deployment group show ... --query properties.outputs.uniqueSuffix.value`

### Step 7: Verify the Deployed API

```bash
# Get the API hostname from deployment outputs
API_HOST=$(az deployment group show \
  --resource-group rg-portaljobs-dev \
  --name deploy-portaljobs-<timestamp> \
  --query properties.outputs.appServiceHostName.value -o tsv)

# Health check
curl https://$API_HOST/health

# Swagger UI
echo "Open: https://$API_HOST/swagger"

# Submit a test job
curl -X POST https://$API_HOST/api/files/create \
  -H "Content-Type: application/json" \
  -d '{"path": "/demo/azure-test.txt"}'
```

### Deploying to Production

```bash
# Create prod resource group
az group create --name rg-portaljobs-prod --location eastus2

# Deploy with prod parameters
az deployment group create \
  --name deploy-portaljobs-prod-$(date +%Y%m%d-%H%M%S) \
  --resource-group rg-portaljobs-prod \
  --template-file infra/main.bicep \
  --parameters infra/parameters/prod.bicepparam \
  --parameters sqlAdminPassword='$(PROD_SQL_PASSWORD)'
```

### Estimated Monthly Cost (Dev)

Per constitution §7 cost discipline:

| Resource | SKU | Est. Cost |
|----------|-----|-----------|
| Redis | Basic C0 | ~$16/mo |
| SQL Database | Serverless (1 vCore) | ~$5/mo (auto-pause) |
| App Service | B1 | ~$13/mo |
| Functions | Consumption | ~$0 (free tier) |
| Storage (×2) | Standard LRS | ~$1/mo |
| Event Grid | Custom Topic | ~$0 (first 100K ops free) |
| **Total** | | **~$35/mo** |

### Tearing Down

```bash
# Delete everything in the resource group
az group delete --name rg-portaljobs-dev --yes --no-wait

# Verify deletion
az group show --name rg-portaljobs-dev 2>/dev/null || echo "Deleted"
```

---

## Troubleshooting

### Aspire fails to start
```bash
# Pre-pull images (Aspire has a 20-second DCP timeout)
docker pull redis:7.4
docker pull mcr.microsoft.com/mssql/server:2022-latest
docker pull mcr.microsoft.com/dotnet/aspire-dashboard:latest
```

### Portal shows blank page
```bash
# Check Vite is running
cd portal && npm run dev
# Check API is accessible
curl https://localhost:7031/swagger -k
```

### Tests fail with "connection refused"
```bash
# Integration tests need Docker
docker info  # verify Docker is running
# Skip integration tests for demo
dotnet test --filter "FullyQualifiedName!~Integration"
```

### dotnet test output is invisible
```bash
# ANSI escape code workaround
script -q -c 'TERM=dumb dotnet test --nologo -v q' /tmp/output.txt
cat /tmp/output.txt
```

### SQL Server container takes too long
```bash
# Pre-pull the image
docker pull mcr.microsoft.com/mssql/server:2022-latest
# Aspire waits for health checks — give it 30-60 seconds on first run
```

### Contract tests fail with "inotify instances" error
```bash
# Too many WebApplicationFactory instances exhaust the Linux file watcher limit.
# Set this env var to disable config file watching during tests:
DOTNET_hostBuilder__reloadConfigOnChange=false dotnet test --filter "FullyQualifiedName!~Integration"
```

### Webhook validation handshake failed / timed out
The Event Grid subscription creation sends a validation request to your Workers endpoint. Common causes:
- **Tunnel not running**: Ensure `devtunnel host -p 7071 --allow-anonymous` is running in a separate terminal
- **Workers not on port 7071**: Check that Aspire is running and Workers are listening on port 7071 (`curl http://localhost:7071`)
- **Old/stale tunnel URL**: If you restarted the tunnel, the URL changes — use the new URL from the `devtunnel host` output
- **Solution**: Test the tunnel with `curl <tunnel-url>` before creating the subscription. If curl times out, see "Tunnel connected but traffic not forwarding" below.

### Tunnel connected but traffic not forwarding
The tunnel host says "Ready to accept connections" but curl through the tunnel times out:
- **Pre-created tunnels are unreliable**: Delete all tunnels with `devtunnel delete-all -f`
- **Use ephemeral tunnels**: Run `devtunnel host -p 7071 --allow-anonymous` (creates and hosts in one step)
- Ephemeral tunnels consistently forward traffic; persistent tunnels often fail to forward despite connecting to the relay

### Jobs stuck in Submitted state
Events are being published but not processed:
- **Verify Event Grid subscription endpoint**: The endpoint must match the current tunnel URL
- **Check tunnel URL changed**: If you restarted the tunnel, update the subscription with the new URL
- **Test the full path**: `curl <tunnel-url>/runtime/webhooks/EventGrid?functionName=FileOperationFunction` should return a method-not-allowed error (it only accepts POST), not a timeout

---

## Event Grid Local Development

By default, the API uses a `LocalEventGridPublisher` that logs events to the console
instead of publishing to Azure Event Grid. This lets you develop and test without any
Azure resources.

To connect a **real Event Grid Topic** and have Azure Functions trigger locally:

### Step 1: Create an Event Grid Topic

```bash
az eventgrid topic create \
  --name portaljobs-dev \
  --resource-group pubsub \
  --location westus3 \
  --input-schema eventgridschema

# Get the endpoint and key
az eventgrid topic show --name portaljobs-dev -g pubsub --query "endpoint" -o tsv
az eventgrid topic key list --name portaljobs-dev -g pubsub --query "key1" -o tsv
```

### Step 2: Configure User Secrets (API + Workers)

Both the API and Workers need Event Grid credentials. The API publishes job-created events;
the Workers publish job-started/completed/failed events back to the same topic.

```bash
# API secrets
cd backend/api
dotnet user-secrets set "EventGrid:TopicEndpoint" "https://portaljobs-dev.westus3-1.eventgrid.azure.net/api/events"
dotnet user-secrets set "EventGrid:TopicKey" "<your-key-from-step-1>"

# Workers secrets (same values)
cd ../workers
dotnet user-secrets init   # only needed once — adds UserSecretsId to csproj
dotnet user-secrets set "EventGrid:TopicEndpoint" "https://portaljobs-dev.westus3-1.eventgrid.azure.net/api/events"
dotnet user-secrets set "EventGrid:TopicKey" "<your-key-from-step-1>"
cd ../..
```

When `EventGrid:TopicEndpoint` is set, the API uses the real `EventGridPublisher`.
When empty/missing, it falls back to `LocalEventGridPublisher`.
Workers fall back to `https://localhost` (which will fail with connection refused).

### Step 3: Install Dev Tunnel CLI

```bash
# Install the devtunnel CLI
curl -sL https://aka.ms/DevTunnelCliInstall | bash

# Login with your Microsoft account
devtunnel login
```

### Step 4: Create a Tunnel for Azure Functions

**Note:** We use an **ephemeral tunnel** (created and hosted in one command) rather than a persistent tunnel. Testing shows that pre-created tunnels (`devtunnel create` + `devtunnel port create` + `devtunnel host`) often connect to the relay service but don't forward traffic reliably. Ephemeral tunnels work consistently.

```bash
# Start an ephemeral tunnel (blocks — run in a separate terminal)
devtunnel host -p 7071 --allow-anonymous
```

The tunnel URL will be printed in the output after the line **"Connect via browser:"**. Copy this URL — you'll need it in Step 6.

Example output:
```
Hosting port: 7071
Connect via browser: https://abc123-7071.usw2.devtunnels.ms
```

The URL you need is: `https://abc123-7071.usw2.devtunnels.ms`

### Step 5: Start Aspire (with Debugging)

Open `aspire/AppHost` in VS Code and press **F5** (Start Debugging). This launches all services — API, Workers, Portal, Redis, Azurite — with the debugger attached. You can set breakpoints in Workers code (e.g., `FileOperationFunction.cs`) and they'll hit when events arrive.

> **Alternative (no debugger):** If you don't need breakpoints, run from the terminal:
> ```bash
> dotnet run --project aspire/AppHost
> ```

Workers start on port 7071. **Keep Aspire running** — Workers must be live for Event Grid validation to succeed.

### Step 6: Create Event Grid Subscription

**Before creating the subscription**, verify Workers are reachable through the tunnel. This prevents "Webhook validation handshake failed" errors:

```bash
# Use the tunnel URL from Step 4
TUNNEL_URL="https://abc123-7071.usw2.devtunnels.ms"

# Test that the tunnel is forwarding traffic to Workers
curl "$TUNNEL_URL"
# Should return: "No function route found for /"
# If curl times out, the tunnel is not forwarding traffic — see Troubleshooting below
```

If the curl succeeds, create the subscription:

```bash
az eventgrid event-subscription create \
  --name local-functions-sub \
  --source-resource-id $(az eventgrid topic show --name portaljobs-dev -g pubsub --query id -o tsv) \
  --endpoint "$TUNNEL_URL/runtime/webhooks/EventGrid?functionName=FileOperationFunction" \
  --endpoint-type webhook
```

**Important:** Azure validates the subscription by sending a handshake request to your Workers endpoint. The endpoint must be live and reachable. This validation takes ~60 seconds. If creation fails, see the Troubleshooting section below.

### Step 7: Test the Full Flow

1. Open the portal and submit a file operation
2. Watch the Workers terminal (from Step 5) — you should see the event arrive and trigger processing

### Teardown

```bash
# Delete the Event Grid subscription
az eventgrid event-subscription delete --name local-functions-sub \
  --source-resource-id $(az eventgrid topic show --name portaljobs-dev -g pubsub --query id -o tsv)

# Stop the tunnel
devtunnel delete-all
```
