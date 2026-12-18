using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NativeTitleBar = Microsoft.UI.Xaml.Controls.TitleBar;

namespace FluentX.TitleBar.WinUI.Controls;

/// <summary>Exposes the stock WinUI title bar through an assembly theme template.</summary>
public sealed class FluentTitleBar : Control
{
    private const string NativeTitleBarPartName = "PART_NativeTitleBar";
    private NativeTitleBar? _nativeTitleBar;
    private Window? _attachedWindow;

    /// <summary>Resolves the implicit style from the WinUI library's theme dictionary.</summary>
    public FluentTitleBar() => DefaultStyleKey = typeof(FluentTitleBar);

    /// <summary>Attaches the stock title bar to a standard window, returning false when customization is unsupported.</summary>
    public bool Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return Attach(window, AppWindowTitleBar.IsCustomizationSupported());
    }

    /// <summary>Attaches using the supplied capability result so native fallback can be verified.</summary>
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
        var previousHeightOption = appTitleBar.PreferredHeightOption;
        window.ExtendsContentIntoTitleBar = true;

        try
        {
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
            {
                appTitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
            }

            // The stock TitleBar template applies the native insets, so this host adds no duplicate padding.
            window.SetTitleBar(_nativeTitleBar);
            _attachedWindow = window;
            return true;
        }
        catch
        {
            appTitleBar.PreferredHeightOption = previousHeightOption;
            window.ExtendsContentIntoTitleBar = false;
            throw;
        }
    }

    /// <summary>Captures the stock WinUI TitleBar from the active control template.</summary>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _nativeTitleBar = GetTemplateChild(NativeTitleBarPartName) as NativeTitleBar;
    }

    /// <summary>Checks that this loaded control belongs to the specified host window.</summary>
    private bool IsHostedBy(Window window)
        => IsLoaded
            && window.Content is FrameworkElement content
            && ReferenceEquals(XamlRoot, content.XamlRoot);
}
