using PortalJobSystem.JobsService.Models;

namespace PortalJobSystem.JobsService.UnitTests;

public sealed class StateMachineTests
{
    [Theory]
    [InlineData(JobState.Submitted, JobState.Processing, true)]
    [InlineData(JobState.Processing, JobState.Completed, true)]
    [InlineData(JobState.Processing, JobState.Failed, true)]
    [InlineData(JobState.Submitted, JobState.Submitted, false)]
    [InlineData(JobState.Submitted, JobState.Completed, false)]
    [InlineData(JobState.Submitted, JobState.Failed, false)]
    [InlineData(JobState.Processing, JobState.Submitted, false)]
    [InlineData(JobState.Processing, JobState.Processing, false)]
    [InlineData(JobState.Completed, JobState.Submitted, false)]
    [InlineData(JobState.Completed, JobState.Processing, false)]
    [InlineData(JobState.Completed, JobState.Completed, false)]
    [InlineData(JobState.Completed, JobState.Failed, false)]
    [InlineData(JobState.Failed, JobState.Submitted, false)]
    [InlineData(JobState.Failed, JobState.Processing, false)]
    [InlineData(JobState.Failed, JobState.Completed, false)]
    [InlineData(JobState.Failed, JobState.Failed, false)]
    public void IsValidTransition_FullMatrix_ReturnsExpected(
        JobState from, JobState to, bool expected)
    {
        Assert.Equal(expected, StateMachine.IsValidTransition(from, to));
    }
}
