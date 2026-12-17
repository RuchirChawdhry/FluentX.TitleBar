using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace FluentX.TitleBar.WinUI.Gallery;

/// <summary>Shows the WinUI title bar command field examples.</summary>
public sealed partial class MainWindow : Window
{
    private readonly ObservableCollection<GalleryTab> _tabs =
    [
        new("Home", "Your recent work and pinned destinations appear in this workspace."),
        new("Notes", "Keep a short working note beside the commands you use most."),
        new("Report", "Review a compact report without leaving the current window.")
    ];

    private static readonly string[] SampleSuggestions =
    [
        "Open settings",
        "Create a new document",
        "Switch workspace"
    ];

    /// <summary>Initializes the gallery and attaches its custom title bar.</summary>
    public MainWindow()
    {
        InitializeComponent();
        InlineTabs.ItemsSource = _tabs;
        InlineTabs.SelectedIndex = 0;
        CommandBox.ItemsSource = SampleSuggestions;
        TitleBar.CommandBarFocusCommand = new DelegateCommand(FocusCommandBar);
        TitleBar.CommandBarDismissCommand = new DelegateCommand(DismissCommandBar);
        TitleBar.Attach(this);
    }

    /// <summary>Shows the selected tab's sample page in the gallery body.</summary>
    private void OnInlineTabSelectionChanged(object sender, SelectionChangedEventArgs args) =>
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

    /// <summary>Focuses the normal field or opens the compact field flyout.</summary>
    private void FocusCommandBar(bool compact)
    {
        if (compact)
        {
            CompactSearchFlyout.ShowAt(CompactSearchButton);
            return;
        }

        CommandBox.Focus(FocusState.Programmatic);
        SelectCommandText(CommandBox);
        CommandBox.IsSuggestionListOpen = true;
    }

    /// <summary>Closes the gallery flyout associated with the active command field.</summary>
    private void DismissCommandBar(bool compact)
    {
        if (compact)
        {
            CompactSearchFlyout.Hide();
        }
        else
        {
            CommandBox.IsSuggestionListOpen = false;
        }
    }

    /// <summary>Displays the static gallery suggestions after the field receives focus.</summary>
    private void OnCommandBoxGotFocus(object sender, RoutedEventArgs args)
    {
        if (sender is AutoSuggestBox commandBox)
        {
            commandBox.IsSuggestionListOpen = true;
        }
    }

    /// <summary>Displays static gallery suggestions while the user edits either field.</summary>
    private void OnCommandTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
        {
            sender.IsSuggestionListOpen = true;
        }
    }

    /// <summary>Focuses the editable field when the compact flyout opens.</summary>
    private void OnCompactSearchFlyoutOpened(object sender, object args)
    {
        if (sender is Flyout { Content: AutoSuggestBox commandBox })
        {
            commandBox.ItemsSource = SampleSuggestions;
            commandBox.Focus(FocusState.Programmatic);
            SelectCommandText(commandBox);
            commandBox.IsSuggestionListOpen = true;
        }
    }

    /// <summary>Selects existing text in an AutoSuggestBox's editable text box.</summary>
    private static void SelectCommandText(DependencyObject parent)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is TextBox textBox)
            {
                textBox.SelectAll();
                return;
            }

            SelectCommandText(child);
        }
    }

    private sealed record GalleryTab(string Title, string Description);

    /// <summary>Adapts a boolean command parameter to gallery focus and dismissal actions.</summary>
    private sealed class DelegateCommand(Action<bool> execute) : System.Windows.Input.ICommand
    {
        /// <summary>Provides the command-state event required by ICommand.</summary>
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        /// <summary>Allows the gallery command whenever the title bar invokes it.</summary>
        public bool CanExecute(object? parameter) => true;

        /// <summary>Executes the action with the requested compact-layout state.</summary>
        public void Execute(object? parameter) => execute(parameter is true);
    }
}
