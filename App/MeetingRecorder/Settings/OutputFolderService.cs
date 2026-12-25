using System.IO;
using MeetingRecorder.Texts;

namespace MeetingRecorder.Settings;

/// <summary>
///     Validation and creation of the recordings folder. The application creates the folder
///     on its own, so the user does not have to prepare it beforehand.
/// </summary>
public static class OutputFolderService
{
    /// <summary>
    ///     Creates the folder when it does not exist yet. Returns false when the folder cannot be created.
    /// </summary>
    public static bool TryEnsureExists(string folder, out string? error)
    {
        error = null;

        try
        {
            if (Directory.Exists(folder))
            {
                return true;
            }

            Directory.CreateDirectory(folder);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    ///     Checks whether the path can be used as an output folder and normalizes it.
    /// </summary>
    /// <param name="folder">Path entered by the user.</param>
    /// <param name="normalized">Normalized absolute path.</param>
    /// <param name="error">Description of the problem when the path is not usable.</param>
    public static bool TryNormalize(string? folder, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error      = null;

        if (string.IsNullOrWhiteSpace(folder))
        {
            error = ErrorTexts.OutputFolderNotAbsolute.Value;
            return false;
        }

        if (!Path.IsPathFullyQualified(folder))
        {
            error = ErrorTexts.OutputFolderNotAbsolute.Value;
            return false;
        }

        try
        {
            normalized = Path.GetFullPath(folder);
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }

        var invalidChars = Path.GetInvalidPathChars();
        if (normalized.IndexOfAny(invalidChars) >= 0)
        {
            error = ErrorTexts.OutputFolderInvalidChars.Value;
            return false;
        }

        return true;
    }

    /// <summary>
    ///     Normalizes the path and creates the folder when needed.
    /// </summary>
    public static bool TryPrepare(string? folder, out string normalized, out string? error)
    {
        if (!TryNormalize(folder, out normalized, out error))
        {
            return false;
        }

        if (!TryEnsureExists(normalized, out error))
        {
            return false;
        }

        return true;
    }
}
