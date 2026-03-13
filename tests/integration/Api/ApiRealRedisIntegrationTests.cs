using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PortalJobSystem.Api.IntegrationTests.Fixtures;

namespace PortalJobSystem.Api.IntegrationTests;

/// <summary>
/// Integration tests for API endpoints with real Redis and SQL containers (T041-T044).
/// Validates POST /api/files/move creates Redis state and GET /api/jobs/{id}/status reads it.
/// </summary>
public class ApiRealRedisIntegrationTests : IClassFixture<RealInfraFixture>
{
    private readonly RealInfraFixture _fixture;

    public ApiRealRedisIntegrationTests(RealInfraFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task PostMove_Returns202WithJobId()
    {
        var client = _fixture.CreateClient();

        var response = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/documents/report.pdf",
            destinationPath = "/archive/report.pdf"
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.TryGetProperty("jobId", out var jobIdProp));
        Assert.True(Guid.TryParse(jobIdProp.GetString(), out _));
        Assert.Equal("move", body.GetProperty("jobType").GetString());
        Assert.Equal("Submitted", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task PostMove_CreatesRedisHash_ThenGetStatusReturnsSubmitted()
    {
        var client = _fixture.CreateClient();

        var postResponse = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/documents/test-redis.pdf",
            destinationPath = "/archive/test-redis.pdf"
        });

        Assert.Equal(HttpStatusCode.Accepted, postResponse.StatusCode);

        var postBody = await postResponse.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = postBody.GetProperty("jobId").GetString()!;

        var statusResponse = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);

        var statusBody = await statusResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(jobId, statusBody.GetProperty("jobId").GetString());
        Assert.Equal("Submitted", statusBody.GetProperty("state").GetString());
        Assert.Equal("move", statusBody.GetProperty("jobType").GetString());
    }

    [Fact]
    public async Task PostMove_CreatesRedisHash_WithExpectedFields()
    {
        var client = _fixture.CreateClient();

        var postResponse = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/documents/verify-fields.pdf",
            destinationPath = "/archive/verify-fields.pdf"
        });

        var postBody = await postResponse.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = postBody.GetProperty("jobId").GetString()!;

        var db = _fixture.GetRedisMultiplexer().GetDatabase();
        var hash = await db.HashGetAllAsync($"job:{jobId}");
        var fields = hash.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());

        Assert.True(fields.ContainsKey("state"), "Redis hash should contain 'state' field");
        Assert.Equal("Submitted", fields["state"]);
        Assert.True(fields.ContainsKey("jobType"), "Redis hash should contain 'jobType' field");
        Assert.Equal("move", fields["jobType"]);
        Assert.True(fields.ContainsKey("correlationId"), "Redis hash should contain 'correlationId' field");
        Assert.True(Guid.TryParse(fields["correlationId"], out _));
        Assert.True(fields.ContainsKey("createdAt"), "Redis hash should contain 'createdAt' field");
    }

    [Fact]
    public async Task GetJobStatus_ReturnsStatusUrlFromPostResponse()
    {
        var client = _fixture.CreateClient();

        var postResponse = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/documents/status-url.pdf",
            destinationPath = "/archive/status-url.pdf"
        });

        var postBody = await postResponse.Content.ReadFromJsonAsync<JsonElement>();
        var statusUrl = postBody.GetProperty("statusUrl").GetString()!;

        var statusResponse = await client.GetAsync(statusUrl);

        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
    }
}
