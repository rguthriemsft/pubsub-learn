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
/// Contract tests for GET /api/files/status verifying read-operations spec §2.2 acceptance scenarios.
/// </summary>
public class SystemStatusEndpointContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public SystemStatusEndpointContractTests(WebApplicationFactory<Program> factory)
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

    [Fact]
    public async Task SystemStatus_Returns200WithStatusInfo()
    {
        var (client, jobsService) = CreateTestClient();
        var counts = new Dictionary<JobState, int>
        {
            [JobState.Submitted] = 10,
            [JobState.Processing] = 5,
            [JobState.Completed] = 25,
            [JobState.Failed] = 2
        };

        jobsService.GetJobCountsByStateAsync(Arg.Any<CancellationToken>())
            .Returns(counts);

        var response = await client.GetAsync("/api/files/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-cache", response.Headers.CacheControl?.ToString());
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(42, body.GetProperty("totalJobs").GetInt32());

        var byState = body.GetProperty("byState");
        Assert.Equal(10, byState.GetProperty("Submitted").GetInt32());
        Assert.Equal(5, byState.GetProperty("Processing").GetInt32());
        Assert.Equal(25, byState.GetProperty("Completed").GetInt32());
        Assert.Equal(2, byState.GetProperty("Failed").GetInt32());

        Assert.True(body.TryGetProperty("uptime", out var uptime));
        Assert.NotNull(uptime.GetString());
    }

    [Fact]
    public async Task SystemStatus_ZeroCounts_ReturnsAllStatesWithZero()
    {
        var (client, jobsService) = CreateTestClient();
        var counts = new Dictionary<JobState, int>
        {
            [JobState.Submitted] = 0,
            [JobState.Processing] = 0,
            [JobState.Completed] = 0,
            [JobState.Failed] = 0
        };

        jobsService.GetJobCountsByStateAsync(Arg.Any<CancellationToken>())
            .Returns(counts);

        var response = await client.GetAsync("/api/files/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(0, body.GetProperty("totalJobs").GetInt32());

        var byState = body.GetProperty("byState");
        Assert.Equal(0, byState.GetProperty("Submitted").GetInt32());
        Assert.Equal(0, byState.GetProperty("Processing").GetInt32());
        Assert.Equal(0, byState.GetProperty("Completed").GetInt32());
        Assert.Equal(0, byState.GetProperty("Failed").GetInt32());
    }

    [Fact]
    public async Task SystemStatus_UptimeFormat_IsHhMmSs()
    {
        var (client, jobsService) = CreateTestClient();
        var counts = new Dictionary<JobState, int>
        {
            [JobState.Submitted] = 0,
            [JobState.Processing] = 0,
            [JobState.Completed] = 0,
            [JobState.Failed] = 0
        };

        jobsService.GetJobCountsByStateAsync(Arg.Any<CancellationToken>())
            .Returns(counts);

        var response = await client.GetAsync("/api/files/status");

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        var uptimeStr = body.GetProperty("uptime").GetString();

        Assert.NotNull(uptimeStr);
        Assert.Matches(@"^\d{2}:\d{2}:\d{2}$", uptimeStr!);
    }
}
