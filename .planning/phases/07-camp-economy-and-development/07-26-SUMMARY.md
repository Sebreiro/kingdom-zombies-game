---
phase: 07-camp-economy-and-development
plan: "26"
subsystem: camp-snapshot-validation
tags: [restore-validation, snapshot, clock, wildlife, plants, guards, test-moves, hardening]
status: complete

requires:
  - phase: 07-09
    provides: "RunCampClock.DawnEventId, opening dawn, b86fd38 ClockPhaseEnd skip"
  - phase: 07-12
    provides: "AuthoredMap, AnimalId, WildlifeDay"
  - phase: 07-16
    provides: "PlantDay, PLANT_SET (PlantDay 0 half left out)"
  - phase: 07-19
    provides: "PEOPLE_* rules (all four kept)"
  - phase: 07-23
    provides: "SlotId, ValidSource, GUARD_SLOT_SOURCE (b) and (c); rule (a) left out"
provides:
  - "RunCampClock.Validate: CLOCK_PROCESSED_ID and CLOCK_PHASE_END"
  - "RunCampResources.Validate: authored-only WILDLIFE_ZONE, WILDLIFE_ID, PLANT_REFILL_DAY, WILDLIFE_BATCH_DAY, and the PlantDay 0 half of PLANT_SET"
  - "RunCampGuards.Validate: GUARD_SLOT_SOURCE rule (a) slot identity"
  - "Six CampSeam_ restore-rule methods; CampSeam, CampWire and Population seeds in canonical final form"
  - "Review record of the 16 earlier classes and the 07-32 hand-off table"
affects: [07-27, 07-29, 07-30, 07-32]

actuals:
  tokens: 10016
  tasks: 4
  commits: 4
plan_head_before: 35712915c61c8c3f90011eaabf603a7a2b363277
plan_head_after: c6678052e09e99ac8679b88398f096b1ad4a86eb

tech-stack:
  added: []
  patterns:
    - "Restore rules that depend on the authored map gate on RunCampResources.AuthoredMap, so plain sessions stay exempt"
    - "Canonical-ID rules rebuild the ID from its parts and compare ordinally, which rejects padded, signed and non-ASCII digits"

key-files:
  created: []
  modified:
    - src/godot-game/core/RunCampClock.cs
    - src/godot-game/core/RunCampResources.cs
    - src/godot-game/core/RunCampGuards.cs
    - src/godot-game/tests/verification/Phase07CampSeamTests.cs
    - src/godot-game/tests/verification/Phase07CampWireTests.cs
    - src/godot-game/tests/verification/Phase07PopulationTests.cs

key-decisions:
  - "07-26: CLOCK_PROCESSED_ID matches processed IDs against the static RunCampDefinitions.KnownDawnEvents for the clock's own Day, never the configured DawnEvents"
  - "07-26: CLOCK_PHASE_END allows a null phase end only on the unstepped clock (elapsed 0), as the 07-09 amendment requires, and keeps the saturated long.MaxValue end valid"
  - "07-26: zone, animal-ID and section-day rules apply only on authored maps; plain sessions keep free-form animals and day-0 sections"
  - "07-26: the converse rule (an animal of the clock day requires its processed ID) is rejected because E045 restores a day-2 snapshot without dawn.2.introduce-wildlife"
  - "07-26: GUARD_SLOT_SOURCE rule (a) is adopted; Phase07PopulationTests E055's slot seed moved in the same commit under the standing orchestrator authorization"
  - "07-26: 07-19 kept all four PEOPLE_* rules, so RunCampPeople.cs is unchanged"

patterns-established:
  - "RejectFor and Restores helpers in Phase07CampSeamTests: an edited capture rejects atomically with its named RUN_SNAPSHOT_CAMP_ problem, or restores into a fresh session and re-captures the edited bytes"

requirements-completed: []

