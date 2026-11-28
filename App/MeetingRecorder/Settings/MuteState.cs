namespace MeetingRecorder.Settings;

/// <summary>
///     Mute state for a single audio source.
/// </summary>
public readonly record struct MuteState
{
    public MuteState(bool isMuted)
    {
        IsMuted = isMuted;
    }

    public bool IsMuted { get; }

    public static MuteState Unmuted => new(false);

    public static MuteState Muted => new(true);
}
