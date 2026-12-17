# Visual regression captures

The visual regression runner captures both gallery implementations at 100%, 125%, 150%, 200%, and 300% Windows display scaling. At each scale it captures active, inactive, maximized, compact, and high-contrast states. The generated `manifest.json` records the measured center alignment, and `index.html` provides a review checklist for clipped glyphs, uneven spacing, blurry icons, and clipped focus rings.

## Windows runner setup

The [`Visual regression matrix`](../.github/workflows/visual-regression.yml) workflow uses one self-hosted Windows runner label per scale: `fluentx-dpi-100`, `fluentx-dpi-125`, `fluentx-dpi-150`, `fluentx-dpi-200`, and `fluentx-dpi-300`. Configure each runner with the matching Windows display scale and a physical display resolution large enough for the 1120 by 680 DIP capture window. At 300%, that window needs at least 3360 by 2040 physical pixels.

Run the GitHub Actions runner in an interactive, logged-in desktop session so UI Automation can start the galleries, focus controls, and capture visible windows. Keep one runner host per scale and do not run another capture on the same desktop at the same time: the tool temporarily toggles Windows high contrast and restores the previous flags and color scheme in a `finally` block. The scale check fails early when a runner's actual DPI does not match its assigned label.

Dispatch the workflow from GitHub Actions. Download the five `visual-regression-<scale>-percent` artifacts and open each `index.html` to review the screenshots. The 1-DIP center drift check is automated; the other visual defect flags are human-reviewed and can be exported from the report.

## Development tools

The repository's local tool manifest pins XamlStyler Console. Restore it once and format the gallery XAML files with:

```powershell
dotnet tool restore
dotnet xstyler --file samples/FluentX.TitleBar.WinUI.Gallery/MainWindow.xaml,samples/FluentX.TitleBar.Wpf.Gallery/MainWindow.xaml
```

The capture app uses `FlaUI.UIA3` to locate and focus gallery controls and capture their windows. The gallery projects already reference Microsoft XAML Behaviors for reusable XAML interactions. For live inspection while editing WinUI XAML, use Visual Studio's [XAML Runtime Design Tools](https://learn.microsoft.com/en-us/windows/apps/develop/ui/xaml-runtime-design-tools), including XAML Hot Reload and the Live Visual Tree; these are Visual Studio features rather than NuGet dependencies.
