using System.Reflection;
using iSukces.Translation;

namespace MeetingRecorder.Texts;

/// <summary>
///     Registry of the texts of the application: attaches all the text groups to the
///     translation holder and lists the texts for the export of the translation files.
/// </summary>
public static class TextRegistry
{
    /// <summary>Attaches every text of the application to the given holder.</summary>
    public static void AttachAll(ITranslationHolder holder)
    {
        AppTexts.Attach(holder);
        RecordingTexts.Attach(holder);
        MixerTexts.Attach(holder);
        SourceTexts.Attach(holder);
        OutputTexts.Attach(holder);
        SettingsTexts.Attach(holder);
        ExternalActionsTexts.Attach(holder);
        ErrorTexts.Attach(holder);
    }

    /// <summary>
    ///     Lists all the texts of the application with their keys and the base (Polish)
    ///     wording. The list is used to check the completeness of the translation files.
    /// </summary>
    public static IReadOnlyList<TranslationEntry> Enumerate()
    {
        var entries = new List<TranslationEntry>();

        Add(entries, typeof(AppTexts));
        Add(entries, typeof(RecordingTexts));
        Add(entries, typeof(MixerTexts));
        Add(entries, typeof(SourceTexts));
        Add(entries, typeof(OutputTexts));
        Add(entries, typeof(SettingsTexts));
        Add(entries, typeof(ExternalActionsTexts));
        Add(entries, typeof(ErrorTexts));

        return entries;
    }

    private static void Add(List<TranslationEntry> entries, Type type)
    {
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.GetValue(null) is not LocalTextSource source)
            {
                continue;
            }

            entries.Add(new TranslationEntry(source.OriginalKey, source.OriginalText));
        }
    }
}

/// <summary>A single text of the application: its key and the base wording.</summary>
/// <param name="Key">Stable key of the text.</param>
/// <param name="Text">Base (Polish) wording of the text.</param>
public readonly record struct TranslationEntry(string Key, string Text);
