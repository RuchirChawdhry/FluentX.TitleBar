using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace FluentX.TitleBar.WinUI.Converters;

public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        (value is null) ^ (parameter as string == "Invert") ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
