namespace PortalJobSystem.Workers.Models;

/// <summary>
/// Structured error model for failed file operations.
/// Conforms to the JobFailed event schema (spec §9.1).
/// </summary>
/// <param name="Code">Machine-readable error code from <see cref="ErrorCodes"/>.</param>
/// <param name="Message">Human-readable description; must not contain stack traces.</param>
/// <param name="Category">Error classification for downstream consumers.</param>
/// <param name="Retryable">Whether the caller may retry the same operation.</param>
/// <param name="Details">Technical context for diagnostics; must not be shown to end users.</param>
public sealed record OperationError(
    string Code,
    string Message,
    string Category,
    bool Retryable,
    string? Details = null);
