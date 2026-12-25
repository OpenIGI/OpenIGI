# Check the Mission 14 divider room against the original HD finish.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Pack,
    [switch]$WalkView,
    [switch]$Inspect
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$game = Join-Path $root 'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
$opts = @('-title','igi1','-content',(Resolve-Path -LiteralPath $Pack).Path,
    '-mission','14','-skipcutscene','-freecam','+gfx_preset','high',
    '+r_overrides','1','+r_pbr','1','+r_debug_view','none')
if ($WalkView) {
    $opts += @('-campos','5993.5,-13691.5,42517.47','-yaw','-0.721','-pitch','-0.085')
    $name = 'aisle'
} else {
    $opts += @('-campos','6006.65,-13700.18,42520.43','-yaw','-0.77842','-pitch','-0.13614')
    $name = 'room'
}
Push-Location $root
try {
    if ($Inspect) {
        $work = Join-Path $root 'artifacts/room14'
        New-Item -ItemType Directory -Force $work | Out-Null
        $opts += @('-lockstep','-size','1600x900','-novsync','-nostreamline',
            '-screenshot',"$work/$name.bmp",'+con_log_verbosity','verbose','+r_model_inspection','2',
            '-shotat','100','-runat','102','r_material_labels 2','-shotat','106',
            '-runat','108','r_material_labels 0','-runat','110','r_pbr 0','-shotat','195','-frames','198')
        dotnet $game @opts *> "$work/$name.log"
    } else {
        dotnet $game @opts
    }
    if ($LASTEXITCODE) { throw "OpenIGI exited with code $LASTEXITCODE" }
} finally { Pop-Location }
