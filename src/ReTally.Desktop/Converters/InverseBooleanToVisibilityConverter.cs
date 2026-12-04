using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ReTally.Desktop.Converters;

/// <summary>Collapses an element when the bound boolean is <c>true</c>.</summary>
public sealed class InverseBooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
