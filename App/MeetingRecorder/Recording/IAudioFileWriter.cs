using MeetingRecorder.Settings;

namespace MeetingRecorder.Recording;

/// <summary>
///     Abstraction over audio file writing (WAV/MP3).
/// </summary>
public interface IAudioFileWriter
{
    /// <summary>Finalize the file and release all resources.</summary>
    void Close();

    /// <summary>Open a file for writing with the given stream parameters.</summary>
    /// <param name="path">Target file path.</param>
    /// <param name="format">Container format.</param>
    /// <param name="sampleRate">Sample rate of the recorded stream.</param>
    /// <param name="channelCount">Number of channels produced by the router.</param>
    /// <param name="bitrateKbps">Target MP3 bitrate in kbit/s; ignored for WAV.</param>
    void Open(string path, RecordingFormat format, int sampleRate, int channelCount,
        int bitrateKbps);

    /// <summary>Write a chunk of interleaved float samples.</summary>
    void Write(float[] samples, int offset, int count);
}
