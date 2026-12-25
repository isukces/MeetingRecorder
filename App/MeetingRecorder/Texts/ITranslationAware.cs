namespace MeetingRecorder.Texts;

/// <summary>
///     Implemented by the view models that build their texts from the translation
///     sources. Such a model has to announce the change of the language, because the
///     texts it exposes are plain strings and not live bindings.
/// </summary>
public interface ITranslationAware
{
    /// <summary>Announces that the language has been changed.</summary>
    void RefreshTranslations();
}
