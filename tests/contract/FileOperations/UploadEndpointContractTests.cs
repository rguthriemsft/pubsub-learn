using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using FileOperationsApi.Services;
using PortalJobSystem.JobsService;

namespace FileOperations.Contract.Tests;

/// <summary>
/// Contract tests for POST /api/files/upload verifying spec §10.1 success path.
/// </summary>
public class UploadEndpointContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public UploadEndpointContractTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private (HttpClient Client, IJobsService JobsService, IEventGridPublisher EventGridPublisher) CreateTestClient(Guid? expectedJobId = null)
    {
        var mockJobsService = Substitute.For<IJobsService>();
        var mockEventGridPublisher = Substitute.For<IEventGridPublisher>();

        mockJobsService.CreateJobAsync(
            Arg.Any<string>(), Arg.Any<object>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(expectedJobId ?? Guid.NewGuid());

        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<IJobsService>(_ => mockJobsService);
                services.AddSingleton<IEventGridPublisher>(mockEventGridPublisher);
            });
        }).CreateClient();

        return (client, mockJobsService, mockEventGridPublisher);
    }

    [Fact]
    public async Task ValidUploadRequest_Returns202WithJobAcceptedResponse()
    {
        var expectedJobId = Guid.NewGuid();
        var (client, _, _) = CreateTestClient(expectedJobId);

        var response = await client.PostAsJsonAsync("/api/files/upload", new
        {
            destinationPath = "/uploads/image.png",
            blobReference = "staging/abc123/image.png"
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedJobId.ToString(), body.GetProperty("jobId").GetString());
        Assert.Equal("upload", body.GetProperty("jobType").GetString());
        Assert.Equal("Submitted", body.GetProperty("status").GetString());
        Assert.Equal($"/api/jobs/{expectedJobId}/status", body.GetProperty("statusUrl").GetString());
    }

    [Fact]
    public async Task ValidUploadRequest_CreatesJobAndPublishesEvent()
    {
        var (client, jobsService, eventGridPublisher) = CreateTestClient();

        await client.PostAsJsonAsync("/api/files/upload", new
        {
            destinationPath = "/uploads/image.png",
            blobReference = "staging/abc123/image.png"
        });

        await jobsService.Received(1).CreateJobAsync(
            "upload", Arg.Any<object>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());

        await eventGridPublisher.Received(1).SendEventAsync(
            Arg.Is<EventGridEvent>(e => e.EventType == "PortalJobSystem.Jobs.JobCreated"),
            Arg.Any<CancellationToken>());
    }
}
