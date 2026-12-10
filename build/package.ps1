<#
.SYNOPSIS
  Builds a NestSlate release: one package the updater installs, its signature, and the updater for first installs.

.DESCRIPTION
  Writes to artifacts/:
    nestslate-{version}.zip          api/ (with the portal at / and NestSlate Display at /display/ in wwwroot), workers/, VERSION
    nestslate-{version}.zip.sig      ECDSA P-256 signature over the zip's SHA-256, made with the private release key
    nestslate-updater-{version}.zip  the updater, installed once by deploy/windows/install.ps1 or deploy/linux/install.sh
  All three are framework-dependent and run on Windows and Linux alike (.NET 10 runtime needed on the server).
  With -Publish the files are attached to a new GitHub release v{version} (needs gh, logged in).

.EXAMPLE
  .\build\package.ps1 -Version 1.0.0
  .\build\package.ps1 -Version 1.0.0 -Publish
#>
param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string]$PrivateKey = (Join-Path $HOME '.nestslate/release-key.private.pem'),
    [switch]$Publish
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'openssl.ps1')
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$out = Join-Path $root 'artifacts'
$stage = Join-Path $out "nestslate-$Version"
if (-not (Test-Path $PrivateKey)) { throw "No private release key at $PrivateKey. Run build/new-release-key.ps1 first." }
if (-not (Test-Path (Join-Path $root 'src/NestSlate.Updater/release-key.pem'))) { throw 'The updater has no public release key.' }

# Tools write progress on stderr, which PowerShell 5.1 would take for errors; the exit code decides.
function Invoke-Step([string]$What, [scriptblock]$Do) {
    Write-Host "== $What"
    $ErrorActionPreference = 'Continue'
    & $Do 2>&1 | ForEach-Object { "$_" } | Write-Host
    $ErrorActionPreference = 'Stop'
    if ($LASTEXITCODE -ne 0) { throw "$What failed." }
}

if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Force $stage | Out-Null
$props = @('-c', 'Release', "-p:Version=$Version", "-p:InformationalVersion=$Version")

Invoke-Step 'API' { dotnet publish (Join-Path $root 'src/NestSlate.Api') @props -o (Join-Path $stage 'api') }
Invoke-Step 'Workers' { dotnet publish (Join-Path $root 'src/NestSlate.Workers') @props -o (Join-Path $stage 'workers') }
Invoke-Step 'Updater' { dotnet publish (Join-Path $root 'src/NestSlate.Updater') @props -o (Join-Path $out "updater-$Version") }

Push-Location (Join-Path $root 'web')
try {
    Invoke-Step 'Brand' { node scripts/sync-brand.mjs }
    Invoke-Step 'Widgets' { npx ng build widgets }
    Invoke-Step 'Portal' { npx ng build portal }
    Invoke-Step 'Display' { npx ng build display --base-href /display/ }
} finally { Pop-Location }

$www = Join-Path $stage 'api/wwwroot'
New-Item -ItemType Directory -Force $www | Out-Null
Copy-Item -Recurse (Join-Path $root 'web/dist/portal/browser/*') $www
New-Item -ItemType Directory -Force (Join-Path $www 'display') | Out-Null
Copy-Item -Recurse (Join-Path $root 'web/dist/display/browser/*') (Join-Path $www 'display')
# Settings that belong to a server are never shipped: the server keeps its own appsettings.Production.json.
Get-ChildItem $stage -Recurse -Include 'appsettings.Development.json', 'appsettings.Production.json' | Remove-Item
Set-Content -NoNewline -Encoding ascii (Join-Path $stage 'VERSION') $Version

$zip = Join-Path $out "nestslate-$Version.zip"
$updaterZip = Join-Path $out "nestslate-updater-$Version.zip"
Remove-Item -Force $zip, "$zip.sig", $updaterZip -ErrorAction SilentlyContinue
# Entry names with '/' between folders, as the zip format says: PowerShell 5.1's zip tools write '\', which Linux
# unpacks into file names with backslashes in them.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
function New-Zip([string]$From, [string]$To) {
    $archive = [IO.Compression.ZipFile]::Open($To, 'Create')
    try {
        $base = (Resolve-Path $From).Path.TrimEnd('\') + '\'
        foreach ($file in Get-ChildItem $From -Recurse -File) {
            $name = $file.FullName.Substring($base.Length).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $name, 'Optimal')
        }
    } finally { $archive.Dispose() }
}
New-Zip $stage $zip
New-Zip (Join-Path $out "updater-$Version") $updaterZip
Write-Host '== Sign'
Invoke-OpenSsl dgst -sha256 -sign $PrivateKey -out "$zip.sig" $zip
Write-Host "Package:   $zip"
Write-Host "Signature: $zip.sig"
Write-Host "Updater:   $updaterZip"

if ($Publish) {
    $gh = (Get-Command gh -ErrorAction SilentlyContinue).Source
    if (-not $gh) { $gh = Join-Path $env:LOCALAPPDATA 'Programs/gh/bin/gh.exe' }
    Invoke-Step 'GitHub release' { & $gh release create "v$Version" $zip "$zip.sig" $updaterZip --title "NestSlate $Version" --generate-notes }
}
