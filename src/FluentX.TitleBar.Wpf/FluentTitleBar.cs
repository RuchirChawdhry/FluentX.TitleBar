using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace FluentX.TitleBar.Wpf;

/// <summary>
/// A customizable title bar control for WPF applications.
/// </summary>
public class FluentTitleBar : Control
{
    private const int WmNcHitTest = 0x0084;
    private const int HtMaxButton = 9;
    private const string StateTransitionDurationResourceKey = "FluentXTitleBar.StateTransitionDuration";
    private static readonly TimeSpan StateTransitionDuration = TimeSpan.FromMilliseconds(120);
    private static readonly DependencyPropertyDescriptor? ResizeModeDescriptor =
        DependencyPropertyDescriptor.FromProperty(Window.ResizeModeProperty, typeof(Window));

    private Window? _attachedWindow;
    private WindowChrome? _previousWindowChrome;
    private WindowChrome? _appliedWindowChrome;
    private HwndSource? _windowSource;
    private Thickness _resizableBorderThickness;
    private WindowStyle _previousWindowStyle;
    private Button? _minimizeButton;
    private Button? _maximizeButton;
    private Button? _closeButton;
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
    private FrameworkElement? _centerContentPresenter;
    private FrameworkElement? _compactCenterContentPresenter;
    private ContentPresenter? _actionsContentPresenter;
    private Button? _actionsOverflowButton;
    private Popup? _actionsOverflowPopup;
    private ContentPresenter? _actionsOverflowContentPresenter;
    private bool _isCompactLayout;
    private bool _isCommandBarOpen;
    private bool _isInputHooked;
    private IInputElement? _previousFocusedElement;

    static FluentTitleBar() => DefaultStyleKeyProperty.OverrideMetadata(
        typeof(FluentTitleBar), new FrameworkPropertyMetadata(typeof(FluentTitleBar)));

