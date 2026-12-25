using System.IO;
using System.Reflection;
using iSukces.Translation;

namespace MeetingRecorder.Texts;

/// <summary>
///     Holds the translations of the interface and notifies the text sources about
///     a change of the language. The Polish texts are the base ones and are stored in
///     the code, so the Polish version works even without any translation file.
/// </summary>
public sealed class TranslationService : ITranslationHolder
{
    /// <summary>Language code of the base (Polish) texts.</summary>
    public const string PolishLanguage = "pl";

    /// <summary>Language code of the English translation.</summary>
    public const string EnglishLanguage = "en";

    private readonly Dictionary<string, string> _translations = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Language code of the currently loaded translation.</summary>
    public string CurrentLanguage { get; private set; } = PolishLanguage;

    /// <summary>Raised after the loaded translation has been changed.</summary>
    public event EventHandler? OnChangeTranslations;

    /// <summary>
    ///     Returns the translation of the given key. The method reports a failure when
    ///     the key is unknown, so the caller can fall back to the base text.
    /// </summary>
    public bool TryGetTranslation(string fullTransaltionKey, out string translation)
    {
        if (!string.IsNullOrEmpty(fullTransaltionKey) &&
            _translations.TryGetValue(fullTransaltionKey, out var text) &&
            !string.IsNullOrWhiteSpace(text))
        {
            translation = text;
            return true;
        }

        translation = string.Empty;
        return false;
    }

    /// <summary>
    ///     Loads the translation of the given language and notifies the text sources.
    ///     The Polish language needs no file, because the base texts are in the code.
    /// </summary>
    public void LoadLanguage(string? language)
    {
        var code = Normalize(language);

        CurrentLanguage = code;
        _translations.Clear();

        if (!string.Equals(code, PolishLanguage, StringComparison.OrdinalIgnoreCase))
        {
            var content = ReadResource($"translation-{code}.txt");
            Parse(content);
        }

        OnChangeTranslations?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Converts the given language name to a supported language code. Unknown
    ///     languages fall back to the base language.
    /// </summary>
    public static string Normalize(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return PolishLanguage;
        }

        var code = language.Trim().ToLowerInvariant();
        var separator = code.IndexOf('-');
        if (separator > 0)
        {
            code = code[..separator];
        }

        return code switch
        {
            EnglishLanguage => EnglishLanguage,
            _               => PolishLanguage
        };
    }

    /// <summary>Reads the translation file embedded in the application assembly.</summary>
    private static string ReadResource(string fileName)
    {
        var assembly = typeof(TranslationService).GetTypeInfo().Assembly;
        var resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));

        if (resourceName is null)
        {
            return string.Empty;
        }

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return string.Empty;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>
    ///     Reads the translations from the text of the file. Every line has the form
    ///     "key=value"; empty lines and lines starting with a hash are ignored.
    /// </summary>
    private void Parse(string content)
    {
        using var reader = new StringReader(content);
        while (reader.ReadLine() is { } line)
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

            var key   = text[..separator].Trim();
            var value = text[(separator + 1)..].Trim();
            if (key.Length == 0 || value.Length == 0)
            {
                continue;
            }

            _translations[key] = value;
        }
    }
}
