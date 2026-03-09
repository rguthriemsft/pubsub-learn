using System.Text.Json;

namespace PortalJobSystem.Workers.Models;

/// <summary>
/// Represents the outcome of a file operation — either a successful result with data
/// or a validation/processing failure with an <see cref="OperationError"/>.
/// </summary>
public sealed record OperationResult
{
    /// <summary>Whether the operation succeeded.</summary>
    public bool Success { get; }

    /// <summary>Operation-specific result payload (e.g., destinationPath, bytesProcessed). Meaningful only when <see cref="Success"/> is <c>true</c>.</summary>
    public JsonElement Data { get; }

    /// <summary>Error details; non-null only when <see cref="Success"/> is <c>false</c>.</summary>
    public OperationError? Error { get; }

    /// <summary>Creates a successful result with the given data payload.</summary>
    /// <param name="data">Operation-specific result payload.</param>
    public OperationResult(JsonElement data)
    {
        Success = true;
        Data = data;
    }

    private OperationResult(OperationError error)
    {
        Success = false;
        Error = error;
    }

    /// <summary>Creates a failure result with the given error.</summary>
    /// <param name="error">Structured error describing the failure.</param>
    public static OperationResult Failure(OperationError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new OperationResult(error);
    }
}
