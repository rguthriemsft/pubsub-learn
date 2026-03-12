---
name: "azurite-functions-storage"
description: "Azurite Azure Storage emulation for Azure Functions Workers via Aspire"
domain: "local-dev"
confidence: "medium"
source: "earned"
---

## Context

Azure Functions Workers require Azure Storage for runtime operations (trigger coordination, host state, bindings). In local development, Azurite provides a storage emulator that runs in a Docker container. Aspire orchestrates Azurite and auto-wires connection strings via service discovery.

## Patterns

### Aspire Storage Resource Pattern

Use `Aspire.Hosting.Azure.Storage` package (version 13.1.2 matching other Aspire packages):

```csharp
// aspire/AppHost/Program.cs
var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator();  // Uses Azurite container

var blobs = storage.AddBlobs("BlobConnection");

var workers = builder.AddProject<Projects.FileWorkers>("workers")
    .WithReference(blobs)  // Injects ConnectionStrings__BlobConnection env var
    .WaitFor(storage);     // Ensures Azurite is ready before Workers starts
```

### Connection String Auto-Mapping

Aspire service discovery auto-maps storage resources to environment variables:

- `.AddBlobs("BlobConnection")` → `ConnectionStrings__BlobConnection` env var
- Workers read via `IConfiguration["ConnectionStrings:BlobConnection"]`
- Azure Functions runtime uses `AzureWebJobsStorage` from connection strings

**Critical**: Connection string name must match between AppHost and Workers configuration.

### Azure Functions Storage Requirement

Azure Functions runtime requires `AzureWebJobsStorage` for:
- **Trigger coordination**: Multiple instances coordinate via storage leases
- **Host state**: Function execution history and metadata
- **Bindings**: Input/output bindings for blob, queue, table storage

Without storage, Workers fail to start with error:
```
Microsoft.Azure.WebJobs.Host: Error indexing method 'FileOperationFunction'. 
Microsoft.Azure.WebJobs.Host: Storage account is not configured.
```

### Package Dependency

Add to `aspire/AppHost/AppHost.csproj`:

```xml
<PackageReference Include="Aspire.Hosting.Azure.Storage" Version="13.1.2" />
```

Version must match other Aspire packages (`Aspire.Hosting`, `Aspire.Hosting.Redis`, etc.) to avoid compatibility issues.

### Resource Wiring Flow

1. `AddAzureStorage("storage")` creates Azurite container resource
2. `.RunAsEmulator()` configures container to use Azurite image
3. `.AddBlobs("BlobConnection")` exposes blob service endpoint
4. `.WithReference(blobs)` on Workers injects connection string
5. `.WaitFor(storage)` ensures Azurite is healthy before Workers starts

## Examples

### Full AppHost Configuration

```csharp
// aspire/AppHost/Program.cs
var builder = DistributedApplication.CreateBuilder(args);

// Storage with Azurite emulator
var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator();

var blobs = storage.AddBlobs("BlobConnection");

// Redis and SQL (other dependencies)
var redis = builder.AddRedis("redis").WithoutHttpsCertificate();
var sql = builder.AddSqlServer("sql")
    .AddDatabase("SqlDatabase", "portaldb");

// Workers with storage reference
var workers = builder.AddProject<Projects.FileWorkers>("workers")
    .WithReference(blobs)
    .WaitFor(storage)
    .WaitFor(redis)
    .WaitFor(sql)
    .WithHttpEndpoint(name: "http");

builder.Build().Run();
```

### Workers Configuration

Workers automatically receive connection string via Aspire service discovery. No explicit configuration needed in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "BlobConnection": "UseDevelopmentStorage=true"  // Auto-injected by Aspire
  }
}
```

### Verifying Azurite Connection

Check Aspire Dashboard for storage resource health:
1. Navigate to dashboard URL (printed at Aspire startup)
2. Resources tab → storage → check health status
3. Environment tab → workers → verify `ConnectionStrings__BlobConnection` env var

## Anti-Patterns

- **Don't configure `AzureWebJobsStorage` manually** — Aspire injects connection strings automatically
- **Don't skip `.WaitFor(storage)`** — Workers will fail to start if Azurite isn't ready
- **Don't use production storage locally** — Always use Azurite for local development
- **Don't mix Aspire versions** — Ensure `Aspire.Hosting.Azure.Storage` matches other Aspire packages

## Gotchas

- **Connection string name mismatch**: If `BlobConnection` doesn't match between AppHost and Workers, connection fails silently
- **Azurite port conflicts**: Default ports (10000-10002) may conflict with other services; Aspire handles dynamic port allocation
- **Storage initialization**: Azurite starts empty; create containers/tables as needed in Workers initialization
- **Limited testing**: Pattern works but lacks comprehensive integration tests for storage connectivity

## References

- Package: `Aspire.Hosting.Azure.Storage` 13.1.2
- AppHost wiring: `aspire/AppHost/Program.cs`
- Kane's history: "Azurite Integration for Azure Functions" (2025-03-12)
- Azure Functions storage docs: https://learn.microsoft.com/azure/azure-functions/functions-infrastructure-as-code
- Azurite docs: https://learn.microsoft.com/azure/storage/common/storage-use-azurite