coverage:
  - id: D1
    description: "Forged processed IDs and an overdue or unscheduled phase end reject on restore atomically; ordered subsets of the current day's IDs and the unstepped clock restore"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07CampSeamTests.cs#CampSeam_ForgedProcessedIds_RejectAtomically"
        status: pass
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07CampSeamTests.cs#CampSeam_PhaseEndNotAfterElapsed_RejectsAtomically"
        status: pass
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07CampSeamTests.cs#CampSeam_MalformedCampData_RejectsAtomically"
        status: pass
    human_judgment: false
  - id: D2
    description: "On authored maps, non-DT-09 zones, non-canonical animal IDs and stale PlantDay or WildlifeDay reject atomically; E045, E031-form and plain-session states restore"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07CampSeamTests.cs#CampSeam_ForgedAuthoredAnimals_RejectAtomically"
        status: pass
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07CampSeamTests.cs#CampSeam_StaleSectionDays_RejectAtomically"
        status: pass
    human_judgment: false
  - id: D3
    description: "Guard slots must be their own structure's DT-11 socket or attachment, target a hostile and be ready within one interval"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07CampSeamTests.cs#CampSeam_ForgedGuardSlots_RejectAtomically"
        status: pass
    human_judgment: false
  - id: D4
    description: "Legitimate stepped authored camps (0, 599 999, 600 000, 899 999, 900 000, 900 001 ms), a camp fixture and the earlier restore edges still round-trip byte for byte"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07CampSeamTests.cs#CampSeam_SteppedAuthoredCamp_RestoresUnderTightenedRules"
        status: pass
      - kind: unit
        ref: "DLL --filter-method E003, E028, E031, E045, E166, GuardSnapshot_StructureShots_RoundTripByteIdentical, E144, E151 (8/8); E038, E101 (2/2)"
        status: pass
    human_judgment: false
  - id: D5
    description: "The 16 earlier classes pass at the final Phase 7 behavior, with no lost edge method and no lower Assert count"
    verification:
      - kind: other
        ref: "node src/godot-game/tools/game-tests/check.cjs --pr (56335646-6d5c-46e0-9183-8ee64951469a), basic.pure 751/751"
        status: pass
    human_judgment: false

duration: 25min
completed: 2026-12-02
---

# Phase 7 Plan 26: Restore-time camp validation and earlier-class moves Summary

**Restore now rejects forged clock IDs, overdue or unscheduled phase ends, off-map animals, non-canonical animal IDs, stale plant and wildlife days, pre-dawn plants and misattributed guard slots, each atomically with a named `RUN_SNAPSHOT_CAMP_*` diagnostic. Every legitimate stepped authored camp still round-trips, and the 16 earlier classes pass at the final behavior.**

PLAN_START: 35712915c61c8c3f90011eaabf603a7a2b363277

## Performance

- **Duration:** about 25 min (2026-12-02T00:31Z to 00:56Z)
- **Tasks:** 4 of 4
- **Files:** 6 modified (455 insertions, 49 deletions)
- **Commits:** cef15f7 (Task 1), 71574e3 (Task 2), b587857 (Task 3), c667805 (Task 4). Tasks 2 to 4 found nothing to change, so their commits are empty records of the review and its runs.

## Accomplishments

- **Clock (`RunCampClock.Validate`):**
  - `CLOCK_PROCESSED_ID`: each processed ID must equal `DawnEventId(Day, e)` for an event `e` in the static `RunCampDefinitions.KnownDawnEvents`, compared ordinally. Other-day, unknown-event, padded, Arabic-Indic, case, trailing-space and foreign-prefix IDs reject.
  - `CLOCK_PHASE_END`: PhaseEndsAt must be strictly after Elapsed. Two exceptions: the saturated `long.MaxValue` end, and null on the unstepped clock (Elapsed 0).
- **Resources (`RunCampResources.Validate`, authored maps only):**
  - `WILDLIFE_ZONE`: the animal's zone is a DT-09 wildlife zone.
  - `WILDLIFE_ID`: the ID rebuilds exactly through `AnimalId`, with n ≥ 1.
  - `PLANT_REFILL_DAY` and `WILDLIFE_BATCH_DAY`: when the current day's refill or batch ID is processed, that section's day equals the clock day.
  - The PlantDay 0 half of `PLANT_SET`: no plant exists before the opening dawn.
