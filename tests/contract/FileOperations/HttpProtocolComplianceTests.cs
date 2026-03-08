using System.Net;
using System.Net.Http.Json;
using System.Text;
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
/// Contract tests for HTTP protocol compliance per spec §10.7, §10.9–§10.12.
/// Tests 415, 405, malformed JSON, empty body, and Content-Type on responses.
/// </summary>
public class HttpProtocolComplianceTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    private static readonly string[] AllEndpoints =
    [
        "/api/files/move",
        "/api/files/create",
        "/api/files/upload",
        "/api/files/delete"
    ];

    public HttpProtocolComplianceTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private HttpClient CreateTestClient()
    {
        var mockJobsService = Substitute.For<IJobsService>();
        var mockEventGridPublisher = Substitute.For<IEventGridPublisher>();

        mockJobsService.CreateJobAsync(
            Arg.Any<string>(), Arg.Any<object>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Guid.NewGuid());

        return _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<IJobsService>(_ => mockJobsService);
                services.AddSingleton<IEventGridPublisher>(mockEventGridPublisher);
            });
        }).CreateClient();
    }

    // --- T052 / §10.7: Unsupported Content-Type → 415 ---

    [Theory]
    [MemberData(nameof(AllEndpointData))]
    public async Task UnsupportedContentType_Returns415(string endpoint)
    {
        var client = CreateTestClient();
        var content = new StringContent("<xml/>", Encoding.UTF8, "text/xml");

        var response = await client.PostAsync(endpoint, content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    // --- T053 / §10.9: Method Not Allowed → 405 with Allow: POST ---

    [Theory]
    [MemberData(nameof(AllEndpointData))]
    public async Task GetMethod_Returns405WithAllowHeader(string endpoint)
    {
        var client = CreateTestClient();

        var response = await client.GetAsync(endpoint);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Contains("POST", response.Content.Headers.Allow);
    }

    [Theory]
    [MemberData(nameof(AllEndpointData))]
    public async Task PutMethod_Returns405(string endpoint)
    {
        var client = CreateTestClient();
        var content = new StringContent("{}", Encoding.UTF8, "application/json");

        var response = await client.PutAsync(endpoint, content);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    // --- T054 / §10.10: Malformed JSON → 400 ---

    [Theory]
    [MemberData(nameof(AllEndpointData))]
    public async Task MalformedJson_Returns400(string endpoint)
    {
        var client = CreateTestClient();
        var content = new StringContent("{invalid json}", Encoding.UTF8, "application/json");

        var response = await client.PostAsync(endpoint, content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var body = JsonDocument.Parse(json).RootElement;
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("title", out _));
    }

    // --- T055 / §10.11: Empty request body → 400 ---

    [Theory]
    [MemberData(nameof(AllEndpointData))]
    public async Task EmptyBody_Returns400WithRequestBodyRequired(string endpoint)
    {
        var client = CreateTestClient();
        var content = new StringContent("", Encoding.UTF8, "application/json");

        var response = await client.PostAsync(endpoint, content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var body = JsonDocument.Parse(json).RootElement;
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.Equal("Request Body Required", body.GetProperty("title").GetString());
    }

    // --- T055 (Content-Type header on all responses) ---

    [Theory]
    [MemberData(nameof(AllEndpointData))]
    public async Task SuccessResponse_HasApplicationJsonContentType(string endpoint)
    {
        var client = CreateTestClient();
        var payload = GetValidPayload(endpoint);

        var response = await client.PostAsJsonAsync(endpoint, payload);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [MemberData(nameof(AllEndpointData))]
    public async Task ErrorResponse_IsValidJsonProblemDetails(string endpoint)
    {
        var client = CreateTestClient();
        var content = new StringContent("{invalid json}", Encoding.UTF8, "application/json");

        var response = await client.PostAsync(endpoint, content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        var body = JsonDocument.Parse(json).RootElement;
        Assert.True(body.TryGetProperty("status", out _));
        Assert.True(body.TryGetProperty("title", out _));
    }

    // --- §5.9: Error responses include Cache-Control: no-store ---

    [Theory]
    [MemberData(nameof(AllEndpointData))]
    public async Task ErrorResponse_IncludesCacheControlNoStore(string endpoint)
    {
        var client = CreateTestClient();
        var content = new StringContent("", Encoding.UTF8, "application/json");

        var response = await client.PostAsync(endpoint, content);

        Assert.True(response.StatusCode >= HttpStatusCode.BadRequest);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }

    public static TheoryData<string> AllEndpointData()
    {
        var data = new TheoryData<string>();
        foreach (var endpoint in AllEndpoints)
            data.Add(endpoint);
        return data;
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
