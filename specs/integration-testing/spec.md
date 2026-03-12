# Integration Testing Specification

**Status**: Draft  
**Author**: Ash (Spec Writer)  
**Requested By**: Richard Guthrie  
**Created**: 2026-03-12  
**Last Updated**: 2026-03-12

## Executive Summary

This specification defines the integration testing strategy for the Portal Job System. The system currently has 333+ unit tests with **zero integration or end-to-end (E2E) tests**. This gap was flagged as the #1 technical debt item in retrospectives on March 8 and March 12, 2026.

Integration testing will validate system boundaries, service interactions, and the complete job processing pipeline from Portal → API → Event Grid → Workers → Redis/SQL → Portal polling.

## 1. Problem Statement

### 1.1 Current State

- **Unit Test Coverage**: 308 .NET unit tests + 25 Vitest tests
- **Integration Test Coverage**: 0 (integration test project exists but is incomplete)
- **E2E Test Coverage**: 0
- **Manual Smoke Test**: `scripts/smoke-test.sh` exists but is not automated in CI
- **Contract Tests**: 13 contract tests validate HTTP protocol compliance

### 1.2 Pain Points

1. **Demo Failures**: 5 of 7 demo issues in March 11 retro were caught by contract tests but failed at runtime due to integration issues
2. **Dependency Gaps**: No validation that Redis, SQL, Event Grid, and Workers function together
3. **CI Blindness**: No automated integration testing in CI pipeline (no GitHub Actions workflows exist yet)
4. **Manual Testing Burden**: Developers rely on `smoke-test.sh` and manual testing to validate changes
5. **Regression Risk**: Changes to one service can break integrations without detection

### 1.3 Success Criteria

Integration testing is "done" when:

1. All critical integration paths have automated test coverage
2. Tests run reliably in both local and CI environments
3. Integration tests catch boundary failures before code review
4. Test execution time remains under 5 minutes for the full suite
5. Zero manual intervention required to run integration tests locally
6. Developers can run integration tests with a single command

## 2. Integration Test Scope

### 2.1 What We WILL Test

#### 2.1.1 API Integration Tests
- **API ↔ Redis**: Job creation, retrieval, updates, and deletion via RedisJobRepository
- **API ↔ SQL**: Fallback job retrieval via SqlJobFallbackReader
- **API ↔ Event Grid**: Event publishing (mocked for integration tests, real for E2E)
- **Health Checks**: Redis health endpoint validation

#### 2.1.2 Worker Integration Tests
- **Workers ↔ Redis**: Job status updates during processing
- **Workers ↔ SQL**: Job persistence after completion
- **Workers ↔ Azurite**: Event Grid trigger reception via Azure Storage emulator
- **Pipeline Steps**: EventValidator → IdempotencyGuard → OperationDispatcher → StatusUpdater

#### 2.1.3 End-to-End Flow Tests
- **Job Submission Flow**: Portal → API POST → Job Created → 202 Accepted
- **Event Delivery Flow**: API → Event Grid → Worker Trigger → Processing → Completion
  - **Note**: E2E tests use Aspire orchestration with webhook URL override (see §3.5.1) to deliver events locally without requiring dev tunnels or real Azure Event Grid
- **Status Polling Flow**: Portal polls `/api/jobs/{id}/status` → Redis → SQL fallback
- **Error Recovery Flow**: Event Grid failure → Cleanup attempt → 500 error
- **Correlation ID Propagation**: X-Correlation-ID header through entire pipeline

#### 2.1.4 Portal E2E Tests (Playwright)
- **Job Submission UI**: Form submission → Loading state → Job ID display
- **Job Status Display**: Polling loop → Status updates (Pending → Processing → Completed)
- **Error Handling**: Display of error messages when API returns 4xx/5xx
- **Visual Regression**: Screenshots of key UI states

### 2.2 What We Will NOT Test

1. **Azure Cloud Resources**: No testing against real Azure Event Grid, Azure SQL, or Azure Functions in integration tests (use local emulators/mocks instead)
2. **Third-Party Library Internals**: No testing of StackExchange.Redis, Dapper, or Azure SDK behavior
3. **Unit Test Redundancy**: No re-testing of business logic already covered by unit tests
4. **Performance Testing**: Load testing and performance benchmarks are out of scope (separate effort)
5. **Security Testing**: Penetration testing and security audits are out of scope (separate effort)
6. **Production Deployment**: No testing of ARM templates, Bicep, or infrastructure provisioning

## 3. Test Infrastructure

### 3.1 Technology Stack

| Component | Technology | Purpose |
|-----------|-----------|---------|
| Test Framework | xUnit 2.9+ | .NET test execution |
| Frontend E2E | Playwright | Browser automation |
| Containerization | Testcontainers | Redis, SQL Server containers |
| Aspire Test Host | Aspire.Hosting.Testing | Test orchestration |
| Mocking | NSubstitute | Event Grid publisher mocking |
| HTTP Client | WebApplicationFactory | API integration testing |
| Assertions | xUnit + FluentAssertions | Test assertions |

### 3.2 Local Development Setup

#### 3.2.1 Prerequisites
- Docker Desktop running (required for Testcontainers)
- .NET 10 SDK
- Node.js 18+ (for Playwright)
- Port availability: 7031 (API), 5173 (Portal), 7071 (Workers)

#### 3.2.2 Running Integration Tests Locally

