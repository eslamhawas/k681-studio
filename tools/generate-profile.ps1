# Generates k681-profile.json from the OEM KB.ini + English text.xml.
# Usage: powershell -ExecutionPolicy Bypass -File tools/generate-profile.ps1
param(
    [string]$InstallDir = "C:\Program Files (x86)\Redragon K681MG-RGB-PRO",
    [string]$OutFile = "$PSScriptRoot\..\src\K681Studio.Core\Device\k681-profile.json"
)

$ErrorActionPreference = "Stop"
$kb = Join-Path $InstallDir "Dev\kb\KB.ini"
$text = Join-Path $InstallDir "Text\en\text.xml"
if (!(Test-Path $kb)) { throw "KB.ini not found: $kb" }

$lines = Get-Content $kb -Encoding Default
$section = ""
$lastComment = ""
$keys = [System.Collections.Generic.List[object]]::new()
$fn1 = @{}
$opt = @{}
$ledOpts = @{}

function Parse-Int([string]$s) {
    $t = $s.Trim()
    if ($t -match '^0x[0-9a-fA-F]+$') { return [Convert]::ToInt64($t, 16) }
    if ($t -match '^-?\d+$') { return [int64]$t }
    return $t
}

foreach ($raw in $lines) {
    $line = $raw.Trim()
    if ($line.Length -eq 0) { continue }
    if ($line.StartsWith(';')) { $lastComment = $line.Substring(1).Trim(); continue }
    if ($line -match '^\[(.+)\]$') { $section = $Matches[1].ToUpperInvariant(); continue }
    if ($line -match '^([^=]+)=(.*)$') {
        $name = $Matches[1].Trim()
        $value = $Matches[2].Trim()
        if ($name -match '^LedOpt(\d+)$') {
            $ledIndex = [int]$Matches[1]
            $parts = @($value -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' } | ForEach-Object { Parse-Int $_ })
            $ledOpts[$ledIndex] = @($parts)
            continue
        }
        if ($section -eq 'OPT') { $opt[$name] = $value; continue }
        if ($section -eq 'KEY' -and $name -match '^K(\d+)$') {
            $keyNumber = [int]$Matches[1]
            $parts = @($value -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' })
            if ($parts.Count -lt 8) { continue }
            $nums = @($parts | ForEach-Object { Parse-Int $_ })
            $index = [int]$nums[-1]
            $action = @($nums[4..($nums.Count - 2)])
            $keys.Add([pscustomobject]@{
                k = $keyNumber
                label = if ($lastComment) { $lastComment } else { "K$keyNumber" }
                index = $index
                x = [int]$nums[0]
                y = [int]$nums[1]
                w = [int]($nums[2] - $nums[0])
                h = [int]($nums[3] - $nums[1])
                action = @($action)
            })
            continue
        }
        if ($section -eq 'FN1' -and $name -match '^K(\d+)$') {
            $fnKey = [int]$Matches[1]
            $parts = @($value -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' })
            $fn1[$fnKey] = @($parts | ForEach-Object { Parse-Int $_ })
            continue
        }
    }
}

$effectNames = @{}
if (Test-Path $text) {
    [xml]$xml = Get-Content $text -Encoding UTF8
    foreach ($node in $xml.SelectNodes('//*')) {
        if ($node.Name -match '^tc_kb_led(\d+)$') { $effectNames[[int]$Matches[1]] = $node.InnerText }
    }
}

$effects = @()
for ($i = 1; $i -le 20; $i++) {
    $lo = $ledOpts[$i]
    $flags = @()
    if ($lo -and $lo.Count -gt 2) { $flags = @($lo[2..($lo.Count - 1)]) }
    $raw = @()
    if ($lo) { $raw = @($lo) }
    $effects += [pscustomobject]@{
        ui = $i
        name = if ($effectNames.ContainsKey($i)) { $effectNames[$i] } else { "Effect $i" }
        hw = if ($lo -and $lo.Count -ge 2) { [int]$lo[1] } else { 0 }
        flags = $flags
        raw = $raw
    }
}

$result = [pscustomobject]@{
    model = "K681MG-RGB-PRO"
    displayName = if ($opt['Name']) { $opt['Name'] } else { "Redragon K681MG-RGB-PRO" }
    identityByte = 0xBA
    wired = [pscustomobject]@{ vid = [Convert]::ToInt32($opt['VID'], 16); pid = [Convert]::ToInt32($opt['PID'], 16) }
    wireless = [pscustomobject]@{ vid = [Convert]::ToInt32($opt['VID_Wireless'], 16); pid = [Convert]::ToInt32($opt['PID_Wireless'], 16) }
    layerCount = [int]$opt['LayerNum']
    rgbSlots = 126
    matrixSlots = 126
    keys = $keys
    fn1 = $fn1.GetEnumerator() | ForEach-Object { [pscustomobject]@{ k = $_.Key; action = $_.Value } }
    effects = $effects
    sleepUiSeconds = @(60, 90, 120, 180, 240, 300, 600, 900, 1200)
    sleepHwValues = @(2, 3, 4, 6, 8, 10, 20, 30, 40)
    rawOpt = $opt
}

$json = $result | ConvertTo-Json -Depth 12
New-Item -ItemType Directory -Force -Path (Split-Path $OutFile) | Out-Null
$json | Set-Content -Path $OutFile -Encoding UTF8
Write-Host "Wrote $OutFile"
Write-Host "Keys: $($keys.Count), effects: $($effects.Count)"
