<#
.SYNOPSIS
  Releases NestSlate: checks, packages NestSlate.{version}.{date}.zip and publishes it as a GitHub release.

.DESCRIPTION
  Run by the owner on an up-to-date main, after the release pull request is merged. That pull request moves the lines
  under [Unreleased] in CHANGELOG.md to a section "## [{version}] - {yyyy-MM-dd}"; this script never commits, since
  nothing is pushed to main except through a pull request. In order:
    1. main, clean and equal to origin/main; tag v{version} unused and newer than every earlier v* tag.
    2. CHANGELOG.md has the version's section: it becomes the release notes.
    3. build/check.ps1 (skip with -SkipCheck only when it has just passed on this very commit).
    4. build/package.ps1: NestSlate.{version}.{date}.zip, its .sig and NestSlate.Updater.{version}.{date}.zip.
    5. The signature is verified with the public key the updater ships with, so a release that every server would
       refuse (signed with the wrong key) is never published.
    6. gh release create v{version} on this commit, with the three files. GitHub makes the tag.
  A published release is offered to every NestSlate server under Admin > Updates: use -Draft to look at it on GitHub
  first and publish it there.

.EXAMPLE
  .\build\release.ps1 -Version 1.0.0
  .\build\release.ps1 -Version 1.0.1 -Draft
#>
param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string]$PrivateKey = (Join-Path $HOME '.nestslate/release-key.private.pem'),
    [switch]$SkipCheck,
    [switch]$Draft
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'openssl.ps1')
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$tag = "v$Version"
$date = Get-Date -Format 'yyyy-MM-dd'

# Git writes notes on stderr, which PowerShell 5.1 would take for errors; the exit code decides.
function Invoke-Git {
    $ErrorActionPreference = 'Continue'
    $output = & git -C $root @args 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { throw "git $($args -join ' ') failed: $output" }
    $output
}

$gh = (Get-Command gh -ErrorAction SilentlyContinue).Source
if (-not $gh) { $gh = Join-Path $env:LOCALAPPDATA 'Programs/gh/bin/gh.exe' }
if (-not (Test-Path $gh)) { throw 'gh (GitHub CLI) was not found. Install it and run gh auth login.' }
if (-not (Test-Path $PrivateKey)) { throw "No private release key at $PrivateKey. Run build/new-release-key.ps1 first." }
$publicKey = Join-Path $root 'src/NestSlate.Updater/release-key.pem'
if (-not (Test-Path $publicKey)) { throw 'The updater has no public release key (src/NestSlate.Updater/release-key.pem).' }

Write-Host '== Git'
$branch = Invoke-Git rev-parse --abbrev-ref HEAD
if ($branch -ne 'main') { throw "Releases are made from main, not $branch." }
if (Invoke-Git status --porcelain) { throw 'The working tree has changes. Commit them through a pull request first.' }
Invoke-Git fetch --quiet --tags origin main | Out-Null
$head = Invoke-Git rev-parse HEAD
if ($head -ne (Invoke-Git rev-parse origin/main)) { throw 'main is not equal to origin/main. Run git pull first.' }
if (Invoke-Git tag --list $tag) { throw "The tag $tag exists already." }
$earlier = Invoke-Git tag --list 'v*' | Where-Object { $_ -match '^v\d+\.\d+\.\d+$' } |
    ForEach-Object { [version]$_.Substring(1) } | Sort-Object | Select-Object -Last 1
if ($earlier -and [version]$Version -le $earlier) { throw "$Version is not newer than the latest release, $earlier." }

Write-Host '== Changelog'
$lines = Get-Content -Encoding utf8 (Join-Path $root 'CHANGELOG.md')
$start = 0..($lines.Count - 1) | Where-Object { $lines[$_] -match "^## \[$([regex]::Escape($Version))\] - \d{4}-\d{2}-\d{2}\s*$" } |
    Select-Object -First 1
if ($null -eq $start) {
    throw "CHANGELOG.md has no section '## [$Version] - $date'. Move the lines under [Unreleased] there in a release pull request, merge it, and run this again."
}
$end = $start + 1
while ($end -lt $lines.Count -and $lines[$end] -notmatch '^## \[' -and $lines[$end] -notmatch '^\[[^\]]+\]:\s') { $end++ }
$notes = ($lines[($start + 1)..($end - 1)] -join "`n").Trim()
if (-not $notes) { throw "The section for $Version in CHANGELOG.md is empty." }

if (-not $SkipCheck) {
    Write-Host '== Check'
    & (Join-Path $PSScriptRoot 'check.ps1') | Out-Host
}

Write-Host '== Package'
$files = & (Join-Path $PSScriptRoot 'package.ps1') -Version $Version -Date $date -PrivateKey $PrivateKey |
    Where-Object { $_ -is [pscustomobject] -and $_.PSObject.Properties['Package'] } | Select-Object -Last 1
if (-not $files) { throw 'build/package.ps1 did not say which files it made.' }

Write-Host '== Verify signature'
Invoke-OpenSsl dgst -sha256 -verify $publicKey -signature $files.Signature $files.Package

Write-Host "== GitHub release $tag"
$notesFile = Join-Path ([IO.Path]::GetTempPath()) "nestslate-release-$Version.md"
$footer = "`n`nInstall: see [deploy/](https://github.com/brudvik/nestslate/tree/main/deploy). Servers that run NestSlate offer this release under Admin > Updates."
[IO.File]::WriteAllText($notesFile, $notes + $footer, (New-Object Text.UTF8Encoding $false))
$arguments = @('release', 'create', $tag, $files.Package, $files.Signature, $files.Updater,
    '--target', $head, '--title', "NestSlate $Version", '--notes-file', $notesFile)
if ($Draft) { $arguments += '--draft' }
try {
    $ErrorActionPreference = 'Continue'
    & $gh @arguments 2>&1 | ForEach-Object { "$_" } | Write-Host
    $ErrorActionPreference = 'Stop'
    if ($LASTEXITCODE -ne 0) { throw 'gh release create failed.' }
} finally { Remove-Item -Force $notesFile -ErrorAction SilentlyContinue }
if (-not $Draft) { Invoke-Git fetch --quiet --tags origin | Out-Null }

Write-Host "Released NestSlate $Version ($date)$(if ($Draft) { ' as a draft' })."
