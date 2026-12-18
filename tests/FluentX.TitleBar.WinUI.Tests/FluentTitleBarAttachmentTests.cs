using System.Runtime.InteropServices;

using FlaUI.UIA3;

using FluentX.TitleBar.WinUI.Controls;

using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Windows.Foundation;
using WinRT.Interop;
using NativeTitleBar = Microsoft.UI.Xaml.Controls.TitleBar;

namespace FluentX.TitleBar.WinUI.Tests;

/// <summary>Verifies native title bar attachment, fallback, and host conflict checks.</summary>
[TestClass]
public sealed class FluentTitleBarAttachmentTests
{
    private static readonly TimeSpan StateTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Attaches one native caption group and checks tall layout in normal and maximized states.</summary>
    [UITestMethod]
    public async Task AttachUsesNativeTallChromeWithoutOverlappingContent()
    {
        var host = CreateHostWindow();
        host.Window.Activate();

        try
        {
            await WaitForLoadedAsync(host.TitleBar);
            Assert.IsTrue(host.TitleBar.Attach(host.Window), "Title bar customization should be supported on the test runner.");
            Assert.IsTrue(host.Window.ExtendsContentIntoTitleBar, "Attachment did not enable title bar extension.");
            Assert.AreEqual(
                TitleBarHeightOption.Tall,
                host.Window.AppWindow.TitleBar.PreferredHeightOption,
                "The native title bar did not select the tall height.");

            host.Root.UpdateLayout();
            var nativeTitleBar = FindNativeTitleBar(host.TitleBar);
            Assert.IsNotNull(nativeTitleBar, "The FluentTitleBar template did not provide its native title bar.");
            await WaitForLoadedAsync(nativeTitleBar!);

            var windowHandle = WindowNative.GetWindowHandle(host.Window);
            AssertTallLayoutAndNoOverlap(host.Root, host.TitleBar, nativeTitleBar!, host.Content);
            await AssertSingleCaptionGroupAsync(windowHandle, "Maximize");

            var presenter = host.Window.AppWindow.Presenter as OverlappedPresenter;
            Assert.IsNotNull(presenter, "The standard host window did not use an overlapped presenter.");
            Assert.AreEqual(
                OverlappedPresenterState.Restored,
                presenter!.State,
                "The attached test window did not begin in its normal state.");
            presenter.Maximize();
            await WaitUntilAsync(
                () => presenter.State == OverlappedPresenterState.Maximized,
                "The attached window did not maximize.");
            host.Root.UpdateLayout();
            AssertTallLayoutAndNoOverlap(host.Root, host.TitleBar, nativeTitleBar!, host.Content);
            await AssertSingleCaptionGroupAsync(windowHandle, "Restore");

            presenter.Restore();
            await WaitUntilAsync(
                () => presenter.State == OverlappedPresenterState.Restored,
                "The attached window did not restore to normal state.");
        }
        finally
        {
            host.Window.Close();
        }
    }

