using Microsoft.UI.Xaml;

namespace FluentX.TitleBar.WinUI.Gallery;

/// <summary>Starts the WinUI gallery application.</summary>
public partial class App : Application
{
    private MainWindow? _window;

    /// <summary>Loads application resources before the first window starts.</summary>
    public App() => InitializeComponent();

    /// <summary>Creates the initial gallery window.</summary>
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _ = args;
        _window = new MainWindow();
        _window.Activate();
    }
}
