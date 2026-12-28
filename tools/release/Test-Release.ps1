#Requires -Version 7.4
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
        TagObjects = @{}    # sha -> @{ tag; object = @{ type; sha } }
        Releases = [System.Collections.Generic.List[object]]::new()
        Calls = [System.Collections.Generic.List[string]]::new()
        Notes = $null
        HiddenDraftReads = 0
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

function Set-FakeTag($gh, [string]$Tag = 'v2.0.0', [string]$To = $Commit, [switch]$Lightweight) {
    if ($Lightweight) {
        $gh.Refs["refs/tags/$Tag"] = @{ type = 'commit'; sha = $To }
    }
    else {
        $sha = 't' + $gh.NextId++
        $gh.TagObjects[$sha] = @{ tag = $Tag; object = @{ type = 'commit'; sha = $To } }
        $gh.Refs["refs/tags/$Tag"] = @{ type = 'tag'; sha = $sha }
    }
}

function Invoke-FakeGh($gh, [string[]]$a, [string]$OutFile) {
    $line = $a -join ' '
    $gh.Calls.Add($line)
    $ok = { param($out) [pscustomobject]@{ ExitCode = 0; Output = $out } }
    $err = { param($out) [pscustomobject]@{ ExitCode = 1; Output = $out } }
    if ($gh.OnCall) { & $gh.OnCall $a }
    if ($gh.FailWhen) { $failure = & $gh.FailWhen $a; if ($failure) { return & $err $failure } }

    if ($a[0] -eq 'api') {
        $method = Get-Flag $a '-X'
        if (-not $method) { $method = Get-Flag $a '--method' }
        if ($method -and $method -ne 'POST') { throw "Unexpected API method: $line" }
        $post = $method -eq 'POST'

        $upload = @($a | Where-Object { $_ -like 'https://uploads.github.com/*' })
        if ($upload) {
            if (-not $post) { throw "Upload without POST: $line" }
            if ($upload[0] -notmatch "^https://uploads\.github\.com/repos/$([regex]::Escape($Repo))/releases/(\d+)/assets\?name=(.+)$") { throw "Bad upload URL: $line" }
            $release = @($gh.Releases | Where-Object id -eq ([long]$Matches[1]))[0]
            $name = $Matches[2]
            if (-not $release) { return & $err 'HTTP 404: Not Found' }
            if (@($release.assets | Where-Object name -eq $name)) { return & $err 'HTTP 422: already_exists' }
            Add-FakeAsset $gh $release $name ([IO.File]::ReadAllBytes((Get-Flag $a '--input')))
            return & $ok '{}'
        }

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
                return & $ok (@{ sha = $Matches[1]; tag = $object.tag; object = $object.object } | ConvertTo-Json -Compress)
            }
            "^repos/$Repo/git/tags$" {
                $f = Get-Fields $a
                if (-not $post -or $f.type -ne 'commit' -or $f.object -notmatch '^[0-9a-f]{40}$') { throw "Bad tag object call: $line" }
                $sha = 't' + $gh.NextId++
                $gh.TagObjects[$sha] = @{ tag = $f.tag; object = @{ type = 'commit'; sha = $f.object } }
                return & $ok (@{ sha = $sha } | ConvertTo-Json -Compress)
            }
            "^repos/$Repo/git/refs$" {
                $f = Get-Fields $a
                if ($gh.Refs.ContainsKey($f.ref)) { return & $err 'HTTP 422: Reference already exists' }
                $gh.Refs[$f.ref] = @{ type = 'tag'; sha = $f.sha }
                return & $ok '{}'
            }
            "^repos/$Repo/releases\?per_page=100$" {
                if ($gh.Releases.Count -gt 0 -and $gh.HiddenDraftReads -gt 0) {
                    $gh.HiddenDraftReads--
                    return & $ok ''
                }
                $filter = Get-Flag $a '--jq'
                if ($filter -notmatch 'tag_name == "([^"]+)"') { throw "Unexpected jq filter: $filter" }
                $tag = $Matches[1]
                $lines = @($gh.Releases | Where-Object tag_name -eq $tag | ForEach-Object {
                        @{ id = $_.id; draft = $_.draft; tag_name = $_.tag_name; html_url = $_.html_url } | ConvertTo-Json -Compress })
                return & $ok ($lines -join "`n")
            }
            "^repos/$Repo/releases/assets/(\d+)$" {
                if (-not $OutFile -or (Get-Flag $a '-H') -ne 'Accept: application/octet-stream') { throw "Asset download must stream bytes to a file: $line" }
                $asset = @($gh.Releases | ForEach-Object { $_.assets } | Where-Object id -eq ([long]$Matches[1]))[0]
                if (-not $asset) { return & $err 'HTTP 404: Not Found' }
                [IO.File]::WriteAllBytes($OutFile, $asset.bytes)
                return & $ok ''
            }
            "^repos/$Repo/releases/(\d+)$" {
                $release = @($gh.Releases | Where-Object id -eq ([long]$Matches[1]))[0]
                if (-not $release) { return & $err 'HTTP 404: Not Found' }
                $view = @{ id = $release.id; draft = $release.draft; tag_name = $release.tag_name; html_url = $release.html_url
                    assets = @($release.assets | ForEach-Object { @{ id = $_.id; name = $_.name; state = $_.state } }) }
                return & $ok ($view | ConvertTo-Json -Depth 5 -Compress)
            }
        }
        throw "Unexpected API call: $line"
    }
    if ($a[0] -eq 'release' -and $a[1] -eq 'create') {
        $tag = $a[2]
        foreach ($flag in '--draft', '--verify-tag', '--generate-notes') { if ($flag -notin $a) { throw "release create without ${flag}: $line" } }
        if (-not $gh.Refs.ContainsKey("refs/tags/$tag")) { return & $err "tag $tag doesn't exist in the repo, aborting due to --verify-tag" }
        $gh.Notes = Get-Content -LiteralPath (Get-Flag $a '--notes-file') -Raw
        $created = Add-FakeRelease $gh $tag $true
        $created.html_url = "https://github.com/$Repo/releases/tag/untagged-$($created.id)"
        return & $ok $created.html_url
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
    Set-GhInvoker { param([string[]]$Arguments, [string]$OutFile) Invoke-FakeGh $gh $Arguments $OutFile }.GetNewClosure()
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
    $writes = @($gh.Calls | Where-Object { $_ -match '-X POST|--method POST|release create' })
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
    $ref = $gh.Refs['refs/tags/v2.0.0']
    Assert-True ($ref.type -eq 'tag') 'Release tag must be annotated.'
    Assert-True ($gh.TagObjects[$ref.sha].tag -eq 'v2.0.0' -and $gh.TagObjects[$ref.sha].object.sha -eq $Commit) 'Tag does not point to the built commit.'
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

Test-Case 'A delayed draft becomes visible without another creation' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.HiddenDraftReads = 2
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
    Assert-True (@($gh.Calls -like 'release create *').Count -eq 1) 'Expected one draft creation.'
    Assert-True (@($gh.Calls -match '/releases\?').Count -eq 4) 'Expected preflight and three visibility checks.'
}

