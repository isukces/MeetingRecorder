namespace MeetingRecorder.Settings;

/// <summary>
///     Pure data model for recording settings. No I/O.
/// </summary>
public sealed class RecordingSettings
{
    public AudioDeviceId MicrophoneDeviceId { get; set; } = AudioDeviceId.None;

    public AudioDeviceId SpeakerDeviceId { get; set; } = AudioDeviceId.None;

    /// <summary>Folder the recordings are written to. It is created by the application when missing.</summary>
    public string OutputFolder { get; set; } = DefaultPaths.DefaultOutputFolder;

    public RecordingFormat Format { get; set; } = RecordingFormat.Wav;

    /// <summary>Gain values remembered per microphone device identifier.</summary>
    public DeviceGainMap MicrophoneGains { get; set; } = new();

    /// <summary>Gain values remembered per system audio device identifier.</summary>
    public DeviceGainMap SpeakerGains { get; set; } = new();

    public MuteState MicrophoneMute { get; set; } = MuteState.Unmuted;

    public MuteState SpeakerMute { get; set; } = MuteState.Unmuted;

    /// <summary>Routing mode: stereo (microphone left, system right) or mono mix.</summary>
    public AudioRoutingMode RoutingMode { get; set; } = AudioRoutingMode.StereoMicrophoneLeftSystemRight;

    /// <summary>Target bitrate of the MP3 encoder in kbit/s.</summary>
    public int Mp3BitrateKbps { get; set; } = 192;

    /// <summary>
    ///     External programs that may be started with the saved audio file after the
    ///     recording has been finished. The list is edited in the settings file only.
    /// </summary>
    public List<ExternalAction> ExternalActions { get; set; } = new();

    /// <summary>
    ///     Full path of the last finished recording. The reference is kept between
    ///     runs of the program, so the external actions stay available for the file
    ///     that was recorded in the previous session.
    /// </summary>
    public string LastRecordingFile { get; set; } = string.Empty;

    /// <summary>
    ///     Language of the interface. The Polish texts are the base ones, so an empty
    ///     value means the base language.
    /// </summary>
    public string Language { get; set; } = string.Empty;

    public WindowPosition WindowPosition { get; set; } = WindowPosition.Default;

    public WindowSize WindowSize { get; set; } = WindowSize.Default;

    public static RecordingSettings Default => new();
}
