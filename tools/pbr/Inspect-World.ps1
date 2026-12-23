param([Parameter(Mandatory)][string]$Run,[int[]]$Missions=(1..14),[string]$Pages,[switch]$Campaign,[switch]$Models)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=New-Item -ItemType Directory "artifacts/pbr-$Run"
$exe='apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
$eyes=@('','6000,-13636,42648','30794,-9229,42900','5944,-13180,42720','27553,-13330,42905',
    '-5911,-8511,44250','6047,21244,42720','-1774,22254,42740','11224,35537,42870',
    '5581,-12329,42740','2228,37226,42655','28131,-14020,43090','27406,-10304,43910',
    '-927,21773,42740','6033,-13667,42660')
if($Pages){$plan=Import-Csv $Pages}
if($Campaign){
    $plan=Import-Csv "$PSScriptRoot/world-geometry.csv"
    if($Models){$plan=Import-Csv "$PSScriptRoot/model-geometry.csv"}
    $tempFolder=New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ("OpenIGI-"+[guid]::NewGuid()))
    "Uncompressed original frames in $($tempFolder.FullName)"
}
foreach($m in $Missions){
    if($m -notin 1..14){throw "No mission $m"}
    $base=Join-Path $dir "M$m"
    $argsForGame=@()
    if($Models){$argsForGame+=@('+r_model_inspection','1')}
    $start=64
    $selected=if($Pages -or $Campaign){@($plan|Where-Object Mission -eq $m|Select-Object -ExpandProperty Page -Unique)}else{1}
    if($Campaign -and $Pages){
        $selected=@(Import-Csv $Pages | Where-Object Mission -eq $m | Select-Object -ExpandProperty Page -Unique)
    }
    $shot=if($Campaign){Join-Path $tempFolder "M$m"}else{$base}
    if(!$selected){continue}
    foreach($page in $selected){
        if([int]$page -lt 1 -or [int]$page -gt 1024){throw "Invalid page $page"}
        $argsForGame+=@('-runat',$start,"r_world_inspection $page",'-shotat',($start+12),
            '-runat',($start+13),'r_material_labels 1','-shotat',($start+15),
            '-runat',($start+16),'r_material_labels 0','-runat',($start+17),'r_debug_view roughness',
            '-shotat',($start+19),'-runat',($start+20),'r_debug_view albedo','-shotat',($start+22),
            '-runat',($start+23),'r_debug_view normal','-shotat',($start+25),'-runat',($start+26),'r_debug_view 0')
        $start+=28
    }
    dotnet $exe -title igi1 -mission $m -lockstep -skipcutscene -freecam -campos $eyes[$m] -yaw 0 -pitch -1.55 -size 1536x864 -novsync -nostreamline -screenshot "$shot.bmp" +gfx_preset high +r_overrides 1 +con_log_verbosity verbose +r_time_of_day 11 @argsForGame -frames $start *> "$base.log"
    if($LASTEXITCODE -or !(Test-Path "$shot.bmp")){throw "Failed capture $base"}
    $slots=@(Select-String "$base.log" -Pattern 'World: Inspection ').Count
    "M$m $slots HD world keys"
    if(!$slots){throw "No inspection evidence in $base.log"}
    if($Campaign){
        if($slots -ne @($plan|Where-Object Mission -eq $m).Count){throw "World slot count changed on M$m"}
        $files=Get-ChildItem -LiteralPath $tempFolder -Filter "M$m.f*.bmp"
        if($files.Count -ne 5*$selected.Count){throw "Missing frames for M$m"}
        $files | ForEach-Object -Parallel {
            $dest=Join-Path $using:dir.FullName ($_.BaseName+'.webp')
            $number=[int]($_.BaseName.Split('.')[1].Substring(1))
            $quality=if(($number-79)%28 -eq 0){96}else{89}
            magick $_.FullName -define webp:method=2 -quality $quality $dest
            if($LASTEXITCODE){throw "Frame encode error $dest"}
        } -ThrottleLimit 3
    }
}
