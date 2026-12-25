using iSukces.Translation;

namespace MeetingRecorder.Texts;

/// <summary>
///     Texts of the messages that describe a problem. The messages of the domain layer
///     are translated here, so the domain code stays free of the presentation language.
/// </summary>
public static class ErrorTexts
{
    /// <summary>The path of the saved audio file is unknown.</summary>
    public static readonly LocalTextSource UnknownAudioPath =
        new("MeetingRecorder.Error.UnknownAudioPath", "Nie znano ścieżki zapisanego pliku audio.", null);

    /// <summary>The folder of the saved audio file is unknown.</summary>
    public static readonly LocalTextSource UnknownAudioFolder =
        new("MeetingRecorder.Error.UnknownAudioFolder", "Nie znano folderu zapisanego pliku audio.", null);

    /// <summary>The saved audio file does not exist.</summary>
    public static readonly LocalTextSource AudioFileMissingPar =
        new("MeetingRecorder.Error.AudioFileMissingPar", "Plik nagrania nie istnieje: {0}", null);

    /// <summary>The folder with the saved audio file could not be opened.</summary>
    public static readonly LocalTextSource OpenFolderFailedPar =
        new("MeetingRecorder.Error.OpenFolderFailedPar", "Nie udało się otworzyć folderu: {0}", null);

    /// <summary>No external action has been configured.</summary>
    public static readonly LocalTextSource NoExternalActionConfigured =
        new("MeetingRecorder.Error.NoExternalActionConfigured", "Nie skonfigurowano działania zewnętrznego.", null);

    /// <summary>The path of the external program has not been configured.</summary>
    public static readonly LocalTextSource NoExternalPathConfigured =
        new("MeetingRecorder.Error.NoExternalPathConfigured", "Nie skonfigurowano ścieżki programu zewnętrznego.", null);

    /// <summary>The external program does not exist.</summary>
    public static readonly LocalTextSource ExternalProgramMissingPar =
        new("MeetingRecorder.Error.ExternalProgramMissingPar", "Program zewnętrzny nie istnieje: {0}", null);

    /// <summary>The external program could not be started.</summary>
    public static readonly LocalTextSource LaunchExternalFailedPar =
        new("MeetingRecorder.Error.LaunchExternalFailedPar", "Nie udało się uruchomić programu zewnętrznego: {0}", null);

    /// <summary>The argument template contains the %1 placeholder more than once.</summary>
    public static readonly LocalTextSource PlaceholderRepeated =
        new("MeetingRecorder.Error.PlaceholderRepeated", "Symbol %1 może wystąpić w szablonie tylko raz.", null);

    /// <summary>The %1 placeholder is not the first argument of the template.</summary>
    public static readonly LocalTextSource PlaceholderNotFirst =
        new("MeetingRecorder.Error.PlaceholderNotFirst", "Symbol %1 musi być pierwszym argumentem szablonu.", null);

    /// <summary>The label of the external program is missing.</summary>
    public static readonly LocalTextSource LabelRequired =
        new("MeetingRecorder.Error.LabelRequired", "Podaj etykietę programu.", null);

    /// <summary>The executable file of the external program is missing.</summary>
    public static readonly LocalTextSource ExecutableRequired =
        new("MeetingRecorder.Error.ExecutableRequired", "Wskaż plik wykonywalny programu.", null);

    /// <summary>The executable file of the external program does not exist.</summary>
    public static readonly LocalTextSource ExecutableMissingPar =
        new("MeetingRecorder.Error.ExecutableMissingPar", "Plik wykonywalny nie istnieje: {0}", null);

    /// <summary>The output folder path is empty or not absolute.</summary>
    public static readonly LocalTextSource OutputFolderNotAbsolute =
        new("MeetingRecorder.Error.OutputFolderNotAbsolute", "Wybierz bezwzględną ścieżkę folderu wyjściowego.", null);

    /// <summary>The output folder path contains invalid characters.</summary>
    public static readonly LocalTextSource OutputFolderInvalidChars =
        new("MeetingRecorder.Error.OutputFolderInvalidChars", "Ścieżka folderu wyjściowego zawiera niedozwolone znaki.", null);

    /// <summary>The action could not be performed.</summary>
    public static readonly LocalTextSource ActionFailed =
        new("MeetingRecorder.Error.ActionFailed", "Nie udało się wykonać działania.", null);

    /// <summary>The configuration could not be saved.</summary>
    public static readonly LocalTextSource SaveSettingsFailedPar =
        new("MeetingRecorder.Error.SaveSettingsFailedPar", "Nie udało się zapisać konfiguracji: {0}", null);

    /// <summary>Attaches all the texts of the group to the translation holder.</summary>
    public static void Attach(ITranslationHolder holder)
    {
        UnknownAudioPath.Attach(holder);
        UnknownAudioFolder.Attach(holder);
        AudioFileMissingPar.Attach(holder);
        OpenFolderFailedPar.Attach(holder);
        NoExternalActionConfigured.Attach(holder);
        NoExternalPathConfigured.Attach(holder);
        ExternalProgramMissingPar.Attach(holder);
        LaunchExternalFailedPar.Attach(holder);
        PlaceholderRepeated.Attach(holder);
        PlaceholderNotFirst.Attach(holder);
        LabelRequired.Attach(holder);
        ExecutableRequired.Attach(holder);
        ExecutableMissingPar.Attach(holder);
        OutputFolderNotAbsolute.Attach(holder);
        OutputFolderInvalidChars.Attach(holder);
        ActionFailed.Attach(holder);
        SaveSettingsFailedPar.Attach(holder);
    }
}
