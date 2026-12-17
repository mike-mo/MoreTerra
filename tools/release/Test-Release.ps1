#Requires -Version 7.2
<#
.SYNOPSIS
    Offline checks for the MoreTerra release scripts. Makes no GitHub calls.

.DESCRIPTION
    Runs Invoke-PrepareDraftRelease against a simulated GitHub (tags, releases, assets) to check
    the guards, first-run behaviour, retries and conflict handling. The simulation only accepts
    the gh calls the script is meant to make, so anything that would publish, edit, delete or
    overwrite fails the test.

        pwsh tools/release/Test-Release.ps1
        pwsh tools/release/Test-Release.ps1 -Build                          # also builds and checks a real package
        pwsh tools/release/Test-Release.ps1 -PackageDirectory out/release   # checks an existing package
#>
param(
    [string]$PackageDirectory,
    [switch]$Build   # also runs a real package build into a fresh temp folder (needs the .NET SDK)
)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'MoreTerraRelease.psm1') -Force

$Repo = 'example/MoreTerra'
$Commit = 'a' * 40
$OtherCommit = 'b' * 40
$script:Failures = 0
$script:Passed = 0

# ------------------------------------------------------------------ simulated GitHub

function New-FakeGitHub {
    [pscustomobject]@{
        Refs = @{}          # 'refs/tags/v2.0.0' -> @{ type; sha }
        TagObjects = @{}    # sha -> @{ type; sha }
        Releases = [System.Collections.Generic.List[object]]::new()
        Calls = [System.Collections.Generic.List[string]]::new()
        Notes = $null
        FailWhen = $null    # scriptblock($arguments) -> error text to simulate an API failure
        OnCall = $null      # scriptblock($arguments) run before each call, to change state mid-run
        NextId = 100
    }
}

function Add-FakeRelease($gh, [string]$Tag, [bool]$Draft) {
    $release = [pscustomobject]@{ id = $gh.NextId++; tag_name = $Tag; draft = $Draft; html_url = "https://github.com/$Repo/releases/$Tag"; assets = [System.Collections.Generic.List[object]]::new() }
    $gh.Releases.Add($release)
    return $release
}

function Add-FakeAsset($gh, $release, [string]$Name, [byte[]]$Bytes, [string]$State = 'uploaded') {
    $release.assets.Add([pscustomobject]@{ id = $gh.NextId++; name = $Name; state = $State; bytes = $Bytes })
}

function Get-Flag([string[]]$a, [string]$flag) {
    $i = [Array]::IndexOf($a, $flag)
    if ($i -lt 0 -or $i + 1 -ge $a.Count) { return $null }
    return $a[$i + 1]
}

function Get-Fields([string[]]$a) {
    $fields = @{}
    for ($i = 0; $i -lt $a.Count - 1; $i++) {
        if ($a[$i] -eq '-f') { $k, $v = $a[$i + 1] -split '=', 2; $fields[$k] = $v }
    }
    return $fields
}