- **Guards (`RunCampGuards.Validate`):** `GUARD_SLOT_SOURCE` rule (a). A slot ID must be `SlotId(StructureId, socket)` and pass `ValidSource`. Rules (b) and (c) already existed and are now proven here.
- **Tests:** six new CampSeam_ methods. The 07-09 `ClockPhaseEnd` skip is removed: nulling PhaseEndsAt after a step now rejects. The CampSeam, CampWire and Population seeds are in canonical final form.

## F0 table

Strict build `bdb9c9fc-a399-4507-9861-a34268a0622f` passed. The DLL run `--filter-trait Tier=1` at PLAN_START gave total 745, failed 0, succeeded 745 and skipped 0. **The F0 table is empty.**

## Hand-off inventory

Rows H-01 to H-42 are the plan's inventory. Their dispositions are unchanged unless noted. The grep `grep -n "07-26" 07-*-SUMMARY.md` added the rows from H-43 on.

| # | Source | Item | Assignment and outcome |
| --- | --- | --- | --- |
| H-01 | 07-09 | Stepped tests asserting null PhaseEndsAt, empty processed IDs or exact event lists | Task 1: the CampSeam items were closed by b86fd38, and the null re-add is done here. Task 3: no Sale, Recruit, RoleChange or Population method asserts the clock or the event lists. All pass, so there is no move. Payment and Minting → 07-32 (both pass). |
| H-02 | 07-09 | Tighten the clock Validate | Task 1: adopted |
| H-03 | 07-12 | DT-09 zone and AnimalId form | Task 1: adopted (authored maps only) |
| H-04 | 07-12 | An animal of the clock day requires its processed ID | Rejected (E045) |
| H-05 | 07-12 | WILDLIFE_* rules left out | None were left out: 07-12 kept all five |
| H-06 | 07-12, 07-16, 07-19 | Wildlife-, gatherer-, hunting- and hauling-only failures in other classes | Already isolated by 8f9f4b7 (07-16) and 98d8c30 (07-19). Reviewed and kept (Tasks 2 and 4). |
| H-07 | 07-12 | Same-Step dawn and hit order | Task 4: E046 passes unchanged |
| H-08 | 07-16 | PLANT_* rules left out | Task 1: the PlantDay 0 half of PLANT_SET is adopted |
| H-09 | 07-16 | PlantDay equals Day when refill is processed | Task 1: PLANT_REFILL_DAY adopted |
| H-10, H-11 | 07-16 | AC-44 plant bounds; same-Step refill, collection and decision order | → 07-32 |
| H-12 | 07-19 | PEOPLE_* rules left out | Task 2: none were left out, because 07-19 kept all four |
| H-13 | 07-19 | Watch list | Tasks 2 and 4: already moved by 98d8c30, reviewed. Refill → 07-32. |
| H-14 | 07-19 | Full under AC-44, races, whole camp, guest | → 07-32 |
| H-15 | 07-23 | Slot rules left out (rule a) | Task 1: adopted, and the seeds were renamed to `left.tower.1.guard-0` |
| H-16 | 07-23 | Tower-shot failures in other classes | None. 07-23 recorded none, and F0 is empty. |
| H-17 | 07-23 | Guards in whole-camp coherence, 26 rows, guest | → 07-32 |
| H-18 | 07-14 | Safety assertions under AC-16 | Task 2: 07-14 recorded none, and Safety passes 22/22 |
| H-19 | 07-14 | JobChanges round trips, guest, races | → 07-32 |
| H-20 | 07-14 | Waiting-for-equipment requirement | Closed by the orchestrator amendment (07-18) |
| H-21 | 07-15 | Upkeep failures | Task 2: already moved by 535bb6f, reviewed and kept |
| H-22 | 07-15 | MissingEssentials versus Roles | → 07-32. No defect showed in any run. |
| H-23 | 07-15 | DecidedAt and upkeep in round trips, guest, cost | → 07-32 |
| H-24 | 07-21 | E087 Contributors edit in Safety | Task 2: kept as recorded (07-29 reviews it) |
| H-25 | 07-21 | Clearing AC-43/44, guest, E164 | → 07-32 |
| H-26 | 07-22 | Watch-list failures | Task 2: SafetyTracer fixed by 98c27a2, reviewed. Order, Structure and Repair pass. Clearing → 07-32. |
| H-27 | 07-22 | Contributors above the cap on restore | → 07-32 (RunCampSites.cs, RunCampTerritory.cs) |
| H-28, H-29 | 07-22 | Waiting fold; guest `Sites.Waiting`; workers mid-walk | → 07-32 (07-29 for K-06) |
| H-30 | 07-20 | Failing same-wave classes | None: 07-20 recorded none |
| H-31 to H-42 | 07-01 to 07-24 | Coherence, guest projection, AC-44, C-10, races and the StashStock fold | → 07-32 as planned |
| H-43 | 07-16 (WINDOWS 54) | PlantDay 0 half of PLANT_SET | Task 1: adopted; WINDOWS 54 marked fixed |
| H-44 | 07-09 (WINDOWS 45) | Seam assertions and the PhaseEndsAt null case | Task 1: closed (amendment); WINDOWS 45 marked fixed |
| H-45 | 07-23 | Optional publish-time slot pruning | → 07-32. It is a Reconcile change, and this plan changes Validate only. |
| H-46 | 07-25 (WINDOWS 57) | E155: sound ledger at exactly 2000 ms versus the cue's 2000-ms-or-more rule | → 07-29/07-32. FoundationCampAudio.cs (gf/) and Phase07CampAudioTests (reserved) are outside this plan. |
| H-47 | 07-17 | Recruit's `MainTier` seed: a Main record without a Defense, and an Upgrade order with null WorkTotal | → 07-32. It passes 07-17's Validate and no method fails. It is shared with the reserved Upgrade, Rebuild and Repair classes, so it is left unchanged. |
| H-48 | 07-05 (WINDOWS 39) | StashStock fold | → 07-29/07-32 (RunProjections.Camp.cs) |

