[CmdletBinding()]
param(
    [ValidatePattern('^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$')]
    [string] $PackageVersion = '0.0.0-ci',
    [switch] $RequireTests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$results = Join-Path $root 'artifacts/test-results'
$packages = Join-Path $root 'artifacts/packages'
$platforms = @('WinUI', 'Wpf')

function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed with exit code $LASTEXITCODE." }
}

Push-Location -LiteralPath $root
try {
    New-Item -ItemType Directory -Force -Path $results, $packages | Out-Null
    Invoke-Dotnet build FluentX.TitleBar.slnx -c Release --nologo

    $missingTests = @()
    foreach ($platform in $platforms) {
        $testName = "FluentX.TitleBar.$platform.Tests"
        $trx = Join-Path $results "$platform.trx"
        if (Test-Path -LiteralPath $trx) { Remove-Item -LiteralPath $trx }
        Invoke-Dotnet test "tests/$testName/$testName.csproj" -c Release --no-build --no-restore --logger "trx;LogFileName=$platform.trx" --results-directory $results
        if (-not (Test-Path -LiteralPath $trx)) { throw "$platform did not produce a test report." }
        $report = [xml](Get-Content -LiteralPath $trx -Raw)
        $counters = $report.TestRun.ResultSummary.Counters
        if (-not $counters) { throw "$platform test report has no result counters." }
        if ([int]$counters.passed -lt 1) {
            $missingTests += $platform
            Write-Warning "$platform has zero passing tests. CI artifacts are previews only until tests exist."
            if ($env:GITHUB_ACTIONS -eq 'true') { Write-Host "::warning::$platform has zero passing tests." }
        }
    }
    if ($missingTests.Count -gt 0 -and $RequireTests) {
        throw "Release requires passing tests in both suites. Missing: $($missingTests -join ', ')."
    }

    $checksums = foreach ($platform in $platforms) {
        $name = "FluentX.TitleBar.$platform"
        Invoke-Dotnet pack "src/$name/$name.csproj" -c Release --no-build --no-restore -o $packages "-p:PackageVersion=$PackageVersion" | Out-Host
        $file = Join-Path $packages "$name.$PackageVersion.nupkg"
        $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $([System.IO.Path]::GetFileName($file))"
    }
    $checksums | Set-Content -LiteralPath (Join-Path $packages 'SHA256SUMS.txt') -Encoding ascii
} finally {
    Pop-Location
}
