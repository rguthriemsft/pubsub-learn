using System.Text.RegularExpressions;
using FluentValidation;

namespace FileOperationsApi.Validators;

/// <summary>
/// Reusable FluentValidation rules for file path fields (spec §7.1).
/// Applied via <c>SetValidator</c> or composed into request-specific validators.
/// </summary>
public static class PathValidator
{
    /// <summary>
    /// Applies all path validation rules to the specified string property.
    /// </summary>
    /// <typeparam name="T">The request type being validated.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder for a string property.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilderOptions<T, string> MustBeValidPath<T>(
        this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty()
                .WithMessage("{PropertyName} is required.")
            .MaximumLength(PathRules.MaxLength)
                .WithMessage("{PropertyName} must not exceed {MaxLength} characters.")
            .Matches(PathRules.AllowedCharsPattern)
                .WithMessage("{PropertyName} contains invalid characters.")
            .Matches(PathRules.LeadingSlashPattern)
                .WithMessage("{PropertyName} must start with '/'.")
            .Must(path => string.IsNullOrEmpty(path) || !Regex.IsMatch(path, PathRules.TrailingSlashPattern))
                .WithMessage("{PropertyName} must not end with '/'.")
            .Must(path => string.IsNullOrEmpty(path) || !Regex.IsMatch(path, PathRules.TraversalPattern))
                .WithMessage("{PropertyName} must not contain path traversal sequences.")
            .Must(path => string.IsNullOrEmpty(path) || !ContainsReservedName(path))
                .WithMessage("{PropertyName} contains a reserved file name.");
    }

    /// <summary>
    /// Applies all blob reference validation rules to the specified string property (spec §7.3).
    /// </summary>
    /// <typeparam name="T">The request type being validated.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder for a string property.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilderOptions<T, string> MustBeValidBlobReference<T>(
        this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty()
                .WithMessage("{PropertyName} is required.")
            .MaximumLength(BlobReferenceRules.MaxLength)
                .WithMessage("{PropertyName} must not exceed {MaxLength} characters.")
            .Matches(BlobReferenceRules.AllowedCharsPattern)
                .WithMessage("{PropertyName} contains invalid characters.")
            .Must(blobRef => string.IsNullOrEmpty(blobRef) || !Regex.IsMatch(blobRef, BlobReferenceRules.TraversalPattern))
                .WithMessage("{PropertyName} must not contain path traversal sequences.");
    }

    private static bool ContainsReservedName(string path)
    {
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        foreach (var segment in segments)
        {
            var name = segment.Contains('.')
                ? segment[..segment.IndexOf('.')]
                : segment;

            foreach (var reserved in PathRules.ReservedNames)
            {
                if (string.Equals(name, reserved, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }

        return false;
    }
}
