---
phase: quick-261130-nzg
plan: 01
subsystem: workspace-tooling
tags: [cleanup, disk-space, dotnet, path, worktrees, docs]
status: complete
requires: []
provides:
  - dotnet first-run opt-outs in every tool-built child environment (isolationEnv, --print-env, asset pipeline environment())
  - free-space line in every workspace-cleanup run
  - "## During a task" cleanup rule in docs/workflow/cleanup.md
affects: [docs/workflow, src/godot-game/tools]
tech-stack:
  added: []
  patterns: [fs.statfsSync free-space report, DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0 in isolation env]
key-files:
  created: []
  modified:
    - src/godot-game/tools/workspace-paths.cjs
    - src/godot-game/tools/workspace-paths.test.cjs
    - src/godot-game/tools/asset-pipeline/check.cjs
    - src/godot-game/tools/workspace-cleanup.cjs
    - src/godot-game/tools/workspace-cleanup.test.cjs
    - docs/workflow/cleanup.md
    - docs/workflow/ai-collaboration.md
    - docs/workflow/local-testing.md
    - docs/workflow/verification.md
    - docs/workflow/setup.md
decisions:
  - "Free-space minimums before heavy steps: 20 GiB on the checkout drive, 10 GiB on the user profile drive (C:)"
  - "WorkspacePaths.cs (C# Isolate) left unchanged: sha256-pinned in required-cases.json; C# fixtures inherit the opt-outs from isolationEnv through ProcessStartInfo.Environment"
  - "User Path rewritten with its original ExpandString kind and %USERPROFILE% form instead of expanded REG_SZ literals"
metrics:
  duration: "about 12 min (2026-11-30 16:39-16:51 UTC)"
  completed: 2026-11-30
actuals:
  tokens: 7300
  tasks: 3
  commits: 2
plan_head_before: 16163c997cdc610828c18c9ca98a258fa2105364
plan_head_after: 18845f6e31e7ebdc379ad8163e4f3d92f9455cc1
---

# Quick Task 261130-nzg: Disk cleanup and during-task cleanup rule Summary

Freed 12.1 GiB on D: and 5.3 GiB on C:. Removed all linked worktrees, 17 merged/closed local branches and 87 dead user `Path` entries. Stopped the .NET first run from writing the user `Path`: `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0`, `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` and `DOTNET_NOLOGO=1` are now set in every tool-built dotnet environment. Added a `## During a task` cleanup rule with free-space minimums.

## Free space

| Drive | Before (Step A) | After Task 1 | Final (after Task 3 cleanup) | Gain |
| --- | --- | --- | --- | --- |
| D: (checkout) | 111.0 GiB (119237218304 B) | 123.1 GiB (132224028672 B) | 123.1 GiB (132223385600 B) | +12.1 GiB |
| C: (user profile) | 7.7 GiB (8221745152 B) | 13.0 GiB (13992337408 B) | 13.0 GiB (13981483008 B) | +5.3 GiB |

Step A also recorded `dev` = `origin/dev` = `16163c997cdc610828c18c9ca98a258fa2105364` after `git fetch --prune`, and `git merge-base --is-ancestor dev origin/dev` succeeded. `dotnet build-server shutdown` ran before deletions.

## Task 1: Machine and checkout cleanup (not committed)

### Step B: legacy `.phaseN` folders (`workspace-migrate.cjs`, dry run exit 0, no refusal; `--apply` exit 0)

| Item | Size | Action |
| --- | --- | --- |
| `.phase1/tools/linux-vm` | 8.2 GB | deleted (a later phase recreates it under `.local/tools/linux-vm`) |
| `.phase1/cache/phase4-exports` | 1.1 GB | deleted (duplicate of verified `.local/downloads/export-templates`) |
| `.phase1/packages` | 575.8 MB | deleted (duplicate NuGet cache) |
| `.phase1/tools/Godot_v4.7.2-stable_mono_win64` | 257.3 MB | deleted (duplicate of `.local/tools/godot`) |
| `.phase1/cache/Godot_v4.7.2-stable_mono_win64.zip` | 111.2 MB | deleted (duplicate of `.local/downloads/godot`) |
| `.phase1/http-cache` | 59.6 MB | deleted |
| `.phase1/cli-home` | 36.0 MB | deleted |
| `.phase1/cache/SHA512-SUMS.txt`, `game.packages.lock.json`, empty `dotnet-home` | <10 KB | deleted |
| `.phase1/tools/linux-prep` | 397.7 MB | **kept, moved** to `.local/downloads/linux-prep` |
| `.phase1/feed` | 3.3 MB | **kept, moved** to `.local/nuget/feed` |
| `.phase1`, `.phase2`, `.phase3`, `.phase4` | empty | pruned by the tool |

