---
phase: quick-261221-lnw
plan: 03
subsystem: test-automation
status: complete
tags: [rename, backlog-999.1, automation-protocol, scenario-drivers, catalog]
requires: ["261221-lnw-02"]
provides:
  - "Game automation variables KZ_SOLO_*, KZ_LAN_*, KZ_PROFILE_ROOT, KZ_ATTEST_ID, KZ_FIXTURE_OWNER, KZ_PACKAGE_VARIANT"
  - "Packaged probe markers PACKAGED_GAMEPLAY_RESOURCES / PACKAGED_PROBE_FAILED and the assembly-observation folder"
  - "Automation protocol field survivors and actions survivors-action / survivors-workspace / survivors-focused"
  - "Scenario drivers survivors-*.cjs and camp-*.cjs"
  - "Catalog groups/IDs/tags survivors.*, camp.*, nightly.certification, asset-handoff; lan row field fourPlayerVariant"
affects: ["261221-lnw-04", "261221-lnw-05"]
tech-stack:
  added: []
  patterns: ["one-shot ignored Node replacement script with explicit old-to-new table and protected spans"]
key-files:
  created:
    - src/godot-game/tests/scenarios/survivors-drivers.test.cjs (renamed)
    - src/godot-game/tests/scenarios/survivors-headless.cjs (renamed)
    - src/godot-game/tests/scenarios/survivors-inspection.cjs (renamed)
    - src/godot-game/tests/scenarios/survivors-lan.cjs (renamed)
    - src/godot-game/tests/scenarios/survivors-packaged.cjs (renamed)
    - src/godot-game/tests/scenarios/survivors-rendered.cjs (renamed)
    - src/godot-game/tests/scenarios/survivors-solo.cjs (renamed)
    - src/godot-game/tests/scenarios/camp-drivers.test.cjs (renamed)
    - src/godot-game/tests/scenarios/camp-headless-lan.cjs (renamed)
    - src/godot-game/tests/scenarios/camp-headless.cjs (renamed)
    - src/godot-game/tests/scenarios/camp-inspection.cjs (renamed)
    - src/godot-game/tests/scenarios/camp-lan.cjs (renamed)
    - src/godot-game/tests/scenarios/camp-solo.cjs (renamed)
  modified:
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/game/foundation/RootObservation.cs
    - src/godot-game/game/foundation/automation/FoundationAutomation.cs
    - src/godot-game/game/foundation/automation/FoundationDiagnostics.cs
    - src/godot-game/game/foundation/automation/FoundationDrawObserver.cs
    - src/godot-game/game/foundation/automation/FoundationNativeRegression.cs
    - src/godot-game/game/foundation/automation/FoundationObservationScope.cs
    - src/godot-game/game/foundation/session/FoundationCoordinator.cs
    - src/godot-game/game/foundation/session/FoundationFixtureEntry.cs
    - src/godot-game/tools/gameplay-checks/rendered.cjs
    - src/godot-game/tools/lan-checks/network.cjs
    - src/godot-game/tools/lan-checks/required-cases.json
    - src/godot-game/tools/lan-checks/catalog.cjs
    - src/godot-game/tools/lan-checks/scenarios.cjs
    - src/godot-game/tools/lan-checks/selection.test.cjs
    - src/godot-game/tools/asset-pipeline/scenarios.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.cjs
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/tools/game-tests/runner.test.cjs
    - docs/workflow/setup.md
    - docs/workflow/shared-game-tests.md
decisions:
  - "FoundationAutomation.OwnedPhase renamed FixtureOwned to match KZ_FIXTURE_OWNER"
  - "Edge-test method names Phase0x_Ennn, the .local/temp/phase07-review path and .planning/ paths were masked during the survivors/camp pass"
metrics:
  duration: 7min
  completed: 2026-12-22
estimate:
  tokens: 120000
  tasks: 3
actuals:
  tokens: 86000
  tasks: 3
  commits: 3
plan_head_before: f42a2c9acd289622aa919047a3d7d9931fe41dce
plan_head_after: dc0d0cac42398b8a3b13f1e47c5c0e46d127dabc
---

