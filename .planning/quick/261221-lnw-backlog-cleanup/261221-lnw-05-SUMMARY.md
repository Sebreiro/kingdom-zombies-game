---
phase: quick-261221-lnw
plan: 05
subsystem: verification-and-planning
status: complete
tags: [backlog-999.1, backlog-999.17, backlog-999.18, runner-options, renamed-identifiers, roadmap-backlog]
requires: ["261221-lnw-04"]
provides:
  - "verification/check.cjs rejects --timeout-ms and --inputs with USAGE unless KZ_PROOF_MUTATION is defined"
  - "runner.selection asserts the rejection and the fixture acceptance"
  - "docs/workflow/verification.md documents the 90 s case limit inside the 92 s outer limit"
  - "docs/architecture/repository-layout.md Renamed identifiers table (one old-to-current map)"
  - "ROADMAP backlog without 999.1, 999.2, 999.4, 999.13, 999.17; new 999.18"
affects: []
tech-stack:
  added: []
  patterns: ["fixture-only CLI options gated on the fixture's environment variable being defined"]
key-files:
  created: []
  modified:
    - src/godot-game/tools/verification/check.cjs
    - src/godot-game/tests/verification/RunnerContractTests.cs
    - docs/workflow/verification.md
    - docs/architecture/repository-layout.md
    - src/godot-game/tools/README.md
    - .planning/REQUIREMENTS.md
    - .planning/PROJECT.md
    - .planning/ROADMAP.md
    - .planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-RENDERED.md
    - .planning/STATE.md (uncommitted, for the orchestrator)
decisions:
  - "The fixture gate tests whether KZ_PROOF_MUTATION is defined (an empty string counts), not whether it is non-empty"
  - "Only --failed reads old case IDs; --review takes a code-review file, so the map's closing note names --failed only"
metrics:
  duration: "about 15 min"
  completed: 2026-12-22
estimate:
  tokens: 90000
  tasks: 3
actuals:
  tokens: 14000
  tasks: 3
  commits: 3
plan_head_before: 1d5fd07781016335240c2cf54446ab995b928082
plan_head_after: 15cf9252b7e63dc6f90fa5f2c5786bbe4fdba6ed
---

# Phase quick-261221-lnw Plan 05: Fixture-only runner options, renamed-identifiers map and backlog edits Summary

`verification/check.cjs` now refuses `--timeout-ms` and `--inputs` unless the runner's own fixtures set `KZ_PROOF_MUTATION`, and the 90-second case limit is documented. The layout page holds one old-to-current map of every identifier the task renamed. The roadmap backlog drops 999.1, 999.2, 999.4, 999.13 and 999.17 and gains 999.18 (analyzer review plus the `expectedDiagnostic` check).

## Commits

| Task | Commit | Description |
| ---- | ------ | ----------- |
| 1 | a4b21843 | `check.cjs` fixture-only gate; `runner.selection` test; `verification.md` 90 s / 92 s sentences (3 files) |
| 2 | f81dd66b | `### Renamed identifiers` table in `repository-layout.md`; `tools/README.md` links it (2 files) |
| 3 | 15cf9252 | TEST-09 reword, fifteen analyzers, renamed IDs in REQUIREMENTS 360 / Phase 11 / 999.3 / 999.14, five backlog sections removed, 999.18 added, RENDERED.md closure (4 files) |

## Gate Results

- Task 1 RED: before the `check.cjs` change the plan's node check printed `ACCEPTED --all,--inputs,src` and exited 1.
- Task 1 GREEN: the node check printed `FIXTURE_ONLY_OK`, exit 0. Pass.
- Extra: the `runner.selection` Node script, taken from the C# source and run with `node -e`, printed `SELECTION_REJECTED` with exit 0.
- `verification/check.cjs --list`: exit 0, no `DISCOVERY_*` diagnostic. Pass.
- Task 2: the "keep their identities" grep printed nothing (pass). The layout count was `9` (needs at least 9; pass). The link grep printed `tools/README.md:45`. Pass.
- Task 3: the heading grep printed only `ROADMAP.md:804 ### Phase 999.18`. The residue grep printed only REQUIREMENTS rows 464 and 465. The node check printed `BACKLOG_999_18_OK`. `git diff --numstat origin/dev` for RENDERED.md printed `2 0` (two lines added, none deleted). The STATE grep printed nothing. `git diff --stat -- .planning/STATE.md` showed one deleted line. All pass.
- Strict build (`basic.strict-build`): PASS 1/1 after Task 1 and again at the end of the plan.

