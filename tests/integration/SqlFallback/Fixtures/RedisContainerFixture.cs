using PortalJobSystem.JobsService.Redis;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace PortalJobSystem.SqlFallback.IntegrationTests.Fixtures;

/// <summary>
/// Manages a Testcontainers Redis instance (redis:7-alpine) for SQL fallback integration tests.
/// Provides a live <see cref="StackExchange.Redis.IConnectionMultiplexer"/> and a factory
/// method for creating <see cref="PortalJobSystem.JobsService.Redis.RedisJobRepository"/>
/// instances backed by the container.
/// </summary>
public sealed class RedisContainerFixture : IAsyncLifetime
{
    private readonly RedisContainer _container = new RedisBuilder("redis:7-alpine").Build();
    private IConnectionMultiplexer _multiplexer = null!;

    public IConnectionMultiplexer GetConnectionMultiplexer() => _multiplexer;

    internal RedisJobRepository CreateRedisJobRepository() =>
        new(_multiplexer, new RedisJobRepository.Options(24));

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        _multiplexer = await ConnectionMultiplexer.ConnectAsync(_container.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        _multiplexer?.Dispose();
        await _container.DisposeAsync();
    }
}
