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
and `python tools/pbr/clear_verify.py`. Revision 47 selects 12 materials in missions
3, 5, 8, 11, 12 and 13. Each archive must match the verified HD artwork in
[elevator-inputs.json](elevator-inputs.json). Other archives keep their existing revisions.
The cabin panels and doors use Poly Haven's [Blue Metal Plate](https://polyhaven.com/a/blue_metal_plate).
Trim and fixtures use
[Galvanized Sheet Metal](https://polyhaven.com/a/galvanized_sheet_metal). The floor uses
[Metal Plate 03](https://polyhaven.com/a/metal_plate_03). All three scans are CC0.
The bake verifies the original 2K JPGs and preserves the HD grille alpha and switch states.

Omit `--install` to stage a preview only. Run [Preview-Elevator.ps1](Preview-Elevator.ps1)
for the control panel or add `-Ceiling` to see the fluorescent tubes. Use `-Original`
for the installed pack with the same lighting. To rebuild the Cycles study, run
`Preview-Elevator.ps1 -Inspect` at the default camera without moving until the labels
disappear. Set `inspector_log` to the captured verbose log path and run
[elevator_studio.py](elevator_studio.py) via Blender MCP. The mesh extract, packed
study and preview stay under `artifacts/elevator-lights/` outside the release.

### Mission 14 divider room

After the campaign and elevator passes, run `python tools/pbr/room14.py --fetch --install`
and `python tools/pbr/clear_verify.py`. Revision 43 selects five finishes in
`missions/location0/level14/textures/level14.res`. The two wall maps also cover the
dividers. Ceiling, floor and cabinet bindings in other missions keep their own revisions.
The bake checks each HD digest and the three registered channels of each Poly Haven scan (CC0).

| Key | Finish | Scan | Resolution |
| --- | --- | --- | --- |
| 462_02_1 | Matte wall and divider | [White Plaster 02](https://polyhaven.com/a/white_plaster_02) | 1024 × 2048 |
| 462_02_3 | Satin lower paint and trim | White Plaster 02 | 1024 × 2048 |
| 401_15_1 | Ceiling panels | [Smooth Concrete Floor](https://polyhaven.com/a/smooth_concrete_floor) | 1024 × 2048 |
| 490_08_1 | Sealed tiles with recessed grout | Smooth Concrete Floor | 1024 × 1024 |
| 242_03_1 | Green cabinet enamel | [Blue Metal Plate](https://polyhaven.com/a/blue_metal_plate) | 1024 × 2048 |

Use the pack command below, then check the result with `tools/pbr/Preview-Room14.ps1 -Pack $stage`.
Use `-WalkView` for the cabinet aisle. Use `-Inspect` at the default camera to save the room
geometry and matched PBR on/off frames in `artifacts/room14`. Run `room14_studio.py` via
Blender MCP with `__file__` set to the script's full path. The Cycles material study uses the
inspector triangles, UVs and eight fixture positions. Keep the packed study outside the overlay.

### Mission 14 loading hall

Run `python tools/pbr/hall14.py --install` after the divider room and campaign passes,
then `python tools/pbr/clear_verify.py`. Revision 44 updates 20 level14.res bindings.
Each uses twice the audited HD dimensions. The dedicated floor finishes own their
colour and relief at this scale. The standard mesh ground comparison maps remain
available on the original-sized surfaces elsewhere.

| Sheets | Finish | Poly Haven scan (CC0) |
| --- | --- | --- |
| 400_02, 434_01, 311_01 | Precast panels, tie holes, reveal and curb | [Smooth Concrete Floor](https://polyhaven.com/a/smooth_concrete_floor) |
| 402_22, 463_04 | Sealed slabs and staggered threshold | [Hangar Concrete Floor](https://polyhaven.com/a/hangar_concrete_floor) |
| 456_01, 458_05, 414_01, 319 series | Hatch, steel trim and corrugated enamel | [Blue Metal Plate](https://polyhaven.com/a/blue_metal_plate) |
| 301_01 | Crate boards | [Walnut Veneer](https://polyhaven.com/a/walnut_veneer) |
| 219_01, 219_02 | Shipping cartons | Audited HD artwork only |

Use the existing scan caches listed in `hall14.py`. The bake checks all three source channels.
For a local preview without rebuilding the release, use a fresh temporary directory for
`$scratch` and set `$base` to the current HD pack files directory.

```powershell
dotnet run -c Release --project tools/OpenIGI.Tools.ResExtract -- pack-materials artifacts/hall14/input $scratch
$preview = New-Item -ItemType Directory -Force artifacts/hall14/preview/files/openigi/materials
Copy-Item "$scratch/openigi/materials/pbr-*.res" $preview -Force
./tools/pbr/Preview-Hall14.ps1 -Pack $base -Inspect
```

Mount only the PBR archives from this test build. The scratch ground library is empty.
The preview preserves sibling variants for all shared keys. Run `hall14_studio.py` via
Blender MCP after the apron inspection to write an editable Cycles study from the
submitted geometry. The softboxes are for material review only. Use `-View Entry`,
`-View Door` or `-View Cargo` to check the other angles. Keep the preview out of releases.

### Mission 14 utility tunnels

After the hall pass, use `python tools/pbr/tunnel14.py --install` and
`python tools/pbr/clear_verify.py`. Revision 45 selects seven sheets only for level14.res.
The straight and curved segments share the same lining on all facets, including the
walkway. The lamp emitter and the overhead cable retain their existing materials.

| Sheets | Finish | Poly Haven scan (CC0) |
| --- | --- | --- |
| 402_01_1 | Sealed concrete panels | [Smooth Concrete Floor](https://polyhaven.com/a/smooth_concrete_floor) |
| 201_06_1, 201_10_1, 200_05_1 | Safety stripes, portal frame and pipe saddle | [Blue Metal Plate](https://polyhaven.com/a/blue_metal_plate) |
| 401_20_1, 401_22_1, 401_20_1_argb8888 | Pipe sleeves, drain surround and grating | [Galvanized Sheet Metal](https://polyhaven.com/a/galvanized_sheet_metal) |

Build the local PBR preview using the hall commands with a fresh scratch directory,
substituting `artifacts/tunnel14` for `artifacts/hall14` in the input and preview paths.
Keep the hall layer in place. Run
`./tools/pbr/Preview-Hall14.ps1 -View Tunnel -Pack $base -Inspect` to capture
the combined preview. Other tunnel cameras are `Grate`, `Bend` and `Pipes`.
In Blender MCP run `runpy.run_path(script, init_globals={'tunnel': True})` with
`script` set to the absolute path of `hall14_studio.py`. This reconstructs the
submitted surfaces and places study lights at the tube meshes from `Tunnel.log`.

### Mission 14 passenger lift

After the hall and tunnel passes, run `python tools/pbr/lift14.py --install` and
`python tools/pbr/clear_verify.py`. Revision 46 selects nine sheets for level14.res.
The cabin keeps the ceiling tiles and fluorescent emitter. The sliding doors and
switches share their finish with other uses of the same sheets in Mission 14.

| Sheets | Finish | Poly Haven scan (CC0) |
| --- | --- | --- |
| 245_02_1, 505_01_1 | Satin enamel panels and sliding leaves | [Blue Metal Plate](https://polyhaven.com/a/blue_metal_plate) |
| 245_03_1, 245_05_1 | Skirting and brushed handrails | [Galvanized Sheet Metal](https://polyhaven.com/a/galvanized_sheet_metal) |
| 245_04_1 | Studded rubber with fine surface grain | [Hangar Concrete Floor](https://polyhaven.com/a/hangar_concrete_floor) |
| 202_01_1, 202_05_1, 202_02_1, 202_06_1 | Switch hardware with the HD lens colours | [Galvanized Sheet Metal](https://polyhaven.com/a/galvanized_sheet_metal) |

Use the hall preview commands with a fresh scratch directory and substitute
`artifacts/lift14` for `artifacts/hall14` in the input and preview paths. Retain
both the hall and tunnel previews. Run
`./tools/pbr/Preview-Hall14.ps1 -View Lift -Pack $base -Inspect` to capture
the entrance and write `Lift.log`. Use `LiftFloor`, `LiftCab` and `LiftExit` for
the interior. Omit `-Inspect` for interactive play. In Blender MCP, run
`runpy.run_path(script, init_globals={'lift': True})` with the absolute path
of `hall14_studio.py` to save the editable study in `artifacts/lift14/PassengerLift.blend`.

### Service lifts, cable cars and coolant platforms

Run the service cabin bake above and the Mission 14 passes before this step.
Use `python tools/pbr/lift_fleet.py --install` followed by
`python tools/pbr/clear_verify.py`. Omit `--install` for preview inputs only.
The lift cab, floor, tubes, grille, doors, reveals and switches use revision 47
in all eleven service lifts. The two passenger lifts keep revision 46.

The Mission 11 and 12 gondolas use eight separate finishes for the enamel shell,
windows, lining, tread floor, roof and hanger. Mission 14 uses nine for the
coolant drives including their ribbed tops, hazard drums and warning plates.
Both use Blue Metal Plate and Galvanized Sheet Metal from the elevator cache.
The original glass, lamp emission and coolant effects remain in place.

Only the selected PBR archive entries declare `ModelFinish: true`. The loader
reads `Vehicles/Model_<key>/finish.json` for those entries. This uses the
existing vehicle format and resolved PBR dimensions, including the 4x wall.
The source fingerprint, HD PNG, parent base map, model ID and material slot
must match. All other slots still use the existing vehicle or world finish.
Ship the PBR and vehicle archives together with a build supporting this flag.

To preview, set `$scratch` to a new temporary directory and run

```powershell
dotnet run -c Release --project tools/OpenIGI.Tools.ResExtract -- pack-materials artifacts/lift-fleet/input $scratch
$preview = New-Item -ItemType Directory -Force artifacts/lift-fleet/preview/files/openigi/materials
Copy-Item "$scratch/openigi/materials/pbr-*.res","$scratch/openigi/materials/vehicles-*.res" $preview -Force
./tools/pbr/Preview-Lifts.ps1 -View cabin -Inspect
```

By default this adds the two preview archives to the passenger lift profile.
Supply `-BaseProfile` for a different profile or `-Original` to omit the new layer.
Omit `-Inspect` to play. Use `cabin`, `gondola` and `reactor` with `-Inspect`
before running `runpy.run_path(script, init_globals={'fleet': view})` in Blender MCP
for each view, where `script` is the absolute path of `hall14_studio.py`.
The coolant room requires a player standing in the access tunnel for streaming.
The launcher sets that position in a no-save session.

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
