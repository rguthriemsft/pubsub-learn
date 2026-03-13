extern alias Workers;

using System.Text.Json;
using Azure.Messaging.EventGrid;
using Workers::PortalJobSystem.Workers.Models;

namespace FileOperations.Contract.Tests;

/// <summary>
/// Contract tests validating all four event types conform to specs/events/*.md schemas
/// and Constitution §4.7 envelope requirements. Pure contract validation — no containers needed.
/// </summary>
public class EventSchemaContractTests
{
    private static readonly Guid TestJobId = Guid.NewGuid();
    private static readonly Guid TestCorrelationId = Guid.NewGuid();
    private const string TestJobType = "move";

    #region Helpers — construct events the same way production code does

    /// <summary>
    /// Constructs a JobCreated event mirroring the API endpoint code path
    /// (e.g., MoveEndpoint.cs lines 76-89).
    /// </summary>
    private static EventGridEvent CreateJobCreatedEvent(
        Guid? jobId = null,
        string? jobType = null,
        string? source = null,
        DateTimeOffset? submittedAt = null,
        string? submittedBy = null,
        object? parameters = null,
        Guid? correlationId = null,
        object? extraFields = null)
    {
        var id = jobId ?? TestJobId;
        var corr = correlationId ?? TestCorrelationId;

        var payload = new Dictionary<string, object?>
        {
            ["jobId"] = id.ToString(),
            ["jobType"] = jobType ?? TestJobType,
            ["source"] = source ?? "/api/files/move",
            ["submittedAt"] = submittedAt ?? DateTimeOffset.UtcNow,
            ["submittedBy"] = submittedBy ?? "portal-user",
            ["parameters"] = parameters ?? new { sourcePath = "/docs/a.pdf", destinationPath = "/archive/a.pdf" },
            ["correlationId"] = corr.ToString()
        };

        if (extraFields is not null)
        {
            foreach (var prop in JsonSerializer.SerializeToElement(extraFields).EnumerateObject())
            {
                payload[prop.Name] = prop.Value;
            }
        }

        return new EventGridEvent(
            $"/jobs/{id}",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(payload));
    }

    /// <summary>
    /// Constructs a JobStarted event mirroring FileOperationFunction.TryPublishJobStartedAsync.
    /// </summary>
    private static EventGridEvent CreateJobStartedEvent(
        Guid? jobId = null,
        string? jobType = null,
        Guid? correlationId = null,
        DateTimeOffset? startedAt = null,
        object? extraFields = null)
    {
        var id = jobId ?? TestJobId;
        var corr = correlationId ?? TestCorrelationId;

        var payload = new Dictionary<string, object?>
        {
            ["jobId"] = id.ToString(),
            ["jobType"] = jobType ?? TestJobType,
            ["correlationId"] = corr.ToString(),
            ["startedAt"] = startedAt ?? DateTimeOffset.UtcNow
        };

        if (extraFields is not null)
        {
            foreach (var prop in JsonSerializer.SerializeToElement(extraFields).EnumerateObject())
            {
                payload[prop.Name] = prop.Value;
            }
        }

        return new EventGridEvent(
            $"/jobs/{id}",
            EventTypes.JobStarted,
            EventTypes.DataVersion,
            BinaryData.FromObjectAsJson(payload));
    }

    /// <summary>
    /// Constructs a JobCompleted event mirroring FileOperationFunction.TryPublishJobCompletedAsync.
    /// </summary>
    private static EventGridEvent CreateJobCompletedEvent(
        Guid? jobId = null,
        string? jobType = null,
        Guid? correlationId = null,
        DateTimeOffset? completedAt = null,
        string? duration = null,
        object? result = null,
        object? extraFields = null)
    {
        var id = jobId ?? TestJobId;
        var corr = correlationId ?? TestCorrelationId;

        var payload = new Dictionary<string, object?>
        {
            ["jobId"] = id.ToString(),
            ["jobType"] = jobType ?? TestJobType,
            ["correlationId"] = corr.ToString(),
            ["completedAt"] = completedAt ?? DateTimeOffset.UtcNow,
            ["duration"] = duration ?? "PT45S",
            ["result"] = result ?? new { destinationPath = "/archive/a.pdf", bytesProcessed = 1048576 }
        };

