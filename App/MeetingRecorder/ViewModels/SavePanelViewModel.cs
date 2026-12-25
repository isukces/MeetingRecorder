using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using MeetingRecorder.Settings;
using MeetingRecorder.Texts;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     ViewModel for the output panel: output folder, format, file name and folder actions.
/// </summary>
public sealed class SavePanelViewModel : INotifyPropertyChanged, ITranslationAware
{
    public SavePanelViewModel(
        Func<SettingsViewModel, bool> showSettings,
        Action<string> reportError,
        Action<string> showPostRecordingAction,
        Func<string, bool>? applyLanguage = null)
    {
        _showSettings = showSettings ?? throw new ArgumentNullException(nameof(showSettings));
        _reportError  = reportError ?? throw new ArgumentNullException(nameof(reportError));
        _showPostRecordingAction = showPostRecordingAction
                                ?? throw new ArgumentNullException(nameof(showPostRecordingAction));
        _applyLanguage = applyLanguage ?? (language => false);

        OpenFolderCommand = new RelayCommand(OpenFolder);
        SettingsCommand   = new RelayCommand(OpenSettings, () => CanChange);

        _externalActionsCommand = new RelayCommand(OpenExternalActions, () => HasLastRecording);
    }

    public void ApplyToSettings(RecordingSettings settings)
    {
        settings.OutputFolder = _outputFolder;
        settings.Format       = _format;
        settings.ExternalActions = new List<ExternalAction>(_externalActions);
        settings.LastRecordingFile = _lastRecordingFile;
        settings.Language = _language;
    }

    /// <summary>Remembers the language shown in the settings dialog.</summary>
    public void SetLanguage(string? language)
    {
        _language = TranslationService.Normalize(language);
    }

    /// <summary>Code of the language of the interface.</summary>
    public string Language => _language;

