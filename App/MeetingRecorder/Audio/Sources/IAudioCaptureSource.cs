namespace MeetingRecorder.Audio.Sources;

/// <summary>
///     A single capture source (microphone or system audio) delivering mono float samples.
///     The interface describes the read side only - opening and closing the device is the
///     responsibility of the concrete source.
/// </summary>
public interface IAudioCaptureSource
{
    /// <summary>
    ///     Read mono samples into the buffer. Returns the number of samples written;
    ///     a short result means the device did not deliver enough data yet.
    /// </summary>
    int ReadMono(Span<float> buffer);

    /// <summary>Whether the source currently has a usable device.</summary>
    bool HasDevice { get; }

    /// <summary>
    ///     Whether the source is quiet and produces no data on its own. A loopback of an
    ///     output device is silent while nothing is played back, and it raises no events
    ///     at all in that time. Such a source must not hold back the recording.
    /// </summary>
    bool IsSilent { get; }
}
