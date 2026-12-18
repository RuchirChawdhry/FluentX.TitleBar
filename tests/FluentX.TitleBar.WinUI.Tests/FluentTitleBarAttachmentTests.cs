using FlaUI.UIA3;

using FluentX.TitleBar.WinUI.Controls;

using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
    private static HostWindow CreateHostWindow()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var titleBar = new FluentTitleBar();
        var content = new Border { MinHeight = 100 };
        Grid.SetRow(titleBar, 0);
        Grid.SetRow(content, 1);
        root.Children.Add(titleBar);
        root.Children.Add(content);

        var window = new Window { Content = root };
        return new HostWindow(window, root, titleBar, content);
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

    /// <summary>Asserts the system exposes exactly one minimize, maximize or restore, and close button.</summary>
    private static async Task AssertSingleCaptionGroupAsync(nint windowHandle, string maximizeButtonName)
    {
        var counts = await Task.Run(() =>
        {
            using var automation = new UIA3Automation();
            var window = automation.FromHandle(windowHandle);
            return new CaptionButtonCounts(
                window.FindAllDescendants(condition => condition.ByName("Minimize")).Length,
                window.FindAllDescendants(condition => condition.ByName(maximizeButtonName)).Length,
                window.FindAllDescendants(condition => condition.ByName("Close")).Length);
        });

        Assert.AreEqual(1, counts.Minimize, "The native caption group must expose one minimize button.");
        Assert.AreEqual(1, counts.MaximizeOrRestore, $"The native caption group must expose one {maximizeButtonName} button.");
        Assert.AreEqual(1, counts.Close, "The native caption group must expose one close button.");
    }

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

    /// <summary>Stores the UI Automation count for the three native caption buttons.</summary>
    private sealed record CaptionButtonCounts(int Minimize, int MaximizeOrRestore, int Close);
}
