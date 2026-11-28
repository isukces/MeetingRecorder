using System.IO;
using MeetingRecorder.Settings;
using NAudio.MediaFoundation;
using NAudio.Wave;

namespace MeetingRecorder.Recording;

/// <summary>
///     Writes recordings to disk. WAV is streamed directly; MP3 is produced by the Windows
///     Media Foundation encoder, which requires an intermediate WAV file.
/// </summary>
public sealed class AudioFileWriter : IAudioFileWriter, IDisposable
{
    /// <summary>
    ///     Builds the 16-bit PCM format used as the intermediate representation for the MP3 encoder.
    /// </summary>
    private static WaveFormat CreatePcm16Format(int sampleRate, int channelCount)
    {
        const int bitsPerSample = 16;
        var       blockAlign    = bitsPerSample / 8 * channelCount;
        var       byteRate      = sampleRate * blockAlign;

        return WaveFormat.CreateCustomFormat(WaveFormatEncoding.Pcm, sampleRate, channelCount, byteRate, blockAlign,
            bitsPerSample);
    }

    /// <summary>
    ///     Verifies that the Windows Media Foundation MP3 encoder is available for the requested format.
    ///     Throws <see cref="InvalidOperationException" /> when no encoder matches.
    /// </summary>
    public static void EnsureMp3EncoderAvailable(int sampleRate, int channelCount)
    {
        var waveFormat = CreatePcm16Format(sampleRate, channelCount);
        var mediaType  = MediaFoundationEncoder.SelectMediaType(AudioSubtypes.MFAudioFormat_MP3, waveFormat, 192_000);
        if (mediaType is null)
        {
            throw new InvalidOperationException(
                "No MP3 encoder is available for the requested format on this system. Use WAV or install the Media Foundation MP3 encoder.");
        }

        mediaType.Dispose();
    }

    public void Close()
    {
        lock(_sync)
        {
            if (_closed)
            {
                return;
            }

            _closed = true;

            var writer = _writer;
            _writer = null;
            writer?.Dispose();

            var temporaryPath = _wavPath;
            _wavPath = null;

            var targetPath = _targetPath;
            _targetPath = null;

            if (temporaryPath is null || targetPath is null || _format != RecordingFormat.Mp3)
            {
                return;
            }

            EncodeToMp3(temporaryPath, targetPath);
        }
    }

    public void Dispose()
    {
        Close();
    }

    private void EncodeToMp3(string temporaryPath, string targetPath)
    {
        try
        {
            using var reader         = new WaveFileReader(temporaryPath);
            var       desiredBitrate = _bitrateKbps * 1000;
            MediaFoundationEncoder.EncodeToMp3(reader, targetPath, desiredBitrate);
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
            catch (IOException)
            {
                // The temporary file may still be locked; it is removed on the next successful run.
            }
        }
    }

    public void Open(string path, RecordingFormat format, int sampleRate, int channelCount,
        int bitrateKbps)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("The output path must not be empty.", nameof(path));
        }

        lock(_sync)
        {
            Close();

            _targetPath   = path;
            _format       = format;
            _sampleRate   = sampleRate;
            _channelCount = Math.Max(1, channelCount);
            _bitrateKbps  = bitrateKbps <= 0 ? 192 : bitrateKbps;
            _closed       = false;

            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (format == RecordingFormat.Mp3)
            {
                EnsureMp3EncoderAvailable(_sampleRate, _channelCount);

                var temporaryPath = path + ".wav.tmp";
                _wavPath = temporaryPath;

                // Koder Media Foundation przyjmuje wejście PCM, a format zmiennoprzecinkowy
                // nie jest obsługiwany przez każdy z nich. Plik pośredni jest więc zapisywany
                // jako 16-bitowy PCM, który każdy koder MP3 obsługuje.
                var waveFormat = CreatePcm16Format(_sampleRate, _channelCount);
                _writer = new WaveFileWriter(temporaryPath, waveFormat);
                return;
            }

            var targetWaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(_sampleRate, _channelCount);
            _writer = new WaveFileWriter(path, targetWaveFormat);
        }
    }

    public void Write(float[] samples, int offset, int count)
    {
        if (samples is null)
        {
            throw new ArgumentNullException(nameof(samples));
        }

        lock(_sync)
        {
            var writer = _writer;
            if (writer is null || _closed)
            {
                return;
            }

            writer.WriteSamples(samples, offset, count);
        }
    }

    private readonly Lock _sync = new();

    private string? _wavPath;
    private string? _targetPath;
    private RecordingFormat _format;
    private WaveFileWriter? _writer;
    private int _sampleRate;
    private int _channelCount;
    private int _bitrateKbps;
    private bool _closed;
}
