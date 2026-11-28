using System.IO;
using MeetingRecorder.Settings;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the persistence of recording settings, including the routing mode.
/// </summary>
public sealed class SettingsServiceTests : IDisposable
{
    public SettingsServiceTests()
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
    public void T01_SaveAndLoad_ShouldRoundTripAllValues()
    {
        var service  = new SettingsService(_filePath);
        var settings = RecordingSettings.Default;
        settings.RoutingMode        = AudioRoutingMode.MonoMix;
        settings.Format             = RecordingFormat.Mp3;
        settings.OutputFolder       = @"C:\Recordings";
        settings.MicrophoneDeviceId = new AudioDeviceId("mic-1");
        settings.SpeakerDeviceId    = new AudioDeviceId("spk-1");
        settings.MicrophoneGains.Set("mic-1", 150);
        settings.SpeakerMute    = MuteState.Muted;
        settings.Mp3BitrateKbps = 256;

        service.Save(settings);
        var loaded = service.Load();

        Assert.Equal(AudioRoutingMode.MonoMix, loaded.RoutingMode);
        Assert.Equal(RecordingFormat.Mp3, loaded.Format);
        Assert.Equal(@"C:\Recordings", loaded.OutputFolder);
        Assert.Equal("mic-1", loaded.MicrophoneDeviceId.Value);
        Assert.Equal("spk-1", loaded.SpeakerDeviceId.Value);
        Assert.Equal(150, loaded.MicrophoneGains.GetOrDefault("mic-1", 100));
        Assert.True(loaded.SpeakerMute.IsMuted);
        Assert.Equal(256, loaded.Mp3BitrateKbps);
    }

    [Fact]
    public void T02_LoadWithMissingFile_ShouldReturnDefaults()
    {
        var service = new SettingsService(_filePath);

        var loaded = service.Load();

        Assert.Equal(AudioRoutingMode.StereoMicrophoneLeftSystemRight, loaded.RoutingMode);
        Assert.Equal(RecordingFormat.Wav, loaded.Format);
    }

    [Fact]
    public void T03_LoadWithCorruptedFile_ShouldReturnDefaults()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(_filePath, "{ this is not json");
        var service = new SettingsService(_filePath);

        var loaded = service.Load();

        Assert.Equal(AudioRoutingMode.StereoMicrophoneLeftSystemRight, loaded.RoutingMode);
    }

    [Fact]
    public void T04_SaveShouldCreateMissingDirectory()
    {
        var service = new SettingsService(_filePath);

        service.Save(RecordingSettings.Default);

        Assert.True(File.Exists(_filePath));
    }

    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"MeetingRecorderSettings_{Guid.NewGuid():N}");
    private readonly string _filePath;
}
