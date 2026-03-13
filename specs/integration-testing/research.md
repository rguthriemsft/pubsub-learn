# Research: Integration Testing

**Feature**: Integration Testing
**Date**: 2026-03-13
**Purpose**: Resolve all NEEDS CLARIFICATION items from Technical Context

---

## R1: SQL Server Test Container Strategy

**Decision**: Use `Testcontainers.MsSql` with `MsSqlContainer`
(mcr.microsoft.com/mssql/server:2022-latest) and apply `infra/sql/init-jobs-table.sql`
via SQL command execution after container startup.

**Rationale**: The `Testcontainers.MsSql` NuGet package is already referenced in
`tests/integration/JobsService/PortalJobSystem.JobsService.IntegrationTests.csproj`
but not yet exercised. The `MsSqlContainer` provides `GetConnectionString()` which
returns a connection string compatible with `Microsoft.Data.SqlClient`. The production
schema at `infra/sql/init-jobs-table.sql` uses SQL Server-specific syntax
(`sys.databases`, `GO` batch separators, `uniqueidentifier`, `nvarchar(max)`,
`datetimeoffset`) that would not translate to SQLite or other databases. Running the
real init script against a real SQL Server container guarantees schema parity.

**Alternatives considered**:
- **SQLite in-memory**: Rejected — SQL Server-specific DDL, types, and system views
  are incompatible. Would require maintaining a parallel schema.
- **Shared container via xUnit ICollectionFixture**: Viable for optimization but
  deferred — the per-class container pattern matches existing Redis test conventions.
  Can refactor to shared containers if startup time exceeds targets.
- **LocalDB**: Rejected — not available on Linux CI runners (ubuntu-latest).

---

## R2: Worker Component Testability

**Decision**: Test Worker pipeline components (`EventValidator`, `IdempotencyGuard`,
`OperationDispatcher`, file operation handlers) by direct class instantiation with
real Redis/SQL dependencies. Do not host the Azure Functions runtime in tests.

**Rationale**: The Worker project at `backend/workers/` has clean separation of
concerns:

- `Functions/FileOperationFunction.cs` — Azure Functions entry point (EventGrid trigger)
- `Pipeline/EventValidator.cs` — validates inbound events
- `Pipeline/IdempotencyGuard.cs` — duplicate detection
- `Pipeline/OperationDispatcher.cs` — routes to handlers
- `Handlers/*.cs` — operation-specific logic (4 handlers)
- `Services/EventGridPublisher.cs` — event publication
- `Resilience/ResiliencePolicies.cs` — Polly retry pipelines

All pipeline and handler classes use standard dependency injection. The existing
unit tests at `tests/unit/Workers/` (74 tests, 12 files) already instantiate these
classes directly with NSubstitute mocks. Integration tests replace mocks with real
Redis/SQL Testcontainers instances.

The `PortalJobSystem.Workers.csproj` does not declare `InternalsVisibleTo` for
integration test projects — this must be added or integration tests must access
pipeline classes through their public interfaces.

**Alternatives considered**:
- **Azure Functions Test Toolkit**: No official .NET 10 isolated worker test hosting
  package exists. The `Microsoft.Azure.Functions.Worker.Extensions.Http.AspNetCore`
  integration test pattern doesn't apply to EventGrid triggers.
- **Aspire.Hosting.Testing for all Worker tests**: Reserved for full-pipeline E2E
  (spec §4.5) where multi-service orchestration adds value. Component-level
  integration tests are faster and more focused with direct instantiation.

---

## R3: Event Grid Simulation

**Decision**: Simulate Event Grid delivery via direct HTTP POST to the Worker
function endpoint with EventGrid-shaped JSON payloads for full-pipeline tests.
For component-level tests, invoke pipeline classes directly (R2).

**Rationale**: Azure Event Grid has no local emulator or Testcontainer. The
system spec §4.1 mandates all API-to-Worker communication through Event Grid,
but the spec §4.5 defers the delivery mechanism: "Event delivery mechanism
deferred to implementation."

The Aspire AppHost (`aspire/AppHost/Program.cs`) includes a commented-out
`WebhookUrl` configuration:
```csharp
// api.WithEnvironment("EventGrid__WebhookUrl",
//     "http://localhost:7071/runtime/webhooks/EventGrid?functionName=FileOperationFunction");
```

For Aspire.Hosting.Testing-based full-pipeline tests, the API can be configured
with `WebhookUrl` pointing to the Worker's function endpoint, enabling real
event delivery through the API's `WebhookEventGridPublisher`.

For component-level tests, direct instantiation of `EventValidator` and
`OperationDispatcher` with `EventGridEvent` objects bypasses the transport
layer entirely, which is the correct approach for testing business logic
against real infrastructure.

**Alternatives considered**:
- **Real Azure Event Grid topic**: Rejected — violates Constitution §7.6 (local
  dev parity) and spec §8.2 constraint (no Azure subscription).
- **Custom event bus abstraction**: Over-engineering for test purposes; the
  existing `IEventGridPublisher` abstraction already supports webhook delivery.

---

## R4: Aspire.Hosting.Testing

**Decision**: Use `Aspire.Hosting.Testing` NuGet package for full-pipeline E2E
tests (spec §4.5). This starts the AppHost topology as a `DistributedApplication`
in the test process.

**Rationale**: The Aspire AppHost at `aspire/AppHost/Program.cs` already defines
the complete service graph: Redis, SQL Server (with init script), Azure Storage
emulator, FileOperationsApi (port 7031), Workers, and Portal (port 5173). The
`Aspire.Hosting.Testing` package provides `DistributedApplicationTestingBuilder`
which starts this topology and provides `HttpClient` instances for each named
service. This eliminates the need to manually orchestrate containers and services.

