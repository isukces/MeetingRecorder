using MeetingRecorder.Settings;

namespace MeetingRecorder.Recording;

/// <summary>
///     Immutable description of a single recording session: devices, routing and output parameters.
/// </summary>
public sealed record RecordingPlan
{
    /// <summary>Target file path including extension.</summary>
    public required string FilePath { get; init; }

    /// <summary>Container format.</summary>
    public required RecordingFormat Format { get; init; }

    /// <summary>Routing mode deciding the channel layout.</summary>
    public required AudioRoutingMode RoutingMode { get; init; }

    /// <summary>Identifier of the microphone device; empty means the microphone is not recorded.</summary>
    public required string MicrophoneDeviceId { get; init; }

    /// <summary>Identifier of the output device to capture in loopback; empty means system audio is not recorded.</summary>
    public required string SystemAudioDeviceId { get; init; }

    /// <summary>Microphone gain multiplier (1.0 = 100%).</summary>
    public double MicrophoneGain { get; init; } = 1.0;

    /// <summary>System audio gain multiplier (1.0 = 100%).</summary>
    public double SystemAudioGain { get; init; } = 1.0;

    /// <summary>Whether the microphone signal is excluded from the recording.</summary>
    public bool MicrophoneMuted { get; init; }

    /// <summary>Whether the system audio signal is excluded from the recording.</summary>
    public bool SystemAudioMuted { get; init; }

    /// <summary>Target MP3 bitrate in kbit/s; ignored for WAV.</summary>
    public int Mp3BitrateKbps { get; init; } = 192;

    /// <summary>Sample rate of the recorded stream.</summary>
    public int SampleRate { get; init; } = 48_000;
}
