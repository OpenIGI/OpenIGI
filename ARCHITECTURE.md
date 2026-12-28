# Running the two games

Both games use the same fixed-step engine. A game supplies its data formats, ordered level systems and
player rules. A client can attach pictures and sound to that simulation. The server and replay verifier
run it with no client assemblies.

## Where a change belongs

| Owner | Responsibility | Example |
|---|---|---|
| `src/Core` | Numeric primitives, file formats, script VM and configuration | Immutable bone poses and the QVM interpreter |
| `OpenIGI.Engine` | Task trees, clock, event delivery, virtual files, resource registration | Resolve the effective entry in a replaced archive |
| [OpenIGI.Game](src/Game/OpenIGI.Game) | Shared mission lifecycle, world preparation, player contracts, AI mechanisms, replay and network formats | Evaluate objective rows and publish changes in a stable order |
| [Game.Igi1](src/Game/OpenIGI.Game.Igi1) and [Game.Igi2](src/Game/OpenIGI.Game.Igi2) | Concrete game systems, declarations, movement, damage, scripts and save sections | IGI 1's soldier simulation and IGI 2's multiplayer objective maps |
| [OpenIGI.Sessions](src/Engine/OpenIGI.Sessions) | Hosted sessions, match scheduling, content fingerprints, dedicated command handling, replay verdicts | Validate map and mode before changing an active session |
| [OpenIGI.Host](src/Engine/OpenIGI.Host) and the presentation projects | Input, menus, client resources, cameras, audio output, visual interpolation and editor integration | Attach a new view to existing soldiers after a device reset |
| [Rendering](src/Rendering) | Device backends, frame processing, shaders and GPU resources | Upload an interpolated mesh |
| [Simulation composition](apps/OpenIGI.Simulation.Composition) | Register both games, locate installations, stage gameplay assets, run playback and verification | Open the installed edition with a matching mission and fingerprint |
| [Client composition](apps/OpenIGI.Composition) | Pair an existing simulation package with its presentation provider | Build the desktop and browser title catalogues |

`SimulationCatalog` constructs one [SimulationPackage](src/Game/OpenIGI.Game/Hosting/SimulationPackage.cs)
per game. The registration supplies factories. Keep mutable state on a session, level or playthrough.
The two game projects can be built independently of one another. Put a comparison requiring both assemblies
in [Simulation.Tests](tests/OpenIGI.Simulation.Tests) or in a client integration test.

## From files to a running mission

1. **Open an installation.** `SimulationInstallation` resolves content layers and the effective game path.
   `SimulationPackage.CreateLoop` installs the game's structural task types and numeric flow decoder.
   `SimulationTitle` registers natives, modules and services before loading the mission catalogue and tables.
   The installed profile is a fallback. Only a layout that declares `ProfileTemplate` supplies compatible
   defaults. IGI 2 loads its own configuration in its content module. Both clients can read the player's
   OpenIGI profile.
2. **Prepare the level.** [MissionPreparation](src/Game/OpenIGI.Game/World/MissionPreparation.cs) loads
   the descriptor, packs and level script. [PreparedWorld](src/Game/OpenIGI.Game/World/PreparedWorld.cs)
   asks the title's builder for placements, model bindings, ground and collision. The scene and its resources
   travel together. Prefer the level's models over common models with the same name.
3. **Choose a launch path.** A direct load and a promoted menu preview enter
   [MissionLifecycle.Activate](src/Game/OpenIGI.Game/Hosting/MissionLifecycle.cs). A preview has private
   aliases, task state and resources. Promotion transfers ownership and restores live bindings. Cancelling
   a preview releases it without starting gameplay.
4. **Build in order.** The lifecycle supplies named stages. Each game inserts its systems at the required
   points. Edits from mods apply to this fresh list. CPU stages create terrain, collision, actors and player
   state. Client observers may attach at view stages. Replacing a picture or sound stage must leave the
   corresponding gameplay inputs available.
5. **Start once.** A successful activation issues `MissionStarted(Title, MissionId, PlaythroughId)`.
   The ID advances on restart within the owning lifecycle. A failed activation releases partial state
   and unexports level variables. It emits neither a start nor an unload for the failed attempt.
6. **Step.** Advance tasks once, apply the recorded or live player command, run the game's ordered systems
   and settle the outcome. Daylight, visibility, time limits, pose history, damage, sound choices and script
   variables advance on simulation ticks. Clients can render zero or more views between ticks.
7. **Release.** `MissionEnded` reports a decision. `MissionUnloading` also covers abandonment, restart,
   map travel, title switch and shutdown. Release the level's tasks, callbacks, references and client
   resources. Restoring a checkpoint within a playthrough keeps its identity.

The scheduler targets **30 Hz** using absolute deadlines and at most ten catch-up ticks per pass. The server
uses [DedicatedSimulation](src/Engine/OpenIGI.Sessions/Dedicated/DedicatedSimulation.cs) and a real
[SimulationSession](src/Game/OpenIGI.Game/Hosting/SimulationSession.cs). A listen server and a dedicated
server share `HostedSession`. The client and the graphics-free adapter use the same mission lifecycle.
A command supplied to `Step(in TitlePlayerInput)` takes precedence over default cutscene controls.
The client samples actions and raw number keys into that command on the tick. The local and remote
players, replay and script bindings use the same command timeline even while a cutscene holds movement.
The application owns the network session across device changes. Replacing the client view detaches the
old resource and event bindings before the new client can use the live session.

