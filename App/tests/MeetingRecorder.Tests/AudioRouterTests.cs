using MeetingRecorder.Audio;
using MeetingRecorder.Settings;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the routing of microphone and system audio into the recorded stream.
/// </summary>
public sealed class AudioRouterTests
{
    private static AudioRouter CreateRouter(AudioRoutingMode mode)
    {
        return new AudioRouter
        {
            Mode            = mode,
            MicrophoneGain  = 1.0,
            SystemAudioGain = 1.0
        };
    }

    [Fact]
    public void T01_StereoMode_ShouldPlaceMicrophoneLeftAndSystemRight()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new FakeAudioCaptureSource(new[] { 0.25f, 0.25f });
        var system     = new FakeAudioCaptureSource(new[] { -0.5f, -0.5f });
        router.SetSources(microphone, system);

        var output = new float[4];
        var frames = router.Render(output);

        Assert.Equal(2, frames);
        Assert.Equal(0.25f, output[0]);
        Assert.Equal(-0.5f, output[1]);
        Assert.Equal(0.25f, output[2]);
        Assert.Equal(-0.5f, output[3]);
    }

    [Fact]
    public void T02_MonoMode_ShouldMixBothSourcesIntoSingleChannel()
    {
        var router     = CreateRouter(AudioRoutingMode.MonoMix);
        var microphone = new FakeAudioCaptureSource(new[] { 0.4f });
        var system     = new FakeAudioCaptureSource(new[] { 0.2f });
        router.SetSources(microphone, system);

        var output = new float[2];
        var frames = router.Render(output);

        Assert.Equal(2, frames);
        Assert.Equal(0.6f, output[0], 5);
        Assert.Equal(0.6f, output[1], 5);
    }

    [Fact]
    public void T03_MonoMode_ShouldLimitSignalToClipThreshold()
    {
        var router     = CreateRouter(AudioRoutingMode.MonoMix);
        var microphone = new FakeAudioCaptureSource(new[] { 0.9f });
        var system     = new FakeAudioCaptureSource(new[] { 0.9f });
        router.SetSources(microphone, system);

        var output = new float[1];
        router.Render(output);

        Assert.True(output[0] <= 0.98f);
    }

    [Fact]
    public void T04_MutedMicrophone_ShouldSilenceLeftChannelButKeepLevelMeterAlive()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new FakeAudioCaptureSource(new[] { 0.8f });
        var system     = new FakeAudioCaptureSource(new[] { 0.1f });
        router.SetSources(microphone, system);
        router.MicrophoneMuted = true;

        var output = new float[2];
        router.Render(output);

        Assert.Equal(0f, output[0]);
        Assert.Equal(0.1f, output[1], 5);
        Assert.Equal(0.8f, router.MicrophonePeak, 5);
    }

    [Fact]
    public void T05_MutedSystemAudio_ShouldSilenceRightChannelButKeepLevelMeterAlive()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new FakeAudioCaptureSource(new[] { 0.8f });
        var system     = new FakeAudioCaptureSource(new[] { 0.1f });
        router.SetSources(microphone, system);
        router.SystemAudioMuted = true;

        var output = new float[2];
        router.Render(output);

        Assert.Equal(0.8f, output[0], 5);
        Assert.Equal(0f, output[1]);
        Assert.Equal(0.1f, router.SystemAudioPeak, 5);
    }

    [Fact]
    public void T06_GainAboveOneHundredPercent_ShouldScaleTheSignal()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new FakeAudioCaptureSource(new[] { 0.5f });
        router.SetSources(microphone, null);
        router.MicrophoneGain = 2.0;

        var output = new float[2];
        router.Render(output);

        Assert.Equal(1.0f, output[0], 5);
    }

    [Fact]
    public void T07_MissingSource_ShouldProduceSilenceWithoutFailure()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new FakeAudioCaptureSource(new[] { 0.5f });
        router.SetSources(microphone, null);

        var output = new float[2];
        var frames = router.Render(output);

        Assert.Equal(1, frames);
        Assert.Equal(0.5f, output[0], 5);
        Assert.Equal(0f, output[1]);
    }

    [Fact]
    public void T08_ChannelCount_ShouldFollowTheSelectedRoutingMode()
    {
        var stereo = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var mono   = CreateRouter(AudioRoutingMode.MonoMix);

        Assert.Equal(2, stereo.ChannelCount);
        Assert.Equal(1, mono.ChannelCount);
    }

    [Fact]
    public void T09_SourceWithMissingSamples_ShouldNotFabricateSilence()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new LimitedAudioCaptureSource(new[] { 0.5f, 0.6f }, samplesPerRead: 2);
        var system     = new FakeAudioCaptureSource(new[] { 0.1f });
        router.SetSources(microphone, system);

        var output = new float[8];
        var frames = router.Render(output);

        // Kanał mikrofonu zawiera tylko to, co urządzenie zdążyło dostarczyć.
        Assert.Equal(0.5f, output[0], 5);
        Assert.Equal(0.6f, output[2], 5);

        // Kanał dźwięku systemowego jest niezależny.
        Assert.Equal(0.1f, output[1], 5);
        Assert.Equal(0.1f, output[3], 5);

        // Próbki mikrofonu, które nie zmieściły się w bloku, nie znikają.
        // Kolejny blok zawiera je razem z próbkami źródła systemowego.
        var next = new float[8];
        router.Render(next);
        Assert.Equal(0.1f, next[1], 5);
    }

    [Fact]
    public void T10_SourceWithoutSamples_ShouldNotSilenceTheOtherChannel()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new LimitedAudioCaptureSource(Array.Empty<float>(), samplesPerRead: 0);
        var system     = new FakeAudioCaptureSource(new[] { 0.1f });
        router.SetSources(microphone, system);

        var output = new float[4];
        var frames = router.Render(output);

        Assert.Equal(2, frames);
        Assert.Equal(0f, output[0]);
        Assert.Equal(0.1f, output[1], 5);
    }

    [Fact]
    public void T11_MutedSource_ShouldStillAllowWritingFromTheOtherSource()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new FakeAudioCaptureSource(new[] { 0.75f });
        var system     = new FakeAudioCaptureSource(new[] { 0.25f });
        router.SetSources(microphone, system);
        router.MicrophoneMuted = true;

        var output = new float[4];
        var frames = router.Render(output);

        // Wyciszony mikrofon nie blokuje zapisu, ale jego kanał pozostaje cichy.
        Assert.Equal(2, frames);
        Assert.Equal(0f, output[0], 5);
        Assert.Equal(0.25f, output[1], 5);
    }

    [Fact]
    public void T12_PartialDelivery_ShouldContinueWithTheFollowingSamples()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new LimitedAudioCaptureSource(new[] { 0.1f, 0.2f, 0.3f, 0.4f }, samplesPerRead: 1);
        var system     = new FakeAudioCaptureSource(new[] { 0.9f });
        router.SetSources(microphone, system);

        // Mikrofon dostarcza po jednej próbce, więc w pierwszym bloku ma tylko jedną ramkę.
        var first = new float[2];
        Assert.Equal(1, router.Render(first));
        Assert.Equal(0.1f, first[0], 5);

        var second = new float[2];
        Assert.Equal(1, router.Render(second));
        Assert.Equal(0.2f, second[0], 5);
    }

    [Fact]
    public void T13_SilentSecondSource_ShouldNotShortenTheRecording()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new FakeAudioCaptureSource(new[] { 0.5f });
        var system     = new SilentAudioCaptureSource();
        router.SetSources(microphone, system);

        var output = new float[8];
        var frames = router.Render(output);

        // Milczące drugie źródło nie może skrócić bloku ani wyciszyć mikrofonu.
        Assert.Equal(4, frames);
        Assert.Equal(0.5f, output[0], 5);
        Assert.Equal(0.5f, output[2], 5);
        Assert.Equal(0.5f, output[4], 5);
        Assert.Equal(0.5f, output[6], 5);
        Assert.Equal(0f, output[1]);
    }

    [Fact]
    public void T14_RepeatedRenders_ShouldNotLoseSamples()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new FakeAudioCaptureSource(new[] { 0.5f });
        var system     = new FakeAudioCaptureSource(new[] { 0.25f });
        router.SetSources(microphone, system);

        var total  = 0;
        var output = new float[8];
        for (var i = 0; i < 100; i++)
        {
            total += router.Render(output);
        }

        // Każdy blok ma pełną długość, więc żadna próbka nie ginie.
        Assert.Equal(400, total);
    }

    [Fact]
    public void T15_SourceBehindTheOther_ShouldNotDropAlreadyDeliveredSamples()
    {
        var router     = CreateRouter(AudioRoutingMode.StereoMicrophoneLeftSystemRight);
        var microphone = new LimitedAudioCaptureSource(new[] { 0.1f, 0.2f }, samplesPerRead: 1);
        var system     = new FakeAudioCaptureSource(new[] { 0.9f });
        router.SetSources(microphone, system);

        var output = new float[2];
        var first  = router.Render(output);
        Assert.Equal(1, first);
        Assert.Equal(0.1f, output[0], 5);

        // Następna próbka mikrofonu musi trafić do nagrania, a nie zniknąć.
        var second = router.Render(output);
        Assert.Equal(1, second);
        Assert.Equal(0.2f, output[0], 5);
    }
}
