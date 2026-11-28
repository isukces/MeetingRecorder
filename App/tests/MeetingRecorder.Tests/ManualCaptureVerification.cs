using System.IO;
using MeetingRecorder.Audio;
using MeetingRecorder.Audio.Sources;
using MeetingRecorder.Recording;
using MeetingRecorder.Settings;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Manual verification of the capture pipeline against a real device. The test is skipped
///     unless the environment variable MEETINGRECORDER_E2E is set to "1", because it needs
///     a working microphone.
/// </summary>
public sealed class ManualCaptureVerification
{
    [Fact]
    public void T01_RealCapture_ShouldProduceContinuousRecording()
    {
        if (Environment.GetEnvironmentVariable("MEETINGRECORDER_E2E") != "1")
        {
            return;
        }

        var enumerator = new MMDeviceEnumerator();
        var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture,
            Role.Multimedia);

        using var source = new WasapiCaptureSource(device.ID, loopback: false, targetSampleRate: 48_000);
        source.Start();

        var buffer   = new float[1024];
        var samples  = new List<float>();
        var deadline = DateTime.UtcNow.AddSeconds(10);

        while (DateTime.UtcNow < deadline)
        {
            var read = source.ReadMono(buffer.AsSpan());
            if (read <= 0)
            {
                continue;
            }

            for (var i = 0; i < read; i++)
            {
                samples.Add(buffer[i]);
            }
        }

        source.Stop();

        // Nagranie musi trwać tyle, ile trwało nagrywanie. Wcześniejsza wersja
        // potoku nagrywała ułamek tego czasu, a reszta pliku była ciszą.
        Assert.True(samples.Count > 48_000 * 9, $"Zebrano za mało próbek: {samples.Count}.");

        // Zero próbek o wartości dokładnie zero oznaczałoby wstawioną ciszę.
        var exactZeros = 0;
        for (var i = 0; i < samples.Count; i++)
        {
            if (samples[i] == 0f)
            {
                exactZeros++;
            }
        }

        var zeroRatio = (double)exactZeros / samples.Count;
        Assert.True(zeroRatio < 0.01, $"Zbyt wiele zer: {zeroRatio:P2}.");
    }

    [Fact]
    public void T02_RealCapture_ShouldProducePlayableMp3()
    {
        if (Environment.GetEnvironmentVariable("MEETINGRECORDER_E2E") != "1")
        {
            return;
        }

        var enumerator = new MMDeviceEnumerator();
        var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture,
            Role.Multimedia);

        var path = Path.Combine(Path.GetTempPath(), $"MeetingRecorder_{Guid.NewGuid():N}.mp3");

        using(var source = new WasapiCaptureSource(device.ID, loopback: false, targetSampleRate: 48_000))
        {
            source.Start();

            using var writer = new AudioFileWriter();
            writer.Open(path, RecordingFormat.Mp3, 48_000, 1, 192);

            var buffer   = new float[1024];
            var deadline = DateTime.UtcNow.AddSeconds(3);
            while (DateTime.UtcNow < deadline)
            {
                var read = source.ReadMono(buffer.AsSpan());
                if (read <= 0)
                {
                    continue;
                }

                writer.Write(buffer, 0, read);
            }

            source.Stop();
            writer.Close();
        }

        try
        {
            Assert.True(File.Exists(path), "Plik MP3 nie powstał.");
            Assert.True(new FileInfo(path).Length > 1024, "Plik MP3 jest pusty.");

            using var reader = new MediaFoundationReader(path);
            Assert.Equal(48_000, reader.WaveFormat.SampleRate);
            Assert.True(reader.TotalTime > TimeSpan.FromSeconds(1), $"Krótki plik: {reader.TotalTime}.");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void T03_RouterWithSilentSecondSource_ShouldStillRecordTheFirstOne()
    {
        if (Environment.GetEnvironmentVariable("MEETINGRECORDER_E2E") != "1")
        {
            return;
        }

        var enumerator = new MMDeviceEnumerator();
        var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture,
            Role.Multimedia);

        using var microphone = new WasapiCaptureSource(device.ID, loopback: false, targetSampleRate: 48_000);
        microphone.Start();

        var router = new AudioRouter { Mode = AudioRoutingMode.StereoMicrophoneLeftSystemRight };
        router.SetSources(microphone, null);

        var buffer   = new float[1024 * 2];
        var nonZero  = 0;
        var deadline = DateTime.UtcNow.AddSeconds(3);

        while (DateTime.UtcNow < deadline)
        {
            var frames = router.Render(buffer.AsSpan());
            for (var i = 0; i < frames * 2; i += 2)
            {
                if (Math.Abs(buffer[i]) > 1e-6f)
                {
                    nonZero++;
                }
            }
        }

        microphone.Stop();

        // Drugie źródło milczy, ale mikrofon musi trafić do nagrania.
        Assert.True(nonZero > 1000, $"Zapisano tylko {nonZero} niezerowych próbek mikrofonu.");
    }

    [Fact]
    public void T04_RouterWithBothSources_ShouldRecordBothChannels()
    {
        if (Environment.GetEnvironmentVariable("MEETINGRECORDER_E2E") != "1")
        {
            return;
        }

        var enumerator = new MMDeviceEnumerator();
        var micDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture,
            Role.Multimedia);
        var spkDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Render,
            Role.Multimedia);

        using var microphone  = new WasapiCaptureSource(micDevice.ID, loopback: false, targetSampleRate: 48_000);
        using var systemAudio = new WasapiCaptureSource(spkDevice.ID, loopback: true, targetSampleRate: 48_000);
        microphone.Start();
        systemAudio.Start();

        // Bez odtwarzanego dźwięku pętla zwrotna nie ma czego przechwycić,
        // więc test musi sam zagrać sygnał przez głośniki.
        var       generator = new SignalGenerator { Type = SignalGeneratorType.Sin, Frequency = 440, Gain = 0.3 };
        using var output    = new WasapiOut(spkDevice, AudioClientShareMode.Shared, useEventSync: false, latency: 200);
        output.Init(generator.ToWaveProvider());
        output.Play();

        var router = new AudioRouter { Mode = AudioRoutingMode.StereoMicrophoneLeftSystemRight };
        router.SetSources(microphone, systemAudio);

        var buffer      = new float[1024 * 2];
        var micNonZero  = 0;
        var sysNonZero  = 0;
        var totalFrames = 0;
        var deadline    = DateTime.UtcNow.AddSeconds(3);

        while (DateTime.UtcNow < deadline)
        {
            var frames = router.Render(buffer.AsSpan());
            totalFrames += frames;
            for (var i = 0; i < frames; i++)
            {
                if (Math.Abs(buffer[i * 2]) > 1e-6f)
                {
                    micNonZero++;
                }

                if (Math.Abs(buffer[i * 2 + 1]) > 1e-6f)
                {
                    sysNonZero++;
                }
            }
        }

        output.Stop();
        microphone.Stop();
        systemAudio.Stop();

        // Oba kanały muszą być zapisywane niezależnie od siebie.
        Assert.True(totalFrames > 48_000, $"Zapisano za mało ramek: {totalFrames}.");
        Assert.True(micNonZero > 1000, $"Kanał mikrofonu pusty: {micNonZero}.");
        Assert.True(sysNonZero > 0, $"Kanał dźwięku systemowego pusty: {sysNonZero}.");
    }
}
