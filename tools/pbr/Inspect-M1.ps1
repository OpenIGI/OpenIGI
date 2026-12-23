param([Parameter(Mandatory)][string]$Run,[string[]]$Only=@(),[switch]$Weather)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=New-Item -ItemType Directory "artifacts/pbr-$Run"
$exe='apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
$poses=[ordered]@{
    gameplay=@()
    apron=@('5999.2,-13641,42582.15',-3.1,-.44)
    formed=@('5992,-13640.7,42583.8',-2.86,-.04)
    fascia=@('5992,-13640.7,42587.85',-2.86,.05)
    band=@('5992,-13640.7,42586.35',-2.86,-.475)
    boards=@('6020.24,-13661,42597.5',3.14,.91)
    steel=@('6016.61,-13658.95,42583.43',3.14,.04)
    wire=@('6001,-13646.84,42582.9',-2.91,0)
    barbs=@('6001,-13646.84,42584.4',-2.91,.591)
    grit=@('6000.614,-13635.941,42582.97',2.52,-.4)
    gravel=@('6000.614,-13635.941,42582.97',2.91,-.21)
    office=@('5992.36,-13657.91,42583.4',-2.3545,-.1361)
    desk=@('5989.2,-13661.18,42583.16',3.13,-.39)
    tubes=@('5989.8663,-13662.63,42582.91',3.14159,.681)
    shade=@('5989.8663,-13662.63,42583.56',3.14159,-.485)
    vanilla=@()
}
if($Weather){foreach($n in 'dusk','midnight','rain','blizzard'){$poses[$n]=$poses.apron}}
foreach($name in $poses.Keys){
 if($Only -and $name -notin $Only){continue}
 $pose=$poses[$name]
 $opts=@()
 if($pose){$opts+=@('-freecam','-campos',$pose[0],'-yaw',$pose[1],'-pitch',$pose[2])}
 $preset=if($name -eq 'vanilla'){'vanilla'}else{'high'}
 $indoors=$name -in 'office','desk'
 $label=if($pose -and !$indoors){2}else{1}
 $hour=if($indoors -or $name -in 'tubes','shade'){22}else{switch($name){dusk {18.5} midnight {0} default {11}}}
 if($name -eq 'rain'){$opts+=@('+r_weather_enabled',1,'+r_weather_force',1,'+r_weather_kind','rain','+r_blizzard',0)}
 if($name -eq 'blizzard'){$opts+=@('+r_weather_enabled',1,'+r_weather_force',1,'+r_weather_kind','snow','+r_blizzard',1)}
 $base=Join-Path $dir $name
 dotnet $exe -title igi1 -mission 1 -lockstep -skipcutscene -size 1152x648 -novsync -nostreamline -screenshot "$base.bmp" +gfx_preset $preset +r_overrides 1 +con_log_verbosity verbose +r_time_of_day $hour @opts -runat 84 campos -shotat 85 -runat 87 "r_material_labels $label" -shotat 95 -runat 97 "r_material_labels 0" -runat 98 "r_debug_view roughness" -shotat 101 -runat 103 "r_debug_view albedo" -shotat 107 -runat 109 "r_debug_view normal" -shotat 113 -runat 115 "r_debug_view metallic" -frames 120 *> "$base.log"
 if($LASTEXITCODE -or !(Test-Path "$base.bmp")){throw "Failed capture $base"}
 "$name $(@(Select-String "$base.log" -Pattern 'Authored surface ').Count) world maps"
}
