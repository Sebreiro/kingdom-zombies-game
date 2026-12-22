---
phase: quick-261221-lnw
plan: 04
subsystem: asset-pipeline
status: complete
tags: [rename, backlog-999.1, export-preset, asset-bindings, workspace-tools]
requires: ["261221-lnw-03"]
provides:
  - "Export preset Windows inspection with recomputed presetBeforeFeatureSha256"
  - "Fixture catalog id asset-fixture-catalog in the register and every reader"
  - "Hub smoke tool asset-pipeline/hub-smoke.cjs with --hub-smoke"
  - "KzWindowCapture, KZ_CAPTURE_*, PHYSICAL_INPUT, KZ_INPUT_*, KZ_PYTHON, KZ_VM_ACCELERATOR/KZ_VM_CPU, KZ_LOCAL_LINUX_READY"
  - "MSBuild targets _AssetReviewedSourceRoot/PinAssetReviewedSourceRoot and _LanReviewedSourceRoot/PinLanReviewedSourceRoot"
  - "Export probe gameplay-portable-probe.gd; solo policy development-os-local-testing; required-cases key deferred"
  - "Regenerated asset binding cascade (delivery.json guide and fixture catalog copies, pack-index.json)"
affects: ["261221-lnw-05"]
tech-stack:
  added: []
  patterns: ["one-shot ignored Node replacement script with exact expected counts per replacement"]
key-files:
  created:
    - src/godot-game/tools/asset-pipeline/hub-smoke.cjs (renamed from the old hub tool)
  modified:
    - src/godot-game/game/export_presets.cfg
    - src/godot-game/production/assets/export-profile.json
    - src/godot-game/production/assets/export-toolchain.json
    - src/godot-game/game/content/packs/delivery.json
    - src/godot-game/game/content/pack-index.json
    - src/godot-game/tools/asset-pipeline/cases/export-profile.cjs
    - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
    - src/godot-game/tools/asset-pipeline/required-cases.json
    - src/godot-game/tools/asset-pipeline/scenarios.cjs
    - src/godot-game/tools/asset-pipeline/check.cjs
    - src/godot-game/tools/asset-pipeline/export.cjs
    - src/godot-game/tools/asset-pipeline/python.cjs
    - src/godot-game/tools/asset-pipeline/python.json
    - src/godot-game/tools/asset-pipeline/prerequisites.test.cjs
    - src/godot-game/tools/asset-pipeline/reviewed-source.targets
    - src/godot-game/tools/lan-checks/reviewed-source.targets
    - src/godot-game/tools/game-tests/suites.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/gameplay-checks/check.cjs
    - src/godot-game/tools/gameplay-checks/evidence.cjs
    - src/godot-game/tools/gameplay-checks/required-cases.json
    - src/godot-game/tools/verification/linux-vm/start-vm.cjs
    - src/godot-game/tests/scenarios/camp-drivers.test.cjs
    - src/godot-game/game/inspection/data/DataTextSupport.cs
    - docs/content/windows-inspection.md
    - docs/workflow/setup.md
decisions:
  - "Export probe autoload named gameplay-portable-probe.gd so it stays distinct from the survivors packaged driver's portable-probe.gd"
  - "The python.json purpose text and the asset reviewed-source.targets comment now say asset instead of a phase number"
metrics:
  duration: 9min
  completed: 2026-12-22
estimate:
  tokens: 100000
  tasks: 3
actuals:
  tokens: 30000
  tasks: 3
  commits: 3
plan_head_before: 2ec1dcb317988b28f3d5304ea1a40a2cfcb0a244
plan_head_after: b46607cd
---

# Phase quick-261221-lnw Plan 04: Asset pipeline, export and workspace leftovers renamed by purpose Summary

The export preset is now `Windows inspection`, and its pinned pre-feature hash was recomputed from the new bytes. The fixture catalog is now `asset-fixture-catalog`. The hub smoke tool is `hub-smoke.cjs`, started with `--hub-smoke`. The capture, input, Python, MSBuild-target, export-probe, solo-report and Linux VM names are purpose names under `KZ_`. The asset binding cascade was regenerated in its own commit, and `asset-bindings.cjs --check` passes.

## Commits

| Task | Commit | Description |
| ---- | ------ | ----------- |
| 1 | 2ca44c35 | Export preset and fixture catalog id renamed (10 files); preset hash recomputed in `export-profile.cjs` and `export-profile.json` |
| 2 | b48b2d53 | Hub smoke `git mv` and flag; capture/input/Python/targets/probe/solo policy/VM names; unused `family` field removed (17 files) |
| 3 | b46607cd | Cascade: `delivery.json` (fixture catalog copy, two guide copies) and `pack-index.json` only |

## Preset Hash

- Method verified in `cases/export-profile.cjs:54-57,89-90`: UTF-8 decode of the raw preset bytes, replace `custom_features="asset_inspection"` with `custom_features=""`, then sha256 (`check.cjs` `hash`). This is the same function as the plan's one-liner.
- Old: `7fe9294d4a160582af981a9ec00167f8bf8bb407b6e86ce8b4bbde226bed3b00`
- New: `d1f8e700c04f393a07f2f8ae51cfa1216fad924abbdaa03b9be53c07d889b8d2` (`ordinaryProjectSha256` unchanged)

