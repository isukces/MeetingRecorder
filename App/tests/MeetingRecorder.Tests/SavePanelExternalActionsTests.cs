using System.IO;
using MeetingRecorder.Settings;
using MeetingRecorder.ViewModels;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the button that opens the external actions for the last recording.
/// </summary>
public sealed class SavePanelExternalActionsTests
{
    [Fact]
    public void T01_WithoutRecording_ShouldHaveNoLastFileAndDisabledCommand()
    {
        var panel = CreatePanel(new List<string>());

        Assert.False(panel.HasLastRecording);
        Assert.Equal(string.Empty, panel.LastRecordingFile);
        Assert.False(panel.ExternalActionsCommand.CanExecute(null));
    }

    [Fact]
    public void T02_AfterRecording_ShouldEnableTheCommand()
    {
        var panel = CreatePanel(new List<string>());

        panel.SetLastRecordingFile(@"C:\Recordings\meeting.wav");

        Assert.True(panel.HasLastRecording);
        Assert.Equal(@"C:\Recordings\meeting.wav", panel.LastRecordingFile);
        Assert.True(panel.ExternalActionsCommand.CanExecute(null));
    }

    [Fact]
    public void T03_ExecutingTheCommand_ShouldOpenTheActionsForTheLastFile()
    {
        var shown = new List<string>();
        var panel = CreatePanel(shown);

        panel.SetLastRecordingFile(@"C:\Recordings\meeting.wav");
        panel.ExternalActionsCommand.Execute(null);

        Assert.Equal(new[] { @"C:\Recordings\meeting.wav" }, shown);
    }

    [Fact]
    public void T04_ExecutingTheCommandWithoutRecording_ShouldDoNothing()
    {
        var shown = new List<string>();
        var panel = CreatePanel(shown);

        panel.ExternalActionsCommand.Execute(null);

        Assert.Empty(shown);
    }

    [Fact]
    public void T05_LoadingSettingsWithLastRecording_ShouldEnableTheCommand()
    {
        var panel = CreatePanel(new List<string>());
        var settings = RecordingSettings.Default;
        settings.LastRecordingFile = @"C:\Recordings\previous.wav";

        panel.LoadFromSettings(settings);

        Assert.True(panel.HasLastRecording);
        Assert.Equal(@"C:\Recordings\previous.wav", panel.LastRecordingFile);
        Assert.True(panel.ExternalActionsCommand.CanExecute(null));
    }

    [Fact]
    public void T06_LoadingSettingsWithoutLastRecording_ShouldFindTheNewestFileInTheFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"MeetingRecorderPanel_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        try
        {
            var older = Path.Combine(folder, "Meeting_2026-01-01_10-00-00.wav");
            var newer = Path.Combine(folder, "Meeting_2026-01-02_10-00-00.wav");
            File.WriteAllText(older, "old");
            File.WriteAllText(newer, "new");
            File.SetLastWriteTimeUtc(older, DateTime.UtcNow.AddDays(-2));
            File.SetLastWriteTimeUtc(newer, DateTime.UtcNow.AddDays(-1));

            var panel = CreatePanel(new List<string>());
            var settings = RecordingSettings.Default;
            settings.OutputFolder = folder;

            panel.LoadFromSettings(settings);

            Assert.True(panel.HasLastRecording);
            Assert.Equal(newer, panel.LastRecordingFile);
            Assert.True(panel.ExternalActionsCommand.CanExecute(null));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void T07_LoadingSettingsWithEmptyFolder_ShouldKeepTheCommandDisabled()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"MeetingRecorderPanel_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        try
        {
            var panel = CreatePanel(new List<string>());
            var settings = RecordingSettings.Default;
            settings.OutputFolder = folder;

            panel.LoadFromSettings(settings);

            Assert.False(panel.HasLastRecording);
            Assert.False(panel.ExternalActionsCommand.CanExecute(null));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void T08_ApplyingSettings_ShouldStoreTheLastRecordingFile()
    {
        var panel = CreatePanel(new List<string>());
        panel.SetLastRecordingFile(@"C:\Recordings\meeting.wav");
        var settings = RecordingSettings.Default;

        panel.ApplyToSettings(settings);

        Assert.Equal(@"C:\Recordings\meeting.wav", settings.LastRecordingFile);
    }

    private static SavePanelViewModel CreatePanel(List<string> shown)
    {
        return new SavePanelViewModel(
            _ => true,
            _ => { },
            shown.Add);
    }
}
