using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;

namespace FluentX.TitleBar.Wpf.Controls;

/// <summary>Exposes the WPF title bar surface through the assembly's generic theme.</summary>
public sealed class FluentTitleBar : ContentControl
{
    private const string RootPartName = "PART_Root";
    private const double CaptionHeight = 48;
    private const int CaptionButtonCount = 3;
    private Grid? _root;
    private Window? _attachedWindow;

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

        if (window.WindowStyle == WindowStyle.None
            || window.AllowsTransparency
            || WindowChrome.GetWindowChrome(window) is not null)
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

        var chrome = new WindowChrome
        {
            CaptionHeight = CaptionHeight,
            GlassFrameThickness = new Thickness(-1),
            UseAeroCaptionButtons = true
            // The WindowChrome default binds its resize border to WPF's live system resize metrics.
        };

        var margin = _root.Margin;
        _root.Margin = new Thickness(
            margin.Left,
            margin.Top,
            margin.Right + SystemParameters.WindowCaptionButtonWidth * CaptionButtonCount,
            margin.Bottom);
        SetInteractiveChildrenInChrome(_root);
        WindowChrome.SetWindowChrome(window, chrome);
        _attachedWindow = window;
        return true;
    }

    /// <summary>Captures the layout root needed for caption-button spacing and input hit testing.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _root = GetTemplateChild(RootPartName) as Grid;
    }

    /// <summary>Checks that the loaded control belongs to the requested WPF window.</summary>
    private bool IsHostedBy(Window window) => IsLoaded && ReferenceEquals(Window.GetWindow(this), window);

    /// <summary>Marks only keyboard-interactive content as clickable within native caption chrome.</summary>
    private static void SetInteractiveChildrenInChrome(DependencyObject parent)
    {
        var childCount = VisualTreeHelper.GetChildrenCount(parent);
        for (var index = 0; index < childCount; index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is Control { IsTabStop: true } control)
            {
                WindowChrome.SetIsHitTestVisibleInChrome(control, true);
            }

            SetInteractiveChildrenInChrome(child);
        }
    }
}
