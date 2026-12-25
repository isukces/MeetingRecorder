using System.Windows;
using MeetingRecorder.ViewModels;

namespace MeetingRecorder.Views;

/// <summary>
///     Dialog asking what should happen with the audio file after the recording
///     has been finished.
/// </summary>
public partial class PostRecordingActionWindow : Window
{
    public PostRecordingActionWindow()
    {
        InitializeComponent();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PostRecordingActionViewModel model)
        {
            model.CancelCommand.Execute(null);
        }

        DialogResult = false;
    }

    private void Run_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not PostRecordingActionViewModel model)
        {
            return;
        }

        model.ConfirmCommand.Execute(null);

        // Okno zostaje otwarte, gdy akcja nie powiodła się, bo użytkownik
        // musi zobaczyć przyczynę błędu i spróbować ponownie.
        if (model.IsConfirmed)
        {
            DialogResult = true;
        }
    }
}
