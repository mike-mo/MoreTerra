#Requires -Version 7.4
<#
.SYNOPSIS
    Creates the vX.Y.Z tag and an unpublished draft release from a verified build artifact.

.DESCRIPTION
    Run by the release workflow's draft job with the built-in GITHUB_TOKEN. Inputs come from
    the build job, never from free-form workflow input. Safe to re-run: it reuses a tag only at
    the same commit, resumes a draft for the same tag and uploads only missing assets whose
    bytes match. It never publishes a release, moves a tag or replaces an asset.
#>
param(
    [Parameter(Mandatory)][string]$Repo,
    [Parameter(Mandatory)][AllowEmptyString()][string]$Ref,
    [Parameter(Mandatory)][AllowEmptyString()][string]$Version,
    [Parameter(Mandatory)][AllowEmptyString()][string]$Commit,
    [Parameter(Mandatory)][AllowEmptyString()][string]$Sha256,
    [Parameter(Mandatory)][string]$AssetDirectory
)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'MoreTerraRelease.psm1') -Force

try {
    $result = Invoke-PrepareDraftRelease -Repo $Repo -Ref $Ref -Version $Version -Commit $Commit `
        -ExpectedSha256 $Sha256 -AssetDirectory $AssetDirectory
}
catch {
    if ($env:GITHUB_STEP_SUMMARY) {
        @(
            "## Draft release was not finished"
            ''
            "``$($_.Exception.Message)``"
            ''
            'Nothing was published, no tag was moved and no asset was replaced. Anything this run created (tag or draft) is left as it was.'
            'After fixing the cause, re-run the failed jobs of this run: it reuses the same verified build artifact and picks up where it stopped.'
            ''
        ) | Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Encoding utf8
    }
    throw
}

$result.Log | ForEach-Object { Write-Host $_ }
Write-Host "Draft ready for review: $($result.Url)"

if ($env:GITHUB_STEP_SUMMARY) {
    @(
        "## Draft release $($result.Tag) is ready for review"
        ''
        "- Draft: $($result.Url)"
        "- Tag ``$($result.Tag)`` points to ``$($result.Commit)``"
        "- Assets: ``MoreTerra_Binaries.zip`` and ``SHA256SUMS`` (bytes checked against this run's build)"
        ''
        'The release is not published. Review the notes and downloads, then select **Publish release** on GitHub.'
        ''
        ($result.Log | ForEach-Object { "- $_" })
        ''
    ) | Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Encoding utf8
}
