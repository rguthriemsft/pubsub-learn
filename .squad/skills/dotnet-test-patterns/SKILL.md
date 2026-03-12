---
name: "dotnet-test-patterns"
description: "Testing patterns, project structure, and gotchas for .NET tests in this project"
domain: "testing"
confidence: "high"
source: "earned"
---

## Context

This project has 4 .NET test projects and 1 Vitest project. Tests are the
enforcement mechanism for specifications — if the spec says it, there's a test
that asserts it. This skill documents the project structure, patterns, and
the non-obvious gotchas that waste agent time.

## Patterns

### Test Project Structure

```
tests/
  unit/
    Workers/              → 86 xUnit tests (state transitions, event handling)
    JobsService/          → 92 xUnit tests (Redis/SQL repository logic)
  contract/
    FileOperations/       → 95 xUnit tests (HTTP endpoints via WebApplicationFactory)
  integration/
    FileOperations/       → 35 xUnit tests (needs Docker for Testcontainers)
portal/
  src/__tests__/          → 25 Vitest tests (React components)
```

### Contract Test Pattern

Contract tests use `WebApplicationFactory<Program>` with `ConfigureTestServices`
to inject NSubstitute mocks. This tests the REAL HTTP pipeline (routing, validation,
serialization) with MOCKED dependencies:

```csharp
public class MoveEndpointContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly IJobsService _mockJobsService;

    public MoveEndpointContractTests(WebApplicationFactory<Program> factory)
    {
        _mockJobsService = Substitute.For<IJobsService>();
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(_mockJobsService);
            });
        }).CreateClient();
    }
}
```

**Important**: `Program.cs` must have `public partial class Program { }` at the
end for `WebApplicationFactory<Program>` to work.

### Unit Test Mocking

Workers unit tests use NSubstitute with these standard fakes:
- `NullLogger<T>.Instance` for ILogger
- `ResiliencePipeline.Empty` for Polly resilience
- `Arg.Do<T>()` to capture event arguments for assertion

### Running Tests

```bash
# All non-integration tests
dotnet test --filter "FullyQualifiedName!~Integration" --nologo -v q

# Integration tests (Docker required)
dotnet test tests/integration/ --nologo -v q

# Portal tests
cd portal && npm test
```

### Output Capture Gotcha

`dotnet test` output is invisible when piped or redirected due to ANSI
escape codes. The workaround:

```bash
script -q -c 'TERM=dumb dotnet test --nologo -v q' /tmp/output.txt
cat /tmp/output.txt
```

### Error Response Assertions

FastEndpoints `UseProblemDetails()` returns `application/problem+json` for
errors. You CANNOT use `ReadFromJsonAsync<T>` because the shape differs from
the typed response model. Parse manually:

```csharp
var body = await response.Content.ReadAsStringAsync();
using var doc = JsonDocument.Parse(body);
var errors = doc.RootElement.GetProperty("errors");
Assert.Equal("sourcePath", errors[0].GetProperty("name").GetString());
```

## Examples

### Naming Convention
Test methods use descriptive names that state the behavior:
```csharp
[Fact]
public async Task MoveFile_WithValidRequest_Returns202Accepted()
[Fact]
public async Task ListJobs_WithNegativeOffset_Returns400()
```

### Arrange-Act-Assert (No Comments)
The constitution says: do not emit "Arrange", "Act", or "Assert" comments.
The structure should be obvious from the code.

## Anti-Patterns

- **Don't test implementation details** — test behavior (HTTP status codes, response shapes)
- **Don't use `ReadFromJsonAsync` for error responses** — ProblemDetails shape differs
- **Don't skip the `partial class Program` declaration** — WebApplicationFactory needs it
- **Don't run integration tests without Docker** — they'll fail with connection errors, polluting results
- **Don't use `Assert.True(condition)` for value checks** — use `Assert.Equal(expected, actual)` for better error messages
