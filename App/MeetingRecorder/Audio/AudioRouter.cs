using MeetingRecorder.Audio.Sources;
using MeetingRecorder.Settings;

namespace MeetingRecorder.Audio;

/// <summary>
///     Routes microphone and system audio into the recorded stream according to the selected mode.
///     Stereo mode places the microphone in the left channel and system audio in the right channel;
///     mono mode mixes both sources into a single channel with clipping protection.
///     Muting silences only the recorded signal - the sources keep running so the meters stay alive.
/// </summary>
public sealed class AudioRouter
{
    /// <summary>
    ///     Removes the samples that were written to the output and keeps the rest for the next call.
    /// </summary>
    private static void Consume(float[] buffer, ref int count, int used)
    {
        var rest = count - used;
        if (rest <= 0)
        {
            count = 0;
            return;
        }

        if (rest > MaxResidualSamples)
        {
            // Źródło wyprzedziło drugi kanał. Nadmiar to starszy dźwięk,
            // więc jest odrzucany zamiast być buforowany bez limitu.
            var drop = rest - MaxResidualSamples;
            buffer.AsSpan(drop, rest - drop).CopyTo(buffer);
            rest -= drop;
        }

        buffer.AsSpan(0, rest).CopyTo(buffer.AsSpan(0, rest));
        count = rest;
    }

    /// <summary>
    ///     Reads the next samples of a source into its buffer and returns the total number of
    ///     samples available for that channel. Samples that were not used yet stay in the buffer,
    ///     so the channel continues exactly where it stopped.
    /// </summary>
    private static int Fill(IAudioCaptureSource? source, float[] buffer, int count, ref int filled)
    {
        if (source is null || !source.HasDevice)
        {
            return filled;
        }

        // Źródło dostaje miejsce na najwyżej jeden blok. Podanie większego bufora
        // spowodowałoby, że resampler zapisałby w nim więcej próbek, niż się w nim mieści.
        var space = buffer.Length - filled;
        if (space <= 0)
        {
            return filled;
        }

        var length = Math.Min(count, space);

        var read = 0;
        try
        {
            read = source.ReadMono(buffer.AsSpan(filled, length));
        }
        catch (Exception)
        {
            return filled;
        }

        return filled + read;
    }

    private static float Peak(float[] buffer, int count)
    {
        var peak = 0f;
        for (var i = 0; i < count; i++)
        {
            var value = Math.Abs(buffer[i]);
            if (value > peak)
            {
                peak = value;
            }
        }

        return peak;
    }

