---
phase: 08-zombie-campaign-and-outcomes
plan: "13"
subsystem: crowd-on-screen
status: complete
tags: [zombies, rigs, performance, client]
requires: ["08-08", "08-09"]
provides: [CrowdBudget, FoundationAppearanceCrowd, "RigBodies.For(archetype, hostile)", "filled FoundationAppearance.Crowd"]
affects: ["08-25", "08-26", "08-32", "08-40", "08-42", "window drivers that count figures"]
tech-stack:
  added: []
  patterns: [pure rules beside the scene class, rigs that wait outside the scene tree, turns by the longest wait]
key-files:
  created:
    - src/godot-game/game/foundation/campaign/CrowdBudget.cs
    - src/godot-game/game/foundation/world/FoundationAppearanceCrowd.cs
    - src/godot-game/tests/verification/CrowdBudgetTests.cs
  modified:
    - src/godot-game/game/foundation/rig/RigActor.cs
    - src/godot-game/game/foundation/rig/RigBodies.cs
    - src/godot-game/game/foundation/rig/RigMotion.cs
    - src/godot-game/game/foundation/world/AppearanceCast.cs
    - src/godot-game/game/foundation/world/AppearanceTimeline.cs
    - src/godot-game/game/foundation/world/FoundationActorArt.cs
    - src/godot-game/game/foundation/world/FoundationAppearance.cs
    - src/godot-game/game/foundation/inventory/EquipmentProjectionZombies.cs
    - src/godot-game/game/foundation/inventory/FoundationEquipmentProjection.cs
    - src/godot-game/tests/scenarios/survivors-rendered.cjs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 16866
  tasks: 3
  commits: 3
plan_head_before: ac06803ad3ee76cb9acb2dfda04c95de4ba4bd68
plan_head_after: 909726559e3be1f9756ac7582b3577a370d6a6e6
---

# Phase 8 Plan 13: Many figures on the screen Summary

**Each archetype has its own body, alive and dead. Only characters within 28 u of the camera have a rig, the nearest are built first, and above 60 rigs they move in turns. 300 walking zombies in view cost 5.5 ms of processor time in a frame, and 300 striking ones 14 ms.**

| Commit | Content |
| --- | --- |
| `5c64b220` | Body by archetype, `FoundationAppearanceCrowd` owns the figures |
| `76dcfed7` | Range, build time, reuse, turns, table for the later state |
| `90972655` | Tests of the limits, judge of the window drivers |

## Rules

| Constant of `CrowdBudget` | Value | Meaning |
| --- | --- | --- |
| `NearSubunits` | 28,000 | A rig is built up to here |
| `KeepSubunits` | 30,000 | A rig that exists is kept up to here |
| `BuildMicroseconds` | 3,000 | No further rig is started after this time in a frame. One is always built |
| `EveryFrame` | 60 | Up to here all rigs move in every frame |
| `EverySecond` | 120 | Up to here every second frame, above it every third |
| `LongestWaitMilliseconds` | 250 | Longest step that a rig motion accepts |
| `LongFrameMilliseconds` (private) | 130 | Longest next frame that a waiting rig allows for |
| `PoolPerBody` | 16 | Rigs of a body that wait for reuse |

- The measurement left all limits of the plan unchanged.
- The own character, characters of other players, and everybody in a strike or a flinch move in every frame.
- Those that waited longest move first, so the turns stay even when zombies come and go.
- A body that lies still does not count for the 60 and the 120. It still gets its clothes in every frame.
- A rig without a turn gets its place and its layer. It gives no sound moment.
- The rig of a corpse is never reused.
- The own character has no rig either when it is more than 28 u from the camera, for example while the camera travels after a respawn. Nobody can see it there.

## For later plans

- `FoundationAppearance.Crowd` is filled. `Built` counts rigs of characters and bodies, `Animated` those with a turn, `Settled` bodies that lie still, `Pooled` rigs that wait. Rigs between 22 u and 28 u count as animated, but `RigActor` does not advance their tree.
- Take places from `FoundationAppearance.Drawn`. A far character has no node under `RunAppearance`.
- The tower archers of `CampArcherArt` use `FoundationActorArt` too. They are not part of the crowd and always move.
- A new archetype needs a row in `RigBodies.For`; an unknown name throws `RIG_ARCHETYPE`.

