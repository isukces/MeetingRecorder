namespace MeetingRecorder.Settings;

/// <summary>
///     Window position in screen coordinates.
/// </summary>
public readonly record struct WindowPosition(int X, int Y)
{
    public static WindowPosition Default => new(0, 0);
}

/// <summary>
///     Window size in pixels.
/// </summary>
public readonly record struct WindowSize(int Width, int Height)
{
    public static WindowSize Default => new(800, 600);
}
