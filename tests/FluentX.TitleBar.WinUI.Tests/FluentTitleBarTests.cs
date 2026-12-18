using FluentX.TitleBar.WinUI.Controls;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using NativeTitleBar = Microsoft.UI.Xaml.Controls.TitleBar;

namespace FluentX.TitleBar.WinUI.Tests;

/// <summary>Verifies the WinUI title bar template resolves from the library theme.</summary>
[TestClass]
public sealed class FluentTitleBarTests
{
    /// <summary>Loads two controls, then removes and recreates one through the theme template.</summary>
    [UITestMethod]
    public async Task TemplateLoadsForMultipleAndRecreatedControls()
    {
        var host = App.GetWindow().TitleBarHost;
        var first = CreateControl();
        var second = CreateControl();
        host.Children.Add(first);
        host.Children.Add(second);

        try
        {
            await VerifyTemplateAsync(first);
            await VerifyTemplateAsync(second);

            var firstUnloaded = WaitForUnloadedAsync(first);
            host.Children.Remove(first);
            await firstUnloaded;
            var recreated = CreateControl();
            host.Children.Add(recreated);
            await VerifyTemplateAsync(recreated);
        }
        catch (Exception exception) when (IsXamlParseException(exception))
        {
            Assert.Fail(
                $"Failed to parse the WinUI theme resource at ms-appx:///Themes/Generic.xaml.{Environment.NewLine}{exception}");
        }
        finally
        {
            var unloadTasks = host.Children
                .OfType<FluentTitleBar>()
                .Select(WaitForUnloadedAsync)
                .ToArray();
            host.Children.Clear();
            await Task.WhenAll(unloadTasks);
        }
    }

    /// <summary>Creates a constrained control that can render its native title bar.</summary>
    private static FluentTitleBar CreateControl() => new()
    {
        Height = 48,
        Width = 560
    };

    /// <summary>Applies the implicit template and checks its native TitleBar has a real layout size.</summary>
    private static async Task VerifyTemplateAsync(FluentTitleBar control)
    {
        await WaitForLoadedAsync(control);
        control.ApplyTemplate();
        control.UpdateLayout();

        var nativeTitleBar = FindNativeTitleBar(control);
        Assert.IsNotNull(nativeTitleBar, "The FluentTitleBar template did not contain a native TitleBar.");
        await WaitForLoadedAsync(nativeTitleBar!);
        nativeTitleBar!.UpdateLayout();
        Assert.IsTrue(nativeTitleBar.ActualWidth > 0, "The native TitleBar has no rendered width.");
        Assert.IsTrue(nativeTitleBar.ActualHeight > 0, "The native TitleBar has no rendered height.");
    }

    /// <summary>Waits until a template element has joined the shown window's visual tree.</summary>
    private static async Task WaitForLoadedAsync(FrameworkElement element)
    {
        if (element.IsLoaded)
        {
            return;
        }

        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        RoutedEventHandler onLoaded = (_, _) => loaded.TrySetResult();
        element.Loaded += onLoaded;

        try
        {
            if (!element.IsLoaded)
            {
                await loaded.Task.WaitAsync(TimeSpan.FromSeconds(10));
            }
        }
        finally
        {
            element.Loaded -= onLoaded;
        }
    }

    /// <summary>Waits until a removed template host leaves the shown window's visual tree.</summary>
    private static async Task WaitForUnloadedAsync(FrameworkElement element)
    {
        if (!element.IsLoaded)
        {
            return;
        }

        var unloaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        RoutedEventHandler onUnloaded = (_, _) => unloaded.TrySetResult();
        element.Unloaded += onUnloaded;

        try
        {
            if (element.IsLoaded)
            {
                await unloaded.Task.WaitAsync(TimeSpan.FromSeconds(10));
            }
        }
        finally
        {
            element.Unloaded -= onUnloaded;
        }
    }

    /// <summary>Finds the stock TitleBar hosted by the control's visual template.</summary>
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

    /// <summary>Identifies WinUI parser failures without losing their runtime-specific details.</summary>
    private static bool IsXamlParseException(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException!)
        {
            if (current.GetType().FullName == "Microsoft.UI.Xaml.Markup.XamlParseException")
            {
                return true;
            }
        }

        return false;
    }
}
