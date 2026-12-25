using System.Diagnostics;
using System.IO;
using System.Text;
using MeetingRecorder.Settings;

namespace MeetingRecorder.Actions;

/// <summary>
///     Starts an external program with the saved audio file. The program is launched
///     directly by the operating system, without a shell, so the arguments are never
///     interpreted by a command interpreter.
/// </summary>
public static class ExternalActionRunner
{
    /// <summary>Placeholder standing for the full path of the saved audio file.</summary>
    public const string FilePlaceholder = "%1";

    /// <summary>
    ///     Builds the argument list for the given action. The full path of the audio file
    ///     is always the first argument. The placeholder %1 may only appear once and only
    ///     as the first token of the template; when the template does not contain it, the
    ///     audio file path is prepended to the remaining arguments.
    /// </summary>
    /// <param name="action">Configured external action.</param>
    /// <param name="audioFilePath">Full path of the saved audio file.</param>
    /// <param name="arguments">Built argument list.</param>
    /// <param name="error">Description of the problem when the arguments cannot be built.</param>
    /// <returns>True when the arguments are valid.</returns>
    public static bool TryBuildArguments(
        ExternalAction action,
        string audioFilePath,
        out IReadOnlyList<string> arguments,
        out string? error)
    {
        arguments = Array.Empty<string>();
        error     = null;

        if (string.IsNullOrWhiteSpace(audioFilePath))
        {
            error = "Nie znano ścieżki zapisanego pliku audio.";
            return false;
        }

        var template = action.ArgumentsTemplate ?? string.Empty;
        var tokens   = Tokenize(template);

        var placeholderCount = tokens.Count(token => token == FilePlaceholder);
        if (placeholderCount > 1)
        {
            error = $"Szablon argumentów może zawierać symbol {FilePlaceholder} tylko raz.";
            return false;
        }

        if (placeholderCount == 1 && tokens[0] != FilePlaceholder)
        {
            error = $"Symbol {FilePlaceholder} musi być pierwszym argumentem szablonu.";
            return false;
        }

        var builder = new List<string>();
        if (placeholderCount == 0)
        {
            builder.Add(audioFilePath);
        }

        foreach (var token in tokens)
        {
            if (token == FilePlaceholder)
            {
                builder.Add(audioFilePath);
                continue;
            }

            builder.Add(token);
        }

        arguments = builder;
        return true;
    }

    /// <summary>
    ///     Starts the configured program with the given arguments.
    /// </summary>
    /// <param name="executablePath">Full path of the executable file.</param>
    /// <param name="arguments">Arguments passed to the program.</param>
    /// <param name="error">Description of the problem when the program cannot be started.</param>
    /// <returns>True when the program was started.</returns>
    public static bool TryLaunch(string executablePath, IReadOnlyList<string> arguments, out string? error)
    {
        error = null;

        if (string.IsNullOrWhiteSpace(executablePath))
        {
            error = "Nie skonfigurowano ścieżki programu zewnętrznego.";
            return false;
        }

        if (!File.Exists(executablePath))
        {
            error = $"Program zewnętrzny nie istnieje: {executablePath}";
            return false;
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName               = executablePath,
                UseShellExecute        = false,
                CreateNoWindow         = false,
                WorkingDirectory       = Path.GetDirectoryName(executablePath) ?? string.Empty,
                RedirectStandardOutput = false,
                RedirectStandardError  = false
            };

            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            Process.Start(startInfo);
            return true;
        }
        catch (Exception ex)
        {
            error = $"Nie udało się uruchomić programu zewnętrznego: {ex.Message}";
            return false;
        }
    }

    /// <summary>
    ///     Splits the template into tokens. Double quotes group the text and are removed
    ///     from the result, so a path with spaces can be passed as a single argument.
    /// </summary>
    private static List<string> Tokenize(string template)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        var hasToken = false;

        foreach (var character in template)
        {
            if (character == '"')
            {
                inQuotes = !inQuotes;
                hasToken = true;
                continue;
            }

            if (!inQuotes && char.IsWhiteSpace(character))
            {
                if (hasToken)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                    hasToken = false;
                }

                continue;
            }

            current.Append(character);
            hasToken = true;
        }

        if (hasToken)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }
}
