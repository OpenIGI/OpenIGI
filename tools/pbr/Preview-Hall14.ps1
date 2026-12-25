# Open the Mission 14 hall with a local preview layer, leaving installed packs untouched.
[CmdletBinding()]
param(
    [ValidateSet('Apron','Entry','Door','Cargo','Tunnel','Grate','Bend','Pipes',
        'Lift','LiftFloor','LiftCab','LiftExit')][string]$View = 'Apron',
    [string]$Pack,
    [switch]$Inspect
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$hall = Join-Path $root 'artifacts/hall14'
$lift = $View -in 'Lift','LiftFloor','LiftCab','LiftExit'
$tunnel = $lift -or $View -in 'Tunnel','Grate','Bend','Pipes'
$tunnelWork = Join-Path $root 'artifacts/tunnel14'
$work = if ($lift) { Join-Path $root 'artifacts/lift14' } elseif ($tunnel) { $tunnelWork } else { $hall }
$game = Join-Path $root 'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
$profile = Join-Path $work 'profile.json'
$preview = Join-Path $work 'preview/files'
if ($Pack) {
    $base = (Resolve-Path -LiteralPath $Pack).Path
    if (!(Test-Path "$preview/openigi/materials/pbr-00.res") -or !(Test-Path "$base/openigi/materials/pbr-00.res")) {
        throw 'Both the BC preview and base HD pack must be present.'
    }
    # The first layer wins the shared manifests. Only the PBR archives belong here.
    $layers = @(
        if ($lift) {
            if (!(Test-Path "$tunnelWork/preview/files/openigi/materials/pbr-00.res")) {
                throw 'The combined lift preview requires the tunnel PBR layer.'
            }
            @{id='lift14';name='Lift';kind='pack';path=$preview;enabled=$true}
        }
        if ($tunnel) {
            if (!(Test-Path "$hall/preview/files/openigi/materials/pbr-00.res")) {
                throw 'The combined preview requires the hall PBR layer.'
            }
            @{id='tunnel14';name='Tunnels';kind='pack';path=(Join-Path $tunnelWork 'preview/files');enabled=$true}
        }
        @{id='hall14';name='Hangar';kind='pack';path=(Join-Path $hall 'preview/files');enabled=$true}
        @{id='hd-textures';name='HD';kind='pack';path=$base;enabled=$true}
    )
    @{schema=1;titles=@{igi1=$layers}} | ConvertTo-Json -Depth 8 | Set-Content -Encoding utf8 $profile
}
if (!(Test-Path $profile)) { throw 'Supply -Pack with the base HD files directory on first use.' }
$views = @{
    Apron = @('6037,-13672,42503.22','2.29','0.20')
    Entry = @('6032.993,-13667.412,42503.202','1.38','-0.045')
    Door  = @('6044,-13683,42505','-0.65','0.18')
    Cargo = @('6050,-13685,42503.22','-1.42','0.12')
    Tunnel = @('6030.60,-13717.34,42502.91','-1.44164','0.05585')
    Grate = @('6024.45,-13716.55,42502.91','-1.44164','-0.60')
    Bend = @('6013.80,-13715.16,42502.91','-1.89','0.15')
    Pipes = @('6017.60,-13715.65,42502.91','1.70','0.26')
    Lift = @('6005.71,-13734.27,42502.99','2.93390','0.01396')
    LiftFloor = @('6006.08,-13736.17,42503.1','2.65','-0.60')
    LiftCab = @('6006.21,-13737.21,42503.02','2.68','0.34')
    LiftExit = @('6006.38,-13738.21,42503.02','-0.25','-0.12')
}
$cam = $views[$View]
$opts = @('-title','igi1','-contentprofile',$profile,'-mission','14','-skipcutscene','-nosave',
    '-freecam','-campos',$cam[0],'-yaw',$cam[1],'-pitch',$cam[2],'+gfx_preset','high',
    '+r_overrides','1','+r_pbr','1','+r_debug_view','none')
Push-Location $root
try {
    if ($Inspect) {
        $opts += @('-lockstep','-size','1440x810','-novsync','-nostreamline',
            '-screenshot',"$work/check-$View.bmp",'+con_log_verbosity','verbose','+r_model_inspection','2',
            '-shotat','175','-runat','180','r_material_labels 2','-shotat','186',
            '-runat','190','r_material_labels 0','-runat','192','r_pbr 0','-shotat','267','-frames','269')
        dotnet $game @opts *> "$work/$View.log"
    } else {
        dotnet $game @opts
    }
    if ($LASTEXITCODE) { throw "OpenIGI exited with code $LASTEXITCODE" }
} finally { Pop-Location }
