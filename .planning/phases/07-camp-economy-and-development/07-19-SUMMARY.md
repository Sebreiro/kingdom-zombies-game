---
phase: 07-camp-economy-and-development
plan: "19"
subsystem: core
tags: [csharp, hunting, hauling, reservations, npc-duty, snapshot-validation, tier-1]
status: complete

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-01 people section (Activity, Reservation, State); 07-02 Jobs.Hauling and Wildlife settings; 07-05 People rows; 07-06 PlaceNewCarried/EquipNew; 07-10 dispatcher, Permit, Deposit, Apply and the Hunt/Haul stubs; 07-12 animals, owned meat, Box and carcass piles; 07-14 Roles yield at the post and JobChanges; 07-15 BowItem/ArrowItem, FreeCarriedCell, CarriedArrows, refill and restocking; 07-16 night and Delivering conventions; 07-17 CampBorders and Defense rows"
provides:
  - "RunCampLoot (new): sources, item roots, DT-07 categories and rank, claims, the inclusive 16 kg Full rule, Take pickups, Plan fit simulation and the shared Collect loop"
  - "RunCampDuty.Hunt: Decide (Delivering, Hunting Stages 0-2, Next) and Act (bow shots through RunCombat.Prepare at the Box centre)"
  - "RunCampDuty.Haul: Decide (daylight start from Idle or at-post Guarding, Stage 0 pickups through RunCampLoot.Take, Stage 1 deposit through RunCampPolicy.Deposit); Act stays the identity"
  - "RunCampPeople: Reserve, Unreserve, ReservedBy, WithReservations; Reconcile orphan loot-reservation release; PEOPLE_HAUL_STAGE, PEOPLE_RESERVED_REMAINS, PEOPLE_RESERVED_CARGO, PEOPLE_RESERVATION_OWNER"
  - "Phase07HuntTests (11 Tier-1 methods, Phase07_E033 to Phase07_E039) and Phase07HaulTests (13 Tier-1 methods, Phase07_E096 to Phase07_E102)"
affects: [07-20, 07-21, 07-22, 07-23, 07-25, 07-26, 07-27, 07-28, 07-29]

actuals:
  tokens: 48000
  tasks: 4
  commits: 5
plan_head_before: 6589cea18f7cb2e209ccef49295683a4cfbc35e5
plan_head_after: 7fc9b2d86da70818a859a0264c4d796d1854a166

tech-stack:
  added: []
  patterns:
    - "Duty decisions through a private Trip object over the step candidate; every effect is built on the candidate bundle and validated by FinishStep"
    - "Reservations protect selection only; pickups re-check the source at the visit and never mint"
    - "A zero-length Step decides and shoots nothing for hunting and hauling"

key-files:
  created:
    - src/godot-game/core/RunCampLoot.cs
    - src/godot-game/tests/verification/Phase07HuntTests.cs
    - src/godot-game/tests/verification/Phase07HaulTests.cs
  modified:
    - src/godot-game/core/RunCampDuty.Hunt.cs
    - src/godot-game/core/RunCampDuty.Haul.cs
    - src/godot-game/core/RunCampPeople.cs
    - src/godot-game/tests/verification/Phase07RolesTests.cs
    - src/godot-game/tests/verification/Phase07SafetyTests.cs
    - src/godot-game/tests/verification/Phase07WildlifeTests.cs
    - src/godot-game/tests/verification/Phase07RefillTests.cs

key-decisions:
  - "A hunter shoots from 12 u plus or minus 3 u on the camp side (detection 8 u + 1 u clearance + 3 u stop reach), the stance spot rounded to a whole subunit toward the animal; one arrow in flight per hunter"
  - "Meat collection shares the hauling rules (reserve by ID, take what fits, inclusive 16 kg stop); a hunter's meat delivery is Delivering, a hauler's return stays Hauling Stage 1"
  - "No hunt, collection or haul starts at night; a trip in progress continues only toward Permit-allowed targets"
  - "Hauling categories come from configuration: Condition 0 first, then money, arrows, Weapons/ArmorByItem, Food, storage items on belt/backpack/no slot, clothing"
  - "Hunting and hauling decide nothing and shoot nothing over a zero-length Step (E038, E101 Step(0) claims)"
  - "All four Task 3 restore rules are kept: no earlier seed fails them"
  - "Standing authorization used for six earlier-plan methods whose outcome real hauling changes (listed below)"

requirements-completed: [ECON-04, NPC-08]

