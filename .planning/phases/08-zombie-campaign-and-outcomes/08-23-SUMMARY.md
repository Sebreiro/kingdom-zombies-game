---
phase: 08-zombie-campaign-and-outcomes
plan: "23"
subsystem: campaign-core
status: complete
tags: [retreat, dawn, portals, exit, snapshot, step-cost]
requires: ["08-15", "08-18", "08-20", "08-21"]
provides: [DawnRetreat, ZombieExit, FallenRows, NearestPortals.Home, RunInventory.WithoutCarriedBy, RunCampGuards.Forget, SnapshotPopulationValidation.IssuedZombie]
affects: ["08-24", "08-31", "08-33", "08-40"]
tech-stack:
  added: []
  patterns: [a source that left the run is proved by its issued ID]
key-files:
  created:
    - src/godot-game/core/campaign/zombies/FallenRows.cs
    - src/godot-game/tests/verification/ZombieRetreatTests.cs
  modified:
    - src/godot-game/core/campaign/zombies/DawnRetreat.cs
    - src/godot-game/core/campaign/zombies/ZombieExit.cs
    - src/godot-game/core/campaign/zombies/ZombieTargets.cs
    - src/godot-game/core/campaign/zombies/ContactSlots.cs
    - src/godot-game/core/campaign/zombies/ZombieStrikes.cs
    - src/godot-game/core/campaign/waves/NearestPortals.cs
    - src/godot-game/core/campaign/CampaignChecks.cs
    - src/godot-game/core/camp/guards/RunCampGuards.cs
    - src/godot-game/core/inventory/RunInventory.cs
    - src/godot-game/core/snapshot/SnapshotHistoryValidation.cs
    - src/godot-game/core/snapshot/SnapshotPopulationValidation.cs
    - src/godot-game/tests/verification/CampaignCostTests.cs
    - src/godot-game/tests/verification/CampaignDefinitionsTests.cs
    - src/godot-game/tests/verification/ZombieTargetTests.cs
decisions: []
requirements-completed: [ZOMB-08]
metrics:
  completed: 2026-12-23
actuals:
  tokens: 32700
  tasks: 4
  commits: 6
plan_head_before: c1cdf05e90a82659b900583697dc0da7bf536e7c
plan_head_after: 8a718f4a2b5caab1570b3c4ff464ab5c73eeb096
---

# Phase 8 Plan 23: Retreat at dawn and exit through the portals Summary

**At dawn every zombie that is out walks to a living portal and leaves there with its belongings. The rules are complete. The step target of 16 ms is missed in the morning with real zombies: 17.2 to 18.3 ms (see "Target missed").**

| Commit | Content |
| --- | --- |
| `da1de0b4` | Task 1: retreat, exit, sources without a row |
| `fb509a9a` | `ZombieTargetTests`: one older test of this phase adapted (U-43) |
| `4a127a4d` | Task 2: E087 to E093 and the order inside a boundary (tests only) |
| `7c9b58b2` | Task 3: rows of dead zombies without a corpse, contact and shots in retreat |
| `56d7566e` | Task 4: scenes with real zombies (tests only) |
| `8a718f4a` | `CampaignDefinitionsTests`: one older test of this phase adapted (U-43) |

## Rules

- **Destination:** `NearestPortals.Home`: the closest living portal on the zombie's side of the main building, else the closest anywhere. Exactly at the main building the side of its source counts.
- **Exit:** `ZombieExit.Apply` runs before the clock, and only in a step with time. The zombie must stand exactly at its living portal. In a step over a dusk it must have been there by the dusk. The row, record, contact, belongings and archer memory go. No corpse, death or loot stays.
- **Portal gone:** the zombie gets the next one. No living portal: every retreat ends.
- **Defense wave after the dawn:** its zombies attack. Only zombies that were out at the dawn go home.
- **On the way:** a retreating zombie strikes people in contact and shoots only in reach. A wall is a target only when it blocks the way. At a blocking wall the spitter keeps its 16 u and the archer 12 u.
- **`FallenRows`:** a dead zombie leaves the state after its corpse is gone. A corpse with items stays.
- **Source without a row:** an arrow, impact, hit or attack receipt may name a zombie that is gone. Its ID must be one that this run issued (`zombie-` with a number up to `LastZombie`). It then counts as hostile. A hit target always needs a row.

