<#
.SYNOPSIS
  Installs NestSlate on Windows with IIS: one IIS site for the API and both apps, the workers and the updater as services.

.DESCRIPTION
  Run once, as administrator, on a server with IIS and the ASP.NET Core 10 Hosting Bundle. Later releases are installed
  from Admin → Updates by the updater; run this again only to repair an installation or to replace the updater itself.

  Layout under -Root:
    app\api        the IIS site (API, portal at /, NestSlate Display at /display/)
    app\workers    background jobs (Windows service nestslate-workers)
    updater        installs new releases (Windows service nestslate-updater)
    data           settings, keys and the update hand-over (the API, workers and updater share it)
    backups        the previous version and a database dump, taken before every update

  The packages come from the latest GitHub release, or from -Package and -UpdaterPackage when given.
  The database is set up afterwards in the browser, in NestSlate's first-run setup.

.EXAMPLE
  .\install.ps1 -Port 8080
#>
#Requires -RunAsAdministrator
param(
    [string]$Root = 'C:\NestSlate',
    [string]$SiteName = 'NestSlate',
    [int]$Port = 80,
    [string]$Package,
    [string]$UpdaterPackage,
    [string]$Repository = 'brudvik/nestslate'
)
$ErrorActionPreference = 'Stop'
Import-Module WebAdministration
Add-Type -AssemblyName System.IO.Compression.FileSystem

if (-not (Get-ChildItem 'HKLM:\SOFTWARE\Microsoft\IIS Extensions\IIS AspNetCore Module V2' -ErrorAction SilentlyContinue)) {
    throw 'The ASP.NET Core Hosting Bundle (.NET 10) is not installed. Get it from https://dotnet.microsoft.com/download/dotnet/10.0'
}

$staging = Join-Path $Root 'staging\install'
New-Item -ItemType Directory -Force $staging, (Join-Path $Root 'data'), (Join-Path $Root 'backups') | Out-Null
if (-not $Package -or -not $UpdaterPackage) {
    $release = Invoke-RestMethod "https://api.github.com/repos/$Repository/releases/latest" -Headers @{ 'User-Agent' = 'NestSlate-Install' }
    $version = $release.tag_name.TrimStart('v')
    # NestSlate.{version}.{date}.zip and NestSlate.Updater.{version}.{date}.zip, as build/package.ps1 names them.
    $files = foreach ($prefix in 'NestSlate', 'NestSlate.Updater') {
        $pattern = '^' + [regex]::Escape("$prefix.$version.") + '\d{4}-\d{2}-\d{2}\.zip$'
        $asset = $release.assets | Where-Object { $_.name -match $pattern } | Select-Object -First 1
        if (-not $asset) { throw "The release $version has no $prefix.$version.{date}.zip." }
        $file = Join-Path $staging $asset.name
        Invoke-WebRequest $asset.browser_download_url -OutFile $file -UseBasicParsing
        $file
    }
    $Package, $UpdaterPackage = $files
}

# Stop what runs, so the files can be replaced (a repair).
foreach ($service in 'nestslate-updater', 'nestslate-workers') {
    if (Get-Service $service -ErrorAction SilentlyContinue) { Stop-Service $service -Force }
}
if (Test-Path "IIS:\Sites\$SiteName") { Stop-Website $SiteName }

$unpacked = Join-Path $staging 'package'
if (Test-Path $unpacked) { Remove-Item -Recurse -Force $unpacked }
[IO.Compression.ZipFile]::ExtractToDirectory($Package, $unpacked)
New-Item -ItemType Directory -Force (Join-Path $Root 'app') | Out-Null
robocopy $unpacked (Join-Path $Root 'app') /E /NFL /NDL /NJH /NJS /XF appsettings.Production.json | Out-Null
$updater = Join-Path $Root 'updater'
if (Test-Path $updater) { Remove-Item -Recurse -Force (Join-Path $updater '*') -Exclude 'appsettings.Production.json' }
[IO.Compression.ZipFile]::ExtractToDirectory($UpdaterPackage, $updater, $true)

# Every part finds the shared data folder through its own appsettings.Production.json, which updates never replace.
$data = (Join-Path $Root 'data').Replace('\', '\\')
foreach ($part in 'app\api', 'app\workers') {
    $settings = Join-Path $Root "$part\appsettings.Production.json"
    if (-not (Test-Path $settings)) {
        Set-Content -Encoding utf8 $settings "{ `"NestSlate`": { `"DataPath`": `"$data`" }, `"Setup`": { `"CodeFile`": `"$data\\setup-code.txt`" } }"
    }
}
$updaterSettings = Join-Path $updater 'appsettings.Production.json'
if (-not (Test-Path $updaterSettings)) {
    Set-Content -Encoding utf8 $updaterSettings "{ `"Updater`": { `"Root`": `"$($Root.Replace('\', '\\'))`", `"HealthUrl`": `"http://localhost:$Port/health`" } }"
}

# IIS: an app pool without .NET Framework (ASP.NET Core runs in-process), and a site on the API's folder.
if (-not (Test-Path "IIS:\AppPools\$SiteName")) { New-WebAppPool $SiteName | Out-Null }
Set-ItemProperty "IIS:\AppPools\$SiteName" managedRuntimeVersion ''
if (-not (Test-Path "IIS:\Sites\$SiteName")) {
    New-Website -Name $SiteName -Port $Port -PhysicalPath (Join-Path $Root 'app\api') -ApplicationPool $SiteName | Out-Null
}

# Rights: the site and the workers write only to data; the updater (LocalSystem) replaces files and stops services.
icacls (Join-Path $Root 'data') /grant "IIS AppPool\${SiteName}:(OI)(CI)M" 'NT AUTHORITY\LocalService:(OI)(CI)M' /T /Q | Out-Null
icacls (Join-Path $Root 'app') /grant "IIS AppPool\${SiteName}:(OI)(CI)RX" 'NT AUTHORITY\LocalService:(OI)(CI)RX' /T /Q | Out-Null

function Install-NestSlateService([string]$Name, [string]$Exe, [string]$Account, [string]$Description) {
    if (-not (Get-Service $Name -ErrorAction SilentlyContinue)) {
        sc.exe create $Name binPath= "`"$Exe`"" start= auto obj= $Account DisplayName= $Name | Out-Null
        sc.exe description $Name $Description | Out-Null
        sc.exe failure $Name reset= 86400 actions= restart/60000/restart/60000/restart/60000 | Out-Null
    }
    Start-Service $Name
}
Install-NestSlateService 'nestslate-workers' (Join-Path $Root 'app\workers\NestSlate.Workers.exe') 'NT AUTHORITY\LocalService' 'NestSlate background jobs.'
Start-Website $SiteName
Install-NestSlateService 'nestslate-updater' (Join-Path $updater 'NestSlate.Updater.exe') 'LocalSystem' 'Installs NestSlate releases when a site administrator asks.'

Remove-Item -Recurse -Force (Join-Path $Root 'staging')
Write-Host "NestSlate is installed. Open http://localhost:$Port/ and follow the first-run setup."
Write-Host "From outside the local network, or after the first hour, setup asks for the code in $Root\data\setup-code.txt."