```bash
# Run all integration tests
dotnet test tests/integration/ --filter Category=Integration

# Run API integration tests only
dotnet test tests/integration/FileOperations.Integration.Tests/ --filter Category=ApiIntegration

# Run worker integration tests only
dotnet test tests/integration/Workers.Integration.Tests/ --filter Category=WorkerIntegration

# Run E2E tests only
dotnet test tests/e2e/ --filter Category=E2E

# Run Playwright tests
cd tests/e2e/Portal.E2E.Tests
npm install
npx playwright test
```

#### 3.2.3 Quick Start (30 Seconds)

For developers who want to run integration tests immediately:

```bash
# Step 1: Verify Docker is running
docker ps

# Step 2: Run integration tests (Testcontainers will handle Redis/SQL setup)
dotnet test tests/integration/ --filter Category=Integration

# That's it! Testcontainers automatically:
# - Pulls Redis and SQL Server images (first run only)
# - Starts containers with random ports
# - Runs tests against real dependencies
# - Cleans up containers after tests complete
```

**Expected Output**: Tests should complete in 2-3 minutes on first run (image pull), 30-60 seconds on subsequent runs.

#### 3.2.4 Test Execution Time Targets

| Test Category | Target Time | Max Time |
|--------------|-------------|----------|
| API Integration | 30s | 60s |
| Worker Integration | 45s | 90s |
| E2E Flow Tests | 60s | 120s |
| Playwright E2E | 90s | 180s |
| **Total Suite** | **< 5 min** | **7 min** |

**Note**: Initial target is < 5 minutes for the full suite. After optimization and parallelization, the stretch goal is < 4 minutes.

### 3.3 CI/CD Integration

#### 3.3.1 GitHub Actions Workflow

Integration tests will run in GitHub Actions using the following strategy:

```yaml
# .github/workflows/integration-tests.yml
name: Integration Tests

on:
  pull_request:
    branches: [main]
  push:
    branches: [main]

jobs:
  integration-tests:
    runs-on: ubuntu-latest
    
    services:
      redis:
        image: redis:7-alpine
        ports:
          - 6379:6379
      
      sqlserver:
        image: mcr.microsoft.com/mssql/server:2025-latest
        env:
          ACCEPT_EULA: Y
          SA_PASSWORD: YourStrong!Passw0rd
        ports:
          - 1433:1433
    
    steps:
      - uses: actions/checkout@v4
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'
      
      - name: Restore dependencies
        run: dotnet restore
      
      - name: Build
        run: dotnet build --no-restore
      
      - name: Run Integration Tests
        run: dotnet test tests/integration/ --no-build --verbosity normal --filter Category=Integration
        env:
          ConnectionStrings__Redis: localhost:6379
          ConnectionStrings__SqlDatabase: Server=localhost,1433;Database=portaldb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True
      
      - name: Run E2E Tests
        run: dotnet test tests/e2e/ --no-build --verbosity normal --filter Category=E2E
```

#### 3.3.2 Test Isolation Strategy

- **Database Isolation**: Each test class uses a unique database name or schema
- **Redis Isolation**: Each test uses a unique key prefix (e.g., `test:{guid}:*`)
- **Parallel Execution**: xUnit test classes run in parallel with isolated dependencies
- **Cleanup**: `IAsyncLifetime` ensures teardown of test data after each test

### 3.4 Testcontainers Configuration

#### 3.4.1 Redis Container

```csharp
public class RedisFixture : IAsyncLifetime
{
    private RedisContainer? _redisContainer;
    
    public string ConnectionString { get; private set; } = string.Empty;
    
    public async Task InitializeAsync()
    {
        _redisContainer = new RedisBuilder()
            .WithImage("redis:7-alpine")
            .WithPortBinding(6379, assignRandomHostPort: true)
            .Build();
        
        await _redisContainer.StartAsync();
        ConnectionString = _redisContainer.GetConnectionString();
    }
    
    public async Task DisposeAsync()
    {
        if (_redisContainer is not null)
        {
            await _redisContainer.DisposeAsync();
        }
    }
}
```

#### 3.4.2 SQL Server Container

```csharp
public class SqlServerFixture : IAsyncLifetime
{
    private MsSqlContainer? _sqlContainer;
    
    public string ConnectionString { get; private set; } = string.Empty;
    
    public async Task InitializeAsync()
    {
        _sqlContainer = new MsSqlBuilder()
            .WithImage("mcr.microsoft.com/mssql/server:2025-latest")
            .WithPassword("YourStrong!Passw0rd")
            .WithPortBinding(1433, assignRandomHostPort: true)
            .Build();
        
        await _sqlContainer.StartAsync();
        ConnectionString = _sqlContainer.GetConnectionString();
        
        // Run initialization script
        var scriptPath = Path.Combine(AppContext.BaseDirectory, "SqlScripts", "init-jobs-table.sql");
        var script = await File.ReadAllTextAsync(scriptPath);
        await _sqlContainer.ExecScriptAsync(script);
    }
    
    public async Task DisposeAsync()
    {
        if (_sqlContainer is not null)
        {
            await _sqlContainer.DisposeAsync();
        }
    }
}
```

#### 3.4.3 Database Schema Versioning Strategy

**Challenge**: Test schemas must stay in sync with production schema changes.

**Solution**: Copy the production schema initialization script into each test project:

