using System.Diagnostics;
using MeetingRecorder.Audio;
using MeetingRecorder.Audio.Sources;

namespace MeetingRecorder.Recording;

/// <summary>
///     Owns the capture pipeline: opens the selected devices, routes their signals and
///     exposes the routed stream to the recorder. Also reports per-source levels so the UI
///     can show meters even while muted.
/// </summary>
public sealed class AudioCaptureService : IAudioCaptureService, IDisposable
{
    public AudioCaptureService(
        Action<double>? microphoneLevelSink = null,
        Action<double>? systemAudioLevelSink = null)
    {
        _microphoneLevelSink  = microphoneLevelSink ?? (_ => { });
        _systemAudioLevelSink = systemAudioLevelSink ?? (_ => { });
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Stop();
    }

    /// <summary>
    ///     Reads the next routed block of interleaved samples. Returns the number of frames written;
    ///     zero means the devices did not deliver data yet.
    /// </summary>
    public int ReadFrames(Span<float> buffer)
    {
        if (!IsCapturing)
        {
            return 0;
        }

        var frames = _router.Render(buffer);
        UpdateLevels();
        return frames;
    }

    public void Start(RecordingPlan plan)
    {
        if (plan is null)
        {
            throw new ArgumentNullException(nameof(plan));
        }

        Stop();

        _router.Mode             = plan.RoutingMode;
        _router.MicrophoneGain   = plan.MicrophoneGain;
        _router.SystemAudioGain  = plan.SystemAudioGain;
        _router.MicrophoneMuted  = plan.MicrophoneMuted;
        _router.SystemAudioMuted = plan.SystemAudioMuted;

        WasapiCaptureSource? microphone  = null;
        WasapiCaptureSource? systemAudio = null;

        try
        {
            if (!string.IsNullOrWhiteSpace(plan.MicrophoneDeviceId))
            {
                microphone = new WasapiCaptureSource(plan.MicrophoneDeviceId, loopback: false, plan.SampleRate);
                microphone.Start();
            }

            if (!string.IsNullOrWhiteSpace(plan.SystemAudioDeviceId))
            {
                systemAudio = new WasapiCaptureSource(plan.SystemAudioDeviceId, loopback: true, plan.SampleRate);
                systemAudio.Start();
            }
        }
        catch
        {
            microphone?.Dispose();
            systemAudio?.Dispose();
            throw;
        }

        _microphone  = microphone;
        _systemAudio = systemAudio;
        _router.SetSources(microphone, systemAudio);
        IsCapturing = true;
        Trace.WriteLine($"AudioCaptureService.Start: capturing={IsCapturing}");
    }

    public void Stop()
    {
        Trace.WriteLine($"AudioCaptureService.Stop: capturing={IsCapturing}");
        IsCapturing = false;

        var microphone = _microphone;
        _microphone = null;
        microphone?.Dispose();

        var systemAudio = _systemAudio;
        _systemAudio = null;
        systemAudio?.Dispose();

        _router.SetSources(null, null);
    }

    private void UpdateLevels()
    {
        _microphoneLevelSink(_router.MicrophonePeak);
        _systemAudioLevelSink(_router.SystemAudioPeak);
    }

    public bool IsCapturing { get; private set; }

    private readonly AudioRouter _router = new();
    private readonly Action<double> _microphoneLevelSink;
    private readonly Action<double> _systemAudioLevelSink;

    private WasapiCaptureSource? _microphone;
    private WasapiCaptureSource? _systemAudio;
    private bool _disposed;
}
