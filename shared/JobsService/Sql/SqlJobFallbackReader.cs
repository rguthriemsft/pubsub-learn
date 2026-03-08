using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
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
    internal async Task<JobRecord?> GetAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var row = await connection.QuerySingleOrDefaultAsync<SqlJobRow>(
            new CommandDefinition(
                SqlConstants.FallbackQuery,
                new { JobId = jobId },
                cancellationToken: cancellationToken));

        if (row is null)
            return null;

        using var parametersDoc = JsonDocument.Parse(row.Parameters);
        var parametersElement = parametersDoc.RootElement.Clone();

        JsonElement? resultElement = null;
        if (row.Result is not null)
        {
            using var resultDoc = JsonDocument.Parse(row.Result);
            resultElement = resultDoc.RootElement.Clone();
        }

        JsonElement? errorElement = null;
        if (row.Error is not null)
        {
            using var errorDoc = JsonDocument.Parse(row.Error);
            errorElement = errorDoc.RootElement.Clone();
        }

        return new JobRecord
        {
            JobId = row.JobId,
            JobType = row.JobType,
            State = Enum.Parse<JobState>(row.State),
            Parameters = parametersElement,
            CorrelationId = row.CorrelationId,
            CreatedAt = row.CreatedAt,
            UpdatedAt = row.UpdatedAt,
            CompletedAt = row.CompletedAt,
            FailedAt = row.FailedAt,
            Result = resultElement,
            Error = errorElement,
            Source = SqlConstants.SqlFallbackSource
        };
    }

    /// <summary>
    /// Internal DTO for Dapper row mapping from the Jobs SQL table.
    /// </summary>
    internal sealed class SqlJobRow
    {
        public Guid JobId { get; set; }
        public string JobType { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Parameters { get; set; } = string.Empty;
        public Guid CorrelationId { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public DateTimeOffset? FailedAt { get; set; }
        public string? Result { get; set; }
        public string? Error { get; set; }
    }
}
