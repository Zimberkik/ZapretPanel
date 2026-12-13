# migrate-userlists.ps1 — переносит пользовательские записи из старого zapret в новый (2.0.0)
$ErrorActionPreference = 'Stop'
$oldL = 'C:\Users\NAVI\Documents\Zapret •\lists'
$newL = 'C:\Users\NAVI\Documents\zapret-discord-youtube-2.0.0\lists'

function Normalize-Host([string]$s) {
    $t = $s.Trim().Trim('.').ToLowerInvariant()
    $t = $t -replace '^https?://', '' -replace '^ftp://', ''
    $i = $t.IndexOf('/'); if ($i -ge 0) { $t = $t.Substring(0, $i) }
    $i = $t.IndexOf('?'); if ($i -ge 0) { $t = $t.Substring(0, $i) }
    $i = $t.IndexOf(':'); if ($i -gt 0) { $t = $t.Substring(0, $i) }
    return $t.Trim().Trim('.')
}

# --- 1. list-general.txt: то, чего нет в новом официальном списке ---
$oldGeneral = Get-Content "$oldL\list-general.txt" -Encoding UTF8
$newGeneral = Get-Content "$newL\list-general.txt" -Encoding UTF8 | ForEach-Object { Normalize-Host $_ }
$newGeneralSet = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
foreach ($g in $newGeneral) { if ($g) { [void]$newGeneralSet.Add($g) } }

$toAdd = New-Object System.Collections.Generic.List[string]
foreach ($line in $oldGeneral) {
    $h = Normalize-Host $line
    if (-not $h) { continue }
    if ($h -eq 'domain.example.abc') { continue }
    if ($newGeneralSet.Contains($h)) { continue }
    if (-not $toAdd.Contains($h)) { $toAdd.Add($h) }
}

$userFile = "$newL\list-general-user.txt"
$existing = @()
if (Test-Path $userFile) { $existing = Get-Content $userFile -Encoding UTF8 }
$already = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
foreach ($e in $existing) { $h = Normalize-Host $e; if ($h -and -not $h.StartsWith('#')) { [void]$already.Add($h) } }

$utf8 = New-Object System.Text.UTF8Encoding($false)
$addedGeneral = New-Object System.Collections.Generic.List[string]
foreach ($h in $toAdd) {
    if ($already.Contains($h)) { continue }
    [System.IO.File]::AppendAllText($userFile, $h + "`r`n", $utf8)
    $addedGeneral.Add($h)
    [void]$already.Add($h)
}
Write-Host ("list-general-user.txt: добавлено " + $addedGeneral.Count)

# --- 2. list-exclude.txt: пропавшие домены -> list-exclude-user.txt ---
$oldEx = Get-Content "$oldL\list-exclude.txt" -Encoding UTF8
$newEx = Get-Content "$newL\list-exclude.txt" -Encoding UTF8 | ForEach-Object { Normalize-Host $_ }
$newExSet = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
foreach ($e in $newEx) { if ($e) { [void]$newExSet.Add($e) } }

$exUserFile = "$newL\list-exclude-user.txt"
$exExisting = Get-Content $exUserFile -Encoding UTF8
$exAlready = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
foreach ($e in $exExisting) { $h = Normalize-Host $e; if ($h) { [void]$exAlready.Add($h) } }

$addedEx = New-Object System.Collections.Generic.List[string]
foreach ($line in $oldEx) {
    $h = Normalize-Host $line
    if (-not $h) { continue }
    if ($newExSet.Contains($h) -or $exAlready.Contains($h)) { continue }
    [System.IO.File]::AppendAllText($exUserFile, $h + "`r`n", $utf8)
    $addedEx.Add($h)
    [void]$exAlready.Add($h)
}
Write-Host ("list-exclude-user.txt: добавлено " + $addedEx.Count + " -> " + ($addedEx -join ', '))

# --- 3. ipset-exclude.txt: пропавшие IP -> ipset-exclude-user.txt ---
$oldIp = Get-Content "$oldL\ipset-exclude.txt" -Encoding UTF8
$newIp = Get-Content "$newL\ipset-exclude.txt" -Encoding UTF8 | ForEach-Object { $_.Trim() }
$ipUserFile = "$newL\ipset-exclude-user.txt"
$ipExisting = Get-Content $ipUserFile -Encoding UTF8 | ForEach-Object { $_.Trim() }

$addedIp = New-Object System.Collections.Generic.List[string]
foreach ($line in $oldIp) {
    $t = $line.Trim()
    if (-not $t) { continue }
    if ($newIp -contains $t) { continue }
    if ($ipExisting -contains $t) { continue }
    [System.IO.File]::AppendAllText($ipUserFile, $t + "`r`n", $utf8)
    $addedIp.Add($t)
}
Write-Host ("ipset-exclude-user.txt: добавлено " + $addedIp.Count + " -> " + ($addedIp -join ', '))
