# PortalJobSystem.JobsService

A .NET 10 class library that manages job lifecycle state in Redis with SQL read fallback. Provides state machine enforcement, optimistic concurrency via WATCH/MULTI/EXEC, and structured logging.

## Installation

Add a project reference from your host application:

```bash
dotnet add reference shared/JobsService/PortalJobSystem.JobsService.csproj
```

Or, if published as a NuGet package:

```bash
dotnet add package PortalJobSystem.JobsService
```

## Quick Start

Register the service in your DI container:

```csharp
builder.Services.AddJobsService(builder.Configuration);
```

Required configuration keys:

```json
{
  "ConnectionStrings": {
    "Redis": "localhost:6379",
    "SqlDatabase": "Server=.;Database=PortalJobs;Trusted_Connection=True"
  },
  "JobsService": {
    "RedisTtlHours": 24
  }
}
```

Inject and use `IJobsService`:

```csharp
public class MyWorker(IJobsService jobs)
{
    public async Task RunAsync()
    {
        // Create a job
        var jobId = await jobs.CreateJobAsync(
            "move",
            new { source = "/a", destination = "/b" },
            correlationId: Guid.NewGuid());

        // Read a job (Redis first, SQL fallback)
        var record = await jobs.GetJobAsync(jobId);

        // Transition state
        await jobs.UpdateStateAsync(jobId, JobState.Processing);
        await jobs.UpdateStateAsync(jobId, JobState.Completed,
            new { url = "https://cdn.example.com/result.zip" });

        // Best-effort delete
        var deleted = await jobs.TryDeleteAsync(jobId);
    }
}
```

## State Machine

```text
  ┌───────────┐     ┌────────────┐     ┌───────────┐
  │ Submitted │────▶│ Processing │────▶│ Completed │
  └───────────┘     └────────────┘     └───────────┘
                          │
                          ▼
                    ┌──────────┐
                    │  Failed  │
                    └──────────┘

  Allowed transitions:
    Submitted  → Processing
    Processing → Completed
    Processing → Failed

  Terminal states: Completed, Failed (no outgoing transitions)
```

Invalid transitions throw `InvalidStateTransitionException`. Concurrent modifications are retried up to 3 times via WATCH/MULTI/EXEC before throwing `ConcurrentStateTransitionException`.

## Spec

See [specs/api/jobs-service/](../../../specs/api/jobs-service/) for the full design specification.
