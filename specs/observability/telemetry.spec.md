# Observability Deep-Dive Specification

**Version**: 1.0.0
**Status**: Approved
**Constitution**: §6.4, §8.1
**Branch**: `007-security-observability-e2e`

## 1. Purpose

Extend the existing Aspire/OpenTelemetry foundation with custom business
metrics, deep health checks, and structured logging standardization. The
current setup uses only Aspire defaults — this phase adds application-level
observability per constitution §6.4.

## 2. Scope

### In Scope

- Custom OpenTelemetry metrics (counters, histograms)
- Deep health checks with dependency status
- Structured logging with correlation ID in every entry
- Custom activity source spans for API endpoints

### Out of Scope

- Azure Monitor / Application Insights export (deployment phase)
- Alert threshold configuration (deployment phase)
- Aspire Dashboard customization (cosmetic, not functional)

## 3. Custom Metrics

### 3.1. Meter Registration

Register a custom `Meter` named `PortalJobSystem.Api` in the API project's
DI container. Workers already have `WorkerActivitySource`.

### 3.2. Instruments

| Instrument | Type | Name | Unit | Description |
|-----------|------|------|------|-------------|
| Job Submissions | Counter | `jobs.submitted` | `{job}` | Incremented on each successful job creation |
| Job Submissions by Type | Counter | `jobs.submitted.by_type` | `{job}` | Tag: `operation_type` (move/create/delete/upload) |
| API Request Duration | Histogram | `api.request.duration` | `ms` | End-to-end request latency per endpoint |
| Active Jobs | UpDownCounter | `jobs.active` | `{job}` | Currently processing jobs (incremented on create, decremented on complete/fail) |

### 3.3. Implementation

Create `backend/api/Diagnostics/ApiMetrics.cs`:
- Constructor accepts `IMeterFactory` (Aspire-managed lifecycle)
- Exposes typed methods: `RecordJobSubmitted(string operationType)`,
  `RecordRequestDuration(string endpoint, double durationMs)`,
  `IncrementActiveJobs()`, `DecrementActiveJobs()`
- Registered as singleton in DI

### 3.4. Integration Points

- `RecordJobSubmitted` called in each file operation endpoint after
  successful `CreateJobAsync`
- `RecordRequestDuration` recorded via a pre/post processor or middleware
- `IncrementActiveJobs` on create, `DecrementActiveJobs` on complete/fail
  events (worker side)

## 4. Deep Health Checks

### 4.1. Current State

- `/health` — self check only (tagged "live")
- `/alive` — liveness probe
- `/health/redis` — basic Redis connectivity

### 4.2. Target State

Replace shallow checks with ASP.NET Core health check framework:

| Endpoint | Checks | Tags |
|----------|--------|------|
| `/health` | All registered checks | `live` |
| `/alive` | Self only | `live` |
| `/health/ready` | Redis + startup complete | `ready` |

### 4.3. Health Check Implementations

#### Redis Health Check

Use `AspNetCore.HealthChecks.Redis` package:
- Check: `IConnectionMultiplexer.GetDatabase().PingAsync()`
- Timeout: 3 seconds
- Tags: `ready`, `redis`

#### Startup Health Check

- Reports `Degraded` until the first successful Redis ping completes
- Tags: `ready`, `startup`

### 4.4. Response Format

Use `AspNetCore.HealthChecks.UI.Client` for structured JSON responses:

```json
{
  "status": "Healthy",
  "totalDuration": "00:00:00.045",
  "entries": {
    "redis": {
      "status": "Healthy",
      "duration": "00:00:00.012",
      "tags": ["ready", "redis"]
    }
  }
}
```

## 5. Structured Logging

### 5.1. Correlation ID Propagation

The existing `CorrelationIdMiddleware` extracts/generates `X-Correlation-ID`.
Ensure it is added to the logging scope so every log entry includes it:

```csharp
using (logger.BeginScope(new Dictionary<string, object>
{
    ["CorrelationId"] = correlationId
}))
{
    await next(context);
}
```

### 5.2. Source-Generated Logging

Convert key API endpoint log statements to use `[LoggerMessage]`
source-generated pattern for better performance:

```csharp
[LoggerMessage(Level = LogLevel.Information,
    Message = "Job {JobId} submitted for {OperationType} operation")]
static partial void LogJobSubmitted(ILogger logger, Guid jobId, string operationType);
```

### 5.3. Log Categories

| Category | Level | Content |
|----------|-------|---------|
| Job lifecycle | Information | Job created, completed, failed |
| Request handling | Debug | Request received, response sent |
| Health checks | Warning | Dependency unhealthy |
| Rate limiting | Warning | Client rate limited |

## 6. Custom Activity Source (API)

### 6.1. Implementation

Create `backend/api/Diagnostics/ApiActivitySource.cs` mirroring the
workers' `WorkerActivitySource` pattern:

- Source name: `PortalJobSystem.Api`
- Activities: `ProcessFileOperation`, `PublishEvent`
- Tags: `job.id`, `operation.type`, `job.state`

### 6.2. Registration

Register the activity source name with OpenTelemetry tracing in
`AddServiceDefaults()` or in `Program.cs`:

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource("PortalJobSystem.Api"));
```

## 7. Acceptance Criteria

- [ ] Custom metrics are emitted and visible in Aspire Dashboard
- [ ] `/health/ready` returns structured JSON with Redis status
- [ ] Correlation ID appears in all log entries within a request scope
- [ ] Source-generated logging is used in at least 3 endpoint classes
- [ ] API activity source creates spans visible in Aspire traces
- [ ] Existing tests continue to pass
- [ ] New tests verify health check responses and metric registration
