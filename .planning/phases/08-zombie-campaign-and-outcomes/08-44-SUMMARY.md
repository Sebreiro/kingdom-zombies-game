---
phase: 08-zombie-campaign-and-outcomes
plan: "44"
subsystem: step-cost
status: complete
tags: [performance, rest, hauling, routes, arrows]
requires: ["08-23"]
provides: [RunCampLoot.SourceAt, FarCrowdTests]
affects: ["all later plans that add work to a step", "changes of the rest, route or arrow rules"]
tech-stack:
  added: []
  patterns: [skip far things by whole numbers before the exact calculation, a cost ratio between two crowds in one process]
key-files:
  created:
    - src/godot-game/tests/verification/FarCrowdTests.cs
  modified:
    - src/godot-game/core/population/RunVitals.cs
    - src/godot-game/core/camp/RunCampLoot.cs
    - src/godot-game/core/camp/duty/HaulDuty.cs
    - src/godot-game/core/camp/RunCampSafety.cs
    - src/godot-game/core/combat/RunTrajectoryContact.cs
    - src/godot-game/tests/verification/CampaignCostTests.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 9816
  tasks: 3
  commits: 3
plan_head_before: 316fa8bb9b09aee087e05ef386cf4da309b5fd73
plan_head_after: 62ca215fbe616e4653c06820fa4ab537de3ef5e9
---

# Phase 8 Plan 44: Cheaper morning step with real zombies Summary

**The target of U-45 is met. `retreat-morning` and `squad-morning` have a median of 11.3 to 13.0 ms in all four final Release runs, before 18.4 to 21.8 ms. All 23 digests are equal in every run.**

The aim of 13 ms is met by all runs except one: `squad-morning` had 13.01 ms in run 1. No run was made at full load of the PC.

| Commit | Content |
| --- | --- |
| `0fb8a837` | Task 1: danger stops only for hostiles near the way |
| `795afd3b` | Task 2: haul source by ID, routes skip far hostiles |
| `62ca215f` | Task 3: skip bodies that an arrow passes |

## What exists now

- `RunVitals.AddDangerStops` skips a hostile outside the way of the step widened by the danger range.
- `RunCampLoot.SourceAt(world, sourceId)` gives one corpse or pile by its ID, or null. `HaulDuty.Trip.Fetch` asks it and sorts nothing.
- `RunCampSafety.RouteClear` is a loop that skips far hostiles by X.
- `RunTrajectoryContact.First` skips a slice when the arrow is more than 251 subunits beside the body on the same side at both ends.
- `FarCrowdTests`: the border table, three comparisons with plain copies of the old rules, and the cost ratio of a far and a near crowd.
- `CampaignCostTests` has two new methods. No line of it was changed or removed.

## Bounds of the callers of RouteClear

| Caller | Bound |
| --- | --- |
| `Permit` | `RunCampTerritory.Passable` runs first. It refuses both ends outside the travel limit of 320 u |
| `Toward` | The same |
| `CampPlantResources` | The same |
| `Clear` | Only tests call it |

So the band always fits into whole numbers, and no clamp was needed.

## Step cost

Release, one process, build and path of 08-01. Times in ms: median / worst / processor time. The load is that of the whole PC in the 5 s before the run, one value per second. During a run it was 20 to 33 %, with the run itself.

| Run | Load before | `retreat-morning` | `squad-morning` |
| --- | --- | --- | --- |
| before 1 | 11 8 16 14 26 % | **20.41** / 55.36 / 24.48 | **18.77** / 68.00 / 22.92 |
| before 2 | 9 19 7 12 15 % | **18.41** / 58.75 / 21.88 | **21.79** / 59.85 / 25.00 |
| only Task 1 | 10 8 29 35 17 % | **18.11** / 46.17 / 18.75 | **16.43** / 43.65 / 18.75 |
| after 1 | 8 7 7 7 8 % | **11.30** / 33.49 / 13.28 | **13.01** / 39.85 / 15.10 |
| after 2 | 13 33 18 24 19 % | **11.55** / 41.47 / 12.76 | **12.16** / 35.67 / 13.28 |
| after 3 | 17 23 16 16 17 % | **11.50** / 34.35 / 12.50 | **11.47** / 47.16 / 12.76 |
| after 4 | 29 20 22 29 32 % | **11.64** / 41.40 / 13.28 | **11.96** / 43.12 / 13.02 |
| control 1 | 32 24 23 22 23 % | **12.29** / 41.17 / 21.61 | **12.73** / 47.25 / 14.06 |
| control 2 | 20 21 18 21 19 % | **10.66** / 32.95 / 12.76 | **10.61** / 30.03 / 11.46 |
| control 3 | 19 23 21 27 32 % | **10.06** / 41.53 / 12.76 | **11.63** / 34.65 / 13.28 |