# Phase quick-261221-lnw Plan 03: Automation variables, protocol, drivers and catalog renamed by purpose Summary

The game, the Node and GDScript producers, the 13 scenario drivers and the shared and LAN catalogs now use purpose names (KZ_SOLO_*/KZ_LAN_* variables, survivors/camp protocol, drivers, groups and case IDs, nightly.certification, asset-handoff, fourPlayerVariant). Every producer and consumer changed in the same commit.

## Commits

| Task | Commit | Description |
| ---- | ------ | ----------- |
| 1 | 5b3594bc | Game automation variables, packaged probe markers, assembly-observation folder, FixtureOwned (14 files, 68 replacements) |
| 2 | aebf0310 | 13 drivers renamed by `fs.renameSync`; uniform survivors/camp pass over 22 files (888 replacements, incl. the explicit `survivors/camp inspection` rule) |
| 3 | dc0d0cac | fourPlayerVariant, nightly.certification, asset-handoff, soloScenarios/lanScenarios/assetScenarios, local `nightly`, four test names (8 files, 44 replacements) |

## Gate Results

- Task 1 gate (`PHASE[23]_|KZ_PHASE0?6_|...|OwnedPhase`): no output (git grep exit 1). Pass.
- Task 2 `git ls-files src/godot-game/tests/scenarios/phase0*`: no output. Pass.
- Task 2 `phase0[67]` gate: only `src/godot-game/tools/asset-pipeline/export.cjs` lines 566, 567, 583 (plan 04's portable probe name). Pass.
- Task 3 gate (`phase11Variant|phase11\.certification|phase4-handoff|...`): no output (exit 1). Pass.
- Strict build (`basic.strict-build`): PASS after task 1, after task 2 and at the end (1/1 objective checks).
- `game-tests/check.cjs --list`: exit 0, 325 cases (48 survivors.*/camp.* IDs, no `phase` case ID left); `nightly.certification` present.
- `lan-checks/check.cjs --list`: exit 0.
- `node --test catalog.test.cjs selection.test.cjs`: 45/45 pass.
- `node --test survivors-drivers.test.cjs camp-drivers.test.cjs`: 528/528 pass.
- `node --test runner.test.cjs` (file touched in task 2, extra check): 19/19 pass with `KZ_GODOT` set.
- `node --check` passed on every changed `.cjs` file; no changed C# line exceeds 120 characters.

## Deviations from Plan

None - plan executed exactly as written. One extra verification was added: `runner.test.cjs` was edited in task 2, so its node tests ran too. Without `KZ_GODOT`, two `PreparedProject_*` tests fail because the Godot import can't run (ENOENT on `.godot/imported`). That is an environment issue, not a rename regression. With `KZ_GODOT` set, all 19 pass.

## Notes for Plan 04

- The camp driver test line 2895 still names `phase5-hub` (now reads `the callers in phase5-hub, survivors/camp inspection`). The hub smoke tool path and flag in `catalog.json` impact `inspection` were left for plan 04, along with the `PHASE5_PHYSICAL_INPUT` slice and regexes in `camp-drivers.test.cjs`. `export.cjs:566,567,583` `phase06-portable-probe` was also left.
- Driver paths are now `src/godot-game/tests/scenarios/survivors-*.cjs` / `camp-*.cjs`, so any plan 04 edit must target the new names.
- Plans 04/05 still need to update ROADMAP/REQUIREMENTS case and group IDs (D4) and the renamed-identifiers table.
- Known pre-existing issues untouched: `edge-check.cjs 07` EDGE_TEST_MISSING E005-E011 and the `asset-bindings.cjs --check` delivery guide mismatch.

## Known Stubs

None.

## Self-Check: PASSED

- All 13 renamed driver files exist under `src/godot-game/tests/scenarios/`; no `phase0*` driver is tracked.
- Commits 5b3594bc, aebf0310 and dc0d0cac are ancestors of HEAD (3 commits since f42a2c9a).
