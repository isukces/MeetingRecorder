using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using MeetingRecorder.Actions;
using MeetingRecorder.Audio;
using MeetingRecorder.Audio.Devices;
using MeetingRecorder.Errors;
using MeetingRecorder.Recording;
using MeetingRecorder.Settings;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     Thin composition root for the presentation layer. Composes sub-ViewModels.
/// </summary>
public sealed class MainViewModel : INotifyPropertyChanged
{
    public MainViewModel(
        IRecordingService recordingService,
        ISettingsService settingsService,
        IAudioDeviceService audioDeviceService,
        IAudioLevelMeter microphoneLevelMeter,
        IAudioLevelMeter speakerLevelMeter,
        IErrorHandler errorHandler,
        Func<SettingsViewModel, bool> showSettings,
        Func<PostRecordingActionViewModel, bool> showPostRecordingAction)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _errorHandler    = errorHandler ?? throw new ArgumentNullException(nameof(errorHandler));
        _showPostRecordingAction = showPostRecordingAction
                                  ?? throw new ArgumentNullException(nameof(showPostRecordingAction));

        Settings = _settingsService.Load();

        MicrophoneSource = new AudioSourceViewModel(
            isMicrophone: true,
            microphoneLevelMeter,
            recordingService,
            () => audioDeviceService.GetMicrophones(),
            s => s.MicrophoneDeviceId,
            (s, id) => s.MicrophoneDeviceId = id,
            s => s.MicrophoneGains,
            (s, g) => s.MicrophoneGains = g,
            s => s.MicrophoneMute,
            (s, m) => s.MicrophoneMute = m);

        SpeakerSource = new AudioSourceViewModel(
            isMicrophone: false,
            speakerLevelMeter,
            recordingService,
            () => audioDeviceService.GetSpeakers(),
            s => s.SpeakerDeviceId,
            (s, id) => s.SpeakerDeviceId = id,
            s => s.SpeakerGains,
            (s, g) => s.SpeakerGains = g,
            s => s.SpeakerMute,
            (s, m) => s.SpeakerMute = m);

        Mixer     = new AudioMixerViewModel(recordingService, Settings.RoutingMode);
        SavePanel = new SavePanelViewModel(showSettings, message => ShowError(message), ShowPostRecordingActions);

        MicrophoneSource.LoadFromSettings(Settings);
        SpeakerSource.LoadFromSettings(Settings);
        Mixer.LoadFromSettings(Settings);
        SavePanel.LoadFromSettings(Settings);
        SavePanel.SetChannelCount(Mixer.ChannelCount);

        // The recordings folder is prepared on startup, so the default folder
        // (documents / Meeting Recordings) exists even before the first recording.
        if (!SavePanel.TryPrepareOutputFolder(out var startupFolderError))
        {
            ShowError(startupFolderError);
        }

        RecordingControl = new RecordingControlViewModel(recordingService, CreatePlan, () => SourceCount > 0);

        recordingService.ErrorOccurred   += OnErrorOccurred;
        recordingService.RecordingCompleted += OnRecordingCompleted;
        RecordingControl.PropertyChanged += OnRecordingControlChanged;
        Mixer.PropertyChanged            += OnMixerChanged;
        MicrophoneSource.PropertyChanged += OnSourceChanged;
        SpeakerSource.PropertyChanged    += OnSourceChanged;

