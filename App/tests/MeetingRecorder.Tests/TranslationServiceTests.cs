using System.IO;
using System.Reflection;
using MeetingRecorder.Texts;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the translation layer: the language selection, the loading of the
///     translation files and the completeness of the English translation.
/// </summary>
public sealed class TranslationServiceTests : IDisposable
{
    public void Dispose()
    {
        // Teksty są stanem globalnym, więc po każdym teście język bazowy jest
        // przywracany, żeby nie wpływać na pozostałe testy.
        var service = new TranslationService();
        TextRegistry.AttachAll(service);
        service.LoadLanguage(TranslationService.PolishLanguage);

        GC.SuppressFinalize(this);
    }

    [Fact]
    public void T01_UnknownLanguage_ShouldFallBackToTheBaseLanguage()
    {
        Assert.Equal(TranslationService.PolishLanguage, TranslationService.Normalize("de"));
        Assert.Equal(TranslationService.PolishLanguage, TranslationService.Normalize(null));
        Assert.Equal(TranslationService.PolishLanguage, TranslationService.Normalize("  "));
    }

    [Fact]
    public void T02_LanguageWithRegion_ShouldBeReducedToTheLanguageCode()
    {
        Assert.Equal(TranslationService.EnglishLanguage, TranslationService.Normalize("en-US"));
        Assert.Equal(TranslationService.EnglishLanguage, TranslationService.Normalize("EN"));
    }

    [Fact]
    public void T03_LoadingTheBaseLanguage_ShouldUseTheTextsFromTheCode()
    {
        var service = new TranslationService();
        TextRegistry.AttachAll(service);

        service.LoadLanguage(TranslationService.PolishLanguage);

        Assert.Equal(TranslationService.PolishLanguage, service.CurrentLanguage);
        Assert.Equal("●  Nagraj", RecordingTexts.Record.Value);
    }

    [Fact]
    public void T04_LoadingEnglish_ShouldReplaceTheTexts()
    {
        var service = new TranslationService();
        TextRegistry.AttachAll(service);

        service.LoadLanguage(TranslationService.EnglishLanguage);

        Assert.Equal(TranslationService.EnglishLanguage, service.CurrentLanguage);
        Assert.Equal("●  Record", RecordingTexts.Record.Value);
    }

    [Fact]
    public void T05_ChangingTheLanguage_ShouldNotifyTheTextSources()
    {
        var service = new TranslationService();
        TextRegistry.AttachAll(service);
        service.LoadLanguage(TranslationService.PolishLanguage);

        var notified = 0;
        service.OnChangeTranslations += (_, _) => notified++;

        service.LoadLanguage(TranslationService.EnglishLanguage);

        Assert.Equal(1, notified);
    }

    [Fact]
    public void T06_ReturningToTheBaseLanguage_ShouldRestoreTheTextsFromTheCode()
    {
        var service = new TranslationService();
        TextRegistry.AttachAll(service);

        service.LoadLanguage(TranslationService.EnglishLanguage);
        service.LoadLanguage(TranslationService.PolishLanguage);

        Assert.Equal("●  Nagraj", RecordingTexts.Record.Value);
    }

    [Fact]
    public void T07_EnglishTranslation_ShouldCoverEveryText()
    {
        var service = new TranslationService();
        TextRegistry.AttachAll(service);
        service.LoadLanguage(TranslationService.EnglishLanguage);

        var missing = new List<string>();
        foreach (var entry in TextRegistry.Enumerate())
        {
            if (!service.TryGetTranslation(entry.Key, out _))
            {
                missing.Add(entry.Key);
            }
        }

        Assert.Empty(missing);
    }

    [Fact]
    public void T08_EnglishTranslation_ShouldNotContainUnknownKeys()
    {
        var known = TextRegistry.Enumerate()
            .Select(entry => entry.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var unknown = new List<string>();
        foreach (var line in ReadEnglishTranslation())
        {
            var text = line.Trim();
            if (text.Length == 0 || text.StartsWith('#'))
            {
                continue;
            }

            var separator = text.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var key = text[..separator].Trim();
            if (!known.Contains(key))
            {
                unknown.Add(key);
            }
        }

        Assert.Empty(unknown);
    }

    [Fact]
    public void T09_EveryTextShouldHaveAUniqueKey()
    {
        var keys = TextRegistry.Enumerate()
            .Select(entry => entry.Key)
            .ToList();

        Assert.Equal(keys.Count, keys.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void T10_EveryTextShouldHaveANonEmptyBaseWording()
    {
        var empty = TextRegistry.Enumerate()
            .Where(entry => string.IsNullOrWhiteSpace(entry.Text))
            .Select(entry => entry.Key)
            .ToList();

        Assert.Empty(empty);
    }

    [Fact]
    public void T11_PlaceholdersShouldBeTheSameInBothLanguages()
    {
        var service = new TranslationService();
        TextRegistry.AttachAll(service);
        service.LoadLanguage(TranslationService.EnglishLanguage);

        var mismatched = new List<string>();
        foreach (var entry in TextRegistry.Enumerate())
        {
            if (!entry.Text.Contains('{'))
            {
                continue;
            }

            if (!service.TryGetTranslation(entry.Key, out var translation))
            {
                continue;
            }

            if (CountPlaceholders(entry.Text) != CountPlaceholders(translation))
            {
                mismatched.Add(entry.Key);
            }
        }

        Assert.Empty(mismatched);
    }

    private static int CountPlaceholders(string text)
    {
        var count = 0;
        for (var i = 0; i < text.Length - 1; i++)
        {
            if (text[i] == '{' && text[i + 1] == '}')
            {
                count++;
                i++;
            }
        }

        return count;
    }

    private static IEnumerable<string> ReadEnglishTranslation()
    {
        var assembly = typeof(TranslationService).GetTypeInfo().Assembly;
        var resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith("translation-en.txt", StringComparison.OrdinalIgnoreCase));

        Assert.NotNull(resourceName);

        using var stream = assembly.GetManifestResourceStream(resourceName!);
        Assert.NotNull(stream);

        using var reader = new StreamReader(stream!);
        var content = reader.ReadToEnd();
        return content.Split('\n');
    }
}
