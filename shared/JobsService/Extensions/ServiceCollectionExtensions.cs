using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PortalJobSystem.JobsService.Redis;
using PortalJobSystem.JobsService.Sql;
using StackExchange.Redis;

namespace PortalJobSystem.JobsService.Extensions;

/// <summary>
/// Extension methods for registering Jobs Service dependencies with the DI container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IJobsService"/> and its dependencies with the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration containing connection strings and TTL settings.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when required connection strings are missing from configuration.
    /// </exception>
    /// <example>
    /// <code>
    /// builder.Services.AddJobsService(builder.Configuration);
    /// </code>
    /// </example>
    public static IServiceCollection AddJobsService(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConn = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException(
                $"Configuration key '{RedisConstants.ConfigKeyRedisConn}' is required.");

        var sqlConn = configuration.GetConnectionString("SqlDatabase")
            ?? throw new InvalidOperationException(
                $"Configuration key '{SqlConstants.ConfigKeySqlConn}' is required.");

        var ttlHours = configuration.GetValue<int?>(RedisConstants.ConfigKeyTtl)
            ?? RedisConstants.DefaultTtlHours;

        services.AddSingleton<IConnectionMultiplexer>(
            _ => ConnectionMultiplexer.Connect(redisConn));

        var redisOptions = new RedisJobRepository.Options(ttlHours);
        services.AddSingleton(sp => new RedisJobRepository(
            sp.GetRequiredService<IConnectionMultiplexer>(),
            redisOptions));

        var sqlOptions = new SqlJobFallbackReader.Options(sqlConn);
        services.AddSingleton(_ => new SqlJobFallbackReader(sqlOptions));

        services.AddScoped<IJobsService>(sp =>
            new JobsService(
                sp.GetRequiredService<RedisJobRepository>(),
                sp.GetRequiredService<SqlJobFallbackReader>(),
                sp.GetRequiredService<ILogger<JobsService>>()));

        return services;
    }
}
