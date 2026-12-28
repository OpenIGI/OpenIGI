# Contributing to OpenIGI

Thanks for helping build OpenIGI for Project I.G.I. and I.G.I. 2. Please read this before opening a PR.

## Golden rules

1. **Preserve deterministic behaviour.** Drive fixed 30 Hz ticks from absolute time targets. Keep the 10-tick
   catch-up limit, truncation toward zero, `Last`-shadow edge detection, cursor-patching deletion and double
   world positions. Zero, one or several views of the same tick must produce identical gameplay. Recreate
   presentation resources without advancing or resetting a mission.
2. **Keep simulation independent.** Follow the [engine boundaries](ARCHITECTURE.md). The gameplay packages,
   sessions, dedicated server and verifier must be usable without client, window, GPU or presenter assemblies.
   Keep game-specific definitions in the corresponding title project. Share mechanisms with the same behaviour
   and test both titles when changing them.
3. **Document every public member.** The build fails on missing XML docs (`CS1591` is an error) and on
   any warning at all. Run `dotnet build` before pushing.
4. **Record behavioural evidence.** Cite the corresponding title, build and function or measurement for
   corrections. Preserve documented improvements, supported presets and multiplayer extensions. A correction
   should include a focused regression test.

## Reverse-engineering workflow

Use the correct executable and data for each title. A matching name in the other game's symbols helps locate
a function. Confirm its inputs, order and effects independently in both games before sharing it. Numbers such
as script opcodes, task parameters and flow requests can have different meanings. Record the original build
alongside addresses. Where a reconstruction and an observed run disagree, investigate the build and measure
the running original.

Use `IGI_GAME_PATH` for the first game and `IGI2_GAME_PATH` for the sequel. Keep installations read-only and
use separate profile directories and save copies for tests.

### Reference build for Project I.G.I. addresses

Comments throughout the code cite addresses in the original executable — `0x416260`, `sub_44F410`.
An address means nothing without the build it belongs to, and this game shipped **no version
resource**, so the hash is its identity:

| | |
|---|---|
| File | `IGI.exe`, 1,384,448 bytes |
| SHA-256 | `c74f390780e7ec23bd58e9915cdd94006e579c66083830c6908dbecb963bd0ce` |
| Linked | 2000-11-23 19:49:26 UTC (`TimeDateStamp` `0x3A1D74C6`) |
| Image base | `0x00400000`, PE32 / i386 |

```sh
# Windows
Get-FileHash "IGI.exe" -Algorithm SHA256
# Linux / macOS
sha256sum IGI.exe
```

Addresses are written as virtual addresses at that image base, which is what a disassembler shows by
default — no rebasing needed. The section layout tells you what kind of thing an address names:

| Section | Range | Holds |
|---|---|---|
| `.text` | `0x00401000`–`0x00532510` | code — a function |
| `.rdata` | `0x00533000`–`0x005358F6` | constants |
| `.data` | `0x00536000`–`0x00C32558` | globals |
| `.rsrc` | `0x00C33000`–`0x00C34E40` | resources |

Unless a reference note explicitly identifies another executable fingerprint, addresses refer to the
build above. If your copy hashes differently, document that fingerprint rather than silently
correcting addresses against a build nobody else has.

Keep working notebooks and copyrighted reference captures outside the repository. What a reader needs
to trust an implementation, such as the original's address for the behaviour and any non-obvious
constraint, belongs in the code comments beside it.

## Content packs and mods

They are two separate systems, and they stay separate in names, folders, contracts and UI. Runtime
components, the third kind of download, are neither.

- **Content** is asset overlays: folders that mirror the game's paths and replace its files.
  - They install to `<Library>/content/<id>/files`, are described by `ContentManifest`
    (`src/Core/OpenIGI.Releases`), and are listed on the launcher's Content tab.
  - The game stacks them through `ResourceOverrides` in a per-game load order that the launcher hands it as a
    `ContentProfile` (`src/Core/OpenIGI.Core/Content`). The profile is named in `OPENIGI_CONTENT_PROFILE`, or
    passed with `-contentprofile <file>`.
  - Resolution: the highest enabled layer that has a path wins it, and the layers below fill the gaps.
    Within a layer a loose file beats an archived entry, and two archives carrying one path resolve
    alphabetically by archive path. The game's own file comes last.
  - The game folder's `overrides` is one of the layers ("Local overrides"). `-content <dir>` (repeatable) adds
    layers on top for development. The legacy `OPENIGI_OVERRIDES` is a layer only when no profile is given.
    The launcher still sets it to the top enabled pack, for game builds from before load orders.
  - F8 / `r_overrides` shows the originals. The `content` console command lists layers and conflicts and
    switches a layer live.
