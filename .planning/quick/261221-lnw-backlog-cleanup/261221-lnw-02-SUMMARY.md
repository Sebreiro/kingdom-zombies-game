---
phase: quick-261221-lnw
plan: 02
status: complete
subsystem: verification
tags: [rename, backlog-999.1, test-classes, edge-census]
requires:
  - "261221-lnw-01 (namespace KingdomZombies.Verification.Tests)"
provides:
  - "20 Phase 6 test classes renamed Survivors<Name>, 41 Phase 7 classes renamed Camp<Name> (file = class)"
  - "xUnit collection CampSerialGroup"
  - "asset-pipeline filters *SurvivorsAppearanceTests and *SurvivorsBowTests.*; catalog.test.cjs impact path CampSeamTests.cs"
affects: [261221-lnw-03, 261221-lnw-05]
tech-stack:
  added: []
  patterns: []
key-files:
  created: []
  modified:
    - src/godot-game/tests/verification/Survivors*.cs (20 renamed)
    - src/godot-game/tests/verification/Camp*.cs (41 renamed)
    - src/godot-game/tests/verification/FoundationLanInputTests.cs
    - src/godot-game/tools/asset-pipeline/cases/bodies-a.cjs
    - src/godot-game/tools/asset-pipeline/cases/bow-work.cjs
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/tests/scenarios/phase06-drivers.test.cjs
decisions:
  - "Edge-test method prefixes Phase06_E###_/Phase07_E###_ kept (D1); masked during the class pass"
  - "Helper Phase6(mode) became SurvivorsSession(mode); log label PHASE9 zone= became COHERENCE zone=; proof record IDs phase06.publication.* became survivors.publication.*; doc comment phase07.solo.people became camp.solo.people"
metrics:
  duration: "about 20 min wall clock"
  completed: 2026-12-22
actuals:
  tokens: 15000
  tasks: 2
  commits: 2
plan_head_before: 4ccb47ad13af041c2144c72d532adbedf60cc65b
plan_head_after: f5c6c164b673865c38b7a3977e0f769817f1665f
---

# Phase quick-261221-lnw Plan 02: Phase 6 and Phase 7 test classes renamed to Survivors and Camp

The 61 phase-numbered test classes now carry purpose names (`Phase06<X>` to `Survivors<X>`, `Phase07Camp<X>` and
`Phase07<X>` to `Camp<X>`). Every reference followed: 3,751 replacements in 66 files. The edge-test method names are
unchanged, the strict build passes and discovery still lists 523 cases.

## Commits

| Task | Commit | Description |
|------|--------|-------------|
| 1 | a6287c33 | 61 renames plus reference edits (66 files; one-shot script, then three lines rewrapped) |
| 2 | f5c6c164 | rewrap fixes that the strict build reported (2 files) |

## Gate results

- `git ls-files "src/godot-game/tests/verification/Phase0*"`: no output (pass; 61 at base).
- `git grep -n -P "Phase0[67][A-Za-z]*(Tests|SerialGroup)\b|\bPhase6\(|PHASE9 |phase06\.publication|CampCamp" -- src docs`:
  no output (pass; 66 files at base).
- `git grep -c -P "\bPhase0[67]_E[0-9]{3}_" -- src/godot-game/tests/verification`: 44 files. The counts add up to
  132 `Phase06_E###` and 161 `Phase07_E###` methods, the same as research M4.
- `basic.strict-build`: the first run FAILED with 2 errors (SCR0009 in `CampClearingTests.cs:124`, SCR0007 in
  `CampConvergenceTests.cs:386`), both caused by my Task 1 rewraps. After the fix it PASSED 1/1.
- `node src/godot-game/tools/verification/check.cjs --list`: exit 0, no DISCOVERY_* diagnostic. **523 cases**:
  control 4, docs 40, engine 13, pins 25, rules 365, runner 32, state 44. This equals plan 01.
