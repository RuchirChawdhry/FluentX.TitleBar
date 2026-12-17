using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;
using FlaApplication = FlaUI.Core.Application;
using FlaWindow = FlaUI.Core.AutomationElements.Window;

namespace FluentX.TitleBar.VisualRegression;

/// <summary>Captures both gallery implementations across window, DPI, and contrast states.</summary>
internal static class Program
{
    private const int NormalWidthDip = 1120;
    private const int NormalHeightDip = 680;
    private const int CompactWidthDip = 760;
    private const int MaxCenterDriftDip = 1;
    private const uint HighContrastEnabled = 0x00000001;
    private const uint SystemParametersGetHighContrast = 0x0042;
    private const uint SystemParametersSetHighContrast = 0x0043;
    private const uint SystemParametersBroadcastChange = 0x0002;
    private const int ShowWindowRestore = 9;
    private const int ShowWindowMaximize = 3;
    private const uint SetWindowPositionShow = 0x0040;
    private const uint SetWindowPositionNoZOrder = 0x0004;
    private static readonly IntPtr TopmostWindow = new(-1);
    private static readonly IntPtr NotTopmostWindow = new(-2);

    /// <summary>Parses capture arguments, runs the matrix, writes the review report, and returns failure for center drift.</summary>
    public static int Main(string[] args)
    {
        try
        {
            var options = CaptureOptions.Parse(args);
            Directory.CreateDirectory(options.OutputDirectory);
            var originalContrast = ReadHighContrast();
            var captures = new List<CaptureRecord>();

            try
            {
                SetHighContrast(enabled: false);
                CaptureGallery(options.WpfExecutable, "WPF", options, captures);
                CaptureGallery(options.WinUiExecutable, "WinUI", options, captures);

                SetHighContrast(enabled: true);
                CaptureHighContrast(options.WpfExecutable, "WPF", options, captures);
                CaptureHighContrast(options.WinUiExecutable, "WinUI", options, captures);
            }
            finally
            {
                RestoreHighContrast(originalContrast);
            }

            WriteManifest(options.OutputDirectory, captures);
            WriteReviewPage(options.OutputDirectory, captures);

            var failedCaptures = captures.Where(capture => !capture.CenterDriftPass).ToArray();
            Console.WriteLine($"Captured {captures.Count} gallery states at {options.ExpectedScalePercent}% scaling.");
            Console.WriteLine($"Center drift over {MaxCenterDriftDip} DIP: {failedCaptures.Length} capture(s).");
            return failedCaptures.Length == 0 ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 2;
        }
    }

    /// <summary>Captures active, inactive, maximized, and compact states for one gallery.</summary>
    private static void CaptureGallery(string executable, string gallery, CaptureOptions options, ICollection<CaptureRecord> captures)
    {
        using var automation = new UIA3Automation();
        using var application = FlaApplication.Launch(executable);
        var window = application.GetMainWindow(automation, TimeSpan.FromSeconds(30))
            ?? throw new InvalidOperationException($"The {gallery} gallery did not open a main window.");
        var handle = GetWindowHandle(window);
        VerifyScale(handle, options.ExpectedScalePercent);
        PrepareGallery(window);

        SetWindowSize(handle, NormalWidthDip, NormalHeightDip, window);
        FocusElement(window, "center-command-field");
        captures.Add(Capture(window, handle, gallery, "active", "center-command-field", options));

        MakeWindowTopmost(handle);
        ActivateTaskbar(handle);
        captures.Add(Capture(window, handle, gallery, "inactive", "center-command-field", options));
        SetWindowNotTopmost(handle);

        ShowWindow(handle, ShowWindowMaximize);
        WaitForLayout();
        FocusElement(window, "center-command-field");
        captures.Add(Capture(window, handle, gallery, "maximized", "center-command-field", options));

        ShowWindow(handle, ShowWindowRestore);
        SetWindowSize(handle, CompactWidthDip, NormalHeightDip, window);
        FocusElement(window, "compact-center-command-field");
        captures.Add(Capture(window, handle, gallery, "compact", "compact-center-command-field", options));
    }

    /// <summary>Captures a normal-size gallery while the operating-system high-contrast mode is enabled.</summary>
    private static void CaptureHighContrast(string executable, string gallery, CaptureOptions options, ICollection<CaptureRecord> captures)
    {
        using var automation = new UIA3Automation();
        using var application = FlaApplication.Launch(executable);
        var window = application.GetMainWindow(automation, TimeSpan.FromSeconds(30))
            ?? throw new InvalidOperationException($"The {gallery} gallery did not open a main window.");
        var handle = GetWindowHandle(window);
        VerifyScale(handle, options.ExpectedScalePercent);
        PrepareGallery(window);
        SetWindowSize(handle, NormalWidthDip, NormalHeightDip, window);
        FocusElement(window, "center-command-field");
        WaitForLayout();
        captures.Add(Capture(window, handle, gallery, "high-contrast", "center-command-field", options));
    }