## Step cost

Release, one process, no load of our own. PC load before the runs: 2 0 1 0 3 % and 0 0 0 2 3 %. Times in ms: median / worst / cpu.

| Scene | Run 1 | Run 2 | Memory | Merge notes, section 7 |
| --- | --- | --- | --- | --- |
| `night` | 3.72 / 4.66 / 3.39 | 4.02 / 5.24 / 4.95 | 1.10 MB | 4.54 / 7.17 / 8.07 / 0.88 MB |
| `night-corpses` | 5.20 / 7.33 / 10.42 | 4.81 / 6.71 / 9.64 | 1.24 MB | 5.25 / 7.34 / 10.16 / 1.01 MB |
| `siege-night` | 8.01 / 37.66 / 10.68 | 8.03 / 28.01 / 10.68 | 4.23 MB | new |
| `morning` | 6.37 / 26.94 / 6.51 | 7.21 / 23.60 / 7.55 | 1.65 MB | 8.34 / 12.54 / 12.24 / 1.91 MB |
| `retreat-morning` | **17.24** / 59.60 / 19.27 | **18.28** / 50.99 / 19.27 | 9.57 MB | new |
| `squad-morning` | **17.22** / 44.05 / 19.01 | **18.04** / 46.12 / 19.79 | 9.69 MB | new |

An earlier run of the same scenes gave 17.55 for `retreat-morning`, 17.48 for `squad-morning` and 7.76 for `siege-night`.

By part, run 1 / run 2:

| Part | `night` | `night-corpses` | `siege-night` | `morning` | `retreat-morning` | `squad-morning` |
| --- | --- | --- | --- | --- | --- | --- |
| movement | 1.51 / 1.63 | 1.53 / 1.59 | 0.59 / 0.61 | 1.34 / 1.34 | 2.89 / 2.90 | 2.85 / 2.76 |
| camp-tick | 1.00 / 1.10 | 1.11 / 1.28 | 1.05 / 1.10 | 3.24 / 4.37 | 4.56 / 5.38 | 4.56 / 5.43 |
| action-phase | 0.44 / 0.42 | 1.08 / 0.78 | 1.28 / 1.29 | 1.05 / 0.84 | 1.31 / 1.41 | 1.27 / 1.37 |
| loot-reconcile | 0.00 / 0.00 | 0.07 / 0.07 | 0.07 / 0.08 | 0.07 / 0.07 | 0.08 / 0.08 | 0.08 / 0.08 |
| inventory-check | 0.14 / 0.15 | 0.48 / 0.47 | 0.85 / 0.82 | 0.46 / 0.46 | 0.80 / 0.89 | 0.87 / 0.85 |
| population-settle | 0.02 / 0.02 | 0.04 / 0.03 | 0.07 / 0.06 | 0.03 / 0.03 | 0.10 / 0.09 | 0.11 / 0.10 |
| index | 0.06 / 0.06 | 0.14 / 0.13 | 0.22 / 0.23 | 0.14 / 0.13 | 0.24 / 0.22 | 0.25 / 0.23 |
| exit-and-rows | 0.00 / 0.00 | 0.00 / 0.00 | 0.04 / 0.03 | 0.00 / 0.00 | 0.07 / 0.07 | 0.07 / 0.08 |
| queue | 0.00 / 0.00 | 0.00 / 0.00 | 0.00 / 0.00 | 0.00 / 0.00 | 0.00 / 0.00 | 0.00 / 0.00 |
| choice | 0.00 / 0.00 | 0.00 / 0.00 | 0.31 / 0.31 | 0.00 / 0.00 | 0.14 / 0.15 | 0.15 / 0.14 |
| contacts (`Grant`) | 0.00 / 0.00 | 0.00 / 0.00 | 0.20 / 0.19 | 0.00 / 0.00 | 0.21 / 0.16 | 0.16 / 0.16 |
| strikes-and-shots | 0.00 / 0.00 | 0.00 / 0.00 | 0.37 / 0.39 | 0.00 / 0.00 | 0.33 / 0.32 | 0.34 / 0.34 |
| settle | 0.04 / 0.03 | 0.04 / 0.04 | 0.42 / 0.42 | 0.03 / 0.04 | 0.28 / 0.29 | 0.31 / 0.30 |

