---
phase: 07-camp-economy-and-development
plan: "22"
subsystem: camp-workers
tags: [csharp, godot, camp, workers, dispatch, orders, tier-1]
status: complete
requires:
  - phase: 07-10
    provides: "RunCampPolicy dispatcher, Context/Outcome/Apply/Walk, RunCampSafety.Permit, Build hook stubs, Phase07SafetyTests helpers"
  - phase: 07-17
    provides: "Order slot, Contributors, ReachSubunits, construction accrual, Phase07OrderTests helpers"
  - phase: 07-20
    provides: "Repair accrual from Repairing records"
  - phase: 07-21
    provides: "Clearing accrual, RunCampTerritory.Definition/ReachSubunits, ClearingRows Waiting"
  - phase: 07-14
    provides: "Changing marker, Roles.AtStash, Returning convention"
  - phase: 07-15
    provides: "NecessaryFood override, RunCampSupplies.StashX"
  - phase: 07-05
    provides: "RunProjections.CampSites"
  - phase: 07-07
    provides: "camp-role job change and recruit test helpers"
provides:
  - "Unassigned paid-work dispatch (Build.Decide) with DT-07 ranks, nearest-then-ID ties and incumbent claims capped at MaximumWorkers"
  - "Fireside return (Returning toward the stash, Idle within the 4 u stash reach)"
  - "Stale work-record cleanup after a job change (Build.Act)"
  - "D-18 Waiting on public structure Sites rows (Build.Waiting)"
  - "Edges E089 to E095"
affects: [07-24, 07-25, 07-26, 07-27, 07-29]
actuals:
  tokens: 21000
  tasks: 3
  commits: 3
plan_head_before: 7fa2db6f1bd37c6fbdbfa6b6e0e7fe1df02065d2
plan_head_after: 9c5701d14cae082a0fcfb5e7069547fd1313d145
tech-stack:
  added: []
  patterns:
    - "Duty decisions return an Outcome on the unchanged candidate; Apply's Walk stops inside the accrual reach"
    - "Incumbent claim rule: a holder counts only ordinally smaller holders, a newcomer counts every holder"
key-files:
  created:
    - src/godot-game/tests/verification/Phase07WorkerTests.cs
  modified:
    - src/godot-game/core/RunCampDuty.Build.cs
    - src/godot-game/core/RunProjections.Camp.cs
key-decisions:
  - "Workers re-choose every decision; incumbents keep claims against lower-ID newcomers; an over-subscribed seed keeps the three lowest IDs"
  - "Construction, Upgrade and Rebuild tasks need a WorkTotal (the accrual's own condition); Repair tasks need a living, completed Defense"
  - "Clearing reach uses 07-21's RunCampTerritory.ReachSubunits(Definition(...)) (one authority; no K-17 duplicate)"
  - "Structure Waiting is projected in CampSites by Kind (clearing rows keep 07-21's value); RunCampSites.Rows is untouched"
  - "Declared watch-list failure: Phase07SafetyTests.SafetyTracer_DistantThreat_LeavesTheWorkerAlone (Stage 0 seed meets the Stage 1 rule)"
patterns-established:
  - "Phase07WorkerTests helpers: Buy, Record, Site, Decision, DecideNow, Policy, SeedFrame, SeedRepair, ClearingOrder, Probe, RankCamp, Upgrading, Staffed, Walking"
requirements-completed: [NPC-07]
duration: 31min
completed: 2026-12-01
---

# Phase 7 Plan 22: Unassigned Worker Dispatch for Paid Work Summary

**Idle unassigned NPCs now pick up paid work by themselves. Each one chooses the best permitted task by DT-07 rank, then distance, then ordinal ID, with at most three claims per task. They walk to the accrual reach, build, repair or clear through 07-17's, 07-20's and 07-21's tick code, and walk back to the fireside when the work ends. A job change, a death or a lease frees the slot, and the next idle NPC resumes the same order. Structure Sites rows publish the D-18 waiting reason. Edges E089 to E095 pass. One earlier-plan test fails because of this plan's intended behavior; it is declared below and needs an orchestrator decision.**

## Performance

- **Duration:** about 31 min
- **Started:** 2026-12-01T21:16:21Z
- **Completed:** 2026-12-01T21:47:00Z
- **Tasks:** 3
- **Files modified:** 3 (1 created)

PLAN_START (Task 1 Step 0): `7fa2db6f1bd37c6fbdbfa6b6e0e7fe1df02065d2`.

## Task Commits

