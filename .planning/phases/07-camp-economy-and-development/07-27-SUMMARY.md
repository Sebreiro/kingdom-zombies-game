---
phase: 07-camp-economy-and-development
plan: "27"
subsystem: game-tests
tags: [scenarios, headless, catalog, fixture, camp]
status: complete
requires:
  - phase: 07-camp-economy-and-development
    provides: "07-04 hub rows and phase07-drivers.test.cjs; 07-09 campClock/campCues; 07-11 camp fixtures; 07-13/07-18/07-24 campWindow and control paths; 07-14 to 07-19 duties"
provides:
  - "impact.phase07, groups phase07.headless/solo/lan, run groups phase07.headless, phase07.headless.lan, phase07.solo, phase07.lan, phase07.lan.four-player"
  - "fifteen required owner-7 rows (phaseEnd true): phase07.headless.{clock, sales, roles, gathering, hunting, safety, hauling, walls, repairs, main-tiers, guards, clearing} and phase07.headless.lan.{races, orders, spectator}"
  - "phase07-headless.cjs: nextStep/STEP_BOUNDS, advance, waitCamp, stream, ledger, cueEntries, convergence, enter, join, campAction, withdraw, camp-window and structure helpers (standAt, openSite, chooseSite, siteOrder, mainOrder, strike, volley, equipBackpack)"
  - "phase07-headless-lan.cjs: four-peer session, judgeRace (CAMP_RACE), concurrently, converge, guests-then-host reset, budgetMs"
  - "camp-name fixture-attack with an optional Survivor aim (DEBUG, RunCombatFixture.cs)"
  - "DEBUG camp-works fixture mode: all portals active, stand-ins at the camp-portal station, 10 extra money stacks (RunCombatFixture.Camp.cs)"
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
    - src/godot-game/tests/scenarios/phase07-headless-lan.cjs
  modified:
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
    - src/godot-game/core/RunCombatFixture.cs
    - src/godot-game/core/RunCombatFixture.Camp.cs
    - src/godot-game/game/foundation/FoundationCampSites.cs
    - src/godot-game/game/foundation/FoundationCampWindow.cs
    - src/godot-game/tests/verification/Phase07SitePanelTests.cs
key-decisions:
  - "07-27: headless rows carry phaseEnd true (OQ5); rendered phaseEnd stays 07-28's"
  - "07-27: role holders are opening survivors waiting at the fire (D-25) or fresh recruits at the stash anchor"
  - "07-27: the opening dawn has no Dawn CampEvent (07-09); the clock row asserts one Nightfall and one day-2 Dawn, each with one AU-20 cue"
  - "07-27: solo caseAllowanceMs recalibrated to 1.4 x the slower of two measured runs (repairs 90 s, clearing 200 s, others 60 s floor); LAN allowances stay 300 s until two clean LAN runs"
  - "07-27: the LAN repair race uses camp-repair on the wire for both guests; a panel press racing a wire request loses by its button disappearing"
  - "07-27: finding 4 fixed by an open-site reach hold: the site panel's open Wall or Tower stays in reach within the authored 3 u radius of the public position, whatever its public state; E-open lists and clearings keep 07-24's rule"
  - "07-27: LAN caseAllowanceMs recalibrated by the solo rule from runs 278e6f8c and 93a4dd06: races 60 s, orders 70 s, spectator 60 s"
requirements-completed: []
actuals:
  tokens: 255000
  tasks: 4
  commits: 26
plan_head_before: 6c2b7723f5d62ed414b9bf258b8ddd87f5d1f8c7
plan_head_after: 9923f32
duration: 3h + 5h + 1h
completed: 2026-12-02
---

# Phase 7 Plan 27: Phase 7 headless scenarios

**Status: complete.** All four tasks are executed and committed. All fifteen required headless rows pass in two runs (`--group phase07.headless` 278e6f8c and 93a4dd06: `PASS 15/15`). Finding 4, the guest site-panel close that failed `phase07.headless.lan.orders` in eb17c6f4 (14/15), is fixed in 7bf9955; see "Finding 4 fix" at the end of this file. The earlier sections below record Tasks 1 and 2 and the defect work that followed them.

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

