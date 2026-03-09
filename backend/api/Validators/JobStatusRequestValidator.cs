using FastEndpoints;
using FileOperationsApi.Models.Requests;
using FluentValidation;

namespace FileOperationsApi.Validators;

/// <summary>
/// Validates <see cref="JobStatusRequest"/> per spec §7.1.
/// The job ID must be a valid GUID v4 in lowercase dashed format.
/// </summary>
public sealed class JobStatusRequestValidator : Validator<JobStatusRequest>
{
    /// <summary>
    /// Initializes validation rules for the job status request.
    /// </summary>
    public JobStatusRequestValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Job ID is required.")
            .Must(id => Guid.TryParse(id, out _))
            .WithMessage("Job ID must be a valid GUID in lowercase dashed format.");
    }
}
