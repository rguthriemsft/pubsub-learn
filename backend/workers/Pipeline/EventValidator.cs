using System.Text.Json;
using Azure.Messaging.EventGrid;

namespace PortalJobSystem.Workers.Pipeline;

/// <summary>
/// Validates the incoming Event Grid event envelope and data payload (spec §6.1 step 2).
/// Returns a validation result indicating success or a description of the failure.
/// </summary>
public sealed class EventValidator
{
    private const string ExpectedEventType = "PortalJobSystem.Jobs.JobCreated";
    private const string ExpectedDataVersion = "1.0";

    private static readonly HashSet<string> ValidJobTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "move", "create", "upload", "delete"
    };

    /// <summary>
    /// Validates the event envelope and data payload.
    /// </summary>
    /// <param name="eventGridEvent">The incoming Event Grid event.</param>
    /// <returns>A validation result; check <see cref="EventValidationResult.IsValid"/>.</returns>
    public EventValidationResult Validate(EventGridEvent eventGridEvent)
    {
        ArgumentNullException.ThrowIfNull(eventGridEvent);

        if (!string.Equals(eventGridEvent.EventType, ExpectedEventType, StringComparison.Ordinal))
        {
            return EventValidationResult.Failure(
                $"Unexpected eventType '{eventGridEvent.EventType}', expected '{ExpectedEventType}'");
        }

        if (!string.Equals(eventGridEvent.DataVersion, ExpectedDataVersion, StringComparison.Ordinal))
        {
            return EventValidationResult.Failure(
                $"Unexpected dataVersion '{eventGridEvent.DataVersion}', expected '{ExpectedDataVersion}'");
        }

        JsonElement data;
        try
        {
            data = eventGridEvent.Data.ToObjectFromJson<JsonElement>();
        }
        catch (JsonException)
        {
            return EventValidationResult.Failure("Event data is not valid JSON");
        }

        // Validate jobId
        if (!data.TryGetProperty("jobId", out var jobIdElement)
            || jobIdElement.ValueKind == JsonValueKind.Null
            || !Guid.TryParse(jobIdElement.GetString(), out var jobId)
            || jobId == Guid.Empty)
        {
            return EventValidationResult.Failure("Missing or invalid jobId");
        }

        // Validate jobType
        if (!data.TryGetProperty("jobType", out var jobTypeElement)
            || jobTypeElement.ValueKind == JsonValueKind.Null
            || string.IsNullOrWhiteSpace(jobTypeElement.GetString())
            || !ValidJobTypes.Contains(jobTypeElement.GetString()!))
        {
            var rawJobType = data.TryGetProperty("jobType", out var jt) ? jt.GetString() : null;
            return EventValidationResult.Failure(
                $"Missing or unsupported jobType '{rawJobType}'");
        }

        // Validate correlationId
        if (!data.TryGetProperty("correlationId", out var correlationIdElement)
            || correlationIdElement.ValueKind == JsonValueKind.Null
            || !Guid.TryParse(correlationIdElement.GetString(), out var correlationId)
            || correlationId == Guid.Empty)
        {
            return EventValidationResult.Failure("Missing or invalid correlationId");
        }

        // Validate parameters
        if (!data.TryGetProperty("parameters", out var parametersElement)
            || parametersElement.ValueKind == JsonValueKind.Null)
        {
            return EventValidationResult.Failure("Missing or null parameters");
        }

        return EventValidationResult.Success(jobId, jobTypeElement.GetString()!, correlationId, parametersElement);
    }
}

/// <summary>
/// Result of event validation containing parsed data on success.
/// </summary>
public sealed record EventValidationResult
{
    /// <summary>Whether the event passed validation.</summary>
    public bool IsValid { get; private init; }

    /// <summary>Validation error description; null when valid.</summary>
    public string? Error { get; private init; }

    /// <summary>The parsed job ID from the event data.</summary>
    public Guid JobId { get; private init; }

    /// <summary>The parsed job type from the event data.</summary>
    public string JobType { get; private init; } = string.Empty;

    /// <summary>The parsed correlation ID from the event data.</summary>
    public Guid CorrelationId { get; private init; }

    /// <summary>The parsed parameters element from the event data.</summary>
    public JsonElement Parameters { get; private init; }

    /// <summary>Creates a successful validation result with parsed data.</summary>
    public static EventValidationResult Success(
        Guid jobId, string jobType, Guid correlationId, JsonElement parameters) =>
        new()
        {
            IsValid = true,
            JobId = jobId,
            JobType = jobType,
            CorrelationId = correlationId,
            Parameters = parameters
        };

    /// <summary>Creates a failed validation result with an error description.</summary>
    public static EventValidationResult Failure(string error) =>
        new()
        {
            IsValid = false,
            Error = error
        };
}
