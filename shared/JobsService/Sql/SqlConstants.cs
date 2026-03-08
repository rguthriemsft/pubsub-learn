namespace PortalJobSystem.JobsService.Sql;

/// <summary>
/// Constants for SQL fallback read operations.
/// </summary>
internal static class SqlConstants
{
    /// <summary>Source identifier for records read from SQL fallback.</summary>
    internal const string SqlFallbackSource = "sql-fallback";

    /// <summary>Configuration key for the SQL connection string.</summary>
    internal const string ConfigKeySqlConn = "ConnectionStrings:SqlDatabase";

    /// <summary>
    /// SQL query for fallback job lookup by primary key.
    /// The Jobs table schema is owned by the file-workers spec.
    /// </summary>
    internal const string FallbackQuery =
        """
        SELECT JobId, JobType, State, Parameters, CorrelationId,
               CreatedAt, UpdatedAt, CompletedAt, FailedAt, Result, Error
        FROM Jobs
        WHERE JobId = @JobId
        """;
}
