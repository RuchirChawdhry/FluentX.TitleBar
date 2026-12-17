using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shell;
using FluentX.TitleBar.Wpf;
using FluentX.TitleBar.Tests;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WpfApplication = System.Windows.Application;
using WpfWindow = System.Windows.Window;

namespace FluentX.TitleBar.Wpf.Tests;

/// <summary>Locks the WPF defaults, binding, adaptive layout, and window lifecycle contract.</summary>
[TestClass]
public sealed class TitleBarContractTests
{
    /// <summary>Checks the WPF control against its reviewed 1.0 API baseline.</summary>
    [TestMethod]
    public void PublicApiMatchesTheCheckedInSnapshot() => PublicApiSnapshot.AssertMatches(typeof(FluentTitleBar));

    /// <summary>Locks WPF defaults, binding, adaptive slots, and attach/detach restoration.</summary>
    [TestMethod]
    public void DefaultsBindingVisibilityCenterContentAndWindowLifecycleRemainStable()
    {
        RunWithWindow((window, titleBar) =>
        {
            Assert.AreEqual(string.Empty, titleBar.Title);
            Assert.IsNull(titleBar.AppContent);
            Assert.IsNull(titleBar.IconSource);
            Assert.IsNull(titleBar.AppMenuCommand);
            Assert.IsNull(titleBar.NavigationContent);
            Assert.IsNull(titleBar.TabsContent);
            Assert.IsNull(titleBar.CenterContent);
            Assert.IsNull(titleBar.CompactCenterContent);
            Assert.IsTrue(titleBar.ShowCenterContent);
            Assert.IsTrue(titleBar.IsCommandBarShortcutEnabled);
            Assert.IsNull(titleBar.CommandBarFocusCommand);
            Assert.IsNull(titleBar.CommandBarDismissCommand);
            Assert.IsNull(titleBar.ActionsContent);
            Assert.IsNull(titleBar.QuickActionsContent);
            Assert.IsNull(titleBar.QuickActionsIcon);
            Assert.IsNull(titleBar.SettingsContent);
            Assert.IsFalse(titleBar.ShowSidebarToggle);
            Assert.IsFalse(titleBar.IsSidebarOpen);
            Assert.IsTrue(titleBar.ShowQuickActions);
            Assert.IsTrue(titleBar.ShowSettings);
            Assert.IsNull(titleBar.WindowMenuCommand);
            Assert.IsNull(titleBar.SidebarToggleCommand);
            Assert.IsNull(titleBar.QuickActionsCommand);
            Assert.IsNull(titleBar.SettingsCommand);
            Assert.AreEqual(0.4d, titleBar.CenterWidthRatio);
            Assert.AreEqual(240d, titleBar.CenterMinWidth);
            Assert.AreEqual(600d, titleBar.CenterMaxWidth);
            Assert.IsFalse(titleBar.IsAttached);

            var metadata = (FrameworkPropertyMetadata)FluentTitleBar.IsSidebarOpenProperty
                .GetMetadata(typeof(FluentTitleBar));
            Assert.IsTrue(metadata.BindsTwoWayByDefault);

            var bindingModel = new SidebarModel();
            BindingOperations.SetBinding(
                titleBar,
                FluentTitleBar.IsSidebarOpenProperty,
                new Binding(nameof(SidebarModel.IsOpen)) { Source = bindingModel });
            titleBar.IsSidebarOpen = true;
            Assert.IsTrue(bindingModel.IsOpen, "IsSidebarOpen should update its source through the default two-way binding mode.");

            var firstContent = new TextBlock { Text = "Primary command field" };
            var replacementContent = new TextBlock { Text = "Replacement command field" };
            var compactContent = new TextBlock { Text = "Compact command field" };
            titleBar.CenterContent = firstContent;
            titleBar.CompactCenterContent = compactContent;
            titleBar.CenterMinWidth = 175d;
            titleBar.CenterMaxWidth = 220d;
            titleBar.CenterWidthRatio = 0.8d;
            titleBar.ApplyTemplate();
            window.UpdateLayout();

            var centerPresenter = titleBar.Template?.FindName("PART_CenterContent", titleBar) as ContentPresenter;
            var compactPresenter = titleBar.Template?.FindName("PART_CompactCenterContent", titleBar) as ContentPresenter;
            Assert.IsNotNull(centerPresenter, "The default template must expose PART_CenterContent.");
            Assert.IsNotNull(compactPresenter, "The default template must expose PART_CompactCenterContent.");
            Assert.AreSame(firstContent, centerPresenter.Content);
            Assert.AreEqual(Visibility.Visible, centerPresenter.Visibility);
            Assert.IsTrue(centerPresenter.Width >= titleBar.CenterMinWidth);
            Assert.IsTrue(centerPresenter.Width <= titleBar.CenterMaxWidth);

            titleBar.CenterContent = replacementContent;
            Assert.AreSame(replacementContent, centerPresenter.Content, "Replacing CenterContent should update the template presenter.");

            titleBar.ShowCenterContent = false;
            Assert.AreEqual(Visibility.Collapsed, centerPresenter.Visibility);
            Assert.AreEqual(Visibility.Collapsed, compactPresenter.Visibility);
            titleBar.ShowCenterContent = true;
            window.Width = 760d;
            window.UpdateLayout();
            titleBar.UpdateLayout();
            Assert.AreEqual(Visibility.Collapsed, centerPresenter.Visibility);
            Assert.AreEqual(Visibility.Visible, compactPresenter.Visibility);

            var originalChrome = new WindowChrome
            {
                CaptionHeight = 28d,
                ResizeBorderThickness = new Thickness(5d),
                GlassFrameThickness = new Thickness(0d)
            };
            var originalStyle = window.WindowStyle;
            WindowChrome.SetWindowChrome(window, originalChrome);

            titleBar.Attach(window);
            Assert.IsTrue(titleBar.IsAttached);
            Assert.AreEqual(WindowStyle.None, window.WindowStyle);
            Assert.AreNotSame(originalChrome, WindowChrome.GetWindowChrome(window));

            titleBar.Detach();
            Assert.IsFalse(titleBar.IsAttached);
            Assert.AreSame(originalChrome, WindowChrome.GetWindowChrome(window));
            Assert.AreEqual(originalStyle, window.WindowStyle);
        });
    }

