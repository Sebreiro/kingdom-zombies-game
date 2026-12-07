---
phase: 07-camp-economy-and-development
plan: "32"
subsystem: camp-coherence
status: complete
tags: [snapshot, restore, lock-step, changed-configuration, convergence, races, c-10]
requires: ["07-26", "07-24"]
provides: [Phase07CoherenceTests, Phase07ConvergenceTests, ORDER_CONTRIBUTORS, STRUCTURE_SITE, PEOPLE_ROLE, configuration-independent restore ceilings]
affects: ["07-29", "07-30", "07-31", "Phase 9", "Phase 10"]
tech-stack:
  added: []
  patterns: [capture-restore-recapture byte identity, lock-step continuation, configuration-independent restore ceilings, capture-side canonical order]
key-files:
  created:
    - src/godot-game/tests/verification/Phase07CoherenceTests.cs
    - src/godot-game/tests/verification/Phase07ConvergenceTests.cs
  modified:
    - src/godot-game/core/RunCampSites.cs
    - src/godot-game/core/RunCampResources.cs
    - src/godot-game/core/RunCampResources.Plants.cs
    - src/godot-game/core/RunCampDuty.Haul.cs
    - src/godot-game/core/RunCampPeople.cs
    - src/godot-game/core/FoundationSession.cs
    - src/godot-game/core/RunProjections.Camp.cs
    - src/godot-game/tests/verification/Phase07WorkerTests.cs
    - src/godot-game/tests/verification/Phase07GatherTests.cs
decisions:
  - "07-32: restore bounds that read configuration use configuration-independent ceilings pinned to the loader ranges (Contributors 100, plant stock 10 000, gather progress 600 000 ms); the next Step trims or refills to the current configuration"
  - "07-32: an order's Contributors restore only in strictly ascending ordinal order (canonical form), checked after the ORDER_CONTRIBUTORS length bound"
  - "07-32: on an authored map every structure names main or a DT-09 site ID (STRUCTURE_SITE) and every ordinary survivor holds a configured DT-07 role (PEOPLE_ROLE); plain sessions are exempt"
  - "07-32: activity cargo is captured in ascending item-ID order; it is a set (deposit already orders by ID), so reordered cargo restores to the canonical bytes"
  - "07-32: a Stage-0 hauler already at the current return threshold turns back and delivers (AC-44 lowered threshold)"
  - "07-32 (D-27): Phase 7 convergence and E164 run with a host and one guest; four-participant variants are Phase 11 hand-offs (Phase 10 until 07-CONTEXT D-45)"
metrics:
  duration: "about 1 h 30 min of execution across two sessions (12:25 to 14:05 local)"
  completed: 2026-12-02
actuals:
  tokens: 34000
  tasks: 4
  commits: 4
plan_head_before: ac64169cea6ba2fca101e05fb92d350bfa375b7b
plan_head_after: 74a9f8521c9f2df73f5f6060daf9470e487e3310
---

# Phase 7 Plan 32: Whole-camp coherence and Phase 7 hardening Summary

**A populated 100-survivor authored camp now round-trips byte-identically and continues in lock-step through nightfall and dawn; restore edges E157 to E164 are Tier-1 methods; accepted terms survive changed configuration through configuration-independent restore ceilings; a guest converges on the host camp; and the 100-survivor world and camp scope fit the wire limits and one frame of host cost.**

PLAN_START: ac64169cea6ba2fca101e05fb92d350bfa375b7b
TAIL_SLOT: Phase07GatherTests.cs

## F0 table

Strict build e0c9e39e-ddeb-4087-82f7-45294f29b5fa passed. The DLL run `--filter-trait Tier=1` at PLAN_START gave 771 total, 0 failed, 771 succeeded, 0 skipped. **The F0 table is empty.** Free space at Step 0: 99.1 GiB on the checkout drive, 11.8 GiB on the profile drive.

## Hand-off inventory (owner and outcome)

