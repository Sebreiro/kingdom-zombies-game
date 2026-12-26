---
quick_id: 261223-m4l
row: N
title: Fix row N, the last four points of the workers' places
status: complete
completed: 2026-12-26
plan_head_before: 2a90f1c9
plan_head_after: 4cf847f4
---

# Row N of quick task 261223-m4l: the last four points of the workers' places

Work branch `feature/261223-m4l-fix-l`, merged into the task branch, start `2a90f1c9`, last commit `4cf847f4`. Tree clean.

## Commits

| Commit | Title | What it does |
| --- | --- | --- |
| `e6b5841d` | fix(261223-m4l-N): keep the worker that hammers beside a newcomer without a place | N-02 |
| `6700de7b` | fix(261223-m4l-N): find the free gap between two workers | N-03 |
| `7cd0c6d1` | fix(261223-m4l-N): give three workers from the far side of a clearing three places | N-01 |
| `9ab97785` | docs(261223-m4l-N): say what is true about the places and the longest step | N-04, section 17.9, pins |
| `4cf847f4` | test(261223-m4l-N): wait for the workers before the first long step of the night case | not in the brief, see "Not as planned" 1 |

## Items

- **N-01.** Places at a clearing are measured from the pivot (the trunk nearest to the middle). `BuildDuty` always walks toward the pivot; `WorkGround.Passed` is gone. Whether work counts is still measured from the middle. The duty asks `RunCampSafety.Permit` itself, for the middle, and passes the answer on as `CampPolicyOutcome.Permitted`, so the pivot is not judged a second time.
- **N-02.** Among those who have the work, the one nearer to the pivot goes first. A place that is free for the outer one is also free for the inner one, so neither moves. Nothing new is stored.
- **N-03.** When the 0.7 u row gives no place, a second search uses the real distance of 0.5 u only.
- **N-04.** Comment on the longest step (142 ms measured, Godot removes whole ticks, the code counts with 150 ms), other comments, section 17.9, six pinned files.

## Where the design of the brief was changed

1. **N-02, the record at the start of the step** protects for one step only: in the next step both have the work. `DecidedAt` cannot be used: only `UpkeepDuty` stamps it. "Nearer goes first" replaces both. Workers pushed away in the reviewer's grid: wall 45 of 1,606 to 0, clearing 45 of 3,886 to 0.
2. **N-01, danger.** With places down to the trunk, a worker could walk into the 12 u of a standing hostile, flee and come back, again and again. While a hostile is near the pivot the places therefore end 0.45 u beyond the middle, and the workers share a place there as before.
3. **Two from the camp and one from the far side** do not stand on both sides of the oak. The two stand at the birch (44.02 / 44.75 u), the one at the oak (50.585 u).

## Simulation (`m4l-N\port.cjs`, `normal.cjs`, `pivot.cjs`)

Example at 17 ms steps: far side 50.574 / 49.899 / 49.157 u, camp side 44.02 / 44.746 / 47.426 u, mirrored on the left. M3 example: 47.991 u. M2 example: nobody moves.

`normal.cjs`: 1,280,000 runs (32 cases of 40,000). Everywhere: without a tree 0, never at rest 0, walked back 0, farthest from the wood 0.85 u.

| Arrivals (clearings: 80,000 runs a line; buildings: 80,000) | pairs of one side under 0.45 u | of these with a free place for the last one |
| --- | --- | --- |
| all from outside, steps to 60 ms | 0 | 0 |
| buildings from outside, steps to 142 ms | 0 | 0 |
| clearing, camp side, to 142 ms | 0 | 0 |
| clearing, far side, to 142 ms | 1,349 | 5 |
| clearing, both sides, to 142 ms | 173 | 0 |
| clearing, start inside, to 60 / 142 ms | 260 / 726 | 0 / 7 |
| building, start inside, to 60 / 142 ms | 1,993 / 1,998 | 0 / 4 |

So the wish "nobody under 0.45 u while a place is free" is missed in 16 of 1,280,000 runs. In the examples looked at, only the nearer one, who goes first, had the free place. "Stood 0.4 s or longer, then walked again": 42 runs; in the examples looked at, after somebody left or crossed the oak.

`pivot.cjs`: 200,000 runs that start within 1.6 u of the oak: turned 0, never at rest 0. Without "nearer first" 201 / 102; without "only toward the pivot is walking" 302 / 234; without the second search 0 / 0.

## Tests

`CampClearingTreesTests` and `CampWorkPlacesTests`, 59 cases. Each rule switched off once:

| Rule off | Failing cases |
| --- | --- |
| Permitted flag | 4 |
| limit while a hostile is near | 4 |
| second search | 2 |
| pivot (middle instead) | 16 |
| nearer goes first | 5 |
| who has the work goes first | 4 |
| only toward the pivot is walking | 2 |
| all rules on | 0 (59 of 59 pass) |

On the N-02 commit alone only its wall case failed with the rule off; its clearing case fails with the final geometry.

