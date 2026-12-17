using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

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
        CompactCommandBox.ItemsSource = SampleSuggestions;
        SamplePicker.SelectionChanged += OnSamplePickerSelectionChanged;
        PalettePicker.SelectionChanged += OnPalettePickerSelectionChanged;
        CenterWidthRatioSlider.ValueChanged += OnCenterWidthValueChanged;
        CenterMinWidthSlider.ValueChanged += OnCenterWidthValueChanged;
        CenterMaxWidthSlider.ValueChanged += OnCenterWidthValueChanged;
        ApplySample();
        ApplyPalette();
        UpdateCenterWidth(null);
        TitleBar.CommandBarFocusCommand = new DelegateCommand(FocusCommandBar);
        TitleBar.CommandBarDismissCommand = new DelegateCommand(DismissCommandBar);
        TitleBar.Attach(this);
    }

    /// <summary>Applies the selected example's title bar content slots.</summary>
    private void OnSamplePickerSelectionChanged(object sender, SelectionChangedEventArgs args) => ApplySample();

    /// <summary>Applies the selected example's color palette.</summary>
    private void OnPalettePickerSelectionChanged(object sender, SelectionChangedEventArgs args) => ApplyPalette();

    /// <summary>Updates the public content slots to match the selected gallery example.</summary>
    private void ApplySample()
    {
        var index = SamplePicker.SelectedIndex;
        var showNavigation = index is 1 or 5;
        var showTabs = index is 3 or 5;
        var showCenter = index is 2 or 3 or 4 or 5;
        var showActions = index is 1 or 5;
        var showQuickActions = index is 4 or 5;
        var showSettings = index == 5;

        TitleBar.NavigationContent = showNavigation ? NavigationContentElement : null;
        TitleBar.TabsContent = showTabs ? InlineTabs : null;
        TitleBar.CenterContent = showCenter ? CenterContentElement : null;
        TitleBar.CompactCenterContent = showCenter ? CompactCenterContentElement : null;
        TitleBar.ActionsContent = showActions ? ActionsContentElement : null;
        TitleBar.QuickActionsContent = showQuickActions ? QuickActionsContentElement : null;
        TitleBar.SettingsContent = showSettings ? SettingsContentElement : null;
        TitleBar.ShowSidebarToggle = index != 0 && SidebarToggleVisibility.IsOn;

        (SampleTitle.Text, SampleDescription.Text) = index switch
        {
            0 => ("Minimal", "Only the window title remains in the title bar. This is the smallest content configuration."),
            1 => ("Standard", "Application navigation and primary actions sit on either side of the window title."),
            2 => ("Centered field", "A command field stays centered between the window controls."),
            3 => ("Inline tabs", "Select a tab to update this page, or close it with its close button. The centered command field remains available."),
            4 => ("Custom Quick Actions", "A custom action group occupies the Quick Actions slot beside the centered command field."),
            _ => ("Fully populated", "All title bar content slots are active: navigation, tabs, a centered command field, primary actions, Quick Actions, and Settings.")
        };
        ShowTab(InlineTabs.SelectedItem as GalleryTab);
    }

    /// <summary>Updates the title bar and native caption colors for the selected palette.</summary>
    private void ApplyPalette()
    {
        var (background, foreground) = PalettePicker.SelectedIndex switch
        {
            1 => (Color.FromArgb(255, 63, 81, 181), Color.FromArgb(255, 255, 255, 255)),
            2 => (Color.FromArgb(255, 55, 65, 81), Color.FromArgb(255, 255, 255, 255)),
            3 => (Color.FromArgb(255, 243, 244, 246), Color.FromArgb(255, 31, 41, 55)),
            _ => (Color.FromArgb(255, 31, 108, 74), Color.FromArgb(255, 255, 255, 255))
        };
        TitleBar.Background = new SolidColorBrush(background);
        TitleBar.Foreground = new SolidColorBrush(foreground);
        TitleBar.ActiveCaptionBackgroundColor = background;
        TitleBar.ActiveCaptionForegroundColor = foreground;
        TitleBar.InactiveCaptionBackgroundColor = background;
        TitleBar.InactiveCaptionForegroundColor = foreground;
    }

    /// <summary>Applies the centered field ratio and width bounds to the title bar.</summary>
    private void OnCenterWidthValueChanged(object sender, RangeBaseValueChangedEventArgs args) =>
        UpdateCenterWidth(sender as Slider);

    /// <summary>Clamps minimum and maximum widths and refreshes their live values.</summary>
    private void UpdateCenterWidth(Slider? changedSlider)
    {
        var minimum = CenterMinWidthSlider.Value;
        var maximum = CenterMaxWidthSlider.Value;
        if (maximum < minimum)
        {
            if (ReferenceEquals(changedSlider, CenterMinWidthSlider))
            {
                CenterMaxWidthSlider.Value = minimum;
                maximum = minimum;
            }
            else
            {
                CenterMinWidthSlider.Value = maximum;
                minimum = maximum;
            }
        }

        TitleBar.CenterWidthRatio = CenterWidthRatioSlider.Value;
        TitleBar.CenterMinWidth = minimum;
        TitleBar.CenterMaxWidth = maximum;
        CenterWidthRatioValue.Text = $"{CenterWidthRatioSlider.Value:P0}";
        CenterWidthBoundsValue.Text = $"{minimum:0}–{maximum:0} px";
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