Sizes (lines / methods / fields):

| Type | Before | Now |
| --- | --- | --- |
| `FoundationAppearance` | 219 / 8 / 13 | 171 / 5 / 13 |
| `FoundationAppearanceCrowd` | new | 182 / 8 / 7 |
| `FoundationActorArt` | 84 / 4 / 6 | 119 / 6 / 6 |
| `RigActor` | 217 / 9 / 13 | 254 / 11 / 13 |
| `AppearanceCast` | 91 / 5 / 4 | 116 / 7 / 5 |
| `AppearanceTimeline` | 294 / 12 / 12 | 310 / 12 / 12 |

## Cost

**How it was measured.** Scratch copy of the game with the optimizer on, a probe scene, `--headless`, as the plan describes. The code of the copy is the code of `76dcfed7` except for one comment. Nothing else of this session ran. PC: Ryzen 7 5800H, 16 logical cores. PC load, five samples of one second just before each run: run 1 was 9, 15, 20, 12, 35 %, run 2 was 1, 1, 0, 8, 13 %. The load while the probe ran was not sampled. The copy is deleted.

```text
dotnet build .local/temp/crowd-cost/godot-game/game/KingdomZombies.csproj -c Debug -p:Optimize=true -p:RunAnalyzers=false -p:TreatWarningsAsErrors=false -nodeReuse:false --disable-build-servers
"$KZ_GODOT" --headless --path .local/temp/crowd-cost/godot-game/game --editor --import --quit
"$KZ_GODOT" --headless --path .local/temp/crowd-cost/godot-game/game res://crowd-probe.tscn --quit-after 12000
```

**Building one rig**, 20 rigs for each body, in ms. "Reuse" takes a rig from the pool. "First" is the load of the scene when a body is needed for the first time.

| Body | Run 1 median / worst | Run 2 median / worst | Reuse 1 | Reuse 2 | First 1 | First 2 |
| --- | --- | --- | --- | --- | --- | --- |
| CH-01 | 2.77 / 9.32 | 2.39 / 8.91 | 0.31 | 0.28 | 94 | 90 |
| CH-02 | 2.35 / 7.90 | 2.21 / 8.47 | 0.29 | 0.29 | 77 | 77 |
| CH-03 | 2.34 / 2.74 | 2.34 / 2.65 | 0.30 | 0.30 | 81 | 76 |
| CH-04 | 2.68 / 4.56 | 2.44 / 2.91 | 0.32 | 0.30 | 88 | 86 |
| CH-05 | 2.21 / 5.95 | 2.28 / 5.76 | 0.28 | 0.29 | 93 | 78 |
| CH-06 | 2.43 / 24.63 | 2.19 / 16.23 | 0.31 | 0.29 | 87 | 77 |
| CH-07 | 2.64 / 2.94 | 2.06 / 2.25 | 0.37 | 0.28 | 85 | 74 |
| CH-08 | 2.38 / 2.84 | 2.28 / 2.83 | 0.31 | 0.32 | 104 | 80 |

**One call of `FoundationAppearanceCrowd.Project`**, 240 frames after 60 warm-ups, in ms. All rigs stand within 15 u of the camera, and a frame is 16 ms of game time. "Mixed" is a third walking, a third dead and a third striking.

| Rigs | State | Run 1 median / worst | Run 2 median / worst | Animated | Settled |
| --- | --- | --- | --- | --- | --- |
| 60 | walk | 2.25 / 6.11 | 1.81 / 14.41 | 60 | 0 |
| 60 | settled | 0.26 / 10.49 | 0.44 / 10.11 | 0 | 60 |
| 60 | mixed | 1.93 / 18.37 | 2.39 / 9.51 | 40 | 20 |
| 60 | strike | 2.63 / 7.49 | 1.86 / 14.56 | 60 | 0 |
| 120 | walk | 2.80 / 6.34 | 3.18 / 6.99 | 60 | 0 |
| 120 | settled | 0.57 / 1.67 | 0.60 / 2.23 | 0 | 120 |
| 120 | mixed | 3.05 / 6.26 | 2.12 / 4.09 | 60 | 40 |
| 120 | strike | 5.36 / 21.51 | 4.07 / 20.33 | 120 | 0 |
| 300 | walk | 5.46 / 13.19 | 4.79 / 8.40 | 100 | 0 |
| 300 | settled | 1.86 / 2.41 | 1.84 / 2.35 | 0 | 300 |
| 300 | mixed | 6.09 / 16.84 | 6.27 / 17.55 | 134 | 100 |
| 300 | strike | 13.75 / 22.97 | 14.06 / 23.52 | 300 | 0 |

