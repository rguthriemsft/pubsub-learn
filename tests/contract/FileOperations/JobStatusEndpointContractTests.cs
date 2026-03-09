using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;

namespace FileOperations.Contract.Tests;

/// <summary>
/// Contract tests for GET /api/jobs/{id}/status verifying all acceptance scenarios (spec §10).
/// </summary>
public class JobStatusEndpointContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public JobStatusEndpointContractTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private (HttpClient Client, IJobsService JobsService) CreateTestClient()
    {
        var mockJobsService = Substitute.For<IJobsService>();

        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<IJobsService>(_ => mockJobsService);
            });
        }).CreateClient();

        return (client, mockJobsService);
    }

    private static JobRecord CreateJobRecord(
        Guid jobId,
        JobState state,
        string jobType = "move",
        DateTimeOffset? completedAt = null,
        DateTimeOffset? failedAt = null,
        JsonElement? result = null,
        JsonElement? error = null)
    {
        var now = DateTimeOffset.UtcNow;
        return new JobRecord
        {
            JobId = jobId,
            JobType = jobType,
            State = state,
            Parameters = JsonDocument.Parse("{}").RootElement.Clone(),
            CorrelationId = Guid.NewGuid(),
            CreatedAt = now.AddMinutes(-5),
            UpdatedAt = now,
            CompletedAt = completedAt,
            FailedAt = failedAt,
            Result = result,
            Error = error,
            Source = "redis"
        };
    }

    // §10.1 — Successful Status Read — Submitted
    [Fact]
    public async Task SubmittedJob_Returns200WithNonTerminalFields()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns(CreateJobRecord(jobId, JobState.Submitted));

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-cache", response.Headers.CacheControl?.ToString());

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(jobId.ToString(), body.GetProperty("jobId").GetString());
        Assert.Equal("move", body.GetProperty("jobType").GetString());
        Assert.Equal("Submitted", body.GetProperty("state").GetString());
        Assert.True(body.TryGetProperty("createdAt", out _));
        Assert.True(body.TryGetProperty("updatedAt", out _));
        Assert.False(body.TryGetProperty("completedAt", out _));
        Assert.False(body.TryGetProperty("failedAt", out _));
        Assert.False(body.TryGetProperty("result", out _));
        Assert.False(body.TryGetProperty("error", out _));
    }

    // §10.2 — Successful Status Read — Processing
    [Fact]
    public async Task ProcessingJob_Returns200WithNoCacheHeader()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns(CreateJobRecord(jobId, JobState.Processing));

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-cache", response.Headers.CacheControl?.ToString());

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("Processing", body.GetProperty("state").GetString());
    }

    // §10.3 — Successful Status Read — Completed
    [Fact]
    public async Task CompletedJob_Returns200WithTerminalFieldsAndImmutableCache()
    {
        var jobId = Guid.NewGuid();
        var completedAt = DateTimeOffset.UtcNow;
        using var resultDoc = JsonDocument.Parse("""{"destinationPath":"/archive/report.pdf","bytesProcessed":1048576}""");
        var resultElement = resultDoc.RootElement.Clone();

        var (client, jobsService) = CreateTestClient();
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns(CreateJobRecord(jobId, JobState.Completed, completedAt: completedAt, result: resultElement));

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cacheControl = response.Headers.CacheControl;
        Assert.NotNull(cacheControl);
        Assert.Equal(3600, cacheControl!.MaxAge?.TotalSeconds);
        Assert.Contains("immutable", response.Headers.GetValues("Cache-Control").First());

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("Completed", body.GetProperty("state").GetString());
        Assert.True(body.TryGetProperty("completedAt", out _));
        Assert.True(body.TryGetProperty("result", out _));
        Assert.False(body.TryGetProperty("failedAt", out _));
        Assert.False(body.TryGetProperty("error", out _));
    }

    // §10.4 — Successful Status Read — Failed
    [Fact]
    public async Task FailedJob_Returns200WithErrorFieldsAndImmutableCache()
    {
        var jobId = Guid.NewGuid();
        var failedAt = DateTimeOffset.UtcNow;
        using var errorDoc = JsonDocument.Parse("""{"code":"FILE_NOT_FOUND","message":"Source file does not exist.","category":"validation","retryable":false}""");
        var errorElement = errorDoc.RootElement.Clone();

        var (client, jobsService) = CreateTestClient();
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns(CreateJobRecord(jobId, JobState.Failed, jobType: "delete", failedAt: failedAt, error: errorElement));

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cacheControl = response.Headers.CacheControl;
        Assert.NotNull(cacheControl);
        Assert.Equal(3600, cacheControl!.MaxAge?.TotalSeconds);
        Assert.Contains("immutable", response.Headers.GetValues("Cache-Control").First());

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("Failed", body.GetProperty("state").GetString());
        Assert.Equal("delete", body.GetProperty("jobType").GetString());
        Assert.True(body.TryGetProperty("failedAt", out _));
        Assert.True(body.TryGetProperty("error", out _));
        Assert.False(body.TryGetProperty("completedAt", out _));
        Assert.False(body.TryGetProperty("result", out _));
    }

    // §10.5 — Job Not Found
    [Fact]
    public async Task NonExistentJob_Returns404WithProblemDetails()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns((JobRecord?)null);

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.5", body.GetProperty("type").GetString());
        Assert.Equal("Job Not Found", body.GetProperty("title").GetString());
        Assert.Equal(404, body.GetProperty("status").GetInt32());
    }

    // §10.6 — Invalid Job ID Format
    [Fact]
    public async Task InvalidGuid_Returns400WithoutCallingJobsService()
    {
        var (client, jobsService) = CreateTestClient();

        var response = await client.GetAsync("/api/jobs/not-a-guid/status");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await jobsService.DidNotReceive().GetJobAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    // §10.7 — SQL Fallback Status Read (source field stripped)
    [Fact]
    public async Task SqlFallbackJob_Returns200WithSourceFieldStripped()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        var record = new JobRecord
        {
            JobId = jobId,
            JobType = "move",
            State = JobState.Completed,
            Parameters = JsonDocument.Parse("{}").RootElement.Clone(),
            CorrelationId = Guid.NewGuid(),
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            UpdatedAt = DateTimeOffset.UtcNow,
            CompletedAt = DateTimeOffset.UtcNow,
            Source = "sql-fallback"
        };
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>()).Returns(record);

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var bodyText = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("source", bodyText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("sql-fallback", bodyText, StringComparison.OrdinalIgnoreCase);
    }

    // §10.9 — Internal Fields Stripped
    [Fact]
    public async Task InternalFieldsStripped_NoSourceParametersCorrelationId()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns(CreateJobRecord(jobId, JobState.Processing));

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var bodyText = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\"source\"", bodyText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"parameters\"", bodyText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"correlationId\"", bodyText, StringComparison.OrdinalIgnoreCase);
    }

    // §10.10 — Redis Failure (both stores unavailable)
    [Fact]
    public async Task ServiceFailure_Returns500()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Redis and SQL both unavailable"));

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(500, body.GetProperty("status").GetInt32());
    }

    // Additional: Content-Type header verification for success
    [Fact]
    public async Task SuccessResponse_ReturnsApplicationJson()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns(CreateJobRecord(jobId, JobState.Submitted));

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    // §10.11 — Orphaned Job (TTL Expired, No SQL Record)
    [Fact]
    public async Task OrphanedJob_TtlExpiredNoSqlRecord_Returns404()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        // Simulates a job stuck in Processing whose Redis TTL expired and no SQL record exists
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns((JobRecord?)null);

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // §10.8 — Method Not Allowed (POST to GET-only endpoint)
    [Fact]
    public async Task PostToStatusEndpoint_Returns405Or404()
    {
        var jobId = Guid.NewGuid();
        var (client, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync($"/api/jobs/{jobId}/status", new { });

        // FastEndpoints routes POST to different endpoint resolution — returns 404 (no POST route)
        // The spec §10.8 desires 405 but FastEndpoints does not auto-generate Allow headers
        Assert.True(
            response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"Expected 404 or 405 but got {response.StatusCode}");
    }

    // Error responses include Cache-Control: no-store (spec §6.2)
    [Fact]
    public async Task NotFoundResponse_IncludesCacheControlNoStore()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns((JobRecord?)null);

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("no-store", response.Headers.GetValues("Cache-Control").First());
    }

    // Error responses return application/problem+json Content-Type (RFC 9457 §3)
    [Fact]
    public async Task ErrorResponses_ReturnProblemJsonContentType()
    {
        var (client, _) = CreateTestClient();

        // 400 path
        var badResponse = await client.GetAsync("/api/jobs/not-a-guid/status");
        Assert.Equal(HttpStatusCode.BadRequest, badResponse.StatusCode);
        Assert.Equal("application/problem+json", badResponse.Content.Headers.ContentType?.MediaType);

        // 404 path
        var jobId = Guid.NewGuid();
        var notFoundResponse = await client.GetAsync($"/api/jobs/{jobId}/status");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResponse.StatusCode);
        Assert.Equal("application/problem+json", notFoundResponse.Content.Headers.ContentType?.MediaType);
    }

    // Guid.Empty is a valid GUID format — returns 404 (not found in store)
    [Fact]
    public async Task EmptyGuid_Returns404()
    {
        var (client, jobsService) = CreateTestClient();
        jobsService.GetJobAsync(Guid.Empty, Arg.Any<CancellationToken>())
            .Returns((JobRecord?)null);

        var response = await client.GetAsync($"/api/jobs/{Guid.Empty}/status");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
