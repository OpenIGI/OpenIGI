# Modding OpenIGI

A mod is a folder holding a `mod.json`, and usually an assembly built against the modding API. The game's mod loader
plays the mods the player switched on for a game, in the order they chose. Players install mods from the launcher's
**Mods** page. Authors publish them through the [mods index](mods-index/README.md).

The desktop game loads installed mod assemblies. Other hosts can use the same mission and event contracts without
loading code from a player's mod directory.

A mod can be any mix of three things:

- **Files** that stand in for the game's own: textures, sounds, models, scripts, whole new missions.
- **Code**: new behaviour, written as a C# class whose members say what they change.
- **Shaders**: passes over the picture, before the tone map or after it.

## Making a mod

```sh
dotnet new install OpenIGI.Modding.Templates
dotnet new openigi-mod -n MyMod --modId my-mod --modAuthor "Your name"            # code, with data/ beside it
dotnet new openigi-mod -n MyPack --modId my-pack --modAuthor "Your name" --kind data   # files alone
dotnet new openigi-mod -n MyLook --modId my-look --modAuthor "Your name" --kind shader # a pass over the picture
cd MyMod && dotnet build -c Release
```

The project is the mod's properties and nothing else:

```xml
<Project Sdk="OpenIGI.Modding.Sdk/0.5.0">
  <PropertyGroup>
    <ModId>my-mod</ModId>
    <ModName>My mod</ModName>
    <Version>1.0.0</Version>
    <ModSummary>What it does, in a line.</ModSummary>
    <Authors>Your name</Authors>
    <PackageLicenseExpression>MIT</PackageLicenseExpression>
    <ModTitles>igi1</ModTitles>                      <!-- the games it is for: igi1, igi2, or both; empty for every game -->
    <ModRequiresTitleData></ModRequiresTitleData>    <!-- other games whose installed data it reads -->
    <ModAffectsSimulation>true</ModAffectsSimulation><!-- whether it changes what happens in play, not only how it looks -->
    <ModExperimental>false</ModExperimental>          <!-- true marks it EXPERIMENTAL in the launcher: not ready to rely on -->
  </PropertyGroup>
  <ItemGroup>
    <ModDependency Include="other-mod" Version=">=1.2" />
    <ModCampaign Include="Operation Nightfall" Missions="901;902;903" />
    <ModPostPass Include="Greyscale" Toggle="mod_mymod_greyscale" Parameters="mod_mymod_amount" />
  </ItemGroup>
</Project>
```

`OpenIGI.Modding.Sdk` is a project SDK. It brings:

- the modding API, and both games' gameplay and presentation assemblies to build against;
- the source generator that writes how a mod's task types read their `[ScriptParam]` parameters;
- the `mod.json`, written from the properties above (`ModConflicts`, `ModHomepage` and `ModMinGameVersion` too);
- the build that writes `bin/Release/net10.0/mod/`, the folder as players install it.

Beside a checkout of OpenIGI (named by `OPENIGI_ROOT`, or an `igi-remastered` folder up to three levels above the project)
the SDK builds against the game's own projects, and reads its own files from the checkout, so a mod and the game can be
changed together. Otherwise it builds against the game's packages at the SDK's version. The SDK's version is the game
build the mod is built against; a mod built against version V works with game builds from V on that still offer its
`apiVersion`.

Nothing of the game's goes into the mod's folder. At run time a mod is given the game's own assemblies, and any library
the game ships, so its types are the game's. The folder carries its `mod.json`; its assembly, symbols and dependency
manifest; its `data/` and `shaders/`; and the assemblies of the packages the project references itself.

## Files: `data/`

Files under the project's `data/` folder mirror the game's installation and stand in for the game's own at the same paths
while the mod is on: `data/common/sounds/x.wav` for `common/sounds/x.wav`. A file in an archive is stood in for by the
archive's folder and its own name: `data/common/textures/x.tex` replaces `x.tex` in `common/textures/textures.res`. A
`.res` the mod ships there counts as its entries.

A later mod's files win over an earlier one's, and a mod's win over the player's texture packs and the game folder's
`overrides`. Every reader of the game's files sees them. A file only the mod has is found too, so a whole new mission
needs no code: its folder under `data/missions/`, with its `mission.qvm` defining it (`DefineMission`) and its packs
beside it, is found by the game's own mission scan.

**Campaigns.** A mod's missions are listed in the menu as a campaign of their own when the project names one
(`<ModCampaign>`, its missions in order). They are kept out of the game's own campaign, and all of them are open.

## Code