Three existing expectations changed: `NoFreePlace` expects 1400 instead of 3000 (both mean "stays"; it is now the own distance); `Workers_InTheClearingAlready_FindATree` allows 0.45 u past the oak instead of the middle and runs 3500 instead of 2500 ms (the third place is farther away); the far-side positions are the new ones.

## Checks on `4cf847f4`

| Check | Result | Report | Time |
| --- | --- | --- | --- |
| `check.cjs --pr` | PASS 4/4 (`basic.pure` 2,241 of 2,241) | `5b57a2fc-d123-489c-8f6a-cbdaca62ab13` | 01:48:26 to 01:51:47 |
| `--group camp.headless` | PASS 23/23 | `0d281740-9738-4b47-a33e-ac11a3912e6b` | 01:51:47 to 02:03:53 |
| `verification.pins` | PASS 1/1 (25 of 25 obligations) | `4dd0f3d1-5a73-43fd-9fe9-ec4e75adc9ea` | 02:03:54 to 02:06:52 |
| 11 asset cases (census, data foundation, items-combat, economy, world, zombies, remaining, text catalog, compatibility, support-catalog, support-native) | PASS 11/11 | `db8d7dcb-3440-49b8-8be2-8f694220ea28` | 02:06:52 to 02:17:07 |
| `asset-bindings.cjs --check` | PASS valid=180 | - | after 02:17:07 |

Earlier runs:

| Commit | Check | Result | Report |
| --- | --- | --- | --- |
| `9ab97785` | `--pr` | PASS 4/4 | `90018cda-3c85-42af-a318-0ded43dd7cc5` |
| `9ab97785` | camp group | **FAIL 22/23**, `night-inside` | `8daec9f9-a7fe-4851-9ed5-b88e8cebb4e0` |
| `9ab97785` | camp group, nothing else of mine running | **FAIL 22/23**, `night-inside` | `fed087a2-bf8a-4e87-91f3-fae380d8002d` |
| `9ab97785` | `verification.pins` | PASS 1/1 | `44ab791b-bb05-4a64-b9b2-af83cba5ea4a` |
| `53785b32` (same tree as `4cf847f4`) | `night-inside` alone | PASS 1/1 | `611fc905-2165-43f8-af38-c9017910894e` |

## Pictures

16 pictures and one sheet for each series, looked at during the work and not kept in the repository. Hidden window, no focus; the copy is deleted.

| Series | Positions (u) | Seen |
| --- | --- | --- |
| `N01-right1-far` | 50.552 / 49.850 / 49.196 | three separate people right of and in front of the oak, all face it and swing |
| `N01-left1-far` | -50.573 / -49.880 / -49.178 | the same, mirrored |
| `N01-right1-camp` | 44.008 / 44.701 / 47.434 | two at the birch, one at the oak |

At 0.7 u the bodies are separate, but arms and backpacks overlap. From the far side nobody is at the birch. The far-side workers were put at 57.5 to 59.3 u by a fixture action that exists only in the copy; the walk from there and the work are the game's.

## Not as planned

1. **`camp.headless.night-inside` failed twice on `9ab97785`.** The case makes its first 180 s step right after the barracks stand, while the last worker still walks home. When the step comes first, it walks on for 180 s to a portal at 99 u and is not home at night.
   - Walk home: 355 to 371 ms. First step: after 424 and 391 ms in two passed runs before row N, after 335 and 338 ms in the two failed ones.
   - The worker stands at the same place at the barracks in all runs (5.1 u), so the places did not change here. Why the case reached the step earlier is not known.
   - The case now waits until the workers are at the fire. No assertion was removed. Other cases were not searched for the same pattern.
   - That a long fixture step carries a walking person on past the goal is older than row N and was left alone.
2. The first asset selection was refused (`SELECTION_CASE`: the ids need the prefix `asset-pipeline.`), twice; nothing ran then.
3. The first pictures of `N01-right1-far` were overwritten by my own failed second start and taken again.
4. Two commits have the prefix `docs(...)` and `test(...)` instead of `fix(...)`.
5. No separate strict build for each item; the test project was built after each one, the strict build is part of `--pr`.

## Changed files

`specs/0.1/initial-spec.md`; under `src/godot-game/`: `core/camp/CampPolicyOutcome.cs`, `core/camp/RunCampPolicy.cs`, `core/camp/duty/BuildDuty.cs`, `WorkFacing.cs`, `WorkGround.cs`, `WorkPlaces.cs`, `game/content/pack-index.json`, `game/content/packs/compatibility.json`, `delivery.json`, `text-data.json`, `game/content/schema/fields-foundation.json`, `fields-items-combat.json`, `tests/scenarios/camp-headless.cjs`, `tests/verification/CampClearingTreesTests.cs`, `CampWorkPlacesTests.cs`. 16 files, 303 lines added, 112 removed.

The game code did not get shorter: 117 lines added, 87 removed under `core`. `WorkGround.cs` and `BuildDuty.cs` shrank, `WorkPlaces.cs` grew by 29 lines (second search, order).
