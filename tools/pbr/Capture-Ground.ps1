param([Parameter(Mandatory)][string]$Stage,[int[]]$Missions=(1..13),[string]$Build='ground')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
foreach($m in $Missions){
    $prefix="$Stage/views01/M$m-$Build"
    if(Test-Path "$prefix.log"){throw "Existing capture $prefix"}
    dotnet "$Stage/$Build/OpenIGI.Desktop.dll" -title igi1 -mission $m -lockstep -skipcutscene -size 1152x648 -novsync -nostreamline -screenshot "$prefix.bmp" +gfx_preset high +r_overrides 1 +con_log_verbosity verbose +r_time_of_day 11 +r_model_inspection 2 -runat 84 campos -shotat 85 -runat 86 "r_material_labels 1" -frames 88 *> "$prefix.log"
    if($LASTEXITCODE -or !(Test-Path "$prefix.bmp")){throw "Failed capture $prefix"}
    $ground=@(Select-String "$prefix.log" -Pattern 'Terrain: HDGround ').Count
    "M$m $ground submitted terrain layers"
    if(!$ground){throw "No terrain in $prefix"}
}
