using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FluentX.TitleBar.Wpf;

/// <summary>
/// A customizable title bar control for WPF applications.
/// </summary>
public class FluentTitleBar : Control
{
    static FluentTitleBar() => DefaultStyleKeyProperty.OverrideMetadata(
        typeof(FluentTitleBar), new FrameworkPropertyMetadata(typeof(FluentTitleBar)));

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(FluentTitleBar), new FrameworkPropertyMetadata(string.Empty));

    public static readonly DependencyProperty AppContentProperty = DependencyProperty.Register(
        nameof(AppContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty NavigationContentProperty = DependencyProperty.Register(
        nameof(NavigationContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty TabsContentProperty = DependencyProperty.Register(
        nameof(TabsContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty CenterContentProperty = DependencyProperty.Register(
        nameof(CenterContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty ActionsContentProperty = DependencyProperty.Register(
        nameof(ActionsContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty QuickActionsContentProperty = DependencyProperty.Register(
        nameof(QuickActionsContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty SettingsContentProperty = DependencyProperty.Register(
        nameof(SettingsContent), typeof(object), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty ShowSidebarToggleProperty = DependencyProperty.Register(
        nameof(ShowSidebarToggle), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty IsSidebarOpenProperty = DependencyProperty.Register(
        nameof(IsSidebarOpen), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty ShowQuickActionsProperty = DependencyProperty.Register(
        nameof(ShowQuickActions), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(true));

    public static readonly DependencyProperty ShowSettingsProperty = DependencyProperty.Register(
        nameof(ShowSettings), typeof(bool), typeof(FluentTitleBar), new FrameworkPropertyMetadata(true));

    public static readonly DependencyProperty WindowMenuCommandProperty = DependencyProperty.Register(
        nameof(WindowMenuCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty SidebarToggleCommandProperty = DependencyProperty.Register(
        nameof(SidebarToggleCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty QuickActionsCommandProperty = DependencyProperty.Register(
        nameof(QuickActionsCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty SettingsCommandProperty = DependencyProperty.Register(
        nameof(SettingsCommand), typeof(ICommand), typeof(FluentTitleBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty CenterWidthRatioProperty = DependencyProperty.Register(
        nameof(CenterWidthRatio), typeof(double), typeof(FluentTitleBar), new FrameworkPropertyMetadata(0.4d));

    public static readonly DependencyProperty CenterMinWidthProperty = DependencyProperty.Register(
        nameof(CenterMinWidth), typeof(double), typeof(FluentTitleBar), new FrameworkPropertyMetadata(240d));

    public static readonly DependencyProperty CenterMaxWidthProperty = DependencyProperty.Register(
        nameof(CenterMaxWidth), typeof(double), typeof(FluentTitleBar), new FrameworkPropertyMetadata(600d));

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
}