## Seed census

These seeds write the guarded members (`grep -nE "Processed|PhaseEndsAt|PlantDay|WildlifeDay|Zone|Animals|Slots|ReadyAt|Reservations|Cargo|Stage"` over Phase07*.cs):

| File | Seeds (member: value) | Under the new rules |
| --- | --- | --- |
| Phase07CampSeamTests | SeedSites: Processed `["dawn-001"]`; SeedPeople: Plants `plant.berry.1` at PlantDay 0, Animal `animal.1`/`left.forest`, Slot `guard.left.tower.1` ReadyAt 250.5; edits of Processed, PhaseEndsAt, Stage and Cargo in Malformed* | Broke CLOCK_PROCESSED_ID, PLANT_SET (day 0), WILDLIFE_ZONE/ID and rule (a). Moved (below). |
| Phase07CampWireTests | SeededCamp: the same plant, animal and slot, plus 600 `plant.wire.NNNN` plants on the authored territory | Broke the same rules. Moved (below). |
| Phase07PopulationTests | Seed (E055): `animal.1`/`left.forest`, Slot `guard.left.tower.1` | The plain session keeps the animal. The slot broke rule (a) and was moved. |
| Phase07GuardTests (07-32) | `Animal`: `animal.1`/`left.forest`; slot ReadyAt | Plain sessions only, so the class passes |
| Phase07ClockTests, Phase07WildlifeTests, Phase07GatherTests | Processed subsets and drops; PlantDay and WildlifeDay bounds; canonical `right.wildlife.1.d1.rabbit.1` | Every value is current-day and canonical. All pass. |
| Phase07HaulTests, Phase07HuntTests, Phase07SafetyTests | Stage, Cargo and Zone edits (forged cases and real trips) | Unaffected (people rules unchanged) |

## Rule table

