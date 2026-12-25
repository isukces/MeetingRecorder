using System.IO;
using Newtonsoft.Json;

namespace MeetingRecorder.Settings;

/// <summary>
///     JSON-backed settings service. Reads/writes %LocalAppData%\MeetingRecorder\settings.json.
/// </summary>
public sealed class SettingsService : ISettingsService
{
    public SettingsService(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MeetingRecorder",
            "settings.json");
    }

    /// <summary>
    ///     Fills in the values that a hand-edited or outdated configuration file may miss.
    /// </summary>
    private static RecordingSettings Normalize(RecordingSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.OutputFolder))
        {
            settings.OutputFolder = DefaultPaths.DefaultOutputFolder;
        }

        settings.MicrophoneGains ??= new DeviceGainMap();
        settings.SpeakerGains    ??= new DeviceGainMap();

        // Starsze pliki konfiguracji nie zawierają listy akcji zewnętrznych,
        // więc brakująca kolekcja musi zostać dopisana jako pusta lista.
        settings.ExternalActions ??= new List<ExternalAction>();

        // Referencja do ostatniego nagrania może nie istnieć w starszych plikach.
        settings.LastRecordingFile ??= string.Empty;

        // Starsze konfiguracje nie zawierają wyboru języka, więc brakująca wartość
        // oznacza język bazowy, czyli polski.
        settings.Language ??= string.Empty;

        return settings;
    }

    public RecordingSettings Load()
    {
        if (!File.Exists(_filePath))
        {
            return RecordingSettings.Default;
        }

        try
        {
            var json     = File.ReadAllText(_filePath);
            var settings = JsonConvert.DeserializeObject<RecordingSettings>(json);
            return Normalize(settings ?? RecordingSettings.Default);
        }
        catch (Exception)
        {
            return RecordingSettings.Default;
        }
    }

    public void Save(RecordingSettings settings)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonConvert.SerializeObject(settings, Formatting.Indented);
        File.WriteAllText(_filePath, json);
    }

    private readonly string _filePath;
}
