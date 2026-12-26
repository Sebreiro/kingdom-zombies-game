---
phase: 08-zombie-campaign-and-outcomes
plan: "01"
subsystem: step-cost
status: complete
tags: [performance, inventory-index, haul-board, digests]
requires: []
provides: [ItemIndex, RunInventory.LootOf, RunInventory.IsFilled, HaulBoard, CampPolicyContext.Board, RunCampLoot.SourceOf, RunCampLoot.Claims, CampaignCostTests]
affects: ["all later plans of this phase that add work to a step"]
tech-stack:
  added: []
  patterns: [lookup tables inside an immutable inventory, one board per decide pass, digests as proof of equal behaviour]
key-files:
  created:
    - src/godot-game/core/inventory/ItemIndex.cs
    - src/godot-game/core/camp/duty/HaulBoard.cs
    - src/godot-game/tests/verification/CampaignCostTests.cs
  modified:
    - src/godot-game/core/inventory/RunInventory.cs
    - src/godot-game/core/inventory/RunInventoryRules.cs
    - src/godot-game/core/combat/RunDeathAndLoot.cs
    - src/godot-game/core/population/RunVitals.cs
    - src/godot-game/core/camp/RunCampLoot.cs
    - src/godot-game/core/camp/RunCampEquipment.cs
    - src/godot-game/core/camp/RunCampPolicy.cs
    - src/godot-game/core/camp/CampPolicyContext.cs
    - src/godot-game/core/camp/duty/HaulDuty.cs
    - src/godot-game/core/session/SessionRevisions.cs
decisions:
  - "08-01: item lookups read tables that live inside the immutable inventory; haul choices live in a board for one decide pass"
  - "08-01: the target of 16 ms is met at night and missed in the morning; U-20 needs a decision"
metrics:
  completed: 2026-12-22
actuals:
  tokens: 19350
  tasks: 3
  commits: 8
plan_head_before: f0a290d4f1047cb99f216f2f572d96d365dfbd16
plan_head_after: fdb2c7e9eba7842c702ad66812e70639fc383171
---

# Phase 8 Plan 01: Step cost Summary

**A night step with 100 survivors, 300 walking zombies and 500 corpses now costs 12 to 15 ms instead of about 490 ms, and no digest changed. The morning step with 500 corpses costs 20 to 24 ms and misses the target of 16 ms.**

The commit count comes from the range. It includes commits of the orchestrator. Four commits are code of this plan:

- `beea2583` test(08-01): add the large world and its digests
- `beeb0f66` feat(08-01): answer item lookups from one index per inventory
- `57badc70` feat(08-01): remove the repeated scans of a step
- `fdb2c7e9` feat(08-01): share the haul choices of one decide pass

## Behaviour is equal

The start commit of the proof is `beea2583`: it adds only the test. The final commit is `fdb2c7e9`. All 20 digests are equal in three runs. Each line is scene, step and SHA-256.

Start commit:

```text
dusk-small 1 a9295c88770a5f20f548a843b35c1d16377c08fc71a9d666d91fc55e9f9cb9d8
dusk-small 50 bfff9bbd9cdde10f865d98aa6d48451df86cd239b063d57664611f9ea9a3feef
dusk-small 100 c8c37258fa04d3bc52c5a3e77780d55a8a560f9d43044e2c5a5df5fad9e6ea3f
dusk-small 150 be62460d23280e3271186bf021eb77975575bafec78dcbc37552bc7e924f0919
dusk-small 200 de396ec3ca13dbbcc4f43c5a5fa21fa1e86ccbc89c5cf057889909f962d7771a
morning-small 1 8b9782f1de5ad840021a2d79dbda912dc948b8491a3bd4c08ec96c46346c9f7f
morning-small 50 17ce8c38257674aa20275eb86b60cf3bfd38c5416084cf53ef392af09cbe3e73
morning-small 100 a4fcfa5fb46f6cb4c908bb38a2df8cf5fee80081f630ea85652cf92fcd1790a2
morning-small 150 04e32749652ddd16404ed2a7cf35507523468c5bd518a42c34e2aa569526ef0c
morning-small 200 d2fe02f0dbcf52a536c4555e0a156136f542101738da0583d5843e576bd50b4d
night 1 787005db86b17275a94572a61390da1fc0e038166e9fa8be6f0d2e234e22fd37
night 15 d59d2824484f58303edc1b3f58a1ca00391d88adabc3cb543adef4056e04cb58
night 30 5b7ec03f6c0b886b22b114a667793464b83de9b47431b4f07dd0dcb04c741d38
night 45 df253460e2f397bf920be92a38c4c584f514040a1e5b3805f7d3fe41d9c323a2
night 60 ac8cfa85e38a4d9c6d79e6af00b2ea6bf968f21f3125f38a6632ac6b620d5eee
night-corpses 1 e920c95d895fdd63774dea1308ee8c2c12b02175d51ee02e55eb1994631946c7
night-corpses 5 6e202b9e7b673f783c8d761d9c501798bccc855560061630a7ec48f6193c6470
night-corpses 10 d8a4a70e5aa8604e2d81c0da4565db62601affe2dd69cfbaffa025f0a3f9391d
night-corpses 15 2428261d8a0062fe143e9ed9e769bbc4f39005b09c53d8dfcbfa1ca5fd39f1b5
night-corpses 20 ab25d8acc167d44477132fbcc83a34185449b7bb9a973e4ea6e20a151f3d4a55
```

