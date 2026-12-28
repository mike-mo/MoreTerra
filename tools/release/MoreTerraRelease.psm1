#Requires -Version 7.4
<#
    Shared release logic for MoreTerra.

    Used by .github/workflows/release.yml and for local checks:
      tools/release/package.ps1        builds, packages and verifies MoreTerra_Binaries.zip
      tools/release/prepare-draft.ps1  creates the vX.Y.Z tag and an unpublished draft release
      tools/release/Test-Release.ps1   offline checks against a simulated GitHub

    Nothing here publishes a release, moves a tag or replaces an uploaded asset.
#>
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..' '..')).Path
$script:ProjectPath = Join-Path $script:RepoRoot 'WorldView' 'MoreTerra.csproj'

$script:ZipName = 'MoreTerra_Binaries.zip'
$script:SumsName = 'SHA256SUMS'
$script:AssetNames = @($script:ZipName, $script:SumsName)

# Exact contents of the archive root. Anything else (PDBs, settings, saves, folders) fails the build.
$script:PackageFiles = @(
    'MoreTerra.exe'
    'MoreTerra.dll'
    'MoreTerra.deps.json'
    'MoreTerra.runtimeconfig.json'
    'MoreTerraNoGui.bat'
    'Microsoft.Web.WebView2.Core.dll'
    'Microsoft.Web.WebView2.WinForms.dll'
    'WebView2Loader.dll'
    'WebView2-LICENSE.txt'
    'WebView2-NOTICE.txt'
    'LICENSE.txt'
    'THIRD-PARTY-NOTICES.txt'
)

# ------------------------------------------------------------------ versions and hashes

function Assert-ReleaseVersion {
    param([Parameter(Mandatory)][AllowEmptyString()][string]$Version)
    if ($Version -notmatch '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$') {
        throw "Project version '$Version' is not a stable X.Y.Z version. Set <Version> in WorldView/MoreTerra.csproj to something like 2.0.0."
    }
}

function Assert-CommitSha {
    param([Parameter(Mandatory)][AllowEmptyString()][string]$Commit)
    if ($Commit -cnotmatch '^[0-9a-f]{40}$') {
        throw "'$Commit' is not a full 40 character commit SHA."
    }
}

