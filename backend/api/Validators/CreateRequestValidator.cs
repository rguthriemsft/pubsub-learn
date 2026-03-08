using FastEndpoints;
using FileOperationsApi.Models.Requests;
using FluentValidation;

namespace FileOperationsApi.Validators;

/// <summary>
/// Validates <see cref="CreateRequest"/> fields per spec §4.2 and §7.1.
/// Path must be valid. Content is optional (defaults handled at endpoint level).
/// </summary>
public sealed class CreateRequestValidator : Validator<CreateRequest>
{
    /// <summary>
    /// Initializes validation rules for the create file operation.
    /// </summary>
    public CreateRequestValidator()
    {
        RuleFor(x => x.Path)
            .MustBeValidPath();
    }
}
