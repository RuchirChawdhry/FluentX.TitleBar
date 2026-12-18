using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace FluentX.TitleBar.Wpf.Controls;

/// <summary>Attaches WPF's native window chrome to an interactive title bar.</summary>
public sealed class FluentTitleBar : ContentControl
{
    private const string RootPartName = "PART_Root";
    private const double CaptionHeight = 48;
    private const int CaptionButtonCount = 3;
    private Grid? _root;
    private Window? _attachedWindow;
    private WindowChrome? _attachedChrome;
    private WindowChrome? _originalWindowChrome;
    private Grid? _attachedRoot;
    private Thickness _originalRootMargin;
    private List<Control> _controlsWithChangedChromeHitTest = [];
    private HwndSource? _attachedSource;

    /// <summary>Resolves the implicit style from the WPF library's theme dictionary.</summary>
    static FluentTitleBar()
        => DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FluentTitleBar),
            new FrameworkPropertyMetadata(typeof(FluentTitleBar)));

    /// <summary>Attaches native WPF window chrome to a standard host window.</summary>
    public bool Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (ReferenceEquals(_attachedWindow, window))
        {
            return true;
        }

        if (_attachedWindow is not null)
        {
            throw new InvalidOperationException("A FluentTitleBar can attach to only one window.");
        }

        var originalChrome = WindowChrome.GetWindowChrome(window);
        if (window.WindowStyle == WindowStyle.None || window.AllowsTransparency || originalChrome is not null)
        {
            throw new InvalidOperationException(
                "The host window already uses custom chrome and cannot be attached safely.");
        }

        if (!IsHostedBy(window))
        {
            throw new InvalidOperationException("The FluentTitleBar must be loaded in the host window before attachment.");
        }

        ApplyTemplate();
        UpdateLayout();
        if (_root is null)
        {
            throw new InvalidOperationException($"The FluentTitleBar template must include a Grid named {RootPartName}.");
        }

        var originalMargin = _root.Margin;
        var chrome = new WindowChrome
        {
            CaptionHeight = CaptionHeight,
            GlassFrameThickness = new Thickness(-1),
            UseAeroCaptionButtons = true
            // WindowChrome's default resize border uses the current WPF system resize metrics.
        };
        var changedControls = new List<Control>();
        HwndSource? source = null;
        var chromeApplied = false;
        var closedHandlerAdded = false;

        try
        {
            _root.Margin = ReserveCaptionButtonSpace(originalMargin);
            SetInteractiveChildrenInChrome(_root, changedControls);
            WindowChrome.SetWindowChrome(window, chrome);
            chromeApplied = true;
            window.Closed += OnWindowClosed;
            closedHandlerAdded = true;
            source = PresentationSource.FromVisual(window) as HwndSource
                ?? throw new InvalidOperationException("The loaded host window has no native WPF presentation source.");
            source.DpiChanged += OnDpiChanged;

            _attachedWindow = window;
            _attachedChrome = chrome;
            _originalWindowChrome = originalChrome;
            _attachedRoot = _root;
            _originalRootMargin = originalMargin;
            _controlsWithChangedChromeHitTest = changedControls;
            _attachedSource = source;
            return true;
        }
        catch
        {
            if (source is not null)
            {
                source.DpiChanged -= OnDpiChanged;
            }

            if (closedHandlerAdded)
            {
                window.Closed -= OnWindowClosed;
            }

            if (chromeApplied && ReferenceEquals(WindowChrome.GetWindowChrome(window), chrome))
            {
                WindowChrome.SetWindowChrome(window, originalChrome);
            }

            _root.Margin = originalMargin;
            RestoreInteractiveChildHitTesting(changedControls);
            throw;
        }
    }

    /// <summary>Detaches owned chrome changes and permits this control to attach to another window.</summary>
    public void Detach() => ReleaseAttachment(restoreWindowChrome: true);

    /// <summary>Releases native attachment state when its host window closes.</summary>
    private void OnWindowClosed(object? sender, EventArgs args)
        => ReleaseAttachment(restoreWindowChrome: false);

    /// <summary>Recomputes the native caption-button inset after WPF reports a monitor DPI change.</summary>
    private void OnDpiChanged(object sender, HwndDpiChangedEventArgs args)
    {
        if (_attachedWindow is not null && _attachedRoot is not null)
        {
            _attachedRoot.Margin = ReserveCaptionButtonSpace(_originalRootMargin);
        }
    }

    /// <summary>Captures the new template root and releases ownership when the old template is replaced.</summary>
    public override void OnApplyTemplate()
    {
        var previousRoot = _root;
        base.OnApplyTemplate();
        var replacementRoot = GetTemplateChild(RootPartName) as Grid;
        if (_attachedWindow is not null && !ReferenceEquals(previousRoot, replacementRoot))
        {
            Detach();
        }

        _root = replacementRoot;
    }

    /// <summary>Checks that the loaded control belongs to the requested WPF window.</summary>
    private bool IsHostedBy(Window window) => IsLoaded && ReferenceEquals(Window.GetWindow(this), window);

    /// <summary>Reserves the current system caption-button width while retaining template margin.</summary>
    private static Thickness ReserveCaptionButtonSpace(Thickness margin)
        => new(
            margin.Left,
            margin.Top,
            margin.Right + SystemParameters.WindowCaptionButtonWidth * CaptionButtonCount,
            margin.Bottom);

    /// <summary>Marks only interactive children as clickable within native caption chrome.</summary>
    private static void SetInteractiveChildrenInChrome(DependencyObject parent, ICollection<Control> changedControls)
    {
        var childCount = VisualTreeHelper.GetChildrenCount(parent);
        for (var index = 0; index < childCount; index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is Control { IsTabStop: true, IsEnabled: true } control
                && !WindowChrome.GetIsHitTestVisibleInChrome(control))
            {
                WindowChrome.SetIsHitTestVisibleInChrome(control, true);
                changedControls.Add(control);
            }

            SetInteractiveChildrenInChrome(child, changedControls);
        }
    }

    /// <summary>Restores only the interactive child flags changed by this control.</summary>
    private static void RestoreInteractiveChildHitTesting(IEnumerable<Control> controls)
    {
        foreach (var control in controls)
        {
            if (WindowChrome.GetIsHitTestVisibleInChrome(control))
            {
                WindowChrome.SetIsHitTestVisibleInChrome(control, false);
            }
        }
    }

    /// <summary>Removes event handlers and restores owned layout and window chrome state.</summary>
    private void ReleaseAttachment(bool restoreWindowChrome)
    {
        var window = _attachedWindow;
        if (window is null)
        {
            return;
        }

        window.Closed -= OnWindowClosed;
        if (_attachedSource is not null)
        {
            _attachedSource.DpiChanged -= OnDpiChanged;
        }

        if (_attachedRoot is not null)
        {
            _attachedRoot.Margin = _originalRootMargin;
        }

        RestoreInteractiveChildHitTesting(_controlsWithChangedChromeHitTest);
        if (restoreWindowChrome && ReferenceEquals(WindowChrome.GetWindowChrome(window), _attachedChrome))
        {
            WindowChrome.SetWindowChrome(window, _originalWindowChrome);
        }

        _attachedWindow = null;
        _attachedChrome = null;
        _originalWindowChrome = null;
        _attachedRoot = null;
        _controlsWithChangedChromeHitTest = [];
        _attachedSource = null;
    }
}
