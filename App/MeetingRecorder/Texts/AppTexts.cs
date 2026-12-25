using iSukces.Translation;

namespace MeetingRecorder.Texts;

/// <summary>
///     Texts of the main window and of the buttons shared by the dialogs.
/// </summary>
public static class AppTexts
{
    /// <summary>Title of the main window.</summary>
    public static readonly LocalTextSource WindowTitle =
        new("MeetingRecorder.App.WindowTitle", "Meeting Recorder", null);

    /// <summary>Label of the button that closes a dialog without saving.</summary>
    public static readonly LocalTextSource Cancel =
        new("MeetingRecorder.App.Cancel", "Anuluj", null);

    /// <summary>Label of the button that saves the changes.</summary>
    public static readonly LocalTextSource Save =
        new("MeetingRecorder.App.Save", "Zapisz", null);

    /// <summary>Label of the button that hides the message of the notification banner.</summary>
    public static readonly LocalTextSource Dismiss =
        new("MeetingRecorder.App.Dismiss", "Zamknij", null);

    /// <summary>Attaches all the texts of the group to the translation holder.</summary>
    public static void Attach(ITranslationHolder holder)
    {
        WindowTitle.Attach(holder);
        Cancel.Attach(holder);
        Save.Attach(holder);
        Dismiss.Attach(holder);
    }
}
