using Microsoft.Extensions.Logging;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using PortalJobSystem.JobsService.Sql;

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
    public Task<JobRecord?> GetJobAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc />
    public Task UpdateStateAsync(
        Guid jobId,
        JobState newState,
        object? stateData = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc />
    public Task<bool> TryDeleteAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
