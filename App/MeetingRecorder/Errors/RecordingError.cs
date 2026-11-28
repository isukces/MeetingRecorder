namespace MeetingRecorder.Errors;

/// <summary>
///     Domain error code for recording lifecycle failures.
/// </summary>
public enum RecordingErrorCode
{
    None,
    NoMicrophone,
    NoSpeaker,
    DeviceDisconnected,
    PermissionDenied,
    InsufficientDiskSpace,
    WasapiError,
    EncoderError,
    ApplicationClosed
}

/// <summary>
///     Domain error emitted by the recording pipeline.
/// </summary>
public sealed record RecordingError(RecordingErrorCode Code, string Message, Exception? InnerException = null);

/// <summary>
///     Central error handler abstraction. Implementations translate domain errors into UI-friendly messages.
/// </summary>
public interface IErrorHandler
{
    /// <summary>Handle a recording error.</summary>
    void Handle(RecordingError error);
}
