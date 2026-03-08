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

    [Theory]
    [InlineData(JobState.Submitted)]
    [InlineData(JobState.Processing)]
    [InlineData(JobState.Completed)]
    [InlineData(JobState.Failed)]
    public void SameState_Transitions_AreAlwaysInvalid(JobState state)
    {
        Assert.False(StateMachine.IsValidTransition(state, state));
    }

    [Theory]
    [InlineData(JobState.Submitted)]
    [InlineData(JobState.Processing)]
    [InlineData(JobState.Completed)]
    [InlineData(JobState.Failed)]
    public void TerminalState_Completed_RejectsAllTransitions(JobState target)
    {
        Assert.False(StateMachine.IsValidTransition(JobState.Completed, target));
    }

    [Theory]
    [InlineData(JobState.Submitted)]
    [InlineData(JobState.Processing)]
    [InlineData(JobState.Completed)]
    [InlineData(JobState.Failed)]
    public void TerminalState_Failed_RejectsAllTransitions(JobState target)
    {
        Assert.False(StateMachine.IsValidTransition(JobState.Failed, target));
    }

    [Fact]
    public void Submitted_OnlyAllowsProcessing()
    {
        Assert.True(StateMachine.IsValidTransition(JobState.Submitted, JobState.Processing));
        Assert.False(StateMachine.IsValidTransition(JobState.Submitted, JobState.Completed));
        Assert.False(StateMachine.IsValidTransition(JobState.Submitted, JobState.Failed));
        Assert.False(StateMachine.IsValidTransition(JobState.Submitted, JobState.Submitted));
    }

    [Fact]
    public void Processing_OnlyAllowsCompletedOrFailed()
    {
        Assert.True(StateMachine.IsValidTransition(JobState.Processing, JobState.Completed));
        Assert.True(StateMachine.IsValidTransition(JobState.Processing, JobState.Failed));
        Assert.False(StateMachine.IsValidTransition(JobState.Processing, JobState.Submitted));
        Assert.False(StateMachine.IsValidTransition(JobState.Processing, JobState.Processing));
    }

    [Theory]
    [InlineData(JobState.Submitted)]
    [InlineData(JobState.Processing)]
    [InlineData(JobState.Completed)]
    [InlineData(JobState.Failed)]
    public void NoState_CanTransitionTo_Submitted(JobState from)
    {
        Assert.False(StateMachine.IsValidTransition(from, JobState.Submitted));
    }
}