Test-Case 'An invisible draft times out without recreating it or uploading' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.HiddenDraftReads = 10
    Assert-Throws { Invoke-Draft $gh $assets } 'not visible after 5'
    Assert-True (@($gh.Calls -match '/releases\?').Count -eq 6) 'Expected preflight and five visibility checks.'
    Assert-True (@($gh.Calls -like 'release create *').Count -eq 1) 'Expected one draft creation.'
    Assert-True (@($gh.Calls -match 'uploads\.github\.com').Count -eq 0) 'Unexpected upload.'
}

Test-Case 'A conflict or API failure during visibility checks is not retried' {
    foreach ($conflict in 'published', 'duplicate', 'replacement', 'error') {
        $gh = New-FakeGitHub; $assets = New-Assets
        $gh.HiddenDraftReads = 1
        $gh.FailWhen = {
            param($a)
            if ($gh.Releases.Count -and !$gh.HiddenDraftReads -and $a[1] -match '/releases\?') {
                switch ($conflict) {
                    'published' { $gh.Releases[0].draft = $false }
                    'duplicate' { Add-FakeRelease $gh 'v2.0.0' $true | Out-Null }
                    'replacement' {
                        $gh.Releases[0].tag_name = 'v9.9.9'
                        Add-FakeRelease $gh 'v2.0.0' $true | Out-Null
                    }
                    'error' { 'HTTP 503' }
                }
            }
        }.GetNewClosure()
        $expected = switch ($conflict) {
            'error' { 'HTTP 503' }
            'replacement' { 'does not match the newly created draft' }
            default { 'expected exactly one unpublished draft' }
        }
        Assert-Throws { Invoke-Draft $gh $assets } $expected
        Assert-True (@($gh.Calls -match '/releases\?').Count -eq 3) "Retried after $conflict."
        Assert-True (@($gh.Calls -like 'release create *').Count -eq 1) "Recreated after $conflict."
        Assert-True (@($gh.Calls -match 'uploads\.github\.com').Count -eq 0) "Uploaded after $conflict."
    }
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
    Set-FakeTag $gh
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
    Assert-True (@($gh.Calls | Where-Object { $_ -match 'git/tags$|git/refs$' }).Count -eq 0) 'Tag must not be recreated.'
}