## Gate Results

- Task 1 hash gate: `PRESET_HASH_OK d1f8e700…b8d2`, exit 0. Pass.
- Task 1 grep: only `src/godot-game/game/content/packs/delivery.json:279` (guide copy, regenerated in task 3). Pass.
- Task 2 grep: only `docs/workflow/platform-proof.md:156`. Pass.
- `node --test prerequisites.test.cjs start-vm.test.cjs`: 8/8 pass.
- `node --test survivors-drivers.test.cjs camp-drivers.test.cjs`: 528/528 pass.
- `node --test game-tests/catalog.test.cjs` (extra; `catalog.json` changed): 43/43 pass.
- `asset-pipeline/check.cjs --list`: exit 0.
- `node --check` on every changed `.cjs` file and `JSON.parse` on the three changed JSON files: all clean.
- `asset-bindings.cjs --write`: `WROTE src/godot-game/game/content/packs/delivery.json src/godot-game/game/content/pack-index.json`, then `PASS asset-bindings valid=180`.
- `asset-bindings.cjs --check` after the cascade commit: `PASS asset-bindings valid=180`. Pass.
- Task 3 grep (`Phase4 Windows|phase4-fixture-catalog|proofs/Phase1`): no output. Pass.
- Strict build (`basic.strict-build`): PASS 1/1 after task 1, after task 2 and after task 3.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Naming completeness] Two phase-numbered prose fragments in edited lines**
- **Found during:** Task 2
- **Issue:** The `python.json` purpose string (edited for `KZ_PYTHON`) said "the Phase 4 media, archive and pixel scripts". The asset `reviewed-source.targets` comment said "Phase 4 proof builds".
- **Fix:** Both now say "asset" ("the asset media…", "Asset proof builds…"). Neither file is hash-bound.
- **Commit:** b48b2d53

**Notes (not deviations):**
- `text-data.cjs` held the catalog id on four lines (318, 348, 350, 357), not three. All four were renamed in the JavaScript, the embedded C# and the GDScript.
- `asset-bindings.cjs --write` left `asset-pipeline/required-cases.json` unchanged. Its own fixture catalog was already current, so the cascade commit holds two files.

## Notes for Plan 05

- Remaining phase-number hits outside the keep lists: `lan-checks/catalog.cjs:19-20` (`selection.selected.phase2`, `selection.omitted.phase2/phase3`), `tests/verification/AssetPipelinePaths.cs:82` (`tools/phase2` legacy map) and `tools/repository-layout.test.cjs:58` (legacy folder list). The last two are legacy-path recognition and are probably kept. The first was outside this plan's scope; check it against the research M-tables.
- Old-to-new rows for the plan 05 table in `docs/architecture/repository-layout.md`: preset `Phase4 Windows inspection` → `Windows inspection`; `phase4-fixture-catalog` → `asset-fixture-catalog`; `phase5-hub.cjs`/`--phase5-hub-smoke` → `hub-smoke.cjs`/`--hub-smoke`; `Phase4Capture` → `KzWindowCapture`; `KZ_PHASE4_{PID,WINDOW,PNG,DRAW_TOKEN}` → `KZ_CAPTURE_*`; `PHASE5_PHYSICAL_INPUT` → `PHYSICAL_INPUT`; `KZ_PHASE5_INPUT_*` → `KZ_INPUT_*`; `KZ_PHASE4_PYTHON` → `KZ_PYTHON`; `_Phase4/_Phase3ReviewedSourceRoot` → `_Asset/_LanReviewedSourceRoot` (and the `Pin*` targets); `phase06-portable-probe.gd` → `gameplay-portable-probe.gd`; `creator-authorized-temporary-pre-phase5` → `development-os-local-testing`; `deferredToPhase5` → `deferred`; `PHASE1_VM_ACCELERATOR/CPU` → `KZ_VM_ACCELERATOR/CPU`; VM user `phase1` → `proof`; `PHASE1_LOCAL_LINUX_READY` → `KZ_LOCAL_LINUX_READY`; instance id → `kingdomzombies-proof-20261221`.
- Known pre-existing failure, not touched: `edge-check.cjs` 07 EDGE_TEST_MISSING E005–E011.
- Cleanup: this plan's game-tests and verification run folders, its temp build folders and its two one-shot scripts were deleted. Earlier plans' `.local/temp` and `.local/runs/verification` entries (before 01:00) were left for task-end cleanup. `dotnet build-server shutdown` was run.
- STATE.md and ROADMAP.md were not edited (quick-task state belongs to the orchestrator).

## Known Stubs

None.

## Self-Check: PASSED

- `src/godot-game/tools/asset-pipeline/hub-smoke.cjs` exists; `phase5-hub.cjs` is no longer tracked.
- Commits 2ca44c35, b48b2d53 and b46607cd are ancestors of HEAD (3 commits since 2ec1dcb3).
