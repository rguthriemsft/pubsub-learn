using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace PortalJobSystem.Workers.Pipeline;

/// <summary>
/// Shared validation helpers for file operation path parameters (spec §14.1).
/// Paths must be non-empty and must not contain directory traversal segments.
/// </summary>
public static class PathValidator
{
    /// <summary>
    /// Extracts a path property from a JSON element and validates it.
    /// </summary>
    /// <param name="parameters">The JSON element containing the property.</param>
    /// <param name="propertyName">The name of the property to extract.</param>
    /// <param name="path">The validated path value, if successful.</param>
    /// <param name="errorMessage">A human-readable error message, if validation fails.</param>
    /// <returns><c>true</c> if the path is present and valid; otherwise <c>false</c>.</returns>
    public static bool TryGetValidPath(
        JsonElement parameters,
        string propertyName,
        [NotNullWhen(true)] out string? path,
        out string errorMessage)
    {
        path = null;

        if (!parameters.TryGetProperty(propertyName, out var element) ||
            element.ValueKind == JsonValueKind.Null)
        {
            errorMessage = $"Missing required parameter '{propertyName}'.";
            return false;
        }

        path = element.GetString();

        if (string.IsNullOrWhiteSpace(path))
        {
            errorMessage = $"Parameter '{propertyName}' must not be empty.";
            path = null;
            return false;
        }

        if (path.Contains("..", StringComparison.Ordinal))
        {
            errorMessage = $"Parameter '{propertyName}' must not contain '..' segments.";
            path = null;
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    /// <summary>
    /// Extracts a required non-empty string property from a JSON element.
    /// </summary>
    /// <param name="parameters">The JSON element containing the property.</param>
    /// <param name="propertyName">The name of the property to extract.</param>
    /// <param name="value">The extracted string value, if successful.</param>
    /// <param name="errorMessage">A human-readable error message, if validation fails.</param>
    /// <returns><c>true</c> if the property is present and non-empty; otherwise <c>false</c>.</returns>
    public static bool TryGetRequiredString(
        JsonElement parameters,
        string propertyName,
        [NotNullWhen(true)] out string? value,
        out string errorMessage)
    {
        value = null;

        if (!parameters.TryGetProperty(propertyName, out var element) ||
            element.ValueKind == JsonValueKind.Null)
        {
            errorMessage = $"Missing required parameter '{propertyName}'.";
            return false;
        }

        value = element.GetString();

        if (string.IsNullOrWhiteSpace(value))
        {
            errorMessage = $"Parameter '{propertyName}' must not be empty.";
            value = null;
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }
}
