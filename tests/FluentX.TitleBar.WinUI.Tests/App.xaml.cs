using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;

namespace FluentX.TitleBar.WinUI.Tests;

/// <summary>Hosts the WinUI contract test runner on a real application dispatcher.</summary>
public partial class App : Application
{
    private Window? _window;

    /// <summary>Exposes the active test window to the in-process UI contract suite.</summary>
    internal static Window? TestWindow { get; private set; }

    /// <summary>Initializes the WinUI test host application.</summary>
    public App() => InitializeComponent();

    /// <summary>Creates the window and starts the in-process Microsoft Testing Platform runner.</summary>
    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new Window { Title = "FluentX.TitleBar WinUI contract", Content = new Grid() };
        TestWindow = _window;
        _window.Activate();
        UITestMethodAttribute.DispatcherQueue = _window.DispatcherQueue;

        try
        {
            Environment.ExitCode = await MicrosoftTestingPlatformApplication.RunAsync(
                Environment.GetCommandLineArgs()[1..]);
        }
        finally
        {
            _window.Close();
            Exit();
        }
    }
}
