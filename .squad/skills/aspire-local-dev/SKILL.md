---
name: "aspire-local-dev"
description: "Running and debugging the full system locally with .NET Aspire"
domain: "dev-environment"
confidence: "high"
source: "earned"
---

## Context

This project uses .NET Aspire 13.1.2 to orchestrate all services locally.
One command starts the API, Workers, Redis, SQL Server, Portal, and the
Aspire Dashboard with full OpenTelemetry observability. This skill documents
the setup, common issues, and debugging workflows.

## Patterns

### Starting the System

```bash
dotnet run --project aspire/AppHost
```

This starts:
- File Operations API (ASP.NET Core + FastEndpoints)
- File Workers (Azure Functions)
- Redis container (via Aspire container resource)
- SQL Server container (via Aspire container resource)
- Portal (React + Vite via `AddViteApp`)
- Aspire Dashboard (OpenTelemetry collector + UI)

### Redis Configuration — TLS Certificate Handling

**Critical**: Aspire 13.1.2+ defaults to requiring TLS certificates for Redis connections. Local Redis containers don't use TLS, causing health probe failures.

```csharp
// CORRECT — Local development without TLS
var redis = builder.AddRedis("redis")
    .WithoutHttpsCertificate();  // Disables TLS requirement
```

**Why This Matters**: Without `.WithoutHttpsCertificate()`, client connections attempt TLS handshake on port 6379, but the Redis container expects plain TCP. Health probes fail, and services can't connect.

**When to Use TLS**: Production environments should use Redis with TLS. Azure Cache for Redis enforces TLS by default. Only disable for local Docker containers.

### SQL Server Configuration — Schema Initialization

Aspire's `.AddDatabase()` creates the database but **does not initialize schema**. Use `.WithCreationScript()` to run idempotent initialization on startup:

```csharp
// Read SQL script from embedded resource
var creationSql = File.ReadAllText(
    Path.Combine(AppContext.BaseDirectory, "SqlScripts", "init-jobs-table.sql")
);

var sql = builder.AddSqlServer("sql")
    .AddDatabase("SqlDatabase", "portaldb")
    .WithCreationScript(creationSql);  // Run init script on startup
```

**csproj Configuration** — Copy SQL script to output directory:
```xml
<ItemGroup>
  <Content Include="..\..\infra\sql\init-jobs-table.sql" 
           Link="SqlScripts\init-jobs-table.sql" 
           CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

**Script Requirements**:
- Must be idempotent (use `IF NOT EXISTS` guards)
- Must include `CREATE DATABASE` if using `WithCreationScript()` (Aspire doesn't auto-create)
- Must handle `USE [database]` and `GO` statements correctly

### Port Pinning — Correct API

**Deprecated** (don't use):
```csharp
// OLD API — Causes confusion with LaunchSettings.json
.WithHttpsEndpoint(port: 7031)
```

**Correct** (callback form):
```csharp
// CORRECT — Explicit endpoint name and port configuration
var api = builder.AddProject<Projects.FileOperationsApi>("file-operations-api")
    .WithReference(redis)
    .WithReference(sql)
    .WaitFor(redis)
    .WaitFor(sql)
    .WithEndpoint("https", e => e.Port = 7031)  // Callback form
    .WithExternalHttpEndpoints();
```

**Why Callback Form**: 
- Explicit endpoint name avoids conflicts with LaunchSettings.json
- Fine-grained control over port, scheme, environment variables
- Consistent with other Aspire endpoint configuration patterns

**LaunchSettings.json Interaction**: AppHost orchestration **ignores** LaunchSettings.json ports. If you use AppHost, comment out or remove LaunchSettings ports to avoid confusion.

### Service Registration in AppHost

```csharp
var redis = builder.AddRedis("redis")
    .WithoutHttpsCertificate();  // Local dev doesn't need TLS

var creationSql = File.ReadAllText(
    Path.Combine(AppContext.BaseDirectory, "SqlScripts", "init-jobs-table.sql")
);

