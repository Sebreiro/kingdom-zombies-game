---
phase: 06-survivors-inventory-and-combat
plan: "15"
subsystem: testing
tags: [godot, csharp, rendered, lan, phase-end, verification, d-49]
status: complete

requires:
  - phase: 06-25
    provides: "A passing focused repair set (Run 2d) and a clean review record bound to aa5682b"
provides:
  - "The phase's fresh full selected-set run (Run 3, 31e62718) on the reviewed revision aa5682b: 155 of 164 passed, 0 blocked, and the 9 failures are rows specifically blocked before the run"
  - "06-VERIFICATION reconciling 29 source IDs, 41 AC, 132 edges, 48 decisions, P01/P02 and 18 handoffs, with local and hosted Windows/Linux outcomes kept separate"
  - "Agent image findings by exact image; the creator's P1-P4 and image judgments left pending"
  - "Draft PR #16 description with outcomes, open items, Phase 11-owned rows and How to reproduce"
affects: [06-verification, 11]

actuals:
  tokens: 15172   # chars/4 over git diff aa5682b..c2e8880 (60,688 chars); this summary commit adds about 3,000 more
  tasks: 2
  commits: 1      # git rev-list --count aa5682b..c2e8880; the summary commit is one more
plan_head_before: aa5682ba2f5da8c4738ec1ca3c05d9b82d5cbf04
plan_head_after: c2e8880adcb98be5471b2614a33db9f6a964c8bf

tech-stack:
  added: []
  patterns:
    - "No commit is made between writing the review record and the end of the rendered run, because codeReview() binds the clean tree's HEAD to the record"
    - "Rows the orchestrator scopes out before a run (D-46, the deferred Phase 4 recipe cases, the D-49 Phase 11 rows) are recorded as specifically blocked or owned, never as passes"
    - "During long runs a background sweeper deletes idle .local/temp/build-* folders, because BuildFixture leaks about 55 MB per build"

key-files:
  created:
    - .planning/phases/06-survivors-inventory-and-combat/06-15-SUMMARY.md
  modified:
    - .planning/phases/06-survivors-inventory-and-combat/06-RENDERED-EVIDENCE.md
    - .planning/phases/06-survivors-inventory-and-combat/06-VERIFICATION.md
    - .planning/STATE.md
    - .planning/ROADMAP.md

key-decisions:
  - "Run 3 (31e62718) on aa5682b is the phase's final selected-set run: 155 passed, and the 9 failures are exactly asset-pipeline.runner.prelaunch-source (D-46) and the eight deferred Phase 4 recipe cases. They are recorded as specifically blocked, no repair followed, and no duplicate launch was made"
  - "The D-49 rows (admission, the two-player timing and the eleven .four-player variants) were omitted as Phase 11-owned, with no Phase 6 credit. No Phase 6 case measures the 250 ms AC-07 limit"
  - "Hosted basic on aa5682b: Windows passed and Linux failed on the intermittent RunGroups_LegacyAdapters_ReportNumericTiming test. It was neither repaired nor rerun (a rerun was denied by the permission system), so it stays open for the orchestrator"

metrics:
  duration: "about 330 min (07:15Z to 12:45Z on 2026-11-29); the run itself took 16988.760 s"
  completed: 2026-11-29
---

# Phase 6 Plan 15: Grouped gameplay verification and phase closeout Summary

**The fresh full phase-end run `31e62718` on the reviewed revision `aa5682b` passed 155 of 164 selected checks and blocked none. The checks that passed include both Critical smoke cases, every solo, host-plus-guest LAN and headless case, the Release package and all 18 asset handoffs. The 9 failures are the D-46 and deferred Phase 4 rows that were scoped out before the run.**

## Performance

- **Run 3:** 2026-11-29T07:19:29.469Z to 12:02:38.229Z (16988.760 s)
- **Plan:** about 07:15Z to 12:45Z
- **Tasks:** 2
- **Files modified:** 5

## Accomplishments

