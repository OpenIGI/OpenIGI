# Inspect the staged elevator materials in Mission 3 without changing the installed pack.
[CmdletBinding()]
param(
    [string]$Pack = (Join-Path $env:LOCALAPPDATA 'OpenIGI/Library/content/hd-textures/files'),
    [switch]$Ceiling,
    [switch]$Original,
    [switch]$Inspect
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$game = Join-Path $root 'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
if (!(Test-Path -LiteralPath $game)) { throw 'Build OpenIGI.Desktop in Release first.' }
$Pack = (Resolve-Path -LiteralPath $Pack).Path
$opts = @('-title','igi1')
if (!$Original) {
    $overlay = Join-Path $root 'artifacts/elevator-lights/overlay'
    $maps = Join-Path $overlay 'openigi/materials'
    $inputs = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'elevator-inputs.json') -Raw | ConvertFrom-Json
    foreach ($key in $inputs.hd.psobject.Properties.Name) {
        $manifest = Join-Path $maps "Pbr~$key~variants.json"
        $entry = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json |
            Where-Object Archive -eq 'missions/location0/level3/textures/level3.res'
        if ($entry.Png -ne $inputs.hd.$key) { throw "Unexpected source for $key. Rebuild with elevator.py." }
        foreach ($channel in 'Base','Normal','ORM') {
            $map = Join-Path $maps "Pbr~$key~$($entry.Source)~v$($entry.Revision)~$channel.png"
            if ((Get-FileHash -LiteralPath $map).Hash -ne $entry.$channel) { throw "Stale $key $channel map." }
        }
    }
    $opts += @('-content',$overlay)
}
$pitch = if ($Ceiling) { '0.8779' } else { '-0.07' }
$opts += @('-content',$Pack,'-mission','3','-skipcutscene','-freecam',
    '-campos','5707.08,-13494.05,42588.79','-yaw','-1.62','-pitch',$pitch,
    '+gfx_preset','high','+r_overrides','1','+r_pbr','1','+r_weather_enabled','0',
    '+r_time_of_day','11','+r_debug_view','none')
if ($Inspect) {
    $opts += @('+r_model_inspection','2','+con_log_verbosity','verbose',
        '-runat','95','r_material_labels 2','-runat','101','r_material_labels 0')
}
Push-Location $root
try { dotnet $game @opts } finally { Pop-Location }
