using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using PortalJobSystem.JobsService;

namespace FileOperations.Contract.Tests;

/// <summary>
/// Contract tests for DELETE /api/jobs verifying the clear-all-jobs endpoint.
/// </summary>
public class ClearAllJobsEndpointContractTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;

    public ClearAllJobsEndpointContractTests(TestApiFactory factory)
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
    public async Task ClearAllJobs_Returns200WithDeletedCount()
    {
        var (client, jobsService) = CreateTestClient();

        jobsService.ClearAllJobsAsync(Arg.Any<CancellationToken>())
            .Returns(5);

        var response = await client.DeleteAsync("/api/jobs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(5, body.GetProperty("deletedCount").GetInt32());
    }

    [Fact]
    public async Task ClearAllJobs_NoJobs_ReturnsZeroCount()
    {
        var (client, jobsService) = CreateTestClient();

        jobsService.ClearAllJobsAsync(Arg.Any<CancellationToken>())
            .Returns(0);

        var response = await client.DeleteAsync("/api/jobs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(0, body.GetProperty("deletedCount").GetInt32());
    }

    [Fact]
    public async Task ClearAllJobs_ReturnsApplicationJson()
    {
        var (client, jobsService) = CreateTestClient();

        jobsService.ClearAllJobsAsync(Arg.Any<CancellationToken>())
            .Returns(0);

        var response = await client.DeleteAsync("/api/jobs");

        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }
}
