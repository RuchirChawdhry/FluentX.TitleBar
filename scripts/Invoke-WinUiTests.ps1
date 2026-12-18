param(
    [Parameter(Mandatory)]
    [string]$ProjectPath,

    [Parameter(Mandatory)]
    [string]$ResultsDirectory
)

$ErrorActionPreference = 'Stop'
$resolvedResultsDirectory = [System.IO.Path]::GetFullPath($ResultsDirectory)
New-Item -ItemType Directory -Force -Path $resolvedResultsDirectory | Out-Null

$testListing = & dotnet run --project $ProjectPath --configuration Release --no-build -- --list-tests text
if ($LASTEXITCODE -ne 0) {
    throw "WinUI test discovery failed with exit code $LASTEXITCODE."
}

$testNames = [System.Collections.Generic.List[string]]::new()
foreach ($line in $testListing) {
    if ($line -match '^\s{2}([A-Za-z_][A-Za-z0-9_]*)\s*$') {
        $testNames.Add($Matches[1])
    }
}

if ($testNames.Count -eq 0) {
    throw 'WinUI test discovery returned no test names.'
}

foreach ($testName in $testNames) {
    $testResultsDirectory = Join-Path $resolvedResultsDirectory $testName
    New-Item -ItemType Directory -Force -Path $testResultsDirectory | Out-Null
    Write-Output "Running WinUI test in an isolated process: $testName"

    & dotnet run --project $ProjectPath --configuration Release --no-build -- --filter "Name=$testName" --report-trx --results-directory $testResultsDirectory --output Detailed
    if ($LASTEXITCODE -ne 0) {
        throw "WinUI test $testName failed with exit code $LASTEXITCODE."
    }
}
