using MeetingRecorder.Recording;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the recording lifecycle state machine.
/// </summary>
public sealed class RecordingStateMachineTests
{
    [Fact]
    public void T01_InitialState_ShouldBeIdle()
    {
        var machine = new RecordingStateMachine();

        Assert.Equal(RecordingState.Idle, machine.Current);
    }

    [Fact]
    public void T02_TryStart_ShouldMoveToRecording()
    {
        var machine = new RecordingStateMachine();

        Assert.True(machine.TryStart());
        Assert.Equal(RecordingState.Recording, machine.Current);
    }

    [Fact]
    public void T03_TryStartTwice_ShouldBeRejected()
    {
        var machine = new RecordingStateMachine();
        machine.TryStart();

        Assert.False(machine.TryStart());
        Assert.Equal(RecordingState.Recording, machine.Current);
    }

    [Fact]
    public void T04_PauseAndResume_ShouldFollowTheExpectedOrder()
    {
        var machine = new RecordingStateMachine();
        machine.TryStart();

        Assert.True(machine.TryPause());
        Assert.Equal(RecordingState.Paused, machine.Current);

        Assert.True(machine.TryResume());
        Assert.Equal(RecordingState.Recording, machine.Current);
    }

    [Fact]
    public void T05_TryStop_ShouldMoveThroughStoppingToIdle()
    {
        var machine = new RecordingStateMachine();
        machine.TryStart();

        Assert.True(machine.TryStop());
        Assert.Equal(RecordingState.Stopping, machine.Current);

        Assert.True(machine.TryFinishStop());
        Assert.Equal(RecordingState.Idle, machine.Current);
    }

    [Fact]
    public void T06_TryReset_ShouldOnlyWorkFromErrorState()
    {
        var machine = new RecordingStateMachine();

        Assert.False(machine.TryReset());

        machine.TryStart();
        machine.TryFail();
        Assert.Equal(RecordingState.Error, machine.Current);

        Assert.True(machine.TryReset());
        Assert.Equal(RecordingState.Idle, machine.Current);
    }

    [Fact]
    public void T07_StateChanged_ShouldReportPreviousAndCurrentState()
    {
        var                             machine  = new RecordingStateMachine();
        RecordingStateChangedEventArgs? captured = null;
        machine.StateChanged += (_, e) => captured = e;

        machine.TryStart();

        Assert.NotNull(captured);
        Assert.Equal(RecordingState.Idle, captured.Previous);
        Assert.Equal(RecordingState.Recording, captured.Current);
    }
}
