using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

using FluentX.TitleBar.Wpf.Controls;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FluentX.TitleBar.Wpf.Tests;

/// <summary>Verifies WPF theme lookup, visibility, unload, and recreation.</summary>
[TestClass]
public sealed class FluentTitleBarTests
{
    /// <summary>Shows two templated controls and recreates one after it unloads.</summary>
    [STATestMethod]
    public void ThemeTemplateLoadsAndRecreatesAfterUnload()
    {
        var host = new StackPanel();
        var first = CreateControl();
        var second = CreateControl();
        host.Children.Add(first);
        host.Children.Add(second);

        var window = new Window
        {
            Content = host,
            Width = 320,
            Height = 220,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.ToolWindow
        };
        window.Show();
        window.UpdateLayout();

        try
        {
            AssertTemplateRoot(first);
            AssertTemplateRoot(second);

            var firstUnloaded = false;
            RoutedEventHandler onUnloaded = (_, _) => firstUnloaded = true;
            first.Unloaded += onUnloaded;
            host.Children.Remove(first);
            window.UpdateLayout();
            var dispatcherFrame = new DispatcherFrame();
            window.Dispatcher.BeginInvoke(
                DispatcherPriority.ApplicationIdle,
                new Action(() => dispatcherFrame.Continue = false));
            Dispatcher.PushFrame(dispatcherFrame);
            first.Unloaded -= onUnloaded;
            Assert.IsTrue(firstUnloaded, "Removing the FluentTitleBar did not raise Unloaded.");
            Assert.IsFalse(first.IsLoaded, "The removed FluentTitleBar stayed loaded.");

            var recreated = CreateControl();
            host.Children.Add(recreated);
            window.UpdateLayout();
            AssertTemplateRoot(recreated);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Creates a fixed-size control so its template root receives visible layout bounds.</summary>
    private static FluentTitleBar CreateControl() => new()
    {
        Width = 240,
        Height = 48
    };

    /// <summary>Applies the assembly template and verifies its named Grid is visible and sized.</summary>
    private static void AssertTemplateRoot(FluentTitleBar control)
    {
        control.ApplyTemplate();
        Assert.IsNotNull(control.Template, "The assembly theme did not provide a ControlTemplate.");

        var root = control.Template!.FindName("PART_Root", control) as FrameworkElement;
        Assert.IsNotNull(root, "The default ControlTemplate did not create its Grid root.");
        Assert.IsTrue(root!.IsVisible, "The template Grid is not visible in the shown window.");
        Assert.IsTrue(root.ActualWidth > 0, "The template Grid has no rendered width.");
        Assert.IsTrue(root.ActualHeight > 0, "The template Grid has no rendered height.");
    }
}