## Dates and notes

- Date in the TEST-09 reword note and the RENDERED.md closure: **2026-12-22**.
- 999.17 item 3 was already resolved before this task: `local-testing.md` describes per-group selection, and "runner's declared inputs" appears nowhere. No edit was made.
- 999.17 item 4 (the lost `expectedDiagnostic` cross-check) now lives in backlog 999.18, part (2), with options A and B. `ProofProtocol.Record` and the analyzer tests were not changed.
- 999.18 cites "former 999.17 item 4" on purpose, as provenance. No live link points at a removed entry.
- **STATE.md is modified and not committed.** The `| Backlog 999.1 | ... |` deferred-items row is removed, for the orchestrator to commit.
- Kept on purpose (handoff): `lan-checks/catalog.cjs:19-20` history selection keys, `AssetPipelinePaths.cs:82` (`tools/phase2`) and `repository-layout.test.cjs:58` (legacy paths).
- 999.13 and 999.4 contained long lines with thin-space digit groups. A small throwaway Node script removed the 999.4, 999.13 and 999.17 sections. It cut each section from its heading to the next `### Phase` heading and first checked that each heading appeared exactly once. 999.1 and 999.2 were removed with `Edit`, and 999.18 was added with `Edit`. The ROADMAP diff is limited to those sections and the four ID swaps.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Accuracy] The closing note of the map names only `--failed`**
- **Found during:** Task 2
- **Issue:** The plan text said "`--failed` or `--review` with a report written before the rename stops with an unknown case ID". In `game-tests/check.cjs`, `--review` takes a code-review JSON file (`status`, `revision`, `reviewer`) and no case IDs, so that claim would be false.
- **Fix:** The sentence now says that `--failed` with a report written before the rename stops with an unknown case ID.
- **Files modified:** `docs/architecture/repository-layout.md`
- **Commit:** f81dd66b

**2. [Rule 2 - Coverage] `runner.selection` also checks that bad values still fail with the fixture variable set**
- **Found during:** Task 1
- **Issue:** The plan asked only for the two acceptance assertions under the fixture variable.
- **Fix:** Added `['--timeout-ms','0']` and `['--all','--timeout-ms','x']` rejections while `KZ_PROOF_MUTATION` is defined, then deleted the variable again. This proves the value validation still applies to fixture use.
- **Commit:** a4b21843

## For the final verification

- The `runner.selection` case itself runs in `verification/check.cjs --all` (group `runner`). Its Node script deletes `KZ_PROOF_MUTATION` first, so the result does not depend on the parent environment.
- The `docs` group checks the new anchor `repository-layout.md#renamed-identifiers`, and that link is used from `tools/README.md` and from the layout page itself.
- The `history` rebind gate should report exactly the one record `261208-1vt-RENDERED.md`, which is expected.
- `repository-layout.md` is in the residue gate's `--keep` list. Its table holds the old names on purpose.
- Known pre-existing failure: `edge-check.cjs 07` EDGE_TEST_MISSING E005-E011. This plan did not touch it.
- Cleanup: this plan's two `game-tests` runs, two `verification` runs, four temp folders, two workload logs and its scratch scripts were deleted, and `dotnet build-server shutdown` was run. Earlier plans' entries in `.local/runs/verification` and `.local/temp` from before 01:08 were left for task-end cleanup.

## Known Stubs

None.

## Self-Check: PASSED

- Commits a4b21843, f81dd66b and 15cf9252 are on HEAD (3 commits since 1d5fd077).
- `docs/architecture/repository-layout.md` contains `### Renamed identifiers`. `src/godot-game/tools/verification/check.cjs` contains `KZ_PROOF_MUTATION`. `.planning/ROADMAP.md` contains `### Phase 999.18`.
