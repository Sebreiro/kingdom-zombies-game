---
phase: 07-camp-economy-and-development
plan: "04"
subsystem: game-tests
tags: [d-24, a-05, c-12, handoff, inspection-hub, ui-forms-controls, catalog, scenario-driver, tier-2]
status: complete

requires:
  - phase: 04-asset-production
    provides: "handoff.json owner-7 list, 04-SCENARIOS UIH.UI-FORMS-CONTROLS procedures, settings-errors.json backstop samples"
  - phase: 06-survivors-inventory-and-combat
    provides: "phase06-inspection.cjs hub driver (close, reset, requireColumn), budgetMs pattern, measured UI-COLLECTIONS durations"
provides:
  - "catalog.cjs handoffActivations owner map (6 and 7) replacing the owner-6 boolean in assetRows"
  - "Six required owner-7 rows asset-pipeline.UIH.UI-FORMS-CONTROLS.{empty,loading,error,partial,overflow,long-text} in group/runGroup phase07.inspection (orders 1061-1066)"
  - "phase07-inspection.cjs hub driver: open, close, reset, budgetMs, recipes, formsSample, cases"
  - "phase07-drivers.test.cjs window-free self-tests (7 named tests)"
  - "catalog.test.cjs HandoffActivation_ tests (4)"
affects: [07-27, 07-28, 07-30, 07-31]

actuals:
  tokens: 10600
  tasks: 3
  commits: 4
plan_head_before: 6cda5040af242f63e620b4cd7e87f08ac76ce285
plan_head_after: 101f20d49e389a95d2a8ddb91e999be9800df0c6

tech-stack:
  added: []
  patterns:
    - "Handoff owner activation is data: one handoffActivations entry {group, driver, tags, phaseEnd?, inputs?} per owner"
    - "Hub recipes derive every expected value from the authored fixture sample at recipe time; no fixture edit, no cleanup"

key-files:
  created:
    - src/godot-game/tests/scenarios/phase07-inspection.cjs
    - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  modified:
    - src/godot-game/tools/game-tests/catalog.cjs
    - src/godot-game/tools/game-tests/catalog.test.cjs

key-decisions:
  - "Owner 7 activation has no phaseEnd and no phase07 tag: Phase 7 selects the rows as due; later phases reselect them only through the inspection/asset-rendered impact tags, the driver path or the declared phase06-inspection.cjs input (reversible, one map entry)"
  - "The owner-5/8/9 non-regression test compares each row with its original native run group from required-cases.json, because owner-5 heldout.H29, H30 and H32 were always in asset-pipeline.G2-packaged, not G1-hub"

requirements-completed: []

duration: 25min
completed: 2026-12-01
---

# Phase 7 Plan 04: Owner-7 UI-FORMS-CONTROLS hub activation Summary

**The six Phase 4 UI-FORMS-CONTROLS handoff rows are now required owner-7 scenario rows in `phase07.inspection`. A `handoffActivations` map in `catalog.cjs` produces them. The new `phase07-inspection.cjs` hub driver opens UI-25 or UI-27 with real input, selects the `forms.<state>` sample whose `backstop` matches the row, and checks that sample's authored observations. The six cases have a 740 000 ms budget.**

## Performance

- **Duration:** about 25 min
- **Completed:** 2026-12-01
- **Tasks:** 3 (tracer, two TDD tasks)
- **Files modified:** 4 (2 created, 2 modified)

## Accomplishments

