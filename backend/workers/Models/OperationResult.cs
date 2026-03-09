using System.Text.Json;

namespace PortalJobSystem.Workers.Models;

/// <summary>
/// Represents a successful file operation result.
/// Contains operation-specific data as a JSON payload.
/// </summary>
/// <param name="Data">Operation-specific result payload (e.g., destinationPath, bytesProcessed).</param>
public sealed record OperationResult(JsonElement Data);
