# Phase 7 rendered and phase-end evidence

This record holds the Phase 7 phase-end runs on the development Windows desktop, with every game window at 1280×720 and no VM. It is append-only. Each run is recorded as it happened, and the failure history is never rewritten. Later repair rounds, focused attempts and the final selected-set run are appended below the earlier ones.

## Current status

**Not accepted. No run yet.** The selection and the known pre-existing failures below are declared before Run 1. No case is credited as a Phase 7 pass until the final selected-set run is recorded and accepted.

## Pre-run declarations

Declared at HEAD `6b392df6cb5abf398b4aa3ad0afd8b4446780c2e` (the Step 0 repin review merge), before any game window opened. The commit that adds this section is the Run 1 tested revision.

Step 0 gates, all at `6b392df`:

| Gate | Result |
| --- | --- |
| `git status --porcelain=v1 --untracked-files=all` | empty; branch `feature/07-camp-economy-and-development` |
| `git fetch origin dev` | `origin/dev` `c012a6c61a92c899384c9d49ddd3c6c96fdfa445`, merge base with HEAD `c012a6c61a92c899384c9d49ddd3c6c96fdfa445` |
| 07-REVIEW.md front matter | `status: clean`, `revision` (R) `54f1965b345c7294a1fa82719c0ae8f235fadfa9`, `base_revision` `c012a6c61a92c899384c9d49ddd3c6c96fdfa445`, `reviewer` "gsd-code-reviewer subagents (claude-opus-5-5), fresh per lane and round, spawned by the orchestrator" |
| Scope `git diff --name-only R..HEAD` (without `.planning/`) | 28 paths. 19 are 07-30's binding outputs, covered by the 07-REVIEW.md "Binding-delta check of 07-30 (C1–C6)". 9 are the repin source files, covered by the 07-REVIEW.md "Post-review environment repin" review (lane R, gsd-code-reviewer, claude-opus-5-5, reviewed `ed3f395`, `issues_found` with one P3, RP-IN-01 Deferred (follow-up), accepted risk). The repin binding outputs (5) are inside the 07-30 set. No non-planning path changed between `547dd37` and `b8255b6`, or after `ed3f395`. Result `SCOPE_OK`, no unauthorised path. The plan's literal 9-file binding list is narrower than 07-30's delivered 19 files and does not name the repin; the repin entry is recorded as the authorising review, by orchestrator direction |
| `current-replay.cjs --check` | `PASS current-replay 57 historical, 24 changed, 40 added; sourceInputsSha256 fa5b49fc8f4f4b544eb3ab5836d252b704afe6489f2cde1f3fbcc2a6bc1302b2` |
| `asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| `ac08-bindings.cjs --check` | `PASS ac08-bindings 6b392df6cb5a rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=a446c6a666b91defa9d956aa06db1c5b8ab1bf4afc28f51b19a8f36c27df968f` |
| `check.cjs --list` | exit 0 |
| `check.cjs --case basic.strict-build` | invocation `2743c4b5-c02a-4797-9038-92d132f98e1e`, `PASS 1/1 objective checks` |
| `edge-check.cjs 7` | `"expected": 168`, exit 0, no `EDGE_` message |

Hand-offs applied (07-29 and 07-30 SUMMARY files):
- 07-29: strict-build-only fixes and their rendered rows: K-19 and 1C1-IN-01 (`phase07.solo.people`, `phase07.solo.sales`, `phase07.solo.sites`), the 1C1-WR-01 work pose (`phase07.solo.main`, `phase07.solo.repairs`), D-30 and D-29 (`phase07.solo.window` and the spectator rows, including `phase07.headless.lan.spectator`). All are selected. 07-29 reports that no fix changes Phase 6 behavior, so no Phase 6 row is selected for that reason; every `phase06.solo` and `phase06.lan` row is selected anyway (below).
- 07-30: the binding-delta check (C1–C6) is in 07-REVIEW.md. Its `content.census` `PYTHON_PIN` hand-off is superseded by the creator-approved environment repin (07-31-SUMMARY.md "Environment repin"): `content.census` passed after the repin (game-tests `63f7e23f-66b5-40ef-9dd5-e46f989f6925`), so it is not declared (orchestrator direction, 2026-12-03).
- Repin: `asset-pipeline.audio.feasibility` still stops at `CAPTURED_ROOT_REQUIRED`, the relocated-tree limit, after the new interpreter is accepted. It is one of the nine rows below.

### Known pre-existing failures

| Case | Failure signature | Owner and basis |
| --- | --- | --- |
| `asset-pipeline.runner.prelaunch-source` | `unrelated-passing-case` | Expected-blocked under Phase 5 D-46. Its fix-proof control needs CR-01 `ef9e58c`, which exists only on `feature/04-asset-production`. Owner: Phase 11 (TEST-12) |
| `asset-pipeline.audio.feasibility` | `CAPTURED_ROOT_REQUIRED` | Deferred Phase 4 recipe case (Phase 6 repair round 3 scope decision 2; D-43/D-46 relocated-tree provenance work). Owner: Phase 11. Reconfirmed after the repin (asset-pipeline `23664410-3d2b-466a-b00d-c98d9f7bf331`) |
| `asset-pipeline.media.conversion` | `CAPTURED_ROOT_REQUIRED` | Deferred Phase 4 recipe case, as above. Owner: Phase 11 |
| `asset-pipeline.media.scale` | `CHILD_FAILED` | Deferred Phase 4 recipe case, as above. Owner: Phase 11 |
| `asset-pipeline.bodies.b-wide` | `CHILD_FAILED` | Deferred Phase 4 recipe case, as above. Owner: Phase 11 |
| `asset-pipeline.bodies.complete-fit` | `CHILD_FAILED` | Deferred Phase 4 recipe case, as above. Owner: Phase 11 |
| `asset-pipeline.buildings.defense-state` | `CHILD_FAILED` | Deferred Phase 4 recipe case, as above. Owner: Phase 11 |
| `asset-pipeline.export.profile` | `RESOURCE_MISSING` | Deferred Phase 4 recipe case, as above. Owner: Phase 11 |
| `asset-pipeline.export.layout` | `EXPORT_SOURCE_CASE` | Deferred Phase 4 recipe case, as above. Owner: Phase 11 |

The eight rows after the first are the deferred Phase 4 recipe cases of Phase 6 repair round 3 scope decision 2. Phase 6 recorded their original results in its Run 3 (06-RENDERED-EVIDENCE.md).

A declared row is tolerated only when it is selected and fails with its signature. A declared row that passes is recorded as a pass. None of these rows receives Phase 7 credit. No row is added to this list once Run 1 starts.

`asset-pipeline.content.census` is not declared. The plan listed it with `PYTHON_PIN` (07-03); the repin removed that environment failure and the case passed, so any failure of it in this run is a repair-cycle failure.

### Expected selection

Dry phase-end selection at `6b392df` (the plan's acceptance command, against `origin/dev`):

```text
196 {"phase baseline":53,"due in this phase":17,"declared input changed":29,"affected by foundation, solo-proof":6,"Critical smoke":2,"affected by foundation, solo-rendered":8,"affected by foundation, lan, lan-proof":20,"affected by foundation, lan, lan-rendered":9,"affected by asset-source":46,"affected by asset-source, asset-live-support":5,"affected by inspection, asset-rendered":1}
155 {"Phase 11 owns the pending procedure":37,"Phase 10 owns the pending procedure":8,"Phase 5 owns the pending procedure":25,"Phase 9 owns the pending procedure":44,"Phase 8 owns the pending procedure":25,"Phase 6 owns the pending procedure":4,"Phase 7 owns the pending procedure":12}
owner7 32 true
```

No `SELECTION_UNKNOWN_IMPACT`. The comparison has 270 changed paths against base `c012a6c`. By tier: 31 tier-1, 101 tier-2 and 64 tier-3 rows. The repin's `asset-source` impact grew the selection from 147 to 196 rows; the 49 added rows are tier-2 asset rows with no game window.

Selected rows by run group:

| Run group | Rows | Notes |
| --- | ---: | --- |
| `basic.pr` | 4 | `basic.strict-build`, `basic.repository`, `basic.pure`, `basic.headless` |
| `phase07.headless` | 12 | required owner 7, phase baseline |
| `phase07.headless.lan` | 3 | required owner 7, phase baseline, two peers (D-27) |
| `phase07.solo` | 8 | `window`, `people`, `sales`, `sites`, `repairs`, `main`, `night`, `danger` |
| `phase07.lan` | 3 | `purchase`, `sales`, `sites`, host and one guest (D-49, D-27) |
| `phase07.inspection` | 6 | `asset-pipeline.UIH.UI-FORMS-CONTROLS.{empty, loading, error, partial, overflow, long-text}`, due in this phase (D-24) |
| `phase06.solo` | 6 | `world`, `movement`, `inventory`, `stash`, `combat`, `life` |
| `phase06.lan` | 3 | `population`, `conflicts`, `succession`, host and one guest |
| `phase06.headless` | 6 | phase baseline |
| `phase06.packaged` | 1 | phase baseline |
| `phase06.inspection` | 18 | unchanged Phase 6 baseline inspection rows |
| `gameplay-checks.core`, `.runner`, `.rendered` | 4, 3, 9 | `gameplay-checks.rendered.tracer` is Critical smoke |
| `lan-checks.G0` and six headless network and runner groups | 14 + 6 | |
| `lan-checks.G2`, `G3`, `G4` | 4, 5, 1 | `lan-checks.rendered.walkers` (G3) is Critical smoke |
| `asset-pipeline.G0*` (14 groups) | 71 | includes all nine declared rows and `content.census` |
| `asset-pipeline.G1-hub` | 1 | `asset-pipeline.rendered.hub-navigation` (P1–P4 pending review) |
| `verification.rules`, `graph`, `engine`, `runner`, `pins`, `register`, `docs`, `state` | 8 | each `declared input changed` |

Declared rows selected: all nine. Selected rule-suite groups: all eight `verification.*` groups. Every rendered row that 07-29 names for a strict-build-only fix is selected, so no uncertain impact remains.

### Planned omissions

The runner omits 155 rows with no credit.
- The twelve Phase 7-owned release rows, carried by Phase 10 release acceptance (D-20): `A-06`, `A-10`, `A-11`, `A-12`, `A-13`, `A-15`, `A-18`, `A-19`, `A-20`, `A-21`, `A-25`, `A-29`.
- D-49 rows: `lan-checks.rendered.admission`, the two-player `lan-checks.rendered.timing`, and every `.four-player` variant: `phase06.lan.{population, conflicts, succession}.four-player`, `lan-checks.rendered.{browser, moving-join, walkers, timing, focus, guest-lifecycle, host-end, host-loss}.four-player` (Phase 11), and `phase07.lan.{purchase, sales, sites}.four-player`. The catalog gives the three Phase 7 variants owner 10 (07-29 D-27), not owner 11 as the plan expected.
- Other owners' pending procedures: Phase 11 37, Phase 10 8 (the three Phase 7 four-player variants and five others), Phase 9 44, Phase 8 25, Phase 6 4, Phase 5 25.

### Expected cost

Phase 6 Run 3 measured costs (06-RENDERED-EVIDENCE.md): 16 988.760 s for 164 checks; `asset-pipeline.headless` 6 620.579 s against a 150-minute limit (1.36×); `verification.rules` 4 153 s, `verification.engine` 937 s, `verification.graph` 872 s; `phase06.inspection` 1 808.782 s; `gameplay-checks.headless` 1 032.707 s.

Phase 7 driver budgets over the selected ids (`budgetMs`; the subprocess limit adds 5 minutes):

| Driver | Selected | `budgetMs` | Limit |
| --- | ---: | ---: | ---: |
| `phase07-solo.cjs` | 8 | 2 860 000 ms (47.7 min, under the 55-minute 07-28 cap) | 52.7 min |
| `phase07-lan.cjs` | 3 | 1 350 000 ms (22.5 min) | 27.5 min |
| `phase07-inspection.cjs` | 6 | 740 000 ms (12.3 min) | 17.3 min |

Risks:
- The asset rows (71) now run in 14 `asset-pipeline.G0*` groups instead of one group, so the Phase 6 150-minute single-group margin of 1.36× no longer applies to one process. The 71 selected headless asset rows (the hub smoke not counted) equal in number Phase 6 Run 3's 62 passed plus 9 failed asset-pipeline headless rows.
- `R-50.positive` and `rules.exemptions` grew by 288 000 ms each (07-30), within `verification.rules`.
- Expected total: about 6 to 7 hours.

Free space (cleanup dry run): before the Step 1 cleanup, checkout drive 78.2 GiB and user profile drive 11.6 GiB. Seven superseded `imported-game` folders and 61 finished `.local/temp/build-<32 hex>` folders were deleted with `workspace-cleanup.cjs --apply --path`, one entry at a time. After: checkout drive 81.8 GiB, profile drive 11.6 GiB. Both minimums (20 and 10 GiB) are met, and the checkout drive exceeds the 40 GiB target.

### Acceptance rule

The phase-end check passes when every selected row passes, except the declared rows above that fail with their declared signature. Any other failed or blocked row is a failure for the repair cycle, and so is a declared row that fails with another message. A declared row that passes is a pass. P1–P4 and the creator's image judgments are recorded separately and never come from the runner's exit code.
