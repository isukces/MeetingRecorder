namespace MeetingRecorder.Recording;

/// <summary>
///     Explicit state machine for recording lifecycle.
/// </summary>
public sealed class RecordingStateMachine
{
    private bool Transition(RecordingState target, params RecordingState[] allowedSources)
    {
        if (!allowedSources.Contains(Current))
        {
            return false;
        }

        var previous = Current;
        Current = target;
        StateChanged?.Invoke(this, new RecordingStateChangedEventArgs(previous, target));
        return true;
    }

    public bool TryFail()
    {
        return Transition(RecordingState.Error, RecordingState.Recording, RecordingState.Paused, RecordingState.Stopping);
    }

    public bool TryFinishStop()
    {
        return Transition(RecordingState.Idle, RecordingState.Stopping);
    }

    public bool TryPause()
    {
        return Transition(RecordingState.Paused, RecordingState.Recording);
    }

    public bool TryReset()
    {
        return Transition(RecordingState.Idle, RecordingState.Error);
    }

    public bool TryResume()
    {
        return Transition(RecordingState.Recording, RecordingState.Paused);
    }

    public bool TryStart()
    {
        return Transition(RecordingState.Recording, RecordingState.Idle);
    }

    public bool TryStop()
    {
        return Transition(RecordingState.Stopping, RecordingState.Recording, RecordingState.Paused);
    }

    public RecordingState Current { get; private set; } = RecordingState.Idle;

    public event EventHandler<RecordingStateChangedEventArgs>? StateChanged;
}

/// <summary>
///     Event args for recording state changes.
/// </summary>
public sealed class RecordingStateChangedEventArgs : EventArgs
{
    public RecordingStateChangedEventArgs(RecordingState previous, RecordingState current)
    {
        Previous = previous;
        Current  = current;
    }

    public RecordingState Previous { get; }

    public RecordingState Current { get; }
}
