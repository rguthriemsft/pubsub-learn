using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Exceptions;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.JobsService.Redis;
using PortalJobSystem.JobsService.Sql;
using StackExchange.Redis;

namespace PortalJobSystem.JobsService.UnitTests;

public sealed class UpdateStateAsyncTests
{
    private readonly IConnectionMultiplexer _multiplexer;
    private readonly IDatabase _database;
    private readonly ITransaction _transaction;
    private readonly TestLogger<PortalJobSystem.JobsService.JobsService> _testLogger;
    private readonly IJobsService _sut;

    public UpdateStateAsyncTests()
    {
        _multiplexer = Substitute.For<IConnectionMultiplexer>();
        _database = Substitute.For<IDatabase>();
        _transaction = Substitute.For<ITransaction>();
        _multiplexer.GetDatabase(Arg.Any<int>(), Arg.Any<object?>()).Returns(_database);
        _database.CreateTransaction(Arg.Any<object?>()).Returns(_transaction);

        var redisRepo = new RedisJobRepository(_multiplexer, new RedisJobRepository.Options(24));
        var sqlReader = new SqlJobFallbackReader(new SqlJobFallbackReader.Options("Server=fake"));
        _testLogger = new TestLogger<PortalJobSystem.JobsService.JobsService>();

        _sut = new PortalJobSystem.JobsService.JobsService(redisRepo, sqlReader, _testLogger);
    }

    [Fact]
    public async Task UpdateStateAsync_SubmittedToProcessing_SucceedsWhenTransactionCommits()
    {
        var jobId = Guid.NewGuid();
        var key = $"job:{jobId}";

        _database.HashGetAsync(key, "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Submitted");
        _transaction.ExecuteAsync(Arg.Any<CommandFlags>()).Returns(true);

        await _sut.UpdateStateAsync(jobId, JobState.Processing);

        await _transaction.Received(1).ExecuteAsync(Arg.Any<CommandFlags>());
    }

    [Fact]
    public async Task UpdateStateAsync_ProcessingToCompleted_SetsResultData()
    {
        var jobId = Guid.NewGuid();
        var key = $"job:{jobId}";
        var resultData = new { url = "https://example.com/file.txt" };

        _database.HashGetAsync(key, "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Processing");
        _transaction.ExecuteAsync(Arg.Any<CommandFlags>()).Returns(true);

        await _sut.UpdateStateAsync(jobId, JobState.Completed, resultData);

        _ = _transaction.Received(1).HashSetAsync(
            key,
            Arg.Is<HashEntry[]>(entries =>
                entries.Any(e => e.Name == "state" && e.Value == "Completed") &&
                entries.Any(e => e.Name == "completedAt") &&
                entries.Any(e => e.Name == "result") &&
                entries.Any(e => e.Name == "updatedAt")),
            Arg.Any<CommandFlags>());
    }

    [Fact]
    public async Task UpdateStateAsync_ProcessingToFailed_SetsErrorData()
    {
        var jobId = Guid.NewGuid();
        var key = $"job:{jobId}";
        var errorData = new { message = "Something went wrong" };

        _database.HashGetAsync(key, "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Processing");
        _transaction.ExecuteAsync(Arg.Any<CommandFlags>()).Returns(true);

        await _sut.UpdateStateAsync(jobId, JobState.Failed, errorData);

        _ = _transaction.Received(1).HashSetAsync(
            key,
            Arg.Is<HashEntry[]>(entries =>
                entries.Any(e => e.Name == "state" && e.Value == "Failed") &&
                entries.Any(e => e.Name == "failedAt") &&
                entries.Any(e => e.Name == "error") &&
                entries.Any(e => e.Name == "updatedAt")),
            Arg.Any<CommandFlags>());
    }

    [Fact]
    public async Task UpdateStateAsync_InvalidTransition_ThrowsInvalidStateTransitionException()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Submitted");

