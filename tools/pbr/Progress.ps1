# Join the source check with explicit review evidence. New map files alone never imply approval.
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$all=Import-Csv "$PSScriptRoot/igi1-hd.csv"
$live=@{}
Import-Csv "$root/artifacts/pbr-audit/current.csv" | ForEach-Object {$live["$($_.Key):$($_.Png)"]=$_}
$review=@{}
$inspected=@{}
$active=@{}
$fx=@{}
$focus=@{}
if(Test-Path "$PSScriptRoot/focus-review.csv"){
    Import-Csv "$PSScriptRoot/focus-review.csv" | ForEach-Object {
        $identity="$($_.Key):$($_.Png)"
        if($_.Status -eq 'Pack preview' -and (Test-Path "$PSScriptRoot/cell-review.csv")){
            $focus[$identity]+=@("M$($_.Mission) isolated MEF slot (see cell-review.csv, no placement confirmed)")
        }else{
            $focus[$identity]+=@("M$($_.Mission) $($_.Status) ($($_.Angles) matched views)")
        }
    }
}
if(Test-Path "$PSScriptRoot/model-bindings.csv"){
    Import-Csv "$PSScriptRoot/model-bindings.csv" | Where-Object Action -eq 'effects' | ForEach-Object {$fx["$($_.Key):$($_.Png)"]=$true}
}
foreach($kind in 'world','model'){
    if(Test-Path "$PSScriptRoot/$kind-geometry.csv"){
        Import-Csv "$PSScriptRoot/$kind-geometry.csv"|ForEach-Object {
            $inspected["$($_.Key):$($_.Png):$($_.Mission)"]=$_
            $active["$($_.Key):$($_.Png)"]=$true
        }
    }
}
Import-Csv "$PSScriptRoot/review.csv" | ForEach-Object {$review["$($_.Key):$($_.Png)"]=$_}
$progress=foreach($row in $all){
    $id="$($row.Key):$($row.Hash)"
    $s=$live[$id]
    $r=$review[$id]
    $state=switch ($row.Check){
        'Special pass' {'special pass review'}
        'Terrain atlas' {if($row.Packs -eq '14'){'inactive atlas - no live terrain'}else{'terrain pending'}}
        'Resolve variant' {'pack and UV review'}
        default {if($row.Evidence -eq 'HD inference'){'targeted capture needed'}else{'pending'}}
    }
    if(!$active[$id] -and !$r -and $row.Archive -eq 'common.res' -and $row.Check -ne 'Special pass'){$state='common.res - no live model slot'}
    if($fx[$id]){$state='special pass review'}
    if($r){$state=$r.Stage}
    if(!$s -or $s.State -ne 'verified'){$state='source mismatch'}
    $path=''
    if($r){
        $terrain=$row.Check -eq 'Terrain atlas'
        $path=if($terrain){'apps/OpenIGI.Composition/Assets/Pbr/Terrain'}else{"apps/OpenIGI.Composition/Assets/Pbr/$($row.Key)"}
        $variants=Get-Content "$root/$path/variants.json" -Raw | ConvertFrom-Json
        foreach($mission in ($r.Missions -split ' ')){
            $archive=if($terrain){"missions/location0/level$mission/terrain/terrain.tex"}else{"missions/location0/level$mission/textures/level$mission.res"}
            $binding=$inspected["${id}:$mission"]
            $entry=$s.Entry
            if($binding){$archive=$binding.Archive;$entry=$binding.Entry}
            $set=$variants | Where-Object { $_.Png -eq $row.Hash -and $_.Archive -eq $archive -and $_.Entry -eq $entry }
            if(!$set){throw "No reviewed manifest for $id M$mission"}
            $hash=if($terrain){$s.BGRA}else{$s.Source}
            if($set.Source -ne $hash -or $set.Width -ne $row.Width -or $set.Height -ne $row.Height){throw "Mismatched binding $id M$mission"}
            $folder="$root/$path/$($set.Source)"
            if($set.Revision){$folder+="/v$([int]$set.Revision)"}
            foreach($map in 'Base','Normal','ORM'){
                if((Get-FileHash "$folder/$map.png").Hash -ne $set.$map){throw "Stale $id M$mission $map"}
            }
        }
        foreach($screen in ($r.Ids -split ' ')){if(!(Test-Path "$root/artifacts/$screen")){throw "Missing $screen"}}
    }
    $name=if($r -and $set.Revision -eq 3 -and $set.StudyId -in 106,202,435){$set.Finish}else{$row.Guess}
    [pscustomobject]@{Key=$row.Key;Png=$row.Hash;Name=$name;Stage=$state;HD=$s.State;AuditImage=$row.Image;
        AuditArchive=$s.Archive;Entry=$s.Entry;EntrySHA256=$s.Source;BGRA=$s.BGRA;Packs=$row.Packs;
        CloseUps=($focus[$id] -join ' | ');CloseUpLog=if($focus[$id]){'tools/pbr/focus-review.csv'};
        ReviewedMissions=$r.Missions;Manifest=if($path){"$path/variants.json"};Ids=$r.Ids;Notes=if($state -eq 'inactive atlas - no live terrain'){'TerrainData.IsUsable excludes the level 14 octree. Inspect world meshes instead.'}elseif($state -like 'common.res*'){'No matching live key and fingerprint in either model pass. Keep isolated from mission artwork.'}else{$r.Notes}}
}
$progress | Export-Csv "$PSScriptRoot/progress.csv"
$progress | Group-Object Stage | Select-Object Name,Count
$all | Where-Object {$_.Check -eq 'Special pass' -or $fx["$($_.Key):$($_.Hash)"]} | Select-Object Key,Guess,Hash,Image,Packs,@{n='Review';e={
    switch -Regex ($_.Key) {
        '^100[05678]_|^1013_|^702_1[3456]_' {'Flash, glow or exhaust. Review emissive blending and animation sequence.';break}
        '^1010_|^snow$' {'Particle sprite. Review coverage and alpha at distance.';break}
        '^audio_' {'Editor marker. Keep it out of the lit world pass.';break}
        '^water_|^433_01_' {'Water surface. Check animated normals and reflections in its own pass.';break}
        '^shadow' {'Projected shadow. Inspect multiplicative blending.';break}
        default {'Impact, blood or scorch decal. Check decal projection and underlying surface response.'}
    }
}} | Export-Csv "$PSScriptRoot/special-passes.csv"