1. **Task 1 (tracer): dispatch, claims, walk, fireside return, structure Waiting:** `05f6520` (feat)
2. **Task 2: DT-07 ranks, repairs and clearings, Act stale-record cleanup:** `90e65c8` (feat)
3. **Task 3: edges E089 to E095:** `9c5701d` (test)

The tracer gate re-ran the Task 1 verify end to end after the commit, and it passed.

## Delivered names and signatures

No symbol was renamed. Every new symbol is internal.

**RunCampDuty.Build (RunCampDuty.Build.cs)**

- `Decide(RunCampPolicy.Context, RunPopulation.Survivor, RunCampPeople.Activity)` → `RunCampPolicy.Outcome?` (07-10 signature).
- `Act(FoundationSession.RunPublication, RunCamp.Interval)` → `RunCamp.Bundle` (07-10 signature).
- `internal sealed record PaidWork(string targetId, ActivityKind kind, long x, long reachSubunits, int rank)`.
- `Worker(RunDefinitions, Survivor)` → bool.
- `Tasks(RunCamp.Bundle, RunDefinitions)` → `ImmutableArray<PaidWork>`.
- `Rank(RunDefinitions, string)` → int, which throws `InvalidDataException("RUN_CAMP_WORK")`.
- `Claims(RunCamp.Bundle, RunDefinitions, PaidWork, Survivor)` → int.
- `Waiting(FoundationSession.RunPublication, RunCampSites.Row)` → `RunCampSites.Waiting?`.
- Private helpers: `Owned`, `Work`, `Choose`, `StructureWork`, `ClearingWork`, `Category`, `Home`, `Rest`, `Holds`, `Leased`.

**RunProjections.CampSites:** one expression changed. Each row's `Waiting` is now `row.Kind == Clearing ? row.Waiting : RunCampDuty.Build.Waiting(root, row)`, so clearing rows keep 07-21's value. Field names, order and every other member are unchanged.

## Rules as implemented

**Decide**

- It returns null unless all of these hold:
  - the survivor has `Role == InitialRole`;
  - the survivor is not marked `Changing`;
  - its record is Idle, Returning, Hauling, Building, Repairing or Clearing.
- A task is eligible when two checks pass:
  - `Permit(camp, world, x, task.X)` is null, with x the exact contact;
  - `Claims < MaximumWorkers`.
- Among eligible tasks the minimum wins, by (rank, |task.X − x| as an exact decimal, ordinal target ID).
- The chosen task gives a record with:
  - the task's kind and TargetId the task ID;
  - Stage 1 when the worker is within reach inclusive, otherwise 0;
  - Reason null, with Cargo and DecidedAt kept.
- TargetX is the task X, and the reach is the task reach.

**Claim rule.** Claims count these holders:

- other `Ordinary()` survivors that are unleased and in the initial role;
- with a record of the task's kind on its target and Reason null.

An incumbent, whose own record already holds the claim, counts only holders whose ID is lower by `string.CompareOrdinal`.

**Rank table (DT-07 `unassignedPriority` index).**

| Rank | Entry | Tasks |
| --- | --- | --- |
| 0 | paid-main-repair | Repair on Main |
| 1 | paid-outer-wall-repair | Repair on a completed, living wall whose contact X equals `CampBorders.left` (left of main) or `.right` (right of main) |
| 2 | other-paid-repair | Every other Repair |
| 3 | paid-construction-upgrade | Construction, Upgrade and Rebuild |
| 4 | paid-clearing | Clearing |

Corpse hauling and fireside idle produce no task.

**Task eligibility**

- A Building task needs a living Defense and a non-null WorkTotal. This is the accrual's own condition, so a seeded Upgrade without a WorkTotal, such as 07-07's `MainTier`, is never staffed.
- A Repairing task needs a living, completed Defense.
- A Clearing task needs an uncleared clearing, a Clearing order with a WorkTotal and a DT-09 definition.

**Reach sources**

- `RunCampSites.ReachSubunits`: 3 u for walls and towers, 4 u for main, and 3 u local reach for unauthored IDs.
- Clearings use **07-21's `RunCampTerritory.ReachSubunits(Definition(...))`**, the 6 u extent. This is the 07-21 branch, so only one clearing-reach authority exists and no K-17 merge is needed for the reach.

**Home (fireside return)**

- Idle and Hauling records return null.
- Within `Roles.AtStash`, the record becomes Idle with no target and no intent.
- A Returning record whose intent already equals sign(StashX − x) returns null.
- Anything else becomes Returning toward `StashX` with reach 0.

