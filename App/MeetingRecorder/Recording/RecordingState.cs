namespace MeetingRecorder.Recording;

/// <summary>
///     States of the recording state machine.
/// </summary>
public enum RecordingState
{
    Idle,
    Recording,
    Paused,
    Stopping,
    Error
}