function Invoke-FakeGh($gh, [string[]]$a) {
    $line = $a -join ' '
    $gh.Calls.Add($line)
    $ok = { param($out) [pscustomobject]@{ ExitCode = 0; Output = $out } }
    $err = { param($out) [pscustomobject]@{ ExitCode = 1; Output = $out } }
    if ($gh.OnCall) { & $gh.OnCall $a }
    if ($gh.FailWhen) { $failure = & $gh.FailWhen $a; if ($failure) { return & $err $failure } }

    if ($a[0] -eq 'api') {
        $post = $a -contains '-X'
        if ($post -and (Get-Flag $a '-X') -ne 'POST') { throw "Unexpected API method: $line" }
        $endpoint = @($a | Where-Object { $_ -like "repos/$Repo*" })[0]
        switch -Regex ($endpoint) {
            "^repos/$Repo/git/matching-refs/tags/(.+)$" {
                $prefix = "refs/tags/$($Matches[1])"
                $refs = @($gh.Refs.Keys | Where-Object { $_.StartsWith($prefix) } | ForEach-Object { @{ ref = $_; object = $gh.Refs[$_] } })
                return & $ok (ConvertTo-Json -InputObject $refs -Depth 5 -Compress)
            }
            "^repos/$Repo/git/tags/([0-9a-z]+)$" {
                $object = $gh.TagObjects[$Matches[1]]
                if (-not $object) { return & $err 'HTTP 404: Not Found' }
                return & $ok (@{ sha = $Matches[1]; object = $object } | ConvertTo-Json -Compress)
            }
            "^repos/$Repo/git/tags$" {
                $f = Get-Fields $a
                if (-not $post -or $f.type -ne 'commit' -or $f.object -notmatch '^[0-9a-f]{40}$') { throw "Bad tag object call: $line" }
                $sha = 't' + $gh.NextId++
                $gh.TagObjects[$sha] = @{ type = 'commit'; sha = $f.object }
                return & $ok (@{ sha = $sha } | ConvertTo-Json -Compress)
            }
            "^repos/$Repo/git/refs$" {
                $f = Get-Fields $a
                if ($gh.Refs.ContainsKey($f.ref)) { return & $err 'HTTP 422: Reference already exists' }
                $gh.Refs[$f.ref] = @{ type = 'tag'; sha = $f.sha }
                return & $ok '{}'
            }
            "^repos/$Repo/releases\?per_page=100$" {
                $filter = Get-Flag $a '--jq'
                if ($filter -notmatch 'tag_name == "([^"]+)"') { throw "Unexpected jq filter: $filter" }
                $tag = $Matches[1]
                $lines = @($gh.Releases | Where-Object tag_name -eq $tag | ForEach-Object {
                        @{ id = $_.id; draft = $_.draft; tag_name = $_.tag_name; html_url = $_.html_url } | ConvertTo-Json -Compress })
                return & $ok ($lines -join "`n")
            }
            "^repos/$Repo/releases/(\d+)$" {
                $release = @($gh.Releases | Where-Object id -eq ([long]$Matches[1]))[0]
                $view = @{ id = $release.id; draft = $release.draft; tag_name = $release.tag_name; html_url = $release.html_url
                    assets = @($release.assets | ForEach-Object { @{ id = $_.id; name = $_.name; state = $_.state } }) }
                return & $ok ($view | ConvertTo-Json -Depth 5 -Compress)
            }
        }
        throw "Unexpected API call: $line"
    }
    if ($a[0] -eq 'release') {
        $tag = $a[2]
        $release = @($gh.Releases | Where-Object tag_name -eq $tag)[0]
        switch ($a[1]) {
            'create' {
                foreach ($flag in '--draft', '--verify-tag', '--generate-notes') { if ($flag -notin $a) { throw "release create without ${flag}: $line" } }
                if (-not $gh.Refs.ContainsKey("refs/tags/$tag")) { return & $err "tag $tag doesn't exist in the repo, aborting due to --verify-tag" }
                $gh.Notes = Get-Content -LiteralPath (Get-Flag $a '--notes-file') -Raw
                Add-FakeRelease $gh $tag $true | Out-Null
                return & $ok "https://github.com/$Repo/releases/tag/untagged-123"
            }
            'upload' {
                if ('--clobber' -in $a) { throw "Upload must never use --clobber: $line" }
                $name = Split-Path $a[3] -Leaf
                if (@($release.assets | Where-Object name -eq $name)) { return & $err "asset under the same name already exists: [$name]" }
                Add-FakeAsset $gh $release $name ([IO.File]::ReadAllBytes($a[3]))
                return & $ok ''
            }
            'download' {
                $name = Get-Flag $a '--pattern'
                $asset = @($release.assets | Where-Object name -eq $name)[0]
                if (-not $asset) { return & $err 'no assets match the file pattern' }
                [IO.File]::WriteAllBytes((Join-Path (Get-Flag $a '--dir') $name), $asset.bytes)
                return & $ok ''
            }
        }
    }
    throw "Unexpected gh call: $line"
}

# ------------------------------------------------------------------ test helpers

