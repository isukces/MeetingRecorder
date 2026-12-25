using System.Diagnostics;
using System.IO;
using MeetingRecorder.Settings;
using MeetingRecorder.Texts;

namespace MeetingRecorder.Actions;

/// <summary>
///     Operations that may be performed on the audio file after the recording has been
///     finished. The service is independent of the recording pipeline, so the recording
///     code never starts an external program on its own.
/// </summary>
public sealed class AudioFileActions
{
    /// <summary>
    ///     Opens the folder that contains the audio file in the file manager.
    /// </summary>
    /// <param name="audioFilePath">Full path of the saved audio file.</param>
    /// <param name="error">Description of the problem when the folder cannot be opened.</param>
    /// <returns>True when the folder was opened.</returns>
    public bool TryShowInFolder(string audioFilePath, out string? error)
    {
        error = null;

        if (string.IsNullOrWhiteSpace(audioFilePath))
        {
            error = ErrorTexts.UnknownAudioPath.Value;
            return false;
        }

        if (!File.Exists(audioFilePath))
        {
            error = string.Format(ErrorTexts.AudioFileMissingPar.Value, audioFilePath);
            return false;
        }

        var folder = Path.GetDirectoryName(audioFilePath);
        if (string.IsNullOrWhiteSpace(folder))
        {
            error = ErrorTexts.UnknownAudioFolder.Value;
            return false;
        }

        try
        {
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            var startInfo = new ProcessStartInfo
            {
                FileName        = folder,
                UseShellExecute = true
            };

            Process.Start(startInfo);
            return true;
        }
        catch (Exception ex)
        {
            error = string.Format(ErrorTexts.OpenFolderFailedPar.Value, ex.Message);
            return false;
        }
    }

    /// <summary>
    ///     Starts the configured external program with the full path of the audio file
    ///     passed as the first argument.
    /// </summary>
    /// <param name="action">Configured external action.</param>
    /// <param name="audioFilePath">Full path of the saved audio file.</param>
    /// <param name="error">Description of the problem when the program cannot be started.</param>
    /// <returns>True when the program was started.</returns>
    public bool TryRunExternalAction(ExternalAction action, string audioFilePath, out string? error)
    {
        error = null;

        if (action is null)
        {
            error = ErrorTexts.NoExternalActionConfigured.Value;
            return false;
        }

        // Plik mógł zostać usunięty po zakończeniu nagrywania, więc jego obecność
        // jest sprawdzana bezpośrednio przed uruchomieniem programu.
        if (!File.Exists(audioFilePath))
        {
            error = string.Format(ErrorTexts.AudioFileMissingPar.Value, audioFilePath);
            return false;
        }

        if (!ExternalActionRunner.TryBuildArguments(action, audioFilePath, out var arguments, out error))
        {
            return false;
        }

        return ExternalActionRunner.TryLaunch(action.ExecutablePath, arguments, out error);
    }
}