1. **Source of Truth**: `aspire/AppHost/SqlScripts/init-jobs-table.sql` is the production schema
2. **Test Projects**: Each integration test project copies this script to `SqlScripts/init-jobs-table.sql`
3. **Build Configuration**: Add to `.csproj`:
   ```xml
   <ItemGroup>
     <None Include="SqlScripts\**" CopyToOutputDirectory="PreserveNewest" />
   </ItemGroup>
   ```
4. **Maintenance**: When production schema changes, update the script in `aspire/AppHost/SqlScripts/`, then copy to test projects

**Alternative Approach**: Use MSBuild to automatically copy the script from Aspire AppHost during build:
```xml
<ItemGroup>
  <None Include="..\..\aspire\AppHost\SqlScripts\init-jobs-table.sql" 
        Link="SqlScripts\init-jobs-table.sql" 
        CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

This ensures test schemas are always in sync with production schemas without manual copying.

### 3.5 Aspire Test Host

For tests that require full service orchestration:

```csharp
public class AspireTestHostFixture : IAsyncLifetime
{
    private DistributedApplication? _app;
    
    public HttpClient ApiClient { get; private set; } = null!;
    public string RedisConnectionString { get; private set; } = string.Empty;
    public string SqlConnectionString { get; private set; } = string.Empty;
    
    public async Task InitializeAsync()
    {
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.AppHost>();
        
        _app = await appHost.BuildAsync();
        await _app.StartAsync();
        
        var api = _app.GetResource<IResourceWithEndpoints>("file-operations-api");
        ApiClient = _app.CreateHttpClient("file-operations-api");
        
        var redis = _app.GetResource("redis");
        RedisConnectionString = await redis.GetConnectionStringAsync();
        
        var sql = _app.GetResource("SqlDatabase");
        SqlConnectionString = await sql.GetConnectionStringAsync();
    }
    
    public async Task DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}
```

**Important Notes**:
- Code examples are illustrative and require validation against actual Aspire.Hosting.Testing and Testcontainers APIs during implementation
- API syntax may differ slightly from examples; consult official documentation for exact method signatures

#### 3.5.1 Event Grid Delivery in E2E Tests

E2E tests use the same webhook URL override pattern as local development to deliver Event Grid events without requiring dev tunnels or real Azure Event Grid:

```csharp
// In Aspire test host configuration
var api = builder.AddProject<Projects.FileOperationsApi>("file-operations-api")
    .WithEnvironment("EventGrid__WebhookUrl", 
        "http://localhost:7071/runtime/webhooks/EventGrid?functionName=FileOperationFunction");
```

This ensures that when the API publishes an event, it's delivered directly to the Workers function via HTTP webhook, simulating the Event Grid subscription behavior without requiring Azure resources or dev tunnels.

## 4. Test Categories and Examples

### 4.1 API Integration Tests

**Test Project**: `tests/integration/FileOperations.Integration.Tests/`

#### 4.1.1 Redis Integration Tests

```csharp
[Collection("ApiIntegration")]
[Trait("Category", "Integration")]
public class RedisJobRepositoryIntegrationTests : IClassFixture<RedisFixture>
{
    private readonly RedisFixture _redisFixture;
    
    [Fact]
    public async Task CreateJobAsync_WithRealRedis_PersistsJobSuccessfully()
    {
        // Arrange
        var options = new RedisJobRepository.Options(_redisFixture.ConnectionString);
        var repository = new RedisJobRepository(options);
        var correlationId = Guid.NewGuid();
        
        // Act
        var jobId = await repository.CreateJobAsync(
            "move", 
            new { sourcePath = "/test.txt", destinationPath = "/test2.txt" },
            correlationId);
        
        // Assert
        var job = await repository.GetJobAsync(jobId);
        Assert.NotNull(job);
        Assert.Equal("move", job.Operation);
        Assert.Equal(correlationId, job.CorrelationId);
    }
    
    [Fact]
    public async Task UpdateJobStatusAsync_WithRealRedis_UpdatesStatusSuccessfully()
    {
        // Arrange
        var options = new RedisJobRepository.Options(_redisFixture.ConnectionString);
        var repository = new RedisJobRepository(options);
        var jobId = await repository.CreateJobAsync("create", new { path = "/test.txt" }, Guid.NewGuid());
        
        // Act
        await repository.UpdateJobStatusAsync(jobId, "Processing", "File operation in progress");
        
        // Assert
        var job = await repository.GetJobAsync(jobId);
        Assert.Equal("Processing", job.Status);
        Assert.Equal("File operation in progress", job.StatusMessage);
    }
}
```

#### 4.1.2 SQL Fallback Integration Tests

```csharp
[Collection("ApiIntegration")]
[Trait("Category", "Integration")]
public class SqlJobFallbackReaderIntegrationTests : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _sqlFixture;
    
    [Fact]
    public async Task GetJobAsync_AfterRedisExpires_RetrievesFromSql()
    {
        // Arrange
        var sqlOptions = new SqlJobFallbackReader.Options(_sqlFixture.ConnectionString);
        var sqlReader = new SqlJobFallbackReader(sqlOptions);
        
        // Insert test job directly into SQL
        var jobId = Guid.NewGuid();
        await InsertTestJobIntoSql(jobId, "Completed", "File created successfully");
        
        // Act
        var job = await sqlReader.GetJobAsync(jobId);
        
        // Assert
        Assert.NotNull(job);
        Assert.Equal("Completed", job.Status);
        Assert.Equal("File created successfully", job.StatusMessage);
    }
}
```

#### 4.1.3 API Endpoint Integration Tests with Real Dependencies

```csharp
[Collection("ApiIntegration")]
[Trait("Category", "Integration")]
public class CreateEndpointIntegrationTests : IClassFixture<RedisFixture>, IClassFixture<SqlServerFixture>
{
    private readonly RedisFixture _redisFixture;
    private readonly SqlServerFixture _sqlFixture;
    
