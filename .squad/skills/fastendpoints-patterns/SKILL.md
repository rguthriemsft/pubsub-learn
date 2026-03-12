---
name: "fastendpoints-patterns"
description: "FastEndpoints REPR pattern quirks, gotchas, and conventions for this project"
domain: "api-design"
confidence: "high"
source: "earned"
---

## Context

This project uses FastEndpoints 8.x with the REPR (Request-Endpoint-Response) pattern.
Each HTTP endpoint is a self-contained class with its own validator. This skill captures
the non-obvious patterns and gotchas that trip up agents and developers.

## Patterns

### Endpoint Structure

Every endpoint follows this structure:
- One class per endpoint in `backend/api/Endpoints/`
- One request model in `backend/api/Models/Requests/`
- One response model in `backend/api/Models/Responses/`
- One validator in `backend/api/Validators/`

### Groups for Route Prefixes

Use `Group<GroupName>` to share route prefixes. This project has:
- `FileOperationsGroup` → `/api/files`
- `JobsGroup` → `/api/jobs`

```csharp
public override void Configure()
{
    Post("/move");
    Group<FileOperationsGroup>();
    Description(x => x.WithName("MoveFile"));
}
```

### SendAsync Is an Extension Method

In FastEndpoints 8.x, `SendAsync` is an extension on `HttpResponse`,
NOT a method on the endpoint base class:

```csharp
// CORRECT
await HttpContext.Response.SendAsync(response, 202, cancellation: ct);

// WRONG — won't compile
await SendAsync(response, 202, ct);
```

### ProblemDetails Error Shape

`UseProblemDetails()` returns errors as an array of `{name, reason}` objects,
plus `type`, `title`, `status` at the root. Test assertions must parse this shape:

```csharp
var body = await response.Content.ReadAsStringAsync();
using var doc = JsonDocument.Parse(body);
var errors = doc.RootElement.GetProperty("errors");
```

### Response Caching Headers

Middleware that sets response headers (like `Cache-Control`) MUST use
`Response.OnStarting()`, not post-`next()`, to avoid "response already started" errors.

## Examples

```csharp
public class MoveEndpoint : Endpoint<MoveFileRequest, FileOperationResponse>
{
    public override void Configure()
    {
        Post("/move");
        Group<FileOperationsGroup>();
        AllowAnonymous();
    }

    public override async Task HandleAsync(MoveFileRequest req, CancellationToken ct)
    {
        var job = await jobsService.CreateJobAsync("move", req.ToMetadata(), ct);
        var response = new FileOperationResponse { JobId = job.Id };
        await HttpContext.Response.SendAsync(response, 202, cancellation: ct);
    }
}
```

## Anti-Patterns

- **Don't use `[ApiController]` attributes** — FastEndpoints has its own pipeline
- **Don't return `IActionResult`** — use the typed response model + `SendAsync`
- **Don't put validation logic in the endpoint** — use a separate `Validator<TRequest>`
- **Don't use `ReadFromJsonAsync` for error responses** — ProblemDetails shape differs from the typed response; parse manually
