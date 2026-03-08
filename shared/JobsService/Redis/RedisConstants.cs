namespace PortalJobSystem.JobsService.Redis;

/// <summary>
/// Constants for Redis job storage operations.
/// </summary>
internal static class RedisConstants
{
    /// <summary>Key prefix for all job Hash keys in Redis.</summary>
    internal const string RedisKeyPrefix = "job:";

    /// <summary>Default TTL in hours for Redis job keys.</summary>
    internal const int DefaultTtlHours = 24;

    /// <summary>Maximum WATCH/MULTI/EXEC retry attempts for concurrent state transitions.</summary>
    internal const int MaxWatchRetries = 3;

    /// <summary>Source identifier for records read from Redis.</summary>
    internal const string RedisSource = "redis";

    /// <summary>Configuration key for Redis TTL override.</summary>
    internal const string ConfigKeyTtl = "JobsService:RedisTtlHours";

    /// <summary>Configuration key for the Redis connection string.</summary>
    internal const string ConfigKeyRedisConn = "ConnectionStrings:Redis";
}
