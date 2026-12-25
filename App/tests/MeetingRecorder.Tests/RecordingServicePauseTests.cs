using MeetingRecorder.Recording;
using MeetingRecorder.Settings;
using Xunit;

namespace MeetingRecorder.Tests;

public sealed class RecordingServicePauseTests
{
    [Fact]
    public void T01_PauseAndResume_ShouldRestartCaptureAndContinueWritingToSameFile()
    {
        var       capture = new TestCapture();
        var       writer  = new TestWriter();
        using var service = new RecordingService(new RecordingStateMachine(), capture, writer);
        var plan = new RecordingPlan
        {
            FilePath            = "test.wav",
            Format              = RecordingFormat.Wav,
            RoutingMode         = AudioRoutingMode.MonoMix,
            MicrophoneDeviceId  = "microphone",
            SystemAudioDeviceId = ""
        };

        Assert.True(service.Start(plan));
        Assert.True(SpinWait.SpinUntil(() => writer.WriteCount >= 3, TimeSpan.FromSeconds(3)));

        Assert.True(service.Pause());
        var writesBeforeResume = writer.WriteCount;
        Assert.Equal(RecordingState.Paused, service.State);
        Assert.Equal(1, capture.StopCount);
        Assert.Equal(0, writer.CloseCount);
        Thread.Sleep(30);
        Assert.Equal(writesBeforeResume, writer.WriteCount);

        Assert.True(service.Resume());
        Assert.Equal(RecordingState.Recording, service.State);
        Assert.True(SpinWait.SpinUntil(() => writer.WriteCount > writesBeforeResume, TimeSpan.FromSeconds(3)));
        Assert.Equal(2, capture.StartCount);
        Assert.Same(plan, capture.LastPlan);
        Assert.Equal(1, writer.OpenCount);

        Assert.True(service.Stop());
        Assert.Equal(1, writer.CloseCount);
        Assert.Equal(RecordingState.Idle, service.State);
    }

    private sealed class TestCapture : IAudioCaptureService
    {
        private int _capturing;
        private int _startCount;
        private int _stopCount;

        public int            StartCount => Volatile.Read(ref _startCount);
        public int            StopCount  => Volatile.Read(ref _stopCount);
        public RecordingPlan? LastPlan   { get; private set; }

        public void Start(RecordingPlan plan)
        {
            LastPlan = plan;
            Interlocked.Increment(ref _startCount);
            Volatile.Write(ref _capturing, 1);
        }

        public void Stop()
        {
            Interlocked.Increment(ref _stopCount);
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
        private int _openCount;
        private int _closeCount;
        private int _writeCount;

        public int OpenCount  => Volatile.Read(ref _openCount);
        public int CloseCount => Volatile.Read(ref _closeCount);
        public int WriteCount => Volatile.Read(ref _writeCount);

        public void Open(string path, RecordingFormat format, int sampleRate, int channelCount,
            int bitrateKbps)
        {
            Interlocked.Increment(ref _openCount);
        }

        public void Close()
        {
            Interlocked.Increment(ref _closeCount);
        }

        public void Write(float[] samples, int offset, int count)
        {
            Interlocked.Increment(ref _writeCount);
        }
    }
}