        var ex = await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _sut.UpdateStateAsync(jobId, JobState.Completed));

        Assert.Equal(jobId, ex.JobId);
        Assert.Equal(JobState.Submitted, ex.CurrentState);
        Assert.Equal(JobState.Completed, ex.RequestedState);
    }

    [Fact]
    public async Task UpdateStateAsync_TerminalState_ThrowsInvalidStateTransitionException()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Completed");

        await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _sut.UpdateStateAsync(jobId, JobState.Processing));
    }

    [Fact]
    public async Task UpdateStateAsync_JobNotFound_ThrowsKeyNotFoundException()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns(RedisValue.Null);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.UpdateStateAsync(jobId, JobState.Processing));
    }

    [Fact]
    public async Task UpdateStateAsync_ConcurrentConflict_RetriesAndThrowsAfterMaxAttempts()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Submitted");
        _transaction.ExecuteAsync(Arg.Any<CommandFlags>()).Returns(false);

        var ex = await Assert.ThrowsAsync<ConcurrentStateTransitionException>(
            () => _sut.UpdateStateAsync(jobId, JobState.Processing));

        Assert.Equal(jobId, ex.JobId);
        Assert.Equal(3, ex.AttemptsExhausted);
    }

    [Fact]
    public async Task UpdateStateAsync_ConcurrentConflict_RetriesAndSucceedsOnSecondAttempt()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Submitted");

        _transaction.ExecuteAsync(Arg.Any<CommandFlags>())
            .Returns(false, true);

        await _sut.UpdateStateAsync(jobId, JobState.Processing);

        await _transaction.Received(2).ExecuteAsync(Arg.Any<CommandFlags>());
    }

    [Fact]
    public async Task UpdateStateAsync_RefreshesTtlOnSuccess()
    {
        var jobId = Guid.NewGuid();
        var key = $"job:{jobId}";

        _database.HashGetAsync(key, "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Submitted");
        _transaction.ExecuteAsync(Arg.Any<CommandFlags>()).Returns(true);

        await _sut.UpdateStateAsync(jobId, JobState.Processing);

        var calls = _transaction.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == "KeyExpireAsync")
            .ToList();
        Assert.Single(calls);

        var args = calls[0].GetArguments();
        Assert.Equal((RedisKey)key, (RedisKey)args[0]!);
    }

    [Fact]
    public async Task UpdateStateAsync_SuccessfulTransition_LogsInformationWithFromAndToState()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Submitted");
        _transaction.ExecuteAsync(Arg.Any<CommandFlags>()).Returns(true);

        await _sut.UpdateStateAsync(jobId, JobState.Processing);

        var infoEntry = Assert.Single(
            _testLogger.Entries.Where(e => e.Level == LogLevel.Information));
        Assert.Contains("Submitted", infoEntry.Message);
        Assert.Contains("Processing", infoEntry.Message);
        Assert.Contains(jobId.ToString(), infoEntry.Message);
    }

    [Fact]
    public async Task UpdateStateAsync_InvalidTransition_LogsWarningBeforeThrowing()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Submitted");

        await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _sut.UpdateStateAsync(jobId, JobState.Completed));

        var warningEntry = Assert.Single(
            _testLogger.Entries.Where(e => e.Level == LogLevel.Warning));
        Assert.Contains("Submitted", warningEntry.Message);
        Assert.Contains("Completed", warningEntry.Message);
        Assert.Contains(jobId.ToString(), warningEntry.Message);
    }

    [Fact]
    public async Task UpdateStateAsync_TerminalCompleted_LogsWarningForAllTargets()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Completed");

        await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _sut.UpdateStateAsync(jobId, JobState.Processing));

        var warningEntry = Assert.Single(
            _testLogger.Entries.Where(e => e.Level == LogLevel.Warning));
        Assert.Contains("Completed", warningEntry.Message);
        Assert.Contains("Processing", warningEntry.Message);
    }

    [Fact]
    public async Task UpdateStateAsync_TerminalFailed_LogsWarningForAllTargets()
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)"Failed");

        await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _sut.UpdateStateAsync(jobId, JobState.Submitted));

        var warningEntry = Assert.Single(
            _testLogger.Entries.Where(e => e.Level == LogLevel.Warning));
        Assert.Contains("Failed", warningEntry.Message);
        Assert.Contains("Submitted", warningEntry.Message);
    }

    [Theory]
    [InlineData("Completed", JobState.Submitted)]
    [InlineData("Completed", JobState.Processing)]
    [InlineData("Completed", JobState.Completed)]
    [InlineData("Completed", JobState.Failed)]
    [InlineData("Failed", JobState.Submitted)]
    [InlineData("Failed", JobState.Processing)]
    [InlineData("Failed", JobState.Completed)]
    [InlineData("Failed", JobState.Failed)]
    public async Task UpdateStateAsync_TerminalStates_RejectAllTransitions(
        string currentState, JobState targetState)
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)currentState);

        var ex = await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _sut.UpdateStateAsync(jobId, targetState));

        Assert.Equal(Enum.Parse<JobState>(currentState), ex.CurrentState);
        Assert.Equal(targetState, ex.RequestedState);
    }

    [Theory]
    [InlineData("Submitted", JobState.Submitted)]
    [InlineData("Processing", JobState.Processing)]
    [InlineData("Completed", JobState.Completed)]
    [InlineData("Failed", JobState.Failed)]
    public async Task UpdateStateAsync_SameState_ThrowsInvalidStateTransitionException(
        string currentState, JobState targetState)
    {
        var jobId = Guid.NewGuid();

        _database.HashGetAsync($"job:{jobId}", "state", Arg.Any<CommandFlags>())
            .Returns((RedisValue)currentState);

        await Assert.ThrowsAsync<InvalidStateTransitionException>(
            () => _sut.UpdateStateAsync(jobId, targetState));
    }
}
