using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using MeetingRecorder.Recording;
using MeetingRecorder.Settings;
using MeetingRecorder.Texts;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     ViewModel of the routing mode: stereo placement or mono mix.
/// </summary>
public sealed class AudioMixerViewModel : INotifyPropertyChanged, ITranslationAware
{
    public AudioMixerViewModel(IRecordingService recordingService, AudioRoutingMode mode)
    {
        _recordingService = recordingService ?? throw new ArgumentNullException(nameof(recordingService));
        _mode             = mode;

        StereoCommand = new RelayCommand(SetStereo, () => CanChange);
        MonoCommand   = new RelayCommand(SetMono, () => CanChange);

        _recordingService.StateChanged += OnStateChanged;
    }

    public void ApplyToSettings(RecordingSettings settings)
    {
        settings.RoutingMode = Mode;
    }

    public void LoadFromSettings(RecordingSettings settings)
    {
        Mode = settings.RoutingMode;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private void OnStateChanged(object? sender, RecordingStateChangedEventArgs e)
    {
        OnPropertyChanged(nameof(CanChange));
        CommandManager.InvalidateRequerySuggested();
    }

    private void SetMono()
    {
        Mode = AudioRoutingMode.MonoMix;
    }

    private void SetStereo()
    {
        Mode = AudioRoutingMode.StereoMicrophoneLeftSystemRight;
    }

    public AudioRoutingMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value)
            {
                return;
            }

            _mode = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsMono));
            OnPropertyChanged(nameof(IsStereo));
            OnPropertyChanged(nameof(ChannelLabel));
            OnPropertyChanged(nameof(ChannelCount));
        }
    }

    public bool IsMono => Mode == AudioRoutingMode.MonoMix;

    public bool IsStereo => !IsMono;

    public string ChannelLabel => IsMono
        ? MixerTexts.ChannelCountMono.Value
        : MixerTexts.ChannelCountStereo.Value;

    /// <summary>Announces the change of the language to the bound texts.</summary>
    public void RefreshTranslations()
    {
        OnPropertyChanged(nameof(ChannelLabel));
    }

    /// <summary>Number of channels the recorded file will contain.</summary>
    public int ChannelCount => IsMono ? 1 : 2;

    /// <summary>Routing cannot be changed while a recording is running or being finalized.</summary>
    public bool CanChange => _recordingService.State is RecordingState.Idle or RecordingState.Error;

    public ICommand StereoCommand { get; }

    public ICommand MonoCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly IRecordingService _recordingService;
    private AudioRoutingMode _mode;
}
