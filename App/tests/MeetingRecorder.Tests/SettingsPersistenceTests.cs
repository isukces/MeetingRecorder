using System.IO;
using MeetingRecorder.Settings;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the JSON configuration: the default output folder, the gain remembered
///     per device and the automatic creation of the output folder.
/// </summary>
public sealed class SettingsPersistenceTests : IDisposable
{
    public SettingsPersistenceTests()
    {
        _filePath = Path.Combine(_directory, "settings.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public void T01_DefaultSettings_ShouldPointToDocumentsMeetingRecordings()
    {
        var settings = RecordingSettings.Default;

        var expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            DefaultPaths.RecordingsFolderName);

        Assert.Equal(expected, settings.OutputFolder);
    }

    [Fact]
    public void T02_SaveAndLoad_ShouldRoundTripDeviceGains()
    {
        var service  = new SettingsService(_filePath);
        var settings = RecordingSettings.Default;
        settings.MicrophoneGains.Set("mic-1", 150);
        settings.SpeakerGains.Set("spk-1", 80);

        service.Save(settings);
        var loaded = service.Load();

        Assert.Equal(150, loaded.MicrophoneGains.GetOrDefault("mic-1", 100));
        Assert.Equal(80, loaded.SpeakerGains.GetOrDefault("spk-1", 100));
    }

    [Fact]
    public void T03_DeviceGainMap_ShouldKeepSeparateGainPerDevice()
    {
        var map = new DeviceGainMap();

        map.Set("mic-1", 150);
        map.Set("mic-2", 60);

        Assert.Equal(150, map.GetOrDefault("mic-1", 100));
        Assert.Equal(60, map.GetOrDefault("mic-2", 100));
    }

    [Fact]
    public void T04_DeviceGainMap_ShouldOverwriteGainOfTheSameDevice()
    {
        var map = new DeviceGainMap();

        map.Set("mic-1", 150);
        map.Set("mic-1", 90);

        Assert.Equal(90, map.GetOrDefault("mic-1", 100));
        Assert.Single(map.Values);
    }

    [Fact]
    public void T05_DeviceGainMap_ShouldReturnFallbackForUnknownDevice()
    {
        var map = new DeviceGainMap();

        Assert.Equal(100, map.GetOrDefault("unknown", 100));
        Assert.Equal(100, map.GetOrDefault(string.Empty, 100));
    }

    [Fact]
    public void T06_LoadWithEmptyOutputFolder_ShouldRestoreDefaultFolder()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(_filePath, "{ \"OutputFolder\": \"\" }");
        var service = new SettingsService(_filePath);

        var loaded = service.Load();

        Assert.Equal(DefaultPaths.DefaultOutputFolder, loaded.OutputFolder);
    }

    [Fact]
    public void T07_TryPrepare_ShouldCreateMissingOutputFolder()
    {
        var target = Path.Combine(_directory, "nested", "Meeting Recordings");

        var prepared = OutputFolderService.TryPrepare(target, out var normalized, out var error);

        Assert.True(prepared);
        Assert.Null(error);
        Assert.True(Directory.Exists(target));
        Assert.Equal(Path.GetFullPath(target), normalized);
    }

    [Fact]
    public void T08_TryPrepare_ShouldAcceptExistingOutputFolder()
    {
        Directory.CreateDirectory(_directory);

        var prepared = OutputFolderService.TryPrepare(_directory, out _, out var error);

        Assert.True(prepared);
        Assert.Null(error);
    }

    [Fact]
    public void T09_TryPrepare_ShouldRejectRelativePath()
    {
        var prepared = OutputFolderService.TryPrepare("relative\\folder", out _, out var error);

        Assert.False(prepared);
        Assert.NotNull(error);
    }

    [Fact]
    public void T10_TryPrepare_ShouldRejectEmptyPath()
    {
        var prepared = OutputFolderService.TryPrepare("   ", out _, out var error);

        Assert.False(prepared);
        Assert.NotNull(error);
    }

    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"MeetingRecorderSettings_{Guid.NewGuid():N}");
    private readonly string _filePath;
}
