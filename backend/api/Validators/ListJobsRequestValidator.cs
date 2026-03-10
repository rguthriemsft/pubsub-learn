using FastEndpoints;
using FileOperationsApi.Models.Requests;
using FluentValidation;
using PortalJobSystem.JobsService.Models;

namespace FileOperationsApi.Validators;

/// <summary>
/// Validates <see cref="ListJobsRequest"/> per read-operations spec §4.
/// Ensures page, pageSize, and state conform to documented constraints.
/// </summary>
public sealed class ListJobsRequestValidator : Validator<ListJobsRequest>
{
    /// <summary>
    /// Initializes validation rules for the list jobs request.
    /// </summary>
    public ListJobsRequestValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.State)
            .Must(state => state is null || Enum.TryParse<JobState>(state, ignoreCase: false, out _))
            .WithMessage("State must be one of: Submitted, Processing, Completed, Failed.");
    }
}
