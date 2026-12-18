using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NativeTitleBar = Microsoft.UI.Xaml.Controls.TitleBar;

namespace FluentX.TitleBar.WinUI.Controls;

/// <summary>Attaches the stock WinUI title bar and restores its host window when detached.</summary>
public sealed class FluentTitleBar : Control
{
    private const string NativeTitleBarPartName = "PART_NativeTitleBar";
    private NativeTitleBar? _nativeTitleBar;
    private NativeTitleBar? _attachedTitleBar;
    private Window? _attachedWindow;
    private TitleBarHeightOption _originalHeightOption;
    private bool _originalExtendsContentIntoTitleBar;
    private bool _changedHeightOption;
    private bool _changedExtension;

    /// <summary>Resolves the implicit style from the WinUI library's theme dictionary.</summary>
    public FluentTitleBar() => DefaultStyleKey = typeof(FluentTitleBar);

    /// <summary>Attaches the stock title bar to a standard window, returning false when unsupported.</summary>
    public bool Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return Attach(window, AppWindowTitleBar.IsCustomizationSupported());
    }

    /// <summary>Attaches using the supplied capability result so native fallback remains testable.</summary>
    internal bool Attach(Window window, bool customizationSupported)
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

        if (window.ExtendsContentIntoTitleBar)
        {
            throw new InvalidOperationException(
                "The host window already extends content into its title bar and may have conflicting custom chrome.");
        }

        if (!customizationSupported)
        {
            return false;
        }

        ApplyTemplate();
        if (_nativeTitleBar is null)
        {
            throw new InvalidOperationException(
                $"The FluentTitleBar template must include a native TitleBar named {NativeTitleBarPartName}.");
        }

        if (!IsHostedBy(window))
        {
            throw new InvalidOperationException("The FluentTitleBar must be loaded in the host window before attachment.");
        }

        var appTitleBar = window.AppWindow.TitleBar;
        var originalHeightOption = appTitleBar.PreferredHeightOption;
        var originalExtension = window.ExtendsContentIntoTitleBar;
        var changeHeightOption = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)
            && originalHeightOption != TitleBarHeightOption.Tall;
        var changeExtension = !originalExtension;
        var titleBarAssignmentStarted = false;
        var closedHandlerAdded = false;

        try
        {
            if (changeExtension)
            {
                window.ExtendsContentIntoTitleBar = true;
            }

            if (changeHeightOption)
            {
                appTitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
            }

            // The stock TitleBar template applies the native insets, so this host adds no duplicate padding.
            titleBarAssignmentStarted = true;
            window.SetTitleBar(_nativeTitleBar);
            window.Closed += OnWindowClosed;
            closedHandlerAdded = true;

            _attachedWindow = window;
            _attachedTitleBar = _nativeTitleBar;
            _originalHeightOption = originalHeightOption;
            _originalExtendsContentIntoTitleBar = originalExtension;
            _changedHeightOption = changeHeightOption;
            _changedExtension = changeExtension;
            return true;
        }
        catch
        {
            if (closedHandlerAdded)
            {
                window.Closed -= OnWindowClosed;
            }

            if (titleBarAssignmentStarted)
            {
                window.SetTitleBar(null);
            }

            if (changeHeightOption && appTitleBar.PreferredHeightOption == TitleBarHeightOption.Tall)
            {
                appTitleBar.PreferredHeightOption = originalHeightOption;
            }

            if (changeExtension && window.ExtendsContentIntoTitleBar)
            {
                window.ExtendsContentIntoTitleBar = originalExtension;
            }

            throw;
        }
    }

    /// <summary>Detaches native title bar behavior and permits attachment to another window.</summary>
    public void Detach() => ReleaseAttachment(restoreWindowState: true);

    /// <summary>Releases window ownership when its native host has closed.</summary>
    private void OnWindowClosed(object sender, WindowEventArgs args)
        => ReleaseAttachment(restoreWindowState: false);

    /// <summary>Captures the stock TitleBar part and releases attachment when its template is replaced.</summary>
    protected override void OnApplyTemplate()
    {
        var previousTitleBar = _nativeTitleBar;
        base.OnApplyTemplate();
        _nativeTitleBar = GetTemplateChild(NativeTitleBarPartName) as NativeTitleBar;
        if (_attachedWindow is not null && !ReferenceEquals(previousTitleBar, _nativeTitleBar))
        {
            Detach();
        }
    }

    /// <summary>Checks that this loaded control belongs to the specified host window.</summary>
    private bool IsHostedBy(Window window)
        => IsLoaded
            && window.Content is FrameworkElement content
            && ReferenceEquals(XamlRoot, content.XamlRoot);

    /// <summary>Removes owned handlers and restores only state changed by this control.</summary>
    private void ReleaseAttachment(bool restoreWindowState)
    {
        var window = _attachedWindow;
        if (window is null)
        {
            return;
        }

        window.Closed -= OnWindowClosed;
        try
        {
            if (restoreWindowState)
            {
                window.SetTitleBar(null);
                if (_changedHeightOption
                    && window.AppWindow.TitleBar.PreferredHeightOption == TitleBarHeightOption.Tall)
                {
                    window.AppWindow.TitleBar.PreferredHeightOption = _originalHeightOption;
                }

                if (_changedExtension && window.ExtendsContentIntoTitleBar)
                {
                    window.ExtendsContentIntoTitleBar = _originalExtendsContentIntoTitleBar;
                }
            }
        }
        finally
        {
            _attachedWindow = null;
            _attachedTitleBar = null;
            _changedHeightOption = false;
            _changedExtension = false;
        }
    }
}