Final commit:

```text
dusk-small 1 a9295c88770a5f20f548a843b35c1d16377c08fc71a9d666d91fc55e9f9cb9d8
dusk-small 50 bfff9bbd9cdde10f865d98aa6d48451df86cd239b063d57664611f9ea9a3feef
dusk-small 100 c8c37258fa04d3bc52c5a3e77780d55a8a560f9d43044e2c5a5df5fad9e6ea3f
dusk-small 150 be62460d23280e3271186bf021eb77975575bafec78dcbc37552bc7e924f0919
dusk-small 200 de396ec3ca13dbbcc4f43c5a5fa21fa1e86ccbc89c5cf057889909f962d7771a
morning-small 1 8b9782f1de5ad840021a2d79dbda912dc948b8491a3bd4c08ec96c46346c9f7f
morning-small 50 17ce8c38257674aa20275eb86b60cf3bfd38c5416084cf53ef392af09cbe3e73
morning-small 100 a4fcfa5fb46f6cb4c908bb38a2df8cf5fee80081f630ea85652cf92fcd1790a2
morning-small 150 04e32749652ddd16404ed2a7cf35507523468c5bd518a42c34e2aa569526ef0c
morning-small 200 d2fe02f0dbcf52a536c4555e0a156136f542101738da0583d5843e576bd50b4d
night 1 787005db86b17275a94572a61390da1fc0e038166e9fa8be6f0d2e234e22fd37
night 15 d59d2824484f58303edc1b3f58a1ca00391d88adabc3cb543adef4056e04cb58
night 30 5b7ec03f6c0b886b22b114a667793464b83de9b47431b4f07dd0dcb04c741d38
night 45 df253460e2f397bf920be92a38c4c584f514040a1e5b3805f7d3fe41d9c323a2
night 60 ac8cfa85e38a4d9c6d79e6af00b2ea6bf968f21f3125f38a6632ac6b620d5eee
night-corpses 1 e920c95d895fdd63774dea1308ee8c2c12b02175d51ee02e55eb1994631946c7
night-corpses 5 6e202b9e7b673f783c8d761d9c501798bccc855560061630a7ec48f6193c6470
night-corpses 10 d8a4a70e5aa8604e2d81c0da4565db62601affe2dd69cfbaffa025f0a3f9391d
night-corpses 15 2428261d8a0062fe143e9ed9e769bbc4f39005b09c53d8dfcbfa1ca5fd39f1b5
night-corpses 20 ab25d8acc167d44477132fbcc83a34185449b7bb9a973e4ea6e20a151f3d4a55
```

## Measurement

Release build with the DEBUG symbol, because the fixtures need it. Each run times 60 steps of 16 ms after 8 warm-up steps. All times are in ms.

| Scene | Before, research 8.1 | Before, this PC under load | Run 1 median / worst | Run 2 median / worst | Run 3 median / worst | Allocated for each step |
| --- | --- | --- | --- | --- | --- | --- |
| night | 83.6 | 157.81 / 198.20, 260 MB | 8.05 / 10.53 | 8.19 / 12.39 | 7.71 / 12.20 | 0.84 MB |
| night-corpses | 488 | 607.86 / 778.32, 651 MB | 12.09 / 37.58 | 13.38 / 46.13 | 14.66 / 37.41 | 0.94 to 0.97 MB |
| morning | did not finish | not measured | **19.68 / 34.38** | **23.66 / 40.84** | **20.91 / 43.98** | 4.49 to 4.52 MB |

Runs 1 and 2 used the final core before the last two tests were added. Run 3 used the final commit.

Split of one step, run 1 / run 2 / run 3:

