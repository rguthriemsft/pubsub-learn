using FluentValidation;
using FileOperationsApi.Validators;

namespace FileOperations.Unit.Tests;

internal sealed record TestPathRequest(string Path);

internal sealed class TestPathValidator : AbstractValidator<TestPathRequest>
{
    public TestPathValidator()
    {
        RuleFor(x => x.Path).MustBeValidPath();
    }
}

/// <summary>
/// Unit tests for the MustBeValidPath extension method covering spec §7.1 rules:
/// empty, too long, disallowed chars, traversal (..), leading slash, trailing slash, reserved names.
/// </summary>
public class PathValidatorTests
{
    private readonly TestPathValidator _validator = new();

    [Fact]
    public void EmptyPath_FailsWithRequiredMessage()
    {
        var result = _validator.Validate(new TestPathRequest(""));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "Path" && e.ErrorMessage.Contains("required", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void NullPath_FailsWithRequiredMessage()
    {
        var result = _validator.Validate(new TestPathRequest(null!));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "Path" && e.ErrorMessage.Contains("required", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void PathExceedsMaxLength_FailsWithLengthMessage()
    {
        var longPath = "/" + new string('a', PathRules.MaxLength) + ".txt";

        var result = _validator.Validate(new TestPathRequest(longPath));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "Path" && e.ErrorMessage.Contains("1024", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("/path/with<brackets>.txt")]
    [InlineData("/path/with@symbol.txt")]
    [InlineData("/path/with#hash.txt")]
    [InlineData("/path/with%encoded.txt")]
    public void PathWithDisallowedChars_FailsWithInvalidCharsMessage(string path)
    {
        var result = _validator.Validate(new TestPathRequest(path));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "Path" && e.ErrorMessage.Contains("invalid characters", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("/path/../secret.txt")]
    [InlineData("/../etc/passwd")]
    [InlineData("/folder/sub/../other.txt")]
    public void PathWithTraversal_FailsWithTraversalMessage(string path)
    {
        var result = _validator.Validate(new TestPathRequest(path));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "Path" && e.ErrorMessage.Contains("traversal", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("path/file.txt")]
    [InlineData("documents/report.pdf")]
    public void PathWithoutLeadingSlash_FailsWithLeadingSlashMessage(string path)
    {
        var result = _validator.Validate(new TestPathRequest(path));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "Path" && e.ErrorMessage.Contains("start with", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("/path/folder/")]
    [InlineData("/trailing/")]
    public void PathWithTrailingSlash_FailsWithTrailingSlashMessage(string path)
    {
        var result = _validator.Validate(new TestPathRequest(path));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "Path" && e.ErrorMessage.Contains("end with", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("/folder/CON/file.txt")]
    [InlineData("/folder/NUL/file.txt")]
    [InlineData("/folder/PRN.txt")]
    [InlineData("/folder/COM1/data.csv")]
    [InlineData("/folder/LPT1/output.log")]
    public void PathWithReservedName_FailsWithReservedMessage(string path)
    {
        var result = _validator.Validate(new TestPathRequest(path));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == "Path" && e.ErrorMessage.Contains("reserved", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("/documents/report.pdf")]
    [InlineData("/a/b/c/d.doc")]
    [InlineData("/file with spaces.txt")]
    [InlineData("/deeply/nested/folder/structure/file.txt")]
    [InlineData("/simple.txt")]
    public void ValidPaths_Pass(string path)
    {
        var result = _validator.Validate(new TestPathRequest(path));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void PathAtExactMaxLength_Passes()
    {
        var filler = new string('a', PathRules.MaxLength - 5);
        var path = "/" + filler + ".txt";
        Assert.True(path.Length <= PathRules.MaxLength);

        var result = _validator.Validate(new TestPathRequest(path));

        Assert.True(result.IsValid);
    }
}
