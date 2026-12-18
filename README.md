# FluentX.TitleBar

<p align="center">
  <img src="assets/fluentx-titlebar-emblem.png" width="144" alt="FluentX.TitleBar emblem: a graphite window frame with an amber command bar" />
</p>

**Put a Command/Search Bar, navigation, and actions in the title bar without rewriting the layout for every Windows app.**

FluentX.TitleBar gives WPF and WinUI 3 apps the same XAML control with named places for the UI you already have. Put your Command/Search Bar in the center, tabs on the left, and app actions on the right. Start with the title alone and add content where it earns its space.

## Pick your framework

| If your app uses | Reference | XAML namespace |
| --- | --- | --- |
| WPF | [`FluentX.TitleBar.Wpf`](src/FluentX.TitleBar.Wpf/) | `clr-namespace:FluentX.TitleBar.Wpf;assembly=FluentX.TitleBar.Wpf` |
| WinUI 3 | [`FluentX.TitleBar.WinUI`](src/FluentX.TitleBar.WinUI/) | `using:FluentX.TitleBar.WinUI` |

You only need the library for your framework. Both target .NET 10 for Windows; the WinUI version uses the Windows App SDK.

## Package IDs

The NuGet package IDs are `FluentX.TitleBar.Wpf` and `FluentX.TitleBar.WinUI`. Add the package matching your framework after its 1.0.0 release is available. The [getting started guide](docs/getting-started.md) has buildable package consumer samples, default values, theme resources, and keyboard integration details.

## Try it from source

Add a project reference to the matching library. Declare its XAML namespace as `fx` on the containing element, then place the control at the top of your layout:

```xml
<fx:FluentTitleBar Title="Workspace" Height="48">
    <fx:FluentTitleBar.CenterContent>
        <TextBox AutomationProperties.Name="Command or search" />
    </fx:FluentTitleBar.CenterContent>
    <fx:FluentTitleBar.ActionsContent>
        <Button Content="New file" Command="{Binding NewFileCommand}" />
    </fx:FluentTitleBar.ActionsContent>
</fx:FluentTitleBar>
```

The example supplies the layout. The text box is a placeholder for your Command/Search Bar. Supply the bar and wire its behavior in your app, or bind the example controls to your own commands. Use `NavigationContent` and `TabsContent` for navigation, and `QuickActionsContent` and `SettingsContent` for secondary actions.

Call `Attach(window)` once the control and its window are initialized. WPF installs `WindowChrome` and restores the prior chrome and window style from `Detach()`. WinUI registers Microsoft's built-in `TitleBar` control with `Window.SetTitleBar`, extends app content into the native title bar, keeps system-owned caption buttons, and restores captured native title-bar settings from `Detach()`. Both adapters also detach when the window closes. See the [framework integration guide](docs/getting-started.md) for complete examples and lifecycle details.

## Galleries

The WPF and WinUI galleries show the fully populated integration. See the [gallery captures](docs/getting-started.md#gallery-captures) and [1.0 release notes](docs/release-notes-1.0.md).

For manual Windows 11 caption checks against the platform baseline, use the [interactive native caption checklist](docs/interactive-native-caption-checklist.md).

Working on the libraries? Use the [Taskfile](Taskfile.yml) on Windows: run `task` to list commands or `task check` to build, test, and pack locally. The [development tools and visual regression matrix](docs/visual-regression.md) explain XAML formatting, UI Automation captures, and the Visual Studio XAML tools.

## License

[MIT](LICENSE)
