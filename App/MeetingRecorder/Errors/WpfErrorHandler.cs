using System.Windows;

namespace MeetingRecorder.Errors;

/// <summary>
///     Default error handler: shows a message box with the error message.
/// </summary>
public sealed class WpfErrorHandler : IErrorHandler
{
    public void Handle(RecordingError error)
    {
        if (error.Code == RecordingErrorCode.None)
        {
            return;
        }

        MessageBox.Show(
            error.Message,
            "MeetingRecorder",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
