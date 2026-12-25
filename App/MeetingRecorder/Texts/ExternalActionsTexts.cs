using iSukces.Translation;

namespace MeetingRecorder.Texts;

/// <summary>
///     Texts of the editor of the external programs and of the dialog that offers the
///     actions after the recording has been finished.
/// </summary>
public static class ExternalActionsTexts
{
    /// <summary>Title of the editor of the external programs.</summary>
    public static readonly LocalTextSource EditorTitle =
        new("MeetingRecorder.ExternalActions.EditorTitle", "Programy zewnętrzne", null);

    /// <summary>Description of the list of the external programs.</summary>
    public static readonly LocalTextSource EditorDescription =
        new("MeetingRecorder.ExternalActions.EditorDescription", "Programy z tej listy można uruchomić z zapisanym plikiem audio po zakończeniu nagrywania.", null);

    /// <summary>Heading of the label field.</summary>
    public static readonly LocalTextSource LabelHeading =
        new("MeetingRecorder.ExternalActions.LabelHeading", "ETYKIETA", null);

    /// <summary>Heading of the executable file field.</summary>
    public static readonly LocalTextSource ExecutableHeading =
        new("MeetingRecorder.ExternalActions.ExecutableHeading", "PLIK PROGRAMU", null);

    /// <summary>Heading of the arguments field.</summary>
    public static readonly LocalTextSource ArgumentsHeading =
        new("MeetingRecorder.ExternalActions.ArgumentsHeading", "ARGUMENTY", null);

    /// <summary>Explanation of the %1 placeholder.</summary>
    public static readonly LocalTextSource ArgumentsHint =
        new("MeetingRecorder.ExternalActions.ArgumentsHint", "Ścieżka pliku audio jest zawsze przekazywana jako pierwszy argument. Użyj %1, aby wskazać ją jawnie, na przykład: %1 --lang pl", null);

    /// <summary>Tooltip of the button that selects the executable file.</summary>
    public static readonly LocalTextSource BrowseExecutableTooltip =
        new("MeetingRecorder.ExternalActions.BrowseExecutableTooltip", "Wybierz plik programu", null);

    /// <summary>Title of the dialog that selects the executable file.</summary>
    public static readonly LocalTextSource BrowseExecutableTitle =
        new("MeetingRecorder.ExternalActions.BrowseExecutableTitle", "Wybierz plik programu", null);

    /// <summary>Filter of the dialog that selects the executable file.</summary>
    public static readonly LocalTextSource BrowseExecutableFilter =
        new("MeetingRecorder.ExternalActions.BrowseExecutableFilter", "Programy (*.exe)|*.exe|Wszystkie pliki (*.*)|*.*", null);

    /// <summary>Label of the button that adds a program to the list.</summary>
    public static readonly LocalTextSource AddProgram =
        new("MeetingRecorder.ExternalActions.AddProgram", "Dodaj program", null);

    /// <summary>Label of the button that removes the selected program.</summary>
    public static readonly LocalTextSource RemoveProgram =
        new("MeetingRecorder.ExternalActions.RemoveProgram", "Usuń", null);

    /// <summary>Title of the dialog that offers the actions after the recording.</summary>
    public static readonly LocalTextSource PostRecordingTitle =
        new("MeetingRecorder.ExternalActions.PostRecordingTitle", "Nagranie zakończone", null);

    /// <summary>Heading of the list of the actions.</summary>
    public static readonly LocalTextSource PostRecordingHeading =
        new("MeetingRecorder.ExternalActions.PostRecordingHeading", "CO CHCEMY ZROBIĆ DALEJ?", null);

    /// <summary>Label of the button that confirms the chosen action.</summary>
    public static readonly LocalTextSource Run =
        new("MeetingRecorder.ExternalActions.Run", "Uruchom", null);

    /// <summary>Label of the action that shows the file in the file manager.</summary>
    public static readonly LocalTextSource ShowInFolder =
        new("MeetingRecorder.ExternalActions.ShowInFolder", "Pokaż na dysku", null);

    /// <summary>Description of the action that shows the file in the file manager.</summary>
    public static readonly LocalTextSource ShowInFolderDescription =
        new("MeetingRecorder.ExternalActions.ShowInFolderDescription", "Otwiera folder z zapisanym plikiem audio.", null);

    /// <summary>Description of the action that starts an external program.</summary>
    public static readonly LocalTextSource RunProgramDescriptionPar =
        new("MeetingRecorder.ExternalActions.RunProgramDescriptionPar", "Uruchamia {0} z plikiem audio.", null);

    /// <summary>Attaches all the texts of the group to the translation holder.</summary>
    public static void Attach(ITranslationHolder holder)
    {
        EditorTitle.Attach(holder);
        EditorDescription.Attach(holder);
        LabelHeading.Attach(holder);
        ExecutableHeading.Attach(holder);
        ArgumentsHeading.Attach(holder);
        ArgumentsHint.Attach(holder);
        BrowseExecutableTooltip.Attach(holder);
        BrowseExecutableTitle.Attach(holder);
        BrowseExecutableFilter.Attach(holder);
        AddProgram.Attach(holder);
        RemoveProgram.Attach(holder);
        PostRecordingTitle.Attach(holder);
        PostRecordingHeading.Attach(holder);
        Run.Attach(holder);
        ShowInFolder.Attach(holder);
        ShowInFolderDescription.Attach(holder);
        RunProgramDescriptionPar.Attach(holder);
    }
}
