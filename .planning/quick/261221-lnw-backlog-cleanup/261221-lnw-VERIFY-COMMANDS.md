# 261221-lnw final verification commands

Run once, after plan 05, in the separate verifier step. Work in the worktree
`D:/GitWorktrees/KingdomZombies/kz-261221-lnw-backlog-cleanup` and run every command from its root. The session shell
guard refuses compound commands that contain "git", so run each git command on its own. Shell state does not persist
between calls, so every command that needs Godot carries the `KZ_GODOT=...` prefix itself.

`KZ_GODOT` value (shared root, Godot 4.7.2 .NET):
`D:/Work/Games/KingdomZombies/.local/tools/godot/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64.exe`.
Without it, the tool tests that start the engine fail with `GODOT_MISSING`; that is an environment error, not a code
error.

## 0. Base, tree state and free space

1. `git merge-base HEAD origin/dev` prints `BASE`. It is `65b98bd8dbb7b625d5180eca5a517f91e2e31bf3` unless the branch
   was rebased; use the printed id wherever `BASE` appears below.
2. `git status --short` lists only orchestrator files (`.planning/STATE.md`, files under
   `.planning/quick/261221-lnw-backlog-cleanup/`).
3. `git ls-files "src/*hase0[67]*" "src/*Phase1[.]*" "src/*phase5-hub*" "docs/*hase0[67]*"` prints nothing.
4. Free space, required before the heavy steps 4-7 ([workspace cleanup](../../../docs/workflow/cleanup.md)):
   `node src/godot-game/tools/workspace-cleanup.cjs` (dry run; prints free space). The checkout drive needs at least
   20 GiB and the user profile drive at least 10 GiB. During this task delete only with `--path` (for example
   `node src/godot-game/tools/workspace-cleanup.cjs --apply --path .local/temp/261221-lnw`); free space elsewhere only
   by the rules of the cleanup page. Repeat the dry run before step 7.

## 1. Strict build

`KZ_GODOT=<exe> node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` passes.

## 2. Rebind gates

1. History: `node src/godot-game/tools/verification/rebind-gates.cjs --base BASE history`.
   Expected: `FAIL history: 1 record(s) differ from base: changed .planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-RENDERED.md; deleted none`.
   That one record is the creator-directed closure line (999.17 item 7). Any other changed or deleted record is a
   failure.
2. Lists, tool tests, build, assets and docs:
   `KZ_GODOT=<exe> node src/godot-game/tools/verification/rebind-gates.cjs --base BASE lists tests build assets docs`
   prints `PASS` for every gate (`lists` keeps the per-runner case counts of the base: gameplay 15, lan 31, asset 54).
3. Phase-identifier residue (run on its own; a `--keep` path would otherwise also count as a history record):

   ```sh
   node src/godot-game/tools/verification/rebind-gates.cjs --base BASE --scope src,docs,specs,AGENTS.md,README.md,.github,.planning/ROADMAP.md,.planning/REQUIREMENTS.md,.planning/PROJECT.md --keep docs/architecture/repository-layout.md,docs/workflow/platform-proof.md --allow .planning/REQUIREMENTS.md=3 --pattern '(?i:phase0[67])(?![0-9]|_E[0-9]{3}|-review)|Phase1\.Tests|proofs/Phase1|\bPhase1\.(cs|tscn)\b|class Phase1\b|PHASE[0-9]+_|KZ_PHASE|phase11Variant|phase11\.certification|phase4-handoff|phase4-fixture-catalog|phase5-hub|Phase4Capture|Phase4 Windows|Phase[34]ReviewedSourceRoot|phase4-runtime|temporary-pre-phase5|deferredToPhase5|kingdomzombies-phase1|name: phase1\b|[pP]hase[234]Scenarios' residue
   ```

   Expected: `PASS residue 3 allowed line(s) in 1 file(s)` (the REQUIREMENTS completion citations of rows 464, 465 and
   469, decision D4). At base the same command matches 4821 lines in 261 files.
4. New machine paths outside planning files. The `newhost` gate also counts the planning files the orchestrator
   commits (they name the Godot and worktree folders), so check the code and documentation part with a scoped script.
   Write `.local/temp/261221-lnw/newhost-scope.cjs` with this content and run
   `node .local/temp/261221-lnw/newhost-scope.cjs BASE`; it must print `outside .planning/: 0` and exit 0.

   ```js
   'use strict';
   const path = require('node:path');
   const root = path.resolve(__dirname, '../../..');
   const gates = require(path.join(root, 'src/godot-game/tools/verification/rebind-gates.cjs'));
   const facts = gates.GATES.newhost.collect({root, base: process.argv[2]});
   const old = new Set(facts.baseTexts);
   const added = facts.headLines.filter(line => !old.has(line.text));
   const outside = added.filter(line => !line.at.startsWith('.planning/'));
   console.log('new machine-path lines: ' + added.length + ', outside .planning/: ' + outside.length);
   for (const line of outside) console.log(line.at);
   process.exitCode = outside.length ? 1 : 0;
   ```

## 3. Fast node tests and static checks

1. `node --test src/godot-game/tests/scenarios/survivors-drivers.test.cjs src/godot-game/tests/scenarios/camp-drivers.test.cjs`
   passes (528 tests at base; the `tests` gate does not cover these, its glob is `tools/**/*.test.cjs`).
