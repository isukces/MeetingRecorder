using System.IO;
using MeetingRecorder.Settings;
using MeetingRecorder.Texts;
using MeetingRecorder.ViewModels;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the language selection in the settings dialog and of the way the
///     language is stored in the configuration file.
/// </summary>
public sealed class TranslationSettingsTests : IDisposable
{
    public TranslationSettingsTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"MeetingRecorderLanguage_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
        _settingsPath = Path.Combine(_directory, "settings.json");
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
    public void T01_SettingsWithoutLanguage_ShouldUseTheBaseLanguage()
    {
        var service = new SettingsService(_settingsPath);

        var settings = service.Load();

        Assert.Equal(string.Empty, settings.Language);
        Assert.Equal(TranslationService.PolishLanguage, TranslationService.Normalize(settings.Language));
    }

    [Fact]
    public void T02_SavedLanguage_ShouldBeReadBack()
    {
        var service = new SettingsService(_settingsPath);
        var settings = RecordingSettings.Default;
        settings.Language = TranslationService.EnglishLanguage;

        service.Save(settings);
        var loaded = service.Load();

        Assert.Equal(TranslationService.EnglishLanguage, loaded.Language);
    }

    [Fact]
    public void T03_SettingsModel_ShouldOfferBothLanguages()
    {
        var model = new SettingsViewModel(RecordingFormat.Wav, @"C:\Recordings");

        Assert.Equal(2, model.Languages.Count);
        Assert.Equal(TranslationService.PolishLanguage, model.Languages[0].Code);
        Assert.Equal(TranslationService.EnglishLanguage, model.Languages[1].Code);
    }

    [Fact]
    public void T04_SettingsModel_ShouldStartWithTheGivenLanguage()
    {
        var model = new SettingsViewModel(
            RecordingFormat.Wav,
            @"C:\Recordings",
            null,
            TranslationService.EnglishLanguage);

        Assert.Equal(TranslationService.EnglishLanguage, model.Language);
        Assert.Equal(TranslationService.EnglishLanguage, model.SelectedLanguage?.Code);
    }

    [Fact]
    public void T05_SelectingALanguage_ShouldChangeTheModel()
    {
        var model = new SettingsViewModel(RecordingFormat.Wav, @"C:\Recordings");

        model.SelectedLanguage = model.Languages[1];

        Assert.Equal(TranslationService.EnglishLanguage, model.Language);
    }

    [Fact]
    public void T06_UnknownLanguageInTheModel_ShouldFallBackToTheBaseLanguage()
    {
        var model = new SettingsViewModel(RecordingFormat.Wav, @"C:\Recordings");

        model.Language = "de";

        Assert.Equal(TranslationService.PolishLanguage, model.Language);
    }

    [Fact]
    public void T07_OutputPanel_ShouldRememberTheLanguage()
    {
        var panel = new SavePanelViewModel(_ => true, _ => { }, _ => { });
        var settings = RecordingSettings.Default;

        panel.SetLanguage(TranslationService.EnglishLanguage);
        panel.ApplyToSettings(settings);

        Assert.Equal(TranslationService.EnglishLanguage, settings.Language);
    }

    [Fact]
    public void T08_OutputPanel_ShouldReadTheLanguageFromTheSettings()
    {
        var panel = new SavePanelViewModel(_ => true, _ => { }, _ => { });
        var settings = RecordingSettings.Default;
        settings.Language = TranslationService.EnglishLanguage;

        panel.LoadFromSettings(settings);

        Assert.Equal(TranslationService.EnglishLanguage, panel.Language);
    }

    private readonly string _directory;
    private readonly string _settingsPath;
}
