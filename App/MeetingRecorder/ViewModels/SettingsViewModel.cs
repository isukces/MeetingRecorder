using MeetingRecorder.Settings;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     Model of the recording settings dialog: output format and folder.
/// </summary>
public sealed class SettingsViewModel
{
    public SettingsViewModel(RecordingFormat format, string folder)
    {
        _format = format;
        _folder = folder;
    }

    /// <summary>Formats offered by the dialog.</summary>
    public IReadOnlyList<string> Formats { get; } = new[] { "WAV", "MP3" };

    public RecordingFormat Format
    {
        get => _format;
        set => _format = value;
    }

    public string Folder
    {
        get => _folder;
        set => _folder = value;
    }

    /// <summary>Name of the format matching <see cref="Format" />.</summary>
    public string FormatName => _format == RecordingFormat.Mp3 ? "MP3" : "WAV";

    private RecordingFormat _format;
    private string _folder;
}
