using System.IO;

namespace MeetingRecorder.Settings;

/// <summary>
///     Well-known locations used as the initial value of the application settings.
/// </summary>
public static class DefaultPaths
{
    /// <summary>
    ///     Default output folder: the documents folder with the recordings subfolder.
    /// </summary>
    public static string DefaultOutputFolder
    {
        get
        {
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrWhiteSpace(documents))
            {
                documents = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }

            return Path.Combine(documents, RecordingsFolderName);
        }
    }

    /// <summary>
    ///     Name of the subfolder created inside the documents folder.
    /// </summary>
    public const string RecordingsFolderName = "Meeting Recordings";
}
