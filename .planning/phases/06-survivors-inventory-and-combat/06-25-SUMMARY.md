---
phase: 06-survivors-inventory-and-combat
plan: "25"
subsystem: testing
tags: [godot, csharp, rendered, lan, focused-repair, gap-closure, d-49]
status: complete

requires:
  - phase: 06-24
    provides: "Final bindings, the 71-case no-window gate and a clean independent review of the repaired source"
provides:
  - "A passing complete focused repair attempt (Run 2d) on one reviewed revision 336c8549b1beb8a26e67c6e2e487a010b5a054bd: --failed 7f2e0db8 (55 of 55) and --case fc33997b (1 of 1, P1-P4 pending review)"
  - "Six repair rounds with independent reviews, recorded as Run 2 to Run 2d in 06-RENDERED-EVIDENCE.md and in 06-REVIEW.md"
  - "D-49 and its addendum: rendered LAN on the development PC runs a host and one guest; four-player rendered LAN, lobby admission and both timing proofs are planned Phase 11 cases"
affects: [06-15, 11]

actuals:
  tokens: 431168  # chars/4 over git diff 987e120..336c854 (1,724,672 chars, mostly hash and binding rederivations)
  tasks: 2
  commits: 87     # git rev-list --count 987e120..336c854; the completion docs commit is one more
plan_head_before: 987e12029ea68964cc048e912ab70f5538b11ebe
plan_head_after: 336c8549b1beb8a26e67c6e2e487a010b5a054bd

tech-stack:
  added: []
  patterns:
    - "Every focused attempt is a --failed report against run 1 plus a --case report for the newly affected rendered cases, both on one clean reviewed revision; the review record binds codeReview() to HEAD, so no commit is made until both invocations finish"
    - "Newly affected cases come from the read-only catalog select() in phase-end mode against two bases, keeping only tier-3 'declared input changed' or 'affected by' rows outside the run-1 set; every exclusion is named"
    - "Before each rendered invocation every claude.exe main window is minimized (ShowWindow 6, IsIconic checked) and a read-only watcher logs every foreground change"
    - "A planned case is excluded from the focused set only when the shared catalog marks it planned, owned after Phase 6, with a D-49 rationale; the verify scripts print the excluded ids"

key-files:
  created:
    - .planning/phases/06-survivors-inventory-and-combat/06-25-SUMMARY.md
  modified:
    - .planning/phases/06-survivors-inventory-and-combat/06-RENDERED-EVIDENCE.md
    - .planning/phases/06-survivors-inventory-and-combat/06-REVIEW.md
    - .planning/phases/06-survivors-inventory-and-combat/06-CONTEXT.md
    - .planning/phases/06-survivors-inventory-and-combat/06-25-PLAN.md
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.Input.cs
    - src/godot-game/game/foundation/FoundationInventoryInteraction.cs
    - src/godot-game/game/foundation/FoundationDiagnostics.cs
    - src/godot-game/game/foundation/FoundationDrawObserver.cs
    - src/godot-game/game/inspection/IdentityKit.cs
    - src/godot-game/game/inspection/InspectionShell.cs
    - src/godot-game/tests/scenarios/phase06-*.cjs
    - src/godot-game/tools/game-tests/catalog.cjs
    - src/godot-game/tools/game-tests/scenario-group.cjs
    - src/godot-game/tools/lan-checks/required-cases.json
    - src/godot-game/tools/lan-checks/rendered.cjs
    - src/godot-game/tools/lan-checks/network.cjs
    - src/godot-game/tools/lan-checks/windows-input.ps1
    - src/godot-game/tools/gameplay-checks/rendered.cjs
    - src/godot-game/tools/asset-pipeline/evidence.cjs
    - src/godot-game/tools/asset-pipeline/scenarios.cjs
    - docs/workflow/local-testing.md
    - docs/workflow/lan-foundation-checks.md

key-decisions:
  - "Run 2d is the passing complete focused attempt: --failed 7f2e0db8-69de-47f9-b071-c8a0ec43aac9 and --case fc33997b-9fec-4eae-b2cf-b7464ffee63e on 336c8549b1beb8a26e67c6e2e487a010b5a054bd, zero failed and zero blocked; it is diagnostic and gives no Phase 6 credit, which stays with 06-15"
  - "Under D-49 and its 2026-11-29 addendum, lan-checks.rendered.admission and the two-player lan-checks.rendered.timing are planned for Phase 11, so the focused set is 55 of the 57 run-1 ids plus asset-pipeline.rendered.hub-navigation"
  - "No required Phase 6 rendered case measures the 250 ms limit of 03-SPEC AC-07; a Phase 6 pass must not be read as covering it"

