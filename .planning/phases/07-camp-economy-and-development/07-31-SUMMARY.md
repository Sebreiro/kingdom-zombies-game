---
phase: 07-camp-economy-and-development
plan: "31"
subsystem: phase-end-verification
status: complete
tags: [environment, python-pin, powershell, asset-pipeline, bindings, phase-end, rendered-evidence, creator-judgments]
requirements: [WORLD-05, ECON-01, ECON-02, ECON-03, ECON-04, ECON-05, NPC-01, NPC-02, NPC-03, NPC-04, NPC-05, NPC-06, NPC-07, NPC-08, BUILD-01, BUILD-02, BUILD-03, BUILD-04, BUILD-05, BUILD-06, BUILD-07, BUILD-08]
requires: ["07-30"]
provides: [shared-root CPython 3.12.14 and PowerShell 7.6.9 for the asset pipeline, rederived asset and ac-08 bindings, post-review repin delta record]
affects: ["07-31"]
tech-stack:
  added: [python-build-standalone cpython-3.12.14+20260929 install_only, PowerShell 7.6.9 zip]
  patterns: [shared .local/tools resolution through workspace-paths, PATH fallback without PATH changes]
key-files:
  created:
    - src/godot-game/tools/asset-pipeline/prerequisites.test.cjs
    - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
    - src/godot-game/game/inspection/HubResources.cs
    - src/godot-game/tests/verification/HubResourceRetentionTests.cs
    - src/godot-game/tests/verification/RegisterSizeLimitTests.cs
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
    - src/godot-game/tests/scenarios/phase07-solo.cjs
    - src/godot-game/tests/scenarios/phase07-lan.cjs
    - src/godot-game/tests/scenarios/phase07-inspection.cjs
    - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
    - src/godot-game/tests/scenarios/phase06-solo.cjs
    - src/godot-game/tools/asset-pipeline/scenarios.cjs
    - src/godot-game/game/inspection/InspectionRoot.cs
    - src/godot-game/tests/verification/RegisterValidator.cs
    - docs/code/engine-generated-spans.json
decisions:
  - "Creator-approved repin (2026-12-02): CPython 3.12.14 is python-build-standalone cpython-3.12.14+20260929 install_only and PowerShell is 7.6.9, both in the shared root's .local/tools; the deleted private runtime is no longer a dependency"
  - "python.cjs and python.json join the asset-source impact; the 07-31 phase-end selection grows from 147 to 196 rows (49 tier-2 asset rows, no game window)"
  - "audio-feasibility current replay becomes revision 3 (new interpreter); revision 2 was the deleted runtime"
  - "D-36: F38 is a driver artifact; the night case far-steps only while every ordinary survivor rests, then steps at most 1 000 ms"
  - "The game-tests gameplay-checks child limit is derived from its selected cases' own deadlines (repair6R-IN-02)"
  - "Run 13 (4bdc0420-5a3a-4576-9b45-c2c2f13ff3af, revision 8910d73) is the final selected-set run: 187 passed, 9 failed (the declared rows with their signatures), 0 blocked of 196; all 32 required owner-7 rows pass"
  - "Creator judgments (2026-12-06, reply \"All good\"): J1-J5 accepted on Run 13's images (P1-P4, the six UIH checkpoints, the Phase 7 solo and LAN pictures, the changed Phase 6 pictures), with no repair and no deferral"
  - "By orchestrator direction, Task 4's PR readiness steps (local --pr, hosted checks, ready transition) and task-end cleanup wait for phase verification; draft PR #18 stays in draft"
  - "Task 4 (2026-12-07, after phase verification passed): local check.cjs --pr pass 4/4 (dd29ee63-c24a-42a1-8bff-d5544d59e50c) and hosted Basic game checks windows-2025 and ubuntu-24.04 success (run 47745492065) on d2f6a23; PR #18 marked ready for review, not merged; the four f3ff723 (D-45) files differ from Run 13's revision besides .planning/, recorded as a deviation"
metrics:
  started: 2026-12-02T21:18:13Z
  completed: 2026-12-06T17:55:21Z
  duration: about 3 days 21 hours (wall clock, including 13 runs and 30 repair rounds)
  tasks: 4 of 4 (Task 4 Steps 1-6 done; Step 7 task-end cleanup left to the orchestrator)
  files: 81
actuals:
  tokens: 1058718
  tasks: 3
  commits: 163
plan_head_before: b8255b69b24b7474f5d3d20a3a867ccba988e93e
plan_head_after: b5a6e6aa8e0fcb2dda7ad14c04f3e9ac0449ea78
---

# Phase 7 Plan 31: Phase-end verification Summary

**Phase-end selection of 196 rows run 13 times through 30 repair rounds; Run 13 (`4bdc0420-…`, revision 8910d73) passes apart from the nine declared rows, all 32 required owner-7 rows pass, and the creator accepted every judged image item (J1–J5) on 2026-12-06.**

This file starts with the creator-approved environment repin that ran inside Phase 7 before the phase end, then records each Task 1 and Task 2 step in order, the creator judgments (Task 3) and the plan close.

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

## Phase-end Task 2 (2026-12-03): repair round 1, awaiting review and decisions

Creator decision D-32 (2026-12-03) is recorded in 07-CONTEXT.md.

### Diagnosis (Step 1), each proven from Run 1's own artifacts

| Rows | Cause | Class | Fix |
| --- | --- | --- | --- |
| F1–F10 | A user Explorer window covered the game slots (minimized mid-run, 23:36Z); the inspection captures also show an on-screen-display overlay | Environment | None; the desktop is checked and cleared before every rendered run |
| F11–F13 | The privacy scan read a site's public `Health` (UA-13 bars) as a private member | Driver | ae3af2b |
| F14, F15, F17 | Slot labels' rects (for example `Right hand`, 88 × 235) cross the action row though their text does not (D-32) | Driver | ed5a1d3 |
| F16 | The repair shot waited for a cue key `Repair:<site>` that does not exist; a repair is the site's `Work:<site>` bar with the repair label | Driver | ed5a1d3 |
| F18, F19 | Long walks exceeded the fixed 12 s render deadline (DT-03: 3 u/s) | Driver | ed5a1d3 |
| F20 | A tab click plays confirm, then the hover of the tab laid out under the pointer (07-29 1C1-IN-01); the driver allowed one play | Driver | ed5a1d3 |
| F21 | stash-first waited for the choose prompt, which is drawn only while the target list is open; the preselected stash shows as `NearbyTarget` at y 158 | Driver | ae3af2b |
| F22 | `FoundationRoot.ObserveCamp` touched the engine without its own guard | Rule (foundation-native-methods) | b190a33 |
| F23, F28 | A doc comment's bare `(res://)` read as an undeclared resource | Rule (UNDECLARED_RESOURCE) | 4d60e3c |
| F24, F26 | The guest spawns at -4544 in Phase 7, east of the tracer's absolute -7700 line, so movement "passed" before any hold frame | Driver | ae3af2b |
| F25 | `network.idle-poll`: one 315–323 ms gap on the first frame after Host ready (Run 1 and diagnostic run 4b4a559a), all other gaps ≤ 45 ms | Decision | — |
| F27 | `System.Random` in the camp audio sample pick (R-73 allows it only in Core `ReplayRandom`) | Rule (RANDOM_SCOPE) | 26c8995 |
| F29, F30 | Staged and graph children hit the 45 s child limit (fixed by contract for caller stages). Run 1's record missed one more of this class: `verification.state` also had `state.uncontrolled` `CHILD_TIMEOUT` (run 3cf5003c) beside F27 | Decision | — |
| F31 | UI-27 opens on `forms.error`, so choosing it was no transition | Driver | ed5a1d3 |
| F32 | The form's scrollbar is clipped by the Settings Viewport scroll, which the outer library scroll cannot page | Driver | ed5a1d3 |

### Allowances (Step 2)

No change. The only passing Phase 7 rendered or inspection rows in Run 1 are `phase07.solo.sales` (2 984 ms, allowance 180 000) and UI-FORMS-CONTROLS empty, loading and partial (at most 59 357 ms; 1.4 × = 83 100 ≤ the 85 000 family allowance).

### Repair deviations (files outside the task's `<files>`)

FoundationRoot.cs, FoundationCampAudio.cs, FoundationCampAudio.Player.cs, FoundationCampCueState.cs, FoundationDrawObserver.cs, Phase07WorldCueTests.cs, phase06-headless.cjs, phase06-rendered.cjs, phase06-solo.cjs, phase06-drivers.test.cjs, lan-checks/network.cjs.

Two commits each hold more than one cause, because the causes share files and hunk staging is not available: ed5a1d3 (Phase 7 drivers) and ae3af2b (Phase 6 drivers; it also carries the D-32 observer pin in phase06-drivers.test.cjs, so ed5a1d3 alone fails that pin). The spans registry pin (c4e65b0) is its own commit after ac-08 instead of inside the replay commit; ac-08 `--check` passes after it with the same `repositorySha256`.

### Commits

| Commit | Subject | Proof |
| --- | --- | --- |
| 1b37132 | docs(07-31): record creator decision D-32 | — |
| 4d60e3c | fix: cue atlas doc comment (F23, F28) | `runner.integrity` PASS (945a4408) |
| b190a33 | fix: camp observation folded into the guarded ShowWorld (F22) | `core.permissions` 72/72 stages PASS, incl. `foundation-native-methods` (945a4408) |
| 26c8995 | fix: camp sample variety without System.Random (F27) | `state.random-scope` PASS (f63847be); `CueAudio_PresentationDraw_SpreadsWithoutRandom` (Phase07WorldCueTests 22/22) |
| ed5a1d3 | fix: Phase 7 rendered and inspection drivers (F14–F20, F31, F32) | `ActionRow_DrawnExtent_JudgedNotRect` (a control drawn over the row still fails), `UiPlays_HeaderClick_TrueSequenceOnly`, `WalkDeadline_DistanceAtWalkSpeed`, forms recipe tests (phase07-drivers 166/166) |
| ae3af2b | fix: Phase 6 privacy, stash and LAN tracer (F11–F13, F21, F24, F26) | `Privacy_PublicSiteHealth_OnlyMemberExcused`, `Tracer_GuestMovement_JudgedFromHoldStart` (phase06-drivers 162/162); lan-checks `network.tracer`, `runner.tracer` PASS (6e6984a8) |
| 2096e21 | chore: current producer replay | `current-replay --check` PASS |
| 5342ae3 | chore: FoundationRoot identity closure and field reference | Same 13-file set as 07-30 2d4ceb1, numstat 26/26; second documentation run unchanged |
| 49fd73d | chore: asset catalog, delivery and pack-index cascade | `asset-bindings --check` PASS (modules 423, valid 180) |
| 07f7488 | chore: ac-08 bindings | rows 711, callers 6 |
| c4e65b0 | chore: producer stages pinned to the new spans registry | `ac08-bindings --check` PASS (rows 711, checked 393, K 25, repositorySha256 e4af6915dffc) |

### Window-free checks (Step 4) at the repaired source

- `basic.strict-build` PASS (bc7b2ca6). `catalog.test.cjs` 34/34, lan-checks node tests 20/20. `check.cjs --list` exit 0. `edge-check.cjs 7` expected 168.
- `phase07.headless` 15/15 PASS (b57cd237, at 07f7488; the earlier 55776e6f stopped on `Source changed during execution` because commits landed mid-run), `phase07.headless.lan` 3/3 (bf275b18), `phase06.headless` 6/6 (fcc3260a).
- All three binding `--check` modes PASS at c4e65b0.

### Decisions needed (Step 1: product or tooling choices, not chosen here)

- **F25 `network.idle-poll`.** The host's first frame after Host ready takes 315–323 ms (Run 1 and diagnostic 4b4a559a; every later gap ≤ 45 ms; limit 250 ms). Phase 6 passed, so Phase 7's first world projection (camp cues, art and audio) adds a one-time hitch. Options: (A) product: spread or pre-build the first projection so no frame exceeds 250 ms; (B) driver: start the 2 s idle window after the first full world projection, keep 250 ms, and record the first-frame cost as evidence. Recommendation: B, because the check proves idle ENet polling, and a one-time 0.3 s hitch at host start is not idle polling. A-12 forbids declaring it a known failure.
- **F29, F30 (and `state.uncontrolled`).** Not machine load: run directly on an idle machine, `GraphTests.Inspect_BaseLeak_ReportsCompiledBoundary`, `Rule58_PurityViolation_Rejected` and `Build_UndeclaredTransitiveEngineType_ReportsCs0012` pass in 49.4–49.5 s each, over the 45 s child limit; the Phase 7 source growth slowed these compile proofs. Options: (A) per-case `childTimeoutMs` of about 1.5 × measured (75 000) on the timed-out non-staged cases, with the pinned RunnerContractTests list updated, plus a contract decision for the staged children, whose 45 s `childMs` is pinned in `callerPlan`; (B) raise the 45 s default; (C) speed up the proofs. Recommendation: A, because it keeps every other case's limit and sizes each raise from a measurement.

### Desktop

2026-12-03T12:34Z: two Windows Settings windows covered the game slots and were minimized (not closed). The Claude app window is maximized; it is minimized before each rendered run. No rendered run has started in this round.

### Review request (Step 6)

`.local/temp/phase07-review/repair-1/request.json`: round `repair-1`, RUN1_REV 58d9439863dee3390026f88652034377e588a107, repaired source c4e65b0d311277f5814ca80e8735812620da52ec, one lane R of 31 paths (12 hand-written sources and 19 binding outputs), deep depth, gsd-code-reviewer.

## Phase-end Task 2 (2026-12-03): repair round 1 follow-up, awaiting the repair-2 review

Creator decisions D-33 (F25) and D-34 (F29, F30, `state.uncontrolled`) are recorded in 07-CONTEXT.md. The repair-1 lane R review (four P3, repair1R-IN-01 to IN-04) is merged into 07-REVIEW.md with its dispositions. No rendered, focused or phase-end run and no game window in this step.

| Commit | Subject | Proof |
| --- | --- | --- |
| ec8d107 | docs: decisions D-33, D-34 | — |
| 64deefa | fix: idle window from the first full frame (D-33); relative, guarded tracer baselines (IN-02, IN-03, IN-04) | phase06-drivers 164/164 (IdlePoll_WindowFromFirstFullFrame_LaterStallFails, Tracer_HoldStart_BothPeersRelative_MissingActorCoded, the Δ 300/301/−400 rows); lan-checks node tests 20/20 |
| 48b9697 | fix: 75 s child limit for the Run 1 timed-out compile proofs (D-34) | catalog, check.cjs `stagedChildMs`, ac08-bindings `overallMs` from `childMs`; bindings.test.cjs 21/21 |
| ce59b3a | fix: D-32 drawn-extent arithmetic executed in Tier 1 (IN-01) | Phase07WorldCueTests 24/24 (two new) |
| 909757f | fix: staged child-limit proofs in their own RunnerContractTests method (D-34) | `Reconcile_WrongAndEmptySelections_Rejected` (runner.selection, incl. VerifyStagedChildLimits) PASS |
| 0eb10e6 | chore: current producer replay | `current-replay --check` PASS (25 changed; sourceInputsSha256 f03bd65e70d3) |
| 693559b | chore: producer stages pinned to the new spans registry (d35fd2228e23) | — |
| 540ae71 | chore: ac-08 bindings | `ac08-bindings --check` PASS (rows 711, checked 393, K 25, repositorySha256 8b2facd5541d) |

Window-free checks at 540ae71: all three binding `--check` modes PASS; `check.cjs --case basic.strict-build,basic.pure` PASS 2/2 (90be4bc2); phase06-drivers 164/164, phase07-drivers 166/166, lan-checks 20/20, bindings.test 21/21. Verification `--cases runner.selection,R-58.negative,graph.type-base,graph.transitive-compiler,state.uncontrolled,rules.godot-companion-negative` PASS 6/6 (ded7a9d2): the four non-staged compile proofs took 49.6–56.3 s under their 77 s outer limit, and the companion-negative children 0.8–58.4 s under 75 s (four of seven over the old 45 s). Mutations: `<=from+300` to `<` fails Tracer_GuestMovement_JudgedFromHoldStart; starting the idle window at the ready frame fails IdlePoll_WindowFromFirstFullFrame_LaterStallFails.

D-34 scope: `childTimeoutMs` 75 000 on the 20 Run 1 `CHILD_TIMEOUT` cases (seven of `verification.rules`, twelve of `verification.graph`, `state.uncontrolled`); `rules.godot-companion-negative` moves from 60 000 to 75 000 with `callerStages.childMs` 75 000 and `overallMs` 726 000. The staged children of `ac-08.complete` and `rules.godot-companion-negative` run at 75 s (Windows authentication stays 90 s); every other case and staged child keeps 45 s.

Review request: `.local/temp/phase07-review/repair-2/request.json`.

## Phase-end Task 2 (2026-12-03): repair cycle closed, focused attempt Run 2 failed

| Commit | Subject |
| --- | --- |
| 60c8806 | docs(07-31): merge the clean repair-5 review and close the repair cycle |
| 962a2a6 | docs(07-31): record repair round 1 and bind the review front matter to the clean repair-5 revision (Run 2 tested revision) |

