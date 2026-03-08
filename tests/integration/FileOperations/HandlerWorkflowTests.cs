using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using FileOperationsApi.Services;
using PortalJobSystem.JobsService;

namespace FileOperations.Integration.Tests;

/// <summary>
/// Integration tests for handler workflow error paths per spec §10.5 and §10.6.
/// </summary>
public class HandlerWorkflowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HandlerWorkflowTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private (HttpClient Client, IJobsService JobsService, IEventGridPublisher EventGridPublisher) CreateTestClient(
        Action<IJobsService>? configureJobs = null,
        Action<IEventGridPublisher>? configurePublisher = null)
    {
        var mockJobsService = Substitute.For<IJobsService>();
        var mockEventGridPublisher = Substitute.For<IEventGridPublisher>();

        mockJobsService.CreateJobAsync(
            Arg.Any<string>(), Arg.Any<object>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Guid.NewGuid());

        configureJobs?.Invoke(mockJobsService);
        configurePublisher?.Invoke(mockEventGridPublisher);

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

    // --- T048: Redis failure during job creation → 500, no event published ---

    [Theory]
    [InlineData("/api/files/move")]
    [InlineData("/api/files/create")]
    [InlineData("/api/files/upload")]
    [InlineData("/api/files/delete")]
    public async Task JobsServiceThrows_Returns500WithProblemDetails(string endpoint)
    {
        var (client, _, eventGridPublisher) = CreateTestClient(
            configureJobs: jobs => jobs.CreateJobAsync(
                Arg.Any<string>(), Arg.Any<object>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new InvalidOperationException("Redis unavailable")));

        var payload = GetValidPayload(endpoint);
        var response = await client.PostAsJsonAsync(endpoint, payload);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var body = JsonDocument.Parse(json).RootElement;
        Assert.Equal(500, body.GetProperty("status").GetInt32());
        Assert.Equal("Internal Server Error", body.GetProperty("title").GetString());

        await eventGridPublisher.DidNotReceive().SendEventAsync(
            Arg.Any<EventGridEvent>(), Arg.Any<CancellationToken>());
    }

    // --- T049: Event Grid publish failure → 500, TryDeleteAsync called ---

    [Theory]
    [InlineData("/api/files/move")]
    [InlineData("/api/files/create")]
    [InlineData("/api/files/upload")]
    [InlineData("/api/files/delete")]
    public async Task EventGridPublishThrows_Returns500AndAttemptsCleanup(string endpoint)
    {
        var (client, jobsService, _) = CreateTestClient(
            configurePublisher: pub => pub.SendEventAsync(
                Arg.Any<EventGridEvent>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new InvalidOperationException("Event Grid unavailable")));

        var payload = GetValidPayload(endpoint);
        var response = await client.PostAsJsonAsync(endpoint, payload);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var body = JsonDocument.Parse(json).RootElement;
        Assert.Equal(500, body.GetProperty("status").GetInt32());

        await jobsService.Received(1).TryDeleteAsync(
            Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EventGridPublishThrows_CleanupAlsoFails_StillReturns500()
    {
        var (client, jobsService, _) = CreateTestClient(
            configureJobs: jobs => jobs.TryDeleteAsync(
                Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new InvalidOperationException("Redis also down")),
            configurePublisher: pub => pub.SendEventAsync(
                Arg.Any<EventGridEvent>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new InvalidOperationException("Event Grid unavailable")));

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/documents/report.pdf",
            destinationPath = "/archive/report.pdf"
        });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    private static object GetValidPayload(string endpoint) => endpoint switch
    {
        "/api/files/move" => new { sourcePath = "/documents/report.pdf", destinationPath = "/archive/report.pdf" },
        "/api/files/create" => new { path = "/documents/notes.txt", content = "test" },
        "/api/files/upload" => new { destinationPath = "/uploads/image.png", blobReference = "staging/abc123/image.png" },
        "/api/files/delete" => new { path = "/documents/old-report.pdf" },
        _ => throw new ArgumentException($"Unknown endpoint: {endpoint}")
    };
}
