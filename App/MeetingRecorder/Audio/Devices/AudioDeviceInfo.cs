namespace MeetingRecorder.Audio.Devices;

/// <summary>
///     Information about an audio device.
/// </summary>
public sealed record AudioDeviceInfo(string Id, string Name, bool IsDefault);
