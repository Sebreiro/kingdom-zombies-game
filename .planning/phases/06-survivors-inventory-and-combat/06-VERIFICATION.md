---
phase: 06-survivors-inventory-and-combat
verified: 2026-11-29
status: gaps_found
score: "155/164 selected checks passed in the fresh phase-end run; the other 9 are rows specifically blocked before the run; hosted Linux basic failed on the head"
revision: aa5682ba2f5da8c4738ec1ca3c05d9b82d5cbf04
reviewed_source: c7f85ba8c0d4650f95ade1c76356f2080cbd675b
invocation: 31e62718-777d-47ea-a8c5-8facc7a2fa6a
---

# Phase 6 verification

**The local Phase 6 proof is complete on the reviewed revision. Two items remain open.**

The fresh phase-end run (Run 3) on `aa5682b` passed 155 of 164 selected checks and blocked none. The checks that passed include:

- both Critical smoke cases;
- all six solo cases and all three host-plus-guest LAN cases;
- all six headless cases;
- the Release package;
- all 18 asset handoffs.

The 9 failures are the rows scoped out before the run (D-46 and the deferred Phase 4 recipe cases). They are recorded as specifically blocked, not as passes. The edge census resolves exactly 132 unique Phase 6 edge methods with no E074.

These items stay open:

1. **Hosted basic jobs on the head.** On `aa5682b` the Windows job passed and the Linux job failed. The Linux failure is the intermittent `RunGroups_LegacyAdapters_ReportNumericTiming` test (below).
2. **The creator's qualitative judgments.** P1–P4 and the solo, host-plus-guest and 18 handoff image judgments are pending.

The pull request stays a draft. The orchestrator owns the ready transition, and the creator owns the merge.

## Evidence

