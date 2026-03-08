using System.Text.Json;

namespace PortalJobSystem.JobsService.Models;

/// <summary>
/// Represents a job's current state, sourced from Redis or SQL fallback.
/// Callers MUST NOT expose the <see cref="Source"/> field to external API clients.
/// </summary>
public sealed record JobRecord
{
    /// <summary>The unique identifier for this job (GUID v4).</summary>
    public required Guid JobId { get; init; }

    /// <summary>The operation type: move, create, upload, or delete.</summary>
    public required string JobType { get; init; }

    /// <summary>The current lifecycle state of the job.</summary>
    public required JobState State { get; init; }

    /// <summary>Operation-specific parameters serialized as JSON.</summary>
    public required JsonElement Parameters { get; init; }

    /// <summary>Correlation ID for end-to-end tracing.</summary>
    public required Guid CorrelationId { get; init; }

    /// <summary>When the job was created.</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the job was last updated.</summary>
    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>When the job completed successfully. Null if not yet completed.</summary>
    public DateTimeOffset? CompletedAt { get; init; }

    /// <summary>When the job failed. Null if not yet failed.</summary>
    public DateTimeOffset? FailedAt { get; init; }

    /// <summary>Result data for completed jobs. Null if not completed.</summary>
    public JsonElement? Result { get; init; }

    /// <summary>Error data for failed jobs. Null if not failed.</summary>
    public JsonElement? Error { get; init; }

    /// <summary>
    /// Data source: "redis" or "sql-fallback".
    /// Internal diagnostic field — MUST NOT be exposed to API clients.
    /// </summary>
    public required string Source { get; init; }
}