    /// <summary>Verifies idempotent attachment, restored settings, and ownership after host closure.</summary>
    [UITestMethod]
    public async Task AttachAndDetachAreIdempotentAndAllowWindowReuse()
    {
        var first = CreateHostWindow();
        var independent = CreateHostWindow();
        HostWindow? secondOwner = null;
        HostWindow? afterClose = null;
        first.Window.Activate();
        independent.Window.Activate();
        await WaitForLoadedAsync(first.TitleBar);
        await WaitForLoadedAsync(independent.TitleBar);
        var originalHeight = first.Window.AppWindow.TitleBar.PreferredHeightOption;

        try
        {
            Assert.IsTrue(first.TitleBar.Attach(first.Window), "First attachment failed.");
            Assert.IsTrue(first.TitleBar.Attach(first.Window), "Repeated attachment to the same window was not idempotent.");
            Assert.IsTrue(independent.TitleBar.Attach(independent.Window), "Independent window attachment failed.");
            Assert.ThrowsExactly<InvalidOperationException>(
                () => first.TitleBar.Attach(independent.Window),
                "A title bar attached to one live window must reject another owner.");

            first.TitleBar.Detach();
            first.TitleBar.Detach();
            Assert.IsFalse(first.Window.ExtendsContentIntoTitleBar, "Detach did not restore the original title bar extension state.");
            Assert.AreEqual(
                originalHeight,
                first.Window.AppWindow.TitleBar.PreferredHeightOption,
                "Detach did not restore the original native title bar height.");
            Assert.IsTrue(
                independent.Window.ExtendsContentIntoTitleBar,
                "Detaching one title bar changed the independent window.");

            first.Root.Children.Remove(first.TitleBar);
            secondOwner = CreateHostWindow(first.TitleBar);
            secondOwner.Window.Activate();
            await WaitForLoadedAsync(secondOwner.TitleBar);
            Assert.IsTrue(
                secondOwner.TitleBar.Attach(secondOwner.Window),
                "The control could not attach to another window after detach.");
            secondOwner.TitleBar.Detach();
            secondOwner.Root.Children.Remove(secondOwner.TitleBar);
            first.Root.Children.Add(first.TitleBar);

            Assert.IsTrue(first.TitleBar.Attach(first.Window), "The control could not reattach after explicit detach.");
            var unloaded = WaitForUnloadedAsync(first.TitleBar);
            first.Window.Close();
            await unloaded;
            first.Root.Children.Remove(first.TitleBar);

            afterClose = CreateHostWindow(first.TitleBar);
            afterClose.Window.Activate();
            await WaitForLoadedAsync(afterClose.TitleBar);
            Assert.IsTrue(afterClose.TitleBar.Attach(afterClose.Window), "The closed window retained title bar ownership.");
            afterClose.Window.Close();
            await WaitForUnloadedAsync(afterClose.TitleBar);
            afterClose.TitleBar.Detach();
        }
        finally
        {
            first.TitleBar.Detach();
            independent.TitleBar.Detach();
            secondOwner?.TitleBar.Detach();
            afterClose?.TitleBar.Detach();
            CloseWindow(first.Window);
            CloseWindow(independent.Window);
            if (secondOwner is not null)
            {
                CloseWindow(secondOwner.Window);
            }

            if (afterClose is not null)
            {
                CloseWindow(afterClose.Window);
            }
        }
    }

    /// <summary>Verifies a part-free replacement template releases its window attachment.</summary>
    [UITestMethod]
    public async Task ReplacingTemplateDetachesThePreviousWindow()
    {
        var host = CreateHostWindow();
        host.Window.Activate();
        await WaitForLoadedAsync(host.TitleBar);
        var originalHeight = host.Window.AppWindow.TitleBar.PreferredHeightOption;

        try
        {
            Assert.IsTrue(host.TitleBar.Attach(host.Window), "Initial attachment failed.");
            host.TitleBar.Template = (ControlTemplate)XamlReader.Load(
                "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Control'><Grid /></ControlTemplate>");
            host.Root.UpdateLayout();

            Assert.IsFalse(host.Window.ExtendsContentIntoTitleBar, "Template replacement retained native title bar extension.");
            Assert.AreEqual(
                originalHeight,
                host.Window.AppWindow.TitleBar.PreferredHeightOption,
                "Template replacement retained the old native title bar height.");

            host.TitleBar.ClearValue(Control.TemplateProperty);
            host.Root.UpdateLayout();
            Assert.IsTrue(host.TitleBar.Attach(host.Window), "The replacement template could not attach again.");
        }
        finally
        {
            host.TitleBar.Detach();
            CloseWindow(host.Window);
        }
    }

