using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace FluentX.TitleBar.WinUI.Gallery;

/// <summary>Shows the WinUI title bar command field examples.</summary>
public sealed partial class MainWindow : Window
{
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
        CommandBox.ItemsSource = SampleSuggestions;
        TitleBar.Attach(this);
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
            commandBox.IsSuggestionListOpen = true;
        }
    }
}