    [Fact]
    public async Task PostCreate_WithRealRedisAndMockedEventGrid_Returns202WithJobId()
    {
        // Arrange
        var mockEventGrid = Substitute.For<IEventGridPublisher>();
        
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddJobsService(_redisFixture.ConnectionString, _sqlFixture.ConnectionString);
                    services.AddSingleton(mockEventGrid);
                });
            });
        
        var client = factory.CreateClient();
        
        // Act
        var response = await client.PostAsJsonAsync("/api/files/create", new
        {
            path = "/documents/test.txt",
            content = "Integration test content"
        });
        
        // Assert
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = Guid.Parse(body.GetProperty("jobId").GetString()!);
        
        // Verify job was persisted to Redis
        var redisOptions = new RedisJobRepository.Options(_redisFixture.ConnectionString);
        var repository = new RedisJobRepository(redisOptions);
        var job = await repository.GetJobAsync(jobId);
        
        Assert.NotNull(job);
        Assert.Equal("create", job.Operation);
        Assert.Equal("Pending", job.Status);
        
        // Verify Event Grid publish was called
        await mockEventGrid.Received(1).SendEventAsync(
            Arg.Is<EventGridEvent>(e => e.EventType == "JobCreated"), 
            Arg.Any<CancellationToken>());
    }
}
```

### 4.2 Worker Integration Tests

**Test Project**: `tests/integration/Workers.Integration.Tests/`

#### 4.2.1 Worker Pipeline Integration Tests

```csharp
[Collection("WorkerIntegration")]
[Trait("Category", "Integration")]
public class FileOperationFunctionIntegrationTests : IClassFixture<RedisFixture>, IClassFixture<SqlServerFixture>
{
    private readonly RedisFixture _redisFixture;
    private readonly SqlServerFixture _sqlFixture;
    
    [Fact]
    public async Task FileOperationFunction_WithValidEvent_ProcessesAndUpdatesStatus()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        
        // Create job in Redis
        var redisOptions = new RedisJobRepository.Options(_redisFixture.ConnectionString);
        var repository = new RedisJobRepository(redisOptions);
        await repository.CreateJobAsync(
            "create", 
            new { path = "/test.txt", content = "test" },
            correlationId);
        
        // Build Event Grid event
        var eventGridEvent = new EventGridEvent(
            subject: $"/jobs/{jobId}",
            eventType: "JobCreated",
            dataVersion: "1.0",
            data: new
            {
                jobId = jobId.ToString(),
                operation = "create",
                payload = new { path = "/test.txt", content = "test" },
                correlationId = correlationId.ToString()
            });
        
        // Create function instance with real dependencies
        var function = CreateFunctionWithRealDependencies();
        
        // Act
        await function.Run(eventGridEvent);
        
        // Assert - Verify Redis was updated
        var job = await repository.GetJobAsync(jobId);
        Assert.Equal("Completed", job.Status);
        Assert.Contains("File created successfully", job.StatusMessage);
        
        // Assert - Verify SQL persistence
        var sqlOptions = new SqlJobFallbackReader.Options(_sqlFixture.ConnectionString);
        var sqlReader = new SqlJobFallbackReader(sqlOptions);
        var persistedJob = await sqlReader.GetJobAsync(jobId);
        Assert.NotNull(persistedJob);
        Assert.Equal("Completed", persistedJob.Status);
    }
}
```

#### 4.2.2 Worker Error Handling Integration Tests

```csharp
[Collection("WorkerIntegration")]
[Trait("Category", "Integration")]
public class WorkerErrorHandlingIntegrationTests : IClassFixture<RedisFixture>
{
    private readonly RedisFixture _redisFixture;
    
    [Fact]
    public async Task Worker_WhenRedisDown_LogsErrorAndDoesNotCrash()
    {
        // Arrange - Stop Redis container to simulate failure
        await _redisFixture.StopRedisAsync();
        
        var eventGridEvent = new EventGridEvent(
            subject: $"/jobs/{Guid.NewGuid()}",
            eventType: "JobCreated",
            dataVersion: "1.0",
            data: new { jobId = Guid.NewGuid().ToString(), operation = "create" });
        
        var function = CreateFunctionWithRedisConnectionString("localhost:9999"); // Invalid
        
        // Act & Assert - Should not throw, but should log error
        await function.Run(eventGridEvent); // Should complete without exception
        
        // Verify error was logged (requires log capture setup)
    }
}
```

### 4.3 End-to-End Flow Tests

**Test Project**: `tests/e2e/JobProcessing.E2E.Tests/`

#### 4.3.1 Full Job Processing Flow

```csharp
[Collection("E2E")]
[Trait("Category", "E2E")]
public class JobProcessingFlowTests : IClassFixture<AspireTestHostFixture>
{
    private readonly AspireTestHostFixture _aspireFixture;
    
