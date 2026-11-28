using NAudio.CoreAudioApi;

namespace MeetingRecorder.Audio.Devices;

/// <summary>
///     Device enumeration backed by the Windows Core Audio API (MMDeviceEnumerator).
/// </summary>
public sealed class AudioDeviceService : IAudioDeviceService
{
    public AudioDeviceService()
    {
        _enumerator = new MMDeviceEnumerator();
    }

    /// <summary>
    ///     Removes the instance number that some drivers prepend to the friendly name (for example "2- USB Audio Device").
    /// </summary>
    private static string CleanFriendlyName(string name)
    {
        var cleaned   = name.Trim();
        var dashIndex = cleaned.IndexOf('-');
        if (dashIndex is > 0 and <= 2 && int.TryParse(cleaned[..dashIndex], out _))
        {
            cleaned = cleaned[(dashIndex + 1)..].Trim();
        }

        return string.IsNullOrWhiteSpace(cleaned) ? name.Trim() : cleaned;
    }

    private static AudioDeviceInfo? ToInfo(MMDevice device, string? defaultId)
    {
        try
        {
            var name = device.FriendlyName;
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            name = CleanFriendlyName(name);

            var id        = device.ID;
            var isDefault = !string.IsNullOrEmpty(defaultId) && string.Equals(id, defaultId, StringComparison.OrdinalIgnoreCase);
            return new AudioDeviceInfo(id, name, isDefault);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private IReadOnlyList<AudioDeviceInfo> Collect(DataFlow flow)
    {
        var result    = new List<AudioDeviceInfo>();
        var defaultId = TryGetDefaultId(flow);

        MMDeviceCollection devices;
        try
        {
            devices = _enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active);
        }
        catch (Exception)
        {
            return result;
        }

        foreach (var device in devices)
        {
            var info = ToInfo(device, defaultId);
            if (info is not null)
            {
                result.Add(info);
            }
        }

        return result;
    }

    public IReadOnlyList<AudioDeviceInfo> GetMicrophones()
    {
        return Collect(DataFlow.Capture);
    }

    public IReadOnlyList<AudioDeviceInfo> GetSpeakers()
    {
        return Collect(DataFlow.Render);
    }

    private string? TryGetDefaultId(DataFlow flow)
    {
        try
        {
            var device = _enumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia);
            return device.ID;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private readonly MMDeviceEnumerator _enumerator;
}