A mod's code is one class: the public class of its assembly that implements `IOpenIgiMod`. The loader makes it, and calls
its `Configure` once for each game the manifest names, before that game starts. `Configure` is the mod's whole wiring,
read top to bottom, as a minimal-API app's `Program.cs` is:

```csharp
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Events;
using OpenIGI.Game.Hosting;
using OpenIGI.Modding;
using OpenIGI.Modding.Presentation;

public sealed class Mod : IOpenIgiMod
{
    public void Configure(IModBuilder builder)
    {
        BoolCVar loud = builder.Settings.Bool("loud", false, "Says so whenever a guard goes down.");
        builder.Scripts.Constant("MyMod_Answer", 42);

        builder.LevelSystems<MissionLevelBuild>()
            .InsertAfter(MissionSystemNames.Player, "MyMod.Arrive", build => { /* the player stands here */ });

        builder.Events.On<HumanKilled>(killed => { if (loud.Value) { /* ... */ } });
        builder.Tasks.Replace<MySoldier>("HumanSoldier");               // the level's soldiers made of the mod's class
        builder.OnStarted(session => session.Logger.Information("Mods", "on"));
        builder.Presenters(p => p.ForHud(request => new MyOverlay()));   // from OpenIGI.Modding.Presentation
    }
}
```

`builder.Title` says which game is being configured, for a mod that is for both and does something different in each.

| Member | What it does |
|---|---|
| `Settings` | `Bool`, `Int`, `Float`: settings of the mod's own, saved as `mod_<id>_<name>` and listed on the settings screen's **Mods** page |
| `Scripts` | `Constant`: an integer the level scripts read by name |
| `Tasks` | `Add<T>`: a task type of the mod's own; `Replace<T>`: the game's type made of the mod's class, with an adapter when it reads other parameters |
| `Events` | `On<TEvent>`: told of one kind of game event |
| `BeforeAI(name, build)` | Run a shared `LevelBuild` callback before a playable mission sets up guard AI |
| `LevelSystems<TBuild>()` | `InsertBefore`, `InsertAfter`, `Replace`, `Remove`, `Add`: the steps that bring each level up, placed by the game's names for them (`MissionSystemNames`, `Igi2LevelSystems`) |
| `ReadConfig` | a JSON file of the mod's: the player's copy beside the mod, else the one it embeds |
| `MountTitleData` | another game's installed data as a device of its own, `IGI2:path` |
| `AddModule` | a content module, for what the groups do not reach: natives, services, tables |
| `OnStarted` | runs once a session has loaded its tables, with its services, files, events and log (`IModContext`) |
| `Presenters` | (`OpenIGI.Modding.Presentation`) what the mod draws: `ForTask`, `ForLevel`, and `ForHud` for an `IHudOverlay` over the player's view |

**Events.** Subscribe with `builder.Events.On<TEvent>` to types in `OpenIGI.Game.Events`. In addition to
`MissionStarted` and `MissionUnloading`, both games expose `LevelLoaded`, `LevelTicked`, `MissionEnded`,
`ObjectiveChanged`, `PlayerDamaged`, `PlayerKilled`, `HumanKilled` and `AlarmChanged`. Listeners run synchronously
in subscription order. Keep tick handlers short.

**Settings.** A switched-off mod's values are kept in `settings.cfg` and taken up again when it is on and declares them.

**Tasks.** A mod's task class is a `partial` `GameTask` whose properties marked `[ScriptParam]` read the parameters the
level writes for it, in the order it writes them, as the game's own task types do: a source generator writes that reading,
so the game needs no reflection to load a level.

**Drawing.** `HudOverlayFrame.ToScreen` places a point of the world on the screen; an overlay draws with the menus' painter
and face.

## Sharing a mod between both games

The templates include two working examples. Both set `ModTitles` to `igi1;igi2` and leave simulation unchanged.
After installing the templates, build them with the same SDK as the game.

```sh
dotnet new openigi-mod -n Census --modId guard-count --kind guard-count
dotnet new openigi-mod -n Logbook --modId mission-log --kind mission-log
dotnet build Census -c Release
dotnet build Logbook -c Release
```

[GuardCensus](OpenIGI.Modding.Templates/openigi-mod/GuardCensus.cs) counts placed soldier tasks, including variants
and inactive placements. It registers one named step. The game log reports the result under `Mods`.

```csharp
builder.BeforeAI("guard-count.Count", build =>
{
    int count = build.Root.Descendants().Count(static task =>
        task.HasType && task.Type.Name.StartsWith("HumanSoldier", StringComparison.Ordinal));
    build.Logger.Information("Mods", $"{builder.Title.Id} placed {count} soldier tasks.");
});
```

