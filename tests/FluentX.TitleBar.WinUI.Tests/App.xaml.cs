using System.Threading.Tasks;

using Microsoft.UI.Xaml;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;

namespace FluentX.TitleBar.WinUI.Tests;

/// <summary>Hosts the WinUI test window and Microsoft.Testing.Platform runner.</summary>
public partial class App : Application
{
    private TestWindow? _window;

    /// <summary>Initializes the generated WinUI application resources.</summary>
    public App() => InitializeComponent();

    /// <summary>Returns the window owned by this self-hosted test application.</summary>
    internal static TestWindow GetWindow()
        => ((App)Current)._window ?? throw new InvalidOperationException("The test window has not been initialized.");

    /// <summary>Opens the test window and runs MTP on a worker thread.</summary>
    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        _ = args;
        _window = new TestWindow();
        _window.Activate();
        UITestMethodAttribute.DispatcherQueue = _window.DispatcherQueue;

        try
        {
            Environment.ExitCode = await Task.Run(
                () => MicrosoftTestingPlatformApplication.RunAsync(Environment.GetCommandLineArgs()[1..]));
        }
        finally
        {
            _window.Close();
            Exit();
        }
    }
}