    [Fact]
    public async Task JobSubmission_ThroughFullPipeline_CompletesSuccessfully()
    {
        // Arrange
        var client = _aspireFixture.ApiClient;
        
        // Act 1: Submit job
        var createResponse = await client.PostAsJsonAsync("/api/files/create", new
        {
            path = "/e2e-test.txt",
            content = "End-to-end test content"
        });
        
        Assert.Equal(HttpStatusCode.Accepted, createResponse.StatusCode);
        
        var createBody = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = Guid.Parse(createBody.GetProperty("jobId").GetString()!);
        
        // Act 2: Poll for completion (max 10 seconds)
        var completed = false;
        var attempts = 0;
        string? finalStatus = null;
        
        while (!completed && attempts < 20)
        {
            await Task.Delay(500);
            
            var statusResponse = await client.GetAsync($"/api/jobs/{jobId}/status");
            Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
            
            var statusBody = await statusResponse.Content.ReadFromJsonAsync<JsonElement>();
            finalStatus = statusBody.GetProperty("status").GetString();
            
            if (finalStatus is "Completed" or "Failed")
            {
                completed = true;
            }
            
            attempts++;
        }
        
        // Assert
        Assert.True(completed, "Job did not complete within 10 seconds");
        Assert.Equal("Completed", finalStatus);
    }
}
```

#### 4.3.2 Error Recovery Flow

```csharp
[Collection("E2E")]
[Trait("Category", "E2E")]
public class ErrorRecoveryFlowTests : IClassFixture<AspireTestHostFixture>
{
    [Fact]
    public async Task EventGridFailure_Returns500AndCleansUpJob()
    {
        // Arrange - Configure Event Grid to fail
        var client = _aspireFixture.ApiClient;
        
        // This test requires Event Grid mock that throws
        // Implementation depends on Aspire test host configuration
        
        // Act
        var response = await client.PostAsJsonAsync("/api/files/create", new
        {
            path = "/test.txt",
            content = "test"
        });
        
        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(500, body.GetProperty("status").GetInt32());
    }
}
```

### 4.4 Portal E2E Tests (Playwright)

**Test Project**: `tests/e2e/Portal.E2E.Tests/`

#### 4.4.1 Playwright Configuration

```typescript
// playwright.config.ts
import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: './tests',
  timeout: 30 * 1000,
  expect: {
    timeout: 5000
  },
  fullyParallel: false, // Run sequentially for integration tests
  retries: 1,
  workers: 1,
  reporter: [['html'], ['junit', { outputFile: 'test-results/junit.xml' }]],
  use: {
    baseURL: 'http://localhost:5173',
    trace: 'on-first-retry',
    screenshot: 'only-on-failure',
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] },
    },
  ],
  webServer: {
    command: 'npm run dev',
    url: 'http://localhost:5173',
    reuseExistingServer: !process.env.CI,
    timeout: 120 * 1000,
  },
});
```

#### 4.4.2 Job Submission UI Test

```typescript
// tests/job-submission.spec.ts
import { test, expect } from '@playwright/test';

test.describe('Job Submission Flow', () => {
  test('should submit job and display job ID', async ({ page }) => {
    // Navigate to portal
    await page.goto('/');
    
    // Fill in job creation form
    await page.fill('[data-testid="file-path-input"]', '/test-file.txt');
    await page.fill('[data-testid="file-content-input"]', 'Test content');
    
    // Submit form
    await page.click('[data-testid="submit-button"]');
    
    // Wait for loading state
    await expect(page.locator('[data-testid="loading-spinner"]')).toBeVisible();
    
    // Wait for job ID to appear
    await expect(page.locator('[data-testid="job-id"]')).toBeVisible({ timeout: 5000 });
    
    // Verify job ID format (GUID)
    const jobIdText = await page.textContent('[data-testid="job-id"]');
    expect(jobIdText).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i);
  });
});
```

#### 4.4.3 Job Status Polling Test

```typescript
// tests/job-status-polling.spec.ts
import { test, expect } from '@playwright/test';

test.describe('Job Status Polling', () => {
  test('should poll status and display completion', async ({ page }) => {
    // Navigate to portal and submit job
    await page.goto('/');
    await page.fill('[data-testid="file-path-input"]', '/polling-test.txt');
    await page.fill('[data-testid="file-content-input"]', 'Polling test');
    await page.click('[data-testid="submit-button"]');
    
    // Wait for job ID
    await expect(page.locator('[data-testid="job-id"]')).toBeVisible();
    
    // Status should initially be "Pending"
    await expect(page.locator('[data-testid="job-status"]')).toHaveText('Pending');
    
    // Wait for status to change to "Completed" (max 10 seconds)
    await expect(page.locator('[data-testid="job-status"]')).toHaveText('Completed', { timeout: 10000 });
    
    // Success message should be visible
    await expect(page.locator('[data-testid="success-message"]')).toBeVisible();
  });
});
```

#### 4.4.4 Error Handling UI Test

```typescript
// tests/error-handling.spec.ts
import { test, expect } from '@playwright/test';

