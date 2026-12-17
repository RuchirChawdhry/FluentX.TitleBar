using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Windowing;
using Windows.UI;

namespace FluentX.TitleBar.WinUI;

/// <summary>
/// A customizable title bar control for WinUI 3 applications.
/// </summary>
public partial class FluentTitleBar : Control
{
    private Window? _attachedWindow;
    private AppWindowTitleBar? _nativeTitleBar;
    private NativeTitleBarState? _previousTitleBarState;

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(FluentTitleBar), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty AppContentProperty = DependencyProperty.Register(
        nameof(AppContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty NavigationContentProperty = DependencyProperty.Register(
        nameof(NavigationContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty TabsContentProperty = DependencyProperty.Register(
        nameof(TabsContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty CenterContentProperty = DependencyProperty.Register(
        nameof(CenterContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty ActionsContentProperty = DependencyProperty.Register(
        nameof(ActionsContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty QuickActionsContentProperty = DependencyProperty.Register(
        nameof(QuickActionsContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty SettingsContentProperty = DependencyProperty.Register(
        nameof(SettingsContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty ShowSidebarToggleProperty = DependencyProperty.Register(
        nameof(ShowSidebarToggle), typeof(bool), typeof(FluentTitleBar), new PropertyMetadata(false));

    public static readonly DependencyProperty IsSidebarOpenProperty = DependencyProperty.Register(
        nameof(IsSidebarOpen), typeof(bool), typeof(FluentTitleBar), new PropertyMetadata(false));

    public static readonly DependencyProperty ShowQuickActionsProperty = DependencyProperty.Register(
        nameof(ShowQuickActions), typeof(bool), typeof(FluentTitleBar), new PropertyMetadata(true));

    public static readonly DependencyProperty ShowSettingsProperty = DependencyProperty.Register(
        nameof(ShowSettings), typeof(bool), typeof(FluentTitleBar), new PropertyMetadata(true));

    public static readonly DependencyProperty WindowMenuCommandProperty = DependencyProperty.Register(
        nameof(WindowMenuCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty SidebarToggleCommandProperty = DependencyProperty.Register(
        nameof(SidebarToggleCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty QuickActionsCommandProperty = DependencyProperty.Register(
        nameof(QuickActionsCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty SettingsCommandProperty = DependencyProperty.Register(
        nameof(SettingsCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty CenterWidthRatioProperty = DependencyProperty.Register(
        nameof(CenterWidthRatio), typeof(double), typeof(FluentTitleBar), new PropertyMetadata(0.4d));

    public static readonly DependencyProperty CenterMinWidthProperty = DependencyProperty.Register(
        nameof(CenterMinWidth), typeof(double), typeof(FluentTitleBar), new PropertyMetadata(240d));

    public static readonly DependencyProperty CenterMaxWidthProperty = DependencyProperty.Register(
        nameof(CenterMaxWidth), typeof(double), typeof(FluentTitleBar), new PropertyMetadata(600d));

    public static readonly DependencyProperty ActiveCaptionBackgroundColorProperty = DependencyProperty.Register(
        nameof(ActiveCaptionBackgroundColor), typeof(Color), typeof(FluentTitleBar), new PropertyMetadata(default(Color)));

    public static readonly DependencyProperty ActiveCaptionForegroundColorProperty = DependencyProperty.Register(
        nameof(ActiveCaptionForegroundColor), typeof(Color), typeof(FluentTitleBar), new PropertyMetadata(default(Color)));

    public static readonly DependencyProperty InactiveCaptionBackgroundColorProperty = DependencyProperty.Register(
        nameof(InactiveCaptionBackgroundColor), typeof(Color), typeof(FluentTitleBar), new PropertyMetadata(default(Color)));

    public static readonly DependencyProperty InactiveCaptionForegroundColorProperty = DependencyProperty.Register(
        nameof(InactiveCaptionForegroundColor), typeof(Color), typeof(FluentTitleBar), new PropertyMetadata(default(Color)));

    /// <summary>Initializes a new title bar.</summary>
    public FluentTitleBar() => DefaultStyleKey = typeof(FluentTitleBar);

    /// <summary>Gets or sets the title text.</summary>
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    /// <summary>Gets or sets content displayed beside the application emblem.</summary>
    public object? AppContent { get => GetValue(AppContentProperty); set => SetValue(AppContentProperty, value); }

    /// <summary>Gets or sets content displayed in the navigation slot.</summary>
    public object? NavigationContent { get => GetValue(NavigationContentProperty); set => SetValue(NavigationContentProperty, value); }

    /// <summary>Gets or sets inline tab content.</summary>
    public object? TabsContent { get => GetValue(TabsContentProperty); set => SetValue(TabsContentProperty, value); }

    /// <summary>Gets or sets content displayed in the centered command field.</summary>
    public object? CenterContent { get => GetValue(CenterContentProperty); set => SetValue(CenterContentProperty, value); }

    /// <summary>Gets or sets additional command content.</summary>
    public object? ActionsContent { get => GetValue(ActionsContentProperty); set => SetValue(ActionsContentProperty, value); }

    /// <summary>Gets or sets content displayed in the Quick Actions slot.</summary>
    public object? QuickActionsContent { get => GetValue(QuickActionsContentProperty); set => SetValue(QuickActionsContentProperty, value); }

    /// <summary>Gets or sets content displayed in the Settings slot.</summary>
    public object? SettingsContent { get => GetValue(SettingsContentProperty); set => SetValue(SettingsContentProperty, value); }

    /// <summary>Gets or sets whether the sidebar toggle is visible.</summary>
    public bool ShowSidebarToggle { get => (bool)GetValue(ShowSidebarToggleProperty); set => SetValue(ShowSidebarToggleProperty, value); }

    /// <summary>Gets or sets whether the associated sidebar is open.</summary>
    public bool IsSidebarOpen { get => (bool)GetValue(IsSidebarOpenProperty); set => SetValue(IsSidebarOpenProperty, value); }

    /// <summary>Gets or sets whether Quick Actions is visible.</summary>
    public bool ShowQuickActions { get => (bool)GetValue(ShowQuickActionsProperty); set => SetValue(ShowQuickActionsProperty, value); }

    /// <summary>Gets or sets whether Settings is visible.</summary>
    public bool ShowSettings { get => (bool)GetValue(ShowSettingsProperty); set => SetValue(ShowSettingsProperty, value); }

    /// <summary>Gets or sets the command for the application menu button.</summary>
    public ICommand? WindowMenuCommand { get => (ICommand?)GetValue(WindowMenuCommandProperty); set => SetValue(WindowMenuCommandProperty, value); }

    /// <summary>Gets or sets the command for the sidebar toggle.</summary>
    public ICommand? SidebarToggleCommand { get => (ICommand?)GetValue(SidebarToggleCommandProperty); set => SetValue(SidebarToggleCommandProperty, value); }

    /// <summary>Gets or sets the command for Quick Actions.</summary>
    public ICommand? QuickActionsCommand { get => (ICommand?)GetValue(QuickActionsCommandProperty); set => SetValue(QuickActionsCommandProperty, value); }

    /// <summary>Gets or sets the command for Settings.</summary>
    public ICommand? SettingsCommand { get => (ICommand?)GetValue(SettingsCommandProperty); set => SetValue(SettingsCommandProperty, value); }

    /// <summary>Gets or sets the requested center slot width as a fraction of the available width.</summary>
    public double CenterWidthRatio { get => (double)GetValue(CenterWidthRatioProperty); set => SetValue(CenterWidthRatioProperty, value); }

    /// <summary>Gets or sets the minimum width of the center slot in device-independent pixels.</summary>
    public double CenterMinWidth { get => (double)GetValue(CenterMinWidthProperty); set => SetValue(CenterMinWidthProperty, value); }

    /// <summary>Gets or sets the maximum width of the center slot in device-independent pixels.</summary>
    public double CenterMaxWidth { get => (double)GetValue(CenterMaxWidthProperty); set => SetValue(CenterMaxWidthProperty, value); }

    /// <summary>Gets or sets the active native caption background color.</summary>
    public Color ActiveCaptionBackgroundColor { get => (Color)GetValue(ActiveCaptionBackgroundColorProperty); set => SetValue(ActiveCaptionBackgroundColorProperty, value); }

    /// <summary>Gets or sets the active native caption foreground color.</summary>
    public Color ActiveCaptionForegroundColor { get => (Color)GetValue(ActiveCaptionForegroundColorProperty); set => SetValue(ActiveCaptionForegroundColorProperty, value); }

    /// <summary>Gets or sets the inactive native caption background color.</summary>
    public Color InactiveCaptionBackgroundColor { get => (Color)GetValue(InactiveCaptionBackgroundColorProperty); set => SetValue(InactiveCaptionBackgroundColorProperty, value); }

    /// <summary>Gets or sets the inactive native caption foreground color.</summary>
    public Color InactiveCaptionForegroundColor { get => (Color)GetValue(InactiveCaptionForegroundColorProperty); set => SetValue(InactiveCaptionForegroundColorProperty, value); }

    /// <summary>Attaches this control to a WinUI window with native tall caption buttons.</summary>
    /// <param name="window">The window that contains this title bar.</param>
    public void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (!window.DispatcherQueue.HasThreadAccess)
        {
            throw new InvalidOperationException("The title bar must be attached on the window's UI thread.");
        }

        if (ReferenceEquals(_attachedWindow, window))
        {
            return;
        }

        if (_attachedWindow is not null)
        {
            throw new InvalidOperationException("This title bar is already attached to another window.");
        }

        if (!AppWindowTitleBar.IsCustomizationSupported())
        {
            throw new PlatformNotSupportedException("Native title bar customization is not supported on this Windows version.");
        }

        var nativeTitleBar = window.AppWindow.TitleBar;
        var previousState = NativeTitleBarState.Capture(nativeTitleBar, Height, Padding);

        try
        {
            nativeTitleBar.ExtendsContentIntoTitleBar = true;
            nativeTitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;

            // AppWindow coordinates are physical pixels; XAML control sizes are device-independent pixels.
            var scale = GetRasterizationScale(window);
            Height = nativeTitleBar.Height / scale;
            nativeTitleBar.BackgroundColor = ActiveCaptionBackgroundColor;
            nativeTitleBar.ForegroundColor = ActiveCaptionForegroundColor;
            nativeTitleBar.InactiveBackgroundColor = InactiveCaptionBackgroundColor;
            nativeTitleBar.InactiveForegroundColor = InactiveCaptionForegroundColor;
            nativeTitleBar.ButtonBackgroundColor = Color.FromArgb(0, 0, 0, 0);
            nativeTitleBar.ButtonInactiveBackgroundColor = Color.FromArgb(0, 0, 0, 0);
            nativeTitleBar.ButtonForegroundColor = ActiveCaptionForegroundColor;
            nativeTitleBar.ButtonInactiveForegroundColor = InactiveCaptionForegroundColor;

            _nativeTitleBar = nativeTitleBar;
            _previousTitleBarState = previousState;
            _attachedWindow = window;
            UpdateNativeInsets(window, nativeTitleBar);
        }
        catch
        {
            _attachedWindow = null;
            _nativeTitleBar = null;
            _previousTitleBarState = null;
            previousState.Restore(nativeTitleBar);
            Height = previousState.Height;
            Padding = previousState.Padding;
            throw;
        }
    }

    /// <summary>Restores the native title bar settings captured by <see cref="Attach(Window)"/>.</summary>
    public void Detach()
    {
        if (_attachedWindow is null || _nativeTitleBar is null || _previousTitleBarState is null)
        {
            return;
        }

        if (!_attachedWindow.DispatcherQueue.HasThreadAccess)
        {
            throw new InvalidOperationException("The title bar must be detached on the window's UI thread.");
        }

        _previousTitleBarState.Restore(_nativeTitleBar);
        Height = _previousTitleBarState.Height;
        Padding = _previousTitleBarState.Padding;
        _attachedWindow = null;
        _nativeTitleBar = null;
        _previousTitleBarState = null;
    }

    private void UpdateNativeInsets(Window window, AppWindowTitleBar nativeTitleBar)
    {
        var scale = GetRasterizationScale(window);
        var insetLeft = nativeTitleBar.LeftInset / scale;
        var insetRight = nativeTitleBar.RightInset / scale;

        Padding = new Thickness(
            _previousTitleBarState!.Padding.Left + insetLeft,
            _previousTitleBarState.Padding.Top,
            _previousTitleBarState.Padding.Right + insetRight,
            _previousTitleBarState.Padding.Bottom);
    }

    private double GetRasterizationScale(Window window) =>
        window.Content?.XamlRoot?.RasterizationScale ?? XamlRoot?.RasterizationScale ?? 1d;

    private sealed record NativeTitleBarState(
        bool ExtendsContentIntoTitleBar,
        TitleBarHeightOption PreferredHeightOption,
        Color? BackgroundColor,
        Color? ForegroundColor,
        Color? InactiveBackgroundColor,
        Color? InactiveForegroundColor,
        Color? ButtonBackgroundColor,
        Color? ButtonForegroundColor,
        Color? ButtonInactiveBackgroundColor,
        Color? ButtonInactiveForegroundColor,
        double Height,
        Thickness Padding)
    {
        public static NativeTitleBarState Capture(AppWindowTitleBar titleBar, double height, Thickness padding) => new(
            titleBar.ExtendsContentIntoTitleBar,
            titleBar.PreferredHeightOption,
            titleBar.BackgroundColor,
            titleBar.ForegroundColor,
            titleBar.InactiveBackgroundColor,
            titleBar.InactiveForegroundColor,
            titleBar.ButtonBackgroundColor,
            titleBar.ButtonForegroundColor,
            titleBar.ButtonInactiveBackgroundColor,
            titleBar.ButtonInactiveForegroundColor,
            height,
            padding);

        public void Restore(AppWindowTitleBar titleBar)
        {
            if (ExtendsContentIntoTitleBar)
            {
                titleBar.ExtendsContentIntoTitleBar = true;
                titleBar.PreferredHeightOption = PreferredHeightOption;
            }
            else
            {
                titleBar.ExtendsContentIntoTitleBar = false;
            }

            titleBar.BackgroundColor = BackgroundColor;
            titleBar.ForegroundColor = ForegroundColor;
            titleBar.InactiveBackgroundColor = InactiveBackgroundColor;
            titleBar.InactiveForegroundColor = InactiveForegroundColor;
            titleBar.ButtonBackgroundColor = ButtonBackgroundColor;
            titleBar.ButtonForegroundColor = ButtonForegroundColor;
            titleBar.ButtonInactiveBackgroundColor = ButtonInactiveBackgroundColor;
            titleBar.ButtonInactiveForegroundColor = ButtonInactiveForegroundColor;
        }
    }
}
