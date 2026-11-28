namespace MeetingRecorder.Recording;

/// <summary>
///     Abstraction over the audio capture pipeline: device selection, routing and sample production.
/// </summary>
public interface IAudioCaptureService
{
    /// <summary>
    ///     Reads the next routed block of interleaved samples. Returns the number of frames written;
    ///     zero means the devices did not deliver data yet.
    /// </summary>
    int ReadFrames(Span<float> buffer);

    /// <summary>Start capturing from the devices described by the plan.</summary>
    void Start(RecordingPlan plan);

    /// <summary>Stop capturing and release the devices.</summary>
    void Stop();
}
