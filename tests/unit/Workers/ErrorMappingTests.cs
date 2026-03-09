using PortalJobSystem.Workers.Models;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class ErrorMappingTests
{
    [Fact]
    public void FileNotFound_HasCorrectValue()
    {
        Assert.Equal("FILE_NOT_FOUND", ErrorCodes.FileNotFound);
    }

    [Fact]
    public void FolderNotFound_HasCorrectValue()
    {
        Assert.Equal("FOLDER_NOT_FOUND", ErrorCodes.FolderNotFound);
    }

    [Fact]
    public void PathConflict_HasCorrectValue()
    {
        Assert.Equal("PATH_CONFLICT", ErrorCodes.PathConflict);
    }

    [Fact]
    public void PermissionDenied_HasCorrectValue()
    {
        Assert.Equal("PERMISSION_DENIED", ErrorCodes.PermissionDenied);
    }

    [Fact]
    public void InvalidParameters_HasCorrectValue()
    {
        Assert.Equal("INVALID_PARAMETERS", ErrorCodes.InvalidParameters);
    }

    [Fact]
    public void StorageUnavailable_HasCorrectValue()
    {
        Assert.Equal("STORAGE_UNAVAILABLE", ErrorCodes.StorageUnavailable);
    }

    [Fact]
    public void SqlWriteFailed_HasCorrectValue()
    {
        Assert.Equal("SQL_WRITE_FAILED", ErrorCodes.SqlWriteFailed);
    }

    [Fact]
    public void RedisWriteFailed_HasCorrectValue()
    {
        Assert.Equal("REDIS_WRITE_FAILED", ErrorCodes.RedisWriteFailed);
    }

    [Fact]
    public void OperationTimeout_HasCorrectValue()
    {
        Assert.Equal("OPERATION_TIMEOUT", ErrorCodes.OperationTimeout);
    }

    [Fact]
    public void UnknownError_HasCorrectValue()
    {
        Assert.Equal("UNKNOWN_ERROR", ErrorCodes.UnknownError);
    }

    [Fact]
    public void OperationError_RecordRoundTrips()
    {
        var error = new OperationError("FILE_NOT_FOUND", "Not found", "storage", true, "details");

        Assert.Equal("FILE_NOT_FOUND", error.Code);
        Assert.Equal("Not found", error.Message);
        Assert.Equal("storage", error.Category);
        Assert.True(error.Retryable);
        Assert.Equal("details", error.Details);
    }

    [Fact]
    public void OperationError_DefaultDetailsIsNull()
    {
        var error = new OperationError("UNKNOWN_ERROR", "Something failed", "unknown", false);

        Assert.Null(error.Details);
    }
}
