# Read only geometry and slot names from mission packs. Art comes from the registered HD overrides.
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../..").Path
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
$folder="$root/artifacts/vehicle-live/mesh"
New-Item -ItemType Directory -Force $folder |Out-Null
$rows=[System.Collections.Generic.List[object]]::new()
foreach($m in 1..14){
    $level="$env:IGI_GAME_PATH/missions/location0/level$m"
    $models=[OpenIGI.Formats.Ilff.IresArchive]::Read((Read-MissionBuffer "$level/models/level$m.res"))
    $mtp=[OpenIGI.Formats.World.MtpPack]::Read((Read-MissionBuffer "$level/level$m.mtp"))
    $loaded=@{}
    foreach($inst in $mtp.Instances){
        if($inst.Name -notmatch '^(600|601|602|603|604|610|611|614|615|616|617|618|621|622|623|7\d\d)_'){continue}
        $id=$mtp.ModelNames[$inst.Model.Index]
        if(!$loaded.ContainsKey($id)){
            $body=$models.FindBody("$id.mef")
            if(!$body){throw "$m $id"}
            $loaded[$id]=[OpenIGI.Formats.World.MefModel]::Read($body.Data)
        }
        $model=$loaded[$id]
        foreach($slot in ($model.DrawRecords|Select-Object -ExpandProperty MaterialSlot -Unique)){
            $name=$null
            $bound=$mtp.TryGetTextureName($inst,$slot,[ref]$name)
            $tri=[SurveyGeometry]::Triangles($model,$slot)
            if(!$tri.Length){continue}
            $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($tri))
            [IO.File]::WriteAllBytes("$folder/$hash.bin",$tri)
            $rows.Add([pscustomobject]@{Mission=$m;Model=$inst.Name;Slot=$slot;Key=$name;Bound=$bound;Geometry=$hash})
        }
    }
}
$rows|Export-Csv "$PSScriptRoot/slots.csv" -NoTypeInformation
$rows.Count