Test-Case 'Lightweight tag at the same commit is refused with no writes' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Set-FakeTag $gh -Lightweight
    Assert-Throws { Invoke-Draft $gh $assets } 'lightweight tag'
    Assert-NoWrites $gh
    Assert-True ($gh.Refs['refs/tags/v2.0.0'].type -eq 'commit') 'The tag must not be moved or replaced.'
}

Test-Case 'Annotated tag object named differently is not accepted' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Set-FakeTag $gh
    $gh.TagObjects[$gh.Refs['refs/tags/v2.0.0'].sha].tag = 'v1.0.0'
    Assert-Throws { Invoke-Draft $gh $assets } 'lightweight tag'
    Assert-NoWrites $gh
}

Test-Case 'Tag at a different commit fails without writes' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Set-FakeTag $gh -To $OtherCommit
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
    Set-FakeTag $gh
    Add-FakeRelease $gh 'v2.0.0' $false | Out-Null
    Assert-Throws { Invoke-Draft $gh $assets } 'already published'
    Assert-NoWrites $gh
}

Test-Case 'Partial draft: only the missing asset is uploaded' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Set-FakeTag $gh
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    Add-FakeAsset $gh $release 'MoreTerra_Binaries.zip' $assets.Zip
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
    $uploads = @($gh.Calls | Where-Object { $_ -match 'uploads\.github\.com' })
    Assert-True ($uploads.Count -eq 1 -and $uploads[0] -match 'SHA256SUMS') "Expected one SHA256SUMS upload, got: $($uploads -join '; ')"
    Assert-True (@($gh.Calls | Where-Object { $_ -match 'release create' }).Count -eq 0) 'Draft must be resumed, not recreated.'
}

Test-Case 'Draft asset with different bytes fails and is not replaced' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Set-FakeTag $gh
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    Add-FakeAsset $gh $release 'MoreTerra_Binaries.zip' ([Text.Encoding]::UTF8.GetBytes('another build'))
    Assert-Throws { Invoke-Draft $gh $assets } 'different bytes'
    Assert-NoWrites $gh
}

Test-Case 'Incomplete upload or unexpected asset on the draft fails' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Set-FakeTag $gh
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
    Set-FakeTag $gh
    Add-FakeRelease $gh 'v2.0.0' $true | Out-Null
    Add-FakeRelease $gh 'v2.0.0' $true | Out-Null
    Assert-Throws { Invoke-Draft $gh $assets } 'Found 2 releases'
    Assert-NoWrites $gh
}