```csharp
using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Hosting;
using OpenIGI.Simulation.Composition;

using SimulationSession game = SimulationInstallation.Open(
    SimulationCatalog.Igi2, gameRoot, NullLogger.Instance);
game.StartMission(11);
for (int tick = 0; tick < 90; tick++)
{
    game.Step();
}

game.ReleaseMission();
```

## Deciding what to share

Check the matching retail build and the effective files before changing behaviour. The reference reconstructions
are useful for comparing control flow. They cover different builds. The first game's EU reconstruction and
the reference executable in [CONTRIBUTING.md](CONTRIBUTING.md) have different fingerprints.

| Mechanism | Project I.G.I. | I.G.I. 2 |
|---|---|---|
| Campaign catalogue | IDs 1–14 | IDs 11–17, 21–26 and 31–36. Lower IDs include multiplayer maps |
| Ground | The mission terrain can be absent, including mission 14 | Terrain tasks and height maps describe the surface |
| Objective binding | Six rows, 25 parameters | Eight rows, 33 parameters and separate inactive-list handling |
| Numeric flow requests | 7 selects the outro, 8 the attract sequence | 7 leaves the server, 8 selects the outro, 9 the demo sequence |
| Human and weapon rules | Mission-owned rigs, guard perception and historical hit poses | Separate human tasks, inventory, aim and optional IGI 1 movement |
| Save format | Version 1 | Version 63 with its own task sections and carry-over |
| Multiplayer | Co-op and supported arena modes | Campaign co-op and supported modes on authored multiplayer maps |

For a **shared feature**, follow [ComputerObjectiveBindings](src/Game/OpenIGI.Game/Flow/ComputerObjectiveBindings.cs).
One definition supplies the common row bindings and evaluation. The title tasks set their own limits and
append extra parameters. [ComputerObjectiveBindingTests](tests/OpenIGI.Simulation.Tests/ComputerObjectiveBindingTests.cs)
checks parameter order, names, access and bounds for both. The retail references are `ComputerObjective_Open`
and `DefineComputerObjective` in the respective computer modules.

For a **game-specific rule**, follow the flow translation in [Igi2Runtime](src/Game/OpenIGI.Game.Igi2/Igi2Runtime.cs).
Both retail flow modules register the same five symbolic constants, but `Flow_RequestEvent` also accepts
numbers. Keep the mapping in the title and test a script calling the native in
[FlowRequestTests](tests/OpenIGI.Simulation.Tests/FlowRequestTests.cs). The engine dispatches the resulting action.
The original network menu's exact submenu navigation is outside the shared flow contract.

## Presentation, mods and compatibility

- A renderer samples poses and uploads resources. IGI 1's `SoldierSimulation` owns its roster, shot poses,
  corpse movement, climb motion and history. Treat every published pose as immutable. A view keeps its own
  revision and interpolation state. Mesh failures must leave hit testing and respawns intact.
- Gameplay uses the CPU scene and collision queries. The editor applies finished terrain jobs on its update.
  The HUD can extend how long a message stays visible without changing the level's completion variables.
  Audio playback may fail or be muted while logical timing, hearing and random draws continue.
- Task queries use the registered type and the current subtree. Use typed properties for concrete handlers
  and `TryGetScriptValue<T>` for declared fields that can also be supplied by mods. Registration after a
  declaration keeps the same task type and ID. A renderer must never consume a script field or apply
  pending edits while sampling a light or pose.