    /// <summary>Selects the fully populated example so both galleries expose comparable title-bar content.</summary>
    private static void PrepareGallery(FlaWindow window)
    {
        var picker = FindElement(window, "gallery-sample-picker").AsComboBox();
        picker.Select(5);
        WaitForLayout();
    }

    /// <summary>Captures the window and checks the center control's horizontal alignment in device-independent pixels.</summary>
    private static CaptureRecord Capture(FlaWindow window, IntPtr handle, string gallery, string state, string centerAutomationId, CaptureOptions options)
    {
        WaitForLayout();
        var dpi = GetDpiForWindow(handle);
        var scale = dpi / 96d;
        var titleBar = FindElement(window, "gallery-title-bar");
        var centerControl = FindElement(window, centerAutomationId);
        var titleBounds = titleBar.BoundingRectangle;
        var centerBounds = centerControl.BoundingRectangle;

        if (titleBounds.Width <= 0 || centerBounds.Width <= 0 || titleBounds.Height <= 0 || centerBounds.Height <= 0)
        {
            throw new InvalidOperationException($"UI Automation returned empty bounds for {gallery} {state}.");
        }

        var titleCenterX = titleBounds.Left + titleBounds.Width / 2d;
        var contentCenterX = centerBounds.Left + centerBounds.Width / 2d;
        var driftDip = Math.Abs(contentCenterX - titleCenterX) / scale;
        var fileName = $"{gallery.ToLowerInvariant()}-{state}-{options.ExpectedScalePercent}.png";
        var screenshotPath = Path.Combine(options.OutputDirectory, fileName);
        window.CaptureToFile(screenshotPath);

        return new CaptureRecord(
            Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture),
            gallery,
            state,
            options.ExpectedScalePercent,
            dpi,
            fileName,
            Math.Round(driftDip, 3, MidpointRounding.AwayFromZero),
            driftDip <= MaxCenterDriftDip,
            DateTimeOffset.UtcNow);
    }

    /// <summary>Finds a gallery element by its stable UI Automation identifier.</summary>
    private static AutomationElement FindElement(FlaWindow window, string automationId) =>
        window.FindFirstDescendant(condition => condition.ByAutomationId(automationId))
        ?? throw new InvalidOperationException($"Gallery control '{automationId}' was not exposed to UI Automation.");

    /// <summary>Focuses a gallery control and brings its window forward before capture.</summary>
    private static void FocusElement(FlaWindow window, string automationId)
    {
        window.SetForeground();
        FindElement(window, automationId).Focus();
        WaitForLayout();
    }

    /// <summary>Returns the native top-level window handle used by the Windows capture APIs.</summary>
    private static IntPtr GetWindowHandle(FlaWindow window) => new(window.Properties.NativeWindowHandle);

    /// <summary>Verifies that this runner's Windows display uses the requested installed scale factor.</summary>
    private static void VerifyScale(IntPtr handle, int expectedScalePercent)
    {
        var actualDpi = GetDpiForWindow(handle);
        var actualScalePercent = (int)Math.Round(actualDpi * 100d / 96d, MidpointRounding.AwayFromZero);
        if (Math.Abs(actualScalePercent - expectedScalePercent) > 1)
        {
            throw new InvalidOperationException($"Expected {expectedScalePercent}% display scaling but the gallery window reports {actualScalePercent}% ({actualDpi} DPI).");
        }
    }

    /// <summary>Restores a gallery and positions it at the requested device-independent size.</summary>
    private static void SetWindowSize(IntPtr handle, int widthDip, int heightDip, FlaWindow window)
    {
        ShowWindow(handle, ShowWindowRestore);
        var scale = GetDpiForWindow(handle) / 96d;
        var width = (int)Math.Round(widthDip * scale, MidpointRounding.AwayFromZero);
        var height = (int)Math.Round(heightDip * scale, MidpointRounding.AwayFromZero);
        EnsureWindowFitsDisplay(width, height, widthDip, heightDip);
        window.Move(0, 0);
        if (!SetWindowPos(handle, IntPtr.Zero, 0, 0, width, height, SetWindowPositionShow | SetWindowPositionNoZOrder))
        {
            throw new InvalidOperationException($"Could not set the gallery window to {widthDip} by {heightDip} DIP.");
        }

        WaitForLayout();
    }

    /// <summary>Rejects runner displays that cannot show the requested gallery capture dimensions.</summary>
    private static void EnsureWindowFitsDisplay(int width, int height, int widthDip, int heightDip)
    {
        var displayWidth = GetSystemMetrics(0);
        var displayHeight = GetSystemMetrics(1);
        if (width > displayWidth || height > displayHeight)
        {
            throw new InvalidOperationException($"The {widthDip} by {heightDip} DIP capture needs a display at least {width} by {height} physical pixels; this runner reports {displayWidth} by {displayHeight}.");
        }
    }

    /// <summary>Places the gallery above ordinary windows so it remains visible while the shell taskbar is activated.</summary>
    private static void MakeWindowTopmost(IntPtr handle)
    {
        if (!SetWindowPos(handle, TopmostWindow, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010))
        {
            throw new InvalidOperationException("Could not keep the gallery visible for the inactive-window capture.");
        }
    }

    /// <summary>Returns the gallery to the normal window stack after the inactive capture.</summary>
    private static void SetWindowNotTopmost(IntPtr handle)
    {
        if (!SetWindowPos(handle, NotTopmostWindow, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010))
        {
            throw new InvalidOperationException("Could not restore the gallery's normal window stacking.");
        }
    }

    /// <summary>Activates the Windows taskbar as a small, non-overlapping focus target for the inactive state.</summary>
    private static void ActivateTaskbar(IntPtr galleryHandle)
    {
        var taskbar = FindWindow("Shell_TrayWnd", null);
        if (taskbar == IntPtr.Zero || !SetForegroundWindow(taskbar))
        {
            throw new InvalidOperationException("Could not activate the Windows taskbar to capture an inactive gallery window.");
        }

        WaitForLayout();
        if (GetForegroundWindow() == galleryHandle)
        {
            throw new InvalidOperationException("Windows kept the gallery active instead of activating the taskbar for the inactive-state capture.");
        }
    }

    /// <summary>Pauses briefly for XAML layout and system theme notifications to settle before reading pixels.</summary>
    private static void WaitForLayout() => Thread.Sleep(TimeSpan.FromMilliseconds(350));

    /// <summary>Reads Windows' high-contrast state and the flags needed to restore the user's original setting.</summary>
    private static HighContrastState ReadHighContrast()
    {
        var value = new HighContrast { cbSize = (uint)Marshal.SizeOf<HighContrast>() };
        if (!SystemParametersInfo(SystemParametersGetHighContrast, value.cbSize, ref value, 0))
        {
            throw new InvalidOperationException("Windows did not return the current high-contrast setting.");
        }

        string? defaultScheme = null;
        if (value.lpszDefaultScheme != IntPtr.Zero)
        {
            try
            {
                defaultScheme = Marshal.PtrToStringUni(value.lpszDefaultScheme);
            }
            finally
            {
                LocalFree(value.lpszDefaultScheme);
            }
        }

        return new HighContrastState(value.dwFlags, defaultScheme);
    }

    /// <summary>Sets high contrast to the requested state while preserving the active scheme and other accessibility flags.</summary>
    private static void SetHighContrast(bool enabled)
    {
        var current = ReadHighContrast();
        if (((current.Flags & HighContrastEnabled) != 0) == enabled)
        {
            return;
        }

        var flags = enabled
            ? current.Flags | HighContrastEnabled
            : current.Flags & ~HighContrastEnabled;
        ApplyHighContrast(flags, current.DefaultScheme);
    }

    /// <summary>Restores the exact high-contrast flags and scheme recorded before capture began.</summary>
    private static void RestoreHighContrast(HighContrastState original)
    {
        if (ReadHighContrast() == original)
        {
            return;
        }

        ApplyHighContrast(original.Flags, original.DefaultScheme);
    }

    /// <summary>Applies a complete high-contrast setting while the native scheme string remains allocated.</summary>
    private static void ApplyHighContrast(uint flags, string? defaultScheme)
    {
        var schemePointer = defaultScheme is null ? IntPtr.Zero : Marshal.StringToHGlobalUni(defaultScheme);
        var value = new HighContrast
        {
            cbSize = (uint)Marshal.SizeOf<HighContrast>(),
            dwFlags = flags,
            lpszDefaultScheme = schemePointer
        };

        try
        {
            if (!SystemParametersInfo(SystemParametersSetHighContrast, value.cbSize, ref value, SystemParametersBroadcastChange))
            {
                throw new InvalidOperationException("Windows could not switch high-contrast mode for this capture.");
            }
        }
        finally
        {
            if (schemePointer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(schemePointer);
            }
        }

        WaitForLayout();
    }

    /// <summary>Writes capture metadata in JSON for automated review and defect tracking.</summary>
    private static void WriteManifest(string outputDirectory, IReadOnlyCollection<CaptureRecord> captures)
    {
        var manifestPath = Path.Combine(outputDirectory, "manifest.json");
        var json = JsonSerializer.Serialize(captures, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(manifestPath, json, Encoding.UTF8);
    }

    /// <summary>Creates a self-contained visual review page with persisted human inspection flags.</summary>
    private static void WriteReviewPage(string outputDirectory, IReadOnlyCollection<CaptureRecord> captures)
    {
        var html = new StringBuilder();
        html.AppendLine("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>FluentX.TitleBar visual regression review</title>");
        html.AppendLine("<style>body{font:15px Segoe UI,sans-serif;margin:24px;background:#f5f6f8;color:#18202a}h1{margin-bottom:8px}.capture{background:white;border:1px solid #ccd2db;border-radius:10px;padding:16px;margin:16px 0}.capture img{display:block;max-width:100%;border:1px solid #d5d9df;margin:12px 0}.flags{display:flex;flex-wrap:wrap;gap:14px}.pass{color:#087a36}.fail{color:#b42318}button{padding:8px 12px}</style></head><body>");
        html.AppendLine("<h1>FluentX.TitleBar visual regression review</h1><p>Review the screenshots for clipped glyphs, uneven spacing, blurry icons, focus-ring clipping, and center drift. Center drift is measured automatically; the other visual checks require human inspection.</p><button id=\"export\">Download flagged issues</button><main>");

        foreach (var capture in captures)
        {
            var escapedFile = HtmlEncoder.Default.Encode(capture.ScreenshotFile);
            var driftClass = capture.CenterDriftPass ? "pass" : "fail";
            var driftStatus = capture.CenterDriftPass ? "within 1 DIP" : "over 1 DIP";
            html.Append("<article class=\"capture\"><h2>")
                .Append(HtmlEncoder.Default.Encode(capture.Gallery)).Append(" · ")
                .Append(HtmlEncoder.Default.Encode(capture.State)).Append(" · ")
                .Append(capture.ScalePercent.ToString(CultureInfo.InvariantCulture)).Append("%</h2><p class=\"")
                .Append(driftClass).Append("\">Center drift: ")
                .Append(capture.CenterDriftDip.ToString("0.000", CultureInfo.InvariantCulture)).Append(" DIP (")
                .Append(driftStatus).Append(")</p><img src=\"")
                .Append(escapedFile).Append("\" alt=\"")
                .Append(HtmlEncoder.Default.Encode($"{capture.Gallery} {capture.State} at {capture.ScalePercent}%"))
                .AppendLine("\"><div class=\"flags\">");

            AppendIssueCheckbox(html, capture, "clipped-glyphs", "Clipped glyphs");
            AppendIssueCheckbox(html, capture, "uneven-spacing", "Uneven spacing");
            AppendIssueCheckbox(html, capture, "blurry-icons", "Blurry icons");
            AppendIssueCheckbox(html, capture, "focus-ring-clipping", "Focus-ring clipping");
            AppendIssueCheckbox(html, capture, "center-drift", "Center drift over 1 DIP");
            html.AppendLine("</div></article>");
        }

        html.AppendLine("</main><script>const keys=[...document.querySelectorAll('[data-issue]')];for(const box of keys){box.checked=localStorage.getItem(box.id)==='true';box.addEventListener('change',()=>localStorage.setItem(box.id,String(box.checked)));}document.getElementById('export').addEventListener('click',()=>{const rows=keys.filter(box=>box.checked).map(box=>({capture:box.dataset.capture,issue:box.dataset.issue}));const url=URL.createObjectURL(new Blob([JSON.stringify(rows,null,2)],{type:'application/json'}));const link=document.createElement('a');link.href=url;link.download='flagged-issues.json';link.click();URL.revokeObjectURL(url);});</script></body></html>");
        File.WriteAllText(Path.Combine(outputDirectory, "index.html"), html.ToString(), Encoding.UTF8);
    }

    /// <summary>Adds a persisted manual issue checkbox for one captured gallery state.</summary>
    private static void AppendIssueCheckbox(StringBuilder html, CaptureRecord capture, string issueId, string label)
    {
        var id = $"{capture.Id}-{issueId}";
        html.Append("<label><input type=\"checkbox\" id=\"")
            .Append(HtmlEncoder.Default.Encode(id))
            .Append("\" data-capture=\"")
            .Append(HtmlEncoder.Default.Encode(capture.ScreenshotFile))
            .Append("\" data-issue=\"")
            .Append(HtmlEncoder.Default.Encode(issueId))
            .Append("\"> ")
            .Append(HtmlEncoder.Default.Encode(label))
            .AppendLine("</label>");
    }

    /// <summary>Validates the four named paths and requested DPI scale supplied by the workflow.</summary>
    private sealed record CaptureOptions(string WpfExecutable, string WinUiExecutable, string OutputDirectory, int ExpectedScalePercent)
    {
        /// <summary>Parses strict name-value command-line pairs and checks that both gallery binaries exist.</summary>
        public static CaptureOptions Parse(string[] args)
        {
            if (args.Length != 8)
            {
                throw new ArgumentException("Usage: FluentX.TitleBar.VisualRegression --wpf <exe> --winui <exe> --output <directory> --expected-scale <100|125|150|200|300>.");
            }

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < args.Length; index += 2)
            {
                if (!args[index].StartsWith("--", StringComparison.Ordinal) || !values.TryAdd(args[index], args[index + 1]))
                {
                    throw new ArgumentException($"Invalid or duplicate option '{args[index]}'.");
                }
            }

            var wpf = GetRequired(values, "--wpf");
            var winui = GetRequired(values, "--winui");
            var output = GetRequired(values, "--output");
            if (!File.Exists(wpf) || !File.Exists(winui))
            {
                throw new FileNotFoundException("Both WPF and WinUI gallery executables must exist before capture.");
            }

            if (!int.TryParse(GetRequired(values, "--expected-scale"), NumberStyles.None, CultureInfo.InvariantCulture, out var expectedScale)
                || expectedScale is not (100 or 125 or 150 or 200 or 300))
            {
                throw new ArgumentException("Expected scale must be 100, 125, 150, 200, or 300.");
            }

            return new CaptureOptions(Path.GetFullPath(wpf), Path.GetFullPath(winui), Path.GetFullPath(output), expectedScale);
        }

        /// <summary>Gets a required command-line value or explains which option is missing.</summary>
        private static string GetRequired(IReadOnlyDictionary<string, string> values, string name) =>
            values.TryGetValue(name, out var value) ? value : throw new ArgumentException($"Missing required option '{name}'.");
    }

    /// <summary>Stores screenshot metadata and the automated center-drift result for a single state.</summary>
    private sealed record CaptureRecord(
        string Id,
        string Gallery,
        string State,
        int ScalePercent,
        uint Dpi,
        string ScreenshotFile,
        double CenterDriftDip,
        bool CenterDriftPass,
        DateTimeOffset CapturedAtUtc);

    /// <summary>Stores the managed high-contrast flags and scheme for safe comparison and restoration.</summary>
    private sealed record HighContrastState(uint Flags, string? DefaultScheme);

    /// <summary>Matches the native HIGHCONTRAST structure used by SystemParametersInfoW.</summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct HighContrast
    {
        /// <summary>Size of this structure in bytes.</summary>
        public uint cbSize;

        /// <summary>Bit flags describing active accessibility options.</summary>
        public uint dwFlags;

        /// <summary>Pointer to the current high-contrast color scheme name.</summary>
        public IntPtr lpszDefaultScheme;
    }

    /// <summary>Calls SystemParametersInfoW to read or update accessibility state.</summary>
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint parameter, ref HighContrast value, uint flags);

    /// <summary>Frees the scheme string allocated by SystemParametersInfoW.</summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LocalFree(IntPtr memory);

    /// <summary>Returns the current DPI for a gallery window.</summary>
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetDpiForWindow(IntPtr handle);

    /// <summary>Returns the physical display dimension for one system metric.</summary>
    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetSystemMetrics(int index);

    /// <summary>Moves or changes the z-order and size of a native window.</summary>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr handle, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    /// <summary>Restores or maximizes a gallery window.</summary>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr handle, int command);

    /// <summary>Finds the shell taskbar window used as the inactive-state focus target.</summary>
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    /// <summary>Activates a visible native window without changing the gallery content.</summary>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr handle);

    /// <summary>Returns the native window that currently owns the foreground input queue.</summary>
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetForegroundWindow();
}
