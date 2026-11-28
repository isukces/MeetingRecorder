namespace MeetingRecorder.Audio.Devices;

/// <summary>
///     Abstraction over audio device enumeration.
/// </summary>
public interface IAudioDeviceService
{
    /// <summary>List available microphones.</summary>
    IReadOnlyList<AudioDeviceInfo> GetMicrophones();

    /// <summary>List available speakers.</summary>
    IReadOnlyList<AudioDeviceInfo> GetSpeakers();
}
