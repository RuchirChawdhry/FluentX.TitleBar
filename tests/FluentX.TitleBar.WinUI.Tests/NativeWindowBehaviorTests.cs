using System.Drawing;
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

        try
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(executable), $"{executableVariable} is required.");
            Assert.IsTrue(File.Exists(executable), $"Gallery executable was not found: {executable}");

            using var application = Application.Launch(executable!);
            var window = application.GetMainWindow(automation, LaunchTimeout);
            Assert.IsNotNull(window, $"{framework} gallery did not create its main window.");
            window!.SetForeground();
            result.Steps.Add("startup: main window created");
            SaveWindow(window, outputDirectory, result, "startup");

            var titleBar = window.TitleBar;
            Assert.IsNotNull(titleBar, $"{framework} gallery did not expose a native title bar.");
            Assert.IsNotNull(titleBar!.CloseButton, $"{framework} native close caption button was not exposed.");

            var captionBounds = titleBar.BoundingRectangle;
            var captionPoint = new Point(
                captionBounds.Left + captionBounds.Width / 2,
                captionBounds.Top + captionBounds.Height / 2);
            Mouse.MoveTo(captionPoint);
            result.Steps.Add("caption hover: pointer reached native caption area");
            SaveWindow(window, outputDirectory, result, "caption-hover");

            var originalBounds = window.BoundingRectangle;
            Mouse.Drag(captionPoint, 48, 0);
            Assert.IsTrue(
                SpinWait.SpinUntil(() => Math.Abs(window.BoundingRectangle.Left - originalBounds.Left) >= 20, TimeSpan.FromSeconds(5)),
                $"{framework} title bar drag did not move the window.");
            result.Steps.Add("drag: title bar moved the window");
            SaveWindow(window, outputDirectory, result, "drag");

            var windowPattern = window.Patterns.Window.Pattern;
            windowPattern.SetWindowVisualState(WindowVisualState.Maximized);
            Assert.IsTrue(
                SpinWait.SpinUntil(
                    () => windowPattern.WindowVisualState.Value == WindowVisualState.Maximized,
                    TimeSpan.FromSeconds(5)),
                $"{framework} window did not maximize.");
            result.Steps.Add("maximize: window reached the maximized state");
            SaveWindow(window, outputDirectory, result, "maximized");

            windowPattern.SetWindowVisualState(WindowVisualState.Normal);
            Assert.IsTrue(
                SpinWait.SpinUntil(
                    () => windowPattern.WindowVisualState.Value == WindowVisualState.Normal,
                    TimeSpan.FromSeconds(5)),
                $"{framework} window did not restore.");
            result.Steps.Add("restore: window returned to the normal state");
            SaveWindow(window, outputDirectory, result, "restored");

            window.SetForeground();
            Keyboard.TypeSimultaneously(VirtualKeyShort.ALT, VirtualKeyShort.SPACE);
            SaveScreen(outputDirectory, result, "alt-space");
            var systemMenu = Retry.WhileNull(
                () => automation.GetDesktop().FindFirstDescendant(cf => cf.ByControlType(ControlType.Menu)),
                TimeSpan.FromSeconds(3)).Result;
            Assert.IsNotNull(systemMenu, $"{framework} Alt+Space did not open the native system menu.");
            Keyboard.Type(VirtualKeyShort.ESCAPE);
            result.Steps.Add("Alt+Space: system menu opened and dismissed");

            var textBox = Retry.WhileNull(
                () => window.FindFirstDescendant(cf => cf.ByAutomationId("BaselineTextBox"))?.AsTextBox(),
                TimeSpan.FromSeconds(10)).Result;
            Assert.IsNotNull(textBox, $"{framework} focusable baseline text box was not found.");
            textBox!.Focus();
            Keyboard.Type("Native baseline text");
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.A);
            Keyboard.Type("Text selection passed");
            Assert.AreEqual("Text selection passed", textBox.Text, $"{framework} text selection did not replace the text.");
            result.Steps.Add("text selection: select-all replaced the focused text");
            SaveWindow(window, outputDirectory, result, "text-selection");

            titleBar.CloseButton!.Click();
            Assert.IsTrue(
                SpinWait.SpinUntil(() => application.HasExited, TimeSpan.FromSeconds(10)),
                $"{framework} native close caption button did not close the gallery.");
            Assert.AreEqual(0, application.ExitCode, $"{framework} gallery returned a nonzero exit code.");
            result.Steps.Add("close: native caption button closed the gallery with exit code 0");
        }
        catch (Exception exception)
        {
            result.Failure = $"{exception.GetType().Name} HRESULT=0x{exception.HResult:X8}: {exception.Message}";
            throw;
        }
    }

    /// <summary>Saves one gallery window image and records its relative path.</summary>
    private static void SaveWindow(Window window, string outputDirectory, GalleryBaselineEvidence evidence, string state)
    {
        var path = Path.Combine(outputDirectory, $"{evidence.Framework}-{state}.png");
        using var capture = Capture.Element(window);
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