**The run with only Task 1 is above 16 ms.** It is a step on the way, not the final code.

**Why control runs.** The new test `CampaignCost_FarSources_StayCheap` runs before the timed scenes and steps the retreat scene. That could warm the code up and make the new numbers look too good. The control runs use the final build without the two new methods of `CampaignCostTests`, so with the same tests as before. They are not slower, so the gain comes from the code.

The other scenes:

| Run | `night` | `night-corpses` | `siege-night` | `morning` |
| --- | --- | --- | --- | --- |
| before 1 | 3.79 / 5.03 / 3.91 | 4.87 / 8.90 / 10.16 | 8.75 / 30.86 / 12.50 | 6.31 / 21.13 / 6.77 |
| before 2 | 4.00 / 5.40 / 4.17 | 4.77 / 6.75 / 9.38 | 9.16 / 34.07 / 12.24 | 6.19 / 9.76 / 6.25 |
| after 1 | 2.56 / 5.40 / 2.86 | 3.37 / 4.82 / 6.77 | 8.36 / 19.65 / 8.59 | 3.39 / 7.97 / 3.65 |
| after 2 | 1.96 / 3.72 / 2.34 | 3.19 / 7.36 / 7.29 | 7.13 / 19.02 / 8.33 | 3.53 / 15.87 / 4.17 |
| after 3 | 2.06 / 3.15 / 2.08 | 2.86 / 6.80 / 5.73 | 7.44 / 24.28 / 8.85 | 3.48 / 7.48 / 3.91 |
| after 4 | 2.00 / 4.32 / 2.08 | 3.44 / 6.03 / 7.03 | 7.48 / 43.65 / 9.64 | 3.76 / 9.02 / 3.91 |

Memory per step, before and after in MB: `retreat-morning` 9.59 and 6.98, `squad-morning` 9.71 and 7.10, `siege-night` 4.23 and 3.22, `morning` 1.65 and 1.63, `night` 1.10 and 1.09, `night-corpses` 1.24 and 1.24.

By part, before 1 / before 2 / after 1 / after 2 / after 3 / after 4:

| Part | `retreat-morning` | `squad-morning` |
| --- | --- | --- |
| movement | 2.90 / 2.77 / 0.55 / 0.52 / 0.51 / 0.56 | 3.00 / 2.80 / 0.56 / 0.49 / 0.50 / 0.50 |
| camp-tick | 4.66 / 4.89 / 1.68 / 1.79 / 1.73 / 1.98 | 4.92 / 4.92 / 1.74 / 1.82 / 2.22 / 1.74 |
| action-phase | 1.33 / 1.26 / 1.42 / 1.52 / 1.47 / 1.57 | 1.32 / 1.25 / 1.44 / 1.51 / 1.53 / 1.51 |
| loot-reconcile | 0.08 / 0.08 / 0.08 / 0.08 / 0.08 / 0.08 | 0.07 / 0.08 / 0.09 / 0.08 / 0.15 / 0.08 |
| inventory-check | 0.95 / 0.93 / 0.94 / 0.94 / 1.04 / 1.01 | 0.94 / 0.99 / 0.97 / 0.95 / 1.40 / 0.90 |
| population-settle | 0.10 / 0.11 / 0.11 / 0.11 / 0.12 / 0.11 | 0.10 / 0.11 / 0.12 / 0.10 / 0.16 / 0.11 |
| index | 0.26 / 0.25 / 0.28 / 0.24 / 0.26 / 0.32 | 0.26 / 0.23 / 0.35 / 0.24 / 0.29 / 0.24 |
| exit-and-rows | 0.13 / 0.08 / 0.08 / 0.09 / 0.08 / 0.09 | 0.08 / 0.08 / 0.09 / 0.08 / 0.14 / 0.09 |
| queue | 0.00 in all runs | 0.00 in all runs |
| choice | 0.18 / 0.17 / 0.15 / 0.13 / 0.16 / 0.15 | 0.14 / 0.16 / 0.15 / 0.12 / 0.19 / 0.15 |
| contacts | 0.16 / 0.18 / 0.17 / 0.17 / 0.17 / 0.18 | 0.15 / 0.17 / 0.18 / 0.17 / 0.18 / 0.17 |
| strikes-and-shots | 0.34 / 0.36 / 0.36 / 0.34 / 0.36 / 0.38 | 0.33 / 0.34 / 0.37 / 0.34 / 0.39 / 0.38 |
| settle | 0.32 / 0.32 / 0.29 / 0.26 / 0.29 / 0.33 | 0.32 / 0.30 / 0.33 / 0.30 / 0.35 / 0.33 |

