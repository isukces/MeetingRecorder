using iSukces.Translation;

namespace MeetingRecorder.Texts;

/// <summary>
///     Texts of the audio source panels: the microphone and the system audio.
/// </summary>
public static class SourceTexts
{
    /// <summary>Heading of the microphone panel.</summary>
    public static readonly LocalTextSource Microphone =
        new("MeetingRecorder.Source.Microphone", "MIKROFON", null);

    /// <summary>Heading of the system audio panel.</summary>
    public static readonly LocalTextSource SystemAudio =
        new("MeetingRecorder.Source.SystemAudio", "DŹWIĘK SYSTEMOWY", null);

    /// <summary>Description of the capture technology of the microphone.</summary>
    public static readonly LocalTextSource Capture =
        new("MeetingRecorder.Source.Capture", "Przechwytywanie WASAPI", null);

    /// <summary>Description of the capture technology of the system audio.</summary>
    public static readonly LocalTextSource Loopback =
        new("MeetingRecorder.Source.Loopback", "WASAPI Loopback", null);

    /// <summary>Tooltip of the button that mutes the source.</summary>
    public static readonly LocalTextSource MuteTooltip =
        new("MeetingRecorder.Source.MuteTooltip", "Wycisz przechwytywany sygnał", null);

    /// <summary>Accessible name of the device selector.</summary>
    public static readonly LocalTextSource DeviceName =
        new("MeetingRecorder.Source.DeviceName", "Urządzenie audio", null);

    /// <summary>Label of the default device.</summary>
    public static readonly LocalTextSource DefaultDevice =
        new("MeetingRecorder.Source.DefaultDevice", "DOMYŚLNE", null);

    /// <summary>Heading of the signal level meter.</summary>
    public static readonly LocalTextSource SignalLevel =
        new("MeetingRecorder.Source.SignalLevel", "POZIOM SYGNAŁU", null);

    /// <summary>Label of the gain slider.</summary>
    public static readonly LocalTextSource Gain =
        new("MeetingRecorder.Source.Gain", "Wzmocnienie", null);

    /// <summary>Accessible name of the gain slider.</summary>
    public static readonly LocalTextSource GainName =
        new("MeetingRecorder.Source.GainName", "Wzmocnienie nagrania", null);

    /// <summary>Summary of the number of the active sources.</summary>
    public static readonly LocalTextSource SourceCountPar =
        new("MeetingRecorder.Source.SourceCountPar", "{0} {1}", null);

    /// <summary>Name of a single active source.</summary>
    public static readonly LocalTextSource SourceCountOne =
        new("MeetingRecorder.Source.SourceCountOne", "źródło audio", null);

    /// <summary>Name of a few active sources.</summary>
    public static readonly LocalTextSource SourceCountFew =
        new("MeetingRecorder.Source.SourceCountFew", "źródła audio", null);

    /// <summary>Name of many active sources.</summary>
    public static readonly LocalTextSource SourceCountMany =
        new("MeetingRecorder.Source.SourceCountMany", "źródeł audio", null);

    /// <summary>Attaches all the texts of the group to the translation holder.</summary>
    public static void Attach(ITranslationHolder holder)
    {
        Microphone.Attach(holder);
        SystemAudio.Attach(holder);
        Capture.Attach(holder);
        Loopback.Attach(holder);
        MuteTooltip.Attach(holder);
        DeviceName.Attach(holder);
        DefaultDevice.Attach(holder);
        SignalLevel.Attach(holder);
        Gain.Attach(holder);
        GainName.Attach(holder);
        SourceCountPar.Attach(holder);
        SourceCountOne.Attach(holder);
        SourceCountFew.Attach(holder);
        SourceCountMany.Attach(holder);
    }
}
