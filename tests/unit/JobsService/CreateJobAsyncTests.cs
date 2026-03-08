using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using PortalJobSystem.JobsService.Sql;
using StackExchange.Redis;

namespace PortalJobSystem.JobsService.UnitTests;

public sealed class CreateJobAsyncTests
{
    private readonly IConnectionMultiplexer _multiplexer;
    private readonly IDatabase _database;
    private readonly ITransaction _transaction;
    private readonly IJobsService _sut;

    public CreateJobAsyncTests()
    {
        _multiplexer = Substitute.For<IConnectionMultiplexer>();
        _database = Substitute.For<IDatabase>();
        _transaction = Substitute.For<ITransaction>();
        _multiplexer.GetDatabase(Arg.Any<int>(), Arg.Any<object?>()).Returns(_database);
        _database.CreateTransaction(Arg.Any<object?>()).Returns(_transaction);
        _transaction.ExecuteAsync(Arg.Any<CommandFlags>()).Returns(true);

        var redisRepo = new RedisJobRepository(_multiplexer, new RedisJobRepository.Options(24));
        var sqlReader = new SqlJobFallbackReader(new SqlJobFallbackReader.Options("Server=fake"));
        var logger = NullLogger<PortalJobSystem.JobsService.JobsService>.Instance;

        _sut = new PortalJobSystem.JobsService.JobsService(redisRepo, sqlReader, logger);
    }

    [Fact]
    public async Task CreateJobAsync_ValidParams_ReturnsNonEmptyGuid()
    {
        var jobId = await _sut.CreateJobAsync("move", new { source = "/a" }, Guid.NewGuid());

        Assert.NotEqual(Guid.Empty, jobId);
    }

    [Fact]
    public async Task CreateJobAsync_ValidParams_StoresHashWithSubmittedState()
    {
        var correlationId = Guid.NewGuid();

        var jobId = await _sut.CreateJobAsync("upload", new { file = "test.txt" }, correlationId);

        await _transaction.Received(1).HashSetAsync(
            Arg.Is<RedisKey>(k => k.ToString().StartsWith("job:")),
            Arg.Is<HashEntry[]>(entries =>
                entries.Any(e => e.Name == "state" && e.Value == "Submitted") &&
                entries.Any(e => e.Name == "jobType" && e.Value == "upload") &&
                entries.Any(e => e.Name == "jobId") &&
                entries.Any(e => e.Name == "correlationId" && e.Value == correlationId.ToString()) &&
                entries.Any(e => e.Name == "parameters") &&
                entries.Any(e => e.Name == "createdAt") &&
                entries.Any(e => e.Name == "updatedAt")),
            Arg.Any<CommandFlags>());
    }

    [Fact]
    public async Task CreateJobAsync_ValidParams_SetsTtlOnKey()
    {
        await _sut.CreateJobAsync("delete", new { path = "/x" }, Guid.NewGuid());

        var call = _transaction.ReceivedCalls()
            .First(c => c.GetMethodInfo().Name == "KeyExpireAsync");
        var args = call.GetArguments();
        var key = (RedisKey)args[0]!;
        Assert.StartsWith("job:", key.ToString());

        // The TTL argument could be TimeSpan or TimeSpan? depending on overload
        var ttlArg = args[1];
        if (ttlArg is TimeSpan ts)
            Assert.Equal(TimeSpan.FromHours(24), ts);
        else if (ttlArg is DateTime dt)
            Assert.True(dt > DateTime.UtcNow);
    }

    [Fact]
    public async Task CreateJobAsync_ValidParams_SerializesParametersAsJson()
    {
        var parameters = new { source = "/files/doc.pdf", destination = "/archive" };

        await _sut.CreateJobAsync("move", parameters, Guid.NewGuid());

        await _transaction.Received(1).HashSetAsync(
            Arg.Any<RedisKey>(),
            Arg.Is<HashEntry[]>(entries =>
                entries.Any(e =>
                    e.Name == "parameters" &&
                    e.Value.ToString().Contains("doc.pdf"))),
            Arg.Any<CommandFlags>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateJobAsync_NullOrEmptyJobType_ThrowsArgumentException(string? jobType)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _sut.CreateJobAsync(jobType!, new { }, Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateJobAsync_NullParameters_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => _sut.CreateJobAsync("move", null!, Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateJobAsync_TimestampsAreUtcAndRecent()
    {
        var before = DateTimeOffset.UtcNow;

        await _sut.CreateJobAsync("create", new { name = "folder" }, Guid.NewGuid());

        var after = DateTimeOffset.UtcNow;

        var call = _transaction.ReceivedCalls()
            .First(c => c.GetMethodInfo().Name == "HashSetAsync");
        var entries = (HashEntry[])call.GetArguments()[1]!;
        var createdAt = entries.First(e => e.Name == "createdAt");
        var ts = DateTimeOffset.Parse(createdAt.Value.ToString());

        Assert.InRange(ts, before, after);
    }

    [Fact]
    public async Task CreateJobAsync_MultipleCalls_ReturnUniqueGuids()
    {
        var id1 = await _sut.CreateJobAsync("move", new { }, Guid.NewGuid());
        var id2 = await _sut.CreateJobAsync("move", new { }, Guid.NewGuid());

        Assert.NotEqual(id1, id2);
    }
}
