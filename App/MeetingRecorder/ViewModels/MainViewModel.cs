using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using iSukces.Translation;
using MeetingRecorder.Actions;
using MeetingRecorder.Audio;
using MeetingRecorder.Audio.Devices;
using MeetingRecorder.Errors;
using MeetingRecorder.Recording;
using MeetingRecorder.Settings;
using MeetingRecorder.Texts;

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
        TranslationService translationService,
        Func<SettingsViewModel, bool> showSettings,
        Func<PostRecordingActionViewModel, bool> showPostRecordingAction)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _errorHandler    = errorHandler ?? throw new ArgumentNullException(nameof(errorHandler));
        _translationService = translationService ?? throw new ArgumentNullException(nameof(translationService));
        _showPostRecordingAction = showPostRecordingAction
                                  ?? throw new ArgumentNullException(nameof(showPostRecordingAction));

        Settings = _settingsService.Load();

        // Język z konfiguracji jest wczytywany przed zbudowaniem modeli widoków,
        // żeby wszystkie teksty od razu miały właściwe brzmienie.
        _translationService.LoadLanguage(Settings.Language);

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
        SavePanel = new SavePanelViewModel(
            showSettings,
            message => ShowError(message),
            ShowPostRecordingActions,
            SetLanguage);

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

        _translationService.OnChangeTranslations += OnTranslationsChanged;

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
            new(
                ExternalActionsTexts.ShowInFolder.Value,
                ExternalActionsTexts.ShowInFolderDescription.Value,
                () => ShowInFolder(filePath))
        };

        foreach (var action in SavePanel.ExternalActions)
        {
            if (string.IsNullOrWhiteSpace(action.Label))
            {
                continue;
            }

            var configured = action;
            var description = string.Format(
                ExternalActionsTexts.RunProgramDescriptionPar.Value,
                Path.GetFileName(configured.ExecutablePath));
            options.Add(new PostRecordingActionOption(
                configured.Label,
                description,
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
            throw new InvalidOperationException(error ?? ErrorTexts.ActionFailed.Value);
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
            ShowError(string.Format(ErrorTexts.SaveSettingsFailedPar.Value, ex.Message));
        }
    }

    private void SaveSettings()
    {
        MicrophoneSource.ApplyToSettings(Settings);
        SpeakerSource.ApplyToSettings(Settings);
        Mixer.ApplyToSettings(Settings);
        SavePanel.ApplyToSettings(Settings);

        Settings.Language = _translationService.CurrentLanguage;

        _settingsService.Save(Settings);
    }

    /// <summary>
    ///     Changes the language of the interface. The texts of the view models are
    ///     plain strings, so they have to be refreshed explicitly.
    /// </summary>
    public bool SetLanguage(string? language)
    {
        var code = TranslationService.Normalize(language);
        if (string.Equals(Settings.Language, code, StringComparison.Ordinal))
        {
            return false;
        }

        Settings.Language = code;
        SavePanel.SetLanguage(code);
        _translationService.LoadLanguage(code);
        return true;
    }

    /// <summary>Refreshes the texts of the view models after a change of the language.</summary>
    private void OnTranslationsChanged(object? sender, EventArgs e)
    {
        RecordingControl.RefreshTranslations();
        MicrophoneSource.RefreshTranslations();
        SpeakerSource.RefreshTranslations();
        Mixer.RefreshTranslations();
        SavePanel.RefreshTranslations();

        OnPropertyChanged(nameof(SourceCountText));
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
    public string SourceCountText
    {
        get
        {
            var count = SourceCount;
            var noun = PolishGrammar.NounForm(
                count,
                SourceTexts.SourceCountOne.Value,
                SourceTexts.SourceCountFew.Value,
                SourceTexts.SourceCountMany.Value);
            return string.Format(SourceTexts.SourceCountPar.Value, count, noun);
        }
    }

    public string? ErrorMessage { get; private set; }

    public ICommand ClearErrorCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly ISettingsService _settingsService;
    private readonly IErrorHandler _errorHandler;
    private readonly TranslationService _translationService;
    private readonly Func<PostRecordingActionViewModel, bool> _showPostRecordingAction;
    private readonly AudioFileActions _fileActions = new();
}
