$ErrorActionPreference = 'Stop'

$libraryProjects = @(
    'src/FluentX.TitleBar.WinUI/FluentX.TitleBar.WinUI.csproj',
    'src/FluentX.TitleBar.Wpf/FluentX.TitleBar.Wpf.csproj'
)

foreach ($relativePath in $libraryProjects) {
    [xml]$project = Get-Content -LiteralPath $relativePath -Raw
    $references = $project.SelectNodes('/Project/ItemGroup/ProjectReference')
    if ($references.Count -gt 0) {
        throw "Library project must not reference another project: $relativePath"
    }
}

Write-Output 'Both libraries are independent of each other and the test assemblies.'
