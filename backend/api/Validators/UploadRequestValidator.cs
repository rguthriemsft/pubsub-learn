using FastEndpoints;
using FileOperationsApi.Models.Requests;
using FluentValidation;

namespace FileOperationsApi.Validators;

/// <summary>
/// Validates <see cref="UploadRequest"/> fields per spec §4.3, §7.1, and §7.3.
/// DestinationPath follows standard path rules; BlobReference follows stricter blob rules.
/// </summary>
public sealed class UploadRequestValidator : Validator<UploadRequest>
{
    /// <summary>
    /// Initializes validation rules for the upload file operation.
    /// </summary>
    public UploadRequestValidator()
    {
        RuleFor(x => x.DestinationPath)
            .MustBeValidPath();

        RuleFor(x => x.BlobReference)
            .MustBeValidBlobReference();
    }
}