| # | Item | Owner | Outcome |
| --- | --- | --- | --- |
| J-01 | Payment/Minting stepped-clock methods (07-09) | Task 4 | Both pass (Payment 9/9). Tail slot went to Gather, see Task 4. |
| J-02 | Failing methods in reserved classes | Task 4 | None at PLAN_START; Gather became the one failing tail class after the AC-44 ceilings (moved). |
| J-03 | PLANT_STOCK and PLANT_HARVEST under changed configuration | Task 2 | Ceilings adopted (10 000; 600 000 ms). |
| J-04 | Same-Step dawn order of refill, collection and decisions | Task 1 | E162 lock-step across 900 000 ms holds. |
| J-05 | Haul `Full` under AC-44; player vs hauler races; round trips; guest People rows | Tasks 2, 3, 1, 3 | Fetch returns at threshold (fixed). Guest People rows equal. Player-vs-hauler pickup race: see the 07-29 hand-off table and "Phase 11 hand-offs" below (Phase 10 until 07-CONTEXT D-45 of 2026-12-07). |
| J-06 | Guard slots and attackers in round trips; 26 rows; guest Guards | Tasks 1, 3 | 26 slots in the populated camp; round trip and guest equality hold. |
| J-07 | JobChanges in round trips; guest People; role-change race | Tasks 1, 3 | Marker present at capture and restores; role race passes (NotEligible). |
| J-08 | MissingEssentials vs Roles mismatch | 07-29 if shown | No mismatch showed in any run. |
| J-09 | DecidedAt, upkeep, FoodAvailableAt in round trips; guest; cost | Tasks 1, 3 | Present at capture; restore and guest equality hold; C-10 cost measured. |
| J-10 | Clearing terms under AC-43/44; guest rows; camp-clear race | Tasks 2, 3 | Clearing order terms re-capture under changed configuration; camp-clear race passes. |
| J-11 | Contributors on restore | Task 2 | ORDER_CONTRIBUTORS (100) first; next Step trims to the cap (2-cap case keeps survivor-05/06). |
| J-12 | `RunCampDuty.Build.Waiting` fold and 07-21 clearing-row rule (H-28) | 07-29 | Not touched (outside the file budget). Guest Sites (with Waiting) equality pinned in Task 3. |
| J-13 | Guest Sites.Waiting; workers mid-walk | Tasks 3, 1 | Census proves a Stage-0 Building worker; guest Sites equal. |
| J-14 | Stored Maximum and captured terms under AC-44; guest Sites; restore never completes | Tasks 2, 3, 1 | Hold. |
| J-15 | Activities, intents, reservations coherence; fixture round trip; guest; races | Tasks 1, 3 | Hold (two participants, D-27). |
| J-16 | Authored-start coherence; guest Sites/Portals; border races | Tasks 2, 3 | E159 pre-Step restore holds; guest world equal. Border-race (wall destruction during a race) is a row in the 07-29 hand-off table and "Phase 11 hand-offs" below (Phase 10 until 07-CONTEXT D-45 of 2026-12-07). |
| J-17 | Recruit, last-place, payment and sale races; guest counts/stock/money; stash-stock definition | Task 3 | Hold (two participants). |
| J-18 | StashStock fold; size; writer; guest projection; wire names | Tasks 3, 1 | Fold done (branch: 07-05 had written the private fallback); wire names unchanged. |
| J-19 | E160 encoding and Unicode labels | Task 2 | Holds after STRUCTURE_SITE. |
| J-20 | AC-44; RunCampDefinitions partials fix-only | Task 2 | No partial edited; ceilings pinned by Coherence_RestoreCeilings_MatchLoaderRanges. |
| J-21 | Status enum, RunCamp/FoundationSession/codec scope; 100-survivor world; guest | Tasks 1, 3 | No snapshot member added; `Version = 1;` still printed once. |
| J-22 | Per-frame scope and roster cost; TargetId conventions; Destroyed Tier; 3.000/3.001 u | Task 3 | Hold. |
| J-23 | AC-43 coherence and AC-45 closure | Tasks 1, 2 | Hold. |
| J-24 | Wildlife, plants, Harvest rows, gatherer cargo; guest Wildlife/Plants/People | Tasks 1, 3 | Hold. |
| J-25 | Rules rejected by 07-26's guard | 07-29 | Only the planned E045 converse rule; nothing to add. |
| J-26 | AC-44 review of WILDLIFE_ZONE, WILDLIFE_ID, rule (c), PLANT_SET, PLANT_STOCK, PLANT_HARVEST | Task 2 | Stock and progress reconciled; zone/plant layout and DT-11 interval changes reject whole (Phase 9). |
| J-27 | Core defects recorded by 07-26 | — | None recorded. |
| J-28 | Sites, Wildlife, Guards, CampEvents in the measured world; rerun WorldCue | Tasks 1, 4 | Measured; WorldCue passes in `--pr`. |
| J-29 | Fixture sessions as production state | Task 1 | camp-breach fixture round trip with guard shots holds. |
| H-45 | Optional publish-time slot pruning (07-23) | 07-29 | Not adopted: it is a Reconcile change outside every task's files and no method needed it. |
| H-46 | E155 2000 ms sound-versus-cue rule (gf/) | 07-29 | gf/ defect, unchanged here. |
| H-47 | Recruit `MainTier` seed shared with Upgrade/Rebuild/Repair | 07-29 | Unchanged; every sharing class passes. |
| WINDOWS 39 | Private StashStock fallback (07-05) | Task 3 | Folded into RunStash.StashQuantity. |
| D-25/D-26 | Idle unassigned survivors walk to the fire and take no stash upkeep | Task 1 | Populate dresses its two idle haulers and six gatherers (clones carry no clothing), keeps 14 unassigned so two stay idle beyond the 12 order slots, and hauls happen as D-26 allows (idle-hauling). |