    /// <summary>Starts a new file name for the next recording.</summary>
    public void BeginNewRecording()
    {
        _recordingStarted = DateTime.Now;
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(FullPath));
    }

    /// <summary>
    ///     Remembers the file of the last finished recording, so the external actions
    ///     can be started again later without recording a new file.
    /// </summary>
    public void SetLastRecordingFile(string filePath)
    {
        _lastRecordingFile = filePath;
        OnPropertyChanged(nameof(LastRecordingFile));
        OnPropertyChanged(nameof(LastRecordingName));
        OnPropertyChanged(nameof(HasLastRecording));
        _externalActionsCommand.RaiseCanExecuteChanged();
    }

    public void LoadFromSettings(RecordingSettings settings)
    {
        _outputFolder = string.IsNullOrWhiteSpace(settings.OutputFolder)
            ? DefaultPaths.DefaultOutputFolder
            : settings.OutputFolder;
        _format = settings.Format;
        _language = TranslationService.Normalize(settings.Language);
        _externalActions = new List<ExternalAction>(settings.ExternalActions ?? new List<ExternalAction>());

        // Referencja do ostatniego nagrania jest odtwarzana z konfiguracji, więc
        // przycisk akcji zewnętrznych działa już po uruchomieniu programu.
        _lastRecordingFile = settings.LastRecordingFile ?? string.Empty;

        if (string.IsNullOrWhiteSpace(_lastRecordingFile))
        {
            // Konfiguracja sprzed dodania referencji nie zawiera ścieżki, więc
            // ostatnie nagranie jest szukane w folderze nagrań.
            _lastRecordingFile = FindLatestRecording(_outputFolder);
        }

        OnPropertyChanged(nameof(OutputFolder));
        OnPropertyChanged(nameof(Format));
        OnPropertyChanged(nameof(FormatLabel));
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(FullPath));
        OnPropertyChanged(nameof(LastRecordingFile));
        OnPropertyChanged(nameof(LastRecordingName));
        OnPropertyChanged(nameof(HasLastRecording));
        _externalActionsCommand.RaiseCanExecuteChanged();
    }

    /// <summary>
    ///     Finds the newest recording in the given folder. The search is used when the
    ///     configuration does not contain the reference to the last recording.
    /// </summary>
    private static string FindLatestRecording(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return string.Empty;
        }

        try
        {
            var latest = new DirectoryInfo(folder)
                .GetFiles("Meeting_*.*")
                .Where(file => file.Extension is ".wav" or ".mp3")
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .FirstOrDefault();

            return latest?.FullName ?? string.Empty;
        }
        catch (IOException)
        {
            return string.Empty;
        }
        catch (UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>Opens the window with the actions available for the last recording.</summary>
    private void OpenExternalActions()
    {
        if (!HasLastRecording)
        {
            return;
        }

        _showPostRecordingAction(_lastRecordingFile);
    }

    private void OpenFolder()
    {
        if (string.IsNullOrWhiteSpace(_outputFolder))
        {
            return;
        }

        try
        {
            if (!Directory.Exists(_outputFolder))
            {
                // The folder is created by the application, so it can be opened right away.
                Directory.CreateDirectory(_outputFolder);
            }

            var startInfo = new ProcessStartInfo
            {
                FileName        = _outputFolder,
                UseShellExecute = true
            };

            Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            _reportError(ex.Message);
        }
    }

    private void OpenSettings()
    {
        var model = new SettingsViewModel(_format, _outputFolder, _externalActions, _language);
        if (!_showSettings(model))
        {
            return;
        }

        SetFormat(model.Format);
        SetOutputFolder(model.Folder);
        ExternalActions = model.ExternalActions;

        // Język jest stosowany dopiero po zamknięciu okna, żeby zmiana nie
        // przeskakiwała w trakcie edycji pozostałych ustawień.
        if (_applyLanguage(model.Language))
        {
            _language = model.Language;
        }
    }

    /// <summary>Updates the channel summary after the routing mode changed.</summary>
    public void SetChannelCount(int channelCount)
    {
        var label = channelCount == 1
            ? MixerTexts.ChannelCountMono.Value
            : MixerTexts.ChannelCountStereo.Value;
        if (ChannelCountLabel == label)
        {
            return;
        }

        ChannelCountLabel = label;
        OnPropertyChanged(nameof(ChannelCountLabel));
        OnPropertyChanged(nameof(FormatLabel));
    }

    /// <summary>External programs offered after the recording has been finished.</summary>
    public List<ExternalAction> ExternalActions
    {
        get => _externalActions;
        set
        {
            _externalActions = value ?? new List<ExternalAction>();
            OnPropertyChanged();
            OnPropertyChanged(nameof(ExternalActionsSummary));
        }
    }

    /// <summary>Short summary of the configured programs shown in the output panel.</summary>
    public string ExternalActionsSummary => _externalActions.Count == 0
        ? OutputTexts.NoExternalActions.Value
        : string.Format(OutputTexts.ExternalActionsCountPar.Value, _externalActions.Count);

    /// <summary>Announces the change of the language to the bound texts.</summary>
    public void RefreshTranslations()
    {
        OnPropertyChanged(nameof(ExternalActionsSummary));
        OnPropertyChanged(nameof(LastRecordingLabel));
    }

    public void SetFormat(RecordingFormat format)
    {
        Format = format;
    }

    public void SetOutputFolder(string folder)
    {
        OutputFolder = folder;
    }

    /// <summary>
    ///     Normalizes the output folder and creates it when it does not exist yet.
    ///     Returns false when the folder cannot be used.
    /// </summary>
    public bool TryPrepareOutputFolder(out string? error)
    {
        error = null;

        if (!OutputFolderService.TryPrepare(_outputFolder, out var normalized, out error))
        {
            return false;
        }

        if (!string.Equals(normalized, _outputFolder, StringComparison.Ordinal))
        {
            _outputFolder = normalized;
            OnPropertyChanged(nameof(OutputFolder));
            OnPropertyChanged(nameof(FullPath));
        }

        return true;
    }

    public string OutputFolder
    {
        get => _outputFolder;
        set
        {
            if (_outputFolder == value)
            {
                return;
            }

            _outputFolder = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FullPath));
        }
    }

    public RecordingFormat Format
    {
        get => _format;
        set
        {
            if (_format == value)
            {
                return;
            }

            _format = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FormatLabel));
            OnPropertyChanged(nameof(FileName));
            OnPropertyChanged(nameof(FullPath));
        }
    }

    /// <summary>Name of the file that the next recording will be written to.</summary>
    public string FileName => $"Meeting_{_recordingStarted:yyyy-MM-dd_HH-mm-ss}.{Extension}";

    /// <summary>Full path of the file that the next recording will be written to.</summary>
    public string FullPath => string.IsNullOrWhiteSpace(_outputFolder) ? FileName : Path.Combine(_outputFolder, FileName);

    /// <summary>Summary of the container, sample rate and channel count.</summary>
    public string FormatLabel => $"{Format.ToString().ToUpperInvariant()} · 48 kHz · {ChannelCountLabel}";

    /// <summary>Label describing the channel count; kept in sync by the composition root.</summary>
    public string ChannelCountLabel { get; private set; } = "STEREO · 2 CH";

    /// <summary>Output settings cannot be changed while a recording is running or being finalized.</summary>
    public bool CanChange
    {
        get => _canChange;
        set
        {
            if (_canChange == value)
            {
                return;
            }

            _canChange = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Full path of the last finished recording, empty when there is none.</summary>
    public string LastRecordingFile => _lastRecordingFile;

    /// <summary>Name of the last finished recording shown in the output panel.</summary>
    public string LastRecordingName => string.IsNullOrWhiteSpace(_lastRecordingFile)
        ? string.Empty
        : Path.GetFileName(_lastRecordingFile);

    /// <summary>Label of the last finished recording with its name.</summary>
    public string LastRecordingLabel => string.IsNullOrWhiteSpace(LastRecordingName)
        ? string.Empty
        : string.Format(OutputTexts.LastRecordingPar.Value, LastRecordingName);

    /// <summary>True when a finished recording is available for the external actions.</summary>
    public bool HasLastRecording => !string.IsNullOrWhiteSpace(_lastRecordingFile);

    public ICommand OpenFolderCommand { get; }

    public ICommand SettingsCommand { get; }

    /// <summary>Opens the window with the actions available for the last recording.</summary>
    public ICommand ExternalActionsCommand => _externalActionsCommand;

    private string Extension => _format == RecordingFormat.Mp3 ? "mp3" : "wav";

    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly Func<SettingsViewModel, bool> _showSettings;
    private readonly Action<string> _reportError;
    private readonly Action<string> _showPostRecordingAction;
    private readonly Func<string, bool> _applyLanguage;
    private readonly RelayCommand _externalActionsCommand;
    private string _lastRecordingFile = string.Empty;
    private string _language = TranslationService.PolishLanguage;

    private string _outputFolder = string.Empty;
    private List<ExternalAction> _externalActions = new();
    private RecordingFormat _format = RecordingFormat.Wav;
    private DateTime _recordingStarted = DateTime.Now;
    private bool _canChange = true;
}
