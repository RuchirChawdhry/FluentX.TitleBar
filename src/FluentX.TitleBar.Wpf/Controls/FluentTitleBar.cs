using System.Windows;
using System.Windows.Controls;

namespace FluentX.TitleBar.Wpf.Controls;

/// <summary>Exposes the WPF title bar surface through the assembly's generic theme.</summary>
public sealed class FluentTitleBar : Control
{
    /// <summary>Resolves the implicit style from the WPF library's theme dictionary.</summary>
    static FluentTitleBar()
        => DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FluentTitleBar),
            new FrameworkPropertyMetadata(typeof(FluentTitleBar)));
}