    /// <summary>Leaves the standard system title bar intact when customization is unavailable.</summary>
    [UITestMethod]
    public async Task AttachLeavesNativeChromeWhenCustomizationIsUnsupported()
    {
        var host = CreateHostWindow();
        host.Window.Activate();

        try
        {
            await WaitForLoadedAsync(host.TitleBar);
            var titleBar = host.Window.AppWindow.TitleBar;
            var originalHeightOption = titleBar.PreferredHeightOption;

            Assert.IsFalse(host.TitleBar.Attach(host.Window, customizationSupported: false));
            Assert.IsFalse(host.Window.ExtendsContentIntoTitleBar, "Unsupported attachment changed the host window.");
            Assert.IsFalse(titleBar.ExtendsContentIntoTitleBar, "Unsupported attachment hid the native title bar.");
            Assert.AreEqual(originalHeightOption, titleBar.PreferredHeightOption, "Unsupported attachment changed title bar height.");
        }
        finally
        {
            if (host.TitleBar.IsLoaded)
            {
                var unloaded = WaitForUnloadedAsync(host.TitleBar);
                host.Root.Children.Remove(host.TitleBar);
                await unloaded;
            }

            host.Window.Close();
        }
    }

    /// <summary>Rejects a window already using custom chrome before attachment changes title bar state.</summary>
    [UITestMethod]
    public async Task AttachRejectsAWindowWithExistingCustomChrome()
    {
        var host = CreateHostWindow();
        host.Window.ExtendsContentIntoTitleBar = true;
        host.Window.Activate();

        try
        {
            await WaitForLoadedAsync(host.TitleBar);
            host.Window.SetTitleBar(host.TitleBar);
            var titleBar = host.Window.AppWindow.TitleBar;
            var originalHeightOption = titleBar.PreferredHeightOption;

            Assert.ThrowsExactly<InvalidOperationException>(() => host.TitleBar.Attach(host.Window, customizationSupported: true));
            Assert.IsTrue(host.Window.ExtendsContentIntoTitleBar, "Conflict rejection changed the host window extension state.");
            Assert.AreEqual(originalHeightOption, titleBar.PreferredHeightOption, "Conflict rejection changed title bar height.");
        }
        finally
        {
            host.Window.Close();
        }
    }

    /// <summary>Creates a standard two-row host with the title bar above its content.</summary>
    private static HostWindow CreateHostWindow(FluentTitleBar? existingTitleBar = null)
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var titleBar = existingTitleBar ?? new FluentTitleBar();
        var content = new Border { MinHeight = 100 };
        Grid.SetRow(titleBar, 0);
        Grid.SetRow(content, 1);
        root.Children.Add(titleBar);
        root.Children.Add(content);