| Rule | Problem name | File | Task | Census seeds it breaks | Status |
| --- | --- | --- | --- | --- | --- |
| Processed ID is a current-day known dawn ID | CLOCK_PROCESSED_ID | RunCampClock.cs | 1 | CampSeam SeedSites `dawn-001` (moved) | Adopted |
| Phase end after elapsed; null only when unstepped | CLOCK_PHASE_END | RunCampClock.cs | 1 | CampSeam RejectEveryCampMember null skip (removed) | Adopted |
| Animal zone is a DT-09 zone (authored) | WILDLIFE_ZONE | RunCampResources.cs | 1 | CampSeam and CampWire `left.forest` (moved) | Adopted |
| Animal ID is canonical (authored) | WILDLIFE_ID | RunCampResources.cs | 1 | CampSeam and CampWire `animal.1` (moved) | Adopted |
| Processed refill means PlantDay = Day (authored) | PLANT_REFILL_DAY | RunCampResources.cs | 1 | none | Adopted |
| Processed batch means WildlifeDay = Day (authored) | WILDLIFE_BATCH_DAY | RunCampResources.cs | 1 | none | Adopted |
| PlantDay 0 means no plants (authored), 07-16 | PLANT_SET | RunCampResources.cs | 1 | CampSeam and CampWire `plant.berry.1` and the wire plants (moved) | Adopted |
| 07-12 WILDLIFE_* left out | (none) | | | | 07-12 kept all five |
| Slot ID is its own structure's socket (rule a) | GUARD_SLOT_SOURCE | RunCampGuards.cs | 1 | CampSeam, CampWire and Population `guard.left.tower.1` (moved) | Adopted (see Deviation 2) |
| 07-23 rules (b) and (c) | GUARD_SLOT_SOURCE | RunCampGuards.cs | 07-23 | none | Kept by 07-23; proven here |
| 07-19 PEOPLE_RESERVED_REMAINS, _CARGO, _RESERVATION_OWNER, PEOPLE_HAUL_STAGE | PEOPLE_* | RunCampPeople.cs | 2 | none | 07-19 kept all four |
| An animal with Day equal to the clock day requires its processed ID | (none) | | | | **Rejected**. Evidence: `Phase07_E045_RestoredDawnAdmitsOnce` restores a day-2 snapshot without `dawn.2.introduce-wildlife` while day-2 animals remain. `CampSeam_StaleSectionDays_RejectAtomically` restores that form. |

No adopted rule broke a Tier-1 method outside Task 1's files, apart from Population E055 (Deviation 2). After Task 1 the full Tier-1 run passed 751/751.

## Move record (M7)

| Class.method | Before | After | Cause (M2) | Source plan |
| --- | --- | --- | --- | --- |
| Phase07CampSeamTests.RejectEveryCampMember (via CampSeam_MalformedCampData_RejectsAtomically) | skipped the null case for `Clock.PhaseEndsAt` (`ClockPhaseEnd`) | skip removed; null after Step(10) rejects with CLOCK_PHASE_END | (ii) rule adopted here | 07-09 amendment (b86fd38) |
| Phase07CampSeamTests.SeedSites, plus CampSeam_SeededSites_RoundTripByteIdentical's assertion | Processed `["dawn-001"]` and `.ShouldBe(["dawn-001"])` | `["dawn.1.advance-day"]` (07-09's E166 subset form), in both the seed and the assertion | (ii) CLOCK_PROCESSED_ID | 07-09 |
| Phase07CampSeamTests.CampSeam_MalformedSites_RejectAtomically | duplicate `("dawn-001","dawn-001")`, misordered `("dawn-002","dawn-001")` | `("dawn.1.advance-day" ×2)` and `("dawn.1.update-stage","dawn.1.advance-day")`; both still reject with CLOCK_PROCESSED | (ii) | 07-09 |
| Phase07CampSeamTests.SeedPeople, plus CampSeam_SeededPeopleAndResources_RoundTripByteIdentical | Plants `[plant.berry.1 IT-10 -25000 3]` at PlantDay 0; `Plants.Single().Stock.ShouldBe(3)` | the six DT-09 plants at PlantDay 1, with left.berry.1 at Stock 3; `Plants.Length.ShouldBe(6)` and `Plants[0].Stock.ShouldBe(3)` | (ii) PLANT_SET day-0 half | 07-16 |
| Phase07CampSeamTests.SeedPeople | Animal `animal.1`, zone `left.forest` | `left.wildlife.1.d1.deer.1`, zone `left.wildlife.1` (same X, health and facing) | (ii) WILDLIFE_ZONE/ID | 07-12 |
| Phase07CampSeamTests.SeedPeople | Slot `guard.left.tower.1` | `left.tower.1.guard-0` (same structure, ReadyAt and target) | (ii) GUARD_SLOT_SOURCE (a) | 07-23 |
| Phase07CampWireTests.SeededCamp, plus CampCollections_SeededCamp_SerializeEveryRow | the same plant, animal and slot; `CampPlants.Single()` raw `plant.berry.1`; Wildlife raw `animal.1`; Guards raw `guard.left.tower.1` | the shared CampSeam seeds; `plants.Length 6` and `plants[0]` raw `left.berry.1 IT-08 -10000 3`; Wildlife raw `left.wildlife.1.d1.deer.1`; Guards raw `left.tower.1.guard-0` | (ii) | 07-12, 07-16, 07-23 |
| Phase07CampWireTests.CampWorld_SeededCamp_ReassemblesFromParts | `SeededCamp(extraPlants: 600)`: 600 free-form plants on the authored map | `SeededCamp(extraAnimals: 600)`: 600 canonical `left.wildlife.1.d1.rabbit.{n}` rows. An authored map holds exactly its DT-09 plants, so the multi-part world grows through Wildlife rows. Every assertion is unchanged, including parts > 1. | (ii) PLANT_SET | 07-16 |
| Phase07PopulationTests.Phase07_E055_CountsIncludeOnlyTheirCategories (Seed) | Slot `guard.left.tower.1` | `left.tower.1.guard-0` | (ii) GUARD_SLOT_SOURCE (a) | 07-23 |

