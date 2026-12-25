# Review the BC layers in game. The base profile includes the hall, tunnels and passenger lift.
[CmdletBinding()]
param(
    [string]$View = 'cabin',
    [string]$BaseProfile,
    [switch]$Original,
    [switch]$Inspect
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$work = Join-Path $root 'artifacts/lift-fleet'
$game = Join-Path $root 'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
$profile = "$work/profile.json"
if (!$BaseProfile) { $BaseProfile = "$root/artifacts/lift14/profile.json" }
$views=@{
    cabin = @(3,'5707.08,-13494.05,42588.79','-1.62','-0.18')
    car11 = @(11,'27583.883,-13350.334,42840.027','0','-0.1')
    reactor = @(14,'6107.51,-13863.12,42404.3','1.02','-0.44')
    gondola = @(12,'27406.02,-10304.30,43834.65','-0.10','-0.23')
    exterior = @(11,'27589.1,-13354.2,42840.32','-0.92','0.03')
    side = @(12,'27411.3,-10305.4,43834.3','-1.10','0.04')
    m3b = @(3,'5995.576,-13601.311,42583.18','2.96','-0.22')
    m5 = @(5,'-5974.113,-8659.803,44124.815','-1.41','-0.23')
    m8 = @(8,'11160.014,35460.582,42786.01','0.28','-0.28')
    m11 = @(11,'27605.977,-13612.346,42802.155','1.30','-0.24')
    m12 = @(12,'27350.105,-10024.923,43868.816','1.8','-0.23')
    m12b = @(12,'27282.299,-9978.648,43835.714','-1.1','-0.27')
    m12c = @(12,'27464.953,-10196.537,43863.191','1.95','0.3')
    m13 = @(13,'-565.394,22005.25,42668.585','0.36','-0.29')
    m13b = @(13,'-776.074,21973.371,42668.566','-1.88','-0.33')
    m13c = @(13,'-742.162,21955.875,42674.159','1.16','-0.23')
    pit = @(14,'6113.3,-13859.38,42404.3','1.55','-1.42')
    deck = @(14,'6116.4,-13862.96,42401.21','-0.53','-0.52')
    threshold = @(3,'5704.8,-13494.03,42588.7','1.65','-0.64')
    ceiling = @(3,'5707.08,-13494.05,42588.79','-1.62','0.82')
    hoist = @(14,'6119.79,-13861.1,42406.32','-1.28','-0.82')
    passenger = @(14,'6005.71,-13734.27,42502.99','2.93390','0.01396')
    office = @(1,'5992.89,-13644.12,42582.98','-1.35','0.0733')
}
if (!$views.ContainsKey($View)) { throw "Choose a view from $($views.Keys -join ', ')" }
$cam = $views[$View]
if ($Original) {
    $profile = (Resolve-Path -LiteralPath $BaseProfile).Path
} else {
    $base = Get-Content -LiteralPath $BaseProfile -Raw | ConvertFrom-Json
    $preview = "$work/preview/files"
    foreach ($group in 'pbr','vehicles') {
        if (!(Test-Path "$preview/openigi/materials/$group-00.res")) { throw "Missing $group preview." }
    }
    $layer = @{id='lift-fleet';name='Lifts';kind='pack';path=$preview;enabled=$true}
    $base.titles.igi1 = @($layer) + @($base.titles.igi1 | Where-Object id -ne 'lift-fleet')
    $base | ConvertTo-Json -Depth 8 | Set-Content -Encoding utf8 -LiteralPath $profile
}
$opts = @('-title','igi1','-contentprofile',$profile,'-mission',$cam[0],'-skipcutscene','-nosave',
    '-freecam','-campos',$cam[1],'-yaw',$cam[2],'-pitch',$cam[3],'+gfx_preset','high',
    '+r_pbr','1','+r_overrides','1','+r_weather_enabled','0')
if ($cam[0] -eq 14 -and $View -ne 'passenger') {
    # Mission 14 streams the coolant room only while the player occupies the access tunnel.
    $opts += @('-runat','12','setpos 6097.19 -13866.96 42401.7')
}
Push-Location $root
try {
    if ($Inspect) {
        $prefix = if ($Original) { 'previous' } else { 'final' }
        $file = "$work/$prefix-$View"
        $opts += @('-lockstep','-size','1280x720','-novsync','-nostreamline','+con_log_verbosity','verbose',
            '+r_model_inspection','2','-screenshot',"$file.bmp",'-shotat','135',
            '-runat','137','r_material_labels 1','-frames','145')
        dotnet $game @opts *> "$file.log"
    } else {
        dotnet $game @opts
    }
    if ($LASTEXITCODE) { throw "Game exited with code $LASTEXITCODE" }
} finally { Pop-Location }