- Repair-5 (lane R, claude-opus-5-5) is `clean` on 800bbc2 and accepts repair4R-IN-01. The five repair rounds' lanes cover exactly the 36 non-planning paths of 58d9439..800bbc2.
- 07-REVIEW.md front matter: `revision` 800bbc2 (`previous_revision` 54f1965 kept), `rounds` 10 with `repair_rounds` 5, `repair_range`, 185 reviewed files and `findings_repair_rounds` (P2 1, P3 7, none open).
- `.local/temp/phase07-review.json` was rewritten for 962a2a6 (reviewedSource 800bbc2, a `repairReview` block). `codeReview` printed `clean true true`.
- Run 2 (focused attempt, `--failed` Run 1): `3bce5e8f-5b08-432f-977f-044091bbb512` at 962a2a6, 3 960.029 s, 19 passed and 22 failed of 41; summary.json SHA-256 `2f28d40a…3c66`. All nine declared rows failed with their signatures. Thirteen undeclared failures (F33–F44) are diagnosed in 07-RENDERED-EVIDENCE.md "Run 2".
- Desktop: the maximized Claude window was minimized at 15:22:32Z. No Explorer or Settings window was open. A 3 s minimize guard ran for the whole run and took no action. Only owned windows held the foreground.

### Deviations

1. **[Orchestrator direction] focused attempt scope.** Step 8 also asks for a `--case` run of the 72 newly affected cases. By orchestrator direction the focused attempt reruns only the 41 failed and blocked Run 1 rows; the newly affected rows run in the fresh full selected-set run.
2. **[Plan conflict] 07-REVIEW.md deleted lines.** Step 6 updates the front matter, but Task 2's acceptance requires 0 deleted lines since RUN1_REV. `git diff --numstat 58d9439..HEAD` now reports 3 deleted lines, and all three are front matter values that Step 6 changes: `revision`, `rounds` and `files_reviewed`. The old `revision` is kept as `previous_revision`, and no record line was removed.
3. **Known-failure declarations unchanged.** The orchestrator asked to remove declarations that now pass. None passes: all nine failed with their signature in Run 2. The pre-run table is also append-only ("No row is added to this list once Run 1 starts").

### Continuation (repair round 2)

- Worktree `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development`, branch `feature/07-camp-economy-and-development`, draft PR #18.
- Reports to keep: Run 1 `.local/runs/game-tests/40c5afc3-3bf1-4bff-a8e2-737c9cdaf659/summary.json` (`--failed` reads it) and Run 2 `.local/runs/game-tests/3bce5e8f-5b08-432f-977f-044091bbb512/` (draws in `fd657230-…/solo`, `cce15977-…/{host,guest-1}`, inspection in `c9ab2480-…`). Logs: `.local/temp/phase07-end/{run-2.log, foreground-run-2.log, disk-run-2.log, minimize.log, launch.log}`. Launcher: `.local/temp/phase07-end/launch.sh <label> <guard-minutes> <check.cjs args>`, which clears the desktop, runs the watchers and the guard, then runs the check.
- Next steps: Task 2 Step 1 for F33–F44. Fix the proven driver defects F33, F40 and F42. Prove F34–F39, F41 and F44. Get the creator's decision on F43. Then rebind, request the repair-6 review, run a focused attempt against Run 1's report, and run the fresh full `--phase-end`.

## Phase-end Task 2 (2026-12-03): repair round 2 and the repair-6 follow-up, awaiting the repair-7 review

Creator decisions D-35 (F43) and D-36 (F38: a driver artifact, option B) are in 07-CONTEXT.md. The repair-6 lane R review (one P2, three P3) is merged into 07-REVIEW.md with its dispositions. Causes and fixes per F are in 07-RENDERED-EVIDENCE.md "Repair round 2". No game window, rendered, LAN or phase-end run in this round.

| Commit | Subject | Test |
| --- | --- | --- |
| 58a1d47 | docs: Run 2 and its diagnosis | — |
| fd39a6a | docs: decision D-35 | — |
| cd9749c | fix: 75 s staged child limit for `core.permissions` (D-35, F43) | RunnerContractTests `VerifyStagedChildLimits` |
| 6cd6d3b | fix: F33, F40, F42 | phase07-drivers (StashLayout_DefaultTab…, Clamped_DrawnExtent…, GuestSiteHint_NearestSiteInReach_Named, LanPurchase_GuestWalksToMainBeforeHint) |
| ce3b974 | fix: F34, F35, F36, F37, F39, F41 | phase07-drivers (one test each) |
| e4587e8 | chore: ac08 bindings after D-35 | three `--check` PASS (repair-6 reviewer) |
| efd748b | fix: `repairWalking` judges present workers only; `structureAttack` guard (repair6R-CR-01) | RepairWalking_OpenUnworkedRepair_Only |
| 2a182fb | fix: + and Max disabled at the stock judged and recorded (repair6R-WR-01) | SelectMax_AtStock_NotClicked |
| 4be2aed | docs: decision D-36 | — |
| cb5c409 | fix: night case far-steps only while every survivor rests (D-36, F38) | NightSteps_FarStepWhileSurvivorWalks_Rejected |
| 43c2e81 | fix: derived gameplay-checks child limit (repair6R-IN-02, D-35 note) | ChildLimit_GameplayChecks_CoversSelectedCaseDeadlines |
| e56dfe2 | docs: 07-SCENARIOS rows 2, 3 and 7 (repair6R-IN-01, D-36) | — |

### F38 (D-36)

- Diagnosis: Run 2 frames 7438–7446 and the scratch reproduction (`.local/temp/f38/`, `F38_LongStepOvershoot`, `F38_OutOfRangeIdleHunter`). One 180 s step moves the walking hunter from 32 317 to 98 808, the next to −99 000, where it idles outside its hunting range; 1 s steps keep it between 4 000 and 37 000.
- Driver: `restStepTo` judges `stepAllowed` before each step (a step over 1 000 ms needs every ordinary survivor Idle, at the main building and not walking, else `STEP_BOUNDS`). The night case reaches rest, far-steps to 25 s before nightfall, assigns the hunter (lead 20–25 s or `CAMP_PRECONDITION`), bounds the kill wait at 1 s before nightfall, follows a hunter that left the view and approaches nightfall in steps of at most 1 000 ms.
- Specification gap recorded in 07-RENDERED-EVIDENCE.md (no return rule for an idle specialist outside its work range); not changed.

### Window-free checks at e56dfe2

- `ac08-bindings --check` `PASS … e56dfe2e369d rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4310478091d6…`; `current-replay --check` PASS (f03bd65e70d3); `asset-bindings --check` PASS modules=423 valid=180. No rebinding needed.
- `game-tests/check.cjs --case basic.strict-build,basic.pure` PASS 2/2 (`5250c45c-6de6-4aac-97ac-4452df1e204c`).
- `node --test`: phase07-drivers 216/216, phase06-drivers 164/164, bindings 21/21, game-tests catalog 34/34, runner 19/19, basic 3/3, lan-checks 20/20.
- Affected window-free cases (the phase-end impact of the changed files is the gameplay-checks headless batch): the seven gameplay-checks headless cases (`core.authority`, `core.input`, `core.lifecycle`, `core.permissions`, `runner.integrity`, `runner.processes`, `runner.repeatability`). Attempt `889ea49d-007f-4cdb-bd54-564e900a35e0` at e56dfe2: the child passed 7/7 (`.local/runs/gameplay-checks/win32-x64/15a00471-…`, all 72 `core.permissions` stages at the D-35 75 s child limit, about 19 min), but the parent reported `Source changed during execution` for all seven because this executor edited these .planning documents while it ran; not credited. Clean rerun `7dc1a2da-083e-423a-8ba5-1b8437212aec` at 5ea6d7f (only .planning differs from e56dfe2): PASS 7/7 (child `39aaa14b-2893-473d-904e-2e462aa40f68`, all 72 `core.permissions` stages).

### Deviations

1. **[Rule 2] `structureAttack` guard.** Beyond the reviewer's predicate fix, the guard is judged again on the row the clear-line wait settles on, as the review suggested, so a precondition lapsing during that wait fails instead of firing a late arrow.
2. **[Rule 2] Night row of 07-SCENARIOS.** D-36 changes the row 7 steps, so it is updated with rows 2 and 3.
3. **Repair round 2 commits recorded here.** The executor that made 58a1d47–e4587e8 did not record them in this summary; they are listed above.

### Hand-offs

- F44 (`_h_scroll` in UI-FORMS-CONTROLS overflow and long-text) is not yet diagnosed.
- `warnedOpen` (window case) still far-steps with `stepTo`; it judges no survivor movement, so D-36 does not apply there.
- Next: the repair-7 review of e4587e8..HEAD (request `.local/temp/phase07-review/repair-7/request.json`), then the focused attempt against Run 1's report and the fresh full `--phase-end`.

### Repair-7 review and fixes