function New-Assets([string]$Content = 'MoreTerra build') {
    $dir = Join-Path ([IO.Path]::GetTempPath()) ("moreterra-test-" + [Guid]::NewGuid().ToString('n'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    [IO.File]::WriteAllText((Join-Path $dir 'MoreTerra_Binaries.zip'), $Content)
    $hash = Get-FileSha256 (Join-Path $dir 'MoreTerra_Binaries.zip')
    [IO.File]::WriteAllText((Join-Path $dir 'SHA256SUMS'), "$hash  MoreTerra_Binaries.zip`n")
    return [pscustomobject]@{ Dir = $dir; Sha = $hash; Zip = [IO.File]::ReadAllBytes((Join-Path $dir 'MoreTerra_Binaries.zip')); Sums = [IO.File]::ReadAllBytes((Join-Path $dir 'SHA256SUMS')) }
}

function Invoke-Draft($gh, $assets, [string]$Ref = 'refs/heads/master', [string]$Version = '2.0.0', [string]$CommitSha = $Commit, [string]$Sha = $null) {
    Set-GhInvoker { param([string[]]$Arguments) Invoke-FakeGh $gh $Arguments }.GetNewClosure()
    if (-not $Sha) { $Sha = $assets.Sha }
    Invoke-PrepareDraftRelease -Repo $Repo -Ref $Ref -Version $Version -Commit $CommitSha -ExpectedSha256 $Sha -AssetDirectory $assets.Dir
}

function Test-Case([string]$Name, [scriptblock]$Body) {
    try { & $Body; $script:Passed++; Write-Host "PASS  $Name" }
    catch { $script:Failures++; Write-Host "FAIL  $Name`n      $($_.Exception.Message)" -ForegroundColor Red }
}

function Assert-True([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }

function Assert-Throws([scriptblock]$Body, [string]$Pattern) {
    try { & $Body } catch {
        if ($_.Exception.Message -notmatch $Pattern) { throw "Expected an error matching '$Pattern', got: $($_.Exception.Message)" }
        return
    }
    throw "Expected an error matching '$Pattern', but nothing failed."
}

function Assert-NoWrites($gh) {
    $writes = @($gh.Calls | Where-Object { $_ -match '-X POST|release create|release upload' })
    Assert-True ($writes.Count -eq 0) "Expected no GitHub writes, got: $($writes -join '; ')"
}

function Assert-FinishedDraft($gh, $assets) {
    $release = @($gh.Releases | Where-Object tag_name -eq 'v2.0.0')
    Assert-True ($release.Count -eq 1) 'Expected exactly one release for v2.0.0.'
    Assert-True $release[0].draft 'Release must stay a draft.'
    $names = @($release[0].assets | ForEach-Object name | Sort-Object)
    Assert-True (($names -join ',') -eq 'MoreTerra_Binaries.zip,SHA256SUMS') "Unexpected assets: $($names -join ',')"
    $zip = @($release[0].assets | Where-Object name -eq 'MoreTerra_Binaries.zip')[0].bytes
    Assert-True ([Convert]::ToBase64String($zip) -eq [Convert]::ToBase64String($assets.Zip)) 'ZIP bytes differ from the build.'
    $tagSha = $gh.Refs['refs/tags/v2.0.0'].sha
    $target = if ($gh.Refs['refs/tags/v2.0.0'].type -eq 'tag') { $gh.TagObjects[$tagSha].sha } else { $tagSha }
    Assert-True ($target -eq $Commit) 'Tag does not point to the built commit.'
    $forbidden = @($gh.Calls | Where-Object { $_ -match 'release (edit|delete)|--clobber|-X (PATCH|DELETE|PUT)' })
    Assert-True ($forbidden.Count -eq 0) "Forbidden calls: $($forbidden -join '; ')"
}

# ------------------------------------------------------------------ cases

Test-Case 'Version and SHA validation' {
    foreach ($bad in '', '2.0', '2.0.0.0', '2.0.0-beta', 'v2.0.0', '02.0.0', '2.0.0+abc') {
        Assert-Throws { Assert-ReleaseVersion $bad } 'not a stable X.Y.Z'
    }
    foreach ($good in '2.0.0', '0.1.0', '10.20.30') { Assert-ReleaseVersion $good }
    Assert-Throws { Assert-CommitSha 'abc123' } 'full 40 character'
    Assert-Throws { Assert-CommitSha ('A' * 40) } 'full 40 character'
}

Test-Case 'First run creates annotated tag, draft and both assets' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $result = Invoke-Draft $gh $assets
    Assert-FinishedDraft $gh $assets
    Assert-True ($gh.Refs['refs/tags/v2.0.0'].type -eq 'tag') 'Tag must be annotated.'
    Assert-True ($result.Tag -eq 'v2.0.0') 'Wrong tag.'
    Assert-True ($gh.Notes -match 'DesktopRuntime\.11' -and $gh.Notes -match '\.NET 11 Desktop Runtime') 'Notes must state the runtime requirement.'
    Assert-True (@($gh.Calls | Where-Object { $_ -match "release create v2.0.0 .*--title MoreTerra v2.0.0" }).Count -eq 1) 'Draft title should be "MoreTerra v2.0.0".'
}

Test-Case 'Draft from a branch other than master is refused before any GitHub call' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Assert-Throws { Invoke-Draft $gh $assets -Ref 'refs/heads/feature' } 'only be prepared from master'
    Assert-True ($gh.Calls.Count -eq 0) 'No GitHub calls expected.'
}

Test-Case 'Invalid version or commit is refused before any GitHub call' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Assert-Throws { Invoke-Draft $gh $assets -Version '2.0' } 'not a stable X.Y.Z'
    Assert-Throws { Invoke-Draft $gh $assets -Version '' } 'not a stable X.Y.Z'
    Assert-Throws { Invoke-Draft $gh $assets -CommitSha 'main' } 'full 40 character'
    Assert-True ($gh.Calls.Count -eq 0) 'No GitHub calls expected.'
}

