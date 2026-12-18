using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Shell;

using FluentX.TitleBar.Wpf.Controls;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FluentX.TitleBar.Wpf.Tests;

/// <summary>Checks that WPF attachment keeps system caption and resize behavior.</summary>
[TestClass]
public sealed class FluentTitleBarAttachmentTests
{
    private const uint HitTestMessage = 0x0084;
    private const int HitTestCaption = 2;
    private const int HitTestLeft = 10;
    private const int HitTestRight = 11;
    private const int HitTestTop = 12;
    private const int HitTestTopLeft = 13;
    private const int HitTestTopRight = 14;
    private const int HitTestBottom = 15;
    private const int HitTestBottomLeft = 16;
    private const int HitTestBottomRight = 17;
    private const int WindowStyleIndex = -16;
    private const long MaximizeBoxStyle = 0x00010000;

    /// <summary>Asks the native window manager to classify a screen point.</summary>
    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendWindowMessage(nint window, uint message, nint wParam, nint lParam);

    /// <summary>Reads the native window rectangle used for resize hit testing.</summary>
    [DllImport("user32.dll", EntryPoint = "GetWindowRect")]
    private static extern bool GetWindowRectangle(nint window, out NativeRectangleBuffer rectangle);

    /// <summary>Reads native style bits to compare maximize-button availability.</summary>
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowStyle(nint window, int index);

