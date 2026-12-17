using System.Diagnostics;
using System.Collections.Concurrent;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using FluentX.TitleBar.Wpf;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FlaApplication = FlaUI.Core.Application;
using FlaKeyboard = FlaUI.Core.Input.Keyboard;
using FlaWindow = FlaUI.Core.AutomationElements.Window;
using WpfApplication = System.Windows.Application;
using WpfWindow = System.Windows.Window;

namespace FluentX.TitleBar.Wpf.Tests;

/// <summary>Verifies command bar shortcuts target only the active WPF window.</summary>
[TestClass]
public sealed class CommandBarKeyboardShortcutTests
{
    /// <summary>Exercises Ctrl+K selection and Escape restoration across two windows.</summary>
    [TestMethod]
    public void CtrlKAndEscapeStayWithinTheActiveWindow()
    {
        using var ready = new ManualResetEventSlim();
        Exception? uiThreadException = null;
        WpfApplication? wpfApplication = null;
        Dispatcher? dispatcher = null;
        WindowFixture? first = null;
        WindowFixture? second = null;

        var uiThread = new Thread(() =>
        {
            try
            {
                wpfApplication = new WpfApplication { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                dispatcher = Dispatcher.CurrentDispatcher;
                first = CreateWindowFixture("First command window");
                second = CreateWindowFixture("Second command window");
                first.TitleBar.Attach(first.Window);
                second.TitleBar.Attach(second.Window);

                var loadedWindowCount = 0;
                void MarkWindowLoaded(object sender, RoutedEventArgs args)
                {
                    loadedWindowCount++;
                    if (loadedWindowCount == 2)
                    {
                        ready.Set();
                    }
                }

                first.Window.Loaded += MarkWindowLoaded;
                second.Window.Loaded += MarkWindowLoaded;
                first.Window.Show();
                second.Window.Show();
                wpfApplication.Run();
            }
            catch (Exception exception)
            {
                uiThreadException = exception;
                ready.Set();
            }
        })
        {
            IsBackground = true,
            Name = "WPF command bar UI"
        };
        uiThread.SetApartmentState(ApartmentState.STA);
        uiThread.Start();

        try
        {
            Assert.IsTrue(ready.Wait(TimeSpan.FromSeconds(10)), "The WPF windows did not finish loading.");
            if (uiThreadException is not null)
            {
                throw new InvalidOperationException("The WPF UI thread failed to initialize.", uiThreadException);
            }

            Assert.IsNotNull(dispatcher);
            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            var uiDispatcher = dispatcher ?? throw new InvalidOperationException("The WPF dispatcher was not created.");
            var firstFixture = first ?? throw new InvalidOperationException("The first WPF window was not created.");
            var secondFixture = second ?? throw new InvalidOperationException("The second WPF window was not created.");

            using var automation = new UIA3Automation();
            using var application = FlaApplication.Attach(Environment.ProcessId);
            var firstAutomationWindow = WaitForWindow(application, automation, "First command window");
            var secondAutomationWindow = WaitForWindow(application, automation, "Second command window");

            FocusBody(firstFixture, firstAutomationWindow, uiDispatcher);
            FlaKeyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_K);
            Assert.IsTrue(WaitForFocus(uiDispatcher, firstFixture.CommandBox), "Ctrl+K did not focus the first command field.");
            Assert.AreEqual("First command", uiDispatcher.Invoke(() => firstFixture.CommandBox.SelectedText));
            CollectionAssert.AreEqual(new object?[] { false }, firstFixture.FocusCommand.Parameters.ToArray());
            Assert.IsFalse(HasFocus(uiDispatcher, secondFixture.CommandBox), "The inactive window's command field received focus.");

            FlaKeyboard.Type(VirtualKeyShort.ESC);
            Assert.IsTrue(WaitForFocus(uiDispatcher, firstFixture.BodyBox), "Escape did not restore the first window's prior focus.");
            CollectionAssert.AreEqual(new object?[] { false }, firstFixture.DismissCommand.Parameters.ToArray());

            FocusBody(secondFixture, secondAutomationWindow, uiDispatcher);
            FlaKeyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_K);
            Assert.IsTrue(WaitForFocus(uiDispatcher, secondFixture.CommandBox), "Ctrl+K did not focus the second command field.");
            Assert.AreEqual("Second command", uiDispatcher.Invoke(() => secondFixture.CommandBox.SelectedText));
            CollectionAssert.AreEqual(new object?[] { false }, secondFixture.FocusCommand.Parameters.ToArray());
            Assert.IsFalse(HasFocus(uiDispatcher, firstFixture.CommandBox), "The inactive window's command field received focus.");

            FlaKeyboard.Type(VirtualKeyShort.ESC);
            Assert.IsTrue(WaitForFocus(uiDispatcher, secondFixture.BodyBox), "Escape did not restore the second window's prior focus.");
            CollectionAssert.AreEqual(new object?[] { false }, secondFixture.DismissCommand.Parameters.ToArray());
        }
        finally
        {
            if (dispatcher is not null)
            {
                dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() =>
                {
                    first?.Window.Close();
                    second?.Window.Close();
                    wpfApplication?.Shutdown();
                }));
            }

            uiThread.Join(TimeSpan.FromSeconds(5));
        }
    }

    /// <summary>Creates a window with a selectable command field and a prior-focus target.</summary>
    private static WindowFixture CreateWindowFixture(string title)
    {
        var commandBox = new TextBox
        {
            Text = title.StartsWith("First", StringComparison.Ordinal) ? "First command" : "Second command",
            Width = 190,
            Margin = new Thickness(12)
        };
        var bodyBox = new TextBox { Text = "Prior focus target", Margin = new Thickness(12) };
        var focusCommand = new RecordingCommand(_ =>
        {
            commandBox.Focus();
            Keyboard.Focus(commandBox);
            commandBox.SelectAll();
        });
        var dismissCommand = new RecordingCommand();
        var titleBar = new FluentTitleBar
        {
            CenterContent = commandBox,
            CommandBarFocusCommand = focusCommand,
            CommandBarDismissCommand = dismissCommand
        };
        var layout = new DockPanel();
        DockPanel.SetDock(titleBar, Dock.Top);
        layout.Children.Add(titleBar);
        layout.Children.Add(bodyBox);

        var window = new WpfWindow
        {
            Title = title,
            Width = 760,
            Height = 360,
            Content = layout
        };
        return new WindowFixture(window, titleBar, commandBox, bodyBox, focusCommand, dismissCommand);
    }

    /// <summary>Finds a top-level window by its unique title, waiting for UI Automation to expose it.</summary>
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

    /// <summary>Activates a FlaUI window and gives its body field keyboard focus.</summary>
    private static void FocusBody(WindowFixture fixture, FlaWindow automationWindow, Dispatcher dispatcher)
    {
        automationWindow.SetForeground();
        dispatcher.Invoke(() =>
        {
            fixture.Window.Activate();
            fixture.BodyBox.Focus();
            Keyboard.Focus(fixture.BodyBox);
        });
        Assert.IsTrue(WaitForFocus(dispatcher, fixture.BodyBox), "The body field did not receive initial focus.");
    }

    /// <summary>Waits until WPF reports the requested keyboard focus element.</summary>
    private static bool WaitForFocus(Dispatcher dispatcher, IInputElement target) =>
        SpinWait.SpinUntil(() => HasFocus(dispatcher, target), TimeSpan.FromSeconds(5));

    /// <summary>Reads the focused element on the WPF dispatcher.</summary>
    private static bool HasFocus(Dispatcher dispatcher, IInputElement target) =>
        dispatcher.Invoke(() => ReferenceEquals(Keyboard.FocusedElement, target));

    /// <summary>Groups the UI objects belonging to one keyboard-routing test window.</summary>
    private sealed record WindowFixture(
        WpfWindow Window,
        FluentTitleBar TitleBar,
        TextBox CommandBox,
        TextBox BodyBox,
        RecordingCommand FocusCommand,
        RecordingCommand DismissCommand);

    /// <summary>Records host command invocation and optionally performs its UI action.</summary>
    private sealed class RecordingCommand(Action<object?>? execute = null) : ICommand
    {
        /// <summary>Stores parameters received by the test command.</summary>
        public ConcurrentQueue<object?> Parameters { get; } = new();

        /// <summary>Provides the command event required by ICommand without requery behavior.</summary>
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        /// <summary>Allows the recorded test command to execute whenever invoked.</summary>
        public bool CanExecute(object? parameter) => true;

        /// <summary>Records the argument and runs the optional test action.</summary>
        public void Execute(object? parameter)
        {
            Parameters.Enqueue(parameter);
            execute?.Invoke(parameter);
        }
    }
}
