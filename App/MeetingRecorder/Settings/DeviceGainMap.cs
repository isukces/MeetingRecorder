namespace MeetingRecorder.Settings;

/// <summary>
///     Gain values remembered per audio device. Every device can have its own gain level,
///     so the value is stored under the device identifier instead of a single global setting.
/// </summary>
public sealed class DeviceGainMap
{
    /// <summary>
    ///     Returns the gain remembered for the device or the fallback when the device is unknown.
    /// </summary>
    public double GetOrDefault(string deviceId, double fallback)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return fallback;
        }

        foreach (var entry in Values)
        {
            if (string.Equals(entry.Key, deviceId, StringComparison.OrdinalIgnoreCase))
            {
                return entry.Value;
            }
        }

        return fallback;
    }

    /// <summary>
    ///     Remembers the gain of the device, replacing the previous value of the same device.
    /// </summary>
    public void Set(string deviceId, double percent)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return;
        }

        foreach (var key in Values.Keys.ToList())
        {
            if (string.Equals(key, deviceId, StringComparison.OrdinalIgnoreCase))
            {
                Values.Remove(key);
            }
        }

        Values[deviceId] = percent;
    }

    /// <summary>
    ///     Raw values as persisted in the JSON configuration. The key is the audio device identifier.
    /// </summary>
    public Dictionary<string, double> Values { get; set; } = new();
}