**Act.** On an authored territory, a survivor that is unleased, not in the initial role and holds a Building, Repairing or Clearing record gets an Idle record (cargo kept) and its intent removed. When nothing changes, Act returns the same instances.

## Step 0 watch list

The plan's grep matched these files: CampSeam, CampTab, CampWire, Clearing, Order, Population, Rebuild, Repair, Safety, Structure and Upgrade tests. These listed methods seed work records or orders in an authored session and then Step:

- Phase07OrderTests: `Phase07_E117_FramesStartAtQuarterAndCompleteFull`.
- Phase07SafetyTests:
  - `SafetyTracer_ThreatenedExteriorWorker_FleesHomeWithCargo`
  - `SafetyTracer_DistantThreat_LeavesTheWorkerAlone`
  - `SafetyEscape_BlockedEitherWay_Defends`
  - `SelfDefense_EscapeBlocked_StrikesUntilTheEscapeOpens`
  - `SelfDefense_EscapeOpen_NeverStrikes`
  - `SelfDefense_FleeingCivilian_StaysDamageable`
  - `Nightfall_ExteriorCivilian_RetreatsWhileInteriorTaskContinues`
  - `Warriors_DangerAndNightfall_KeepCombatDuty`
  - `ActionPhase_NoDefender_KeepsStepShape`
  - `Phase07_E087_InterruptionsCommitOnce`
  - `Phase07_E088_ControlRacesAndSimultaneousThreatsConverge`
- Phase07ClearingTests seeds clearing work only in plain sessions, which run no policy.

Every Phase 7 class was run after Task 1 (450 tests) and again in `--pr`. Exactly one watch-list method fails.

### Declared watch-list failure (blocks `--pr`; needs an orchestrator decision)

- **Method:** `Phase07SafetyTests.SafetyTracer_DistantThreat_LeavesTheWorkerAlone`.
- **Failing assertion (Phase07SafetyTests.cs:76):** `people.ActivityOf(survivorId: Worker).ShouldBe(expected: seeded.ActivityOf(survivorId: Worker))`.
- **Cause:**
  - The amended seed (`SeedWorker(x: 50_000, order: true)`) gives survivor-02 a Clearing record on right.clearing.1 with **Stage 0**, although the worker stands inside the 6 u extent.
  - The dispatcher keeps the same task, target, cargo, reservation and position, but writes **Stage 1**. That is this plan's arrival convention: E089's truth says "gets Stage 1".
- **Evidence:** with Stage forced to 0, the method passed locally. That experiment was reverted and never committed.
- **Fix options:**
  - seed Stage 1 in `SeedWorker` for an in-reach Clearing record;
  - or compare the record without Stage.
- **Why I did not edit it:** the orchestrator prompt reserves Phase07SafetyTests.cs. Ledger row K-07 (07-29) holds the later fix.

## Tracer timing

The 07-10 model held:

- Step 1: dispatch.
- Step 6: arrival at −23 000, the first +3 worker-seconds, Workers 3 and Waiting null.
- Step 12: completion at WorkDone 20.
- Return: 3 u per Step back to −2 000, where the next decision gives Idle.

## Seed shapes (B-15)

- **Frame (`SeedFrame`):** sets the authored structure's Order to Construction, tier 1, Paid 20 for a wall or 40 for a tower, WorkTotal 20 or 30. It replaces the Defense row with a living, uncompleted frame at a quarter of the maximum (wall 250, tower 300).
- **Repair (`SeedRepair(id, health)`):** sets CompletedTier and LastCompletedTier to 1 and a Repair order with tier 1, the DT-10 fee (main 50, wall 10, tower 20), WorkTotal null and WorkDone 0. The Defense is completed and living at `health` with the tier-1 maximum (600, 250 or 300).
  - Rank seeds: main at 300 of 600; walls and the tower at 10.
- **Clearing (`ClearingOrder(ordinal)`):** Kind Clearing, TargetTier = ordinal, Paid 15/25/35, WorkTotal 30/45/60, WorkDone 0.
- **Main Upgrade (`Upgrade`):** tier 2, Paid 200, WorkTotal 90.
- **Unauthored probes:** tower frames `probe.a` at +2 001 and `probe.b` at −18 000, for the 10 000 versus 10 001 split.

## Deviations from Plan