var sql = builder.AddSqlServer("sql")
    .AddDatabase("SqlDatabase", "portaldb")
    .WithCreationScript(creationSql);

var api = builder.AddProject<Projects.FileOperationsApi>("file-operations-api")
    .WithReference(redis)
    .WithReference(sql)
    .WaitFor(redis)
    .WaitFor(sql)
    .WithEndpoint("https", e => e.Port = 7031)
    .WithExternalHttpEndpoints();

builder.AddViteApp("portal", "../../portal")
    .WithNpm()
    .WithReference(api)
    .WaitFor(api)
    .WithEndpoint("http", e => e.Port = 5173)
    .WithExternalHttpEndpoints();
```

### Pre-Pull Docker Images

Aspire has a 20-second DCP timeout for container startup. Pre-pull images
to avoid timeouts on first run:

```bash
docker pull redis:7.4
docker pull mcr.microsoft.com/mssql/server:2022-latest
docker pull mcr.microsoft.com/dotnet/aspire-dashboard:latest
```

### ServiceDefaults for OpenTelemetry

Every service calls `builder.AddServiceDefaults()` which provides:
- OpenTelemetry tracing (Activity sources)
- Structured logging (ILogger with semantic templates)
- Health check endpoints
- Service discovery

### Test Output Capture

`dotnet test` output is invisible when piped due to ANSI escape codes.
Use the `script` command workaround:

```bash
script -q -c 'TERM=dumb dotnet test --nologo -v q' /tmp/output.txt
cat /tmp/output.txt
```

## Examples

### Checking Service Health
```bash
curl http://localhost:5079/health
curl http://localhost:5079/alive
```

### Accessing the Dashboard
The Aspire Dashboard URL is printed at startup. It provides:
- Resources view (all services with status)
- Traces (distributed traces across services)
- Logs (structured logs from all services)
- Metrics (ASP.NET Core default metrics)

## Anti-Patterns

- **Don't start services individually** — always use the AppHost for consistent configuration
- **Don't hardcode connection strings** — Aspire injects them via service discovery
- **Don't skip `AddServiceDefaults()`** — it's required for observability and health checks
- **Don't use relative paths carelessly** — `../../portal` breaks if the working directory changes (BUG-016)
- **Don't forget `.WithoutHttpsCertificate()` on Redis** — Local containers don't use TLS; health probes will fail without this
- **Don't use `.WithHttpsEndpoint(port)` deprecated API** — Use `.WithEndpoint("https", e => e.Port = X)` callback form instead
- **Don't assume `.AddDatabase()` initializes schema** — Use `.WithCreationScript()` to run SQL initialization
- **Don't mix LaunchSettings.json ports with AppHost** — AppHost ignores LaunchSettings; pick one authority

## Configuration Checklist

When adding a new Aspire resource, validate:

1. **Container Resources** (Redis, SQL, PostgreSQL):
   - [ ] Is TLS configured correctly? (`.WithoutHttpsCertificate()` for local dev)
   - [ ] Are health probes responding? (check Aspire Dashboard)
   - [ ] Can services connect? (integration test validates actual connectivity)

2. **Database Resources**:
   - [ ] Is schema initialization wired? (`.WithCreationScript()` or EF migrations)
   - [ ] Is SQL script idempotent? (`IF NOT EXISTS` guards)
   - [ ] Is SQL script copied to output directory? (csproj Content item)

3. **Project Resources** (APIs, Workers):
   - [ ] Is port pinning using callback form? (`.WithEndpoint("https", e => e.Port = X)`)
   - [ ] Are external endpoints exposed? (`.WithExternalHttpEndpoints()`)
   - [ ] Are dependencies declared? (`.WithReference()` and `.WaitFor()`)
   - [ ] Is `AddServiceDefaults()` called? (required for observability)

4. **Documentation**:
   - [ ] Are ports documented correctly? (demo scripts, READMEs)
   - [ ] Is dashboard URL guidance accurate? (mention it's dynamic)
   - [ ] Are integration tests covering new dependencies?
