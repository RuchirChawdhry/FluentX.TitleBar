using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace FluentX.TitleBar.Wpf.Gallery;

/// <summary>Shows the WPF title bar command field examples.</summary>
public partial class MainWindow : Window
{
    /// <summary>Initializes the gallery and attaches its custom title bar.</summary>
    public MainWindow()
    {
        InitializeComponent();
        TitleBar.Attach(this);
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
}