        ClearErrorCommand = new RelayCommand(ClearError);
    }

    public void ClearError()
    {
        ErrorMessage = null;
        OnPropertyChanged(nameof(ErrorMessage));
        RecordingControl.ResetAfterError();
    }

    private RecordingPlan? CreatePlan()
    {
        if (!SavePanel.TryPrepareOutputFolder(out var folderError))
        {
            ShowError(folderError);
            return null;
        }

        // The configuration is stored when the recording starts, so the choice of
        // devices, the mixer mode and the output format survive a crash.
        PersistSettings();

        SavePanel.BeginNewRecording();

        return new RecordingPlan
        {
            FilePath            = SavePanel.FullPath,
            Format              = SavePanel.Format,
            RoutingMode         = Mixer.Mode,
            MicrophoneDeviceId  = MicrophoneSource.SelectedDeviceId,
            SystemAudioDeviceId = SpeakerSource.SelectedDeviceId,
            MicrophoneGain      = MicrophoneSource.GainPercent / 100.0,
            SystemAudioGain     = SpeakerSource.GainPercent / 100.0,
            MicrophoneMuted     = MicrophoneSource.IsMuted,
            SystemAudioMuted    = SpeakerSource.IsMuted,
            Mp3BitrateKbps      = Settings.Mp3BitrateKbps,
            SampleRate          = 48_000
        };
    }

    /// <summary>
    ///     Offers the actions that may be performed on the saved audio file. The list of
    ///     external programs comes from the configuration read at startup.
    /// </summary>
    private void OnRecordingCompleted(object? sender, RecordingCompletedEventArgs e)
    {
        // Zapamiętany plik pozwala uruchomić te same działania jeszcze raz
        // z panelu pliku wyjściowego, także po ponownym uruchomieniu programu.
        SavePanel.SetLastRecordingFile(e.FilePath);
        PersistSettings();
        ShowPostRecordingActions(e.FilePath);
    }

    /// <summary>Shows the window with the actions available for the given audio file.</summary>
    private void ShowPostRecordingActions(string filePath)
    {
        var options = new List<PostRecordingActionOption>
        {
            new("Pokaż na dysku", "Otwiera folder z zapisanym plikiem audio.", () => ShowInFolder(filePath))
        };

        foreach (var action in SavePanel.ExternalActions)
        {
            if (string.IsNullOrWhiteSpace(action.Label))
            {
                continue;
            }

            var configured = action;
            options.Add(new PostRecordingActionOption(
                configured.Label,
                $"Uruchamia {Path.GetFileName(configured.ExecutablePath)} z plikiem audio.",
                () => RunExternalAction(configured, filePath)));
        }

        var model = new PostRecordingActionViewModel(filePath, options);
        _showPostRecordingAction(model);
    }

    /// <summary>Opens the folder with the saved audio file.</summary>
    private void ShowInFolder(string filePath)
    {
        var succeeded = _fileActions.TryShowInFolder(filePath, out var error);
        ThrowOnError(succeeded, error);
    }

    /// <summary>Starts the configured external program with the saved audio file.</summary>
    private void RunExternalAction(ExternalAction action, string filePath)
    {
        var succeeded = _fileActions.TryRunExternalAction(action, filePath, out var error);
        ThrowOnError(succeeded, error);
    }

    /// <summary>Reports a failed file action as an exception, so the dialog can show the reason.</summary>
    private static void ThrowOnError(bool succeeded, string? error)
    {
        if (!succeeded)
        {
            throw new InvalidOperationException(error ?? "Nie udało się wykonać działania.");
        }
    }

    private void OnErrorOccurred(object? sender, RecordingError error)
    {
        if (error.Code == RecordingErrorCode.None)
        {
            return;
        }

        ShowError(error.Message);
        _errorHandler.Handle(error);
    }

    private void OnMixerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AudioMixerViewModel.ChannelCount))
        {
            SavePanel.SetChannelCount(Mixer.ChannelCount);
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private void OnRecordingControlChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(RecordingControlViewModel.State))
        {
            return;
        }

        var canChange = RecordingControl.IsIdle;
        MicrophoneSource.SetCanChangeDevice(canChange);
        SpeakerSource.SetCanChangeDevice(canChange);
        SavePanel.CanChange = canChange;
    }

    /// <summary>Keeps the record button in sync with the availability of the audio sources.</summary>
    private void OnSourceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AudioSourceViewModel.HasDevice))
        {
            OnPropertyChanged(nameof(SourceCount));
            OnPropertyChanged(nameof(SourceCountText));
            RecordingControl.RefreshSourceAvailability();
        }
    }

    /// <summary>
    ///     Persists the current configuration, for example when the recording starts
    ///     or the application is closed.
    /// </summary>
    public void PersistSettings()
    {
        try
        {
            SaveSettings();
        }
        catch (Exception ex)
        {
            ShowError($"The configuration could not be saved: {ex.Message}");
        }
    }

    private void SaveSettings()
    {
        MicrophoneSource.ApplyToSettings(Settings);
        SpeakerSource.ApplyToSettings(Settings);
        Mixer.ApplyToSettings(Settings);
        SavePanel.ApplyToSettings(Settings);

        _settingsService.Save(Settings);
    }

    public void SaveWindowGeometry(WindowPosition position, WindowSize size)
    {
        Settings.WindowPosition = position;
        Settings.WindowSize     = size;
        _settingsService.Save(Settings);
    }

    private void ShowError(string message)
    {
        ErrorMessage = message;
        OnPropertyChanged(nameof(ErrorMessage));
    }

    public RecordingControlViewModel RecordingControl { get; }

    public AudioSourceViewModel MicrophoneSource { get; }

    public AudioSourceViewModel SpeakerSource { get; }

    public AudioMixerViewModel Mixer { get; }

    public SavePanelViewModel SavePanel { get; }

    public RecordingSettings Settings { get; }

    /// <summary>Number of sources with a usable device.</summary>
    public int SourceCount => (MicrophoneSource.HasDevice ? 1 : 0) + (SpeakerSource.HasDevice ? 1 : 0);

    /// <summary>Summary of the active sources shown in the footer.</summary>
    public string SourceCountText => $"{SourceCount} audio source{(SourceCount == 1 ? "" : "s")}";

    public string? ErrorMessage { get; private set; }

    public ICommand ClearErrorCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly ISettingsService _settingsService;
    private readonly IErrorHandler _errorHandler;
    private readonly Func<PostRecordingActionViewModel, bool> _showPostRecordingAction;
    private readonly AudioFileActions _fileActions = new();
}
