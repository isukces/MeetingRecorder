using System.IO;
using MeetingRecorder.Recording;
using MeetingRecorder.Settings;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the event raised after a successful recording: the path of the saved file
///     is published only when the file has been closed without an error.
/// </summary>
public sealed class RecordingCompletedTests
{
    [Fact]
    public void T01_StopAfterSuccessfulRecording_ShouldPublishTheFilePath()
    {
        var       capture = new TestCapture();
        var       writer  = new TestWriter();
        using var service = new RecordingService(new RecordingStateMachine(), capture, writer);
        var plan = new RecordingPlan
        {
            FilePath            = @"C:\Recordings\meeting.wav",
            Format              = RecordingFormat.Wav,
            RoutingMode         = AudioRoutingMode.MonoMix,
            MicrophoneDeviceId  = "microphone",
            SystemAudioDeviceId = ""
        };

        string? publishedPath = null;
        service.RecordingCompleted += (_, e) => publishedPath = e.FilePath;

        Assert.True(service.Start(plan));
        Assert.True(service.Stop());

        Assert.Equal(@"C:\Recordings\meeting.wav", publishedPath);
    }

    [Fact]
    public void T02_StopWithFailingWriter_ShouldNotPublishTheFilePath()
    {
        var       capture = new TestCapture();
        var       writer  = new FailingWriter();
        using var service = new RecordingService(new RecordingStateMachine(), capture, writer);
        var plan = new RecordingPlan
        {
            FilePath            = @"C:\Recordings\meeting.wav",
            Format              = RecordingFormat.Wav,
            RoutingMode         = AudioRoutingMode.MonoMix,
            MicrophoneDeviceId  = "microphone",
            SystemAudioDeviceId = ""
        };

        var published = false;
        service.RecordingCompleted += (_, _) => published = true;

        Assert.True(service.Start(plan));
        Assert.False(service.Stop());

        Assert.False(published);
    }

    [Fact]
    public void T03_PauseAndResume_ShouldNotPublishTheFilePath()
    {
        var       capture = new TestCapture();
        var       writer  = new TestWriter();
        using var service = new RecordingService(new RecordingStateMachine(), capture, writer);
        var plan = new RecordingPlan
        {
            FilePath            = @"C:\Recordings\meeting.wav",
            Format              = RecordingFormat.Wav,
            RoutingMode         = AudioRoutingMode.MonoMix,
            MicrophoneDeviceId  = "microphone",
            SystemAudioDeviceId = ""
        };

        var published = false;
        service.RecordingCompleted += (_, _) => published = true;

        Assert.True(service.Start(plan));
        Assert.True(service.Pause());
        Assert.True(service.Resume());

        Assert.False(published);
    }

    private sealed class TestCapture : IAudioCaptureService
    {
        private int _capturing;

        public void Start(RecordingPlan plan)
        {
            Volatile.Write(ref _capturing, 1);
        }

        public void Stop()
        {
            Volatile.Write(ref _capturing, 0);
        }

        public int ReadFrames(Span<float> buffer)
        {
            Thread.Sleep(2);
            if (Volatile.Read(ref _capturing) == 0)
            {
                return 0;
            }

            buffer[..64].Fill(0.5f);
            return 64;
        }
    }

    private sealed class TestWriter : IAudioFileWriter
    {
        public void Open(string path, RecordingFormat format, int sampleRate, int channelCount,
            int bitrateKbps)
        {
        }

        public void Close()
        {
        }

        public void Write(float[] samples, int offset, int count)
        {
        }
    }

    private sealed class FailingWriter : IAudioFileWriter
    {
        private bool _failed;

        public void Open(string path, RecordingFormat format, int sampleRate, int channelCount,
            int bitrateKbps)
        {
        }

        public void Close()
        {
            // Błąd zgłaszany jest tylko przy pierwszym zamknięciu, bo zamykanie
            // pliku następuje ponownie przy zwolnieniu usługi.
            if (_failed)
            {
                return;
            }

            _failed = true;
            throw new IOException("The file cannot be closed.");
        }

        public void Write(float[] samples, int offset, int count)
        {
        }
    }
}
