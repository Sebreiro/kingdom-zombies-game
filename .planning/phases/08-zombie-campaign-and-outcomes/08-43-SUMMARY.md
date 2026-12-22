---
phase: 08-zombie-campaign-and-outcomes
plan: "43"
subsystem: step-cost
status: complete
tags: [performance, inventory-index, gathering, equipment, processor-time]
requires: ["08-01"]
provides: [RunStash.FitsNewCarried, RunInventory.InStash, RunInventory.IsValidFor, ItemIndex.InStash]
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
    - src/godot-game/core/camp/RunCampEquipment.cs
    - src/godot-game/core/camp/duty/RoleEssentials.cs
    - src/godot-game/core/camp/duty/GatherDuty.cs
    - src/godot-game/tests/verification/CampaignCostTests.cs
decisions:
  - "08-43: a gatherer asks for a free cell among the carried items; the inventory keeps its validity answer while the same people live"
  - "08-43: the ordinary time check compares processor time; the target is still judged on the clock"
metrics:
  completed: 2026-12-22
actuals:
  tokens: 8150
  tasks: 2
  commits: 2
plan_head_before: 7b3045f05e51785d65f69e4b735048bd00373a1c
plan_head_after: 78bb7887f21bb64b710964c3879b5a873fc4b959
---

# Phase 8 Plan 43: Cheaper camp questions Summary

**The morning step now has a median of 12.9 to 17.0 ms instead of 20 to 24 ms, and no digest changed. Five of the six final Release runs meet the target of 16 ms. One run misses it by 1 ms, on a PC with 93 % load. The ordinary check no longer fails because of other programs.**

Commits of the code:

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

- The target has no safe margin at high load: one of six runs had 17.01 ms. This needs a decision (U-26).
- The check of the morning would be sharper with more warm-up steps.

## Known Stubs

None.

## Self-Check: PASSED

The two commits are in the branch, and they change only the seven files of the plan. No existing test class except `CampaignCostTests` changed.
