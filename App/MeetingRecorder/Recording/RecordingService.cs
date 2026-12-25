using System.Diagnostics;
using MeetingRecorder.Errors;
using MeetingRecorder.Settings;

namespace MeetingRecorder.Recording;

/// <summary>
///     Coordinates the recording lifecycle: state machine, capture pipeline and file writer.
///     The audio pump runs on a dedicated background thread so the UI thread stays responsive.
/// </summary>
public sealed class RecordingService : IRecordingService, IDisposable
{
    public RecordingService(
        RecordingStateMachine stateMachine,
        IAudioCaptureService captureService,
        IAudioFileWriter fileWriter)
    {
        _stateMachine   = stateMachine ?? throw new ArgumentNullException(nameof(stateMachine));
        _captureService = captureService ?? throw new ArgumentNullException(nameof(captureService));
        _fileWriter     = fileWriter ?? throw new ArgumentNullException(nameof(fileWriter));

        _stateMachine.StateChanged += OnStateChanged;
    }

    public void Dispose()
    {
        StopPump();
        _captureService.Stop();
        _fileWriter.Close();
    }

    private void FailWith(Exception ex)
    {
        lock(_sync)
        {
            _pumpRunning = false;
        }

        _captureService.Stop();
        _stateMachine.TryFail();
        ErrorOccurred?.Invoke(this, new RecordingError(RecordingErrorCode.WasapiError, ex.Message, ex));
    }

    private void OnStateChanged(object? sender, RecordingStateChangedEventArgs e)
    {
        StateChanged?.Invoke(this, e);
    }

    public bool Pause()
    {
        if (!_stateMachine.TryPause())
        {
            Trace.WriteLine($"RecordingService.Pause rejected: state={State}");
            return false;
        }

        Trace.WriteLine($"RecordingService.Pause: state={State}, pumpRunning={_pumpRunning}; stopping pump and capture");
        StopPump();
        _captureService.Stop();
        Trace.WriteLine($"RecordingService.Pause: capture stopped, pumpRunning={_pumpRunning}");
        return true;
    }

    private void Pump()
    {
        var channels = _channelCount;
        var buffer   = new float[BlockFrames * channels];

        while (_pumpRunning)
        {
            try
            {
                var frames = _captureService.ReadFrames(buffer.AsSpan());
                if (frames > 0)
                {
                    // Zapisywane jest dokładnie tyle ramek, ile dostarczyły urządzenia.
                    // Brakujące miejsca nigdy nie są dopełniane ciszą, bo powstałaby w
                    // pliku przerwa, której w nagraniu nie było.
                    var samples = frames * channels;
                    _fileWriter.Write(buffer, 0, samples);
                    continue;
                }
            }
            catch (Exception ex)
            {
                FailWith(ex);
                return;
            }

            // Urządzenia nie dostarczyły jeszcze żadnych próbek. Krótka pauza zapobiega
            // obciążeniu procesora, ale nie zaburza rytmu nagrania, bo odczyt blokuje się
            // do czasu pojawienia się próbek.
            Thread.Sleep(PumpIntervalMs);
        }
    }

    public bool Reset()
    {
        return _stateMachine.TryReset();
    }

    public bool Resume()
    {
        if (!_stateMachine.TryResume())
        {
            Trace.WriteLine($"RecordingService.Resume rejected: state={State}");
            return false;
        }

        Trace.WriteLine($"RecordingService.Resume: state={State}, pumpRunning={_pumpRunning}; starting capture and pump");
        try
        {
            _captureService.Start(_recordingPlan ?? throw new InvalidOperationException("Missing recording plan."));
            StartPump();
            Trace.WriteLine($"RecordingService.Resume: pumpRunning={_pumpRunning}");
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"RecordingService.Resume failed: {ex}");
            _captureService.Stop();
            _stateMachine.TryFail();
            ErrorOccurred?.Invoke(this, new RecordingError(RecordingErrorCode.WasapiError, ex.Message, ex));
            return false;
        }

