using Microsoft.UI.Xaml;

namespace FluentX.TitleBar.WinUI.Gallery;

/// <summary>Hosts the WinUI title bar examples.</summary>
public sealed partial class MainWindow : Window
{
    /// <summary>Loads the stock title bar scenario and registers its drag region.</summary>
    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(NativeTitleBar);
    }
}