- Repair-7 (lane R, e4587e8..ff64c4f) accepts repair6R-CR-01, WR-01, IN-01 and IN-02 and D-36; it raises two P3 infos, both fixed with comments and documentation only: 2917689 (repair7R-IN-01, the hunter's measured 7 s exit and the extrapolated 32 s return), c350a95 (repair7R-IN-02, the `winnerIndexOf` comment).
- Checks at c350a95: the three `--check` modes PASS unchanged (no rebinding); phase07-drivers 216/216, phase06-drivers 164/164, runner 19/19.
- Next: the repair-8 review of ff64c4f..HEAD (request `.local/temp/phase07-review/repair-8/request.json`), then the focused attempt against Run 1's report and the fresh full `--phase-end`.

### Repair-8 review: repair cycle closed

- Repair-8 (lane R, ff64c4f..5c3533a, 3 paths) is `clean` and accepts repair7R-IN-01 and repair7R-IN-02. Merged verbatim into 07-REVIEW.md "07-31 repair round 8 review"; every repair-round finding now reads "Accepted in round".
- 07-REVIEW.md front matter: `revision` 5c3533a, `rounds` 13 (`repair_rounds` 8), `repair_range` 58d9439..5c3533a, 188 reviewed files, `findings_repair_rounds` P2 2, P3 12, open 0.
- Next: the focused rendered attempt against Run 1's report, then the fresh full `--phase-end`.

## Phase-end Task 2 (2026-12-03): focused attempt Run 3 failed, repair round 3 needed

- Run 3 (`--failed` Run 1, through `launch.sh run-3`): `c647c254-2150-42f5-8ec6-c7163e3e050b` at efb3bb8, 3 541.229 s, 24 passed and 17 failed of 41; summary.json SHA-256 `ed397549…7073`. All nine declared rows failed with their signatures (none passed, so no declaration is removed).
- Fixed by repair round 2 and passing now: `phase07.solo.sites`, `repairs`, `night`, `phase07.lan.purchase`, `gameplay-checks.core.permissions`, `UI-FORMS-CONTROLS.error`, plus every Run 2 pass.
- Undeclared failures (diagnosed in 07-RENDERED-EVIDENCE.md "Run 3"), all driver defects, none repaired: F45 `solo.window` (the berries go to container 1, not the new bag), F46 `solo.people` (the controlled roster row at y 1 044, never scrolled into view), F47 `solo.main` (the tab click 48 ms after the order click; the 40 ms confirm cooldown dropped its confirm), F48 `solo.danger` (second `fixture-attack` refused with `Cooldown`), F49 `lan.sales` (`contested` clicks the host without focusing it), F50 `lan.sites` (the guest's drag press lands while its request 7 is pending), F44 UIH `overflow`/`long-text` (horizontal track click from the full rect; not proven: no geometry recorded).
- Desktop: the maximized Claude window was minimized at 20:02:26Z; no other window covered the slots. MSI Afterburner and RTSS draw an OSD into the game frames (user applications, not stopped).
- No source change in this step; the executor stopped for the repair round 3 hand-off (orchestrator direction: any source change goes through a fresh executor and review).

## Phase-end Task 2 (2026-12-03): repair round 3, awaiting the repair-9 review

Repair round 3 repairs the seven Run 3 failures (F44–F50), all in the test drivers; no game, content or binding input changed. Causes, proofs and fix commits per F are in 07-RENDERED-EVIDENCE.md "Repair round 3". No game window, rendered, LAN or phase-end run in this round.

| Commit | Subject | Test (phase07-drivers) |
| --- | --- | --- |
| 7d90c86 | fix: horizontal track click stays in the visible bar and reports its geometry (F44, shared `asset-pipeline/scenarios.cjs`) | ClickPoint_HorizontalTrack_StaysInsideTheVisibleBar |
| a529199 | fix: `contested` focuses each peer before its click (F49) | Contested_EachPeerFocusedBeforeItsClick |
| eba4c1a | fix: solo driver repairs F45, F46, F47, F48, F50 | FillBag_EmptyEquippedBag_GetsTheCarriedItem, SelectRow_RowBelowTheRoster_ScrolledIntoViewFirst, RouteSpaced_HeaderClick_WaitsTheRouteCooldown, AimedAttack_WithinBowInterval_WaitsAndJudgesTheStatus, QuickWithdraw_PendingRequest_NotDeniedAndNotPressed |
| f987037 | docs: 07-SCENARIOS row 1 drags the berries into an empty bag (F45) | — |

- F47 is driver timing, proven from code and Run 3's frame clocks (gap 25–54 ms against the authored 40 ms `ui.action.confirm` cooldown; no player clicks a second, different button that fast), so no decision checkpoint. Header clicks now wait a route cooldown after the newest draw, and the spacing is recorded with the click's plays.
- F50's deeper cause: `quickWithdraw` took the guest's unrelated `workspace` receipt (sequence 6) for a denied withdrawal; it now judges only `quick` receipts, and `dragItem` waits for no pending-request text before pressing.
- F44 stays a strong lead, not proven (the bar rect was never recorded); the error now reports it. The fix changes only a horizontal track that a clip cuts; every other `clickControl` call (phase5-hub, phase06 and phase07 inspection drivers) keeps its point, as the test shows over 1 000+ shapes.

### Checks at f987037

- Three `--check` modes PASS, no rebinding (`ac08-bindings f987037955bd rows=711 checked=393 … repositorySha256=4310478091d6…`, `current-replay … f03bd65e70d3`, `asset-bindings modules=423 valid=180`).
- `check.cjs --case basic.strict-build,basic.pure` PASS 2/2 (`e5ba746f-0669-4cfd-8e35-765919a1e410`).
- Affected window-free groups: `phase07.headless` PASS 15/15 (`c788d0e0-…`), `phase07.headless.lan` PASS 3/3 (`7113d78f-…`), `phase06.headless` PASS 6/6 (`db56a00e-…`); their `imported-game` payloads were deleted with `workspace-cleanup.cjs`.
- `node --test`: phase07-drivers 244/244, phase06-drivers 164/164, asset-pipeline 11/11, bindings and game-tests catalog/runner/basic 77/77, lan-checks 20/20.

### Deviations

1. **[Rule 1] F50 root cause.** Beyond the requested pending wait, `quickWithdraw`'s denial predicate now requires a `quick` receipt; without it the guest would still equip a bag after a slow but successful withdrawal.
2. **[Rule 2] 07-SCENARIOS row 1** names the bag drag (F45).
3. **Existing 07-31 tests updated.** `SelectTab_ActiveTab_NotClickedAgain` and `DragItem_WaitsForPressAndBegunDrag` now expect the cooldown and pending waits before the click and press; their claims are unchanged.
4. **Commit split.** The test file's per-F blocks were staged per commit with `git update-index --cacheinfo`, so 7d90c86 and a529199 each carry only their own test.

### Hand-offs

- Next: the repair-9 review of 5e29d9c..HEAD (request `.local/temp/phase07-review/repair-9/request.json`), then the focused attempt against Run 1's report and the fresh full `--phase-end`.
- A repeat F44 failure now records the bar's rect and visible part, which would prove or refute the lead.

## Phase-end Task 2 (2026-12-03): repair-9 follow-up, awaiting the repair-10 review

The repair-9 review (lane R, `issues_found`: one P2, three P3) is merged into 07-REVIEW.md with dispositions. All four are fixed in the test drivers and the scenario contract; no game, content or binding input changed, and no game window, rendered, LAN or phase-end run was made.

| Commit | Subject | Findings | Test (phase07-drivers) |
| --- | --- | --- | --- |
| 6d6e118 | fix: no Cooldown retry in `aimedAttack`; Tab walk bounded by the draw; placeholder not a pending request | repair9R-WR-01, repair9R-IN-01, repair9R-IN-02 | AimedAttack_WithinBowInterval_WaitsAndJudgesTheStatus, SelectRow_RowBelowTheRoster_ScrolledIntoViewFirst, QuickWithdraw_PendingRequest_NotDeniedAndNotPressed |
| a79605e | docs: contest contract and row 2 Tab walk match the drivers | repair9R-WR-02, repair9R-IN-01 | Contested_EachPeerFocusedBeforeItsClick (unchanged) |

### Deviations

1. **No tick margin (repair9R-WR-01).** RunCombat.cs:135/147 and the whole, never-decreasing Elapsed show that the receipt's Elapsed is not earlier than the acceptance, so the 1 200 ms wait suffices; a Cooldown after it now fails as `CAMP_BOW_COOLDOWN`.
2. **[Rule 1] Run 3 draw 898 reread (repair9R-IN-02).** Its `@Label@646` `Opening inventory…` was the nearby-selector placeholder, which the repair round 3 test had cited as a pending request. The test now cites it as the placeholder. `Opening inventory…` and `Opening stash page…` never reach the workspace feedback label (select and browse are always nearby).
3. **Derived bound (repair9R-IN-01).** The fixed 48 Tab presses became `rosterTabLimit`, the visible interactive controls of the draw, plus a closed-cycle failure; 48 would not cover a roster at the DT-07 `populationCap` of 100.
4. **Uncredited group run.** `--group phase07.headless` 97f17965-… was not credited because a docs edit landed during it (`Source changed during execution`). The rerun on a clean tree is recorded in 07-REVIEW.md "Repair round 10 window-free groups".

### Hand-offs

- Next: the repair-10 review of 5c00451..HEAD (request `.local/temp/phase07-review/repair-10/request.json`), then the focused attempt against Run 1's report and the fresh full `--phase-end`.

## Phase-end Task 2 (2026-12-03): repair-10 follow-up, awaiting the repair-11 review

The repair-10 review (lane R, `issues_found`: one P3) accepted all four repair-9 findings and is merged into 07-REVIEW.md with dispositions. Its one finding is fixed in the solo driver; no game, content or binding input changed, and no game window, rendered, LAN or phase-end run was made.

| Commit | Subject | Findings | Test (phase07-drivers) |
| --- | --- | --- | --- |
| 98d459a | fix: the first aimed request's Cooldown says it was the first | repair10R-IN-01 | AimedAttack_WithinBowInterval_WaitsAndJudgesTheStatus |

- `CAMP_BOW_COOLDOWN` on the session's first aimed request (no earlier acceptance, sent without a wait) now says so; after a wait it still names the accepted Elapsed and the interval. A refusal still fails and is not retried.
- Checks at 98d459a: the three `--check` modes PASS, no rebinding; `node --test` phase07-drivers 251/251, phase06-drivers 164/164, game-tests 56/56, lan-checks 20/20.
- Next: the repair-11 review of f01e304..HEAD (request `.local/temp/phase07-review/repair-11/request.json`), then the focused attempt against Run 1's report and the fresh full `--phase-end`.

## Phase-end Task 2 (2026-12-03): repair-11 clean, repair round 3 closed

The repair-11 review (lane R, `clean`, no finding) accepted repair10R-IN-01 and is merged into 07-REVIEW.md. Every repair-round finding now reads accepted, so the repair cycle of repair round 3 closed clean at the reviewed HEAD d742e0b; the ledger front matter binds `revision` d742e0b (`rounds` 16, `repair_rounds` 11, `files_reviewed` 189, repair-round findings P2 3, P3 16, open 0). No source changed.

- Next: the focused rendered rerun of the rows still failing after Run 3, then the fresh full `--phase-end`.

## Phase-end Task 2 (2026-12-04): Run 4 failed, repair round 4 awaiting the repair-12 review

Run 4 (`7436c5e0-16ec-4da8-97d7-2c1a15f9df23`, `--failed` against Run 3, at 887086f, clean, 326 s) failed with 2 passed, 15 failed of 17: `phase07.solo.window` (F45) and `phase07.solo.danger` (F48) pass; the nine declared rows failed with their declared signatures. Desktop: the clear passes minimized nothing (the Claude window was already minimized; only `TextInputHost` and `Progman` visible); the foreground held only owned Godot windows, the runner's focus window and `Progman` during rendered work. Full record: 07-RENDERED-EVIDENCE.md "Run 4".

| F | Case | Cause (driver, proven) | Fix commit |
| --- | --- | --- | --- |
| F44 | UI-FORMS-CONTROLS overflow, long-text | The Settings Viewport's horizontal bar (y 1 014) lies below the library scroll's visible part (y 584); `reveal` now pages nested scrolls innermost first, judging the inner by its own clips and revealing each bar band through the outer | ed22fbc |
| F51 | `phase07.solo.people` | The roster row's name is a child label, the row's own text is empty (`rosterNamed`) | ed22fbc |
| F52 | `phase07.solo.main` | The upgrades spent the carried money, so the repair was disabled; the disabled `Highest tier reached.` block was counted as a second order (`topUp`, `repairQuote`) | ed22fbc, a0811df |
| F53 | `phase07.lan.sales` | The unsent loser correctly shows `No Meat in the stash.`; the driver waited for the all-food-gone heading (`soldOut`) | ed22fbc, a0811df |
| F54 | `phase07.lan.sites` | The guest's click landed one frame after the host's order removed Build; sent is now read from the peer's draws after the click (`clickOutcome`) | ed22fbc, a0811df |

- Checks at a0811df: three `--check` modes PASS, no rebinding; strict build `9940521c-…` PASS 2/2; `phase07.headless` `e0cc91d0-…` 15/15, `phase07.headless.lan` `a4db0560-…` 3/3, `phase06.headless` `b13d84f7-…` 6/6; `node --test` phase07-drivers 263/263, phase06-drivers 164/164, game-tests 56/56, lan-checks 20/20, asset-pipeline 11/11, bindings 21/21. No game window in this round.
- Executor note: the only edit to the previous executor's staged repairs is a missing space in the scenarios.cjs export list.
- Next: the repair-12 review of 887086f..HEAD (`.local/temp/phase07-review/repair-12/request.json`), then a focused attempt against Run 4's report.

## Phase-end Task 2 (2026-12-04): repair-12 follow-up, awaiting the repair-13 review

The repair-12 review (lane R, `issues_found`: P2 repair12R-WR-01, P3 WR-02, IN-01, IN-02) is merged into 07-REVIEW.md with dispositions; all four are fixed.

| ID | Fix | Commit |
| --- | --- | --- |
| repair12R-WR-01 | `run.focus` waits for a focused draw newer than its request; `contested` is ordered so the loser clicks only after a focused, corrected, inert draw read before the click, then a quiet window and no AU-25; a winner click that sends nothing fails (`CAMP_CONTEST <role> click not handled`). 07-SCENARIOS Contests and rows 2–3 updated | b7949e1 |
| repair12R-WR-02 | `repairQuote` requires exactly one disabled `camp.blocked.highest-tier` upgrade block | b21fbad |
| repair12R-IN-01 | `controlClick` and `revealNested` at module level; a window-free simulation of the Run 4 nested scene | b21fbad |
| repair12R-IN-02 | `repairFee` fails at once with `CAMP_REPAIR_PRICE` before `topUp` | b21fbad |

- Deviation: WR-01 step 2 (judge unsent by `clickFrame + 1`) is not sound without a game change (no mouse mark in draws, unmapped draw clock); the contest is reordered instead, so the rendered contest always takes the corrected-view path and the denied path stays headless (07-29 amendment). The Phase 6 fake input now redraws on focus (setup only).
- Checks at b7949e1 (clean): three `--check` modes PASS, no rebinding; strict build `fccb0ef4-…` PASS 2/2; `phase07.headless.lan` `358882bb-…` 3/3; `phase07.headless` `45b2971d-…` 15/15; `node --test` phase07-drivers 278/278, phase06-drivers 164/164, game-tests 56/56, lan-checks 20/20, asset-pipeline 11/11, bindings 21/21. No game window.
- Next: the repair-13 review (`.local/temp/phase07-review/repair-13/request.json`), then a focused attempt against Run 4's report.

## Phase-end Task 2 (2026-12-04): repair-13 to repair-15, repair round 4 closed

Repair-13 (`issues_found`, four P3) and repair-14 (`issues_found`, two P3) were fixed in 40b5742 and b7d36fc; the creator settled the rendered half of repair13R-IN-03 by 07-CONTEXT D-37 (the stale-sale copy, the OrderInProgress line and AU-25 keep headless and Tier 1 evidence only). The repair-15 review (lane R, `clean`, no finding) accepted repair14R-IN-01 and repair14R-IN-02 and is merged into 07-REVIEW.md. Every repair-round finding reads accepted, so the repair cycle of repair round 4 closed clean at the reviewed HEAD 4722cde; the ledger front matter binds `revision` 4722cde (`rounds` 20, `repair_rounds` 15, `files_reviewed` 189, repair-round findings P2 4, P3 25, open 0). No source changed.

- Next: the focused rendered rerun of the rows still failing after Run 4, then the fresh full `--phase-end`.

## Phase-end Task 2 (2026-12-04): Run 5 failed, F55 awaiting a creator decision

Run 5 (`1936d9e4-fc80-443a-bf59-1166774f1d16`, `--failed` against Run 4, at 43b2813, clean, 527 s) failed with 3 passed and 12 failed of 15. `phase07.solo.main` (F52), `phase07.lan.sales` (F53) and `phase07.lan.sites` (F54) pass; the nine declared rows failed with their declared signatures. Desktop: the Claude window was minimized at 09:39:51Z; during rendered work the foreground held only owned Godot windows, the runner's focus window and `Progman`. MSI Afterburner and RTSS are still running, but this run's captures show no overlay. Full record: 07-RENDERED-EVIDENCE.md "Run 5".

| F | Case | Cause | Class |
| --- | --- | --- | --- |
| F55 | `phase07.solo.people` | Tab past the last job button leaves the camp window, lands on the HUD's disabled **Open inventory** button and is released there (FoundationHud.Live, as 07-UI-SPEC's HUD action row requires), so no control keeps keyboard focus; the roster walk waited for the focus to move on | Game behaviour that the specification leaves open; creator decision needed before the repair |
| F56 | UIH `overflow`, `long-text` | The nested reveal's track click at `width − 18` lands on the library scroll's handle once less than about 56 px of scroll remain, so paging stalls short of the end (18 and 16 identical clicks at 1230, 580) | Driver |

- No source changed after Run 5; the records are committed.
- Next: the creator's F55 decision, then one repair round for F55 and F56, its review, and a focused attempt against Run 5's report.

## Phase-end Task 2 (2026-12-04): repair round 5, awaiting the repair-16 review

Creator decisions D-38 (F55: fix the game; the HUD's disabled Open inventory is no focus stop while the camp window or a site panel is open, so Tab wraps inside the panel) and D-39 (MSI Afterburner and RTSS may keep running) are recorded in 07-CONTEXT.md. Full record: 07-RENDERED-EVIDENCE.md "Repair round 5".

| Commit | Subject | Proof |
| --- | --- | --- |
| b44d576 | docs: D-38, D-39 | — |
| bfe02eb | fix: Tab wraps inside the camp window and site panel (F55, D-38) | Tier 1 CampFocus_* (3), SiteFocus_TabAtEitherEnd_WrapsInsideThePanel; 60/60 with Phase06UiStateTests. Model and predicate evidence only (corrected in repair round 6): Shift+Tab, the site-panel wrap and the restore after close have no engine evidence from this round |
| 92585ae | fix: phase07.solo.people expects the D-38 wrap | SelectRow tests 12/12 (Run 5 walk, CAMP_FOCUS) |
| ba4b98b | fix: nested reveal pages beyond the scrollbar handle (F56) | RevealNested_Run5Scene_PagesBeyondTheHandle (Run 5 message reproduced without the range) |
| edc5c24 | chore: current producer replay | current-replay --check PASS |
| 72da585 | chore: ac-08 bindings | rows 711, callers 6 |
| 590f96c | chore: producer stages pinned to the new spans registry | ac08 --check PASS (repositorySha256 52de675fcf19) |

- Checks at 590f96c (clean): three `--check` modes PASS; strict build and basic.pure PASS; `phase07.headless` 15/15, `phase07.headless.lan` 3/3, `phase06.headless` 6/6; verification cases (five of the six ac-08 callers and the two spans consumers) 7/7, and the sixth caller `gameplay-checks.core.permissions` PASS; node suites all pass (phase07-drivers 282/282). No game window.
- Deviations: game code outside the task's `<files>` (FoundationHud.Live.cs, FoundationHudState.cs, two Tier 1 classes, 07-UI-SPEC, 07-SCENARIOS), approved by the creator for D-38. The Tier 1 wrap tests use a simplified, hand-built test model of Godot's Tab order (pure tests cannot run the engine); the rendered people case is engine evidence for forward Tab in the camp window only (repair round 6 adds Shift+Tab). FoundationRoot.cs did not change, so no identity-closure or asset rebind.
- Open: whether the Viewport's vertical bar can be clicked once the library scroll reaches its end (F56 evidence) is still unproven; the focused attempt shows it.
- Next: the repair-16 review (`.local/temp/phase07-review/repair-16/request.json`), then a focused attempt against Run 5's report.

## Phase-end Task 2 (2026-12-04): repair round 6, awaiting the repair-17 review

The repair-16 review (2 warnings, 2 info) is fixed. Full record: 07-RENDERED-EVIDENCE.md "Repair round 6".

| Commit | Subject | Proof |
| --- | --- | --- |
| bebaa84 | fix: track clicks avoid ancestor scrollbars and page by direction (repair16R-WR-01, IN-01) | RevealNested_Run5Scene: Viewport bar click for widths 8–16, covered reveal, covered click, short handles (max 5 000 and 10 000); four subtests fail before the fix |
| 815d93e | fix: people Tab walk fails at once on a lost focus and checks the Shift+Tab wrap (repair16R-WR-02, IN-02) | SelectRow: Run 5 frames 375–381 give CAMP_FOCUS at once (failed before); tabCycle forward and backward |
| d35622f | docs: TabStep is a simplified model; 07-SCENARIOS row 2 states the D-38 evidence | — |
| 3839f05 | chore: ac-08 bindings for repair round 6 | ac08 --check PASS (repositorySha256 11810db9614d) |

- Checks at 3839f05 (clean): three `--check` modes PASS; strict build and basic.pure PASS; `phase07.headless` 15/15, `phase07.headless.lan` 3/3, `phase06.headless` 6/6; verification cases 7/7 and `gameplay-checks.core.permissions` PASS; Tier 1 Phase07CampInteractionTests and Phase07SitePanelTests 39/39; node suites all pass (phase07-drivers 292/292). No game window.
- D-38 evidence: once `phase07.solo.people` passes rendered, Tab and Shift+Tab in the camp window have engine evidence. The site-panel wrap and the restored Open inventory stop after close have Tier 1 model or predicate evidence only. A rendered restore check was not added, because the draw record has no focus mode and Godot's Tab with no focus owner is unproven.
- Next: the repair-17 review (`.local/temp/phase07-review/repair-17/request.json`), then a focused attempt against Run 5's report.

## Phase-end Task 2 (2026-12-04): repair round 7, awaiting the repair-18 review

The repair-17 review (1 warning, 1 info) is fixed. Full record: 07-RENDERED-EVIDENCE.md "Repair round 7".

| Commit | Subject | Proof |
| --- | --- | --- |
| 1c28093 | fix: roster walk starts on the first row in tree order and stops on the last (repair17R-WR-01) | RosterScroll_Run5DrawOrder (7 subtests on Run 5's draw order, rows, jobs, tabs and focus stops, but with a 216–624 roster clip and a one-frame follow lag where Run 5 clips at 272–624 and scrolls in the same draw; corrected in round 8; 5 fail on f794299, the first with `DRIVER_MOUSE_BOUNDS 264,1068`); BodyScroll_ReverseDrawOrder (fails on f794299) |
| a01bb4f | docs: TabStep credits rendered Tab evidence to the camp window only (repair17R-IN-01) | — |
| db167d1 | chore: ac-08 bindings for repair round 7 | ac08 --check PASS (repositorySha256 4fb2e769f3f8) |

- Checks at db167d1 (clean): three `--check` modes PASS; strict build PASS (`82aa8792-…`); Tier 1 Phase07CampInteractionTests and Phase07SitePanelTests 39/39; verification cases 7/7 (`d950a5f2-…`) and `gameplay-checks.core.permissions` PASS (`a26e11dc-…`); `node --test` phase07-drivers 301/301, phase06-drivers 164/164, game-tests catalog 34/34. `basic.pure` and the headless groups were not rerun: the only C# change is a comment and no shared helper changed. No game window.
- Deviations: `bodyScroll` was not named by the review; it had the same draw-order pattern (it took the column's top order, so its overflow branch proved nothing; no run reached it) and is fixed as a same-pattern finding. 07-SCENARIOS row 2 now describes the roster walk as the driver performs it.
- D-38 evidence is unchanged from round 6. Once `phase07.solo.people` passes rendered, Tab and Shift+Tab in the camp window have engine evidence; the site-panel wrap and the restored Open inventory stop have Tier 1 model or predicate evidence only.
- Next: the repair-18 review (`.local/temp/phase07-review/repair-18/request.json`), then a focused attempt against Run 5's report.

## Phase-end Task 2 (2026-12-04): repair round 8, awaiting the repair-19 review

The repair-18 review (1 info, 1 evidence limit) is fixed. Full record: 07-RENDERED-EVIDENCE.md "Repair round 8".

| Commit | Subject | Proof |
| --- | --- | --- |
| 390c6d0 | fix: People header judge compares layout, not text widths; Run 5 roster fixture (repair18R-IN-01) | RosterScroll_Run5DrawOrder now reproduces Run 5's 272–624 clip, its scroll 44 at draw 375 (end 520) and the scroll in the same draw as the new focus, with a separate one-frame-lag subtest (8 subtests; 6 fail on f794299 for behavioural reasons, plus BodyScroll_ReverseDrawOrder); PeopleHeader_TextSizedControls_KeepTheirLayout (5 subtests; the walk with "Your money 113" fails on a938d17's exact-rect judge) |

- Checks at 390c6d0: `node --test` phase07-drivers 308/308, phase06-drivers and game-tests catalog 198/198; three `--check` modes PASS with unchanged values (no rebind). No C# changed: strict build, Tier 1 and verification cases not rerun. No game window.
- Deviations: none beyond the brief. The scan of the other phase07 rendered steps found no other exact width of a text-sized control compared across draws.
- Next: the repair-19 review (`.local/temp/phase07-review/repair-19/request.json`), then a focused attempt against Run 5's report.

## Phase-end Task 2 (2026-12-04): repair-16 to repair-19 merged, repair rounds 5 to 8 closed

The repair-19 review (lane R, `clean`, no finding) accepted repair18R-IN-01 and the header-judge evidence limit. The repair-16 to repair-19 reviews are merged verbatim into 07-REVIEW.md with their dispositions, together with the repair round 5 record and the repair-16 to repair-19 requests (rounds 5 to 8 had recorded them only here and in 07-RENDERED-EVIDENCE). Every repair-round finding reads accepted, so the repair cycle of repair rounds 5 to 8 closed clean at the reviewed HEAD bdaf08f; the ledger front matter binds `revision` bdaf08f (`rounds` 24, `repair_rounds` 19, `files_reviewed` 189, repair-round findings P2 6, P3 30, total 36, open 0). No source changed.

- Next: the focused rendered rerun (Run 6) against Run 5's report, then the fresh full `--phase-end` (Run 7).

## Phase-end Task 2 (2026-12-04): Run 6 failed, F57 awaiting a decision

The focused attempt Run 6 (`5e2d7510-a61e-4ce6-b6c5-d743b12bfeff`, revision e3120ac, `repairOf` Run 5) failed with 1 passed and 11 failed of 12. The full record is in 07-RENDERED-EVIDENCE.md "Run 6".

- `phase07.solo.people` passes (F55, 16 459 ms). This is the rendered D-38 engine evidence for the camp window. The roster walk checked all nine rows in tree order. Tab went once round the 20 camp focus stops, wrapping from `Job_warrior-archer` to `CampTab_Stash`, and Shift+Tab went once round them in reverse. Focus was never lost. The site-panel wrap and the restored stop after close keep model or predicate evidence only.
- The nine declared asset-pipeline rows fail with their declared signatures.
- F56 scroll result: the handle fix works. The library's horizontal bar paged three times, the third click moved past the handle to (1 240, 580), and the bar reached its end (value 871, max 1 280, page 409).
- F57 (`asset-pipeline.UIH.UI-FORMS-CONTROLS.overflow`, `long-text`, both `INSPECTION_SCROLL_END …/LibraryScroll/_h_scroll … value=871 page=409 max=1280 direction=1`): at the library's end the Settings Viewport's vertical bar shows no part outside the library's own vertical bar, so no click through the library can page the Viewport. The exact rects are not recorded. Repairing F57 needs either a hub layout change (game) or a different input path in the scenario, so it is reported for a decision. No source changed. *Correction (repair round 12, repair22R-WR-01, replacing the round-11 correction):* the driver did seek the Viewport's vertical bar, but the hub shows no such bar in that state, so the hub needs no layout change. The step aimed at the form's `LocalScroll` bar. Without the Canvas zoom, `controlBounds` made that bar 704 px tall (bottom 1 118; drawn 594.5 px, bottom 1 007.2), so it seemed to overrun the Viewport's clip at 1 014; the reveal then tried to page the Viewport through its hidden `_v_scroll`, which lies outside the Viewport's own clip, and paged the library to its end looking for it. F57 was a driver geometry error (D-41).
- Run 6's bulky payload (the solo group's `imported-game` folder and the asset-pipeline `source` copy `8e70e693-…/source`) was deleted with `workspace-cleanup.cjs`. The report is kept.

## Phase-end Task 2 (2026-12-04): repair round 9 (F57, D-40), awaiting the repair-20 review

Creator decision D-40 (07-CONTEXT): fix F57 in the test. The two UIH reach rows scroll the Settings form with the mouse wheel over the form instead of clicking the Settings Viewport's covered vertical bar. The hub layout fix, so that the Viewport's own bar can be clicked, is backlog Phase 999.3 in ROADMAP and is not implemented. *Correction (repair round 11):* the covered-bar reading is disproven, and D-41 withdraws the hub layout fix and rescopes 999.3 to `controlBounds` (mechanism stated in repair round 12 below). Full record: 07-RENDERED-EVIDENCE.md "Repair round 9".

| Commit | Subject | Proof |
| --- | --- | --- |
| d1419d5 | docs: D-40; backlog Phase 999.3 | — |
| 3d0af33 | fix: UIH reach rows wheel the Settings form into view (F57, D-40) | `WheelReveal_Run6Scene_ScrollsTheFormWithTheWheel` (13 subtests) on the Run 6 geometry. With the previous driver (9c90675), the old reach steps fail with the exact Run 6 `INSPECTION_SCROLL_END … value=871 page=409 max=1280 direction=1`, and 16 tests fail in all. With the new driver, both reach steps show their target whole using only wheel notches over the form. A dead wheel fails at once with `INSPECTION_WHEEL_STALLED`, and its message carries the clip and bar rects |
| 4fde106 | test: the replay reports its wheel inputs | — |

- **What changed:**
  - The reach steps target `Diagnostic6` (overflow) and `Return` (long-text). They call `driver.wheel` with the form's LocalScroll as the wheel area and the library scroll as the pan for hidden columns.
  - The hub input wrapper gains `wheel-down` and `wheel-up`: the shared script's `move`, then `mouse_event` wheel notches. `windows-input.ps1` itself is unchanged.
  - The layout is read in one snapshot per action, with Control scale applied. *Correction (repair round 10, repair20R-CR-01):* as committed here the read required a size on every path segment and would have failed at the hub's Node2D root (`INSPECTION_LAYOUT_GEOMETRY /root/Inspection`); repair round 10 fixes it.
  - A failed reveal or click in the inspection session writes `<step>-reveal-geometry.json` with its clip rects and its shown bars and their Ranges.
- **Checks at 4fde106** (no game window):
  - `node --test`: phase07-drivers 322/322 and phase06-drivers 164/164. With the asset-pipeline, lan-checks and game-tests suites, 555/555.
  - The three `--check` modes PASS with values unchanged, so no rebind (ac08 `repositorySha256=4fb2e769f3f8…`).
  - No C# changed: the strict build, Tier 1 and the verification cases were not rerun.
- **Deviations:** none beyond the brief. Keyboard Tab is not implemented as a fallback: `LibraryScroll` has no `follow_focus`, and D-40 allows Tab only if the wheel proves unreliable.
- **Limits:**
  - The wheel path has no rendered evidence yet.
  - Run 6 recorded no rects, so the replay scene's form sizes are assumed beyond the recorded library, bar and Range values.
  - The time per wheel action in the hub is estimated, not measured.
- **Next:** the repair-20 review (`.local/temp/phase07-review/repair-20/request.json`), then a focused attempt against Run 6's report.

## Phase-end Task 2 (2026-12-04): repair round 10, awaiting the repair-21 review

The repair-20 review found one critical issue (repair20R-CR-01) and one warning (repair20R-WR-01) in the D-40 wheel reveal. Both are fixed in driver and test code. No game window, rendered or LAN run, and no game code change. Full record: 07-RENDERED-EVIDENCE.md "Repair round 10".

| Commit | Subject | Proof |
| --- | --- | --- |
| 8a51a8b | fix: the wheel layout composes Node2D ancestors and judges TALL on reachable rows (repair20R-CR-01, WR-01) | `WheelLayout_Node2DAncestors_ComposeTheirTransform` (3 subtests): the measured hub path matches the headless probe's client rects to 0.001 px, rotation composes, and nine changes fail closed. `WheelReveal_TallTarget_JudgedAgainstTheReachableRows` (6 subtests): 170, 190 and 200 px targets pass, and a 290 px one fails TALL before any input. `WheelReveal_Run6Scene` is rebuilt on the measured geometry (13 subtests) |

- **Measured, not estimated.** The real compiled hub ran headless at 1 280 × 720, with the build, copy and import steps of `hub.cjs` `native()` and a probe script. No window opened, and the probe and its output are in `.local/temp/phase07-review/repair-21/headless/`.
  - The Node2D ancestors (`/root/Inspection`, `Current`, `ResourcePreview`, `Art`) send no `size`.
  - The Settings Viewport sits at Frame y 96, below the 48 px selector and 32 px endpoint rows. It shows no scrollbar.
  - The Canvas zoom is 0.8444.
  - `Diagnostic6` is 1 216 × 163 (7 lines), drawn 137.6 px.
  - 163 px are shown at the start and 274 px are reachable.
  - Pushed wheel events move the LocalScroll by 88 px per notch, then the library by 34.25 px. The Viewport never moves.
  - The rebuilt replay needs the same notch counts as the engine (32 and 26).
- **Counterfactuals.**
  - df4b4da: 21 failures, every new wheel subtest at `INSPECTION_LAYOUT_GEOMETRY /root/Inspection`.
  - The new layout code with the old TALL judgment: the 170, 190 and 200 px subtests fail with `reachable rows 163`.
  - 9c90675: both reach subtests fail with the exact Run 6 message.
- **Records corrected:** the round 9 "Layout read" text (07-RENDERED-EVIDENCE, and the round 9 bullet above), and the 07-SCENARIOS scroll order and TALL wording. The inspection recipe comment changed with the fix.
- **For the creator:** the measurement does not match F57's reading of the layout. The Viewport has no bar. The former step's target, the form's own bar, is drawn at x 1 024–1 051, inside the library's view at its end, but `controlBounds` placed it at 1 216–1 248 without the Canvas zoom. Backlog 999.3 rests on the earlier reading and is left unchanged for review. *Correction (repair round 12):* the x placement does not cause the paging; the unscaled height does (see repair round 12 below).
- **Checks at 8a51a8b** (no game window):
  - `node --test`: phase07-drivers 333/333, phase06-drivers 164/164, and the asset-pipeline, lan-checks and game-tests suites 69/69.
  - The three `--check` modes PASS with values unchanged, so no rebind.
  - No C# changed: the strict build, Tier 1 and the verification cases were not rerun.
- **Housekeeping:** the probe's copied project was deleted with `workspace-cleanup.cjs`. Two user `PATH` entries under this worktree's CLI homes were found and removed (`…\.local\temp\cli-home\.dotnet\tools` and `…\tests\verification\bin\Debug\net10.0\.local\temp\cli-home\.dotnet\tools`). Their origin is unknown. One entry for the `kz-261203-j2s-nuget-auto-restore` worktree was left for that task.
- **Limits:**
  - Headless, not rendered. The wheel events were pushed into the viewport, not sent through Windows.
  - A target taller than the rows shown now that lies mid-form (unlike both real targets) can fail with OSCILLATION rather than pass.
  - The time per wheel action is still estimated.
- **Next:** the repair-21 review (`.local/temp/phase07-review/repair-21/request.json`), then a focused attempt against Run 6's report.

## Phase-end Task 2 (2026-12-04): repair round 11 (D-41, repair21R-WR-01), awaiting the repair-22 review

The repair-21 review resolved repair20R-CR-01 and WR-01 and confirmed that F57 was a driver geometry error. Its warning repair21R-WR-01 is fixed in comments and records. The creator decided D-41 on its info repair21R-IN-01. No game window, rendered, headless or LAN run, and no game code or driver logic change. Full record: 07-RENDERED-EVIDENCE.md "Repair round 11".

| Commit | Subject | Proof |
| --- | --- | --- |
| 4416809 | docs: D-41 withdraws the hub layout backlog and rescopes 999.3 to controlBounds | — |
| 418caf4 | docs: state F57's measured cause in the wheel driver comment and records (repair21R-WR-01) | comment only in `scenarios.cjs`; the three `--check` modes PASS unchanged |

- **D-41 (07-CONTEXT):**
  - The hub layout content of backlog Phase 999.3 is withdrawn.
  - 999.3 is rescoped to "Make the shared click helper's controlBounds account for ancestor scale, rotation and Canvas zoom". It lists the affected callers (`controlClick`/`clickPoint`, `revealNested`, `clippingRects`, `ancestorBars`, `revealGeometry`, the wheel pan click) and is marked latent.
  - Its folder is renamed to `999.3-scale-aware-control-bounds`.
  - D-40's wheel fix stays; a note under D-40 marks its premise as disproven.
- **repair21R-WR-01:**
  - The `scenarios.cjs` D-40 comment states the measured cause.
  - *Correction* lines were added to the Run 6 header and F57 row and to the round-9 backlog sentence in 07-RENDERED-EVIDENCE, and to the Run 6 and round-9 entries above.
  - The 07-SCENARIOS "Why not the scrollbar" item was updated.
- **Checks** (no game window):
  - `node --test`: phase07-drivers 333/333, phase06-drivers 164/164, and the asset-pipeline, lan-checks and game-tests suites 69/69.
  - At 418caf4 the three `--check` modes PASS with values unchanged (ac08 `repositorySha256=4fb2e769f3f8…`, current-replay `eb90a4c85887…`, asset-bindings 423/180), so no rebind.
  - No C# changed: the strict build, Tier 1 and the verification cases were not rerun.
- **Limits:** unchanged from round 10. The wheel path is headless-measured only.
- **Next:** the repair-22 review (`.local/temp/phase07-review/repair-22/request.json`), then a focused attempt against Run 6's report.

## Phase-end Task 2 (2026-12-04): repair round 12 (repair22R-WR-01, IN-01), awaiting the repair-23 review

The repair-22 review resolved repair21R-WR-01 and IN-01. Its warning repair22R-WR-01 found that the round-11 correction named the wrong F57 mechanism; its info repair22R-IN-01 found a sibling copy of the summed geometry outside 999.3. Both are fixed in comments, records and the backlog. No game window, rendered, headless or LAN run, and no game code or driver logic change; D-40's wheel fix stays as built. Full record: 07-RENDERED-EVIDENCE.md "Repair round 12".

| Commit | Subject | Proof |
| --- | --- | --- |
| 0dd897e | docs: state F57's traced mechanism in the wheel driver comment and records (repair22R-WR-01) | comment only in `scenarios.cjs`; the reviewer's replay `f57log2.cjs` run first |
| 0c41f3c | docs: widen backlog 999.3 to shown-bar-aware click geometry and correct the D-40/999.3 cause | the three `--check` modes PASS unchanged |

- **Traced mechanism (verified with `scratchpad/r22/f57log2.cjs`):**
  - Without the Canvas zoom, `controlBounds` made the form's `LocalScroll` bar 704 px tall (bottom 1 118; drawn 594.5 px, bottom 1 007.2), so it seemed to overrun the Settings Viewport's clip at 1 014.
  - The reveal then tried to page the Viewport through the Viewport's hidden `_v_scroll`, which lies outside the Viewport's own clip.
  - Looking for it, it paged the library to its end, which gave the exact Run 6 message.
  - The original "refused to click the Settings Viewport's vertical bar" line is true, and Run 5's F56 message also names `Viewport/_v_scroll`. Only "the library bar covers a shown Viewport bar" was disproven. The x offset (1 216–1 248 against 1 024–1 051) does not cause the paging.
  - Root cause: the missing zoom in `controlBounds`, plus `revealNested` paging through a bar that is not shown.
- **Corrected:** the 07-RENDERED-EVIDENCE Run 6 header and F57 row, the round-10 finding and the round-11 D-41 text; ROADMAP 999.3 evidence; the D-40 note and a D-41 sub-bullet in 07-CONTEXT; 07-SCENARIOS "Why not the scrollbar"; the `scenarios.cjs` comment; and the Run 6, round-9 and round-10 entries above. The "not the Viewport's bar" claim is removed. The repair-21 verdict's same sentence is corrected in the record, not in R.md.
- **999.3 widened:** retitled "Make the shared click geometry scale-aware and shown-bar-aware (controlBounds and its callers)"; folder slug `scale-aware-control-bounds` kept. It adds two latent defects, citing repair-22 R.md: `revealNested`'s `page` never checks that the bar it pages through is shown (unlike `ancestorBars`), and `phase06-inspection.cjs` `requireColumn` sums positions with no ancestor scale while `CharacterPreview.cs:897` can zoom `Art`.
- **Checks** (no game window):
  - `node --test`: phase07-drivers 333/333, phase06-drivers 164/164, and the asset-pipeline, lan-checks and game-tests suites 69/69.
  - At 0c41f3c the three `--check` modes PASS with values unchanged (ac08 `repositorySha256=4fb2e769f3f8…`, current-replay `eb90a4c85887…`, asset-bindings 423/180), so no rebind.
  - No C# changed: the strict build, Tier 1 and the verification cases were not rerun.
- **Limits:** unchanged from round 10. The wheel path is headless-measured only.
- **Next:** the repair-23 review (`.local/temp/phase07-review/repair-23/request.json`), then a focused attempt against Run 6's report.

## Phase-end Task 2 (2026-12-04): repair round 13 (repair23R-WR-01), awaiting the repair-24 review

The repair-23 review resolved repair22R-WR-01 and IN-01. Its warning repair23R-WR-01 found that the round-12 correction endorsed the F57 row's reason as true. Two sentences in 07-RENDERED-EVIDENCE (the F57 row's correction and the "Repair round 12" paragraph) are narrowed in the reviewer's wording: the driver sought the Settings Viewport's vertical bar and asked for one more library page; the Viewport's own clip, which ends where the bar starts, refused it; it was not the library bar, and the repair-16 `coveredTarget` check was never reached. This summary's round-12 line and the D-40 note are accurate as worded and unchanged. Records only; no game window. Full record: 07-RENDERED-EVIDENCE.md "Repair round 13".

- **Next:** the repair-24 review (`.local/temp/phase07-review/repair-24/request.json`), then a focused attempt against Run 6's report.

## Phase-end Task 2 (2026-12-04): repair-20 to repair-24 merged, repair rounds 9 to 13 closed

The repair-24 review (lane R, `clean`, no finding) accepted repair23R-WR-01. The repair-20 to repair-24 reviews are merged verbatim into 07-REVIEW.md with their dispositions, together with the repair round 9 record and the repair-20 to repair-24 requests (rounds 9 to 13 had recorded them only here and in 07-RENDERED-EVIDENCE). Every repair-round finding reads accepted; repair21R-IN-01 and repair22R-IN-01 are accepted as latent backlog 999.3 items under D-41. So the repair cycle of repair rounds 9 to 13 closed clean at the reviewed HEAD 83da9e2; the ledger front matter binds `revision` 83da9e2 (`rounds` 29, `repair_rounds` 24, `files_reviewed` 189, repair-round findings P1 1, P2 7, P3 35, total 43, open 0). No source changed.

- Next: the focused rendered rerun (Run 7) against Run 6's report, then the fresh full `--phase-end`.

## Phase-end Task 2 (2026-12-04): Run 7 focused attempt passes apart from the declared rows

Run 7 (`57586ad9-a960-4d41-bdca-a5a43e18f74b`, revision b2d8d76, against Run 6's report, 239.6 s) ran 11 rows: 2 passed and the nine declared rows failed with their signatures. `asset-pipeline.UIH.UI-FORMS-CONTROLS.overflow` (80 539 ms) and `long-text` (74 070 ms) pass with the D-40 wheel reveal, its first rendered evidence: overflow took 8 wheel-down actions (32 notches) and long-text 6 (26 notches), exactly the counts of the round-10 replay scene and the headless probe, with no click, reversal or pan. Each action took about 2.1 s (one layout snapshot plus one acknowledged input). No allowance changes. Full record: 07-RENDERED-EVIDENCE.md "Run 7: focused repair attempt".

- Next: the fresh full selected-set run (`check.cjs --phase-end --phase 7`), then `edge-check.cjs 7`.

## Phase-end Task 2 (2026-12-05): Run 8 full run, repair round 14 (F58, F59), awaiting the repair-25 review

Run 8 (`b5b65ac6-bfcd-40c4-9ef4-c05456707178`, revision 4e90e7b, `--phase-end --phase 7`, 19 714.7 s) failed: 175 passed, 11 failed, 10 blocked of 196. Every Phase 7 rendered and inspection row passed (eight solo, three LAN, six UIH), both Critical smoke cases passed, and the nine declared rows failed with their signatures. Two driver defects failed outside the declared table. Full record: 07-RENDERED-EVIDENCE.md "Run 8: fresh full selected-set run" and "Repair round 14".

| Commit | Subject | Proof |
| --- | --- | --- |
| 3c92a8d | fix: one clip read per hub click and the repairs deposit rule judged from the gatherer role (Run 8 F58, F59) | `ControlClick_OneClick_ReadsItsClipsOnce` (3 subtests; 4e90e7b's driver: 3 clip reads and 11 snapshots per click, now 1 and 5), `DepositsBeforeWork_Run8Trail_JudgesFromTheGathererRole` (5 subtests) |

- **F58** (`asset-pipeline.UIH.CHARACTER-PREVIEW.partial`, `RENDERED_NATIVE_PACKET_TOTAL`, ten later `phase06.inspection` rows blocked): the hub session stops at 256 MiB of debugger traffic per launch. Since repair-16 each click read its clipping ancestors three times; the session crossed the cap in its eighth row. The cause is inferred, not proven: no byte count exists, and the read count alone does not explain the crossing (about 1 813 click snapshots in Run 1 under the cap, about 1 793 in Run 8). `controlClick` now reads them once and passes them to `ancestorBars` and `requireUnclipped`, assuming the back-to-back reads return the same clips. A plain click costs 5 snapshots against the Run 1 driver's 7. Corrected in repair round 15 (repair25R-WR-01): this line first said every click got cheaper than in Run 1, but a click through a scroll still cost 23 snapshots against Run 1's 17, because `coveredTarget` reads the clips again at the end of every reveal axis.
- **F59** (`phase07.headless.repairs`, `the worker deposits before it works`): the chosen worker had built the opening wall while unassigned, before its gatherer role. The rule is judged from its gatherer role receipt and now also requires a Gathering before the first work.
- **Checks at 3c92a8d** (no game window): `node --test` phase07-drivers 343/343, phase06-drivers 164/164, tool suites 69/69; `check.cjs --group phase07.headless` `6ff7f30c-f90f-4756-8e70-1761df7e619b` PASS 15/15; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged (drivers are `outside-validator`), so no rebind. No C# changed.
- **Limits:** the driver records no byte count, so F58 rests on the read count; the full 18-row hub session is proven only by the next full run.
- **Next:** the repair-25 review (`.local/temp/phase07-review/repair-25/request.json`), then a focused attempt against Run 8's report and a fresh full selected-set run.

## Phase-end Task 2 (2026-12-05): repair round 15 (repair25R-WR-01, WR-02, IN-01), awaiting the repair-26 review

The repair-25 review (lane R) found that a click through a scroll still read its clips twice per reveal axis, that the F58 cause was called "proven" and its identical-clips premise stated as fact, and that no test covered the session's `ancestorBars` wiring. All three are fixed. No game window, rendered, headless or LAN run, and no game code change. Full record: 07-RENDERED-EVIDENCE.md "Repair round 15".

| Commit | Subject | Proof |
| --- | --- | --- |
| f826422 | fix: a reveal step reads its clips once, so a click through a scroll costs 17 snapshots as in Run 1 (repair25R-WR-01, IN-01) | `ControlClick_OneClick_ReadsItsClipsOnce` subtest 4 (fails at 7a9f8f8), `SessionGeometry_AncestorBars_ForwardsTheClips` (fails with the pre-F58 wiring) |

- **repair25R-WR-01:** `revealNested` reads `clippingRects(node)` once per step and hands it to `coveredTarget`, so its `ancestorBars` no longer reads the clips again. Reveal + click snapshots in the counting model (two clips, no shown bar): Run 1 17, 4e90e7b 29, 7a9f8f8 23, now 17 (3 clip reads). A plain click: Run 1 7, 4e90e7b 11, now 5. The F58 lines in 07-RENDERED-EVIDENCE and the round-14 F58 line above are corrected in place.
- **repair25R-WR-02:** the F58 cause reads "inferred"; the records state that the read count alone does not explain the crossing (Run 1 about 1 813 click snapshots, Run 8 about 1 793); the "no input, so the same clips" sentence is an assumption in the records and the `controlClick` comment, and the separate recheck against a fresh read is dropped.
- **repair25R-IN-01:** `SessionGeometry_AncestorBars_ForwardsTheClips` evaluates the session geometry's `ancestorBars` entry around a spy and asserts the clips reach it.
- **Checks at f826422** (no game window): `node --test` phase07-drivers 345/345, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged, so no rebind. `phase07.headless` was not rerun: C: is below its free-space minimum, so no heavy run. No C# changed.
- **Limits:** counting model, not bytes; at f826422 a reveal plus click with two clips costs 17 snapshots without a shown bar (equal to Run 1's 17) and 20 with one (3 above Run 1), and the character scroll that the F58 rows reveal shows its bar, so their clicks stayed above Run 1 (corrected in repair round 16, repair26R-WR-01: this line first said reveal clicks were back at Run 1's cost; the f826422 commit subject, which cannot be changed, overstates the same way); the full 18-row hub session is proven only by the next full run.
- **Next:** the repair-26 review (`.local/temp/phase07-review/repair-26/request.json`), then a focused attempt against Run 8's report and a fresh full selected-set run.

## Phase-end Task 2 (2026-12-05): repair round 16 (repair26R-WR-01, IN-01), awaiting the repair-27 review

The repair-26 review (lane R) found that reveal-click parity with Run 1 held only without a shown bar, while the character scroll that the F58 rows reveal shows its bar, and that no test ran the session's own `ancestorBars` body. Both are fixed. No game window, rendered, headless or LAN run, and no game code change. Full record: 07-RENDERED-EVIDENCE.md "Repair round 16".

| Commit | Subject | Proof |
| --- | --- | --- |
| 3f559eb | fix: a reveal that pages nothing reads once for both axes, so a click through a scroll costs 11 or 13 snapshots (repair26R-WR-01, IN-01) | `ControlClick_OneClick_ReadsItsClipsOnce` two counting subtests (both fail on 91569c0's driver) and a freshness subtest; `SessionAncestorBars_GivenClips_DoesNotReadThemAgain` (fails when the session body ignores its clips) |

- **repair26R-WR-01:** a horizontal reveal step that pages nothing hands its reads, bars included, to the first vertical step; after any page every step reads afresh. Reveal + click snapshots with two clips for a reveal that pages nothing (counting model, measured with the real functions): no shown bar Run 1 17, 91569c0 17, now 11; one shown bar (the F58 rows) Run 1 17, 91569c0 20, now 13. Both are now below Run 1. 13 is the F58 rows' minimum, reached only when nothing pages; with the bar shown a reveal that pages vertically 1, 2 or 3 times costs 26, 37 or 48 against Run 1's 29, 41 or 53, the bar having the rows' two clips (corrected in repair round 17, repair27R-IN-01: this line first gave 13 as the F58 rows' cost; figures corrected in repair round 18, repair28R-IN-03: round 17 gave the one-clip-bar figures 25, 35 or 45 against 27, 37 or 47). The round-14 and round-15 "at Run 1's level" sentences in 07-RENDERED-EVIDENCE and the round-15 Limits line above are corrected in place. The f826422 subject ("costs 17 snapshots as in Run 1") cannot be rewritten; it held only without a shown bar.
- **repair26R-IN-01:** the new test runs the session's `ancestorBars` source with spies and asserts that given clips are not read again.
- **Checks at 3f559eb** (no game window): `node --test` phase07-drivers 350/350, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged, so no rebind. No C# changed; no headless run (C: below its free-space minimum).
- **Limits:** counting model, not bytes; b = 1 for the character scroll is inferred from the scene code; a reveal that pages horizontally costs what it did at 91569c0; the full 18-row hub session is proven only by the next full run.
- **Next:** the repair-27 review (`.local/temp/phase07-review/repair-27/request.json`), then a focused attempt against Run 8's report and a fresh full selected-set run.

## Phase-end Task 2 (2026-12-05): repair round 17 (repair27R-WR-01, IN-01, IN-02, IN-03), awaiting the repair-28 review

The repair-27 review (lane R) found that no test covered the `unpaged` reset after the first vertical step or the per-step bars cache, that the records gave 13 as the F58 rows' cost without saying "pages nothing", and that the round-16 subtest count was wrong. All four are fixed with tests and record corrections; the new tests pass at 3f559eb's driver, so no driver code changed. No game window, rendered, headless or LAN run, and no game code change. Full record: 07-RENDERED-EVIDENCE.md "Repair round 17".

| Commit | Subject | Proof |
| --- | --- | --- |
| dcd0aa9 | test: a reveal that pages only vertically reads afresh after its page, its bars included (repair27R-WR-01, IN-03) | two subtests in `ControlClick_OneClick_ReadsItsClipsOnce`: 3 fail with the reset removed (`keep-unpaged`), 2 fail with `let bars` hoisted out of `read` (`hoist-bars`) |

- **repair27R-WR-01:** a row below the scroll, paged into view by one `_v_scroll` click with no horizontal page; asserts one page at (496,382), the clip reads `[row, _v_scroll, row, row]` and the click point (230,150).
- **repair27R-IN-03:** the same scene asserts the `ancestorBars` reads `[row, _v_scroll, row, row]`; hoisted bars give `[row, _v_scroll, row]`.
- **repair27R-IN-01:** 13 is the F58 rows' minimum, when nothing pages; vertical paging with the bar shown costs 26, 37 or 48 for 1, 2 or 3 pages against Run 1's 29, 41 or 53, since the character bar has the rows' two clips (measured with the real functions; Run 1 derived from 58d9439, 17 + 12k). With a one-clip bar 25, 35, 45 against 27, 37, 47 (17 + 10k). (Corrected in repair round 18, repair28R-IN-03: this line first gave the one-clip figures as the F58 rows' cost.) Corrected in 07-RENDERED-EVIDENCE (round-14 F58 paragraph and Limits, round-15 Limits, round-16 table and Limits) and in the round-16 line above.
- **repair27R-IN-02:** the round-16 count is six subtests, not five; with this round's two it is eight.
- **Checks at dcd0aa9** (no game window): `node --test` phase07-drivers 352/352, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged, so no rebind. Twelve mutations rerun (table in the record). No C# changed; no headless run (C: below its free-space minimum).
- **Limits:** counting model, not bytes; the F58 rows' page count and bar clip count are inferred; the back-to-back assumption still excludes a settling follow-focus scroll; UI-COLLECTIONS.overflow, in the same capped hub session, pages horizontally and costs 3k + 3 more than in Run 1 in the model (about 9 to 18 snapshots once per attempt with the library's estimated shape), under 1 % of Run 1's roughly 1 813 click snapshots and less than the F58 rows' vertical reveals save, so immaterial to the cap (added in repair round 18, repair28R-IN-01); the full 18-row hub session is proven only by the next full run.
- **Next:** the repair-28 review (`.local/temp/phase07-review/repair-28/request.json`), then a focused attempt against Run 8's report and a fresh full selected-set run.

## Phase-end Task 2 (2026-12-05): repair round 18 (repair28R-IN-01, IN-02, IN-03), awaiting the repair-29 review

The repair-28 review (lane R) found that no test checked that reveal steps read their bars on demand, that the records gave the one-clip-bar figures as the F58 rows' cost although the character bar has two clips, and that they did not say UI-COLLECTIONS.overflow pages horizontally in the same capped session. All three are fixed with a test and record corrections; the new subtest passes at f01a678's driver, so no driver code changed. No game window, rendered, headless or LAN run, and no game code change. Full record: 07-RENDERED-EVIDENCE.md "Repair round 18".

| Commit | Subject | Proof |
| --- | --- | --- |
| 068842c | test: a fresh reveal step that pages reads no bars, over two vertical pages (repair28R-IN-02) | one subtest in `ControlClick_OneClick_ReadsItsClipsOnce`: 2 fail with the bars read eagerly in every step (`bars-eager`), in memory and written into the tracked driver (restored afterwards) |

- **repair28R-IN-02:** the row starts at `rect(130, 730, 200, 40)` and each page moves it up 300 px; asserts two track clicks at (496,382), the clip reads `[row, _v_scroll, row, _v_scroll, row, row]`, the bar reads `[row, _v_scroll, _v_scroll, row, row]` and the click point (230,150). The test now has nine subtests.
- **repair28R-IN-03:** the character bar `Controls/_v_scroll` is a child of the clipping `Controls` ScrollContainer inside `Preview/Surface`, so it has the rows' two clips. The in-place sentences now give 26, 37 or 48 against Run 1's 29, 41 or 53 (rerun: `paging2.cjs` at 068842c, and hand-checked for k = 1); the one-clip figures 25, 35, 45 against 27, 37, 47 stay only where labeled as such.
- **repair28R-IN-01:** the round-17 paragraph and the round-16 Limits in 07-RENDERED-EVIDENCE, and the round-17 Limits line above, now name UI-COLLECTIONS.overflow, its excess over Run 1 (3k + 3 in the model: 31, 42, 53 against 25, 33, 41) and why it is immaterial to the cap.
- **Checks at 068842c** (no game window): `node --test` phase07-drivers 353/353, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged, so no rebind. Seventeen mutation runs, the `none` baseline included (table in the record). No C# changed; no headless run (C: below its free-space minimum).
- **Limits:** counting model, not bytes; the character bar's clips, the overflow row's paging and the library's shape are inferred from the code; the full 18-row hub session is proven only by the next full run.
- **Next:** the repair-29 review (`.local/temp/phase07-review/repair-29/request.json`), then a focused attempt against Run 8's report and a fresh full selected-set run.

## Phase-end Task 2 (2026-12-05): repair round 19 (repair29R-IN-01), awaiting the repair-30 review

The repair-29 review (lane R) found that the rationale for the round-18 two-page subtest gave a one-clip-bar figure without labeling it: with the bars read eagerly a three-page vertical reveal costs 49 against Run 1's 47 only with a one-clip bar. With the F58 rows' two-clip bar it costs 26, 39 and 52 against Run 1's 29, 41 and 53, which stays below Run 1. Both places are labeled now. No test logic, no driver code and no game code changed; no game window, rendered, headless or LAN run. Full record: 07-RENDERED-EVIDENCE.md "Repair round 19".

| Commit | Subject | Proof |
| --- | --- | --- |
| 9007125 | test: label the eager-bars rationale of the two-page subtest by bar shape (repair29R-IN-01) | comment only; phase07-drivers 353/353 |

- **repair29R-IN-01:** the round-18 paragraph in 07-RENDERED-EVIDENCE now gives 49 against 47 as the one-clip figure and 26, 39 and 52 against 29, 41 and 53 as the two-clip figure. The test comment says "with this scene's one-clip bar" and states the cost as 2 snapshots more per fresh paging step. Rerun with the reviewer's `r29/paging.cjs` and `paging2.cjs` at 57ba5e7 and at `r28/eager.cjs`.
- **Why the subtest stays:** the records' figures (26, 37 and 48 vertical; 31, 42 and 53 horizontal) assume on-demand bar reads. Eager reading adds 2(k − 1) vertically and 2k horizontally, and only this subtest fails under it (`bars-eager` 2 fail at 9007125; `none` 353/353). It pages vertically, so it checks only that a vertical reveal step that pages reads no ancestor bars: horizontal-only eager reading (`bars-eager-h`) passed all 353 tests at 9007125. Repair round 20 adds a subtest that checks the same for horizontal steps. Neither subtest counts the snapshots of a reveal that pages, so a different change to the reads of each page would not be caught (corrected in repair round 20, repair30R-WR-01: this line first said the one subtest protected both; and in repair round 21, repair31R-IN-01: it then said that each subtest guarded its axis's figures).
- **Search:** no other unlabeled eager-bars figure in either record; the round-18 table rows name `bars-eager` without a figure.
- **Checks at 9007125** (no game window): `node --test` phase07-drivers 353/353, phase06-drivers 164/164, the round-14 tool set 69/69, all asset-pipeline, lan-checks and game-tests files 87/87; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged, so no rebind.
- **Limits:** counting model, not bytes; the character bar's two clips are inferred from the code; the full 18-row hub session is proven only by the next full run.
- **Next:** the repair-30 review (`.local/temp/phase07-review/repair-30/request.json`), then a focused attempt against Run 8's report and a fresh full selected-set run.