- `node src/godot-game/tools/game-tests/edge-check.cjs 06`: exit 0, 132 of 132 resolved edges have a test
  (`expected: 132`, for example E004 to E006 in `SurvivorsWorldTests`).
- `node src/godot-game/tools/game-tests/edge-check.cjs 07`: **exit 1, `EDGE_TEST_MISSING E005, E006, E007, E008, E009,
  E010, E011`. This failure was already there before this task** (see Deferred Issues). The other 161 of 168 resolved
  edges are found, including every edge test that this plan renamed.
- `node --check` on the four changed `.cjs` files: all pass.

## Line rewraps

- `CampClearingTests.cs:123`: the `actor:` argument of `RunCampActions.Eligibilities` moved to its own line at the
  16-space continuation.
- `CampConvergenceTests.cs:385`: `FoundationSession host` moved to the second parameter line, and
  `long elapsed = 0, int day = 0` moved to a third line.
- `CampRoleChangeTests.cs:254`: `.Where(...)` moved to its own line.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] My first rewraps broke two analyzer rules**
- **Found during:** Task 2 (strict build)
- **Issue:** The Task 1 rewrap of `CampConvergenceTests.cs` left a 133-character second line (SCR0007), and the
  rewrap of `CampClearingTests.cs` indented the wrapped argument by 24 spaces instead of 16 (SCR0009).
- **Fix:** Split the parameter list over three lines and used the 16-space continuation.
- **Files modified:** `CampConvergenceTests.cs`, `CampClearingTests.cs`
- **Commit:** f5c6c164

Neither change was a plan scope change. As the plan expected, the build-fix commit exists because the build changed
files.

## Deferred Issues

- **`edge-check.cjs 07` reports `EDGE_TEST_MISSING E005` to `E011`, and this predates the task.** The phase 7 SPEC
  marks E005 to E011 (R02: inclusive wall border, empty-wall refuge and live fallback) as `resolved`. Their methods
  were in `Phase07WorldTests.cs`, which commit `7639e7d7` (quick task 261208-1vt, PR #25) deleted. No
  `Phase07_E005_` to `Phase07_E011_` method exists at the task base `65b98bd8`, so the census already failed there.
  The plan's must-have "edge-check.cjs 06 and 07 still find a test for every resolved edge" therefore holds for 06
  but cannot hold for 07 without new tests or a SPEC disposition change. Both fall outside this rename. I logged the
  issue in `deferred-items.md` in this folder. `261221-lnw-VERIFY-COMMANDS.md` section 3 step 2 will report it too.

## Known Stubs

None.

## Notes for plan 03

- The test class names are final: `SurvivorsMeleeTests`, `CampSeamTests`, `CampSerialGroup` and so on. Plan 03 can
  refer to them directly.
- These names are still old and belong to plan 03: the test names `Phase07Catalog_*` and
  `HandoffActivation_Owner7_RunsSixExactHubRowsInPhase07Inspection` in `catalog.test.cjs`; the `Phase06Rendered_*`
  tests in `phase06-drivers.test.cjs`; the case IDs; and the driver file names (`tests/scenarios/phase06-*.cjs`,
  `phase07-*.cjs`).
- The doc comment in `CampInteractionTests.cs` now names the case `camp.solo.people`. The catalog case
  `phase07.solo.people` must get that same ID in plan 03.
- `SurvivorsPublicationTests.cs` now records the proof IDs `survivors.publication.*`. No consumer reads them.
- `.local/runs` and `.local/temp` in the worktree are empty, including the one-shot script, and the build servers are
  shut down.

## Self-Check: PASSED

- FOUND: src/godot-game/tests/verification/CampSerialGroup.cs (class CampSerialGroup)
- FOUND: src/godot-game/tests/verification/SurvivorsMeleeTests.cs (class SurvivorsMeleeTests)
- FOUND: src/godot-game/tests/verification/CampSeamTests.cs (class CampSeamTests)
- FOUND: commit a6287c33
- FOUND: commit f5c6c164
