using System.ComponentModel;

namespace MeetingRecorder.Texts;

/// <summary>
///     Gives the views access to the texts of the interface. The provider is a single
///     instance for the whole application, because the texts are shared by all the
///     windows. It announces the change of the language, so the bound texts are
///     refreshed without restarting the program.
/// </summary>
public sealed class TextProvider : INotifyPropertyChanged
{
    private TranslationService? _translationService;

    /// <summary>The only instance of the provider.</summary>
    public static TextProvider Instance { get; } = new();

    private TextProvider()
    {
    }

    /// <summary>Title of the main window.</summary>
    public string WindowTitle => AppTexts.WindowTitle.Value;

    /// <summary>Label of the button that closes a dialog without saving.</summary>
    public string Cancel => AppTexts.Cancel.Value;

    /// <summary>Label of the button that saves the changes.</summary>
    public string Save => AppTexts.Save.Value;

    /// <summary>Label of the button that hides the message of the notification banner.</summary>
    public string Dismiss => AppTexts.Dismiss.Value;

    /// <summary>Label of the button that starts the recording.</summary>
    public string Record => RecordingTexts.Record.Value;

    /// <summary>Label of the button that pauses the recording.</summary>
    public string Pause => RecordingTexts.Pause.Value;

    /// <summary>Label of the button that continues the paused recording.</summary>
    public string Resume => RecordingTexts.Resume.Value;

    /// <summary>Label of the button that stops the recording.</summary>
    public string Stop => RecordingTexts.Stop.Value;

    /// <summary>Heading of the mixer panel.</summary>
    public string MixerHeading => MixerTexts.Heading.Value;

    /// <summary>Label of the stereo routing mode.</summary>
    public string MixerStereo => MixerTexts.Stereo.Value;

    /// <summary>Label of the mono routing mode.</summary>
    public string MixerMono => MixerTexts.Mono.Value;

    /// <summary>Description of the left channel in the stereo mode.</summary>
    public string MixerChannelLeft => MixerTexts.ChannelLeft.Value;

    /// <summary>Description of the right channel in the stereo mode.</summary>
    public string MixerChannelRight => MixerTexts.ChannelRight.Value;

    /// <summary>Description of the single channel in the mono mode.</summary>
    public string MixerChannelMono => MixerTexts.ChannelMono.Value;

    /// <summary>Heading of the microphone panel.</summary>
    public string SourceMicrophone => SourceTexts.Microphone.Value;

    /// <summary>Heading of the system audio panel.</summary>
    public string SourceSystemAudio => SourceTexts.SystemAudio.Value;

    /// <summary>Description of the capture technology of the microphone.</summary>
    public string SourceCapture => SourceTexts.Capture.Value;

    /// <summary>Description of the capture technology of the system audio.</summary>
    public string SourceLoopback => SourceTexts.Loopback.Value;

    /// <summary>Tooltip of the button that mutes the source.</summary>
    public string MuteTooltip => SourceTexts.MuteTooltip.Value;

    /// <summary>Accessible name of the device selector.</summary>
    public string DeviceName => SourceTexts.DeviceName.Value;

    /// <summary>Label of the default device.</summary>
    public string DefaultDevice => SourceTexts.DefaultDevice.Value;

    /// <summary>Heading of the signal level meter.</summary>
    public string SignalLevel => SourceTexts.SignalLevel.Value;

    /// <summary>Label of the gain slider.</summary>
    public string Gain => SourceTexts.Gain.Value;

    /// <summary>Accessible name of the gain slider.</summary>
    public string GainName => SourceTexts.GainName.Value;

    /// <summary>Heading of the output panel.</summary>
    public string OutputHeading => OutputTexts.Heading.Value;

    /// <summary>Description of the destination of the recording.</summary>
    public string OutputDestination => OutputTexts.Destination.Value;

    /// <summary>Tooltip of the button that opens the recordings folder.</summary>
    public string OpenFolderTooltip => OutputTexts.OpenFolderTooltip.Value;

    /// <summary>Tooltip of the button that opens the recording settings.</summary>
    public string SettingsTooltip => OutputTexts.SettingsTooltip.Value;