- Tasks 3 and 4 were executed later; see "Tasks 3 and 4" at the end of this file.
- Closed later: finding 4, the `--group phase07.headless` 15/15 gate and the LAN `caseAllowanceMs` recalibration. See "Finding 4 fix" at the end of this file.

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

## Tasks 3 and 4

All four tasks are now executed. The plan gate `--group phase07.headless` gives 14/15. The only failing row is `phase07.headless.lan.orders`. It stops on a real guest-side product defect (finding 4 below), as the orchestrator instructed. The row is not worked around: it asserts the delivered rule and fails with `GUEST_SITE_PANEL_CLOSED` until the defect is fixed. With that one check disabled locally (never committed), the rest of the row passed (cf7a1978).

### Commits

| Commit | Task | Content |
|---|---|---|
| 8e598b1 | 3 RED | Three `CampWorks_*` tests. All three failed with `FIXTURE_MODE` (the mode did not exist yet), which is the target behavior. |
| 9e2a940 | 3 GREEN | `camp-works` in `IsCamp`; `CampThreat` uses the camp-portal station; no destroyed portals; private `CampFunds` mints `FundsStacks` (10) full IT-01 stacks through `RunStash.DepositNew`. |
| aa5a2a9 | 3 | The walls row and the structure helpers. |
| dbe277b | 3 | The repairs, main-tiers, guards and clearing rows. `withdraw` browses later stash pages. `compact` keeps Movement, Y and corpse equipment. |
| f8a343b | 3 (Rule 1) | The hunting row's side check strips a `carcass.` target prefix. |
| 37e4721 | 3 | Recalibrated solo `caseAllowanceMs`. The clearing purchase is timed from the fireside. 07-SCENARIOS rows 3–5 and 7–12 are updated. |
| 471d284 | 4 RED | The three LAN driver tests (the drivers file failed to load without the driver), `Phase07Catalog_Requirements_CoverAllTwentyTwo` and the fifteen-row pin (failed). |
| 9a74b68 | 4 GREEN | `phase07-headless-lan.cjs`, the three LAN catalog rows and the solo helper exports. |

### Rows

All fifteen rows are owner 7, required and `phaseEnd: true`.

| Run group | Order | Row | Mode |
|---|---|---|---|
| phase07.headless | 1–7 | clock, sales, roles, gathering, hunting, safety, hauling | camp (safety: camp-breach) |
| phase07.headless | 8 | walls | camp |
| phase07.headless | 9 | repairs | camp-works |
| phase07.headless | 10 | main-tiers | camp-works |
| phase07.headless | 11 | guards | camp |
| phase07.headless | 12 | clearing | camp-portal |
| phase07.headless.lan | 1 | lan.races | camp-works |
| phase07.headless.lan | 2 | lan.orders | camp-works |
| phase07.headless.lan | 3 | lan.spectator | camp-breach |

### Gates

