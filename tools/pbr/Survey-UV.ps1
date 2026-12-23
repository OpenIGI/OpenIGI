# Actual mission model draws. Geometry only, never decode art from the model archives.
param([switch]$ModelsOnly,[switch]$FindAlternates,[switch]$FocusMeshes)
$tag=if($ModelsOnly){'model'}else{'world'}
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$bin="$root/tools/OpenIGI.Tools.ResExtract/bin/Release/net10.0"
Add-Type -Path "$bin/OpenIGI.Core.dll","$bin/OpenIGI.Formats.dll"
Add-Type -IgnoreWarnings -WarningAction SilentlyContinue -ReferencedAssemblies "$bin/OpenIGI.Core.dll","$bin/OpenIGI.Formats.dll","System.Collections" -TypeDefinition @'
using OpenIGI.Formats.World;
using System.Collections.Generic;
public static class SurveyGeometry {
    public static byte[] Triangles(MefModel model, int slot) {
        var buffer = new List<byte>();
        foreach(var draw in model.DrawRecords) {
            if(draw.MaterialSlot != slot) continue;
            foreach(var index in draw.Indices.Span) {
                var v=model.Vertices[draw.ToVertexIndex(index)];
                foreach(float f in new float[]{v.Position.X/4096, v.Position.Y/4096, v.Position.Z/4096, v.DiffuseU, v.DiffuseV})
                    buffer.AddRange(System.BitConverter.GetBytes(f));
            }
        }
        return buffer.ToArray();
    }
}
'@
function Read-MissionBuffer([string]$path) { return [ReadOnlyMemory[byte]]::new([IO.File]::ReadAllBytes($path)) }
$folder="$root/artifacts/pbr-audit/geometry"
New-Item -ItemType Directory -Force $folder |Out-Null
$rows=Import-Csv "$PSScriptRoot/$tag-slots.csv"
if($FindAlternates -or $FocusMeshes){
    $rows=Import-Csv "$PSScriptRoot/targeted-review.csv"
    if($FocusMeshes){
        $rows=@(Import-Csv "$PSScriptRoot/focus-queue.csv") + @(Import-Csv "$PSScriptRoot/alternate-slots.csv")
        $rows=$rows|Sort-Object Mission,Model -Unique
    }
    else{$rows=$rows|Where-Object Context -eq 'Collapsed UVs'}
    $alternates=[System.Collections.Generic.List[object]]::new()
}
$shared="$env:IGI_GAME_PATH/missions/location0/common"
$sharedModels=[OpenIGI.Formats.Ilff.IresArchive]::Read((Read-MissionBuffer "$shared/models/location0.res"))
$sharedMtp=[OpenIGI.Formats.World.MtpPack]::Read((Read-MissionBuffer "$shared/location0.mtp"))
$sharedInstances=@{}
foreach($inst in $sharedMtp.Instances){$sharedInstances[$inst.Name]=$inst}
foreach($group in ($rows|Group-Object Mission)){
    $m=$group.Name
    $level="$env:IGI_GAME_PATH/missions/location0/level$m"
    $models=[OpenIGI.Formats.Ilff.IresArchive]::Read((Read-MissionBuffer "$level/models/level$m.res"))
    $mtp=[OpenIGI.Formats.World.MtpPack]::Read((Read-MissionBuffer "$level/level$m.mtp"))
    $instances=@{}
    foreach($inst in $mtp.Instances){$instances[$inst.Name]=$inst}
    $loaded=@{}
    if($FindAlternates -or $FocusMeshes){
        foreach($r in $group.Group){
            foreach($pair in @(@($mtp,$models,'level'),@($sharedMtp,$sharedModels,'shared'))){
                $pack,$source,$origin=$pair
                foreach($inst in $pack.Instances){
                    if($FocusMeshes -and $inst.Name -ne $r.Model){continue}
                    $id=$pack.ModelNames[$inst.Model.Index]
                    $cacheKey="$origin-$id"
                    if(!$loaded.ContainsKey($cacheKey)){
                        $body=$source.FindBody("$id.mef")
                        if(!$body){continue}
                        $loaded[$cacheKey]=[OpenIGI.Formats.World.MefModel]::Read($body.Data)
                    }
                    $model=$loaded[$cacheKey]
                    foreach($slot in ($model.DrawRecords | Select-Object -ExpandProperty MaterialSlot -Unique)){
                        $name=$null
                        if(!$pack.TryGetTextureName($inst,$slot,[ref]$name) -or (!$FocusMeshes -and $name -ne $r.Key)){continue}
                        $tri=[SurveyGeometry]::Triangles($model,$slot)
                        if(!$tri.Length){continue}
                        $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($tri))
                        [IO.File]::WriteAllBytes("$folder/$hash.bin",$tri)
                        $alternates.Add([pscustomobject]@{Mission=$m;Key=$name;Origin=$origin;Model=$inst.Name;Slot=$slot;Geometry=$hash})
                    }
                }
            }
        }
        continue
    }
    foreach($r in $group.Group){
        $r|Add-Member -NotePropertyName Geometry -NotePropertyValue ''
        $inst=$instances[$r.Model]
        $name=$null
        $pack=$mtp
        $source=$models
        if(!$inst -or !$mtp.TryGetTextureName($inst,[int]$r.Slot,[ref]$name) -or $name -ne $r.Key){
            $inst=$sharedInstances[$r.Model]
            if(!$inst -or !$sharedMtp.TryGetTextureName($inst,[int]$r.Slot,[ref]$name) -or $name -ne $r.Key){continue}
            $pack=$sharedMtp
            $source=$sharedModels
        }
        $id=$pack.ModelNames[$inst.Model.Index]
        $cacheKey=if($pack -eq $mtp){"level-$id"}else{"shared-$id"}
        if(!$loaded.ContainsKey($cacheKey)){
            $body=$source.FindBody("$id.mef")
            if(!$body){continue}
            $loaded[$cacheKey]=[OpenIGI.Formats.World.MefModel]::Read($body.Data)
        }
        $tri=[SurveyGeometry]::Triangles($loaded[$cacheKey],[int]$r.Slot)
        if(!$tri.Length){continue}
        $r.Geometry=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($tri))
        [IO.File]::WriteAllBytes("$folder/$($r.Geometry).bin",$tri)
    }
    "M$m $(@($group.Group|Where-Object Geometry).Count) / $($group.Count)"
}
if($FocusMeshes){$alternates|Export-Csv "$PSScriptRoot/focus-meshes.csv"}
elseif($FindAlternates){$alternates|Export-Csv "$PSScriptRoot/alternate-slots.csv"}
else{$rows|Export-Csv "$PSScriptRoot/$tag-geometry.csv"}
