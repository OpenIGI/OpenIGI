# MP Layout Editor

The original browser editor uses the game's overhead mesh, textures, terrain and collision plan.
The replacement Python server listens only on [127.0.0.1:8790](http://127.0.0.1:8790/#m=4).

Run these commands from the repository root on Windows with the desktop game's usual prerequisites,
the original game data available through `IGI_GAME_PATH`, and Python 3.10 or later.

```powershell
./tools/mpmaps/export.ps1
python tools/mpmaps/server.py
```

The first command generates local files in `bin/mpmaps-live`. Skip it when the maps are already there.
For a single map use `./tools/mpmaps/export.ps1 -Mission 4`. Finish exporting before opening that map.
Stop the server with Ctrl+C.

Choose a mission, zoom with the wheel and pan with the right mouse button. Use Ground or the
floor buttons to see inside buildings. Drag the tip of a spawn arrow to turn it. Moving a buy
zone also moves its spawns unless you hold Alt. Use Ctrl+Z to undo.

All fourteen multiplayer layouts live in `apps/OpenIGI.Composition/Assets/multiplayer/igi1`.
Save writes this checkout's layout and its Release desktop copy. Missions 7–14 each have
12 starts per team, two buy zones and two bomb sites. FFA and TDM share 20 separate starts
per new map, except the smaller indoor arena in mission 14, which has 16.

On mission 14, the indoor floors are part of the building. If the editor shows no floor
under the cursor, preserve the saved heights and check any moves against the game collision
geometry. Run the layout checks with the installed game data before shipping changes.

```powershell
dotnet test tests/OpenIGI.Parity.Tests -c Release --filter "FullyQualifiedName~Igi1VersusTests.Arena_starts"
```

Review the diff and playtest the changes before release.
