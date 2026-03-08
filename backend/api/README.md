# File Operations API

Asynchronous file operation endpoints for the Portal Job System. All operations are non-blocking — each request creates a job and returns `202 Accepted` immediately with a status URL for polling.

## Endpoints

| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/files/move` | Move a file from source to destination path |
| POST | `/api/files/create` | Create a new file with optional content |
| POST | `/api/files/upload` | Upload a file from staging blob storage |
| POST | `/api/files/delete` | Delete a file or folder |
| GET | `/health` | Health check — verifies Redis connectivity |

## Quick Start

```bash
# Run the API
dotnet run --project backend/api

# Move a file
curl -s -X POST http://localhost:5000/api/files/move \
  -H "Content-Type: application/json" \
  -d '{"sourcePath": "/documents/report.pdf", "destinationPath": "/archive/report.pdf"}'

# Check health
curl -s http://localhost:5000/health
```

## Response Format

All file operation endpoints return `202 Accepted` with the following shape:

```json
{
  "jobId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "jobType": "move",
  "status": "Submitted",
  "statusUrl": "/api/jobs/a1b2c3d4-e5f6-7890-abcd-ef1234567890/status"
}
```

## Correlation IDs

Every request is assigned a correlation ID for end-to-end tracing:

- **Send your own**: Include `X-Correlation-ID: <guid>` in the request header.
- **Auto-generated**: When omitted or invalid, a new GUID is generated automatically.
- **Response**: The `X-Correlation-ID` header is always returned in every response.
- **Logging**: All log entries include the correlation ID via structured logging scope.

## Validation

All endpoints validate input per the file operations spec. Invalid requests return `400 Bad Request` with RFC 9457 Problem Details:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "SourcePath": ["SourcePath must start with '/'."]
  }
}
```

### Path Rules

- Must start with `/`
- Must not end with `/`
- Maximum 1024 characters
- No path traversal (`..`)
- No reserved file names (CON, PRN, AUX, NUL, etc.)
- Allowed characters: alphanumeric, `/`, `-`, `_`, `.`, space

## Error Handling

| Status | Condition |
|--------|-----------|
| 400 | Validation error, malformed JSON, or empty body |
| 405 | HTTP method not allowed (only POST is accepted) |
| 415 | Unsupported Content-Type (only `application/json`) |
| 500 | Internal server error (Redis or Event Grid failure) |
| 503 | Health check — Redis unavailable |

## Swagger / OpenAPI

Interactive API documentation is available at `/swagger` when the API is running.

## Running Tests

```bash
# All tests from repository root
dotnet test

# File operations tests only
dotnet test tests/contract/FileOperations/
dotnet test tests/integration/FileOperations/
```

## Technology Stack

- .NET 10 / ASP.NET Core
- [FastEndpoints](https://fast-endpoints.com/) — endpoint routing and validation
- [FluentValidation](https://docs.fluentvalidation.net/) — request validation rules
- Azure Event Grid — job event publishing
- Redis (via IJobsService) — job state management
