using System.ComponentModel;
using System.Runtime.CompilerServices;
using MeetingRecorder.Settings;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     Model of the recording settings dialog: output format, folder and the list of
///     external programs offered after the recording has been finished.
/// </summary>
public sealed class SettingsViewModel : INotifyPropertyChanged
{
    public SettingsViewModel(RecordingFormat format, string folder, IEnumerable<ExternalAction>? externalActions = null)
    {
        _format = format;
        _folder = folder;

        ExternalActionsEditor = new ExternalActionsEditorViewModel(externalActions);
        ExternalActionsEditor.PropertyChanged += OnEditorChanged;
    }

    /// <summary>Formats offered by the dialog.</summary>
    public IReadOnlyList<string> Formats { get; } = new[] { "WAV", "MP3" };

    /// <summary>Editor of the external programs.</summary>
    public ExternalActionsEditorViewModel ExternalActionsEditor { get; }

    /// <summary>External programs configured in the dialog.</summary>
    public List<ExternalAction> ExternalActions
    {
        get
        {
            ExternalActionsEditor.TryBuildActions(out var actions, out _);
            return actions;
        }
    }

    /// <summary>Short summary of the configured programs shown in the settings dialog.</summary>
    public string ExternalActionsSummary => ExternalActionsEditor.Items.Count == 0
        ? "Brak programów zewnętrznych"
        : $"Programy zewnętrzne: {ExternalActionsEditor.Items.Count}";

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

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnEditorChanged(object? sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(ExternalActionsSummary));
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private RecordingFormat _format;
    private string _folder;
}
