param([Parameter(Mandatory)][string]$Run, [string[]]$Only=@())
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=New-Item -ItemType Directory "artifacts/pbr-$Run"
$exe='apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
function Invoke-MaterialCapture([string]$Name,[string[]]$Options,[string]$Preset='high'){
    if($Only -and $Name -notin $Only){return}
    $base=Join-Path $dir $Name
    dotnet $exe -title igi1 -mission 1 -lockstep -skipcutscene -size 1152x648 -novsync -nostreamline -screenshot "$base.bmp" +gfx_preset $Preset +r_overrides 1 +con_log_verbosity verbose @Options *> "$base.log"
    if($LASTEXITCODE -or !(Test-Path "$base.bmp")){throw "Failed capture $base"}
    Get-ChildItem "$base*.bmp" | ForEach-Object {magick $_.FullName ([IO.Path]::ChangeExtension($_.FullName,'png'))}
    $bound=@(Select-String -Path "$base.log" -Pattern 'Authored surface ').Count
    "$Name - $bound authored uploads"
}
$passes=@('-shotat',85,'-runat',87,'r_material_labels 1','-shotat',95,'-runat',97,'r_material_labels 0',
          '-runat',98,'r_debug_view roughness','-shotat',101,'-runat',103,'r_debug_view albedo','-frames',107)
Invoke-MaterialCapture 'sun' ($passes+@('+r_time_of_day',11))
Invoke-MaterialCapture 'vanilla' ($passes+@('+r_time_of_day',11)) 'vanilla'
Invoke-MaterialCapture 'reload' @('+r_time_of_day',11,'+r_material_labels',1,'-shotat',85,
    '-runat',90,'r_overrides 0','-shotat',106,'-runat',111,'r_overrides 1','-shotat',126,
    '-runat',130,'overrides','-shotat',149,'-runat',153,'mission 1','-frames',260)
$close=@('-freecam','-campos','5999.65,-13638.1,42582.62','-yaw','-2.6','-pitch','-.21')
$probe=@('-shotat',85,'-runat',87,'r_material_labels 2','-shotat',95,'-runat',97,'r_material_labels 0',
         '-runat',99,'r_debug_view normal','-shotat',104,'-runat',107,'r_debug_view metallic',
         '-shotat',111,'-runat',114,'r_debug_view probes','-shotat',118,'-runat',120,'r_debug_view ssr','-frames',125)
Invoke-MaterialCapture 'wall' ($close+$probe+@('+r_time_of_day',11))
Invoke-MaterialCapture 'tower' ($probe+@('-freecam','-campos','6001.5,-13640,42584.4','-yaw','2.62','-pitch','.39','+r_time_of_day',11))
Invoke-MaterialCapture 'dusk' ($close+$passes+@('+r_time_of_day',18.5))
Invoke-MaterialCapture 'midnight' ($close+$passes+@('+r_time_of_day',0))
Invoke-MaterialCapture 'rain' ($close+$passes+@('+r_time_of_day',11,'+r_weather_enabled',1,'+r_weather_force',1,'+r_weather_kind','rain','+r_blizzard',0))
Invoke-MaterialCapture 'blizzard' ($close+$passes+@('+r_time_of_day',11,'+r_weather_enabled',1,'+r_weather_force',1,'+r_weather_kind','snow','+r_blizzard',1))

# Poses from the actual placements and MEF triangles, in metres.
$poses=@{
    apron=@('5999.2,-13641,42582.15',-3.1,-.44)
    formed=@('5992,-13640.7,42583.8',-2.86,-.04)
    fascia=@('5992,-13640.7,42587.85',-2.86,.05)
    band=@('5992,-13640.7,42586.35',-2.86,-.475)
    wire=@('6001,-13646.84,42582.9',-2.91,0)
    boards=@('6020.24,-13661,42597.5',3.14,.91)
    steel=@('6016.61,-13658.95,42583.43',3.14,.04)
}
foreach($key in $poses.Keys) {
    $pose=$poses[$key]
    Invoke-MaterialCapture $key ($probe+@('-freecam','-campos',$pose[0],'-yaw',$pose[1],'-pitch',$pose[2],'+r_time_of_day',11))
}