The parts overlap in places (contacts is inside strikes-and-shots) and do not cover the arrow flight, so they do not add up to the step.

**The two ordinary checks** (Debug, full size, limit 160 ms): `CampaignCost_SiegeNight_StaysFarBelowTheOldCost` 3.4 s, `CampaignCost_RetreatMorning_StaysFarBelowTheOldCost` 7.0 s. Both pass.

## Target missed

`retreat-morning` and `squad-morning` miss the median of 16 ms by 1.2 to 2.3 ms. All other scenes meet it. The target, the sizes and the 160 ms are unchanged. U-20 asks for a new decision.

- **No round was made in the files of this plan.** Their parts (exit, choice, strikes with contacts, wall and control of the zombies) cost about 0.6 to 1.0 ms together. Even at zero cost the higher runs would miss.
- **Where the time goes,** from a temporary profile of the whole step: camp tick 6.9 to 7.4 ms, arrow flight with the movement of all bodies 5.7 to 6.2 ms, action phase 1.0 ms, the rest about 1 ms.
- **The dearest single cause found:** `RunVitals.AddDangerStops`. For each walking person it computes a root and two stops for each of about 290 hostiles, also for those far outside the way of the step.
- **Trial, not committed,** because the file is outside this plan. Hostiles that are farther away than the danger range plus the way of the step are skipped:

```csharp
if (Math.Abs(value: dy) > range || Math.Abs(value: hostile.Contact.X - start) > range + 1
        + Math.Abs(value: velocity) * duration)
```

| Scene | Trial run 1 | Trial run 2 |
| --- | --- | --- |
| `night` | 2.35 | 2.34 |
| `night-corpses` | 3.29 | 3.43 |
| `siege-night` | 7.51 | 7.11 |
| `morning` | 4.58 | 4.62 |
| `retreat-morning` | 14.74 | 15.65 |
| `squad-morning` | 15.39 | 14.79 |

All 23 digests are equal to those without the change. The edge tests did not run with it. **Recommendation:** a small follow-up with this change. The room is small (0.35 ms in the highest run), so it should also look at the haulers in the camp tick.

## Digests of CampaignCostTests

Equal in both runs. The 20 older ones equal the list in [08-12-SUMMARY.md](08-12-SUMMARY.md), with `dusk-small` 150 and 200 from [08-21-SUMMARY.md](08-21-SUMMARY.md). Three are new.

```text
dusk-small 1 dc667590d8ce833a2af9b0e2b3bc0b803f63a6fcb9ec10a463a66c7d1b3aa755
dusk-small 100 1b6309a5461614251d40b53fb69f6484bb5cc6b2e8f142dff05a26713be5d4d0
dusk-small 150 bd83075749b953d11f34dc7c30741d70dcf52361b05e720042b62bd6a731b97b
dusk-small 200 0db8ecae6591df5317306abb5688f48e265b9a6ac900b817c466cb7b6b1fe218
dusk-small 50 b234241189037c27df84c793d02bf5f8d1fb224992113068baafffea67b5b54f
morning-small 1 869170fd50e76ef5ff829cfa4418ce71e672dc3879716a549cc4c858ca8d0c23
morning-small 100 b0d1a7e0221db319dd7cf1fab31cf74ba28fd3b7f5a9b43c32bd5f6a61271e4a
morning-small 150 0d2c06df3400930d0f8e9f98c3fc0add3e6dbc7ca3f7214a4da2b39d591b5736
morning-small 200 dccb4671c056c75a151572a2d49d7c27404398594f7b9297ec1f478aa915df0b
morning-small 50 1e82bcbda22358301f363ef9df640a94c2edbed0428397039ffc3be33779df07
night 1 27175afaf45c9657ac920486e0dbacbb81ea05fe2491c7f9bbd3a08386df7296
night 15 2cb5d03d2b89a147aa078f1ffc8836f1a05dfc3e83eb8739a8782a5d872197d4
night 30 8806651545bbc139b0c844cd5e1ecfbbbbfed37dd75be92a396cad5fc1f1b0ec
night 45 ea63b0aa281024fb604feabff433642ae7e2df908ad4da32f818f12b7a964b40
night 60 6bf84c9444cebe4adfb00a6e7fe53701ed763284316a0ae8bff86026e2d108bf
night-corpses 1 96b0dc336f6e0fb5349857ddcea070b854fd6fb93c1b2ff193c0106d09fb3b75
night-corpses 10 ea5343f323609e7d9e4098e023e9e5ec828fbacb8eb33695984d741f79590284
night-corpses 15 002174cc4edcc9a23105eb4784dda9ea2d8bc897c12509d19ce2f63f6b3af79f
night-corpses 20 ba614fd395f0521e496c66f2d5805d5a397b48042924a06d7158b9c3f147adba
night-corpses 5 41bdadb1757f7c40bd5d98e0966683a41f8b97caf2024e650d628fbdfbbf5faa
retreat-morning 68 183605c947ba1d107d106d52850f9384076ffacb4c10ac37d7f06e9ee8fe0ca3
siege-night 68 ded96dd96a9fd3cb2fda8c7cf68982b51787a0631a7dd075ce8f472a446c28d8
squad-morning 68 091aaabcf0e78ed794dbe177157e563e85e20ff4192695abed19bd16643c63d6
```

