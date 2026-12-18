using Microsoft.UI.Xaml;

namespace FluentX.TitleBar.Consumer.WinUI;

/// <summary>Runs the disposable WinUI package consumer and reports its template check.</summary>
public partial class App : Application
{
    private MainWindow? _window;

    /// <summary>Subscribes to parser failures before loading the app resources.</summary>
    public App()
    {
        UnhandledException += OnUnhandledException;
        InitializeComponent();
    }

    /// <summary>Shows the consumer window and starts its template verification.</summary>
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _ = args;

        try
        {
            _window = new MainWindow();
            _window.Activate();
        }
        catch (Exception exception)
        {
            CompleteValidation(false, $"URI=ms-appx:///MainWindow.xaml{Environment.NewLine}{exception}");
        }
    }

    /// <summary>Writes the result, closes the window, and ends the consumer process.</summary>
    internal void CompleteValidation(bool passed, string details)
    {
        var resultPath = Environment.GetEnvironmentVariable("FLUENTX_CONSUMER_RESULT");
        if (!string.IsNullOrWhiteSpace(resultPath))
        {
            File.WriteAllText(resultPath, $"{(passed ? "PASS" : "FAIL")} {details}");
        }

        Environment.ExitCode = passed ? 0 : 1;
        _window?.Close();
        Exit();
    }

    /// <summary>Records the full WinUI parser exception and its theme resource URI.</summary>
    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs args)
    {
        args.Handled = true;
        CompleteValidation(false, $"URI=ms-appx:///Themes/Generic.xaml{Environment.NewLine}{args.Exception}");
    }
}
