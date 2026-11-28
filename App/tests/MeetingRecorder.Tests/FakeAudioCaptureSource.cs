using MeetingRecorder.Audio.Sources;

namespace MeetingRecorder.Tests;

/// <summary>
///     Test double of a capture source returning a fixed sample pattern.
/// </summary>
internal sealed class FakeAudioCaptureSource : IAudioCaptureSource
{
    public FakeAudioCaptureSource(float[] samples)
    {
        _samples = samples;
    }

    public int ReadMono(Span<float> buffer)
    {
        if (_samples.Length == 0)
        {
            return 0;
        }

        // Wzór jest odtwarzany cyklicznie, aby źródło zachowywało się jak ciągły strumień.
        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = _samples[i % _samples.Length];
        }

        return buffer.Length;
    }

    public bool HasDevice { get; set; } = true;

    public bool IsSilent => false;

    private readonly float[] _samples;
}

/// <summary>
///     Test double of a capture source that delivers only a limited number of samples,
///     imitating a device that has not yet produced the whole requested block.
/// </summary>
internal sealed class LimitedAudioCaptureSource : IAudioCaptureSource
{
    public LimitedAudioCaptureSource(float[] samples, int samplesPerRead)
    {
        _samples        = samples;
        _samplesPerRead = samplesPerRead;
    }

    public int ReadMono(Span<float> buffer)
    {
        var remaining = _samples.Length - _position;
        var count     = Math.Min(Math.Min(buffer.Length, _samplesPerRead), remaining);
        if (count <= 0)
        {
            return 0;
        }

        _samples.AsSpan(_position, count).CopyTo(buffer);
        _position += count;
        return count;
    }

    public bool HasDevice { get; set; } = true;

    public bool IsSilent => false;

    private readonly float[] _samples;
    private readonly int _samplesPerRead;
    private int _position;
}

/// <summary>
///     Test double of a capture source that delivers a limited number of samples in every
///     read, imitating a device that produces data slower than the block size.
/// </summary>
internal sealed class SlowAudioCaptureSource : IAudioCaptureSource
{
    public SlowAudioCaptureSource(float value, int samplesPerRead)
    {
        _value          = value;
        _samplesPerRead = samplesPerRead;
    }

    public int ReadMono(Span<float> buffer)
    {
        var count = Math.Min(buffer.Length, _samplesPerRead);
        for (var i = 0; i < count; i++)
        {
            buffer[i] = _value;
        }

        return count;
    }

    public bool HasDevice { get; set; } = true;

    public bool IsSilent => false;

    private readonly float _value;
    private readonly int _samplesPerRead;
}

/// <summary>
///     Test double of a capture source that delivers nothing, imitating a silent loopback
///     that raises no events while nothing is played back.
/// </summary>
internal sealed class SilentAudioCaptureSource : IAudioCaptureSource
{
    public int ReadMono(Span<float> buffer)
    {
        return 0;
    }

    public bool HasDevice { get; set; } = true;

    public bool IsSilent => true;
}