IGI1 puts this callback before `MissionSystemNames.NavigationAi`. IGI2 puts it before `Igi2LevelSystems.Ai`.
A preview promoted to play uses the same setup step as a direct load. Discarding a menu preview skips the step.
Use `build.Root`, `build.Run`, `build.Services` and `build.LevelServices` for work common to both games.
Callbacks run in registration order alongside the title's specialized edits. A callback can run before a later
load step fails, so wait for successful activation to acquire per-playthrough resources.

[MissionLog](OpenIGI.Modding.Templates/openigi-mod/MissionLog.cs) opens a file under the user's OpenIGI `logs`
directory on `MissionStarted`, records casualties and closes the file on `MissionUnloading`. Each event carries
`Title`, `MissionId` and `PlaythroughId`. Match the playthrough when the same mission restarts. A successful start
has one cleanup on restart, abandonment, a game switch or shutdown. Failed loads and discarded previews have neither.
The example attaches listeners in `OnStarted` to keep each session's writer separate. Loading session tables alone
doesn't start a playthrough.

### Updating an API v1 mod

The shared hooks extend API v1. Existing callers can keep their named `LevelSystems<TBuild>()` edits.
To share code, replace paired `InsertBefore` calls targeting the two AI systems with one `BeforeAI` registration.
Keep typed edits for title-specific data. Registering both for the same work would run it twice.
Use `MissionEnded` to handle a win or loss and `MissionUnloading` to release resources even when no outcome was decided.
When adopting these additions, build with an SDK that includes them and keep its generated `minGameVersion`.
The loader checks `apiVersion` before it opens a mod assembly and reports both versions for a mismatch.

Existing `GameplayCVars` fields still point to the registered variables. For new game-specific code, use
`Igi1GameplayCVars` or `Igi2GameplayCVars`. For example, `Igi2GameplayCVars.Movement` and
`GameplayCVars.Igi2Movement` refer to the same setting. Shared options such as `GameplayCVars.BodyDiscovery`
remain on `GameplayCVars`.

### Moving hit tests out of visual mods

The stable API is tracked in `OpenIGI.Modding/PublicAPI.Shipped.txt`. A mod that directly references
implementation classes in the game or presentation assemblies may need a rebuild after those classes move.

IGI 1 body styles still draw custom models. `ISoldierBody.TryMeetRound` remains present for old binaries,
but it no longer participates in hit detection. To change hits, register a collider in a typed gameplay
step after `MissionSystemNames.NavigationAi`. In that step, obtain the `MissionWorld` from `build.Mission`,
enumerate `world.Soldiers.SoldierViews` when soldiers exist, and set `AgentOf(view).RoundOverride` on
each matching agent. Register the same rule for replacements the mod spawns. Return `null` to use the
built-in collider, `false` for a miss or `true` with a populated hit. A throwing callback is disabled.
Historical shots use the recorded simulation pose. A mesh upload failure or a change of view leaves the
collider in place.

Each view should remember its own last `PlayerCamera.PoseRevision` and refresh when it changes.
Consuming or clearing a shared flag can hide an update from a second view. IGI 2 muzzle flashes age on
simulation ticks, so sampling a flash no longer sets an `IsDrawn` flag.

## Shaders

A pass is one compute shader written against `Shaders/Source/Mod/PostPass.slang` in OpenIGI's shader library:

```slang
#include "Mod/PostPass.slang"

[shader("compute")]
[numthreads(8, 8, 1)]
void main(uint3 id : SV_DispatchThreadID)
{
    if (any(id.xy >= uint2(p.size.xy))) { return; }
    float4 colour = uSource[id.xy];
    float grey = dot(colour.rgb, float3(0.2126, 0.7152, 0.0722));
    uTarget.Store(id.xy, float4(lerp(colour.rgb, grey.xxx, saturate(p.values[0].x)), colour.a));
}
```

It runs at one of two stages:

- **`scene`** (the default): over the lit scene, after the motion blur and before the bloom and the tone map. The colour
  is linear, unexposed radiance at the scene's resolution, so the game's exposure and grade see what the pass leaves.
- **`display`**: over the finished picture, after the tone map and the grade and before the interface is drawn over it.
  The colour is display-encoded, nought to one, at the screen's resolution: what the player sees.

At either stage `uDepth` is the scene's depth at the scene's own resolution; `p.depth.zw` scales a texel of the picture
to the depth under it (one at the scene stage, less once the scene is upscaled to the screen).

