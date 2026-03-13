using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using PortalJobSystem.JobsService.Sql;
using PortalJobSystem.SqlFallback.IntegrationTests.Fixtures;

namespace PortalJobSystem.SqlFallback.IntegrationTests;

public sealed class SqlFallbackReadTests
    : IClassFixture<SqlContainerFixture>, IClassFixture<RedisContainerFixture>
{
    private readonly SqlContainerFixture _sql;
    private readonly RedisContainerFixture _redis;
    private readonly SqlJobFallbackReader _fallbackReader;

    public SqlFallbackReadTests(SqlContainerFixture sql, RedisContainerFixture redis)
    {
        _sql = sql;
        _redis = redis;
        _fallbackReader = new SqlJobFallbackReader(
            new SqlJobFallbackReader.Options(sql.GetConnectionString()));
    }

    private async Task InsertJobIntoSql(
        Guid jobId,
        string jobType,
        string state,
        Guid correlationId,
        object parameters,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        DateTimeOffset? completedAt = null,
        DateTimeOffset? failedAt = null,
        object? result = null,
        object? error = null)
    {
        await using var connection = new SqlConnection(_sql.GetConnectionString());
        await connection.OpenAsync();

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
            JobId = jobId,
            JobType = jobType,
            State = state,
            Parameters = SerializeToJson(parameters),
            CorrelationId = correlationId,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt,
            CompletedAt = completedAt,
            FailedAt = failedAt,
            Result = result is not null ? SerializeToJson(result) : null,
            Error = error is not null ? SerializeToJson(error) : null
        });
    }

    [Fact]
    public async Task SqlFallbackReader_RetrievesCompletedJob_ById()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await InsertJobIntoSql(
            jobId, "move", "Completed", correlationId,
            new { sourcePath = "/a.txt", destinationPath = "/b.txt" },
            createdAt: now.AddMinutes(-5),
            updatedAt: now,
            completedAt: now,
            result: new { destinationPath = "/b.txt", bytesProcessed = 1024 });

        var record = await _fallbackReader.GetAsync(jobId);

        Assert.NotNull(record);
        Assert.Equal(jobId, record.JobId);
        Assert.Equal("move", record.JobType);
        Assert.Equal(JobState.Completed, record.State);
        Assert.Equal(correlationId, record.CorrelationId);
        Assert.Equal("sql-fallback", record.Source);
        Assert.NotNull(record.CompletedAt);
        Assert.NotNull(record.Result);
        Assert.True(record.Result.Value.TryGetProperty("destinationPath", out _));
    }

    [Fact]
    public async Task SqlFallbackReader_RetrievesFailedJob_WithErrorDetails()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var errorData = new
        {
            code = "FILE_NOT_FOUND",
            message = "Source file not found",
            category = "validation",
            retryable = false
        };

        await InsertJobIntoSql(
            jobId, "move", "Failed", correlationId,
            new { sourcePath = "/missing.txt", destinationPath = "/b.txt" },
            createdAt: now.AddMinutes(-5),
            updatedAt: now,
            failedAt: now,
            error: errorData);

        var record = await _fallbackReader.GetAsync(jobId);

        Assert.NotNull(record);
        Assert.Equal(jobId, record.JobId);
        Assert.Equal(JobState.Failed, record.State);
        Assert.Equal("sql-fallback", record.Source);
        Assert.NotNull(record.FailedAt);
        Assert.NotNull(record.Error);

        var errorElement = record.Error.Value;
        Assert.Equal("FILE_NOT_FOUND", errorElement.GetProperty("code").GetString());
        Assert.Equal("Source file not found", errorElement.GetProperty("message").GetString());
        Assert.Equal("validation", errorElement.GetProperty("category").GetString());
        Assert.False(errorElement.GetProperty("retryable").GetBoolean());
    }

    [Fact]
    public async Task SqlFallbackReader_ReturnsNull_ForUnknownJobId()
    {
        var unknownId = Guid.NewGuid();

        var record = await _fallbackReader.GetAsync(unknownId);

        Assert.Null(record);
    }

    [Fact]
    public async Task EndToEnd_CreateInRedis_CompleteInRedis_ExpireRedis_FallbackReturnsFromSql()
    {
        var redisRepo = _redis.CreateRedisJobRepository();
        var correlationId = Guid.NewGuid();

        var jobId = await redisRepo.CreateAsync(
            "upload",
            new { destinationPath = "/upload.bin", blobReference = "blob-123" },
            correlationId);

        // Transition through the state machine: Submitted → Processing → Completed
        await redisRepo.UpdateStateAsync(jobId, JobState.Processing, stateData: null);
        await redisRepo.UpdateStateAsync(
            jobId, JobState.Completed,
            stateData: new { destinationPath = "/upload.bin", bytesUploaded = 2048 });

        var redisRecord = await redisRepo.GetAsync(jobId);
        Assert.NotNull(redisRecord);
        Assert.Equal(JobState.Completed, redisRecord.State);

        // Persist the completed record to SQL (simulating SQL persistence)
        await InsertJobIntoSql(
            redisRecord.JobId,
            redisRecord.JobType,
            redisRecord.State.ToString(),
            redisRecord.CorrelationId,
            redisRecord.Parameters,
            redisRecord.CreatedAt,
            redisRecord.UpdatedAt,
            redisRecord.CompletedAt,
            redisRecord.FailedAt,
            redisRecord.Result,
            redisRecord.Error);

        // Delete Redis key to simulate TTL expiry
        await redisRepo.DeleteAsync(jobId);
        var deletedRecord = await redisRepo.GetAsync(jobId);
        Assert.Null(deletedRecord);

        // Fallback reader retrieves from SQL
        var fallbackRecord = await _fallbackReader.GetAsync(jobId);

        Assert.NotNull(fallbackRecord);
        Assert.Equal(jobId, fallbackRecord.JobId);
        Assert.Equal("upload", fallbackRecord.JobType);
        Assert.Equal(JobState.Completed, fallbackRecord.State);
        Assert.Equal(correlationId, fallbackRecord.CorrelationId);
        Assert.Equal("sql-fallback", fallbackRecord.Source);
        Assert.NotNull(fallbackRecord.CompletedAt);
        Assert.NotNull(fallbackRecord.Result);
    }

    private static string SerializeToJson(object value) =>
        value is JsonElement element ? element.GetRawText() : JsonSerializer.Serialize(value);
}