Test-Case 'Artifact that does not match the build hash is refused' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Assert-Throws { Invoke-Draft $gh $assets -Sha ('0' * 64) } 'build reported'
    [IO.File]::WriteAllText((Join-Path $assets.Dir 'SHA256SUMS'), ('1' * 64) + "  MoreTerra_Binaries.zip`n")
    Assert-Throws { Invoke-Draft $gh $assets } 'SHA256SUMS says'
    Set-Content -LiteralPath (Join-Path $assets.Dir 'extra.txt') -Value 'x'
    Assert-Throws { Invoke-Draft $gh $assets } 'Release files'
    Assert-True ($gh.Calls.Count -eq 0) 'No GitHub calls expected.'
}

Test-Case 'Existing tag at the same commit is reused' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.TagObjects['t1'] = @{ type = 'commit'; sha = $Commit }
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'tag'; sha = 't1' }
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
    Assert-True (@($gh.Calls | Where-Object { $_ -match 'git/tags$|git/refs$' }).Count -eq 0) 'Tag must not be recreated.'
}

Test-Case 'Lightweight tag at the same commit is accepted' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'commit'; sha = $Commit }
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
}

Test-Case 'Tag at a different commit fails without writes' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.TagObjects['t1'] = @{ type = 'commit'; sha = $OtherCommit }
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'tag'; sha = 't1' }
    Assert-Throws { Invoke-Draft $gh $assets } 'not the built commit'
    Assert-NoWrites $gh
}

Test-Case 'Similar tag names (v2.0.0-rc) are not mistaken for v2.0.0' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.Refs['refs/tags/v2.0.0-rc'] = @{ type = 'commit'; sha = $OtherCommit }
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
}

Test-Case 'Published release is never touched' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'commit'; sha = $Commit }
    Add-FakeRelease $gh 'v2.0.0' $false | Out-Null
    Assert-Throws { Invoke-Draft $gh $assets } 'already published'
    Assert-NoWrites $gh
}

Test-Case 'Partial draft: only the missing asset is uploaded' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'commit'; sha = $Commit }
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    Add-FakeAsset $gh $release 'MoreTerra_Binaries.zip' $assets.Zip
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
    $uploads = @($gh.Calls | Where-Object { $_ -match 'release upload' })
    Assert-True ($uploads.Count -eq 1 -and $uploads[0] -match 'SHA256SUMS') "Expected one SHA256SUMS upload, got: $($uploads -join '; ')"
    Assert-True (@($gh.Calls | Where-Object { $_ -match 'release create' }).Count -eq 0) 'Draft must be resumed, not recreated.'
}

Test-Case 'Draft asset with different bytes fails and is not replaced' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'commit'; sha = $Commit }
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    Add-FakeAsset $gh $release 'MoreTerra_Binaries.zip' ([Text.Encoding]::UTF8.GetBytes('another build'))
    Assert-Throws { Invoke-Draft $gh $assets } 'different bytes'
    Assert-NoWrites $gh
}

Test-Case 'Incomplete upload or unexpected asset on the draft fails' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'commit'; sha = $Commit }
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    Add-FakeAsset $gh $release 'MoreTerra_Binaries.zip' $assets.Zip 'starter'
    Assert-Throws { Invoke-Draft $gh $assets } "state 'starter'"
    $release.assets.Clear()
    Add-FakeAsset $gh $release 'notes.txt' ([byte[]]@(1))
    Assert-Throws { Invoke-Draft $gh $assets } 'unexpected asset'
    Assert-NoWrites $gh
}

Test-Case 'Two releases for one tag fail' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'commit'; sha = $Commit }
    Add-FakeRelease $gh 'v2.0.0' $true | Out-Null
    Add-FakeRelease $gh 'v2.0.0' $true | Out-Null
    Assert-Throws { Invoke-Draft $gh $assets } 'Found 2 releases'
    Assert-NoWrites $gh
}

