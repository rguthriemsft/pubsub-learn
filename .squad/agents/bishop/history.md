# Bishop — Azure Functions Worker Engineer

## Project Context
Portal Job Processing System — C# 14, .NET 10, ASP.NET FastEndpoints, Azure Event Grid, Redis, Azure SQL.
User: Richard Guthrie. Using GitHub Spec Kit for spec-driven development.
Workers consume Event Grid events (JobCreated, etc.) and process file operations.

## Learnings
- Feature 4 (file-workers) not yet started — needs full Speckit pipeline first
- Workers consume IJobsService to update job state after processing
- Constitution §4.5 requires all event consumers to be idempotent
- Constitution §6.1 requires async-first, §6.3 requires retry-safe handlers

## Infrastructure Updates (2026-03-11)

**Azurite Integration**: Kane added Azurite (Azure Storage emulator) to Aspire AppHost. Workers now receive `AzureWebJobsStorage` connection string via DI. This unblocks job processing — Job Processor workers can now receive and process JobCreated events from the queue.

- Workers have storage access for queue operations
- Event Grid events now flow through Azure Storage queue (local dev) / Service Bus (production)
- Ready for Feature 4 implementation: workers can receive events and call IJobsService to update job state
