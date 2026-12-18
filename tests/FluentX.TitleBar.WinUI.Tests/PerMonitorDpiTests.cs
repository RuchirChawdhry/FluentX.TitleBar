using System.Runtime.InteropServices;

using FluentX.TitleBar.WinUI.Controls;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using WinRT.Interop;

namespace FluentX.TitleBar.WinUI.Tests;

/// <summary>Verifies WinUI's stock title bar follows real per-monitor DPI changes.</summary>
[TestClass]
public sealed class PerMonitorDpiTests
{
    private const int EffectiveDpi = 0;
    private const uint NoSize = 0x0001;
    private const uint NoZOrder = 0x0004;
    private const uint NoActivate = 0x0010;

    /// <summary>Enumerates each native display monitor for its effective DPI.</summary>
    [DllImport("user32.dll", EntryPoint = "EnumDisplayMonitors")]
    private static extern bool EnumerateDisplayMonitors(nint deviceContext, nint clipRectangle, MonitorEnumerator callback, nint data);

    /// <summary>Reads the effective DPI associated with a display monitor.</summary>
    [DllImport("shcore.dll", EntryPoint = "GetDpiForMonitor")]
    private static extern int GetDpiForMonitor(nint monitor, int dpiType, out uint dpiX, out uint dpiY);

    /// <summary>Reads the DPI currently assigned to a native window.</summary>
    [DllImport("user32.dll", EntryPoint = "GetDpiForWindow")]
    private static extern uint GetDpiForWindow(nint window);

    /// <summary>Moves a native window across monitors without changing its size or activation.</summary>
    [DllImport("user32.dll", EntryPoint = "SetWindowPos")]
    private static extern bool SetWindowPosition(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);

    /// <summary>Moves an attached WinUI title bar across distinct DPI scales and checks native layout.</summary>
    [UITestMethod]
    public async Task NativeTitleBarLayoutTracksTwoDpiScales()
    {
        var monitors = FindDpiMonitors();
        var source = monitors.FirstOrDefault();
        if (source is null)
        {
            Assert.Inconclusive("A display monitor is required for this check.");
            return;
        }

        var destination = monitors.FirstOrDefault(monitor => monitor.Dpi != source.Dpi);
        if (destination is null)
        {
            Assert.Inconclusive("A second monitor with a different effective DPI is required for this check.");
            return;
        }

        var titleBar = new FluentTitleBar();
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(titleBar, 0);
        root.Children.Add(titleBar);
        var content = new Border { MinHeight = 100, VerticalAlignment = VerticalAlignment.Stretch };
        Grid.SetRow(content, 1);
        root.Children.Add(content);
        var window = new Window { Content = root };
        window.Activate();
        await WaitForLoadedAsync(titleBar);

        try
        {
            var handle = WindowNative.GetWindowHandle(window);
            MoveWindowToMonitor(handle, source!);
            if (GetDpiForWindow(handle) != source!.Dpi)
            {
                Assert.Inconclusive("The WinUI test process is not per-monitor DPI aware on the source display.");
            }

            Assert.IsTrue(titleBar.Attach(window), "Title bar attachment did not succeed.");
            await WaitUntilAsync(
                () => Math.Abs(titleBar.XamlRoot.RasterizationScale - source.Dpi / 96d) < 0.01,
                "The WinUI window did not enter the source monitor DPI context.");
            Assert.AreEqual(48d, titleBar.ActualHeight, 0.5, "The attached title bar is not 48 DIPs tall on the source monitor.");

            MoveWindowToMonitor(handle, destination!);
            if (GetDpiForWindow(handle) != destination!.Dpi)
            {
                Assert.Inconclusive("The WinUI window did not enter the destination monitor DPI context.");
            }

            await WaitUntilAsync(
                () => Math.Abs(titleBar.XamlRoot.RasterizationScale - destination.Dpi / 96d) < 0.01,
                "The native XamlRoot did not update its destination monitor scale.");
            root.UpdateLayout();
            Assert.AreEqual(48d, titleBar.ActualHeight, 0.5, "The attached title bar changed DIP height on the destination monitor.");

            MoveWindowToMonitor(handle, source);
            await WaitUntilAsync(
                () => Math.Abs(titleBar.XamlRoot.RasterizationScale - source.Dpi / 96d) < 0.01,
                "The native XamlRoot did not restore its source monitor scale.");
        }
        finally
        {
            titleBar.Detach();
            if (window.Visible)
            {
                window.Close();
            }
        }
    }

    /// <summary>Collects monitor bounds and effective DPI values from the Windows display system.</summary>
    private static List<DpiMonitor> FindDpiMonitors()
    {
        var monitors = new List<DpiMonitor>();
        MonitorEnumerator callback = (nint monitor, nint deviceContext, ref NativeRectangle bounds, nint data) =>
        {
            if (GetDpiForMonitor(monitor, EffectiveDpi, out var dpiX, out _) == 0 && dpiX > 0)
            {
                monitors.Add(new DpiMonitor(dpiX, bounds));
            }

            return true;
        };
        Assert.IsTrue(EnumerateDisplayMonitors(0, 0, callback, 0), "Windows could not enumerate display monitors.");
        return monitors;
    }

    /// <summary>Moves the window to a monitor without interfering with the user's foreground state.</summary>
    private static void MoveWindowToMonitor(nint window, DpiMonitor monitor)
    {
        Assert.IsTrue(
            SetWindowPosition(
                window,
                0,
                monitor.Bounds.Left + 64,
                monitor.Bounds.Top + 64,
                0,
                0,
                NoSize | NoZOrder | NoActivate),
            "Windows could not move the title bar window to the requested monitor.");
    }

    /// <summary>Waits for a XAML-owned DPI value to change without blocking its dispatcher.</summary>
    private static async Task WaitUntilAsync(Func<bool> condition, string failureMessage)
    {
        var deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(10);
        while (!condition())
        {
            Assert.IsTrue(DateTimeOffset.UtcNow < deadline, failureMessage);
            await Task.Delay(50);
        }
    }

    /// <summary>Waits until a visual element joins the activated test window.</summary>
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

    /// <summary>Receives a display monitor rectangle during native enumeration.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate bool MonitorEnumerator(nint monitor, nint deviceContext, ref NativeRectangle bounds, nint data);

    /// <summary>Receives native monitor bounds from EnumDisplayMonitors.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangle
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    /// <summary>Stores the effective DPI and physical bounds for one display.</summary>
    private sealed record DpiMonitor(uint Dpi, NativeRectangle Bounds);
}
