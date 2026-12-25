using System.IO;
using System.Linq;
using System.Windows;
using MeetingRecorder.Settings;
using MeetingRecorder.Texts;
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

        var dialog = new OpenFolderDialog { Title = SettingsTexts.BrowseFolderTitle.Value };
        if (Directory.Exists(model.Folder))
        {
            dialog.InitialDirectory = model.Folder;
        }

        if (dialog.ShowDialog(this) == true)
        {
            model.Folder = dialog.FolderName;
        }
    }

    private void EditExternalActions_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel model)
        {
            return;
        }

        // Edytor pracuje na tym samym modelu, więc zmiany są widoczne od razu
        // w oknie ustawień. Anulowanie edytora nie cofa zmian, dlatego kopia
        // listy jest przygotowywana przed otwarciem okna.
        var backup = model.ExternalActionsEditor.Items
            .Select(item => item.ToExternalAction())
            .ToList();

        var editor = new ExternalActionsEditorWindow
        {
            Owner       = this,
            DataContext = model.ExternalActionsEditor
        };

        if (editor.ShowDialog() != true)
        {
            model.ExternalActionsEditor.ReplaceAll(backup);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel model)
        {
            return;
        }

        if (!model.ExternalActionsEditor.TryBuildActions(out _, out var actionsError))
        {
            ValidationMessage.Text = actionsError;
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
            var message = string.Format(SettingsTexts.CreateFolderFailedPar.Value, createError);
            ValidationMessage.Text = message;
            return;
        }

        model.Folder = normalized;
        DialogResult = true;
    }
}