The mod's `shaders/` folder is laid out as the game's library is: a `ShaderModules.json` (pinning the same Slang and DXC
as the game's), its sources under `Source/`, its compiled forms under `Generated/`. Compile it with the game's shader tool,
from a checkout, and commit what it writes, as the game does:

```sh
dotnet run -c Release --project ../igi-remastered/tools/OpenIGI.Tools.ShaderBuild -- --project shaders
```

The tool keeps every binding the contract names, read or not, so a pass that never reads the depth still binds it.

`<ModPostPass>` names the module, its `Stage` (`scene` or `display`), the setting that switches it on (`Toggle`) and the
settings whose values it reads (`Parameters`, `p.values`, sixteen of them):

```xml
<ModPostPass Include="Vignette" Stage="display" Toggle="mod_my_look_vignette" Parameters="mod_my_look_vignette_amount" />
```

The passes of each stage run in the mods' order, on Vulkan, Direct3D 12 and WebGPU alike; a module that does not bind
what the contract names is left out, with the reason in the log. `--kind shader` makes a mod with one such pass, a
display-stage vignette, and the settings that drive it.

## Saves

A save records the mods that change play it was made with (`ModAffectsSimulation`). One made with a mod that is off now
loads only once the player has been told so and chooses it again. An I.G.I. 2 save keeps the list in a file beside it, so
the save itself stays the format the original game reads.

## Replay settings

The simulation clock advances on mission ticks. `r_time_of_day` chooses the opening hour, `r_day_night_cycle` enables
automatic progression and `r_day_length` sets its duration in minutes of play. The client and a graphics-free session
use the same settings. Local sky scrubbing, sun rotation and the light used for a screenshot leave guard visibility
unchanged. IGI2 keeps its scripted level clock.

New tapes record these settings, IGI1 corpse physics and damage to lamps. Body motion can change a player's grip
while dragging a body, and a broken light fixture can open a line of fire. Those settings affect IGI1 rankings only.
`g_ragdoll_debug` remains visual.

Use `ReplaySettings.ForPlayback(header)` when playing older tapes. The method leaves the original header intact.
Missing time settings restore the mission's opening hour, a stopped cycle and a 40-minute day. Missing body settings
use the solver defaults. A format 1–3 tape that predates body and lamp settings uses the recorded preset for
follow-up impacts and lamp damage. Classic disables them and Modern enables them. Explicit values take precedence.

An untriggered alarm reports `nTriggerLastTick = -10000` in both games. Older IGI1 recordings started at zero,
which affects the script state checked by the replay digest. A missing `g_legacy_alarm_control` setting restores
that behaviour during IGI1 playback. A save restores the timestamp it contains, including an explicit zero.
The verifier judges the original recording's settings. Selecting legacy behaviour for a new run creates a custom
ruleset. Version, content and eligibility checks still apply.

## Testing

A mod's tests are a project built with the same SDK, marked `<ModTests>true</ModTests>`:

```xml
<Project Sdk="OpenIGI.Modding.Sdk/0.5.0">
  <PropertyGroup>
    <ModTests>true</ModTests>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\MyMod\MyMod.csproj" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="xunit" />
    <PackageReference Include="xunit.runner.visualstudio" />
  </ItemGroup>
</Project>
```

It references `OpenIGI.Modding.Testing`, and every mod it references is installed beside it under `mods/<id>/`, as the
launcher installs one. The package holds:

- **`ModHarness`**: a mod as the game configures it. `ModHarness.Of(new MyMod())` holds code the test made;
  `ModHarness.Installed("my-mod")` loads the installed package through the game's loader. `Extend` is what a title does
  with the mod as it starts; `Start` goes on to register the mod's modules and load their tables, and gives back a
  `ModSession`. Use `LevelSystems<TBuild>(...)` to check named edits and `Raise` to deliver test events to listeners.
  To test shared hooks, use `session.ApplyLevelEdits(Igi2LevelSystems.Create())` or pass a fresh list with
  `MarkAiSetup(name)` identifying the title's AI step. A list of names alone has no designated AI step.
- **`MissionFixture.Start(title, missionId, mods)`** returns the live, graphics-free simulation. Use
  `using var game = MissionFixture.Start(GameTitle.Igi1, 1, mods)` or pass `GameTitle.Igi2` and mission 11.
  Call `game.Step(input)` once per tick. Restart with `game.StartMission(missionId)` and dispose it to test cleanup.
  The fixture mounts the selected mod's `data/` before loading the mission and leaves the launcher's profile alone.
  For instance, read `data/common/inventory.txt` with `game.Resources.FileSystem.ReadAllBytes("LOCAL:common/inventory.txt")`.
- **`MissionFixture.Igi1(id)`** exposes the scene, terrain and navigation graphs used by that mission.
  **`MissionFixture.Igi2(id, mods)`** exposes the prepared world and its player. The fixture runs setup as it opens,
  so `Stand()` returns the existing player and repeated calls never register another set of systems.
  Dispose either fixture with `using` to unload the level.
- **The game's own test support** (`OpenIGI.TestSupport`): retail data by `IGI_GAME_PATH` and `IGI2_GAME_PATH`, facts
  that skip without it (`[RequiresGameDataFact]`, `[RequiresTitleDataFact("igi2")]`), and recording graphics and audio
  devices.

## Checking the packaged SDK

From a checkout, restore the solution first and install the Slang and DXC versions pinned by
[`ShaderModules.json`](../src/Rendering/OpenIGI.Shaders/ShaderModules.json). Run the release check in Bash.

```sh
bash tools/release/check-modding-sdk.sh 0.0.0-dev.1
```

The check packs a local feed, installs the templates in an isolated directory and builds all five examples from
their packages. It checks code registration, data files, and the compiled Vulkan, Direct3D 12, OpenGL and WebGPU
shader forms. The check keeps its files in `artifacts/sdk-check.*`. It never publishes packages.

To check an existing release, pass its version and package directory, for example
`bash tools/release/check-modding-sdk.sh 0.5.0 artifacts/nuget`. Set `IGI_GAME_PATH` and `IGI2_GAME_PATH` to the
games' `pc` folders to exercise the shared examples during play, restart and cleanup. Tests for a missing installation
are reported as skipped.

## What the loader does

- **Which mods:** the ones the launcher's profile (`OPENIGI_MOD_PROFILE`) switches on for the game being played, in
  its order. A later mod's changes are made over an earlier one's.
- **Without a profile:** every folder holding a `mod.json` under `mods/` beside the game, or under the folder named in
  `OPENIGI_MODS`, in the order of their names. `OPENIGI_MODS` naming a folder wins over the profile, so an author can
  try a build from the launcher. `OPENIGI_MODS=off` plays the games as they ship.
- **Left out:** a mod is left out, with the reason in the log (`OPENIGI_LOG=Mods=information`), when:
  - it cannot be read or loaded;
  - it was written for another `apiVersion`;
  - it reads a game that is not installed;
  - it conflicts with a mod before it;
  - it needs a mod that is not played or is too old.

  Any mod that needed a mod left out is left out too.
- **Isolation:** each mod with code loads into its own assembly load context, once a process. It shares the game's
  assemblies and libraries, and keeps its other dependencies to itself.

Mods with code run with the game's own rights. Nothing sandboxes them. That is why published mods are built from
public source, and why the launcher asks before installing one.

## Trying a mod

Copy `bin/Release/net10.0/mod/` into the launcher's library under `mods/local/` (the Mods page's
**OPEN LOCAL MODS FOLDER**), then press **READ IT AGAIN**. The mod appears in the game's play order tagged LOCAL;
switch it on and press Play. Without the launcher, run the game with `OPENIGI_MODS=<a folder of mod folders>`.

