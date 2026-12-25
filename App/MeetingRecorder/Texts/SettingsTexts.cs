using iSukces.Translation;

namespace MeetingRecorder.Texts;

/// <summary>
///     Texts of the recording settings dialog.
/// </summary>
public static class SettingsTexts
{
    /// <summary>Title of the settings dialog.</summary>
    public static readonly LocalTextSource WindowTitle =
        new("MeetingRecorder.Settings.WindowTitle", "Ustawienia nagrywania", null);

    /// <summary>Heading of the recording format.</summary>
    public static readonly LocalTextSource FormatHeading =
        new("MeetingRecorder.Settings.FormatHeading", "FORMAT NAGRYWANIA", null);

    /// <summary>Heading of the recordings folder.</summary>
    public static readonly LocalTextSource FolderHeading =
        new("MeetingRecorder.Settings.FolderHeading", "FOLDER NAGRAŃ", null);

    /// <summary>Tooltip of the button that selects the recordings folder.</summary>
    public static readonly LocalTextSource BrowseFolderTooltip =
        new("MeetingRecorder.Settings.BrowseFolderTooltip", "Wybierz folder", null);

    /// <summary>Title of the dialog that selects the recordings folder.</summary>
    public static readonly LocalTextSource BrowseFolderTitle =
        new("MeetingRecorder.Settings.BrowseFolderTitle", "Wybierz folder nagrań", null);

    /// <summary>Heading of the external programs.</summary>
    public static readonly LocalTextSource ExternalActionsHeading =
        new("MeetingRecorder.Settings.ExternalActionsHeading", "PROGRAMY ZEWNĘTRZNE", null);

    /// <summary>Label of the button that opens the editor of the external programs.</summary>
    public static readonly LocalTextSource EditExternalActions =
        new("MeetingRecorder.Settings.EditExternalActions", "Edytuj…", null);

    /// <summary>Tooltip of the button that opens the editor of the external programs.</summary>
    public static readonly LocalTextSource EditExternalActionsTooltip =
        new("MeetingRecorder.Settings.EditExternalActionsTooltip", "Edytuj programy uruchamiane z zapisanym plikiem audio", null);

    /// <summary>Label of the button that saves the settings.</summary>
    public static readonly LocalTextSource SaveSettings =
        new("MeetingRecorder.Settings.SaveSettings", "Zapisz ustawienia", null);

    /// <summary>Heading of the language selection.</summary>
    public static readonly LocalTextSource LanguageHeading =
        new("MeetingRecorder.Settings.LanguageHeading", "JĘZYK INTERFEJSU", null);

    /// <summary>Name of the Polish language in the language selector.</summary>
    public static readonly LocalTextSource LanguagePolish =
        new("MeetingRecorder.Settings.LanguagePolish", "Polski", null);

    /// <summary>Name of the English language in the language selector.</summary>
    public static readonly LocalTextSource LanguageEnglish =
        new("MeetingRecorder.Settings.LanguageEnglish", "English", null);

    /// <summary>Message shown when the output folder cannot be created.</summary>
    public static readonly LocalTextSource CreateFolderFailedPar =
        new("MeetingRecorder.Settings.CreateFolderFailedPar", "Nie udało się utworzyć folderu wyjściowego: {0}", null);

    /// <summary>Attaches all the texts of the group to the translation holder.</summary>
    public static void Attach(ITranslationHolder holder)
    {
        WindowTitle.Attach(holder);
        FormatHeading.Attach(holder);
        FolderHeading.Attach(holder);
        BrowseFolderTooltip.Attach(holder);
        BrowseFolderTitle.Attach(holder);
        ExternalActionsHeading.Attach(holder);
        EditExternalActions.Attach(holder);
        EditExternalActionsTooltip.Attach(holder);
        SaveSettings.Attach(holder);
        LanguageHeading.Attach(holder);
        LanguagePolish.Attach(holder);
        LanguageEnglish.Attach(holder);
        CreateFolderFailedPar.Attach(holder);
    }
}
