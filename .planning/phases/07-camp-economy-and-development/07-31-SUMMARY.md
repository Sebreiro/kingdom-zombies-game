---
phase: 07-camp-economy-and-development
plan: "31"
subsystem: phase-end-verification
status: in progress
tags: [environment, python-pin, powershell, asset-pipeline, bindings, phase-end]
requires: ["07-30"]
provides: [shared-root CPython 3.12.14 and PowerShell 7.6.9 for the asset pipeline, rederived asset and ac-08 bindings, post-review repin delta record]
affects: ["07-31"]
tech-stack:
  added: [python-build-standalone cpython-3.12.14+20260929 install_only, PowerShell 7.6.9 zip]
  patterns: [shared .local/tools resolution through workspace-paths, PATH fallback without PATH changes]
key-files:
  created:
    - src/godot-game/tools/asset-pipeline/prerequisites.test.cjs
  modified:
    - src/godot-game/tools/asset-pipeline/python.json
    - src/godot-game/tools/asset-pipeline/python.cjs
    - src/godot-game/tools/asset-pipeline/cases/audio-feasibility.cjs
    - src/godot-game/tools/asset-pipeline/cases/census.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - docs/workflow/setup.md
    - docs/architecture/repository-layout.md
    - src/godot-game/tools/asset-pipeline/required-cases.json
    - src/godot-game/game/content/packs/delivery.json
    - src/godot-game/game/content/pack-index.json
    - src/godot-game/tools/gameplay-checks/required-cases.json
    - src/godot-game/tools/verification/required-cases.json
    - .planning/phases/07-camp-economy-and-development/07-REVIEW.md
decisions:
  - "Creator-approved repin (2026-12-02): CPython 3.12.14 is python-build-standalone cpython-3.12.14+20260929 install_only and PowerShell is 7.6.9, both in the shared root's .local/tools; the deleted private runtime is no longer a dependency"
  - "python.cjs and python.json join the asset-source impact; the 07-31 phase-end selection grows from 147 to 196 rows (49 tier-2 asset rows, no game window)"
  - "audio-feasibility current replay becomes revision 3 (new interpreter); revision 2 was the deleted runtime"
plan_head_before: b8255b69b24b7474f5d3d20a3a867ccba988e93e
---

# Phase 7 Plan 31: Phase-end verification Summary

07-31 is in progress. This file records the creator-approved environment repin that ran inside Phase 7 before 07-31 resumes. The rest of 07-31 adds its own sections.

## Environment repin (2026-12-02)

**The asset pipeline now runs the pinned CPython 3.12.14 (python-build-standalone 20260929) and PowerShell 7.6.9 from the shared root's `.local/tools/`; every previously `PYTHON_PIN`-failing case that 07-31 listed passes, and no asset output changed.**

There is no PLAN file: the orchestrator prompt is the plan. Start HEAD `b8255b69b24b7474f5d3d20a3a867ccba988e93e`.

### Commits

| Commit | Subject | Files |
| --- | --- | --- |
| c10c601 | fix(07-31): repin the Phase 4 CPython to the shared python-build-standalone install | python.json, python.cjs, cases/audio-feasibility.cjs |
| 6f65d3b | fix(07-31): run the native-permissions discovery through the shared PowerShell 7 | cases/census.cjs, prerequisites.test.cjs (new) |
| a5915ab | fix(07-31): classify the Python pin and its test in the phase-end impact map | game-tests/catalog.json, catalog.test.cjs |
| c317a81 | docs(07-31): document the shared CPython and PowerShell 7 install | docs/workflow/setup.md, docs/architecture/repository-layout.md |
| d837c60 | chore(07-31): rederive the asset binding cascade after the environment repin | asset required-cases.json, packs/delivery.json, pack-index.json |
| a286cc3 | chore(07-31): rederive the ac-08 bindings after the environment repin | gameplay-checks and verification required-cases.json |
| 6b22e15 | docs(07-31): record the post-review environment repin delta, pending review | 07-REVIEW.md |

### What changed

