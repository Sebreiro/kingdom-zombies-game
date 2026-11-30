---
phase: 261130-nzg-clean-repository-artefacts-worktrees-and
reviewed: 2026-11-30T00:00:00Z
depth: quick
files_reviewed: 10
files_reviewed_list:
  - src/godot-game/tools/workspace-paths.cjs
  - src/godot-game/tools/workspace-paths.test.cjs
  - src/godot-game/tools/workspace-cleanup.cjs
  - src/godot-game/tools/workspace-cleanup.test.cjs
  - src/godot-game/tools/asset-pipeline/check.cjs
  - docs/workflow/cleanup.md
  - docs/workflow/ai-collaboration.md
  - docs/workflow/local-testing.md
  - docs/workflow/verification.md
  - docs/workflow/setup.md
findings:
  critical: 0
  warning: 3
  info: 3
  total: 6
status: issues_found
---

# Quick task 261130-nzg: Code Review Report

**Reviewed:** 2026-11-30
**Depth:** quick, plus targeted reads of the diff `16163c9..HEAD` and the code it calls
**Files Reviewed:** 10
**Status:** issues_found

## Summary

Scope: commits fe59a16 and 18845f6. The code change is small and correct.
- `isolationEnv`, `--print-env` (`ISOLATION_KEYS`) and the asset-pipeline `environment()` now set `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0`, `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` and `DOTNET_NOLOGO=1`.
- `workspace-cleanup.cjs` prints free space through `fs.statfsSync`, and a failure there never fails the run.

I traced every `dotnet` spawn site under `src/godot-game/tools`. Each one gets its environment from `isolationEnv` or from the asset-pipeline `runner.environment`, so they all receive the new keys. The one exception is `export.cjs:547`, which also starts from `runner.environment` and sets the certificate key explicitly. `export-profile.cjs:117` copies `ISOLATION_KEYS` over `runner.environment`, which stays consistent. Nothing else reads `ISOLATION_KEYS`.

Tests: `node --test workspace-paths.test.cjs workspace-cleanup.test.cjs` gave 43 passed and 0 failed with Node 24.22.1. `git diff --check` is clean. The quick pattern scans found no secrets, dangerous calls, debug artifacts or empty catches. Every new doc link and anchor resolves to an existing heading: `cleanup.md#during-a-task`, `#record-evidence-before-deleting-it`, `#processes-and-environment` and `shared-game-tests.md#phase-end-procedure`.

The real defects are in the new "During a task" policy. It conflicts with other workflow docs and tools that still need superseded reports. It also tells agents to delete by hand with `fs.rmSync`, outside the cleanup command's safety checks, and its lock rule is narrower than the one the command enforces.

## Warnings

### WR-01: Deleting "superseded" runs during a task breaks report chains that other tools and docs still need

**File:** `docs/workflow/cleanup.md:60` (also `docs/workflow/local-testing.md:70`)
**Issue:** The new rule says "Keep only the latest run per check, plus every run a record cites". It carves out only the game-tests `--failed REPORT` input. Other documented procedures still need the initial and focused-repair reports after they are superseded:
- `docs/workflow/foundation-checks.md:64-71`: `gameplay-checks/check.cjs --complete CORE-REPORT RUNNER-REPORT RENDERED-REPORT REPAIR-REPORT` links "the initial rendered report and each focused repair in chronological order". It rejects "missing repair baselines", so deleting the superseded initial or repair report mid-task makes `--complete` impossible.
- `docs/workflow/lan-foundation-checks.md:56` still says "Preserve failed reports until task end". The amendment did not change this, so the two docs now contradict each other.
- `docs/workflow/shared-game-tests.md:22` step 4 says "keep its original report". The new text in `cleanup.md` claims to keep this only until the `--failed` rerun and the final pass are recorded. That is a narrower reading than step 4 states, and step 4 itself was not amended.

The escape clause "every run a record cites" cannot fix this. The completion record is generated after the reports would already be deleted.
**Fix:** Extend the carve-out in `cleanup.md` to every report that a later completion or closure command reads. For example: "Keep every report in an open completion chain (`gameplay-checks --complete`, lan-checks closure, `game-tests --failed`) until that command's output is recorded." Then amend `lan-foundation-checks.md:56` and `shared-game-tests.md` step 4 in the same way `local-testing.md` and `verification.md` were amended, so that each doc states one rule.

### WR-02: Hand deletion with `fs.rmSync` bypasses the command's safety checks, and the lock rule misses the shared and legacy locks