### Step C: build outputs and scratch (`workspace-cleanup.cjs --build` dry run matched the CONTEXT inventory exactly; `--apply --build` exit 0)

| Item | Size | Action |
| --- | --- | --- |
| `.local/temp`, `.local/locks` | ~1 MB, empty | deleted |
| `.planning/tmp/*.json` (10 phase-4 probes) | <1 MB | deleted; empty folder removed with `find -empty -delete` |
| `src/core/{bin,obj}`, `src/multiplayer-abstractions/{bin,obj}` | ~2 MB | deleted; folders had 0 tracked and 0 remaining files, empty dirs removed |
| `tests/phase1/{bin,obj}` | 29 MB | deleted; `tests/` removed (empty) |
| `tools/code-rules/{bin,obj}` | ~1 MB | deleted; `tools/` removed (empty) |
| `src/godot-game/.godot` | 9 MB | deleted |
| `.local/downloads` (1692 MB), `.local/nuget` (584 MB), `.local/tools` (364 MB) | 2.6 GB | **kept** (shared caches) |

### Step D: worktrees

| Worktree | Size | Route | Result |
| --- | --- | --- | --- |
| `.claude/worktrees/hopeful-austin-f6bc67` (detached 88953aa) | 1423 MB | tool: `removable (clean and pushed)` | removed by `--apply --worktrees-only --remove-worktree` (exit 0) |
| `D:/GitWorktrees/KingdomZombies/kz-06-survivors-inventory-and-combat` (orphan) | 4 KB | tool: `orphan` | removed by `--remove-orphan` (`no files remain`) |
| `.claude/worktrees/eager-ellis-f3c86f` (detached 5f68ae8) | 305 MB | by hand (tool marks it `keep`; creator approved) | live checks: HEAD `5f68ae8c43ca3d67776cd3d2f190aed219832eb5` = tip of `fix/04-godot-docs-project-policy`; PR #10 MERGED with that `headRefOid`; `git status --porcelain` empty. Ignored entries deleted with `fs.rmSync` (each inside the worktree, no `.git` at any depth): `.phase1/` 22 MB, `src/core/bin` 1 MB, `src/core/obj` 1 MB, `tests/phase1/bin` 26 MB, `tests/phase1/obj` 4 MB, `tools/code-rules/bin` 1 MB, `tools/code-rules/obj` 1 MB. Then `git worktree remove` **without `--force`** succeeded (exit 0) |

`git worktree prune` ran. `git worktree list` shows only the main checkout, and `D:/GitWorktrees/KingdomZombies` has no children. The empty `D:/GitWorktrees/KingdomZombies` and `.claude/worktrees` folders were left in place.

### Step E: local branches

Every candidate passed the containment gate, and none had an OPEN PR. No remote branch was deleted: `origin/feature/261123-orf-worktree-removal-failure` and `origin/feature/261123-tfx-test-fixture-cleanup` remain on the remote. Each tip can be recovered with `git branch <name> <sha>` until git gc.

