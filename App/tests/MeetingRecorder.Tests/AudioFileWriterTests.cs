using System.IO;
using MeetingRecorder.Recording;
using MeetingRecorder.Settings;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the streaming file writer for WAV output.
/// </summary>
public sealed class AudioFileWriterTests : IDisposable
{
    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public void T01_OpenAndClose_ShouldCreateFileWithExpectedSampleRateAndChannels()
    {
        var       path   = Path.Combine(_directory, "recording.wav");
        using var writer = new AudioFileWriter();

        writer.Open(path, RecordingFormat.Wav, 48_000, 2, 192);
        writer.Write(new[] { 0.1f, 0.2f, 0.3f, 0.4f }, 0, 4);
        writer.Close();

        Assert.True(File.Exists(path));

        using var reader = new WaveFileReader(path);
        Assert.Equal(48_000, reader.WaveFormat.SampleRate);
        Assert.Equal(2, reader.WaveFormat.Channels);
    }

    [Fact]
    public void T02_MonoRecording_ShouldProduceSingleChannelFile()
    {
        var       path   = Path.Combine(_directory, "mono.wav");
        using var writer = new AudioFileWriter();

        writer.Open(path, RecordingFormat.Wav, 48_000, 1, 192);
        writer.Write(new[] { 0.5f }, 0, 1);
        writer.Close();

        using var reader = new WaveFileReader(path);
        Assert.Equal(1, reader.WaveFormat.Channels);
    }

    [Fact]
    public void T03_WriteWithOffset_ShouldStoreOnlyTheRequestedRange()
    {
        var       path   = Path.Combine(_directory, "offset.wav");
        using var writer = new AudioFileWriter();

        writer.Open(path, RecordingFormat.Wav, 48_000, 1, 192);
        writer.Write(new[] { 9f, 9f, 0.25f, 9f }, 2, 1);
        writer.Close();

        using var reader   = new WaveFileReader(path);
        var       provider = new WaveToSampleProvider(reader);
        var       samples  = new float[1];
        var       read     = provider.Read(samples.AsSpan());

        Assert.Equal(1, read);
        Assert.Equal(0.25f, samples[0], 5);
    }

    [Fact]
    public void T04_CloseTwice_ShouldNotThrow()
    {
        var       path   = Path.Combine(_directory, "double-close.wav");
        using var writer = new AudioFileWriter();

        writer.Open(path, RecordingFormat.Wav, 48_000, 2, 192);
        writer.Close();

        var exception = Record.Exception(writer.Close);
        Assert.Null(exception);
    }

    [Fact]
    public void T05_OpenWithEmptyPath_ShouldThrowArgumentException()
    {
        using var writer = new AudioFileWriter();

        Assert.Throws<ArgumentException>(() => writer.Open(string.Empty, RecordingFormat.Wav, 48_000, 2, 192));
    }

    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"MeetingRecorderTests_{Guid.NewGuid():N}");
}