Test-Case 'Retry after a failed upload resumes the same draft' {
    $gh = New-FakeGitHub; $assets = New-Assets
    $gh.FailWhen = { param($a) if (($a -join ' ') -match 'uploads\.github\.com.*name=SHA256SUMS') { 'HTTP 502: Bad Gateway' } }
    Assert-Throws { Invoke-Draft $gh $assets } 'HTTP 502'
    Assert-True ($gh.Releases.Count -eq 1 -and $gh.Releases[0].draft) 'Partial draft should be left in place.'
    $tagObjects = $gh.TagObjects.Count
    $gh.FailWhen = $null; $gh.Calls.Clear()
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
    Assert-True ($gh.TagObjects.Count -eq $tagObjects) 'Retry must not create another tag.'
    Assert-True (@($gh.Calls | Where-Object { $_ -match 'uploads\.github\.com' }).Count -eq 1) 'Retry should upload only SHA256SUMS.'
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
    Set-FakeTag $gh
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    Add-FakeAsset $gh $release 'SHA256SUMS' ([Text.Encoding]::UTF8.GetBytes(('2' * 64) + "  MoreTerra_Binaries.zip`n"))
    Assert-Throws { Invoke-Draft $gh $assets } 'SHA256SUMS on draft v2.0.0 has different bytes'
    Assert-NoWrites $gh
}

Test-Case 'Draft published between checks: nothing is uploaded' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Set-FakeTag $gh
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    Add-FakeAsset $gh $release 'MoreTerra_Binaries.zip' $assets.Zip
    $script:fetches = 0
    $gh.OnCall = { param($a) if ($a[0] -eq 'api' -and $a[1] -match '/releases/\d+$') { $script:fetches++; if ($script:fetches -eq 2) { $release.draft = $false } } }.GetNewClosure()
    Assert-Throws { Invoke-Draft $gh $assets } 'no longer a draft'
    Assert-NoWrites $gh
}

Test-Case 'Draft moved to another tag between checks: nothing is uploaded' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Set-FakeTag $gh
    $release = Add-FakeRelease $gh 'v2.0.0' $true
    $script:fetches = 0
    $gh.OnCall = { param($a) if ($a[0] -eq 'api' -and $a[1] -match '/releases/\d+$') { $script:fetches++; if ($script:fetches -eq 2) { $release.tag_name = 'v9.9.9' } } }.GetNewClosure()
    Assert-Throws { Invoke-Draft $gh $assets } "now points to tag 'v9.9.9'"
    Assert-NoWrites $gh
}

Test-Case 'Uploads target the verified release ID, never a tag lookup' {
    $gh = New-FakeGitHub; $assets = New-Assets
    Invoke-Draft $gh $assets | Out-Null
    Assert-FinishedDraft $gh $assets
    $id = $gh.Releases[0].id
    $uploads = @($gh.Calls | Where-Object { $_ -match 'uploads\.github\.com' })
    Assert-True ($uploads.Count -eq 2 -and @($uploads | Where-Object { $_ -match "/releases/$id/assets\?name=" }).Count -eq 2) "Uploads must use release $id."
    Assert-True (@($gh.Calls | Where-Object { $_ -match '^release (upload|download)' }).Count -eq 0) 'No tag-based upload or download expected.'
}

# Changes made by someone else after the first file is uploaded must stop the second upload.
function Invoke-ChangeAfterFirstUpload([scriptblock]$Change, [string]$Expected) {
    $gh = New-FakeGitHub; $assets = New-Assets
    Set-FakeTag $gh
    Add-FakeRelease $gh 'v2.0.0' $true | Out-Null
    $state = @{ zipUploaded = $false; changed = $false }
    $gh.OnCall = {
        param($a)
        if ($state.zipUploaded -and -not $state.changed) { & $Change $gh $assets; $state.changed = $true }
        if (($a -join ' ') -match 'uploads\.github\.com.*name=MoreTerra_Binaries\.zip') { $state.zipUploaded = $true }
    }.GetNewClosure()
    Assert-Throws { Invoke-Draft $gh $assets } $Expected
    $uploads = @($gh.Calls | Where-Object { $_ -match 'uploads\.github\.com' })
    Assert-True ($uploads.Count -eq 1 -and $uploads[0] -match 'MoreTerra_Binaries\.zip') "Only the first upload may happen, got: $($uploads -join '; ')"
}

Test-Case 'Draft published between uploads: the second file is not uploaded' {
    Invoke-ChangeAfterFirstUpload { param($gh, $assets) $gh.Releases[0].draft = $false } 'no longer a draft'
}

Test-Case 'Draft retagged between uploads: the second file is not uploaded' {
    Invoke-ChangeAfterFirstUpload { param($gh, $assets) $gh.Releases[0].tag_name = 'v9.9.9' } "now points to tag 'v9.9.9'"
}

