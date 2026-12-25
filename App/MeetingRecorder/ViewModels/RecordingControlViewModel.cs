using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using MeetingRecorder.Recording;
using MeetingRecorder.Texts;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     ViewModel for recording lifecycle controls: state, elapsed time, commands.
/// </summary>
public sealed class RecordingControlViewModel : INotifyPropertyChanged, ITranslationAware
{
    public RecordingControlViewModel(
        IRecordingService recordingService,
        Func<RecordingPlan?> planFactory,
        Func<bool>? hasAnySource = null)
    {
        _recordingService = recordingService ?? throw new ArgumentNullException(nameof(recordingService));
        _planFactory      = planFactory ?? throw new ArgumentNullException(nameof(planFactory));
        _hasAnySource     = hasAnySource ?? (() => true);

        _recordingService.StateChanged += OnStateChanged;

        RecordCommand = new RelayCommand(StartRecording, () => CanRecord);
        PauseCommand  = new RelayCommand(PauseRecording, () => CanPause);
        ResumeCommand = new RelayCommand(ResumeRecording, () => CanResume);
        StopCommand   = new RelayCommand(StopRecording, () => CanStop);

        _state = _recordingService.State;
    }

    private static Brush FindResource(string key)
    {
        var brush = Application.Current?.TryFindResource(key) as Brush;
        return brush ?? Brushes.Gray;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private void OnStateChanged(object? sender, RecordingStateChangedEventArgs e)
    {
        State = e.Current;

        if (e.Current == RecordingState.Idle)
        {
            _elapsed.Reset();
        }

        OnPropertyChanged(nameof(CanRecord));
        OnPropertyChanged(nameof(CanPause));
        OnPropertyChanged(nameof(CanResume));
        OnPropertyChanged(nameof(CanStop));
        CommandManager.InvalidateRequerySuggested();
    }

    public void PauseRecording()
    {
        if (_recordingService.Pause())
        {
            _elapsed.Stop();
        }
    }

    /// <summary>Re-evaluates the availability of audio sources and updates the command states.</summary>
    public void RefreshSourceAvailability()
    {
        OnPropertyChanged(nameof(CanRecord));
        CommandManager.InvalidateRequerySuggested();
    }

    public void ResetAfterError()
    {
        _recordingService.Reset();
    }

    public void ResumeRecording()
    {
        if (_recordingService.Resume())
        {
            _elapsed.Start();
        }
    }

    public void StartRecording()
    {
        if (!CanRecord)
        {
            return;
        }

        var plan = _planFactory();
        if (plan is null)
        {
            return;
        }

        if (_recordingService.Start(plan))
        {
            _elapsed.Restart();
        }
    }

    public void StopRecording()
    {
        if (_recordingService.Stop())
        {
            _elapsed.Stop();
        }
    }

    /// <summary>Refreshes the clock while the recording is running.</summary>
    public void Tick()
    {
        if (State == RecordingState.Recording)
        {
            OnPropertyChanged(nameof(ElapsedText));
        }
    }

    public RecordingState State
    {
        get => _state;
        private set
        {
            _state = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StateLabel));
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(StatusBrush));
            OnPropertyChanged(nameof(IsIdle));
        }
    }

    /// <summary>Short state label shown next to the status dot.</summary>
    public string StateLabel => State switch
    {
        RecordingState.Recording => RecordingTexts.StateRecording.Value,
        RecordingState.Paused => RecordingTexts.StatePaused.Value,
        RecordingState.Stopping => RecordingTexts.StateStopping.Value,
        RecordingState.Error => RecordingTexts.StateError.Value,
        _ => RecordingTexts.StateIdle.Value
    };

    /// <summary>Longer description of the current state shown in the footer.</summary>
    public string StatusText => State switch
    {
        RecordingState.Recording => RecordingTexts.StatusRecording.Value,
        RecordingState.Paused => RecordingTexts.StatusPaused.Value,
        RecordingState.Stopping => RecordingTexts.StatusStopping.Value,
        RecordingState.Error => RecordingTexts.StatusError.Value,
        _ => RecordingTexts.StatusIdle.Value
    };

    /// <summary>Announces the change of the language to the bound texts.</summary>
    public void RefreshTranslations()
    {
        OnPropertyChanged(nameof(StateLabel));
        OnPropertyChanged(nameof(StatusText));
    }

    /// <summary>Color of the status indicator matching the current state.</summary>
    public Brush StatusBrush => FindResource(
        State is RecordingState.Recording or RecordingState.Error
            ? "AppBrush.StateError"
            : State == RecordingState.Paused
                ? "AppBrush.StateWarning"
                : "AppBrush.StateSuccess");

    /// <summary>Clock shown in the recording panel.</summary>
    public string ElapsedText => $"{(int)_elapsed.Elapsed.TotalHours:00}:{_elapsed.Elapsed.Minutes:00}:{_elapsed.Elapsed.Seconds:00}";

    public bool IsIdle => State is RecordingState.Idle or RecordingState.Error;

    public bool CanRecord => (State == RecordingState.Idle || State == RecordingState.Error) && _hasAnySource();

    public bool CanPause => State == RecordingState.Recording;

    public bool CanResume => State == RecordingState.Paused;

    public bool CanStop => State is RecordingState.Recording or RecordingState.Paused;

    public ICommand RecordCommand { get; }

    public ICommand PauseCommand { get; }

    public ICommand ResumeCommand { get; }

    public ICommand StopCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly IRecordingService _recordingService;
    private readonly Stopwatch _elapsed = new();
    private readonly Func<RecordingPlan?> _planFactory;
    private readonly Func<bool> _hasAnySource;

    private RecordingState _state;
}
