using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using MeetingRecorder.Audio;
using MeetingRecorder.Audio.Devices;
using MeetingRecorder.Recording;
using MeetingRecorder.Settings;
using MeetingRecorder.Texts;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     ViewModel for a single audio source (microphone or system audio).
/// </summary>
public sealed class AudioSourceViewModel : INotifyPropertyChanged, ITranslationAware
{
    public AudioSourceViewModel(
        bool isMicrophone,
        IAudioLevelMeter levelMeter,
        IRecordingService recordingService,
        Func<IReadOnlyList<AudioDeviceInfo>> deviceProvider,
        Func<RecordingSettings, AudioDeviceId> getDeviceId,
        Action<RecordingSettings, AudioDeviceId> setDeviceId,
        Func<RecordingSettings, DeviceGainMap> getGainMap,
        Action<RecordingSettings, DeviceGainMap> setGainMap,
        Func<RecordingSettings, MuteState> getMute,
        Action<RecordingSettings, MuteState> setMute)
    {
        _isMicrophone     = isMicrophone;
        _levelMeter       = levelMeter ?? throw new ArgumentNullException(nameof(levelMeter));
        _recordingService = recordingService ?? throw new ArgumentNullException(nameof(recordingService));
        _deviceProvider   = deviceProvider ?? throw new ArgumentNullException(nameof(deviceProvider));
        _getDeviceId      = getDeviceId ?? throw new ArgumentNullException(nameof(getDeviceId));
        _setDeviceId      = setDeviceId ?? throw new ArgumentNullException(nameof(setDeviceId));
        _getGainMap       = getGainMap ?? throw new ArgumentNullException(nameof(getGainMap));
        _setGainMap       = setGainMap ?? throw new ArgumentNullException(nameof(setGainMap));
        _getMute          = getMute ?? throw new ArgumentNullException(nameof(getMute));
        _setMute          = setMute ?? throw new ArgumentNullException(nameof(setMute));

        _levelMeter.LevelChanged       += OnLevelChanged;
        _recordingService.StateChanged += OnStateChanged;

        RefreshDevices();

        LevelDbfs = _levelMeter.LevelDbfs;
    }

    private static T FindResource<T>(string key)
        where T : class
    {
        var resource = Application.Current?.TryFindResource(key) as T;
        return resource ?? throw new InvalidOperationException($"Resource '{key}' is not available.");
    }

    public void ApplyToSettings(RecordingSettings settings)
    {
        _setDeviceId(settings, new AudioDeviceId(_selectedDeviceId));
        _setGainMap(settings, _gainMap);
        _setMute(settings, _isMuted ? MuteState.Muted : MuteState.Unmuted);
    }