    /// <summary>Runs contract assertions on a dedicated WPF dispatcher and window.</summary>
    private static void RunWithWindow(Action<WpfWindow, FluentTitleBar> action)
    {
        using var completed = new ManualResetEventSlim();
        Exception? failure = null;
        var uiThread = new Thread(() =>
        {
            try
            {
                var application = new WpfApplication { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var titleBar = new FluentTitleBar { CenterContent = new TextBlock { Text = "Initial content" } };
                var layout = new DockPanel();
                DockPanel.SetDock(titleBar, Dock.Top);
                layout.Children.Add(titleBar);
                layout.Children.Add(new Border { Background = Brushes.Transparent });
                var window = new WpfWindow
                {
                    Title = "FluentX.TitleBar WPF contract",
                    Width = 1200d,
                    Height = 420d,
                    Content = layout
                };

                window.Loaded += (_, _) =>
                {
                    try
                    {
                        action(window, titleBar);
                    }
                    catch (Exception exception)
                    {
                        failure = exception;
                    }
                    finally
                    {
                        window.Close();
                        application.Shutdown();
                        completed.Set();
                    }
                };

                window.Show();
                application.Run();
            }
            catch (Exception exception)
            {
                failure = exception;
                completed.Set();
            }
        })
        {
            IsBackground = true,
            Name = "WPF title bar contract UI"
        };
        uiThread.SetApartmentState(ApartmentState.STA);
        uiThread.Start();

        Assert.IsTrue(completed.Wait(TimeSpan.FromSeconds(25)), "The WPF contract window did not finish.");
        Assert.IsTrue(uiThread.Join(TimeSpan.FromSeconds(5)), "The WPF contract UI thread did not stop.");
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    /// <summary>Supplies a bindable sidebar state for the default-mode assertion.</summary>
    private sealed class SidebarModel
    {
        /// <summary>Gets or sets the sidebar state used by the binding contract.</summary>
        public bool IsOpen { get; set; }
    }
}