**The dearest measured part is now the camp tick** (1.7 to 2.2 ms), then the action phase (1.4 to 1.6 ms). The parts add up to about 6 ms, so about 5.5 ms of the median are not in the table. The split runs on the state after the last step, and in both morning scenes no arrow flies then, so it cannot show the arrow flight of the timed steps. A temporary probe confirmed this: 0.00 ms in the morning scenes and 0.58 ms in `siege-night`. What the rest of these 5.5 ms is was not measured. Whoever needs more room starts there.

The scenes ran in the same order in all runs, so no `--seed` was needed.

## The checks can fail

One break at a time, Debug, then restored. `git diff` for `src` was empty afterwards.

| Break | Failed test | Value |
| --- | --- | --- |
| Rest: band 2 subunits narrower on each side | `WalkRest_EqualsThePlainRule`, `WalkRest_EndsAtTheBorder` (12 047 and 14 999) | Rest of 52 instead of 51.9993 |
| Rest: band without the way of the step | The same three | The same |
| Rest: no band | `Rules_CostFarLess...`, `rest` | 0.732 of 0.25 |
| Route: no band | `Rules_CostFarLess...`, `route` | 0.986 of 0.25 |
| Route: band 2 subunits narrower | `Route_EqualsThePlainRule` | Free instead of dangerous |
| Source: old search in `Fetch` | `FarSources_StayCheap` | 16.54 MB of 4 MB |
| Source: any kind of anchor | `LootSource_IsFoundById` | The stash is found |
| Source: any letter case | `LootSource_IsFoundById` | `RUN.PILE.901` is found |
| Arrow: skip at 249 instead of 251 | `Arrow_EqualsThePlainRule` | 10 333.3 instead of 10 000 |
| Arrow: only the start of the slice decides | `Arrow_EqualsThePlainRule`, and the cost test | No hit instead of 10 052.07 |
| Arrow: no skip | `Rules_CostFarLess...`, `arrow` | 0.530 of 0.25 |
| Haul: old scan of all items for each corpse and person | `MorningWithCorpses`, `RetreatMorning`, `FarSources_StayCheap` | 1 400 ms and 239 ms of 160, 119.85 MB |

The three equality tests and the border table also ran on the old code before each change, and passed there. So the plain copies are true to the old rules.

## Ten Debug runs in a row

`FarCrowdTests` and `CampaignCostTests`, 61 of 61 each time.

| Check | Highest | Limit |
| --- | --- | --- |
| Ratio `rest` | 0.114 | 0.25 |
| Ratio `route` | 0.127 | 0.25 |
| Ratio `arrow` | 0.174 | 0.25 |
| Memory of one decide pass | 1.24 MB | 4 MB |
| `night-corpses`, processor time | 18.75 ms | 160 ms |
| `morning` | 15.62 ms | 160 ms |
| `siege-night` | 32.29 ms | 160 ms |
| `retreat-morning` | 32.29 ms | 160 ms |

The arrow comparison has 29 530 hits in 120 000 cases, 11 484 of them at exactly 250 subunits.

## Digests

All 23 equal the present list in every Release run (2 before, 1 between, 4 after, 3 control), compared with `diff`. The list is [08-23-SUMMARY.md](08-23-SUMMARY.md) with `dusk-small` 150 and 200 from [08-11-SUMMARY.md](08-11-SUMMARY.md).

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build` on `62ca215f` | PASS |
| The 18 classes of the three tasks | 317 of 317 |
| `CampRefillTests`, `CampReservesTests`, `CampEquipmentTests` | 10, 18 and 14, none failed |
| `check.cjs --pr` on `62ca215f` | PASS, 4 of 4 |
| `basic.repository` with this summary | PASS |

Not run: the long groups, headless cases outside `--pr`, any window, a measurement at full load of the PC.

## Deviations from Plan

1. **Digests:** the plan names the list of 08-23. Two values are newer since `1b58ae5e`, so the comparison uses them.
2. **Red tests:** the plan expects four red tests (U-40). They are repaired, and none is red.
3. **Three control runs** were added, see "Step cost".
4. **More breaks than asked:** route band, kind and letter case of the source, one end of the arrow slice.
5. **`795afd3b` was committed before its strict build had passed.** The run before the commit had stopped with `GODOT_MISSING`, because the variable was not set. The strict build passed on the clean commit right after it, without a change.

## Known Stubs

None.
