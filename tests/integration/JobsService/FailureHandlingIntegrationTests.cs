using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace PortalJobSystem.JobsService.IntegrationTests;

public sealed class FailureHandlingIntegrationTests : IAsyncLifetime
{
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();
    private IConnectionMultiplexer _multiplexer = null!;
    private RedisJobRepository _repository = null!;

    public async Task InitializeAsync()
    {
        await _redis.StartAsync();
        _multiplexer = await ConnectionMultiplexer.ConnectAsync(_redis.GetConnectionString());
        _repository = new RedisJobRepository(_multiplexer, new RedisJobRepository.Options(24));
    }

    public async Task DisposeAsync()
    {
        _multiplexer?.Dispose();
        await _redis.DisposeAsync();
    }

    [Fact]
    public async Task CreateAsync_RedisUnavailable_ThrowsException()
    {
        await _redis.StopAsync();

        var deadMultiplexer = await ConnectionMultiplexer.ConnectAsync(
            new ConfigurationOptions
            {
                EndPoints = { "localhost:59999" },
                ConnectTimeout = 1000,
                AbortOnConnectFail = false
            });
        var deadRepo = new RedisJobRepository(deadMultiplexer, new RedisJobRepository.Options(24));

        await Assert.ThrowsAnyAsync<RedisException>(
            () => deadRepo.CreateAsync("move", new { source = "/a" }, Guid.NewGuid()));

        deadMultiplexer.Dispose();
    }

    [Fact]
    public async Task UpdateStateAsync_RedisUnavailable_ThrowsException()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());
        await _redis.StopAsync();

        var deadMultiplexer = await ConnectionMultiplexer.ConnectAsync(
            new ConfigurationOptions
            {
                EndPoints = { "localhost:59999" },
                ConnectTimeout = 1000,
                AbortOnConnectFail = false
            });
        var deadRepo = new RedisJobRepository(deadMultiplexer, new RedisJobRepository.Options(24));

        await Assert.ThrowsAnyAsync<RedisException>(
            () => deadRepo.UpdateStateAsync(jobId, JobState.Processing, null));

        deadMultiplexer.Dispose();
    }

    [Fact]
    public async Task GetAsync_ShortTtl_ReturnsNullAfterExpiry()
    {
        var shortTtlRepo = new RedisJobRepository(_multiplexer, new RedisJobRepository.Options(0));

        var db = _multiplexer.GetDatabase();
        var jobId = Guid.NewGuid();
        var key = $"job:{jobId}";

        var entries = new HashEntry[]
        {
            new("jobId", jobId.ToString()),
            new("jobType", "move"),
            new("state", "Submitted"),
            new("parameters", "{}"),
            new("correlationId", Guid.NewGuid().ToString()),
            new("createdAt", DateTimeOffset.UtcNow.ToString("O")),
            new("updatedAt", DateTimeOffset.UtcNow.ToString("O"))
        };

        await db.HashSetAsync(key, entries);
        await db.KeyExpireAsync(key, TimeSpan.FromSeconds(1));

        await Task.Delay(1500);

        var record = await _repository.GetAsync(jobId);
        Assert.Null(record);
    }
}
