param([Parameter(Mandatory)][string]$Stage,[int[]]$Missions=(1..14))
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=New-Item -ItemType Directory "$Stage/vanilla"
if((Test-Path "$Stage/hd/Assets/Pbr") -or !(Test-Path "$Stage/live/Assets/Pbr")){throw 'Capture staging mismatch'}
$records=foreach($m in $Missions){
    $hashes=foreach($pass in 'hd','live'){
        $prefix=Join-Path $dir "M$m-$pass"
        dotnet "$Stage/$pass/OpenIGI.Desktop.dll" -title igi1 -mission $m -lockstep -skipcutscene -size 1152x648 -novsync -nostreamline -screenshot "$prefix.bmp" +gfx_preset vanilla +r_overrides 1 +con_log_verbosity verbose +r_time_of_day 11 -shotat 85 -frames 88 *> "$prefix.log"
        if($LASTEXITCODE -or !(Test-Path "$prefix.f000085.bmp")){throw "Failed capture $prefix"}
        if(Select-String "$prefix.log" -Pattern 'Authored (model )?surface ' -Quiet){throw "Unexpected authored upload in Vanilla M$m"}
        (Get-FileHash "$prefix.f000085.bmp").Hash
    }
    Write-Host "Vanilla M$m identical $($hashes[0] -eq $hashes[1])"
    [pscustomobject]@{Mission=$m;Control=$hashes[0];Installed=$hashes[1];Identical=$hashes[0] -eq $hashes[1]}
}
$records |Export-Csv "$PSScriptRoot/vanilla.csv"
