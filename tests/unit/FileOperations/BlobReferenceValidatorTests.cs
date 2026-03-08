using FluentValidation;
using FileOperationsApi.Validators;

namespace FileOperations.Unit.Tests;

internal sealed record TestBlobRequest(string BlobReference);

internal sealed class TestBlobValidator : AbstractValidator<TestBlobRequest>
{
    public TestBlobValidator()
    {
        RuleFor(x => x.BlobReference).MustBeValidBlobReference();
    }
}

/// <summary>
/// Unit tests for the MustBeValidBlobReference extension method covering spec §7.3:
/// empty, too long, spaces, traversal (..).
/// </summary>
public class BlobReferenceValidatorTests
{
    private readonly TestBlobValidator _validator = new();

    [Fact]
    public void EmptyBlobReference_FailsWithRequiredMessage()
    {
        var result = _validator.Validate(new TestBlobRequest(""));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "BlobReference" && e.ErrorMessage.Contains("required", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void NullBlobReference_FailsWithRequiredMessage()
    {
        var result = _validator.Validate(new TestBlobRequest(null!));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "BlobReference" && e.ErrorMessage.Contains("required", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void BlobReferenceExceedsMaxLength_FailsWithLengthMessage()
    {
        var longRef = new string('a', BlobReferenceRules.MaxLength + 1);

        var result = _validator.Validate(new TestBlobRequest(longRef));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "BlobReference" && e.ErrorMessage.Contains("1024", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("staging/file with spaces.txt")]
    [InlineData("blob ref with spaces")]
    public void BlobReferenceWithSpaces_FailsWithInvalidCharsMessage(string blobRef)
    {
        var result = _validator.Validate(new TestBlobRequest(blobRef));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "BlobReference" && e.ErrorMessage.Contains("invalid characters", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("staging/../secret/file.txt")]
    [InlineData("../escape/blob.bin")]
    public void BlobReferenceWithTraversal_FailsWithTraversalMessage(string blobRef)
    {
        var result = _validator.Validate(new TestBlobRequest(blobRef));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "BlobReference" && e.ErrorMessage.Contains("traversal", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("staging/abc123/image.png")]
    [InlineData("uploads/2024/report.pdf")]
    [InlineData("a-valid_blob.ref")]
    public void ValidBlobReferences_Pass(string blobRef)
    {
        var result = _validator.Validate(new TestBlobRequest(blobRef));

        Assert.True(result.IsValid);
    }
}