| Part | night | night-corpses | morning |
| --- | --- | --- | --- |
| movement | 3.51 / 3.42 / 3.04 | 3.54 / 3.31 / 3.34 | 3.14 / 3.34 / 3.45 |
| camp tick | 1.67 / 1.68 / 1.90 | 3.13 / 3.02 / 3.57 | 10.01 / 13.58 / 13.24 |
| action phase | 0.84 / 0.81 / 1.14 | 2.20 / 2.29 / 2.36 | 1.69 / 2.20 / 2.43 |
| loot reconcile | 0.00 / 0.00 / 0.00 | 0.23 / 0.23 / 0.24 | 0.13 / 0.14 / 0.20 |
| inventory check | 0.32 / 0.40 / 0.34 | 0.99 / 1.69 / 1.18 | 0.95 / 1.25 / 0.94 |
| population settle | 0.06 / 0.05 / 0.04 | 0.08 / 0.10 / 0.08 | 0.06 / 0.06 / 0.05 |
| new index | 0.10 / 0.12 / 0.10 | 0.21 / 0.24 / 0.26 | 0.21 / 0.21 / 0.23 |

**The PC was never quiet.** One wait of 25 minutes for a quiet PC ended at 100 % load. During the runs csc, ffmpeg, python, Godot and VMware of other sessions used 93 to 100 % of the 16 threads. So the measurement process ran with the Windows priority High. That applies to all three runs and to the column "this PC under load". A quiet PC was not measured. It may give lower numbers, but nothing here proves that the morning would then meet the target.

## Target missed

The morning scene misses 16 ms by 4 to 8 ms. The two rounds that the plan allows are used: first the reservations were resolved once for each board, then the board worked out a source only when it is asked and a hauler planned only for items that fit.

The largest remaining part is the camp tick, 10 to 14 ms. A temporary probe of 68 steps, on almost the same code and a loaded PC, showed the mean cost for each step:

- The gatherers cost about 4 ms while they gather and about 4 ms while they are idle. `GatherDuty` asks `RunStash.PlaceNewCarried` whether one unit of food fits. This builds a new inventory and checks all of its items.
- The people who wait for equipment cost about 5.6 ms. They search the stash in every step.

What would reduce it: ask only for a free cell, as the hauler does now, and check the full inventory only when food is really placed. This changes `GatherDuty.cs`, which is not a file of this plan. U-20 asks for a new decision.

## The morning time check is not stable on a busy PC

`CampaignCost_MorningWithCorpses_StaysFarBelowTheOldCost` has the limit of 160 ms that the plan sets. In the Debug runs that passed, its median was 112 to 151 ms on a loaded PC, so the margin is small. **It failed in 7 of 16 Debug runs of the current core**, with 213 to 250 ms in the five runs where the value was read. The code was the same in the runs that passed. The plan says that the check does not fail on a busy PC. That is not true for this scene.

The limit, the median and the number of steps stay as the plan sets them. The night check never failed: 47 to 83 ms. The change of `GatherDuty` above would also give this check its margin.

## Checks

- 217 of 217 tests passed on the final commit: CampaignCost, CampHaul, CampRoles, CampWorker, CampGather, CampMovement, CampCoherence, CampSeam, SurvivorsInventory, SurvivorsDeath, CampSafety, CampEquipment, CampHunt.
- `basic.strict-build` passed on the final commit.
- `basic.repository` failed once: `runner.test.cjs` hit the 90 s limit of the tool while the PC was at 100 % load. The same check on the same code passed in the second run. It covered this summary, `STATE.md` and `ROADMAP.md`. Only this list and the self-check were written after it.
- The rules were broken one by one to see a test fail. Caught: the last worn item wins, the loot order is lost, a container around a reserved item is not claimed, the board does not follow reservations, inventory or anchors, one fit answer for all kinds. The board inventory and the fit answer were not caught at first, so two tests were added.
- Not caught, because nothing changes: without the early return for a hostile walker, `RestFor` still refuses the rest. The return only saves time.

## Deviations from Plan

1. **[Rule 1 - Bug] A null pile ID.** The new cache of checked IDs would have thrown for a null ID. It answers "not valid", as before. No test covers a null ID. Commit `fdb2c7e9`.
2. **A repeated item ID.** `CarriedBy` threw `ArgumentException` for an inventory with a repeated ID. Now the first row wins, as in `Find`. `KeepsIdentities` changed in the same way. The rules refuse such an inventory anyway.
3. **More internal members than the plan names:** `RunInventory.LootOf`, `RunInventory.IsFilled`, `RunCampLoot.SourceOf`, `RunCampLoot.Claims`.
4. **A build collision.** A repository check of the orchestrator ran in this worktree from 16:39 to 16:40 and broke one Debug build. The build was repeated. No measurement ran in that minute.
5. **The two time checks take longer than 6 s together** on the loaded PC: about 10 to 14 s.

## Known Stubs

None.

## Self-Check: PASSED

The three created files exist. The four commits are in the branch. The test file holds no `new RunPublication(`. `CampBundle.cs`, `RunPublication.cs` and all existing tests are unchanged.