    private AudioDeviceInfo? FindDevice(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        var devices = _devices;
        foreach (var device in devices)
        {
            if (string.Equals(device.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return device;
            }
        }

        return null;
    }

    public void LoadFromSettings(RecordingSettings settings)
    {
        _gainMap = _getGainMap(settings) ?? new DeviceGainMap();
        var deviceId = _getDeviceId(settings).Value;
        _selectedDeviceId = deviceId;
        _selectedDevice   = FindDevice(deviceId);
        _gainPercent      = _gainMap.GetOrDefault(deviceId, GainLevel.DefaultPercent);
        _isMuted          = _getMute(settings).IsMuted;

        OnPropertyChanged(nameof(SelectedDevice));
        OnPropertyChanged(nameof(SelectedDeviceId));
        OnPropertyChanged(nameof(HasDevice));
        OnPropertyChanged(nameof(SignalOpacity));
        OnPropertyChanged(nameof(GainPercent));
        OnPropertyChanged(nameof(GainText));
        OnPropertyChanged(nameof(IsMuted));
    }

    private void OnLevelChanged(object? sender, AudioLevelChangedEventArgs e)
    {
        LevelDbfs = e.Current;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private void OnStateChanged(object? sender, RecordingStateChangedEventArgs e)
    {
        SetCanChangeDevice(e.Current is RecordingState.Idle or RecordingState.Error);
    }

    /// <summary>Reloads the device list, for example after the user plugs in a device.</summary>
    public void RefreshDevices()
    {
        var devices = _deviceProvider();
        Devices = devices;

        var current = FindDevice(_selectedDeviceId);
        if (current is null && devices.Count > 0)
        {
            current = devices.FirstOrDefault(d => d.IsDefault) ?? devices[0];
        }

        var previousDeviceId = _selectedDeviceId;
        _selectedDevice   = current;
        _selectedDeviceId = current?.Id ?? string.Empty;
        RestoreGainForDevice(_selectedDeviceId);
        OnPropertyChanged(nameof(SelectedDevice));
        OnPropertyChanged(nameof(SelectedDeviceId));
        OnPropertyChanged(nameof(HasDevice));
        OnPropertyChanged(nameof(SignalOpacity));

        if (!string.Equals(previousDeviceId, _selectedDeviceId, StringComparison.Ordinal))
        {
            RememberGainForSelectedDevice();
        }
    }

    /// <summary>
    ///     Stores the gain under the identifier of the currently selected device, so every
    ///     device keeps its own gain level.
    /// </summary>
    private void RememberGainForSelectedDevice()
    {
        if (string.IsNullOrWhiteSpace(_selectedDeviceId))
        {
            return;
        }

        _gainMap.Set(_selectedDeviceId, _gainPercent);
    }

    /// <summary>
    ///     Restores the gain remembered for the given device.
    /// </summary>
    private void RestoreGainForDevice(string deviceId)
    {
        _gainPercent = _gainMap.GetOrDefault(deviceId, GainLevel.DefaultPercent);
        OnPropertyChanged(nameof(GainPercent));
        OnPropertyChanged(nameof(GainText));
    }

    /// <summary>Enables or disables the device selector, for example while a recording runs.</summary>
    public void SetCanChangeDevice(bool canChange)
    {
        if (CanChangeDevice == canChange)
        {
            return;
        }

        CanChangeDevice = canChange;
        OnPropertyChanged(nameof(CanChangeDevice));
    }

    /// <summary>Title displayed above the device selector.</summary>
    public string Title => _isMicrophone
        ? SourceTexts.Microphone.Value
        : SourceTexts.SystemAudio.Value;

    /// <summary>Technical description of the capture technology.</summary>
    public string Subtitle => _isMicrophone
        ? SourceTexts.Capture.Value
        : SourceTexts.Loopback.Value;

    /// <summary>Announces the change of the language to the bound texts.</summary>
    public void RefreshTranslations()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Subtitle));
    }

    /// <summary>Vector illustration of the device type.</summary>
    public ImageSource DeviceIcon => FindResource<ImageSource>(_isMicrophone ? "Device.Microphone" : "Device.Speaker");

    /// <summary>Vector icon of the source type used by the mute toggle.</summary>
    public Geometry MuteIcon => FindResource<Geometry>(_isMicrophone ? "Icon.Mic" : "Icon.Speaker");

    public IReadOnlyList<AudioDeviceInfo> Devices
    {
        get => _devices;
        private set
        {
            _devices = value;
            OnPropertyChanged();
        }
    }

    public AudioDeviceInfo? SelectedDevice
    {
        get => _selectedDevice;
        set
        {
            if (!CanChangeDevice)
            {
                return;
            }

            if (ReferenceEquals(_selectedDevice, value))
            {
                return;
            }

            RememberGainForSelectedDevice();
            _selectedDevice   = value;
            _selectedDeviceId = value?.Id ?? string.Empty;
            RestoreGainForDevice(_selectedDeviceId);
            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedDeviceId));
            OnPropertyChanged(nameof(HasDevice));
            OnPropertyChanged(nameof(SignalOpacity));
        }
    }

    /// <summary>Stable identifier of the selected device; empty means no device is selected.</summary>
    public string SelectedDeviceId => _selectedDeviceId;

    /// <summary>Whether a usable device is selected for this source.</summary>
    public bool HasDevice => !string.IsNullOrWhiteSpace(_selectedDeviceId);

    /// <summary>Opacity of the signal indicator; muted or missing sources are dimmed.</summary>
    public double SignalOpacity => IsMuted || !HasDevice ? 0.2 : 1.0;

    public bool IsMuted
    {
        get => _isMuted;
        set
        {
            if (_isMuted == value)
            {
                return;
            }

            _isMuted = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SignalOpacity));
        }
    }

    public double GainPercent
    {
        get => _gainPercent;
        set
        {
            if (Math.Abs(_gainPercent - value) < 0.01)
            {
                return;
            }

            _gainPercent = value;
            RememberGainForSelectedDevice();
            OnPropertyChanged();
            OnPropertyChanged(nameof(GainText));
        }
    }

    public string GainText => $"{GainPercent:0}%";

    public double LevelDbfs
    {
        get => _levelDbfs;
        private set
        {
            if (Math.Abs(_levelDbfs - value) < 0.01)
            {
                return;
            }

            _levelDbfs = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LevelText));
            OnPropertyChanged(nameof(LevelBrush));
        }
    }

    public string LevelText => $"{LevelDbfs:0} dBFS";

    public Brush LevelBrush => FindResource<Brush>(
        LevelDbfs >= -4 ? "AppBrush.StateError" : LevelDbfs >= -14 ? "AppBrush.StateWarning" : "AppBrush.StateSuccess");

    /// <summary>Whether the device selector is enabled.</summary>
    public bool CanChangeDevice { get; private set; } = true;

    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly IAudioLevelMeter _levelMeter;
    private readonly IRecordingService _recordingService;
    private readonly bool _isMicrophone;
    private readonly Func<IReadOnlyList<AudioDeviceInfo>> _deviceProvider;
    private readonly Func<RecordingSettings, AudioDeviceId> _getDeviceId;
    private readonly Action<RecordingSettings, AudioDeviceId> _setDeviceId;
    private readonly Func<RecordingSettings, DeviceGainMap> _getGainMap;
    private readonly Action<RecordingSettings, DeviceGainMap> _setGainMap;
    private readonly Func<RecordingSettings, MuteState> _getMute;
    private readonly Action<RecordingSettings, MuteState> _setMute;

    private IReadOnlyList<AudioDeviceInfo> _devices = Array.Empty<AudioDeviceInfo>();
    private AudioDeviceInfo? _selectedDevice;
    private string _selectedDeviceId = string.Empty;
    private DeviceGainMap _gainMap = new();
    private double _gainPercent = GainLevel.DefaultPercent;
    private bool _isMuted;
    private double _levelDbfs = AudioLevelMeter.MinDbfs;
}