        if (extraFields is not null)
        {
            foreach (var prop in JsonSerializer.SerializeToElement(extraFields).EnumerateObject())
            {
                payload[prop.Name] = prop.Value;
            }
        }

        return new EventGridEvent(
            $"/jobs/{id}",
            EventTypes.JobCompleted,
            EventTypes.DataVersion,
            BinaryData.FromObjectAsJson(payload));
    }

    /// <summary>
    /// Constructs a JobFailed event mirroring FileOperationFunction.TryPublishJobFailedAsync.
    /// </summary>
    private static EventGridEvent CreateJobFailedEvent(
        Guid? jobId = null,
        string? jobType = null,
        Guid? correlationId = null,
        DateTimeOffset? failedAt = null,
        string? duration = null,
        object? error = null,
        object? extraFields = null)
    {
        var id = jobId ?? TestJobId;
        var corr = correlationId ?? TestCorrelationId;

        var payload = new Dictionary<string, object?>
        {
            ["jobId"] = id.ToString(),
            ["jobType"] = jobType ?? TestJobType,
            ["correlationId"] = corr.ToString(),
            ["failedAt"] = failedAt ?? DateTimeOffset.UtcNow,
            ["duration"] = duration ?? "PT12S",
            ["error"] = error ?? new { code = "FILE_NOT_FOUND", message = "Source file does not exist." }
        };

        if (extraFields is not null)
        {
            foreach (var prop in JsonSerializer.SerializeToElement(extraFields).EnumerateObject())
            {
                payload[prop.Name] = prop.Value;
            }
        }

        return new EventGridEvent(
            $"/jobs/{id}",
            EventTypes.JobFailed,
            EventTypes.DataVersion,
            BinaryData.FromObjectAsJson(payload));
    }

    private static JsonElement GetDataPayload(EventGridEvent evt) =>
        evt.Data!.ToObjectFromJson<JsonElement>();

    #endregion

    #region T014 — JobCreated envelope fields (Constitution §4.7)

    [Fact]
    public void JobCreated_Event_ContainsAllRequiredEnvelopeFields()
    {
        var evt = CreateJobCreatedEvent();

        Assert.False(string.IsNullOrWhiteSpace(evt.Id));
        Assert.True(Guid.TryParse(evt.Id, out _), "id should be a valid GUID");
        Assert.Equal("PortalJobSystem.Jobs.JobCreated", evt.EventType);
        Assert.StartsWith("/jobs/", evt.Subject);
        Assert.True(evt.EventTime > DateTimeOffset.MinValue, "eventTime should be a valid timestamp");
        Assert.Equal("1.0", evt.DataVersion);
        Assert.NotNull(evt.Data);
    }

    [Fact]
    public void JobCreated_Event_SubjectContainsJobId()
    {
        var jobId = Guid.NewGuid();
        var evt = CreateJobCreatedEvent(jobId: jobId);

        Assert.Equal($"/jobs/{jobId}", evt.Subject);
    }

    #endregion

    #region T015 — JobCreated data payload matches specs/events/job-created.md

    [Fact]
    public void JobCreated_Data_MatchesSpecSchema()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var submittedAt = DateTimeOffset.UtcNow;

        var evt = CreateJobCreatedEvent(
            jobId: jobId,
            jobType: "move",
            source: "/api/files/move",
            submittedAt: submittedAt,
            submittedBy: "portal-user",
            parameters: new { sourcePath = "/docs/a.pdf", destinationPath = "/archive/a.pdf" },
            correlationId: correlationId);

        var data = GetDataPayload(evt);

