# Live Demo Script — Portal Job System

**Duration**: 20-25 minutes (comprehensive) or 8-10 minutes (quick version)
**Audience**: Developers learning spec-driven development with Spec Kit + Squad
**Prerequisites**: Docker running, Node.js 22+, .NET 10 SDK

---

## Pre-Demo Setup (Do This Before the Demo)

### 1. Build Everything

```bash
cd /home/richard/projects/pubsub-learn

# Pull Docker images first (Aspire has a 20-second timeout)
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

**Expected**: 308 .NET tests + 25 Vitest tests = 333 total, all passing.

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

Wait for all services to show as running. Note the URLs:
- **Aspire Dashboard**: https://localhost:17275 (or the URL shown in output)
- **Portal**: http://localhost:5173
- **API**: http://localhost:5079 (proxied through portal)

### 4. Pre-Open Browser Tabs

Open these tabs before the demo starts:
1. Aspire Dashboard
2. Portal (http://localhost:5173)
3. API Swagger (http://localhost:5079/swagger)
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

**Switch to Swagger tab (http://localhost:5079/swagger)**

> *"Seven endpoints, all following the FastEndpoints REPR pattern — Request, Endpoint, Response. Each endpoint is its own class, its own file, its own validator."*

**Show**:
1. **POST /api/files/move**: Show the request schema, the 202 Accepted response
2. **GET /api/jobs/{id}/status**: Show the status response shape
3. **GET /api/jobs**: *"This is new — we added this in the brownfield evolution phase. List all jobs with pagination. The spec was written FIRST, then the endpoint, then 12 contract tests."*
4. **GET /api/files/status**: System health summary

**Try a request**: POST /api/files/create with `{"path": "/demo/test.txt"}` — show the 202 response.

**Key point**: *"Every endpoint has contract tests that verify the HTTP status codes, response shapes, and validation errors match the spec. 308 .NET tests, all passing."*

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

> *"333 tests across 4 test projects: unit tests for business logic, contract tests for API endpoints, integration tests for Redis/SQL (need Docker), and Vitest for the portal."*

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

> *"The system works but it's not production-ready. We identified 24 bugs, have zero security hardening, no E2E tests, no performance baseline. The next phases are: bug fixes → security → observability → Playwright E2E → performance → real deployment. Each one follows the same pipeline — spec first, implement second, review always."*

**Show**: `docs/next-features.md` briefly — the priority order.

**Close with**: *"Spec-driven development with Spec Kit and Squad isn't just about AI writing code. It's about humans defining intent through specifications, AI implementing against those specifications, and automated safeguards ensuring nobody takes shortcuts. The data from this project proves it works — 2.5 hours per feature, 333 tests, zero regressions."*

---

## Quick Version (8-10 minutes)

If time is short, do Acts 1, 4, 6, and 9 only:

1. **Problem + Constitution** (2 min): Show the constitution, explain spec-first
2. **Portal Live** (3 min): Submit a job, watch polling, show the UI
3. **Aspire Dashboard** (2 min): Show the trace from the job you just submitted
4. **YOLO Lesson** (2 min): Show §8.4 and the CI gate — explain why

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
# Check API proxy is working
curl http://localhost:5079/swagger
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
