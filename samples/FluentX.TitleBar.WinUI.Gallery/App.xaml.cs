using Microsoft.UI.Xaml;

namespace FluentX.TitleBar.WinUI.Gallery;

/// <summary>Starts the WinUI gallery application.</summary>
public partial class App : Application
{
    /// <summary>Creates the initial gallery window.</summary>
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _ = args;
        new MainWindow().Activate();
    }
}