metrics:
  duration: "Run 2d session about 3h10m (04:12Z to 07:20Z on 2026-11-29); the plan spanned 2026-11-27 to 2026-11-29 with six repair rounds"
  completed: 2026-11-29
---

# Phase 6 Plan 25: Focused repair rerun and evidence record Summary

**Run 2d passed the complete focused repair set on the reviewed revision `336c854`: the 55 run-1 ids that D-49 does not plan for Phase 11 (`7f2e0db8`, 55 of 55) plus the newly affected `asset-pipeline.rendered.hub-navigation` (`fc33997b`, 1 of 1, P1–P4 pending), after six repair rounds each with an independent review.**

## Performance

- **Run 2d `--failed`:** 2026-11-29T04:12:52Z to 07:05:02Z (10329.675 s)
- **Run 2d `--case`:** 07:05:54Z to 07:08:40Z (166.026 s)
- **Plan span:** 2026-11-27 (Run 2) to 2026-11-29 (Run 2d)
- **Tasks:** 2
- **Commits:** 87 before this completion commit

## Accomplishments

- Run 2 to Run 2c recorded each focused attempt and its failures without rewriting Run 1. Six repair rounds fixed them, and a fresh independent reviewer reviewed each one in 06-REVIEW.md.
- The creator's D-49 decision and its addendum moved four-player rendered LAN, lobby admission and both timing proofs, with their per-peer diagnostics, to Phase 11. The shared catalog, the standalone LAN runner, the docs and both verify scripts agree on this.
- Run 2d passed: 55 of 55 in `--failed` and 1 of 1 in `--case`, on one clean revision with `sourceChanged` false. Before each invocation every `claude.exe` window was minimized and confirmed iconic. Only owned windows and the desktop held the foreground.
- Both 06-25 verify scripts exit 0. Script 2 prints `focused pass on 336c8549b1beb8a26e67c6e2e487a010b5a054bd ... required 56 planned under D-49 lan-checks.rendered.timing,lan-checks.rendered.admission`. `gh pr view 16 --json isDraft` reports `{"isDraft":true}`.

## Task Commits

The plan's 87 commits are listed in `git log 987e120..336c854`. The main groups:

1. **Task 1, Run 2 record:** `784a0c5`
2. **Task 2, repair rounds and attempts:** Run 2 repairs `a3769d3`..`ea3e2ad`; RR review fixes `ae3c5b0`..`2e7e176`; Run 2a `7eba9ad`; repair round 3 `f8c09f8`..`87fa6cb`; Run 2b `89f2c4f`; repair rounds 4–5 and D-49 `5fc5ebb`..`27d46e9`; Run 2c `a4e4349`; repair round 6 `f68effe`..`336c854`
3. **Run 2d record and plan completion:** this docs(06-25) commit

## Files Created/Modified

- `06-RENDERED-EVIDENCE.md`: Run 2 to Run 2d, the repair round records and the passing line.
- `06-REVIEW.md`: every repair-round review and re-review, and the orchestrator acceptances.
- `06-CONTEXT.md`: D-49 and its 2026-11-29 addendum.
- Foundation, inspection, scenario-driver and runner sources (see key-files), with their binding rederivations.

## Decisions Made

See key-decisions above. D-49 is a creator decision. The addendum applies it to the two-player timing case.

## Deviations from Plan

### Plan amendment

**1. D-49 amendment (2026-11-28, addendum 2026-11-29).** The plan required all 57 run-1 ids. Under D-49, `lan-checks.rendered.admission` and the two-player `lan-checks.rendered.timing` are planned for Phase 11, so the plan now requires the 55 the catalog does not mark planned under D-49. The plan text and both verify scripts were amended in `0410988` and `336c854`.

Otherwise the repair cycle ran as the plan describes: diagnose, batch repair, independent re-review of the delta, rerun.

## Issues Encountered

Run 2 to Run 2c failed. Their failures, causes and repairs are recorded in 06-RENDERED-EVIDENCE.md. Run 2d had none.

## Open Items

These carry to 06-15 and the named later phases. None blocks the focused pass.

