# High Resolution Textures for Project I.G.I.

The launcher installs the `hd-textures` overlay into the player's content library. The game reads
the enabled layers through `ResourceOverrides`. The app and web builds exclude the three local
authoring folders under `apps/OpenIGI.Composition/Assets`. Keep those folders, the original project
files and the generated reviews outside Git.

## Build a version

For the silo and exterior walls, follow the [cast concrete workflow](facade/README.md) before packing.
The local preview overlay is for testing only. The packer reads the selected maps directly from the material manifests.

### Two-tone office paint

After the clear-weather batches, bake `409_19_1` from the verified HD audit and
[White Stucco](https://polyhaven.com/a/white_stucco) from Poly Haven (CC0).
Save the original 2K JPGs from the [map manifest](https://api.polyhaven.com/files/white_stucco)
as `Diffuse.jpg`, `nor_gl.jpg` and `Rough.jpg` in `artifacts/office-plaster/white_stucco/`.
Run `python tools/pbr/office_plaster.py white_stucco --install` to select revision 39
in the local pack sources and update the audit. Run `python tools/pbr/clear_verify.py`
before packing. The scan supplies the painted surface, tangent normals and roughness.
The HD artwork defines the two paint colours, dividing line and wood rails. The same artwork is used in 13 missions.
The 1.998 m scan covers nearly two 1.04 m office UV periods. Revision 37 compressed a whole scan
into one period and limited its colour variation to 1.8 percent or less.

Run [Preview-OfficeWall.ps1](Preview-OfficeWall.ps1) to open the selected wall in Mission 1.
Use `-CloseUp` for the camera 1.17 m from the wall. The installed pack stays unchanged.
Check for an authored 1024 × 2048 wall in the game log. The older installed wall uses 256 × 512.
For a comparison, omit `--install` and put `-content artifacts/office-plaster/white_stucco/overlay`
before the installed pack's `-content` argument. The alternate study uses
[White Plaster 02](https://polyhaven.com/a/white_plaster_02) and the name `white_plaster_02`
in the same workflow. Run `office_plaster_studio.py` via Blender MCP with `candidate` set to the
scan name and `save_study=True` to save a packed Cycles study from the local M1 office library.

### Walnut office door

After the clear-weather batches, save the original 2K JPGs for Poly Haven's
[Walnut Veneer](https://polyhaven.com/a/walnut_veneer) by Jenelle van Heerden (CC0)
from the [map manifest](https://api.polyhaven.com/files/walnut_veneer) as
`Diffuse.jpg`, `nor_gl.jpg` and `Rough.jpg` under `artifacts/wood-doors/walnut_veneer/`.
Run `python tools/pbr/office_door.py --install` to select revision 40 for all 12
bindings of `508_01_1` and revision 41 for all 14 bindings of the shared casing
`409_17_1`. Then run `python tools/pbr/clear_verify.py`. The 1024 × 2048 door
maps use the audited HD stain, fittings and louver positions. Keep the original
512 × 1024 HD file intact for the PBR-off view.

Omit `--install` to stage a preview only. With the office paint overlay prepared above,
run `tools/pbr/Preview-OfficeWall.ps1 -Door` from PowerShell. Add `-CloseUp` for an
oblique view. The preview loads both overlays ahead of the installed pack.
Run `office_door_studio.py` via Blender MCP with the local M1 office library to save
the editable Cycles study in `artifacts/wood-doors/OfficeDoor.blend`.
The 1024 × 512 casing uses the full length of a walnut strip along U. The top rail
wraps twice across the opening and the jambs wrap once vertically. To add the casing
to the study, capture the straight-on door camera with `+r_model_inspection 2`,
`+con_log_verbosity verbose` and `-runat 95 "r_material_labels 2"`. Set
`inspector_log` to that log path and run `office_casing_studio.py` via Blender MCP.
It saves `OfficeCasing.blend` beside the door study using the submitted Mission 1 triangles.

### Elevator cabin and doors

After the clear-weather batches run `python tools/pbr/elevator.py --fetch --install`
and `python tools/pbr/clear_verify.py`. Revision 42 selects 12 materials in missions
3, 5, 8, 11, 12 and 13. Each archive must match the verified HD artwork in
[elevator-inputs.json](elevator-inputs.json). Other archives keep their existing revisions.
The cabin panels and doors use Poly Haven's [Green Metal Rust](https://polyhaven.com/a/green_metal_rust)
and [Blue Metal Plate](https://polyhaven.com/a/blue_metal_plate). Trim and fixtures use
[Galvanized Sheet Metal](https://polyhaven.com/a/galvanized_sheet_metal). The floor uses
[Metal Plate 03](https://polyhaven.com/a/metal_plate_03). All four scans are CC0.
The bake verifies the original 2K JPGs and preserves the HD grille alpha and switch states.

Omit `--install` to stage a preview only. Run [Preview-Elevator.ps1](Preview-Elevator.ps1)
for the control panel or add `-Ceiling` to see the fluorescent tubes. Use `-Original`
for the installed pack with the same lighting. To rebuild the Cycles study, run
`Preview-Elevator.ps1 -Inspect` at the default camera without moving until the labels
disappear. Set `inspector_log` to the captured verbose log path and run
[elevator_studio.py](elevator_studio.py) via Blender MCP. The mesh extract, packed
study and preview stay under `artifacts/elevator-lights/` outside the release.

### Block formats

The `pack-materials` command builds two GPU-ready mip chains per selected surface.
It follows the existing HD world texture policy in `PackCompression`.

| Stored texture | GPU format | Contents |
| --- | --- | --- |
| Opaque colour | BC1 sRGB | RGB |
| Cutout or translucent colour | BC7 sRGB | RGB and coverage alpha |
| Terrain scan colour | BC7 sRGB | RGB and linear height in alpha |
| Material data | BC7 linear | Normal X, inverted normal Y, roughness, metallic |
| Terrain scan data | BC7 linear | Normal X, inverted normal Y, roughness, occlusion |

BC5 only stores two channels. These data maps need all four. Height is filtered separately
and inserted after colour filtering so it cannot change the colour or cutout coverage.
The pack retains a small colour proxy for CPU readers. Keep the full PNG and JPEG inputs
in the authoring tree. Existing interface sprites and tile grids follow `PackRecompress`'s
separate rules and must keep their original layout.

### Pack the selected maps

1. Start in a fresh staging directory with the verified loose HD files and texture archives. For an
   update that only adds materials, copy only the paths named by the previous `content.json` outside
   `openigi/materials/`. Verify their SHA-256 digests. Leave the existing block-compressed textures
   byte-identical so players can reuse their downloads. Keep caches and build outputs outside this directory.
2. Keep the local `Pbr`, `Ground` and `Vehicles` folders together. The packer follows current
   material manifests, including the terrain library and both mesh ground options. It omits previous
   revisions and the obsolete terrain page bakes. It checks hashes and reads each archive back.
3. Build from the repository root. Replace the sample paths and use an unpublished version.

```powershell
$stage = 'C:\OpenIGI-staging\files'
dotnet run -c Release --project tools/OpenIGI.Tools.ResExtract -- pack-materials apps/OpenIGI.Composition/Assets $stage
dotnet run -c Release --project apps/OpenIGI.Desktop -- -title igi1 -mission 1 -content $stage +gfx_preset high +r_overrides 1 +r_pbr 1
```

For faster offline builds, append `--ispc "$env:ISPC_TEXCOMP"` to the pack command with
the variable set to a trusted local Intel ISPC Texture Compressor library matching the
tool's architecture. Omit it to use the managed encoder. The game requires neither encoder.
Use the same encoder and version to reproduce archive hashes.

The packer validates input digests, dimensions, block formats and complete mip chains,
then verifies each written archive. Each material's `Blocks` field identifies the SHA-256
of its paired texture body. The client must support these bodies to display the new finishes.
Older packs containing separate maps remain readable. Use a fresh staging directory for retries.

Look for authored surface and terrain messages in the game log. Check PBR on and off, both ground
finishes, and the original look with F8. Test without a second copy of the pack enabled. A missing
or stale map must leave the corresponding HD texture usable.

## Publish

Use the repository release tool with the same pack ID and game. Keep the minimum compatible game
version for an additive update when older clients can still use the original textures. The launcher's
pack description and thumbnail are separate from the version manifests.

```powershell
$version = '1.1.0'
$publish = @('content', 'publish', $stage, '--pack', 'hd-textures', '--version', $version,
    '--title', 'High Resolution Textures', '--game', 'igi1', '--min-game', '0.2.0-beta.1',
    '--summary', 'Fourfold HD world textures with optional PBR materials, terrain scans and vehicle finishes for Project I.G.I.')
dotnet run -c Release --project tools/OpenIGI.Tools.Release -- @publish --to-dir C:\OpenIGI-staging\local-store
dotnet run -c Release --project tools/OpenIGI.Tools.Release -- @publish --dry-run
```

Compare the local manifest with the previous release. Verify decompressed chunk and file hashes
and check the dry-run transfer size. To publish, repeat the final command without `--dry-run`.
The release tool uses the launcher's content-defined chunk boundaries, Brotli compression and
SHA-256 identities. It uploads missing chunks to `OpenIGI/openigi-content`, publishes the manifest
last and dispatches `site.yml` on `master`. Check [the launcher manifest](https://openigi.com/v1/content/hd-textures/)
and the [content index](https://openigi.com/v1/content/) after deployment.

## Archive keys

Each `.res` under `openigi/materials/` holds named IRES bodies. The engine resolves entries by
archive directory and basename. Replace the logical path's slashes with `~` inside the basename
to keep revisions, source digests and channels distinct. For example, the terrain manifest is
`LOCAL:Pbr~Terrain~variants.json`. The renderer checks the winning HD artwork and the companion
map digests before upload. This lets older packs continue to supply plain HD textures.
