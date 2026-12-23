# Run in pwsh after building OpenIGI.Tools.ResExtract in Release.
param([ValidateRange(1,14)][int]$Mission=1,[switch]$Fixtures,[switch]$Yard,[switch]$RollingStock,[switch]$Sheds)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$bin="$root/tools/OpenIGI.Tools.ResExtract/bin/Release/net10.0"
Add-Type -Path "$bin/OpenIGI.Core.dll","$bin/OpenIGI.Formats.dll"
Add-Type -IgnoreWarnings -WarningAction SilentlyContinue -ReferencedAssemblies "$bin/OpenIGI.Core.dll","$bin/OpenIGI.Formats.dll","System.Collections","System.Security.Cryptography" -TypeDefinition @'
using OpenIGI.Formats.World;
using System.Collections.Generic;
public static class SlotGeometry {
    public static void Export(System.ReadOnlyMemory<byte> data, string file) {
        var image=OpenIGI.Formats.Textures.SurfaceAssetReader.Read(data.Span).Diffuse;
        OpenIGI.Core.Graphics.PngWriter.Write(file,image.GetLevel(0),image.Width,image.Height);
    }
    public static List<float[]> Triangles(MefModel model, int slot) {
        var result = new List<float[]>();
        foreach(var draw in model.DrawRecords) {
            if(draw.MaterialSlot != slot) continue;
            foreach(var index in draw.Indices.Span) {
                var v=model.Vertices[draw.ToVertexIndex(index)];
                result.Add(new float[]{v.Position.X/4096, v.Position.Y/4096, v.Position.Z/4096, v.DiffuseU, v.DiffuseV});
            }
        }
        return result;
    }
}
'@
$dir="$root/artifacts/pbr-audit/$Mission"
if($Fixtures){$dir+='-fixtures'}
if($Yard){$dir+='-yard'}
if($RollingStock){$dir+='-stock'}
if($Sheds){$dir+='-sheds'}
$level="missions/location0/level$Mission"
$archive="$level/textures/level$Mission.res"
$hd="$env:IGI_GAME_PATH/overrides/$archive"
New-Item -ItemType Directory -Force $dir | Out-Null
function Read-Buffer([string]$path) { return [ReadOnlyMemory[byte]]::new([IO.File]::ReadAllBytes($path)) }
$textures=[OpenIGI.Formats.Ilff.IresArchive]::Read((Read-Buffer $hd))
# Geometry and slot names only.
$models=[OpenIGI.Formats.Ilff.IresArchive]::Read((Read-Buffer "$env:IGI_GAME_PATH/$level/models/level$Mission.res"))
$mtp=[OpenIGI.Formats.World.MtpPack]::Read((Read-Buffer "$env:IGI_GAME_PATH/$level/level$Mission.mtp"))
$keys=@('402_23_1','400_02_1','409_03_1','409_16_1','404_08_1','401_22_1','302_01_1_argb8888')
if($Mission -eq 2){$keys=@('600_03_1','600_23_1','600_34_1','600_30_1_argb8888')}
if($Mission -eq 8){$keys=@('219_01_1','219_02_1','600_23_1')}
if($Mission -eq 3){$keys=@('401_11_1')}
if($Mission -eq 4){$keys=@('331_01_1','409_09_1')}
if($Mission -eq 5){$keys=@('311_01_1')}
if($Mission -eq 6){$keys=@('319_10_1')}
if($Mission -eq 9){$keys=@('410_02_1')}
if($Mission -eq 10){$keys=@('608_01_1','322_01_1')}
if($Mission -eq 7){$keys=@('713_02_1','713_03_1','713_04_1','328_02_1','328_04_1','902_01_1_argb8888','713_01_1')}
if($Mission -eq 11){$keys=@('902_01_1_argb8888')}
if($Mission -eq 12){$keys=@('463_01_1','463_02_1','236_01_1','200_04_1')}
if($Mission -eq 13){$keys=@('905_01_1_argb8888','487_01_1')}
if($Mission -eq 14){$keys=@('463_04_1','402_22_1','434_01_1','301_01_1','601_18_1','400_02_1')}
if($Fixtures){
    if($Mission -eq 12){$keys=@('207_01_1','316_04_1','409_18_1','409_19_1','426_01_1','463_06_1')}
    elseif($Mission -eq 14){$keys=@('456_01_1','458_05_1')}
    else{throw 'Fixtures are scoped to missions 12 and 14.'}
}
if($Yard){
    $keys=switch($Mission){
        1 {'302_03_1_argb8888'}
        2 {'408_01_1','600_28_1','621_04_1'}
        6 {'409_02_1'}
        8 {'300_06_1','311_02_1','359_01_1','600_06_1','600_24_1','600_25_1','600_31_1'}
        9 {'405_02_1','405_03_1'}
        10 {'319_01_1','401_02_1','401_23_1_argb8888','608_02_1'}
        default {throw 'No extra yard slots for this mission.'}
    }
}
if($RollingStock){
    if($Mission -ne 10){throw 'Use mission 10 for rolling stock.'}
    $keys=@('605_01_1_argb8888','605_02_1','605_08_1')
}
if($Sheds){
    if($Mission -eq 4){$keys=@('412_01_1','429_09_1')}
    elseif($Mission -eq 8){$keys=@('300_02_1','301_03_1','413_01_1')}
    else{throw 'Shed study uses M4 or M8.'}
}
$rows=Import-Csv "$PSScriptRoot/igi1-hd.csv"
$bindings=foreach($key in $keys) {
    $png="$dir/$key.png"
    $entry=$textures.FindBody("$key.tex")
    [SlotGeometry]::Export($entry.Data,$png)
    $hash=(Get-FileHash $png).Hash
    $row=$rows | Where-Object { $_.Key -eq $key -and $_.Hash -eq $hash }
    if (!$row -or $entry.Name -ne "LOCAL:textures/$key.tex") {throw "Stale source $key"}
    $seen=0
    $target=switch ($key) {
        '302_03_1_argb8888' {'303_01_1'}
        '408_01_1' {'408_01_1'}
        '600_28_1' {'600_01_1'}
        '621_04_1' {'621_01_1'}
        '409_02_1' {'409_01_1'}
        '300_06_1' {'300_04_1'}
        '311_02_1' {'413_04_1'}
        '359_01_1' {'359_01_1'}
        {$_ -in '600_06_1','600_24_1','600_25_1','600_31_1'} {'602_01_1';break}
        {$_ -in '405_02_1','405_03_1'} {'405_01_1';break}
        '319_01_1' {'606_01_1'}
        '401_02_1' {'368_01_1'}
        '401_23_1_argb8888' {'606_01_1'}
        '608_02_1' {'608_01_1'}
        '300_02_1' {'300_04_1'}
        '301_03_1' {'301_02_1'}
        '413_01_1' {'413_04_1'}
        '412_01_1' {'412_01_1'}
        '429_09_1' {'429_03_1'}
        {$_ -in '605_01_1_argb8888','605_02_1','605_08_1'} {'608_01_1';break}
        {$_ -in '207_01_1','316_04_1','409_18_1','409_19_1','426_01_1'} {'426_02_1';break}
        '463_06_1' {'463_01_1'}
        {$_ -in '456_01_1','458_05_1'} {'462_05_1';break}
        '404_08_1' {'435_01_1'}
        '401_22_1' {'435_01_1'}
        '302_01_1_argb8888' {'303_01_1'}
        '600_03_1' {'600_01_1'}
        '600_23_1' {if($Mission -eq 2){'600_01_1'}else{'602_01_1'}}
        '600_34_1' {'600_02_1'}
        '600_30_1_argb8888' {'600_01_1'}
        '219_01_1' {'219_01_1'}
        '219_02_1' {'219_01_1'}
        '401_11_1' {'455_01_1'}
        '331_01_1' {'331_01_1'}
        '409_09_1' {'459_01_1'}
        '311_01_1' {'311_01_1'}
        '319_10_1' {'319_04_1'}
        '410_02_1' {'419_01_1'}
        '608_01_1' {'608_01_1'}
        '322_01_1' {'368_01_1'}
        '713_01_1' {'713_01_1'}
        '713_02_1' {'713_01_1'}
        '713_03_1' {'713_01_1'}
        '713_04_1' {'713_01_1'}
        '328_02_1' {'328_01_1'}
        '328_04_1' {'328_01_1'}
        '902_01_1_argb8888' {'900_01_1'}
        '463_01_1' {'463_01_1'}
        '463_02_1' {'463_01_1'}
        '236_01_1' {'236_01_1'}
        '200_04_1' {'426_02_1'}
        '905_01_1_argb8888' {'905_01_1'}
        '487_01_1' {'487_01_1'}
        '463_04_1' {'462_05_1'}
        '402_22_1' {'462_05_1'}
        '434_01_1' {'462_05_1'}
        '301_01_1' {'301_01_1'}
        '601_18_1' {'462_05_1'}
        '400_02_1' {if($Mission -eq 14){'462_05_1'}else{'400_20_1'}}
        default {'400_20_1'}
    }
    foreach($instance in $mtp.Instances) {
        if($instance.Name -ne $target){continue}
        for($slot=0;$slot -lt $instance.SlotCount;$slot++) {
            $name=$null
            if (!$mtp.TryGetTextureName($instance,$slot,[ref]$name) -or $name -ne $key) {continue}
            $model=$mtp.ModelNames[$instance.Model.Index]
            $body=$models.FindBody("$model.mef")
            if (!$body) {continue}
            $mesh=[OpenIGI.Formats.World.MefModel]::Read($body.Data)
            $verts=[SlotGeometry]::Triangles($mesh,$slot)
            if (!$verts.Count) {continue}
            [pscustomobject]@{ Key=$key; Archive=$archive; Entry=$entry.Name; Source=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($entry.Data.ToArray())); Png=$hash; Width=[int]$row.Width; Height=[int]$row.Height; Model=$instance.Name; Slot=$slot; Vertices=$verts }
            $seen++
            break
        }
        if($seen) {break}
    }
    if(!$seen) {throw "No UVs for $key"}
}
ConvertTo-Json -InputObject @($bindings) -Depth 6 -Compress | Set-Content "$dir/slots.json"
$bindings | Select-Object Key,Model,Slot,@{n='Triangles';e={$_.Vertices.Count/3}}
