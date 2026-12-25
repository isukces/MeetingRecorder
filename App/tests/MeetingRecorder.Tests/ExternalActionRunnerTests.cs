using System.IO;
using MeetingRecorder.Actions;
using MeetingRecorder.Settings;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of building the command line for an external program: the full path of the
///     audio file is always the first argument and the placeholder %1 is replaced by it.
/// </summary>
public sealed class ExternalActionRunnerTests
{
    [Fact]
    public void T01_TemplateWithoutPlaceholder_ShouldPutAudioFileFirst()
    {
        var action = new ExternalAction { ArgumentsTemplate = "--lang pl" };

        var built = ExternalActionRunner.TryBuildArguments(action, @"C:\Recordings\a.wav", out var arguments, out var error);

        Assert.True(built);
        Assert.Null(error);
        Assert.Equal(new[] { @"C:\Recordings\a.wav", "--lang", "pl" }, arguments);
    }

    [Fact]
    public void T02_TemplateWithPlaceholder_ShouldReplaceItWithAudioFilePath()
    {
        var action = new ExternalAction { ArgumentsTemplate = "%1 --lang pl" };

        var built = ExternalActionRunner.TryBuildArguments(action, @"C:\Recordings\a.wav", out var arguments, out var error);

        Assert.True(built);
        Assert.Null(error);
        Assert.Equal(new[] { @"C:\Recordings\a.wav", "--lang", "pl" }, arguments);
    }

    [Fact]
    public void T03_PlaceholderMustBeTheFirstToken()
    {
        var action = new ExternalAction { ArgumentsTemplate = "--lang pl %1" };

        var built = ExternalActionRunner.TryBuildArguments(action, @"C:\Recordings\a.wav", out _, out var error);

        Assert.False(built);
        Assert.NotNull(error);
    }

    [Fact]
    public void T04_PlaceholderMayAppearOnlyOnce()
    {
        var action = new ExternalAction { ArgumentsTemplate = "%1 %1" };

        var built = ExternalActionRunner.TryBuildArguments(action, @"C:\Recordings\a.wav", out _, out var error);

        Assert.False(built);
        Assert.NotNull(error);
    }

    [Fact]
    public void T05_QuotedArgumentWithSpaces_ShouldStayOneArgument()
    {
        var action = new ExternalAction { ArgumentsTemplate = "\"C:\\Program Files\\tool.exe\" --mode \"fast mode\"" };

        var built = ExternalActionRunner.TryBuildArguments(action, @"C:\Recordings\a.wav", out var arguments, out var error);

        Assert.True(built);
        Assert.Null(error);
        Assert.Equal(new[] { @"C:\Recordings\a.wav", @"C:\Program Files\tool.exe", "--mode", "fast mode" }, arguments);
    }

    [Fact]
    public void T06_EmptyTemplate_ShouldPassOnlyTheAudioFile()
    {
        var action = new ExternalAction();

        var built = ExternalActionRunner.TryBuildArguments(action, @"C:\Recordings\a.wav", out var arguments, out var error);

        Assert.True(built);
        Assert.Null(error);
        Assert.Equal(new[] { @"C:\Recordings\a.wav" }, arguments);
    }

    [Fact]
    public void T07_MissingAudioFilePath_ShouldBeRejected()
    {
        var action = new ExternalAction();

        var built = ExternalActionRunner.TryBuildArguments(action, "  ", out _, out var error);

        Assert.False(built);
        Assert.NotNull(error);
    }

    [Fact]
    public void T08_MissingExecutable_ShouldBeReported()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"MeetingRecorderMissing_{Guid.NewGuid():N}.exe");

        var launched = ExternalActionRunner.TryLaunch(missing, new[] { "a.wav" }, out var error);

        Assert.False(launched);
        Assert.NotNull(error);
    }
}
