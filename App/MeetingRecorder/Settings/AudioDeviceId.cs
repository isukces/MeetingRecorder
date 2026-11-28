namespace MeetingRecorder.Settings;

/// <summary>
///     Strongly-typed identifier for an audio device.
/// </summary>
public readonly record struct AudioDeviceId(string Value)
{
    public static implicit operator string(AudioDeviceId id)
    {
        return id.Value;
    }

    public static implicit operator AudioDeviceId(string value)
    {
        return new AudioDeviceId(value);
    }

    public static AudioDeviceId None => new(string.Empty);
}
