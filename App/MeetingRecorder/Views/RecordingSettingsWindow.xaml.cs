using System.IO;
using System.Windows;
using MeetingRecorder.Settings;
using MeetingRecorder.ViewModels;
using Microsoft.Win32;

namespace MeetingRecorder.Views;

/// <summary>
///     Native dialog for the output format and the recordings folder.
/// </summary>
public partial class RecordingSettingsWindow : Window
{
    public RecordingSettingsWindow()
    {
        InitializeComponent();
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel model)
        {
            return;
        }

        var dialog = new OpenFolderDialog { Title = "Select recordings folder" };
        if (Directory.Exists(model.Folder))
        {
            dialog.InitialDirectory = model.Folder;
        }

        if (dialog.ShowDialog(this) == true)
        {
            model.Folder = dialog.FolderName;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel model)
        {
            return;
        }

        if (!OutputFolderService.TryNormalize(model.Folder, out var normalized, out var error))
        {
            ValidationMessage.Text = error;
            return;
        }

        // The folder does not have to exist yet; the application creates it on its own.
        if (!OutputFolderService.TryEnsureExists(normalized, out var createError))
        {
            ValidationMessage.Text = $"The output folder cannot be created: {createError}";
            return;
        }

        model.Folder = normalized;
        DialogResult = true;
    }
}
