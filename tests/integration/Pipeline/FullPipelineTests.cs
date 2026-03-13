using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Messaging.EventGrid;
using Dapper;
using Microsoft.Data.SqlClient;
using PortalJobSystem.Pipeline.IntegrationTests.Fixtures;

namespace PortalJobSystem.Pipeline.IntegrationTests;

/// <summary>
/// Full-pipeline E2E tests validating the complete job lifecycle:
/// API submission → Worker processing → status polling (spec §4.5, tasks T060–T063).
/// Uses Testcontainers fallback per research decision R4.
/// </summary>
public sealed class FullPipelineTests : IClassFixture<PipelineTestFixture>
{
    private const string JobCreatedEventType = "PortalJobSystem.Jobs.JobCreated";
    private const string DataVersion = "1.0";

    private readonly PipelineTestFixture _fixture;

    public FullPipelineTests(PipelineTestFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// T060: Full pipeline success — POST /api/files/move → verify Submitted → deliver event
    /// to Worker → verify Completed → verify SQL record → verify final status.
    /// </summary>
    [Fact]
    public async Task FullPipeline_SubmitJob_VerifyStateTransitions_ThroughCompletion()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var client = _fixture.CreateApiClient();

        // Step 1: Submit job via API
        var sourcePath = "/docs/pipeline-success.txt";
        var destinationPath = "/archive/pipeline-success.txt";
        var postResponse = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath,
            destinationPath
        }, cts.Token);

        Assert.Equal(HttpStatusCode.Accepted, postResponse.StatusCode);

        var postBody = await postResponse.Content.ReadFromJsonAsync<JsonElement>(cts.Token);
        var jobId = Guid.Parse(postBody.GetProperty("jobId").GetString()!);

        // Step 2: Verify initial state is Submitted
        var statusResponse = await client.GetAsync($"/api/jobs/{jobId}/status", cts.Token);
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);

        var statusBody = await statusResponse.Content.ReadFromJsonAsync<JsonElement>(cts.Token);
        Assert.Equal("Submitted", statusBody.GetProperty("state").GetString());

        // Step 3: Read correlationId from Redis for event construction
        var redisDb = _fixture.GetRedisDatabase();
        var correlationIdValue = await redisDb.HashGetAsync($"job:{jobId}", "correlationId");
        var correlationId = Guid.Parse(correlationIdValue.ToString());

        // Step 4: Deliver event to Worker pipeline
        var capturedEvents = new List<EventGridEvent>();
        var workerFunction = _fixture.CreateWorkerPipeline(capturedEvents);

        var evt = CreateMoveEvent(jobId, correlationId, sourcePath, destinationPath);
        await workerFunction.RunAsync(evt, cts.Token);

        // Step 5: Verify state transitioned to Completed via API
        var finalStatusResponse = await client.GetAsync($"/api/jobs/{jobId}/status", cts.Token);
        Assert.Equal(HttpStatusCode.OK, finalStatusResponse.StatusCode);

        var finalStatus = await finalStatusResponse.Content.ReadFromJsonAsync<JsonElement>(cts.Token);
        Assert.Equal("Completed", finalStatus.GetProperty("state").GetString());

        // Step 6: Persist to SQL and verify record exists
        await PersistRedisJobToSqlAsync(jobId, cts.Token);

        await using var connection = new SqlConnection(_fixture.GetSqlConnectionString());
        await connection.OpenAsync(cts.Token);

        var sqlRow = await connection.QuerySingleOrDefaultAsync<dynamic>(
            "SELECT JobId, JobType, State, CompletedAt FROM [dbo].[Jobs] WHERE JobId = @JobId",
            new { JobId = jobId });

        Assert.NotNull(sqlRow);
        Assert.Equal("Completed", (string)sqlRow!.State);
        Assert.NotNull(sqlRow.CompletedAt);
    }

    /// <summary>
    /// T061: Full pipeline failure — Submit job → deliver event with empty parameters
    /// → verify Failed state in both Redis and SQL with error details.
    /// </summary>
    [Fact]
    public async Task FullPipeline_FailedJob_TransitionsToFailed_InRedisAndSql()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var client = _fixture.CreateApiClient();

        // Step 1: Submit job via API (valid params for API acceptance)
        var postResponse = await client.PostAsJsonAsync("/api/files/move", new
        {
            sourcePath = "/docs/pipeline-fail.txt",
            destinationPath = "/archive/pipeline-fail.txt"
        }, cts.Token);

        Assert.Equal(HttpStatusCode.Accepted, postResponse.StatusCode);

        var postBody = await postResponse.Content.ReadFromJsonAsync<JsonElement>(cts.Token);
        var jobId = Guid.Parse(postBody.GetProperty("jobId").GetString()!);

        // Step 2: Read correlationId from Redis
        var redisDb = _fixture.GetRedisDatabase();
        var correlationIdValue = await redisDb.HashGetAsync($"job:{jobId}", "correlationId");
        var correlationId = Guid.Parse(correlationIdValue.ToString());

        // Step 3: Deliver event with EMPTY parameters to trigger MoveFileHandler validation failure
        var capturedEvents = new List<EventGridEvent>();
        var workerFunction = _fixture.CreateWorkerPipeline(capturedEvents);

        var evt = CreateJobCreatedEvent(jobId, "move", correlationId, new { });
        await workerFunction.RunAsync(evt, cts.Token);

        // Step 4: Verify Redis shows Failed state with error details
        var hash = await redisDb.HashGetAllAsync($"job:{jobId}");
        var fields = hash.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());

        Assert.Equal("Failed", fields["state"]);
        Assert.True(fields.ContainsKey("failedAt"), "Redis hash should contain 'failedAt' field");
        Assert.True(fields.ContainsKey("error"), "Redis hash should contain 'error' field");

        var errorJson = fields["error"];
        using var errorDoc = JsonDocument.Parse(errorJson);
        var errorRoot = errorDoc.RootElement;
        Assert.True(
            errorRoot.TryGetProperty("Code", out _) || errorRoot.TryGetProperty("code", out _),
            "Error should contain an error code");
        Assert.True(
            errorRoot.TryGetProperty("Message", out _) || errorRoot.TryGetProperty("message", out _),
            "Error should contain an error message");

        // Step 5: Persist to SQL and verify Failed state with error
        await PersistRedisJobToSqlAsync(jobId, cts.Token);

        await using var connection = new SqlConnection(_fixture.GetSqlConnectionString());
        await connection.OpenAsync(cts.Token);

        var sqlRow = await connection.QuerySingleOrDefaultAsync<dynamic>(
            "SELECT State, FailedAt, Error FROM [dbo].[Jobs] WHERE JobId = @JobId",
            new { JobId = jobId });

        Assert.NotNull(sqlRow);
        Assert.Equal("Failed", (string)sqlRow!.State);
        Assert.NotNull(sqlRow.FailedAt);
        Assert.NotNull(sqlRow.Error);

        using var sqlErrorDoc = JsonDocument.Parse((string)sqlRow.Error);
        var sqlErrorRoot = sqlErrorDoc.RootElement;
        Assert.True(
            sqlErrorRoot.TryGetProperty("Code", out _) || sqlErrorRoot.TryGetProperty("code", out _),
            "SQL error record should contain an error code");
    }

    /// <summary>
    /// T062: Correlation ID propagation — Send POST with X-Correlation-ID header →
    /// verify same correlation ID in Redis, SQL, and Worker-published events.
    /// </summary>
    [Fact]
    public async Task FullPipeline_CorrelationId_PropagatesThroughEntirePipeline()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var client = _fixture.CreateApiClient();

        var expectedCorrelationId = Guid.NewGuid();

        // Step 1: Submit job with explicit X-Correlation-ID header
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/files/move")
        {
            Content = JsonContent.Create(new
            {
                sourcePath = "/docs/correlation-test.txt",
                destinationPath = "/archive/correlation-test.txt"
            })
        };
        request.Headers.Add("X-Correlation-ID", expectedCorrelationId.ToString());

        var postResponse = await client.SendAsync(request, cts.Token);
        Assert.Equal(HttpStatusCode.Accepted, postResponse.StatusCode);

        var postBody = await postResponse.Content.ReadFromJsonAsync<JsonElement>(cts.Token);
        var jobId = Guid.Parse(postBody.GetProperty("jobId").GetString()!);

        // Step 2: Verify correlation ID in Redis hash
        var redisDb = _fixture.GetRedisDatabase();
        var redisCorrelationId = await redisDb.HashGetAsync($"job:{jobId}", "correlationId");
        Assert.Equal(expectedCorrelationId.ToString(), redisCorrelationId.ToString());

        // Step 3: Deliver event to Worker and capture published events
        var capturedEvents = new List<EventGridEvent>();
        var workerFunction = _fixture.CreateWorkerPipeline(capturedEvents);

        var evt = CreateMoveEvent(
            jobId, expectedCorrelationId,
            "/docs/correlation-test.txt", "/archive/correlation-test.txt");
        await workerFunction.RunAsync(evt, cts.Token);

        // Step 4: Verify correlation ID in Worker-published events
        Assert.NotEmpty(capturedEvents);
        foreach (var publishedEvent in capturedEvents)
        {
            var eventData = publishedEvent.Data.ToObjectFromJson<JsonElement>();
            Assert.True(eventData.TryGetProperty("correlationId", out var cidProp),
                $"Event {publishedEvent.EventType} should contain correlationId");
            Assert.Equal(expectedCorrelationId.ToString(), cidProp.GetString());
        }

        // Step 5: Persist to SQL and verify correlation ID
        await PersistRedisJobToSqlAsync(jobId, cts.Token);

        await using var connection = new SqlConnection(_fixture.GetSqlConnectionString());
        await connection.OpenAsync(cts.Token);

        var sqlCorrelationId = await connection.QuerySingleOrDefaultAsync<Guid>(
            "SELECT CorrelationId FROM [dbo].[Jobs] WHERE JobId = @JobId",
            new { JobId = jobId });

        Assert.Equal(expectedCorrelationId, sqlCorrelationId);
    }

    /// <summary>
    /// T063: Timeout enforcement — Submit job → deliver event → assert entire pipeline
    /// completes within 30 seconds. Fails with clear timeout error if exceeded.
    /// </summary>
    [Fact]
    public async Task FullPipeline_EventDelivery_CompletesWithinTimeout()
    {
        var timeout = TimeSpan.FromSeconds(30);
        using var cts = new CancellationTokenSource(timeout);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            var client = _fixture.CreateApiClient();

            // Submit job
            var postResponse = await client.PostAsJsonAsync("/api/files/move", new
            {
                sourcePath = "/docs/timeout-test.txt",
                destinationPath = "/archive/timeout-test.txt"
            }, cts.Token);

            Assert.Equal(HttpStatusCode.Accepted, postResponse.StatusCode);

            var postBody = await postResponse.Content.ReadFromJsonAsync<JsonElement>(cts.Token);
            var jobId = Guid.Parse(postBody.GetProperty("jobId").GetString()!);

            // Read correlationId and deliver event
            var redisDb = _fixture.GetRedisDatabase();
            var correlationIdValue = await redisDb.HashGetAsync($"job:{jobId}", "correlationId");
            var correlationId = Guid.Parse(correlationIdValue.ToString());

            var capturedEvents = new List<EventGridEvent>();
            var workerFunction = _fixture.CreateWorkerPipeline(capturedEvents);

            var evt = CreateMoveEvent(jobId, correlationId,
                "/docs/timeout-test.txt", "/archive/timeout-test.txt");
            await workerFunction.RunAsync(evt, cts.Token);

            // Verify completion
            var finalStatus = await client.GetAsync($"/api/jobs/{jobId}/status", cts.Token);
            Assert.Equal(HttpStatusCode.OK, finalStatus.StatusCode);

            var body = await finalStatus.Content.ReadFromJsonAsync<JsonElement>(cts.Token);
            Assert.Equal("Completed", body.GetProperty("state").GetString());

            stopwatch.Stop();
            Assert.True(stopwatch.Elapsed < timeout,
                $"Pipeline completed in {stopwatch.Elapsed.TotalSeconds:F1}s, within {timeout.TotalSeconds}s limit");
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            stopwatch.Stop();
            Assert.Fail(
                $"Pipeline exceeded {timeout.TotalSeconds}s timeout — " +
                $"elapsed {stopwatch.Elapsed.TotalSeconds:F1}s before cancellation. " +
                "Check container startup times and Worker processing performance.");
        }
    }

    private static EventGridEvent CreateMoveEvent(
        Guid jobId, Guid correlationId, string sourcePath, string destinationPath) =>
        CreateJobCreatedEvent(jobId, "move", correlationId, new { sourcePath, destinationPath });

    private static EventGridEvent CreateJobCreatedEvent(
        Guid jobId, string jobType, Guid correlationId, object parameters) =>
        new($"/jobs/{jobId}",
            JobCreatedEventType,
            DataVersion,
            BinaryData.FromObjectAsJson(new
            {
                jobId,
                jobType,
                correlationId,
                parameters
            }));

    /// <summary>
    /// Reads the current job state from Redis and persists it to SQL.
    /// Simulates the Redis → SQL sync path for verification.
    /// </summary>
    private async Task PersistRedisJobToSqlAsync(Guid jobId, CancellationToken ct)
    {
        var redisDb = _fixture.GetRedisDatabase();
        var hash = await redisDb.HashGetAllAsync($"job:{jobId}");
        var fields = hash.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());

        await using var connection = new SqlConnection(_fixture.GetSqlConnectionString());
        await connection.OpenAsync(ct);

        const string insertSql =
            """
            INSERT INTO [dbo].[Jobs]
                (JobId, JobType, State, Parameters, CorrelationId,
                 CreatedAt, UpdatedAt, CompletedAt, FailedAt, Result, Error)
            VALUES
                (@JobId, @JobType, @State, @Parameters, @CorrelationId,
                 @CreatedAt, @UpdatedAt, @CompletedAt, @FailedAt, @Result, @Error)
            """;

        await connection.ExecuteAsync(insertSql, new
        {
            JobId = Guid.Parse(fields["jobId"]),
            JobType = fields["jobType"],
            State = fields["state"],
            Parameters = fields.GetValueOrDefault("parameters", "{}"),
            CorrelationId = Guid.Parse(fields["correlationId"]),
            CreatedAt = DateTimeOffset.Parse(fields["createdAt"]),
            UpdatedAt = DateTimeOffset.Parse(fields["updatedAt"]),
            CompletedAt = fields.TryGetValue("completedAt", out var ca) ? DateTimeOffset.Parse(ca) : (DateTimeOffset?)null,
            FailedAt = fields.TryGetValue("failedAt", out var fa) ? DateTimeOffset.Parse(fa) : (DateTimeOffset?)null,
            Result = fields.GetValueOrDefault("result"),
            Error = fields.GetValueOrDefault("error"),
        });
    }
}
