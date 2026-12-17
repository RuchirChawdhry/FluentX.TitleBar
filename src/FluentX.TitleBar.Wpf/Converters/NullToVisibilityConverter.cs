using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FluentX.TitleBar.Wpf.Converters;

/// <summary>Converts null values to visibility, with an optional inverse result.</summary>
public sealed class NullToVisibilityConverter : IValueConverter
{
    /// <summary>Returns visibility based on whether the bound value is null.</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var isVisible = value is null;
        if (parameter as string == "Invert")
        {
            isVisible = !isVisible;
        }

        return isVisible ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Rejects reverse conversion because the visibility represents a one-way null test.</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