## Tests

| Check | Result |
| --- | --- |
| `check.cjs --case basic.strict-build` | PASS on `8a718f4a` |
| `check.cjs --case basic.repository` | PASS with this summary |
| `CampaignCostTests`, `ZombieRetreatTests` | 79 of 79 |
| Release measurement | 41 of 41, twice |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests` | 19 of 19 |
| 97 session, camp, campaign and survivor classes | 1644 of 1651 on `56d7566e` |
| `CampaignDefinitionsTests` after `8a718f4a` | 25 of 25 |

The 7 failures of the broad run: the four tests of U-40, still red. `WorldInspectorTests.Native_Backstops_HaveSixIndependentOutcomes` and `Native_ValidNeighbors_RestoresAuthoredPositions` stop with `WORLD_INSPECTOR_REPORT_REQUIRED`, because they need the report of an engine run. `CampaignDefinitionsTests.Phase08_E054_QueuedWaveKeepsItsInputs` is adapted in `8a718f4a`.

**Mutations, one at a time, then restored.** For each of these at least one test failed: exit after the clock; no check for a living portal; release at the boundary or after the orders; no check of the way at a dusk; exit without time; towers in contact; shots at 12 u; the wall as no target; `FallenRows` without the corpse check, with the fatal hits kept, and at 0 ms.

**Not run:** the long groups, headless cases, any window, the case of U-42, the measurement at full load of the PC.

## Deviations from Plan

1. **Two more test files changed,** both created by this phase (U-43). 08-40 checks them.
   - `ZombieTargetTests.Choice_DeadOrRetreating_IsNotMade` is now `Choice_DeadOrRetreating_HasNoTarget`. It expected an unchanged record of a retreating zombie. Now it expects the direction and the stop at the portal.
   - `CampaignDefinitionsTests.Phase08_E054_QueuedWaveKeepsItsInputs`: the helper `SameButStops` expected every zombie to walk to the main building. Zombies in retreat now must have no target and stop exactly at their portal. The check for attacking zombies is the same, and both kinds must occur.
2. **Attack receipts** also accept an issued zombie that is gone. The plan names only arrows, impacts and hits.
3. **`ZombieStrikes.cs` changed instead of `ZombieShots.cs`,** and also `NearestPortals.cs` and `CampaignChecks.cs`. `ZombieMovement.cs` needed no change.
4. **`RunCampGuards.Forget` takes a `HashSet<string>`.**
5. **A third measured scene,** `squad-morning`: the retreat with two squads of eight archers on their way.
6. **No round of optimization and no `cheaper.txt`,** for the reason in "Target missed".

## For later plans

- **08-24, 08-31, 08-33:** a zombie ID in an arrow, impact, hit or receipt can have no row. `IssuedZombie` says whether the run made it.
- **08-33:** a retreating zombie has `TargetId` null, or the ID of the wall that blocks it. `DestinationId` is its portal.
- A test that crosses a dawn sees the zombies of the night go home. Zombies released after the dawn attack.
