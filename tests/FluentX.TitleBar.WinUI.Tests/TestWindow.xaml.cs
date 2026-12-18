using Microsoft.UI.Xaml;

namespace FluentX.TitleBar.WinUI.Tests;

/// <summary>Provides a visible stock button for WinUI runner acceptance tests.</summary>
public sealed partial class TestWindow : Window
{
    /// <summary>Loads the XAML button used by the UI runner test.</summary>
    public TestWindow() => InitializeComponent();
}
