# Validate each variant against the current HD archive. Never read base-game texture data.
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$bin="$root/tools/OpenIGI.Tools.ResExtract/bin/Release/net10.0"
Add-Type -Path "$bin/OpenIGI.Core.dll","$bin/OpenIGI.Formats.dll"
Add-Type -IgnoreWarnings -WarningAction SilentlyContinue -ReferencedAssemblies "$bin/OpenIGI.Core.dll","$bin/OpenIGI.Formats.dll","System.Security.Cryptography","System.Runtime.InteropServices" -TypeDefinition @'
using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
public static class CompareHD {
    public static string Pixels(TextureImage tile) =>
        Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(tile.GetLevel(0))));
    public static bool Matches(TextureImage tile, string png) {
        var (pixels, width, height)=PngReader.Read(png);
        if (width!=tile.Width || height!=tile.Height) return false;
        var image=tile.GetLevel(0);
        for(int i=0;i<image.Length;i++) if(image[i]!=pixels[i]) return false;
        return true;
    }
    public static TextureImage Read(byte[] data)=>SurfaceAssetReader.Read(data).Diffuse;
}
'@
$hd="$env:IGI_GAME_PATH/overrides"
$catalog=Import-Csv "$PSScriptRoot/igi1-hd.csv"
$packs=@{common='common/textures/common.res';textures='common/textures/textures.res';location0='missions/location0/common/textures/location0.res'}
foreach($i in 1..14){$packs["$i"]="missions/location0/level$i/textures/level$i.res"}
$rows=foreach($group in ($catalog | Group-Object {($_.Image -split '/')[1]})){
    $pack=$group.Name
    $archive=$packs[$pack]
    $terrain=$null
    $stream=$null
    $entries=@{}
    try {
        if(Test-Path "$hd/$archive"){
            $stream=[IO.File]::OpenRead("$hd/$archive")
            foreach($item in [OpenIGI.Formats.Ilff.IresIndex]::Read($stream)){
                if($item.Kind -eq 'Body' -and !$entries.ContainsKey($item.Name)){$entries[$item.Name]=$item}
            }
        }
        $atlas="missions/location0/level$pack/terrain/terrain.tex"
        if($pack -match '^\d+$' -and (Test-Path "$hd/$atlas")){
            $terrain=[OpenIGI.Formats.Textures.TexAtlasFile]::Read([ReadOnlyMemory[byte]]::new([IO.File]::ReadAllBytes("$hd/$atlas")))
        }
        foreach($row in $group.Group){
            $isTile=$row.Image.StartsWith('tiles-hd/')
            $image="$root/artifacts/material-audit/$($row.Image)"
            $entryHash=''
            $pixels=''
            $state='verified'
            try{
                if((Get-FileHash $image).Hash -ne $row.Hash){throw 'Audit PNG changed'}
                if($isTile){
                    if(!$terrain){throw 'Missing terrain'}
                    $tile=$terrain.Tiles[[int]$row.Entry]
                }else{
                    $entry=$entries[$row.Entry]
                    if(!$entry){throw 'Missing entry'}
                    $stream.Position=$entry.Offset
                    $data=[byte[]]::new($entry.Length)
                    $stream.ReadExactly($data)
                    $entryHash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($data))
                    $tile=[CompareHD]::Read($data)
                }
                $pixels=[CompareHD]::Pixels($tile)
                if($isTile -and $pixels -ne $row.Pixels){throw 'Terrain BGRA changed'}
                if($tile.Width -ne $row.Width -or $tile.Height -ne $row.Height -or ![CompareHD]::Matches($tile,$image)){throw 'HD pixels changed'}
            }catch{$state=$_.Exception.Message}
            [pscustomobject]@{Key=$row.Key;Png=$row.Hash;Archive=if($isTile){$atlas}else{$archive};Entry=$row.Entry;Source=$entryHash;BGRA=$pixels;State=$state}
        }
    }finally{if($stream){$stream.Dispose()}}
}
$rows | Export-Csv "$root/artifacts/pbr-audit/current.csv"
$rows | Group-Object State | Sort-Object Count -Descending | Select-Object -First 10 Count,Name
