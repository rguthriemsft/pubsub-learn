using System.Text.Json;
using System.Text.Json.Serialization;

namespace FileOperationsApi.Models.Responses;

/// <summary>
/// Response model for GET /api/jobs/{id}/status (spec §4.1).
/// Excludes internal fields: Source, Parameters, CorrelationId.
/// Terminal-state fields (completedAt, failedAt, result, error) are
/// conditionally included via <see cref="JsonIgnoreCondition.WhenWritingNull"/>.
/// </summary>
public sealed record JobStatusResponse
{
    /// <summary>GUID v4, lowercase dashed format.</summary>
    public required string JobId { get; init; }

    /// <summary>Operation type: move, create, upload, or delete.</summary>
    public required string JobType { get; init; }

    /// <summary>Current lifecycle state: Submitted, Processing, Completed, or Failed.</summary>
    public required string State { get; init; }

    /// <summary>When the job was created (ISO 8601 UTC).</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the job was last updated (ISO 8601 UTC).</summary>
    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>When the job completed successfully. Present only for Completed state.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? CompletedAt { get; init; }

    /// <summary>When the job failed. Present only for Failed state.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? FailedAt { get; init; }

    /// <summary>Operation-specific result data. Present only for Completed state.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Result { get; init; }

    /// <summary>Structured error details. Present only for Failed state.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Error { get; init; }
}