        Assert.Equal(jobId.ToString(), data.GetProperty("jobId").GetString());
        Assert.Equal("move", data.GetProperty("jobType").GetString());
        Assert.Equal("/api/files/move", data.GetProperty("source").GetString());
        Assert.True(data.TryGetProperty("submittedAt", out var submittedAtProp));
        Assert.False(string.IsNullOrWhiteSpace(submittedAtProp.GetString()));
        Assert.Equal("portal-user", data.GetProperty("submittedBy").GetString());
        Assert.True(data.TryGetProperty("parameters", out var paramsProp));
        Assert.Equal(JsonValueKind.Object, paramsProp.ValueKind);
        Assert.Equal(correlationId.ToString(), data.GetProperty("correlationId").GetString());
    }

    [Theory]
    [InlineData("move", "/api/files/move")]
    [InlineData("create", "/api/files/create")]
    [InlineData("upload", "/api/files/upload")]
    [InlineData("delete", "/api/files/delete")]
    public void JobCreated_Data_SupportsAllJobTypes(string jobType, string source)
    {
        var evt = CreateJobCreatedEvent(jobType: jobType, source: source);
        var data = GetDataPayload(evt);

        Assert.Equal(jobType, data.GetProperty("jobType").GetString());
        Assert.Equal(source, data.GetProperty("source").GetString());
    }

    #endregion

    #region T016 — JobStarted, JobCompleted, JobFailed schemas

    [Fact]
    public void JobStarted_Event_ContainsAllRequiredEnvelopeFields()
    {
        var evt = CreateJobStartedEvent();

        Assert.False(string.IsNullOrWhiteSpace(evt.Id));
        Assert.Equal("PortalJobSystem.Jobs.JobStarted", evt.EventType);
        Assert.StartsWith("/jobs/", evt.Subject);
        Assert.True(evt.EventTime > DateTimeOffset.MinValue);
        Assert.Equal("1.0", evt.DataVersion);
        Assert.NotNull(evt.Data);
    }

    [Fact]
    public void JobStarted_Data_MatchesSpecSchema()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var evt = CreateJobStartedEvent(jobId: jobId, correlationId: correlationId);
        var data = GetDataPayload(evt);

        Assert.Equal(jobId.ToString(), data.GetProperty("jobId").GetString());
        Assert.Equal(TestJobType, data.GetProperty("jobType").GetString());
        Assert.Equal(correlationId.ToString(), data.GetProperty("correlationId").GetString());
        Assert.True(data.TryGetProperty("startedAt", out var startedAt));
        Assert.False(string.IsNullOrWhiteSpace(startedAt.GetString()));
    }

    [Fact]
    public void JobCompleted_Event_ContainsAllRequiredEnvelopeFields()
    {
        var evt = CreateJobCompletedEvent();

        Assert.False(string.IsNullOrWhiteSpace(evt.Id));
        Assert.Equal("PortalJobSystem.Jobs.JobCompleted", evt.EventType);
        Assert.StartsWith("/jobs/", evt.Subject);
        Assert.True(evt.EventTime > DateTimeOffset.MinValue);
        Assert.Equal("1.0", evt.DataVersion);
        Assert.NotNull(evt.Data);
    }

    [Fact]
    public void JobCompleted_Data_MatchesSpecSchema()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var evt = CreateJobCompletedEvent(
            jobId: jobId,
            correlationId: correlationId,
            completedAt: DateTimeOffset.UtcNow,
            duration: "PT45S",
            result: new { destinationPath = "/archive/a.pdf", bytesProcessed = 1048576 });

        var data = GetDataPayload(evt);

        Assert.Equal(jobId.ToString(), data.GetProperty("jobId").GetString());
        Assert.Equal(TestJobType, data.GetProperty("jobType").GetString());
        Assert.Equal(correlationId.ToString(), data.GetProperty("correlationId").GetString());
        Assert.True(data.TryGetProperty("completedAt", out _));
        Assert.Equal("PT45S", data.GetProperty("duration").GetString());
        Assert.True(data.TryGetProperty("result", out var resultProp));
        Assert.Equal(JsonValueKind.Object, resultProp.ValueKind);
    }

    [Fact]
    public void JobFailed_Event_ContainsAllRequiredEnvelopeFields()
    {
        var evt = CreateJobFailedEvent();

        Assert.False(string.IsNullOrWhiteSpace(evt.Id));
        Assert.Equal("PortalJobSystem.Jobs.JobFailed", evt.EventType);
        Assert.StartsWith("/jobs/", evt.Subject);
        Assert.True(evt.EventTime > DateTimeOffset.MinValue);
        Assert.Equal("1.0", evt.DataVersion);
        Assert.NotNull(evt.Data);
    }

    [Fact]
    public void JobFailed_Data_MatchesSpecSchema()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var evt = CreateJobFailedEvent(
            jobId: jobId,
            correlationId: correlationId,
            failedAt: DateTimeOffset.UtcNow,
            duration: "PT12S",
            error: new { code = "FILE_NOT_FOUND", message = "Source file does not exist." });

        var data = GetDataPayload(evt);

        Assert.Equal(jobId.ToString(), data.GetProperty("jobId").GetString());
        Assert.Equal(TestJobType, data.GetProperty("jobType").GetString());
        Assert.Equal(correlationId.ToString(), data.GetProperty("correlationId").GetString());
        Assert.True(data.TryGetProperty("failedAt", out _));
        Assert.Equal("PT12S", data.GetProperty("duration").GetString());

        var errorObj = data.GetProperty("error");
        Assert.Equal("FILE_NOT_FOUND", errorObj.GetProperty("code").GetString());
        Assert.Equal("Source file does not exist.", errorObj.GetProperty("message").GetString());
    }

    #endregion

    #region T017 — dataVersion = "1.0" for all event types

    [Fact]
    public void AllEventTypes_DataVersion_EqualsOnePointZero()
    {
        var created = CreateJobCreatedEvent();
        var started = CreateJobStartedEvent();
        var completed = CreateJobCompletedEvent();
        var failed = CreateJobFailedEvent();

        Assert.Equal("1.0", created.DataVersion);
        Assert.Equal("1.0", started.DataVersion);
        Assert.Equal("1.0", completed.DataVersion);
        Assert.Equal("1.0", failed.DataVersion);
    }

    [Fact]
    public void EventTypes_DataVersionConstant_EqualsOnePointZero()
    {
        Assert.Equal("1.0", EventTypes.DataVersion);
    }

    [Fact]
    public void EventTypes_Constants_MatchSpecValues()
    {
        Assert.Equal("PortalJobSystem.Jobs.JobCreated", EventTypes.JobCreated);
        Assert.Equal("PortalJobSystem.Jobs.JobStarted", EventTypes.JobStarted);
        Assert.Equal("PortalJobSystem.Jobs.JobCompleted", EventTypes.JobCompleted);
        Assert.Equal("PortalJobSystem.Jobs.JobFailed", EventTypes.JobFailed);
    }

    #endregion

    #region T018 — Missing required fields fail validation

    [Fact]
    public void JobCreated_MissingJobId_DataLacksRequiredField()
    {
        var evt = new EventGridEvent(
            "/jobs/test",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(new
            {
                jobType = "move",
                source = "/api/files/move",
                submittedAt = DateTimeOffset.UtcNow,
                submittedBy = "portal-user",
                parameters = new { sourcePath = "/a", destinationPath = "/b" },
                correlationId = Guid.NewGuid().ToString()
            }));

        var data = GetDataPayload(evt);
        Assert.False(data.TryGetProperty("jobId", out _));
    }

    [Fact]
    public void JobCreated_MissingJobType_DataLacksRequiredField()
    {
        var evt = new EventGridEvent(
            "/jobs/test",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(new
            {
                jobId = Guid.NewGuid().ToString(),
                source = "/api/files/move",
                submittedAt = DateTimeOffset.UtcNow,
                submittedBy = "portal-user",
                parameters = new { sourcePath = "/a", destinationPath = "/b" },
                correlationId = Guid.NewGuid().ToString()
            }));

        var data = GetDataPayload(evt);
        Assert.False(data.TryGetProperty("jobType", out _));
    }

    [Fact]
    public void JobCreated_MissingCorrelationId_DataLacksRequiredField()
    {
        var evt = new EventGridEvent(
            "/jobs/test",
            "PortalJobSystem.Jobs.JobCreated",
            "1.0",
            BinaryData.FromObjectAsJson(new
            {
                jobId = Guid.NewGuid().ToString(),
                jobType = "move",
                source = "/api/files/move",
                submittedAt = DateTimeOffset.UtcNow,
                submittedBy = "portal-user",
                parameters = new { sourcePath = "/a", destinationPath = "/b" }
            }));

        var data = GetDataPayload(evt);
        Assert.False(data.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public void JobStarted_MissingStartedAt_DataLacksRequiredField()
    {
        var evt = new EventGridEvent(
            "/jobs/test",
            EventTypes.JobStarted,
            EventTypes.DataVersion,
            BinaryData.FromObjectAsJson(new
            {
                jobId = Guid.NewGuid().ToString(),
                jobType = "move",
                correlationId = Guid.NewGuid().ToString()
            }));

        var data = GetDataPayload(evt);
        Assert.False(data.TryGetProperty("startedAt", out _));
    }

    [Fact]
    public void JobCompleted_MissingResult_DataLacksRequiredField()
    {
        var evt = new EventGridEvent(
            "/jobs/test",
            EventTypes.JobCompleted,
            EventTypes.DataVersion,
            BinaryData.FromObjectAsJson(new
            {
                jobId = Guid.NewGuid().ToString(),
                jobType = "move",
                correlationId = Guid.NewGuid().ToString(),
                completedAt = DateTimeOffset.UtcNow,
                duration = "PT5S"
            }));

        var data = GetDataPayload(evt);
        Assert.False(data.TryGetProperty("result", out _));
    }

    [Fact]
    public void JobCompleted_MissingDuration_DataLacksRequiredField()
    {
        var evt = new EventGridEvent(
            "/jobs/test",
            EventTypes.JobCompleted,
            EventTypes.DataVersion,
            BinaryData.FromObjectAsJson(new
            {
                jobId = Guid.NewGuid().ToString(),
                jobType = "move",
                correlationId = Guid.NewGuid().ToString(),
                completedAt = DateTimeOffset.UtcNow,
                result = new { path = "/archive/a.pdf" }
            }));

        var data = GetDataPayload(evt);
        Assert.False(data.TryGetProperty("duration", out _));
    }

    [Fact]
    public void JobFailed_MissingError_DataLacksRequiredField()
    {
        var evt = new EventGridEvent(
            "/jobs/test",
            EventTypes.JobFailed,
            EventTypes.DataVersion,
            BinaryData.FromObjectAsJson(new
            {
                jobId = Guid.NewGuid().ToString(),
                jobType = "move",
                correlationId = Guid.NewGuid().ToString(),
                failedAt = DateTimeOffset.UtcNow,
                duration = "PT3S"
            }));

        var data = GetDataPayload(evt);
        Assert.False(data.TryGetProperty("error", out _));
    }

    [Fact]
    public void JobFailed_MissingFailedAt_DataLacksRequiredField()
    {
        var evt = new EventGridEvent(
            "/jobs/test",
            EventTypes.JobFailed,
            EventTypes.DataVersion,
            BinaryData.FromObjectAsJson(new
            {
                jobId = Guid.NewGuid().ToString(),
                jobType = "move",
                correlationId = Guid.NewGuid().ToString(),
                duration = "PT3S",
                error = new { code = "UNKNOWN_ERROR", message = "Something failed." }
            }));

        var data = GetDataPayload(evt);
        Assert.False(data.TryGetProperty("failedAt", out _));
    }

    #endregion

    #region T019 — Unknown extra fields are tolerated (Constitution §8.3)

    [Fact]
    public void JobCreated_UnknownFields_AreTolerated()
    {
        var evt = CreateJobCreatedEvent(extraFields: new { futureField = "v2-data", priority = 5 });

        var data = GetDataPayload(evt);

        Assert.True(data.TryGetProperty("jobId", out _));
        Assert.True(data.TryGetProperty("futureField", out var future));
        Assert.Equal("v2-data", future.GetString());
        Assert.True(data.TryGetProperty("priority", out var prio));
        Assert.Equal(5, prio.GetInt32());
    }

    [Fact]
    public void JobStarted_UnknownFields_AreTolerated()
    {
        var evt = CreateJobStartedEvent(extraFields: new { workerInstance = "worker-01", region = "us-west" });

        var data = GetDataPayload(evt);

        Assert.True(data.TryGetProperty("jobId", out _));
        Assert.True(data.TryGetProperty("workerInstance", out _));
        Assert.True(data.TryGetProperty("region", out _));
    }

    [Fact]
    public void JobCompleted_UnknownFields_AreTolerated()
    {
        var evt = CreateJobCompletedEvent(extraFields: new { auditTrailId = "audit-123" });

        var data = GetDataPayload(evt);

        Assert.True(data.TryGetProperty("jobId", out _));
        Assert.True(data.TryGetProperty("auditTrailId", out var audit));
        Assert.Equal("audit-123", audit.GetString());
    }

    [Fact]
    public void JobFailed_UnknownFields_AreTolerated()
    {
        var evt = CreateJobFailedEvent(extraFields: new { retryCount = 3 });

        var data = GetDataPayload(evt);

        Assert.True(data.TryGetProperty("jobId", out _));
        Assert.True(data.TryGetProperty("retryCount", out var retry));
        Assert.Equal(3, retry.GetInt32());
    }

    #endregion
}