| Branch | Tip SHA | PR (state) | Gate route | Command |
| --- | --- | --- | --- | --- |
| claude/eager-ellis-f3c86f | 5428da86b6dc753d43472ea8460acb997d7e15dd | none | ancestor of `origin/dev` | `-d` |
| claude/hopeful-austin-f6bc67 | 5428da86b6dc753d43472ea8460acb997d7e15dd | none | ancestor of `origin/dev` | `-d` |
| claude/quizzical-blackburn-35f367 | 88953aad1e7d7b6e8855e53c3692bdeeffe1ed29 | none | ancestor of `origin/dev` | `-d` |
| feature/02-playable-foundation | 981a4b6ebdf950c043234925f08c735813c7b42e | #3 MERGED | tip = PR `headRefOid` | `-D` |
| feature/03-four-player-lan-foundation | 7d1b5df43762b0da2c139875f3c5db1a7f6dfb1e | #4 MERGED | tip = PR `headRefOid` | `-D` |
| feature/04-asset-production | 3ded4d4cca4be37fa9117ede7351c82e89fd38c2 | #5 MERGED | tip = PR `headRefOid` | `-D` |
| feature/05-ci-and-repeatable-game-testing | 84b538e027979ac3233b8d1062f400026e6617d7 | #15 MERGED (also #11 MERGED, other oid) | tip = #15 `headRefOid` | `-D` |
| feature/06-survivors-inventory-and-combat | 51d4dc256054bdeb48f5ae34c9e7128b5c358ec3 | #16 MERGED | tip = PR `headRefOid` | `-D` |
| feature/261114-we2-phase-pr-lifecycle | 2afe09e50f64fb03554fbeef5ba0cb4c8d3cf1b8 | #2 MERGED | tip = PR `headRefOid` | `-D` |
| feature/261119-15c-agent-cleanup | 261e6b9da236408cbc60ab2aa649047200245f82 | #7 MERGED | tip = PR `headRefOid` | `-D` |
| feature/261123-ltj-local-folder | a1248e8bcf5d7cf573061603cfe0511f26369a38 | #12 MERGED | tip = PR `headRefOid` | `-D` |
| feature/261123-orf-worktree-removal-failure | f170a7a7e703259efc348e3e8f0829a6eb980cf9 | #14 CLOSED | tip = PR `headRefOid` (also in `origin/feature/261123-orf-...`) | `-D` |
| feature/261123-tfx-test-fixture-cleanup | a5954aa66950067445506f8b464e8dbdd5c24a39 | #13 CLOSED | tip = PR `headRefOid` (also in `origin/feature/261123-tfx-...`) | `-D` |
| feature/quick-repository-layout | 1f6ecbe0ba5609e9324501543675e4c7228e20bd | #6 MERGED | tip = PR `headRefOid` | `-D` |
| fix/04-audio-heldout-playback | f80cb1585375d1364c63920d7205335136089ae6 | #9 MERGED | tip = PR `headRefOid` | `-D` |
| fix/04-godot-docs-project-policy | 5f68ae8c43ca3d67776cd3d2f190aed219832eb5 | #10 MERGED | tip = PR `headRefOid` | `-D` |
| fix/04-import-cwd-race | a533bd84fd5c9f93fdb89007b4324d9a10b09157 | #8 MERGED | tip = PR `headRefOid` | `-D` |

**Kept branches:** `dev`, `main`, `archive/05-scope-amendment`, `feature/261130-nzg-disk-cleanup`. No branch failed the gate.

### Step F: user Path

- Before: 90 entries, registry kind `ExpandString`. There were 3 real entries (`%USERPROFILE%\AppData\Local\Microsoft\WindowsApps`, `%USERPROFILE%\.dotnet\tools`, `D:\Soft\GameEngines\Godot`). The other 87 entries were task-folder `.dotnet\tools` entries: 70 under `D:\GitWorktrees`, the rest under `.phase1`, `.claude\worktrees` and `.local\temp\phase05-*`. No entry was unclassifiable.
- **Backup:** `D:\EnvVariables\path-backup-2026-11-30.txt`. Line 1 holds the kind, line 2 the raw unexpanded value, then one entry per line (90 entries, confirmed).
- After: 3 entries in the original form, `ExpandString` kind kept. `WM_SETTINGCHANGE "Environment"` was broadcast (`SendMessageTimeout` returned 1). Shells that were already running keep their old Path until restarted.

### Step G: C: caches (all deleted with `fs.rmSync`; none locked)

| Target | Size | Result |
| --- | --- | --- |
| `AppData\Local\Temp\claude\2f9bfa137f666af9` (old session dir, 2026-11-27) | ~1 MB | deleted |
| `AppData\Local\npm-cache` | 431 MB | deleted |
| `.nuget\packages` | 727 MB | deleted |
| `AppData\Local\NuGet` | 189 MB | deleted |
| `.codex\visualizations` | 1734 MB | deleted |
| `.codex\archived_sessions` | 599 MB | deleted |
| `.codex\.tmp` | 63 MB | deleted |
| `.cache\codex-runtimes` | 1773 MB | deleted |

Kept in `AppData\Local\Temp\claude`:
- `e89c243faecf3e0c` (current session, 78 MB): it holds the ~80 MB from the inventory.
- `bundled-skills`.
- `36e4aa1f457df6f1` (0 MB) and `bash-edit-diff` (1 MB): modified within the last 12 hours, so possibly a live session.
- 12 `cache-break-state-*.json` files (~70 KB in total): they are files, not session dirs, and the authorization covered session dirs only.

