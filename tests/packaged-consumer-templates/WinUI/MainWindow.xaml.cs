using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using NativeTitleBar = Microsoft.UI.Xaml.Controls.TitleBar;

using FluentX.TitleBar.WinUI.Controls;

namespace FluentX.TitleBar.Consumer.WinUI;

/// <summary>Checks that a packed WinUI title bar resolves its native visual template.</summary>
public sealed partial class MainWindow : Window
{
    /// <summary>Starts template verification with native title bar teardown enabled.</summary>
    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        RootGrid.Loaded += OnRootLoaded;
    }

    /// <summary>Verifies the visible native TitleBar when the consumer window loads.</summary>
    private void OnRootLoaded(object sender, RoutedEventArgs args)
    {
        RootGrid.Loaded -= OnRootLoaded;

        try
        {
            ConsumerTitleBar.ApplyTemplate();
            ConsumerTitleBar.UpdateLayout();
            var nativeTitleBar = FindNativeTitleBar(ConsumerTitleBar);
            var passed = nativeTitleBar is
            {
                IsLoaded: true,
                ActualWidth: > 0,
                ActualHeight: > 0
            };
            var details = passed
                ? $"visible native TitleBar {nativeTitleBar!.ActualWidth}x{nativeTitleBar.ActualHeight}"
                : $"URI=ms-appx:///Themes/Generic.xaml; native TitleBar was missing or had no size ({nativeTitleBar?.ActualWidth}x{nativeTitleBar?.ActualHeight})";
            ((App)Application.Current).CompleteValidation(passed, details);
        }
        catch (Exception exception)
        {
            ((App)Application.Current).CompleteValidation(
                false,
                $"URI=ms-appx:///Themes/Generic.xaml{Environment.NewLine}{exception}");
        }
    }

    /// <summary>Finds the native TitleBar nested in the packed control template.</summary>
    private static NativeTitleBar? FindNativeTitleBar(DependencyObject parent)
    {
        if (parent is NativeTitleBar titleBar)
        {
            return titleBar;
        }

        var childCount = VisualTreeHelper.GetChildrenCount(parent);
        for (var index = 0; index < childCount; index++)
        {
            var match = FindNativeTitleBar(VisualTreeHelper.GetChild(parent, index));
            if (match is not null)
            {
                return match;
            }
        }

        return null;
    }
}