coverage:
  - id: D1
    description: "Tracer hunt: stance, real bow shot, carcass meat reserved, collected and delivered; Stage 2 capture-restore"
    requirement: "ECON-04"
    verification:
      - kind: unit
        ref: "Phase07HuntTests#HuntTracer_OneHunter_KillsCollectsAndDeliversOneRabbit, HuntState_CaptureRestore_KeepsReservationAndStage"
        status: pass
    human_judgment: false
  - id: D2
    description: "R06 edges E033-E039, danger and night gating, foreign-activity ownership"
    requirement: "ECON-04"
    verification:
      - kind: unit
        ref: "Phase07HuntTests#Phase07_E033 to Phase07_E039, HuntSafety_DangerAndNight_GateRealHunting, HuntOwnership_ForeignActivities_StayWithTheirOwners"
        status: pass
    human_judgment: false
  - id: D3
    description: "Tracer haul in DT-07 order, personal stacks kept, forged reservations reject, warrior hauls at its post"
    requirement: "NPC-08"
    verification:
      - kind: unit
        ref: "Phase07HaulTests#HaulTracer_OneHauler_CarriesAPileToTheStash, HaulPersonal_OwnStacks_StayWithTheHauler, HaulSnapshot_ForgedReservations_RejectAtomically, HaulWarrior_AtPost_HaulsAndReturns"
        status: pass
    human_judgment: false
  - id: D4
    description: "R15 edges E096-E102, orphan release, danger/night/warrior gating"
    requirement: "NPC-08"
    verification:
      - kind: unit
        ref: "Phase07HaulTests#Phase07_E096 to Phase07_E102, HaulOrphan_OtherActivity_ReleasesLootReservations, HaulSafety_DangerNightAndWarriors_GateRealHauling"
        status: pass
      - kind: command
        ref: "fourteen-edge census (edge-check.cjs 7, own E033-E039 and E096-E102)"
        status: pass
    human_judgment: false

duration: 3h
completed: 2026-12-01
---

# Phase 7 Plan 19: Hunting and Hauling Summary

**Hunters with a real bow and arrows shoot reachable in-range animals from a safe stance through RunCombat.Prepare and carry exactly the meat each animal owned to the stash. Idle NPCs of any role reserve corpse and pile items by ID in DT-07 priority, pick up only what fits below 16 kg and deliver only their cargo. Reservations are validated on restore and released when their holder stops hunting or hauling.**

## Start revision and watch list (Task 1 Step 0)