## Publishing

See the mods index's [CONTRIBUTING.md](mods-index/CONTRIBUTING.md). In short:

1. Put the source in a public repository.
2. Open a pull request adding `mods/<id>/index.json` (its owners and repository) and `mods/<id>/<version>.json`
   (the commit).
3. CI checks it and builds it from that commit, and a maintainer reviews the source and merges it.
4. The merge publishes it to the content store, and every launcher lists it once the site is rebuilt, within minutes.

For maintainers, the release tool does each step by hand:

```sh
dotnet run --project tools/OpenIGI.Tools.Release -- mods-index check <index> [--base <ref> --author <login>]
dotnet run --project tools/OpenIGI.Tools.Release -- mods-index build <index> <id> <version> --out <dir>
dotnet run --project tools/OpenIGI.Tools.Release -- mods-index publish <index> <id> <version> --package <dir> [--github <owner/repo> | --to-dir <dir>]
```

`content publish <mod folder> --kind mod --source <repository> --commit <sha>` publishes a package that was built
outside the index.

The SDK packages are made by `tools/release/pack-modding-sdk.sh <version>`. A game release pushes them to nuget.org
through Trusted Publishing, once the repository's `NUGET_USER` variable names the nuget.org profile whose policy
trusts `release.yml`. Until a version is on nuget.org, a mod's repository can pack it from a checkout into a local
folder its `nuget.config` names.
