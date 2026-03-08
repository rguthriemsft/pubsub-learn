using FastEndpoints;
using FileOperationsApi.Models.Requests;
using FluentValidation;

namespace FileOperationsApi.Validators;

/// <summary>
/// Validates <see cref="DeleteRequest"/> fields per spec §4.4 and §7.1.
/// </summary>
public sealed class DeleteRequestValidator : Validator<DeleteRequest>
{
    /// <summary>
    /// Initializes validation rules for the delete file operation.
    /// </summary>
    public DeleteRequestValidator()
    {
        RuleFor(x => x.Path)
            .MustBeValidPath();
    }
}
