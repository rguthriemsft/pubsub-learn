using Azure.Messaging.EventGrid;

namespace PortalJobSystem.Workers.IntegrationTests.Builders;

/// <summary>
/// Builds <see cref="Azure.Messaging.EventGrid.EventGridEvent"/> instances for Worker
/// integration tests. Provides factory methods for valid JobCreated events, events with
/// missing fields, wrong event types, invalid data versions, and malformed JSON payloads.
/// </summary>
public static class TestEventBuilder
{
    private const string JobCreatedEventType = "PortalJobSystem.Jobs.JobCreated";
    private const string CurrentDataVersion = "1.0";

    public static EventGridEvent CreateValidJobCreatedEvent(
        Guid jobId, string jobType, Guid correlationId, object? parameters = null)
    {
        var data = new
        {
            jobId,
            jobType,
            correlationId,
            parameters = parameters ?? new { }
        };

        return new EventGridEvent(
            $"/jobs/{jobId}",
            JobCreatedEventType,
            CurrentDataVersion,
            BinaryData.FromObjectAsJson(data));
    }

    public static EventGridEvent CreateJobCreatedEventMissingField(string fieldName)
    {
        var data = new Dictionary<string, object>
        {
            ["jobId"] = Guid.NewGuid(),
            ["jobType"] = "move",
            ["correlationId"] = Guid.NewGuid(),
            ["parameters"] = new { }
        };

        data.Remove(fieldName);

        return new EventGridEvent(
            "/jobs/test",
            JobCreatedEventType,
            CurrentDataVersion,
            BinaryData.FromObjectAsJson(data));
    }

    public static EventGridEvent CreateEventWithWrongType()
    {
        var data = new
        {
            jobId = Guid.NewGuid(),
            jobType = "move",
            correlationId = Guid.NewGuid(),
            parameters = new { }
        };

        return new EventGridEvent(
            "/jobs/test",
            "PortalJobSystem.Jobs.UnknownEvent",
            CurrentDataVersion,
            BinaryData.FromObjectAsJson(data));
    }

    public static EventGridEvent CreateEventWithInvalidVersion()
    {
        var data = new
        {
            jobId = Guid.NewGuid(),
            jobType = "move",
            correlationId = Guid.NewGuid(),
            parameters = new { }
        };

        return new EventGridEvent(
            "/jobs/test",
            JobCreatedEventType,
            "99.0",
            BinaryData.FromObjectAsJson(data));
    }

    public static EventGridEvent CreateMalformedPayload()
    {
        return new EventGridEvent(
            "/jobs/malformed",
            JobCreatedEventType,
            CurrentDataVersion,
            BinaryData.FromString("not-valid-json{{{"));
    }
}