    /// <summary>Tooltip of the button that opens the external actions.</summary>
    public string ExternalActionsTooltip => OutputTexts.ExternalActionsTooltip.Value;

    /// <summary>Title of the settings dialog.</summary>
    public string SettingsWindowTitle => SettingsTexts.WindowTitle.Value;

    /// <summary>Heading of the recording format.</summary>
    public string FormatHeading => SettingsTexts.FormatHeading.Value;

    /// <summary>Heading of the recordings folder.</summary>
    public string FolderHeading => SettingsTexts.FolderHeading.Value;

    /// <summary>Tooltip of the button that selects the recordings folder.</summary>
    public string BrowseFolderTooltip => SettingsTexts.BrowseFolderTooltip.Value;

    /// <summary>Heading of the external programs.</summary>
    public string ExternalActionsHeading => SettingsTexts.ExternalActionsHeading.Value;

    /// <summary>Label of the button that opens the editor of the external programs.</summary>
    public string EditExternalActions => SettingsTexts.EditExternalActions.Value;

    /// <summary>Tooltip of the button that opens the editor of the external programs.</summary>
    public string EditExternalActionsTooltip => SettingsTexts.EditExternalActionsTooltip.Value;

    /// <summary>Label of the button that saves the settings.</summary>
    public string SaveSettings => SettingsTexts.SaveSettings.Value;

    /// <summary>Heading of the language selection.</summary>
    public string LanguageHeading => SettingsTexts.LanguageHeading.Value;

    /// <summary>Name of the Polish language in the language selector.</summary>
    public string LanguagePolish => SettingsTexts.LanguagePolish.Value;

    /// <summary>Name of the English language in the language selector.</summary>
    public string LanguageEnglish => SettingsTexts.LanguageEnglish.Value;

    /// <summary>Title of the editor of the external programs.</summary>
    public string EditorTitle => ExternalActionsTexts.EditorTitle.Value;

    /// <summary>Description of the list of the external programs.</summary>
    public string EditorDescription => ExternalActionsTexts.EditorDescription.Value;

    /// <summary>Heading of the label field.</summary>
    public string LabelHeading => ExternalActionsTexts.LabelHeading.Value;

    /// <summary>Heading of the executable file field.</summary>
    public string ExecutableHeading => ExternalActionsTexts.ExecutableHeading.Value;

    /// <summary>Heading of the arguments field.</summary>
    public string ArgumentsHeading => ExternalActionsTexts.ArgumentsHeading.Value;

    /// <summary>Explanation of the %1 placeholder.</summary>
    public string ArgumentsHint => ExternalActionsTexts.ArgumentsHint.Value;

    /// <summary>Tooltip of the button that selects the executable file.</summary>
    public string BrowseExecutableTooltip => ExternalActionsTexts.BrowseExecutableTooltip.Value;

    /// <summary>Label of the button that adds a program to the list.</summary>
    public string AddProgram => ExternalActionsTexts.AddProgram.Value;

    /// <summary>Label of the button that removes the selected program.</summary>
    public string RemoveProgram => ExternalActionsTexts.RemoveProgram.Value;

    /// <summary>Title of the dialog that offers the actions after the recording.</summary>
    public string PostRecordingTitle => ExternalActionsTexts.PostRecordingTitle.Value;

    /// <summary>Heading of the list of the actions.</summary>
    public string PostRecordingHeading => ExternalActionsTexts.PostRecordingHeading.Value;

    /// <summary>Label of the button that confirms the chosen action.</summary>
    public string Run => ExternalActionsTexts.Run.Value;

    /// <summary>Connects the provider with the translation service.</summary>
    public void Attach(TranslationService translationService)
    {
        if (_translationService is not null)
        {
            _translationService.OnChangeTranslations -= OnTranslationsChanged;
        }

        _translationService = translationService;
        _translationService.OnChangeTranslations += OnTranslationsChanged;
    }

    private void OnTranslationsChanged(object? sender, EventArgs e)
    {
        // Pusta nazwa właściwości oznacza wszystkie właściwości, więc każdy
        // powiązany tekst zostaje odświeżony.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
