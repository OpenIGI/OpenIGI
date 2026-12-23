param([Parameter(Mandatory)][string]$Stage,[Parameter(Mandatory)][string]$Run,[int[]]$Missions=(1..14))
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=New-Item -ItemType Directory "artifacts/pbr-$Run"
$tmp=New-Item -ItemType Directory "$Stage/$Run"
if((Test-Path "$Stage/hd/Assets/Pbr") -or !(Test-Path "$Stage/live/Assets/Pbr")){throw 'Capture staging mismatch'}
foreach($m in $Missions){
    foreach($pass in 'live','hd'){
        $prefix=Join-Path $tmp "M$m-$pass"
        $local=Join-Path $dir "M$m-$pass"
        $inspection=if($pass -eq 'live'){2}else{0}
        dotnet "$Stage/$pass/OpenIGI.Desktop.dll" -title igi1 -mission $m -lockstep -skipcutscene -size 1152x648 -novsync -nostreamline -screenshot "$prefix.bmp" +gfx_preset high +r_overrides 1 +con_log_verbosity verbose +r_time_of_day 11 +r_model_inspection $inspection -runat 84 campos -shotat 85 -runat 86 "r_material_labels 1" -shotat 87 -runat 89 "r_material_labels 0" -runat 92 "r_debug_view roughness" -shotat 95 -runat 96 "r_debug_view normal" -frames 101 *> "$prefix.log"
        if($LASTEXITCODE -or !(Test-Path "$prefix.bmp")){throw "Failed capture $prefix"}
        $bound=@(Select-String "$prefix.log" -Pattern 'Authored surface ').Count
        $mesh=@(Select-String "$prefix.log" -Pattern 'World: HDMesh ').Count
        if($pass -eq 'hd' -and $bound){throw 'Map leak'}
        if($pass -eq 'live' -and !$mesh){throw "No geometry $prefix"}
        "M$m $pass $bound authored, $mesh submitted subsets"
        foreach($shot in 'f000085','f000087','f000095'){
            magick "$prefix.$shot.bmp" -quality 97 "$local.$shot.webp"
        }
        magick "$prefix.bmp" -quality 97 "$local.normal.webp"
        Select-String "$prefix.log" -Pattern 'HDLens|campos|Authored |Skipping authored' |ForEach-Object Line |Set-Content "$local.log"
    }
}
