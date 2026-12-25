using System.IO;
using MeetingRecorder.Actions;
using MeetingRecorder.Settings;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the operations performed on the saved audio file. The file may be removed
///     by the user between the recording and the start of an external program.
/// </summary>
public sealed class AudioFileActionsTests : IDisposable
{
    public AudioFileActionsTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"MeetingRecorderActions_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
        _audioFilePath = Path.Combine(_directory, "Meeting_2026-01-01_10-00-00.wav");
        File.WriteAllText(_audioFilePath, "audio");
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
    public void T01_ShowInFolderWithMissingFile_ShouldReportTheProblem()
    {
        File.Delete(_audioFilePath);
        var actions = new AudioFileActions();

        var opened = actions.TryShowInFolder(_audioFilePath, out var error);

        Assert.False(opened);
        Assert.NotNull(error);

        // Treść komunikatu zależy od języka interfejsu, dlatego sprawdzane jest
        // tylko wskazanie problematycznego pliku.
        Assert.Contains(Path.GetFileName(_audioFilePath), error);
    }

    [Fact]
    public void T02_RunExternalActionWithMissingFile_ShouldReportTheProblem()
    {
        File.Delete(_audioFilePath);
        var actions = new AudioFileActions();
        var action = new ExternalAction
        {
            Label          = "Transkrypcja",
            ExecutablePath = Path.Combine(_directory, "tool.exe")
        };

        var started = actions.TryRunExternalAction(action, _audioFilePath, out var error);

        Assert.False(started);
        Assert.NotNull(error);
        Assert.Contains(Path.GetFileName(_audioFilePath), error);
    }

    [Fact]
    public void T03_RunExternalActionWithMissingExecutable_ShouldReportTheProblem()
    {
        var actions = new AudioFileActions();
        var action = new ExternalAction
        {
            Label          = "Transkrypcja",
            ExecutablePath = Path.Combine(_directory, "missing.exe")
        };

        var started = actions.TryRunExternalAction(action, _audioFilePath, out var error);

        Assert.False(started);
        Assert.NotNull(error);
    }

    private readonly string _directory;
    private readonly string _audioFilePath;
}