| Gate | Revision | Invocation | Result |
|---|---|---|---|
| `check.cjs --case basic.strict-build` | 37e4721 tree | 084fd44b-2cb0-409b-a1c0-bbf27e18634c | PASS 1/1 |
| `Phase07ScenarioFixtureTests` (DLL) | 9e2a940 | n/a | 13/13 (8 methods). Before: 10 pass, 3 RED. |
| `Phase07CampFixtureTests`, `Phase06FixtureTests` (DLL) | 9e2a940 | n/a | 42/42, 9/9. No 07-11 assertion failed, so nothing goes to 07-29. |
| `node --test` catalog + phase07-drivers | 9a74b68 | n/a | 75 pass, 0 fail (71 before Task 3) |
| `node --test` catalog + phase07/phase06 drivers + basic | 9a74b68 | n/a | 226 pass, 0 fail |
| `check.cjs --list` | 9a74b68 | n/a | exit 0, no `CATALOG_` |
| Solo run 1 (12 rows) | dbe277b | f752404e-03ad-40d5-b1f0-8a56d3b36db7 | FAIL 11/12. Hunting failed on the carcass prefix (fixed in f8a343b). |
| Solo run 2 (12 rows) | f8a343b tree | 3793371a-91a1-4c7d-bf42-72fd52a4e3b6 | PASS 12/12 |
| Solo run 3 (12 rows) | f8a343b | 92515557-c8dd-4be9-ac20-589da5e80790 | PASS 12/12 |
| `--case clearing` after the timing change | 37e4721 tree | 902a636a-1fa3-4c4a-bd42-8238940a20e8 | PASS 1/1 (lead 5.2 s) |
| `--case lan.races` | 9a74b68 tree | 22b82c07-9b56-49d3-a9a7-898eb94f7248 | PASS 1/1 |
| `--case lan.orders, lan.spectator` | 9a74b68 tree (first form) | 38e9b80a-0cbf-4d52-ab91-0df30eadb78c | spectator PASS; orders FAIL (finding 4) |
| `--case lan.orders` with the panel check off (local only) | uncommitted | cf7a1978-399e-454c-b222-8c7f929a2a71 | PASS 1/1 |
| `--group phase07.headless` (15 rows) | 9a74b68 | eb17c6f4-682b-465f-a2c1-4462aae5dbbc | **FAIL 14/15**: only lan.orders fails, with `GUEST_SITE_PANEL_CLOSED` |
| Branch selection: `select(..., {mode: 'phase-end', value: 7, changes})` over `git diff --name-only origin/dev...HEAD` | 9a74b68 | n/a | No `SELECTION_UNKNOWN_IMPACT` over 230 changed files; 185 rows selected, all 15 phase07 rows among them |

No game window opened. No rendered group, rule suite, `--phase-end`, `--pr` or binding writer ran (the plan runs no `--pr`).

### Measured durations and allowances (ms)

The rule is 1.4 × the slower run, rounded up to 10 000 ms, with a 60 000 ms floor. Every previous allowance was 180 000.

| Row | Run 2 | Run 3 | Run eb17c6f4 | `caseAllowanceMs` |
|---|---|---|---|---|
| clock | 2 958 | 2 987 | 2 965 | 60 000 |
| sales | 5 805 | 5 776 | 5 841 | 60 000 |
| roles | 2 561 | 2 562 | 2 584 | 60 000 |
| gathering | 2 527 | 2 498 | 2 464 | 60 000 |
| hunting | 10 127 | 10 193 | 10 159 | 60 000 |
| safety | 5 668 | 5 635 | 5 642 | 60 000 |
| hauling | 25 145 | 25 037 | 25 087 | 60 000 |
| walls | 26 840 | 26 739 | 26 736 | 60 000 |
| repairs | 60 678 | 60 637 | 60 659 | 90 000 |
| main-tiers | 37 845 | 37 779 | 37 795 | 60 000 |
| guards | 14 419 | 14 411 | 14 473 | 60 000 |
| clearing | 140 491 | 140 483 | 140 460 | 200 000 |

- **Solo budget.** 60 000 + 12 × 10 000 + 890 000 = 1 070 000 ms (17.8 min), under the 55 min cap.
- **LAN durations.** races 32 117 (eb17c6f4); spectator 11 669 (eb17c6f4); orders 15 478 to its failure.
- **LAN allowances.** They stay at the plan's starting 300 000 each, with a budget of 120 000 + 3 × (300 000 + 20 000) = 1 080 000 ms. Recalibrate them from two clean LAN runs after finding 4 is fixed.

### Choreography (recorded in 07-SCENARIOS.md)

- **Clearing timing.** The left.clearing.1 dispatch-to-work interval is 13.4 s. Scaled by the distance from the idle survivors' fireside position (−4 u) to each clearing's near edge, it gives 38.6 s. Buying at nightfall − 6 s − 38.6 s starts the left.clearing.2 workers 5.2 s before nightfall. The first, origin-based scaling gave 2.9 s.
- **Arrow counts.**
  - walls: 12 (250 / 22);
  - repairs: 10 at main, 10 at the wall, 1 during the repair, 1 after closure;
  - guards: 4 at the frame, 1 at the tower;
  - LAN orders: 3, then 1 during the repair.
