using iSukces.Translation;

namespace MeetingRecorder.Texts;

/// <summary>
///     Texts of the recording panel: the transport buttons and the state of the recording.
/// </summary>
public static class RecordingTexts
{
    /// <summary>Label of the button that starts the recording.</summary>
    public static readonly LocalTextSource Record =
        new("MeetingRecorder.Recording.Record", "●  Nagraj", null);

    /// <summary>Label of the button that pauses the recording.</summary>
    public static readonly LocalTextSource Pause =
        new("MeetingRecorder.Recording.Pause", "Ⅱ  Wstrzymaj", null);

    /// <summary>Label of the button that continues the paused recording.</summary>
    public static readonly LocalTextSource Resume =
        new("MeetingRecorder.Recording.Resume", "▶  Wznów", null);

    /// <summary>Label of the button that stops the recording.</summary>
    public static readonly LocalTextSource Stop =
        new("MeetingRecorder.Recording.Stop", "■  Zatrzymaj", null);

    /// <summary>Short label of the idle state.</summary>
    public static readonly LocalTextSource StateIdle =
        new("MeetingRecorder.Recording.StateIdle", "GOTOWY", null);

    /// <summary>Short label of the running recording.</summary>
    public static readonly LocalTextSource StateRecording =
        new("MeetingRecorder.Recording.StateRecording", "NAGRYWANIE", null);

    /// <summary>Short label of the paused recording.</summary>
    public static readonly LocalTextSource StatePaused =
        new("MeetingRecorder.Recording.StatePaused", "WSTRZYMANO", null);

    /// <summary>Short label of the finalizing recording.</summary>
    public static readonly LocalTextSource StateStopping =
        new("MeetingRecorder.Recording.StateStopping", "ZAKANCZANIE", null);

    /// <summary>Short label of the failed recording.</summary>
    public static readonly LocalTextSource StateError =
        new("MeetingRecorder.Recording.StateError", "BŁĄD", null);

    /// <summary>Description of the idle state.</summary>
    public static readonly LocalTextSource StatusIdle =
        new("MeetingRecorder.Recording.StatusIdle", "Gotowe do nagrywania", null);

    /// <summary>Description of the running recording.</summary>
    public static readonly LocalTextSource StatusRecording =
        new("MeetingRecorder.Recording.StatusRecording", "Nagrywanie w toku", null);

    /// <summary>Description of the paused recording.</summary>
    public static readonly LocalTextSource StatusPaused =
        new("MeetingRecorder.Recording.StatusPaused", "Nagrywanie wstrzymane", null);

    /// <summary>Description of the finalizing recording.</summary>
    public static readonly LocalTextSource StatusStopping =
        new("MeetingRecorder.Recording.StatusStopping", "Finalizowanie nagrania", null);

    /// <summary>Description of the failed recording.</summary>
    public static readonly LocalTextSource StatusError =
        new("MeetingRecorder.Recording.StatusError", "Ostatnie nagranie zakończyło się błędem", null);

    /// <summary>Attaches all the texts of the group to the translation holder.</summary>
    public static void Attach(ITranslationHolder holder)
    {
        Record.Attach(holder);
        Pause.Attach(holder);
        Resume.Attach(holder);
        Stop.Attach(holder);
        StateIdle.Attach(holder);
        StateRecording.Attach(holder);
        StatePaused.Attach(holder);
        StateStopping.Attach(holder);
        StateError.Attach(holder);
        StatusIdle.Attach(holder);
        StatusRecording.Attach(holder);
        StatusPaused.Attach(holder);
        StatusStopping.Attach(holder);
        StatusError.Attach(holder);
    }
}