        var window = new Window { Content = root };
        return new HostWindow(window, root, titleBar, content);
    }

    /// <summary>Closes a live window and tolerates its already-closed WinUI object.</summary>
    private static void CloseWindow(Window window)
    {
        try
        {
            window.Close();
        }
        catch (COMException exception) when (exception.Message.Contains("already been closed", StringComparison.Ordinal))
        {
        }
    }

    /// <summary>Checks that the stock template is 48 DIP tall and content begins below it.</summary>
    private static void AssertTallLayoutAndNoOverlap(
        Grid root,
        FluentTitleBar titleBar,
        NativeTitleBar nativeTitleBar,
        FrameworkElement content)
    {
        root.UpdateLayout();
        Assert.AreEqual(48d, titleBar.ActualHeight, 0.5, "The FluentTitleBar is not 48 DIP tall.");
        Assert.AreEqual(48d, nativeTitleBar.ActualHeight, 0.5, "The native TitleBar is not 48 DIP tall.");

        var titleBarTop = titleBar.TransformToVisual(root).TransformPoint(new Point(0, 0)).Y;
        var contentTop = content.TransformToVisual(root).TransformPoint(new Point(0, 0)).Y;
        Assert.IsTrue(
            contentTop >= titleBarTop + titleBar.ActualHeight - 0.5,
            $"Content overlaps the title bar: title bottom={titleBarTop + titleBar.ActualHeight}, content top={contentTop}.");
    }

    /// <summary>Asserts each native caption button has exactly one visible UI Automation element.</summary>
    private static async Task AssertSingleCaptionGroupAsync(nint windowHandle, string maximizeButtonName)
    {
        var counts = await Task.Run(() =>
        {
            using var automation = new UIA3Automation();
            var window = automation.FromHandle(windowHandle);
            return new CaptionButtonCounts(
                FindCaptionButtons(window, "Minimize"),
                FindCaptionButtons(window, maximizeButtonName),
                FindCaptionButtons(window, "Close"));
        });

        Assert.AreEqual(1, counts.Minimize.VisibleCount, $"The native caption group must expose one visible minimize button. UIA matches:{Environment.NewLine}{counts.Minimize.Details}");
        Assert.AreEqual(1, counts.MaximizeOrRestore.VisibleCount, $"The native caption group must expose one visible {maximizeButtonName} button. UIA matches:{Environment.NewLine}{counts.MaximizeOrRestore.Details}");
        Assert.AreEqual(1, counts.Close.VisibleCount, $"The native caption group must expose one visible close button. UIA matches:{Environment.NewLine}{counts.Close.Details}");
    }

    /// <summary>Counts visible caption matches while retaining hidden UIA entries for diagnostics.</summary>
    private static CaptionButtonMatches FindCaptionButtons(
        FlaUI.Core.AutomationElements.AutomationElement window,
        string buttonName)
    {
        var matches = window.FindAllDescendants(condition => condition.ByName(buttonName));
        var visibleCount = matches.Count(element =>
        {
            var bounds = element.Properties.BoundingRectangle.ValueOrDefault;
            return !element.Properties.IsOffscreen.ValueOrDefault && bounds.Width > 0 && bounds.Height > 0;
        });

        return new CaptionButtonMatches(visibleCount, string.Join(Environment.NewLine, Describe(matches)));
    }

    /// <summary>Formats matching UI Automation elements to diagnose duplicate caption names.</summary>
    private static string[] Describe(FlaUI.Core.AutomationElements.AutomationElement[] elements) => elements
        .Select(element =>
            $"{element.Name} | {element.Properties.ControlType.ValueOrDefault} | {element.Properties.ClassName.ValueOrDefault} | offscreen={element.Properties.IsOffscreen.ValueOrDefault} | bounds={element.Properties.BoundingRectangle.ValueOrDefault}")
        .ToArray();

    /// <summary>Waits for a visual element to join the shown host window.</summary>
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
                await loaded.Task.WaitAsync(StateTimeout);
            }
        }
        finally
        {
            element.Loaded -= onLoaded;
        }
    }

    /// <summary>Waits until the fallback title bar leaves its standard host window.</summary>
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
                await unloaded.Task.WaitAsync(StateTimeout);
            }
        }
        finally
        {
            element.Unloaded -= onUnloaded;
        }
    }

    /// <summary>Waits for a native presenter transition without blocking the XAML dispatcher.</summary>
    private static async Task WaitUntilAsync(Func<bool> condition, string failureMessage)
    {
        var deadline = DateTimeOffset.UtcNow + StateTimeout;
        while (!condition())
        {
            Assert.IsTrue(DateTimeOffset.UtcNow < deadline, failureMessage);
            await Task.Delay(50);
        }
    }

    /// <summary>Finds the Microsoft TitleBar owned by the FluentTitleBar control template.</summary>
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

    /// <summary>Stores references to the isolated native title bar test window and its visual rows.</summary>
    private sealed record HostWindow(Window Window, Grid Root, FluentTitleBar TitleBar, Border Content);

    /// <summary>Stores visible caption matches and full UI Automation diagnostics.</summary>
    private sealed record CaptionButtonMatches(int VisibleCount, string Details);

    /// <summary>Stores the three native caption button UI Automation matches.</summary>
    private sealed record CaptionButtonCounts(
        CaptionButtonMatches Minimize,
        CaptionButtonMatches MaximizeOrRestore,
        CaptionButtonMatches Close);
}