Test-Case 'Tag moved between uploads: the second file is not uploaded' {
    Invoke-ChangeAfterFirstUpload { param($gh, $assets) Set-FakeTag $gh -To $OtherCommit } 'now points to'
}

Test-Case 'Tag swapped for a lightweight tag between uploads: the second file is not uploaded' {
    Invoke-ChangeAfterFirstUpload { param($gh, $assets) Set-FakeTag $gh -Lightweight } 'not an annotated tag'
}

Test-Case 'Uploaded file replaced between uploads: the second file is not uploaded' {
    Invoke-ChangeAfterFirstUpload {
        param($gh, $assets)
        @($gh.Releases[0].assets | Where-Object name -eq 'MoreTerra_Binaries.zip')[0].bytes = [Text.Encoding]::UTF8.GetBytes('swapped')
    } 'different bytes'
}

# Changes made while the files already on the draft are being downloaded and compared must be
# caught by the last reads before the upload.
function Invoke-ChangeDuringCheck([scriptblock]$Change, [string]$Expected) {
    $gh = New-FakeGitHub; $assets = New-Assets
    Set-FakeTag $gh
    Add-FakeRelease $gh 'v2.0.0' $true | Out-Null
    $state = @{ zipUploaded = $false; downloaded = $false; changed = $false }
    $gh.OnCall = {
        param($a)
        $line = $a -join ' '
        if ($state.downloaded -and -not $state.changed) { & $Change $gh $assets; $state.changed = $true }
        if ($state.zipUploaded -and $line -match 'releases/assets/\d+') { $state.downloaded = $true }
        if ($line -match 'uploads\.github\.com.*name=MoreTerra_Binaries\.zip') { $state.zipUploaded = $true }
    }.GetNewClosure()
    Assert-Throws { Invoke-Draft $gh $assets } $Expected
    Assert-True $state.changed 'The change was never made.'
    $uploads = @($gh.Calls | Where-Object { $_ -match 'uploads\.github\.com' })
    Assert-True ($uploads.Count -eq 1 -and $uploads[0] -match 'MoreTerra_Binaries\.zip') "Only the first upload may happen, got: $($uploads -join '; ')"
}

Test-Case 'Draft published while its files are being checked: nothing more is uploaded' {
    Invoke-ChangeDuringCheck { param($gh, $assets) $gh.Releases[0].draft = $false } 'no longer a draft'
}

Test-Case 'Tag moved while the draft files are being checked: nothing more is uploaded' {
    Invoke-ChangeDuringCheck { param($gh, $assets) Set-FakeTag $gh -To $OtherCommit } 'now points to'
}

Test-Case 'File replaced on the draft while it is being checked: nothing more is uploaded' {
    Invoke-ChangeDuringCheck {
        param($gh, $assets)
        $release = $gh.Releases[0]
        $old = @($release.assets | Where-Object name -eq 'MoreTerra_Binaries.zip')[0]
        $release.assets.Remove($old) | Out-Null
        Add-FakeAsset $gh $release 'MoreTerra_Binaries.zip' ([Text.Encoding]::UTF8.GetBytes('swapped'))
    } 'changed while they were being checked'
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
        $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $root 'MoreTerra.dll')))
        foreach ($asset in 'Desktop\Desktop.html', 'Desktop\Desktop.js', 'Desktop\Desktop.css', 'Desktop\Viewport.js',
            'Desktop\MarkerLabels.js', 'Desktop\MarkerKeys.json', 'InteractiveMap.html') {
            $resource = 'MoreTerra.' + $asset.Replace('\', '.')
            $stream = $assembly.GetManifestResourceStream($resource)
            Assert-True ($null -ne $stream) "Missing embedded asset: $resource"
            $reader = [IO.StreamReader]::new($stream)
            try {
                $expected = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..' '..' 'WorldView' $asset) -Raw
                Assert-True ($reader.ReadToEnd().ReplaceLineEndings() -ceq $expected.ReplaceLineEndings()) "Stale embedded asset: $resource"
            } finally { $reader.Dispose() }
        }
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
