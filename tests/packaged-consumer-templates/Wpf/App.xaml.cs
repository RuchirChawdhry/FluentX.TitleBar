using System.Windows;
using System.Windows.Threading;

namespace FluentX.TitleBar.Consumer.Wpf;

/// <summary>Captures WPF XAML failures from the disposable package consumer.</summary>
public partial class App : Application
{
    /// <summary>Subscribes to dispatcher failures before loading the startup window.</summary>
    public App() => DispatcherUnhandledException += OnDispatcherUnhandledException;

    /// <summary>Writes the full parser error and theme pack URI before shutting down.</summary>
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs args)
    {
        args.Handled = true;
        FluentX.TitleBar.Consumer.Wpf.MainWindow.WriteResult(
            $"FAIL URI=pack://application:,,,/FluentX.TitleBar.Wpf;component/Themes/Generic.xaml{Environment.NewLine}{args.Exception}");
        Environment.ExitCode = 1;
        Shutdown(1);
    }
}
