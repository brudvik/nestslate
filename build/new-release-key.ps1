<#
.SYNOPSIS
  Makes NestSlate's release key: the private half signs packages, the public half goes into the updater.

.DESCRIPTION
  Run once by the owner. The private key is written OUTSIDE the repository (default: your profile) and must never be
  committed or shared; anyone holding it can make every NestSlate server install their code. The public key is written
  to src/NestSlate.Updater/release-key.pem, which is committed. Losing the private key means a new key and an updater
  that every server installs by hand once.

.EXAMPLE
  .\build\new-release-key.ps1
#>
param(
    [string]$PrivateKey = (Join-Path $HOME '.nestslate/release-key.private.pem')
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'openssl.ps1')

if (Test-Path $PrivateKey) { throw "A private key already exists at $PrivateKey. Move it away first if you really want a new key." }
New-Item -ItemType Directory -Force (Split-Path $PrivateKey) | Out-Null
$public = Join-Path $PSScriptRoot '..\src\NestSlate.Updater\release-key.pem'

Invoke-OpenSsl ecparam -name prime256v1 -genkey -noout -out $PrivateKey
Invoke-OpenSsl ec -in $PrivateKey -pubout -out $public

Write-Host "Private key: $PrivateKey  (keep it safe, never commit it)"
Write-Host "Public key:  $((Resolve-Path $public).Path)  (commit this)"
