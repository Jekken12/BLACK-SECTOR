[CmdletBinding()]
param(
    [ValidateSet('Start','Status','Database')][string]$Action = 'Start',
    [string]$Address = '127.0.0.1',
    [ValidateRange(1024,65535)][int]$Port = 5050,
    [string]$Certificate,
    [string]$Database,
    [string]$ServerExe
)
$ErrorActionPreference = 'Stop'
if (!$ServerExe) {
    $local = Join-Path $PSScriptRoot 'BlackSector.Server.exe'
    $ServerExe = if (Test-Path -LiteralPath $local) { $local } else {
        Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'Builds/Exhibition/Server/BlackSector.Server.exe'
    }
}
$endpoint = 'https://{0}:{1}' -f $Address,$Port
if ($Action -eq 'Status') {
    Invoke-RestMethod -Uri ($endpoint + '/api/health') -TimeoutSec 6
    return
}
if (!(Test-Path -LiteralPath $ServerExe -PathType Leaf)) { throw 'Indica -ServerExe con la ruta del servidor publicado.' }
if ($Action -eq 'Database') {
    $arguments = @('database-path')
    if ($Database) { $arguments += @('--db',$Database) }
    $db = & $ServerExe @arguments
    if ($LASTEXITCODE -ne 0) { throw 'El servidor no pudo determinar la ruta.' }
    $db
    $folder = Split-Path $db -Parent
    if (Test-Path -LiteralPath $folder) { Invoke-Item -LiteralPath $folder }
    return
}
if (!$Certificate -or !(Test-Path -LiteralPath $Certificate -PathType Leaf)) { throw 'Indica el PFX local con -Certificate.' }
$secret = Read-Host 'Contraseña del PFX' -AsSecureString
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
$previous = $env:BLACKSECTOR_CERT_PASSWORD
try {
    $env:BLACKSECTOR_CERT_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    $arguments = @('--BlackSector:Listen',$Address,'--BlackSector:Port',$Port.ToString(),'--BlackSector:Certificate',(Resolve-Path -LiteralPath $Certificate).Path)
    if ($Database) { $arguments += @('--BlackSector:Database',$Database) }
    Write-Host "Servidor $endpoint  |  Ctrl+C para detener"
    & $ServerExe @arguments
    if ($LASTEXITCODE -ne 0) { throw "El servidor salió con código $LASTEXITCODE." }
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    $secret.Dispose()
    $env:BLACKSECTOR_CERT_PASSWORD = $previous
}
