using MeetingRecorder.Errors;

namespace MeetingRecorder.Recording;

/// <summary>
///     Thin coordinator for the recording lifecycle. Delegates to state machine, capture pipeline and file writer.
/// </summary>
public interface IRecordingService
{
    /// <summary>Pause recording.</summary>
    bool Pause();

    /// <summary>Reset after an error.</summary>
    bool Reset();

    /// <summary>Resume recording.</summary>
    bool Resume();

    /// <summary>Start recording using the given plan.</summary>
    bool Start(RecordingPlan plan);

    /// <summary>Stop recording.</summary>
    bool Stop();

    /// <summary>Current recording state.</summary>
    RecordingState State { get; }

    /// <summary>Raised when a recording error occurs.</summary>
    event EventHandler<RecordingError>? ErrorOccurred;

    /// <summary>
    ///     Raised when the recording has been finished successfully and the audio file
    ///     has been closed on disk. The event carries the path of the saved file only;
    ///     the processing of the file is a separate concern of the presentation layer.
    /// </summary>
    event EventHandler<RecordingCompletedEventArgs>? RecordingCompleted;

    /// <summary>Raised when the state changes.</summary>
    event EventHandler<RecordingStateChangedEventArgs>? StateChanged;
}
