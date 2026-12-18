using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;

namespace FluentX.TitleBar.WinUI.Tests;

/// <summary>Confirms the unpackaged WinUI runner can show and test XAML controls.</summary>
[TestClass]
public sealed class NativeButtonTests
{
    /// <summary>Checks the hosted stock button loads on the WinUI dispatcher with a real size.</summary>
    [UITestMethod]
    public async Task StockButtonLoadsWithNonzeroWidth()
    {
        var button = App.GetWindow().StockButton;
        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        RoutedEventHandler onLoaded = (_, _) => loaded.TrySetResult();

        if (!button.IsLoaded)
        {
            button.Loaded += onLoaded;
        }

        try
        {
            if (!button.IsLoaded)
            {
                await loaded.Task.WaitAsync(TimeSpan.FromSeconds(10));
            }

            Assert.IsTrue(button.IsLoaded, "The stock WinUI button never loaded.");
            Assert.IsTrue(button.ActualWidth > 0, $"Expected a nonzero button width, got {button.ActualWidth}.");
        }
        finally
        {
            button.Loaded -= onLoaded;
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