- PLAN_START = `6589cea18f7cb2e209ccef49295683a4cfbc35e5`. The per-plan ledger file was not written, because the worktree's git dir lies inside the main checkout, which the brief says never to touch.
- `grep -lE "Hauling|Hunting|Ground\(|Access.Pile|Corpse" Phase07*.cs` matched these classes: CampDefinitions, CampSeam, CampTab, Gather, Payment, Refill, Roles, Safety and Wildlife (plus this plan's own two classes).
- Methods of other classes that step an authored session holding a Hunting or Hauling record, a hunter, a corpse or a pile:
  - Phase07RolesTests: `Waiting_OtherDuty_IsNotClaimed`, `Guard_OtherDutyOrCivilian_IsLeftAlone`, the `Engage_*` corpses, and every hunter role-change method (`Change(... "hunter" ...)`).
  - Phase07SafetyTests: `SafetyTracer_ThreatenedExteriorWorker_FleesHomeWithCargo` (its worker holds cargo), `SafetyLease_LeasedSurvivor_IsNeverDecided`, `SafetyReconcile_StaleReferences_ArePruned`, and `Warriors_DangerAndNightfall_KeepCombatDuty` (Hauling seeds).
  - Phase07RefillTests: `UpkeepAct_DefendingArcher_FallsBackAndPileIsAdopted`, via `ArcherDropPersists`, which Phase07ReservesTests `Phase07_E080_MealsRefillsAndDropsCommitOnce` also calls. Also the old-pile cases.
  - Phase07WildlifeTests: the E046 carcass, `WildlifeHits_EmptyOrRepeatedSteps_ApplyOnce`, and the player-shot carcass cases.
  - Phase07PaymentTests: the `CorpseMoney` corpse.
  - Phase07CampSeamTests: the Hauling people seed.
  - Phase07GatherTests: `GatherOwnership_*` (Hauling in the foreign list).
  - Phase07EquipmentTests, ReservesTests, PopulationTests and RoleChangeTests: hunter roles.

## Delivered names

- **`RunCampLoot`** (internal static):
  - Location helpers: `Root`, `InSource` and `InAnySource` (added).
  - Source helpers: `Sources`, `Category`, `Rank`, `Available(inventory, definitions, people, sourceId)` (it takes definitions for the rank) and `At`.
  - Claims and load: `Claimed` and `Full`.
  - Pickup: record `Pickup(Inventory, Received, Whole)`, `Take`, `Plan`, and `Collect`, a shared pickup loop (added) that Hunt uses.
- **`RunCampDuty.Hunt`**:
  - Constants `StanceReachSubunits` = 3 000 and `ClearanceSubunits` = 1 000, and `Stance(definitions)`, which is 12 000.
  - `Decide` and `Act`, with a private `Trip` (Deliver, Chase, Collect, Next).
- **`RunCampDuty.Haul`**: `Decide`, with a private `Trip` (Start, Fetch, Return, plus PickUp through `RunCampLoot.Take`). `Act` stays the identity.
- **`RunCampPeople.State`** instance helpers, in the style of `Release`: `Reserve(itemId, survivorId, quantity)`, `Unreserve(survivorId, itemId)`, `ReservedBy(survivorId)` and `WithReservations`.
- **`RunCampPeople` rules**: `Reconcile` gains `Orphan` release. `Validate` gains `ValidateLoot`, which checks `PEOPLE_HAUL_STAGE`, `PEOPLE_RESERVED_REMAINS`, `PEOPLE_RESERVED_CARGO` and `PEOPLE_RESERVATION_OWNER`. Each surfaces as `RUN_SNAPSHOT_CAMP_PEOPLE_*`.

## Interpretation decisions (recorded for review)

1. **Hunting stance.** A hunter shoots from 12 u ± 3 u on the camp side of its target. That is DT-08 detection (8 u) plus 1 u clearance plus the stop reach, so under 1 s Steps it never scares its target. It keeps one arrow in flight at a time, so no arrow is wasted on an animal that is already dying. The default arrow reach (25 u/s × 2 s = 50 u) exceeds the 15 u window; this is an assumption.
2. **Meat collection shares the hauling rules.** A hunter reserves carcass meat by ID, takes only what fits, and stops at the 16 kg threshold. An unclaimed carcass in range is collected before a new hunt. A hunter's meat delivery is Delivering, matching 07-16's convention ("Delivering food"). A hauler's return stays Hauling ("Hauling loot").
3. **Night.** No hunt, collection or haul trip starts at night, the parallel of 07-16's planning decision 4. A trip in progress continues at night only toward permitted interior targets.
4. **Categories.** Category comes from configuration, never from item IDs:
   - Condition 0 is broken gear first.
   - Money is `Jobs.MoneyItemId`, and ammunition is the 07-15 arrow constant.
   - Usable combat gear is any item in `Combat.Weapons` or `Combat.ArmorByItem`, and food is any item in `definitions.Food`.
   - Containers are storage items worn on the belt or backpack slot or carried with no slot.
   - Clothing is every other item, including the shirt, trousers and coat.
5. **Haul unit.** The haul unit is one item at any depth of a corpse or pile. An item is unavailable while it, an ancestor or a descendant is reserved, so money in a pocket is taken before the garment and a container carries its own contents.
6. **Hauling bag.** Haulers use the storage they actually wear and never equip a looted container in the middle of a trip. This is recorded for review, not silently dropped.
7. **Source choice.** The source holding the highest-priority available category wins, then the nearer source, then the ordinal source ID. Within a source, the order is category, then item ID.
8. **Reservation release.** Reservations are released at the pickup visit, when the trip ends, through 07-10's safety transitions and Apply refusal, and through this plan's Reconcile rule. Reservations never block a player's item action; the NPC rechecks the source at pickup.

**Task 3 seed check.** All four rules are kept. I read the CampSeam, Safety, Roles, Reserves and CampWire seeds; their reservations point at stash items and their Hauling stages are 0 or 1, so no seed fails a rule. Phase07CampSeamTests, Phase07CampWireTests and every other class passed after the rules landed.

## Hand-offs to later plans

- **07-22 (Build, same wave).** Build.Decide runs before Haul.Decide for unassigned workers, so paid work outranks starting a haul (DT-07 unassignedPriority). If Build takes over a Hauling record, keep its Cargo through `with`. This plan's Reconcile releases the dropped loot reservations on the same publish. A worker holding cargo is sent to deliver by Haul.Decide once it is idle again in daylight.
- **07-23 (structural guards, same wave).** Hunter arrows are survivor-sourced, so the tightened `HitsWildlife` still lets them hit animals. Guards are not population rows, so they never reserve or haul (AC-38 is 07-23's).
- **07-18 (People tab, committed).** Hunting, Hauling and Delivering targets are not resolved by `FoundationCampRoster.Activity`. Hunting shows "Hunting", Hauling shows "Hauling loot", and a hunter's Delivering shows "Delivering food".
- **07-25 (presenters).**
  - A hunter is working when its People row is Hunting. Bow release and impact sounds stay the Phase 6 combat presentation.
  - Carcass piles are Loot rows (07-12), and their meat leaves through ordinary pile changes.
  - Hauling has no camp event. Its cue is the People row and the Loot row changes.
- **07-26 (hardening, fix-only).**
  - Include reservations, cargo and Hunting/Hauling stages in the whole-camp round trips, plus guest projection convergence of these People rows (B-18).
  - Provide four-participant races of players against haulers (AC-07, E164).
  - Reconcile `Full` with configuration changed between capture and restore (AC-44): a hauler above a lowered threshold simply returns.
  - Take over every earlier-class assertion and seed-check rule recorded under the objective and Task 3.
- **07-27 (headless drivers).** Add the R06 hunting row and the R15 hauling row: a hunter's kill, collection and delivery, and a corpse hauled to the stash with carrier death. Configure both wildlife caps to 0 and seed animals, or use the opening-dawn animals. Step at most 1 s around shots, kills, pickups and deliveries.
- **07-28 (rendered drivers).** In authored camps, idle NPCs now carry corpse and pile loot to the stash. Rendered Phase 6 drivers that leave loot on the ground and inspect it later must expect that.

**Additional notes for later plans.**
- Hunt and Haul decide nothing over a zero-length Step. A test that expects a decision from `Step(0)` must step a non-zero interval.
- 07-22 and 07-23 may rely on `RunCampPeople.State.Reserve`, `Unreserve` and `ReservedBy`.

## Earlier-plan methods changed by real hauling (standing authorization, 2026-12-01)

Commit 98d8c30 changed only setup, or asserted the true final behavior. No claim was deleted, renamed or skipped. Each is a 07-26 hand-off for review.

| Method | Failing assertion under real hauling | Change |
| --- | --- | --- |
| Phase07RolesTests.Waiting_OtherDuty_IsNotClaimed | the seeded target-less Hauling stub ended Idle | It seeds a real Stage 0 trip with the new `HaulingTrip` helper (money pile at +60 000 and its reservation). The claim is unchanged: the Hauling record and its reservation stay for 3 Steps. |
| Phase07RolesTests.Guard_OtherDutyOrCivilian_IsLeftAlone | the same stub ended Idle | It uses the same `HaulingTrip`. Intent is now +1 (walking to the pile), where the stationary stub had 0. Reservations are cleared before the Idle reseed, because restore now rejects a pile reservation held by an Idle survivor. |
| Phase07SafetyTests.SafetyTracer_ThreatenedExteriorWorker_FleesHomeWithCargo | `ended.Kind` was Hauling, expected Idle | The flight still ends inside with Reason null and the cargo kept. The kept cargo then rides on to the stash (Hauling Stage 1 toward foundation.stash, intent −1, x − 3 000 next Step). |
| Phase07WildlifeTests.WildlifeHits_EmptyOrRepeatedSteps_ApplyOnce | items changed when an idle NPC picked up the carcass meat | It parks the NPCs before the shot (`Phase07HuntTests.Park`). |
| Phase07RefillTests.UpkeepAct_DefendingArcher_FallsBackAndPileIsAdopted, and Phase07ReservesTests.Phase07_E080_MealsRefillsAndDropsCommitOnce (shared `ArcherDropPersists`) | the dropped bow was hauled to a StashCell | It adds a second stand-in at −19 000, 11 u from the drop pile, before the 60-Step loop, so no hauler may take the pile. |

## Deviations from Plan

### Auto-fixed issues

1. **[Rule 2 – correctness] Zero-length Steps.** `Hunt.Act` and both `Decide` methods return nothing when `interval.Now <= interval.Previous`. E038 and E101 require that `Step(0)` fires, reserves, releases and moves nothing. Without the gate, an NPC that reserved in one Step picked up in a following `Step(0)`. Files: RunCampDuty.Hunt.cs and RunCampDuty.Haul.cs (commits a485f18 and 88d45f2).
2. **[Rule 1 – consistency] Stance spot.** `Outcome.TargetX` is a whole subunit, so the stance spot is rounded toward the animal: ceiling on the right, floor on the left. Stage 1 is computed against that same spot, so a stopped hunter is always in Stage 1 and never stuck.
3. **[Rule 3 – helper] Shared pickup loop.** I added `RunCampLoot.Collect` for Hunt and `RunCampLoot.InAnySource` for the people rules. Haul keeps its own `RunCampLoot.Take` loop with a per-item Unreserve, as Task 3 specifies.
4. **Ordering.** E039's hauler-first order needs Haul.Decide, so it landed in the Task 3 commit (88d45f2). Task 2 proved the hunter-first order, the player race and both lease orders.
5. **Test fixtures.**
   - Content validation pins `startingSurvivors` at 8, so the lease races use `Phase07HuntTests.Pair()`, a two-survivor `RunDefinitions` built in code.
   - The E099 outfit-only case asserts that the club is skipped and that lower categories (berries, the pouch) are taken in non-decreasing rank. A carried pouch can hold later items, so the exact list depends on the grid.
   - HaulOrphan accepts Eating or Idle, because the hungry hauler eats in the same Step's action phase. It also asserts that one berry was eaten.
   - The HaulSafety warrior-at-nightfall check asserts "not Hauling", because 07-14's Roles may re-guard it in the same Step after 07-10's Idle.
6. **Scope.** The Task 4 scope check lists ten `src/` files instead of six. The extra four are the earlier-plan test classes changed under the standing authorization (table above). No hub, wire, projectile, policy, safety, wildlife or codec file changed. `grep -c "private const int Version = 1;" RunSnapshotCodec.cs` = 1.
7. **TDD note.** As in 07-01 to 07-16, tests were committed with their implementation, because the hooked strict build rejects test code that does not compile.

## Verification runs (revision 7fc9b2d unless noted)

| Command | Invocation | Result |
| --- | --- | --- |
| Task 1 `check.cjs --case basic.strict-build` | f4abf4b9-045c-4441-abb9-909418ace1df | PASS 1/1 |
| Task 1 test DLL: Phase07HuntTests, WildlifeTests, ReservesTests, CampSeamTests | — | 2, 19, 17 and 21 passed |
| Task 2 `check.cjs --case basic.strict-build` | 6e988a99-1e0c-4ba1-95fe-4efb8325c144 | PASS 1/1 |
| Task 2 Phase06BowTests and all Phase07 classes; partial census (E033–E039) | — | 12 and 393 passed; census exit 0 |
| Task 3 `check.cjs --case basic.strict-build` | f489ffe1-ecfa-4e08-b2a6-3d3e0d01f55b | PASS 1/1 |
| Task 4 `check.cjs --case basic.strict-build,basic.pure` | ec6b1890-d914-4d8a-b592-ccfeb36c9d5c | PASS 2/2 |
| Task 4 Phase07* (406), Phase06DeathTests (7), Phase06SnapshotTests (8) | — | all passed |
| Fourteen-edge census (`edge-check.cjs 7`, own IDs) | — | exit 0 |
| Plan close `check.cjs --pr` | 6ff14366-b747-4825-a126-bb9169ff582c | PASS 4/4 (strict-build, repository, pure, headless), exit 0; no pre-existing failure |
| Plan close `check.cjs --group phase06.headless` | cec29993-fccc-4b49-985d-395248bfedd9 | PASS 6/6 |
| Free space before close | — | D: 117.9 GiB, C: 12.5 GiB |

**Reproduction.** From the worktree root, with `PHASE1_ROOT` set to it, run:

```
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07HuntTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07HaulTests
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
```

**Cleanup.** I deleted only these two `imported-game` payloads with `workspace-cleanup.cjs --apply --path`:
- `6ff14366…/basic.headless/d7eb9174…/imported-game`
- `cec29993…/61dc5eac…/imported-game`

Every report is kept. No game window was opened, and no rendered group, rule suite, full census or binding chain ran.

## Known Stubs

None. `Haul.Act` is the identity by design: pickups and deposits commit in the people slot.

## Threat Flags

None. No endpoint, protocol member, action kind or public type was added. T-07-91 to T-07-95 are mitigated as planned.

## Self-Check: PASSED

- The files exist: RunCampLoot.cs, RunCampDuty.Hunt.cs, RunCampDuty.Haul.cs, RunCampPeople.cs, Phase07HuntTests.cs and Phase07HaulTests.cs.
- The commits are in HEAD's history: 606cb43, a485f18, 88d45f2, 98d8c30 and 7fc9b2d.
