using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using MeetingRecorder.Settings;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     ViewModel for the output panel: output folder, format, file name and folder actions.
/// </summary>
public sealed class SavePanelViewModel : INotifyPropertyChanged
{
    public SavePanelViewModel(Func<SettingsViewModel, bool> showSettings, Action<string> reportError)
    {
        _showSettings = showSettings ?? throw new ArgumentNullException(nameof(showSettings));
        _reportError  = reportError ?? throw new ArgumentNullException(nameof(reportError));

        OpenFolderCommand = new RelayCommand(OpenFolder);
        SettingsCommand   = new RelayCommand(OpenSettings, () => CanChange);
    }

    public void ApplyToSettings(RecordingSettings settings)
    {
        settings.OutputFolder = _outputFolder;
        settings.Format       = _format;
    }

    /// <summary>Starts a new file name for the next recording.</summary>
    public void BeginNewRecording()
    {
        _recordingStarted = DateTime.Now;
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(FullPath));
    }

    public void LoadFromSettings(RecordingSettings settings)
    {
        _outputFolder = string.IsNullOrWhiteSpace(settings.OutputFolder)
            ? DefaultPaths.DefaultOutputFolder
            : settings.OutputFolder;
        _format = settings.Format;
        OnPropertyChanged(nameof(OutputFolder));
        OnPropertyChanged(nameof(Format));
        OnPropertyChanged(nameof(FormatLabel));
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(FullPath));
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private void OpenFolder()
    {
        if (string.IsNullOrWhiteSpace(_outputFolder))
        {
            return;
        }

        try
        {
            if (!Directory.Exists(_outputFolder))
            {
                // The folder is created by the application, so it can be opened right away.
                Directory.CreateDirectory(_outputFolder);
            }

            var startInfo = new ProcessStartInfo
            {
                FileName        = _outputFolder,
                UseShellExecute = true
            };

            Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            _reportError(ex.Message);
        }
    }

    private void OpenSettings()
    {
        var model = new SettingsViewModel(_format, _outputFolder);
        if (!_showSettings(model))
        {
            return;
        }

        SetFormat(model.Format);
        SetOutputFolder(model.Folder);
    }

    /// <summary>Updates the channel summary after the routing mode changed.</summary>
    public void SetChannelCount(int channelCount)
    {
        var label = channelCount == 1 ? "MONO · 1 CH" : "STEREO · 2 CH";
        if (ChannelCountLabel == label)
        {
            return;
        }

        ChannelCountLabel = label;
        OnPropertyChanged(nameof(ChannelCountLabel));
        OnPropertyChanged(nameof(FormatLabel));
    }

    public void SetFormat(RecordingFormat format)
    {
        Format = format;
    }

    public void SetOutputFolder(string folder)
    {
        OutputFolder = folder;
    }

    /// <summary>
    ///     Normalizes the output folder and creates it when it does not exist yet.
    ///     Returns false when the folder cannot be used.
    /// </summary>
    public bool TryPrepareOutputFolder(out string? error)
    {
        error = null;

        if (!OutputFolderService.TryPrepare(_outputFolder, out var normalized, out error))
        {
            return false;
        }

        if (!string.Equals(normalized, _outputFolder, StringComparison.Ordinal))
        {
            _outputFolder = normalized;
            OnPropertyChanged(nameof(OutputFolder));
            OnPropertyChanged(nameof(FullPath));
        }

        return true;
    }

    public string OutputFolder
    {
        get => _outputFolder;
        set
        {
            if (_outputFolder == value)
            {
                return;
            }

            _outputFolder = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FullPath));
        }
    }

    public RecordingFormat Format
    {
        get => _format;
        set
        {
            if (_format == value)
            {
                return;
            }

            _format = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FormatLabel));
            OnPropertyChanged(nameof(FileName));
            OnPropertyChanged(nameof(FullPath));
        }
    }

    /// <summary>Name of the file that the next recording will be written to.</summary>
    public string FileName => $"Meeting_{_recordingStarted:yyyy-MM-dd_HH-mm-ss}.{Extension}";

    /// <summary>Full path of the file that the next recording will be written to.</summary>
    public string FullPath => string.IsNullOrWhiteSpace(_outputFolder) ? FileName : Path.Combine(_outputFolder, FileName);

    /// <summary>Summary of the container, sample rate and channel count.</summary>
    public string FormatLabel => $"{Format.ToString().ToUpperInvariant()} · 48 kHz · {ChannelCountLabel}";

    /// <summary>Label describing the channel count; kept in sync by the composition root.</summary>
    public string ChannelCountLabel { get; private set; } = "STEREO · 2 CH";

    /// <summary>Output settings cannot be changed while a recording is running or being finalized.</summary>
    public bool CanChange
    {
        get => _canChange;
        set
        {
            if (_canChange == value)
            {
                return;
            }

            _canChange = value;
            OnPropertyChanged();
        }
    }

    public ICommand OpenFolderCommand { get; }

    public ICommand SettingsCommand { get; }

    private string Extension => _format == RecordingFormat.Mp3 ? "mp3" : "wav";

    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly Func<SettingsViewModel, bool> _showSettings;
    private readonly Action<string> _reportError;

    private string _outputFolder = string.Empty;
    private RecordingFormat _format = RecordingFormat.Wav;
    private DateTime _recordingStarted = DateTime.Now;
    private bool _canChange = true;
}
