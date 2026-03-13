# Quick Start: Integration Testing

**Feature**: Integration Testing
**Date**: 2026-03-13

---

## Prerequisites

- **Docker Desktop** (or Docker Engine on Linux) — running and accessible
- **.NET 10 SDK** — installed (`dotnet --version` shows 10.x)
- **Node.js 22** — installed (for Playwright E2E tests)
- No Azure subscription required — all tests use local containers

## Running Tests

### All Tests (unit + contract + integration)

```bash
cd /home/richard/projects/pubsub-learn
dotnet test
```

### Unit + Contract Tests Only (fast, no Docker)

```bash
dotnet test --filter "FullyQualifiedName!~Integration"
```

### Integration Tests Only (requires Docker)

```bash
dotnet test --filter "FullyQualifiedName~Integration"
```

### Specific Integration Test Project

```bash
# Worker-to-Redis, SQL persistence, error recovery
dotnet test tests/integration/Workers/

# API with real Redis/SQL
dotnet test tests/integration/Api/

# SQL fallback reads
dotnet test tests/integration/SqlFallback/

# Full-pipeline E2E (Aspire-orchestrated)
dotnet test tests/integration/Pipeline/

# Observability validation
dotnet test tests/integration/Observability/

# Existing JobsService integration tests
dotnet test tests/integration/JobsService/
```

### Event Schema Contract Tests

```bash
dotnet test tests/contract/FileOperations/ --filter "FullyQualifiedName~EventSchema"
```

### Playwright E2E Tests (mocked API)

```bash
cd tests/e2e
npm ci
npx playwright install chromium
npx playwright test
```

### Playwright E2E Tests (real backend)

Requires the full stack running (via Aspire or manually):

```bash
# Terminal 1: Start the full stack
cd aspire/AppHost
dotnet run

# Terminal 2: Run real-backend Playwright tests
cd tests/e2e
npx playwright test --project=real-backend
```

## Docker Containers Used

| Container | Image | Purpose | Managed By |
|-----------|-------|---------|------------|
| Redis | redis:7-alpine | Job state storage | Testcontainers |
| SQL Server | mcr.microsoft.com/mssql/server:2022-latest | Durable persistence | Testcontainers |
| Azurite | mcr.microsoft.com/azure-storage/azurite | Blob storage emulator | Aspire (pipeline tests) |

Testcontainers automatically pulls images on first run, starts containers before
tests, and stops/removes them after tests complete. No manual Docker commands needed.

## First-Time Setup

1. Ensure Docker is running: `docker info`
2. Pull container images (optional — Testcontainers auto-pulls):
   ```bash
   docker pull redis:7-alpine
   docker pull mcr.microsoft.com/mssql/server:2022-latest
   ```
3. Run the full test suite: `dotnet test`

## Troubleshooting

| Issue | Solution |
|-------|----------|
| "Cannot connect to Docker daemon" | Start Docker Desktop or `sudo systemctl start docker` |
| SQL Server container fails to start | Ensure 2GB+ RAM available; SQL Server requires minimum 2GB |
| Tests hang on container startup | Check Docker disk space: `docker system df` |
| Testcontainers timeout | Increase timeout in test class or pre-pull images |
| Port conflicts | Testcontainers uses random ports — conflicts are unlikely |

## Test Execution Time Targets

| Category | Target | Maximum |
|----------|--------|---------|
| Unit + contract tests | < 30s | 60s |
| Integration tests (all) | < 90s | 180s |
| Full-pipeline E2E | < 90s | 180s |
| Playwright E2E (mocked) | < 60s | 120s |
| **Total** | **< 5 min** | **8 min** |

## Spec Gap Coverage

Mapping of every gap from spec §2.1–§2.12 to the test files that close it.

| Gap | Risk | Test File(s) | Project |
|-----|------|-------------|---------|
| §2.1 Worker-to-Redis Integration | HIGH | `WorkerRedisIntegrationTests.cs` | `tests/integration/Workers/` |
| §2.2 SQL Persistence | HIGH | `WorkerSqlPersistenceTests.cs` | `tests/integration/Workers/` |
| §2.3 SQL Fallback Read Path | HIGH | `SqlFallbackReadTests.cs`, `ApiSqlFallbackIntegrationTests.cs` | `tests/integration/SqlFallback/`, `tests/integration/Api/` |
| §2.4 Full-Pipeline E2E | MEDIUM | `FullPipelineTests.cs` | `tests/integration/Pipeline/` |
| §2.5 Event Grid Trigger Reception | MEDIUM | `FullPipelineTests.cs` (direct HTTP invocation of Worker pipeline) | `tests/integration/Pipeline/` |
| §2.6 Worker Idempotency with Real State | MEDIUM | `WorkerIdempotencyIntegrationTests.cs` | `tests/integration/Workers/` |
| §2.7 Worker Error Recovery Paths | MEDIUM | `WorkerErrorRecoveryTests.cs` | `tests/integration/Workers/` |
| §2.8 Observability Validation | MEDIUM | `TelemetryValidationTests.cs` | `tests/integration/Observability/` |
| §2.9 Health Check with Real Redis | LOW | `HealthCheckIntegrationTests.cs` | `tests/integration/Api/` |
| §2.10 Playwright with Real Backend | LOW | Deferred — existing 26 Playwright tests cover UI behavior with mocked APIs | `tests/e2e/` (existing) |
| §2.11 Event Schema Contract Tests | HIGH | `EventSchemaContractTests.cs` | `tests/contract/FileOperations/` |
| §2.12 Malformed Event Handling | — | `WorkerMalformedEventTests.cs` | `tests/integration/Workers/` |