## Census (CoherenceTracer, capture at 564 000 ms)

100 ordinary survivors (survivor-01 to survivor-100), 26 guard slots, four orders (Construction left.wall.1 WorkDone 6/20 with Contributors survivor-05..07, Upgrade left.wall.2, Repair right.wall.1, Rebuild right.wall.2), Building Stage-0 walkers, Harvest rows on right.berry.1 (2 000 ms), a Hunting record (survivor-08), a Hauling record with cargo (survivor-15, Stage 1) and reservations (survivors 16, 47, 48), 15 living animals and four carcass piles, the JobChanges marker of survivor-100, DecidedAt rows, FoodAvailableAt 567 000 (survivor-17), one camp receipt and live CampEvents. Capture about 125 KB.

Step schedule (planning decision 6): 60 000 ms Steps to 540 000; 15 + 5 + 3 + 1 Steps of 1 000 ms to the capture; lock-step `Schedule` at most 60 000 ms, at most 1 000 ms within 10 s of 600 000 and 900 000, landing on both.

## Measurements

| Item | Value | Limit |
| --- | --- | --- |
| 100-survivor public world | 2 parts, 306 rows, largest part 32 688 B | 2 048 parts, 262 144 rows, 32 768 B |
| Host-local camp scope | 506 rows, 2 view parts, largest 32 702 B | 4 096 rows, 256 parts |
| Camp readback + roster rebuild (median of 31 after 5 warm-ups) | 7.588 ms | 16 ms |

## Ordering table (E161)

| Array (populated capture) | Outcome |
| --- | --- |
| Camp.Events | rejects (EVENT) |
| Camp.Clock.Processed | rejects (CLOCK_PROCESSED) |
| Camp.Sites.Structures[left.wall.1].Order.Contributors | rejects (ORDER, ascending required; fixed here, was kept as given) |
| Camp.Resources.Harvests | rejects (PLANT_HARVEST) |
| Camp.Territory.Portals, Clearings; Sites.Structures; People.Activities, Intents, Reservations; Resources.Plants, Animals; Guards.Slots | canonical restore, lock-step |
| Camp.People.Activities[*].Cargo (six carriers) | canonical restore, lock-step (fixed here: capture orders cargo by ID; was kept as given) |
| CampReceipts | one entry (nothing to reorder) |

Equidistant haul targets after restore: survivor-100 takes pile.a and survivor-99 pile.b. Equal-term frames: survivor-100 claims left.tower.1, survivor-99 left.wall.1.

## Ceiling sources

| Rule | Ceiling | Source |
| --- | --- | --- |
| ORDER_CONTRIBUTORS | 100 | private `RunCampSites.MaximumContributors` (DT-07 `maximumWorkers` range 1..100); 100 loads, 101 rejects RUN_DEFINITION_INVALID |
| PLANT_STOCK | 10 000 | private `RunCampResources.MaximumDawnStock` (DT-08 `dawnStock` range); 10 000 loads and restores, 10 001 rejects both |
| PLANT_HARVEST | 600 000 ms | private `RunCampResources.MaximumGatherMilliseconds = RunDefinitions.MaximumDurationSeconds * 1000m`; 600 loads, 600.001 rejects; 599 999 restores, 600 000 rejects |

## E160 action statuses

Five spellings each (upper-cased first letter, combining acute, full-width last digit, full-width first letter, appended U+1F600): camp-build on `left.wall.3` (real ID Accepted when checked) → NotEligible ×5; camp-sell of `IT-08` (stash stock > 0) → NotEligible ×5. The publication instance is unchanged each time. Snapshot spellings of `left.wall.1` reject (STRUCTURE_SITE or ValidId). The Survivor label with U+0301 and U+1F600 formats byte for byte; the People row ID stays `survivor-100`.

