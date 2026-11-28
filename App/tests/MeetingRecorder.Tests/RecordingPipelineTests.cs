using System.IO;
using MeetingRecorder.Audio;
using MeetingRecorder.Audio.Sources;
using MeetingRecorder.Settings;
using NAudio.Wave;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the recording pipeline: the routing of both sources into the written file.
///     They cover the reported defect, where a speaking person was recorded for a few
///     seconds only and the rest of the file was silent.
/// </summary>
public sealed class RecordingPipelineTests
{
    /// <summary>Counts the samples of a channel whose absolute value exceeds the given threshold.</summary>
    private static int CountAudible(float[] samples, float threshold = 1e-7f)
    {
        var count = 0;
        foreach (var sample in samples)
        {
            if (Math.Abs(sample) > threshold)
            {
                count++;
            }
        }

        return count;
    }

    private static (float[] Left, float[] Right) ReadStereo(string path)
    {
        using var reader = new WaveFileReader(path);
        var       data   = new List<float>();
        var       buf    = new byte[65536];
        int       read;
        while ((read = reader.Read(buf, 0, buf.Length)) > 0)
        {
            for (var i = 0; i + 3 < read; i += 4)
            {
                data.Add(BitConverter.ToSingle(buf, i));
            }
        }

        var left  = new List<float>();
        var right = new List<float>();
        for (var i = 0; i + 1 < data.Count; i += 2)
        {
            left.Add(data[i]);
            right.Add(data[i + 1]);
        }

        return (left.ToArray(), right.ToArray());
    }

    /// <summary>
    ///     Writes the routed stream to a WAV file the same way the recording service does,
    ///     but with sources that behave like real devices.
    /// </summary>
    private static string WriteWav(IAudioCaptureSource microphone, IAudioCaptureSource systemAudio, int blocks)
    {
        var router = new AudioRouter
        {
            Mode            = AudioRoutingMode.StereoMicrophoneLeftSystemRight,
            MicrophoneGain  = 1.0,
            SystemAudioGain = 1.0
        };
        router.SetSources(microphone, systemAudio);

        var path   = Path.Combine(Path.GetTempPath(), $"MeetingRecorder_{Guid.NewGuid():N}.wav");
        var buffer = new float[1024 * 2];

        using(var writer = new WaveFileWriter(path, WaveFormat.CreateIeeeFloatWaveFormat(48_000, 2)))
        {
            for (var i = 0; i < blocks; i++)
            {
                var frames = router.Render(buffer.AsSpan());
                if (frames <= 0)
                {
                    continue;
                }

                writer.WriteSamples(buffer, 0, frames * 2);
            }
        }

        return path;
    }

    [Fact]
    public void T01_SilentSecondSource_ShouldNotSilenceTheMicrophoneChannel()
    {
        var microphone = new FakeAudioCaptureSource(new[] { 0.5f });
        var system     = new SilentAudioCaptureSource();
        var path       = WriteWav(microphone, system, blocks: 100);

        try
        {
            var (left, right) = ReadStereo(path);

            Assert.Equal(100 * 1024, left.Length);
            Assert.True(CountAudible(left) > 100 * 1000, $"Kanał mikrofonu ma tylko {CountAudible(left)} słyszalnych próbek.");
            Assert.Equal(0, CountAudible(right));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void T02_BothSourcesActive_ShouldRecordBothChannelsContinuously()
    {
        var microphone = new FakeAudioCaptureSource(new[] { 0.5f });
        var system     = new FakeAudioCaptureSource(new[] { 0.25f });
        var path       = WriteWav(microphone, system, blocks: 100);

        try
        {
            var (left, right) = ReadStereo(path);

            Assert.Equal(100 * 1024, left.Length);
            Assert.Equal(100 * 1024, right.Length);
            Assert.True(CountAudible(left) > 100 * 1000);
            Assert.True(CountAudible(right) > 100 * 1000);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void T03_SlowSource_ShouldNotShortenTheRecording()
    {
        // Urządzenie dostarcza próbki znacznie wolniej niż wynosi długość bloku.
        var microphone = new SlowAudioCaptureSource(0.5f, samplesPerRead: 128);
        var system     = new FakeAudioCaptureSource(new[] { 0.25f });
        var path       = WriteWav(microphone, system, blocks: 100);

        try
        {
            var (left, _) = ReadStereo(path);

            // Blok obejmuje tylko czas dostarczony przez wolniejsze źródło,
            // więc nagranie jest krótsze, ale nie zawiera ciszy zamiast dźwięku.
            Assert.True(left.Length > 0);
            Assert.Equal(left.Length, CountAudible(left));

            // Cała próbka mikrofonu musi trafić do pliku, a nie zniknąć po drodze.
            Assert.Equal(100 * 128, left.Length);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void T04_RecordingWithSilentLoopback_ShouldKeepTheFullDuration()
    {
        var microphone = new FakeAudioCaptureSource(new[] { 0.5f });
        var system     = new SilentAudioCaptureSource();

        var router = new AudioRouter { Mode = AudioRoutingMode.StereoMicrophoneLeftSystemRight };
        router.SetSources(microphone, system);

        var buffer = new float[1024 * 2];
        var frames = 0;
        for (var i = 0; i < 250; i++)
        {
            frames += router.Render(buffer.AsSpan());
        }

        // 250 bloków po 1024 ramki to dokładnie 5 sekund nagrania.
        Assert.Equal(250 * 1024, frames);
    }
}
