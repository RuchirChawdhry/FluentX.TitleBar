using Microsoft.UI.Xaml.Controls;

namespace FluentX.TitleBar.WinUI.Controls;

/// <summary>Exposes the stock WinUI title bar through an assembly theme template.</summary>
public sealed class FluentTitleBar : Control
{
    /// <summary>Resolves the implicit style from the WinUI library's theme dictionary.</summary>
    public FluentTitleBar() => DefaultStyleKey = typeof(FluentTitleBar);
}
