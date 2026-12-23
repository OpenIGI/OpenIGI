# From the repository root, after building Desktop in Release. Read metadata only.
New-Item -ItemType Directory -Force artifacts/terrain-match | Out-Null
$ErrorActionPreference='Stop'
foreach($asm in 'Core','Formats','Scripting','Engine','Game'){[void][Reflection.Assembly]::LoadFrom("$pwd/apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.$asm.dll")}
$fs=[OpenIGI.Engine.Vfs.VirtualFileSystem]::new()
$fs.RegisterDevice([OpenIGI.Engine.Vfs.LocalFileDevice]::new($env:IGI_GAME_PATH))
$res=[OpenIGI.Engine.Resources.ResourceRegistry]::new($fs)
$loop=[OpenIGI.Engine.Flow.GameLoop]::new([OpenIGI.Engine.Time.ManualTimeSource]::new())
$loader=[OpenIGI.Game.World.TerrainLoader]::new($res,$loop.Natives)
$missions=foreach($m in 1..14){
 $t=$loader.Load("LOCAL:missions/location0/level$m/terrain/terrain")
 if(!$t){[pscustomobject]@{mission=$m;materials=@();grids=@()};continue}
 $materials=foreach($mat in $t.Materials.Values){
  $bands=foreach($exponent in 0..31){
   $b=$mat.Band($exponent)
   [pscustomobject]@{band=$exponent;enabled=$b.Enabled;map0=$b.TileMap0;map1=$b.TileMap1;scale0=$b.Scale0;scale1=$b.Scale1}
  }
  [pscustomobject]@{id=$mat.Id;bands=@($bands)}
 }
 $grids=foreach($grid in $t.TileMaps.Values){
  $indices=foreach($y in 0..7){foreach($x in 0..7){[int]$grid.Tile($x,$y)}}
  [pscustomobject]@{id=$grid.Id;tiles=@($indices)}
 }
 [pscustomobject]@{mission=$m;materials=@($materials);grids=@($grids)}
}
$missions|ConvertTo-Json -Depth 9 -Compress|Set-Content -Encoding utf8 artifacts/terrain-match/routing.json
