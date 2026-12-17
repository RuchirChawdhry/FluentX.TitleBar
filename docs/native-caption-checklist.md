# Native caption behavior checklist

Use this checklist on a Windows 11 desktop with Snap Layouts enabled. Run both gallery applications, and repeat the WPF checks after setting its owning `Window.ResizeMode` to each listed value.

## Resizable WPF window

- [ ] Hover over the maximize or restore button. Windows shows the Snap Layouts flyout; choosing a layout snaps the window.
- [ ] Click maximize, then drag the title bar to restore and move the window from its maximized position.
- [ ] Double-click an unused title-bar area to maximize, then double-click again to restore.
- [ ] Press `Alt+Space`. The native system menu opens and its Move, Size, Minimize, Maximize, Restore, and Close commands work when applicable.
- [ ] Right-click an unused title-bar area. The native system menu opens.
- [ ] Resize from every edge and corner. The window can be moved and resized across monitors.
- [ ] Maximize on each monitor. The window fills that monitor's work area without covering its taskbar.
- [ ] Move the window between monitors with different scaling. The title-bar height, caption-button insets, and interactive regions stay aligned.
- [ ] Open two windows that each have a `FluentTitleBar`, then close either one. The remaining window keeps its title bar and caption controls working.
- [ ] Switch focus between windows. Active and inactive title-bar colors update for both windows.

## WPF resize modes

Set `ResizeMode` on the owning `Window`, relaunch, and confirm the matching behavior:

- [ ] `CanResize`: edge and corner resizing and the maximize button are available.
- [ ] `CanResizeWithGrip`: resizing and maximize are available, with the window's resize grip behavior retained.
- [ ] `CanMinimize`: resizing and maximize are unavailable; minimize and close remain available.
- [ ] `NoResize`: resizing, minimize, and maximize are unavailable; close remains available.
- [ ] Change `ResizeMode` while attached. The resize border and caption buttons update without detaching the title bar.

## WinUI window

- [ ] Hover over the native maximize or restore button. Windows shows Snap Layouts and applies the selected layout.
- [ ] Drag the title bar to move the window; dragging from maximized restores and moves it.
- [ ] Double-click an unused title-bar area to maximize and restore.
- [ ] Press `Alt+Space` and right-click an unused title-bar area. Both open the native system menu.
- [ ] Resize from every edge and corner when the owning presenter allows resizing.
- [ ] Maximize on each monitor without covering its taskbar.
- [ ] Move the window between monitors with different scaling. The title-bar height, caption-button insets, and interactive regions stay aligned.
- [ ] Open two windows that each have a `FluentTitleBar`, then close either one. The remaining window keeps its title bar and caption controls working.
- [ ] Switch focus between windows. Active and inactive native caption colors update for both windows.

Record the Windows build, monitor scaling, application, resize mode or presenter, and any failed item with the release validation results. This checklist describes expected native behavior; unchecked items have not been verified on a desktop session.