## Phase 9 items

- Health above a lowered configured maximum is kept on the stored Defense Maximum (right.wall.2 stays 250/250 under wall-1 maximum 200).
- DT-09 layout: a renamed wildlife zone rejects whole (WILDLIFE_ZONE); a moved plant site rejects whole (PLANT_SET); a moved zone center restores whole with the captured animal positions.
- DT-11 intervals: lowering every interval to 0.5 s rejects a captured guard ReadyAt beyond the new bound whole (GUARD_SLOT_SOURCE, rule c).
- Every changed-configuration item beyond AC-44's named categories.

## Fix-only hunks and the methods that exposed them

| File | Hunk | Exposing method / first finding |
| --- | --- | --- |
| RunCampSites.cs | `ValidOrder`: ORDER_CONTRIBUTORS length ≤ 100 first | E157, RestoreCeilings (101 entries reported ORDER) |
| RunCampSites.cs | `ValidOrder`: Contributors strictly ascending (replaces the Distinct set) | E161: `Structures.#4.Order.Contributors` reversed restored non-canonically |
| RunCampSites.cs | `Validate`: STRUCTURE_SITE + private `Sited` | E160 (`Left.wall.1` restored), E163 malformed 7 (`left.wall.9`) |
| RunCampResources.cs | PLANT_STOCK / PLANT_HARVEST ceilings + two private constants | ChangedLimits, RestoreCeilings (RUN_SNAPSHOT_CAMP_PLANT_STOCK on valid captures) |
| RunCampResources.Plants.cs | `AdvanceGathering` caps restored progress at one per-item time | ChangedLimits (2 500 ms under 2 s: Harvest row now 1 000 after one collection) |
| RunCampDuty.Haul.cs | `Fetch`: a Stage-0 hauler at the current return threshold carries home | ChangedLimits: hauler stayed `(Hauling, 0, test.pile)` |
| RunCampPeople.cs | `Capture` orders Cargo by ID; `Validate` PEOPLE_ROLE (authored maps) | E161 (`Activities.#N.Cargo` kept order); E163 malformed 5 (`baker` restored) |
| FoundationSession.cs | non-InvalidData restore failures prefixed `RUN_SNAPSHOT_DOCUMENT` | E163: Paid 2147483648 error was a bare System.Text.Json message |
| RunProjections.Camp.cs | Foods/StashMoney read `RunStash.StashQuantity`; private StashStock deleted | Stash-stock fold (Convergence_StashStock_UsesStashQuantity) |

`grep -c "Version = 1;" src/godot-game/core/RunSnapshotCodec.cs` still prints 1; RunSnapshotCodec.cs and RunCamp.cs are unchanged; no snapshot member, wire name, action kind or public type was added.

## Move record

| Class.method | Before | After | Cause (M2) | Source plan |
| --- | --- | --- | --- | --- |
| Phase07WorkerTests.Probes (E093, Priority_EqualRank_NearestThenTargetId) | probes `probe.b` (−18 000) and `probe.a` (2 001) added as extra structures | the same frames on DT-09 IDs `right.tower.1` (near, larger ID) and `left.tower.2` (far, smaller ID), replacing their authored records; same assertions | (ii) STRUCTURE_SITE adopted here | 07-22 |
| Phase07GatherTests.PlantSnapshot_ForgedPlants_RejectAtomically | Stock 9 → PLANT_STOCK; work 3 000 → PLANT_HARVEST | Stock 10 001 → PLANT_STOCK; work 600 000 → PLANT_HARVEST (rejection claims kept at the new ceilings) | (ii) AC-44 ceilings adopted here | 07-16 |

Upgrade, Rebuild and Clearing needed no move. MOVE_GUARD_OK for Upgrade, Rebuild, Clearing, Worker and Gather (no lost Phase07_E method, no assertion count fell).

## Task commits (`git show --name-only --format=`)

- 4a21c16 (Task 1): src/godot-game/tests/verification/Phase07CoherenceTests.cs
- 4655043 (Task 2): core/FoundationSession.cs, core/RunCampDuty.Haul.cs, core/RunCampPeople.cs, core/RunCampResources.Plants.cs, core/RunCampResources.cs, core/RunCampSites.cs, tests/verification/Phase07CoherenceTests.cs, Phase07GatherTests.cs, Phase07WorkerTests.cs
- 8a999d7 (Task 3): core/RunProjections.Camp.cs, tests/verification/Phase07CoherenceTests.cs, Phase07ConvergenceTests.cs
- 74a9f85 (Task 4): no paths (review record; its moves landed in 4655043)