| Evidence | Identity | Result |
| --- | --- | --- |
| Independent whole-phase review and repair-round reviews | Reviewed source `c7f85ba8c0d4650f95ade1c76356f2080cbd675b`, range `a9ac95f..c7f85ba`, recorded for revision `aa5682b` in `.local/temp/phase06-review.json` ([06-REVIEW](06-REVIEW.md), repair round 6 review `f3646c5`, RR6-01 resolved in `336c854`) | Clean. Only planning records changed after `c7f85ba` |
| Fresh phase-end run (Run 3) | `aa5682ba2f5da8c4738ec1ca3c05d9b82d5cbf04`, invocation `31e62718-777d-47ea-a8c5-8facc7a2fa6a`, base `origin/dev` `b9aaa2b`, 2026-11-29 07:19:29Z–12:02:38Z (16988.760 s) | 155 passed, 9 specifically blocked, 0 blocked by the runner, 0 other failures ([06-RENDERED-EVIDENCE Run 3](06-RENDERED-EVIDENCE.md#run-3-fresh-full-selected-set-run-06-15)) |
| Local basic checks | Same invocation | 4 of 4: strict build, repository (36.164 s), pure (213 of 213 Tier 1 tests), headless smoke |
| Edge census | `node src/godot-game/tools/game-tests/edge-check.cjs 6` at `aa5682b`, exit 0 | `"expected": 132`, 132 resolved unique `Phase06_E###` methods, no E074 (deferred to Phase 12 INV-14) |
| P01 and P02 controls | `basic.pure` in the same invocation | `Phase06MeleeTests.P01_CleanControl_PreservesAlliesAndCosmeticCrown`, `P01_ViolationControl_DetectsAllyDamageOrCrownBenefit`, `Phase06PublicationTests.P02_CleanControl_PreservesPrivateAndLocalAccess` and `P02_ViolationControl_DetectsPrivateOrRemoteStashResult` passed |
| Hosted basic jobs, Windows | Workflow run [46237048181](https://github.com/Sebreiro/kingdom-zombies-game/actions/runs/46237048181) on `aa5682b`, job `141265281952` (windows-2025) | Passed |
| Hosted basic jobs, Linux | Same run, job `141265282081` (ubuntu-24.04) | **Failed**: `basic.repository` `runner-controls: CHILD_EXIT 1`, 38 of 39 tools tests; `runner.test.cjs:289` `RunGroups_LegacyAdapters_ReportNumericTiming` got `['blocked', 'blocked', 'pass', 'pass']` |

### Hosted basic history

The same test fails intermittently on both operating systems. It fails without any source change between runs:

| Head | Run | Windows | Linux |
| --- | --- | --- | --- |
| `c7f85ba` (reviewed source) | [46222993044](https://github.com/Sebreiro/kingdom-zombies-game/actions/runs/46222993044) | Passed | Passed |
| `336c854` (plan text only) | [46223710579](https://github.com/Sebreiro/kingdom-zombies-game/actions/runs/46223710579) | Failed, same test, `['pass', 'blocked', 'pass', 'pass']` | Passed |
| `aa5682b` (evidence only) | [46237048181](https://github.com/Sebreiro/kingdom-zombies-game/actions/runs/46237048181) | Passed | Failed, same test |

On run [46207777422](https://github.com/Sebreiro/kingdom-zombies-game/actions/runs/46207777422), during 06-25, the same test failed on Linux. The local `basic.repository` passed this test in Run 3.

The 06-15 executor did not rerun the hosted job; the permission system denied it. It did not repair the test either. A repair would change reviewed tools source, which needs the repair cycle.

**Owner:** the orchestrator. It can take either route:

- Rerun the job, or let the next push run it, and record a pass for both operating systems on the pushed head.
- Treat the flaky test as a defect for a repair plan.

## Phase-end run

The [rendered evidence record](06-RENDERED-EVIDENCE.md) keeps every run's history: Run 1 (`ee17949e`, failed), the focused attempts Run 2 to Run 2d, and Run 3 (`31e62718`, this record).

Run 3 selected 164 checks against `origin/dev`:

- Critical smoke: 2;
- phase baseline: 38;
- declared input changed: 45;
- affected regressions: 79.

It omitted 158 rows owned by Phases 5 and 7–11 and the four pending Phase 6 procedures, without credit.

Run identities:

| Group | Sub-run | Roles and peer identities |
| --- | --- | --- |
| phase06.solo | `52d77d2c-611e-4b50-8c97-01953928d76e` | `solo` PID 35300, profile `924304b6…`, port 58748 |
| phase06.lan (D-49) | `1ba3d2be-c464-4be0-98d5-69af39fb2980` | `host` PID 38168, profile `1766252711…`; `guest-1` PID 34540, profile `b410962216…`; port 58751 |
| phase06.headless | `46524436-897e-47e4-8d1b-3ca0375879c6` | `solo`, plus `host` PID 9300 and `guest-1`/`-2`/`-3` PIDs 28000, 17356, 18772 for `lan-privacy` |
| phase06.packaged | `30d96b22-d4a3-4612-857e-64dda5833c59` | Pinned Release export, isolated headless profile |
| phase06.inspection | `dc445216-7a23-4215-bf31-8c1a99f5ec95` | One owned inspection session, 18 cases, 88 captures |
| lan-checks rendered | `471f751f-a28a-4041-9e18-573afbbfa6f4` | Host and one guest (D-49); 32 captures |
| asset-pipeline.rendered | asset-pipeline run `93cef13e-702c-4ceb-8227-1fa48159d5f8` | Hub navigation, P1–P4 captures |

### Specifically blocked and owned rows

| Rows | Disposition | Owner |
| --- | --- | --- |
| `asset-pipeline.runner.prelaunch-source` | Failed with `unrelated-passing-case`. It is expected-blocked under Phase 5 D-46: the fix-proof needs CR-01 commit `ef9e58c`, which exists only on `feature/04-asset-production` | Phase 11 (TEST-12) |
| `asset-pipeline.audio.feasibility`, `media.conversion`, `media.scale`, `bodies.b-wide`, `bodies.complete-fit`, `buildings.defense-state`, `export.profile`, `export.layout` | Failed on pre-move paths and missing Phase 4 inputs, as repair round 3 scope decision 2 names them. They predate Phase 6 | D-43/D-46 relocated-tree provenance work |
| `lan-checks.rendered.admission`, the two-player `lan-checks.rendered.timing` and the eleven `.four-player` variants of `phase06.lan.population`, `conflicts`, `succession` and `lan-checks.rendered.browser`, `moving-join`, `walkers`, `timing`, `focus`, `guest-lifecycle`, `host-end`, `host-loss` | Planned for Phase 11 under D-49 and its 2026-11-29 addendum. Omitted, not run, no Phase 6 credit. **No Phase 6 case measures the 250 ms limit of 03-SPEC AC-07** | Phase 11 (ROADMAP Phase 11 criterion 9) |
| `A-05`, `A-22`, `A-23`, `A-27` | Pending procedures, omitted | Phase 6 aggregate acceptance procedures, outside the local run |

## Acceptance reconciliation

### Source IDs (29)

Every approved Phase 6 source ID has a passing Tier 1 edge range and a passing native companion in Run 3.

| Source IDs | Locked statements and edges | Executed companions in Run 3 |
| --- | --- | --- |
| CHAR-01 | R02, E007–E013 | `phase06.headless.start`, `phase06.lan.population` |
| CHAR-02, CHAR-03 | R03, E014–E017 | `phase06.headless.world`, `phase06.solo.movement` |
| CHAR-04, CHAR-05 | R04, E018–E021 | `phase06.headless.inventory`, `phase06.solo.movement`, `phase06.solo.inventory` |
| CHAR-06 | R05, E022–E028 | `phase06.headless.inventory`, `phase06.solo.movement` |
| INV-01, INV-02 | R06, E029–E035 | `phase06.headless.inventory`, `phase06.solo.inventory` |
| INV-03 | R07, E036–E042 | `phase06.solo.inventory` |
| INV-04 | R08, E043–E049 | `phase06.solo.inventory` |
| INV-05, INV-06 | R09, E050–E056 | `phase06.headless.inventory`, `phase06.solo.inventory` |
| INV-07 | R10, E057–E063 | `phase06.headless.inventory`, `phase06.solo.inventory` |
| INV-08, INV-09 | R11, E064–E069 | `phase06.headless.lan-privacy`, `phase06.solo.stash` |
| INV-10 | R12, E070–E073 and E075–E077 (E074 deferred to Phase 12 INV-14) | `phase06.headless.start`, `phase06.solo.stash` |
| INV-11 | R13, E078–E079 | `phase06.headless.lan-privacy`, `phase06.lan.conflicts` |
| INV-12, INV-13 | R18, E104–E110 | `phase06.headless.lifecycle`, `phase06.solo.life` |
| COMBAT-01, COMBAT-02 | R14, E080–E086 | `phase06.headless.combat`, `phase06.solo.combat` |
| COMBAT-03, COMBAT-06 | R15, E087–E093 | `phase06.headless.combat`, `phase06.solo.combat` |
| COMBAT-05 | R16, E094–E098 | `phase06.headless.combat`, `phase06.solo.combat` |
| COMBAT-08 | R17, E099–E103 | `phase06.solo.combat`, `phase06.lan.population`, H14/H17/H18 handoffs |
| RUN-01 to RUN-04 | R19, E111–E117 | `phase06.headless.lifecycle`, `phase06.solo.life`, `phase06.lan.succession` |

The phase-goal statements are covered the same way:

- R01: E001–E006, `phase06.headless.world` and `phase06.solo.world`.
- R20: E118–E124 and the snapshot tests.
- R21: E125–E128 and the solo, LAN and inspection groups.
- R22: E129–E133, `phase06.packaged` and the selection itself.

### Acceptance criteria (41)

AC-01 to AC-41 follow the [validation crosswalk](06-VALIDATION.md#locked-acceptance-crosswalk). Every named headless group and rendered companion passed in Run 3:

- the six `phase06.headless`, six `phase06.solo` and three `phase06.lan` rows;
- `phase06.packaged`;
- the selected case set.

Three criteria need more than those groups:

- **AC-36 and AC-37** (tracked scenarios, review first, fresh grouped run, repairs and evidence) rest on the review record, the Run 1 to Run 3 history and this record.
- **AC-40 and AC-41** (P01 and P02) rest on the four control methods above.

The host-plus-guest form of the LAN companions is the D-49 reduction. The four-role forms belong to Phase 11.

### Locked decisions (48), and D-49

D-01 to D-48 map to their companions in the [locked UI decisions table](06-VALIDATION.md#locked-ui-decisions). All of those companions passed. Each case checks its recorded state, input receipts and draw state.

Whether each decision reads correctly on screen is part of the pending creator judgment. The agent findings in Run 3 name concrete presentation issues for that review:

- the stash pager overlaps its buttons;
- the spectator panel clips "Previous teammate";
- the bow-seed survivor is drawn as a plain rectangle;
- the transfer and cleanup captures are byte-identical.

D-49 is applied as recorded in [06-CONTEXT](06-CONTEXT.md).

### Asset handoffs (18)

All 18 `phase06.inspection` cases passed in Run 3, within their 2660 s budget:

- `heldout.H14`, `H16`, `H17`, `H18`;
- six `UIH.CHARACTER-PREVIEW` states;
- eight `UIH.UI-COLLECTIONS` states.

Their qualitative judgments are pending.

## Pending human judgments

These receive no credit until the creator records them against Run 3's images:

- P1–P4 for `asset-pipeline.rendered.hub-navigation`;
- the solo and host-plus-guest image judgments against 06-UI-SPEC;
- the 18 handoff checkpoint judgments.

[06-RENDERED-EVIDENCE](06-RENDERED-EVIDENCE.md#agent-image-inspection-findings-not-judgments) lists the image identities and the agent's observations.

## Open items carried forward

- **Hosted Linux basic failed on `aa5682b`** because of the intermittent `RunGroups_LegacyAdapters_ReportNumericTiming` test (above). The orchestrator owns it.
- **Phase 11 (D-49):** four-player rendered LAN, lobby admission and both timing proofs. The cause of the burst delivery is unresolved (Run 2b `2ce08000`, Run 2c `dfc8ed01`).
- **D-46 and the deferred Phase 4 recipe cases**, as in the table above.
- **06-25 review notes.** These carry over unchanged ([06-25-SUMMARY](06-25-SUMMARY.md#open-items)):
  - N1: the guarded-host extent check and the 120 Foundation permits;
  - N4: the scroll-bar band;
  - RR3-04: work-area slot check;
  - the rounds 4–5 and round 6 review notes.
- **Rendered environment.** A third-party performance overlay draws into the inspection and hub captures on the development PC. The overlay is not part of the game.
- **Disk.** The `asset-pipeline.headless` margin is about 1.36× (6620.579 s against 150 minutes). `BuildFixture` leaks about 55 MB per `.local/temp/build-*` folder.

## Separate procedures

These keep their own owners and are not part of this phase's local run:

- actual mixed-OS physical LAN;
- supported-display coverage;
- reference-hardware 1920×1080 stress;
- real-duration endurance and release procedures;
- Phase 11 certification under TEST-12: full hosted rendered and LAN runs, coverage, evidence reuse, the remaining Phase 4 rendered cases and the renewal of the Phase 4 review gates.

Later gameplay keeps its owners: Phases 7–10 and Phase 12 filtering (INV-14, E074).

## How to reproduce

1. Prepare the pinned tools as described in [setup](../../../docs/workflow/setup.md). Write `.local/temp/phase06-review.json` with the tested revision's full Git ID, `reviewedSource`, the reviewer and `"status": "clean"`. The runner requires a clean tree whose HEAD equals `revision`.
2. Run `node src/godot-game/tools/game-tests/check.cjs --pr` and `node src/godot-game/tools/game-tests/edge-check.cjs 6`. Expect 4 of 4, and then `"expected": 132` with 132 resolved methods and no E074.
3. On the development Windows desktop at 1280×720, keep nothing else in the foreground. Then run `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 6 --review .local/temp/phase06-review.json`. The run takes about 4 h 45 min and needs at least 15 GB free on the checkout drive. Delete idle `.local/temp/build-*` folders while it runs.
4. Expect 155 passed and the 9 specifically blocked rows above. Replay one case with `--case <id> --review FILE`. Replay the failed and blocked cases of a report with `--failed <summary.json> --review FILE`.
5. The [shared test procedure](../../../docs/workflow/shared-game-tests.md) describes the P1–P4 review and each step.
