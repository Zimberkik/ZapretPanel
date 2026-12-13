# build.ps1 - Zapret Panel: one exe with embedded zapret folder (personal + MIT builds)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if (-not $root) { $root = Split-Path -Parent $MyInvocation.MyCommand.Definition }
$src = Join-Path $root 'src'

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe not found: $csc" }

$ico = Join-Path $src 'app.ico'
$manifest = Join-Path $src 'app.manifest'
$code = Join-Path $src 'ZapretPanel.cs'

# --- вшитая папка zapret -> zip -> ресурс exe
$embedDir = Join-Path (Split-Path -Parent $root) 'вшит запрет'
if (-not (Test-Path $embedDir)) { throw "папка 'вшит запрет' не найдена: $embedDir" }

$embedZip = Join-Path $env:TEMP 'zapret-embed.zip'
if (Test-Path $embedZip) { Remove-Item $embedZip -Force }
Compress-Archive -Path (Join-Path $embedDir '*') -DestinationPath $embedZip -CompressionLevel Optimal
$embedSize = [math]::Round((Get-Item $embedZip).Length / 1MB, 2)
Write-Host ("вшитая папка запрет: {0} МБ" -f $embedSize) -ForegroundColor DarkGray

Get-Process -Name 'ZapretPanel','ZapretPanel-MIT' -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch { } }
Start-Sleep -Milliseconds 500

function Build-One($outName, $define) {
    $exe = Join-Path $root $outName
    if (Test-Path $exe) { Remove-Item $exe -Force }
    $args = @('/target:winexe', '/platform:anycpu', '/optimize+', '/nologo',
        "/win32icon:$ico", "/win32manifest:$manifest", "/out:$exe", "$code",
        "/resource:$embedZip,ZapretPanel.zapret.zip",
        '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
        '/r:System.IO.Compression.dll')
    if ($define) { $args = @("/define:$define") + $args }
    & $csc @args
    if (-not (Test-Path $exe)) { throw "build failed: $outName" }
    $size = [math]::Round((Get-Item $exe).Length / 1MB, 2)
    Write-Host ("OK: {0} ({1} MB)" -f $exe, $size) -ForegroundColor Green
}

Build-One 'ZapretPanel.exe' $null
Build-One 'ZapretPanel-MIT.exe' 'MIT'

if (Test-Path $embedZip) { Remove-Item $embedZip -Force }