## Runs

Tested revision for the plan close: 74a9f8521c9f2df73f5f6060daf9470e487e3310. DLL runs used `PHASE1_ROOT` = the worktree root.

| Step | Command | Invocation | Result |
| --- | --- | --- | --- |
| F0 | strict build; DLL Tier=1 | e0c9e39e | PASS; 771/771 |
| Task 1 | strict build; Coherence; Tier=1 | c2a21440 | PASS; 5/5; 776/776 |
| Task 2 RED | Coherence before the Core hunks | n/a | E157 (ORDER), E160, E161, E163, ChangedConfiguration, ChangedLimits, RestoreCeilings failed as listed above |
| Task 2 | strict build; Coherence; Tier=1 | 6b16bb94 | PASS; 15/15; 786/786 |
| Task 3 | strict build; Convergence; CampWire; Tier=1 | 97f1d021 | PASS; 7/7; 22/22; 793/793 |
| Task 4 | Upgrade+Rebuild+Clearing+Worker; Gather; Payment; move guard | n/a | 51/51; 13/13; 9/9; MOVE_GUARD_OK |
| Close | `check.cjs --pr` | 1e872869-a86b-4602-9e8a-782396b06800 | **exit 0, PASS 4/4**, failures [] |
| Close | `--group phase06.headless` | c8d25b5e-b2f8-4db3-9338-566b7c81ef11 | PASS 6/6 |
| Close | `--group phase07.headless` | 396706e2-8da0-44ce-b76d-8ff6e34fc9e3 | PASS 15/15 |
| Close | `--group phase07.headless.lan` | b6618f1d-8228-4058-a200-51c3e948be4a | PASS 3/3 |
| Close | `edge-check.cjs 7` | n/a | exit 0, 168/168; E157–E164 each one method |
| Close | scope check | n/a | SCOPE_OK |

Known and not a `--pr` failure: R-67.positive (07-30 rebinds it). No game window opened; no rendered group or rule suite ran.

Reproduce: `node src/godot-game/tools/game-tests/check.cjs --pr`; `PHASE1_ROOT=<worktree> dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CoherenceTests`.

Cleanup: after recording, `workspace-cleanup.cjs --apply --path` deleted the five `imported-game` payloads of 1e872869, c8d25b5e, 396706e2 (two) and b6618f1d. Reports kept.

## Deviations from Plan

