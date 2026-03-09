namespace PortalJobSystem.Workers.Models;

/// <summary>
/// Standard error codes for file operation failures (spec §9.2).
/// </summary>
public static class ErrorCodes
{
    /// <summary>Source file or blob does not exist.</summary>
    public const string FileNotFound = "FILE_NOT_FOUND";

    /// <summary>Source folder or container does not exist.</summary>
    public const string FolderNotFound = "FOLDER_NOT_FOUND";

    /// <summary>Destination path already exists.</summary>
    public const string PathConflict = "PATH_CONFLICT";

    /// <summary>Move copy succeeded but source delete failed (file exists at both locations).</summary>
    public const string PartialMoveFailure = "PARTIAL_MOVE_FAILURE";

    /// <summary>Insufficient Azure Storage permissions.</summary>
    public const string PermissionDenied = "PERMISSION_DENIED";

    /// <summary>Parameters failed validation or unknown job type.</summary>
    public const string InvalidParameters = "INVALID_PARAMETERS";

    /// <summary>Azure Storage unreachable after retries.</summary>
    public const string StorageUnavailable = "STORAGE_UNAVAILABLE";

    /// <summary>SQL persistence failed after retries.</summary>
    public const string SqlWriteFailed = "SQL_WRITE_FAILED";

    /// <summary>Redis state update failed after retries.</summary>
    public const string RedisWriteFailed = "REDIS_WRITE_FAILED";

    /// <summary>Operation exceeded configured timeout.</summary>
    public const string OperationTimeout = "OPERATION_TIMEOUT";

    /// <summary>Unclassified exception.</summary>
    public const string UnknownError = "UNKNOWN_ERROR";
}