- `assetRows` now reads `handoffActivations.get(originalOwner)`. Owner-6 rows match HEAD field for field (`phaseEnd: true`, no `inputs`). Owner 7 adds `tags ['phase4-handoff','inspection','asset-rendered']` and `inputs ['src/godot-game/tests/scenarios/phase06-inspection.cjs']`.
- Activated rows. Each has owner 7, status `required`, adapter `scenario`, group and runGroup `phase07.inspection`, driver `phase07-inspection.cjs`, tier 3, scenario 04-SCENARIOS, requirement ASSET-04 and role `inspection-hub`:

  | Catalog ID | Order | Hub resource / sample |
  | --- | --- | --- |
  | asset-pipeline.UIH.UI-FORMS-CONTROLS.empty | 1061 | UI-25 / forms.empty |
  | asset-pipeline.UIH.UI-FORMS-CONTROLS.loading | 1062 | UI-25 / forms.loading |
  | asset-pipeline.UIH.UI-FORMS-CONTROLS.error | 1063 | UI-27 / forms.error |
  | asset-pipeline.UIH.UI-FORMS-CONTROLS.partial | 1064 | UI-25 / forms.partial |
  | asset-pipeline.UIH.UI-FORMS-CONTROLS.overflow | 1065 | UI-27 / forms.overflow |
  | asset-pipeline.UIH.UI-FORMS-CONTROLS.long-text | 1066 | UI-25 / forms.long-text |

- Recipes:
  - Common steps for every row:
    - `open-forms-resource`: category UI, type the resource ID, click the first row. Checks the ResourceId and the `ui_library` fields controller `SessionLayouts`, fixture `settings-errors` and id.
    - `show-<suffix>`: the State column option. Checks the view state, Identity, Status and World.
  - Per-state checks:
    - empty: the Empty bindings label, `Binding1` absent, zero diagnostics.
    - loading: the Loading label; Fullscreen and Resolution disabled.
    - error: 7 diagnostics, the composed `Diagnostic0`, Recheck enabled, CopyDetails and Return present.
    - partial: `Binding1..3/Action`, the diagnostic count and `Diagnostic0`.
    - overflow: the diagnostic count, then `scroll-overflowed-form`.
    - long-text: Title, Expanded and `autowrap_mode` 3, then `reach-last-control`.
- Budget, with the reason recorded in a driver comment:
  - Session 60 000 ms, plus 10 000 ms reset per case.
  - Family allowance 85 000 ms, at least 1.4 × 60 054 ms.
  - overflow and long-text 140 000 ms each, at least 1.4 × 98 711 ms.
  - Totals: all six 740 000 ms; error alone 155 000 ms; overflow alone 210 000 ms.
- Selection (measured): Phase 7 phase end with no changes selects all six as `due in this phase`. Phase 8 with no changes selects none.
  - At Phase 8, a change to either driver gives `declared input changed`.
  - `SessionLayouts.cs` or `settings-errors.json` gives `affected by inspection, asset-rendered`.
  - `handoff.json` gives `affected by asset-rendered`.
  - `RunCombat.cs` selects none.

## Task Commits

1. **Task 1 (tracer): owner-7 activation end to end.** Commit `39909a6` (feat). The tracer gate re-ran `<verify>` and it passed: `UI-25 open-forms-resource,show-empty`, and `--list` showed 14 matches.
2. **Task 2: declared state observations.** RED `e5de037` (test; 8 of 33 subtests failed on the missing observations). GREEN `4a4a877` (feat).
3. **Task 3: phase-end, ownership and validation proofs.** Commit `101f20d` (test).

## Gate results (before → after)

| Gate | Baseline | After |
| --- | --- | --- |
| `check.cjs --list \| grep -cF '"phase07.inspection"'` | 0 | 14 |
| `check.cjs --list \| grep -cF 'asset-pipeline.UIH.UI-FORMS-CONTROLS'` | 18 | 18 |
| `grep -c handoffActivations catalog.cjs` | 0 | 2 |
| `grep -cF "originalOwner === 6" catalog.cjs` | 1 | 0 |
| `grep -cF "require('./phase06-inspection.cjs')" phase07-inspection.cjs` | — | 1 |
| `grep -cF "handoff.json')['7']" phase07-inspection.cjs` | — | 1 |
| `grep -c "scroll-overflowed-form\|reach-last-control" phase07-inspection.cjs` | — | 2 |
| `grep -c INSPECTION_FORMS_BACKSTOP phase07-inspection.cjs` | — | 2 |
| `grep -c HandoffActivation_ catalog.test.cjs` | 0 | 4 |
| `node -e` tracer | — | `UI-25 open-forms-resource,show-empty` |
| `git status --porcelain` on phase06-inspection.cjs, phase06-drivers.test.cjs, handoff.json, game/inspection, game/content | empty | empty |

## Test counts