    /// <summary>
    ///     Fills the interleaved output buffer with routed samples and returns the number of frames written.
    ///     Both channels are filled independently: a source that delivered nothing for a moment leaves
    ///     its own channel silent, but it does not hold back the other channel. Samples that were
    ///     not used yet stay in the buffer, so no audio is lost and none is stretched.
    /// </summary>
    public int Render(Span<float> output)
    {
        var channels = ChannelCount;
        var frames   = output.Length / channels;
        if (frames <= 0)
        {
            return 0;
        }

        var micCount    = Fill(_microphone, _microphoneBuffer, frames, ref _microphoneCount);
        var systemCount = Fill(_systemAudio, _systemAudioBuffer, frames, ref _systemAudioCount);

        var micPresent = _microphone is not null && _microphone.HasDevice;
        var sysPresent = _systemAudio is not null && _systemAudio.HasDevice;

        if (!micPresent && !sysPresent)
        {
            MicrophonePeak  = 0f;
            SystemAudioPeak = 0f;
            return 0;
        }

        // Długość bloku wyznacza tylko to źródło, które faktycznie dostarczyło próbki.
        // Źródło milczące albo nieobecne nie skraca nagrania, a jego kanał po prostu
        // zawiera ciszę. Dzięki temu brak danych w jednym kanale nie przesuwa czasu
        // nagrania i nie zamienia go w milczenie.
        var span = int.MaxValue;
        if (micPresent && micCount > 0)
        {
            span = micCount;
        }

        if (sysPresent && systemCount > 0 && systemCount < span)
        {
            span = systemCount;
        }

        if (span == int.MaxValue)
        {
            // Żadne źródło nie dostarczyło próbek, więc nie ma czego zapisać.
            MicrophonePeak  = 0f;
            SystemAudioPeak = 0f;
            return 0;
        }

        var micGain    = (float)MicrophoneGain;
        var systemGain = (float)SystemAudioGain;

        var micSilent    = micPresent && _microphone!.IsSilent;
        var systemSilent = sysPresent && _systemAudio!.IsSilent;

        var micMuted    = MicrophoneMuted || !micPresent || micSilent;
        var systemMuted = SystemAudioMuted || !sysPresent || systemSilent;

        // The level meter shows the signal of the source, not the signal that was recorded,
        // so it keeps working even when the channel is muted or the other source is late.
        MicrophonePeak  = Peak(_microphoneBuffer, Math.Min(micCount, frames));
        SystemAudioPeak = Peak(_systemAudioBuffer, Math.Min(systemCount, frames));

        if (Mode == AudioRoutingMode.MonoMix)
        {
            for (var frame = 0; frame < span; frame++)
            {
                var mic    = micMuted || frame >= micCount ? 0f : _microphoneBuffer[frame] * micGain;
                var system = systemMuted || frame >= systemCount ? 0f : _systemAudioBuffer[frame] * systemGain;
                var mixed  = mic + system;
                if (mixed > ClipThreshold)
                {
                    mixed = ClipThreshold;
                }
                else if (mixed < -ClipThreshold)
                {
                    mixed = -ClipThreshold;
                }

                output[frame] = mixed;
            }
        }
        else
        {
            for (var frame = 0; frame < span; frame++)
            {
                var mic    = micMuted || frame >= micCount ? 0f : _microphoneBuffer[frame] * micGain;
                var system = systemMuted || frame >= systemCount ? 0f : _systemAudioBuffer[frame] * systemGain;
                output[frame * 2]     = mic;
                output[frame * 2 + 1] = system;
            }
        }

        Consume(_microphoneBuffer, ref _microphoneCount, span);
        Consume(_systemAudioBuffer, ref _systemAudioCount, span);
        return span;
    }

    public void SetSources(IAudioCaptureSource? microphone, IAudioCaptureSource? systemAudio)
    {
        _microphone  = microphone;
        _systemAudio = systemAudio;
    }

    public AudioRoutingMode Mode { get; set; } = AudioRoutingMode.StereoMicrophoneLeftSystemRight;

    /// <summary>Gain applied to the microphone signal (1.0 = 100%).</summary>
    public double MicrophoneGain { get; set; } = 1.0;

    /// <summary>Gain applied to the system audio signal (1.0 = 100%).</summary>
    public double SystemAudioGain { get; set; } = 1.0;

    /// <summary>Whether the microphone signal is excluded from the recording.</summary>
    public bool MicrophoneMuted { get; set; }

    /// <summary>Whether the system audio signal is excluded from the recording.</summary>
    public bool SystemAudioMuted { get; set; }

    /// <summary>Number of channels produced by the router for the current mode.</summary>
    public int ChannelCount => Mode == AudioRoutingMode.MonoMix ? 1 : 2;

    /// <summary>Peak level of the microphone signal before muting, used by the level meter.</summary>
    public float MicrophonePeak { get; private set; }

    /// <summary>Peak level of the system audio signal before muting, used by the level meter.</summary>
    public float SystemAudioPeak { get; private set; }

    private const float ClipThreshold = 0.98f;

    /// <summary>
    ///     Limit of samples kept for a source that delivered more than the block needs.
    ///     The surplus would be audio recorded earlier than the signal of the other channel,
    ///     so it is dropped instead of being buffered without limit.
    /// </summary>
    private const int MaxResidualSamples = 32_768;

    /// <summary>Capacity of the sample buffers, large enough for several blocks of leftovers.</summary>
    private const int BufferCapacity = 65_536;

    private IAudioCaptureSource? _microphone;
    private IAudioCaptureSource? _systemAudio;

    private readonly float[] _microphoneBuffer = new float[BufferCapacity];
    private readonly float[] _systemAudioBuffer = new float[BufferCapacity];
    private int _microphoneCount;
    private int _systemAudioCount;
}