- **Task 1.** Ran the phase-end selection once on the clean reviewed revision, with every `claude.exe` window minimized beforehand. Only owned windows held the foreground during rendered work. Recorded in [06-RENDERED-EVIDENCE Run 3](06-RENDERED-EVIDENCE.md#run-3-fresh-full-selected-set-run-06-15):
  - revision, review record, invocation, selection and omissions;
  - groups, timing and launches;
  - per-case outcomes;
  - image identities (173 decoded 1280×720 captures).
- **Task 1, agent image review.** Inspected the native solo, host-plus-guest, 18 handoff and hub captures against their contracts and recorded concrete findings by image. The creator's judgments stay pending.
- **Task 2.** `edge-check.cjs 6` exits 0 and reports `"expected": 132` with 132 resolved unique `Phase06_E###` methods and no E074. 06-VERIFICATION reconciles:
  - 29 source IDs, 41 AC, 132 edges, 48 decisions, P01/P02 and 18 handoffs;
  - local and hosted Windows/Linux outcomes, kept separate;
  - blocked and owned rows, open items and reproduction.
- **Draft PR #16.** Updated with outcomes, open items, the Phase 11-owned rows and How to reproduce. It is still a draft.

## Task Commits

1. **Tasks 1–2, evidence, verification, STATE and ROADMAP:** `c2e8880` (docs). No commit was possible before the run ended, because the review record binds HEAD.
2. **Plan metadata:** this docs(06-15) summary commit.

## Files Created/Modified

- `06-RENDERED-EVIDENCE.md`: the Run 3 section and the current status lines.
- `06-VERIFICATION.md`: rewritten for Run 3, the acceptance reconciliation and the hosted outcomes.
- `06-15-SUMMARY.md`: this summary.
- `.planning/STATE.md`: 89 of 115 plans; Phase 6 plans complete; phase verification is next.
- `.planning/ROADMAP.md`: Phase 6 at 25 of 25 plans. The phase is not marked complete.

## Decisions Made

See key-decisions above. No source was changed.

## Deviations from Plan

### Creator and orchestrator overrides applied

**1. D-49 groups.** The plan's "host-plus-three-guest production groups" ran as the D-49 groups: a host and one guest for rendered LAN, and walkers in turns. Four-player rendered LAN, lobby admission and both timing proofs are Phase 11-owned and were not run.

**2. Rows specifically blocked before the run.** `asset-pipeline.runner.prelaunch-source` (D-46) and the eight deferred Phase 4 recipe cases failed as expected. They are recorded as blocked, not repaired, and given no credit. The plan's "missing evidence … cannot pass" still holds: none of them is credited.

### Environment handling

**3. Disk.** The run took D: from 15.0 GiB free to 2.2 GiB at its lowest point. A background sweeper deleted idle `.local/temp/build-*` folders (303 deletions). At 10:24Z it lowered its idle threshold from 20 to 6 minutes, after measuring that builds go idle within about 3 minutes.

Below 6 GiB the sweeper ran `06-prune-runs.cjs` as a dry run and then with `--apply`. That deleted only two unnamed reports older than 12 hours (one `asset-pipeline` of 68 MB and one `verification`). Every other report is named by the evidence or referenced by a named report.

**4. Hosted rerun denied.** `gh run rerun 46237048181 --failed` was refused by the permission system. The Linux failure stays recorded as found.

## Issues Encountered

- **Hosted Linux basic failed on `aa5682b`.** The test `runner.test.cjs:289` `RunGroups_LegacyAdapters_ReportNumericTiming` fails intermittently on both operating systems:
  - Linux on `aa5682b`, `['blocked', 'blocked', 'pass', 'pass']`;
  - Windows on `336c854`, `['pass', 'blocked', 'pass', 'pass']`;
  - Linux in run 46207777422.

  It passed locally in Run 3. It was not repaired, because a repair would change reviewed tools source.

## Open Items

These carry to phase verification and the named owners:

- **Hosted Linux basic.** Both jobs must pass on the pushed head. The orchestrator can rerun the job or treat the test as a defect for a repair plan.
- **Pending creator judgments.** P1–P4, the solo and host-plus-guest image judgments, and the 18 handoff judgments. The agent findings include:
  - the stash pager overlap;
  - the spectator "Previous teamm" clipping;
  - the bow-seed survivor drawn as a plain rectangle;
  - byte-identical `draw-life-transfer-20` and `draw-life-cleanup-21`;
  - a third-party performance overlay in the inspection and hub captures;
  - "ù" for "·" in the inspection title;
  - bodies cut at the bottom of the preview at 8× zoom.
- **Phase 11 (D-49).** Four-player rendered LAN, lobby admission and both timing proofs, with the per-peer delivery diagnostics. No Phase 6 case measures the 250 ms AC-07 limit.
- **D-46 and the eight deferred Phase 4 recipe cases**, owned by the D-43/D-46 relocated-tree provenance work and Phase 11 (TEST-12).
- **06-25 open items, unchanged.**
  - N1, the Foundation permit scope.
  - The 120 Foundation presenters.
  - N4, the scroll-bar band.
  - RR3-04, the work-area slot check.
  - The rounds 4–5 and round 6 review notes.
- **Time and disk margins.** The `asset-pipeline.headless` margin is about 1.36× (6620.579 s against 150 minutes). `BuildFixture` leaks about 55 MB per build folder, so a full run needs a sweeper or at least 15 GB free.
- **Requirements.** REQUIREMENTS.md was not changed. The phase verification step marks requirements and the phase complete.

## User Setup Required

None.

## Next Phase Readiness

Phase verification can start from `c2e8880` and this summary commit. The local selected set is complete on the reviewed revision. Two items remain open: the hosted Linux basic job and the creator's qualitative judgments.

## Self-Check: PASSED

- `06-RENDERED-EVIDENCE.md` has "## Run 3" and the line `Fresh phase-end run recorded on aa5682b…`. `06-VERIFICATION.md` and this summary exist.
- Report `.local/runs/game-tests/31e62718-777d-47ea-a8c5-8facc7a2fa6a/summary.json` records revision `aa5682b`, `clean` true, `sourceChanged` false, and 155 pass, 9 fail, 0 blocked of 164.
- `c2e8880` and `aa5682b` are ancestors of HEAD.
- `edge-check.cjs 6` exits 0 with 132 methods.
- `gh pr view 16 --json isDraft` reports `true`.
