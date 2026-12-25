using iSukces.Translation;

namespace MeetingRecorder.Texts;

/// <summary>
///     Texts of the output panel: the destination of the recording and the actions
///     offered for the last recording.
/// </summary>
public static class OutputTexts
{
    /// <summary>Heading of the output panel.</summary>
    public static readonly LocalTextSource Heading =
        new("MeetingRecorder.Output.Heading", "PLIK WYJŚCIOWY", null);

    /// <summary>Description of the destination of the recording.</summary>
    public static readonly LocalTextSource Destination =
        new("MeetingRecorder.Output.Destination", "Miejsce zapisu nagrania", null);

    /// <summary>Tooltip of the button that opens the recordings folder.</summary>
    public static readonly LocalTextSource OpenFolderTooltip =
        new("MeetingRecorder.Output.OpenFolderTooltip", "Otwórz folder z nagraniami", null);

    /// <summary>Tooltip of the button that opens the recording settings.</summary>
    public static readonly LocalTextSource SettingsTooltip =
        new("MeetingRecorder.Output.SettingsTooltip", "Ustawienia nagrywania", null);

    /// <summary>Tooltip of the button that opens the external actions.</summary>
    public static readonly LocalTextSource ExternalActionsTooltip =
        new("MeetingRecorder.Output.ExternalActionsTooltip", "Akcje zewnętrzne dla ostatniego nagrania", null);

    /// <summary>Summary shown when no external program is configured.</summary>
    public static readonly LocalTextSource NoExternalActions =
        new("MeetingRecorder.Output.NoExternalActions", "Brak programów zewnętrznych", null);

    /// <summary>Summary of the configured external programs.</summary>
    public static readonly LocalTextSource ExternalActionsCountPar =
        new("MeetingRecorder.Output.ExternalActionsCountPar", "Programy zewnętrzne: {0}", null);

    /// <summary>Label of the last finished recording.</summary>
    public static readonly LocalTextSource LastRecordingPar =
        new("MeetingRecorder.Output.LastRecordingPar", "Ostatnie nagranie: {0}", null);

    /// <summary>Attaches all the texts of the group to the translation holder.</summary>
    public static void Attach(ITranslationHolder holder)
    {
        Heading.Attach(holder);
        Destination.Attach(holder);
        OpenFolderTooltip.Attach(holder);
        SettingsTooltip.Attach(holder);
        ExternalActionsTooltip.Attach(holder);
        NoExternalActions.Attach(holder);
        ExternalActionsCountPar.Attach(holder);
        LastRecordingPar.Attach(holder);
    }
}
