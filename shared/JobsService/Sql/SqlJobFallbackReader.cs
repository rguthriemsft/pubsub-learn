using PortalJobSystem.JobsService.Models;

namespace PortalJobSystem.JobsService.Sql;

/// <summary>
/// Internal SQL read-only data access layer for job fallback reads.
/// Uses Dapper for lightweight query mapping.
/// </summary>
internal sealed class SqlJobFallbackReader
{
    private readonly string _connectionString;

    /// <summary>Configuration options for the SQL fallback reader.</summary>
    /// <param name="ConnectionString">The SQL database connection string.</param>
    internal sealed record Options(string ConnectionString);

    /// <summary>
    /// Initializes a new instance of <see cref="SqlJobFallbackReader"/>.
    /// </summary>
    /// <param name="options">SQL connection configuration.</param>
    internal SqlJobFallbackReader(Options options)
    {
        _connectionString = options?.ConnectionString
            ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// Reads a job record from SQL by ID. Returns null if not found.
    /// </summary>
    internal Task<JobRecord?> GetAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