- `python.json`: `executableSha256` `4796bc18…f9`, `runtimeLibrarySha256` `20f90b7c…a6`; version 3.12.14 and Pillow 13.0.0 kept. `executable` is now the shared-tools-relative `python/3.12.14/python/python.exe`. A `source` block records the build name, URL and archive SHA-256 `28728baf30b65e263f0b25c5a85be8226e7ab0d212fbadd6a8f0f796139fa804`.
- `python.cjs`: `pythonPath(env)` returns `KZ_PHASE4_PYTHON` when set, otherwise `workspace-paths` `locations().tools(...)`. `verifyPython` is unchanged.
- `census.cjs`: `powerShell(env)` returns the shared `.local/tools/pwsh/7.6.9/pwsh.exe` when it is a file, otherwise `pwsh`. The discovery record of the passing run names `D:\Work\Games\KingdomZombies\.local\tools\pwsh\7.6.9\pwsh.exe`.
- `audio-feasibility.cjs`: `CURRENT_REPLAY` revision 3 holds the new interpreter hashes. Without it the case would stop with `AUDIO_REPLAY_EXECUTABLE_PIN`.
- Catalog: `python.cjs` and `python.json` were unclassified, so `--phase-end` would stop with `SELECTION_UNKNOWN_IMPACT`. They join `asset-source`, beside `evidence.cjs`, which records the pin. `prerequisites.test.cjs` is neutral.
- Docs: setup.md has a "Shared Python and PowerShell" section (archives, URLs, SHA-256, manual unpack and `python -m pip install pillow==13.0.0`, verify command). It notes a setup script as a follow-up. The layout table lists both tools. No tracked doc outside `.planning/` named the old runtime path.

### Binding chain (07-30 order)

1. Current replay: `PASS current-replay 57 historical, 24 changed, 40 added; sourceInputsSha256 fa5b49fc…`. No game C# changed, so no write.
2. MTP pin: test project unchanged; `REGISTRY PINS OK spans=ed2b20a198e0 calls=dc43a4cf774f csproj=a1a1131d32b8`. No write.
3. Identity closure: no pinned content input changed; `IDENTITY OK 24 18 4 DOCS true`. No write.
4. Asset cascade (d837c60): `WROTE src/godot-game/tools/asset-pipeline/required-cases.json src/godot-game/game/content/packs/delivery.json src/godot-game/game/content/pack-index.json`, `PASS asset-bindings modules=423 valid=180`.
5. Exemption theory rows: `25 393 no theory difference`. No write.
6. ac-08 (a286cc3): `WROTE ac08-bindings rows=711 callers=6 repositorySha256=a446c6a666b91defa9d956aa06db1c5b8ab1bf4afc28f51b19a8f36c27df968f`. Then `PASS ac08-bindings a286cc311614 rows=711 checked=393 sourceStages=25 callers=6`.

The 07-30 stale-pin gate prints `NO STALE PINS 89`. All three `--check` modes pass at a286cc3.

### Asset proof (no game window)

| Invocation | Case | Result |
| --- | --- | --- |
| game-tests 63f7e23f-66b5-40ef-9dd5-e46f989f6925 | content.census | PASS (asset-pipeline bf19df0c-6bd7-40f3-85fd-84fd5dc45271) |
| same | content.native-permissions | PASS 252/252 (6d75345f-3c8c-4871-af03-134470e7461e) |
| game-tests c4827750-b501-4bff-ab21-55da9755e991 | layouts.identity | PASS (03e36568-14b5-428f-8733-e5d2376fff0e) |
| same | layouts.identity-integrity | PASS (95de7645-3f07-4bb4-87c1-5b48430e8c48) |
| same | layouts.application-icon | PASS (6517b5ba-39d4-415d-a4de-d23239428998) |
| same | appearance.crowds | PASS (0bd5f6dc-2316-4eb6-b997-7dadb4fa6b50) |
| same | export.hub-consumer | PASS (362a7f07-916a-420c-a438-495b7e587819) |
| same | export.portability | PASS (d42116ae-88a6-42e4-b223-049b2de24fbe) |
| same | audio.feasibility (extra) | FAIL `CAPTURED_ROOT_REQUIRED common.bow audio-feasibility extract` (23664410-3d2b-466a-b00d-c98d9f7bf331) |

The audio.feasibility failure is the documented relocated-tree stop (tools README; 05-CONTEXT D-46). It is reached after `replayRuntime` accepted the new interpreter (`runtime-before.json`: revision 3, launcher `4796bc182e85`, library `20f90b7ce0d9`). The PCM reproduction did not run. No pass credit.

Asset outputs: every passing case checks its pinned output hashes, and `git status --porcelain` was empty after both runs. No asset output changed and no asset was regenerated.

### Gates

| Gate | Invocation | Result |
| --- | --- | --- |
| `check.cjs --pr` | 791a0a01-9f77-4d15-8f11-4818bf97e30c at 6b22e15 | PASS 4/4, exit 0 |
| `check.cjs --group phase06.headless` | 9dfc2a58-89f3-45fc-92b3-79879da4b9b0 | PASS 6/6 |
| `check.cjs --group phase07.headless` | db4f748f-87b3-49b5-87bf-2af2b99e11b0 | PASS 15/15 |
| `edge-check.cjs 7` | after the strict build | `"expected": 168`, exit 0 |
| `node --test` prerequisites, catalog, basic, runner, export-guards, shared-files | — | 66 pass, 0 fail |
| `check.cjs --list` | — | exit 0 |
| `verification/check.cjs --group docs` | 5e7158ea-8fb6-4122-8463-d5287d7675d1 | PASS 36/36 |

