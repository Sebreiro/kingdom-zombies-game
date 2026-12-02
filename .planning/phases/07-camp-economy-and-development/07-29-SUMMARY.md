---
phase: 07-camp-economy-and-development
plan: "29"
subsystem: phase-review
status: in-progress
tags: [review, hand-off-ledger, single-authority, d-27, two-peer-lan]
requires: ["07-32", "07-28"]
provides: [07-REVIEW.md, Phase07ReviewTests, round-1 review request]
affects: ["07-30", "07-31", "Phase 10"]
---

# Phase 7 Plan 29: Whole-phase review and fixes (draft at the round-1 checkpoint)

**Draft.** Tasks 1 and 2 are complete; the plan stops at Task 3 (`checkpoint:human-action`) so the orchestrator can spawn the round-1 reviewers. Task 4 completes this file.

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

**Phase 10 hand-offs (D-27, no Phase 7 credit), dropped four-peer claims:** convergence of four peers' public camp collections; guest-versus-guest fireside and stale-sale races; a three-way repair race with an out-of-reach third requester in the same exchange; a bystander guest (guest-3) keeping its own scope and window while another guest dies; four owned processes, bindings and controls in one session.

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

## Hand-offs so far

- **07-30.** Changed C# files: src/godot-game/core/RunCampDuty.Build.cs, src/godot-game/core/RunCampTerritory.cs, src/godot-game/core/RunCampEquipment.cs, src/godot-game/game/foundation/FoundationCampWindow.Food.cs, src/godot-game/game/foundation/FoundationCampWindow.People.cs, src/godot-game/game/foundation/FoundationCampSites.cs, src/godot-game/game/foundation/FoundationCampAudio.cs, src/godot-game/tests/verification/Phase07CampAudioTests.cs, src/godot-game/tests/verification/Phase07ReviewTests.cs (`current-replay.cjs --write`). Catalog and driver changes: src/godot-game/tools/game-tests/catalog.json, catalog.test.cjs, src/godot-game/tests/scenarios/phase07-headless-lan.cjs (`ac08-bindings.cjs --write` last). No content, copy or FoundationRoot.cs change.
- **07-31.** Strict-build-only fix: K-19 (Food and People row confirm sound), exercised by the rendered sales and roster rows. No fix changes Phase 6 behavior.
- **Phase 10 (D-27, no Phase 7 credit).** The dropped four-peer headless LAN claims listed under K-21, and K-25 (E164 guest pickup race against a hauler reservation; wall destruction during a race exchange).

## Deviations so far

1. **[Order] Baseline Tier-1 run after the K-06 fold.** The F0 DLL run was taken at 427f77d (K-06 only) instead of PLAN_START; the source differs only by the fold, and 07-32's basic.pure passed at the identical PLAN_START source.
2. **[Order] Task 2 code commits precede the Task 1 docs commit.** The ledger was written once, with the Task 2 dispositions, after the fixes; the docs commits follow the code commits.
3. **[Orchestrator] Added ledger rows K-19 (AU-26 rows), K-20 (guest clearing completion close) and K-21 (two-peer headless LAN, D-27)**, which have no 07-29 line in their source SUMMARY.
4. **[Rule 1] K-21 repair:** the host had to walk back to the main building before reading the final stash money (2a1c0ef).
5. **[Test placement] The 07-09 class Phase07CampAudioTests moved one step value** (K-22) under the standing authorization: it encoded the old `> 2000` freshness rule.

