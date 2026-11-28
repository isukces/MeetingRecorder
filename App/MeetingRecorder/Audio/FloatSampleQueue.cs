using NAudio.Wave;

namespace MeetingRecorder.Audio;

/// <summary>
///     Thread-safe queue of mono float samples acting as an <see cref="ISampleProvider" />.
///     WASAPI delivers buffers asynchronously; this queue decouples capture threads from the recording loop.
/// </summary>
public sealed class FloatSampleQueue : ISampleProvider
{
    public FloatSampleQueue(int sampleRate, int capacitySamples = 4_000_000)
    {
        _sampleRate = sampleRate;
        _capacity   = Math.Max(4096, capacitySamples);
    }

    /// <summary>Removes up to <c>buffer.Length</c> samples from the queue.</summary>
    private int Dequeue(Span<float> buffer)
    {
        var available = Math.Min(_samples.Count, buffer.Length);
        for (var i = 0; i < available; i++)
        {
            buffer[i] = _samples.Dequeue();
        }

        return available;
    }

    /// <summary>Append samples to the queue. The oldest samples are discarded when the queue is full.</summary>
    public void Push(ReadOnlySpan<float> samples)
    {
        if (samples.IsEmpty)
        {
            return;
        }

        lock(_sync)
        {
            foreach (var sample in samples)
            {
                _samples.Enqueue(sample);
            }

            // Nadmiar usuwany jest po zapisaniu, bo wcześniej kolejka mogła być pusta.
            var overflow = _samples.Count - _capacity;
            for (var i = 0; i < overflow; i++)
            {
                _samples.Dequeue();
                DroppedSamples++;
            }
        }

        _dataAvailable.Set();
    }

    /// <summary>Remove and return up to <paramref name="buffer" /> length samples. Returns 0 when the queue is empty.</summary>
    public int Read(Span<float> buffer)
    {
        lock(_sync)
        {
            var available = Math.Min(_samples.Count, buffer.Length);
            for (var i = 0; i < available; i++)
            {
                buffer[i] = _samples.Dequeue();
            }

            return available;
        }
    }

    public int Read(Span<float> buffer, int minSamples, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        var required = Math.Min(minSamples, buffer.Length);

        while (true)
        {
            lock(_sync)
            {
                if (_samples.Count >= required)
                {
                    return Dequeue(buffer);
                }
            }

            var remaining = deadline - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                // Przekroczono limit czekania, więc zwracamy to, co akurat jest dostępne.
                lock(_sync)
                {
                    if (_samples.Count == 0)
                    {
                        return 0;
                    }

                    return Dequeue(buffer);
                }
            }

            _dataAvailable.WaitOne(remaining);
        }
    }

    /// <summary>
    ///     Removes and returns samples as soon as at least one is available, waiting up to
    ///     <paramref name="timeout" /> for the first sample. Returns 0 when the queue stays empty.
    ///     The stream stays continuous: the next read continues exactly where this one stopped.
    /// </summary>
    public int ReadAny(Span<float> buffer, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;

        while (true)
        {
            lock(_sync)
            {
                if (_samples.Count > 0)
                {
                    return Dequeue(buffer);
                }
            }

            var remaining = deadline - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                return 0;
            }

            _dataAvailable.WaitOne(remaining);
        }
    }

    /// <summary>Number of samples currently waiting in the queue.</summary>
    public int PendingSamples
    {
        get
        {
            lock(_sync)
            {
                return _samples.Count;
            }
        }
    }

    /// <summary>Number of samples discarded because the queue overflowed.</summary>
    public long DroppedSamples { get; private set; }

    /// <summary>Format of the samples delivered by the queue, required by <see cref="ISampleProvider" />.</summary>
    public WaveFormat WaveFormat => WaveFormat.CreateIeeeFloatWaveFormat(_sampleRate, 1);

    private readonly Lock _sync = new();
    private readonly Queue<float> _samples = new();
    private readonly int _sampleRate;
    private readonly int _capacity;
    private readonly AutoResetEvent _dataAvailable = new(false);
}
