using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;

namespace FileOperations.Contract.Tests;

/// <summary>
/// Contract tests for GET /api/jobs verifying read-operations spec §2.1 acceptance scenarios.
/// </summary>
public class ListJobsEndpointContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ListJobsEndpointContractTests(WebApplicationFactory<Program> factory)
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
        DateTimeOffset? createdAt = null)
    {
        var now = DateTimeOffset.UtcNow;
        return new JobRecord
        {
            JobId = jobId,
            JobType = jobType,
            State = state,
            Parameters = JsonDocument.Parse("{}").RootElement.Clone(),
            CorrelationId = Guid.NewGuid(),
            CreatedAt = createdAt ?? now.AddMinutes(-5),
            UpdatedAt = now,
            Source = "mock"
        };
    }

    [Fact]
    public async Task ListJobs_Returns200WithItems()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        var jobs = new List<JobRecord> { CreateJobRecord(jobId, JobState.Submitted) };

        jobsService.ListJobsAsync(1, 20, null, Arg.Any<CancellationToken>())
            .Returns((jobs.AsReadOnly() as IReadOnlyList<JobRecord>, 1));

        var response = await client.GetAsync("/api/jobs?page=1&pageSize=20");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-cache", response.Headers.CacheControl?.ToString());

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(20, body.GetProperty("pageSize").GetInt32());

        var items = body.GetProperty("items");
        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal(jobId.ToString(), items[0].GetProperty("jobId").GetString());
        Assert.Equal("Submitted", items[0].GetProperty("state").GetString());
    }

    [Fact]
    public async Task ListJobs_DefaultPagination_AppliesDefaults()
    {
        var (client, jobsService) = CreateTestClient();

        jobsService.ListJobsAsync(1, 20, null, Arg.Any<CancellationToken>())
            .Returns((Array.Empty<JobRecord>() as IReadOnlyList<JobRecord>, 0));

        var response = await client.GetAsync("/api/jobs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(0, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(20, body.GetProperty("pageSize").GetInt32());
        Assert.Equal(0, body.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task ListJobs_PageSizeExceedsMax_Returns400()
    {
        var (client, _) = CreateTestClient();

        var response = await client.GetAsync("/api/jobs?pageSize=101");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ListJobs_PageLessThanOne_Returns400()
    {
        var (client, _) = CreateTestClient();

        var response = await client.GetAsync("/api/jobs?page=0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ListJobs_InvalidState_Returns400()
    {
        var (client, _) = CreateTestClient();

        var response = await client.GetAsync("/api/jobs?state=InvalidState");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ListJobs_StateFilter_PassesFilterToService()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        var jobs = new List<JobRecord> { CreateJobRecord(jobId, JobState.Completed) };

        jobsService.ListJobsAsync(1, 20, "Completed", Arg.Any<CancellationToken>())
            .Returns((jobs.AsReadOnly() as IReadOnlyList<JobRecord>, 1));

        var response = await client.GetAsync("/api/jobs?state=Completed");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, body.GetProperty("totalCount").GetInt32());
        Assert.Equal("Completed", body.GetProperty("items")[0].GetProperty("state").GetString());
    }

    [Fact]
    public async Task ListJobs_EmptyResults_ReturnsValidEmptyResponse()
    {
        var (client, jobsService) = CreateTestClient();

        jobsService.ListJobsAsync(1, 20, "Failed", Arg.Any<CancellationToken>())
            .Returns((Array.Empty<JobRecord>() as IReadOnlyList<JobRecord>, 0));

        var response = await client.GetAsync("/api/jobs?state=Failed");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(0, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, body.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task ListJobs_InternalFieldsStripped_NoSourceParametersCorrelationId()
    {
        var jobId = Guid.NewGuid();
        var (client, jobsService) = CreateTestClient();
        var jobs = new List<JobRecord> { CreateJobRecord(jobId, JobState.Processing) };

        jobsService.ListJobsAsync(1, 20, null, Arg.Any<CancellationToken>())
            .Returns((jobs.AsReadOnly() as IReadOnlyList<JobRecord>, 1));

        var response = await client.GetAsync("/api/jobs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var bodyText = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\"source\"", bodyText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"parameters\"", bodyText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"correlationId\"", bodyText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListJobs_SuccessResponse_ReturnsApplicationJson()
    {
        var (client, jobsService) = CreateTestClient();

        jobsService.ListJobsAsync(1, 20, null, Arg.Any<CancellationToken>())
            .Returns((Array.Empty<JobRecord>() as IReadOnlyList<JobRecord>, 0));

        var response = await client.GetAsync("/api/jobs");

        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }
}
