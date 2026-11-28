using NAudio.CoreAudioApi;
using NAudio.Dsp;
using NAudio.Wave;

namespace MeetingRecorder.Audio.Sources;

/// <summary>
///     Capture source backed by WASAPI. Captures either a microphone (capture flow)
///     or system audio (loopback of a render device) and exposes mono float samples
///     resampled to the target sample rate.
/// </summary>
public sealed class WasapiCaptureSource : IAudioCaptureSource, IDisposable
{
    public WasapiCaptureSource(string id, bool loopback, int targetSampleRate = 48_000)
    {
        _id               = id ?? throw new ArgumentNullException(nameof(id));
        _loopback         = loopback;
        _targetSampleRate = targetSampleRate;
        _enumerator       = new MMDeviceEnumerator();
    }

    /// <summary>
    ///     Determines whether the format carries IEEE float samples. The extensible format
    ///     hides the real encoding in its sub-format, so it has to be inspected separately.
    /// </summary>
    private static bool IsFloatFormat(WaveFormat format)
    {
        if (format.Encoding == WaveFormatEncoding.IeeeFloat)
        {
            return true;
        }

        if (format is WaveFormatExtensible extensible)
        {
            return extensible.SubFormat == AudioMediaSubtypes.MEDIASUBTYPE_IEEE_FLOAT;
        }

        return false;
    }

