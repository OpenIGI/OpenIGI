param([Parameter(Mandatory)][string]$Run,[int[]]$Missions=(1..13),[switch]$Verify)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=New-Item -ItemType Directory "artifacts/pbr-$Run"
$exe='apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
# Above the spawn, looking vertically down. Each patch receives the level's actual lighting.
$eyes=@('','6000,-13636,42648','30794,-9229,42900','5944,-13180,42720','27553,-13330,42905',
    '-5911,-8511,44250','6047,21244,42720','-1774,22254,42740','11224,35537,42870',
    '5581,-12329,42740','2228,37226,42655','28131,-14020,43090','27406,-10304,43910','-927,21773,42740')
foreach($m in $Missions){
    if($m -notin 1..13){throw "No active atlas for mission $m"}
    $base=Join-Path $dir "M$m"
    $mode=if($Verify){2}else{1}
    dotnet $exe -title igi1 -mission $m -lockstep -skipcutscene -freecam -campos $eyes[$m] -yaw 0 -pitch -1.5707 -size 1536x864 -novsync -nostreamline -screenshot "$base.bmp" +gfx_preset high +r_overrides 1 +con_log_verbosity verbose +r_time_of_day 11 +r_terrain_inspection $mode -shotat 85 -runat 87 "r_material_labels 1" -shotat 95 -runat 97 "r_material_labels 0" -runat 98 "r_debug_view roughness" -shotat 101 -runat 103 "r_debug_view albedo" -shotat 107 -runat 109 "r_debug_view normal" -frames 113 *> "$base.log"
    if($LASTEXITCODE -or !(Test-Path "$base.bmp")){throw "Failed capture $base"}
    $tiles=@(Select-String "$base.log" -Pattern 'Authored terrain ').Count
    "M$m $tiles authored, $(Select-String "$base.log" -Pattern 'Ground tiles:' |Select-Object -Last 1 -ExpandProperty Line)"
}
