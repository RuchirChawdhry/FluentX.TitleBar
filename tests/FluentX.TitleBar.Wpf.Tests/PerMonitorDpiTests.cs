using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

using FluentX.TitleBar.Wpf.Controls;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FluentX.TitleBar.Wpf.Tests;

/// <summary>Verifies WPF caption layout follows real per-monitor DPI changes.</summary>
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

    /// <summary>Moves an attached title bar between distinct DPI monitors and checks its layout metrics.</summary>
    [STATestMethod]
    public void CaptionButtonReservationTracksTwoDpiScales()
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

        var titleBar = new FluentTitleBar { Height = 48 };
        var window = new Window
        {
            Content = titleBar,
            Width = 440,
            Height = 300,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        window.Show();

        try
        {
            MoveWindowToMonitor(window, source!);
            var handle = new WindowInteropHelper(window).Handle;
            if (GetDpiForWindow(handle) != source!.Dpi)
            {
                Assert.Inconclusive("The WPF test process is not per-monitor DPI aware on the source display.");
            }

            Assert.IsTrue(titleBar.Attach(window), "WindowChrome attachment did not succeed.");
            var root = titleBar.Template!.FindName("PART_Root", titleBar) as Grid;
            Assert.IsNotNull(root, "The title bar template did not provide its layout root.");
            var originalMargin = new Thickness(0);
            var expectedSourceInset = originalMargin.Right + SystemParameters.WindowCaptionButtonWidth * 3;
            Assert.AreEqual(expectedSourceInset, root!.Margin.Right, "The source monitor caption inset is incorrect.");

            MoveWindowToMonitor(window, destination!);
            if (GetDpiForWindow(handle) != destination!.Dpi)
            {
                Assert.Inconclusive("The WPF window did not enter the destination monitor DPI context.");
            }

            var destinationScale = destination.Dpi / 96d;
            Assert.AreEqual(
                destinationScale,
                VisualTreeHelper.GetDpi(titleBar).DpiScaleX,
                0.01,
                "WPF did not apply the destination monitor DPI scale.");
            window.UpdateLayout();
            Assert.AreEqual(
                originalMargin.Right + SystemParameters.WindowCaptionButtonWidth * 3,
                root.Margin.Right,
                "The caption-button reservation did not refresh after the DPI change.");

            MoveWindowToMonitor(window, source!);
            Assert.AreEqual(source.Dpi, GetDpiForWindow(handle), "The WPF window did not return to the source monitor DPI.");
            Assert.AreEqual(
                source.Dpi / 96d,
                VisualTreeHelper.GetDpi(titleBar).DpiScaleX,
                0.01,
                "WPF did not restore the source monitor DPI scale.");
        }
        finally
        {
            if (window.IsVisible)
            {
                window.Close();
            }

            titleBar.Detach();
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

    /// <summary>Moves the window to a monitor and allows WPF to process its DPI notification.</summary>
    private static void MoveWindowToMonitor(Window window, DpiMonitor monitor)
    {
        var handle = new WindowInteropHelper(window).Handle;
        Assert.IsTrue(
            SetWindowPosition(
                handle,
                0,
                monitor.Bounds.Left + 64,
                monitor.Bounds.Top + 64,
                0,
                0,
                NoSize | NoZOrder | NoActivate),
            "Windows could not move the title bar window to the requested monitor.");
        window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        window.UpdateLayout();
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
