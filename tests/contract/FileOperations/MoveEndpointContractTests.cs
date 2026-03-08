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
/// Contract tests for POST /api/files/move verifying spec §10.1 success path.
/// </summary>
public class MoveEndpointContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public MoveEndpointContractTests(WebApplicationFactory<Program> factory)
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
    public async Task ValidMoveRequest_Returns202WithJobAcceptedResponse()
    {
        var expectedJobId = Guid.NewGuid();
        var (client, _, _) = CreateTestClient(expectedJobId);

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/documents/report.pdf",
            destinationPath = "/archive/report.pdf"
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedJobId.ToString(), body.GetProperty("jobId").GetString());
        Assert.Equal("move", body.GetProperty("jobType").GetString());
        Assert.Equal("Submitted", body.GetProperty("status").GetString());
        Assert.Equal($"/api/jobs/{expectedJobId}/status", body.GetProperty("statusUrl").GetString());
    }

    [Fact]
    public async Task ValidMoveRequest_CreatesJobAndPublishesEvent()
    {
        var (client, jobsService, eventGridPublisher) = CreateTestClient();

        await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/documents/report.pdf",
            destinationPath = "/archive/report.pdf"
        });

        await jobsService.Received(1).CreateJobAsync(
            "move", Arg.Any<object>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());

        await eventGridPublisher.Received(1).SendEventAsync(
            Arg.Is<EventGridEvent>(e => e.EventType == "PortalJobSystem.Jobs.JobCreated"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EmptySourcePath_Returns400WithFieldError()
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "",
            destinationPath = "/archive/report.pdf"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("SourcePath", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EmptyDestinationPath_Returns400WithFieldError()
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/documents/report.pdf",
            destinationPath = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("DestinationPath", body, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("/path/../secret.txt", "/archive/file.txt")]
    [InlineData("/documents/report.pdf", "/archive/../secret.txt")]
    public async Task PathTraversal_Returns400(string source, string dest)
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = source,
            destinationPath = dest
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("traversal", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SourceEqualsDestination_Returns400()
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/documents/report.pdf",
            destinationPath = "/documents/report.pdf"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("DestinationPath", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SourceEqualsDestination_CaseInsensitive_Returns400()
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/Documents/Report.PDF",
            destinationPath = "/documents/report.pdf"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("DestinationPath", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PathExceedsMaxLength_Returns400()
    {
        var (client, _, _) = CreateTestClient();
        var longPath = "/" + new string('a', 1024) + ".txt";

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = longPath,
            destinationPath = "/archive/file.txt"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("SourcePath", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DisallowedPathCharacters_Returns400()
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/path/with<brackets>.txt",
            destinationPath = "/archive/file.txt"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("SourcePath", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MissingLeadingSlash_Returns400()
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "documents/report.pdf",
            destinationPath = "/archive/file.txt"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("SourcePath", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TrailingSlash_Returns400()
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/documents/folder/",
            destinationPath = "/archive/file.txt"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("SourcePath", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReservedFileName_Returns400()
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/folder/CON/file.txt",
            destinationPath = "/archive/file.txt"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("SourcePath", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidationError_ReturnsProblemDetailsFormat()
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "",
            destinationPath = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("type", out _));
        Assert.True(body.TryGetProperty("title", out _));
        Assert.True(body.TryGetProperty("errors", out _));
    }

    [Fact]
    public async Task MultipleFieldsInvalid_ReturnsAllErrors()
    {
        var (client, _, _) = CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "",
            destinationPath = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("SourcePath", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DestinationPath", body, StringComparison.OrdinalIgnoreCase);
    }
}
