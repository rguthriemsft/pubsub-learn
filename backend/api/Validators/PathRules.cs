namespace FileOperationsApi.Validators;

/// <summary>
/// Shared validation constants for file path fields (spec §7.1).
/// Used by all request validators for consistent path validation.
/// </summary>
public static class PathRules
{
    /// <summary>Maximum allowed path length in characters.</summary>
    public const int MaxLength = 1024;

    /// <summary>Regex pattern matching only allowed path characters: alphanumeric, /, -, _, ., and spaces.</summary>
    public const string AllowedCharsPattern = @"^[a-zA-Z0-9/\-_. ]+$";

    /// <summary>Regex pattern detecting path traversal sequences (..).</summary>
    public const string TraversalPattern = @"\.\.";

    /// <summary>Regex pattern requiring a leading forward slash.</summary>
    public const string LeadingSlashPattern = @"^/";

    /// <summary>Regex pattern detecting a trailing forward slash.</summary>
    public const string TrailingSlashPattern = @"/$";

    /// <summary>
    /// OS-reserved file names that must not appear as path segments (case-insensitive).
    /// </summary>
    public static readonly string[] ReservedNames =
    [
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    ];
}
