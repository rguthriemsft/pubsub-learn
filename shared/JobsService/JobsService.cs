using System.Text.Json;
using Microsoft.Extensions.Logging;
using PortalJobSystem.JobsService.Exceptions;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using PortalJobSystem.JobsService.Sql;
using StackExchange.Redis;

namespace PortalJobSystem.JobsService;

/// <summary>
/// Primary implementation of <see cref="IJobsService"/>.
/// Coordinates Redis and SQL data access with state machine enforcement.
/// </summary>
internal sealed class JobsService : IJobsService
{
    private readonly RedisJobRepository _redis;
    private readonly SqlJobFallbackReader _sql;
    private readonly ILogger<JobsService> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="JobsService"/>.
    /// </summary>
    internal JobsService(
        RedisJobRepository redis,
        SqlJobFallbackReader sql,
        ILogger<JobsService> logger)
    {
        _redis = redis ?? throw new ArgumentNullException(nameof(redis));
        _sql = sql ?? throw new ArgumentNullException(nameof(sql));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<Guid> CreateJobAsync(
        string jobType,
        object parameters,
        Guid correlationId,
        CancellationToken cancellationToken = default)
    {
        var jobId = await _redis.CreateAsync(jobType, parameters, correlationId, cancellationToken);
        _logger.LogInformation(
            "Created job {JobId} with type {JobType} and correlationId {CorrelationId}",
            jobId, jobType, correlationId);
        return jobId;
    }

    /// <inheritdoc />
    public async Task<JobRecord?> GetJobAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        JobRecord? record = null;

        try
        {
            record = await _redis.GetAsync(jobId, cancellationToken);
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed reading job {JobId}, falling back to SQL", jobId);
        }
        catch (RedisTimeoutException ex)
        {
            _logger.LogError(ex, "Redis timeout reading job {JobId}, falling back to SQL", jobId);
        }

        if (record is not null)
        {
            _logger.LogInformation("Read job {JobId} from Redis", jobId);
            return record;
        }

        record = await _sql.GetAsync(jobId, cancellationToken);
        if (record is not null)
        {
            _logger.LogInformation("Read job {JobId} from SQL fallback", jobId);
            return record;
        }

        _logger.LogInformation("Job {JobId} not found in Redis or SQL", jobId);
        return null;
    }

    /// <inheritdoc />
    public async Task UpdateStateAsync(
        Guid jobId,
        JobState newState,
        object? stateData = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var fromState = await _redis.UpdateStateAsync(jobId, newState, stateData, cancellationToken);
            _logger.LogInformation(
                "State transition completed for job {JobId}: {FromState} → {ToState}",
                jobId, fromState, newState);
        }
        catch (InvalidStateTransitionException ex)
        {
            _logger.LogWarning(
                "Invalid state transition attempted for job {JobId}: {CurrentState} → {RequestedState}",
                ex.JobId, ex.CurrentState, ex.RequestedState);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> TryDeleteAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deleted = await _redis.DeleteAsync(jobId, cancellationToken);

            if (deleted)
                _logger.LogInformation("Deleted job {JobId} from Redis", jobId);
            else
                _logger.LogInformation("Job {JobId} not found in Redis for deletion", jobId);

            return deleted;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete job {JobId} from Redis", jobId);
            return false;
        }
    }

    /// <inheritdoc />
    public Task<(IReadOnlyList<JobRecord> Items, int TotalCount)> ListJobsAsync(
        int page,
        int pageSize,
        string? stateFilter,
        CancellationToken cancellationToken = default)
    {
        // TODO: Implement with Redis SCAN + SQL fallback when infrastructure supports listing.
        throw new NotImplementedException("ListJobsAsync requires Redis SCAN or SQL listing support not yet implemented.");
    }

    /// <inheritdoc />
    public Task<Dictionary<JobState, int>> GetJobCountsByStateAsync(
        CancellationToken cancellationToken = default)
    {
        // TODO: Implement with Redis aggregation or SQL COUNT when infrastructure supports it.
        throw new NotImplementedException("GetJobCountsByStateAsync requires Redis or SQL aggregation support not yet implemented.");
    }
}
