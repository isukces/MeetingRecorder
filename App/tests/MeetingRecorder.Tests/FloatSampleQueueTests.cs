using MeetingRecorder.Audio;
using Xunit;

namespace MeetingRecorder.Tests;

/// <summary>
///     Tests of the sample queue decoupling capture threads from the recording loop.
/// </summary>
public sealed class FloatSampleQueueTests
{
    [Fact]
    public void T01_ReadOnEmptyQueue_ShouldReturnZero()
    {
        var queue  = new FloatSampleQueue(48_000);
        var buffer = new float[16];

        Assert.Equal(0, queue.Read(buffer));
    }

    [Fact]
    public void T02_PushThenRead_ShouldReturnSamplesInOrder()
    {
        var queue  = new FloatSampleQueue(48_000);
        var pushed = new[] { 0.1f, 0.2f, 0.3f };
        queue.Push(pushed);
        var buffer = new float[3];

        var read = queue.Read(buffer);

        Assert.Equal(3, read);
        Assert.Equal(0.1f, buffer[0], 5);
        Assert.Equal(0.2f, buffer[1], 5);
        Assert.Equal(0.3f, buffer[2], 5);
    }

    [Fact]
    public void T03_ReadWithSmallerBuffer_ShouldReturnOnlyRequestedCount()
    {
        var queue = new FloatSampleQueue(48_000);
        queue.Push(new[] { 1f, 2f, 3f, 4f });
        var buffer = new float[2];

        var read = queue.Read(buffer);

        Assert.Equal(2, read);
        Assert.Equal(2, queue.PendingSamples);
    }

    [Fact]
    public void T04_Overflow_ShouldDropOldestSamplesAndCountThem()
    {
        var queue     = new FloatSampleQueue(48_000, capacitySamples: 4096);
        var oversized = new float[5000];
        oversized[4999] = 0.75f;
        queue.Push(oversized);

        Assert.True(queue.DroppedSamples > 0);
        Assert.True(queue.PendingSamples <= 4096);
    }

    [Fact]
    public void T05_PushEmptySpan_ShouldNotChangeTheQueue()
    {
        var queue = new FloatSampleQueue(48_000);

        queue.Push(ReadOnlySpan<float>.Empty);

        Assert.Equal(0, queue.PendingSamples);
    }

    [Fact]
    public void T06_ReadWithMinimumCount_ShouldWaitUntilEnoughSamplesArrive()
    {
        var queue  = new FloatSampleQueue(48_000);
        var buffer = new float[4];

        // Dane pojawiają się dopiero po chwili, czyli odczyt musi zaczekać.
        var producer = Task.Run(() =>
        {
            Thread.Sleep(100);
            queue.Push(new[] { 0.1f, 0.2f, 0.3f, 0.4f });
        });

        var read = queue.Read(buffer, 4, TimeSpan.FromSeconds(2));

        Assert.Equal(4, read);
        Assert.Equal(0.1f, buffer[0], 5);
        Assert.Equal(0.4f, buffer[3], 5);
        Assert.True(producer.Wait(TimeSpan.FromSeconds(2)));
    }

    [Fact]
    public void T07_ReadWithMinimumCountOnTimeout_ShouldReturnWhatIsAvailable()
    {
        var queue = new FloatSampleQueue(48_000);
        queue.Push(new[] { 0.5f });
        var buffer = new float[4];

        var read = queue.Read(buffer, 4, TimeSpan.FromMilliseconds(100));

        Assert.Equal(1, read);
        Assert.Equal(0.5f, buffer[0], 5);
    }

    [Fact]
    public void T08_ReadWithMinimumCountOnEmptyQueue_ShouldReturnZero()
    {
        var queue  = new FloatSampleQueue(48_000);
        var buffer = new float[4];

        var read = queue.Read(buffer, 4, TimeSpan.FromMilliseconds(50));

        Assert.Equal(0, read);
    }
}