2. `node src/godot-game/tools/game-tests/edge-check.cjs 06` and `node src/godot-game/tools/game-tests/edge-check.cjs 07`
   exit 0 (decision D1: edge-test method prefixes unchanged).
3. `node src/godot-game/tools/verification/asset-bindings.cjs --check` prints `PASS asset-bindings valid=180`.
4. `node src/godot-game/tools/game-tests/check.cjs --list`, `node src/godot-game/tools/lan-checks/check.cjs --list`,
   `node src/godot-game/tools/gameplay-checks/check.cjs --list` and `node src/godot-game/tools/asset-pipeline/check.cjs --list`
   exit 0 (325 shared cases).
5. Static pair check of the variables that only rendered or packaged runs read:
   `git grep -n -E "KZ_(PROOF|SOLO|LAN|ATTEST|FIXTURE|PACKAGE|PROFILE|CAPTURE|INPUT)_?[A-Z_]*" -- src`.
   Every name must appear on a setting side (Node or GDScript) and a reading side (C#, GDScript or PowerShell text).
   `survivors.packaged` (`KZ_PACKAGE_VARIANT`, `PACKAGED_*` markers, `assembly-observation`, the export probe
   `gameplay-portable-probe.gd`) needs export templates and a package build, so it is checked statically only; report
   this gap.

## 4. Verification runner

1. `KZ_GODOT=<exe> node src/godot-game/tools/verification/check.cjs --all` passes every group (`rules`, `engine`,
   `runner`, `pins`, `docs`, `state`). It proves `KZ_PROOF_*`, the renamed proof scene, the `ENGINE_PROOF_*` markers and
   the fixture-only options (`runner.selection`).
2. `KZ_GODOT=<exe> node src/godot-game/tools/verification/bootstrap.cjs --probe engine` passes (marker parsing with
   computed lengths). If the engine reports a missing script class, delete the worktree's
   `src/godot-game/game/.godot/` with `node src/godot-game/tools/workspace-cleanup.cjs --apply --path src/godot-game/game/.godot`
   and rerun.

## 5. Shared runner, without game windows

1. `KZ_GODOT=<exe> node src/godot-game/tools/game-tests/check.cjs --pr` passes.
2. `KZ_GODOT=<exe> node src/godot-game/tools/game-tests/check.cjs --tier 2` passes. It proves `KZ_LAN_*`,
   `KZ_FIXTURE_OWNER`, the `survivors-*` request actions, the `survivors` observation field, the renamed headless
   drivers, `asset-pipeline.export.profile-boundaries` (preset name and recomputed hash) and
   `asset-pipeline.text.support-catalog` / `support-native` (`asset-fixture-catalog`).

## 6. Old reports

Reports written before the rename hold the old case IDs: `--failed <old report>` and an old `--review` selection stop
with an unknown case ID. Do not reuse them; mention this in the pull request.

## 7. One focused rendered run (game windows)

Only the cases that read rendered-only variables: `KZ_SOLO_*` and `KZ_SOLO_FAIL_ENTRY_ONCE`, `KZ_PROFILE_ROOT` in a solo
window, the capture variables with `KzWindowCapture`, and the physical-input variables, plus one renamed rendered solo
driver.

1. Repeat the free-space dry run of step 0.4.
2. Write the review file `.local/temp/261221-lnw/review.json` with `revision` set to the full id printed by
   `git rev-parse HEAD`, `reviewer` set to the reviewing agent, and `status` set to `clean` (per
   [shared game tests](../../../docs/workflow/shared-game-tests.md#phase-end-procedure)).
3. Run:

   ```sh
   KZ_GODOT=<exe> node src/godot-game/tools/game-tests/check.cjs --case gameplay-checks.rendered.menu,survivors.solo.world,asset-pipeline.UIH.UI-FORMS-CONTROLS.overflow,asset-pipeline.rendered.hub-navigation --review .local/temp/261221-lnw/review.json
   ```

   What each case proves:
   - `gameplay-checks.rendered.menu`: `KZ_SOLO_NONCE`, `KZ_SOLO_OUTPUT`, `KZ_SOLO_FAIL_ENTRY_ONCE`, `KZ_PROFILE_ROOT`.
   - `survivors.solo.world`: the renamed rendered solo driver, `KZ_LAN_*` in a rendered window and the `survivors`
     observation field.
   - `asset-pipeline.UIH.UI-FORMS-CONTROLS.overflow` (group `camp.inspection`): the renamed camp inspection driver,
     `KzWindowCapture` with `KZ_CAPTURE_*`, and `PHYSICAL_INPUT` with `KZ_INPUT_*`.
   - `asset-pipeline.rendered.hub-navigation`: the `--hub-smoke` path to `asset-pipeline/hub-smoke.cjs`. A tier-3
     asset-pipeline selection runs the whole hub smoke (run group `asset-pipeline.G1-hub`, 76 cases), so this step takes
     longer than the others.
4. All four selected cases pass. Record the report path in the verification result.

## 8. Cleanup

Before finishing, follow [workspace cleanup](../../../docs/workflow/cleanup.md): delete this task's outputs with
`--path` (for example `.local/temp/261221-lnw`, `.local/runs/game-tests` runs that are no longer needed), and keep the
reports the verification result cites until the pull request is merged.
