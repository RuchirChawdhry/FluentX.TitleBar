param(
    [Parameter(Mandatory)]
    [string]$ProjectPath,

    [Parameter(Mandatory)]
    [string]$ResultsDirectory
)

$ErrorActionPreference = 'Stop'
$resolvedResultsDirectory = [System.IO.Path]::GetFullPath($ResultsDirectory)
New-Item -ItemType Directory -Force -Path $resolvedResultsDirectory | Out-Null
$env:FLUENTX_FAILURE_PROBE = '1'

try {
    dotnet run --project $ProjectPath --configuration Release --no-build -- --filter 'Name=IntentionalFailureProbe' --report-trx --results-directory $resolvedResultsDirectory
    $probeExitCode = $LASTEXITCODE
}
finally {
    Remove-Item Env:FLUENTX_FAILURE_PROBE -ErrorAction SilentlyContinue
}

if ($probeExitCode -eq 0) {
    throw "The intentional MTP assertion returned exit code 0 for $ProjectPath."
}

$trxFiles = @(Get-ChildItem -LiteralPath $resolvedResultsDirectory -Filter '*.trx' -File -Recurse)
if ($trxFiles.Count -ne 1) {
    throw "Expected one TRX from the MTP failure probe, found $($trxFiles.Count) for $ProjectPath."
}

[xml]$trx = Get-Content -LiteralPath $trxFiles[0].FullName -Raw
$failedResults = @($trx.SelectNodes("//*[local-name()='UnitTestResult']") | Where-Object { $_.GetAttribute('outcome') -eq 'Failed' })
if ($failedResults.Count -ne 1 -or -not $trx.OuterXml.Contains('Intentional MTP failure probe.')) {
    throw "The TRX did not record exactly the deliberate failing assertion for $ProjectPath."
}

Write-Output "Verified that a deliberate failed assertion returns nonzero and is saved in $($trxFiles[0].FullName)."
$global:LASTEXITCODE = 0
