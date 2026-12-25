using System.IO;
using MeetingRecorder.Settings;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the persistence of the list of external programs in the settings file.
/// </summary>
public sealed class ExternalActionSettingsTests : IDisposable
{
    public ExternalActionSettingsTests()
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
    public void T01_SaveAndLoad_ShouldRoundTripExternalActions()
    {
        var service  = new SettingsService(_filePath);
        var settings = RecordingSettings.Default;
        settings.ExternalActions.Add(new ExternalAction
        {
            Label           = "Transkrypcja spotkania",
            ExecutablePath  = @"C:\Tools\transcribe.exe",
            ArgumentsTemplate = "%1 --lang pl"
        });

        service.Save(settings);
        var loaded = service.Load();

        var action = Assert.Single(loaded.ExternalActions);
        Assert.Equal("Transkrypcja spotkania", action.Label);
        Assert.Equal(@"C:\Tools\transcribe.exe", action.ExecutablePath);
        Assert.Equal("%1 --lang pl", action.ArgumentsTemplate);
    }

    [Fact]
    public void T02_LoadWithoutExternalActions_ShouldReturnEmptyList()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(_filePath, "{ \"OutputFolder\": \"C:\\\\Recordings\" }");
        var service = new SettingsService(_filePath);

        var loaded = service.Load();

        Assert.NotNull(loaded.ExternalActions);
        Assert.Empty(loaded.ExternalActions);
    }

    [Fact]
    public void T03_DefaultSettings_ShouldContainNoExternalActions()
    {
        Assert.Empty(RecordingSettings.Default.ExternalActions);
    }

    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"MeetingRecorderActions_{Guid.NewGuid():N}");
    private readonly string _filePath;
}
