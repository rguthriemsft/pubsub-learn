using System.Text.Json;
using PortalJobSystem.JobsService.Redis;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace PortalJobSystem.JobsService.IntegrationTests;

public sealed class CreateJobAsyncIntegrationTests : IAsyncLifetime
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
    public async Task CreateAsync_ValidParams_ReturnsNonEmptyGuid()
    {
        var jobId = await _repository.CreateAsync("move", new { source = "/a" }, Guid.NewGuid());

        Assert.NotEqual(Guid.Empty, jobId);
    }

    [Fact]
    public async Task CreateAsync_ValidParams_CreatesRedisHashWithAllFields()
    {
        var correlationId = Guid.NewGuid();
        var parameters = new { source = "/files/doc.pdf", destination = "/archive" };

        var jobId = await _repository.CreateAsync("move", parameters, correlationId);

        var db = _multiplexer.GetDatabase();
        var key = $"job:{jobId}";

        Assert.True(await db.KeyExistsAsync(key));

        var entries = await db.HashGetAllAsync(key);
        var dict = entries.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());

        Assert.Equal(jobId.ToString(), dict["jobId"]);
        Assert.Equal("move", dict["jobType"]);
        Assert.Equal("Submitted", dict["state"]);
        Assert.Equal(correlationId.ToString(), dict["correlationId"]);
        Assert.Contains("doc.pdf", dict["parameters"]);
        Assert.True(DateTimeOffset.TryParse(dict["createdAt"], out _));
        Assert.True(DateTimeOffset.TryParse(dict["updatedAt"], out _));
    }

    [Fact]
    public async Task CreateAsync_ValidParams_SetsTtlOnKey()
    {
        var jobId = await _repository.CreateAsync("upload", new { file = "x.txt" }, Guid.NewGuid());

        var db = _multiplexer.GetDatabase();
        var ttl = await db.KeyTimeToLiveAsync($"job:{jobId}");

        Assert.NotNull(ttl);
        Assert.True(ttl.Value.TotalHours > 23 && ttl.Value.TotalHours <= 24);
    }

    [Fact]
    public async Task CreateAsync_ConcurrentCalls_ReturnUniqueGuids()
    {
        var tasks = Enumerable.Range(0, 10)
            .Select(_ => _repository.CreateAsync("create", new { name = "f" }, Guid.NewGuid()));

        var results = await Task.WhenAll(tasks);
        var uniqueIds = results.Distinct().ToList();

        Assert.Equal(10, uniqueIds.Count);

        var db = _multiplexer.GetDatabase();
        foreach (var id in uniqueIds)
        {
            var state = await db.HashGetAsync($"job:{id}", "state");
            Assert.Equal("Submitted", state.ToString());
        }
    }

    [Fact]
    public async Task CreateAsync_ParametersSerializedAsValidJson()
    {
        var parameters = new { source = "/files/test.txt", size = 42 };

        var jobId = await _repository.CreateAsync("upload", parameters, Guid.NewGuid());

        var db = _multiplexer.GetDatabase();
        var raw = await db.HashGetAsync($"job:{jobId}", "parameters");

        var parsed = JsonDocument.Parse(raw.ToString());
        Assert.Equal("/files/test.txt", parsed.RootElement.GetProperty("source").GetString());
        Assert.Equal(42, parsed.RootElement.GetProperty("size").GetInt32());
    }
}