- **`asset-pipeline.runner.prelaunch-source` is expected-blocked (D-46).** Its fix-proof control needs the CR-01 commit `ef9e58c`, which exists only on `feature/04-asset-production` (repair round 3 scope decision 1).
- **Eight Phase 4 recipe cases are deferred.** They are `audio.feasibility`, `media.conversion`, `media.scale`, `bodies.b-wide`, `bodies.complete-fit`, `buildings.defense-state`, `export.profile` and `export.layout`. They fail on pre-move paths and missing Phase 4 inputs, and they predate Phase 6. They go to the D-43/D-46 relocated-tree provenance work (scope decision 2).
- **Repair round 3 note N1.** The guarded-host extent check accepts any `foundation/` tuple without a compiled per-host case. `inventoryExpectation` leaves the 120 Foundation permits out of the expected native permission tuples. Confirm this scope before Phase 11 re-enables the completion path.
- **The 120 Foundation presenters** in the engine access policy are guarded only by the `EngineAccessPolicy` analyzer's `RequireThread` requirement. No compiled per-host proof covers them.
- **Repair round 3 note N4.** `visibleSpan`/`requireUnclipped` treat the band under a scroll view's visible horizontal bar as visible, so a click in the bottom few pixels of `Art/LibraryScroll` could hit the bar. This is inferred from the code, not observed.
- **RR3-04 (accepted).** The LAN slot check measures the virtual screen, not the work area. No work-area check (`EnumDisplayMonitors`/`rcWork`) exists yet. It is needed on the first non-development desktop (Phase 10 Linux or another machine).
- **The `asset-pipeline.headless` time margin is about 1.37×.** The full 71 cases ran 6569 s and 6590 s against the 150-minute adapter limit. In Run 2d the three selected cases ran 4106 s.
- **D-49 and its addendum.** Phase 11 owns four-player rendered LAN (the eleven `.four-player` variants), `lan-checks.rendered.admission` and both timing proofs (two-player and four-player) with the per-peer delivery diagnostics. The cause of the burst delivery is still unresolved: guest revisions arrive together after gaps of up to about 534 ms (Run 2b `2ce08000`, Run 2c `dfc8ed01`). The failures are intermittent, and the diagnostics `b4063a15` passed. **No required Phase 6 rendered case measures the 250 ms AC-07 limit.**
- **Repair round 6 review notes.** N1: the D-49 exclusion in both verify scripts follows any catalog row that is planned, owned after Phase 6 and has a D-49 rationale, and it is visible only in the success output. N2: no test covers a deferred reduced case with a four-player variant in G2 or G4, and none exists today. N3: AC-07 is not measured in Phase 6, as stated above.
- **Other residue:**
  - **Rounds 4–5 review notes.** N2: `lostGuests` accepts guest1 or guest2 for either form. N3: `walkTurn` checks the other actors for stillness only at the ends of the walk window. N4: the two-role `conflicts` gives the host the winning withdrawal, and the exact race stays with the headless companion.
  - **Run 2 repair review notes.** N1: the R2-7 widening covers the whole inspection list. N4: `draw.crosshair` proves visibility only.
  - **Pending judgments.** The P1–P4 hub captures of `fc33997b`, the solo and four-role image judgments and the 18 handoff judgments stay pending and receive no credit.
  - **Cleanup.** The `.local/runs` artifacts of every attempt are kept, and 06-15 owns their cleanup.

## User Setup Required

None.

## Next Phase Readiness

06-15 can start its fresh full selected-set run from `336c854`. That needs a fresh review record bound to its HEAD and enough free disk space: Run 2d's `--failed` took D: from 16.4 GiB to 3.9 GiB free. Deleting `.local/temp/build-*` gave back 8.7 GiB, and 12.5 GiB was free at the end. A full selected-set run needs more space, so 06-15 should prune old `.local/runs` reports first.

## Self-Check: PASSED

- `06-25-SUMMARY.md` and `06-RENDERED-EVIDENCE.md` (with "## Run 2d" and the passing line) exist.
- Reports `.local/runs/game-tests/7f2e0db8-69de-47f9-b071-c8a0ec43aac9/summary.json` (status `pass`, 55 of 55) and `fc33997b-9fec-4eae-b2cf-b7464ffee63e/summary.json` (1 of 1 passed, `needs_review`) exist on revision `336c8549b1beb8a26e67c6e2e487a010b5a054bd`.
- `plan_head_before` `987e120` and `plan_head_after` `336c854` are ancestors of HEAD.
- Verify scripts 1 and 2 exit 0, and PR #16 is a draft.