What follows from it:

- 300 rigs in turns stay below the 8 ms of the plan: 5.46 ms walking, 6.27 ms mixed.
- **300 striking zombies in view cost 13.75 to 14.06 ms**, because strikes never wait. This is almost a whole frame at 60 pictures per second. The plan asks only to report it.
- One rig needs 2.1 to 2.8 ms, so a frame builds one or two of them. Frames that built rigs took up to 36 ms at worst. The time inside these frames was not split up.
- **The first zombie of each body stops the game for 74 to 104 ms**, because its scene is loaded then. This was so before this plan. It was measured with the text scenes of the project; an exported package was not measured.

Not measured: the cost on the graphics card, which does not exist without a window. 08-40 reads it from the frame records and 08-42 in the window.

The probe also compared a reused rig with a new one over 240 frames (standing, walking, striking, dying) for all eight bodies. The last owner had other clothes, broken items, a crown, a tool and arrows. The bones differ by at most 0.00006 px, and the same layers are visible. This found an error: the first picture of a reused rig still showed the old pose, up to 6.8 px off. A second, empty step of the tree repairs it.

## Tests

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.repository` | Passed |
| `basic.headless` | Passed after each task |
| `survivors.headless`, all 7 cases | Passed |
| `camp.headless.lan.spectator`, `.safety`, `.guards` | Passed |
| 24 test classes that touch rigs, figures and sounds, Debug | 473 passed, 0 failed, 0 skipped |
| `survivors-drivers.test.cjs` | 196 passed |
| `camp-drivers.test.cjs` | 390 passed |
| `asset-bindings.cjs --check` | Passed, 180 bindings |

Twelve rules were broken once and at least one test failed for each: the body of the spitter, the edge of the range, own character first, the build time, 120 rigs, the long frame, teammates, corpses in the pool, retired figures, the later state, the longest step of a motion, and 27 u in the judge.

**Existing tests that changed:** `Bodies_MapActorsToRigs` and the body in `HostileRows_OneZombieOneBody_ReachTheGuest` (U-15). The judge `builtAppearance` skips rows that are 27 u or more from the camera (U-50). No other existing test changed.

## Deviations from the plan

1. **A rig waits a little less.** The plan compares the wait plus the last frame with 250 ms. With frames of changing length a long frame after a short one then passes 250 ms, and the test with random lengths fails. The rule now also allows for a next frame of 130 ms. A single frame that is longer than that can still pass the limit.
2. **`Time.GetTicksUsec` instead of `Stopwatch`.** The code rules forbid `Stopwatch`.
3. **`RigMotion.FlinchMilliseconds` is internal now,** so the rule for a flinch uses the same 300 ms. The file was not in the list of the plan; the outline names it now.
4. **Two more tests:** `Pool_IsBounded` and `Turns_NewOrRestored_AreDue`.
5. **`FoundationActorArt.Apply` keeps its parameters,** because the tower archers use it.

## Open points

- **08-42:** look at the first night. Each archetype loads its scene when its first zombie comes near. Recommendation: load the seven bodies when a run starts, if the stop is visible in a package.
- **08-42:** phantom steps. The wire rounds a place to 0.01 u, and a rig takes a moving character that did not change its place in a frame as blocked. This can happen to the slowest zombies above about 100 frames per second with up to 60 rigs. Measure at a high frame rate.
- **08-42:** how the turns look, zombies at the edge of the picture, reused rigs, and the case of `survivors-lan.cjs` (`succession-current`) that asks for the figure of the successor on every peer. It passes only when all cameras are within 28 u of the successor.
- **08-40 or 08-42:** `survivors.packaged` was not run. By reading, both checks hold: the own figure is the first child of `RunAppearance`, and the pool is outside it, so eight survivors near the camera give eight children.

## Known Stubs

None.

## Self-Check: PASSED