No method was deleted, renamed or skipped, and no tolerance was widened. The move guard passed for all 16 classes plus Population: no lost `Phase07_E###` method, and no class's Assert count fell.

Earlier authorized moves reviewed and kept as recorded: 07-15 535bb6f, 07-16 8f9f4b7, 07-17 and 07-20 StubKinds and Order edits, 07-19 98d8c30, 07-21's E087 Contributors edit (07-29 reviews it) and 07-22 98c27a2. Each keeps its method name and claim, and each passes.

## Task commits (`git show --name-only --format=`)

- **cef15f7 (Task 1), exit 0:**
  - src/godot-game/core/RunCampClock.cs
  - src/godot-game/core/RunCampGuards.cs
  - src/godot-game/core/RunCampResources.cs
  - src/godot-game/tests/verification/Phase07CampSeamTests.cs
  - src/godot-game/tests/verification/Phase07CampWireTests.cs
  - src/godot-game/tests/verification/Phase07PopulationTests.cs
- **71574e3 (Task 2), exit 0:** no paths (empty review commit).
- **b587857 (Task 3), exit 0:** no paths.
- **c667805 (Task 4), exit 0:** no paths.

**Scope:** `git log --format= --name-only --grep="07-26" 3571291..HEAD -- src/` lists exactly the six Task 1 paths, all in `files_modified`.

**Core diff check** (`git diff 3571291 -- RunCampClock.cs RunCampResources.cs RunCampGuards.cs`, read by hand):
- Only `Validate`, `ValidatePlants` (the internal validation helper that `Validate` calls) and new private helpers changed: `KnownIds`, `ValidateAuthored`, `Canonical`, `Processed`, `Sourced`, and the two private constants.
- Initial, Advance, Reconcile, Capture, Restore, rows and hooks are unchanged.
- RunCampPeople.cs has an empty diff.

## Runs

Tested revision for the plan close: c6678052e09e99ac8679b88398f096b1ad4a86eb. The test DLL ran with `PHASE1_ROOT` set to the worktree root.