    private static void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        // Zatrzymanie przechwytywania nie wymaga reakcji - planowany koniec nagrania
        // wygląda tak samo.
    }

    /// <summary>Reads a signed 24-bit little-endian sample and returns it as a 32-bit integer.</summary>
    private static int ReadInt24(byte[] buffer, int offset)
    {
        var value = buffer[offset] | (buffer[offset + 1] << 8) | (buffer[offset + 2] << 16);
        if ((value & 0x00800000) != 0)
        {
            value |= unchecked((int)0xFF000000);
        }

        return value;
    }

    /// <summary>Reads a single sample of the given format and normalises it to the range -1..1.</summary>
    private static float ReadSample(byte[] buffer, int offset, WaveFormat format, bool isFloat)
    {
        var bitsPerSample = format.BitsPerSample;

        if (isFloat)
        {
            if (bitsPerSample == 64)
            {
                return (float)BitConverter.ToDouble(buffer, offset);
            }

            return BitConverter.ToSingle(buffer, offset);
        }

        switch (bitsPerSample)
        {
            case 8:
                // 8-bit PCM is unsigned in the WAV convention.
                return (buffer[offset] - 128) / 128f;

            case 16:
                return BitConverter.ToInt16(buffer, offset) / 32768f;

            case 24:
                return ReadInt24(buffer, offset) / 8_388_608f;

            case 32:
                return BitConverter.ToInt32(buffer, offset) / 2_147_483_648f;

            default:
                throw new NotSupportedException($"Unsupported device format: {format}.");
        }
    }

    public void Dispose()
    {
        Stop();
        _enumerator.Dispose();
    }

    /// <summary>
    ///     Decides how long to wait for data. A device that has been quiet for a while
    ///     (a loopback while nothing is played back) must not delay the whole recording,
    ///     so in that case waiting is skipped.
    /// </summary>
    private TimeSpan NextWaitTime()
    {
        var lastDataAt = _lastDataAt;
        if (lastDataAt is null)
        {
            return ReadTimeout;
        }

        var silence = DateTime.UtcNow - lastDataAt.Value;
        return silence > SilenceThreshold ? TimeSpan.Zero : ReadTimeout;
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        var queue  = _queue;
        var format = _deviceFormat;
        if (queue is null || format is null)
        {
            return;
        }

        try
        {
            // Zdarzenie dostarcza bufor o stałym rozmiarze, ale ważne są tylko bajty
            // zapisane przez urządzenie. Konwersja całego buforu wprowadziłaby do kolejki
            // zawartość spoza zakresu danych, czyli szum w miejscu, gdzie urządzenie
            // nie zapisało jeszcze próbek.
            var validBytes = Math.Min(e.BytesRecorded, e.Buffer.Length);
            var samples    = ToMonoSamples(e.Buffer, format, validBytes);
            if (samples.Length > 0)
            {
                queue.Push(samples);
                _lastDataAt = DateTime.UtcNow;
            }
        }
        catch (Exception)
        {
            // Uszkodzona ramka nie może zatrzymać przechwytywania; kolejne ramki
            // mogą być poprawne, a brakujące próbki są i tak widoczne w nagraniu.
        }
    }

    /// <summary>
    ///     Reads the samples that are already available, without waiting for more.
    /// </summary>
    private int ReadAvailable(FloatSampleQueue queue, Span<float> buffer)
    {
        var resampler = _resampler;
        if (resampler is null)
        {
            return queue.ReadAny(buffer, TimeSpan.Zero);
        }

        return ReadResampled(queue, buffer, resampler, TimeSpan.Zero);
    }

    /// <summary>
    ///     Reads mono samples in the target sample rate. The call returns the samples the
    ///     device has already delivered and never pads the result with silence. A short result
    ///     means the device delivered less than a full block, not that it went quiet.
    /// </summary>
    public int ReadMono(Span<float> buffer)
    {
        var queue = _queue;
        if (queue is null)
        {
            return 0;
        }

        // Pętla zwrotna milczy, gdy nic nie jest odtwarzane, i wtedy w ogóle nie
        // zgłasza zdarzeń. Czekanie na jej dane opóźniałoby całe nagranie,
        // więc odczyt z niej nigdy nie blokuje. Cisza w tym kanale jest prawdziwą
        // ciszą, a nie brakiem danych.
        if (_loopback)
        {
            return ReadAvailable(queue, buffer);
        }

        var wait      = NextWaitTime();
        var resampler = _resampler;
        if (resampler is null)
        {
            // Urządzenie pracuje, więc czekamy na komplet bloku. Dzięki temu blok
            // nigdy nie zawiera domieszanej ciszy.
            return queue.Read(buffer, buffer.Length, wait);
        }

        return ReadResampled(queue, buffer, resampler, wait);
    }

    /// <summary>
    ///     Resamples the raw device stream to the target rate. The resampler works on whole
    ///     input blocks, so the raw samples are collected until a complete block is available.
    ///     Only then the resampler runs, which keeps the output free of fabricated silence.
    /// </summary>
    private int ReadResampled(FloatSampleQueue queue, Span<float> buffer, WdlResampler resampler, TimeSpan wait)
    {
        var framesRequested = buffer.Length;
        var inputNeeded     = resampler.ResamplePrepare(framesRequested, 1, out var inputBuffer);
        if (inputNeeded <= 0)
        {
            return 0;
        }

        while (_pendingInputCount < inputNeeded)
        {
            var missing = inputNeeded - _pendingInputCount;
            var read    = queue.ReadAny(inputBuffer.Slice(_pendingInputCount, missing), wait);
            if (read <= 0)
            {
                // Urządzenie milczy. Resampler nie może zostać wywołany z niepełnym wejściem,
                // bo sam dopisałby wtedy zera do wyjścia. Zebrane próbki czekają na kolejną próbę.
                return 0;
            }

            _pendingInputCount += read;
        }

        var produced = resampler.ResampleOut(buffer, inputNeeded, framesRequested, 1);
        _pendingInputCount = 0;
        return produced;
    }

    private MMDevice? ResolveDevice()
    {
        try
        {
            return _enumerator.GetDevice(_id);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public void Start()
    {
        Stop();

        var device = ResolveDevice();
        if (device is null)
        {
            HasDevice = false;
            throw new InvalidOperationException(_loopback
                ? "The selected output device is no longer available."
                : "The selected microphone is no longer available.");
        }

        var capture = _loopback
            ? new WasapiLoopbackCapture(device)
            : new WasapiCapture(device);

        var waveFormat = capture.WaveFormat;
        var queue      = new FloatSampleQueue(waveFormat.SampleRate);

        capture.DataAvailable    += OnDataAvailable;
        capture.RecordingStopped += OnRecordingStopped;

        _capture           = capture;
        _queue             = queue;
        _deviceFormat      = waveFormat;
        _nativeRate        = waveFormat.SampleRate;
        _lastDataAt        = null;
        _pendingInputCount = 0;
        HasDevice          = true;

        // Urządzenie pracuje zwykle w innym rytmie niż plik wyjściowy (na przykład
        // 44 100 Hz zamiast 48 000 Hz). Bez przeliczenia częstotliwości nagranie
        // byłoby odtwarzane w złym tempie i brzmiałoby jak zniekształcone.
        if (_nativeRate != _targetSampleRate)
        {
            var resampler = new WdlResampler();
            resampler.SetMode(true, 2, false);
            resampler.SetFilterParms();
            resampler.SetFeedMode(false);
            resampler.SetRates(_nativeRate, _targetSampleRate);
            _resampler = resampler;
        }
        else
        {
            _resampler = null;
        }

        capture.StartRecording();
    }

    public void Stop()
    {
        var capture = _capture;
        if (capture is not null)
        {
            capture.DataAvailable    -= OnDataAvailable;
            capture.RecordingStopped -= OnRecordingStopped;

            try
            {
                capture.StopRecording();
            }
            catch (Exception)
            {
                // The device may already be gone; disposal below still releases resources.
            }

            capture.Dispose();
            _capture = null;
        }

        _queue             = null;
        _deviceFormat      = null;
        _resampler         = null;
        _pendingInputCount = 0;
        HasDevice          = false;
    }

    /// <summary>
    ///     Converts the raw device buffer to mono float samples, averaging all channels.
    ///     WASAPI delivers the device's native format, which can be 16-bit, 24-bit or
    ///     32-bit PCM as well as 32-bit IEEE float.
    /// </summary>
    private float[] ToMonoSamples(byte[] buffer, WaveFormat format, int validBytes)
    {
        var channels       = Math.Max(1, format.Channels);
        var bytesPerSample = format.BitsPerSample / 8;
        if (bytesPerSample <= 0)
        {
            return Array.Empty<float>();
        }

        var bytesPerFrame = bytesPerSample * channels;
        var frameCount    = validBytes / bytesPerFrame;
        if (frameCount <= 0)
        {
            return Array.Empty<float>();
        }

        if (_floatBuffer.Length < frameCount)
        {
            _floatBuffer = new float[frameCount];
        }

        var samples = _floatBuffer;
        var isFloat = IsFloatFormat(format);
        var scale   = 1f / channels;

        for (var frame = 0; frame < frameCount; frame++)
        {
            var sum = 0f;
            for (var channel = 0; channel < channels; channel++)
            {
                var offset = (frame * channels + channel) * bytesPerSample;
                var value  = ReadSample(buffer, offset, format, isFloat);
                sum += value;
            }

            samples[frame] = sum * scale;
        }

        return samples.AsSpan(0, frameCount).ToArray();
    }

    public bool HasDevice { get; private set; }

    /// <summary>
    ///     A loopback of an output device produces no data while nothing is played back,
    ///     and it raises no events in that time. Such a source must not hold back the recording.
    /// </summary>
    public bool IsSilent => _loopback && _lastDataAt is not null && DateTime.UtcNow - _lastDataAt.Value > SilenceThreshold;

    private static readonly TimeSpan ReadTimeout = TimeSpan.FromMilliseconds(100);

    /// <summary>Czas ciszy w strumieniu, po którym odczyt nie czeka już na dane.</summary>
    private static readonly TimeSpan SilenceThreshold = TimeSpan.FromMilliseconds(250);

    private readonly string _id;
    private readonly bool _loopback;
    private readonly MMDeviceEnumerator _enumerator;
    private readonly int _targetSampleRate;

    private WasapiCapture? _capture;
    private FloatSampleQueue? _queue;
    private WaveFormat? _deviceFormat;
    private WdlResampler? _resampler;
    private DateTime? _lastDataAt;
    private int _nativeRate;
    private int _pendingInputCount;
    private float[] _floatBuffer = Array.Empty<float>();
}
