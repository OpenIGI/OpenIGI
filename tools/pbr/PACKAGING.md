# High Resolution Textures for Project I.G.I.

The launcher installs the `hd-textures` overlay into the player's content library. The game reads
the enabled layers through `ResourceOverrides`. The app and web builds exclude the three local
authoring folders under `apps/OpenIGI.Composition/Assets`. Keep those folders, the original project
files and the generated reviews outside Git.

## Build a version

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
