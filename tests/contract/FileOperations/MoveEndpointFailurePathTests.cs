using System.Net;
using System.Net.Http.Json;
using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using FileOperationsApi.Services;
using PortalJobSystem.JobsService;

namespace FileOperations.Contract.Tests;

/// <summary>
/// Failure-path contract tests for §10.5 (Redis failure → 500, no event)
/// and §10.6 (EventGrid failure → cleanup job, 500).
/// Uses MoveEndpoint as representative — all endpoints share the same pattern.
/// </summary>
public class MoveEndpointFailurePathTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public MoveEndpointFailurePathTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private static object ValidMoveBody => new
    {
        sourcePath = "/documents/report.pdf",
        destinationPath = "/archive/report.pdf"
    };

    private (HttpClient Client, IJobsService JobsService, IEventGridPublisher EventGridPublisher) CreateTestClient()
    {
        var mockJobsService = Substitute.For<IJobsService>();
        var mockEventGridPublisher = Substitute.For<IEventGridPublisher>();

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
    public async Task MoveFile_JobsServiceThrows_Returns500WithNoEventPublished()
    {
        var (client, jobsService, eventGridPublisher) = CreateTestClient();

        jobsService.CreateJobAsync(
            Arg.Any<string>(), Arg.Any<object>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Redis unavailable"));

        var response = await client.PostAsJsonAsync("/api/files/move", ValidMoveBody);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        await eventGridPublisher.DidNotReceive().SendEventAsync(
            Arg.Any<EventGridEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MoveFile_EventGridThrows_Returns500WithJobCleanup()
    {
        var expectedJobId = Guid.NewGuid();
        var (client, jobsService, eventGridPublisher) = CreateTestClient();

        jobsService.CreateJobAsync(
            Arg.Any<string>(), Arg.Any<object>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(expectedJobId);

        eventGridPublisher.SendEventAsync(
            Arg.Any<EventGridEvent>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("EventGrid unavailable"));

        var response = await client.PostAsJsonAsync("/api/files/move", ValidMoveBody);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        await jobsService.Received(1).TryDeleteAsync(expectedJobId, Arg.Any<CancellationToken>());
    }
}