| Step | Command | Invocation | Result |
| --- | --- | --- | --- |
| F0 | `check.cjs --case basic.strict-build`; DLL `--filter-trait Tier=1` | bdb9c9fc | PASS; 745/745 |
| Task 1 RED | Core reverted to PLAN_START, tests kept: strict build, then `--filter-class *Phase07CampSeamTests` | 0043cc0d | 6 of 27 failed: the five new negatives, plus MalformedCampData (the null PhaseEndsAt case). The positive-only SteppedAuthoredCamp passed. |
| Task 1 guard | Tier-1 after the rules, before Population's move | 604f4075 build | 744/745: E055 failed on its slot seed (rule a). It was moved, not rejected (Deviation 2). |
| Task 1 | strict build; CampSeam; CampWire; 8 bounding edges; Tier-1 | d0436921 | PASS; 27/27; 22/22; 8/8 (E003, E028, E031, E045, E166, GuardSnapshot_StructureShots, E144, E151); 751/751 |
| Task 1 move guard | CampSeam, CampWire, Population | n/a | MOVE_GUARD_OK |
| Task 2 | Safety, Roles, Reserves, Haul; E038 and E101; move guard | build d0436921 | 22, 26, 17 and 13 passed; 2/2; OK |
| Task 3 | Sale, Recruit, RoleChange, Population, Clock; move guard | same | 9, 8, 8, 8 and 12 passed; OK |
| Task 4 | World, Wildlife, Order, Structure, Repair; E046; move guard | same | 16, 19, 11, 15 and 9 passed; E046 1/1; OK |
| Close | `workspace-cleanup.cjs` (dry run) | n/a | 116.3 GiB free on the checkout drive, 12.5 GiB on the profile drive |
| Close | `node src/godot-game/tools/game-tests/check.cjs --pr` | 56335646-6d5c-46e0-9183-8ee64951469a | **Exit 0, PASS 4/4.** basic.strict-build, basic.repository, basic.pure (751 total, 751 passed, 0 failed, 0 skipped) and basic.headless all passed. `failures` is empty. `clean: false` only because this SUMMARY was untracked. |

- **Failures under the baseline rule or this plan's extension:** none. No reserved 07-32 class, no Core defect and no 07-25 or 07-27 file failed.
- **Known, and not a `--pr` failure:** R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) is outside Tier 1 and was not run; 07-30 rebinds it.
- **No game window opened.** No rendered group, rule suite, edge census or binding chain ran.

