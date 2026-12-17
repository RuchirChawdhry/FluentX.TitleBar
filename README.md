# FluentX.TitleBar

Windows title bar controls in two NuGet packages: `FluentX.TitleBar.WinUI` and `FluentX.TitleBar.Wpf`.

## Build and package

From the repository root on Windows with the .NET SDK specified in `global.json`:

```powershell
pwsh -File ./scripts/Test-Packages.ps1
```

CI builds both libraries and galleries, runs both test projects, and uploads preview packages and TRX reports. Zero passing tests are reported as warnings on ordinary CI runs.

A stable version tag such as `v1.0.0` triggers **Release candidate**. It requires passing tests in both suites, packs only the two libraries with the tag's version, and uploads the packages and SHA-256 checksums. It does **not** publish a GitHub Release or push to NuGet. Review the package metadata and test the gallery windows interactively before publishing.
