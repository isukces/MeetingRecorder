using System.IO;
using MeetingRecorder.Settings;
using MeetingRecorder.ViewModels;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the editor of external programs: adding, removing, validating and
///     building the entries written to the configuration.
/// </summary>
public sealed class ExternalActionsEditorTests : IDisposable
{
    public ExternalActionsEditorTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"MeetingRecorderEditor_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
        _executablePath = Path.Combine(_directory, "tool.exe");
        File.WriteAllText(_executablePath, "stub");
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public void T01_EmptyEditor_ShouldHaveNoSelectionAndDisabledFields()
    {
        var editor = new ExternalActionsEditorViewModel();

        Assert.False(editor.HasSelection);
        Assert.Null(editor.SelectedItem);
    }

    [Fact]
    public void T02_EditorWithItems_ShouldSelectTheFirstOne()
    {
        var editor = new ExternalActionsEditorViewModel(new[]
        {
            new ExternalAction { Label = "Transkrypcja spotkania", ExecutablePath = _executablePath }
        });

        Assert.True(editor.HasSelection);
        Assert.Equal("Transkrypcja spotkania", editor.SelectedItem?.Label);
    }

    [Fact]
    public void T03_Add_ShouldAppendAnEmptyItemAndSelectIt()
    {
        var editor = new ExternalActionsEditorViewModel();

        editor.Add();

        Assert.Single(editor.Items);
        Assert.Same(editor.Items[0], editor.SelectedItem);
    }

    [Fact]
    public void T04_Remove_ShouldDeleteTheSelectedItem()
    {
        var editor = new ExternalActionsEditorViewModel();
        editor.Add();
        editor.Add();

        editor.SelectedItem = editor.Items[1];
        editor.Remove();

        Assert.Single(editor.Items);
    }

    [Fact]
    public void T05_ItemWithoutLabel_ShouldBeInvalid()
    {
        var item = new ExternalActionItemViewModel { ExecutablePath = _executablePath };

        Assert.False(item.IsValid);
        Assert.NotEmpty(item.ValidationMessage);
    }

    [Fact]
    public void T06_ItemWithMissingExecutable_ShouldBeInvalid()
    {
        var item = new ExternalActionItemViewModel
        {
            Label          = "Transkrypcja spotkania",
            ExecutablePath = Path.Combine(_directory, "missing.exe")
        };

        Assert.False(item.IsValid);
    }

    [Fact]
    public void T07_ItemWithValidValues_ShouldBeAccepted()
    {
        var item = new ExternalActionItemViewModel
        {
            Label             = "Transkrypcja spotkania",
            ExecutablePath    = _executablePath,
            ArgumentsTemplate = "%1 --lang pl"
        };

        Assert.True(item.IsValid);
    }

    [Fact]
    public void T08_TemplateWithPlaceholderInTheMiddle_ShouldBeRejected()
    {
        var item = new ExternalActionItemViewModel
        {
            Label             = "Transkrypcja spotkania",
            ExecutablePath    = _executablePath,
            ArgumentsTemplate = "--lang pl %1"
        };

        Assert.False(item.IsValid);
    }

    [Fact]
    public void T09_TemplateWithRepeatedPlaceholder_ShouldBeRejected()
    {
        var item = new ExternalActionItemViewModel
        {
            Label             = "Transkrypcja spotkania",
            ExecutablePath    = _executablePath,
            ArgumentsTemplate = "%1 %1"
        };

        Assert.False(item.IsValid);
    }

    [Fact]
    public void T10_TryBuildActions_ShouldReturnTheConfiguredEntries()
    {
        var editor = new ExternalActionsEditorViewModel();
        editor.Add();
        editor.Items[0].Label          = "Transkrypcja spotkania";
        editor.Items[0].ExecutablePath = _executablePath;

        var built = editor.TryBuildActions(out var actions, out var error);

        Assert.True(built);
        Assert.Null(error);
        var action = Assert.Single(actions);
        Assert.Equal("Transkrypcja spotkania", action.Label);
        Assert.Equal(_executablePath, action.ExecutablePath);
    }

    [Fact]
    public void T11_TryBuildActions_ShouldReportTheFirstInvalidItem()
    {
        var editor = new ExternalActionsEditorViewModel();
        editor.Add();

        var built = editor.TryBuildActions(out var actions, out var error);

        Assert.False(built);
        Assert.Empty(actions);
        Assert.NotNull(error);
    }

    [Fact]
    public void T12_ReplaceAll_ShouldSwapTheList()
    {
        var editor = new ExternalActionsEditorViewModel();
        editor.Add();

        editor.ReplaceAll(new[]
        {
            new ExternalAction
            {
                Label          = "Transkrypcja spotkania",
                ExecutablePath = _executablePath
            }
        });

        Assert.Single(editor.Items);
        Assert.Equal("Transkrypcja spotkania", editor.Items[0].Label);
    }

    private readonly string _directory;
    private readonly string _executablePath;
}