    /// <summary>Initializes the title bar's system-aware state transition resources.</summary>
    public FluentTitleBar()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        UpdateStateTransitionDuration();
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
        UpdateStateTransitionDuration();
        UpdateHighContrastResources();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args) =>
        SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;

    private void OnSystemParametersChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(SystemParameters.ClientAreaAnimation))
        {
            UpdateStateTransitionDuration();
        }

        if (args.PropertyName is nameof(SystemParameters.HighContrast))
        {
            SetValue(IsHighContrastEnabledPropertyKey, SystemParameters.HighContrast);
            UpdateHighContrastResources();
        }
    }

    private void UpdateStateTransitionDuration() =>
        Resources[StateTransitionDurationResourceKey] = new Duration(
            SystemParameters.ClientAreaAnimation ? StateTransitionDuration : TimeSpan.Zero);

    private void UpdateHighContrastResources()
    {
        if (SystemParameters.HighContrast)
        {
            Resources["FluentXTitleBar.CaptionButtonHoverColor"] = SystemColors.HighlightColor;
            Resources["FluentXTitleBar.CaptionButtonPressedColor"] = SystemColors.HighlightColor;
            Resources["FluentXTitleBar.CloseButtonHoverColor"] = SystemColors.HighlightColor;
            Resources["FluentXTitleBar.CloseButtonPressedColor"] = SystemColors.HighlightColor;
        }
        else
        {
            Resources.Remove("FluentXTitleBar.CaptionButtonHoverColor");
            Resources.Remove("FluentXTitleBar.CaptionButtonPressedColor");
            Resources.Remove("FluentXTitleBar.CloseButtonHoverColor");
            Resources.Remove("FluentXTitleBar.CloseButtonPressedColor");
        }
    }

    private static readonly DependencyPropertyKey IsHighContrastEnabledPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsHighContrastEnabled), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(SystemParameters.HighContrast));

    public static readonly DependencyProperty IsHighContrastEnabledProperty = IsHighContrastEnabledPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsAttachedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsAttached), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty IsAttachedProperty = IsAttachedPropertyKey.DependencyProperty;

    /// <summary>Gets whether the system high contrast theme is enabled.</summary>
    public bool IsHighContrastEnabled => (bool)GetValue(IsHighContrastEnabledProperty);

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(FluentTitleBar), new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty AppContentProperty = DependencyProperty.Register(
        nameof(AppContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty IconSourceProperty = DependencyProperty.Register(
        nameof(IconSource), typeof(ImageSource), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty AppMenuCommandProperty = DependencyProperty.Register(
        nameof(AppMenuCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty NavigationContentProperty = DependencyProperty.Register(
        nameof(NavigationContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty TabsContentProperty = DependencyProperty.Register(
        nameof(TabsContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null, OnAdaptiveContentChanged));

    public static readonly DependencyProperty CenterContentProperty = DependencyProperty.Register(
        nameof(CenterContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null, OnAdaptiveContentChanged));

    public static readonly DependencyProperty CompactCenterContentProperty = DependencyProperty.Register(
        nameof(CompactCenterContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null, OnAdaptiveContentChanged));

    public static readonly DependencyProperty ShowCenterContentProperty = DependencyProperty.Register(
        nameof(ShowCenterContent), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(true, OnAdaptiveContentChanged));

    public static readonly DependencyProperty IsCommandBarShortcutEnabledProperty = DependencyProperty.Register(
        nameof(IsCommandBarShortcutEnabled), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(true));

    public static readonly DependencyProperty CommandBarFocusCommandProperty = DependencyProperty.Register(
        nameof(CommandBarFocusCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty CommandBarDismissCommandProperty = DependencyProperty.Register(
        nameof(CommandBarDismissCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty ActionsContentProperty = DependencyProperty.Register(
        nameof(ActionsContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null, OnAdaptiveContentChanged));

    public static readonly DependencyProperty QuickActionsContentProperty = DependencyProperty.Register(
        nameof(QuickActionsContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null, OnQuickActionsSlotChanged));

    public static readonly DependencyProperty QuickActionsIconProperty = DependencyProperty.Register(
        nameof(QuickActionsIcon), typeof(ImageSource), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty SettingsContentProperty = DependencyProperty.Register(
        nameof(SettingsContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null, OnSettingsSlotChanged));

    public static readonly DependencyProperty ShowSidebarToggleProperty = DependencyProperty.Register(
        nameof(ShowSidebarToggle), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty IsSidebarOpenProperty = DependencyProperty.Register(
        nameof(IsSidebarOpen), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnIsSidebarOpenChanged));

    public static readonly DependencyProperty ShowQuickActionsProperty = DependencyProperty.Register(
        nameof(ShowQuickActions), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(true, OnQuickActionsSlotChanged));

    public static readonly DependencyProperty ShowSettingsProperty = DependencyProperty.Register(
        nameof(ShowSettings), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(true, OnSettingsSlotChanged));

    public static readonly DependencyProperty WindowMenuCommandProperty = DependencyProperty.Register(
        nameof(WindowMenuCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null, OnWindowMenuCommandChanged));

    public static readonly DependencyProperty SidebarToggleCommandProperty = DependencyProperty.Register(
        nameof(SidebarToggleCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty QuickActionsCommandProperty = DependencyProperty.Register(
        nameof(QuickActionsCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null, OnQuickActionsSlotChanged));

    public static readonly DependencyProperty SettingsCommandProperty = DependencyProperty.Register(
        nameof(SettingsCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null, OnSettingsSlotChanged));

    public static readonly DependencyProperty CenterWidthRatioProperty = DependencyProperty.Register(
        nameof(CenterWidthRatio), typeof(double), typeof(FluentTitleBar), new FrameworkPropertyMetadata(0.4d, OnCenterWidthSettingsChanged));

    public static readonly DependencyProperty CenterMinWidthProperty = DependencyProperty.Register(
        nameof(CenterMinWidth), typeof(double), typeof(FluentTitleBar), new FrameworkPropertyMetadata(240d, OnCenterWidthSettingsChanged));

    public static readonly DependencyProperty CenterMaxWidthProperty = DependencyProperty.Register(
        nameof(CenterMaxWidth), typeof(double), typeof(FluentTitleBar), new FrameworkPropertyMetadata(600d, OnCenterWidthSettingsChanged));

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

    /// <summary>Gets whether this title bar is attached to a window.</summary>
    public bool IsAttached => (bool)GetValue(IsAttachedProperty);

    /// <summary>Gets or sets the title text.</summary>
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    /// <summary>Gets or sets content displayed beside the application emblem.</summary>
    public object? AppContent { get => GetValue(AppContentProperty); set => SetValue(AppContentProperty, value); }

    /// <summary>Gets or sets the image used for the application emblem.</summary>
    public ImageSource? IconSource { get => (ImageSource?)GetValue(IconSourceProperty); set => SetValue(IconSourceProperty, value); }

    /// <summary>Gets or sets the command opened by the application menu button.</summary>
    public ICommand? AppMenuCommand { get => (ICommand?)GetValue(AppMenuCommandProperty); set => SetValue(AppMenuCommandProperty, value); }

    /// <summary>Gets or sets content displayed in the navigation slot.</summary>
    public object? NavigationContent { get => GetValue(NavigationContentProperty); set => SetValue(NavigationContentProperty, value); }

    /// <summary>Gets or sets inline tab content.</summary>
    public object? TabsContent { get => GetValue(TabsContentProperty); set => SetValue(TabsContentProperty, value); }

    /// <summary>Gets or sets content displayed in the centered command field.</summary>
    public object? CenterContent { get => GetValue(CenterContentProperty); set => SetValue(CenterContentProperty, value); }

    /// <summary>Gets or sets content displayed in the compact centered command field.</summary>
    public object? CompactCenterContent { get => GetValue(CompactCenterContentProperty); set => SetValue(CompactCenterContentProperty, value); }

    /// <summary>Gets or sets whether centered command field content is shown.</summary>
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
    public ImageSource? QuickActionsIcon { get => (ImageSource?)GetValue(QuickActionsIconProperty); set => SetValue(QuickActionsIconProperty, value); }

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

    /// <summary>Gets or sets the command for Settings.</summary>
    public ICommand? SettingsCommand { get => (ICommand?)GetValue(SettingsCommandProperty); set => SetValue(SettingsCommandProperty, value); }

    /// <summary>Gets or sets the requested center slot width as a fraction of the available width.</summary>
    public double CenterWidthRatio { get => (double)GetValue(CenterWidthRatioProperty); set => SetValue(CenterWidthRatioProperty, value); }

    /// <summary>Gets or sets the minimum width of the center slot in device-independent pixels.</summary>
    public double CenterMinWidth { get => (double)GetValue(CenterMinWidthProperty); set => SetValue(CenterMinWidthProperty, value); }

    /// <summary>Gets or sets the maximum width of the center slot in device-independent pixels.</summary>
    public double CenterMaxWidth { get => (double)GetValue(CenterMaxWidthProperty); set => SetValue(CenterMaxWidthProperty, value); }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.Property == HeightProperty && _appliedWindowChrome is { } chrome)
        {
            chrome.CaptionHeight = GetCaptionHeight();
        }
    }

    /// <summary>Attaches this title bar to a window without requiring a window subclass.</summary>
    /// <param name="window">The window whose title bar and resize border this control will manage.</param>
    public void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (!Dispatcher.CheckAccess() || !window.Dispatcher.CheckAccess())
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

        var previousWindowChrome = WindowChrome.GetWindowChrome(window);
        var appliedWindowChrome = previousWindowChrome?.CloneCurrentValue() as WindowChrome ?? new WindowChrome();
        var previousWindowStyle = window.WindowStyle;
        var captionHeight = GetCaptionHeight();

        appliedWindowChrome.CaptionHeight = captionHeight;
        if (previousWindowChrome is null)
        {
            appliedWindowChrome.ResizeBorderThickness = SystemParameters.WindowResizeBorderThickness;
            appliedWindowChrome.GlassFrameThickness = new Thickness(0);
        }

        var resizableBorderThickness = appliedWindowChrome.ResizeBorderThickness;
        appliedWindowChrome.ResizeBorderThickness = IsResizable(window.ResizeMode)
            ? resizableBorderThickness
            : new Thickness(0);
        appliedWindowChrome.UseAeroCaptionButtons = false;

        try
        {
            window.SetCurrentValue(Window.WindowStyleProperty, WindowStyle.None);
            window.SetCurrentValue(WindowChrome.WindowChromeProperty, appliedWindowChrome);
            window.Closed += OnAttachedWindowClosed;
            window.SourceInitialized += OnWindowSourceInitialized;
            LayoutUpdated += OnLayoutUpdated;
            InputManager.Current.PreProcessInput += OnPreProcessInput;
            _isInputHooked = true;
            ResizeModeDescriptor?.AddValueChanged(window, OnResizeModeChanged);

            _attachedWindow = window;
            _previousWindowChrome = previousWindowChrome;
            _appliedWindowChrome = appliedWindowChrome;
            _resizableBorderThickness = resizableBorderThickness;
            _previousWindowStyle = previousWindowStyle;
            SetValue(IsAttachedPropertyKey, true);
            AttachWindowSource(window);
        }
        catch
        {
            window.Closed -= OnAttachedWindowClosed;
            window.SourceInitialized -= OnWindowSourceInitialized;
            LayoutUpdated -= OnLayoutUpdated;
            if (_isInputHooked)
            {
                InputManager.Current.PreProcessInput -= OnPreProcessInput;
                _isInputHooked = false;
            }

            ResizeModeDescriptor?.RemoveValueChanged(window, OnResizeModeChanged);
            DetachWindowSource();
            _attachedWindow = null;
            _previousWindowChrome = null;
            _appliedWindowChrome = null;
            window.SetCurrentValue(WindowChrome.WindowChromeProperty, previousWindowChrome);
            window.SetCurrentValue(Window.WindowStyleProperty, previousWindowStyle);
            SetValue(IsAttachedPropertyKey, false);
            throw;
        }
    }

    /// <summary>Restores the window style and chrome captured by <see cref="Attach(Window)"/>.</summary>
    public void Detach()
    {
        var window = _attachedWindow;
        if (window is null)
        {
            return;
        }

        if (!window.Dispatcher.CheckAccess())
        {
            throw new InvalidOperationException("The title bar must be detached on the window's UI thread.");
        }

        window.Closed -= OnAttachedWindowClosed;
        window.SourceInitialized -= OnWindowSourceInitialized;
        LayoutUpdated -= OnLayoutUpdated;
        if (_isInputHooked)
        {
            InputManager.Current.PreProcessInput -= OnPreProcessInput;
            _isInputHooked = false;
        }

        ResizeModeDescriptor?.RemoveValueChanged(window, OnResizeModeChanged);
        DetachWindowSource();
        window.SetCurrentValue(WindowChrome.WindowChromeProperty, _previousWindowChrome);
        window.SetCurrentValue(Window.WindowStyleProperty, _previousWindowStyle);

        _attachedWindow = null;
        _previousWindowChrome = null;
        _appliedWindowChrome = null;
        _resizableBorderThickness = default;
        _isCommandBarOpen = false;
        _previousFocusedElement = null;
        SetValue(IsAttachedPropertyKey, false);
    }

    /// <summary>Handles command bar shortcuts only while this title bar's window is active.</summary>
    private void OnPreProcessInput(object sender, PreProcessInputEventArgs args)
    {
        if (args.StagingItem.Input is not KeyEventArgs keyArgs || !keyArgs.IsDown ||
            _attachedWindow is not { IsActive: true, IsVisible: true } window ||
            !IsCommandBarShortcutEnabled || !IsVisible || !IsEnabled || !ShowCenterContent)
        {
            return;
        }

        if (keyArgs.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
        {
            keyArgs.Handled = TryFocusCommandBar();
            return;
        }

        if (keyArgs.Key == Key.Escape && _isCommandBarOpen)
        {
            keyArgs.Handled = TryDismissCommandBar();
        }
    }

    /// <summary>Focuses the active command field or delegates focus to the host.</summary>
    private bool TryFocusCommandBar()
    {
        var compact = _isCompactLayout;
        if (!IsCommandBarAvailable(compact))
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
            _previousFocusedElement = Keyboard.FocusedElement;
        }

        if (focusCommand is not null)
        {
            focusCommand.Execute(compact);
            _isCommandBarOpen = true;
            return true;
        }

        if (target is null || Keyboard.Focus(target) is null)
        {
            if (!wasOpen)
            {
                _previousFocusedElement = null;
            }

            return false;
        }

        if (target is TextBoxBase textBox)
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
        if (previousFocusedElement is not null && _attachedWindow is { IsVisible: true } window)
        {
            window.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (window.IsVisible && window.IsActive)
                {
                    Keyboard.Focus(previousFocusedElement);
                }
            }));
        }

        return true;
    }

    /// <summary>Checks that the active command field is visible and available for keyboard focus.</summary>
    private bool IsCommandBarAvailable(bool compact)
    {
        var presenter = compact ? _compactCenterContentPresenter : _centerContentPresenter;
        return _attachedWindow is { IsActive: true, IsVisible: true } &&
            IsVisible && IsEnabled && ShowCenterContent &&
            presenter is { Visibility: Visibility.Visible, IsVisible: true };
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
            if (child is TextBoxBase textBox && textBox.IsVisible && textBox.IsEnabled && textBox.Focusable)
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
            if (child is UIElement element && element.IsVisible && element.IsEnabled && element.Focusable)
            {
                return element;
            }

            var nested = FindFocusableElement(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    /// <summary>Applies the template and reconnects caption and hit-test parts.</summary>
    public override void OnApplyTemplate()
    {
        UnhookCaptionButtons();
        base.OnApplyTemplate();

        _minimizeButton = GetTemplateChild("PART_MinimizeButton") as Button;
        _maximizeButton = GetTemplateChild("PART_MaximizeButton") as Button;
        _closeButton = GetTemplateChild("PART_CloseButton") as Button;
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
        _centerContentPresenter = GetTemplateChild("PART_CenterContent") as FrameworkElement;
        _compactCenterContentPresenter = GetTemplateChild("PART_CompactCenterContent") as FrameworkElement;
        _actionsContentPresenter = GetTemplateChild("PART_ActionsContent") as ContentPresenter;
        _actionsOverflowButton = GetTemplateChild("PART_ActionsOverflowButton") as Button;
        _actionsOverflowPopup = GetTemplateChild("PART_ActionsOverflowPopup") as Popup;
        _actionsOverflowContentPresenter = GetTemplateChild("PART_ActionsOverflowContent") as ContentPresenter;
        if (_sidebarToggleButton is { } sidebarToggle)
        {
            sidebarToggle.Click += OnSidebarToggleClick;
        }

        if (_actionsOverflowButton is { } actionsOverflowButton)
        {
            actionsOverflowButton.Click += OnActionsOverflowClick;
        }

        if (_actionsOverflowPopup is { } actionsOverflowPopup)
        {
            actionsOverflowPopup.PlacementTarget = _actionsOverflowButton;
        }

        UpdateSidebarTogglePresentation();
        UpdateQuickActionsPresentation();
        UpdateSettingsPresentation();
        UpdateAdaptiveLayout();

        HookContentPart("PART_AppMenuButton");
        HookContentPart("PART_AppContent");
        HookContentPart("PART_Title");
        HookContentPart("PART_SidebarToggle");
        HookContentPart("PART_NavigationContent");
        HookContentPart("PART_TabsContent");
        HookContentPart("PART_TabsViewport");
        HookContentPart("PART_CenterContent");
        HookContentPart("PART_CompactCenterContent");
        HookContentPart("PART_ActionsContent");
        HookContentPart("PART_ActionsOverflowButton");
        HookContentPart("PART_ActionsOverflowContent");
        HookContentPart("PART_QuickActionsContent");
        HookContentPart("PART_QuickActionsButton");
        HookContentPart("PART_SettingsContent");
        HookContentPart("PART_SettingsButton");

        HookCaptionButton(_minimizeButton, OnMinimizeClick);
        HookCaptionButton(_maximizeButton, OnMaximizeRestoreClick);
        HookCaptionButton(_closeButton, OnCloseClick);
        if (_attachedWindow is { } window)
        {
            AttachWindowSource(window);
        }
    }

    private static bool IsResizable(ResizeMode resizeMode) =>
        resizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip;

    private void OnResizeModeChanged(object? sender, EventArgs e)
    {
        if (_attachedWindow is { } window && _appliedWindowChrome is { } chrome)
        {
            chrome.ResizeBorderThickness = IsResizable(window.ResizeMode)
                ? _resizableBorderThickness
                : new Thickness(0);
        }
    }

    private void OnWindowSourceInitialized(object? sender, EventArgs e)
    {
        if (sender is Window window)
        {
            AttachWindowSource(window);
        }
    }

    private void AttachWindowSource(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        var source = HwndSource.FromHwnd(handle);
        if (ReferenceEquals(_windowSource, source))
        {
            return;
        }

        DetachWindowSource();
        _windowSource = source;
        _windowSource?.AddHook(WindowProcedure);
    }

    private void DetachWindowSource()
    {
        _windowSource?.RemoveHook(WindowProcedure);
        _windowSource = null;
    }

    private IntPtr WindowProcedure(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != WmNcHitTest || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) ||
            _attachedWindow is not { } window || !IsResizable(window.ResizeMode) ||
            _maximizeButton is not { IsEnabled: true, IsVisible: true } button ||
            button.ActualWidth <= 0 || button.ActualHeight <= 0)
        {
            return IntPtr.Zero;
        }

        var packedPoint = lParam.ToInt64();
        var screenPoint = new Point(
            unchecked((short)(packedPoint & 0xffff)),
            unchecked((short)(packedPoint >> 16)));

        try
        {
            var topLeft = button.PointToScreen(new Point(0, 0));
            var bottomRight = button.PointToScreen(new Point(button.ActualWidth, button.ActualHeight));
            if (new Rect(topLeft, bottomRight).Contains(screenPoint))
            {
                handled = true;
                return new IntPtr(HtMaxButton);
            }
        }
        catch (InvalidOperationException)
        {
            // The template can be disconnected while WPF is rebuilding the visual tree.
        }

        return IntPtr.Zero;
    }

    private double GetCaptionHeight()
    {
        if (double.IsFinite(Height) && Height > 0)
        {
            return Height;
        }

        return double.IsFinite(ActualHeight) && ActualHeight > 0 ? ActualHeight : 48d;
    }

    private static void HookCaptionButton(Button? button, RoutedEventHandler handler)
    {
        if (button is null)
        {
            return;
        }

        WindowChrome.SetIsHitTestVisibleInChrome(button, true);
        button.Click += handler;
    }

    private void OnSidebarToggleClick(object sender, RoutedEventArgs args) =>
        SetCurrentValue(IsSidebarOpenProperty, !IsSidebarOpen);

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
            System.Windows.Automation.AutomationProperties.SetName(button, label);
            button.ToolTip = label;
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

    /// <summary>Reapplies width-based layout after WPF measures the template.</summary>
    private void OnLayoutUpdated(object? sender, EventArgs args) => UpdateAdaptiveLayout();

    /// <summary>Toggles the popup that holds overflowed actions.</summary>
    private void OnActionsOverflowClick(object sender, RoutedEventArgs args)
    {
        if (_actionsOverflowPopup is { } popup)
        {
            popup.IsOpen = !popup.IsOpen;
        }
    }

    /// <summary>Applies width-based navigation, tab, action, and center-content changes.</summary>
    private void UpdateAdaptiveLayout()
    {
        if (_layoutRoot is not { } root || !double.IsFinite(root.ActualWidth) || root.ActualWidth <= 0)
        {
            return;
        }

        var availableWidth = root.ActualWidth;
        _isCompactLayout = availableWidth < 880d && CompactCenterContent is not null;

        if (_optionalNavigation is { } optionalNavigation)
        {
            var visibility = availableWidth < 700d ? Visibility.Collapsed : Visibility.Visible;
            if (optionalNavigation.Visibility != visibility)
            {
                optionalNavigation.Visibility = visibility;
            }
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
            if (_actionsContentPresenter is { } actionsContentPresenter && actionsContentPresenter.Content is not null)
            {
                actionsContentPresenter.Content = null;
            }

            if (_actionsOverflowContentPresenter is { } overflowContentPresenter &&
                !ReferenceEquals(overflowContentPresenter.Content, ActionsContent))
            {
                overflowContentPresenter.Content = ActionsContent;
            }
        }
        else
        {
            if (_actionsOverflowPopup is { IsOpen: true } popup)
            {
                popup.IsOpen = false;
            }

            if (_actionsOverflowContentPresenter is { Content: not null } overflowContentPresenter)
            {
                overflowContentPresenter.Content = null;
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

        var minWidth = double.IsFinite(CenterMinWidth) ? Math.Max(0d, CenterMinWidth) : 240d;
        var maxWidth = double.IsFinite(CenterMaxWidth) ? Math.Max(minWidth, CenterMaxWidth) : Math.Max(minWidth, 600d);
        var ratio = double.IsFinite(CenterWidthRatio) ? Math.Clamp(CenterWidthRatio, 0d, 1d) : 0.4d;
        var preferredWidth = Math.Clamp(root.ActualWidth * ratio, minWidth, maxWidth);
        var widestNeighbor = Math.Max(_leftContent?.DesiredSize.Width ?? 0d, _rightContent?.DesiredSize.Width ?? 0d);
        var availableWidth = Math.Max(0d, root.ActualWidth - 2d * widestNeighbor);
        var centerWidth = Math.Min(preferredWidth, availableWidth);

        if (!double.IsFinite(centerWidth) || Math.Abs(center.Width - centerWidth) < 0.1d)
        {
            return;
        }

        center.Width = centerWidth;
    }

    private void HookContentPart(string partName)
    {
        if (GetTemplateChild(partName) is FrameworkElement element)
        {
            WindowChrome.SetIsHitTestVisibleInChrome(element, true);
        }
    }

    private void UnhookCaptionButtons()
    {
        if (_minimizeButton is not null)
        {
            _minimizeButton.Click -= OnMinimizeClick;
        }

        if (_maximizeButton is not null)
        {
            _maximizeButton.Click -= OnMaximizeRestoreClick;
        }

        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseClick;
        }

        if (_sidebarToggleButton is not null)
        {
            _sidebarToggleButton.Click -= OnSidebarToggleClick;
        }

        if (_actionsOverflowButton is not null)
        {
            _actionsOverflowButton.Click -= OnActionsOverflowClick;
        }

        if (_actionsOverflowPopup is { } popup)
        {
            popup.IsOpen = false;
        }

        if (_actionsContentPresenter is { } actionsContentPresenter)
        {
            actionsContentPresenter.Content = null;
        }

        if (_actionsOverflowContentPresenter is { } overflowContentPresenter)
        {
            overflowContentPresenter.Content = null;
        }

        _minimizeButton = null;
        _maximizeButton = null;
        _closeButton = null;
        _sidebarToggleButton = null;
        _sidebarToggleGlyph = null;
        _optionalNavigation = null;
        _tabsViewport = null;
        _centerContentPresenter = null;
        _compactCenterContentPresenter = null;
        _actionsContentPresenter = null;
        _actionsOverflowButton = null;
        _actionsOverflowPopup = null;
        _actionsOverflowContentPresenter = null;
        _isCompactLayout = false;
    }

    private void OnAttachedWindowClosed(object? sender, EventArgs e) => Detach();

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
    {
        if (_attachedWindow is { } window && window.ResizeMode != ResizeMode.NoResize)
        {
            SystemCommands.MinimizeWindow(window);
        }
    }

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
    {
        if (_attachedWindow is not { } window)
        {
            return;
        }

        if (window.WindowState == WindowState.Maximized)
        {
            SystemCommands.RestoreWindow(window);
        }
        else if (window.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip)
        {
            SystemCommands.MaximizeWindow(window);
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        if (_attachedWindow is { } window)
        {
            SystemCommands.CloseWindow(window);
        }
    }
}
