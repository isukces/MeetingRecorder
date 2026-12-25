using MeetingRecorder.ViewModels;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the dialog model that offers the actions performed on the saved audio file.
/// </summary>
public sealed class PostRecordingActionViewModelTests
{
    [Fact]
    public void T01_Constructor_ShouldSelectTheFirstOption()
    {
        var model = new PostRecordingActionViewModel(
            @"C:\Recordings\a.wav",
            new[]
            {
                new PostRecordingActionOption("Pokaż na dysku", "Opens the folder", () => { }),
                new PostRecordingActionOption("Transkrypcja spotkania", "Starts the program", () => { })
            });

        Assert.Equal("Pokaż na dysku", model.SelectedOption?.Label);
        Assert.Equal(2, model.Options.Count);
        Assert.True(model.Options[0].IsSelected);
        Assert.False(model.Options[1].IsSelected);
    }

    [Fact]
    public void T02_Confirm_ShouldRunTheSelectedAction()
    {
        var executed = false;
        var model = new PostRecordingActionViewModel(
            @"C:\Recordings\a.wav",
            new[]
            {
                new PostRecordingActionOption("Pokaż na dysku", "Opens the folder", () => { }),
                new PostRecordingActionOption("Transkrypcja spotkania", "Starts the program", () => executed = true)
            });

        model.SelectedOption = model.Options[1];
        model.ConfirmCommand.Execute(null);

        Assert.True(executed);
        Assert.True(model.IsConfirmed);
        Assert.Null(model.ErrorMessage);
    }

    [Fact]
    public void T03_FailedAction_ShouldShowTheReasonAndKeepTheDialogOpen()
    {
        var model = new PostRecordingActionViewModel(
            @"C:\Recordings\a.wav",
            new[]
            {
                new PostRecordingActionOption(
                    "Pokaż na dysku",
                    "Opens the folder",
                    () => throw new InvalidOperationException("Nie udało się otworzyć folderu."))
            });

        model.ConfirmCommand.Execute(null);

        Assert.False(model.IsConfirmed);
        Assert.Equal("Nie udało się otworzyć folderu.", model.ErrorMessage);
    }

    [Fact]
    public void T04_Cancel_ShouldNotRunAnyAction()
    {
        var executed = false;
        var model = new PostRecordingActionViewModel(
            @"C:\Recordings\a.wav",
            new[]
            {
                new PostRecordingActionOption("Pokaż na dysku", "Opens the folder", () => executed = true)
            });

        model.CancelCommand.Execute(null);

        Assert.False(executed);
        Assert.False(model.IsConfirmed);
    }

    [Fact]
    public void T05_SelectingAnotherOption_ShouldClearThePreviousChoice()
    {
        var model = new PostRecordingActionViewModel(
            @"C:\Recordings\a.wav",
            new[]
            {
                new PostRecordingActionOption("Pokaż na dysku", "Opens the folder", () => { }),
                new PostRecordingActionOption("Transkrypcja spotkania", "Starts the program", () => { })
            });

        model.Options[1].IsSelected = true;

        Assert.False(model.Options[0].IsSelected);
        Assert.True(model.Options[1].IsSelected);
        Assert.Equal("Transkrypcja spotkania", model.SelectedOption?.Label);
    }
}
