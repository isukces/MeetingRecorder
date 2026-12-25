using System.Windows;
using MeetingRecorder.Audio;
using MeetingRecorder.Audio.Devices;
using MeetingRecorder.Errors;
using MeetingRecorder.Recording;
using MeetingRecorder.Settings;
using MeetingRecorder.ViewModels;

namespace MeetingRecorder;

/// <summary>
///     Application entry point.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var settingsService      = new SettingsService();
        var audioDeviceService   = new AudioDeviceService();
        var microphoneLevelMeter = new AudioLevelMeter();
        var speakerLevelMeter    = new AudioLevelMeter();
        var captureService = new AudioCaptureService(
            peak => microphoneLevelMeter.Update(peak),
            peak => speakerLevelMeter.Update(peak));
        var fileWriter       = new AudioFileWriter();
        var stateMachine     = new RecordingStateMachine();
        var recordingService = new RecordingService(stateMachine, captureService, fileWriter);
        var errorHandler     = new WpfErrorHandler();

        var window = new MainWindow();
        var viewModel = new MainViewModel(
            recordingService,
            settingsService,
            audioDeviceService,
            microphoneLevelMeter,
            speakerLevelMeter,
            errorHandler,
            window.ShowSettings,
            window.ShowPostRecordingAction);

        window.SetViewModel(viewModel);
        window.Show();
    }
}
