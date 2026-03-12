using System.Text.Json;
using PortalJobSystem.JobsService.Exceptions;
using PortalJobSystem.JobsService.Models;
using StackExchange.Redis;

namespace PortalJobSystem.JobsService.Redis;

/// <summary>
/// Internal Redis data access layer for job records.
/// Uses StackExchange.Redis Hash operations for storage.
/// </summary>
internal sealed class RedisJobRepository
{
    private readonly IConnectionMultiplexer _multiplexer;
    private readonly TimeSpan _ttl;

    /// <summary>Configuration options for the Redis job repository.</summary>
    /// <param name="TtlHours">TTL in hours for Redis job keys.</param>
    internal sealed record Options(int TtlHours);

    /// <summary>
    /// Initializes a new instance of <see cref="RedisJobRepository"/>.
    /// </summary>
    /// <param name="multiplexer">The Redis connection multiplexer (singleton, thread-safe).</param>
    /// <param name="options">TTL configuration.</param>
    internal RedisJobRepository(IConnectionMultiplexer multiplexer, Options options)
    {
        _multiplexer = multiplexer ?? throw new ArgumentNullException(nameof(multiplexer));
        _ttl = TimeSpan.FromHours(options?.TtlHours ?? RedisConstants.DefaultTtlHours);
    }

    /// <summary>
    /// Creates a new job record in Redis with state Submitted.
    /// Uses a transaction to atomically set fields and TTL.
    /// </summary>
    internal async Task<Guid> CreateAsync(
        string jobType,
        object parameters,
        Guid correlationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobType);
        ArgumentNullException.ThrowIfNull(parameters);

        // StackExchange.Redis does not accept CancellationToken on most commands;
        // check before each Redis call so callers can still cancel promptly.
        cancellationToken.ThrowIfCancellationRequested();

        var jobId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var key = $"{RedisConstants.RedisKeyPrefix}{jobId}";

        var entries = new HashEntry[]
        {
            new("jobId", jobId.ToString()),
            new("jobType", jobType),
            new("state", nameof(JobState.Submitted)),
            new("parameters", JsonSerializer.Serialize(parameters)),
            new("correlationId", correlationId.ToString()),
            new("createdAt", now.ToString("O")),
            new("updatedAt", now.ToString("O"))
        };

        var db = _multiplexer.GetDatabase();
        var tran = db.CreateTransaction();
        _ = tran.HashSetAsync(key, entries);
        _ = tran.KeyExpireAsync(key, _ttl);
        var committed = await tran.ExecuteAsync();
        if (!committed)
            throw new InvalidOperationException("Redis transaction failed during job creation.");

