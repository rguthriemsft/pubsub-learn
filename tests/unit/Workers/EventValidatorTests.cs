using System.Text.Json;
using Azure.Messaging.EventGrid;
using PortalJobSystem.Workers.Pipeline;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class EventValidatorTests
{
    private readonly EventValidator _sut = new();

    private static EventGridEvent CreateEvent(
        string eventType = "PortalJobSystem.Jobs.JobCreated",
        string dataVersion = "1.0",
        object? data = null)
    {
        data ??= new
        {
            jobId = Guid.NewGuid().ToString(),
            jobType = "move",
            correlationId = Guid.NewGuid().ToString(),
            parameters = new { sourcePath = "/a/b.txt", destinationPath = "/c/d.txt" }
        };

        return new EventGridEvent("/jobs/test", eventType, dataVersion, BinaryData.FromObjectAsJson(data));
    }

    [Fact]
    public void Validate_ValidEvent_ReturnsSuccessWithParsedFields()
    {
        var jobId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var evt = CreateEvent(data: new
        {
            jobId = jobId.ToString(),
            jobType = "move",
            correlationId = correlationId.ToString(),
            parameters = new { sourcePath = "/a", destinationPath = "/b" }
        });

        var result = _sut.Validate(evt);

        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.Equal(jobId, result.JobId);
        Assert.Equal("move", result.JobType);
        Assert.Equal(correlationId, result.CorrelationId);
    }

    [Theory]
    [InlineData("move")]
    [InlineData("create")]
    [InlineData("upload")]
    [InlineData("delete")]
    public void Validate_AllSupportedJobTypes_ReturnsSuccess(string jobType)
    {
        var evt = CreateEvent(data: new
        {
            jobId = Guid.NewGuid().ToString(),
            jobType,
            correlationId = Guid.NewGuid().ToString(),
            parameters = new { }
        });

        var result = _sut.Validate(evt);

        Assert.True(result.IsValid);
        Assert.Equal(jobType, result.JobType);
    }

    [Fact]
    public void Validate_MissingJobId_ReturnsFailure()
    {
        var evt = CreateEvent(data: new
        {
            jobType = "move",
            correlationId = Guid.NewGuid().ToString(),
            parameters = new { }
        });

        var result = _sut.Validate(evt);

        Assert.False(result.IsValid);
        Assert.Contains("jobId", result.Error!);
    }

    [Fact]
    public void Validate_EmptyGuidJobId_ReturnsFailure()
    {
        var evt = CreateEvent(data: new
        {
            jobId = Guid.Empty.ToString(),
            jobType = "move",
            correlationId = Guid.NewGuid().ToString(),
            parameters = new { }
        });

        var result = _sut.Validate(evt);

        Assert.False(result.IsValid);
        Assert.Contains("jobId", result.Error!);
    }

    [Theory]
    [InlineData("rename")]
    [InlineData("copy")]
    [InlineData("archive")]
    public void Validate_UnknownJobType_ReturnsFailure(string jobType)
    {
        var evt = CreateEvent(data: new
        {
            jobId = Guid.NewGuid().ToString(),
            jobType,
            correlationId = Guid.NewGuid().ToString(),
            parameters = new { }
        });

        var result = _sut.Validate(evt);

        Assert.False(result.IsValid);
        Assert.Contains("jobType", result.Error!);
    }

    [Fact]
    public void Validate_MissingJobType_ReturnsFailure()
    {
        var evt = CreateEvent(data: new
        {
            jobId = Guid.NewGuid().ToString(),
            correlationId = Guid.NewGuid().ToString(),
            parameters = new { }
        });

        var result = _sut.Validate(evt);

        Assert.False(result.IsValid);
        Assert.Contains("jobType", result.Error!);
    }

    [Fact]
    public void Validate_WrongEventType_ReturnsFailure()
    {
        var evt = CreateEvent(eventType: "SomeOther.EventType");

        var result = _sut.Validate(evt);

        Assert.False(result.IsValid);
        Assert.Contains("eventType", result.Error!);
    }

    [Fact]
    public void Validate_MissingParameters_ReturnsFailure()
    {
        var evt = CreateEvent(data: new
        {
            jobId = Guid.NewGuid().ToString(),
            jobType = "move",
            correlationId = Guid.NewGuid().ToString()
        });

        var result = _sut.Validate(evt);

        Assert.False(result.IsValid);
        Assert.Contains("parameters", result.Error!);
    }

    [Fact]
    public void Validate_InvalidDataVersion_ReturnsFailure()
    {
        var evt = CreateEvent(dataVersion: "2.0");

        var result = _sut.Validate(evt);

        Assert.False(result.IsValid);
        Assert.Contains("dataVersion", result.Error!);
    }

    [Fact]
    public void Validate_MissingCorrelationId_ReturnsFailure()
    {
        var evt = CreateEvent(data: new
        {
            jobId = Guid.NewGuid().ToString(),
            jobType = "move",
            parameters = new { }
        });

        var result = _sut.Validate(evt);

        Assert.False(result.IsValid);
        Assert.Contains("correlationId", result.Error!);
    }

    [Fact]
    public void Validate_NullEvent_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _sut.Validate(null!));
    }

    [Fact]
    public void Validate_ValidEvent_ParsesParametersElement()
    {
        var evt = CreateEvent(data: new
        {
            jobId = Guid.NewGuid().ToString(),
            jobType = "move",
            correlationId = Guid.NewGuid().ToString(),
            parameters = new { sourcePath = "/docs/readme.md", destinationPath = "/archive/readme.md" }
        });

        var result = _sut.Validate(evt);

        Assert.True(result.IsValid);
        Assert.Equal("/docs/readme.md", result.Parameters.GetProperty("sourcePath").GetString());
    }
}
