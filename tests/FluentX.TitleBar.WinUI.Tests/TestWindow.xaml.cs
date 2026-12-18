using Microsoft.UI.Xaml;

namespace FluentX.TitleBar.WinUI.Tests;

/// <summary>Provides a visible stock button for WinUI runner acceptance tests.</summary>
public sealed partial class TestWindow : Window
{
    /// <summary>Loads the test controls with the native title bar lifecycle enabled.</summary>
    public TestWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
    }
}
