# Quickstart: Jobs Service

**Feature**: Jobs Service
**Date**: 2026-03-04

---

## Prerequisites

- .NET 10 SDK
- Redis instance (local Docker or Azure Cache for Redis)
- SQL Server instance (local Docker, LocalDB, or Azure SQL)

## Project Setup

```bash
# Create the class library project
dotnet new classlib -n PortalJobSystem.JobsService -o shared/JobsService
cd shared/JobsService

# Add NuGet packages
dotnet add package StackExchange.Redis
dotnet add package Dapper
dotnet add package Microsoft.Data.SqlClient
dotnet add package Microsoft.Extensions.DependencyInjection.Abstractions
dotnet add package Microsoft.Extensions.Configuration.Abstractions
dotnet add package Microsoft.Extensions.Logging.Abstractions
```

## Minimal IJobsService

```csharp
public interface IJobsService
{
    Task<Guid> CreateJobAsync(
        string jobType, object parameters, Guid correlationId,
        CancellationToken ct = default);

    Task<JobRecord?> GetJobAsync(
        Guid jobId, CancellationToken ct = default);

    Task UpdateStateAsync(
        Guid jobId, JobState newState, object? stateData = null,
        CancellationToken ct = default);

    Task<bool> TryDeleteAsync(
        Guid jobId, CancellationToken ct = default);
}
```

## DI Registration

```csharp
// In the consuming project's Program.cs
builder.Services.AddJobsService(builder.Configuration);
```

## Local Redis with Docker

```bash
docker run -d --name redis-local -p 6379:6379 redis:7-alpine
```

## Test Create + Read

```csharp
var jobId = await jobsService.CreateJobAsync(
    "move",
    new { sourcePath = "/a/b.txt", destinationPath = "/c/b.txt" },
    Guid.NewGuid());

var job = await jobsService.GetJobAsync(jobId);
// job.State == JobState.Submitted
// job.Source == "redis"
```

## appsettings.json

```json
{
  "ConnectionStrings": {
    "Redis": "localhost:6379",
    "SqlDatabase": "Server=(localdb)\\mssqllocaldb;Database=PortalJobs;Trusted_Connection=true"
  },
  "JobsService": {
    "RedisTtlHours": 24
  }
}
```

## Next Steps

1. Implement `JobsService.cs` with Redis Hash operations
2. Implement `UpdateStateAsync` with WATCH/MULTI/EXEC
3. Implement `SqlJobFallbackReader` with Dapper
4. Add unit tests for state machine validation
5. Add integration tests with Redis testcontainers