The first `--pr` (e5b0488c-f5cc-411d-8df9-cd84319c7919) failed 0/4 with `Source changed during execution`, because 07-REVIEW.md was edited while it ran. 6b22e15 committed that edit, and the rerun passed. The two headless groups and edge-check ran on the a286cc3 source with only that `.planning/` edit uncommitted.

### Review scope for the fresh reviewer

Source files changed after `54f1965` that are not 07-30 binding outputs: `docs/architecture/repository-layout.md`, `docs/workflow/setup.md`, `src/godot-game/tools/asset-pipeline/cases/audio-feasibility.cjs`, `src/godot-game/tools/asset-pipeline/cases/census.cjs`, `src/godot-game/tools/asset-pipeline/prerequisites.test.cjs`, `src/godot-game/tools/asset-pipeline/python.cjs`, `src/godot-game/tools/asset-pipeline/python.json`, `src/godot-game/tools/game-tests/catalog.json`, `src/godot-game/tools/game-tests/catalog.test.cjs`. 07-REVIEW.md records the delta as pending review.

### Deviations

1. **[Rule 2] audio-feasibility replay pin.** It was not in the prompt, but the repin would otherwise break this case. Revision 3 replaces the unreachable revision 2.
2. **[Rule 3] catalog classification.** Without it the 07-31 `--phase-end` selection stops with `SELECTION_UNKNOWN_IMPACT`. Consequence for 07-31: 49 more tier-2 asset rows (147 to 196).
3. **[Tooling] commit ledger.** The ledger file was not written, because the git dir is inside the main checkout, which the brief forbids touching. The start HEAD is recorded above instead.
4. **STATE.md and ROADMAP.md** were not advanced, because 07-31 is not complete.

### Hand-offs to the rest of 07-31

- A fresh reviewer reviews the nine files above before `.local/temp/phase07-review.json` is written.
- Known failure: `asset-pipeline.audio.feasibility` `CAPTURED_ROOT_REQUIRED` (relocated-tree limit, not the interpreter).
- Budget for the 49 added asset-source rows in Run 1.

### Cleanup

Export payload (`export`, `portable`, `publish`, `source`, `templates`, `negative-package`) of the two export runs was deleted with `workspace-cleanup.cjs --apply --path`. All reports are kept. The scratch folder `.local/temp/07-31-repin` was deleted.

## Phase-end Task 1 (2026-12-03): Run 1 recorded, repair cycle pending

| Commit | Subject |
| --- | --- |
| 6b392df | docs(07-31): merge the environment repin review and dispose of RP-IN-01 |
| 58d9439 | docs(07-31): declare the Phase 7 phase-end selection and known failures (Run 1 tested revision) |
| 6f8d346 | docs(07-31): record phase-end run 1 |

- Step 0 gates at 6b392df: `SCOPE_OK` (R..HEAD = .planning + 07-30's 19 binding outputs + the 9 reviewed repin files), three binding `--check` PASS, strict build `2743c4b5-c02a-4797-9038-92d132f98e1e` PASS, `edge-check.cjs 7` expected 168.
- Known failures declared: 9 rows (`content.census` not declared, by orchestrator direction, because it passes after the repin). The plan's `KNOWN 10` check therefore prints `KNOWN 9`.
- Run 1: game-tests `40c5afc3-3bf1-4bff-a8e2-737c9cdaf659`, revision 58d9439, 18 590.740 s, 155 pass, 33 fail, 8 blocked of 196; summary.json SHA-256 `3939d982…5c57`. The record (F1–F32) is in 07-RENDERED-EVIDENCE.md.
- Desktop precondition was not met at launch: a user Explorer window covered the game slots. The executor minimized it mid-run (23:36Z); `gameplay-checks.rendered` (9) and `phase07.lan.purchase` had already failed on it.

### Continuation (for the Task 2 executor)

- Worktree `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development`, branch `feature/07-camp-economy-and-development`, draft PR #18.
- Run 1 report: `.local/runs/game-tests/40c5afc3-3bf1-4bff-a8e2-737c9cdaf659/summary.json` (keep it; `--failed` reads it). Logs: `.local/temp/phase07-end/{run-1.log, foreground.log, disk.log, minimize.log}`. The watchers are stopped.
- Task 2 starts at Step 1 (diagnose). Run 1's imported-game payload is not yet deleted.

## Self-Check: PASSED

- FOUND: c10c601, 6f65d3b, a5915ab, c317a81, d837c60, a286cc3, 6b22e15 (ancestors of HEAD)
- FOUND: src/godot-game/tools/asset-pipeline/prerequisites.test.cjs
