# Ambush controls

`Ambush.tape` holds 3,019 ticks of IGI 2 mission 15 on Easy with Modern rules.
An automated driver used game feedback to choose keyboard actions and whole mouse deltas
during recording. The regression uses the same fixed inputs on every run. It has no access to
the driver's targets or waypoints.

The route approaches the convoy, picks up the RPG, fires at the APC, holds Activate at the
keypad for 146 ticks, collects the EMP chips and heads to extraction. The mission script
determines when the run finishes.

Run the [focused check](../../../ARCHITECTURE.md#focused-checks) from the repository root
with the Release parity tests built and `IGI2_GAME_PATH` pointing to the installation's
`pc` directory.

```powershell
./tools/test/verify-mission.ps1 -Title igi2 -Mission 15 -Check Verify
```

The fixture uses `InputTapeCodec`. To replace it, start with a completed, verified run
on the same settings. Copy only the tick sequence, player input and cutscene breaks into
a fresh `InputTape` and serialize it with `InputTapeCodec.Write`. Never include game assets,
commands, marks, digests, a ghost or a score. The test records the result and digests
from a new simulation and hands the serialized replay to the public checker.
