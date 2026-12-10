# Finds openssl for the release scripts: on the PATH, or the one that comes with Git for Windows.
$OpenSsl = (Get-Command openssl -ErrorAction SilentlyContinue).Source
if (-not $OpenSsl) {
    $git = (Get-Command git -ErrorAction SilentlyContinue).Source
    if ($git) {
        $candidate = Join-Path (Split-Path (Split-Path $git)) 'usr\bin\openssl.exe'
        if (Test-Path $candidate) { $OpenSsl = $candidate }
    }
}
if (-not $OpenSsl) { throw 'openssl was not found. Install Git for Windows or OpenSSL.' }

# Runs openssl without PowerShell 5.1 taking its progress notes on stderr ("read EC key") for errors.
function Invoke-OpenSsl {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { & $OpenSsl @args 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -notmatch '^(read|writing) EC key$' } | Write-Host }
    finally { $ErrorActionPreference = $previous }
    if ($LASTEXITCODE -ne 0) { throw "openssl $($args[0]) failed." }
}
