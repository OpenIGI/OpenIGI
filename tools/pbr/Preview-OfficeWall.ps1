# Compare the selected two-tone wall against the HD original at the Mission 1 office door.
[CmdletBinding()]
param(
    [string]$Pack = (Join-Path $env:LOCALAPPDATA 'OpenIGI/Library/content/hd-textures/files'),
    [switch]$CloseUp,
    [switch]$Door
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$game = Join-Path $root 'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
$source = Join-Path $root 'apps/OpenIGI.Composition/Assets/Pbr/409_19_1'
$manifest = Join-Path $source 'variants.json'
$entries = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
$entry = $entries | Where-Object Archive -eq 'missions/location0/level1/textures/level1.res'
if ($entry.Revision -notin 39,38) { throw 'Bake a wall finish with office_plaster.py --install first.' }
$scan = if ($entry.Revision -eq 39) { 'white_stucco' } else { 'white_plaster_02' }
$overlay = Join-Path $root "artifacts/office-plaster/$scan/overlay"
$materials = Join-Path $overlay 'openigi/materials'
if (!(Test-Path -LiteralPath $Pack)) { throw 'Install the HD pack or provide its files directory with -Pack.' }
if (!(Test-Path -LiteralPath $game)) { throw 'Build OpenIGI.Desktop in Release first.' }
foreach ($channel in 'Base','Normal','ORM') {
    $map = Join-Path $materials "Pbr~409_19_1~$($entry.Source)~v$($entry.Revision)~$channel.png"
    if ((Get-FileHash -LiteralPath $map -Algorithm SHA256).Hash -ne $entry.$channel) {
        throw "Stale $channel map. Rebuild the preview with office_plaster.py $scan."
    }
}
if ((Get-FileHash -LiteralPath $manifest).Hash -ne
    (Get-FileHash -LiteralPath (Join-Path $materials 'Pbr~409_19_1~variants.json')).Hash) {
    throw "Stale preview manifest. Rebuild the preview with office_plaster.py $scan."
}
$extra = @()
if ($Door) {
    $doorOverlay = Join-Path $root 'artifacts/wood-doors/overlay'
    $dir = Join-Path $doorOverlay 'openigi/materials'
    foreach ($key in '508_01_1','409_17_1') {
        $doorManifest = Join-Path $dir "Pbr~$key~variants.json"
        if (!(Test-Path -LiteralPath $doorManifest)) { throw 'Bake the door and casing with office_door.py first.' }
        $variant = Get-Content -LiteralPath $doorManifest -Raw | ConvertFrom-Json |
            Where-Object Archive -eq 'missions/location0/level1/textures/level1.res'
        foreach ($channel in 'Base','Normal','ORM') {
            $file = Join-Path $dir "Pbr~$key~$($variant.Source)~v$($variant.Revision)~$channel.png"
            if ((Get-FileHash -LiteralPath $file).Hash -ne $variant.$channel) { throw "Stale $key $channel map." }
        }
        Write-Host "Office joinery $key / walnut veneer / revision $($variant.Revision)"
    }
    $extra = @('-content',$doorOverlay)
}
$camera = if ($Door -and $CloseUp) {
    @('-campos','5990.61,-13645.65,42582.65','-yaw','-1.014','-pitch','0.0')
} elseif ($Door) {
    @('-campos','5991.65,-13644.84,42582.69','-yaw','-1.5708','-pitch','0.0')
} elseif ($CloseUp) {
    @('-campos','5990.60,-13644.00,42582.91','-yaw','-1.32','-pitch','0.0')
} else {
    @('-campos','5992.89,-13644.12,42582.98','-yaw','-1.350885','-pitch','0.073304')
}
Write-Host "Office wall 409_19_1 / $scan / revision $($entry.Revision) / $overlay"
$opts = @('-title','igi1') + $extra + @('-content',$overlay,'-content',$Pack,'-mission','1','-skipcutscene','-freecam') + $camera + @(
    '+gfx_preset','high','+r_overrides','1','+r_pbr','1','+r_weather_enabled','0',
    '+r_time_of_day','11','+r_debug_view','none')
Push-Location $root
try { dotnet $game @opts } finally { Pop-Location }
