using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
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
        SamplePicker.SelectionChanged += OnSamplePickerSelectionChanged;
        PalettePicker.SelectionChanged += OnPalettePickerSelectionChanged;
        TitleBar.CommandBarFocusCommand = new DelegateCommand(FocusCommandBar);
        TitleBar.CommandBarDismissCommand = new DelegateCommand(DismissCommandBar);
        ApplySample();
        ApplyPalette();
        UpdateCenterWidth(null);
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
        TitleBar.ShowSidebarToggle = index != 0 && SidebarToggleVisibility.IsChecked == true;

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

    /// <summary>Updates the WPF title bar's surface and text colors.</summary>
    private void ApplyPalette()
    {
        var (background, foreground) = PalettePicker.SelectedIndex switch
        {
            1 => (Color.FromRgb(63, 81, 181), Colors.White),
            2 => (Color.FromRgb(55, 65, 81), Colors.White),
            3 => (Color.FromRgb(243, 244, 246), Color.FromRgb(31, 41, 55)),
            _ => (Color.FromRgb(31, 108, 74), Colors.White)
        };
        TitleBar.Background = new SolidColorBrush(background);
        TitleBar.Foreground = new SolidColorBrush(foreground);
    }

    /// <summary>Applies the centered field ratio and width bounds to the title bar.</summary>
    private void OnCenterWidthValueChanged(object sender, RoutedPropertyChangedEventArgs<double> args) =>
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
