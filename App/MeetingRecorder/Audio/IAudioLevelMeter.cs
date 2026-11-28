namespace MeetingRecorder.Audio;

/// <summary>
///     Measurement-only audio level meter. Does not know about WPF or UI.
/// </summary>
public interface IAudioLevelMeter
{
    /// <summary>Update the level from a RMS/peak sample value.</summary>
    void Update(double sampleValue);

    /// <summary>Current level in dBFS (range -60..0).</summary>
    double LevelDbfs { get; }

    /// <summary>Raised when the level changes.</summary>
    event EventHandler<AudioLevelChangedEventArgs>? LevelChanged;
}

/// <summary>
///     Event args for audio level changes.
/// </summary>
public sealed class AudioLevelChangedEventArgs : EventArgs
{
    public AudioLevelChangedEventArgs(double current)
    {
        Current = current;
    }

    public double Current { get; }
}
