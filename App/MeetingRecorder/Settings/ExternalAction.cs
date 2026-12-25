namespace MeetingRecorder.Settings;

/// <summary>
///     Configuration of an external program that may be started with the saved audio file.
///     The entry is read from the settings file at startup and is never edited in the UI.
/// </summary>
public sealed class ExternalAction
{
    /// <summary>Friendly label shown in the dialog after the recording has been finished.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Full path of the executable file, for example C:\Tools\transcribe.exe.</summary>
    public string ExecutablePath { get; set; } = string.Empty;

    /// <summary>
    ///     Optional argument template. The placeholder %1 stands for the full path of the
    ///     saved audio file and is only allowed as the first token. When the template does
    ///     not contain the placeholder, the audio file path is added as the first argument.
    /// </summary>
    public string ArgumentsTemplate { get; set; } = string.Empty;
}
