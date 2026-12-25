using System.ComponentModel;
using System.Runtime.CompilerServices;
using MeetingRecorder.Settings;
using MeetingRecorder.Texts;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     Model of the recording settings dialog: output format, folder, language and the
///     list of external programs offered after the recording has been finished.
/// </summary>
public sealed class SettingsViewModel : INotifyPropertyChanged, ITranslationAware
{
    public SettingsViewModel(
        RecordingFormat format,
        string folder,
        IEnumerable<ExternalAction>? externalActions = null,
        string? language = null)
    {
        _format = format;
        _folder = folder;
        _language = TranslationService.Normalize(language);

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
        ? OutputTexts.NoExternalActions.Value
        : string.Format(OutputTexts.ExternalActionsCountPar.Value, ExternalActionsEditor.Items.Count);

    /// <summary>Languages offered in the language selector.</summary>
    public IReadOnlyList<LanguageOption> Languages { get; } = new[]
    {
        new LanguageOption(TranslationService.PolishLanguage, SettingsTexts.LanguagePolish.Value),
        new LanguageOption(TranslationService.EnglishLanguage, SettingsTexts.LanguageEnglish.Value)
    };

    /// <summary>Code of the currently selected language.</summary>
    public string Language
    {
        get => _language;
        set
        {
            var code = TranslationService.Normalize(value);
            if (_language == code)
            {
                return;
            }

            _language = code;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedLanguage));
        }
    }

    /// <summary>Selected language shown in the language selector.</summary>
    public LanguageOption? SelectedLanguage
    {
        get => Languages.FirstOrDefault(option => option.Code == _language);
        set
        {
            if (value is null)
            {
                return;
            }

            Language = value.Code;
        }
    }

    /// <summary>Announces the change of the language to the bound texts.</summary>
    public void RefreshTranslations()
    {
        OnPropertyChanged(nameof(ExternalActionsSummary));
        OnPropertyChanged(nameof(Languages));
        OnPropertyChanged(nameof(SelectedLanguage));
    }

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
    private string _language = TranslationService.PolishLanguage;
}

/// <summary>A language offered in the language selector.</summary>
/// <param name="Code">Code of the language used in the configuration file.</param>
/// <param name="Name">Name of the language shown to the user.</param>
public sealed record LanguageOption(string Code, string Name);