Test-Case 'Retry after a failed upload resumes the same draft' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.FailWhen = { param($a) if (($a -join ' ') -match 'release upload .*SHA256SUMS') { 'HTTP 502: Bad Gateway' } }
    Assert-Throws { Invoke-Draft $gh $assets } 'HTTP 502'
    Assert-True ($gh.Releases.Count -eq 1 -and $gh.Releases[0].draft) 'Partial draft should be left in place.'
    $tagObjects = $gh.TagObjects.Count
    $gh.FailWhen = $null; $gh.Calls.Clear()
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
    Assert-True ($gh.TagObjects.Count -eq $tagObjects) 'Retry must not create another tag.'
    Assert-True (@($gh.Calls | Where-Object { $_ -match 'release upload' }).Count -eq 1) 'Retry should upload only SHA256SUMS.'
}

Test-Case 'Retry after the tag was created but the draft was not' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.FailWhen = { param($a) if ($a[0] -eq 'release' -and $a[1] -eq 'create') { 'HTTP 500: Internal Server Error' } }
    Assert-Throws { Invoke-Draft $gh $assets } 'HTTP 500'
    Assert-True ($gh.Refs.ContainsKey('refs/tags/v2.0.0') -and $gh.Releases.Count -eq 0) 'Tag should exist without a release.'
    $gh.FailWhen = $null
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
}

Test-Case 'Unexpected API failure stops the run' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.FailWhen = { param($a) if (($a -join ' ') -match 'matching-refs') { 'HTTP 403: Resource not accessible by integration' } }
    Assert-Throws { Invoke-Draft $gh $assets } 'HTTP 403'
    Assert-NoWrites $gh
}

Test-Case 'Draft without its tag is refused with no writes' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Add-FakeRelease $gh 'v2.0.0' $true | Out-Null
    Assert-Throws { Invoke-Draft $gh $assets } 'the tag does not'
    Assert-NoWrites $gh
    Assert-True ($gh.Refs.Count -eq 0 -and $gh.TagObjects.Count -eq 0) 'No tag may be created.'
}

Test-Case 'Draft without its tag and with other bytes does not get a tag' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    Add-FakeAsset $gh $release 'MoreTerra_Binaries.zip' ([Text.Encoding]::UTF8.GetBytes('unrelated build'))
    Assert-Throws { Invoke-Draft $gh $assets } 'the tag does not'
    Assert-NoWrites $gh
    Assert-True ($gh.Refs.Count -eq 0) 'No tag may be created.'
}

Test-Case 'Conflicting file is found before any missing file is uploaded' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'commit'; sha = $Commit }
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    Add-FakeAsset $gh $release 'SHA256SUMS' ([Text.Encoding]::UTF8.GetBytes(('2' * 64) + "  MoreTerra_Binaries.zip`n"))
    Assert-Throws { Invoke-Draft $gh $assets } 'SHA256SUMS on draft v2.0.0 has different bytes'
    Assert-NoWrites $gh
}

Test-Case 'Draft published between checks: nothing is uploaded' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'commit'; sha = $Commit }
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    Add-FakeAsset $gh $release 'MoreTerra_Binaries.zip' $assets.Zip
    $script:fetches = 0
    $gh.OnCall = { param($a) if ($a[0] -eq 'api' -and $a[1] -match '/releases/\d+$') { $script:fetches++; if ($script:fetches -eq 2) { $release.draft = $false } } }.GetNewClosure()
    Assert-Throws { Invoke-Draft $gh $assets } 'no longer a draft'
    Assert-NoWrites $gh
}

Test-Case 'Draft moved to another tag between checks: nothing is uploaded' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.Refs['refs/tags/v2.0.0'] = @{ type = 'commit'; sha = $Commit }
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    $script:fetches = 0
    $gh.OnCall = { param($a) if ($a[0] -eq 'api' -and $a[1] -match '/releases/\d+$') { $script:fetches++; if ($script:fetches -eq 2) { $release.tag_name = 'v9.9.9' } } }.GetNewClosure()
    Assert-Throws { Invoke-Draft $gh $assets } "now points to tag 'v9.9.9'"
    Assert-NoWrites $gh
}