test.describe('Error Handling', () => {
  test('should display error message on API failure', async ({ page, context }) => {
    // Intercept API call and return error
    await context.route('**/api/files/create', route => {
      route.fulfill({
        status: 500,
        contentType: 'application/json',
        body: JSON.stringify({
          status: 500,
          title: 'Internal Server Error',
          detail: 'Redis connection failed'
        })
      });
    });
    
    // Navigate and submit job
    await page.goto('/');
    await page.fill('[data-testid="file-path-input"]', '/error-test.txt');
    await page.fill('[data-testid="file-content-input"]', 'Error test');
    await page.click('[data-testid="submit-button"]');
    
    // Error message should be displayed
    await expect(page.locator('[data-testid="error-message"]')).toBeVisible();
    await expect(page.locator('[data-testid="error-message"]')).toContainText('Redis connection failed');
  });
});
```

## 5. Test Organization

### 5.1 Directory Structure

```
tests/
├── integration/
│   ├── FileOperations.Integration.Tests/
│   │   ├── Api/
│   │   │   ├── CreateEndpointIntegrationTests.cs
│   │   │   ├── MoveEndpointIntegrationTests.cs
│   │   │   ├── DeleteEndpointIntegrationTests.cs
│   │   │   └── HealthCheckIntegrationTests.cs
│   │   ├── Repository/
│   │   │   ├── RedisJobRepositoryIntegrationTests.cs
│   │   │   └── SqlJobFallbackReaderIntegrationTests.cs
│   │   ├── Fixtures/
│   │   │   ├── RedisFixture.cs
│   │   │   ├── SqlServerFixture.cs
│   │   │   └── ApiIntegrationCollection.cs
│   │   └── FileOperations.Integration.Tests.csproj
│   │
│   ├── Workers.Integration.Tests/
│   │   ├── Pipeline/
│   │   │   ├── EventValidatorIntegrationTests.cs
│   │   │   ├── IdempotencyGuardIntegrationTests.cs
│   │   │   ├── OperationDispatcherIntegrationTests.cs
│   │   │   └── StatusUpdaterIntegrationTests.cs
│   │   ├── Functions/
│   │   │   └── FileOperationFunctionIntegrationTests.cs
│   │   ├── Fixtures/
│   │   │   ├── RedisFixture.cs
│   │   │   ├── SqlServerFixture.cs
│   │   │   └── WorkerIntegrationCollection.cs
│   │   └── Workers.Integration.Tests.csproj
│   │
│   └── JobsService.Integration.Tests/
│       ├── RedisJobRepositoryIntegrationTests.cs
│       ├── SqlJobFallbackReaderIntegrationTests.cs
│       ├── Fixtures/
│       │   ├── RedisFixture.cs
│       │   └── SqlServerFixture.cs
│       └── JobsService.Integration.Tests.csproj
│
├── e2e/
│   ├── JobProcessing.E2E.Tests/
│   │   ├── JobSubmissionFlowTests.cs
│   │   ├── ErrorRecoveryFlowTests.cs
│   │   ├── CorrelationIdPropagationTests.cs
│   │   ├── Fixtures/
│   │   │   └── AspireTestHostFixture.cs
│   │   └── JobProcessing.E2E.Tests.csproj
│   │
│   └── Portal.E2E.Tests/
│       ├── tests/
│       │   ├── job-submission.spec.ts
│       │   ├── job-status-polling.spec.ts
│       │   ├── error-handling.spec.ts
│       │   └── visual-regression.spec.ts
│       ├── playwright.config.ts
│       ├── package.json
│       └── README.md
│
├── contract/ (existing)
│   └── FileOperations/
│       └── (13 contract tests)
│
└── unit/ (existing)
    ├── FileOperations/
    ├── JobsService/
    └── Workers/
```

### 5.2 Test Naming Conventions

#### 5.2.1 Test Class Names
- **Integration Tests**: `{Component}{Integration}Tests.cs`
  - Example: `RedisJobRepositoryIntegrationTests.cs`
- **E2E Tests**: `{Feature}E2ETests.cs` or `{feature}.spec.ts`
  - Example: `JobSubmissionFlowTests.cs`, `job-submission.spec.ts`

#### 5.2.2 Test Method Names
- **Pattern**: `{MethodUnderTest}_{Scenario}_{ExpectedBehavior}`
- **Examples**:
  - `CreateJobAsync_WithRealRedis_PersistsJobSuccessfully`
  - `PostCreate_WithRealRedisAndMockedEventGrid_Returns202WithJobId`
  - `Worker_WhenRedisDown_LogsErrorAndDoesNotCrash`

#### 5.2.3 Test Traits and Categories

```csharp
// API Integration Test
[Collection("ApiIntegration")]
[Trait("Category", "Integration")]
[Trait("Component", "API")]
public class CreateEndpointIntegrationTests { }

// Worker Integration Test
[Collection("WorkerIntegration")]
[Trait("Category", "Integration")]
[Trait("Component", "Worker")]
public class FileOperationFunctionIntegrationTests { }

