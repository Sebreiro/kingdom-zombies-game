---
phase: 07-camp-economy-and-development
plan: "29"
subsystem: phase-review
status: complete
tags: [review, hand-off-ledger, single-authority, d-27, d-30, two-peer-lan]
requires: ["07-32", "07-28"]
provides: [07-REVIEW.md (status clean, bound to 54f1965), Phase07ReviewTests, five fresh review rounds]
affects: ["07-30", "07-31", "Phase 10"]
tech-stack:
  added: []
  patterns: [fresh reviewer subagents per lane and round, verbatim lane merge, REVIEW_BOUND source binding]
key-files:
  created:
    - .planning/phases/07-camp-economy-and-development/07-REVIEW.md
    - src/godot-game/tests/verification/Phase07ReviewTests.cs
    - src/godot-game/tests/verification/Phase07SerialGroup.cs
  modified:
    - 71 paths under src/godot-game/ and .planning/ since PLAN_START (every src/ path is in the PLAN's files_modified or named in a 07-REVIEW.md Dispositions or Hand-off ledger row; SCOPE_OK)
decisions:
  - "07-REVIEW.md is clean after five fresh review rounds; revision 54f1965b345c7294a1fa82719c0ae8f235fadfa9 is the reviewed source that 07-30 and 07-31 bind to"
  - "Creator-decision changes D-30 (1fd0474, ed944d4) and D-27 (b06037c) are traced as Hand-off ledger rows K-27 and K-28 (Fixed, reviewed in rounds 2 and 3)"
metrics:
  completed: 2026-12-02
  tasks: 4
actuals:
  tokens: 123000
  tasks: 4
  commits: 49
plan_head_before: 4047b237b428103db073f7d70991c1f59fa188ba
plan_head_after: 32f64dbedb692d45a2079d84362eb19725f1001f
---

# Phase 7 Plan 29: Whole-phase review and fixes Summary

**Five fresh gsd-code-reviewer rounds over every Phase 7 change (164 files in round 1, 167 in all): 49 findings (11 P2, 38 P3) plus 2 gate-raised P2 rows, all fixed or deduplicated and accepted by a later round, round 5 clean on 54f1965, with `--pr` 4/4 and the 168-edge census green at HEAD.**

Tasks 1 and 2 and Task 4 for rounds 1 to 4 (fix path) and round 5 (close path) are complete.

PLAN_START: 4047b237b428103db073f7d70991c1f59fa188ba
BASE: c012a6c61a92c899384c9d49ddd3c6c96fdfa445

## Step 0

- SUMMARIES_OK; `git status --porcelain` empty; `git fetch origin dev` succeeded.
- Free space: 95.3 GiB on the checkout drive (D:), 11.8 GiB on the profile drive (C:) before the first run; 93.5 GiB and 11.8 GiB before the candidate gates.
- Counts at PLAN_START: `private const int Version = 1;` 1; `internal const int Version = 3;` 1; `RunCampSafety.Permit(` in RunCampTerritory.cs 1; `RunCampDuty.Build.Waiting(` in RunCampTerritory.cs 0; `RunCampDuty.Roles.Missing(` in RunCampEquipment.cs 0; `RunCampTerritory.ReachSubunits(` in RunCampDuty.Build.cs 1; non-comment `ExtentSubunits` in RunCampDuty.Build.cs 0 (K-17 closed upstream); `RunStash.StashQuantity(` in RunProjections.Camp.cs 2 and `StashStock(` 0 (K-02 closed upstream).
- Counts now: `RunCampSafety.Permit(` in RunCampTerritory.cs 0; `RunCampDuty.Build.Waiting(` 1; `RunCampDuty.Roles.Missing(` in RunCampEquipment.cs 1.

## F0 table, census and baseline gates

- **F0 table: empty.** DLL `--filter-trait Tier=1` (PHASE1_ROOT = the worktree) at 427f77d: 793 total, 0 failed, 0 skipped. 427f77d differs from PLAN_START only by the K-06 fold (deviation 1).
- **Census:** `edge-check.cjs 7` exit 0, `expected` 168, no EDGE_ message.
- **Baseline gates cited from 07-32** (`git diff --name-only 74a9f85 HEAD` at PLAN_START lists only .planning/ROADMAP.md, .planning/STATE.md, 07-32-SUMMARY.md and 07-CONTEXT.md): `--pr` 1e872869-a86b-4602-9e8a-782396b06800 exit 0, 4/4; phase06.headless c8d25b5e-b2f8-4db3-9338-566b7c81ef11 6/6; phase07.headless 396706e2-8da0-44ce-b76d-8ff6e34fc9e3 15/15; phase07.headless.lan b6618f1d-8228-4058-a200-51c3e948be4a 3/3.

## Ledger fixes

| K | Commit | Files (`git show --name-only --format=`) | Proof |
| --- | --- | --- | --- |
| K-06 | 427f77d | src/godot-game/core/RunCampDuty.Build.cs, src/godot-game/core/RunCampTerritory.cs | Clearing, Worker, Convergence and SitePanel classes 64/64, no test changed; strict build deb9a035-061a-4129-9eec-3e7eccc7c5ad PASS |
| K-04 | 4297cc8 | src/godot-game/core/RunCampEquipment.cs | Roles, Equipment, Reserves and Refill classes 67/67, no test changed |
| K-19 | 12b7a54 | src/godot-game/game/foundation/FoundationCampWindow.Food.cs, src/godot-game/game/foundation/FoundationCampWindow.People.cs | Strict build (Godot node code; rendered sales and roster rows in 07-31) |
| K-20, K-22 | 1346ca0 | src/godot-game/game/foundation/FoundationCampAudio.cs, src/godot-game/game/foundation/FoundationCampSites.cs, src/godot-game/tests/verification/Phase07CampAudioTests.cs, src/godot-game/tests/verification/Phase07ReviewTests.cs | Two RED regressions turned GREEN; ReviewTests, SitePanelTests, CampAudioTests and WorldCueTests 45/45 and 29/29 |
| K-21 | 17ae509 | src/godot-game/tests/scenarios/phase07-headless-lan.cjs, src/godot-game/tools/game-tests/catalog.json, src/godot-game/tools/game-tests/catalog.test.cjs | node tests 306/306; `check.cjs --list` exit 0 |
| K-21 | 2a1c0ef | src/godot-game/tests/scenarios/phase07-headless-lan.cjs | f35af734 failed `lan.orders` with SUBJECT_TIMEOUT final stash (the host read stash money away from the main building); fixed |
| K-21 | fa63d19 | src/godot-game/tests/scenarios/phase07-headless-lan.cjs | allowances from 6e1e755a and 1026ba1c; node tests 306/306 |

### Fold hunks

- **K-06** (RunCampTerritory.ClearingRows): each clearing row is built by a private `ClearingRow(clearing, waiting)`; ClearingRows passes `RunCampDuty.Build.Waiting(root: root, row: ClearingRow(clearing: item, waiting: null))`. The private `Waiting(root, clearing)` with its own `RunCampSafety.Permit` call is deleted. Build.Waiting's summary: "It is the single site waiting rule for structure and clearing rows". The rules agreed on every input.
- **K-04** (RunCampEquipment): `MissingEssentials` returns `RunCampDuty.Roles.Missing(inventory: inventory, definitions: definitions, survivor: survivor)` and `StashSupplies` returns `RunCampDuty.Roles.Supplies(inventory: inventory, missing: missing)`; the duplicate derivation and the private `Open` are deleted. No input differed (same groups, same usable test), so no expectation changed.
- **K-17**: closed upstream (no hunk).

### RED outputs

- `Phase07ReviewTests.ClearingPanel_ScopeAheadOfWorld_ClosesSilentlyOnCompletion` before the FoundationCampSites fix: `Sites.InReach(readback: gap, epoch: epoch, survivor: owner, open: Clearing) should be ["left.clearing.1"] but was []`.
- `Phase07ReviewTests.CampAudio_EventSeenAtTwoSeconds_PlaysNoSound` before the ledger fix: `new Audio.Ledger(routes: routes).Take(...) should be empty but had 1 item [Play { }]`.

### Move record

| Class.method | Before | After | Cause | Source plan |
| --- | --- | --- | --- | --- |
| Phase07CampAudioTests.CampAudioLedger_RestoredOrStaleEvents_NeverReplay | `session.Step(elapsedMilliseconds: 2000)` then a fresh ledger plays; +1 ms (2001) the `late` ledger is silent | `Step(1999)` plays; +1 ms (exactly 2000) the `late` ledger is silent | K-22: the ledger now treats 2000 ms or more as late (E155, the cue window); the test encoded the old `> 2000` rule | 07-09 |

MOVE_GUARD_OK (one changed class; no lost edge method, assertion count unchanged, no Skip).

### K-21: two-peer headless LAN rows (D-27)

| Row | Before (07-27) | After (07-29) |
| --- | --- | --- |
| races | guest-1 vs guest-2 recruit; guest-3 holds Max while guest-2 sells; host vs guest-3 role; host vs guest-1 site; four-peer convergence | host vs guest-1 recruit; guest-1 holds Max while the host sells three, then both sell the rest; host vs guest-1 role and site; two-peer convergence |
| orders | guest-3 builds; guest-2 and guest-1 race the repair while the host sends it out of reach from the main building | guest-1 builds (finding-4 panel check kept); the host's out-of-reach repair is sent alone and pays nothing; the host and guest-1 race the repair at the wall; the host walks back to read the final stash money |
| spectator | guest-2 withdraws and recruits; host and guest-3 keep their scopes | the host withdraws and recruits; the host keeps its scope |

**Phase 11 hand-offs (D-27, no Phase 7 credit; Phase 10 until 07-CONTEXT D-45), dropped four-peer claims:** convergence of four peers' public camp collections; guest-versus-guest fireside and stale-sale races; a three-way repair race with an out-of-reach third requester in the same exchange; a bystander guest (guest-3) keeping its own scope and window while another guest dies; four owned processes, bindings and controls in one session.

LAN allowances (1.4 × the slower of two clean runs, rounded up to 10 000 ms, 60 000 ms floor):

| Row | 6e1e755a | 1026ba1c | `caseAllowanceMs` |
| --- | --- | --- | --- |
| lan.races | 27 304 | 27 342 | 60 000 |
| lan.orders | 41 256 | 41 330 | 60 000 (was 70 000) |
| lan.spectator | 8 062 | 8 021 | 60 000 |

Task 1 acceptance: `git diff --name-only {PLAN_START} 427f77d -- src/godot-game/tests` printed nothing, and `git show --name-only --format= 427f77d` listed only src/godot-game/core/RunCampDuty.Build.cs and src/godot-game/core/RunCampTerritory.cs.

## Candidate gates before the round-1 request (Task 2 Step 3)

Tested revision fa63d194859f674eee17f3a4a47c2b0ad0d834ed (clean; the last source commit; later commits change only .planning/). DLL runs used PHASE1_ROOT = the worktree.

| Command | Invocation | Exit | Outcome |
| --- | --- | --- | --- |
| `check.cjs --pr` | cbbcebd7-a262-47c8-9592-729b2d303b24 | 0 | PASS 4/4: basic.strict-build, basic.repository, basic.pure (795/795), basic.headless; no failure, so no baseline-rule entry |
| `check.cjs --group phase06.headless` | 519ad606-034f-4057-a6df-4eae91b6dcab | 0 | PASS 6/6 (world, start, inventory, combat, lifecycle, lan-privacy) |
| `check.cjs --group phase07.headless` | 3feb6efa-b8bd-46ea-a825-82e9258d6e1f | 0 | PASS 15/15: 12 solo rows and lan.races 27 323, lan.orders 41 256, lan.spectator 8 028 ms |
| `edge-check.cjs 7` | n/a | 0 | expected 168, no EDGE_ message |
| `node --test` phase07-drivers, phase06-drivers, catalog | n/a | 0 | 306/306 |
| `check.cjs --list` | n/a | 0 | listed |
| MOVE_GUARD | n/a | 0 | MOVE_GUARD_OK 1 |

Calibration and repair runs (K-21): `--group phase07.headless.lan` f35af734-fcf7-4d40-98b9-0c9cbb4df8a3 at 17ae509 FAIL 2/3 (lan.orders SUBJECT_TIMEOUT final stash, fixed in 2a1c0ef); 6e1e755a-734d-4f8a-9557-faf4a24ccc57 and 1026ba1c-dd54-4b85-9311-c5ca87a1d8e1 at 2a1c0ef PASS 3/3. Strict build deb9a035-061a-4129-9eec-3e7eccc7c5ad PASS after K-06.

Reproduce: `node src/godot-game/tools/game-tests/check.cjs --group phase07.headless.lan`; `PHASE1_ROOT=<worktree> dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07ReviewTests`.

Cleanup: after recording, `workspace-cleanup.cjs --apply --path` deleted the seven `imported-game` payloads of f35af734, 6e1e755a, 1026ba1c, cbbcebd7 (basic.headless), 519ad606 and 3feb6efa (two). Reports kept. Free space after: 92.0 GiB checkout, 11.8 GiB profile.

## Round 1 request

Lanes A 21, B 28, C1 25, C2 25, D1 21, D2 20, E 24 (164 paths), base c012a6c, depth deep, agent gsd-code-reviewer. `.local/temp/phase07-review/round-1/request.json` is written after the request commit, whose id is its `revision`.

## Round 1 (Task 4, fix path)

Resume signal: `round 1 reviewed: lanes A,B,C1,C2,D1,D2,E; reviewer model claude-opus-5-5`. HEAD equalled the request revision 7e314a6 at resume; LANES_WRITTEN 1 7.

- **Merge (Step 0).** Each lane body was appended verbatim under `### Round 1 — lane {id} ({count} files, reviewer model claude-opus-5-5)`. Every lane had `status: issues_found`, IDs of its own round and lane, and front-matter counts equal to its headings. MERGED_OK 1 7, DISPOSITIONS_OK 39.
- **Findings.** 0 P0/P1, 10 P2 (1A-WR-01, 1B-WR-01, 1C1-WR-01, 1D1-WR-01 to 1D1-WR-04, 1E-WR-01 to 1E-WR-03), 29 P3. Dispositions: 38 Fixed, 1 Duplicate (1D2-IN-01 of 1D1-IN-01), plus two gate-raised rows (1G-WR-01, 1G-WR-02), both Fixed. No fix needed a new snapshot member, protocol member, wire name, action kind, catalog row or public type.
- **Review rows.** K-05, K-08, K-10, K-14 and K-16 read Reviewed, with the round, the lanes and the outcomes in 07-REVIEW.md.
- **Questions.** Every lane question has a ruling in 07-REVIEW.md "Answers to round 1 questions". The creator's answers are recorded as 07-CONTEXT D-28 (roster text order), D-29 (silent close on death; the 07-UI-SPEC line is updated), D-30 (opening-state window before the first scope; fixed) and D-31 (repair completion sound). D-27 is applied: E004 and CampWire's OpenGuestCamp run a host and one guest, and the four-player variants are owner 10 (Phase 10) in the catalog, the driver header and 07-SCENARIOS.md.

### Round 1 fixes

| Commit | Files (`git show --name-only --format=`, under src/godot-game/) |
| --- | --- |
| f59d9ee | core/RunCampDuty.Gather.cs, core/RunCampResources.Plants.cs, core/RunStash.cs, tests/verification/Phase07GatherTests.cs, tests/verification/Phase07ReviewTests.cs |
| a2c0ad9 | core/RunCamp.cs |
| ee76a9c | game/foundation/FoundationAppearanceAssets.cs, game/foundation/FoundationCampCueState.cs, tests/verification/Phase07ReviewTests.cs, tests/verification/Phase07WorldCueTests.cs |
| 309848b | tests/verification/Phase07CoherenceTests.cs, tests/verification/Phase07ConvergenceTests.cs, tests/verification/Phase07SerialGroup.cs |
| 44ead0f | tests/verification/Phase07ClearingTests.cs, tests/verification/Phase07OrderTests.cs, tests/verification/Phase07RebuildTests.cs, tests/verification/Phase07RepairTests.cs, tests/verification/Phase07UpgradeTests.cs |
| b9aff63 | tests/verification/Phase07AttachmentTests.cs, tests/verification/Phase07CampSeamTests.cs, tests/verification/Phase07GuardTests.cs |
| 31b5718 | tests/verification/Phase07SafetyTests.cs, tests/verification/Phase07WorkerTests.cs, tests/verification/Phase07WorldCueTests.cs |
| b06037c | tests/verification/Phase07CampWireTests.cs, tests/verification/Phase07ClockTests.cs, tests/verification/Phase07WorkerTests.cs |
| 777a28b | core/RunCampActions.cs, tests/verification/Phase07CampSeamTests.cs |
| 9a9dcbc | core/RunCampPeople.cs, core/RunPopulation.cs, core/RunProjections.Camp.cs, tests/verification/Phase07CampDefinitionsTests.cs, tests/verification/Phase07ReviewTests.cs |
| d8d30a2 | core/RunCamp.cs, core/RunCampClock.cs, core/RunCampDefinitions.cs |
| 1f10b43 | core/RunCampPeople.cs, tests/verification/Phase07ReviewTests.cs |
| 5b4d08e | core/RunCampSites.cs, tests/verification/Phase07CampSeamTests.cs, tests/verification/Phase07ReviewTests.cs |
| a390f44 | core/RunCampDuty.Hunt.cs, core/RunCampResources.Wildlife.cs, core/RunCombatFixture.Camp.cs, tests/verification/Phase07ReviewTests.cs |
| 16b9a9d | core/RunCampDuty.Build.cs, core/RunCampDuty.Upkeep.cs, core/RunCampPolicy.cs, core/RunCampResources.Plants.cs, core/RunPopulation.cs |
| ac3f932 | core/RunCampDuty.Gather.cs, core/RunCampDuty.Hunt.cs, core/RunCampDuty.Roles.cs, core/RunCampSupplies.cs, tests/verification/Phase07WorkerTests.cs |
| d58eca2 | game/foundation/FoundationCampAudio.cs, game/foundation/FoundationCampCueState.cs |
| 1ccfa2a | game/foundation/FoundationCoordinator.GuestPublication.cs, game/foundation/FoundationCoordinator.Lifetime.cs, game/foundation/FoundationCoordinator.RunWire.cs, tests/verification/Phase07ReviewTests.cs |
| 8a0336d | game/foundation/FoundationCampLayout.cs, game/foundation/FoundationCampWindow.Food.cs, game/foundation/FoundationCampWindow.People.cs, game/foundation/FoundationCampWindow.cs, game/foundation/FoundationSitePanel.cs |
| 1fd0474 | game/foundation/FoundationCampInteraction.cs, game/foundation/FoundationCampWindow.cs, tests/verification/Phase07ReviewTests.cs |
| 263f816 | tools/game-tests/catalog.cjs, tools/game-tests/catalog.json, tools/game-tests/catalog.test.cjs |
| 734c1fa | tests/scenarios/phase06-drivers.test.cjs, tests/scenarios/phase06-rendered.cjs, tests/scenarios/phase07-drivers.test.cjs, tests/scenarios/phase07-lan.cjs, tests/scenarios/phase07-solo.cjs |
| 4d3acd9 | tests/scenarios/phase07-headless-lan.cjs, tests/scenarios/phase07-headless.cjs |
| d0f6fc5 | game/foundation/FoundationAppearanceAssets.cs, tests/verification/EngineAccessPolicy.cs |

### RED outputs (each regression written and run before its fix)

- 1A-WR-01 `CampEvents_CommandAfterFullJournal_CaptureRestores`: `events.Length should be 256 but was 257`.
- 1B-WR-01 `GatherCargo_ReserveOfPlantFood_StaysPersonal`: `Activity.Cargo should be [76L] but was [75L]` (the reserve stack).
- 1C1-WR-01 `WorkPose_MainBuildingWork_UsesTheHostReach`: `WorkAction(Building main at 3.5 u) should be "Build" but was null`.
- 1A-IN-01 `SurvivorIds_NonCanonicalOrdinal_RejectAtomically`: the restore of survivor-002 `should be False but was True`.
- 1A-IN-02 `OpeningDay_OtherThanOne_RejectsTheDefinitions`: initialDay 2 loaded with no InvalidDataException.
- 1B-IN-02 `ActivityStage_BeyondTheKindsStages_RejectsAtomically`: RestockingFood stage 2 restored.
- 1B-IN-01 `StructureRecords_WithoutTheirBody_RejectAtomically`: a frameless Construction on right.wall.1 restored.
- 1B-IN-04 `Wildlife_ShiftedOrigin_StaysInsideItsDt09Zone`: the arrow box centre `should be -37945 but was 70055`.
- 1C2-IN-01 `GuestCampResult_NewerActionSameFrame_StaysResolvable`: `guest.CampActionFeedback should not be null` (property stubbed first).
- D-30 `CampWindow_ScopeNotYetArrived_OpensInOpeningState`: with the delivered Decide rule, `should be Route.Open but was Route.Delegate`.
- 1E-WR-03 `Phase07Drivers_StopRecording_ClearsTheStreamError`: the earlier FRAME_SPAN_GAP error stayed on the state.
- 1E-IN-06 `Phase07Drivers_ContestWithoutWinner_FailsAsCampContest`: `winnerIndexOf is not a function` (the delivered code read clicks[2]).
- 1E-IN-08 `Phase06Rendered_CopyHundredths_TruncateLikeFoundationCampCopy` against the delivered copy(): `Health 1 / 250` instead of `Health 0.99 / 249.99`.

### Test-finding mutations (temporary, never committed, each reverted)

- 1D1-WR-01: `RunCampSites.Sited` forced to accept → E160 fails (`TryRestoreRunSnapshot should be False but was True`).
- 1D1-WR-02: the guest ignores the camp-clear action-result → E164 fails (expected `(5, camp-clear, OrderInProgress, False)`, saw `(4, camp-build, OrderInProgress, False)`; the old status-only check passed).
- 1D1-WR-03: the day-2 dawn skips autosave → E164 fails (Processed lacks `dawn.2.autosave`; the old count check passed).
- 1D1-IN-04: the Processed order rule reports CLOCK → CampSeam_MalformedSites fails (expected `RUN_SNAPSHOT_CAMP_CLOCK_PROCESSED`).
- 1D2-IN-02: the clearing accrual rewrites AcceptedAt → E087 fails (expected `(Clearing,1,5,20,500)`, saw AcceptedAt 0).
- 1D2-IN-03: the ledger back to `> 2000` → E155 fails at exactly 2000 ms.
- 1D2-IN-04: Build.Choose's ID tiebreak reversed → Priority_EqualRank_NearestThenTargetId fails.
- Not mutated: 1D1-IN-01 (the restored-twin comparison is an independent derivation, and RoundTrip also fails on capture drift), 1D1-IN-02 (the deterministic pair asserts (true, false), so both host orders run), 1D1-IN-03 (eligibility Accepted is asserted before the death, so the recruit would commit), 1D1-WR-04 (collection membership, not an assertion).

### Move record (07-26 move rules, standing authorization of 2026-12-01)

| Class.method | Before | After | Cause | Source plan |
| --- | --- | --- | --- | --- |
| Phase07GatherTests.LastCarriedRoomFillsTheStack (E026) | the 9-unit stack seeded outside the trip's cargo | `Working(..., cargo: [stack])` | 1B-WR-01: collection tops up only cargo stacks | 07-16 |
| Phase07CampSeamTests.SeedSites, CampSeam_SiteRows_FollowWorldDefenses | ordered left.wall.1 without a frame row; every seeded row Unbuilt | frame row seeded; left.wall.1 reads Frame, the rest Unbuilt | 1B-IN-01 STRUCTURE_STATE | 07-09 |
| Phase07CampSeamTests stub methods | loops over the empty StubKinds | `CampSeam_EveryActionKind_RoutesToItsHandler`, `CampSeam_Eligibilities_ListNoUnavailableKind` | 1A-IN-03 | 07-01 |
| Phase07ClockTests.Phase07_E004_PeersConvergeOnOneHostClock | guests 2 and 3 | one guest requests and commands | D-27 | 07-09 |
| Phase07CampWireTests.OpenGuestCamp, CampScope_GuestRequest_ConvergesWithHostProjection | guest 3 as the non-requesting peer | one guest; no camp frame before its request; no camp view in the host's readback | D-27 | 07-12 |
| Phase07WorkerTests.Probes | frames at −18 000 and 2 001 on swapped sides | authored X, survivor-02 through Build.Decide from +1 and 0, X pinned | 1D2-IN-04 | 07-22, 07-32 |
| Phase07ConvergenceTests (class, E164, Lost, RosterTargets) | parallel; status-only feedback; dawn without a race; price 13 | Phase07SerialGroup; own-sequence feedback; camp-clear race in the dawn frame; DT-07 price and money stacks; Repairing required | 1D1-WR-02 to 1D1-WR-04, 1D1-IN-03, lane D1 question 2 | 07-32 |

MOVE_GUARD_OK 19: no Phase06_E or Phase07_E method lost, no class's Assert and Should count below its PLAN_START count, no Skip.

### Candidate gates before the round-2 request (Task 4 Step 5)

Tested revision d0f6fc5d071f6478b11a5913c6cfbb068aa7e339 (the last source commit; later commits change only .planning/). DLL runs used PHASE1_ROOT = the worktree.

| Command | Invocation | Exit | Outcome |
| --- | --- | --- | --- |
| `check.cjs --pr` (at 4d3acd9) | 0e00d3da-4162-451e-a39b-ef9affc942a3 | 1 | FAIL 2/4: basic.repository GraphTests ENGINE_ACCESS (FoundationCampLayout.Hovered) and basic.headless SUBJECT_TIMEOUT (RUN_APPEARANCE_RESOURCE content/config/inventory.json); fixed as 1G-WR-02 and 1G-WR-01 in d0f6fc5 |
| `check.cjs --pr` | 33015012-16bc-440f-9170-c54c7ed9f46d | 0 | PASS 4/4 (basic.pure Tier-1 805/805); no baseline-rule entry |
| `check.cjs --group phase06.headless` | d066aa3c-54fb-4b2d-988c-062a4545c552 | 0 | PASS 6/6 |
| `check.cjs --group phase07.headless` | 7396679b-6a55-4abf-baf9-c4aaf175dc72 | 0 | PASS 15/15: 12 solo rows and lan.races 27 203, lan.orders 41 347, lan.spectator 8 104 ms (within the 60 000 ms allowances) |
| `edge-check.cjs 7` | n/a | 0 | expected 168, no EDGE_ message |
| `node --test` phase07-drivers, phase06-drivers, catalog | n/a | 0 | 310/310 |
| `check.cjs --list` | n/a | 0 | listed |
| MOVE_GUARD | n/a | 0 | MOVE_GUARD_OK 19 |

A focused DLL run of the GraphTests and EngineAccess classes was stopped after more than ten minutes (it builds a repository copy); its build copy `.local/temp/build-ef0bb2f513d0404dae9557f72169a89a` was deleted. basic.repository in 33015012 covers the same methods.

Cleanup: `workspace-cleanup.cjs --apply --path` deleted the five `imported-game` payloads of 0e00d3da, 33015012, d066aa3c and 7396679b (two) and that build copy. Reports kept. Free space after: 89.4 GiB checkout, 11.6 GiB profile.

### Round 2 request

Lanes R1 31 (core and game/foundation) and R2 30 (tests and game-tests tools), previous 7e314a6, depth deep, agent gsd-code-reviewer, 41 Dispositions rows to adjudicate. `.local/temp/phase07-review/round-2/request.json` is written after the request commit, whose id is its `revision`.

## Round 2 (Task 4, fix path)

Resume signal: `round 2 reviewed: lanes R1,R2; reviewer model claude-opus-5-5`. HEAD equalled the request revision 27c8ef9 at resume; LANES_WRITTEN 2 2.

- **Merge (Step 0).** Both lane bodies were appended verbatim under `### Round 2 — lane {id} ({count} files, reviewer model claude-opus-5-5)` (a verbatim check confirmed each file's text inside 07-REVIEW.md). Neither lane file has YAML front matter, so the front-matter status and count checks and the plan's MERGED_OK script (which splits on `---`) cannot pass for round 2; the executor wrote no status (deviation 10). Finding headings match the ID format with round 2 and their lane. DISPOSITIONS_OK 47.
- **Adjudication.** Lane R1 accepted all 18 of its round-1 IDs; lane R2 accepted 22 of 23 and rejected 1E-IN-07, raised again as 2R2-WR-01. Dispositions: 40 rows "Accepted in round" 2, 1E-IN-07 "superseded by 2R2-WR-01".
- **Findings.** 0 P0/P1, 1 P2 (2R2-WR-01), 7 P3 (2R1-IN-01, 2R1-IN-02, 2R2-IN-01 to 2R2-IN-05). All 8 Fixed. No fix needed a new snapshot member, protocol member, wire name, action kind, catalog row or public type. 2R2-IN-05 adds two inputs to the existing owner-7 hub activation, with no catalog row added, so it stays inside the fix-only boundary.
- **Questions.** The rulings are in 07-REVIEW.md "Answers to round 2 questions".
  - R1 question 1: the orchestrator ruled it a defect within D-30's intent, and it was fixed test-first (ed944d4).
  - R2 question 1: 07-SCENARIOS.md gained a round-2 amendment (wire races).
  - R2 question 2: answered from the code (`RunCamp.WithEvent` is the single append path).
- **Review rows.** K-05, K-08, K-10, K-14 and K-16 stay Reviewed from round 1. No round-2 lane raised a finding against them.

### Round 2 fixes

| Commit | Files (`git show --name-only --format=`, under src/godot-game/) |
| --- | --- |
| febfdec | tests/scenarios/phase07-drivers.test.cjs, tests/scenarios/phase07-solo.cjs |
| ed944d4 | game/foundation/FoundationCampInteraction.cs, tests/verification/Phase07ReviewTests.cs |
| 3309bf4 | core/RunCampDuty.Gather.cs, core/RunCampPeople.cs, core/RunPopulation.cs, game/foundation/FoundationCampWindow.cs |
| c5389ef | core/RunCampActions.Economy.cs, core/RunCampPeople.cs, core/RunCampSites.cs, core/RunPopulation.cs, core/RunProjections.Camp.cs |
| e949f4e | tests/verification/Phase07CampSeamTests.cs |
| 0c9a442 | tests/scenarios/phase07-drivers.test.cjs, tests/scenarios/phase07-lan.cjs |
| 1bb83cd | tests/scenarios/phase07-headless-lan.cjs |
| a179421 | tools/game-tests/catalog.cjs, tools/game-tests/catalog.test.cjs |

### RED outputs (each written and run before its fix)

- 2R2-WR-01 `RenderedDrivers_FinishEvidence_NamesDeclaredValues`: `phase07-solo.cjs finish evidence names undeclared values` with `['repairsCase:kits']`. The guard statically reads every `run.finish` evidence argument of phase07-solo.cjs and phase07-lan.cjs and fails on any identifier that its case function and the module do not declare. `declaredNames` now also reads array destructuring; before that it reported false positives for `wall` and `buyer`.
- D-30 live session `CampWindow_PeerDisconnected_KeepsTheWindowClosed`: `model.Decide(... worldAtMainBuilding: true) should be Route.Delegate but was Route.Open`.
- 2R2-IN-05 `Phase07Catalog_RenderedInputs_ReselectRows`: `game/project.godot phase07.inspection`.

### Test-finding mutation (temporary, not committed, reverted with `git checkout -- src/godot-game/core/RunCampActions.cs`)

- 2R2-IN-01: Dispatch sent `camp-repair` to `Upgrade`. CampSeam_EveryActionKind_RoutesToItsHandler failed with `camp-upgrade request under camp-repair: StaleQuote`. The old empty-request loop would still have passed. The distinguishing requests were chosen by a probe, which was deleted before the commit:

  | Kind | Session | Request | Answer |
  | --- | --- | --- | --- |
  | camp-recruit | authored, at the main building | Price 0 | StaleQuote |
  | camp-role | authored, at the main building | survivor-999 | SurvivorGone |
  | camp-sell | authored, at the main building | Quantity 0 | InvalidQuantity |
  | camp-upgrade | authored, at the main building | main, Price 0 | StaleQuote |
  | camp-repair | authored, at the main building | main | FullHealth |
  | camp-clear | authored, at the main building | left.clearing.1 | OutOfReach |
  | camp-build | authored, at −25 u | left.wall.1, Price 0 | StaleQuote |
  | camp-rebuild | plain, at −23 u, left.wall.1 destroyed | left.wall.1, Price 0 | StaleQuote |

  For each kind's request, every other kind answers differently: NotEligible, Destroyed, FullHealth, OutOfReach or InvalidAction.

### Move record

| Class.method | Before | After | Cause | Source plan |
| --- | --- | --- | --- | --- |
| Phase07CampSeamTests.CampSeam_EveryActionKind_RoutesToItsHandler | empty request per kind only | the same, plus each kind's distinguishing request under every kind (RouteRequests) | 2R2-IN-01 | 07-29 (1A-IN-03) |
| catalog.test.cjs HandoffActivation_Owner7_RunsSixExactHubRowsInPhase07Inspection | four hub inputs | six (project.godot, KingdomZombies.csproj) | 2R2-IN-05 | 07-04 / 07-29 |

MOVE_GUARD_OK 19.

### Candidate gates before the round-3 request

Tested revision a179421 (the last source commit; later commits change only .planning/). DLL runs used PHASE1_ROOT = the worktree.

| Command | Invocation | Exit | Outcome |
| --- | --- | --- | --- |
| `check.cjs --pr` | ac4dcfae-936f-4ba7-a48a-1550877c6432 | 1 | FAIL 0/4 "Source changed during execution": .planning/ files were edited while it ran; it carries no result |
| `check.cjs --pr` | 2eccd29a-c254-4090-8540-32f0823d9e6b | 0 | PASS 4/4; no baseline-rule entry |
| `check.cjs --group phase06.headless` | 84d087e9-b477-45f9-8a5d-dd4e73e7cbdb | 0 | PASS 6/6 |
| `check.cjs --group phase07.headless` | 33c55ff7-8421-46da-8f5c-390bdc3938d8 | 0 | PASS 15/15: lan.races 27 096, lan.orders 41 367, lan.spectator 8 038 ms |
| `edge-check.cjs 7` | n/a | 0 | expected 168, no EDGE_ message |
| `node --test` phase07-drivers, phase06-drivers, catalog | n/a | 0 | 313/313 |
| `check.cjs --list` | n/a | 0 | listed |
| DLL `--filter-trait Tier=1` (at c5389ef) | n/a | 0 | 806/806, 0 skipped |
| MOVE_GUARD | n/a | 0 | MOVE_GUARD_OK 19 |

Cleanup: `workspace-cleanup.cjs --apply --path` deleted the five `imported-game` payloads of ac4dcfae, 2eccd29a, 84d087e9 and 33c55ff7 (two). Reports are kept. Free space after: 87.7 GiB checkout, 11.6 GiB profile.

### Round 3 request

One lane R with 16 paths, previous 27c8ef9, depth deep, agent gsd-code-reviewer. It adjudicates the 8 round-2 Dispositions rows and the round-2 question rulings. `.local/temp/phase07-review/round-3/request.json` is written after the request commit, whose id is its `revision`.

## Round 3 (Task 4, fix path)

Resume signal: `round 3 reviewed: lanes R; reviewer model claude-opus-5-5`. HEAD equalled the request revision d02cc8c at resume; LANES_WRITTEN 3 1.

- **Merge (Step 0).** Lane R's body was appended verbatim under `### Round 3 — lane R (16 files, reviewer model claude-opus-5-5)`. Its front matter is valid: `status: issues_found`, info 1, total 1, matching the one heading `3R-IN-01`. MERGED_OK 3 1; DISPOSITIONS_OK 48.
- **Adjudication.** Lane R accepted all 8 round-2 IDs, the D-30 fix ed944d4 and the three round-2 question rulings. The 8 Dispositions rows read "Accepted in round" 3.
- **Findings.** 0 P0/P1/P2, 1 P3 (3R-IN-01), Fixed. No fix-only boundary issue.
- **Review rows.** K-05, K-08, K-10, K-14 and K-16 stay Reviewed from round 1.

### Round 3 fix

| Commit | Files (`git show --name-only --format=`) |
| --- | --- |
| bf29554 | src/godot-game/tests/scenarios/phase07-drivers.test.cjs |

### RED output (written and run before the fix)

- 3R-IN-01 `RenderedDrivers_EvidenceReads_KeepTernaryConsequent`: over `{shots, kit: shots > 0 ? kits : null, steps: state.steps, [field]: value}` the reads were `['field', 'shots', 'state', 'value']`, missing `kits`. After the fix, `evidenceReads` removes only a key that directly follows `{` or `,` and then reads every free identifier, and the test passes. With the 27c8ef9 phase07-solo.cjs copied in temporarily (then restored with `git checkout --`), `RenderedDrivers_FinishEvidence_NamesDeclaredValues` still fails, so the 2R2-WR-01 shape is still caught.

### Candidate gates before the round-4 request

Tested revision bf29554 (the last source commit; later commits change only .planning/).

| Command | Invocation | Exit | Outcome |
| --- | --- | --- | --- |
| `check.cjs --pr` | a117ba61-5744-489c-a9c0-7f9987c34de3 | 0 | PASS 4/4; no baseline-rule entry |
| `check.cjs --group phase06.headless` | 3387a330-fe27-4a89-936c-15a131178327 | 0 | PASS 6/6 |
| `check.cjs --group phase07.headless` | c3da1416-e640-42a0-ad97-fc3cac120c6e | 0 | PASS 15/15 |
| `edge-check.cjs 7` | n/a | 0 | expected 168, no EDGE_ message |
| `node --test` phase07-drivers, phase06-drivers, catalog | n/a | 0 | 314/314 |
| `check.cjs --list` | n/a | 0 | listed |
| MOVE_GUARD | n/a | 0 | MOVE_GUARD_OK 19 |

Cleanup: `workspace-cleanup.cjs --apply --path` deleted the four `imported-game` payloads of a117ba61, 3387a330 and c3da1416 (two). Reports are kept. Free space after: 86.0 GiB checkout, 11.6 GiB profile.

### Close-path note on round 2's lanes (deviation 10)

The close path does not need front matter on earlier rounds' lanes. MERGED_OK (Task 4 `<verify>`) reads only the newest round: `const n=Math.max(...fs.readdirSync(root).map(x=>/^round-(\d+)$/.exec(x))...)` and then checks only `round-'+n+'/request.json'`'s lanes. REVIEW_BOUND reads 07-REVIEW.md's own front matter, and Step 2's close condition is "every lane of round N has status clean". The round-2 lane files R1.md and R2.md therefore need no rerun and stay unedited.

### Round 4 request

One lane R with 1 path (phase07-drivers.test.cjs), previous d02cc8c, depth deep, agent gsd-code-reviewer. It adjudicates 3R-IN-01. `.local/temp/phase07-review/round-4/request.json` is written after the request commit, whose id is its `revision`.

## Round 4 (Task 4, fix path)

Resume signal: `round 4 reviewed: lanes R; reviewer model claude-opus-5-5`. HEAD equalled the request revision cfcc9bc at resume; LANES_WRITTEN 4 1.

- **Merge (Step 0).** Lane R's body was appended verbatim under `### Round 4 — lane R (1 file, reviewer model claude-opus-5-5)`. Its front matter is valid: `status: issues_found`, info 1, total 1, matching the one heading `4R-IN-01`. MERGED_OK 4 1; DISPOSITIONS_OK 49.
- **Adjudication.** Lane R accepted 3R-IN-01; its Dispositions row reads "Accepted in round" 4.
- **Findings.** 0 P0/P1/P2, 1 P3 (4R-IN-01), Fixed. No fix-only boundary issue. Lane R asked no questions.
- **Review rows.** K-05, K-08, K-10, K-14 and K-16 stay Reviewed from round 1.

### Round 4 fix

| Commit | Files (`git show --name-only --format=`) |
| --- | --- |
| 181ecdc | src/godot-game/tests/scenarios/phase07-drivers.test.cjs |

Orchestrator direction: one fix that makes the guard cover every identifier-reading form of a finish evidence expression, by tokenizing (the repository has no JavaScript parser dependency). `tokenize` drops comments, turns a string, number or regular expression into one literal and keeps each template literal's interpolations; `callArguments` splits the call on tokens; `tokenReads` reads every free name and drops only names after `.` or `?.`, object keys, method names, accessor words and labels; `finishEvidence` collects the case's declarations from its tokens, so names declared inside an interpolation count.

### RED output (written and run before the fix)

- 4R-IN-01 `RenderedDrivers_FinishEvidence_ReadsEveryForm` (35 forms at RED, run through an extracted `finishEvidence` with the cfcc9bc internals; the 36th, template arrow parameter, was added with the fix): 13 of 35 failed (node reported 14 failures counting the parent test). Missed reads: spread in an array, spread in an object, spread of a call, spread argument, template interpolation, template brace in a string, template object (each `[]` instead of `probeCase:kits`), nested template (`b` and `$` instead of `kits`). False reads: arrow block body (`const`), block comment and line comment (`kits`), regular expression (`x`), method name (`kits`). After the fix all 36 pass.
- With the 27c8ef9 phase07-solo.cjs copied in temporarily (restored with `git checkout --`), `RenderedDrivers_FinishEvidence_NamesDeclaredValues` fails with `repairsCase:kits`. With `...recruitPictures` (solo) and `...finals` (LAN) renamed temporarily (restored the same way), it fails with `peopleCase:recruitPicturez` and `sites:finalz`. The current drivers report no name.

### Candidate gates before the round-5 request

Tested revision 181ecdc (the last source commit; later commits change only .planning/).

| Command | Invocation | Exit | Outcome |
| --- | --- | --- | --- |
| `check.cjs --pr` | 4471e32f-547a-442d-b6ec-300fb17c4070 | 0 | PASS 4/4; no baseline-rule entry |
| `check.cjs --group phase06.headless` | d021002e-4174-4d3d-a24d-96e8e3ec055d | 0 | PASS 6/6 |
| `check.cjs --group phase07.headless` | 4b03c283-3ebf-4352-bbac-1911f68b2f0b | 0 | PASS 15/15 |
| `edge-check.cjs 7` | n/a | 0 | expected 168, no EDGE_ message |
| `node --test` phase07-drivers, phase06-drivers, catalog | n/a | 0 | 351/351 |
| `check.cjs --list` | n/a | 0 | listed |
| MOVE_GUARD | n/a | 0 | MOVE_GUARD_OK 19 |

Cleanup: `workspace-cleanup.cjs --apply --path` deleted the four `imported-game` payloads of 4471e32f, d021002e and 4b03c283 (two). Reports are kept. Free space after: 84.2 GiB checkout, 11.6 GiB profile.

### Round 5 request

One lane R with 1 path (phase07-drivers.test.cjs), previous cfcc9bc, depth deep, agent gsd-code-reviewer. It adjudicates 4R-IN-01. `.local/temp/phase07-review/round-5/request.json` is written after the request commit, whose id is its `revision`. Round 5 is the last round Task 4 Step 2 allows: if it reports any finding, Task 4 returns a checkpoint:decision instead of fixing.

## Round 5 (Task 4, close path)

Resume signal: round 5 reviewed by lane R (reviewer model claude-opus-5-5) at request revision 54f1965b345c7294a1fa82719c0ae8f235fadfa9.

- **Merge (Step 0).** Lane R's body was appended verbatim under `### Round 5 — lane R (1 file, reviewer model claude-opus-5-5)`. Front matter `status: clean`, findings 0/0/0/0, no finding heading. MERGED_OK 5 1; DISPOSITIONS_OK 49.
- **Adjudication.** Lane R accepted 4R-IN-01; its Dispositions row reads "Accepted in round" 5.
- **Findings.** None (P0 0, P1 0, P2 0, P3 0). No fix, so no fix commit and no cleanup round. Lane R asked no questions.
- **Review rows.** K-05, K-08, K-10, K-14 and K-16 stay Reviewed from round 1.

### Final record (Step 7, commit 801f1af)

07-REVIEW.md front matter: `status: clean`; `depth: deep`; `revision: 54f1965b345c7294a1fa82719c0ae8f235fadfa9`; `base_revision: c012a6c61a92c899384c9d49ddd3c6c96fdfa445`; `reviewed: 2026-12-02T17:59:47Z`; `reviewer: gsd-code-reviewer subagents (claude-opus-5-5), fresh per lane and round, spawned by the orchestrator`; `rounds: 5`; `files_reviewed: 167` (and `files_reviewed_list`); `findings` critical 0, warning 0, info 0, total 0; `findings_all_rounds` p0 0, p1 0, p2 11, p3 38, total 49. `## Final disposition` holds one row per round and the Evidence limits statement and ends with `Verdict: clean. Reviewed source 54f1965b345c7294a1fa82719c0ae8f235fadfa9. ...`.

### Ledger rows for the creator-decision changes (commit 32f64db)

The first SCOPE_OK run printed `SCOPE src/godot-game/game/foundation/FoundationCampInteraction.cs src/godot-game/tests/verification/Phase07CampWireTests.cs src/godot-game/tests/verification/Phase07ClockTests.cs`: those D-30 and D-27 changes were recorded only under the answers to the round-1 and round-2 questions. By orchestrator ruling, two Hand-off ledger rows now trace them (the SCOPE_OK check is unchanged):

| K | Source | Commits | Files | Disposition |
| --- | --- | --- | --- | --- |
| K-27 | 07-CONTEXT D-30 | 1fd0474, ed944d4 | src/godot-game/game/foundation/FoundationCampInteraction.cs, src/godot-game/game/foundation/FoundationCampWindow.cs, src/godot-game/tests/verification/Phase07ReviewTests.cs | Fixed; reviewed in round 2 (lane R1) and accepted in round 3 (lane R) |
| K-28 | 07-CONTEXT D-27 | b06037c | src/godot-game/tests/verification/Phase07ClockTests.cs, src/godot-game/tests/verification/Phase07CampWireTests.cs, src/godot-game/tests/verification/Phase07WorkerTests.cs | Fixed; reviewed in round 2 (lane R2, 1D2-IN-04 accepted) |

### Close gates at HEAD 32f64dbedb692d45a2079d84362eb19725f1001f (Step 8)

Free space before: 85 GiB checkout (D:), 12 GiB profile (C:).

| Check | Invocation | Exit | Outcome |
| --- | --- | --- | --- |
| REVIEW_BOUND | n/a | 0 | `REVIEW_BOUND 54f1965b345c7294a1fa82719c0ae8f235fadfa9` |
| SCOPE_OK | n/a | 0 | `SCOPE_OK` |
| MOVE_GUARD | n/a | 0 | `MOVE_GUARD_OK 19` |
| MERGED_OK | n/a | 0 | `MERGED_OK 5 1` |
| DISPOSITIONS_OK | n/a | 0 | `DISPOSITIONS_OK 49` |
| LEDGER_OK | n/a | 0 | `LEDGER_OK 159` |
| `check.cjs --pr` | 31ee64e3-abfe-48a9-8a7d-012bab242d41 | 0 | PASS 4/4 (basic.strict-build, basic.repository, basic.pure, basic.headless), revision 32f64db, clean; no baseline-rule entry |
| `edge-check.cjs 7` | n/a | 0 | `expected` 168, no EDGE_ message |
| `grep -c "^status: clean$"` 07-REVIEW.md | n/a | 0 | 1 |
| Planned ledger rows (`grep -cE "^\| K-[0-9]+ \|.*Planned \(Task"`) | n/a | 1 | 0 |
| Version literals | n/a | 0 | `private const int Version = 1;` 1, `internal const int Version = 3;` 1 |
| NO_PUBLIC_TYPE (from PLAN_START) | n/a | 0 | `NO_PUBLIC_TYPE` |
| CATALOG_SAME (from PLAN_START) | n/a | 0 | `CATALOG_SAME` |

The headless group results stand from the round-4 gate runs on 181ecdc, whose source equals the reviewed revision 54f1965 (REVIEW_BOUND): phase06.headless d021002e-4174-4d3d-a24d-96e8e3ec055d PASS 6/6; phase07.headless 4b03c283-3ebf-4352-bbac-1911f68b2f0b PASS 15/15 (with the headless LAN run group).

Cleanup: `workspace-cleanup.cjs --apply --path` deleted the basic.headless `imported-game` payload of 31ee64e3. Reports are kept. Free space after: 84.2 GiB checkout, 11.6 GiB profile.

## Hand-offs to later plans (verbatim from the plan)

- **07-30 (bindings).**
  - Every C# file this plan changed (listed in the SUMMARY) needs `current-replay.cjs --write`.
  - If a copy fix ran `text-data.cjs --author`, or FoundationRoot.cs changed, run `--author-documentation` and `asset-bindings.cjs --write`.
  - If a catalog or driver file changed, run `ac08-bindings.cjs --write` last.
  - 07-30's commits must change only generated binding outputs, so that 07-REVIEW.md's `revision` stays the reviewed source. Any other source change needs a new review round of the delta before 07-31 runs.
- **07-31 (phase end).**
  - Write `.local/temp/phase07-review.json`: `revision` = the tested HEAD, `reviewedSource` = 07-REVIEW.md's front matter `revision`, `reviewer` = its `reviewer` and `status: clean`. First check that only `.planning/` paths and 07-30's binding outputs changed between the two revisions.
  - The SUMMARY lists every fix proved only by the strict build (Godot node code), with the rendered row that exercises it. It also lists every fix that changes Phase 6 behavior, for the affected-regression selection.
  - A 07-31 repair that changes source needs a fresh review of the repair delta before the final selected-set pass, as in Phase 6's "Run 2 repair review" in 06-REVIEW.md.
  - The human qualitative components stay Pending, and no listening claim is made (A-15).

## Hand-off lists by round

- **07-30.** Changed C# files: src/godot-game/core/RunCampDuty.Build.cs, src/godot-game/core/RunCampTerritory.cs, src/godot-game/core/RunCampEquipment.cs, src/godot-game/game/foundation/FoundationCampWindow.Food.cs, src/godot-game/game/foundation/FoundationCampWindow.People.cs, src/godot-game/game/foundation/FoundationCampSites.cs, src/godot-game/game/foundation/FoundationCampAudio.cs, src/godot-game/tests/verification/Phase07CampAudioTests.cs, src/godot-game/tests/verification/Phase07ReviewTests.cs (`current-replay.cjs --write`). Catalog and driver changes: src/godot-game/tools/game-tests/catalog.json, catalog.test.cjs, src/godot-game/tests/scenarios/phase07-headless-lan.cjs (`ac08-bindings.cjs --write` last). No content, copy or FoundationRoot.cs change.
- **07-31.** Strict-build-only fixes: K-19 (Food and People row confirm sound) and 1C1-IN-01 (AU-26 hover on the Food and People rows, the camp tabs and the site order buttons), exercised by phase07.solo.people, phase07.solo.sales and phase07.solo.sites; the 1C1-WR-01 work pose by phase07.solo.main and phase07.solo.repairs; D-30 and D-29 by phase07.solo.window and the spectator rows. The rendered drivers changed in round 1 (phase07-solo.cjs, phase07-lan.cjs, phase06-rendered.cjs) are reviewed but not yet run. No fix changes Phase 6 behavior.
- **07-30 (round 1).** Changed C# under src/godot-game/core, game/foundation and tests/verification (07-REVIEW.md Dispositions) for `current-replay.cjs --write`; catalog.json, catalog.cjs and the scenario drivers for `ac08-bindings.cjs --write` last. No content or copy key changed; FoundationAppearanceAssets now reads content/config/inventory.json.
- **07-30 and 07-31 (round 2).** Changed C# under src/godot-game/core, game/foundation and tests/verification (see the round-2 rows in 07-REVIEW.md Dispositions) for `current-replay.cjs --write`. catalog.cjs and the scenario drivers changed too, for `ac08-bindings.cjs --write` last. phase07.solo.repairs no longer ends in a ReferenceError (2R2-WR-01). The D-30 live-session rule is exercised in 07-31 by phase07.solo.window and the spectator rows. No content or copy key changed.
- **Phase 11 (D-27, no Phase 7 credit; Phase 10 until 07-CONTEXT D-45 of 2026-12-07).** The dropped four-peer headless LAN claims listed under K-21, K-25 (E164 guest pickup race against a hauler reservation; wall destruction during a race exchange), the three planned rendered four-player variants (owner 10 from this round, owner 11 since D-45), and the third-peer halves dropped from E004 and CampWire (a bystander guest that receives no camp frame while another guest holds a scope).

- **07-30 and 07-31 (rounds 3 to 5).** Rounds 3 and 4 changed only src/godot-game/tests/scenarios/phase07-drivers.test.cjs (bf29554, 181ecdc), a node test of the rendered drivers: no C# file, content, copy key, FoundationRoot.cs, catalog or driver change. Round 5 changed nothing. No fix in any round changes Phase 6 behavior.

## Deviations from Plan

1. **[Order] Baseline Tier-1 run after the K-06 fold.** The F0 DLL run was taken at 427f77d (K-06 only) instead of PLAN_START; the source differs only by the fold, and 07-32's basic.pure passed at the identical PLAN_START source.
2. **[Order] Task 2 code commits precede the Task 1 docs commit.** The ledger was written once, with the Task 2 dispositions, after the fixes; the docs commits follow the code commits.
3. **[Orchestrator] Added ledger rows K-19 (AU-26 rows), K-20 (guest clearing completion close) and K-21 (two-peer headless LAN, D-27)**, which have no 07-29 line in their source SUMMARY.
4. **[Rule 1] K-21 repair:** the host had to walk back to the main building before reading the final stash money (2a1c0ef).
5. **[Test placement] The 07-09 class Phase07CampAudioTests moved one step value** (K-22) under the standing authorization: it encoded the old `> 2000` freshness rule.
6. **[Rule 1] Candidate-gate failures of round-1 fixes** (1G-WR-01, 1G-WR-02): the CampArt inventory.json read needed the appearance allowlist, and FoundationCampLayout.Hovered needed its EngineAccessPolicy entry (d0f6fc5).
7. **[Scope] 1B-IN-01 narrowed during implementation.** The full record-to-body rule rejected 20 shared seeds (a dead row is legal because Destroy ends its order on the next Step, and several classes replace the world's rows wholesale). The delivered STRUCTURE_STATE binds each order to its body and forbids a completed tier drawn by a living frame, which covers all three stranding cases the finding names.
8. **[Approach] 1B-IN-04.** An origin pin was tried first and dropped: the shifted-origin authored worlds are a deliberate test convention (Phase07OrderTests.Authored). Animals now use world x instead.
9. **[Approach] 1D1-WR-04.** The C-10 16 ms median is a 07-32 truth, so it stays in Tier 1 in a non-parallel collection instead of leaving the gate.
10. **[Format] Round-2 lane files had no front matter.** Neither reviewer output starts with YAML front matter. The plan's rule calls such a lane malformed and asks for a Task 3 rerun. The orchestrator had already directed the merge and the round-2 fixes, so the executor merged both bodies verbatim and wrote no lane status. MERGED_OK cannot pass for round 2, because the check splits each lane file on `---` and finds no front matter. The round-3 lanes must write front matter again, because the close path needs `status: clean`.
11. **[Orchestrator] D-30 live-session fix.** It came from a lane R1 question, not from a finding. The orchestrator ruled it a defect, and it was fixed test-first (ed944d4). It is recorded under "Answers to round 2 questions" rather than as a Dispositions row, and round 3 adjudicates it.
12. **[Scope] 07-SCENARIOS.md round-2 amendment** (.planning only), the answer to lane R2's question 1.
13. **[Orchestrator] 4R-IN-01 scope.** The fix goes beyond the finding's suggested one-line spread correction: by orchestrator direction the guard was rewritten on a tokenizer so that one fix covers every identifier-reading form, and the table-driven test also pins non-reads (strings, template text, comments, a regular expression, property names, keys, a method name, arrow parameters).
14. **[Orchestrator] Ledger rows K-27 (D-30) and K-28 (D-27) added at close.** SCOPE_OK first failed on three paths changed by the creator-decision commits 1fd0474, ed944d4 and b06037c, which were recorded only in the question answers. The orchestrator ruled them legitimate, review-accepted changes; 32f64db adds Hand-off ledger rows naming their commits and paths. Only .planning/ changed, so REVIEW_BOUND still prints 54f1965; the check itself and the PLAN's files_modified are unchanged.

## Known Stubs

None.

## Self-Check: PASSED

- FOUND: .planning/phases/07-camp-economy-and-development/07-REVIEW.md, src/godot-game/tests/verification/Phase07ReviewTests.cs, src/godot-game/tests/verification/Phase07SerialGroup.cs
- FOUND (ancestors of HEAD): 801f1af, 32f64db, 54f1965, 1fd0474, ed944d4, b06037c, 181ecdc
