# Run after Verify-HD and Progress. One line per reviewed binding, including shared variants.
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$bin="$root/tools/OpenIGI.Tools.ResExtract/bin/Release/net10.0"
Add-Type -Path "$bin/OpenIGI.Core.dll"
Add-Type -IgnoreWarnings -WarningAction SilentlyContinue -ReferencedAssemblies "$bin/OpenIGI.Core.dll" -TypeDefinition @'
using OpenIGI.Core.Graphics;
using System;
public static class FinishRange {
    public static double[] Verify(string source, string baseMap, string normalMap, string ormMap) {
        var (original,w,h)=PngReader.Read(source);
        var (colour,a,b)=PngReader.Read(baseMap);
        var (normal,c,d)=PngReader.Read(normalMap);
        var (orm,e,f)=PngReader.Read(ormMap);
        if(w!=a||w!=c||w!=e||h!=b||h!=d||h!=f) throw new Exception("Map size mismatch for "+source);
        int rmin=255,rmax=0,mmin=255,mmax=0,amin=255;
        double total=0;
        for(int i=0;i<original.Length;i++){
            if(original[i].A!=colour[i].A) throw new Exception("Alpha changed in "+baseMap+" at pixel "+i);
            var n=normal[i];
            double x=n.R/127.5-1,y=n.G/127.5-1,z=n.B/127.5-1;
            if(z<0||Math.Abs(x*x+y*y+z*z-1)>.015) throw new Exception("Invalid tangent normal in "+normalMap);
            var p=orm[i];
            rmin=Math.Min(rmin,p.G);rmax=Math.Max(rmax,p.G);total+=p.G;
            mmin=Math.Min(mmin,p.B);mmax=Math.Max(mmax,p.B);amin=Math.Min(amin,p.R);
        }
        return new double[]{rmin/255d,total/(255d*w*h),rmax/255d,mmin/255d,mmax/255d,amin/255d};
    }
}
'@
$rows=Import-Csv "$PSScriptRoot/progress.csv" | Where-Object Manifest
$catalog=Import-Csv "$PSScriptRoot/igi1-hd.csv"
$ref=@{}
foreach($row in $catalog){$ref["$($row.Key):$($row.Hash)"]=$row}
$inspected=@{}
$controls=@{}
Import-Csv "$PSScriptRoot/world-evidence.csv" | ForEach-Object {$controls["$($_.Mission):$($_.Key)"]="artifacts/$($_.BeforeID)"}
foreach($kind in 'world','model'){
    if(Test-Path "$PSScriptRoot/$kind-geometry.csv"){
        Import-Csv "$PSScriptRoot/$kind-geometry.csv"|ForEach-Object {$inspected["$($_.Key):$($_.Png):$($_.Mission)"]=$_}
    }
}
$props=Import-Csv "$PSScriptRoot/office-props.csv"
$bindings=foreach($r in $rows){
    $sets=Get-Content "$root/$($r.Manifest)" -Raw|ConvertFrom-Json
    $i=0
    foreach($m in ($r.ReviewedMissions -split ' ')){
        $binding=$inspected["$($r.Key):$($r.Png):$m"]
        $v=if($binding){$sets|Where-Object {$_.Archive -eq $binding.Archive -and $_.Entry -eq $binding.Entry -and $_.Png -eq $r.Png}}else{$sets|Where-Object {$_.Archive -like "*/level$m/*" -and $_.Png -eq $r.Png}}
        $path=(Split-Path $r.Manifest -Parent).Replace('\','/')+'/'+$v.Source
        if($v.Revision){$path+="/v$([int]$v.Revision)"}
        $meta=$ref["$($r.Key):$($r.Png)"]
        $source="artifacts/material-audit/$($r.AuditImage)"
        $limits=[FinishRange]::Verify("$root/$source","$root/$path/Base.png","$root/$path/Normal.png","$root/$path/ORM.png")|ForEach-Object {[Math]::Round($_,3)}
        $extra=$r.Key -in '207_01_1','316_04_1','409_18_1','409_19_1','426_01_1','463_06_1','456_01_1','458_05_1'
        $cliff=$r.Key -in 'M6.16','M6.17'
        $stock=$r.Key -in '605_01_1_argb8888','605_02_1','605_08_1'
        $shed=$r.Key -in '412_01_1','429_09_1','301_03_1','300_02_1','413_01_1'
        $terrain=$r.Key -like 'M*.*'
        $maskKey=$r.Key
        $yard=$r.Key -in '302_03_1_argb8888','408_01_1','600_28_1','621_04_1','409_02_1','300_06_1','311_02_1','359_01_1','600_06_1','600_24_1','600_25_1','600_31_1','405_02_1','405_03_1','319_01_1','401_02_1','401_23_1_argb8888','608_02_1'
        $study=if($cliff){'6-cliffs'}elseif($extra){"$m-fixtures"}elseif($yard){"$m-yard"}else{"$m"}
        $revision=if($yard){4}elseif($m -eq 1){3}elseif($m -in 7,11,12,13){5}else{4}
        $before=if($cliff){'yard01'}elseif($extra){'interior01'}elseif($m -in 1,2,8){'before01'}else{'base02'}
        $after=if($cliff){'cliff01'}elseif($m -in 2,8){'hauler01'}elseif($m -in 7,11,13){'foliage02'}elseif($m -in 12,14){'fixtures01'}else{'yard01'}
        $start="artifacts/pbr-m$m-$before"
        $end=if($m -eq 1){'artifacts/pbr-m1-03/sun'}else{"artifacts/pbr-m$m-$after"}
        if($yard){
            $start=if($m -eq 1){'artifacts/pbr-m1-03/sun'}elseif($m -in 2,8){"artifacts/pbr-m$m-hauler01"}elseif($m -eq 6){'artifacts/pbr-m6-cliff01'}else{"artifacts/pbr-m$m-yard01"}
            $end="artifacts/pbr-m$m-extra01"
        }
        if($stock){
            $study='10-stock'
            $start='artifacts/pbr-m10-ground01'
            $end='artifacts/pbr-m10-stock01'
        }
        if($shed){
            $study="$m-sheds"
            $start="artifacts/pbr-m$m-ground01"
            $end="artifacts/pbr-m$m-extension01"
        }
        if($terrain){
            $maskKey=$v.Study
            $study=switch($maskKey){
                {$_ -in 'M6.16','M6.17'} {'6-cliffs';break}
                {$_ -in 'M7.0','M7.1','M7.8','M7.9','M8.11'} {'7-ground';break}
                {$_ -in 'M3.7','M3.8','M3.9','M3.10','M1.14','M1.15'} {'1-ground';break}
                default {'3-ground'}
            }
            $revision=6
            if(!$cliff){
                $start=if($m -in 1,2,6,8,10){"artifacts/pbr-m$m-extra01"}elseif($m -in 7,11,13){"artifacts/pbr-m$m-foliage02"}else{"artifacts/pbr-m$m-yard01"}
                $end="artifacts/pbr-m$m-ground01"
            }
            if($r.Key -in 'M3.17','M4.13','M5.14','M5.17','M8.0','M10.17'){
                $start="artifacts/pbr-m$m-ground01"
                $end="artifacts/pbr-m$m-extension01"
            }
        }
        if($r.Key -eq '600_30_1_argb8888'){
            $start='artifacts/pbr-m2-ground01'
            $end='artifacts/pbr-m2-glass02'
        }
        if($r.Key -eq 'M4.15'){
            $start='artifacts/pbr-m4-gravel-before01'
            $end='artifacts/pbr-m4-gravel-after01'
        }
        $id='artifacts/'+($r.Ids -split ' ')[$i++]
        $albedo='.bmp'
        if($m -eq 1 -and $v.Revision -eq 2){
            $maskKey="M1-v2/$maskKey"
            $revision=8
            $albedo='.f000107.bmp'
            $camera=[IO.Path]::GetFileNameWithoutExtension($id).Split('.')[0]
            if($id -like 'artifacts/pbr-fixtures-pbr*'){
                $prop=$props|Where-Object Key -eq $r.Key
                $study="1-office-props$($prop.Group)-v2"
                $revision=13
            }elseif($camera -in 'office','desk','tubes','shade'){
                $study='1-office-v2'
                $revision=10
                $start=switch($camera){
                    office {'artifacts/pbr-office-hd01'}
                    desk {'artifacts/pbr-office-deskhd01'}
                    default {"artifacts/pbr-desk-lamp-hd/$camera"}
                }
                $end="artifacts/pbr-card-review01/$camera"
            }else{
                $study=if($terrain){'1-ground-v2'}elseif($yard){'1-yard-v2'}else{'1-v2'}
                $start=if($camera -eq 'barbs'){'artifacts/pbr-m1-barbB/barbs'}else{"artifacts/pbr-m1-dryA/$camera"}
                $end="artifacts/pbr-m1-dryB/$camera"
                if($camera -in 'apron','grit','gravel'){$end="artifacts/pbr-m1-dryC/$camera"}
                if($study -eq '1-v2'){$revision=9}
            }
        }
        if($terrain -and $id -like 'artifacts/pbr-atlas-live*'){
            $group=if($m -in 1,7,8){'01'}else{'02'}
            $start="artifacts/pbr-atlas-hd$group/M$m"
            $end="artifacts/pbr-atlas-live01/M$m"
            $albedo='.f000107.bmp'
            if($maskKey -in 'M1.0','M1.1','M1.2'){$study='1-atlas';$revision=12}
            if($maskKey -in 'M7.2','M7.3','M7.4','M7.5','M7.6','M7.7'){$study='7-atlas';$revision=12}
            if($maskKey -in 'M7.10','M7.11','M8.10'){$study='8-atlas';$revision=12}
        }
        $item=[pscustomobject]@{
            Mission=[int]$m;Key=$r.Key;Name=if($r.Key -eq '311_01_1'){'Perimeter masonry'}elseif($r.Key -eq '200_04_1'){'Pressed tread plate'}elseif($r.Key -eq '408_01_1'){'Defensive revetment'}elseif($r.Key -eq '205_01_1'){'Laminate desktop'}elseif($r.Key -eq '409_11_1'){'Oiled oak parquet'}elseif($r.Key -eq '409_19_1' -and $m -eq 1){'Two-tone office wall'}else{$r.Name}
            Stage=$r.Stage;Archive=$v.Archive;Entry=$v.Entry;Fingerprint=$v.Source;Png=$v.Png;Size="$($v.Width)x$($v.Height)"
            Model=$v.Model;Slot=$v.Slot;Source=$source;Blend="tools/pbr/M$study.blend";Preview="artifacts/pbr-m$study-studio-v$revision.png"
            Base="$path/Base.png";Normal="$path/Normal.png";ORM="$path/ORM.png";Mask="tools/pbr/masks/$maskKey.png"
            RoughMin=$limits[0];RoughMean=$limits[1];RoughMax=$limits[2];MetalMin=$limits[3];MetalMax=$limits[4];AOMin=$limits[5]
            EmissionBounds=$v.EmissionBounds -join ' ';Before="$start.f000085.bmp";After="$end.f000085.bmp"
            BeforeGrid="$start.f000095.bmp";AfterGrid="$end.f000095.bmp";Target=$id
            RoughBefore="$start.f000101.bmp";RoughAfter="$end.f000101.bmp";AlbedoBefore="$start$albedo";AlbedoAfter="$end$albedo"
            AuditIDs=$meta.Screens;Notes=$r.Notes;StudyId=$v.StudyId;Finish=$v.Finish
        }
        if($v.StudyId){
            $label='W{0:D2}' -f [int][Math]::Ceiling($v.StudyId/18)
            $item.Name=$r.Name
            $item.Blend="tools/pbr/$label.blend"
            $item.Preview="artifacts/pbr-$label-PBR.png"
            $item.Mask="tools/pbr/masks/world/$($v.StudyId)/$($r.Key).png"
            if($v.Revision -eq 3 -and $v.StudyId -in 106,202,435){
                $item.Blend='tools/pbr/Reflectors-v3.blend'
                $item.Preview='artifacts/pbr-Reflectors-v3-PBR.png'
                $item.Mask="tools/pbr/masks/world/$($v.StudyId)/v3/$($r.Key).png"
                $item.Name=$v.Finish
            }
            $item.AfterGrid=$id
            $item.BeforeGrid=if($id -match '-(housing|reflector)01/'){$controls["${m}:$($r.Key)"]}else{$id.Replace('-live01/','-control01/')}
            $grid=[int]($id.Split('.')[-2].Substring(1))
            $beforeGrid=[int]($item.BeforeGrid.Split('.')[-2].Substring(1))
            foreach($pair in @(@('Before','After',-3),@('RoughBefore','RoughAfter',4),@('AlbedoBefore','AlbedoAfter',7))){
                $frame='f{0:D6}.webp' -f ($grid+$pair[2])
                $item.($pair[0])=$item.BeforeGrid -replace 'f\d+\.webp$',('f{0:D6}.webp' -f ($beforeGrid+$pair[2]))
                $item.($pair[1])=$item.AfterGrid -replace 'f\d+\.webp$',$frame
            }
        }
        if($m -eq 1 -and $r.Key -eq '216_02_1'){$item.Name='Graphite desk lamp shade'}
        if($m -eq 1 -and $r.Key -eq '216_03_1'){$item.Name='Desk lamp tubes'}
        if($id -like 'artifacts/pbr-fixtures-pbr*'){
            $item.Name=$prop.Name
            $item.AfterGrid=$id
            $item.BeforeGrid=$id.Replace('-pbr01/','-hd01/')
            $grid=[int]($id.Split('.')[-2].Substring(1))
            foreach($pair in @(@('Before','After',-3),@('RoughBefore','RoughAfter',4),@('AlbedoBefore','AlbedoAfter',7))){
                $frame='f{0:D6}.bmp' -f ($grid+$pair[2])
                $item.($pair[0])=$item.BeforeGrid -replace 'f\d+\.bmp$',$frame
                $item.($pair[1])=$item.AfterGrid -replace 'f\d+\.bmp$',$frame
            }
        }
        foreach($k in 'Source','Blend','Preview','Base','Normal','ORM','Mask','Before','After','BeforeGrid','AfterGrid','Target','RoughBefore','RoughAfter','AlbedoBefore','AlbedoAfter'){
            if(!(Test-Path -LiteralPath "$root/$($item.$k)")){throw "Missing $k $($item.$k)"}
        }
        $item
    }
}
$bindings|Sort-Object Mission,Key|Export-Csv "$PSScriptRoot/bindings.csv"
$json=$bindings|Sort-Object Mission,Key|ConvertTo-Json -Depth 4 -Compress -EscapeHandling EscapeHtml
$template=Get-Content "$PSScriptRoot/report.template.html" -Raw
$template.Replace('/*BINDINGS*/[]',$json) | Set-Content "$PSScriptRoot/report.html" -Encoding utf8
"Checked $($bindings.Count) bindings. Map dimensions, base alpha, normal length, separate ORM and evidence files verified."
