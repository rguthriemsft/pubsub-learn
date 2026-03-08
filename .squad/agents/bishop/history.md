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