- **LAN race order.** Fireside, then the stale sale, then the role, then the site. The stale sale runs before the role change, so an assigned gatherer's food upkeep (D-26) cannot move stash meat during the clamp.

### Finding 4 (fixed later, see "Finding 4 fix"): a guest's site panel closes when its site's order is accepted

- **Observed.** In `lan.orders`, guest-3 presses `Order_camp-build` on right.wall.1. The receipt is Accepted and guest-3 is charged 20. In the same frame its site panel closes (`campWindow.Site` null, `Reach` null), so `camp.success.order` never shows and the access-lost path runs. Three frames later (27 ms of host time), `Reach` lists right.wall.1 again. In `lan.races` the same happens to the losing guest-1 when the host's order on guest-1's open site is accepted. The host is never affected.
- **Root cause.** `FoundationCampSites.InReach` counts a Wall or Tower as in reach in two cases: a camp-scope order row targets it, or, for a Frame, the player is within 3 u of the public Frame row. On acceptance, the guest's private camp scope arrives first (revision 2302 in 38e9b80a). It has no row for the site, because no camp-build row exists once an order exists, while the guest's public world still shows the site Unbuilt. The Frame row arrives only with the next public publication. In that gap the site is out of reach, `ObserveSites` returns `Closing.AccessLost`, and `FoundationCampWindow` closes the panel with the `camp.access.site` notice. A host reads both from one readback, so it has no gap.
- **Owner.** 07-24 (site panel) and 07-13 (access close). The fix belongs in `FoundationCampSites.cs` or `FoundationCampWindow.cs`, outside this plan's files. It was not fixed here, as instructed.
- **Row.** `phase07.headless.lan.orders` stays required. It fails with `GUEST_SITE_PANEL_CLOSED` until the defect is fixed.

### Deviations (Tasks 3 and 4)

1. **[Rule 3 - Blocking] Site choice node names.** Godot replaces the dots in `SiteChoice_<id>` node names with underscores (`SiteChoice_left_wall_1`), so the driver activates the sanitized name. It activates the selector and the list a few committed frames after the observation that makes them appear.
2. **[Rule 3 - Blocking] Stash pages.** camp-works mints its ten stacks on stash page 2, so `withdraw` browses to the next page when the shown page holds no money.
3. **[Rule 1 - Bug] Hunting side check (Task 2 row).** With D-25, the hunter is an opening survivor that briefly targets its own kill's carcass. The side check now strips the `carcass.` prefix; run f752404e failed only on that prefix.
4. **[Delivered behavior] Repairs deposit.** Depositing is not published (07-14). The worker is a gatherer that has just delivered, so the row asserts that a Delivering (or Depositing) follows its last Gathering and comes before its first Repairing.
5. **[Delivered behavior] Guards.**
   - The guard's arrows at the ranged stand-in hit the melee stand-in first (the first hostile on their path), so the melee one dies first.
   - Haulers carry the stand-ins' kit home. The row therefore judges the corpse kit from the corpses' first published Equipment, and reads the stash before any hauler delivery (asserted).
6. **[Delivered behavior] Walls selector.** At −23 u, E opens the nearest site (the wall and the tower tie). The row chooses the other one and reopens the list before the Escape order.
7. **[Delivered behavior] Main tiers.** The main Guards rows are `main.guard-left` and `main.guard-right`.
8. **[Choreography] LAN repair race.** guest-2 and guest-1 both send `camp-repair` on the wire, and the host sends it from the main building.
   - A panel press that races a wire request loses because its button disappears with the accepted order, so the press submits nothing.
   - guest-3's panel construction and the races row's site race cover the panel purchase.
9. **[Choreography] LAN mid-repair arrow.** Three workers restore 66 health in about 2 s. The arrow is therefore fired while the open repair order is still waiting for its walking workers.
10. **[Choreography] LAN race order.** The stale sale runs before the role race (see Choreography).