        return jobId;
    }

    /// <summary>
    /// Reads a job record from Redis by ID. Returns null if the key does not exist.
    /// </summary>
    internal async Task<JobRecord?> GetAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var db = _multiplexer.GetDatabase();
        var key = $"{RedisConstants.RedisKeyPrefix}{jobId}";

        var entries = await db.HashGetAllAsync(key);
        if (entries.Length == 0)
            return null;

        return MapToJobRecord(entries);
    }

    /// <summary>
    /// Updates job state in Redis using WATCH/MULTI/EXEC optimistic locking.
    /// Retries up to <see cref="RedisConstants.MaxWatchRetries"/> times on conflict.
    /// </summary>
    /// <returns>The previous state before the transition.</returns>
    internal async Task<JobState> UpdateStateAsync(
        Guid jobId,
        JobState newState,
        object? stateData,
        CancellationToken cancellationToken = default)
    {
        var key = $"{RedisConstants.RedisKeyPrefix}{jobId}";

        for (var attempt = 1; attempt <= RedisConstants.MaxWatchRetries; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var db = _multiplexer.GetDatabase();

            var currentStateValue = await db.HashGetAsync(key, "state");
            if (currentStateValue.IsNullOrEmpty)
                throw new KeyNotFoundException($"Job {jobId} not found in Redis.");

            var currentState = Enum.Parse<JobState>(currentStateValue.ToString());

            if (!StateMachine.IsValidTransition(currentState, newState))
                throw new InvalidStateTransitionException(jobId, currentState, newState);

            var now = DateTimeOffset.UtcNow;
            var fields = new List<HashEntry>
            {
                new("state", newState.ToString()),
                new("updatedAt", now.ToString("O"))
            };

            if (newState is JobState.Completed)
            {
                fields.Add(new HashEntry("completedAt", now.ToString("O")));
                if (stateData is not null)
                    fields.Add(new HashEntry("result", JsonSerializer.Serialize(stateData)));
            }
            else if (newState is JobState.Failed)
            {
                fields.Add(new HashEntry("failedAt", now.ToString("O")));
                if (stateData is not null)
                    fields.Add(new HashEntry("error", JsonSerializer.Serialize(stateData)));
            }

            cancellationToken.ThrowIfCancellationRequested();

            var tran = db.CreateTransaction();
            tran.AddCondition(Condition.HashEqual(key, "state", currentState.ToString()));
            _ = tran.HashSetAsync(key, [.. fields]);
            _ = tran.KeyExpireAsync(key, _ttl);

            var committed = await tran.ExecuteAsync();
            if (committed)
                return currentState;
        }

        throw new ConcurrentStateTransitionException(jobId, RedisConstants.MaxWatchRetries);
    }

    /// <summary>
    /// Deletes a job record from Redis. Returns true if the key existed.
    /// </summary>
    internal async Task<bool> DeleteAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var db = _multiplexer.GetDatabase();
        var key = $"{RedisConstants.RedisKeyPrefix}{jobId}";

        return await db.KeyDeleteAsync(key);
    }

    /// <summary>
    /// Scans Redis for all job keys and returns the corresponding records.
    /// Uses SCAN (cursor-based) to avoid blocking the server.
    /// </summary>
    internal async Task<List<JobRecord>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var db = _multiplexer.GetDatabase();
        var server = _multiplexer.GetServers().First(s => s.IsConnected);
        var pattern = $"{RedisConstants.RedisKeyPrefix}*";

        var records = new List<JobRecord>();

        await foreach (var key in server.KeysAsync(database: db.Database, pattern: pattern, pageSize: 250))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entries = await db.HashGetAllAsync(key);
            if (entries.Length == 0)
                continue;

            records.Add(MapToJobRecord(entries));
        }

        return records;
    }

    /// <summary>
    /// Scans Redis for all job keys and deletes them in pipelined batches.
    /// Uses SCAN (cursor-based) to avoid blocking the server.
    /// </summary>
    /// <returns>The number of keys deleted.</returns>
    internal async Task<int> DeleteAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var db = _multiplexer.GetDatabase();
        var server = _multiplexer.GetServers().First(s => s.IsConnected);
        var pattern = $"{RedisConstants.RedisKeyPrefix}*";

        var deleteTasks = new List<Task<bool>>();

        await foreach (var key in server.KeysAsync(database: db.Database, pattern: pattern, pageSize: 250))
        {
            cancellationToken.ThrowIfCancellationRequested();
            deleteTasks.Add(db.KeyDeleteAsync(key));
        }

        if (deleteTasks.Count == 0)
            return 0;

        var results = await Task.WhenAll(deleteTasks);
        return results.Count(deleted => deleted);
    }

    /// <summary>
    /// Maps Redis Hash entries to a <see cref="JobRecord"/>.
    /// </summary>
    internal static JobRecord MapToJobRecord(HashEntry[] entries)
    {
        var dict = entries.ToDictionary(
            e => e.Name.ToString(),
            e => e.Value.ToString());

        using var parametersDoc = JsonDocument.Parse(dict["parameters"]);
        var parametersElement = parametersDoc.RootElement.Clone();

        JsonElement? resultElement = null;
        if (dict.TryGetValue("result", out var r) && !string.IsNullOrEmpty(r))
        {
            using var resultDoc = JsonDocument.Parse(r);
            resultElement = resultDoc.RootElement.Clone();
        }

        JsonElement? errorElement = null;
        if (dict.TryGetValue("error", out var e) && !string.IsNullOrEmpty(e))
        {
            using var errorDoc = JsonDocument.Parse(e);
            errorElement = errorDoc.RootElement.Clone();
        }

        return new JobRecord
        {
            JobId = Guid.Parse(dict["jobId"]),
            JobType = dict["jobType"],
            State = Enum.Parse<JobState>(dict["state"]),
            Parameters = parametersElement,
            CorrelationId = Guid.Parse(dict["correlationId"]),
            CreatedAt = DateTimeOffset.Parse(dict["createdAt"]),
            UpdatedAt = DateTimeOffset.Parse(dict["updatedAt"]),
            CompletedAt = dict.TryGetValue("completedAt", out var ca) && !string.IsNullOrEmpty(ca)
                ? DateTimeOffset.Parse(ca) : null,
            FailedAt = dict.TryGetValue("failedAt", out var fa) && !string.IsNullOrEmpty(fa)
                ? DateTimeOffset.Parse(fa) : null,
            Result = resultElement,
            Error = errorElement,
            Source = RedisConstants.RedisSource
        };
    }
}
