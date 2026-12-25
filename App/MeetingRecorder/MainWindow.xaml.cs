using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using MeetingRecorder.Settings;
using MeetingRecorder.ViewModels;
using MeetingRecorder.Views;

namespace MeetingRecorder;

/// <summary>
///     Main application window.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        _viewModel = null!;
        InitializeComponent();

        _elapsedTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _elapsedTimer.Tick += OnElapsedTimerTick;
        _elapsedTimer.Start();

        Closing += OnClosing;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _elapsedTimer.Stop();
        _elapsedTimer.Tick -= OnElapsedTimerTick;

        // The whole configuration is stored on close, so the selected devices, the
        // mixer mode, the format and the output folder are remembered.
        _viewModel.PersistSettings();

        _viewModel.SaveWindowGeometry(
            new WindowPosition((int)Left, (int)Top),
            new WindowSize((int)Width, (int)Height));
    }

    private void OnElapsedTimerTick(object? sender, EventArgs e)
    {
        _viewModel.RecordingControl.Tick();
    }

    private void RestoreWindowGeometry(MainViewModel viewModel)
    {
        var position = viewModel.Settings.WindowPosition;
        var size     = viewModel.Settings.WindowSize;

        if (size.Width > 0 && size.Height > 0)
        {
            Width  = size.Width;
            Height = size.Height;
        }

        if (position != WindowPosition.Default)
        {
            Left = position.X;
            Top  = position.Y;
        }
    }

    /// <summary>
    ///     Attaches the composition root to the window.
    /// </summary>
    public void SetViewModel(MainViewModel viewModel)
    {
        _viewModel  = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        DataContext = _viewModel;
        RestoreWindowGeometry(viewModel);
    }

    /// <summary>
    ///     Shows the dialog that asks what should happen with the saved audio file.
    /// </summary>
    public bool ShowPostRecordingAction(PostRecordingActionViewModel model)
    {
        var window = new PostRecordingActionWindow
        {
            Owner       = this,
            DataContext = model
        };

        return window.ShowDialog() == true;
    }

    /// <summary>
    ///     Opens the recording settings dialog and applies the accepted values.
    /// </summary>
    public bool ShowSettings(SettingsViewModel model)
    {
        var window = new RecordingSettingsWindow
        {
            Owner       = this,
            DataContext = model
        };

        return window.ShowDialog() == true;
    }

    private MainViewModel _viewModel;
    private readonly DispatcherTimer _elapsedTimer;
}
