param([Parameter(Mandatory)][string]$Stage,[Parameter(Mandatory)][string]$Run)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=New-Item -ItemType Directory "artifacts/pbr-$Run"
if(Test-Path "$Stage/hd/Assets/Pbr"){throw 'Expected isolated HD control'}
foreach($mode in 'hd','live'){
    $exe=if($mode -eq 'hd'){"$Stage/hd/OpenIGI.Desktop.dll"}else{'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'}
    $path=Join-Path $dir $mode
    $shots=@()
    $tick=85
    foreach($view in 'office','desk'){
        if($view -eq 'desk'){
            $shots+=@('-runat',$tick,'r_debug_view none','-runat',($tick+1),'camgoto 5989.2 -13661.18 42583.16 3.13 -0.39')
            $tick+=40
        }
        $shots+=@('-shotat',$tick)
        foreach($pass in 'lighting','lamplight','ssgi','probes','ssr'){
            $shots+=@('-runat',($tick+2),"r_debug_view $pass",'-shotat',($tick+8))
            $tick+=8
        }
        $tick+=3
    }
    dotnet $exe -title igi1 -mission 1 -lockstep -skipcutscene -freecam -campos '5992.36,-13657.91,42583.4' -yaw -2.3545 -pitch -0.1361 -size 1152x648 -novsync -nostreamline -screenshot "$path.bmp" +gfx_preset high +r_overrides 1 +con_log_verbosity verbose +r_time_of_day 22 @shots -frames $tick *> "$path.log"
    if($LASTEXITCODE -or (Select-String "$path.log" -Pattern 'Skipping authored|Unknown command|Invalid value' -Quiet)){throw "Failed capture $mode"}
    if(@(Get-ChildItem $dir -Filter "$mode.f*.bmp").Count -ne 12){throw "Missing views in $mode"}
    if(!(Select-String "$path.log" -Pattern 'Traced reflections: on' -Quiet)){throw "No reflection trace $mode"}
    "$mode complete"
}