1. **[Rule 3] The equal-distance tower check moves survivor-02 to contact 0 and Steps once before the frames are seeded.** At the stash, 07-15's Equipment hook decides an Idle survivor first: it is an override slot ahead of the work duty, with its 20 s gate. The `Arrive` helper uses the same pre-Step for its 4 000 and 4 001 main cases.
2. **E092 food witness.** At Health 60, one berry (+8) feeds the builder inside a single Step, because 07-15's Act turns it Idle once fed. The Eating decision is therefore asserted on an uncommitted `RunCampPolicy.Decide` pass (`Policy` helper). After the committed Step, the berry is gone and the builder is not Building; it is dispatched back to the same order within the following Steps.
3. **E094's "unrelated publish" is an inventory publish (`Phase07RecruitTests.Fund`).** camp-view is a gf/ wire request that is not reachable from Core Tier-1 tests.
4. **E095's builder death uses a right.clearing.1 Clearing worker.**
   - Why: hostile arrows hit wall and tower frames before survivors standing at them (07-17's E115 shape), and a clearing has no Defense row.
   - Setup: the archer stands at +63 000, 13 u from the clearing, and the worker's health is seeded to 22, the arrow damage.
5. **E095's lease race** runs twice, once with the Step task started first and once with the Respawn task started first.
   - Seeding: before seeding, the Respawn draw is predicted with the Phase06SuccessionTests ReplayRandom pattern, and the predicted survivor is seeded as one of the three main-upgrade builders.
   - Assertions: these hold in either host order. The leased survivor is the predicted builder and is not in Contributors after the next Step. The next idle unassigned NPC takes the slot. The order keeps its terms, its work never decreases, and no new order or payment event appears.
   - Host order: the test does not record which order committed first.
6. **[TDD note]** Tests were committed together with the implementation, because the hooked strict build rejects test code that does not compile (as in 07-01 to 07-21).

**Task 3 defect fixes in RunCampDuty.Build.cs:** none.

## Verification

- **Per task:** `check.cjs --case basic.strict-build` passed. DLL runs with `PHASE1_ROOT` set:
  - Phase07WorkerTests: 4, then 10, then 17 tests, all passing.
  - Phase07RolesTests (26), Phase07GatherTests (13) and Phase07ReservesTests (17) passed.
  - CampWire, Order and Structure passed.
  - Phase07SafetyTests: 21 of 22, failing only the declared method.
  - E095 was re-run five times and passed each time.
- **Plan close at revision `9c5701d`:**
  - **Free space:** checkout drive 117.7 GiB, profile drive 12.5 GiB.
  - **`node src/godot-game/tools/game-tests/check.cjs --pr`:** invocation `9a904803-73b4-4c45-8d77-566612b4f319`, **exit 1**, FAIL 3/4. basic.strict-build, basic.repository and basic.headless passed. basic.pure ran 677 tests: 676 passed and 1 failed, the declared `SafetyTracer_DistantThreat_LeavesTheWorkerAlone`. It is not a pre-existing failure, so under the plan's rule it **blocks** until the orchestrator decides.
  - **Partial edge census:** the `edge-check.cjs 7` wrapper exited 0. E089 to E095 were discovered, 23 other edges remain missing for later plans, and there was no UNEXPECTED or DUPLICATE edge.
  - **Acceptance greps:**
    - five rank literals;
    - UnassignedPriority 1, RUN_CAMP_WORK 1, CampBorders 1, `Permit(` 2, MaximumWorkers 1, `RunCampSites.ReachSubunits(` 1, clearing reach 1;
    - publish, order-edit and role-literal greps 0;
    - projection `Build.Waiting(` 1;
    - edge methods 7.
- **Cleanup:** `.local/runs/game-tests/9a904803-…/basic.headless/4a604450-…/imported-game` was deleted with `workspace-cleanup.cjs --apply --path`. Reports were kept.
- **Reproduce the declared failure:** `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-method "*SafetyTracer_DistantThreat_LeavesTheWorkerAlone"`, with `PHASE1_ROOT` set to the worktree root.

## Known Stubs

None.

## Activity conventions

| Kind | TargetId | Stage |
| --- | --- | --- |
| Building, Repairing | structure ID | 0 while walking, 1 within reach |
| Clearing | clearing ID | 0 while walking, 1 within reach |
| Returning (fireside) | null | becomes Idle at the stash |

## Hand-offs to later plans

- **07-20 (same wave).** Repairing records written here carry TargetId the structure ID, no Reason, and a position within `ReachSubunits`. Repair accrual must set `Order.Contributors` from the counted workers, because Workers and therefore Waiting read it. Seeded repairs in Phase07WorkerTests tolerate health gain.
- **07-21 (same wave).** Clearing records carry TargetId the clearing ID and stop within the DT-09 extent (6 u). Clearing rows keep their own Waiting with the identical rule. 07-29 is the final authority for both same-wave duplicates: it folds the Waiting rules into one helper (ledger row K-06) and merges the clearing reach after an equivalence test (ledger row K-17).
- **07-19 (same wave).** `Build.Decide` runs before `Haul.Decide`. It yields on Idle and Hauling records with no permitted paid task, and on Returning records that are heading home. A permitted paid task takes over an unassigned Hauling record with its Cargo kept, as 07-19's hand-off allows: 07-19's Reconcile releases the dropped loot reservations, and Haul.Decide delivers the cargo once the worker is idle again. Returning (fireside) records of unmarked unassigned workers may be treated like Idle by Haul.Decide.
- **07-24 (site panel).** Show `Sites.Waiting` with the D-18 copy (Worker → "Waiting for an unassigned worker.", Danger, Night, Route) and Workers. A row with Workers above 0 has Waiting null.
- **07-25 (world cues).** Work bar when an order has Workers above 0; waiting marker when an order has Workers 0 (Waiting non-null).
- **07-26 (hardening).**
  - Reject, on restore, an order whose Contributors exceed `Jobs.Work.MaximumWorkers`. 07-01 left contributor counts against configuration to this plan, but `RunCampSites.cs` and `RunCampTerritory.cs` belong to 07-20 and 07-21 in wave 6.
  - Prove guest projection of `Sites.Waiting` (B-18), and whole-camp coherence with workers mid-walk.
  - The fold of `RunCampDuty.Build.Waiting` and 07-21's clearing-row rule into one helper is not 07-26's: 07-29 owns it (ledger row K-06).
- **07-27 (headless).** Re-verify the production priority with purchased orders: main repair over outer-wall repair over construction over clearing. Re-verify the dispatch-to-accrual chain for repair (10 health per worker-second) and clearing. Step at most 1 s while workers walk.
- **07-29 (review).** Review any declared watch-list failure (outline deviation 4) and fix the stale seed in its owning class (K-07). 07-29 also owns the two single-authority merges of this plan's same-wave duplicates: the site Waiting rule (K-06) and the clearing reach (K-17), which it pins with an equivalence test before merging into one helper.

Note on K-17: the 07-21 branch ran, so the clearing reach already has a single authority. Only the K-06 Waiting fold remains a duplicate.

## Self-Check: PASSED

- FOUND: src/godot-game/core/RunCampDuty.Build.cs, src/godot-game/core/RunProjections.Camp.cs, src/godot-game/tests/verification/Phase07WorkerTests.cs.
- FOUND commits: 05f6520, 90e65c8 and 9c5701d, all ancestors of HEAD.

## Orchestrator-authorized fix

The orchestrator resolved the declared watch-list failure with a test-only fix in commit `98c27a2`. No production code or other test changed.

- **Cause.** `Phase07SafetyTests.SafetyTracer_DistantThreat_LeavesTheWorkerAlone` seeds survivor-02 at 50 000 subunits, inside the 6 u reach of `right.clearing.1`, with a Stage 0 (walking) Clearing record. The 07-22 dispatcher correctly writes Stage 1 (working) for a worker already in reach (edge E089). It keeps the task, target, cargo, reservation and position.
- **Fix.** The test now seeds that worker's record at Stage 1, the true steady state that the test claims the distant stand-in leaves alone. `SeedWorker` and every assertion in the method are unchanged. The comparison still covers the whole record, including Stage.
- **Gates at revision `98c27a2`:**
  - The strict build (`dotnet build KingdomZombies.slnx ...` from `src/godot-game`) passed with 0 warnings and 0 errors.
  - The DLL run `--filter-class *Phase07SafetyTests`, with `PHASE1_ROOT` set, passed 22 of 22 tests.
  - `node src/godot-game/tools/game-tests/check.cjs --pr` on a clean tree used invocation `220c1474-abba-4417-aef7-7fd4ef74704c`. It **exited 0** and passed 4 of 4 checks: basic.strict-build, basic.repository, basic.pure (677 of 677 tests) and basic.headless.
- **Cleanup.** The `imported-game` folder of that run was deleted with `workspace-cleanup.cjs --apply --path`. Reports were kept.
- **07-29 (K-07).** This stale seed is now fixed, so the 07-29 hand-off above no longer applies to it.
