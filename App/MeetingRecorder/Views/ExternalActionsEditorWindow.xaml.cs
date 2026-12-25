using System.IO;
using System.Windows;
using MeetingRecorder.Texts;
using MeetingRecorder.ViewModels;
using Microsoft.Win32;

namespace MeetingRecorder.Views;

/// <summary>
///     Editor of the external programs offered after the recording has been finished.
/// </summary>
public partial class ExternalActionsEditorWindow : Window
{
    public ExternalActionsEditorWindow()
    {
        InitializeComponent();
    }

    private void BrowseExecutable_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ExternalActionsEditorViewModel model || model.SelectedItem is null)
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title  = ExternalActionsTexts.BrowseExecutableTitle.Value,
            Filter = ExternalActionsTexts.BrowseExecutableFilter.Value
        };

        if (File.Exists(model.SelectedItem.ExecutablePath))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(model.SelectedItem.ExecutablePath);
        }

        if (dialog.ShowDialog(this) == true)
        {
            model.SelectedItem.ExecutablePath = dialog.FileName;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ExternalActionsEditorViewModel model)
        {
            return;
        }

        if (!model.TryBuildActions(out _, out var error))
        {
            model.ValidationMessage = error;
            return;
        }

        model.ValidationMessage = null;
        DialogResult = true;
    }
}
