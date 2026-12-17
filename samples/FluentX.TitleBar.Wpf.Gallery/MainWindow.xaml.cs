using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace FluentX.TitleBar.Wpf.Gallery;

/// <summary>Shows the WPF title bar command field examples.</summary>
public partial class MainWindow : Window
{
    private readonly ObservableCollection<GalleryTab> _tabs =
    [
        new("Home", "Your recent work and pinned destinations appear in this workspace."),
        new("Notes", "Keep a short working note beside the commands you use most."),
        new("Report", "Review a compact report without leaving the current window.")
    ];

    /// <summary>Initializes the gallery and attaches its custom title bar.</summary>
    public MainWindow()
    {
        InitializeComponent();
        InlineTabs.ItemsSource = _tabs;
        InlineTabs.SelectedIndex = 0;
        TitleBar.CommandBarFocusCommand = new DelegateCommand(FocusCommandBar);
        TitleBar.CommandBarDismissCommand = new DelegateCommand(DismissCommandBar);
        TitleBar.Attach(this);
    }

    /// <summary>Shows the selected tab's sample page in the gallery body.</summary>
    private void OnInlineTabSelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs args) =>
        ShowTab(InlineTabs.SelectedItem as GalleryTab);

    /// <summary>Closes a tab and selects its next neighbor when necessary.</summary>
    private void OnInlineTabCloseClick(object sender, RoutedEventArgs args)
    {
        if (sender is not Button { Tag: GalleryTab tab })
        {
            return;
        }

        var tabIndex = _tabs.IndexOf(tab);
        if (tabIndex < 0)
        {
            return;
        }

        var wasSelected = ReferenceEquals(InlineTabs.SelectedItem, tab);
        _tabs.RemoveAt(tabIndex);
        if (!wasSelected)
        {
            return;
        }

        InlineTabs.SelectedIndex = _tabs.Count == 0 ? -1 : Math.Min(tabIndex, _tabs.Count - 1);
    }

    /// <summary>Updates the sample page when a tab is selected or all tabs are closed.</summary>
    private void ShowTab(GalleryTab? tab)
    {
        TabPageTitle.Text = tab?.Title ?? "No tabs open";
        TabPageDescription.Text = tab?.Description ?? "Open a new tab to continue working in this workspace.";
    }

    /// <summary>Focuses the normal field or opens the compact field popup.</summary>
    private void FocusCommandBar(bool compact)
    {
        if (compact)
        {
            CompactSearchPopup.IsOpen = true;
            return;
        }

        CommandBox.Focus();
        CommandBox.SelectAll();
    }

    /// <summary>Closes the gallery popup associated with the active command field.</summary>
    private void DismissCommandBar(bool compact)
    {
        if (compact)
        {
            CompactSearchPopup.IsOpen = false;
        }
        else
        {
            CommandSuggestionsPopup.IsOpen = false;
        }
    }

    /// <summary>Updates the normal field hint and opens its static sample popup while editing.</summary>
    private void OnCommandBoxTextChanged(object sender, TextChangedEventArgs args)
    {
        CommandPlaceholder.Visibility = string.IsNullOrEmpty(CommandBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
        CommandSuggestionsPopup.IsOpen = true;
    }

    /// <summary>Opens the normal field sample popup when the field receives focus.</summary>
    private void OnCommandBoxGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs args) =>
        CommandSuggestionsPopup.IsOpen = true;

    /// <summary>Closes the normal field sample popup after focus leaves the field.</summary>
    private void OnCommandBoxLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs args) =>
        CommandSuggestionsPopup.IsOpen = false;

    /// <summary>Opens the compact editable sample popup.</summary>
    private void OnCompactSearchButtonClick(object sender, RoutedEventArgs args) =>
        CompactSearchPopup.IsOpen = true;

    /// <summary>Focuses and selects the compact field text after its popup opens.</summary>
    private void OnCompactSearchPopupOpened(object? sender, EventArgs args)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (!CompactSearchPopup.IsOpen)
            {
                return;
            }

            CompactCommandBox.Focus();
            CompactCommandBox.SelectAll();
        }));
    }

    /// <summary>Updates the compact field hint while the user edits its text.</summary>
    private void OnCompactCommandBoxTextChanged(object sender, TextChangedEventArgs args) =>
        CompactCommandPlaceholder.Visibility = string.IsNullOrEmpty(CompactCommandBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;

    private sealed record GalleryTab(string Title, string Description);

    /// <summary>Adapts a boolean command parameter to gallery focus and dismissal actions.</summary>
    private sealed class DelegateCommand(Action<bool> execute) : ICommand
    {
        /// <summary>Connects command-state listeners to WPF's shared requery event.</summary>
        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        /// <summary>Allows the gallery command whenever the title bar invokes it.</summary>
        public bool CanExecute(object? parameter) => true;

        /// <summary>Executes the action with the requested compact-layout state.</summary>
        public void Execute(object? parameter) => execute(parameter is true);
    }
}
