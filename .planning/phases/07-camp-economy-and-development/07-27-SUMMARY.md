---
phase: 07-camp-economy-and-development
plan: "27"
subsystem: game-tests
tags: [scenarios, headless, catalog, fixture, camp]
status: partial
requires:
  - phase: 07-camp-economy-and-development
    provides: "07-04 hub rows and phase07-drivers.test.cjs; 07-09 campClock/campCues; 07-11 camp fixtures; 07-13/07-18/07-24 campWindow and control paths; 07-14 to 07-19 duties"
provides:
  - "impact.phase07, groups phase07.headless/solo/lan, run groups phase07.headless, phase07.headless.lan, phase07.solo, phase07.lan, phase07.lan.four-player"
  - "seven required owner-7 rows phase07.headless.{clock, sales, roles, gathering, hunting, safety, hauling} (phaseEnd true)"
  - "phase07-headless.cjs: nextStep/STEP_BOUNDS, advance, waitCamp, stream, ledger, cueEntries, convergence, enter, join, campAction, withdraw and camp-window helpers"
  - "camp-name fixture-attack with an optional Survivor aim (DEBUG, RunCombatFixture.cs)"
  - "07-SCENARIOS.md with all eight sections"
affects: [07-28, 07-29, 07-30, 07-31]
tech-stack:
  added: []
  patterns:
    - "Incremental frame stream reduced per frame (compact) so long spans stay small"
    - "Recruit-then-assign for every role change (opening survivors idle outside the main-building reach)"
key-files:
  created:
    - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
    - src/godot-game/tests/scenarios/phase07-headless.cjs
    - src/godot-game/tests/verification/Phase07ScenarioFixtureTests.cs
  modified:
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
    - src/godot-game/core/RunCombatFixture.cs
key-decisions:
  - "07-27: headless rows carry phaseEnd true (OQ5); rendered phaseEnd stays 07-28's"
  - "07-27: every scenario role change goes to a fresh recruit, because the opening survivors idle at -8 u outside the 4 u main-building reach and are never sent home"
  - "07-27: the opening dawn has no Dawn CampEvent (07-09); the clock row asserts one Nightfall and one day-2 Dawn, each with one AU-20 cue"
requirements-completed: []
actuals:
  tokens: 60000
  tasks: 2
  commits: 4
plan_head_before: 6c2b7723f5d62ed414b9bf258b8ddd87f5d1f8c7
plan_head_after: 9bbd662c13418eb37dc2df1a8cadd361fc78c2c7
duration: 3h
completed: 2026-12-02
---

# Phase 7 Plan 27: Phase 7 headless scenarios — PARTIAL (Tasks 1–2 of 4)

**Status: partial checkpoint.** Tasks 1 and 2 are committed: the Phase 7 impact, groups and run groups, `07-SCENARIOS.md`, the solo headless driver, the camp-name fixture trigger and seven required rows, of which six pass headless. Tasks 3 (camp-works mode and the five structure rows) and 4 (the four-peer LAN driver and rows) are not started. Two product behaviors found by the rows need an orchestrator decision (Findings).

## Accomplishments

- **Task 1, tracer (a742e1c).** `impact.phase07` (the eight planned paths), groups `phase07.headless`, `phase07.solo`, `phase07.lan` and run groups `phase07.headless`, `phase07.headless.lan`, `phase07.solo`, `phase07.lan`, `phase07.lan.four-player`. Row `phase07.headless.clock`. `phase07-headless.cjs` with `nextStep` (`STEP_BOUNDS`), `advance`, `waitCamp` (`CAMP_WAIT`), `ledger` (`CAMP_EVENT_CONFLICT`), `cueEntries`, `convergence` (`CAMP_CONVERGENCE`), `reset` (`CAMP_RESET`) and `budgetMs` (`HEADLESS_BUDGET_SELECTION`, `HEADLESS_BUDGET_CASE`). `07-SCENARIOS.md` with eight H2 sections. Eight new Node tests. Tracer gate: `--case phase07.headless.clock` re-run green before expansion (ff934d85, PASS 1/1).
- **Task 2 RED (5e18f6a).** `Phase07ScenarioFixtureTests` with five `CampTrigger_*` methods (ten cases). RED evidence: 5 failed, 5 passed; each failure is the target assertion (the camp names returned InvalidAction instead of Accepted), not a build or load fault. The xUnit MTP console format has no classifier adapter, so the semantic assessment is recorded here.
- **Task 2 GREEN (b53470a).** `RunCombatFixture.Trigger` accepts `fixture.camp.melee` and `fixture.camp.ranged` only in camp modes; private `CampAim(root, request)` aims at the local survivor when `Survivor` is absent, at a living non-hostile named survivor otherwise, and returns null (InvalidAction) for anything else; a `Survivor` member with the melee stand-in is InvalidAction. Phase07ScenarioFixtureTests 10/10, Phase06FixtureTests 9/9, Phase07CampFixtureTests 42/42.
- **Task 2 rows (9bbd662).** Rows sales, roles, gathering, hunting, safety and hauling, with the delivered choreography in `07-SCENARIOS.md`.

