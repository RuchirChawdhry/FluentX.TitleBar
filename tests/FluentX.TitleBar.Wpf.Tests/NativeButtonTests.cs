using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FluentX.TitleBar.Wpf.Tests;

/// <summary>Confirms the WPF runner can show and test a stock XAML control.</summary>
[TestClass]
public sealed class NativeButtonTests
{
    /// <summary>Shows a stock button on an STA dispatcher and checks its loaded size.</summary>
    [STATestMethod]
    public void StockButtonLoadsWithNonzeroWidth()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        Button? button = null;
        Window? window = null;

        dispatcher.Invoke(() =>
        {
            button = new Button { Content = "Stock WPF button", MinWidth = 180, Height = 40 };
            window = new Window
            {
                Content = button,
                Width = 320,
                Height = 180,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.ToolWindow
            };
            window.Show();
            window.UpdateLayout();
        });

        try
        {
            Assert.IsTrue(button!.IsLoaded, "The stock WPF button never loaded.");
            Assert.IsTrue(button.ActualWidth > 0, $"Expected a nonzero button width, got {button.ActualWidth}.");
        }
        finally
        {
            dispatcher.Invoke(() => window!.Close());
        }
    }

    /// <summary>Fails only when CI enables the exit-code probe for the MTP host.</summary>
    [TestMethod]
    public void IntentionalFailureProbe()
    {
        if (Environment.GetEnvironmentVariable("FLUENTX_FAILURE_PROBE") == "1")
        {
            Assert.Fail("Intentional MTP failure probe.");
        }
    }
}
