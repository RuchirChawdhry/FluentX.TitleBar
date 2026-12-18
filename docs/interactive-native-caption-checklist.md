# Interactive native caption checklist

Use this checklist on a Windows 11 desktop to compare the stock caption with a window attached to FluentX.TitleBar. Run every row by hand for both frameworks. Do not drive mouse or keyboard input through UI Automation, scripts, test APIs, or synthesized window messages. The automated suite checks native layout and WPF hit-test codes without simulating these interactions.

## Prepare the comparison

For each framework, use two windows with the same size, content, resize mode, and monitor:

- **Stock baseline:** WinUI's Microsoft `TitleBar` registered with `Window.SetTitleBar`, or an ordinary WPF window using the platform's stock `WindowChrome` behavior.
- **FluentX target:** the matching package consumer window with `FluentTitleBar.Attach(window)` called after the control is loaded. Include an empty title-bar area, a text box, and an action button so dragging and interaction can be checked separately.

The WinUI gallery source demonstrates Microsoft's native TitleBar setup. The WPF target uses `WindowChrome` and its system resize metrics. Compare a stock window and a FluentX target at the same display scale before moving to another monitor.

Before interacting, record the Windows 11 edition, build and update revision; display resolution and scale; taskbar edge; whether Snap is enabled; framework/runtime versions; and the commit under test. Keep the windows restored and unobstructed. Record a screenshot or short observation for every failed row.

### Native region checks

- **WinUI:** use the built-in WinUI `TitleBar` control and its registered drag regions. Identify a blank drag area that does not overlap the native caption buttons, then identify the text box and action button regions. Record their visible bounds and any caption-button overlap.
- **WPF:** compare the stock and attached windows' native hit testing. The blank title area should report `HTCAPTION` (`2`). The eight resize directions should report the matching native values: top `12`, top-left `13`, top-right `14`, left `10`, right `11`, bottom `15`, bottom-left `16`, bottom-right `17`. The WPF attachment tests query these results with `WM_NCHITTEST` and compare them with a stock window.

These region checks are read-only. Do not send synthetic input to trigger window movement or resizing.

## Result key

For every row, select `Pass`, `Fail`, or `N/A` separately for the stock baseline and FluentX target. Use `N/A` only when the platform feature is unavailable, and explain why. Record the first failed assertion or HRESULT when one exists; for a manual failure, record the first observed mismatch and the native hit-test value if available. Stop further dependent checks for that target after a failure.

## WinUI 3 results

- Windows 11 build/revision: `Pending manual run`
- Display and scale: `Pending manual run`
- Snap setting: `Pending manual run`
- FluentX commit: `Pending manual run`

| Check | Stock baseline | FluentX target | Evidence or notes |
| --- | --- | --- | --- |
| Blank title-bar region moves the window when dragged | Pending | Pending | |
| Double-clicking blank title-bar space toggles maximize and restore | Pending | Pending | |
| Right-clicking blank title-bar space opens the native system menu | Pending | Pending | |
| Alt+Space opens the native system menu | Pending | Pending | |
| Dragging from blank title-bar space restores a maximized window and moves it | Pending | Pending | |
| Hovering the maximize button shows Snap layouts when enabled | Pending | Pending | |
| Top and top-left resize edges behave like the stock window | Pending | Pending | |
| Top-right and left resize edges behave like the stock window | Pending | Pending | |
| Right and bottom resize edges behave like the stock window | Pending | Pending | |
| Bottom-left and bottom-right resize edges behave like the stock window | Pending | Pending | |
| Maximizing keeps the window inside the taskbar work area | Pending | Pending | |
| Selecting and replacing text does not move the window | Pending | Pending | |
| Pressing the title-bar action button invokes it once and does not move the window | Pending | Pending | |

## WPF results

- Windows 11 build/revision: `Pending manual run`
- Display and scale: `Pending manual run`
- Snap setting: `Pending manual run`
- FluentX commit: `Pending manual run`

| Check | Stock baseline | FluentX target | Evidence or notes |
| --- | --- | --- | --- |
| Blank title-bar region moves the window when dragged | Pending | Pending | |
| Double-clicking blank title-bar space toggles maximize and restore | Pending | Pending | |
| Right-clicking blank title-bar space opens the native system menu | Pending | Pending | |
| Alt+Space opens the native system menu | Pending | Pending | |
| Dragging from blank title-bar space restores a maximized window and moves it | Pending | Pending | |
| Hovering the maximize button shows Snap layouts when enabled | Pending | Pending | |
| Top and top-left resize edges behave like the stock window | Pending | Pending | |
| Top-right and left resize edges behave like the stock window | Pending | Pending | |
| Right and bottom resize edges behave like the stock window | Pending | Pending | |
| Bottom-left and bottom-right resize edges behave like the stock window | Pending | Pending | |
| Maximizing keeps the window inside the taskbar work area | Pending | Pending | |
| Selecting and replacing text does not move the window | Pending | Pending | |
| Pressing the title-bar action button invokes it once and does not move the window | Pending | Pending | |

## References

- Microsoft's [WinUI title bar customization](https://learn.microsoft.com/windows/apps/develop/title-bar?tabs=winui3) uses the native `TitleBar` and `Window.SetTitleBar` APIs.
- Microsoft's [WPF WindowChrome](https://learn.microsoft.com/dotnet/api/system.windows.shell.windowchrome) preserves the platform window frame and resize behavior.
