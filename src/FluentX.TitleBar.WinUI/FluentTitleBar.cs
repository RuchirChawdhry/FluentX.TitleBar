using System.Windows.Input;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Windowing;
using Microsoft.UI.System;
using Windows.UI;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;

namespace FluentX.TitleBar.WinUI;

/// <summary>
/// A customizable title bar control for WinUI 3 applications.
/// </summary>
public partial class FluentTitleBar : Control
{
    private Window? _attachedWindow;
    private XamlRoot? _attachedXamlRoot;
    private AppWindowTitleBar? _nativeTitleBar;
    private ThemeSettings? _themeSettings;
    private InputNonClientPointerSource? _nonClientPointerSource;
    private NativeTitleBarState? _previousTitleBarState;
    private RectInt32[]? _previousPassthroughRegions;
    private RectInt32[]? _currentPassthroughRegions;
    private UIElement? _keyboardScope;
    private KeyboardAccelerator? _focusAccelerator;
    private KeyboardAccelerator? _dismissAccelerator;
    private object? _previousFocusedElement;
    private bool _isCommandBarOpen;
    private FrameworkElement[] _interactiveParts = [];
    private Button? _sidebarToggleButton;
    private TextBlock? _sidebarToggleGlyph;
    private FrameworkElement? _quickActionsContainer;
    private ContentPresenter? _quickActionsContentPresenter;
    private Button? _quickActionsButton;
    private FrameworkElement? _settingsContainer;
    private ContentPresenter? _settingsContentPresenter;
    private Button? _settingsButton;
    private FrameworkElement? _layoutRoot;
    private FrameworkElement? _leftContent;
    private FrameworkElement? _rightContent;
    private FrameworkElement? _optionalNavigation;
    private ScrollViewer? _tabsViewport;
    private ContentPresenter? _actionsContentPresenter;
    private Button? _actionsOverflowButton;
    private Flyout? _actionsOverflowFlyout;
    private ContentPresenter? _actionsOverflowContentPresenter;
    private FrameworkElement? _centerContentPresenter;
    private FrameworkElement? _compactCenterContentPresenter;
    private Microsoft.UI.Xaml.Media.TranslateTransform? _centerOffsetTransform;
    private Microsoft.UI.Xaml.Media.TranslateTransform? _compactCenterOffsetTransform;
    private bool _isCompactLayout;

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(FluentTitleBar), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty AppContentProperty = DependencyProperty.Register(
        nameof(AppContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty IconSourceProperty = DependencyProperty.Register(
        nameof(IconSource), typeof(Microsoft.UI.Xaml.Controls.IconSource), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty AppMenuCommandProperty = DependencyProperty.Register(
        nameof(AppMenuCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty NavigationContentProperty = DependencyProperty.Register(
        nameof(NavigationContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty TabsContentProperty = DependencyProperty.Register(
        nameof(TabsContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null, OnAdaptiveContentChanged));

    public static readonly DependencyProperty CenterContentProperty = DependencyProperty.Register(
        nameof(CenterContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null, OnAdaptiveContentChanged));

    public static readonly DependencyProperty CompactCenterContentProperty = DependencyProperty.Register(
        nameof(CompactCenterContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null, OnAdaptiveContentChanged));

    public static readonly DependencyProperty ShowCenterContentProperty = DependencyProperty.Register(
        nameof(ShowCenterContent), typeof(bool), typeof(FluentTitleBar), new PropertyMetadata(true, OnAdaptiveContentChanged));

    public static readonly DependencyProperty IsCommandBarShortcutEnabledProperty = DependencyProperty.Register(
        nameof(IsCommandBarShortcutEnabled), typeof(bool), typeof(FluentTitleBar), new PropertyMetadata(true));

    public static readonly DependencyProperty CommandBarFocusCommandProperty = DependencyProperty.Register(
        nameof(CommandBarFocusCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty CommandBarDismissCommandProperty = DependencyProperty.Register(
        nameof(CommandBarDismissCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty ActionsContentProperty = DependencyProperty.Register(
        nameof(ActionsContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null, OnAdaptiveContentChanged));

    public static readonly DependencyProperty QuickActionsContentProperty = DependencyProperty.Register(
        nameof(QuickActionsContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null, OnQuickActionsSlotChanged));

    public static readonly DependencyProperty QuickActionsIconProperty = DependencyProperty.Register(
        nameof(QuickActionsIcon), typeof(Microsoft.UI.Xaml.Controls.IconSource), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty SettingsContentProperty = DependencyProperty.Register(
        nameof(SettingsContent), typeof(object), typeof(FluentTitleBar), new PropertyMetadata(null, OnSettingsSlotChanged));

    public static readonly DependencyProperty ShowSidebarToggleProperty = DependencyProperty.Register(
        nameof(ShowSidebarToggle), typeof(bool), typeof(FluentTitleBar), new PropertyMetadata(false));

    public static readonly DependencyProperty IsSidebarOpenProperty = DependencyProperty.Register(
        nameof(IsSidebarOpen), typeof(bool), typeof(FluentTitleBar), new PropertyMetadata(false, OnIsSidebarOpenChanged));

    public static readonly DependencyProperty ShowQuickActionsProperty = DependencyProperty.Register(
        nameof(ShowQuickActions), typeof(bool), typeof(FluentTitleBar), new PropertyMetadata(true, OnQuickActionsSlotChanged));

    public static readonly DependencyProperty ShowSettingsProperty = DependencyProperty.Register(
        nameof(ShowSettings), typeof(bool), typeof(FluentTitleBar), new PropertyMetadata(true, OnSettingsSlotChanged));

    public static readonly DependencyProperty WindowMenuCommandProperty = DependencyProperty.Register(
        nameof(WindowMenuCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null, OnWindowMenuCommandChanged));

    public static readonly DependencyProperty SidebarToggleCommandProperty = DependencyProperty.Register(
        nameof(SidebarToggleCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null));

    public static readonly DependencyProperty QuickActionsCommandProperty = DependencyProperty.Register(
        nameof(QuickActionsCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null, OnQuickActionsSlotChanged));

    public static readonly DependencyProperty SettingsCommandProperty = DependencyProperty.Register(
        nameof(SettingsCommand), typeof(ICommand), typeof(FluentTitleBar), new PropertyMetadata(null, OnSettingsSlotChanged));

    public static readonly DependencyProperty CenterWidthRatioProperty = DependencyProperty.Register(
        nameof(CenterWidthRatio), typeof(double), typeof(FluentTitleBar), new PropertyMetadata(0.4d, OnCenterWidthSettingsChanged));

    public static readonly DependencyProperty CenterMinWidthProperty = DependencyProperty.Register(
        nameof(CenterMinWidth), typeof(double), typeof(FluentTitleBar), new PropertyMetadata(240d, OnCenterWidthSettingsChanged));

    public static readonly DependencyProperty CenterMaxWidthProperty = DependencyProperty.Register(
        nameof(CenterMaxWidth), typeof(double), typeof(FluentTitleBar), new PropertyMetadata(600d, OnCenterWidthSettingsChanged));

    public static readonly DependencyProperty ActiveCaptionBackgroundColorProperty = DependencyProperty.Register(
        nameof(ActiveCaptionBackgroundColor), typeof(Color), typeof(FluentTitleBar), new PropertyMetadata(default(Color), OnCaptionColorChanged));

    public static readonly DependencyProperty ActiveCaptionForegroundColorProperty = DependencyProperty.Register(
        nameof(ActiveCaptionForegroundColor), typeof(Color), typeof(FluentTitleBar), new PropertyMetadata(default(Color), OnCaptionColorChanged));

    public static readonly DependencyProperty InactiveCaptionBackgroundColorProperty = DependencyProperty.Register(
        nameof(InactiveCaptionBackgroundColor), typeof(Color), typeof(FluentTitleBar), new PropertyMetadata(default(Color), OnCaptionColorChanged));

    public static readonly DependencyProperty InactiveCaptionForegroundColorProperty = DependencyProperty.Register(
        nameof(InactiveCaptionForegroundColor), typeof(Color), typeof(FluentTitleBar), new PropertyMetadata(default(Color), OnCaptionColorChanged));

    /// <summary>Refreshes the native caption after a caption color changes.</summary>
    private static void OnCaptionColorChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FluentTitleBar titleBar)
        {
            titleBar.ApplyCaptionColors();
        }
    }

    /// <summary>Initializes a new title bar.</summary>
    public FluentTitleBar()
    {
        DefaultStyleKey = typeof(FluentTitleBar);
    }

    /// <summary>Gets or sets the title text.</summary>
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    /// <summary>Gets or sets content displayed beside the application emblem.</summary>
    public object? AppContent { get => GetValue(AppContentProperty); set => SetValue(AppContentProperty, value); }

    /// <summary>Gets or sets the application emblem icon.</summary>
    public Microsoft.UI.Xaml.Controls.IconSource? IconSource
    {
        get => (Microsoft.UI.Xaml.Controls.IconSource?)GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    /// <summary>Gets or sets the command opened by the application menu button.</summary>
    public ICommand? AppMenuCommand { get => (ICommand?)GetValue(AppMenuCommandProperty); set => SetValue(AppMenuCommandProperty, value); }

    /// <summary>Gets or sets content displayed in the navigation slot.</summary>
    public object? NavigationContent { get => GetValue(NavigationContentProperty); set => SetValue(NavigationContentProperty, value); }

    /// <summary>Gets or sets inline tab content.</summary>
    public object? TabsContent { get => GetValue(TabsContentProperty); set => SetValue(TabsContentProperty, value); }

    /// <summary>Gets or sets content displayed in the centered command field.</summary>
    public object? CenterContent { get => GetValue(CenterContentProperty); set => SetValue(CenterContentProperty, value); }

    /// <summary>Gets or sets the compact content displayed in place of <see cref="CenterContent"/> in a narrow window.</summary>
    public object? CompactCenterContent { get => GetValue(CompactCenterContentProperty); set => SetValue(CompactCenterContentProperty, value); }

    /// <summary>Gets or sets whether centered content is shown.</summary>
    public bool ShowCenterContent { get => (bool)GetValue(ShowCenterContentProperty); set => SetValue(ShowCenterContentProperty, value); }

    /// <summary>Gets or sets whether Ctrl+K and Escape command bar shortcuts are enabled.</summary>
    public bool IsCommandBarShortcutEnabled { get => (bool)GetValue(IsCommandBarShortcutEnabledProperty); set => SetValue(IsCommandBarShortcutEnabledProperty, value); }

    /// <summary>Gets or sets the host command that opens and focuses custom command content.</summary>
    public ICommand? CommandBarFocusCommand { get => (ICommand?)GetValue(CommandBarFocusCommandProperty); set => SetValue(CommandBarFocusCommandProperty, value); }

    /// <summary>Gets or sets the host command that dismisses custom command content.</summary>
    public ICommand? CommandBarDismissCommand { get => (ICommand?)GetValue(CommandBarDismissCommandProperty); set => SetValue(CommandBarDismissCommandProperty, value); }

    /// <summary>Gets or sets additional command content.</summary>
    public object? ActionsContent { get => GetValue(ActionsContentProperty); set => SetValue(ActionsContentProperty, value); }

    /// <summary>Gets or sets content displayed in the Quick Actions slot.</summary>
    public object? QuickActionsContent { get => GetValue(QuickActionsContentProperty); set => SetValue(QuickActionsContentProperty, value); }

    /// <summary>Gets or sets the icon shown by the Quick Actions command button.</summary>
    public Microsoft.UI.Xaml.Controls.IconSource? QuickActionsIcon
    {
        get => (Microsoft.UI.Xaml.Controls.IconSource?)GetValue(QuickActionsIconProperty);
        set => SetValue(QuickActionsIconProperty, value);
    }

    /// <summary>Gets or sets content displayed in the Settings slot.</summary>
    public object? SettingsContent { get => GetValue(SettingsContentProperty); set => SetValue(SettingsContentProperty, value); }

    /// <summary>Gets or sets whether the sidebar toggle is visible.</summary>
    public bool ShowSidebarToggle { get => (bool)GetValue(ShowSidebarToggleProperty); set => SetValue(ShowSidebarToggleProperty, value); }

    /// <summary>Gets or sets whether the associated sidebar is open.</summary>
    public bool IsSidebarOpen { get => (bool)GetValue(IsSidebarOpenProperty); set => SetValue(IsSidebarOpenProperty, value); }

    private static void OnIsSidebarOpenChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FluentTitleBar titleBar)
        {
            titleBar.UpdateSidebarTogglePresentation();
        }
    }

    /// <summary>Gets or sets whether Quick Actions is visible.</summary>
    public bool ShowQuickActions { get => (bool)GetValue(ShowQuickActionsProperty); set => SetValue(ShowQuickActionsProperty, value); }

    /// <summary>Gets or sets whether Settings is visible.</summary>
    public bool ShowSettings { get => (bool)GetValue(ShowSettingsProperty); set => SetValue(ShowSettingsProperty, value); }

    /// <summary>Gets or sets the command for the application menu button.</summary>
    public ICommand? WindowMenuCommand { get => (ICommand?)GetValue(WindowMenuCommandProperty); set => SetValue(WindowMenuCommandProperty, value); }

    /// <summary>Maps the legacy menu command to the application menu command when no replacement is set.</summary>
    private static void OnWindowMenuCommandChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender.GetValue(AppMenuCommandProperty) is null)
        {
            sender.SetValue(AppMenuCommandProperty, args.NewValue);
        }
    }

    /// <summary>Gets or sets the command for the sidebar toggle.</summary>
    public ICommand? SidebarToggleCommand { get => (ICommand?)GetValue(SidebarToggleCommandProperty); set => SetValue(SidebarToggleCommandProperty, value); }

    /// <summary>Gets or sets the command for Quick Actions.</summary>
    public ICommand? QuickActionsCommand { get => (ICommand?)GetValue(QuickActionsCommandProperty); set => SetValue(QuickActionsCommandProperty, value); }

    private static void OnQuickActionsSlotChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FluentTitleBar titleBar)
        {
            titleBar.UpdateQuickActionsPresentation();
        }
    }

    private static void OnSettingsSlotChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FluentTitleBar titleBar)
        {
            titleBar.UpdateSettingsPresentation();
        }
    }

    private static void OnCenterWidthSettingsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FluentTitleBar titleBar)
        {
            titleBar.UpdateCenterWidth();
        }
    }

    /// <summary>Refreshes adaptive slots when their public content changes.</summary>
    private static void OnAdaptiveContentChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FluentTitleBar titleBar)
        {
            titleBar.UpdateAdaptiveLayout();
        }
    }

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
        var nonClientPointerSource = InputNonClientPointerSource.GetForWindowId(window.AppWindow.Id);
        var previousPassthroughRegions = nonClientPointerSource.GetRegionRects(NonClientRegionKind.Passthrough);

        try
        {
            nativeTitleBar.ExtendsContentIntoTitleBar = true;
            nativeTitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;

            _nativeTitleBar = nativeTitleBar;
            _nonClientPointerSource = nonClientPointerSource;
            _previousTitleBarState = previousState;
            _previousPassthroughRegions = previousPassthroughRegions;
            _currentPassthroughRegions = null;
            _attachedWindow = window;
            _themeSettings = ThemeSettings.CreateForWindowId(window.AppWindow.Id);
            _themeSettings.Changed += OnThemeSettingsChanged;
            window.Activated += OnWindowActivated;
            window.Closed += OnWindowClosed;
            AttachKeyboardAccelerators(window);
            LayoutUpdated += OnLayoutUpdated;
            SynchronizeXamlRoot(window);
            ApplyCaptionColors();
            UpdateNativeInsets(window, nativeTitleBar);
            UpdateInteractiveRegions();
        }
        catch
        {
            if (_themeSettings is { } themeSettings)
            {
                themeSettings.Changed -= OnThemeSettingsChanged;
            }

            window.Activated -= OnWindowActivated;
            window.Closed -= OnWindowClosed;
            DetachKeyboardAccelerators();
            LayoutUpdated -= OnLayoutUpdated;
            if (_attachedXamlRoot is { } root)
            {
                root.Changed -= OnXamlRootChanged;
            }

            try
            {
                try
                {
                    RestorePassthroughRegions(nonClientPointerSource, previousPassthroughRegions);
                }
                finally
                {
                    previousState.Restore(nativeTitleBar);
                }
            }
            finally
            {
                try
                {
                    Height = previousState.Height;
                    Padding = previousState.Padding;
                }
                finally
                {
                    ClearAttachmentState();
                }
            }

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

        var window = _attachedWindow;
        var nativeTitleBar = _nativeTitleBar;
        var previousTitleBarState = _previousTitleBarState;

        window.Activated -= OnWindowActivated;
        window.Closed -= OnWindowClosed;
        if (_themeSettings is { } themeSettings)
        {
            themeSettings.Changed -= OnThemeSettingsChanged;
        }
        DetachKeyboardAccelerators();
        LayoutUpdated -= OnLayoutUpdated;
        if (_attachedXamlRoot is { } root)
        {
            root.Changed -= OnXamlRootChanged;
        }

        try
        {
            try
            {
                RestorePassthroughRegions(_nonClientPointerSource, _previousPassthroughRegions);
            }
            finally
            {
                previousTitleBarState.Restore(nativeTitleBar);
            }
        }
        finally
        {
            try
            {
                Height = previousTitleBarState.Height;
                Padding = previousTitleBarState.Padding;
            }
            finally
            {
                ClearAttachmentState();
            }
        }
    }

    private void ClearAttachmentState()
    {
        _attachedWindow = null;
        _attachedXamlRoot = null;
        _nativeTitleBar = null;
        _themeSettings = null;
        _nonClientPointerSource = null;
        _previousTitleBarState = null;
        _previousPassthroughRegions = null;
        _currentPassthroughRegions = null;
        _previousFocusedElement = null;
        _isCommandBarOpen = false;
    }

    /// <summary>Registers window-scoped Ctrl+K and Escape accelerators.</summary>
    private void AttachKeyboardAccelerators(Window window)
    {
        if (window.Content is not UIElement root)
        {
            return;
        }

        _keyboardScope = root;
        _focusAccelerator = new KeyboardAccelerator
        {
            Key = VirtualKey.K,
            Modifiers = VirtualKeyModifiers.Control,
            ScopeOwner = root
        };
        _focusAccelerator.Invoked += OnFocusAcceleratorInvoked;
        root.KeyboardAccelerators.Add(_focusAccelerator);

        _dismissAccelerator = new KeyboardAccelerator
        {
            Key = VirtualKey.Escape,
            ScopeOwner = root
        };
        _dismissAccelerator.Invoked += OnDismissAcceleratorInvoked;
        root.KeyboardAccelerators.Add(_dismissAccelerator);
    }

    /// <summary>Removes per-window keyboard accelerators during detach or failed attach.</summary>
    private void DetachKeyboardAccelerators()
    {
        if (_focusAccelerator is { } focusAccelerator)
        {
            focusAccelerator.Invoked -= OnFocusAcceleratorInvoked;
            _keyboardScope?.KeyboardAccelerators.Remove(focusAccelerator);
        }

        if (_dismissAccelerator is { } dismissAccelerator)
        {
            dismissAccelerator.Invoked -= OnDismissAcceleratorInvoked;
            _keyboardScope?.KeyboardAccelerators.Remove(dismissAccelerator);
        }

        _focusAccelerator = null;
        _dismissAccelerator = null;
        _keyboardScope = null;
    }

    /// <summary>Handles Ctrl+K only when this attached command field is available.</summary>
    private void OnFocusAcceleratorInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = IsCommandBarShortcutEnabled && TryFocusCommandBar();
    }

    /// <summary>Handles Escape only while this title bar has opened its command field.</summary>
    private void OnDismissAcceleratorInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = IsCommandBarShortcutEnabled && _isCommandBarOpen && TryDismissCommandBar();
    }

    /// <summary>Focuses the active command field or delegates focus to the host.</summary>
    private bool TryFocusCommandBar()
    {
        var compact = _isCompactLayout;
        if (!IsCommandBarAvailable(compact) || _attachedWindow?.Content?.XamlRoot is not { } xamlRoot)
        {
            return false;
        }

        var focusCommand = CommandBarFocusCommand;
        if (focusCommand is not null && !focusCommand.CanExecute(compact))
        {
            return false;
        }

        var target = focusCommand is null ? FindCommandBarFocusTarget(compact) : null;
        if (focusCommand is null && target is null)
        {
            return false;
        }

        var wasOpen = _isCommandBarOpen;
        if (!wasOpen)
        {
            _previousFocusedElement = FocusManager.GetFocusedElement(xamlRoot);
        }

        if (focusCommand is not null)
        {
            focusCommand.Execute(compact);
            _isCommandBarOpen = true;
            return true;
        }

        if (target is null || !target.Focus(FocusState.Programmatic))
        {
            if (!wasOpen)
            {
                _previousFocusedElement = null;
            }

            return false;
        }

        if (target is TextBox textBox)
        {
            textBox.SelectAll();
        }

        _isCommandBarOpen = true;
        return true;
    }

    /// <summary>Dismisses custom command content and restores the focus saved by Ctrl+K.</summary>
    private bool TryDismissCommandBar()
    {
        var dismissCommand = CommandBarDismissCommand;
        if (dismissCommand is not null)
        {
            if (!dismissCommand.CanExecute(_isCompactLayout))
            {
                return false;
            }

            dismissCommand.Execute(_isCompactLayout);
        }

        _isCommandBarOpen = false;
        var previousFocusedElement = _previousFocusedElement;
        _previousFocusedElement = null;
        if (previousFocusedElement is UIElement previousElement &&
            _attachedWindow is { } window && window.Content?.XamlRoot is { } xamlRoot)
        {
            window.DispatcherQueue.TryEnqueue(() =>
            {
                if (window.Content?.XamlRoot == xamlRoot && previousElement.XamlRoot == xamlRoot)
                {
                    previousElement.Focus(FocusState.Programmatic);
                }
            });
        }

        return true;
    }

    /// <summary>Checks that the attached command presenter is visible and available for focus.</summary>
    private bool IsCommandBarAvailable(bool compact)
    {
        var presenter = compact ? _compactCenterContentPresenter : _centerContentPresenter;
        return _attachedWindow is not null && _keyboardScope is not null &&
            _attachedWindow.Content?.XamlRoot is not null && XamlRoot is not null &&
            Visibility == Visibility.Visible && IsEnabled && ShowCenterContent &&
            presenter is { Visibility: Visibility.Visible, XamlRoot: not null };
    }

    /// <summary>Finds a text input or focusable element in the active command field.</summary>
    private UIElement? FindCommandBarFocusTarget(bool compact)
    {
        var presenter = compact ? _compactCenterContentPresenter : _centerContentPresenter;
        if (presenter is null)
        {
            return null;
        }

        return FindTextInput(presenter) ?? FindFocusableElement(presenter);
    }

    /// <summary>Finds the first visible text input below a command content presenter.</summary>
    private static UIElement? FindTextInput(DependencyObject parent)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is TextBox textBox && textBox.Visibility == Visibility.Visible && textBox.IsEnabled)
            {
                return textBox;
            }

            var nested = FindTextInput(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    /// <summary>Finds the first visible focusable element below command content.</summary>
    private static UIElement? FindFocusableElement(DependencyObject parent)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is Control control && control.Visibility == Visibility.Visible && control.IsEnabled && control.IsTabStop)
            {
                return control;
            }

            var nested = FindFocusableElement(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private void UpdateNativeInsets(Window window, AppWindowTitleBar nativeTitleBar)
    {
        var scale = GetRasterizationScale(window);
        var insetLeft = nativeTitleBar.LeftInset / scale;
        var insetRight = nativeTitleBar.RightInset / scale;

        // AppWindow coordinates are physical pixels; XAML control sizes are device-independent pixels.
        Height = nativeTitleBar.Height / scale;
        Padding = new Thickness(
            _previousTitleBarState!.Padding.Left + insetLeft,
            _previousTitleBarState.Padding.Top,
            _previousTitleBarState.Padding.Right + insetRight,
            _previousTitleBarState.Padding.Bottom);
    }

    private double GetRasterizationScale(Window window)
    {
        var scale = window.Content?.XamlRoot?.RasterizationScale ?? XamlRoot?.RasterizationScale ?? 1d;
        return double.IsFinite(scale) && scale > 0 ? scale : 1d;
    }

    protected override void OnApplyTemplate()
    {
        if (_sidebarToggleButton is { } previousSidebarToggle)
        {
            previousSidebarToggle.Click -= OnSidebarToggleClick;
        }

        base.OnApplyTemplate();

        _sidebarToggleButton = GetTemplateChild("PART_SidebarToggle") as Button;
        _sidebarToggleGlyph = GetTemplateChild("PART_SidebarToggleGlyph") as TextBlock;
        _quickActionsContainer = GetTemplateChild("PART_QuickActionsContainer") as FrameworkElement;
        _quickActionsContentPresenter = GetTemplateChild("PART_QuickActionsContent") as ContentPresenter;
        _quickActionsButton = GetTemplateChild("PART_QuickActionsButton") as Button;
        _settingsContainer = GetTemplateChild("PART_SettingsContainer") as FrameworkElement;
        _settingsContentPresenter = GetTemplateChild("PART_SettingsContent") as ContentPresenter;
        _settingsButton = GetTemplateChild("PART_SettingsButton") as Button;
        _layoutRoot = GetTemplateChild("PART_Root") as FrameworkElement;
        _leftContent = GetTemplateChild("PART_LeftContent") as FrameworkElement;
        _rightContent = GetTemplateChild("PART_RightContent") as FrameworkElement;
        _optionalNavigation = GetTemplateChild("PART_OptionalNavigation") as FrameworkElement;
        _tabsViewport = GetTemplateChild("PART_TabsViewport") as ScrollViewer;
        _actionsContentPresenter = GetTemplateChild("PART_ActionsContent") as ContentPresenter;
        _actionsOverflowButton = GetTemplateChild("PART_ActionsOverflowButton") as Button;
        _actionsOverflowFlyout = _actionsOverflowButton?.Flyout as Flyout;
        _actionsOverflowContentPresenter = _actionsOverflowFlyout?.Content as ContentPresenter;
        _centerContentPresenter = GetTemplateChild("PART_CenterContent") as FrameworkElement;
        _compactCenterContentPresenter = GetTemplateChild("PART_CompactCenterContent") as FrameworkElement;
        _centerOffsetTransform = _centerContentPresenter?.RenderTransform as Microsoft.UI.Xaml.Media.TranslateTransform;
        _compactCenterOffsetTransform = _compactCenterContentPresenter?.RenderTransform as Microsoft.UI.Xaml.Media.TranslateTransform;
        if (_sidebarToggleButton is { } sidebarToggle)
        {
            sidebarToggle.Click += OnSidebarToggleClick;
        }

        UpdateSidebarTogglePresentation();
        UpdateQuickActionsPresentation();
        UpdateSettingsPresentation();
        UpdateAdaptiveLayout();

        FrameworkElement?[] interactiveParts =
        [
            GetTemplateChild("PART_AppMenuButton") as FrameworkElement,
            GetTemplateChild("PART_AppContent") as FrameworkElement,
            GetTemplateChild("PART_Title") as FrameworkElement,
            GetTemplateChild("PART_SidebarToggle") as FrameworkElement,
            GetTemplateChild("PART_NavigationContent") as FrameworkElement,
            GetTemplateChild("PART_TabsViewport") as FrameworkElement,
            GetTemplateChild("PART_CenterContent") as FrameworkElement,
            GetTemplateChild("PART_CompactCenterContent") as FrameworkElement,
            GetTemplateChild("PART_ActionsContent") as FrameworkElement,
            GetTemplateChild("PART_ActionsOverflowButton") as FrameworkElement,
            GetTemplateChild("PART_QuickActionsContent") as FrameworkElement,
            GetTemplateChild("PART_QuickActionsButton") as FrameworkElement,
            GetTemplateChild("PART_SettingsContent") as FrameworkElement,
            GetTemplateChild("PART_SettingsButton") as FrameworkElement,
        ];
        _interactiveParts = interactiveParts.OfType<FrameworkElement>().ToArray();

        UpdateInteractiveRegions();
    }

    private void OnSidebarToggleClick(object sender, RoutedEventArgs args) =>
        SetValue(IsSidebarOpenProperty, !IsSidebarOpen);

    private void UpdateSidebarTogglePresentation()
    {
        var isOpen = IsSidebarOpen;
        if (_sidebarToggleGlyph is { } glyph)
        {
            glyph.Text = isOpen ? "\uE8BB" : "\uE700";
        }

        if (_sidebarToggleButton is { } button)
        {
            var label = isOpen ? "Close navigation pane" : "Open navigation pane";
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, label);
            ToolTipService.SetToolTip(button, label);
        }
    }

    private void UpdateQuickActionsPresentation()
    {
        var showContent = ShowQuickActions && QuickActionsContent is not null;
        var showButton = ShowQuickActions && QuickActionsContent is null && QuickActionsCommand is not null;
        if (_quickActionsContainer is { } container)
        {
            container.Visibility = showContent || showButton ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_quickActionsContentPresenter is { } contentPresenter)
        {
            contentPresenter.Visibility = showContent ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_quickActionsButton is { } button)
        {
            button.Visibility = showButton ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdateSettingsPresentation()
    {
        var showContent = ShowSettings && SettingsContent is not null;
        var showButton = ShowSettings && SettingsContent is null && SettingsCommand is not null;
        if (_settingsContainer is { } container)
        {
            container.Visibility = showContent || showButton ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_settingsContentPresenter is { } contentPresenter)
        {
            contentPresenter.Visibility = showContent ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_settingsButton is { } button)
        {
            button.Visibility = showButton ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    /// <summary>Refreshes window regions and adaptive layout after XAML layout.</summary>
    private void OnLayoutUpdated(object? sender, object args)
    {
        if (_attachedWindow is { } window)
        {
            SynchronizeXamlRoot(window);
        }

        UpdateAdaptiveLayout();
        UpdateInteractiveRegions();
    }

    /// <summary>Applies width-based navigation, tab, action, and center-content changes.</summary>
    private void UpdateAdaptiveLayout()
    {
        var root = _layoutRoot;
        if (root is null || !double.IsFinite(root.ActualWidth) || root.ActualWidth <= 0)
        {
            return;
        }

        var leftPadding = root is Border border && double.IsFinite(border.Padding.Left)
            ? Math.Max(0d, border.Padding.Left)
            : 0d;
        var rightPadding = root is Border rightBorder && double.IsFinite(rightBorder.Padding.Right)
            ? Math.Max(0d, rightBorder.Padding.Right)
            : 0d;
        var availableWidth = Math.Max(0d, root.ActualWidth - leftPadding - rightPadding);
        _isCompactLayout = availableWidth < 880d && CompactCenterContent is not null;

        if (_optionalNavigation is { } optionalNavigation)
        {
            optionalNavigation.Visibility = availableWidth < 700d ? Visibility.Collapsed : Visibility.Visible;
        }

        if (_tabsViewport is { } tabsViewport)
        {
            var maxWidth = Math.Min(480d, availableWidth * 0.2d);
            if (Math.Abs(tabsViewport.MaxWidth - maxWidth) > 0.1d)
            {
                tabsViewport.MaxWidth = maxWidth;
            }
        }

        var overflowActions = availableWidth < 1280d && ActionsContent is not null;
        if (overflowActions)
        {
            if (_actionsContentPresenter is { } actionsContentPresenter)
            {
                if (actionsContentPresenter.Content is not null)
                {
                    actionsContentPresenter.Content = null;
                }
            }

            if (_actionsOverflowContentPresenter is { } actionsOverflowContentPresenter &&
                !ReferenceEquals(actionsOverflowContentPresenter.Content, ActionsContent))
            {
                actionsOverflowContentPresenter.Content = ActionsContent;
            }
        }
        else
        {
            if (_actionsOverflowContentPresenter is { } actionsOverflowContentPresenter &&
                actionsOverflowContentPresenter.Content is not null)
            {
                actionsOverflowContentPresenter.Content = null;
            }

            if (_actionsContentPresenter is { } actionsContentPresenter &&
                !ReferenceEquals(actionsContentPresenter.Content, ActionsContent))
            {
                actionsContentPresenter.Content = ActionsContent;
            }
        }

        if (_actionsOverflowButton is { } actionsOverflowButton)
        {
            var visibility = overflowActions ? Visibility.Visible : Visibility.Collapsed;
            if (actionsOverflowButton.Visibility != visibility)
            {
                actionsOverflowButton.Visibility = visibility;
            }
        }

        if (_centerContentPresenter is { } centerContentPresenter)
        {
            var visibility = ShowCenterContent && !_isCompactLayout && CenterContent is not null
                ? Visibility.Visible
                : Visibility.Collapsed;
            if (centerContentPresenter.Visibility != visibility)
            {
                centerContentPresenter.Visibility = visibility;
            }
        }

        if (_compactCenterContentPresenter is { } compactCenterContentPresenter)
        {
            var visibility = ShowCenterContent && _isCompactLayout
                ? Visibility.Visible
                : Visibility.Collapsed;
            if (compactCenterContentPresenter.Visibility != visibility)
            {
                compactCenterContentPresenter.Visibility = visibility;
            }
        }

        UpdateCenterWidth();
    }

    /// <summary>Clamps centered content to the space left between both sides.</summary>
    private void UpdateCenterWidth()
    {
        if (_layoutRoot is not { } root || !double.IsFinite(root.ActualWidth) || root.ActualWidth <= 0)
        {
            return;
        }

        var center = _isCompactLayout ? _compactCenterContentPresenter : _centerContentPresenter;
        if (center is null)
        {
            return;
        }

        var minWidth = double.IsFinite(CenterMinWidth) ? Math.Max(0, CenterMinWidth) : 240d;
        var maxWidth = double.IsFinite(CenterMaxWidth) ? Math.Max(minWidth, CenterMaxWidth) : Math.Max(minWidth, 600d);
        var ratio = double.IsFinite(CenterWidthRatio) ? Math.Clamp(CenterWidthRatio, 0d, 1d) : 0.4d;
        var preferredWidth = Math.Clamp(root.ActualWidth * ratio, minWidth, maxWidth);
        var widestNeighbor = Math.Max(_leftContent?.DesiredSize.Width ?? 0d, _rightContent?.DesiredSize.Width ?? 0d);
        var leftPadding = root is Border leftBorder && double.IsFinite(leftBorder.Padding.Left)
            ? Math.Max(0d, leftBorder.Padding.Left)
            : 0d;
        var rightPadding = root is Border rightBorder && double.IsFinite(rightBorder.Padding.Right)
            ? Math.Max(0d, rightBorder.Padding.Right)
            : 0d;
        var horizontalPadding = leftPadding + rightPadding;
        var availableWidth = Math.Max(0d, root.ActualWidth - horizontalPadding - 2d * widestNeighbor);
        var centerWidth = Math.Min(preferredWidth, availableWidth);

        var offsetTransform = _isCompactLayout ? _compactCenterOffsetTransform : _centerOffsetTransform;
        if (root is Border && offsetTransform is not null)
        {
            offsetTransform.X = (rightPadding - leftPadding) / 2d;
        }

        if (!double.IsFinite(centerWidth) || Math.Abs(center.Width - centerWidth) < 0.1d)
        {
            return;
        }

        center.Width = centerWidth;
    }

    private void SynchronizeXamlRoot(Window window)
    {
        var currentRoot = window.Content?.XamlRoot;
        if (ReferenceEquals(_attachedXamlRoot, currentRoot))
        {
            return;
        }

        if (_attachedXamlRoot is { } previousRoot)
        {
            previousRoot.Changed -= OnXamlRootChanged;
        }

        _attachedXamlRoot = currentRoot;
        if (currentRoot is not null)
        {
            currentRoot.Changed += OnXamlRootChanged;
            if (_attachedWindow is { } attachedWindow && _nativeTitleBar is { } nativeTitleBar)
            {
                UpdateNativeInsets(attachedWindow, nativeTitleBar);
            }
        }
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        if (_attachedWindow is { } window && _nativeTitleBar is { } nativeTitleBar)
        {
            UpdateNativeInsets(window, nativeTitleBar);
            UpdateInteractiveRegions();
        }
    }

    private void OnWindowActivated(object sender, WindowActivatedEventArgs args) => ApplyCaptionColors();

    private void OnThemeSettingsChanged(ThemeSettings sender, object args)
    {
        if (_attachedWindow?.DispatcherQueue is not { } dispatcherQueue)
        {
            return;
        }

        if (dispatcherQueue.HasThreadAccess)
        {
            ApplyCaptionColors();
        }
        else
        {
            dispatcherQueue.TryEnqueue(ApplyCaptionColors);
        }
    }

    private void OnWindowClosed(object sender, WindowEventArgs args) => Detach();

    private void ApplyCaptionColors()
    {
        if (_nativeTitleBar is not { } nativeTitleBar)
        {
            return;
        }

        if (_themeSettings?.HighContrast is true)
        {
            nativeTitleBar.BackgroundColor = null;
            nativeTitleBar.ForegroundColor = null;
            nativeTitleBar.InactiveBackgroundColor = null;
            nativeTitleBar.InactiveForegroundColor = null;
            nativeTitleBar.ButtonBackgroundColor = null;
            nativeTitleBar.ButtonInactiveBackgroundColor = null;
            nativeTitleBar.ButtonForegroundColor = null;
            nativeTitleBar.ButtonInactiveForegroundColor = null;
            return;
        }

        nativeTitleBar.BackgroundColor = ActiveCaptionBackgroundColor;
        nativeTitleBar.ForegroundColor = ActiveCaptionForegroundColor;
        nativeTitleBar.InactiveBackgroundColor = InactiveCaptionBackgroundColor;
        nativeTitleBar.InactiveForegroundColor = InactiveCaptionForegroundColor;
        nativeTitleBar.ButtonBackgroundColor = Color.FromArgb(0, 0, 0, 0);
        nativeTitleBar.ButtonInactiveBackgroundColor = Color.FromArgb(0, 0, 0, 0);
        nativeTitleBar.ButtonForegroundColor = ActiveCaptionForegroundColor;
        nativeTitleBar.ButtonInactiveForegroundColor = InactiveCaptionForegroundColor;
    }

    private void UpdateInteractiveRegions()
    {
        var window = _attachedWindow;
        var pointerSource = _nonClientPointerSource;
        var root = window?.Content?.XamlRoot;
        if (window is null || pointerSource is null)
        {
            return;
        }

        if (root is null)
        {
            if (_currentPassthroughRegions is not { Length: 0 })
            {
                pointerSource.ClearRegionRects(NonClientRegionKind.Passthrough);
                _currentPassthroughRegions = [];
            }

            return;
        }

        var scale = root.RasterizationScale;
        if (!double.IsFinite(scale) || scale <= 0)
        {
            return;
        }

        var regions = new List<RectInt32>(_interactiveParts.Length);
        foreach (var part in _interactiveParts)
        {
            if (part.Visibility != Visibility.Visible || part.XamlRoot != root ||
                part.ActualWidth <= 0 || part.ActualHeight <= 0)
            {
                continue;
            }

            var transform = part.TransformToVisual(null);
            var bounds = transform.TransformBounds(new Rect(0, 0, part.ActualWidth, part.ActualHeight));
            if (TryCreateRegion(bounds, scale, out var region))
            {
                regions.Add(region);
            }
        }

        if (_actionsOverflowFlyout is { IsOpen: true } &&
            _actionsOverflowContentPresenter is { } overflowContent &&
            overflowContent.XamlRoot == root && overflowContent.ActualWidth > 0 && overflowContent.ActualHeight > 0)
        {
            var transform = overflowContent.TransformToVisual(null);
            var bounds = transform.TransformBounds(new Rect(0, 0, overflowContent.ActualWidth, overflowContent.ActualHeight));
            if (TryCreateRegion(bounds, scale, out var region))
            {
                regions.Add(region);
            }
        }

        var nextRegions = regions.ToArray();
        if (_currentPassthroughRegions is { } current && current.AsSpan().SequenceEqual(nextRegions))
        {
            return;
        }

        if (nextRegions.Length == 0)
        {
            pointerSource.ClearRegionRects(NonClientRegionKind.Passthrough);
        }
        else
        {
            pointerSource.SetRegionRects(NonClientRegionKind.Passthrough, nextRegions);
        }

        _currentPassthroughRegions = nextRegions;
    }

    private static bool TryCreateRegion(Rect bounds, double scale, out RectInt32 region)
    {
        region = default;
        if (!double.IsFinite(bounds.X) || !double.IsFinite(bounds.Y) ||
            !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height) ||
            bounds.Width <= 0 || bounds.Height <= 0)
        {
            return false;
        }

        var x = (int)Math.Round(bounds.X * scale);
        var y = (int)Math.Round(bounds.Y * scale);
        var width = (int)Math.Round(bounds.Width * scale);
        var height = (int)Math.Round(bounds.Height * scale);
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        region = new RectInt32(_X: x, _Y: y, _Width: width, _Height: height);
        return true;
    }

    private static void RestorePassthroughRegions(
        InputNonClientPointerSource? pointerSource,
        RectInt32[]? previousRegions)
    {
        if (pointerSource is null)
        {
            return;
        }

        if (previousRegions is { Length: > 0 })
        {
            pointerSource.SetRegionRects(NonClientRegionKind.Passthrough, previousRegions);
        }
        else
        {
            pointerSource.ClearRegionRects(NonClientRegionKind.Passthrough);
        }
    }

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
