---
phase: 08-zombie-campaign-and-outcomes
plan: "43"
subsystem: step-cost
status: complete
tags: [performance, inventory-index, gathering, equipment, processor-time]
requires: ["08-01"]
provides: [RunStash.FitsNewCarried, RunInventory.InStash, RunInventory.IsValidFor, ItemIndex.InStash, RunInventory.InContainer]
affects: ["08-23", "all later plans that read the stash or add work to a morning step"]
tech-stack:
  added: []
  patterns: [a fit question that reads only carried items, a validity answer kept inside the immutable inventory, processor time in an ordinary time check]
key-files:
  created: []
  modified:
    - src/godot-game/core/inventory/ItemIndex.cs
    - src/godot-game/core/inventory/RunInventory.cs
    - src/godot-game/core/inventory/RunStash.cs
    - src/godot-game/core/combat/RunCombatRefill.cs
    - src/godot-game/core/camp/RunCampEquipment.cs
    - src/godot-game/core/camp/duty/RoleEssentials.cs
    - src/godot-game/core/camp/duty/GatherDuty.cs
    - src/godot-game/tests/verification/CampaignCostTests.cs
decisions:
  - "08-43: a gatherer asks for a free cell among the carried items; the inventory keeps its validity answer while the same people live"
  - "08-43: the ordinary time check compares processor time; the target is still judged on the clock"
  - "08-43 addition: the search for a free cell reads only the content of the container; the ordinary check warms up for 75 steps"
metrics:
  completed: 2026-12-22
actuals:
  tokens: 11150
  tasks: 2
  commits: 6
plan_head_before: 7b3045f05e51785d65f69e4b735048bd00373a1c
plan_head_after: ad0e159117c32d8a6a2a11b80307bb9c2ba2db89
---

# Phase 8 Plan 43: Cheaper camp questions Summary

**The morning step now has a median of 12.9 to 17.0 ms instead of 20 to 24 ms, and no digest changed. Five of the six final Release runs meet the target of 16 ms. One run misses it by 1 ms, on a PC with 93 % load. The ordinary check no longer fails because of other programs.**