## Phase-end Task 2 (2026-12-05): repair round 20 (repair30R-WR-01, IN-01), awaiting the repair-31 review

The repair-30 review (lane R) found that the round-19 text said the two-vertical-page subtest also protected the horizontal figures, although horizontal-only eager bar reads (`bars-eager-h`) passed all 353 tests. It also found that the round-19 horizontal sentence used "against" for the on-demand figures and applied a vertical-only Run 1 claim to both axes. A new subtest now checks that a horizontal reveal step that pages reads no ancestor bars, so horizontal steps read bars on demand; like the vertical one, it counts no snapshots in a reveal that pages, so a different change to the reads of each page would not be caught (corrected in repair round 21, repair31R-IN-01). The records are corrected in place. No driver code and no game code changed; no game window, rendered, headless or LAN run. Full record: 07-RENDERED-EVIDENCE.md "Repair round 20".

| Commit | Subject | Proof |
| --- | --- | --- |
| 7c3c43b | test: a fresh reveal step that pages reads no bars, over two horizontal pages (repair30R-WR-01) | one subtest in `ControlClick_OneClick_ReadsItsClipsOnce`: 2 fail under `bars-eager-h`, 3 under `bars-eager` (both two-page subtests and their parent), in memory |

- **repair30R-WR-01:** the row starts at `rect(900, 130, 200, 40)` and pages to x 600, then x 130. The subtest asserts two track clicks at (474,396), the clip reads `[row, _h_scroll, row, _h_scroll, row, row]` and the bar reads `[_h_scroll, _h_scroll, row, row]`, so neither paging step reads bars. The test now has ten subtests. The comment above the two-vertical-page subtest said, at 7c3c43b, that it pins the on-demand bar read in vertical steps and that the new one pins it in horizontal steps; neither counts snapshots in a reveal that pages (corrected in repair round 21, repair31R-IN-01: this line first said that each subtest guarded its axis's figures). Mutations at 7c3c43b: `none` 354/354; `bars-eager-h` 2 fail; `bars-eager` 3; `bars-eager-v` 2; `hoist-bars` 4; `no-reuse` 5.
- **repair30R-IN-01:** the round-19 paragraph now labels the horizontal figures (eager 33, 46 and 59; on demand 31, 42 and 53; Run 1 25, 33 and 41). It limits "only with the one-clip bar, only at k = 3" to vertical reveals, and says that a horizontal reveal is above Run 1 at every k either way. It also says that eager reading changes the horizontal one-page figure too (31 to 33). All figures were rerun with `r30/paging.cjs`, `paging2.cjs`, `r28/eager.cjs` and `r30/eager-h.cjs` at 7c3c43b. The horizontal Run 1 figures are derived (17 + 8k).
- **Checks at 7c3c43b** (no game window): `node --test` phase07-drivers 354/354, phase06-drivers 164/164, the round-14 tool set 69/69, all asset-pipeline, lan-checks and game-tests files 87/87; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged, so no rebind.
- **Limits:** counting model, not bytes; Run 1 derived from 58d9439's code; no horizontal two-clip model; the character bar's two clips are inferred from the code; the full 18-row hub session is proven only by the next full run.
- **Next:** the repair-31 review (`.local/temp/phase07-review/repair-31/request.json`), then a focused attempt against Run 8's report and a fresh full selected-set run.

## Phase-end Task 2 (2026-12-05): repair round 21 (repair31R-IN-01, IN-02), reviewed in repair-32

The repair-31 review (lane R) found two wording items. The records said that each two-page subtest guarded the vertical or horizontal figures; the subtests check only that a reveal step that pages reads no ancestor bars, so bars are read on demand, and they count no snapshots in a reveal that pages. The test comments gave some of the reviewers' paging-model figures as the test scene's: the vertical comment its one-clip figure (49 against 47), the horizontal comment 33, 46 and 59 against 31, 42 and 53 (corrected in repair round 22, repair32R-IN-01). No test logic, no driver code and no game code changed; no game window, rendered, headless or LAN run. Full record: 07-RENDERED-EVIDENCE.md "Repair round 21".

| Commit | Subject | Proof |
| --- | --- | --- |
| 26ccae0 | test: attribute the paging figures to the record, not to the test scene (repair31R-IN-02) | comments only; phase07-drivers 354/354 |

- **repair31R-IN-01:** the round-19 paragraph, the round-20 commit row and the round-20 sentence on the comment in 07-RENDERED-EVIDENCE.md, and this file's round-19 line and round-20 section, now say what the subtests check and that a different change to the reads of each page would not be caught. Each correction is marked in place.
- **repair31R-IN-02:** both comments drop the figures. The first says that the subtests check read order only and points to repair rounds 19 and 20 of 07-RENDERED-EVIDENCE.md; the second points to the first. No new figure was added.
- **Checks at 26ccae0** (no game window): `node --test` phase07-drivers 354/354, phase06-drivers 164/164, the round-14 tool set 69/69, all asset-pipeline, lan-checks and game-tests files 87/87; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged, so no rebind.
- **Limits:** same as round 20.
- **Next:** the repair-32 review (`.local/temp/phase07-review/repair-32/request.json`), then a focused attempt against Run 8's report and a fresh full selected-set run.

## Phase-end Task 2 (2026-12-05): repair round 22 (repair32R-IN-01), reviewed clean in repair-33

The repair-32 review (lane R) resolved repair31R-IN-01 and IN-02 and found one info item: the round-21 record said the old vertical test comment gave both eager figures as "this scene's", but it gave only the one-clip figure (49 against 47) that way and labeled 52 against 53 as the F58 rows' two-clip bar. The repair31R-IN-02 paragraph in 07-RENDERED-EVIDENCE and this file's round-21 opening now quote it exactly. Records only; no check was run; no game window. Full record: 07-RENDERED-EVIDENCE.md "Repair round 22".

| Commit | Subject | Proof |
| --- | --- | --- |
| 005481b | docs: quote the pre-round-21 vertical test comment exactly (repair32R-IN-01) | records only; repair-33 compared both sentences with the comment at e39829e |

- **Review:** repair-33 (72e3d75..005481b, `clean`, standard depth) accepted repair32R-IN-01 with no finding. Its note that the round-22 sections were missing is met by the merge commit below.

## Phase-end Task 2 (2026-12-05): repair-25 to repair-33 merged, repair rounds 14 to 22 closed

The repair-25 to repair-33 reviews are merged verbatim into 07-REVIEW.md with their dispositions, together with the repair round 14 record and the repair-25 to repair-33 requests (rounds 14 to 22 had recorded them only here and in 07-RENDERED-EVIDENCE). All 18 findings (P2 3, P3 15) are fixed and were accepted by the next round; repair21R-IN-01 and repair22R-IN-01 stay accepted as latent backlog 999.3 items under D-41. So the repair cycle of repair rounds 14 to 22 closed clean at the reviewed HEAD 005481b; the ledger front matter binds `revision` 005481b (`rounds` 38, `repair_rounds` 33, `files_reviewed` 189, repair-round findings P1 1, P2 10, P3 50, total 61, open 0). No source changed.

- Next: the focused rendered rerun (Run 9) against Run 8's report, then the fresh full `--phase-end` (Run 10) and `edge-check.cjs 7`.

## Phase-end Task 2 (2026-12-05): Run 9 passes apart from the declared rows; Run 10 fails on F60, awaiting a decision

Run 9 (`a89b50c7-b096-4e01-9b20-1bcca3d63852`, revision b835899, against Run 8's report, 824.0 s) ran 21 rows: 12 passed and the nine declared rows failed with their signatures. `phase07.headless.repairs` (F59) and the eleven hub rows that F58 had failed or blocked pass in one `phase06.inspection` launch.

Run 10 (`89725833-3c18-49db-8b4c-bd3d7da5686c`, revision b835899, `--phase-end --phase 7`, 19 805.0 s) failed: 186 passed, 10 failed, 0 blocked of 196. All Phase 7 rendered and inspection rows, both Critical smoke cases and F59 passed. The `phase06.inspection` launch ran all 18 rows in 1 662.4 s without `RENDERED_NATIVE_PACKET_TOTAL`, so the hub session stayed under the 256 MiB cap (F58; no byte count is recorded, so the margin is unknown). The nine declared rows failed with their signatures. One row failed outside them:

- **F60** (`asset-pipeline.content.census`, `CENSUS_NATIVE_CONTENT en-0 []`): every census outcome passed, but the `en-0` child's stderr holds `InvalidOperationException: Handle is not initialized` from the Godot .NET bridge (`ScriptManagerBridge.SwapGCHandleForType`) inside `ResourceLoader.Load<Texture2D>` in `WorldPreview.Attach()`. This is the known intermittent "Item preview managed handle failure" (docs/workflow/engine-defects.md) at a load site its Phase 5 workaround does not cover (the world and effect atlas textures). No Phase 7 commit touches that code, and the case passed in Runs 1 and 8. It needs a creator decision: extend the workaround in the game's inspection code (a reviewed game-code change), or treat it as the known engine defect and rerun.
- **Checks:** `edge-check.cjs 7` after Run 10: exit 0, expected 168, no `EDGE_` message.
- **Disk:** before Run 10 the executor deleted Run 8's 312 leftover verification build fixtures (`.local/temp/build-*`, about 13 GiB) and 7 superseded asset-pipeline `source` folders, one entry at a time with `workspace-cleanup.cjs --apply --path`. D: went from 37.2 GiB to 8.3 GiB during the run, below its 20 GiB minimum; nothing failed on space. Run 10's 312 fixtures were deleted the same way afterwards (D: about 21 GiB). C: stayed above 10.3 GiB.
- Full record: 07-RENDERED-EVIDENCE.md "Run 9: focused repair attempt" and "Run 10: fresh full selected-set run".
- **Next:** the creator decision on F60, then a focused attempt against Run 10's report.

## Phase-end Task 2 (2026-12-05): repair round 23 (F60, D-42), awaiting the repair-34 review

Creator decision D-42: F60 is the known engine defect "Item preview managed handle failure" (docs/workflow/engine-defects.md), and the creator chose option A, to extend its workaround. The inspection hub now keeps the managed wrapper of every resource it loads alive for the whole hub session. No driver or test-runner code changed; no game window, rendered, headless, LAN or census run. Full record: 07-RENDERED-EVIDENCE.md "Repair round 23".

| Commit | Subject | Proof |
| --- | --- | --- |
| daa45f6 | fix: keep every hub resource wrapper alive for the hub session (F60, D-42) | Tier 1 `HubResourceRetentionTests` 4/4 (six repeats); all 4 fail on 208d353's production sources; the site test also fails with only the F60 site unwrapped |
| a01a38e | chore: current producer replay re-derived | current-replay --check PASS |
| 04a69f6 | chore: ac-08 bindings for repair round 23 | rows 713, callers 6 |
| 68a30a8 | chore: both producer stages pinned to the re-derived spans registry | ac08 --check PASS (repositorySha256 a72fae0866bb) |
| cd39c4a | docs: D-42 in 07-CONTEXT.md | — |

- **Fix:** `HubResources` (static `Open`, `Close`, `Keep<T>`; no Godot call) holds each kept resource in a reference-equality set while a hub session is open. `InspectionRoot._Ready` opens the session before `Recheck()`, and `_ExitTree` closes it last. All 24 other `ResourceLoader.Load` calls in `game/inspection` pass their result to `HubResources.Keep`, including `WorldPreview.Attach`'s world and effect atlases (the F60 site); the item preview scenes keep the Phase 5 `ItemScenes` owner. Loads still run per selection, so what is loaded and shown does not change. The wrappers' lifetime changes, and with it the native textures, themes and fonts stay loaded for the whole hub session: up to about 55 MiB of decoded image data in total if every atlas is visited, bounded. The hub scene already held the inspection theme and its 21.6 MiB `donor-kit.png`, so the change adds at most about 34 MiB; the creator accepted the residency in D-43 (corrected in repair round 25). Outside a hub session nothing is held, so gameplay `CharacterPreview` is unchanged while sessions are balanced (see the known limits in repair round 24).
- **Deviation:** the Phase 5 holder is an instance passed to `WorldPreview.OpenInspector`. Threading an instance to all 24 sites would change about a dozen preview signatures, each an exact row in the presenter register and `ContentNativePermissionTests`. The static holder keeps `InspectionRoot` as the session owner and changes no signature.
- **Docs:** engine-defects.md records the Run 10 recurrence, the load site, the extended workaround, its Tier 1 proof and the gameplay loads it does not cover.
- **Checks at cd39c4a** (clean tree, no game window): strict build and basic.pure PASS (`540257fd-…`); verification cases 7/7 (`97fa37eb-…`) and `gameplay-checks.core.permissions` PASS (`324949d4-…`); the three `--check` modes PASS after the rebind; the hub-related verification classes 346/437 from the test DLL, every failure an input that only its asset-pipeline case provides (89 missing `04-23-current-model`, 2 `WORLD_INSPECTOR_REPORT_REQUIRED`); `node --test` 518/518 and 195/195; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0.
- **Disk:** 139 leftover `.local/temp/build-*` fixtures deleted one at a time with `workspace-cleanup.cjs --apply --path` (D: 14 to 21 GiB); C: 11 GiB.
- **Limits:** the census and `world.replacement` were not run, so F60 has no engine evidence yet; the defect is intermittent, and the race order was not traced.
- **Next:** the repair-34 review (`.local/temp/phase07-review/repair-34/request.json`), then a focused attempt against Run 10's report.

## Phase-end Task 2 (2026-12-05): repair round 24 (repair-34 review), awaiting the repair-35 review

The repair-34 review (`.local/temp/phase07-review/repair-34/R.md`, deep, at eb6a6a5) found one warning and three info items in the round-23 records (P3 4). This round changes records only (07-RENDERED-EVIDENCE.md, this file, engine-defects.md, a note under D-42 in 07-CONTEXT.md). No C# or test code changed, so there is no rebind. No game window, rendered, headless, LAN or census run. Full record: 07-RENDERED-EVIDENCE.md "Repair round 24".

- **repair34R-WR-01:** the evidence record no longer says that a passing census "proves the fix together with the Tier 1 binding". The Tier 1 tests prove only that the wrappers are kept alive. A passing census rerun proves nothing about F60, because the census also passed at the unfixed code in Runs 1 and 8. Whether the fix removes F60 is unproven. This now agrees with engine-defects.md. The "Cause" paragraph is now a "Working diagnosis" hypothesis: the wrapper can become collectable only after the preview's native users are freed.
- **repair34R-IN-01:** known limits of `HubResources` are recorded in the evidence record and engine-defects.md. `Close` is the last statement of `_ExitTree`, so an earlier throw leaves the session open, and gameplay `CharacterPreview` in that process then retains too. Re-adding the same root closes the session without reopening it. A hub created in the same process after an earlier one has closed starts loading as the old wrappers are released (two hubs that exist at the same time share one session). A `Close` without an `Open` is silently ignored. None of these happens in a current harness or player path, and the code is unchanged. No ROADMAP backlog entry was added, because 999.x items come from creator decisions.
- **repair34R-IN-02:** wherever the records said only the wrappers' lifetime changes, they now say that the native textures, themes and fonts also stay loaded for the whole hub session. That is up to about 55 MiB decoded if every atlas is visited, which is bounded; the creator accepted the residency in D-43 (citation corrected in repair round 25).
- **repair34R-IN-03:** "the Phase 4 workaround" is now "the Phase 5 workaround" in the evidence status paragraph and in this file's Run 10 entry. D-42 already said Phase 5.
- **Checks** (no game window): `current-replay`, `ac08-bindings` and `asset-bindings` `--check` PASS with unchanged values (`sourceInputsSha256 6216b65b057a…`; `rows=713 checked=395 callers=6 repositorySha256=a72fae0866bb…`; `modules=423 valid=180`); `node --test` drivers 518/518 and tools 195/195; `edge-check.cjs 7` exit 0, expected 168, no `EDGE_`; `check.cjs --list` exit 0.
- **Disk:** no build was made. C: 11 GiB and D: 21 GiB free.
- **Next:** the repair-35 review (`.local/temp/phase07-review/repair-35/request.json`), then a focused attempt against Run 10's report.

## Phase-end Task 2 (2026-12-05): repair round 25 (repair-35 review), reviewed in repair-36

The repair-35 review (`.local/temp/phase07-review/repair-35/R.md`, standard, at f39f11b) found two info items in the round-24 records and no warning. This round changes records only (07-RENDERED-EVIDENCE.md, this file, engine-defects.md, D-43 and the D-42 note in 07-CONTEXT.md). No C# or test code changed, so there is no rebind. No game window, rendered, headless, LAN or census run. Full record: 07-RENDERED-EVIDENCE.md "Repair round 25".

- **repair35R-IN-01:** "accepted for a developer hub" was the repair-34 reviewer's opinion, recorded as if someone had accepted it. The creator decided it as D-43: the hub keeps the resources it loads in memory while it is open, at most about 34 MiB over the behaviour before D-42, released when the hub closes, with gameplay unaffected. Every such wording (the D-42 note, engine-defects.md, the evidence record and this file) now cites D-43.
- **repair35R-IN-02:** the hub scene (`Inspection.tscn:6`/`:22`) already held the inspection theme and its 21.6 MiB `donor-kit.png` before the change, so the evidence record no longer says every kept resource was freed with its last preview. The reviewer's `png.cjs` gives 17 PNGs and 55.3 MiB under `game/assets` at 4 bytes per pixel, minus 21.6 MiB for `donor-kit.png`: about 55 MiB remains the ceiling for total residency, and the change adds at most about 34 MiB. Both figures count decoded image data only; mipmaps are not confirmed, because no `.import` file is tracked for the PNGs (wording corrected in repair round 26, repair36R-IN-01).
- **Reviewer notes:** limit 3 now applies only to a hub created after an earlier one has closed; the evidence record no longer says that freeing the hub makes `_ExitTree` run "to its end"; the round-24 IN-01 bullet above now says "in that process". The other two notes leave accurate statements unchanged.
- **Checks** (no game window): `current-replay`, `ac08-bindings` and `asset-bindings` `--check` PASS with unchanged values (`sourceInputsSha256 6216b65b057a…`; `f39f11be7951 rows=713 checked=395 callers=6 repositorySha256=a72fae0866bb…`; `modules=423 valid=180`), each exit 0; `edge-check.cjs 7` exit 0, expected 168, no `EDGE_`; `check.cjs --list` exit 0. `node --test` was not rerun, because no driver, tool or test file changed.
- **Disk:** no build was made. C: 11 GiB and D: 21 GiB free.
- **Next:** the repair-36 review (`.local/temp/phase07-review/repair-36/request.json`), then a focused attempt against Run 10's report.

## Phase-end Task 2 (2026-12-05): repair round 26 (repair-36 and repair-37 reviews), reviewed in repair-38

Records only; no C# or test code changed, so no rebind; no game window. Full record: 07-RENDERED-EVIDENCE.md "Repair round 26".

- **repair36R-IN-01:** "no `.import` file is tracked" was false as written (`icon.svg.import` is tracked); every instance now says "for the PNGs" (commit 681213f). D-43 keeps its text, with a dated note under it.
- **repair37R-WR-01, IN-01, IN-02:** commit 681213f had put the round-26 evidence section inside round 25 under a `###` heading, left the status lines saying round 25 awaited repair-36, and said "only the PNGs have no `.import` file", which ignores the TTF fonts and WAVs. The section now follows round 25 under `##`, the sentence and the status lines are corrected, and this entry is added.
- **Checks:** `edge-check.cjs 7` exit 0; binding values are those of round 25.
- **Next:** the repair-38 review (`.local/temp/phase07-review/repair-38/request.json`), then a focused attempt against Run 10's report.

## Phase-end Task 2 (2026-12-05): repair round 27 (repair-38 review); repair-34 to repair-39 merged, repair rounds 23 to 27 closed

- **repair38R-IN-01:** round 26 called the note under D-43 "dated", but it had no date. Commit 69f5fe9 labels it "2026-12-05"; D-43 keeps its text. Records only, one line in 07-CONTEXT.md.
- **Review:** repair-39 (43e62b5..69f5fe9, `clean`, standard depth) resolved repair38R-IN-01 with no finding.
- **Merge:** the repair-34 to repair-39 reviews are merged verbatim into 07-REVIEW.md with their dispositions, together with the repair round 23 record and the repair-34 to repair-39 requests. All 11 findings (P2 1, P3 10) are fixed and were accepted by the next round. So the repair cycle of repair rounds 23 to 27 closed clean at the reviewed HEAD 69f5fe9; the ledger front matter binds `revision` 69f5fe9 (`rounds` 44, `repair_rounds` 39, `files_reviewed` 202 with the 13 new code paths of repair round 23, repair-round findings P1 1, P2 11, P3 60, total 72, open 0). F60 is not shown fixed by this; see engine-defects.md. Full record: 07-RENDERED-EVIDENCE.md "Repair round 27".
- **Next:** the focused attempt against Run 10's report at the merge commit, with the newly affected cases, then a fresh full selected-set run.

## Phase-end Task 2 (2026-12-05): Run 11 and Run 12; F61 awaits a creator decision

Run 11 (`863e95d0-ce96-43d1-8c58-8a6d05090564`, revision f7d31f9, `--failed` against Run 10's report, 320.0 s) ran 10 rows: `asset-pipeline.content.census` passed (all 20 census child stderr logs empty) and the nine declared rows failed with their signatures. The census pass proves nothing about F60, which is intermittent and also passed at the unfixed code in Runs 1 and 8.

Run 12 (`8bf2d27a-bcd9-4d85-9427-d607cf284102`, revision f7d31f9, `--case` with the 76 newly affected cases that the acceptance-criteria command lists against Run 10, 9 226.0 s) failed: 75 passed, 1 failed, 0 blocked. All Phase 7 solo, LAN and UIH rows, the hub smoke, the `asset-pipeline.world` rows and `verification.rules` passed. One row failed outside the declared table:

- **F61** (`verification.register`, 43 of 46 obligations): `register.binding-precoverage`, `register.binding-index` and `register.binding-order` fail with `JSON_SIZE_LIMIT`. `RegisterValidator.Read` refuses any registry over 4 000 000 bytes, and `RuleMatrix.Permissions` reads `docs/code/engine-generated-spans.json` with it. Repair round 23's rebind (a01a38e, `current-replay.cjs --write`) grew that file from 3 739 859 to 4 100 222 bytes, because `currentProducerReplay.sourceSnapshots` stores the full text of every changed producer source (65 to 71 entries). The three obligations passed in Run 10. Round 23's window-free checks did not include `verification.register`, so the rebind's effect was missed until now. This is neither a game defect nor a driver defect; the fix changes a Phase 1 verification limit or the registry format, so it needs a creator decision.
- **Disk:** before Run 11 the executor deleted superseded payload (Run 9's and an older LAN run's `imported-game` folders and asset-pipeline `source`/`templates`/`export`/`portable`/`publish` folders older than 12 hours), and after Run 11 Run 10's payload, one entry at a time with `workspace-cleanup.cjs --apply --path` (D: 20.7 to 25 GiB). Run 12 took D: from 25.4 GiB to 11.3 GiB (278 verification build fixtures left in `.local/temp/build-*`). Right after the run another session's verification run held the shared root's `.local/locks/check.lock`, and the cleanup command refused; once that lock was released, the 278 fixtures were deleted one at a time with `workspace-cleanup.cjs --apply --path` (D: back to about 22 GiB). C: stayed at about 10.4 GiB.
- Full record: 07-RENDERED-EVIDENCE.md "Run 11: focused repair attempt" and "Run 12: newly affected cases".
- **Next:** the creator decision on F61, its repair and review, then the fresh full selected-set run (Run 13) and `edge-check.cjs 7`.

## Phase-end Task 2 (2026-12-05): repair round 28 (F61, D-44), reviewed in repair-40

Creator decision D-44: F61 is fixed with a per-file limit (option B); option C, storing hashes or compressed text instead of the full `sourceSnapshots`, is ROADMAP backlog Phase 999.4 (with its phase folder, as 999.3 had). Verification code only; no game window, rendered, headless, LAN or census run. Full record: 07-RENDERED-EVIDENCE.md "Repair round 28".

| Commit | Subject | Proof |
| --- | --- | --- |
| b0633dc | fix: give the engine spans registry its own 8 MB JSON limit (F61, D-44) | Tier 1 `RegisterSizeLimitTests` 3/3; `Read_SpansRegistryAtCurrentSize_Parses` fails with `JSON_SIZE_LIMIT` on 7ebcfa5's `RegisterValidator.cs` |
| f506ff1 | chore: ac-08 bindings for repair round 28 | rows 714; six caller rows rebound, five run in this round, `gameplay-checks.core.permissions` run in repair round 29 |

- **Fix:** `RegisterValidator.Read` calls `RequireSize`, which keeps the general 4 000 000-byte limit for every path except the exact `docs/code/engine-generated-spans.json`, limited to 8 000 000 bytes. The number is chosen for headroom: 3 899 778 bytes over the current 4 100 222, about ten rebinds of round 23's size, and below the 8 MiB cap of `asset-pipeline/evidence.cjs` `document()`, which also reads this file. The equal `GeneratedSurfaceScanner` figure counts characters of MSBuild target XML and is a coincidence (corrected in repair round 29). `docs/code/rule-matrix.md` records the limit and why it exists. The `SpansSizeLimit` doc comment records the limit but still gives the old reason, the `GeneratedSurfaceScanner` XML limit, and the "full text" wording; it is left for backlog 999.4 (see repair round 29; corrected in repair round 30, repair41R-IN-01).
- **Bindings:** only the ac-08 rebind was needed (the new test file and the changed `RegisterValidator.cs`); `current-replay --check` passed unchanged, so `engine-generated-spans.json` stays at 4 100 222 bytes. The three `--check` modes pass at f506ff1 (`sourceInputsSha256 6216b65b057a…`; `rows=714 checked=396 callers=6 repositorySha256=a4fde74033cc…`; `modules=423 valid=180`).
- **Checks at f506ff1** (clean tree, no game window): strict build and basic.pure PASS, Tier 1 820/820 (`c0e97365-…`); `verification.engine` PASS (`0b28c163-…`); `verification.register` 46/46 with the three F61 obligations, docs 36/36, pins 27/27, runner 36/36 (`236b8bef-…`); 113 `verification.rules` cases all pass in five invocations: those whose test classes reach `RegisterValidator` or `RuleMatrix`, plus `ac-08.complete` and the five rebound ac-08 callers in the group (`rules.godot-callsite-boundary` reaches neither class); `node --test` 518/518 and 195/195; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0.
- **Deviation:** the full `verification.rules` group was not run, because it would take D: below its 20 GiB minimum (Run 12 left it at 11.5 GiB), and the cleanup command cannot run while a check holds the lock. Two invocations were stopped near the minimum and rerun in smaller parts; neither is evidence. The sixth rebound ac-08 caller, `gameplay-checks.core.permissions`, was not run in this round (only `ac08-bindings --check` covered its binding), and the record did not say so; repair round 29 ran it (repair40R-WR-01).
- **Disk:** build fixtures deleted one at a time after each invocation, and Run 10's superseded build payload and an older `imported-game` deleted the same way; reports kept. D: 22.9 GiB and C: 10.4 GiB free at the end.
- **Next:** the repair-40 review (`.local/temp/phase07-review/repair-40/request.json`), then the fresh full selected-set run (Run 13).

## Phase-end Task 2 (2026-12-06): repair round 29 (repair-40 review), reviewed in repair-41

The repair-40 review (`.local/temp/phase07-review/repair-40/R.md`, deep, at f835243) found the round-28 fix correct, and found one warning and four info items (P3 5). This round fixes four of them in full and repair40R-IN-04 in the records only: IN-04 also targets the `SpansSizeLimit` doc comment, which IN-03 cites too, and the comment is left for backlog 999.4 (wording corrected in repair round 30, repair41R-IN-01). This round changes records only (07-RENDERED-EVIDENCE.md, this file, a note under D-44 in 07-CONTEXT.md, backlog 999.4 in ROADMAP.md, `docs/code/rule-matrix.md`) and runs the one missing caller case. No C# or test code changed, so there is no rebind. No game window, rendered, headless, LAN or census run. Full record: 07-RENDERED-EVIDENCE.md "Repair round 29".

- **repair40R-WR-01:** `check.cjs --case gameplay-checks.core.permissions`, the sixth rebound ac-08 caller, PASS 1/1 at f835243 on a clean tree (`3afc5148-e85a-4ae9-9dd6-cb9101974cc7`, 72 stages, 1 149 s). The round-28 record now names it in its "Not run" paragraph and commit table, and this file's "callers 6" says which callers ran where. The rules criterion now says that the 113 cases include `ac-08.complete` and the five rebound callers in the group, and that `rules.godot-callsite-boundary` reaches neither class.
- **repair40R-IN-01:** the evidence record lists only the true `RegisterValidator.Read` call sites. `DocumentationProjects`, `PinEdgeTests` and `RunnerContractTests` use `Parse`, which has no size limit. rule-matrix.md now says "`RegisterValidator.Read` reads each JSON file".
- **repair40R-IN-02:** D-44 is unchanged. A dated note under it corrects "reviewed" (the review came afterwards, in repair-40) and "passed the general limit" (it exceeded the limit). rule-matrix.md says "exceeded", and "backlog item 999.4 would store".
- **repair40R-IN-03:** backlog 999.4 names the round-28 code it makes obsolete. That is `RequireSize`/`SpansRegistry`/`SpansSizeLimit` and their doc comment, the `RegisterSizeLimitTests` spans cases (`Read_SpansRegistryAtCurrentSize_Parses` fails once the file shrinks), and the rule-matrix.md paragraph. It says that compressed text only slows the growth and that the snapshots are `contentBase64` (about 33 % overhead), not plain text.
- **repair40R-IN-04 (records only):** in the records, the 8 000 000-byte reason is now the headroom: 3 899 778 bytes, about ten round-23-sized rebinds. The `GeneratedSurfaceScanner` figure is recorded as a coincidence (characters of MSBuild target XML). The records also note that `asset-pipeline/evidence.cjs` `document()` reads the same file with an 8 MiB cap.
- **Left in code:** the `SpansSizeLimit` doc comment (`RegisterValidator.cs:65-70`) keeps the old wording ("full text", "matches" the XML limit, "removes the growth"), because this round may not change C#. Backlog 999.4 names it.
- **Checks** (no game window): `current-replay`, `ac08-bindings` and `asset-bindings` `--check` PASS with unchanged values (`sourceInputsSha256 6216b65b057a…`; `rows=714 checked=396 callers=6 repositorySha256=a4fde74033cc…`; `modules=423 valid=180`); `edge-check.cjs 7` exit 0, expected 168, no `EDGE_`; `check.cjs --list` exit 0.
- **Disk:** the permissions run's 54 build fixtures were deleted one at a time after it. D: reached 19.9 GiB at the end of the run, 0.1 GiB under the minimum, while the check lock blocked cleanup. D: 23 GiB and C: 10.4 GiB free at the end.
- **Next:** the repair-41 review (`.local/temp/phase07-review/repair-41/request.json`), then the fresh full selected-set run (Run 13).

## Phase-end Task 2 (2026-12-06): repair round 30 (repair-41 review), reviewed clean in repair-42

The repair-41 review (`.local/temp/phase07-review/repair-41/R.md`, standard, at 99eee1c) found every repair-40 fix in place and raised one info item. Records only (07-RENDERED-EVIDENCE.md, this file, the D-44 note in 07-CONTEXT.md); no C# or test change, no rebind, no game window and no test run. Full record: 07-RENDERED-EVIDENCE.md "Repair round 30".

- **repair41R-IN-01:** summary sentences said that all five repair-40 findings were in the records and repaired, but repair40R-IN-04 mainly targets the `SpansSizeLimit` doc comment, which round 29 left unchanged. They now say four were fixed in full and IN-04 in the records only, with the comment left for backlog 999.4: the evidence status paragraph and round-29 opening, the D-44 note (corrected in place and marked; D-44's text unchanged), and this file's round-29 opening and IN-04 bullet and round-28 Fix bullet. No other record claims the comment was fixed.
- **Checks** (no game window): `current-replay`, `ac08-bindings` and `asset-bindings` `--check` PASS with unchanged values (`sourceInputsSha256 6216b65b057a…`; `rows=714 checked=396 callers=6 repositorySha256=a4fde74033cc…`; `modules=423 valid=180`); `edge-check.cjs 7` exit 0, expected 168, no `EDGE_`.
- **Next:** the repair-42 review (`.local/temp/phase07-review/repair-42/request.json`), then the fresh full selected-set run (Run 13).

## Phase-end Task 2 (2026-12-06): repair-40 to repair-42 merged, repair rounds 28 to 30 closed

- **Review:** repair-42 (99eee1c..bb626d4, `clean`, standard depth) resolved repair41R-IN-01 with no finding.
- **Merge:** the repair-40 to repair-42 reviews are merged verbatim into 07-REVIEW.md with their dispositions, together with the Run 11, Run 12 and repair round 28 record and the repair-40 to repair-42 requests. All 6 findings (P3 6) are fixed and were accepted by the next round; the `SpansSizeLimit` doc comment of repair40R-IN-04 stays with backlog 999.4. So the repair cycle of repair rounds 28 to 30 closed clean at the reviewed HEAD bb626d4; the ledger front matter binds `revision` bb626d4 (`rounds` 47, `repair_rounds` 42, `files_reviewed` 205 with the 3 new code paths of repair round 28, repair-round findings P1 1, P2 11, P3 66, total 78, open 0). `.local/temp/phase07-review.json` names the merge commit. Full record: 07-RENDERED-EVIDENCE.md "Repair-42 review and merge".
- **Next:** the fresh full selected-set run (Run 13) at the merge commit, then `edge-check.cjs 7`.

## Phase-end Task 2 (2026-12-06): Run 13 passes apart from the declared rows

Run 13 (`4bdc0420-5a3a-4576-9b45-c2c2f13ff3af`, revision 8910d73, `--phase-end --phase 7`, 19 954.6 s, summary SHA-256 `9de11d85…d966b`) ran the same 196 rows as Runs 1, 8 and 10: 187 passed, 9 failed, 0 blocked. The nine failures are the declared rows with their signatures; no row failed or was blocked outside them. All Phase 7 solo, LAN, headless and UIH rows, both Critical smoke cases, every Phase 6 rendered regression and all 18 `phase06.inspection` rows in one hub launch passed (F58, still with no byte count). `phase07.headless.repairs` (F59) and `verification.register` (F61, under the D-44 limit) passed. `asset-pipeline.content.census` passed with all 19 census stderr logs empty, which proves nothing about the intermittent F60. Full record: 07-RENDERED-EVIDENCE.md "Run 13: fresh full selected-set run".

- **Checks:** `edge-check.cjs 7` after Run 13: exit 0, expected 168, no `EDGE_` message. Allowances within 2 % of Runs 10 and 12; none changes.
- **Cited-report deletion (creator decision, 2026-12-06):** D: had 27.45 GiB free and the run needs about 29 GiB. The creator allowed deleting reports that records cite, with `workspace-cleanup.cjs --apply --path`, one entry at a time, only for `.local/runs/` reports created before Run 1 (`40c5afc3-…`, 2026-12-02T23:17:49Z) whose results are in committed records and that no later command in this task reads, oldest first until about 35 GiB. No pre-Run-1 report is named by a run from Run 1 on, and gameplay-checks and lan-checks had none before Run 1. Deleted: 639 folders (179 game-tests, 7 asset-pipeline, 453 verification), 7.58 GiB, created 2026-12-01T05:47Z to 2026-12-02T09:32Z, every invocation exit 0; IDs in `.local/temp/phase07-end/r13-cited-deleted.txt`. D: 27.45 to 35.04 GiB; 157 older folders (about 32.6 GiB) kept.
- **Disk:** D: 35.0 GiB at the start, 7.0 GiB lowest at the end of the run (312 verification build fixtures left), below its 20 GiB minimum; nothing failed on space. C: 10.5 GiB lowest. Afterwards Run 13's 364 build-copy entries (the fixtures, 16 `imported-game` folders and the asset export/publish/portable/source/templates/proof-build/package folders) were deleted one at a time; its report, logs and images stay. D: 26.3 GiB, C: 10.4 GiB.
- **Correction:** the Run 11 record said 20 census stderr logs; its report holds 19, as Run 13's does.
- **Step 9:** 07-RENDERED-EVIDENCE.md now has "Final selected-set result" (Run 13 is the final selected-set run), "Pending judgments" (J1–J5 with image folders and agent notes, nothing judged) and "Owner-7 reconciliation" (47 IDs: 32 required rows pass in Run 13, the 12 release rows go to Phase 10 under D-20 without credit, the 3 four-player variants are planned without credit), plus the AC-48 and B-18 lines. The plan's checks print `FINAL_ACCEPTED 196 owner7=32`, `ALLOWANCES_OK 17` and `RECONCILED 47`; the three binding `--check` modes pass unchanged. Open point for the creator: the catalog gives the four-player variants owner 10, while 07-28 and the plan say owner 11 (D-49); no credit depends on it.
- **Next:** Task 3, the creator's judgments on Run 13's images (blocking-human checkpoint).

## Task 3 (2026-12-06): creator judgments accepted

The orchestrator presented J1–J5 from Run 13 (game-tests `4bdc0420-5a3a-4576-9b45-c2c2f13ff3af`, revision 8910d73; hub report `af89dfba-17ef-45f7-97f1-d542ccf9ae9f`) in one batch. It pointed the creator to 14 images, each with the agent's observation, and the full capture folders were available:

1. `draw-window-stash-1` (J3): the stash window is translucent.
2. `draw-people-roles-10` (J3): a floating `Survivor 8` label, a cut top row and a wide pale scrollbar.
3. `draw-sales-quote-11` (J3): the sales quote.
4. `draw-sites-panel-14` (J3): the `Orders` heading uses a heavier typeface.
5. `draw-main-status-20` (J3): the repair button looks enabled at full health.
6. `draw-night-cue-24` (J3): the night cue reads `o Nightfall`.
7. `draw-danger-spectator-28` (J3): the spectator labels fill their buttons.
8. `guest-1/draw-purchase-full-guest-1-1` (J4): the LAN purchase with the Fireside full.
9. `host/draw-sites-completed-host-5` (J4): the `P1 · You` tag sits behind a tree.
10. `asset-pipeline.UIH.UI-FORMS-CONTROLS.error-show-error` (J2): the inspection error text is clipped, and the title shows `ù`.
11. `asset-pipeline.UIH.UI-FORMS-CONTROLS.long-text-reach-last-control` (J2): the long text.
12. `rendered.hub-smoke-category-0` (J1, P2): the preview's feet are cut off.
13. `rendered.hub-smoke-death-step` (J1, P4): the death step shows a speck.
14. `draw-stash-withdrawal-12` (J5): the Phase 6 stash withdrawal.

The creator replied **"All good"** (verbatim, 2026-12-06). The orchestrator recorded this as `accept` for J1 to J5 and every item, with no repairs and no deferrals. 07-RENDERED-EVIDENCE.md now has "Creator judgments", which holds a verdict per item and per shown image (with SHA-256 prefixes), the folders that were available, and the reply verbatim. The record does not claim that the creator opened every capture in those folders. "Pending judgments" is marked resolved, and the 17 owner-7 credit cells that read "judgment pending" now name the accepted item. No listening verdict is claimed (A-15). The plan asks for no decision ID for image judgments, so no D-45 was added to 07-CONTEXT.md.

## Plan close (2026-12-06)

**Results.**
- Final selected-set run: Run 13, `4bdc0420-5a3a-4576-9b45-c2c2f13ff3af`, revision `8910d73b80838047a917094d0735db4303fabe86`, summary.json SHA-256 `9de11d85c33745474cd83660dc75aa843861347fb1a153ef08186429485d966b`. 196 selected: 187 passed, 9 failed and 0 blocked, and 155 omitted without credit.
- The nine failures are the declared rows, each with its declared signature: `asset-pipeline.runner.prelaunch-source` (`unrelated-passing-case`); `audio.feasibility` and `media.conversion` (`CAPTURED_ROOT_REQUIRED`); `media.scale`, `bodies.b-wide`, `bodies.complete-fit` and `buildings.defense-state` (`CHILD_FAILED`); `export.profile` (`RESOURCE_MISSING`); and `export.layout` (`EXPORT_SOURCE_CASE`).
- All 32 required owner-7 rows pass. The 12 release rows go to Phase 10 (D-20), and the 3 four-player variants are planned. None of them gets credit.
- Every earlier run (Runs 1 to 12), with its invocation, revision and failure history, is in 07-RENDERED-EVIDENCE.md. That file is append-only.

**Window-free checks at b5a6e6a (2026-12-06, before the close commit):**
- `edge-check.cjs 7`: exit 0, `"expected": 168`, no `EDGE_` message.
- `check.cjs --list`: exit 0.
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 30 changed, 41 added; sourceInputsSha256 6216b65b057a…`.
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- `ac08-bindings.cjs --check`: `PASS ac08-bindings b5a6e6aa8e0f rows=714 checked=396 sourceStages=25 callers=6 repositorySha256=a4fde74033cc…`.
- The plan's Task 2 gates: `FINAL_ACCEPTED 196 owner7=32` and `RECONCILED 47`.

No game window opened, no rendered or full run was started, and no build ran.

### Deviations (plan close)

- **[Orchestrator direction] Task 4 Steps 2 to 7 were not run.** These are How to reproduce, local `--pr`, the hosted Basic game checks, the PR description and `gh pr ready`, the readiness record and task-end cleanup. Phase verification runs first, by a separate verifier. Draft PR #18 (https://github.com/Sebreiro/kingdom-zombies-game/pull/18) stays in draft and is not merged. Run 13's report and images stay on disk for the verifier. Task 4's acceptance criteria (the readiness lines, `isDraft` false, an empty cleanup dry run) are therefore not met in this plan. They pass to the orchestrator and the step after verification.
- **No decision ID for the judgments.** The plan records the creator's verdicts in "Creator judgments", not as a D-xx, so 07-CONTEXT.md is unchanged.
- **[Rule 1 - records] Two record corrections found by the plan's Task 1 check.** Re-running the check failed on two earlier records, so both were corrected in 07-RENDERED-EVIDENCE.md, each with a dated correction note:
  - The Run 12 marker read `failed`, but its report's mode is `case`. The marker now reads `case`.
  - Run 8's F58 row said seven `UI-COLLECTIONS` rows were blocked; there were eight. The note lists all ten blocked IDs, which all pass in Run 13.

  The check now prints `RUNS_RECORDED 13`. The known-failures check prints `KNOWN 9`, not the plan's 10, because `content.census` was not declared after the creator-approved repin (orchestrator direction, 2026-12-03; see "Pre-run declarations").

### Hand-offs

- **Phase verifier:** read 07-RENDERED-EVIDENCE.md ("Final selected-set result", "Owner-7 reconciliation", "Creator judgments") and the kept Run 13 report `.local/runs/game-tests/4bdc0420-5a3a-4576-9b45-c2c2f13ff3af/` (with hub report `.local/runs/asset-pipeline/af89dfba-17ef-45f7-97f1-d542ccf9ae9f/`).
- **After verification (orchestrator):** Task 4 Steps 2 to 7. These are How to reproduce, `check.cjs --pr` under the 07-01 baseline rule, both hosted jobs on one SHA, the PR body and the ready transition when every A-14 condition holds (never merge), the readiness lines and task-end cleanup.
- **Open point carried:** the catalog gives the three `phase07.lan.*.four-player` variants owner 10, while 07-28 and the plan name owner 11 (D-49). No credit depends on it. *Resolved 2026-12-07 by 07-CONTEXT D-45:* the catalog now gives them owner 11, and the 07-31 checks print the same `FINAL_ACCEPTED 196 owner7=32`, `ALLOWANCES_OK 17` and `RECONCILED 47`.
- **Phase 8, 9, 10, 11, 12:** as in the plan's "Hand-offs to later plans and owners". Phase 9 owns the listening verdicts, Phase 10 the twelve release rows, and Phase 11 the four-player LAN (07-CONTEXT D-45), admission and timing, the 05-CONTEXT D-46 gates and the eight recipe rows.

## Task 4 (2026-12-07): pull request readiness

Task 4 Steps 2 to 6 ran after phase verification passed (b51ac9b, re-verified at 50ca1d1 after the D-45 and D-46 close-out). Step 1 (the creator judgments) ran on 2026-12-06. Step 7 (task-end cleanup) is left to the orchestrator.

**Results.**
- Review ledger: the repair-43 review (close-out f3ff723 and c4900c8; three P2 and three P3 findings, all fixed in 25f43c0 and accepted in repair-44) and the repair-44 review (re-verification and records round 31; one P3, repair44R-IN-01, fixed in 7265789 without a later round) are merged into 07-REVIEW.md. Front matter: 49 rounds, 44 repair rounds, `findings_repair_rounds` total 85, open 0; the `revision` binding stays at the clean repair-42 closure bb626d4.
- How to reproduce: appended to 07-RENDERED-EVIDENCE.md and copied into the PR description.
- Tested revision: d2f6a23674c12a62255a3edc13271b5a996c6ade (`docs(07-31): record reproduction steps`).
- Local `node src/godot-game/tools/game-tests/check.cjs --pr`: invocation `dd29ee63-c24a-42a1-8bff-d5544d59e50c`, clean tree, exit 0, PASS 4/4 (`basic.strict-build`, `basic.repository`, `basic.pure`, `basic.headless`); summary.json SHA-256 `f68ee451eb8922ddd3da28581befe3c203bfaca30f7d78e9d71d3fb7a6ed9d27`.
- Hosted "Basic game checks" run 47745492065 (attempt 1, no rerun) on d2f6a23: `Basic game checks (windows-2025)` success (job 146386218643) and `Basic game checks (ubuntu-24.04)` success (job 146386218382).
- PR #18: description replaced with `gh pr edit 18 --body-file .local/temp/phase07-end/pr-body.md`, then `gh pr ready 18` (GitHub `ready_for_review` at 2026-12-07T03:58:50Z). `isDraft` false, `state` OPEN, `mergeable` MERGEABLE. Not merged, and auto-merge not enabled.
- `.local/temp/phase07-review.json` (ignored) names the final tested revision d2f6a23, `reviewedSource` 25f43c0 and the repair rounds repair-1 to repair-44.
- Run identities kept from the plan close: Run 13 `4bdc0420-5a3a-4576-9b45-c2c2f13ff3af` at 8910d73, summary.json SHA-256 `9de11d85c33745474cd83660dc75aa843861347fb1a153ef08186429485d966b`.

### Deviations (Task 4)

- **[Readiness condition not met literally] Not only `.planning/` differs between the hosted SHA and Run 13's revision.** f3ff723 (D-45, after Run 13) changed `catalog.json` (owner and rationale of three `planned` rows that no run selects), `catalog.test.cjs` (the matching expectation, which the local and hosted `--pr` ran and passed in `basic.repository`) and the header comments of `phase07-lan.cjs` and `phase07-headless-lan.cjs`. repair-43 reviewed them, and 07-VERIFICATION Gate 1 found no change to game behaviour, selection or a required row. The plan's `READY_RECORDED` check reports `UNTESTED_CHANGE` for these four files. The PR was marked ready on orchestrator direction, with the deviation recorded in 07-RENDERED-EVIDENCE "Pull request readiness". `gh pr ready 18 --undo` reverts it if the creator does not accept it.
- **[Orchestrator direction] Step 7 (task-end cleanup) not run.** `.local/runs` and `.local/temp` are kept; the orchestrator runs `workspace-cleanup.cjs` and removes the worktree.
- **[Commit naming]** The plan's Step 3 commit name `docs(07-31): record creator judgments and reproduction steps` became `docs(07-31): record reproduction steps`, because the judgments were already committed in 673c69c.

### Hand-offs (Task 4)

- **Orchestrator:** Step 7 task-end cleanup (stop owned processes, `dotnet build-server shutdown`, `git fetch --prune`, the cleanup dry run and `--apply`, the user `PATH` check), then worktree removal per "Continuation". Decide whether the f3ff723 deviation needs the creator's explicit acceptance.
- **Phases 8 to 12 and backlog:** unchanged from "Hand-offs" above; the PR description lists them with owners.

## Continuation

- Worktree: `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development`
- Branch: `feature/07-camp-economy-and-development`
- PR: https://github.com/Sebreiro/kingdom-zombies-game/pull/18 (ready for review since 2026-12-07, base `dev`, not merged)
- Removal comes after phase verification and Task 4's remaining steps. Run it from another checkout whose cleanup tool supports `--remove-orphan` and whose `.gitignore` lists `.local/`. First empty this worktree's `.local/runs` and `.local/temp` (Windows long paths), then run `node src/godot-game/tools/workspace-cleanup.cjs --apply --worktrees-only --remove-worktree <path>`. Never remove the worktree by hand without the creator's approval.

## Task-end cleanup

Not run, by orchestrator direction. The phase verifier reads Run 13's report and images. `.local/runs` and `.local/temp` are kept, and so are all reports from Run 1 on. No process was started in this session.

*Task 4 (2026-12-07):* still not run, by orchestrator direction; the orchestrator runs it after this record is pushed. This session ran only `check.cjs --pr` (finished, no game window) and `gh` commands; it started no game instance or watcher and deleted nothing. The `--pr` report `.local/runs/game-tests/dd29ee63-c24a-42a1-8bff-d5544d59e50c/` and `.local/temp/phase07-end/pr-body.md` are new task outputs.

## Self-Check: PASSED

- FOUND: c10c601, 6f65d3b, a5915ab, c317a81, d837c60, a286cc3, 6b22e15 (ancestors of HEAD)
- FOUND: src/godot-game/tools/asset-pipeline/prerequisites.test.cjs
- FOUND (plan close): 8910d73, 52e346d, b5a6e6a (ancestors of HEAD); `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md` with "Creator judgments"; Run 13 `summary.json` (SHA-256 `9de11d85…` matches the record); the 14 shown images exist with the recorded SHA-256 prefixes
