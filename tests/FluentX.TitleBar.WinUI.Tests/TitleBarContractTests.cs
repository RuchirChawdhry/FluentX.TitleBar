using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using FluentX.TitleBar.Tests;
using FluentX.TitleBar.WinUI;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using FlaApplication = FlaUI.Core.Application;
using FlaKeyboard = FlaUI.Core.Input.Keyboard;
using FlaWindow = FlaUI.Core.AutomationElements.Window;

namespace FluentX.TitleBar.WinUI.Tests;

/// <summary>Locks WinUI defaults, binding, adaptive slots, window integration, and shortcuts.</summary>
[TestClass]
public sealed class TitleBarContractTests
{
    /// <summary>Checks the WinUI control against its reviewed 1.0 API baseline.</summary>
    [TestMethod]
    public void PublicApiMatchesTheCheckedInSnapshot() => PublicApiSnapshot.AssertMatches(typeof(FluentTitleBar));

    /// <summary>Verifies defaults, explicit binding, layout, native attachment, and keyboard commands.</summary>
    [UITestMethod]
    public async Task DefaultsBindingLayoutAttachmentAndShortcutsRemainStable()
    {
        var window = App.TestWindow ?? throw new InvalidOperationException("The WinUI test window is not available.");
        var titleBar = new FluentTitleBar();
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

        titleBar.CenterContent = new TextBox { Text = "Initial command", Width = 190 };
        titleBar.CompactCenterContent = new TextBox { Text = "Compact command", Width = 190 };
        titleBar.CenterWidthRatio = 0.8d;
        titleBar.CenterMinWidth = 175d;
        titleBar.CenterMaxWidth = 220d;
        var bodyBox = new TextBox { Text = "Prior focus target", Margin = new Thickness(12) };
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(bodyBox, 1);
        root.Children.Add(titleBar);
        root.Children.Add(bodyBox);
        window.Content = root;
        window.AppWindow.Resize(new Windows.Graphics.SizeInt32(1200, 480));
        window.Activate();
        await WaitUntilAsync(() => root.XamlRoot is not null && root.ActualWidth > 1100d);
        var xamlRoot = root.XamlRoot ?? throw new InvalidOperationException("The WinUI root has no XamlRoot.");

        var defaultBindingModel = new SidebarModel();
        BindingOperations.SetBinding(titleBar, FluentTitleBar.IsSidebarOpenProperty, new Binding
        {
            Path = new PropertyPath(nameof(SidebarModel.IsOpen)),
            Source = defaultBindingModel
        });
        titleBar.IsSidebarOpen = true;
        Assert.IsFalse(defaultBindingModel.IsOpen, "WinUI bindings must opt in to two-way updates.");

        var twoWayBindingModel = new SidebarModel();
        BindingOperations.SetBinding(titleBar, FluentTitleBar.IsSidebarOpenProperty, new Binding
        {
            Path = new PropertyPath(nameof(SidebarModel.IsOpen)),
            Source = twoWayBindingModel,
            Mode = BindingMode.TwoWay
        });
        titleBar.IsSidebarOpen = true;
        Assert.IsTrue(twoWayBindingModel.IsOpen, "An explicit two-way binding should update its source.");

        var nativeTitleBar = window.AppWindow.TitleBar;
        var originalExtendsContent = nativeTitleBar.ExtendsContentIntoTitleBar;
        var originalHeightOption = nativeTitleBar.PreferredHeightOption;
        var originalAcceleratorCount = root.KeyboardAccelerators.Count;
        titleBar.Attach(window);
        await WaitUntilAsync(() => root.ActualWidth > 1100d && titleBar.Template is not null);
        titleBar.UpdateLayout();
        var centerPresenter = titleBar.Template?.FindName("PART_CenterContent", titleBar) as ContentPresenter;
        var compactPresenter = titleBar.Template?.FindName("PART_CompactCenterContent", titleBar) as ContentPresenter;
        Assert.IsNotNull(centerPresenter, "The default template must expose PART_CenterContent.");
        Assert.IsNotNull(compactPresenter, "The default template must expose PART_CompactCenterContent.");
        Assert.AreSame(titleBar.CenterContent, centerPresenter.Content);
        Assert.AreEqual(Visibility.Visible, centerPresenter.Visibility);
        Assert.IsTrue(centerPresenter.Width >= titleBar.CenterMinWidth);
        Assert.IsTrue(centerPresenter.Width <= titleBar.CenterMaxWidth);

        var replacementContent = new TextBox { Text = "Replacement command", Width = 190 };
        titleBar.CenterContent = replacementContent;
        Assert.AreSame(replacementContent, centerPresenter.Content, "Replacing CenterContent should update its presenter.");
        titleBar.ShowCenterContent = false;
        Assert.AreEqual(Visibility.Collapsed, centerPresenter.Visibility);
        Assert.AreEqual(Visibility.Collapsed, compactPresenter.Visibility);
        titleBar.ShowCenterContent = true;

        var focusCommand = new RecordingCommand(parameter =>
        {
            replacementContent.Focus(FocusState.Programmatic);
            replacementContent.SelectAll();
        });
        var dismissCommand = new RecordingCommand();
        titleBar.CommandBarFocusCommand = focusCommand;
        titleBar.CommandBarDismissCommand = dismissCommand;
        await WaitUntilAsync(() => titleBar.ActualWidth > 1100d);
        using var automation = new UIA3Automation();
        using var application = FlaApplication.Attach(Environment.ProcessId);
        var automationWindow = WaitForWindow(application, automation, window.Title);

        automationWindow.SetForeground();
        bodyBox.Focus(FocusState.Programmatic);
        FlaKeyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_K);
        await WaitUntilAsync(() => ReferenceEquals(FocusManager.GetFocusedElement(xamlRoot), replacementContent));
        Assert.AreEqual(replacementContent.Text.Length, replacementContent.SelectionLength);
        CollectionAssert.AreEqual(new object?[] { false }, focusCommand.Parameters.ToArray());