- `node --test catalog.test.cjs`: 21 pass, 0 fail after Task 1 (20 at baseline).
- `node --test phase07-drivers.test.cjs`: 33 subtests in 7 named tests, 33 pass, 0 fail.
- `node --test phase06-drivers.test.cjs`: 147 pass, 0 fail (unchanged).
- `node --test catalog.test.cjs basic.test.cjs`: 27 pass, 0 fail (23 at baseline, plus 4).
- Plan level:
  - `node --test phase07-drivers.test.cjs catalog.test.cjs`: 57 pass, 0 fail.
  - `node --test phase06-drivers.test.cjs basic.test.cjs`: 150 pass, 0 fail.
  - `check.cjs --list`: exit 0.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug in plan assertion] The owner-5 rows are not all in G1-hub**
- **Found during:** Task 3
- **Issue:** The plan asserts that every key-5, key-8 and key-9 handoff row has runGroup `asset-pipeline.G1-hub`. Owner-5 `heldout.H29`, `H30` and `H32` have always been in `asset-pipeline.G2-packaged`; their native run group was never G1-hub. This plan does not change those rows.
- **Fix:** The test now compares each row's runGroup with its original native run group in `required-cases.json`. It pins the three G2-packaged exceptions by name and checks that every other row is in G1-hub. Owner, status (`planned`), adapter and single-row checks are as planned. The activation itself did not change.
- **Files modified:** src/godot-game/tools/game-tests/catalog.test.cjs
- **Commit:** 101f20d

**2. [Minor] Phase 6 helpers copied only where used**
- `phase07-inspection.cjs` copies only the node-path constants and check builders its recipes use. It leaves out unused character, corpse and slot builders such as `includes`, `sample` defaults and `characterStep`. `choose`, `typeSearch`, `resourceStep` and `restore` are copied unchanged, with their repair comments. `columnOption` and `option` are reproduced locally because Phase 6 does not export them.

**3. [Process] No plan ledger file in the git dir**
- The commit ledger (protocol 0c) would be written to `D:/Work/Games/KingdomZombies/.git/worktrees/...`, and the brief forbids touching the main checkout. The base `6cda504` was therefore recorded here, and `commits` was measured with `git rev-list --count 6cda504..HEAD` = 4.

## TDD Gate Compliance

- Task 2: the RED commit `e5de037` came before the GREEN commit `4a4a877`. RED failed for the intended reason: the steps were missing `scroll-overflowed-form` and the per-state checks were absent.
- Task 3: the tests were written against the existing Task 1 activation, as the plan directs. Only the plan-assertion bug above failed, so there is no separate RED commit.

## Known Stubs

None.

## Notes for later plans

- **07-27 / 07-28:** extend `catalog.test.cjs` and `phase07-drivers.test.cjs` rather than replacing them. Keep the four `HandoffActivation_` tests and the seven hub-driver tests intact. 07-27 is still the first `catalog.json` writer, because this plan added no catalog.json entry.
- **07-30:** `ac08-bindings.cjs --check` will report drift for `catalog.cjs`, `catalog.test.cjs` and the two new `phase07-*` files until 07-30 rebinds them.
- **07-31:**
  - Run `phase07.inspection` in the phase end. Record each row's result and decoded image, and reconcile owner 7.
  - Recalibrate every allowance below 1.4 times its first measured Phase 7 duration.
  - Watch whether `LocalScroll` actually overflows at 1280×720, which the overflow and long-text third steps require (positive `scroll_vertical`). No window could confirm it in this plan.
- **Orchestrator:** 07-VALIDATION should name group `phase07.inspection`, not `phase07.forms` (A-16).

## Cleanup

Dry run of `workspace-cleanup.cjs`: this plan created nothing under `.local/runs/` or `.local/temp/`, because the Node tests use `os.tmpdir()` scratch folders and remove them. No `--apply` was needed.

## Self-Check: PASSED

- FOUND: src/godot-game/tests/scenarios/phase07-inspection.cjs
- FOUND: src/godot-game/tests/scenarios/phase07-drivers.test.cjs
- FOUND commits: 39909a6, e5de037, 4a4a877, 101f20d
