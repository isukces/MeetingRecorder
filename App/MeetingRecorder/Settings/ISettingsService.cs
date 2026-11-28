namespace MeetingRecorder.Settings;

/// <summary>
///     I/O abstraction for recording settings persistence.
/// </summary>
public interface ISettingsService
{
    /// <summary>Load settings from disk. Returns defaults if the file is missing or unreadable.</summary>
    RecordingSettings Load();

    /// <summary>Persist settings to disk.</summary>
    void Save(RecordingSettings settings);
}