function Get-ProjectVersion {
    $version = (& dotnet msbuild $script:ProjectPath -getProperty:Version -nologo | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { throw "dotnet msbuild could not read the project version (exit $LASTEXITCODE)." }
    Assert-ReleaseVersion $version
    return $version
}

function Get-FileSha256 {
    param([Parameter(Mandatory)][string]$Path)
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Read-Sha256Sums {
    <# Parses a SHA256SUMS file ("<hash>  <name>" per line) into a hashtable. #>
    param([Parameter(Mandatory)][string]$Path)
    $sums = @{}
    foreach ($line in Get-Content -LiteralPath $Path) {
        if ($line -eq '') { continue }
        if ($line -cnotmatch '^([0-9a-f]{64})  (\S+)$') { throw "Malformed line in ${Path}: '$line'" }
        if ($sums.ContainsKey($Matches[2])) { throw "Duplicate entry for $($Matches[2]) in $Path" }
        $sums[$Matches[2]] = $Matches[1]
    }
    return $sums
}

function Assert-ReleaseAssets {
    <#
        Checks that a directory holds exactly MoreTerra_Binaries.zip and SHA256SUMS, that the
        checksum file covers only the ZIP and that the ZIP has the expected hash. Returns the hash.
    #>
    param(
        [Parameter(Mandatory)][string]$Directory,
        [string]$ExpectedSha256
    )
    $names = @(Get-ChildItem -LiteralPath $Directory -Force | ForEach-Object Name | Sort-Object)
    $expected = @($script:AssetNames | Sort-Object)
    if (($names -join '|') -ne ($expected -join '|')) {
        throw "Release files in $Directory are '$($names -join ', ')', expected '$($expected -join ', ')'."
    }
    $sums = Read-Sha256Sums (Join-Path $Directory $script:SumsName)
    if ($sums.Count -ne 1 -or -not $sums.ContainsKey($script:ZipName)) {
        throw "$script:SumsName must list only $script:ZipName."
    }
    $actual = Get-FileSha256 (Join-Path $Directory $script:ZipName)
    if ($sums[$script:ZipName] -ne $actual) {
        throw "$script:ZipName hashes to $actual but $script:SumsName says $($sums[$script:ZipName])."
    }
    if ($ExpectedSha256 -and $ExpectedSha256 -ne $actual) {
        throw "$script:ZipName hashes to $actual but the build reported $ExpectedSha256."
    }
    return $actual
}

# ------------------------------------------------------------------ packaging

function Assert-PackageContents {
    param(
        [Parameter(Mandatory)][string]$Directory,
        [Parameter(Mandatory)][string]$Version
    )
    $items = @(Get-ChildItem -LiteralPath $Directory -Force -Recurse)
    $folders = @($items | Where-Object PSIsContainer)
    if ($folders) { throw "Package must not contain folders: $($folders.Name -join ', ')" }

    $names = @($items | ForEach-Object Name | Sort-Object)
    $missing = @($script:PackageFiles | Where-Object { $_ -notin $names })
    $extra = @($names | Where-Object { $_ -notin $script:PackageFiles })
    if ($missing) { throw "Package is missing: $($missing -join ', ')" }
    if ($extra) { throw "Package has unexpected files: $($extra -join ', '). Add them to `$PackageFiles in tools/release/MoreTerraRelease.psm1 if they belong in the release." }

    $binaries = if ($IsWindows) { 'MoreTerra.dll', 'MoreTerra.exe' } else { @('MoreTerra.dll') }
    foreach ($binary in $binaries) {
        $info = (Get-Item -LiteralPath (Join-Path $Directory $binary)).VersionInfo
        if ($info.ProductVersion -ne $Version) {
            throw "$binary has product version '$($info.ProductVersion)', expected '$Version'."
        }
    }
    $runtime = Get-Content -LiteralPath (Join-Path $Directory 'MoreTerra.runtimeconfig.json') -Raw | ConvertFrom-Json
    $frameworks = @($runtime.runtimeOptions.frameworks | ForEach-Object name)
    if ('Microsoft.WindowsDesktop.App' -notin $frameworks) {
        throw "MoreTerra.runtimeconfig.json does not reference the .NET Desktop Runtime."
    }
}

function Assert-EmptyOutputDirectory {
    param([Parameter(Mandatory)][string]$Path)
    if ((Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Output path '$Path' is a file. Choose a new or empty folder."
    }
    if ((Test-Path -LiteralPath $Path) -and @(Get-ChildItem -LiteralPath $Path -Force).Count -gt 0) {
        throw "Output folder '$Path' is not empty. The packager never deletes files; choose a new or empty folder, or empty this one yourself."
    }
}

function New-MoreTerraPackage {
    <#
        Publishes MoreTerra for win-x64 (framework-dependent), zips it with the license files,
        checks the extracted archive and writes SHA256SUMS. Everything is built in a private temp
        folder; only MoreTerra_Binaries.zip and SHA256SUMS are copied to OutputDirectory, which
        must be new or empty. Returns one object with version, tag and hash.
    #>
    param([Parameter(Mandatory)][string]$OutputDirectory)
    $OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
    Assert-EmptyOutputDirectory $OutputDirectory
    $version = Get-ProjectVersion

    $work = Join-Path ([IO.Path]::GetTempPath()) ("moreterra-package-" + [Guid]::NewGuid().ToString('n'))
    $staging = Join-Path $work 'staging'
    $extracted = Join-Path $work 'extracted'
    $assets = Join-Path $work 'assets'
    try {
        New-Item -ItemType Directory -Path $staging, $extracted, $assets | Out-Null

        # Build output goes to the console, never into this function's return value.
        & dotnet publish $script:ProjectPath -c Release -r win-x64 --self-contained false -o $staging `
            -p:DebugType=none -p:DebugSymbols=false -p:ContinuousIntegrationBuild=true --nologo | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed (exit $LASTEXITCODE)." }

        Copy-Item -LiteralPath (Join-Path $script:RepoRoot 'LICENSE') -Destination (Join-Path $staging 'LICENSE.txt')
        Copy-Item -LiteralPath (Join-Path $script:RepoRoot 'THIRD-PARTY-NOTICES.txt') -Destination $staging
        Assert-PackageContents -Directory $staging -Version $version

        $zip = Join-Path $assets $script:ZipName
        Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $zip -CompressionLevel Optimal

        # Check what users will actually get: the extracted archive.
        Expand-Archive -LiteralPath $zip -DestinationPath $extracted
        Assert-PackageContents -Directory $extracted -Version $version

        $hash = Get-FileSha256 $zip
        [IO.File]::WriteAllText((Join-Path $assets $script:SumsName), "$hash  $($script:ZipName)`n")
        Assert-ReleaseAssets -Directory $assets -ExpectedSha256 $hash | Out-Null

        # Hand over only the two release files, and only into a folder that is still empty.
        Assert-EmptyOutputDirectory $OutputDirectory
        New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
        foreach ($name in $script:AssetNames) {
            Copy-Item -LiteralPath (Join-Path $assets $name) -Destination (Join-Path $OutputDirectory $name)
        }
        Assert-ReleaseAssets -Directory $OutputDirectory -ExpectedSha256 $hash | Out-Null

        return [pscustomobject]@{
            Version = $version; Tag = "v$version"; Sha256 = $hash
            Zip = (Join-Path $OutputDirectory $script:ZipName)
        }
    }
    finally {
        Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# ------------------------------------------------------------------ GitHub access

# All GitHub calls go through this script block so Test-Release.ps1 can swap in a simulation.
# With -OutFile, stdout is written to that file byte for byte (PowerShell 7.4+ keeps native
# command bytes when redirecting to a file), which is how release assets are downloaded.
$script:GhInvoker = {
    param([string[]]$Arguments, [string]$OutFile)
    if ($OutFile) {
        $errFile = [IO.Path]::GetTempFileName()
        try {
            & gh @Arguments > $OutFile 2> $errFile
            $code = $LASTEXITCODE
            [pscustomobject]@{ ExitCode = $code; Output = (Get-Content -LiteralPath $errFile -Raw) }
        }
        finally { Remove-Item -LiteralPath $errFile -Force -ErrorAction SilentlyContinue }
    }
    else {
        $output = & gh @Arguments 2>&1
        [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = ($output | Out-String).Trim() }
    }
}

function Set-GhInvoker {
    param([Parameter(Mandatory)][scriptblock]$Invoker)
    $script:GhInvoker = $Invoker
}

function Invoke-Gh {
    param([Parameter(Mandatory)][string[]]$Arguments, [string]$OutFile)
    $result = & $script:GhInvoker $Arguments $OutFile
    if ($result.ExitCode -ne 0) {
        throw "gh $($Arguments -join ' ') failed (exit $($result.ExitCode)): $($result.Output)"
    }
    return $result.Output
}

function Get-TagInfo {
    <#
        Returns @{ Commit; Annotated } for a tag, or $null if there is no tag. Annotated is true only
        for an annotated tag object with this tag name that points straight at a commit.
    #>
    param([string]$Repo, [string]$Tag)
    $refs = @(Invoke-Gh @('api', "repos/$Repo/git/matching-refs/tags/$Tag") | ConvertFrom-Json)
    $ref = @($refs | Where-Object { $_.ref -ceq "refs/tags/$Tag" })
    if ($ref.Count -eq 0) { return $null }
    $object = $ref[0].object
    if ($object.type -eq 'commit') {
        return [pscustomobject]@{ Commit = $object.sha; Annotated = $false }
    }
    if ($object.type -ne 'tag') { throw "Tag $Tag points to a $($object.type), not a commit." }
    $tagObject = Invoke-Gh @('api', "repos/$Repo/git/tags/$($object.sha)") | ConvertFrom-Json
    if ($tagObject.object.type -ne 'commit') {
        throw "Tag $Tag points to another $($tagObject.object.type) object, not straight to a commit."
    }
    return [pscustomobject]@{ Commit = $tagObject.object.sha; Annotated = ($tagObject.tag -ceq $Tag) }
}

function Get-ReleasesForTag {
    <# Lists releases for a tag, drafts included (seeing drafts needs push access, which the draft job has). #>
    param([string]$Repo, [string]$Tag)
    $filter = '.[] | select(.tag_name == "' + $Tag + '") | {id, draft, tag_name, html_url}'
    $lines = Invoke-Gh @('api', "repos/$Repo/releases?per_page=100", '--paginate', '--jq', $filter)
    return @($lines -split "`r?`n" | Where-Object { $_.Trim() } | ForEach-Object { $_ | ConvertFrom-Json })
}

function Get-Release {
    param([string]$Repo, [long]$Id)
    return Invoke-Gh @('api', "repos/$Repo/releases/$Id") | ConvertFrom-Json
}

function Get-ReleaseAssetSha256 {
    <# Downloads one release asset by its ID (not by tag) and returns its SHA-256. #>
    param([string]$Repo, [long]$AssetId)
    $file = Join-Path ([IO.Path]::GetTempPath()) ("moreterra-asset-" + [Guid]::NewGuid().ToString('n'))
    try {
        Invoke-Gh @('api', "repos/$Repo/releases/assets/$AssetId", '-H', 'Accept: application/octet-stream') -OutFile $file | Out-Null
        if (-not (Test-Path -LiteralPath $file)) { throw "Downloading release asset $AssetId produced no file." }
        return Get-FileSha256 $file
    }
    finally {
        Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue
    }
}

function Send-ReleaseAsset {
    <# Uploads one file to the release with this ID. GitHub refuses a name that already exists. #>
    param([string]$Repo, [long]$ReleaseId, [string]$Path)
    $name = Split-Path -Leaf $Path
    Invoke-Gh @('api', '--method', 'POST', '-H', 'Content-Type: application/octet-stream',
        "https://uploads.github.com/repos/$Repo/releases/$ReleaseId/assets?name=$name", '--input', $Path) | Out-Null
}

function Get-RuntimeNotes {
    param([string]$Version)
    return @"
## Requirements

MoreTerra $Version runs on Windows x64 and needs the **.NET 11 Desktop Runtime**. If it's missing, Windows shows a download prompt when you start MoreTerra. To install it ahead of time:

``````
winget install Microsoft.DotNet.DesktopRuntime.11
``````

## Download

Download ``MoreTerra_Binaries.zip``, extract it and run ``MoreTerra.exe`` (or ``MoreTerraNoGui.bat --help`` for the command line). ``SHA256SUMS`` holds the ZIP's SHA-256 checksum.

"@
}

# ------------------------------------------------------------------ draft release

function Assert-ReleaseTag {
    <# The release tag must exist, be annotated and point at the built commit. #>
    param([string]$Repo, [string]$Tag, [string]$Commit)
    $info = Get-TagInfo -Repo $Repo -Tag $Tag
    if ($null -eq $info) { throw "Tag $Tag no longer exists." }
    if (-not $info.Annotated) { throw "Tag $Tag is not an annotated tag." }
    if ($info.Commit -ne $Commit) { throw "Tag $Tag now points to $($info.Commit), not the built commit $Commit." }
}

function Get-CheckedDraft {
    <# Reads the release by ID and checks it is still an unpublished draft for the expected tag. #>
    param([string]$Repo, [string]$Tag, [long]$Id)
    $release = Get-Release -Repo $Repo -Id $Id
    if ($release.id -ne $Id) { throw "GitHub returned release $($release.id) when asked for release $Id." }
    if (-not $release.draft) { throw "Release $Tag is no longer a draft ($($release.html_url)). Published releases are never changed." }
    if ($release.tag_name -cne $Tag) { throw "Draft release $Id now points to tag '$($release.tag_name)', expected $Tag. Nothing more was uploaded." }
    return $release
}

function Get-DraftAssetKey($release) {
    # GitHub gives a replaced file a new asset ID, so IDs, names and states identify what is attached.
    return (@($release.assets) | ForEach-Object { "$($_.id)|$($_.name)|$($_.state)" } | Sort-Object) -join ';'
}

function Get-VerifiedDraftAsset {
    <#
        Checks that the release with this ID is still an unpublished draft for the expected tag and
        that every file already on it is one of ours, fully uploaded and byte-identical to this
        build (downloaded by asset ID). Returns the names of the files that are there and a key of
        the attached assets for Assert-DraftUnchanged. Read only.
    #>
    param([string]$Repo, [string]$Tag, [long]$Id, [string]$AssetDirectory)
    $release = Get-CheckedDraft -Repo $Repo -Tag $Tag -Id $Id
    $present = [System.Collections.Generic.List[string]]::new()
    foreach ($asset in @($release.assets)) {
        if ($asset.name -notin $script:AssetNames) {
            throw "Draft $Tag has an unexpected asset '$($asset.name)'. Delete it from the draft by hand, then run again."
        }
        if ($asset.state -ne 'uploaded') {
            throw "Asset $($asset.name) on draft $Tag is in state '$($asset.state)'. Delete that asset from the draft by hand, then run again."
        }
        $remote = Get-ReleaseAssetSha256 -Repo $Repo -AssetId $asset.id
        $local = Get-FileSha256 (Join-Path $AssetDirectory $asset.name)
        if ($remote -ne $local) {
            throw "Asset $($asset.name) on draft $Tag has different bytes ($remote) than this build ($local). Assets are never replaced."
        }
        $present.Add($asset.name)
    }
    return [pscustomobject]@{ Names = $present.ToArray(); AssetKey = (Get-DraftAssetKey $release) }
}

function Assert-DraftUnchanged {
    <# Cheap re-read right before an upload: same draft, same tag, same attached assets as verified. #>
    param([string]$Repo, [string]$Tag, [long]$Id, [string]$AssetKey)
    $release = Get-CheckedDraft -Repo $Repo -Tag $Tag -Id $Id
    if ((Get-DraftAssetKey $release) -cne $AssetKey) {
        throw "The files on draft $Tag changed while they were being checked. Nothing more was uploaded; check the draft and run again."
    }
}

function Invoke-PrepareDraftRelease {
    <#
        Creates (or resumes) the annotated vX.Y.Z tag and an unpublished draft release for an
        already built and verified package. Never publishes, moves a tag or replaces an asset.

        GitHub has no compare-and-swap for releases, so a check and the write that follows it are
        separate requests. Before every upload the files already on the draft are downloaded and
        compared, then the tag and the draft (state, tag and attached assets) are read again as
        the last requests before the upload, and everything is checked once more at the end. That
        leaves a short window (those last reads and the upload itself) that can't be closed: if
        someone with write access publishes or retags the draft during it, one file can still
        land on it. The final check then fails the run and says so.
    #>
    param(
        [Parameter(Mandatory)][string]$Repo,
        [Parameter(Mandatory)][AllowEmptyString()][string]$Ref,
        [Parameter(Mandatory)][AllowEmptyString()][string]$Version,
        [Parameter(Mandatory)][AllowEmptyString()][string]$Commit,
        [Parameter(Mandatory)][AllowEmptyString()][string]$ExpectedSha256,
        [Parameter(Mandatory)][string]$AssetDirectory
    )

    # Guards run before any GitHub call.
    if ($Ref -cne 'refs/heads/master') {
        throw "Draft releases can only be prepared from master, not '$Ref'. Use Build only for other branches."
    }
    Assert-ReleaseVersion $Version
    Assert-CommitSha $Commit
    if ($ExpectedSha256 -cnotmatch '^[0-9a-f]{64}$') { throw "The build did not report a valid SHA-256 for the package." }
    Assert-ReleaseAssets -Directory $AssetDirectory -ExpectedSha256 $ExpectedSha256 | Out-Null
    $tag = "v$Version"
    $title = "MoreTerra $tag"
    $log = [System.Collections.Generic.List[string]]::new()

    # 1. Preflight, read only: tag, releases for the tag (drafts included) and their assets.
    #    Any conflict stops the run here, before anything is written.
    $tagInfo = Get-TagInfo -Repo $Repo -Tag $tag
    if ($null -ne $tagInfo) {
        if ($tagInfo.Commit -ne $Commit) {
            throw "Tag $tag points to $($tagInfo.Commit), not the built commit $Commit. Tags are never moved; raise <Version> in WorldView/MoreTerra.csproj for a new release."
        }
        if (-not $tagInfo.Annotated) {
            throw "Tag $tag exists but is a lightweight tag; release tags must be annotated. Nothing was changed. Delete that tag by hand if it was a mistake, or raise the version."
        }
    }
    $releases = @(Get-ReleasesForTag -Repo $Repo -Tag $tag)
    if ($releases.Count -gt 1) { throw "Found $($releases.Count) releases for $tag. Delete the extra drafts by hand, then run again." }
    if ($releases.Count -eq 1) {
        if (-not $releases[0].draft) {
            throw "Release $tag is already published ($($releases[0].html_url)). Published releases are never changed; raise the version for a new release."
        }
        if ($null -eq $tagInfo) {
            throw "A draft release for $tag exists ($($releases[0].html_url)) but the tag does not, so its files may not come from this build. Nothing was changed. Delete that draft by hand, then run again."
        }
        Get-VerifiedDraftAsset -Repo $Repo -Tag $tag -Id $releases[0].id -AssetDirectory $AssetDirectory | Out-Null
    }

    # 2. Tag and draft, only for what is missing.
    if ($null -eq $tagInfo) {
        $tagObject = Invoke-Gh @('api', '-X', 'POST', "repos/$Repo/git/tags",
            '-f', "tag=$tag", '-f', "message=$title", '-f', "object=$Commit", '-f', 'type=commit') | ConvertFrom-Json
        Invoke-Gh @('api', '-X', 'POST', "repos/$Repo/git/refs", '-f', "ref=refs/tags/$tag", '-f', "sha=$($tagObject.sha)") | Out-Null
        Assert-ReleaseTag -Repo $Repo -Tag $tag -Commit $Commit
        $log.Add("Created annotated tag $tag.")
    }
    else {
        $log.Add("Annotated tag $tag already points to the built commit.")
    }

    if ($releases.Count -eq 1) {
        $log.Add("Resuming draft release $tag.")
    }
    else {
        $notes = Join-Path ([IO.Path]::GetTempPath()) ("moreterra-notes-" + [Guid]::NewGuid().ToString('n') + '.md')
        try {
            Set-Content -LiteralPath $notes -Value (Get-RuntimeNotes $Version) -Encoding utf8NoBOM
            $createdUrl = Invoke-Gh @('release', 'create', $tag, '--repo', $Repo, '--draft', '--verify-tag',
                '--title', $title, '--notes-file', $notes, '--generate-notes')
        }
        finally {
            Remove-Item -LiteralPath $notes -Force -ErrorAction SilentlyContinue
        }
        # The list can lag a successful create. Retry only an empty list, never the write.
        $maxChecks = 5
        for ($check = 1; $check -le $maxChecks; $check++) {
            if ($check -gt 1) { Start-Sleep -Seconds ($check - 1) }
            $releases = @(Get-ReleasesForTag -Repo $Repo -Tag $tag)
            if ($releases.Count -gt 0) { break }
        }
        if ($releases.Count -eq 0) {
            throw "The new draft for $tag was not visible after $maxChecks checks. Check GitHub and re-run the failed job."
        }
        if ($releases.Count -ne 1 -or -not $releases[0].draft) {
            throw "Expected exactly one unpublished draft for $tag. Check the releases before retrying."
        }
        # gh release create prints the draft's unique untagged URL, not its numeric ID.
        if (-not $createdUrl -or $releases[0].html_url -cne $createdUrl) {
            throw "The release listed for $tag does not match the newly created draft. Nothing was uploaded."
        }
        $log.Add("Created draft release $title.")
    }
    $releaseId = [long]$releases[0].id

    # 3. Upload missing files to that release ID. Before each upload, check that every file
    #    already attached matches this build (the slow part), then, as the last reads before the
    #    upload, that the tag is still annotated at the built commit and the release is still a
    #    draft for this tag with the same files attached.
    foreach ($name in $script:AssetNames) {
        $verified = Get-VerifiedDraftAsset -Repo $Repo -Tag $tag -Id $releaseId -AssetDirectory $AssetDirectory
        if ($name -in $verified.Names) {
            $log.Add("$name was already attached with matching bytes.")
            continue
        }
        Assert-ReleaseTag -Repo $Repo -Tag $tag -Commit $Commit
        Assert-DraftUnchanged -Repo $Repo -Tag $tag -Id $releaseId -AssetKey $verified.AssetKey
        Send-ReleaseAsset -Repo $Repo -ReleaseId $releaseId -Path (Join-Path $AssetDirectory $name)
        $log.Add("Uploaded $name.")
    }

    # 4. Final check of what a maintainer will review.
    Assert-ReleaseTag -Repo $Repo -Tag $tag -Commit $Commit
    $present = @((Get-VerifiedDraftAsset -Repo $Repo -Tag $tag -Id $releaseId -AssetDirectory $AssetDirectory).Names | Sort-Object)
    if (($present -join '|') -ne (@($script:AssetNames | Sort-Object) -join '|')) {
        throw "Draft $tag has assets '$($present -join ', ')', expected '$($script:AssetNames -join ', ')'."
    }
    $release = Get-Release -Repo $Repo -Id $releaseId

    return [pscustomobject]@{ Tag = $tag; Url = $release.html_url; Commit = $Commit; Log = $log.ToArray() }
}

Export-ModuleMember -Function Assert-ReleaseVersion, Assert-CommitSha, Get-ProjectVersion, Get-FileSha256, `
    Read-Sha256Sums, Assert-ReleaseAssets, Assert-PackageContents, Assert-EmptyOutputDirectory, New-MoreTerraPackage, Set-GhInvoker, `
    Get-TagInfo, Get-ReleasesForTag, Invoke-PrepareDraftRelease, Get-RuntimeNotes