**File:** `docs/workflow/cleanup.md:62`
**Issue:** The rule says "Never delete while a runner, build or game from the same checkout runs: a file in `.local/locks/` or a live process ... Delete with Node `fs.rmSync` ... Delete per folder during a task: `--apply` deletes all of `.local/runs` and `.local/temp`."
- Agents therefore have to write their own deletion scripts. Those scripts skip everything `workspace-cleanup.cjs` enforces: the tracked-file and not-ignored-root refusal, the nested repository or worktree refusal, the scan-error keep, and the late lock re-check.
- The lock rule here names only the checkout's `.local/locks/`. The command, at `cleanup.md:112` and `workspace-cleanup.cjs:557` (`findLock(root) ?? findSharedLock(root)`), also blocks on the shared root's `locks/` folder (toolchain and desktop locks) and on the legacy `.phase1/check.lock` and `.phase2/desktop.lock`.
- In a linked worktree, the desktop lock of a rendered run lives in the shared root, not in the worktree's `.local/locks/`. Following this text literally can delete outputs while a rendered run from the same checkout is still running.

**Fix:** At minimum, name all three lock scopes in the sentence, matching `cleanup.md:112`. Better, add a scoped mode to the command that reuses `findLock`/`findSharedLock`, `removeInside` and the ignore and tracked checks, for example `workspace-cleanup.cjs --apply --path .local/runs/<tool>/<run>` (repeatable). Then the doc can point at the command instead of an ad hoc `fs.rmSync`.

### WR-03: The amended evidence paragraph in local-testing.md contradicts itself

**File:** `docs/workflow/local-testing.md:70`
**Issue:** The paragraph now reads: "...Record the results of superseded runs and repair iterations, then delete their local files during the task ... Then record their results and reproduction steps and delete the local files, as workspace cleanup requires. Link initial, focused repair and final selected-set runs."
- The second "Then record their results ... and delete the local files" now refers back to the superseded runs, which the previous sentence already deleted.
- "Link initial, focused repair and final selected-set runs" asks for links to runs that the paragraph has just deleted. Under `cleanup.md` "every run a record cites" is kept, so the paragraph also implies those runs must not be deleted.

The reader cannot tell which runs survive to task end.
**Fix:** Rewrite it as two separate steps:
- During the task, record each superseded run's results (identities, counts, failures), then delete it unless it is in an open completion chain (see WR-01).
- At task end, record the results and reproduction steps of the kept runs, then clean up.

Then state that links to deleted runs are recorded identities, not local paths.

## Info

### IN-01: Callers can still re-enable the new DOTNET_ guard keys, and the test title overclaims

**File:** `src/godot-game/tools/workspace-paths.cjs:124-127`, `src/godot-game/tools/workspace-paths.test.cjs:262-264`
**Issue:** The guard keys come before `...extra`, so an `extra` argument can override them. No current caller does this. The test comment says "whatever the parent says" and the title says "every dotnet child environment the tools build", but the test checks only `isolationEnv` and the asset-pipeline `environment()`. Hand-built environments such as `export.cjs:547` and callers that pass `extra` are not covered.
**Fix:** Spread `...extra` before the three keys, or assert that `extra` does not contain them. Alternatively, narrow the test title to the two builders it actually checks.

### IN-02: The free-space line is printed before `--apply` deletes anything, and after the planning scans

**File:** `src/godot-game/tools/workspace-cleanup.cjs:556`
**Issue:** With `--apply`, the reported free space is the value before deletion. To use the rule "If that cannot reach the minimum, stop heavy work" (`cleanup.md:45`), an agent must run a second dry run to see the result. The line also appears only after `git rev-parse` and the planning scans succeed, which can take minutes, and never on usage errors. "Every run first prints free space" (`cleanup.md:103` and USAGE) therefore slightly overstates when the line appears.
**Fix:** After an `--apply` run, print `freeSpace(root)` again, labelled "after cleanup". Alternatively, reword the doc to "Every run prints free space after its header".

### IN-03: Some delete rows in the during-a-task table are too vague for hand deletion

**File:** `docs/workflow/cleanup.md:52,55`
**Issue:** Two rows do not give exact locations:
- "Build-output subfolders of kept runs ... and source copies" does not say which folder names count as source copies.
- "Asset-pipeline scratch under `.local/temp`: audio, lifecycle, compiled-proof and tdd folders" does not give exact folder names or patterns.

Because these deletions are done by hand (WR-02), an agent has to guess the names. A wrong guess either deletes too much or leaves the disk full.
**Fix:** List exact relative globs, for example `.local/temp/audio-*` and `.local/runs/<tool>/<run>/source`. Better, encode them in the scoped cleanup mode suggested in WR-02.

---

_Reviewed: 2026-11-30_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: quick_