        return true;
    }

    public bool Start(RecordingPlan plan)
    {
        if (plan is null)
        {
            throw new ArgumentNullException(nameof(plan));
        }

        if (!_stateMachine.TryStart())
        {
            return false;
        }

        try
        {
            _channelCount = plan.RoutingMode == AudioRoutingMode.MonoMix ? 1 : 2;

            _fileWriter.Open(
                plan.FilePath,
                plan.Format,
                plan.SampleRate,
                _channelCount,
                plan.Mp3BitrateKbps);

            _captureService.Start(plan);
            StartPump();
            _recordingPlan = plan;
        }
        catch (Exception ex)
        {
            _captureService.Stop();
            _fileWriter.Close();
            _stateMachine.TryFail();
            ErrorOccurred?.Invoke(this, new RecordingError(RecordingErrorCode.WasapiError, ex.Message, ex));
            return false;
        }

        return true;
    }

    private void StartPump()
    {
        lock(_sync)
        {
            if (_pumpRunning)
            {
                Trace.WriteLine("RecordingService.StartPump: pump already running; no action");
                return;
            }

            _pumpRunning = true;
            _pumpThread = new Thread(Pump)
            {
                IsBackground = true,
                Name         = "MeetingRecorder.AudioPump"
            };
            _pumpThread.Start();
        }
    }

    public bool Stop()
    {
        if (!_stateMachine.TryStop())
        {
            return false;
        }

        Exception? failure = null;

        try
        {
            StopPump();
        }
        catch (Exception ex)
        {
            failure = ex;
        }

        try
        {
            _captureService.Stop();
        }
        catch (Exception ex)
        {
            failure ??= ex;
        }

        try
        {
            // Plik musi zostać zamknięty niezależnie od tego, czy urządzenia
            // zatrzymały się bez błędu. Otwarty plik jest niekompletny i blokuje
            // odczyt, a jego nagłówek nie opisuje prawidłowej długości nagrania.
            _fileWriter.Close();
        }
        catch (Exception ex)
        {
            failure ??= ex;
        }

        if (failure is not null)
        {
            _stateMachine.TryFail();
            ErrorOccurred?.Invoke(this, new RecordingError(RecordingErrorCode.EncoderError, failure.Message, failure));
            return false;
        }

        // Ścieżka pliku jest przekazywana dalej jako zdarzenie. Warstwa nagrywania nie
        // uruchamia żadnych aplikacji zewnętrznych; decyzja o dalszych krokach należy
        // do warstwy prezentacji.
        var completedPath = _recordingPlan?.FilePath;

        _stateMachine.TryFinishStop();
        _recordingPlan = null;

        if (!string.IsNullOrWhiteSpace(completedPath))
        {
            RecordingCompleted?.Invoke(this, new RecordingCompletedEventArgs(completedPath));
        }

        return true;
    }

    private void StopPump()
    {
        Thread? thread;
        lock(_sync)
        {
            _pumpRunning = false;
            thread       = _pumpThread;
            _pumpThread  = null;
        }

        thread?.Join(TimeSpan.FromSeconds(2));
    }

    public RecordingState State => _stateMachine.Current;

    public event EventHandler<RecordingStateChangedEventArgs>? StateChanged;

    public event EventHandler<RecordingError>? ErrorOccurred;

    /// <summary>Raised after the audio file has been closed successfully.</summary>
    public event EventHandler<RecordingCompletedEventArgs>? RecordingCompleted;

    private const int BlockFrames = 1024;
    private const int PumpIntervalMs = 5;

    private readonly RecordingStateMachine _stateMachine;
    private readonly IAudioCaptureService _captureService;
    private readonly IAudioFileWriter _fileWriter;

    private readonly Lock _sync = new();
    private Thread? _pumpThread;
    private volatile bool _pumpRunning;
    private int _channelCount = 2;
    private RecordingPlan? _recordingPlan;
}