    /// <summary>Verifies one interactive child invocation and a native draggable caption region.</summary>
    [STATestMethod]
    public void InteractiveButtonInvokesOnceAndBlankCaptionRemainsDraggable()
    {
        var clickCount = 0;
        var button = new Button
        {
            Content = "Action",
            Width = 90,
            Height = 32
        };
        button.Click += (_, _) => clickCount++;
        var titleBar = new FluentTitleBar { Content = button, Height = 48 };
        var window = CreateHost(titleBar, ResizeMode.CanResize, 140, 120);
        window.Show();
        window.UpdateLayout();

        try
        {
            Assert.IsTrue(titleBar.Attach(window), "WindowChrome attachment did not succeed.");
            var chrome = WindowChrome.GetWindowChrome(window);
            Assert.IsNotNull(chrome, "The host window has no WindowChrome instance.");
            Assert.AreEqual(48d, chrome!.CaptionHeight, "The native caption region is not 48 DIPs tall.");
            Assert.AreEqual(
                SystemParameters.WindowResizeBorderThickness,
                chrome.ResizeBorderThickness,
                "The native resize border did not use the current WPF system metric.");
            Assert.IsTrue(chrome.UseAeroCaptionButtons, "Native caption buttons were disabled.");
            Assert.AreEqual(new Thickness(-1), chrome.GlassFrameThickness, "The native caption button frame was hidden.");
            var root = titleBar.Template!.FindName("PART_Root", titleBar) as Grid;
            Assert.IsNotNull(root, "The title bar template did not expose its layout root.");
            Assert.AreEqual(
                SystemParameters.WindowCaptionButtonWidth * 3,
                root!.Margin.Right,
                "The title bar did not reserve native caption button space.");
            Assert.IsTrue(
                WindowChrome.GetIsHitTestVisibleInChrome(button),
                "The interactive title bar child is not hit-testable in native chrome.");

            var peer = UIElementAutomationPeer.CreatePeerForElement(button);
            var invoke = peer?.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
            Assert.IsNotNull(invoke, "The action button did not expose its standard invoke pattern.");
            invoke!.Invoke();
            Assert.AreEqual(1, clickCount, "One native button invocation did not raise exactly one click.");

            var blankCaptionPoint = titleBar.PointToScreen(new Point(titleBar.ActualWidth / 2, titleBar.ActualHeight / 2));
            Assert.AreEqual(
                HitTestCaption,
                HitTest(window, blankCaptionPoint),
                "Blank title bar space was not classified as a draggable native caption.");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Compares attached resize edges, maximized bounds, and no-resize styles with stock WPF.</summary>
    [STATestMethod]
    public void AttachedChromeMatchesStockResizeAndMaximizeBehavior()
    {
        var stock = CreateHost(null, ResizeMode.CanResize, 120, 120);
        var attachedBar = new FluentTitleBar { Height = 48 };
        var attached = CreateHost(attachedBar, ResizeMode.CanResize, 620, 120);
        stock.Show();
        attached.Show();
        stock.UpdateLayout();
        attached.UpdateLayout();

        try
        {
            Assert.IsTrue(attachedBar.Attach(attached), "WindowChrome attachment did not succeed.");
            CompareResizeEdges(stock, attached);

            stock.WindowState = WindowState.Maximized;
            attached.WindowState = WindowState.Maximized;
            stock.UpdateLayout();
            attached.UpdateLayout();
            Assert.AreEqual(
                GetWindowRectangle(stock),
                GetWindowRectangle(attached),
                "Attached chrome changed the stock maximized bounds or taskbar work area.");

            stock.WindowState = WindowState.Normal;
            attached.WindowState = WindowState.Normal;
            stock.ResizeMode = ResizeMode.NoResize;
            attached.ResizeMode = ResizeMode.NoResize;
            stock.UpdateLayout();
            attached.UpdateLayout();
            var stockStyle = GetWindowStyle(new WindowInteropHelper(stock).Handle, WindowStyleIndex).ToInt64();
            var attachedStyle = GetWindowStyle(new WindowInteropHelper(attached).Handle, WindowStyleIndex).ToInt64();
            Assert.AreEqual(
                0L,
                stockStyle & MaximizeBoxStyle,
                "The stock NoResize window unexpectedly exposes an enabled maximize button.");
            Assert.AreEqual(
                stockStyle & MaximizeBoxStyle,
                attachedStyle & MaximizeBoxStyle,
                "Attached chrome changed the stock NoResize maximize-button state.");
        }
        finally
        {
            stock.Close();
            attached.Close();
        }
    }

    /// <summary>Creates matching host geometry for a stock or attached title bar.</summary>
    private static Window CreateHost(FluentTitleBar? titleBar, ResizeMode resizeMode, double left, double top)
    {
        var content = new Grid();
        content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
        content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        if (titleBar is not null)
        {
            Grid.SetRow(titleBar, 0);
            content.Children.Add(titleBar);
        }

        var window = new Window
        {
            Content = content,
            Left = left,
            Top = top,
            Width = 440,
            Height = 300,
            ResizeMode = resizeMode,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        return window;
    }

    /// <summary>Compares all eight native resize hit-test directions against a stock window.</summary>
    private static void CompareResizeEdges(Window stock, Window attached)
    {
        var stockRect = GetWindowRectangle(stock);
        var attachedRect = GetWindowRectangle(attached);
        var checks = new (string Name, int Expected, Point Stock, Point Attached)[]
        {
            ("top", HitTestTop, new(stockRect.Left + stockRect.Width / 2, stockRect.Top + 1), new(attachedRect.Left + attachedRect.Width / 2, attachedRect.Top + 1)),
            ("top-left", HitTestTopLeft, new(stockRect.Left + 1, stockRect.Top + 1), new(attachedRect.Left + 1, attachedRect.Top + 1)),
            ("top-right", HitTestTopRight, new(stockRect.Right - 1, stockRect.Top + 1), new(attachedRect.Right - 1, attachedRect.Top + 1)),
            ("left", HitTestLeft, new(stockRect.Left + 1, stockRect.Top + stockRect.Height / 2), new(attachedRect.Left + 1, attachedRect.Top + attachedRect.Height / 2)),
            ("right", HitTestRight, new(stockRect.Right - 1, stockRect.Top + stockRect.Height / 2), new(attachedRect.Right - 1, attachedRect.Top + attachedRect.Height / 2)),
            ("bottom", HitTestBottom, new(stockRect.Left + stockRect.Width / 2, stockRect.Bottom - 1), new(attachedRect.Left + attachedRect.Width / 2, attachedRect.Bottom - 1)),
            ("bottom-left", HitTestBottomLeft, new(stockRect.Left + 1, stockRect.Bottom - 1), new(attachedRect.Left + 1, attachedRect.Bottom - 1)),
            ("bottom-right", HitTestBottomRight, new(stockRect.Right - 1, stockRect.Bottom - 1), new(attachedRect.Right - 1, attachedRect.Bottom - 1))
        };

        foreach (var check in checks)
        {
            var stockResult = HitTest(stock, check.Stock);
            var attachedResult = HitTest(attached, check.Attached);
            Assert.AreEqual(check.Expected, stockResult, $"Stock WPF {check.Name} edge returned the wrong hit-test code.");
            Assert.AreEqual(stockResult, attachedResult, $"Attached WPF {check.Name} resize behavior differs from stock.");
        }
    }

    /// <summary>Gets the native hit-test code for a screen point inside a WPF window.</summary>
    private static int HitTest(Window window, Point screenPoint)
    {
        var packedPoint = unchecked((int)(((int)screenPoint.Y << 16) | ((int)screenPoint.X & 0xFFFF)));
        return unchecked((int)SendWindowMessage(
            new WindowInteropHelper(window).Handle,
            HitTestMessage,
            0,
            new nint(packedPoint)));
    }

    /// <summary>Reads native screen bounds and fails with the window handle when unavailable.</summary>
    private static NativeRectangle GetWindowRectangle(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        Assert.IsTrue(GetWindowRectangle(handle, out var rectangle), $"Native bounds were unavailable for window {handle}.");
        return new NativeRectangle(rectangle.Left, rectangle.Top, rectangle.Right, rectangle.Bottom);
    }

    /// <summary>Receives native screen bounds from GetWindowRect.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangleBuffer
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    /// <summary>Stores native screen bounds for geometric and maximize comparisons.</summary>
    private readonly record struct NativeRectangle(int Left, int Top, int Right, int Bottom)
    {
        /// <summary>Gets the native rectangle width used to locate its center.</summary>
        public int Width => Right - Left;

        /// <summary>Gets the native rectangle height used to locate its center.</summary>
        public int Height => Bottom - Top;
    }
}
