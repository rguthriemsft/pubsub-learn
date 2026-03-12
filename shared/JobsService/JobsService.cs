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
    public async Task<(IReadOnlyList<JobRecord> Items, int TotalCount)> ListJobsAsync(
        int page,
        int pageSize,
        string? stateFilter,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Listing jobs: page={Page}, pageSize={PageSize}, stateFilter={StateFilter}",
            page, pageSize, stateFilter);

        List<JobRecord> allJobs;

        try
        {
            allJobs = await _redis.GetAllAsync(cancellationToken);
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed during ListJobsAsync");
            return ([], 0);
        }
        catch (RedisTimeoutException ex)
        {
            _logger.LogError(ex, "Redis timeout during ListJobsAsync");
            return ([], 0);
        }

        IEnumerable<JobRecord> filtered = allJobs;

        if (!string.IsNullOrWhiteSpace(stateFilter)
            && Enum.TryParse<JobState>(stateFilter, ignoreCase: false, out var parsedState))
        {
            filtered = filtered.Where(j => j.State == parsedState);
        }

        var sorted = filtered
            .OrderByDescending(j => j.CreatedAt)
            .ToList();

        var totalCount = sorted.Count;
        var items = sorted
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        _logger.LogInformation("ListJobsAsync returned {Count} items out of {Total} total", items.Count, totalCount);
        return (items, totalCount);
    }

    /// <inheritdoc />
    public async Task<int> ClearAllJobsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var count = await _redis.DeleteAllAsync(cancellationToken);
            _logger.LogInformation("Cleared {Count} jobs from Redis", count);
            return count;
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed during ClearAllJobsAsync");
            return 0;
        }
        catch (RedisTimeoutException ex)
        {
            _logger.LogError(ex, "Redis timeout during ClearAllJobsAsync");
            return 0;
        }
    }

    /// <inheritdoc />
    public async Task<Dictionary<JobState, int>> GetJobCountsByStateAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting job counts by state");

        var counts = new Dictionary<JobState, int>
        {
            [JobState.Submitted] = 0,
            [JobState.Processing] = 0,
            [JobState.Completed] = 0,
            [JobState.Failed] = 0
        };

        List<JobRecord> allJobs;

        try
        {
            allJobs = await _redis.GetAllAsync(cancellationToken);
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed during GetJobCountsByStateAsync");
            return counts;
        }
        catch (RedisTimeoutException ex)
        {
            _logger.LogError(ex, "Redis timeout during GetJobCountsByStateAsync");
            return counts;
        }

        foreach (var job in allJobs)
        {
            counts[job.State]++;
        }

        _logger.LogInformation(
            "Job counts — Submitted={Submitted}, Processing={Processing}, Completed={Completed}, Failed={Failed}",
            counts[JobState.Submitted], counts[JobState.Processing],
            counts[JobState.Completed], counts[JobState.Failed]);

        return counts;
    }
}