## Gates

| Gate | Revision | Invocation | Result |
|---|---|---|---|
| `node --test catalog.test.cjs phase07-drivers.test.cjs` | 9bbd662 | n/a | 71 pass, 0 fail (before: 63; 07-04's HandoffActivation and hub tests kept) |
| `check.cjs --list` | 9bbd662 | n/a | exit 0, no CATALOG_ error |
| `check.cjs --case phase07.headless.clock` | a742e1c tree | ff934d85-489e-4960-8db4-6b1968c71884 | PASS 1/1 (2 966 ms; 37 steps, none above 1 000 ms within 5 s of an edge) |
| `check.cjs --case basic.strict-build` | Task 2 | 4eb6f6fe | PASS 1/1 |
| Phase07ScenarioFixtureTests / Phase06FixtureTests / Phase07CampFixtureTests | b53470a | n/a | 10/10, 9/9, 42/42; 0 failed, 0 skipped |
| `check.cjs --case` sales,roles,gathering,hunting,safety,hauling | b53470a + row edits | 17d1d37f-356a-4038-868d-78b5a96cb438 | **FAIL 5/6**: sales 7 341 ms, roles 2 558 ms, gathering 6 653 ms, hunting 8 898 ms, safety 5 704 ms pass; hauling fails (Finding 2) |
| `check.cjs --group phase06.headless` | same tree | 89326678-a78b-4883-948f-b002641b9ebd | PASS 6/6 |

No game window opened. No rendered group, rule suite, `--phase-end`, `--pr` or binding writer ran.

## Findings for the orchestrator

1. **Opening survivors cannot take a role.** The eight starting survivors stand at −8 u; the main-building (stash) reach is 4 u, and the fireside return leaves Idle records alone (`RunCampDuty.Build`, "Idle and Hauling records are left alone"). `camp-role` on any opening NPC therefore returns NotAtMainBuilding until the NPC happens to work and return (for example as a hauler). The rows work around it with recruits. If the product should send idle unassigned survivors to the fireside, that is a 07-22/07-14 change outside this plan.
2. **Hauled corpse boots unaccounted (hauling row fails).** After the player dies at −27 u and two haulers carry its items to the stash, the outfit shirt and trousers (Ids 1, 2) and the money stack are in the stash, but the boots (Id 3, IT-17) are in no listed place: not in the source corpse, the stash (both pages and page-1 containers), either hauler or the successor. The stash census also lists the haulers' own outfit Ids 4–9 while the hauler views list them too, so the census itself may be wrong (stale external view or a page-2 container). Needs investigation before 07-31; the row stays required and failing.
3. **Hurt gatherer does not eat.** After two 22-point hits (56 health, below the 60% threshold) the gatherer kept gathering; no Eating or RestockingFood row appeared and the stash food gain equals the harvest (24 berries, 12 fruit), so no carried item was eaten before the delivery. A Tier-1 probe (not committed) showed an idle hurt survivor does make a RestockingFood trip. The gathering row records `eaten: 0` and does not assert the meal.

## Deviations from Plan

1. **[Delivered behavior] Opening dawn has no Dawn CampEvent.** The clock row asserts one Nightfall and one day-2 Dawn (each with one AU-20 cue) instead of an opening Dawn cue. The opening dawn's plants and 18 animals are asserted directly.
2. **[Delivered behavior] Recruit-then-assign** for every role (Finding 1); roles withdraws two stacks.
3. **[Delivered behavior] Sales all-stock-zero view** keeps the food selected with Quantity 0 and Feedback `camp.food.empty.selected` (not `Food` null).
4. **[Delivered behavior] Roles.** Hunters equip on a RestockingArrows visit, leave kills to haulers and stay in the field; the unassigned change is made on a bow-holding hunter at the main building (not a Delivering one); Depositing is not published (07-14); club check is conservation because automatic gear upgrades hand out further clubs.
5. **[Delivered behavior] Gathering** fires before the first delivery (the gatherer empties every reachable plant first); meal not asserted (Finding 3).
6. **[Delivered behavior] Hunting** checks carcass emptying by haulers and stash meat; no daylight RestockingArrows trip follows the last shot.
7. **[Delivered behavior] Safety** assigns the warrior to the first recruit and the hunter role to the second recruit before it flees.
8. **[Infeasible stimulus] Hauling carrier death.** Arrows aimed at a hauler walking away fall short after the first hit; the row follows the hauling and the census only (and fails on Finding 2).
9. **[Test probe]** A temporary `ZzTempProbeTests.cs` was built and deleted, never committed.

## Not done (continuation point)

- **Task 3:** `camp-works` in `RunCombatFixture.Camp.cs` (`IsCamp`, mirrored `CampThreat`, no destroyed portals, `CampFunds` with `FundsStacks` 10), `CampWorks_*` Tier-1 tests (3), rows walls, repairs, main-tiers, guards, clearing, the two measured solo runs and the `caseAllowanceMs` recalibration (currently 180 000 each).
- **Task 4:** `phase07-headless-lan.cjs` (`judgeRace`, `concurrently`, `CAMP_RACE`), rows races, orders, spectator, `Phase07Catalog_Requirements_CoverAllTwentyTwo`, `LanDriver_Cases_FollowCatalogOrder`, `Convergence_DifferentCampRows_FailClosed`, `RaceJudge_OneWinnerOneCharge_Accepted`, and the `--group phase07.headless` 15/15 gate.
- The `phase07Rows` list in `Phase07Catalog_HeadlessRows_MatchDriversAndContract` must grow with each new row.
- STATE.md and ROADMAP.md were not advanced (plan incomplete).

## Hand-offs (verbatim from the plan)

- **07-28 (rendered drivers).** Use the declared groups `phase07.solo` and `phase07.lan` and the run groups `phase07.solo`, `phase07.lan` and `phase07.lan.four-player`. Refine 07-SCENARIOS "Rendered groups" and decide rendered `phaseEnd`. Extend `Phase07Catalog_HeadlessRows_MatchDriversAndContract`, `Phase07Catalog_Groups_DeclareRenderedGroups` and `Phase07Catalog_Requirements_CoverAllTwentyTwo` without weakening them. Reuse `nextStep`, `ledger`, `cueEntries` and `convergence` from `phase07-headless.cjs`. Own the typed-digit, rendered cue and AU-12/13/14/16/17/25/26 observations.
- **07-29 (review).** Any 07-11 `Phase07CampFixtureTests` assertion that fails only because `IsCamp` gained `camp-works` or `Trigger` gained camp names (none so far: 42/42). Review the trigger's DEBUG scope.
- **07-30 (bindings).** `catalog.json`, both drivers, the driver tests and the two C# fixture files need the binding chain. This plan runs no binding writer.
- **07-31 (phase end).** All phase07 headless rows are owner 7 with `phaseEnd: true`.

## Cleanup

Results were recorded first. Then `workspace-cleanup.cjs --apply --path` deleted the 16 `imported-game` payloads of this plan's runs (91552a95, ff934d85, f837e75e, d41fd5af, ac175302, 7095c83f, e7de2d84, cfe37e98, 06604f3d, cd955fe8, 4bf8a281, bddaf637, 89531522, 7fab4efd, 17d1d37f, 89326678). Reports, summaries and frames are kept until phase end. Free space after: 115.1 GiB checkout, 12.5 GiB profile.

## Self-Check: PASSED

Created files exist (07-SCENARIOS.md, phase07-headless.cjs, Phase07ScenarioFixtureTests.cs). Commits a742e1c, 5e18f6a, b53470a and 9bbd662 are ancestors of HEAD.

## Defects found by headless scenarios

A separate debug pass investigated the three findings (session `.planning/debug/phase07-headless-defects.md`). None of them is a product defect in the role, haul, loot or meal code. Findings 2 and 3 were scenario faults and are fixed in commit dd661ad. Finding 1 is a movement gap, and changing movement needs an orchestrator decision.

### Finding 1: opening survivors cannot take a role (open, decision needed)

- **Root cause.** The target check already uses the authored area. The handler (`RoleTerms`) and the eligibility rows (`RoleRow`) share `TargetStatus`, which calls `AtMainBuilding`. That is `Reachable(Stash, 4 u)` around the stash anchor, which is the fire. The same test is the authored main-building and fireside return area:
  - DT-10 `workAnchor` "main-at-world-origin-shared-fire-interaction-radius-4u";
  - DT-07 `recruitment.location` "main-building-fire" (recruits spawn on the stash anchor) and `assignment.eligible` "living-uncontrolled-npc-recruit-returned-to-main-fireside";
  - 07-22's fireside return (`Build.Home`), which ends Idle at `Roles.AtStash`.

  The opening survivors are outside that area. They start at `RunPopulation.StartingPosition` (−8 u), and 07-22 planning decision 3 leaves a never-worked Idle NPC where it stands. The game specification (lines 441 and 465) places idle unassigned NPCs at the fireside ("fireside idle" is the last unassigned priority).
- **Fix.** None. Movement was not changed, as instructed. The options for the orchestrator are:
  - **(A)** `Build.Home` walks Idle unassigned NPCs outside the 4 u reach to the fire (Returning, then Idle). This reverses 07-22 decision 3, and tests that pin an unchanged authored start need new baselines, for example `Phase07ReservesTests.Restock_StartPosition_ChangesNothing`.
  - **(B)** Non-leased opening survivors start at the fire.
- **Gate.** The roles row still uses recruits and passes (8c1d02ab).

### Finding 2: hauled boots unaccounted (closed, census fault)

- **Root cause.** The game neither loses nor duplicates any item. A Tier-1 reproduction of the row gave these steps:
  1. A hauler placed the boots (Id 3) in the pocket of the hauled shirt (Id 1). `FreeCarriedCell` accepts any carried container.
  2. Depositing the shirt carried the boots with it, giving the path 3 < 1 < stash.
  3. `NextItemId` and the item count did not change.

  The census missed the boots because it opened containers on stash page 1 only. The shirt and trousers were on page 2, and a stash selection covers one page and its descendants (`RunExternalAccess.Contains`). The stash census listing the haulers' Ids 4–9 did not recur: run 17d1d37f's stash list has none of them.
- **Fix.** `stashIds` (with `nestedIds`) browses every stash page before it opens that page's containers. The row now asserts that every corpse item, the boots included, is in the stash.
- **Test.** `Phase07HaulTests.HaulCorpse_EquippedBoots_EveryItemReachesTheStash` reuses the row's corpse (camp fixture, owner killed at −27 u). It asserts that every item is in the stash exactly once, that the boots are in the stash, and that nothing was minted. The test passes on current code; the RED evidence is the failing row 17d1d37f.
- **Gate.** The hauling row passes (8c1d02ab): Ids 1, 2, 3 and 25 are each in the stash, and money totals 200.
- **Not verified.** Personal reserve top-ups at the stash could also land inside a hauled container and then be deposited with it. That would move items, not lose them.

### Finding 3: hurt gatherer does not eat (closed, stimulus fault)

- **Root cause.** The gatherer was never at 56 health. A gatherer working inside the camp keeps its safe rest, because hits from beyond 12 u set only `FlinchAt`, so it heals 2 HP/s. A probe of the row's stimulus measured these values:

  | Point | Health |
  |---|---|
  | Step after hit 1 | 79.5 |
  | Instant of hit 2 | 60.0 |
  | Step after hit 2 | 61.5, above the 60 % threshold at every decision |

  The dispatcher order is correct: necessary-food runs before Gather.
- **Fix.** The row fires a third shot 3 s after the second. It asserts that Eating follows the third shot and that harvested food is delivered, eaten or offset by the reserve top-up (at most `npcReserveItems`). It also asserts that meals are at least 6 s apart.
- **Test.** `Phase07ReservesTests.Upkeep_ArrowHurtGatherer_EatsOnlyBelowThreshold` checks both cases:
  - After two hits the gatherer is above 60 and keeps gathering.
  - After the third hit it eats one harvested cargo berry, with `FoodAvailableAt` set to Now + 6 000.

  A mutant that skips necessary-food while Gathering fails only this test (17/18 otherwise). E068–E081 are unchanged and pass.
- **Gate.** The gathering row passes (8c1d02ab): one Eating start at 13 592 ms after the third shot at 11 532 ms, and lost = 4 (one eaten plus three topped up).

### Gates at dd661ad (clean tree)

| Gate | Invocation | Result |
|---|---|---|
| Strict build (`dotnet build KingdomZombies.slnx`) | n/a | 0 warnings, 0 errors |
| `Phase07HaulTests`, `Phase07ReservesTests` (DLL) | n/a | 14/14, 18/18 |
| `node --test catalog.test.cjs phase07-drivers.test.cjs` | n/a | 71/71 |
| `check.cjs --pr` | 8ff4eceb-cdb9-4a06-9dc5-003a117a118d | exit 0, 4/4 (basic.pure 763/763) |
| `check.cjs --group phase06.headless` | d59b206b-fa94-4ae5-8587-65d4ab744771 | 6/6 |
| `check.cjs --case` roles, hauling, gathering | 8c1d02ab-aed8-4b6e-a1d1-ca893f2302f5 | 3/3 |

No game window opened.

- **Hand-off to 07-30.** The changed test files `Phase07HaulTests.cs` and `Phase07ReservesTests.cs` join the binding chain.
- **Cleanup.** `imported-game` payloads were deleted for 4a6db7c4, 78fbaf97, 8ff4eceb, d59b206b and 8c1d02ab. A temporary probe file was never committed.

## D-25/D-26 idle survivors at the fire

The creator decided two things after the headless roles row (07-CONTEXT D-25, D-26):

- **D-25.** Idle, unassigned, uncontrolled, living survivors walk to the fire and wait inside the 4 u fire/stash area.
- **D-26.** Those survivors take no automatic stash upkeep, but they still eat when hurt below the eating threshold.

### Root cause

- **D-25.** 07-22 decision 3 left an idle survivor that never worked where it stood. The opening survivors start at −8 u, outside the 4 u main-building reach, so a player could never give them a job at the fire.
- **D-26.** With the D-25 walk, 07-15's Upkeep treated a survivor waiting at the fire like any calm NPC at the stash. `Equipment` started acquisitions and upgrades, and `Stock` topped up food to `npcReserveItems`. The seven opening survivors took gear (IT-21, IT-23) and food from the stash within the first seconds.

### Fix

- **D-25 (cherry-picked from `scratch/07-27-d25-wip`, 57c4c11).** `RunCampDuty.Build.Fireside` runs after 07-19's Haul hook. An Idle unassigned record outside the stash reach becomes Returning toward the stash anchor through `Home`. `Build.Decide` leaves Idle and Hauling records to the Haul hook.
- **D-26 (single owner, `RunCampDuty.Upkeep`).** `Upkeep.Waits` is true for an unassigned survivor (the initial role) whose record is Idle, Returning, Eating or Hauling, or that has no record. Hauling is DT-07 `idle-hauling`, which starts and ends at the fire. For such a survivor:
  - `Equipment` makes no decision.
  - `Stock` tops nothing up.
  - A hungry one without carried food gets a meal trip (RestockingFood Stage 1). The trip withdraws one food item only while the survivor is hungry and carries none. Its purpose is hunger only, and it never runs the restock equipment plan.
  - `EssentialRestocking` now keeps a trip's Stage. Before, it reset the meal trip to a reserve trip.
  - `NecessaryFood` is otherwise unchanged.
  - Assigned roles and unassigned paid workers keep full upkeep, so E068–E081 are unchanged.

### Tests

| Test | Before the fix | After |
|---|---|---|
| `Phase07WorkerTests.IdleUnassigned_AwayFromFire_WalksToTheFire` (D-25) | n/a (WIP) | pass |
| `Phase07WorkerTests.IdleUnassigned_AtTheFire_TakesNoStashUpkeep`: 7 opening survivors, 30 s, stash and carried items unchanged | fail (IT-21/IT-23 taken) | pass |
| `Phase07WorkerTests.IdleUnassigned_HurtAtTheFire_StillEatsOneItemAtATime`: health 20, meal trip Stage 1, at most 1 carried food, no gear change, fed and Idle | fail (gear taken; later 3 food once Eating) | pass |
| `Phase07HaulTests.HaulCorpse_EquippedBoots_EveryItemReachesTheStash` | fail (two haulers minted 3-berry reserves) | pass with Hauling in `Waits` |

### Authorized test moves (standing authorization)

No test was deleted, renamed or skipped, and every Phase07_E### method is kept. Each move only adds isolation or asserts the true D-25 result. The new assertions in Hunt are bounds.

| Class / method | Before | After |
|---|---|---|
| `Phase07ReservesTests.Place` (helper) | moved and set the role, keeping the opening Step's D-25 Returning record | also drops that walk record and its intent (`DropWalk`, also Retreating made of it by nightfall) |
| `Phase07SafetyTests` helpers | none | `AtFire(keep)` seats unassigned bystanders at −2 u with no record; `Seated()` = `Camp()` + `AtFire`; `DropWalks` |
| `Phase07RolesTests.Camp` | Step, then the stash was moved to the survivors | also `DropWalks`, since they already stand at the moved stash |
| `Phase07SafetyTests`: 20 test sessions and `Gatherer()` | `Camp()`, bystanders idle at −8 u | `Seated()` / `AtFire`; `SafetyReconcile` seats after its inventory seeds |
| `Phase07SafetyTests.Nightfall_Breach_InteriorCivilianStillFlees` | unassigned survivor-02 idle at −8 u | idle gatherer at −8 u in a barren camp |
| `Phase07EquipmentTests` (E070–E073, local NPC tests, `Role`, `ReachSwaps`, `SevereRefused`, `DangerBlocks`, `EmptyBackpackMovesNothing`) | unassigned local NPC | `Local` = gatherer in a barren camp (a working NPC with no gathering to do). E069's pure plan checks keep "unassigned". |
| `Phase07GatherTests.Gatherer` (helper), `NightfallSplitsExteriorWork` | kept the walk record; bystanders walking at nightfall | `DropWalk`; `AtFire` after the 599 s Step |
| `Phase07HaulTests.Phase07_E098_NothingToHaulChangesNothing` | bystanders walking | `AtFire` before the baseline |
| `Phase07HuntTests.FirstDecider` (E039) | idle unassigned hauler at 30 u | idle gatherer at 30 u in a barren camp |
| `Phase07HuntTests` loops | unbounded `while` (HuntState_CaptureRestore hung) | bounded: Stage 0 ≤ 20, Stage 2 ≤ 60, second arrow ≤ 20, pickup ≤ 60, delivery ≤ 60, E038 places ≤ 300 |
| `Phase07ReservesTests.Restock_StartPosition_ChangesNothing` | no People records | stash unchanged, every record Idle, no intents |
| `Phase07WorkerTests` PaidFrame, E089, E091 | idlers beyond the cap Idle at −8 u | seated at the fire: Idle at −2 u (`Untouched`, survivor-05) |
| `Phase07WorkerTests` `Quiet` (NoOrder, E091) | `Camp()` | `Seated()` |
| `Phase07WorkerTests` `Held`, `Danger` (≤ 37 u), E090 leased survivor-05 | Idle at −8 u | the D-25 walk: Returning, no target, intent +1 |
| `Phase07WorkerTests.Priority_HaulingWorker_YieldsToPaidWork` | seeded survivor-03 over its walk record | `DropWalk` first |
| `Phase07WorkerTests.Arrive` (E089) | the order Step started from a walk | the walk is dropped with the order seed |

The headless roles row (from 57c4c11) gives the warrior job to an opening survivor waiting at the fire and pays the recruit price only for real recruits.

### Gates at 04b85bb (clean tree)

| Gate | Invocation | Result |
|---|---|---|
| Strict build (`dotnet build KingdomZombies.slnx`) | n/a | 0 warnings, 0 errors |
| All `*Phase07*` classes (DLL) | n/a | 552/552 (5.6 s; no hang) |
| All `*Phase06*` classes (DLL) | n/a | 189/189 |
| `check.cjs --pr` | 1e96758f-eacb-4bf1-ade2-14428d87a2d6 | exit 0, 4/4 (basic.pure 766/766) |
| `check.cjs --group phase06.headless` | eea15d94-36c6-499a-8a99-04c830a5aeb2 | 6/6 |
| `check.cjs --case` roles, hauling, gathering | cb039798-7a1b-4511-9669-7968bde45f5a | 3/3. In the roles row the warrior is opening survivor-02 (Idle, AtMainBuilding), with recruits = 5. |

No game window opened.

- **Commits.**
  - 469cf2a: D-25, cherry-picked from 57c4c11.
  - 6011791: D-26 and its two tests.
  - 6a9de06: idle-hauling covered.
  - 04b85bb: authorized test moves and Hunt bounds.
- **Hand-off to 07-30.** These changed test files join the binding chain: Equipment, Gather, Haul, Hunt, Reserves, Roles, Safety and Worker.
- **Not done here.** Tasks 3–4 are still open.
- **Cleanup.** The `imported-game` payloads of 1e96758f, eea15d94 and cb039798 were deleted. Temporary probe files were never committed.
