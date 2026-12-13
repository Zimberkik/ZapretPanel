# build-setup.ps1 - Zapret Panel installer (own window, embeds ZapretPanel.exe)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if (-not $root) { $root = Split-Path -Parent $MyInvocation.MyCommand.Definition }
$src = Join-Path $root 'src'
$appDir = Join-Path (Split-Path -Parent $root) 'app'

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe not found: $csc" }

$payload = Join-Path $appDir 'ZapretPanel.exe'
if (-not (Test-Path $payload)) { throw "сначала собери панель: $payload" }

$ico = Join-Path $src 'app.ico'
$manifest = Join-Path $src 'app.manifest'
$code = Join-Path $src 'Setup.cs'
$out = Join-Path (Split-Path -Parent $root) 'ZapretPanel-Setup.exe'

if (Test-Path $out) { Remove-Item $out -Force }

$args = @('/target:winexe', '/platform:anycpu', '/optimize+', '/nologo',
    "/win32icon:$ico", "/win32manifest:$manifest", "/out:$out", "$code",
    "/resource:$payload,ZapretPanel.payload.exe",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll')

& $csc @args
if (-not (Test-Path $out)) { throw "build failed: $out" }

$size = [math]::Round((Get-Item $out).Length / 1MB, 2)
Write-Host ("OK: {0} ({1} MB)" -f $out, $size) -ForegroundColor Green
