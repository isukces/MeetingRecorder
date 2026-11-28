namespace MeetingRecorder.Settings;

/// <summary>
///     Routing mode deciding how microphone and system audio are placed in the recorded file.
/// </summary>
public enum AudioRoutingMode
{
    /// <summary>Microphone in the left channel, system audio in the right channel.</summary>
    StereoMicrophoneLeftSystemRight = 0,

    /// <summary>Both sources mixed into a single mono channel with clipping protection.</summary>
    MonoMix = 1
}
