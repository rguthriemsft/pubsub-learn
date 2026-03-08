using System.Text.Json;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using StackExchange.Redis;

namespace PortalJobSystem.JobsService.UnitTests;

public sealed class JobRecordMappingTests
{
    [Fact]
    public void MapToJobRecord_AllFields_MapsCorrectly()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var createdAt = DateTimeOffset.UtcNow.AddMinutes(-10);
        var updatedAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        var completedAt = DateTimeOffset.UtcNow;
        var parameters = JsonSerializer.Serialize(new { source = "/a", destination = "/b" });
        var result = JsonSerializer.Serialize(new { url = "https://example.com" });

        var entries = new HashEntry[]
        {
            new("jobId", jobId.ToString()),
            new("jobType", "move"),
            new("state", "Completed"),
            new("parameters", parameters),
            new("correlationId", correlationId.ToString()),
            new("createdAt", createdAt.ToString("O")),
            new("updatedAt", updatedAt.ToString("O")),
            new("completedAt", completedAt.ToString("O")),
            new("result", result)
        };

        var record = RedisJobRepository.MapToJobRecord(entries);

        Assert.Equal(jobId, record.JobId);
        Assert.Equal("move", record.JobType);
        Assert.Equal(JobState.Completed, record.State);
        Assert.Equal(correlationId, record.CorrelationId);
        Assert.Equal(createdAt, record.CreatedAt);
        Assert.Equal(updatedAt, record.UpdatedAt);
        Assert.Equal(completedAt, record.CompletedAt);
        Assert.NotNull(record.Result);
        Assert.Null(record.FailedAt);
        Assert.Null(record.Error);
        Assert.Equal("redis", record.Source);
    }

    [Fact]
    public void MapToJobRecord_MinimalFields_MapsCorrectly()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var parameters = JsonSerializer.Serialize(new { path = "/test" });

        var entries = new HashEntry[]
        {
            new("jobId", jobId.ToString()),
            new("jobType", "create"),
            new("state", "Submitted"),
            new("parameters", parameters),
            new("correlationId", correlationId.ToString()),
            new("createdAt", now.ToString("O")),
            new("updatedAt", now.ToString("O"))
        };

        var record = RedisJobRepository.MapToJobRecord(entries);

        Assert.Equal(jobId, record.JobId);
        Assert.Equal(JobState.Submitted, record.State);
        Assert.Null(record.CompletedAt);
        Assert.Null(record.FailedAt);
        Assert.Null(record.Result);
        Assert.Null(record.Error);
    }

    [Fact]
    public void MapToJobRecord_FailedJob_MapsErrorFields()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var parameters = JsonSerializer.Serialize(new { path = "/x" });
        var error = JsonSerializer.Serialize(new { message = "File not found", code = 404 });

        var entries = new HashEntry[]
        {
            new("jobId", jobId.ToString()),
            new("jobType", "delete"),
            new("state", "Failed"),
            new("parameters", parameters),
            new("correlationId", correlationId.ToString()),
            new("createdAt", now.ToString("O")),
            new("updatedAt", now.ToString("O")),
            new("failedAt", now.ToString("O")),
            new("error", error)
        };

        var record = RedisJobRepository.MapToJobRecord(entries);

        Assert.Equal(JobState.Failed, record.State);
        Assert.NotNull(record.FailedAt);
        Assert.NotNull(record.Error);
        Assert.Null(record.CompletedAt);
        Assert.Null(record.Result);
    }

    [Fact]
    public void MapToJobRecord_ParametersJson_IsDeserializable()
    {
        var jobId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var parameters = JsonSerializer.Serialize(new { source = "/files/doc.pdf", size = 42 });

        var entries = new HashEntry[]
        {
            new("jobId", jobId.ToString()),
            new("jobType", "upload"),
            new("state", "Submitted"),
            new("parameters", parameters),
            new("correlationId", Guid.NewGuid().ToString()),
            new("createdAt", now.ToString("O")),
            new("updatedAt", now.ToString("O"))
        };

        var record = RedisJobRepository.MapToJobRecord(entries);

        Assert.Equal("/files/doc.pdf", record.Parameters.GetProperty("source").GetString());
        Assert.Equal(42, record.Parameters.GetProperty("size").GetInt32());
    }
}
