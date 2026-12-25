using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using MeetingRecorder.Settings;
using MeetingRecorder.Texts;

namespace MeetingRecorder.ViewModels;

/// <summary>
///     Editable item of the list of external programs. The item keeps the values of the
///     configuration and reports whether they are complete enough to be used.
/// </summary>
public sealed class ExternalActionItemViewModel : INotifyPropertyChanged
{
    public ExternalActionItemViewModel()
    {
    }

    public ExternalActionItemViewModel(ExternalAction source)
    {
        Label           = source.Label;
        ExecutablePath  = source.ExecutablePath;
        ArgumentsTemplate = source.ArgumentsTemplate;
    }

    /// <summary>Friendly label shown in the dialog after the recording has been finished.</summary>
    public string Label
    {
        get => _label;
        set
        {
            if (_label == value)
            {
                return;
            }

            _label = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ValidationMessage));
        }
    }

    /// <summary>Full path of the executable file.</summary>
    public string ExecutablePath
    {
        get => _executablePath;
        set
        {
            if (_executablePath == value)
            {
                return;
            }

            _executablePath = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ValidationMessage));
        }
    }

    /// <summary>Optional argument template; the placeholder %1 stands for the audio file.</summary>
    public string ArgumentsTemplate
    {
        get => _argumentsTemplate;
        set
        {
            if (_argumentsTemplate == value)
            {
                return;
            }

            _argumentsTemplate = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ValidationMessage));
        }
    }

    /// <summary>Description of the problem with the item; empty when the item is correct.</summary>
    public string ValidationMessage
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Label))
            {
                return ErrorTexts.LabelRequired.Value;
            }

            if (string.IsNullOrWhiteSpace(ExecutablePath))
            {
                return ErrorTexts.ExecutableRequired.Value;
            }

            if (!File.Exists(ExecutablePath))
            {
                return string.Format(ErrorTexts.ExecutableMissingPar.Value, ExecutablePath);
            }

            if (!IsTemplateValid(ArgumentsTemplate, out var templateError))
            {
                return templateError;
            }

            return string.Empty;
        }
    }

    /// <summary>True when the item can be saved in the configuration.</summary>
    public bool IsValid => ValidationMessage.Length == 0;

    /// <summary>Checks the argument template against the rules of the %1 placeholder.</summary>
    public static bool IsTemplateValid(string template, out string? error)
    {
        error = null;

        var text = template ?? string.Empty;
        var first = text.IndexOf('%');
        if (first < 0)
        {
            return true;
        }

        var occurrences = 0;
        for (var i = 0; i < text.Length - 1; i++)
        {
            if (text[i] == '%' && text[i + 1] == '1')
            {
                occurrences++;
                i++;
            }
        }

        if (occurrences == 0)
        {
            return true;
        }

        if (occurrences > 1)
        {
            error = ErrorTexts.PlaceholderRepeated.Value;
            return false;
        }

        var placeholderIndex = text.IndexOf("%1", StringComparison.Ordinal);
        var prefix = text[..placeholderIndex].Trim();
        if (prefix.Length > 0)
        {
            error = ErrorTexts.PlaceholderNotFirst.Value;
            return false;
        }

        return true;
    }

    /// <summary>Creates the configuration entry described by the item.</summary>
    public ExternalAction ToExternalAction()
    {
        return new ExternalAction
        {
            Label             = Label.Trim(),
            ExecutablePath    = ExecutablePath.Trim(),
            ArgumentsTemplate = (ArgumentsTemplate ?? string.Empty).Trim()
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private string _label = string.Empty;
    private string _executablePath = string.Empty;
    private string _argumentsTemplate = string.Empty;
}
