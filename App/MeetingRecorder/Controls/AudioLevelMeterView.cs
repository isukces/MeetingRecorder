using System.Windows;
using System.Windows.Media;

namespace MeetingRecorder.Controls;

/// <summary>
///     Drawing control showing a 30-segment signal level meter. Renders from a single
///     dependency property, so no per-segment elements are created.
/// </summary>
public sealed class AudioLevelMeterView : FrameworkElement
{
    private static Brush CreateBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private Brush FindResourceBrush(string key, Brush fallback)
    {
        var brush = TryFindResource(key) as Brush;
        return brush ?? fallback;
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        if (ActualWidth <= 8 || ActualHeight <= 8)
        {
            return;
        }

        dc.DrawRoundedRectangle(InsetBrush, null, new Rect(0, 0, ActualWidth, ActualHeight), 4, 4);

        var width = (ActualWidth - 2 * SegmentPadding - (SegmentCount - 1) * SegmentGap) / SegmentCount;
        if (width <= 0)
        {
            return;
        }

        var level = double.IsFinite(LevelDbfs) ? Math.Clamp(LevelDbfs, -60, 0) : -60;
        var lit   = (int)Math.Ceiling((level + 60) / 2);
        var green = FindResourceBrush("AppBrush.StateSuccess", Brushes.MediumSeaGreen);
        var amber = FindResourceBrush("AppBrush.StateWarning", Brushes.Goldenrod);
        var red   = FindResourceBrush("AppBrush.StateError", Brushes.IndianRed);

        for (var i = 0; i < SegmentCount; i++)
        {
            var brush = i >= lit ? OffBrush : i < 23 ? green : i < 28 ? amber : red;
            var x     = SegmentPadding + i * (width + SegmentGap);
            dc.DrawRoundedRectangle(brush, null, new Rect(x, SegmentPadding, width, ActualHeight - 2 * SegmentPadding), 1, 1);
        }
    }

    public double LevelDbfs
    {
        get => (double)GetValue(LevelDbfsProperty);
        set => SetValue(LevelDbfsProperty, value);
    }

    /// <summary>Number of segments drawn by the meter.</summary>
    public const int SegmentCount = 30;

    private const double SegmentGap = 2;
    private const double SegmentPadding = 4;

    private static readonly Brush InsetBrush = CreateBrush(26, 32, 38);
    private static readonly Brush OffBrush = CreateBrush(65, 73, 76);

    public static readonly DependencyProperty LevelDbfsProperty = DependencyProperty.Register(
        nameof(LevelDbfs),
        typeof(double),
        typeof(AudioLevelMeterView),
        new FrameworkPropertyMetadata(-60d, FrameworkPropertyMetadataOptions.AffectsRender));
}