The package is compatible with Aspire 13.1.2 (the project's current version).

Key consideration: The full AppHost includes the Portal (Vite app), which is
unnecessary for .NET integration tests. The test may need a modified AppHost or
the test can simply ignore the Portal service.

**Alternatives considered**:
- **Docker Compose**: Would duplicate AppHost configuration, creating drift risk.
  Constitution §7.6 mandates Aspire as the orchestration layer.
- **Manual Testcontainers + service startup**: Too complex — would need to
  manually configure service discovery, connection strings, and startup ordering
  that Aspire already handles.

---

## R5: In-Memory OTel for Observability Tests

**Decision**: Use `OpenTelemetry.Exporter.InMemory` to capture Activities (spans)
and metrics during test execution for assertion.

**Rationale**: The spec §4.6 explicitly states "In-memory OTel exporter or test
collector. Does not require containerized infrastructure." The in-memory exporter
provides:

- `List<Activity>` for captured spans — queryable by name, tags, status
- `List<Metric>` for captured metric data points
- Integration with `TracerProviderBuilder` and `MeterProviderBuilder`

The API project registers custom telemetry sources:
- `ApiMetrics` (meter name for custom metrics)
- `ApiActivitySource` (activity source for custom spans)

The Worker project has `Diagnostics/WorkerActivitySource.cs` for tracing.

Tests override the OTel configuration to add the in-memory exporter alongside
(or instead of) the default OTLP exporter, then assert on captured telemetry
after exercising the code under test.

**Alternatives considered**:
- **Aspire Dashboard collector**: Requires a running dashboard; overkill for
  unit-level telemetry assertions.
- **OTLP mock server**: Unnecessarily complex; in-memory exporter provides
  direct access to telemetry objects.

---

## R6: Event Schema Contract Test Pattern

**Decision**: Add `EventSchemaContractTests.cs` to the existing
`tests/contract/FileOperations/` project. Tests construct events using the same
code paths as production (API and Worker event builders) and validate field
presence and values against event specifications.

**Rationale**: Constitution §10.1 mandates "Event payloads conform to the
declared schema" via contract tests. The existing 85 contract tests validate
HTTP contracts only. Event schema tests are a contract concern (validating
conformance to a declared interface) not an integration concern (validating
infrastructure boundaries).

The event specifications in `specs/events/` define:
- Required envelope fields: `id`, `eventType`, `subject`, `eventTime`, `dataVersion`
- Required data fields per event type
- Data version: `1.0` for all four events
- Event type naming: `PortalJobSystem.Jobs.{EventName}`

Tests assert:
1. All required envelope fields are present and non-null
2. `eventType` matches the spec-declared value
3. `dataVersion` matches `1.0`
4. Data object contains all required fields
5. Events tolerate unknown fields (Constitution §8.3)

**Alternatives considered**:
- **JSON Schema files**: Would require maintaining parallel `.json` schema files
  alongside the markdown specs, creating drift risk. Direct code assertions against
  known field names is simpler and directly traceable to spec text.

---

## R7: Playwright Multi-Project Configuration

**Decision**: Add a `real-backend` project to the existing `playwright.config.ts`
that targets a real API URL. Keep the existing `chromium` project unchanged.

**Rationale**: The existing Playwright config at `tests/e2e/playwright.config.ts`
uses a single `chromium` project with `baseURL: 'http://localhost:5173'` and
mocked API routes via `page.route()`. Spec §4.7 requires "a small set of
smoke-level Playwright tests against real services" while explicitly preserving
existing mocked tests.

Playwright natively supports multiple projects in one config. The `real-backend`
project:
- Uses a different `baseURL` pointing to the Aspire-managed Portal
- Does NOT use `page.route()` mocking
- Is gated behind a tag or grep pattern for selective execution
- Can be skipped in CI when the full stack isn't available

**Alternatives considered**:
- **Separate playwright.config.real.ts**: Adds maintenance burden for config
  changes that affect both projects.
- **Environment variable toggle in fixtures**: Fragile — easy to accidentally
  run mocked tests against real backend or vice versa.

---

## R8: CI Pipeline Architecture

**Decision**: Add three new CI jobs to `.github/workflows/ci.yml`:

1. `integration-tests` — runs after `build-and-test`, executes .NET integration
   tests with Testcontainers (Docker available natively on ubuntu-latest)
2. `e2e-real-backend` — optional job, runs Playwright real-backend tests
3. `pipeline-e2e` — optional job, runs Aspire-orchestrated full-pipeline tests

**Rationale**: The current CI has 5 jobs: spec-first-gate, build-and-test,
portal-build, e2e-tests, bicep-validate, deploy-dev. The `build-and-test` job
explicitly filters OUT integration tests: `--filter "FullyQualifiedName!~Integration"`.

Separation provides:
- **Fast feedback**: Unit/contract tests complete first (~30s)
- **Clear attribution**: Integration test failures are visibly separate
- **Selective execution**: Full-pipeline tests are expensive and can be
  optional on draft PRs
- **Parallel execution**: Integration tests run alongside portal-build

GitHub Actions ubuntu-latest runners have Docker pre-installed. Testcontainers
detects the Docker socket automatically — no additional configuration needed.

**Alternatives considered**:
- **Single test job with all categories**: Slower feedback loop; hard to
  distinguish unit vs integration failures.
- **Docker Compose service containers in CI**: Testcontainers is already the
  project standard and manages container lifecycle automatically within the
  test process. No need for external service containers.
