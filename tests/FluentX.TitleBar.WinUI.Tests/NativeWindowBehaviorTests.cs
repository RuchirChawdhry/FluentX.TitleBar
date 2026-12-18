using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json;

using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FluentX.TitleBar.WinUI.Tests;

/// <summary>Records native window interactions for both gallery baselines.</summary>
[TestClass]
public sealed class NativeWindowBehaviorTests
{
    private static readonly TimeSpan LaunchTimeout = TimeSpan.FromSeconds(30);
    private const int CaptionHeightMetric = 4;
    private const int CaptionButtonWidthMetric = 30;
    private const int CaptionButtonHeightMetric = 31;
    private const int WindowStyleIndex = -16;
    private const long CaptionWindowStyle = 0x00C00000;
    private const int RestoreWindowCommand = 9;
    private const uint OwnerWindowQuery = 4;
    private const uint WindowSystemCommand = 0x0112;
    private const int KeyboardMenuCommand = 0xF100;
    private const int SpaceVirtualKey = 0x20;

    /// <summary>Gets the native caption height used to choose a reliable drag point.</summary>
    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    /// <summary>Gets the native outer bounds used to locate the close caption button.</summary>
    [DllImport("user32.dll", EntryPoint = "GetWindowRect")]
    private static extern bool GetWindowRectangle(nint window, out NativeRectangle rectangle);

    /// <summary>Gets native styles to confirm that the window retains its standard caption.</summary>
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowStyle(nint window, int index);

    /// <summary>Restores the gallery window before showing it.</summary>
    [DllImport("user32.dll", EntryPoint = "ShowWindow")]
    private static extern bool RestoreWindow(nint window, int command);

    /// <summary>Raises the gallery window above other non-topmost windows.</summary>
    [DllImport("user32.dll", EntryPoint = "BringWindowToTop")]
    private static extern bool BringWindowToTop(nint window);

    /// <summary>Requests foreground activation for the gallery window.</summary>
    [DllImport("user32.dll", EntryPoint = "SetForegroundWindow")]
    private static extern bool RequestForegroundWindow(nint window);

    /// <summary>Gets the currently foreground native window.</summary>
    [DllImport("user32.dll", EntryPoint = "GetForegroundWindow")]
    private static extern nint GetForegroundWindow();

