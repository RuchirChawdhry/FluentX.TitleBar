# WPF and WinUI API compatibility

`FluentX.TitleBar` provides framework-specific controls with the same core title-bar slots, adaptive center content, command hooks, and window attachment lifecycle. Each adapter uses its framework's native window integration: WPF uses [`WindowChrome`](https://learn.microsoft.com/en-us/dotnet/api/system.windows.shell.windowchrome), while WinUI uses the Windows App SDK `AppWindow.TitleBar` APIs. WinUI keeps the system caption buttons under Windows control and marks interactive title-bar content so pointer input reaches the XAML controls.

## Shared defaults

Both controls start with an empty title, no optional content or commands, a hidden sidebar toggle, visible Quick Actions and Settings slots, visible centered content, and enabled Ctrl+K command-bar shortcuts. Center content uses a `CenterWidthRatio` of `0.4`, a `CenterMinWidth` of `240`, and a `CenterMaxWidth` of `600` device-independent pixels.

## Intentional differences

| Contract | WPF | WinUI |
| --- | --- | --- |
| Sidebar binding | `IsSidebarOpen` binds two-way by default through WPF dependency-property metadata. | The property uses WinUI's default one-way binding mode. Set `Mode=TwoWay` when the view model should receive user changes. |
| Icon types | `IconSource` and `QuickActionsIcon` accept `System.Windows.Media.ImageSource`. | `IconSource` and `QuickActionsIcon` accept `Microsoft.UI.Xaml.Controls.IconSource`. |
| Caption color customization | Uses the framework and system theme resources; no public caption-color properties. | Exposes active and inactive caption background and foreground colors, which are applied to the native AppWindow title bar. |
| Adapter state | Exposes read-only `IsAttached` and `IsHighContrastEnabled` properties. | Does not expose those WPF-specific state properties. |
| Window integration | Saves and restores the prior `WindowChrome` and `WindowStyle` when detaching. | Saves and restores native `AppWindowTitleBar` state and removes title-bar-scoped keyboard accelerators when detaching. |

The WPF adapter is documented by Microsoft's [`WindowChrome` API](https://learn.microsoft.com/en-us/dotnet/api/system.windows.shell.windowchrome). The WinUI adapter follows Microsoft's [title bar customization guidance](https://learn.microsoft.com/en-us/windows/apps/develop/title-bar?tabs=winui3), including extending content into the title bar while leaving native caption controls system-owned.

## Public API snapshots

The WPF and WinUI contract suites compare the declared public members of each `FluentTitleBar` type against the checked-in files in `tests/PublicApi`. Update a snapshot only when a public API change is intentional, and review it alongside the corresponding API and compatibility documentation. A snapshot change by itself is not approval to change the other framework's contract.