- **Mods** are folders holding a `mod.json` (`ModManifest`, `src/Core/OpenIGI.Core/Content`), usually with an
  assembly built against the modding API (`OpenIGI.Modding`). See [sdk/README.md](sdk/README.md).
  - They install to `<Library>/mods/<id>/files`, are published as content packs of kind `Mod` listed apart at
    `/v1/mods`, and are listed on the launcher's Mods tab. A mod's author tries a build from
    `<Library>/mods/local/<folder>`.
  - The game loads the mods a `ModProfile` switches on, per game, in its order, named in
    `OPENIGI_MOD_PROFILE`. Without one it scans `mods/` beside the executable, or the folder in `OPENIGI_MODS`.
    `OPENIGI_MODS=off` plays the games as they ship.
  - Community mods are published through the mods index, a separate repository (scaffold in `sdk/mods-index`).
    A mod with code is built there from its public source at the commit its version names, never uploaded as
    built.
  - A mod is never loaded through `ResourceOverrides`.
  - Content never runs code.
- **Runtime components** are vendor-signed native libraries the engine loads, the first being NVIDIA's
  Streamline runtime (DLSS, ray reconstruction, frame generation, Reflex).
  - They are published as content packs of kind `Runtime` (`ContentKind`, `src/Core/OpenIGI.Releases`) for the
    game id `engine`, which no game has, so a launcher from before kinds never offers one.
  - They name the platforms their libraries are built for (`--platform win-x64`); a launcher on any other
    neither lists nor downloads them. The tool refuses a runtime pack that names none.
  - They install to `<Library>/runtime/<id>/files`, stand in no load order, and reach the game through a
    variable naming their folder (`RuntimePacks.VariableFor`; `OPENIGI_STREAMLINE_PATH` for Streamline).
  - The engine loads a runtime's libraries by absolute path and only after checking the signature of every
    library in the folder: NVIDIA's, or Microsoft's for the C++ runtime they carry. Anything else, and the
    whole folder is refused.
  - The release tool refuses a runtime pack holding configuration (`*.json`), logs or a development build.
  - None of this is content: content still never runs code, and a runtime is never a mod. Nothing a runtime
    pack carries is in this repository or its builds; a development checkout fetches it with
    `tools/fetch-streamline.ps1`.

## Tests

- Add unit tests for logic, and **golden tests** for every format reader.
- Use the title-specific game data fixtures for integration tests. Skip explicitly when required assets
  are missing. An empty set of saves or replays does not demonstrate compatibility.
- Run one focused filter at a time. Split multi-mission replay and multiplayer tests by scenario. Keep
  the trace and architecture baseline update variables unset during acceptance runs. Investigate a difference
  at its first changed tick before considering a baseline change.
- **Never commit copyrighted game data.** Only tiny synthetic fixtures, or ones extracted from the
  executable at test time, under `tests/**/fixtures/`. This includes derived data: textures with a
  filter over them are still Innerloop's art.
- Determinism-sensitive systems get a "same inputs, same state hash" test.

## Code style

- `.editorconfig` is enforced by the build. File-scoped namespaces, explicit accessibility,
  `_camelCase` private fields, braces always.
- Favour small single-responsibility types over large ones, and shared helpers over duplication.
- Central Package Management: add package **versions** in `Directory.Packages.props` and reference
  them without a version in the `.csproj`.
- Comments should explain **why**, especially where the code looks wrong but matches the original.
  A divergence from the original needs a comment saying that it is one and what it buys.

## Commits and PRs

- One concern per PR where possible, and keep the build green with tests passing.
- Write commit messages that explain the reasoning, not just the change. Most of what is known about
  this engine lives in its history, so a message that records why something is the way it is is worth
  more than the diff it accompanies.
- Do not add AI assistant attribution trailers to commits.

## Legal

By contributing you agree your work is licensed under **GPL-3.0**. Do not paste original game source,
decompiler output or disassembly into the codebase — describe the behaviour and reimplement it
cleanly. Contributions containing game assets or verbatim decompiler output will not be accepted.
