# Cast concrete for tanks and exterior walls

Revision 36 uses five finishes on 48 HD archive bindings. The tank and building walls have different texture keys. The common gravel image named `311_01_1` and the separate indoor Mission 14 wall study keep their original maps. The renderer, global lighting, Vanilla and the original HD archives are unchanged.

| Surface | Map size | Archive bindings | Mean roughness |
| --- | --- | ---: | ---: |
| 438_01_1 tank shell | 1024 × 4096 | 5 | 0.808 |
| 400_02_1 formed wall | 1024 × 2048 | 9 | 0.800 |
| 409_03_1 fascia and base | 1024 × 1024 | 13 | 0.825 |
| 409_16_1 ledge | 512 × 512 | 10 | 0.835 |
| 311_01_1 perimeter | 1024 × 2048 | 11 | 0.816 |

All finishes have zero metallic. The tank repeats seven times around 33.25 metres. The perimeter repeats three times across each ten-metre section. The grain wraps independently of joints, moss, the upper coping and the other marks in the HD artwork. Identical details may still recur at the original UV period.

## Scan sources

Both sources use the [Poly Haven CC0 license](https://polyhaven.com/license). Download the original 2K JPGs into the indicated subfolders of this directory. Name each file after its channel, for example `Diffuse.jpg`. The [sampler](cast.py) checks each file against the original MD5 from the asset manifest.

* [Concrete Wall 007](https://polyhaven.com/a/concrete_wall_007) by Charlotte Baglioni, Dario Barresi and Rico Cilliers supplies the cast texture. Use Diffuse, nor_gl, Rough and Displacement from the [manifest](https://api.polyhaven.com/files/concrete_wall_007) under `concrete_wall_007/`. The board lines are removed before resampling. Only broad displacement slopes are used.
* [Granular Concrete](https://polyhaven.com/a/granular_concrete) by Michael Jenkins and Dario Barresi supplies the fine grain. Use Diffuse, nor_gl and Rough from the [manifest](https://api.polyhaven.com/files/granular_concrete) under `granular_concrete/`. Limit the combined slopes to keep sunlit edges smooth.

## Rebuild and preview

1. Use Blender MCP to run [fuel_tank_studio.py](../fuel_tank_studio.py) with `concrete=True` and [studio.py](studio.py) separately with `perimeter=False` and `perimeter=True`. Export the Value nodes with `preview=False`. Use the editable local projects CastTank.blend, SecurityCast.blend and PerimeterCast.blend to change them.
2. With the verified HD inputs and original studies present, run `python tools/pbr/clear_bake.py tools/pbr/clear-prior.zip 11` and `python tools/pbr/clear_verify.py` from the repository root. Rerun the three Blender scripts with `preview=True` for the Cycles and UV checks.
3. Build OpenIGI.Desktop in Release. Run `./tools/pbr/facade/Preview.ps1 -Silo` for the Mission 1 camera, or `./tools/pbr/facade/Preview.ps1 -Mission 4` for gameplay. The script stages an optional overlay in `artifacts/concrete-36/overlay` and loads it ahead of High Resolution Textures. Pass `-Pack` for a non-default content library. The normal launcher still uses its installed version.
4. For repeatable wall comparisons use [capture.py](capture.py) with a fresh stage, a phase such as `oldhigh`, a preset and either `building` or `perimeter`. Capture oldhigh and oldvanilla without the overlay, then finalhigh and finalvanilla with the overlay directory as the final argument. Use separate stages for the two groups. Run [review.py](review.py) with the stage and group to check inspector hits and Vanilla equality.
5. Follow [PACKAGING.md](../PACKAGING.md) to prepare a new pack version. Keep scan JPEGs, maps, captures and Blender projects local.

The Mission 1 silo camera is `camgoto 5944.05 -13711.82 42591.10 -1.452114 .462512`. Check the wrap at `camgoto 5939.84 -13703.58 42588.7 -2.74889 .11`. The tank is placed in Missions 1, 4 and 6. The archives for Missions 11 and 13 also carry the texture.
