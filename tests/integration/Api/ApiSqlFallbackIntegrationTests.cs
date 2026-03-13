using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using PortalJobSystem.Api.IntegrationTests.Fixtures;

namespace PortalJobSystem.Api.IntegrationTests;

/// <summary>
/// Integration tests for SQL fallback behavior when Redis keys expire (T045-T047).
/// Validates GET /api/jobs/{id}/status falls back to SQL for expired Redis data
/// and returns 404 for completely unknown job IDs.
/// </summary>
public class ApiSqlFallbackIntegrationTests : IClassFixture<RealInfraFixture>
{
    private readonly RealInfraFixture _fixture;

    public ApiSqlFallbackIntegrationTests(RealInfraFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetStatus_ForExpiredRedisKey_FallsBackToSql_Returns200()
    {
        var client = _fixture.CreateClient();
        var jobId = Guid.NewGuid();

        await InsertJobIntoSqlAsync(jobId, "move", "Completed");

        var db = _fixture.GetRedisMultiplexer().GetDatabase();
        await db.KeyDeleteAsync($"job:{jobId}");

        var response = await client.GetAsync($"/api/jobs/{jobId}/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(jobId.ToString(), body.GetProperty("jobId").GetString());
    }

    [Fact]
    public async Task GetStatus_ForUnknownJobId_Returns404()
    {
        var client = _fixture.CreateClient();
        var unknownId = Guid.NewGuid();

        var response = await client.GetAsync($"/api/jobs/{unknownId}/status");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(404, body.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task GetStatus_ForInvalidGuidFormat_Returns400()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync("/api/jobs/not-a-guid/status");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task InsertJobIntoSqlAsync(Guid jobId, string jobType, string state)
    {
        var connectionString = _fixture.GetSqlConnectionString();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var now = DateTimeOffset.UtcNow;
        var sql = """
            INSERT INTO [dbo].[Jobs]
                (JobId, JobType, State, Parameters, CorrelationId, CreatedAt, UpdatedAt)
            VALUES
                (@JobId, @JobType, @State, @Parameters, @CorrelationId, @CreatedAt, @UpdatedAt)
            """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@JobId", jobId);
        command.Parameters.AddWithValue("@JobType", jobType);
        command.Parameters.AddWithValue("@State", state);
        command.Parameters.AddWithValue("@Parameters", "{}");
        command.Parameters.AddWithValue("@CorrelationId", Guid.NewGuid());
        command.Parameters.AddWithValue("@CreatedAt", now);
        command.Parameters.AddWithValue("@UpdatedAt", now);

        await command.ExecuteNonQueryAsync();
    }
}