1. **[D-27, creator decision mid-plan] Two participants.** Task 3 runs guest convergence with a host and one guest (`Convergence_OneGuest_MatchesHostProjection`) and E164 as `Phase07_E164_TwoParticipantRacesCommitOnce`. The plan's names `Convergence_ThreeGuests_MatchHostProjection` and `Phase07_E164_FourParticipantRacesCommitOnce`, and the `sender: 4` grep, no longer apply. Non-requesting and requesting are proven sequentially on the one guest.
2. **[Rule 1/2, N5] Core fixes beyond the planned hunks:** STRUCTURE_SITE, ascending Contributors, PEOPLE_ROLE, cargo capture order, RUN_SNAPSHOT_DOCUMENT prefix. Each is in a plan fix-only file and is listed with its exposing method. RunCampPeople.cs and FoundationSession.cs are Task 1 files fixed in the Task 2 commit, because Task 2 methods exposed them. PEOPLE_ROLE is authored-map only, so Phase 6 sessions with a configured initial role (E123's `woodcutter`) keep restoring.
3. **[Content cascade] AC-44 price change.** The loader ties wall-1 price to its rebuild price, full valuation and repair fee, and to wall-2/3 valuations. Raising the price 20→25 therefore also edits rebuildPrice/rebuildWorkerSeconds/fullValuation/repairFee of wall-1 (25/40/25/13) and the wall-2/3 valuation lines (85/43, 225/113). `returnKilograms` 16→10 accompanies the fraction edit.
4. **[Standing authorization] Test moves in the Task 2 commit** (Worker probes, Gather ceilings) so no commit left Tier-1 red; TAIL_SLOT set to Gather under planning decision 9.
5. **[Test shape] Populate** dresses eight clones (clones carry no clothing, so they could neither gather nor haul) and places hauls just before capture; it submits through the session's own local controller so it also runs on a Room host. Stash pages are added with the saved layout kept (`Phase06InventoryTests.Seed` drops it after a restore).
6. **[Test shape] Repair rate** is checked per credited worker-second (`WorkDone`) rather than per stable crew, because a 3-worker crew closes 100 health within two Steps.
7. **[TDD note]** Task 1's tracer passed on first run against delivered code (no defect to show RED). Task 2's RED is recorded in Runs. Tests and fixes share commits because the hooked strict build rejects non-compiling tests.

## 07-29 hand-off table

| Item | Evidence / reason |
| --- | --- |
| H-28 Waiting fold (RunCampDuty.Build.cs, RunCampTerritory.cs) | Outside the file budget; guest Sites equality pins the behavior |
| H-45 publish-time slot pruning | Reconcile change outside every task's files; no method needed it |
| H-46 E155 2000 ms rule (gf/ FoundationCampAudio.cs) | gf/ defect, owned by 07-29 |
| H-47 Recruit MainTier seed | Passes; shared seed left unchanged |
| Review the new rules | STRUCTURE_SITE (ID-only, X and kind not compared, so seeds with shifted X stay valid), ascending Contributors, PEOPLE_ROLE (authored only), cargo capture order, Fetch threshold return, RUN_SNAPSHOT_DOCUMENT prefix |
| E164 pickup race (guest Phase 6 pickup vs hauler reservation) | Not in the Room test; covered at session level by Phase07HaulTests.PlayerFirst. 07-29 decides whether a Room row is needed. |
| E164 host-side wall destruction during a race exchange | Not exercised; 07-29 decides |
| Failing methods at plan close | None (`--pr` exit 0) |

## Phase 11 hand-offs (D-27, no Phase 7 credit)

The creator moved these hand-offs from Phase 10 to Phase 11 on 2026-12-07 (07-CONTEXT D-45). ROADMAP Phase 11 success criterion 10 names them.

- B-18 with three guests: two requesting guests, one non-requesting guest, one guest away from the main building, all at once.
- E164 with four participants: three-way last-place recruit, the four-way sale/withdrawal race on the last berry (two sales plus a Phase 6 withdrawal), four-way camp-build and camp-clear, the guest pickup race against an NPC hauler reservation, and the wall destruction during a race exchange.
- C-10 cost with four peers' scopes published per frame.

## Hand-offs to later plans (verbatim from the plan)

- **07-29 (review and fixes, wave 9).** Start from the SUMMARY's 07-29 hand-off table, then review: every fix-only hunk against its exposing method; the ceilings and the AC-44 decisions; the move record against each owning plan's truth; the TargetId convention table. Run `edge-check.cjs 7` again as the census owner.
- **07-30 (bindings).** Every changed C# file needs `current-replay.cjs --write`. No gf/ file, content file or FoundationRoot.cs is touched.
- **07-31 (phase end).** The SUMMARY records the measurements and the headless group outcomes. No rendered group or rule suite ran here.
- **Phase 9 (save, load and changed configuration).** Health above a lowered configured maximum; DT-09 layout and DT-11 interval changes, which reject whole today; every changed-configuration item beyond AC-44's named categories.

TargetId convention table (07-18): Gathering → plant ID (food label); Building/Repairing → structure ID (site label; null fails CAMP_ROSTER_TARGET); Guarding → post; every other kind → its activity text with no target. Observed across the populated run: Building, Delivering, Gathering, Guarding, Hauling, Hunting, Idle, Repairing, Retreating, Returning, WaitingForEquipment; the remaining kinds resolve through their text rows.

## Known Stubs

None.

## Threat Flags

None. Every change tightens restore validation or reconciles accepted terms inside T-07-156 to T-07-160.

## Self-Check: PASSED

- Phase07CoherenceTests.cs and Phase07ConvergenceTests.cs exist; commits 4a21c16, 4655043, 8a999d7 and 74a9f85 are ancestors of HEAD; `git rev-list --count ac64169..HEAD` is 4 before the docs commit.
- Acceptance greps: 5 Task 1 method names; 6 E-method and 4 Coherence_ AC-44 names; `RunDefinitions.Load(` present and no `new RunDefinitions`/`RunCampDefinitions.Read`; ORDER_CONTRIBUTORS present; PLANT_STOCK and PLANT_HARVEST present; `StashStock(` 0 and `RunStash.StashQuantity(` 2 in RunProjections.Camp.cs; `git diff ac64169 -- src/godot-game/game/foundation src/godot-game/tests/scenarios src/godot-game/tools/game-tests` empty.