### Hand-offs

The plan's hand-offs above are unchanged. Added:

- **Orchestrator (finding 4).** Decide the fix for the guest site-panel close (07-24/07-13 code). After the fix:
  1. Re-run `node src/godot-game/tools/game-tests/check.cjs --group phase07.headless`.
  2. Recalibrate the LAN `caseAllowanceMs` from two clean LAN runs, by the Task 3 rule.
- **07-30 (bindings).** Also bind `phase07-headless-lan.cjs`, `RunCombatFixture.Camp.cs` and the extended `Phase07ScenarioFixtureTests.cs`.
- **07-29 (review).** No 07-11 assertion failed because `IsCamp` gained `camp-works`.

### Cleanup

Results were recorded first. Then `workspace-cleanup.cjs --apply --path` deleted the 19 `imported-game` payloads of this continuation's runs (5710b129, 4b730770, 5725d7ae, 1a314471, fba310f8, 3f1ffe7d, 2ad55c23, 87ea75c2, f752404e, 3793371a, 92515557, 902a636a, 22b82c07, 38e9b80a, 5c0acb28, b6dc73ed, cf7a1978 and both of eb17c6f4). Reports, summaries and frames are kept until phase end. Free space after: 103.9 GiB checkout, 11.8 GiB profile. Temporary experiment edits (the env-gated panel check) were never committed.

### Self-Check (Tasks 3 and 4): PASSED

Created files exist (`phase07-headless-lan.cjs`; `RunCombatFixture.Camp.cs` holds `camp-works` and ends with `#endif`). Commits 8e598b1, 9e2a940, aa5a2a9, dbe277b, f8a343b, 37e4721, 471d284 and 9a74b68 are ancestors of HEAD. The catalog holds 15 phase07 rows. `phase07-inspection.cjs`, `catalog.cjs` and `phase06-headless.cjs` are unchanged.

## Finding 4 fix

Debug session: `.planning/debug/phase07-guest-site-panel-close.md`.

### Root cause

`FoundationCampSites.InReach` (07-24) put a Wall or Tower in reach only with a camp-scope row or a public Frame row within 3 u. A frame has no row (07-20). On a guest, the two inputs arrive separately:

- The host sends the action result and the private views at once (`CompleteRunAction`).
- The public world goes out on the next 16 ms broadcast.

So right after an accepted build, the guest's scope has no row for the new frame, while its world still shows the site Unbuilt. In that gap `ObserveSites` returned `AccessLost`. The host reads both from one revision, so it never had the gap. The same gap closed the losing guest-1's panel in the races row, where the host's order was accepted.

On a consistent readback, a Wall or Tower within reach always has a row unless it is a frame. The row rule and the 3 u rule therefore agree everywhere except in these publication gaps.

### Change (7bf9955)

- `InReach(readback, epoch, survivor, open)`: the site panel's open Wall or Tower stays in reach within `FrameReachSubunits` (3 u, inclusive) of the public actor position, whatever its public state. This covers:
  - Unbuilt before the frame shows;
  - Destroyed before a rebuild frame shows;
  - Completed before the scope's new rows arrive.
- `FrameNear` became `Near`, a distance-only test used for frames and the open site.
- `FoundationCampWindow.ObserveSite` passes `open: _model.Site`.
- Unchanged:
  - the E-open list (a site that is not open still needs a row or a frame);
  - clearings (rows only);
  - 07-24's 3.000/3.001 u frame bound and its Unbuilt/Completed-without-row exclusions;
  - the host's reach check on every order.
- A survivor who walks away still closes the panel once its public position is beyond 3 u.

### Tests

