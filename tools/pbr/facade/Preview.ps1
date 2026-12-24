# Load only the five revised surfaces over the installed HD pack.
[CmdletBinding()]
param(
    [ValidateRange(1,14)][int]$Mission = 1,
    [switch]$Silo,
    [switch]$StageOnly,
    [string]$Pack = (Join-Path $env:LOCALAPPDATA 'OpenIGI/Library/content/hd-textures/files')
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$overlay = Join-Path $root 'artifacts/concrete-36/overlay'
$materials = Join-Path $overlay 'openigi/materials'
New-Item -ItemType Directory -Force -Path $materials | Out-Null
foreach ($key in '438_01_1','400_02_1','409_03_1','409_16_1','311_01_1') {
    $source = Join-Path $root "apps/OpenIGI.Composition/Assets/Pbr/$key"
    $manifest = Join-Path $source 'variants.json'
    $variants = Get-Content -Raw -LiteralPath $manifest | ConvertFrom-Json
    $active = @($variants | Where-Object Revision -eq 36)
    if (!$active.Count) { throw "Bake concrete batch 11 first ($key)." }
    $entry = $active[0]
    foreach ($channel in 'Base','Normal','ORM') {
        $map = Join-Path $source "$($entry.Source)/v36/$channel.png"
        $hash = (Get-FileHash -LiteralPath $map -Algorithm SHA256).Hash
        if ($active | Where-Object { $_.Source -ne $entry.Source -or $_.$channel -ne $hash }) {
            throw "Check the $key $channel map against its manifest."
        }
        Copy-Item -LiteralPath $map -Destination (Join-Path $materials "Pbr~$key~$($entry.Source)~v36~$channel.png")
    }
    Copy-Item -LiteralPath $manifest -Destination (Join-Path $materials "Pbr~$key~variants.json")
}
if ($StageOnly) { return }
if (!(Test-Path -LiteralPath $Pack)) { throw 'Install High Resolution Textures or pass -Pack with its files directory.' }
$game = Join-Path $root 'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
if (!(Test-Path -LiteralPath $game)) { throw 'Build OpenIGI.Desktop in Release first.' }
$opts = @('-title','igi1','-content',$overlay,'-content',$Pack,'-mission',"$Mission",
    '-skipcutscene','+gfx_preset','high','+r_overrides','1','+r_pbr','1')
if ($Silo) {
    if ($Mission -ne 1) { throw '-Silo is a Mission 1 camera.' }
    $opts += @('-freecam','+r_weather_enabled','0','+r_weather_force','0','+r_time_of_day','11',
        '-runat','85','camgoto 5944.05 -13711.82 42591.10 -1.452114 .462512')
}
Push-Location $root
try { dotnet $game @opts } finally { Pop-Location }
