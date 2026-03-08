using FastEndpoints;
using FileOperationsApi.Models.Requests;
using FluentValidation;

namespace FileOperationsApi.Validators;

/// <summary>
/// Validates <see cref="MoveRequest"/> fields per spec §4.1 and §7.1–§7.2.
/// Both paths must be valid, and source must not equal destination (case-insensitive).
/// </summary>
public sealed class MoveRequestValidator : Validator<MoveRequest>
{
    /// <summary>
    /// Initializes validation rules for the move file operation.
    /// </summary>
    public MoveRequestValidator()
    {
        RuleFor(x => x.SourcePath)
            .MustBeValidPath();

        RuleFor(x => x.DestinationPath)
            .MustBeValidPath();

        RuleFor(x => x.DestinationPath)
            .Must((request, dest) =>
                !string.Equals(request.SourcePath, dest, StringComparison.OrdinalIgnoreCase))
            .WithMessage("destinationPath must not equal sourcePath.")
            .When(x => !string.IsNullOrEmpty(x.SourcePath) && !string.IsNullOrEmpty(x.DestinationPath));
    }
}