// E2E Test
[Collection("E2E")]
[Trait("Category", "E2E")]
[Trait("Component", "FullPipeline")]
public class JobProcessingFlowTests { }
```

## 6. Implementation Plan

### 6.1 Phase 1: Foundation (Week 1)

**Goal**: Establish test infrastructure and basic integration tests

#### Tasks
1. **Create integration test projects** (1 day)
   - `FileOperations.Integration.Tests`
   - `Workers.Integration.Tests`
   - `JobsService.Integration.Tests`
   
2. **Set up Testcontainers fixtures** (1 day)
   - Redis fixture with connection string configuration
   - SQL Server fixture with initialization script
   - Test collection definitions for xUnit
   
3. **Write Redis integration tests** (2 days)
   - `RedisJobRepositoryIntegrationTests` (create, get, update, delete)
   - `SqlJobFallbackReaderIntegrationTests` (fallback retrieval)
   - Health check integration tests
   
4. **Document local test execution** (0.5 days)
   - README.md in each test project
   - Prerequisites and setup instructions

### 6.2 Phase 2: API Integration Tests (Week 2)

**Goal**: Test API endpoints with real dependencies

#### Tasks
1. **API endpoint integration tests** (3 days)
   - `CreateEndpointIntegrationTests`
   - `MoveEndpointIntegrationTests`
   - `DeleteEndpointIntegrationTests`
   - `UploadEndpointIntegrationTests`
   
2. **Event Grid mocking** (1 day)
   - Configure NSubstitute for Event Grid publisher
   - Verify event publishing in integration tests
   
3. **Correlation ID propagation tests** (1 day)
   - Test X-Correlation-ID header through API layer

### 6.3 Phase 3: Worker Integration Tests (Week 2)

**Goal**: Test worker pipeline with real dependencies

#### Tasks
1. **Worker pipeline integration tests** (2 days)
   - EventValidator integration tests
   - IdempotencyGuard integration tests
   - OperationDispatcher integration tests
   
2. **Function integration tests** (2 days)
   - `FileOperationFunctionIntegrationTests`
   - Test full worker pipeline with real Redis and SQL
   
3. **Error handling integration tests** (1 day)
   - Redis failure scenarios
   - SQL failure scenarios

### 6.4 Phase 4: E2E Tests (Week 3)

**Goal**: Test full job processing pipeline

#### Tasks
1. **Aspire test host setup** (1 day)
   - Create `AspireTestHostFixture`
   - Configure Aspire for E2E testing
   
2. **Job processing flow tests** (2 days)
   - End-to-end job submission and completion
   - Polling and status updates
   - Error recovery flows
   
3. **Playwright E2E tests** (2 days)
   - Portal UI tests (job submission, status polling)
   - Error handling UI tests
   - Visual regression tests

### 6.5 Phase 5: CI Integration (Week 4)

**Goal**: Automate integration tests in GitHub Actions

#### Tasks
1. **GitHub Actions workflow** (1 day)
   - Create `.github/workflows/integration-tests.yml`
   - Configure Redis and SQL Server services
   - Set up test result reporting
   
2. **Test optimization** (1 day)
   - Parallelize test execution where safe
   - Optimize container startup time
   - Reduce test flakiness
   
3. **Documentation and training** (2 days)
   - Update project README with integration test instructions
   - Create developer guide for writing integration tests
   - Team walkthrough and Q&A session
   
4. **Metrics and monitoring** (1 day)
   - Set up test execution time tracking
   - Configure test failure alerting
   - Create dashboard for test health

### 6.6 Success Metrics

| Metric | Target | Measurement |
|--------|--------|-------------|
| Integration Test Count | 50+ tests | xUnit test count |
| E2E Test Count | 10+ tests | Playwright test count |
| Test Execution Time | < 5 minutes | CI workflow duration |
| Test Pass Rate | > 95% | CI test results |
| Code Coverage (Integration) | > 70% | Coverlet report |
| Flaky Test Rate | < 5% | Test retry count |

## 7. Maintenance and Evolution

### 7.1 Test Maintenance Strategy

1. **New Feature Development**: Every new feature must include integration tests
2. **Bug Fixes**: Regression tests must be added for all production bugs
3. **Quarterly Review**: Review test suite for redundancy, flakiness, and gaps
4. **Performance Monitoring**: Track test execution time and optimize slow tests

### 7.2 When to Add Integration Tests

Add integration tests when:
- New API endpoints are added
- New worker operations are implemented
- Service boundaries change (new dependencies, new integrations)
- Production bugs are discovered
- External dependencies are added (new database, new message queue)

### 7.3 When to Refactor Integration Tests

Refactor integration tests when:
- Test execution time exceeds 5 minutes
- Test flakiness increases above 5%
- Duplicate test logic is identified
- New testing tools or patterns become available

## 8. Risks and Mitigations

### 8.1 Risks

| Risk | Impact | Probability | Mitigation |
|------|--------|-------------|------------|
| Test flakiness due to timing issues | High | Medium | Use explicit waits, retry logic, and proper test isolation |
| Slow test execution (> 5 min) | High | Medium | Parallelize tests, use faster container images, optimize setup/teardown |
| CI infrastructure instability | High | Low | Use GitHub Actions' service containers, implement retry logic |
| Redis/SQL container startup failures | Medium | Low | Implement health checks, increase startup timeouts, use stable images |
| Test maintenance burden | Medium | Medium | Document test patterns, use shared fixtures, invest in test tooling |
| Event Grid emulation limitations | Medium | High | Use real Event Grid for critical E2E tests, document limitations |
| Developer adoption resistance | Medium | Medium | Provide clear documentation, training, and support |

### 8.2 Mitigation Strategies

1. **Test Isolation**: Use unique key prefixes and database schemas per test
2. **Retry Logic**: Implement retry logic for flaky tests (max 1 retry)
3. **Health Checks**: Verify container readiness before running tests
4. **Timeout Configuration**: Set appropriate timeouts for container startup and test execution
5. **Documentation**: Provide clear examples and troubleshooting guides
6. **Training**: Conduct team walkthrough and Q&A sessions

## 9. Dependencies and Prerequisites

### 9.1 Team Dependencies

| Team Member | Responsibility | Blocking Others? |
|-------------|----------------|------------------|
| Kane (Infrastructure) | CI pipeline setup, Testcontainers configuration | Yes (Phase 5) |
| Lambert (C# Expert) | Code review, best practices guidance | No |
| Parker (Quality) | Test strategy review, test case validation | No |
| Hicks (Automation) | GitHub Actions workflow implementation | Yes (Phase 5) |

### 9.2 External Dependencies

- **Docker Desktop**: Required for Testcontainers
- **.NET 10 SDK**: Required for test execution
- **Node.js 18+**: Required for Playwright tests
- **GitHub Actions runners**: Required for CI integration

## 10. Acceptance Criteria

Integration testing is **done** when:

1. ✅ **API Integration Tests**: 20+ tests covering all endpoints with real Redis/SQL
2. ✅ **Worker Integration Tests**: 15+ tests covering full worker pipeline
3. ✅ **E2E Flow Tests**: 10+ tests covering job submission → completion
4. ✅ **Playwright E2E Tests**: 5+ tests covering Portal UI flows
5. ✅ **CI Integration**: GitHub Actions workflow runs integration tests on every PR
6. ✅ **Local Execution**: Developers can run all integration tests locally with one command
7. ✅ **Test Execution Time**: Full integration test suite completes in < 5 minutes
8. ✅ **Documentation**: README with setup instructions, test execution guide, and troubleshooting
9. ✅ **Team Training**: All team members trained on writing and running integration tests
10. ✅ **Zero Failures**: All integration tests pass reliably in CI (> 95% pass rate)

## 11. Out of Scope

The following items are explicitly **out of scope** for this specification:

1. **Performance Testing**: Load testing, stress testing, and performance benchmarking
2. **Security Testing**: Penetration testing, security audits, and vulnerability scanning
3. **Manual Testing**: Manual exploratory testing and user acceptance testing
4. **Production Testing**: Testing against real Azure resources in production
5. **Migration Scripts**: Migration of existing smoke test script to automated tests
6. **UI Unit Tests**: React component unit tests (separate effort)
7. **Contract Test Expansion**: Adding more contract tests (existing 13 tests are sufficient)

## 12. Appendix

### 12.1 Reference Materials

- [xUnit Documentation](https://xunit.net/)
- [Testcontainers for .NET](https://dotnet.testcontainers.org/)
- [Aspire Testing Documentation](https://learn.microsoft.com/en-us/dotnet/aspire/testing/testing-introduction)
- [Playwright .NET Documentation](https://playwright.dev/dotnet/)
- [WebApplicationFactory Documentation](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests)

### 12.2 Glossary

- **Integration Test**: Test that validates interactions between two or more components with real dependencies
- **E2E Test**: Test that validates the complete user workflow from UI to backend
- **Contract Test**: Test that validates API contract compliance (HTTP protocol, response structure)
- **Testcontainers**: Library that provides throwaway, lightweight Docker containers for testing
- **Aspire Test Host**: .NET Aspire testing framework for orchestrating distributed applications in tests
- **Playwright**: Browser automation library for E2E testing
- **Smoke Test**: Manual pre-demo validation script (`scripts/smoke-test.sh`) that verifies system health — integration tests are complementary, providing automated regression testing

### 12.3 Troubleshooting

#### Common Issues and Solutions

**Issue**: "Docker daemon is not running"
- **Solution**: Start Docker Desktop and wait for it to fully initialize
- **Verification**: Run `docker ps` — should return empty list, not an error

**Issue**: "Port 6379/1433/7031 already in use"
- **Solution**: Testcontainers uses random ports by default. If tests fail with port conflicts:
  - Check for existing containers: `docker ps -a`
  - Remove orphaned containers: `docker rm -f $(docker ps -aq)`
  - Ensure no other local Redis/SQL Server instances are running

**Issue**: "SQL Server container fails to start with EULA error"
- **Solution**: SQL Server requires EULA acceptance. Testcontainers handles this automatically, but if you see errors:
  - Verify the container image is correct: `mcr.microsoft.com/mssql/server:2025-latest`
  - Check Docker logs: `docker logs <container-id>`

**Issue**: "Container startup timeout after 60 seconds"
- **Solution**: First run may take longer due to image pulling
  - Increase timeout in fixture: `.WithStartupTimeout(TimeSpan.FromMinutes(5))`
  - Pre-pull images: `docker pull redis:7-alpine && docker pull mcr.microsoft.com/mssql/server:2025-latest`

**Issue**: "Tests fail intermittently (flaky tests)"
- **Solution**: Usually caused by timing issues or insufficient test isolation
  - Use unique key prefixes for Redis: `test:{guid}:*`
  - Use unique database names for SQL tests
  - Add explicit waits where needed
  - Check test cleanup logic in `IAsyncLifetime.DisposeAsync()`

**Issue**: "Integration tests pass locally but fail in CI"
- **Solution**: CI environment differences (no Docker, different ports, etc.)
  - Verify GitHub Actions workflow has Docker access
  - Check service container configuration in workflow
  - Ensure environment variables are set correctly
  - Review CI logs for connection string mismatches

**Issue**: "Out of disk space / too many Docker containers"
- **Solution**: Failed tests may leave orphaned containers
  - Clean up all containers: `docker system prune -a --volumes`
  - Set up automatic cleanup: Add `IAsyncLifetime` cleanup logic
  - Monitor Docker disk usage: `docker system df`

### 12.4 Change Log

| Date | Author | Change |
|------|--------|--------|
| 2026-03-12 | Ash | Initial specification created |

---

**Next Steps**: Review this specification with Richard Guthrie, address feedback, and proceed to implementation planning.