**Reproduce:**

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
PHASE1_ROOT=<worktree> dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampSeamTests
node src/godot-game/tools/game-tests/check.cjs --pr
```

**Cleanup:** the evidence was recorded first. Then `workspace-cleanup.cjs --apply --path` deleted `.local/runs/game-tests/56335646-…/basic.headless/1d9b77cc-…/imported-game`. Every report was kept.

## Deviations from Plan

1. **[Amendment and Rule 1] CLOCK_PHASE_END's null half.** The truth allows a null phase end, but the orchestrator amendment requires the null case in `RejectEveryCampMember` (after Step(10)) to reject.
   - In production, the first Step always schedules the phase end, so null is valid only on the unstepped clock (Elapsed 0). The rule allows null only there, and `CampSeam_PhaseEndNotAfterElapsed_RejectsAtomically` asserts both halves.
   - The saturated `long.MaxValue` end (07-09: a phase that never ends) also passes. Otherwise a session stepped to `long.MaxValue` could not restore.
2. **[Standing authorization] Rule (a) broke Phase07PopulationTests E055.** That file is Task 3's, not Task 1's.
   - The strict guard would have rejected the rule. Under the standing orchestrator authorization (2026-12-01), the seed was moved instead: the slot ID became `left.tower.1.guard-0`, which is setup only, and the claim and assertions are unchanged.
   - The move landed in the Task 1 commit, so that no commit leaves Tier-1 red. The adopted rule matches 07-23's explicit hand-off.
3. **[Test isolation] Forged-animal case.** The plan's `left.wildlife.1.d1.deer.1` for a rabbit is the existing deer's ID, so restore would reject it as a duplicate (`ANIMAL`) before the new rule ran. The case uses `left.wildlife.1.d1.deer.9` instead, so only `WILDLIFE_ID` can fail.
4. **[Seed shape] The large wire world** grows through 600 canonical rabbits instead of 600 plants, because an authored map now holds exactly its DT-09 plants. Every assertion of `CampWorld_SeededCamp_ReassemblesFromParts` is unchanged.
5. **[Scope] Event names.** `RefillPlantsEvent` and `IntroduceWildlifeEvent` are private constants in RunCampResources.cs. The clock's `Dawn` switch keeps its literals, because that method is outside Validate. The literals are therefore spelled twice: 07-29 or 07-32 may fold them.
6. **[TDD note]** Tests were committed with the implementation, because the hooked strict build rejects test code that does not compile (as in 07-01 to 07-25). RED was shown by a temporary revert of the three Core files (table above).
7. **Empty task commits.** Tasks 2 to 4 changed no file. Each has an `--allow-empty` commit that records its review and runs, so every task has a 07-26 commit.

**Total deviations:** 7: 2 rule-shape, 1 authorized seed move, 2 test or seed shapes, and 2 process notes. **Impact:** every planned rule was adopted, with no rejection apart from the planned E045 converse rule. WINDOWS entry 58 records the deviations.

## 07-32 hand-off table

| Item | Evidence |
| --- | --- |
| Every "→ 07-32" row above: H-10, H-11, H-13 (Refill), H-14, H-17, H-19, H-22, H-23, H-25, H-26 (Clearing), H-27 to H-29, H-31 to H-42, H-45, H-47, H-48 | Plan inventory, plus this plan's additions |
| E155 2000 ms sound-versus-cue rule (07-25, WINDOWS 57) | Owned by gf/ FoundationCampAudio.cs and the reserved Phase07CampAudioTests; 07-29 or 07-32 |
| Recruit `MainTier` seed (H-47) | It passes 07-17's Validate. It is shared with the Upgrade, Rebuild and Repair classes. |
| Under AC-44, review the restore bounds that read current configuration | WILDLIFE_ZONE and WILDLIFE_ID (DT-09 zones), rule (a) (DT-11 sockets), rule (c) (DT-11 intervals), and PLANT_SET, PLANT_STOCK and PLANT_HARVEST. CLOCK_PROCESSED_ID reads the static KnownDawnEvents. |
| Rejected rules | Only the planned converse animal-day rule (E045) |
| Core defects | None |
| Failing methods in reserved classes at plan close | None (basic.pure 751/751) |

## Hand-offs to later plans (verbatim from the plan)

- **07-32 (whole-camp coherence, wave 8).** Start from the SUMMARY's 07-32 hand-off table:
  - every "→ 07-32" row above;
  - every rule rejected by the guard, with its breaking seed;
  - every Core defect;
  - every failing method in a reserved class: Upgrade, Rebuild, Clearing, Worker and the tail classes (CampDefinitions, CampCopy, Payment, Minting, CampAudio, Movement, CampFixture, CampInteraction, Equipment, Refill, Gather, CampTab, Hunt, Guard, Attachment, SitePanel), plus any Phase 6 class.
  - Under AC-44, also review the restore bounds that read current configuration: WILDLIFE_ZONE and WILDLIFE_ID (DT-09 zones), rule (c) (DT-11 intervals) and PLANT_SET, PLANT_STOCK and PLANT_HARVEST.
- **07-29 (review).** Review the move record: each moved assertion against its owning plan's truth, and 07-21's E087 edit.
- **07-25 and 07-27 (same wave).** No contract change: rows, wire names and fixtures are unchanged.

Additional note for 07-27: seeded authored snapshots must now use canonical animal IDs in DT-09 zones, slot IDs `{structure}.{socket}`, and current-day processed IDs. A plain session is exempt from the zone, ID and section-day rules.

## Known Stubs

None.

## Threat Flags

None. Every change tightens restore validation inside the plan's threat register (T-07-126 to T-07-128 are mitigated; T-07-129 was already mitigated by 07-19).

## Self-Check: PASSED

- The six modified files exist.
- Commits cef15f7, 71574e3, b587857 and c667805 are ancestors of HEAD.
- `git rev-list --count 3571291..HEAD` is 4 before the SUMMARY commit.
- The acceptance greps passed:
  - CLOCK_PROCESSED_ID 1, CLOCK_PHASE_END 1 and KnownDawnEvents 1 in RunCampClock.cs.
  - WILDLIFE_ZONE 1, `WILDLIFE_ID"` 1, PLANT_REFILL_DAY 1 and WILDLIFE_BATCH_DAY 1 in RunCampResources.cs.
  - Six CampSeam_ methods.
  - `ClockPhaseEnd` 0.
  - E046 1.