    /// <summary>Gets the UI thread that owns a native window.</summary>
    [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    /// <summary>Shares input state briefly to permit foreground activation during the test.</summary>
    [DllImport("user32.dll", EntryPoint = "AttachThreadInput")]
    private static extern bool AttachThreadInput(uint sourceThread, uint targetThread, bool attach);

    /// <summary>Gets the current UI thread identifier.</summary>
    [DllImport("kernel32.dll", EntryPoint = "GetCurrentThreadId")]
    private static extern uint GetCurrentThreadId();

    /// <summary>Finds the visible native system menu owned by the gallery window.</summary>
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowW")]
    private static extern nint FindWindow(string? className, string? windowName);

    /// <summary>Gets the owner of a native popup window.</summary>
    [DllImport("user32.dll", EntryPoint = "GetWindow")]
    private static extern nint GetOwnerWindow(nint window, uint command);

    /// <summary>Checks whether a native popup window is visible.</summary>
    [DllImport("user32.dll", EntryPoint = "IsWindowVisible")]
    private static extern bool IsWindowVisible(nint window);

    /// <summary>Queues the system-menu key command if another app intercepts Alt+Space.</summary>
    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    private static extern bool PostWindowMessage(nint window, uint message, nint wParam, nint lParam);

    /// <summary>Drives both gallery windows and saves screenshots with the Windows build.</summary>
    [TestMethod]
    public async Task StockWindowsKeepNativeCaptionBehavior()
    {
        var outputDirectory = Path.GetFullPath(
            Environment.GetEnvironmentVariable("FLUENTX_BASELINE_RESULTS")
            ?? Path.Combine(Environment.CurrentDirectory, "TestResults", "WindowBaseline"));
        Directory.CreateDirectory(outputDirectory);
        var evidence = new List<GalleryBaselineEvidence>();

        try
        {
            await Task.Run(() =>
            {
                using var automation = new UIA3Automation();
                RunGallery(automation, "WinUI", "FLUENTX_WINUI_GALLERY", outputDirectory, evidence);
                RunGallery(automation, "WPF", "FLUENTX_WPF_GALLERY", outputDirectory, evidence);
            });
        }
        finally
        {
            WriteEvidence(outputDirectory, evidence);
        }
    }

    /// <summary>Launches one stock gallery and records each required native interaction.</summary>
    private static void RunGallery(
        UIA3Automation automation,
        string framework,
        string executableVariable,
        string outputDirectory,
        ICollection<GalleryBaselineEvidence> evidence)
    {
        var result = new GalleryBaselineEvidence(framework);
        evidence.Add(result);
        var executable = Environment.GetEnvironmentVariable(executableVariable);
        Application? application = null;

        try
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(executable), $"{executableVariable} is required.");
            Assert.IsTrue(File.Exists(executable), $"Gallery executable was not found: {executable}");

            application = Application.Launch(executable!);
            var window = application.GetMainWindow(automation, LaunchTimeout);
            Assert.IsNotNull(window, $"{framework} gallery did not create its main window.");
            window!.SetForeground();
            var nativeHandle = new IntPtr(window.Properties.NativeWindowHandle.Value);
            Assert.IsTrue(
                ActivateWindow(nativeHandle),
                $"{framework} gallery did not become the visible foreground window.");
            result.Steps.Add("startup: main window created");
            SaveWindow(outputDirectory, result, "startup");

            var nativeStyle = GetWindowStyle(nativeHandle, WindowStyleIndex).ToInt64();
            Assert.AreEqual(
                CaptionWindowStyle,
                nativeStyle & CaptionWindowStyle,
                $"{framework} gallery does not have the standard native caption style.");
            Assert.IsTrue(GetSystemMetrics(CaptionHeightMetric) > 0,
                $"{framework} native caption height was not available.");
            result.Steps.Add($"native caption: WS_CAPTION retained; style=0x{nativeStyle:X}");

            var windowPattern = window.Patterns.Window.Pattern;
            windowPattern.SetWindowVisualState(WindowVisualState.Normal);
            Assert.IsTrue(
                SpinWait.SpinUntil(
                    () => windowPattern.WindowVisualState.Value == WindowVisualState.Normal,
                    TimeSpan.FromSeconds(5)),
                $"{framework} window did not enter its normal state before the drag check.");

            var windowBounds = window.BoundingRectangle;
            var captionHeight = GetSystemMetrics(CaptionHeightMetric);
            Assert.IsTrue(captionHeight > 0, $"{framework} native caption height was not available.");
            var captionBounds = new Rectangle(
                (int)windowBounds.Left,
                (int)windowBounds.Top,
                (int)windowBounds.Width,
                captionHeight);
            var captionPoint = new Point(
                captionBounds.Left + captionBounds.Width / 2,
                captionBounds.Top + captionBounds.Height / 2);
            result.Steps.Add(
                $"drag geometry: state={windowPattern.WindowVisualState.Value}; window={windowBounds}; caption={captionBounds}; point={captionPoint}");
            Mouse.MoveTo(captionPoint);
            result.Steps.Add("caption hover: pointer reached native caption area");
            SaveWindow(outputDirectory, result, "caption-hover");

            var originalBounds = window.BoundingRectangle;
            Mouse.Drag(captionPoint, 48, 0);
            Assert.IsTrue(
                SpinWait.SpinUntil(() => Math.Abs(window.BoundingRectangle.Left - originalBounds.Left) >= 20, TimeSpan.FromSeconds(5)),
                $"{framework} title bar drag did not move the window.");
            result.Steps.Add("drag: title bar moved the window");
            SaveWindow(outputDirectory, result, "drag");

            windowPattern.SetWindowVisualState(WindowVisualState.Maximized);
            Assert.IsTrue(
                SpinWait.SpinUntil(
                    () => windowPattern.WindowVisualState.Value == WindowVisualState.Maximized,
                    TimeSpan.FromSeconds(5)),
                $"{framework} window did not maximize.");
            result.Steps.Add("maximize: window reached the maximized state");
            SaveWindow(outputDirectory, result, "maximized");

            windowPattern.SetWindowVisualState(WindowVisualState.Normal);
            Assert.IsTrue(
                SpinWait.SpinUntil(
                    () => windowPattern.WindowVisualState.Value == WindowVisualState.Normal,
                    TimeSpan.FromSeconds(5)),
                $"{framework} window did not restore.");
            result.Steps.Add("restore: window returned to the normal state");
            SaveWindow(outputDirectory, result, "restored");

            window.SetForeground();
            Keyboard.TypeSimultaneously(VirtualKeyShort.ALT, VirtualKeyShort.SPACE);
            var systemMenu = Retry.WhileNull(
                () => FindSystemMenu(new IntPtr(window.Properties.NativeWindowHandle.Value)),
                TimeSpan.FromMilliseconds(500)).Result;
            if (systemMenu is null)
            {
                Keyboard.Type(VirtualKeyShort.ESCAPE);
                window.SetForeground();
                Assert.IsTrue(PostWindowMessage(
                    new IntPtr(window.Properties.NativeWindowHandle.Value),
                    WindowSystemCommand,
                    new IntPtr(KeyboardMenuCommand),
                    new IntPtr(SpaceVirtualKey)),
                    $"{framework} native system-menu command could not be posted.");
                systemMenu = Retry.WhileNull(
                    () => FindSystemMenu(new IntPtr(window.Properties.NativeWindowHandle.Value)),
                    TimeSpan.FromSeconds(3)).Result;
                result.Steps.Add("Alt+Space: native system-menu command used after the global shortcut was intercepted");
            }
            else
            {
                result.Steps.Add("Alt+Space: system menu opened from the keyboard shortcut");
            }

            SaveScreen(outputDirectory, result, "alt-space");
            Assert.IsNotNull(systemMenu, $"{framework} Alt+Space did not open the native system menu.");
            Keyboard.Type(VirtualKeyShort.ESCAPE);
            result.Steps.Add("Alt+Space: system menu dismissed");

            var textBox = Retry.WhileNull(
                () => window.FindFirstDescendant(cf => cf.ByAutomationId("BaselineTextBox"))?.AsTextBox(),
                TimeSpan.FromSeconds(10)).Result;
            Assert.IsNotNull(textBox, $"{framework} focusable baseline text box was not found.");
            textBox.Focus();
            Keyboard.Type("Native baseline text");
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
            const string selectedText = "Text selection passed";
            Keyboard.Type(selectedText);
            Assert.IsTrue(
                SpinWait.SpinUntil(() => textBox.Text == selectedText, TimeSpan.FromSeconds(5)),
                $"{framework} text selection did not replace the text. Current value: {textBox.Text}");
            result.Steps.Add("text selection: select-all replaced the focused text");
            SaveWindow(outputDirectory, result, "text-selection");

            Assert.IsTrue(
                GetWindowRectangle(nativeHandle, out var nativeBounds),
                $"{framework} native window bounds were unavailable for the close check.");
            var closeButtonWidth = GetSystemMetrics(CaptionButtonWidthMetric);
            var closeButtonHeight = GetSystemMetrics(CaptionButtonHeightMetric);
            Assert.IsTrue(closeButtonWidth > 0 && closeButtonHeight > 0,
                $"{framework} native caption button dimensions were unavailable.");
            var closePoint = new Point(
                nativeBounds.Right - closeButtonWidth / 2,
                nativeBounds.Top + closeButtonHeight / 2);
            Mouse.Click(closePoint);
            result.Steps.Add($"close: clicked native caption button at {closePoint} using window bounds {nativeBounds}");
            Assert.IsTrue(
                SpinWait.SpinUntil(() => application.HasExited, TimeSpan.FromSeconds(10)),
                $"{framework} native close caption button did not close the gallery.");
            result.Steps.Add("close: native caption button closed the gallery process");
        }
        catch (Exception exception)
        {
            result.Failure = $"{exception.GetType().Name} HRESULT=0x{exception.HResult:X8}: {exception.Message}";
            throw;
        }
        finally
        {
            if (application is { HasExited: false })
            {
                application.Close();
            }

            application?.Dispose();
        }
    }

    /// <summary>Saves the visible gallery screen and records its relative path.</summary>
    private static void SaveWindow(string outputDirectory, GalleryBaselineEvidence evidence, string state)
    {
        var path = Path.Combine(outputDirectory, $"{evidence.Framework}-{state}.png");
        using var capture = Capture.Screen();
        capture.ToFile(path);
        evidence.Screenshots.Add(Path.GetFileName(path));
    }

    /// <summary>Saves the desktop image that shows the native Alt+Space menu.</summary>
    private static void SaveScreen(string outputDirectory, GalleryBaselineEvidence evidence, string state)
    {
        var path = Path.Combine(outputDirectory, $"{evidence.Framework}-{state}.png");
        using var capture = Capture.Screen();
        capture.ToFile(path);
        evidence.Screenshots.Add(Path.GetFileName(path));
    }

    /// <summary>Returns the visible system-menu popup when it belongs to the gallery window.</summary>
    private static nint? FindSystemMenu(nint ownerWindow)
    {
        var menu = FindWindow("#32768", null);
        return menu != 0 && IsWindowVisible(menu) && GetOwnerWindow(menu, OwnerWindowQuery) == ownerWindow
            ? menu
            : null;
    }

    /// <summary>Restores and activates the gallery so screen-based caption input reaches it.</summary>
    private static bool ActivateWindow(nint window)
    {
        RestoreWindow(window, RestoreWindowCommand);
        var foregroundThread = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        var currentThread = GetCurrentThreadId();
        var attached = foregroundThread != 0 && foregroundThread != currentThread &&
            AttachThreadInput(currentThread, foregroundThread, true);

        try
        {
            BringWindowToTop(window);
            RequestForegroundWindow(window);
            return SpinWait.SpinUntil(
                () => GetForegroundWindow() == window && IsWindowVisible(window),
                TimeSpan.FromSeconds(5));
        }
        finally
        {
            if (attached)
            {
                AttachThreadInput(currentThread, foregroundThread, false);
            }
        }
    }

    /// <summary>Stores the native screen rectangle returned by GetWindowRect.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangle
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        /// <summary>Formats the native rectangle for baseline evidence.</summary>
        public override readonly string ToString() => $"{{Left={Left},Top={Top},Right={Right},Bottom={Bottom}}}";
    }

    /// <summary>Writes OS build, completed interaction steps, screenshots, and any first failure.</summary>
    private static void WriteEvidence(string outputDirectory, IReadOnlyCollection<GalleryBaselineEvidence> evidence)
    {
        var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        var os = new
        {
            Version = Environment.OSVersion.VersionString,
            Build = key?.GetValue("CurrentBuildNumber")?.ToString(),
            UpdateBuildRevision = key?.GetValue("UBR")?.ToString(),
            DisplayVersion = key?.GetValue("DisplayVersion")?.ToString()
        };
        key?.Dispose();

        var manifest = Path.Combine(outputDirectory, "window-baseline.json");
        File.WriteAllText(manifest, JsonSerializer.Serialize(
            new { os, galleries = evidence },
            new JsonSerializerOptions { WriteIndented = true }));
    }
}

/// <summary>Stores the interaction and capture evidence for one stock gallery window.</summary>
public sealed class GalleryBaselineEvidence
{
    /// <summary>Creates evidence for the named framework gallery.</summary>
    public GalleryBaselineEvidence(string framework) => Framework = framework;

    /// <summary>Gets the platform label used in screenshot names.</summary>
    public string Framework { get; }

    /// <summary>Gets the interactions that completed successfully.</summary>
    public List<string> Steps { get; } = [];

    /// <summary>Gets the screenshot filenames saved for this gallery.</summary>
    public List<string> Screenshots { get; } = [];

    /// <summary>Gets the first failure message, including its HRESULT, if a check failed.</summary>
    public string? Failure { get; set; }
}
