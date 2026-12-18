param(
    [string]$ResultsDirectory = 'TestResults/PackagedConsumers'
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$resultsPath = if ([System.IO.Path]::IsPathRooted($ResultsDirectory)) {
    [System.IO.Path]::GetFullPath($ResultsDirectory)
}
else {
    [System.IO.Path]::GetFullPath((Join-Path $repositoryRoot $ResultsDirectory))
}
$runToken = [Guid]::NewGuid().ToString('N')
$temporaryRoot = Join-Path ([System.IO.Path]::GetTempPath()) "fxr06.$runToken"
$feedPath = Join-Path $temporaryRoot 'feed'
$consumerRoot = Join-Path $temporaryRoot 'consumers'
$cacheRoot = Join-Path $temporaryRoot 'nuget-cache'
$nugetConfigPath = Join-Path $temporaryRoot 'NuGet.Config'
$packageOutput = Join-Path $resultsPath 'Packages'
$buildLogPath = Join-Path $resultsPath 'build.log'
$packageListingPath = Join-Path $resultsPath 'package-listing.txt'
$winUiVersion = "0.1.0-r06.winui.$runToken"
$wpfVersion = "0.1.0-r06.wpf.$runToken"

New-Item -ItemType Directory -Force -Path $resultsPath, $feedPath, $consumerRoot, $cacheRoot, $packageOutput | Out-Null
Set-Content -LiteralPath $buildLogPath -Value "R06 package consumer gate: $runToken" -Encoding utf8
$nugetConfig = [xml]::new()
$configurationNode = $nugetConfig.CreateElement('configuration')
$packageSourcesNode = $nugetConfig.CreateElement('packageSources')
$clearNode = $nugetConfig.CreateElement('clear')
$localSourceNode = $nugetConfig.CreateElement('add')
$localSourceNode.SetAttribute('key', 'r06-temporary-feed')
$localSourceNode.SetAttribute('value', $feedPath)
$nugetOrgSourceNode = $nugetConfig.CreateElement('add')
$nugetOrgSourceNode.SetAttribute('key', 'nuget.org')
$nugetOrgSourceNode.SetAttribute('value', 'https://api.nuget.org/v3/index.json')
$packageSourcesNode.AppendChild($clearNode) | Out-Null
$packageSourcesNode.AppendChild($localSourceNode) | Out-Null
$packageSourcesNode.AppendChild($nugetOrgSourceNode) | Out-Null
$configurationNode.AppendChild($packageSourcesNode) | Out-Null
$nugetConfig.AppendChild($configurationNode) | Out-Null
$nugetConfig.Save($nugetConfigPath)

# Runs one dotnet command and records its complete output for CI evidence.
function Invoke-DotnetLogged {
    param(
        [Parameter(Mandatory)]
        [string]$WorkingDirectory,

        [Parameter(Mandatory)]
        [string[]]$Arguments
    )

    Add-Content -LiteralPath $buildLogPath -Value "`n> dotnet $($Arguments -join ' ')"
    Push-Location -LiteralPath $WorkingDirectory
    try {
        & dotnet @Arguments 2>&1 | Tee-Object -FilePath $buildLogPath -Append
        $exitCode = $LASTEXITCODE
        if ($exitCode -ne 0) {
            throw "dotnet $($Arguments -join ' ') exited with code $exitCode."
        }
    }
    finally {
        Pop-Location
    }
}

# Writes every NuGet archive entry so package contents remain reviewable.
function Write-PackageListing {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $listing = [System.Collections.Generic.List[string]]::new()
    foreach ($package in Get-ChildItem -LiteralPath $feedPath -Filter '*.nupkg' -File -ErrorAction SilentlyContinue) {
        Copy-Item -LiteralPath $package.FullName -Destination $packageOutput -Force
        $listing.Add("Package: $($package.Name)")
        $archive = [System.IO.Compression.ZipFile]::OpenRead($package.FullName)
        try {
            foreach ($entry in $archive.Entries) {
                $listing.Add("  $($entry.FullName)")
            }
        }
        finally {
            $archive.Dispose()
        }
    }

    if ($listing.Count -eq 0) {
        $listing.Add('No NuGet packages were produced.')
    }

    Set-Content -LiteralPath $packageListingPath -Value $listing -Encoding utf8
}

# Confirms an isolated consumer restored the exact package from the temporary feed.
function Assert-PackageAsset {
    param(
        [Parameter(Mandatory)]
        [string]$AssetsPath,

        [Parameter(Mandatory)]
        [string]$PackageId,

        [Parameter(Mandatory)]
        [string]$PackageVersion
    )

    $assets = Get-Content -LiteralPath $AssetsPath -Raw | ConvertFrom-Json
    $packageKey = "$PackageId/$PackageVersion"
    $packageKeys = @($assets.libraries.PSObject.Properties | ForEach-Object Name)
    if ($packageKeys -notcontains $packageKey) {
        throw "The assets file did not resolve the exact local package $packageKey."
    }
}

# Launches one Release consumer and requires its in-window template check to pass.
function Invoke-ConsumerApp {
    param(
        [Parameter(Mandatory)]
        [string]$ApplicationDirectory,

        [Parameter(Mandatory)]
        [string]$ExecutableName,

        [Parameter(Mandatory)]
        [string]$ResultPath
    )

    $executables = @(Get-ChildItem -LiteralPath (Join-Path $ApplicationDirectory 'bin/Release') -Filter $ExecutableName -File -Recurse)
    if ($executables.Count -ne 1) {
        throw "Expected one Release executable named $ExecutableName, found $($executables.Count)."
    }

    $previousResultPath = $env:FLUENTX_CONSUMER_RESULT
    try {
        $env:FLUENTX_CONSUMER_RESULT = $ResultPath
        $process = Start-Process -FilePath $executables[0].FullName -WorkingDirectory $executables[0].DirectoryName -PassThru
        if (-not $process.WaitForExit(45000)) {
            $process.Kill($true)
            throw "$ExecutableName did not close after 45 seconds."
        }

        $process.Refresh()
        $result = if (Test-Path -LiteralPath $ResultPath) {
            Get-Content -LiteralPath $ResultPath -Raw
        }
        else {
            'The consumer did not produce a runtime result file.'
        }

        if ($process.ExitCode -ne 0 -or $result -notmatch '^PASS\b') {
            throw "$ExecutableName failed with exit code $($process.ExitCode): $result"
        }

        Write-Output "$ExecutableName passed: $($result.Trim())"
    }
    finally {
        $env:FLUENTX_CONSUMER_RESULT = $previousResultPath
    }
}

try {
    $winUiProject = Join-Path $repositoryRoot 'src/FluentX.TitleBar.WinUI/FluentX.TitleBar.WinUI.csproj'
    $wpfProject = Join-Path $repositoryRoot 'src/FluentX.TitleBar.Wpf/FluentX.TitleBar.Wpf.csproj'
    Invoke-DotnetLogged -WorkingDirectory $repositoryRoot -Arguments @(
        'pack', $winUiProject, '--configuration', 'Release', '--no-restore', '--output', $feedPath,
        "-p:Version=$winUiVersion", "-p:PackageVersion=$winUiVersion"
    )
    Invoke-DotnetLogged -WorkingDirectory $repositoryRoot -Arguments @(
        'pack', $wpfProject, '--configuration', 'Release', '--no-restore', '--output', $feedPath,
        "-p:Version=$wpfVersion", "-p:PackageVersion=$wpfVersion"
    )
    Write-PackageListing

    $winUiDirectory = Join-Path $consumerRoot 'WinUI'
    $wpfDirectory = Join-Path $consumerRoot 'Wpf'
    New-Item -ItemType Directory -Force -Path $winUiDirectory, $wpfDirectory | Out-Null
    Copy-Item -Path (Join-Path $repositoryRoot 'tests/packaged-consumer-templates/WinUI/*') -Destination $winUiDirectory -Recurse -Force
    Copy-Item -Path (Join-Path $repositoryRoot 'tests/packaged-consumer-templates/Wpf/*') -Destination $wpfDirectory -Recurse -Force

    $winUiProjectPath = Join-Path $winUiDirectory 'Consumer.WinUI.csproj'
    Move-Item -LiteralPath (Join-Path $winUiDirectory 'Consumer.WinUI.csproj.template') -Destination $winUiProjectPath
    $wpfProjectPath = Join-Path $wpfDirectory 'Consumer.Wpf.csproj'
    Move-Item -LiteralPath (Join-Path $wpfDirectory 'Consumer.Wpf.csproj.template') -Destination $wpfProjectPath
    foreach ($project in @(
        @{ Path = $winUiProjectPath; Version = $winUiVersion; PackageId = 'FluentX.TitleBar.WinUI' },
        @{ Path = $wpfProjectPath; Version = $wpfVersion; PackageId = 'FluentX.TitleBar.Wpf' }
    )) {
        $projectText = Get-Content -LiteralPath $project.Path -Raw
        $projectText = $projectText.Replace('__PACKAGE_VERSION__', $project.Version)
        if ($projectText -match '<ProjectReference\b') {
            throw "The generated consumer $($project.Path) must not use ProjectReference."
        }

        Set-Content -LiteralPath $project.Path -Value $projectText -NoNewline -Encoding utf8
    }

    $winUiCache = Join-Path $cacheRoot 'WinUI'
    $wpfCache = Join-Path $cacheRoot 'Wpf'
    New-Item -ItemType Directory -Force -Path $winUiCache, $wpfCache | Out-Null
    foreach ($consumer in @(
        @{ Project = $winUiProjectPath; Directory = $winUiDirectory; Cache = $winUiCache; PackageId = 'FluentX.TitleBar.WinUI'; Version = $winUiVersion },
        @{ Project = $wpfProjectPath; Directory = $wpfDirectory; Cache = $wpfCache; PackageId = 'FluentX.TitleBar.Wpf'; Version = $wpfVersion }
    )) {
        Invoke-DotnetLogged -WorkingDirectory $consumer.Directory -Arguments @(
            'restore', $consumer.Project,
            '--configfile', $nugetConfigPath,
            '--packages', $consumer.Cache
        )
        Assert-PackageAsset -AssetsPath (Join-Path $consumer.Directory 'obj/project.assets.json') -PackageId $consumer.PackageId -PackageVersion $consumer.Version
        Invoke-DotnetLogged -WorkingDirectory $consumer.Directory -Arguments @(
            'build', $consumer.Project, '--configuration', 'Release', '--no-restore'
        )
    }

    Invoke-ConsumerApp -ApplicationDirectory $winUiDirectory -ExecutableName 'Consumer.WinUI.exe' -ResultPath (Join-Path $resultsPath 'WinUI-runtime.txt')
    Invoke-ConsumerApp -ApplicationDirectory $wpfDirectory -ExecutableName 'Consumer.Wpf.exe' -ResultPath (Join-Path $resultsPath 'Wpf-runtime.txt')
    Set-Content -LiteralPath (Join-Path $resultsPath 'summary.json') -Value (@{
        winUiVersion = $winUiVersion
        wpfVersion = $wpfVersion
        winUiResult = Get-Content -LiteralPath (Join-Path $resultsPath 'WinUI-runtime.txt') -Raw
        wpfResult = Get-Content -LiteralPath (Join-Path $resultsPath 'Wpf-runtime.txt') -Raw
    } | ConvertTo-Json -Depth 4) -Encoding utf8
    $global:LASTEXITCODE = 0
}
catch {
    try {
        Write-PackageListing
    }
    catch {
        Add-Content -LiteralPath $buildLogPath -Value "Could not enumerate package contents: $($_.Exception)"
    }

    $failurePath = Join-Path $resultsPath 'failure.txt'
    $failureDetails = @(
        'R06 packed-consumer gate failed.',
        'WinUI theme URI: ms-appx:///Themes/Generic.xaml',
        'WPF theme URI: pack://application:,,,/FluentX.TitleBar.Wpf;component/Themes/Generic.xaml',
        'Full failure:',
        $_.Exception.ToString()
    ) -join [Environment]::NewLine
    Set-Content -LiteralPath $failurePath -Value $failureDetails -Encoding utf8
    throw $failureDetails
}
