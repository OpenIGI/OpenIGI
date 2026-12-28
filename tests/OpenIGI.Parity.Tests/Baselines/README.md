# Drawing trace review

Each file records 726 frames on the lockstep path through a real mission. One row contains the
hash and the number of draw records. The test compares transforms and vertex data independently
of draw order and resource handles. Use captures as a separate check on the final pixels.

## Shared runtime migration

The references at `3b3b2f910754` had already diverged from the executables at that revision.
The first mismatch was frame 52 on IGI 1 mission 14 and frame 0 on the other six missions.
The comparison below used those original executables with the same installations, frame budget
and scripted inputs as the new client. Each mission ran in a separate process. Two independent
measurements of the new client agreed on all 5,082 frames.

| Mission | Different frames against the original executable | First difference | Cause |
|---|---:|---:|---|
| IGI 1 missions 1, 3, 5 and 8 | 0 | None | All four traces matched the original executable |
| IGI 1 mission 14 | 42 | 684 | The HUD displays the next message after the script timer, independently of extra reading time |
| IGI 2 mission 21 | 590 | 136 | Ambient playback uses the sample clock even on a silent client |
| IGI 2 mission 31 | 638 | 88 | The same ambient clock rule applies here |

For mission 14, the sampled differences were two extra HUD draws with unchanged meshes.
Restoring the old three seconds of extra script time in an isolated measurement reproduced all
726 original hashes. The client can still extend display time without delaying the script.

For the two sequel missions, the first differences were the active sound list at frame 8 and
the random stream at frame 16. The renderer saw the effect later. All 3,034 early actor body
samples matched. Ending clips immediately on the silent diagnostic path reproduced the two
original traces exactly. Production uses the clip duration with or without a mixer.

## Repeat the comparison

Build Release, point `IGI_GAME_PATH` and `IGI2_GAME_PATH` at the corresponding data roots and run
the commands one at a time. [The runner](../../../tools/test/verify-mission.ps1) disables reference
updates, caps the managed heap and starts a fresh process for every mission.

```powershell
./tools/test/verify-mission.ps1 -Title igi1 -Mission 1,3,5,8,14 -Check Trace
./tools/test/verify-mission.ps1 -Title igi2 -Mission 21,31 -Check Trace
```

If a trace changes, keep the old hash file. Compare the first changed draw with the state at
the preceding tick, isolate its cause and review the affected mission before changing a reference.
