namespace FileOperationsApi.Validators;

/// <summary>
/// Shared validation constants for blob reference fields (spec §7.3).
/// Stricter than path rules — no spaces allowed.
/// </summary>
public static class BlobReferenceRules
{
    /// <summary>Maximum allowed blob reference length in characters.</summary>
    public const int MaxLength = 1024;

    /// <summary>Regex pattern matching only allowed blob reference characters: alphanumeric, /, -, _, and dot. No spaces.</summary>
    public const string AllowedCharsPattern = @"^[a-zA-Z0-9/\-_.]+$";

    /// <summary>Regex pattern detecting path traversal sequences (..).</summary>
    public const string TraversalPattern = @"\.\.";
}
