using System.Net;
using System.Text.Json;
using PortalJobSystem.Api.IntegrationTests.Fixtures;

namespace PortalJobSystem.Api.IntegrationTests;

/// <summary>
/// Integration tests for health check endpoints with real infrastructure (T048-T050).
/// Validates /health returns appropriate status based on Redis container state.
/// </summary>
public class HealthCheckIntegrationTests : IClassFixture<RealInfraFixture>
{
    private readonly RealInfraFixture _fixture;

    public HealthCheckIntegrationTests(RealInfraFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Health_WithRedisRunning_ReturnsHealthy()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(content);
        Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Alive_WithRedisRunning_Returns200()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync("/alive");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HealthReady_WithRedisRunning_ReturnsStructuredResponse()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(content);
        Assert.True(doc.RootElement.TryGetProperty("status", out _));
        Assert.True(doc.RootElement.TryGetProperty("entries", out _));
    }
}
