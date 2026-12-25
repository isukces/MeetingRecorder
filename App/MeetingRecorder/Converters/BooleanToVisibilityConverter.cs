using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MeetingRecorder.Converters;

/// <summary>
///     Converts a boolean value to the visibility of an element. The converter is used
///     to hide controls that have no meaning in the current state of the application.
/// </summary>
public sealed class BooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var isVisible = value is true;

        // Gdy parametr ma wartość "invert", logika jest odwrócona.
        if (parameter is string text && text.Equals("invert", StringComparison.OrdinalIgnoreCase))
        {
            isVisible = !isVisible;
        }

        return isVisible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is Visibility.Visible;
    }
}
