namespace MeetingRecorder.Audio;

/// <summary>
///     Measurement-only audio level meter. Converts sample values to dBFS.
/// </summary>
public sealed class AudioLevelMeter : IAudioLevelMeter
{
    public void Update(double sampleValue)
    {
        var clamped = Math.Clamp(sampleValue, 0.0, 1.0);
        var dbfs    = clamped <= 0.0 ? MinDbfs : 20.0 * Math.Log10(clamped);
        dbfs = Math.Clamp(dbfs, MinDbfs, MaxDbfs);

        if (Math.Abs(dbfs - LevelDbfs) < 0.01)
        {
            return;
        }

        LevelDbfs = dbfs;
        LevelChanged?.Invoke(this, new AudioLevelChangedEventArgs(dbfs));
    }

    public double LevelDbfs { get; private set; } = MinDbfs;

    public event EventHandler<AudioLevelChangedEventArgs>? LevelChanged;

    public const double MinDbfs = -60.0;
    public const double MaxDbfs = 0.0;
}
