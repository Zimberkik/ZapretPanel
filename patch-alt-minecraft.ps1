# patch-alt-minecraft.ps1 - добавляет порт 25565 и профиль Minecraft в general (ALT).bat (zapret 2.0.0)
$ErrorActionPreference = 'Stop'
$file = 'C:\Users\NAVI\Documents\zapret-discord-youtube-2.0.0\general (ALT).bat'
$text = [System.IO.File]::ReadAllText($file)

# 1) порт 25565 в wf-tcp-out
$oldLine = '--wf-tcp-out=80,443,2053,2083,2087,2096,8443,%GameFilterTCP%'
$newLine = '--wf-tcp-out=80,443,2053,2083,2087,2096,8443,25565,%GameFilterTCP%'
if ($text.Contains($oldLine)) {
    $text = $text.Replace($oldLine, $newLine)
    Write-Host 'port 25565 added to wf-tcp-out'
} elseif ($text.Contains($newLine)) {
    Write-Host 'port 25565 already present'
} else {
    throw 'wf-tcp-out line not found'
}

# 2) профиль Minecraft перед GameFilter TCP
$anchor = '--name="GameFilter TCP" ^'
$block = @'
--name="Minecraft TCP" ^
--filter-tcp=25565 ^
--import=i ^
--out-range=-n5 ^
--payload=all ^
--lua-desync=fake:blob=stun2:tcp_ts=-600000:repeats=6 ^
--lua-desync=fake:blob=tls_google2:tcp_ts=-600000:repeats=6 ^
--lua-desync=fakedsplit:tcp_ts=-600000:seqovl=582:repeats=6 ^
--new ^

'@ -replace "`r?`n", "`r`n"

if ($text.Contains('--name="Minecraft TCP"')) {
    Write-Host 'minecraft profile already present'
} elseif ($text.Contains($anchor)) {
    $text = $text.Replace($anchor, $block + $anchor)
    Write-Host 'minecraft profile inserted'
} else {
    throw 'anchor not found'
}

$utf8 = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($file, $text, $utf8)
Write-Host "written: $file"