`C:\Users\User\.dotnet`, `.local/tools`, `.local/downloads` and `.local/nuget` were not touched.

### Step H

The Task 1 verify gate passed (exit 0). The dry run with `--build` printed `Dry run: 0 output(s) would be deleted`.

## Task 2: dotnet first-run opt-outs and free-space line (commit fe59a16)

- `workspace-paths.cjs` `isolationEnv`: adds `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH: '0'`, `DOTNET_GENERATE_ASPNET_CERTIFICATE: 'false'` and `DOTNET_NOLOGO: '1'` before `...extra`. They override inherited values, and callers can still override them. The three keys are appended to `ISOLATION_KEYS`, so `--print-env` exports them, and so does `export-profile.cjs`, which copies `ISOLATION_KEYS`.
- `asset-pipeline/check.cjs` `environment()`: the same three keys are added after it strips the inherited `DOTNET_*` keys.
- `workspace-cleanup.cjs`: new `freeSpace(root)` prints `Free space: checkout drive <n.n> GiB (<root>), user profile drive <n.n> GiB (<homedir>)` right after the header. If `statfsSync` fails it prints `Free space: unavailable (<code>)` and the run continues. USAGE gained one sentence.
- **RED observed:** `node --test workspace-paths.test.cjs workspace-cleanup.test.cjs` gave 43 tests, 40 pass, 3 fail. The failures were the dry-run free-space match, the `--print-env` opt-out lines and the new environment test.
- **GREEN:** 43/43 pass (workspace-paths 16/16 with one new test; workspace-cleanup 27/27). Exit 0, re-run after the docs commit with the same result.
- **WorkspacePaths.cs decision:** `src/godot-game/tests/verification/WorkspacePaths.cs` (C# `Isolate`) is unchanged. It is sha256-pinned in `verification/required-cases.json` (`repository-sources-17`), so editing it needs a manifest rebind and makes the Phase 1 rule suite an affected regression. It is also not needed: `ProcessStartInfo.Environment` starts from the parent environment, so C# fixtures that any runner starts inherit the opt-outs from `isolationEnv`, and manual sessions get them through `--print-env`.

## Task 3: during-task cleanup rule (commit 18845f6)

- `cleanup.md` gains `## During a task`, which covers:
  - minimums of 20 GiB on the checkout drive and 10 GiB on the user profile drive before heavy steps, checked with the cleanup dry run;
  - stop and report if cleaning cannot reach a minimum;
  - a per-iteration deletion table;
  - the latest-run-per-check rule;
  - the `--failed REPORT` exception, linked to shared-game-tests' phase-end procedure;
  - no deletion while a runner is active, deletion only inside `.local/`, `.planning/tmp/` and task scratch, `fs.rmSync`, and per-folder deletion mid-task.
- `## Processes and environment` now names the .NET first-run cause, the opt-outs and the user Path check. The cleanup command section notes the free-space line.
- `ai-collaboration.md` has a new bullet linking to `cleanup.md#during-a-task`.
- `local-testing.md` has the 2026-11-30 creator-approved amendment, the step 6 sentence and the rewritten first evidence sentence. `repair attempts until the task ends` no longer appears.
- `verification.md` line 15 is reworded with the amendment note. `Preserve earlier attempts` no longer appears.
- `setup.md` lists the three opt-outs among the isolation variables and says `--print-env` exports them.
- **Docs check:** `node src/godot-game/tools/verification/check.cjs --group docs` printed `PASS 36/36 selected obligations`, exit 0. The run summary was `.local/runs/verification/c553b429-d075-4c5e-9722-ffb2aa847762/summary.json`, revision `fe59a16`. The Task 3 doc edits were in the working tree; they are byte-identical to commit 18845f6. The local run folder was then deleted by the task-end cleanup.
- **Path control (real SDK):**

  | Check | Before the docs check | After the docs check |
  | --- | --- | --- |
  | `.local/temp/cli-home/.dotnet` | absent | present, with `10.0.404.dotnetFirstUseSentinel`, so the first run happened in a new CLI home |
  | `*.toolpath.sentinel` | — | none |
  | `aspNetCertificateSentinel` | — | none |
  | User Path count | 3 | **still 3** |

  The fix works against the real SDK.
- **Rule applied to this task:** `workspace-cleanup.cjs --apply --build` (exit 0) deleted the docs check's `.local/runs` (1 MB), `.local/temp` (11 MB) and `src/godot-game/{core,tests/verification,tools/code-rules}/{bin,obj}` (~36 MB). The dry run then printed `Dry run: 0 output(s) would be deleted` with the free-space line `checkout drive 123.1 GiB, user profile drive 13.0 GiB`.

## Deviations from Plan

**1. [Rule 1 - Correctness] User Path written with its original form and kind**
- **Found during:** Task 1 Step F
- **Issue:** The raw value stores `%USERPROFILE%\...` with kind `ExpandString`. The planned `[Environment]::SetEnvironmentVariable` call with expanded `C:\Users\User\...` literals would have changed both the form and the kind.
- **Fix:** Wrote it with `Set-ItemProperty -Type ExpandString`, keeping `%USERPROFILE%`, then broadcast `WM_SETTINGCHANGE` through `SendMessageTimeout`. The first broadcast attempt failed on shell quoting after the registry write had already succeeded. The retry returned 1. The read-back shows 3 entries.

**2. [Rule 3 - Blocking] Dangling junctions in eager-ellis `.phase1`**
- **Issue:** `.phase1/feed` and `.phase1/packages` were junctions to the main checkout's `.phase1`, which Step B had already deleted.
- **Fix:** Unlinked both junctions without following them, then ran `fs.rmSync` on the rest. The target folders no longer existed, so nothing outside the worktree was at risk.

**3. Claude temp scope:** I treated only directories as "session dirs". The `cache-break-state-*.json` files were kept (~70 KB), as listed in Step G.

**4. Empty `.planning/tmp/` folder:** the cleanup tool deleted its files but left the empty folder, so it was removed with `find -depth -type d -empty -delete`, the same as the legacy-layout folders.

**5. Docs-group verify not repeated after the commit:** the Task 3 gate's docs check ran once before the commit, on the identical content (PASS 36/36). The grep gates and Path count were checked separately and pass.

## Known Stubs

None.

## How to reproduce

From the checkout root in Git Bash:

```sh
export PATH="$PWD/.local/tools/node/node-v24.22.1-win-x64:$PATH"
# Tools tests (expect 43/43 pass: workspace-paths 16, workspace-cleanup 27)
node --test src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs
# Docs links, anchors and headings (expect PASS 36/36 selected obligations)
node src/godot-game/tools/verification/check.cjs --group docs
# User Path control after a dotnet run with a new CLI home (expect 3)
powershell -NoProfile -Command '([Environment]::GetEnvironmentVariable("Path","User") -split ";" | Where-Object { $_ }).Count'
# --print-env exports the opt-outs
node src/godot-game/tools/workspace-paths.cjs --print-env sh | grep DOTNET_
# Free-space line and nothing pending (expect "Dry run: 0 output(s) would be deleted")
node src/godot-game/tools/workspace-cleanup.cjs --build
# Machine state
git worktree list            # main checkout only
git branch --list            # archive/05-scope-amendment, dev, feature/261130-nzg-disk-cleanup, main
# Task-end cleanup of the check outputs
node src/godot-game/tools/workspace-cleanup.cjs --apply --build
```

To restore the old Path, use `D:\EnvVariables\path-backup-2026-11-30.txt`: line 2 is the raw value, and line 1 is its registry kind.

## Self-Check: PASSED

- FOUND: src/godot-game/tools/workspace-paths.cjs, workspace-cleanup.cjs, asset-pipeline/check.cjs, docs/workflow/cleanup.md
- FOUND: commit fe59a16, commit 18845f6 (both ancestors of HEAD)
- FOUND: D:\EnvVariables\path-backup-2026-11-30.txt (90 entries)

## Review fixes

Fixes for [261130-nzg-REVIEW.md](261130-nzg-REVIEW.md) (3 warnings, 3 info), in commits `fa1d847` (code) and `3104ca4` (docs) on `feature/261130-nzg-disk-cleanup`.

| Finding | Fix | Commit |
| --- | --- | --- |
| WR-01 report chains | `cleanup.md` "During a task" now deletes only bulky payload and keeps every report, summary, log, observation, image and completion file until task end, naming the readers: `gameplay-checks --complete` (initial + each repair report), LAN checks' failed reports, `game-tests --failed REPORT` / phase-end original report, and record citations. The "latest run per check" and "superseded run folders: delete" rows are gone. `lan-foundation-checks.md` and `shared-game-tests.md` needed no change; they now agree. | 3104ca4 |
| WR-02 hand deletion and lock scopes | New `workspace-cleanup.cjs --path <path>` (repeatable): only entries strictly inside the checkout's `.local/runs` or `.local/temp`; reuses `linkedComponent`, `hasTrackedFiles`, `isIgnored`, `keepReason` (`.git`/worktree at any depth, scan errors), `removeInside`, and the post-planning `findLock(root) ?? findSharedLock(root)` check (checkout, shared-root and legacy locks); any refusal deletes nothing; never touches worktrees or prunes. Not combinable with `--build`, `--worktrees-only`, `--remove-worktree`, `--remove-orphan`. The doc points at the command and names all three lock scopes; the `fs.rmSync` advice is removed. | fa1d847, 3104ca4 |
| WR-03 local-testing.md contradiction | Evidence paragraph rewritten: preserve reports and repair attempts until task end; during the task delete only superseded runs' bulky payload; at task end record and delete; link runs by recorded identities (revision, invocation, report hash). Duplicated "Then record their results…" sentence removed. Step 6 and the 2026-11-30 amendment note reworded to match; `verification.md` likewise keeps the amendment note. | 3104ca4 |
| IN-01 overridable guards | `isolationEnv` spreads `...extra` before `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH`, `DOTNET_GENERATE_ASPNET_CERTIFICATE` and `DOTNET_NOLOGO`; the test passes opposing `extra` values and its title now names the two builders it checks. | fa1d847 |
| IN-02 free-space line timing | `--apply` (full and `--path`) prints `Free space after cleanup: …` after deleting; docs and USAGE say the line follows the header (after Git and planning scans) and repeats after `--apply`. Tested. | fa1d847, 3104ca4 |
| IN-03 vague rows | The during-task table names exact entries from the tools' code: `export`, `publish`, `portable`, `source`, `templates`, `proof-build`, `*-package` (asset-pipeline `export.cjs`); `imported-game` (lan-checks `network.cjs`, game-tests suites); per-case `home`, `temp`, `cache`, `packages`, `http-cache` (asset-pipeline `environment()`); `.local/temp/lan-checks/{revision-control-*,stopped-control-*,controls/*}` and `.local/temp/gameplay-checks/controls/*`; `.local/temp/asset-pipeline/{lifecycle-red,compiled-proof,tdd,audio-candidates,audio-approved,audio-publication,audio-technical-*}`, keeping `audio-interface` until `--publish-interface` read it. The unbacked `.local/temp/build-*` row was dropped. | 3104ca4 |

Also: `ai-collaboration.md` bullet and the tools README row mention `--path`.

Results (Node 24.22.1):

- `node --test src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs`: exit 0, 45 passed, 0 failed (43 before plus two `--path` tests).
- `node src/godot-game/tools/verification/check.cjs --group docs`: exit 0, `PASS 36/36 selected obligations`.
- `git diff --check`: clean.
- Task-end cleanup: `.local/temp` first failed with EPERM because this checkout's MSBuild node and VBCSCompiler (TEMP in `.local/temp`) held it; `dotnet build-server shutdown` under `--print-env` isolation stopped them, then `--apply --build` deleted `.local/locks`, `.local/runs`, `.local/temp` and six `bin`/`obj` folders; the final dry run reports `0 output(s)`. Free space: D: 123.1 GiB, C: 13.0 GiB. User `Path` still holds 3 entries.

## Orchestrator close-out

- Re-verification after the review fixes returned `gaps_found` (7/8): truth 7 still quoted "keep only the latest run per check", which the orchestrator drafted in CONTEXT.md and the review fix WR-01 rightly removed because `gameplay-checks --complete`, the LAN checks and `game-tests --failed` read superseded reports. Accepted as superseded; no gap closure restores it.
- Commit f1fc73f: the 2026-11-30 amendment notes in `local-testing.md` and `verification.md` now say "requested by the creator" instead of "creator-approved" (the creator asked for the rule but has not reviewed the final wording), and the `*-package` row also credits `cases/export-portability.cjs`.
- At f1fc73f: `node --test src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs` exit 0, 45/45; `node src/godot-game/tools/verification/check.cjs --group docs` exit 0, PASS 36/36.
- Final cleanup: `dotnet build-server shutdown` under `--print-env` isolation, then `workspace-cleanup.cjs --apply --build` exit 0 (9 outputs); the dry run then reports 0 outputs. Free space: D: 123.1 GiB, C: 13.0 GiB. User PATH: 3 entries.