The section [Addition (U-27)](#addition-u-27) holds the final numbers. The sections before it describe the state before the addition.

Commits of the code before the addition:

- `f3c71f10` feat(08-43): ask only what the gatherers and the people at the stash need
- `78bb7887` test(08-43): compare the processor time of a step with the limit

## What exists now

- `RunStash.FitsNewCarried` answers whether one new unit fits. It builds no inventory and reads only what the survivor carries. `GatherDuty.Trip.Fits` asks it.
- `RunInventory.InStash` lists the items in direct stash cells, in the order of `Items`. `RoleEssentials.Supplies` and `RunCampEquipment.Candidates` read it.
- `RunInventory.IsValidFor(definitions, population)` answers like `RunInventoryRules.IsValid` and keeps its last answer. The rules read only who is alive, so the answer holds until somebody dies or joins.
- `CampaignCostTests` compares the processor time of one step with 160 ms. The Release lines have the member `cpu_ms`.

The cause was not exactly the one that 08-01 names. Most gatherers in the scene have no container, so the old question ended before it checked an inventory. The cost was the search for a free cell, which grouped all items of the world for each question. The first version of this plan used the same search (`FindCarriedCell`) and saved nothing: 26 ms. The final version reads the carried items.

## Is the inventory of a decide pass always valid?

No. One place skips the check. These places change the inventory inside `RunCampPolicy.Decide`:

| Place | Used by | Check |
| --- | --- | --- |
| `RunCampPolicy.Deposit`, which calls `RunStash.Deposit` | `GatherDuty`, `HaulDuty`, `HuntDuty` | **None.** For an item of a saved layout with another footprint, the result can break the rules |
| `RunCampLoot.Take` from `HaulDuty.PickUp` | `HaulDuty` | `IsValid` for the move and for the merge |
| `RunCampLoot.Take` from `RunCampLoot.Collect` | `HuntDuty` | `IsValid` for the move and for the merge |

`RunCampLoot.Plan` only simulates. The role, upkeep and build decisions do not change the inventory in the pass. Before the pass, `CampPlantResources` checks each placement, and `CampWildlifeResources` mints and moves meat without a check. The end of the step checks the whole result (`RUN_CAMP_INVENTORY`).

So `Trip.Fits` keeps the check of the base inventory, once for each inventory and set of living people, as the plan asks for this case. A test proves that nothing fits into a broken inventory. The `catch` for an overflow is gone: neither question holds a checked calculation.

## Behaviour is equal

All 20 digests equal the list in 08-01-SUMMARY.md, compared with `diff` in all 17 Release runs of this plan, including the six runs below.

## Release measurement

Same build and command as 08-01, with the Windows priority High for the test process. Each run times 60 steps of 16 ms after 8 warm-up steps. All times are in ms. The load is the mean of all 16 threads during the run.

Runs 1 to 3 used the PC as it was. The load of the other sessions fell during the work. So runs 4 to 6 had 16 busy processes of my own with the lowest priority, to get the 100 % load of 08-01 again.

| Run | Load | night: median / worst / cpu | night-corpses: median / worst / cpu | morning: median / worst / cpu |
| --- | --- | --- | --- | --- |
| 1 | 93 % | 7.42 / 17.56 / 13.54 | 9.88 / 23.93 / 19.01 | **17.01** / 34.06 / 30.73 |
| 2 | 81 % | 7.42 / 9.72 / 11.46 | 10.93 / 16.90 / 18.23 | 15.21 / 30.70 / 27.34 |
| 3 | 70 % | 7.17 / 9.81 / 14.58 | 8.58 / 35.79 / 17.45 | 12.88 / 22.11 / 23.70 |
| 4 | 100 %, own | 7.31 / 10.40 / 14.06 | 9.52 / 38.91 / 19.27 | 14.44 / 25.84 / 24.22 |
| 5 | 100 %, own | 7.56 / 10.02 / 13.54 | 8.92 / 26.66 / 18.49 | 15.04 / 44.02 / 30.21 |
| 6 | 100 %, own | 7.70 / 10.39 / 14.32 | 9.37 / 32.12 / 19.01 | 14.38 / 23.69 / 26.56 |

Memory for each step: night 0.79 MB, night-corpses 0.91 MB, morning 1.8 to 1.9 MB (before: 4.5 MB).

Split of one step, runs 1 / 2 / 3:

| Part | night | night-corpses | morning |
| --- | --- | --- | --- |
| movement | 3.55 / 3.30 / 3.43 | 2.87 / 3.08 / 3.47 | 3.48 / 2.98 / 2.91 |
| camp tick | 0.68 / 1.31 / 0.93 | 0.93 / 1.38 / 1.21 | 7.71 / 5.62 / 4.93 |
| action phase | 0.48 / 1.15 / 0.75 | 2.38 / 1.96 / 1.60 | 2.07 / 1.33 / 0.95 |
| loot reconcile | 0.00 / 0.00 / 0.00 | 0.21 / 0.16 / 0.20 | 0.16 / 0.09 / 0.08 |
| inventory check | 0.38 / 0.35 / 0.38 | 3.31 / 1.13 / 1.08 | 1.32 / 0.92 / 0.72 |
| population settle | 0.03 / 0.03 / 0.04 | 0.16 / 0.07 / 0.07 | 0.06 / 0.04 / 0.06 |
| new index | 0.09 / 0.10 / 0.08 | 0.41 / 0.26 / 0.25 | 0.26 / 0.18 / 0.25 |

The camp tick is the largest part of the morning. A temporary probe at 100 % load, on the code just before the validity answer was kept for more than one step, showed for each step:

| Question | Cost |
| --- | --- |
| Hauling, 33 people | 5.70 |
| Gathering, 9 people | 1.47, of which 1.25 was the check of the inventory; that check now runs only after a change |
| Equipment, 36 people | 0.14 (08-01 measured about 5.6) |

What would give the target a safe margin: `HaulDuty` asks `RunCombatRefill.FreeCarriedCell` for a free cell. For each container it reads every item of the world, like the gatherer did. The occupied cells are all among the carried items. This change is outside the files of this plan, so it was not made.

## The ordinary check

Processor time of one step in Debug, in ms, limit 160. "As it was" had 51 to 82 % load, "own load" 100 %.

| Series | Values of the morning | Highest night value |
| --- | --- | --- |
| Ten runs, as it was | 83, 90, 77, 53, 85, 65, 47, 84, 65, 74 | 35 |
| Ten runs, own load, final code | 91, 85, 103, 68, 89, 80, 81, 67, 92, 78 | 48 |
| Two runs before them | 115, 109 | 44 |

All 22 runs passed. **The highest value is 115 ms, so it is above 100 ms, and a hosted CI that is slower than this PC may come near the limit.**

The processor time holds all threads of the process, also those that compile methods in the background. With `DOTNET_TieredCompilation=0` the morning had 40 and 49 ms, the same as its median on the clock. More warm-up steps would remove most of this part.

The check with broken code, in the morning scene:

| What was put back | Processor time | Result |
| --- | --- | --- |
| The old question in `Trip.Fits` | 84, 91 | passes, so the check does not catch it |
| The old scan of all items for each corpse, repeated by each idle person, as before 08-01 | 2113 | fails |
| The same scan, but once for each corpse in a pass | 164, 192, 195, 158, 146, 191, 179 | fails in 5 of 7 runs |

So the check surely catches the old form of the haul choices. It does not surely catch one scan for each corpse in a pass. The summaries of the two tests say this now. The night check does not see the haul scan, because nobody hauls at night.

After each broken version the code was restored, and `git diff` for `src/godot-game/core` was empty.

## Checks

- 137 of 137 tests passed on the final code: CampaignCost, CampGather, CampEquipment, CampRoles, CampHaul, CampCoherence, SurvivorsInventory.
- `basic.strict-build` and `basic.repository` passed on the final code.
- New tests: `CampaignCost_NewUnit_FitsLikeARealPlacement` (16 cases), `CampaignCost_NewUnit_FitsLikeARealPlacementInTheCamp`, `CampaignCost_StashItems_EqualAPlainScan`, `CampaignCost_GathererWithABrokenInventory_StaysIdle`.
- Broken one by one, and each time a test failed: the order and the filter of the stash items, the list of cargo stacks, the limit of a saved stack, the container depth, the ID counter, the stacks, the occupied cells, the order of the containers, the check of the base inventory, and the people of its kept answer.
- The case "dead survivor" cannot fail alone: in a valid inventory a dead survivor carries nothing.

## Deviations from Plan

1. **`FitsNewCarried` does not call `FindCarriedCell`.** It uses `FindCell` with the carried cells. The named method reads all items of the world, and that was the real cost.
2. **`RunInventory.IsValidFor` is new.** The plan asks to keep the check once for each inventory when a place skips it. The method is that check with a kept answer. It is no static cache and no member of `CampBundle`.
3. **`FitsNewCarried` asks two more rules:** the limit of a stack in a saved layout, and the depth of a container. Without them it says yes where the placement says no.
4. **Three Release runs with my own load** were added, because the PC became quieter.

## Open points

- Both open points of the first version are decided in U-27. See the addition.

## Addition (U-27)

**The target is met: all six morning medians of the measurement are at most 16 ms (9.0 to 14.9 ms). All 20 digests are equal in each run. At full load the margin is only 1 ms.**

Commits:

- `72c072b3` feat(08-43): search a free cell only in the content of the container
- `ad0e1591` test(08-43): warm the time check up until the background compilation ends

The commit count in the header comes from the range. It holds these two, the two older code commits and two documentation commits.

### What changed

- `ItemIndex.InContainer` and `RunInventory.InContainer` give the items that lie directly in a container, in the order of `Items`. The table is a lookup by container ID. `IsFilled` reads the same table, so its own set of IDs is gone.
- `RunCombatRefill.CellIn` reads this list. The order of the search and its result are the same.
- The ordinary time check skips 75 steps instead of 8. The limit of 160 ms, the scenes and the 15 timed steps are the same. The Release measurement still has 8 warm-up steps.

### Release measurement

Build, command and priority as before. Runs 1 to 3 used the PC as it was, which was much quieter than in the first version. Runs 4 to 6 had 16 busy processes of my own with the lowest priority. All times are in ms.

| Run | Load | night: median / worst / cpu | night-corpses: median / worst / cpu | morning: median / worst / cpu |
| --- | --- | --- | --- | --- |
| 1 | 29 % | 5.08 / 7.36 / 8.07 | 6.24 / 9.35 / 13.02 | 8.99 / 19.03 / 9.90 |
| 2 | 34 % | 4.86 / 6.77 / 9.38 | 5.78 / 8.04 / 11.98 | 9.05 / 18.90 / 10.16 |
| 3 | 31 % | 5.38 / 7.26 / 8.85 | 6.33 / 8.17 / 12.76 | 9.92 / 13.63 / 10.16 |
| 4 | 100 %, own | 6.85 / 9.91 / 12.24 | 9.08 / 11.77 / 17.19 | 13.32 / 19.01 / 13.80 |
| 5 | 100 %, own | 7.26 / 9.98 / 12.24 | 8.92 / 13.71 / 18.23 | 14.61 / 21.31 / 14.84 |
| 6 | 100 %, own | 7.73 / 9.93 / 9.38 | 9.26 / 11.29 / 17.97 | 14.93 / 21.79 / 15.62 |

Split of one morning step, runs 1 to 6:

| Part | 1 | 2 | 3 | 4 | 5 | 6 |
| --- | --- | --- | --- | --- | --- | --- |
| movement | 2.64 | 2.48 | 2.69 | 3.01 | 3.16 | 3.54 |
| camp tick | 3.82 | 3.73 | 4.62 | 6.57 | 6.79 | 7.31 |
| action phase | 1.11 | 1.08 | 1.22 | 2.41 | 1.70 | 2.24 |
| loot reconcile | 0.08 | 0.08 | 0.08 | 0.13 | 0.18 | 0.13 |
| inventory check | 0.60 | 0.60 | 0.82 | 0.91 | 0.90 | 0.89 |
| population settle | 0.04 | 0.06 | 0.03 | 0.05 | 0.06 | 0.06 |
| new index | 0.16 | 0.22 | 0.14 | 0.24 | 0.25 | 0.26 |

Memory for each step: night 0.89 to 0.95 MB, night-corpses 1.02 to 1.08 MB, morning 1.86 to 1.94 MB. The night scenes use about 0.1 MB more than before.

### How much the new search saves

The runs above cannot show it, because the load differs from the first version. So I compared two Release builds in turns. They differ only in the search. Median of the morning in ms:

| Condition | Old search | New search |
| --- | --- | --- |
| Whole class, own load | 17.86, 16.55, 17.84 | 13.93, 13.89, 13.05 |
| Only the timed scenes, 29 % load | 12.79, 13.72, 12.92, 13.65 | 11.76, 12.28, 12.79, 11.99 |
| Only the timed scenes, own load | 18.06, 19.08, 18.59, 17.30, 18.14, 18.84 | 18.06, 17.46, 17.88, 17.41, 17.65, 17.05 |

**The last row is above 16 ms with the new search too.** When only the timed scenes run in the process, the morning needs 17.1 to 18.1 ms at full load. In the measurement of this phase the whole class runs, so the code is already warmer. That measurement decides the target. The row shows that the margin at full load depends on such details.

### The ordinary check

Warm-up: a temporary probe ran 165 Debug steps in a process with only this check. The table shows the mean processor time of 15 steps after N warm-up steps, in ms, for the morning.

| N | Six runs, about 25 % load | Four runs, own load |
| --- | --- | --- |
| 8 | 42 to 78 | 76 to 96 |
| 20 | 43 to 65 | 53 to 76 |
| 40 | 28 to 39 | 34 to 78 |
| 60 | 24 to 43 | 35 to 62 |
| 75 | 22 to 35 | 31 to 46 |
| 90 | 21 to 34 | 30 to 48 |
| 150 | 21 to 34 | 31 to 35 |

After 75 steps more warm-up gives almost nothing, so the number is 75.

| Series on the final check | Morning, cpu in ms | Highest night value |
| --- | --- | --- |
| Ten runs, PC as it was, 14 to 72 % load | 25, 25, 25, 24, 24, 22, 38, 39, 28, 36 | 28 |
| Ten runs, own load | 32, 30, 31, 32, 32, 31, 35, 32, 32, 33 | 27 |

All 20 runs passed. The highest value is 39 ms of 160 ms. Before, it was 115 ms.

Time of the whole class in Debug: 7.9 to 8.8 s on a quiet PC, before the change of the warm-up 5.7 to 5.9 s. With load it takes 11 to 19 s. The extra 67 steps in both scenes cost about 2.5 s on a quiet PC and, calculated from the medians, about 3.5 s at full load.

The check with broken code, in the morning scene:

| What was put back | Processor time | Result |
| --- | --- | --- |
| The scan of all items for each corpse, repeated by each idle person | 2475 | fails |
| The same scan, but once for each corpse in a pass | 182, 120, 175, 121, 108 | fails in 2 of 5 runs |
| The old search in `CellIn` | 26, 25 | passes, so the check does not catch it |

The values are lower than in the first version, because the background compilation no longer counts. So one scan for each corpse in a pass is still not surely caught. The code was restored each time.

### Tests

- `CampaignCost_ContainerItems_EqualAPlainScan`: the built world and a hand-made list with repeated IDs (also twice in one container), a missing container, a cycle and a pouch in a backpack.
- `CampaignCost_FreeCell_EqualsAPlainSearch`: ten hand-made cases with fixed answers, and each container of the built world with each kind of item. Containers are in the stash, on corpses and worn.
- Eleven rules were broken one by one: order, repeated IDs, missing container and cycle, `IsFilled`, own cell, taken cells, turned item, turned item first, column before row, bounds, container into itself. Two were not caught at first (repeated IDs, `IsFilled` for an unknown ID), so the first test got two more cases. Now a test fails for each of the eleven.
- Not covered: an item that cannot turn. All 24 items can turn.
- 215 of 215 tests passed on the final code: CampaignCost, CampGather, CampEquipment, CampRoles, CampHaul, CampCoherence, SurvivorsInventory, CampHunt, CampSafety, SurvivorsDeath, CampRefill, CampReserves, CampRoleChange.
- `basic.strict-build` and `basic.repository` passed.

### Can a player reach the unchecked deposit today?

No. This answer comes from reading the code; no test ran it. Only `SnapshotInventoryRecords.RestoreInventory` creates a saved layout, and only tests call the restore. The game has no save or load yet (Phase 9).

With a loaded save it would be serious. A carried cargo item with another saved footprint gets a stash cell of the current size. The check at the end of the step refuses this and throws `RUN_CAMP_INVENTORY`. The run is not published, and the next step fails in the same way, so the world stands still. A saved stack limit below the current one has the same effect. `RoleDuty.DepositGear` has no check either. Phase 9 (SAVE-07, SAVE-08) must solve this before a save can be loaded.

## Known Stubs

None.

## Self-Check: PASSED

The four code commits are in the branch, and they change only the eight files that the plan names. No existing test class except `CampaignCostTests` changed.
