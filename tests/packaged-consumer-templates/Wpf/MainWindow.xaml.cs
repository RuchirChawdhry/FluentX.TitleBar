using System.IO;
using System.Windows;

using FluentX.TitleBar.Wpf.Controls;

namespace FluentX.TitleBar.Consumer.Wpf;

/// <summary>Checks that a packed WPF title bar resolves its visible template root.</summary>
public partial class MainWindow : Window
{
    /// <summary>Loads the single-control package consumer window.</summary>
    public MainWindow() => InitializeComponent();

    /// <summary>Verifies the visible Grid created by the packed control template.</summary>
    private void OnTitleBarLoaded(object sender, RoutedEventArgs args)
    {
        var passed = false;
        var details = "";

        try
        {
            var control = (FluentTitleBar)sender;
            control.ApplyTemplate();
            var root = control.Template?.FindName("PART_Root", control) as FrameworkElement;
            passed = root is
            {
                IsVisible: true,
                ActualWidth: > 0,
                ActualHeight: > 0
            };
            details = passed
                ? $"visible template root {root!.ActualWidth}x{root.ActualHeight}"
                : $"URI=pack://application:,,,/FluentX.TitleBar.Wpf;component/Themes/Generic.xaml; template root was missing or had no size ({root?.ActualWidth}x{root?.ActualHeight})";
        }
        catch (Exception exception)
        {
            details = $"URI=pack://application:,,,/FluentX.TitleBar.Wpf;component/Themes/Generic.xaml{Environment.NewLine}{exception}";
        }

        WriteResult($"{(passed ? "PASS" : "FAIL")} {details}");
        Environment.ExitCode = passed ? 0 : 1;
        Close();
        Application.Current.Shutdown(Environment.ExitCode);
    }

    /// <summary>Writes the result for the invoking PowerShell gate.</summary>
    internal static void WriteResult(string result)
    {
        var resultPath = Environment.GetEnvironmentVariable("FLUENTX_CONSUMER_RESULT");
        if (!string.IsNullOrWhiteSpace(resultPath))
        {
            File.WriteAllText(resultPath, result);
        }
    }
}
