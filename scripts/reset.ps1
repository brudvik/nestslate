<#
.SYNOPSIS
    Returns NestSlate to first-run setup by deleting the site administrator account(s).

.DESCRIPTION
    After setup the browser no longer offers to create a site administrator. If that account is lost (for example
    every passkey is gone), run this script on the machine that hosts the API. It deletes every SiteAdmin account
    and its passkeys; families, displays and data are kept. On the next start the API writes a new setup code to its
    log and to App_Data/setup-code.txt, and /setup is open again.

    The script runs the API's own `reset-setup` command, so it uses the same configuration as the API:
    appsettings.json, appsettings.{Environment}.json and environment variables (ConnectionStrings__NestSlate).

.PARAMETER Database
    Forget the database saved by first-run setup instead (App_Data/database.json). The database and its data are not
    touched; setup starts again from the database step.

.PARAMETER Environment
    The ASP.NET Core environment whose configuration is used. Default: Development.

.PARAMETER Force
    Skip the confirmation prompt (for scripted use).

.EXAMPLE
    ./scripts/reset.ps1
    Asks for confirmation, then resets the local development database.

.EXAMPLE
    ./scripts/reset.ps1 -Database
    Forgets the database settings, so setup asks for a database again.

.EXAMPLE
    ./scripts/reset.ps1 -Environment Production -Force
    Resets the server database without asking. Restart the API afterwards to get the new setup code.
#>
[CmdletBinding()]
param(
    [string] $Environment = 'Development',
    [switch] $Database,
    [switch] $Force
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\src\NestSlate.Api'

if (-not $Force) {
    $what = if ($Database) { 'forgets the saved database settings' } else { 'deletes every NestSlate site administrator account' }
    Write-Host "This $what ($Environment) and reopens first-run setup." -ForegroundColor Yellow
    $answer = Read-Host 'Type RESET to continue'
    if ($answer -ne 'RESET') {
        Write-Host 'Nothing changed.'
        exit 1
    }
}

$env:ASPNETCORE_ENVIRONMENT = $Environment
$arguments = @('reset-setup', '--yes')
if ($Database) { $arguments += '--database' }
dotnet run --project $project --no-launch-profile -- @arguments
if ($LASTEXITCODE -ne 0) {
    throw "reset-setup failed with exit code $LASTEXITCODE."
}

Write-Host 'Setup is open again. Restart the API, then open the portal: from the local network no code is needed for an hour; otherwise use the code in App_Data/setup-code.txt.' -ForegroundColor Green