        FlaKeyboard.Type(VirtualKeyShort.ESC);
        await WaitUntilAsync(() => ReferenceEquals(FocusManager.GetFocusedElement(xamlRoot), bodyBox));
        CollectionAssert.AreEqual(new object?[] { false }, dismissCommand.Parameters.ToArray());

        titleBar.IsCommandBarShortcutEnabled = false;
        bodyBox.Focus(FocusState.Programmatic);
        FlaKeyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_K);
        await Task.Delay(200);
        Assert.AreEqual(1, focusCommand.Parameters.Count, "Disabled shortcuts must not invoke the host command.");

        window.AppWindow.Resize(new Windows.Graphics.SizeInt32(760, 480));
        await WaitUntilAsync(() => titleBar.ActualWidth < 880d && compactPresenter.Visibility == Visibility.Visible);
        Assert.AreEqual(Visibility.Collapsed, centerPresenter.Visibility);
        Assert.AreEqual("Compact command", ((TextBox)compactPresenter.Content).Text);

        Assert.IsTrue(nativeTitleBar.ExtendsContentIntoTitleBar, "Attach must extend content into the native title bar.");
        titleBar.Detach();
        Assert.AreEqual(originalExtendsContent, nativeTitleBar.ExtendsContentIntoTitleBar);
        Assert.AreEqual(originalHeightOption, nativeTitleBar.PreferredHeightOption);
        Assert.AreEqual(originalAcceleratorCount, root.KeyboardAccelerators.Count, "Detach must remove its window-scoped keyboard accelerators.");
    }

    /// <summary>Waits asynchronously so the WinUI dispatcher can process input and layout.</summary>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var timeout = Stopwatch.StartNew();
        while (!condition() && timeout.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(25);
        }

        Assert.IsTrue(condition(), "The requested WinUI state was not reached before the timeout.");
    }

    /// <summary>Finds the test window through UI Automation after its native HWND is published.</summary>
    private static FlaWindow WaitForWindow(FlaApplication application, UIA3Automation automation, string title)
    {
        var timeout = Stopwatch.StartNew();
        while (timeout.Elapsed < TimeSpan.FromSeconds(10))
        {
            var window = application.GetAllTopLevelWindows(automation)
                .FirstOrDefault(candidate => candidate.Title == title);
            if (window is not null)
            {
                return window;
            }

            Thread.Sleep(50);
        }

        Assert.Fail($"UI Automation did not find the window '{title}'.");
        return null!;
    }

    /// <summary>Provides a notifying model for default and explicit two-way binding checks.</summary>
    private sealed class SidebarModel : INotifyPropertyChanged
    {
        private bool _isOpen;

        /// <summary>Reports changes used by a WinUI binding source.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the bound sidebar state.</summary>
        public bool IsOpen
        {
            get => _isOpen;
            set
            {
                if (_isOpen == value)
                {
                    return;
                }

                _isOpen = value;
                OnPropertyChanged();
            }
        }

        /// <summary>Raises the property notification for the changed sidebar state.</summary>
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>Records shortcut command parameters and optionally performs UI focus work.</summary>
    private sealed class RecordingCommand(Action<object?>? execute = null) : System.Windows.Input.ICommand
    {
        /// <summary>Stores arguments supplied by a title bar keyboard shortcut.</summary>
        public ConcurrentQueue<object?> Parameters { get; } = new();

        /// <summary>Provides the ICommand event without requery behavior in this UI fixture.</summary>
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        /// <summary>Allows host commands to run whenever invoked.</summary>
        public bool CanExecute(object? parameter) => true;

        /// <summary>Records the argument and runs the optional focus action.</summary>
        public void Execute(object? parameter)
        {
            Parameters.Enqueue(parameter);
            execute?.Invoke(parameter);
        }
    }
}
