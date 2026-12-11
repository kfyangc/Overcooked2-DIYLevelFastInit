[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
foreach ($project in Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*Regression.csproj' -File | Sort-Object Name) {
    Write-Host "=== $($project.Name) ==="
    dotnet run --project $project.FullName -c Release
    if ($LASTEXITCODE -ne 0) { throw "Tests failed: $($project.Name) (exit $LASTEXITCODE)" }
}