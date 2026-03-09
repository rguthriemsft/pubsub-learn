using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PortalJobSystem.JobsService;
using PortalJobSystem.JobsService.Models;
using PortalJobSystem.Workers.Pipeline;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class IdempotencyGuardTests
{
    private readonly IJobsService _jobsService = Substitute.For<IJobsService>();
    private readonly IdempotencyGuard _sut;

    public IdempotencyGuardTests()
    {
        _sut = new IdempotencyGuard(_jobsService, NullLogger<IdempotencyGuard>.Instance);
    }

    private static JobRecord CreateJobRecord(Guid jobId, JobState state) =>
        new()
        {
            JobId = jobId,
            JobType = "move",
            State = state,
            Parameters = JsonSerializer.SerializeToElement(new { }),
            CorrelationId = Guid.NewGuid(),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            Source = "redis"
        };

    [Fact]
    public async Task ShouldProcessAsync_JobInSubmittedState_ReturnsTrue()
    {
        var jobId = Guid.NewGuid();
        _jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns(CreateJobRecord(jobId, JobState.Submitted));

        var result = await _sut.ShouldProcessAsync(jobId, CancellationToken.None);

        Assert.True(result);
    }

    [Fact]
    public async Task ShouldProcessAsync_JobInProcessingState_ReturnsFalse()
    {
        var jobId = Guid.NewGuid();
        _jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns(CreateJobRecord(jobId, JobState.Processing));

        var result = await _sut.ShouldProcessAsync(jobId, CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task ShouldProcessAsync_JobInCompletedState_ReturnsFalse()
    {
        var jobId = Guid.NewGuid();
        _jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns(CreateJobRecord(jobId, JobState.Completed));

        var result = await _sut.ShouldProcessAsync(jobId, CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task ShouldProcessAsync_JobInFailedState_ReturnsFalse()
    {
        var jobId = Guid.NewGuid();
        _jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns(CreateJobRecord(jobId, JobState.Failed));

        var result = await _sut.ShouldProcessAsync(jobId, CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task ShouldProcessAsync_JobNotFound_ReturnsFalse()
    {
        var jobId = Guid.NewGuid();
        _jobsService.GetJobAsync(jobId, Arg.Any<CancellationToken>())
            .Returns((JobRecord?)null);

        var result = await _sut.ShouldProcessAsync(jobId, CancellationToken.None);

        Assert.False(result);
    }
}
