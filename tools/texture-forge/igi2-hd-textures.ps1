<#
.SYNOPSIS
    Builds the I.G.I. 2 HD texture pack: extract -> upscale -> pack -> (optionally) publish.

.DESCRIPTION
    The same three tools as the Project I.G.I. pack, pointed at the sequel. Upscale only: no surface maps
    (texture-forge derives them only when given --pbr, and this script never passes it).

    WHICH INSTALLATION. Extract from the GOG release. Every picture the GOG and the 2003 retail installs
    share is pixel-identical (5,589 of 5,589 compared), so the pack's paths and pixels suit both. GOG is
    the superset that matters: it adds the "jungle" multiplayer map's 67 pictures, which retail lacks and
    which simply go unused on a retail install. A retail folder can carry extras that are not the game
    (an editor's demodata, a "demo" map) and would be packed along with everything else.

    Every stage resumes: re-running the script after an interruption continues where it stopped.

.EXAMPLE
    ./tools/texture-forge/igi2-hd-textures.ps1                       # extract, upscale, pack
    ./tools/texture-forge/igi2-hd-textures.ps1 -Stage pack           # repack after hand fixes
    ./tools/texture-forge/igi2-hd-textures.ps1 -Stage publish -Version 1.0.0 -Publish
#>
[CmdletBinding()]
param(
    [ValidateSet('all', 'extract', 'forge', 'pack', 'publish')]
    [string]$Stage = 'all',

    # The GOG release's data root (it has no pc\ folder).
    [string]$Game = 'S:\Games\IGI 2 - Covert Strike-GOG',

    # Holds png\ (extracted), forge\ (upscaled) and overrides\ (the pack). Roughly 10 GB at 4x.
    [string]$Work = 'D:\igi2-hd',

    [ValidateSet(2, 4)]
    [int]$Scale = 4,

    [string]$PackId = 'igi2-hd-textures',
    [string]$Version = '1.0.0',

    # Without this the publish stage is a --dry-run.
    [switch]$Publish
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$png = Join-Path $Work 'png'
$forge = Join-Path $Work 'forge'
$overrides = Join-Path $Work 'overrides'

function Invoke-Step([string]$Name, [scriptblock]$Body) {
    Write-Host "`n== $Name" -ForegroundColor Cyan
    & $Body
    if ($LASTEXITCODE -ne 0) { throw "$Name failed (exit $LASTEXITCODE)." }
}

function Test-Stage([string]$Name) { $Stage -eq 'all' -or $Stage -eq $Name }

if (Test-Stage 'extract') {
    if (-not (Test-Path (Join-Path $Game 'igi2.exe'))) { throw "No igi2.exe in '$Game'." }
    if (-not (Test-Path (Join-Path $Game 'goggame-1207658666.info'))) {
        Write-Warning "'$Game' is not the GOG release; check it carries nothing that is not the game's own."
    }
    Invoke-Step 'build ResExtract' { dotnet build "$repo\tools\OpenIGI.Tools.ResExtract" -c Release -v q -nologo }
    Invoke-Step 'extract every picture' {
        dotnet "$repo\tools\OpenIGI.Tools.ResExtract\bin\Release\net10.0\OpenIGI.Tools.ResExtract.dll" images $Game $png
    }
}

if (Test-Stage 'forge') {
    # `all` without --pbr: the game's art at a higher resolution, and nothing guessed about its surface.
    Invoke-Step "upscale ${Scale}x" {
        uv run --project "$repo\tools\texture-forge" texture-forge all $png $forge --scale $Scale --no-inspection
    }
}

if (Test-Stage 'pack') {
    Invoke-Step 'build ResExtract' { dotnet build "$repo\tools\OpenIGI.Tools.ResExtract" -c Release -v q -nologo }
    Invoke-Step 'pack into an overrides folder' {
        dotnet "$repo\tools\OpenIGI.Tools.ResExtract\bin\Release\net10.0\OpenIGI.Tools.ResExtract.dll" pack $forge $overrides
    }
    Write-Host "`nTry it before publishing:  -title igi2 -content `"$overrides`"  (F8 toggles it in game)" -ForegroundColor Green
}

if ($Stage -eq 'publish') {
    $arguments = @(
        'run', '--project', "$repo\tools\OpenIGI.Tools.Release", '-c', 'Release', '--',
        'content', 'publish', $overrides,
        '--pack', $PackId, '--version', $Version, '--game', 'igi2',
        # The compressed chunks, kept beside the pack: a dry run fills it, and the real publish then only uploads.
        '--cache', (Join-Path $Work 'chunks'),
        '--title', 'I.G.I. 2 HD Textures',
        '--summary', "Every texture in the game at ${Scale}x: world, characters, weapons, ground, skies, HUD, menus and loading screens."
    )
    if (-not $Publish) { $arguments += '--dry-run' }
    Invoke-Step "publish $PackId $Version$(if (-not $Publish) { ' (dry run)' })" { dotnet @arguments }
}
