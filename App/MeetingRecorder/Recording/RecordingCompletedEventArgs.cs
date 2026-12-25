namespace MeetingRecorder.Recording;

/// <summary>
///     Raised when a recording has been finished successfully and the audio file
///     has been closed on disk.
/// </summary>
public sealed class RecordingCompletedEventArgs : EventArgs
{
    public RecordingCompletedEventArgs(string filePath)
    {
        FilePath = filePath;
    }

    /// <summary>Full path of the saved audio file.</summary>
    public string FilePath { get; }
}
