param(
    [string]$DalamudHome = $env:DALAMUD_HOME,
    [string]$NuGetPackages = $env:NUGET_PACKAGES,
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($DalamudHome) -or -not (Test-Path -LiteralPath $DalamudHome)) {
    throw "请通过 -DalamudHome 或 DALAMUD_HOME 指定有效的 Dalamud 目录。"
}

$env:DALAMUD_HOME = (Resolve-Path -LiteralPath $DalamudHome).Path
if (-not [string]::IsNullOrWhiteSpace($NuGetPackages)) {
    $env:NUGET_PACKAGES = (Resolve-Path -LiteralPath $NuGetPackages).Path
}

dotnet restore "$PSScriptRoot\SortaKinda.sln" --locked-mode
dotnet test "$PSScriptRoot\SortaKinda.Core.Tests\SortaKinda.Core.Tests.csproj" -c $Configuration --no-restore
dotnet build "$PSScriptRoot\SortaKinda.sln" -c $Configuration --no-restore
# KamiToolKit is an upstream dependency and is intentionally not reformatted as
# part of this repository's verification. Format the projects maintained here.
dotnet format "$PSScriptRoot\SortaKinda\SortaKinda.csproj" --verify-no-changes --no-restore --verbosity quiet
dotnet format "$PSScriptRoot\SortaKinda.Core\SortaKinda.Core.csproj" --verify-no-changes --no-restore --verbosity quiet
