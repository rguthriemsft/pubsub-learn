# Quickstart: File Operations API

**Feature**: File Operations API  
**Date**: 2026-03-04

---

## Prerequisites

- .NET 10 SDK
- Redis instance (local Docker or Azure Cache for Redis)
- Azure Event Grid topic (or local emulator/mock)
- VS Code + GitHub Copilot

## Project Setup

```bash
# Create the API project
dotnet new web -n FileOperationsApi -o backend/api
cd backend/api

# Add FastEndpoints
dotnet add package FastEndpoints
dotnet add package FastEndpoints.Swagger

# Add Azure Event Grid SDK
dotnet add package Azure.Messaging.EventGrid
dotnet add package Azure.Identity

# Add Jobs Service (once the NuGet package exists)
# dotnet add package PortalJobSystem.JobsService
```

## Minimal Program.cs

```csharp
using FastEndpoints;
using FastEndpoints.Swagger;

var builder = WebApplication.CreateBuilder(args);

// Register FastEndpoints
builder.Services.AddFastEndpoints();

// Register Event Grid publisher (singleton, thread-safe)
builder.Services.AddSingleton(sp =>
{
    var endpoint = new Uri(builder.Configuration["EventGrid:TopicEndpoint"]!);
    return new EventGridPublisherClient(
        endpoint, new Azure.Identity.DefaultAzureCredential());
});

// Register Jobs Service (DI registration owned by Jobs Service project)
// builder.Services.AddJobsService(builder.Configuration);

var app = builder.Build();

// Use RFC 7807 Problem Details for validation errors
app.UseFastEndpoints(c =>
{
    c.Errors.UseProblemDetails();
});

app.Run();
```

## First Endpoint (Move)

```csharp
public class MoveEndpoint : Endpoint<MoveRequest, JobAcceptedResponse>
{
    public override void Configure()
    {
        Post("/api/files/move");
        AllowAnonymous();
    }

    public override async Task HandleAsync(MoveRequest req, CancellationToken ct)
    {
        // 1. Create job via Jobs Service
        // 2. Publish JobCreated event
        // 3. Return 202 Accepted
        await SendAsync(new JobAcceptedResponse
        {
            JobId = Guid.NewGuid().ToString(),
            JobType = "move",
            Status = "Submitted",
            StatusUrl = $"/api/jobs/{Guid.NewGuid()}/status"
        }, 202, ct);
    }
}
```

## Run

```bash
cd backend/api
dotnet run
```

## Test

```bash
curl -X POST http://localhost:5000/api/files/move \
  -H "Content-Type: application/json" \
  -d '{"sourcePath": "/a/b.txt", "destinationPath": "/c/b.txt"}'
```

Expected: `202 Accepted` with JSON body containing `jobId`, `jobType`,
`status`, and `statusUrl`.

## Next Steps

1. Implement validators for all four request models
2. Wire up the actual Jobs Service via DI
3. Wire up Event Grid publisher with real topic endpoint
4. Add remaining three endpoints (create, upload, delete)
5. Add contract tests for all endpoints
