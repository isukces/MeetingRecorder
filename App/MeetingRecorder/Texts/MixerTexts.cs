using iSukces.Translation;

namespace MeetingRecorder.Texts;

/// <summary>
///     Texts of the mixer panel: the routing mode and the description of the channels.
/// </summary>
public static class MixerTexts
{
    /// <summary>Heading of the mixer panel.</summary>
    public static readonly LocalTextSource Heading =
        new("MeetingRecorder.Mixer.Heading", "∑  MIKSER AUDIO", null);

    /// <summary>Label of the stereo routing mode.</summary>
    public static readonly LocalTextSource Stereo =
        new("MeetingRecorder.Mixer.Stereo", "Stereo · Mikrofon L / System R", null);

    /// <summary>Label of the mono routing mode.</summary>
    public static readonly LocalTextSource Mono =
        new("MeetingRecorder.Mixer.Mono", "Mono Mix", null);

    /// <summary>Description of the left channel in the stereo mode.</summary>
    public static readonly LocalTextSource ChannelLeft =
        new("MeetingRecorder.Mixer.ChannelLeft", "L    Mikrofon", null);

    /// <summary>Description of the right channel in the stereo mode.</summary>
    public static readonly LocalTextSource ChannelRight =
        new("MeetingRecorder.Mixer.ChannelRight", "R    Dźwięk systemowy", null);

    /// <summary>Description of the single channel in the mono mode.</summary>
    public static readonly LocalTextSource ChannelMono =
        new("MeetingRecorder.Mixer.ChannelMono", "M    Mikrofon + dźwięk systemowy", null);

    /// <summary>Label of the mono channel count.</summary>
    public static readonly LocalTextSource ChannelCountMono =
        new("MeetingRecorder.Mixer.ChannelCountMono", "MONO · 1 CH", null);

    /// <summary>Label of the stereo channel count.</summary>
    public static readonly LocalTextSource ChannelCountStereo =
        new("MeetingRecorder.Mixer.ChannelCountStereo", "STEREO · 2 CH", null);

    /// <summary>Attaches all the texts of the group to the translation holder.</summary>
    public static void Attach(ITranslationHolder holder)
    {
        Heading.Attach(holder);
        Stereo.Attach(holder);
        Mono.Attach(holder);
        ChannelLeft.Attach(holder);
        ChannelRight.Attach(holder);
        ChannelMono.Attach(holder);
        ChannelCountMono.Attach(holder);
        ChannelCountStereo.Attach(holder);
    }
}
