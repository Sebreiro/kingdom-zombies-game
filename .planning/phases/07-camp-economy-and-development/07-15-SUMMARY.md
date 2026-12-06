---
phase: 07-camp-economy-and-development
plan: "15"
subsystem: core
tags: [csharp, camp-policy, npc-upkeep, food, arrows, equipment, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-02 DT-07 Equipment and DT-08 Food settings; 07-06 StashQuantity and minting helpers; 07-07 RunPopulation.Ordinary; 07-10 Upkeep hooks, dispatcher, Apply/Permit, Frame/Of and the post-tick action phase; 07-14 Roles yield contract"
provides:
  - "RunFood.Prepare(..., decimal? cooldownMilliseconds = null): one FoodAvailableAt with the 6 s NPC and 2 s player cooldowns (B-10)"
  - "RunCampSupplies: hunger, meal choice, reserves, calm (RestStartedAt and FlinchAt), stash geometry, Withdraw and TopUp"
  - "RunCombatRefill beside RunCombat (B-19): Refill, Ready, FreeCarriedCell, CellIn, Stow, DropToPile, Fallback, Result"
  - "RunCampEquipment: Change, Plan, Execute, MissingEssentials, StashSupplies, Broken, DepositBroken"
  - "RunCampDuty.Upkeep NecessaryFood, EssentialRestocking, Equipment and Act filled"
  - "Phase07ReservesTests (E075 to E081), Phase07RefillTests, Phase07EquipmentTests (E068 to E074)"
affects: [07-16, 07-18, 07-19, 07-26, 07-27, 07-28, 07-29, Phase 8]

actuals:
  tokens: 48000
  tasks: 4
  commits: 4
plan_head_before: 627960d4c9ffb6398ed386760300530ca46d216d
plan_head_after: 41f61ed26b40d755fca1cad8a1894ca6f5384c6c

tech-stack:
  added: []
  patterns:
    - "Upkeep.Act tends each unleased ordinary survivor in ordinal order over one running frame root: Arm (refill, fallback), Eat, Equip, Stock"
    - "Equipment decisions are activity records: CollectingEquipment Stage 0 (stash) or Stage 1 (in place), DecidedAt stamped with the deciding Step's Now"
    - "Swaps are delivered RunStash.Deposit / RunItemTransfer.Move steps, each checked with IsValid; a failed step leaves the slot as it was"

key-files:
  created:
    - src/godot-game/core/RunCampSupplies.cs
    - src/godot-game/core/RunCombatRefill.cs
    - src/godot-game/core/RunCampEquipment.cs
    - src/godot-game/tests/verification/Phase07ReservesTests.cs
    - src/godot-game/tests/verification/Phase07RefillTests.cs
    - src/godot-game/tests/verification/Phase07EquipmentTests.cs
  modified:
    - src/godot-game/core/RunFood.cs
    - src/godot-game/core/RunCampDuty.Upkeep.cs

key-decisions:
  - "Survivor.FoodAvailableAt stays the single food-cooldown authority: NPC meals pass the DT-08 6 000 ms through RunFood.Prepare, controlled meals keep 2 000 ms"
  - "The calm rule reuses RestStartedAt and FlinchAt (5 s each); top-ups serve any calm NPC at the stash"
  - "A RestockingArrows trip starts only for a bow-role NPC that carries a usable bow; a missing bow stays with 07-14 Roles (Waiting) or the Equipment acquisition"
  - "Upkeep.Equipment claims only Idle, WaitingForEquipment, Guarding and CollectingEquipment records, so it never interrupts a work duty"
  - "An at-stash equipment decision holds position (TargetX null); a decision is also made at the stash when carried broken gear needs depositing"

requirements-completed: [NPC-04, NPC-05]

coverage:
  - id: D1
    description: "NPC meals with the 6 s cooldown on FoodAvailableAt; plain, leased and hostile never fed (AC-19, B-10)"
    requirement: "NPC-05"
    verification:
      - kind: unit
        ref: "Phase07ReservesTests#UpkeepTracer_HungryNpc_EatsWithNpcCooldown, UpkeepTracer_ControlledMeal_KeepsPlayerCooldown, UpkeepTracer_PlainLeasedHostile_NeverEat, UpkeepTracer_FedNpc_KeepsItsActivity"
        status: pass
    human_judgment: false
  - id: D2
    description: "Shared refill, stow, drop pile and fallback beside RunCombat (AC-20, B-19)"
    requirement: "NPC-05"
    verification:
      - kind: unit
        ref: "Phase07RefillTests (9 methods)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Food and arrow restocking with the 5 s calm rule; edges E075 to E081 (AC-19, AC-20)"
    requirement: "NPC-05"
    verification:
      - kind: unit
        ref: "Phase07ReservesTests#Restock_* and Phase07_E075 ... Phase07_E081"
        status: pass
    human_judgment: false
  - id: D4
    description: "Equipment ranking, 20 s decisions, acquisition, container-preserving swaps; edges E068 to E074 (AC-17, AC-18)"
    requirement: "NPC-04"
    verification:
      - kind: unit
        ref: "Phase07EquipmentTests (14 methods)"
        status: pass
    human_judgment: false

duration: 41min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 15: NPC Food, Arrows and Gear Upkeep Summary

**Camp NPCs now look after themselves with real items. A hungry NPC (Health at most 60 % or Stamina at most 30 %) eats its carried food where it stands, with the 6 s NPC cooldown written to the same `FoodAvailableAt` the player's 2 s meal uses, and walks to the stash for food when it carries none. A calm NPC at the stash keeps 3 food items and its role's 30 or 60 arrows. An empty arrow hand beside a held bow refills from carried arrows every Step. In a fight, an NPC whose loadout cannot attack switches to its best carried melee weapon or fists, stowing the unusable item first or dropping it into a persistent loot pile. NPCs fetch missing role weapons at once and upgrade weapons, protection and storage at most every 20 s outside danger. Replaced and broken gear goes back to the stash with every container descendant, and nothing is created or deleted.**

## Outline deviation 3 (resolved: see "Orchestrator-authorized fix" at the end)

`check.cjs --pr` fails `basic.pure` with exactly five earlier-plan Tier-1 methods (list below). Each fails only because NPCs now restock or fetch gear by design. Per the plan's verification rule, this blocks the plan: these methods are not a pass, and the plan stops here. No other plan's test class was edited. The common cause is 07-14's `Phase07RolesTests.Camp()` fixture, which moves the stash anchor onto the start position (−8 000) shared by every NPC. Every NPC therefore stands at the stash: it takes stash backpacks and belts in its first Step, and after 5 s of calm it is topped up with food and, for bow roles, arrows. The 07-10 warrior case is the one the plan predicted.

| Class.method | Failing assertion | Cause (intended upkeep) |
|---|---|---|
| `Phase07SafetyTests.Warriors_DangerAndNightfall_KeepCombatDuty` | line 348 `stopped.Kind.ShouldBe(Idle)`: was `CollectingEquipment` | After its nightfall stop, the weaponless melee warrior at +30 000 fetches stash clubs (07-14 yield → Equipment acquisition, AC-17). |
| `Phase07RolesTests.Waiting_EmptyStash_KeepsRoleAndWaits` | line 230 `session.Inventory.NextItemId.ShouldBe(next)`: 76 → 82 | The waiting hunter and the other NPCs at the moved stash become calm after 5 s and are topped up to 3 food (split stacks) and 30 arrows (AC-19 local restocking). |
| `Phase07RolesTests.Phase07_E063_EmptyCargoGearStashAndWallsStayValid` | line 573 `ActivityOf(Fourth).ShouldBeNull()`: an Idle record with DecidedAt | The new gatherer at the stash takes the default stash's small backpack and belt (storage upgrade, AC-17). DecidedAt lives on the activity record. |
| `Phase07RolesTests.RolesTracer_NothingToDeposit_ClearsTheMarker` | line 102 `ActivityOf(Fourth).ShouldBeNull()` (its `Items` check follows) | Same storage upgrade as E063. |
| `Phase07RolesTests.Engage_BlockedOrCivilian_NeverCloses` | `Phase07SafetyTests.Seed` restore → `RUN_SNAPSHOT_CAMP_ACTIVITY` (inside `SeedWorker`) | During `SeedWorker`'s first Step, survivor-02 at the moved stash gets an Idle record from its storage upgrade. `SeedWorker` then appends a second activity row for the same survivor. |

Options for the orchestrator or 07-26 (none is applied here):
- Update the fixtures: put the stash anchor away from the NPCs, or use a stash without backpacks, belts and food.
- Let `SeedWorker` replace an existing row instead of appending.
- Assert the upkeep effects in the five methods.

## Performance

- **Duration:** about 41 min (16:49Z to 17:30Z, 2026-12-01)
- **Tasks:** 4 of 4
- **Files:** 6 created, 2 modified (3 433 insertions, 12 deletions)

## Accomplishments

- **Task 1, tracer (1b2b914):**
  - `RunFood.Prepare` gains the optional cooldown.
  - `RunCampSupplies` gains Hungry, Cargo and MealItem.
  - `NecessaryFood` decides Eating, and `Act` eats on the frame root.
  - Four tracer methods.
  - Tracer gate: the automated verify was re-run before expansion and passed (strict build; Reserves 4/4, Recovery 4/4, Safety 22/22).
- **Task 2 (d8acd32):** `RunCombatRefill` and the Arm step in `Act`; Phase07RefillTests 9/9.
- **Task 3 (44bf91d):** the restocking functions, the hunger and arrow trips, the Stock step, and E075 to E081; Phase07ReservesTests 17/17.
- **Task 4 (41f61ed):** `RunCampEquipment`, the Equipment hook, the Equip step, and E068 to E074; Phase07EquipmentTests 14/14.

## Final names and signatures

These are the delivered names. Renames and additions against "Artifacts this phase produces" are marked.

- **RunFood:** `Status Prepare(RunPublication current, Survivor survivor, Request request, out RunInventory? inventory, out Survivor? fed, decimal? cooldownMilliseconds = null)`. The delivered callers are unchanged.
- **RunCampSupplies:** all members are `internal static`.
  - `Hungry(Survivor, RunDefinitions)` and `Cargo(Activity?) → ImmutableHashSet<long>`. Delivered Cargo already holds long IDs, so nothing is parsed.
  - `MealItem(RunInventory, RunDefinitions, string survivorId, ImmutableHashSet<long> cargo)`.
  - `BowRole`, `MeleeRole` and `ArrowTarget`, each taking `(RunDefinitions, string role)`.
  - `ReserveFood(inventory, definitions, survivorId, cargo)` and `CarriedArrows(inventory, survivorId, cargo)`.
  - **Added:** `StashFood(inventory, definitions)`.
  - `Calm(Survivor, RunDefinitions, long now)`, `StashX(RunWorld)` and `AtStash(RunWorld, Survivor)`.
  - **Added:** `TripReach(RunWorld) = (StashUnits − 1) × 1 000`.
  - `Withdraw(inventory, definitions, population, survivorId, ImmutableArray<string> definitionIds, int quantity, cargo) → (RunInventory inventory, int moved)`.
  - `TopUp(inventory, definitions, population, Survivor survivor, cargo) → RunInventory`.
- **RunCombatRefill:**
  - Constants `BowItem` ("IT-07") and `ArrowItem` ("IT-02"). **Added:** the property `Hands`.
  - `Refill(inventory, definitions, population, survivorId, excluded)` and `Ready(inventory, definitions, survivorId)`.
  - `FreeCarriedCell(inventory, definitions, survivorId, itemId)`. **Added:** `CellIn(inventory, definitions, container, item)` (one container's first free cell).
  - `Stow(inventory, definitions, population, survivorId, itemId)`.
  - `DropToPile(inventory, world, loot, owner, itemId) → Result?`, with pile IDs `{survivorId}.drop.{n}`.
  - `Fallback(RunPublication current, Survivor survivor, ImmutableArray<string> meleePreference, ImmutableHashSet<long> excluded) → Result?`.
  - **Added** predicates: `Usable`, `Melee`, `InHand`, `IsArrow` and `IsBow`.
  - `sealed record Result(RunInventory Inventory, RunWorld World)`.
- **RunCampEquipment:**
  - `sealed record Change(string Slot, long ItemId)`.
  - `Plan(inventory, definitions, survivor, cargo, bool includeStash) → ImmutableArray<Change>`.
  - `Execute(inventory, definitions, population, survivor, plan, cargo, bool atStash) → RunInventory`.
  - `MissingEssentials(inventory, definitions, survivor)` and `StashSupplies(inventory, missing)`.
  - **Added:** `Broken(inventory, survivorId, cargo)`.
  - **Changed:** `DepositBroken(inventory, definitions, population, survivorId, cargo)` takes `population` so that each deposit is checked with IsValid.
- **RunCampDuty.Upkeep:** `NecessaryFood`, `EssentialRestocking` and `Equipment` keep the 07-10 signatures, as does `Act(RunPublication root, RunCamp.Interval interval) → RunCamp.Bundle`.

**Activity conventions (for 07-18):**
- Eating: TargetId is the meal item ID as an invariant string.
- RestockingFood, RestockingArrows and CollectingEquipment Stage 0: TargetId is `foundation.stash`.
- CollectingEquipment Stage 1 (in place): TargetId null.
- `Activity.DecidedAt` is the last equipment decision.
- `Act` turns a CollectingEquipment record Idle in the same Step it executes. The record is therefore published only while the NPC walks to the stash or waits there in danger.

## Interpretation decisions (from the plan, verbatim)

- **Calm clock (AC-20, 5 s).** The delivered `Survivor.RestStartedAt` is the calm authority (B-10 spirit, no parallel timer). It is reset by any hostile within 12 u and by any attack (stamina spend), and `FlinchAt` covers hits from beyond 12 u. Restocking transfers happen only at the stash, which lies inside the refuge, so the rule never restocks earlier than the specification allows. An NPC that has just come in from exterior work without a fight also waits until it has been inside for 5 s; that is the documented conservative edge.
- **Restocking is local (AC-19 safe/local).** Reserves are topped up whenever a calm NPC is at the stash, for any reason. Dedicated trips happen only for need: hungry with no carried food, a bow role with no arrows, or a hand-weapon role with no usable weapon while the stash has one. A fresh production start therefore changes nothing, because NPCs start fed, unassigned and outside the 4 u stash reach. The Phase 6 start scenario keeps the configured initial stash.
- **Equipment decisions.** A decision is a gear trip start, a local or in-place decision outcome, or an executed change at a restock-trip completion, and each stamps `DecidedAt`. An upgrade needs 20 s since the last decision. Upgrades are decided when the NPC is at the stash, or in place for gear it already carries. Gear trips from afar are made only to acquire a missing essential. They come from the Equipment hook, which runs after `Roles.Decide`: committed 07-14 yields exactly when the stash can supply every missing group, and a warrior Guarding at its post also yields. Acquiring a missing essential is not an upgrade, so the 20 s interval does not delay it.
- **Civilian hands.** The DT-07 preferences name weapons only for melee and bow roles, so gatherers and unassigned NPCs take protection and storage but never weapons. A civilian's flee-first behavior is unchanged.
- **Cargo.** Refill, fallback, rankings and reserves never use cargo items, which are hauled or gathered loot. A hungry NPC eats reserve food first and gathered cargo food only when it has no reserve.

## Hand-offs to later plans (from the plan, verbatim)

- **07-14 (Roles, same wave, committed).** This plan honors 07-14's hand-off: when Roles yields because the stash supplies every missing group, `Upkeep.Equipment` acquires the gear, and an NPC waiting at the stash is equipped as soon as the stash receives the item. `RunCampEquipment.MissingEssentials` duplicates the `Roles.Essentials`/`Roles.Missing` derivation instead of calling it, so either same-wave execution order compiles. 07-29 is the final authority for this duplicate: its ledger row K-04 folds `RunCampEquipment.MissingEssentials` and `StashSupplies` into `RunCampDuty.Roles`, and any expectation that differs between the two derivations is resolved there to the Roles rule. Duty outcomes must derive their Activity from the passed record with `with`, so Cargo and DecidedAt survive (07-10 rule). Any mismatch between the two derivations is recorded in 07-15-SUMMARY.md for 07-29 (K-04), through the 07-26 and 07-32 inventories (H-22, J-08).
- **07-16 (Gather, same wave).** Gathered food in Cargo is not a reserve. A calm gatherer at the stash is topped up to 3 reserve items after its delivery.
- **07-19 (Hunt and Haul).** `Upkeep.Act` runs before `Hunt.Act` in each Step, so a spent hand stack is refilled before the next shot. `Hunt.Decide` should not start a hunt with zero `CarriedArrows`; 07-15's RestockingArrows trip takes precedence. Hauled items in Cargo are never consumed or equipped by upkeep.
- **07-26 (hardening).** Include DecidedAt, upkeep activities, refilled hands, adopted drop piles and FoodAvailableAt in the whole-camp round trips, plus guest projection convergence (B-18). Also take the earlier-plan Tier-1 assertions recorded under outline deviation 3.
- **07-27 (headless drivers).** Add the headless equipment and reserves rows: a hunter's refill and restock, a warrior's fallback and gear trip, and an NPC meal. Step at most 1 s around the 5 s, 6 s and 20 s edges.
- **07-28 (rendered drivers).** A fresh start makes no upkeep change. Recruits or role changes near the stash do top up food and may take storage gear from the stash; Phase 6 rendered drivers that take stash items after those actions must expect it.
- **Phase 8 (COMBAT-04).** `RunCombatRefill.Refill` and `Fallback` are survivor-based and camp-free, so zombie refill and fallback can reuse them. COMBAT-04 credit stays with Phase 8.

Additional notes for later plans:

- **07-29 (K-04):** no mismatch between `RunCampEquipment.MissingEssentials`/`StashSupplies` and `Roles.Essentials`/`Missing`/`Supplies` was found; both use the same group rule and the same "usable" test.
- **07-19:** a hunter in a Hunting record is not claimed by `Upkeep.Equipment`, which handles only Idle, WaitingForEquipment, Guarding and CollectingEquipment. `Hunt.Decide` must still check for a usable bow.
- **07-18:** CollectingEquipment Stage 1 is almost never published, because it executes in the same Step.

## Deviations from Plan

### Auto-fixed and design clarifications

1. **[Rule 1 - Conflict with 07-14] The arrow trip needs a usable bow.** Found in Task 3: an unarmed bow-role NPC took RestockingArrows ahead of 07-14's WaitingForEquipment, which flipped six Roles methods. The trip now starts only when the NPC carries a usable bow. A missing bow stays with Roles (Waiting) or the Equipment acquisition. Commit 44bf91d.
2. **[Rule 2 - Correctness] Equipment claims only Idle, WaitingForEquipment, Guarding and CollectingEquipment.** Otherwise an NPC on a work duty (Gathering, Hauling and so on) passing the stash would lose its task. Commit 41f61ed.
3. **[Rule 1 - Boundary] At-stash decisions hold position (TargetX null).** The plan gives TargetX `StashX`. With the 3 u trip reach, an NPC standing exactly at the 4 u stash edge would otherwise walk; E068 requires it to swap in place. Commit 41f61ed.
4. **[Rule 2] An Idle record also clears the camp intent.** When Stock or Equip turns a trip Idle, the walking intent is cleared too. Otherwise an NPC that arrived between 3 u and 4 u would keep walking past the stash. Commits 44bf91d and 41f61ed.
5. **[Rule 2] Contents and broken gear.** An old container's contents try the new container first, then the other carried storage, so the "berries in the field backpack" truth holds. Carried broken gear also triggers an at-stash decision, so `DepositBroken` has a permitted decision to run in. Commit 41f61ed.
6. **[Test shape]**
   - The meal tracer puts survivor-02 outside the borders (−20 000), so that safe-rest healing does not move the exact Health pins. `FoodAvailableAt` is pinned as start + 7 000, where start is the post-opening Now (07-14 tip).
   - `Restock_HungryWithoutFood` accepts Idle right after the first bite, because rest regeneration can lift Health above 60 %. It also expects the reserve topped back up to 3 (local restocking).
   - E068's 12 u split is proven with direct `Upkeep.Equipment` and `Upkeep.Act` calls, because a threatened warrior is Defending and a threatened civilian flees before the Equipment hook.
7. **[TDD note]** All four tasks are `tdd="true"` on an `execute` plan. As in 07-01 to 07-14, each task's tests were committed with its implementation, because the hooked strict build rejects test code that does not compile.

**Total deviations:** 5 auto-fixed or clarified, plus test shapes. **Impact:** none on the planned contract. Outline deviation 3 (above) blocks `--pr`.

## Known Stubs

None. The 07-10 Upkeep stubs are resolved.

## Threat surface

The plan's threat model covers every new surface:

- **T-07-71:** only delivered transfer operations are used, each checked with IsValid, and FinishStep's ValidInventory still applies.
- **T-07-72:** leased and Hostile survivors are skipped (E074, E081, UpkeepTracer_PlainLeasedHostile).
- **T-07-73:** host order decides stash races (E074, E081).
- **T-07-74:** drop piles are adopted and never deleted.
- **T-07-75:** cost is bounded.

No endpoint, protocol member, snapshot member, action kind or public type was added.

## Plan-close verification

`PLAN_START` = 627960d4c9ffb6398ed386760300530ca46d216d. Tested revision: 41f61ed26b40d755fca1cad8a1894ca6f5384c6c (clean).

| Command | Invocation | Result |
|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | n/a | 119.4 GiB free on the checkout drive, 12.6 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | `805b7583-70ee-4864-b395-25b737e69141` | **FAIL 3/4.** basic.strict-build, basic.repository and basic.headless pass. basic.pure: 536 total, 531 passed, **5 failed** (the deviation-3 list above), 0 skipped. None is in the 07-01 Step 0 baseline (which had none), so this blocks. |
| `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless` | `33d6d1d2-5f38-47f2-a2a0-da34da52e529` | Exit 0, PASS 6/6 |
| Task 4 partial edge census (`node -e ... edge-check.cjs 7`, own E068 to E081) | n/a | Exit 0. E068 to E081 are discovered; only later plans' edges remain EDGE_TEST_MISSING |

Per-task cadence (test DLL with `PHASE1_ROOT` set; every run Failed 0, Skipped 0 unless noted):

- **Task 1:** strict build `674cede0-dade-4a94-acd3-bcc0e72cae0f` PASS. Reserves 4/4, Recovery 4/4, Safety 22/22 and Roles 26/26.
- **Task 2:** strict build `082ec109-9ba3-4ceb-974d-832c6054ab2e` PASS. Refill 9/9, Bow 12/12, Snapshot 8/8, Reserves 4/4, Safety 22/22, Roles 26/26 and Melee 14/14.
- **Task 3:** strict build `caeb6bb1-0a18-414b-a99b-0b6c753b17a4` PASS. Reserves 17/17, Refill 9/9, Stash 9/9, CampSeam 21/21 and Safety 22/22. Roles 25/26: `Waiting_EmptyStash_KeepsRoleAndWaits` fails (deviation 3). The partial census exits 0.
- **Task 4:** strict build `14184ed3-c3f1-4741-9d7e-8b07e918001a` PASS. Equipment 14/14, Reserves 17/17, Minting 5/5, Refill 9/9, Movement 12/12 and CampSeam 21/21. Safety 21/22 and Roles 22/26 (deviation 3). The partial census exits 0.

All acceptance greps pass:

- `decimal? cooldownMilliseconds = null` appears once in RunFood.
- In RunCampDuty.Upkeep: `NpcCooldownMilliseconds`, `RunFood.Prepare(`, `RunCombatRefill.Refill(`, `RunCombatRefill.Fallback(`, `RunCampEquipment.Execute(`, `RunCampEquipment.MissingEssentials(` and `DecisionIntervalMilliseconds` each appear once.
- `Refill(`, `Fallback(` and `DropToPile(` each appear once in RunCombatRefill, and `Plan(` once in RunCampEquipment.
- In RunCampSupplies: `RestStartedAt` 2 and `RestockCalmMilliseconds` 1.
- There are 7 `Phase07_E07[5-9]/E08[01]` methods and 7 `Phase07_E06[89]/E07[0-4]` methods.
- These greps print 0 for every file they cover: publishing calls, role literals, item literals outside the two RunCombatRefill constants, and `RunCampDuty.Roles.`.
- The plan-only diff check is empty for FoundationSession, RunCampPolicy, RunCampPeople, RunCampActions.Economy, RunCombat, RunDeathAndLoot and RunStash.

Known and not a `--pr` failure: R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) is outside Tier 1 and was not run. 07-30 rebinds it.

No game window opened. No rendered group, rule suite, full census or binding chain ran.

## Cleanup

The results above were recorded first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path <entry>` deleted only the two `imported-game` payloads:

- `.local/runs/game-tests/805b7583-70ee-4864-b395-25b737e69141/basic.headless/36770c1b-7c20-41e1-8545-d2c2a3637035/imported-game`
- `.local/runs/game-tests/33d6d1d2-5f38-47f2-a2a0-da34da52e529/4df69773-8016-4a74-95fe-56cb2e2423fe/imported-game`

All reports stay until the phase ends.

## How to reproduce

From the worktree root at 41f61ed, with `PHASE1_ROOT` set to that root for the DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07ReservesTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07RefillTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07EquipmentTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-trait "Tier=1"
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
node src/godot-game/tools/game-tests/edge-check.cjs 7
```

## Self-Check: PASSED

All six created files exist. Commits 1b2b914, d8acd32, 44bf91d and 41f61ed are ancestors of HEAD. The plan is complete in code and tests, but it is stopped for the orchestrator by outline deviation 3. `requirements-completed` stays empty until the orchestrator resolves the five methods.

## Orchestrator-authorized fix

The orchestrator authorized a scoped, test-only fix for outline deviation 3. Under 07-26's move rules, only `Phase07RolesTests.cs` and `Phase07SafetyTests.cs` changed, and no production code changed. Commit 535bb6f (`test(07-15): isolate roles and safety tests from NPC upkeep`).

| Method | Resolution |
|---|---|
| `Phase07RolesTests.RolesTracer_NothingToDeposit_ClearsTheMarker` | Isolated. The new `NoUpgrades` helper withdraws the stash's body gear (protection and storage), so the gatherer at the stash has no upgrade to take. The claim (marker cleared in one Step, no record, nothing moved) is unchanged. |
| `Phase07RolesTests.Phase07_E063_EmptyCargoGearStashAndWallsStayValid` | Isolated. `NoUpgrades` runs in the main case and in its `EmptyStashWaitsWithoutCreating` and `VanishedCargoIsDropped` helpers. After the first fix, these helpers failed the same way: the other NPCs at the stash took its backpack and belt. The stash-unchanged checks still compare the remaining stash. |
| `Phase07RolesTests.Waiting_EmptyStash_KeepsRoleAndWaits` | Isolated. The new `NoFood` helper withdraws the stash food. The waiting hunter carries its full `HunterArrowReserve` of arrows, so no calm top-up applies. The stash arrows, the hunter's carried items, the item count and `NextItemId` are still pinned. A new check pins the hunter's missing group to the bow alone (`[["IT-07"]]`). |
| `Phase07RolesTests.Engage_BlockedOrCivilian_NeverCloses` | `Phase07SafetyTests.SeedWorker` now replaces the survivor's existing activity row instead of appending a duplicate, which was the `RUN_SNAPSHOT_CAMP_ACTIVITY` rejection. |
| `Phase07SafetyTests.Warriors_DangerAndNightfall_KeepCombatDuty` | Asserts the final behavior. In this scenario a weaponless melee warrior does not stay Idle: Roles yields when the stash has clubs, and a club in hand would make Roles send it to guard. After the nightfall stop, the record is `CollectingEquipment` with `TargetId` `foundation.stash` and `Reason` null, so it is an equipment trip and not a nightfall return. Intent −1 toward the stash. The cargo, the empty reservations and the nightfall event are still pinned. The day/danger half is unchanged. |

Every test method and every `Phase07_E###` method keeps its name and its claim. Each class's assertion count went up: three new assertions in the warrior case and one in the waiting case.

Verification (the test DLL ran with `PHASE1_ROOT` set):

- Strict build: `266e914e-9757-46e2-a69f-6059496b919e`, PASS.
- Phase07RolesTests: 26/26.
- Phase07SafetyTests: 22/22.
- Phase07MovementTests: 12/12. This class also calls `SeedWorker`.
- `node src/godot-game/tools/game-tests/check.cjs --pr` on the clean tree at 535bb6f: `63d7b560-4f30-4ab3-91cb-ae40401e966b`. Exit 0, PASS 4/4 (basic.strict-build, basic.repository, basic.pure and basic.headless).

07-15 is complete. `requirements-completed` is NPC-04 and NPC-05, the requirements this plan owns. The STATE blocker is cleared.
