#Requires -Version 7.2
<#
.SYNOPSIS
    Builds MoreTerra for Windows x64 and writes MoreTerra_Binaries.zip and SHA256SUMS.

.DESCRIPTION
    Publishes WorldView/MoreTerra.csproj (Release, win-x64, framework-dependent), packages it
    with the license files, checks the extracted archive and writes the checksum file. The
    version comes from <Version> in the project file. Used by the release workflow and locally:

        pwsh tools/release/package.ps1 -OutputDirectory out/release

    The output folder must be new or empty. Nothing in it is ever deleted, so for another run
    pick a new folder (or empty the old one yourself). Without -OutputDirectory, each run uses a
    new temp folder and prints its path.
#>
param(
    # Must be new or empty; the packager never deletes anything there.
    [string]$OutputDirectory = (Join-Path ([IO.Path]::GetTempPath()) ('moreterra-release-' + [Guid]::NewGuid().ToString('n'))),
    [string]$Commit = ''
)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'MoreTerraRelease.psm1') -Force

$package = New-MoreTerraPackage -OutputDirectory $OutputDirectory

Write-Host "MoreTerra $($package.Version) packaged: $($package.Zip)"
Write-Host "SHA-256 $($package.Sha256)"

if ($env:GITHUB_OUTPUT) {
    @(
        "version=$($package.Version)"
        "tag=$($package.Tag)"
        "sha256=$($package.Sha256)"
        "directory=$([IO.Path]::GetFullPath($OutputDirectory))"
    ) | Add-Content -LiteralPath $env:GITHUB_OUTPUT -Encoding utf8
}
if ($env:GITHUB_STEP_SUMMARY) {
    @(
        "## MoreTerra $($package.Version) build"
        ''
        '| | |'
        '|---|---|'
        "| Version | $($package.Version) (tag would be ``$($package.Tag)``) |"
        "| Commit | ``$Commit`` |"
        "| Package | ``MoreTerra_Binaries.zip`` (win-x64, needs the .NET 11 Desktop Runtime) |"
        "| SHA-256 | ``$($package.Sha256)`` |"
        ''
    ) | Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Encoding utf8
}