- [Shared mod hooks](sdk/README.md#sharing-a-mod-between-both-games) provide `BeforeAI` and paired start
  and unload events. Use typed level edits for title-only rules. The SDK's `MissionFixture.Start` uses the
  same simulation path. Platform restrictions on loading managed mod code still apply.
- Protocol 38, replay formats 1–3 and both save versions retain their distinct meanings. Replay playback
  leases the recorded settings and restores the previous settings on exit. The verifier checks build,
  gameplay files, rules, checkpoints, score and outcome. A readable tape from another build may diverge,
  particularly where earlier clients fed HUD timing into script variables. Both campaigns support recording, watching, racing
  and ranked submissions. Only completed, eligible runs can be submitted. The verifier replays the inputs
  against the matching title, build and game data before accepting a score.
- `-lockstep` ignores the automatic local editor-project overlay. Use an explicit `-content` layer to
  reproduce a modified mission. Normal interactive play still respects the editor setting.

## Focused checks

Build Release first. Set the relevant game path variables as described in the [README](README.md).
Use a separate process for each group. Run one command at a time and inspect the number of executed and
skipped cases. Keep `OPENIGI_PARITY_UPDATE` and `OPENIGI_RATCHET_UPDATE` unset for acceptance checks.

```sh
dotnet test tests/OpenIGI.Core.Tests -c Release --no-build --filter "FullyQualifiedName~Architecture"
dotnet test tests/OpenIGI.Simulation.Tests -c Release --no-build --filter "FullyQualifiedName~FlowRequestTests"
dotnet test tests/OpenIGI.Simulation.Tests -c Release --no-build --filter "FullyQualifiedName~SimulationSessionTests"
dotnet test tests/OpenIGI.Simulation.Tests -c Release --no-build --filter "FullyQualifiedName~DedicatedCampaignTests.First_game_hosts"
dotnet test tests/OpenIGI.Simulation.Tests -c Release --no-build --filter "FullyQualifiedName~DedicatedCampaignTests.Second_game_hosts"
dotnet test tests/OpenIGI.Desktop.Tests -c Release --no-build --filter "FullyQualifiedName~PresentationRecoveryTests"
dotnet test tests/OpenIGI.Parity.Tests -c Release --no-build --filter "FullyQualifiedName~DeterminismTests"
dotnet test tests/OpenIGI.Modding.Tests -c Release --no-build --filter "FullyQualifiedName~SimulationFixtureTests"
```

[verify-mission.ps1](tools/test/verify-mission.ps1) runs one scenario per process, with a 4 GiB managed heap
limit, and requires exactly one passing test in each report. The default `Simulate` scenario exercises
600 ticks and cleanup on every campaign map you select. `Outcome` and `ClientOutcome` run assisted
completion scenarios for all 14 IGI 1 missions and all 19 IGI 2 missions. `Replay` and `ClientReplay`
compare recorded runs in the independent runner and client. IGI 2 missions 21 and 31 check both paths
together. These tests run locally without contacting the public service.

`Verify` drives IGI 1 mission 1 and IGI 2 mission 15 using mouse and keyboard input. It serializes
a fresh run and replays it through the public verifier. Ambush uses a [fixed input tape](tests/OpenIGI.Parity.Tests/Recordings/README.md)
with no target coordinates or commands. The test checks the score, earned rank, objective splits,
completion tick and state digests. It then plays the verified ghost and inputs in a client
started on Hard and checks that the Easy recording reproduces exactly. Both hosts pass
the resolved difficulty to `MissionLifecycle` at each mission launch. Run the test with `./tools/test/verify-mission.ps1 -Title igi2 -Mission 15 -Check Verify`
after building the Parity tests in Release.

For IGI 2 mission 31 the same command checks that the public verifier rejects an assisted
recording and a false completion claim with only the controller inputs. The test verifier replays
the recorded interactions and compares the score, completion tick, digests and ghost splits.
`Determinism` compares client and standalone ticks. `Trace` compares recorded draw
hashes. Each accepts only missions that have a fixture.

For a low-space checkout, build just the required test project on a drive with room for its
dependencies. Reuse the same output path for the runner. Choose a fresh results directory for each run.
This example uses the parity project for a single IGI 2 comparison.

```powershell
$build = 'G:/OpenIGI/build'
$results = Join-Path 'G:/OpenIGI/checks' ([guid]::NewGuid().ToString('N'))
dotnet build tests/OpenIGI.Parity.Tests -c Release -m:1 --artifacts-path $build
if ($LASTEXITCODE -ne 0) { throw 'Parity build failed' }
./tools/test/verify-mission.ps1 -Title igi2 -Mission 11 -Check Determinism -ArtifactsPath $build -ResultsDirectory $results
```

With the standard Release output directories, omit both paths.

```powershell
./tools/test/verify-mission.ps1 -Title igi1 -Mission 1,3 -Check Replay
./tools/test/verify-mission.ps1 -Title igi2 -Mission 11,21,31 -Check Simulate
./tools/test/verify-mission.ps1 -Title igi2 -Mission 22 -Check Outcome
./tools/test/verify-mission.ps1 -Title igi1 -Mission 1 -Check Verify
./tools/test/verify-mission.ps1 -Title igi2 -Mission 15 -Check Verify
./tools/test/verify-mission.ps1 -Title igi2 -Mission 11,21,31 -Check Determinism
./tools/test/verify-mission.ps1 -Title igi1 -Mission 1,3,5,8,14 -Check Trace
```

For replay or co-op investigations filter to one mission or a pair of scenarios. Compare the first changed
command, exported variables, random state and per-tick digest before comparing individual draw calls.
Use separate profiles and save copies. A checked refusal from the server returns 1, an unchecked result 2
and a verified replay 0. Check stdout for the single JSON verdict.

For a full mission workload, use the same machine, data, settings and build options for each measurement.

```sh
dotnet run -c Release --no-build --project tests/OpenIGI.Benchmarks -- --mission igi1 1 5 450
dotnet run -c Release --no-build --project tests/OpenIGI.Benchmarks -- --mission igi2 11 5 450
```

The last two arguments specify cycles and ticks per cycle. The player walks for 90 ticks, then idles.
The report separates installation and mission load, first and repeated runs, tick times, allocations,
release cost, live managed bytes after collection and process working set. Every cycle must end on the same
tick and digest. Compare warm runs separately from first-use costs. The workload excludes GPU time.
