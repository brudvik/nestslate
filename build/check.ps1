<#
.SYNOPSIS
    Runs every check a pull request must pass: .NET build and tests, Angular builds and tests.

.DESCRIPTION
    NestSlate has no CI service; this script is the gate. Run it before pushing a branch. The integration tests start
    a throwaway mysql:8.4 container, so Docker must be running. The architecture tests enforce the house rules
    (300-line limit, documentation, CQRS, brand colours, translations).

.PARAMETER SkipIntegration
    Skip the Docker-based integration tests (for a quick local loop; never for a pull request).
#>
[CmdletBinding()]
param([switch] $SkipIntegration)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

function Invoke-Step([string] $Name, [scriptblock] $Action) {
    Write-Host "`n=== $Name" -ForegroundColor Cyan
    # Native tools write warnings to stderr; in Windows PowerShell 5.1 that would stop the script, so only the exit code counts.
    $ErrorActionPreference = 'Continue'
    & $Action 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { throw "$Name failed (exit code $LASTEXITCODE)." }
}

Push-Location $root
try {
    Invoke-Step 'dotnet build' { dotnet build NestSlate.slnx -c Release }
    $filter = if ($SkipIntegration) { @('--filter', 'FullyQualifiedName!~NestSlate.IntegrationTests.MySqlTests') } else { @() }
    Invoke-Step 'dotnet test' { dotnet test NestSlate.slnx -c Release --no-build @filter }

    Push-Location web
    try {
        Invoke-Step 'npm ci' { npm ci --no-audit --no-fund }
        foreach ($project in 'widgets', 'portal', 'display') {
            Invoke-Step "ng build $project" { npx ng build $project }
            Invoke-Step "ng test $project" { npx ng test $project --watch=false }
        }
    }
    finally { Pop-Location }

    Write-Host "`nAll checks passed." -ForegroundColor Green
}
finally { Pop-Location }