Test-Case 'Packaging refuses a non-empty output folder and leaves it untouched' {
    $dir = Join-Path ([IO.Path]::GetTempPath()) ("moreterra-sentinel-" + [Guid]::NewGuid().ToString('n'))
    New-Item -ItemType Directory -Path (Join-Path $dir 'keep') | Out-Null
    Set-Content -LiteralPath (Join-Path $dir 'sentinel.txt') -Value 'do not delete'
    Set-Content -LiteralPath (Join-Path $dir 'MoreTerra_Binaries.zip') -Value 'old build'
    $before = @(Get-ChildItem -LiteralPath $dir -Recurse -Force | ForEach-Object { "$($_.FullName)|$($_.Length)" })
    Assert-Throws { New-MoreTerraPackage -OutputDirectory $dir } 'is not empty'
    $after = @(Get-ChildItem -LiteralPath $dir -Recurse -Force | ForEach-Object { "$($_.FullName)|$($_.Length)" })
    Assert-True (($before -join ';') -eq ($after -join ';')) 'Output folder contents changed.'
    Assert-True ((Get-Content -LiteralPath (Join-Path $dir 'sentinel.txt')) -eq 'do not delete') 'Sentinel changed.'
    $file = Join-Path $dir 'sentinel.txt'
    Assert-Throws { New-MoreTerraPackage -OutputDirectory $file } 'is a file'
    Remove-Item -LiteralPath $dir -Recurse -Force
}

if ($Build) {
    Test-Case 'Real package build into a new folder' {
        $parent = Join-Path ([IO.Path]::GetTempPath()) ("moreterra-build-" + [Guid]::NewGuid().ToString('n'))
        New-Item -ItemType Directory -Path $parent | Out-Null
        Set-Content -LiteralPath (Join-Path $parent 'sentinel.txt') -Value 'do not delete'
        $out = Join-Path $parent 'release'
        $result = @(New-MoreTerraPackage -OutputDirectory $out)
        Assert-True ($result.Count -eq 1 -and $result[0] -is [pscustomobject]) "Expected one result object, got $($result.Count) items."
        Assert-True ($result[0].Version -eq (Get-ProjectVersion) -and $result[0].Sha256 -match '^[0-9a-f]{64}$') 'Bad result object.'
        $names = @(Get-ChildItem -LiteralPath $out -Force | ForEach-Object Name | Sort-Object)
        Assert-True (($names -join ',') -eq 'MoreTerra_Binaries.zip,SHA256SUMS') "Unexpected output: $($names -join ',')"
        Assert-True ((Get-Content -LiteralPath (Join-Path $parent 'sentinel.txt')) -eq 'do not delete') 'Sentinel next to the output changed.'
        Assert-Throws { New-MoreTerraPackage -OutputDirectory $out } 'is not empty'
        Assert-True ((Assert-ReleaseAssets -Directory $out) -eq $result[0].Sha256) 'Second run changed the output.'
        $script:BuiltPackage = $out
        Write-Host "      $($result[0].Version), SHA-256 $($result[0].Sha256)"
    }
    if (-not $PackageDirectory -and $script:BuiltPackage) { $PackageDirectory = $script:BuiltPackage }
}

if ($PackageDirectory) {
    Test-Case "Built package in $PackageDirectory" {
        $version = Get-ProjectVersion
        $hash = Assert-ReleaseAssets -Directory $PackageDirectory
        $root = Join-Path ([IO.Path]::GetTempPath()) ("moreterra-pkg-" + [Guid]::NewGuid().ToString('n'))
        Expand-Archive -LiteralPath (Join-Path $PackageDirectory 'MoreTerra_Binaries.zip') -DestinationPath $root
        Assert-PackageContents -Directory $root -Version $version
        Assert-Throws { Assert-PackageContents -Directory $root -Version '9.9.9' } 'expected .9\.9\.9.'
        Set-Content -LiteralPath (Join-Path $root 'MoreTerra.pdb') -Value 'x'
        Assert-Throws { Assert-PackageContents -Directory $root -Version $version } 'unexpected files: MoreTerra.pdb'
        Remove-Item -LiteralPath (Join-Path $root 'MoreTerra.pdb'), (Join-Path $root 'MoreTerraNoGui.bat')
        Assert-Throws { Assert-PackageContents -Directory $root -Version $version } 'missing: MoreTerraNoGui.bat'
        Write-Host "      $version, SHA-256 $hash"
    }
}

Write-Host ''
Write-Host "$script:Passed passed, $script:Failures failed"
if ($Build -and $script:BuiltPackage) { Remove-Item -LiteralPath (Split-Path $script:BuiltPackage) -Recurse -Force -ErrorAction SilentlyContinue }
if ($script:Failures) { exit 1 }