| Test | Before (0b0bc53, `open` ignored) | After (7bf9955) |
|---|---|---|
| `Phase07SitePanelTests.SiteReach_GuestScopeBeforeWorld_KeepsOrderedSiteOpen`: real Room guest. After one exchange, the public row is Unbuilt, there is no scope row and the plain `InReach` is empty. The panel stays, shows `camp.success.order`, stays on the Frame row and closes with AccessLost only beyond 3 u. | fail: AccessLost (line 354) | pass |
| `Phase07SitePanelTests.SiteReach_OpenSiteWithoutRow_HoldsOnlyWithinThreeUnits`: seeded hold at 3.000 u in and 3.001 u out (x and diagonal), for Destroyed and Completed too. Not-open sites and clearings are not held. Rows still win beyond 3 u. | fail | pass |

- **Mutant.** A hold without the distance test fails both new tests.
- **Class results.** RED 21/23. GREEN: Phase07SitePanelTests 23/23, Phase07CampInteractionTests 12/12, Phase07CampTabTests 21/21.

### Gates

| Gate | Revision | Invocation | Result |
|---|---|---|---|
| Strict build (`dotnet build KingdomZombies.slnx --no-incremental`) | 7bf9955 tree | n/a | 0 warnings, 0 errors |
| `verification/check.cjs --case engine.source-policy` | 7bf9955 | 14c70d2d-19a8-4371-901a-26962f22b800 | PASS 1/1 |
| `check.cjs --pr` | 7bf9955 (clean) | 9c832648-1eca-4d06-919e-5ae3e6c37065 | exit 0, 4/4 (basic.pure 771/771) |
| `check.cjs --group phase06.headless` | 7bf9955 | 9ead1167-d183-4140-a44e-1565407eae90 | PASS 6/6 |
| `check.cjs --group phase07.headless`, run 1 | 7bf9955 (clean) | 278e6f8c-69a7-4e47-9166-904a04c300d8 | PASS 15/15 (488 s) |
| `check.cjs --group phase07.headless`, run 2 | 7bf9955 (clean) | 93a4dd06-50ed-401c-aaef-3ed5bd67fda4 | PASS 15/15 (488 s) |
| `node --test` catalog + phase07-drivers | 9923f32 | n/a | 75/75 |
| `check.cjs --list` | 9923f32 | n/a | exit 0 |

In run 1, guest-3's frames show the site panel open on right.wall.1 with `camp.pending.order`, then `camp.success.order` (frames 5957–5958). The races loser guest-1 shows `camp.error.not-completed` with the panel open. No game window opened.

### LAN allowances (9923f32)

The rule is the solo rule: 1.4 × the slower run, rounded up to 10 000 ms, with a 60 000 ms floor.

| Row | 278e6f8c | 93a4dd06 | `caseAllowanceMs` |
|---|---|---|---|
| lan.races | 31 722 | 31 870 | 60 000 |
| lan.orders | 46 759 | 47 172 | 70 000 |
| lan.spectator | 11 823 | 11 622 | 60 000 |

The LAN budget is now 120 000 + 3 × 20 000 + 190 000 = 370 000 ms (it was 1 080 000). 07-SCENARIOS row 14 records the fixed panel.

### Not fixed (observation)

A guest whose panel is open on a clearing when that clearing completes can still get the scope first (no row) and the world second (not yet cleared). It then closes with `camp.access.site` instead of closing silently. The cause is the same ordering, but the symptom is different and no row asserts it. Clearings keep the row-only rule, because their reach is not the 3 u site radius.

### Hand-offs

- **07-30 (bindings).** Add `FoundationCampSites.cs`, `FoundationCampWindow.cs` and `Phase07SitePanelTests.cs` to the binding chain.
- **07-29 (review).** Review the open-site hold, and decide whether to fix the clearing-completion notice above.

### Cleanup

Results were recorded first. Then `workspace-cleanup.cjs --apply --path` deleted the `imported-game` payloads of 9c832648, 9ead1167, 278e6f8c (both children) and 93a4dd06 (both children). Reports are kept. Free space after: 99.1 GiB checkout, 11.8 GiB profile.

### Self-Check (finding 4): PASSED

Commits 0b0bc53, 7bf9955 and 9923f32 are ancestors of HEAD. The STATE blocker for finding 4 is cleared.
