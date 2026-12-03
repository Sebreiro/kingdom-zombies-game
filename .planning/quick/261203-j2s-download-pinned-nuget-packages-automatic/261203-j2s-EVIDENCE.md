# Quick Task 261203-j2s: per-task evidence

Paths are relative to the worktree root. `<shared>` is the main checkout's `.local` folder, found through the Git common dir.

## Task 1

### Starting state (2026-12-03)

- Branch feature/261203-j2s-nuget-auto-restore at f1d6344 (origin/dev c012a6c + planning docs). Precondition met: Node v24.22.1, dotnet 10.0.404, tracked tree clean.
- Free space before work: C: 12G, D: 50G (df -h).
- Shared root `<shared>` = main checkout `.local` (git common dir parent).
- Shared `nuget/packages`: dir mtime 2026-11-23 17:08:54.517794400 +0100; newest file 2026-11-23 17:08:54.5488008 (emptyfiles 4.4.0 .sha512); 1904 files.
- Shared `nuget/feed`: dir mtime 2026-11-13 18:02:56.373352400 +0100; newest file 2026-08-17 03:57:16 (Godot.NET.Sdk.4.7.2.nupkg); 4 files.
- Shared `nuget/global-packages`: absent at start.

### Commits

- `af1ccdb` feat(quick-261203-j2s): restore Godot packages from nuget.org into .local/nuget/global-packages (steps 1-7)
- `daa805f` build(quick-261203-j2s): pin the nuget.org Godot package hashes in the game lock (step 8)
- `c63fbf7` fix(quick-261203-j2s): keep the cleanup Git-failure test outside the checkout under isolation TEMP (deviation, see below)

### Step 1-7 local checks (before the first commit)

- `node --test` of workspace-paths, workspace-migrate, workspace-cleanup, export-guards and shared-files tests: 67/67 pass, 0 fail.
- `export-layout.cjs --self-test`: fail 0. `node --check` of scenarios.cjs, export.cjs, content.cjs: ok.
- Feed-helper grep gate (`feedPath|feedConfig|NuGetFeed|nuget\.feed|managedPackageArchive|godot-verified-archive` in `src`): 0 files.

### Step 8: lock regeneration

- Free space before: checkout drive D: 49.5 GiB, user profile drive C: 11.2 GiB (cleanup dry run).
- Isolation env: `NUGET_PACKAGES` = `<shared>/nuget/global-packages` (ends with `global-packages`); the folder was empty, so no stale `godot*/4.7.2/.nupkg.metadata` existed.
- `(cd src/godot-game && dotnet restore KingdomZombies.slnx --force-evaluate -p:NuGetAudit=false)`: exit 0, five projects restored.
- `git diff` named only `src/godot-game/game/packages.lock.json` (the other four lock files were rewritten with CRLF only; Git normalizes them to identical content, and they were restored with `git checkout -- <file>`). Lock diff lines:

```
@@ -9 +9 @@
-        "contentHash": "Utbu3S+af5/+SVRUlSZZJb2M52mcL3RbHl5sW6lmvRkG2klS/KFjZ+6ldAmOlp1mTqvxZ+5QsEvl/Dis7a4ZMA=="
+        "contentHash": "PeYESFlRxlmeClrPhlMINhVvt2HiKnx2Ux/FYA10rimDevHljji3/jmRZOMo9XDNQsZzPH4uQmDyPgQgzTFvAg=="
@@ -15 +15 @@
-        "contentHash": "7lbJgYB1o96H23sX0idzwhnY0DbRx0oJucYKP9xGQv5IcghlXUuxUv/xTMV+I1mW3Wh9uDdtuwtpwNurk2y7Fw=="
+        "contentHash": "EPvfayB7b7MrBNdASvy86jRS5AbM9dprkVivcRD80g+ngn2M8KAIrBQH4NhyQL+pwxni0xVnuqhD9AFpZeNQpw=="
@@ -21 +21 @@
-        "contentHash": "Pl2L2ppnXyDuiQ5tqp208/yFsdFUF3x+e81GOhZNLoaudaSOQ6p/Lf12/cUiDj2g/flI3Kdf+LYz+2MDs8/DtQ==",
+        "contentHash": "Fuf2rNvajla9N8Z+ksxsSIt326wsjpB2F2uZCtxkdfWIsApabCHy5fsE2EKxOlQ4NaINGdgMIv62D0n583qe1A==",
```

- `(cd src/godot-game && dotnet restore KingdomZombies.slnx --locked-mode --disable-parallel -p:NuGetAudit=false)`: exit 0.
- Shared `<shared>/nuget/global-packages` after restore: all four Godot packages have source `https://api.nuget.org/v3/index.json` and the toolchain.json contentHash; `verifyGodotPackages(toolchain, NUGET_PACKAGES)` passes.

### Step 9: editor-path proof (first verify command)

- Free space before: D: 49.1 GiB, C: 11.2 GiB. Default NuGet HTTP cache (`%LOCALAPPDATA%/NuGet/v3-cache`) before: 60 MB.
- Command: the first `<automated>` command of Task 1, run in a fresh Bash call from the worktree root without `--print-env` (no NUGET_*, KZ_SHARED_LOCAL or PHASE1_* variables were set in that shell; `env -u` removes them anyway).
- Tested revision: `daa805fa3954e6c93f8efa613c6b7ee65cd57ae3` (HEAD after the lock commit). Exit status: 0.
- Latest run directory: `.local/temp/editor-proof/run-20261203T135135Z-3279`; its `commit` file = `daa805fa3954e6c93f8efa613c6b7ee65cd57ae3`.
- Build log: `Build succeeded.`, `0 Warning(s)`, `0 Error(s)`, `Time Elapsed 00:00:09.29`; no NU1403 (no NU1xxx line at all).
- Copy's `.local/nuget/global-packages` (the folder its NuGet.config names, relative to itself) `.nupkg.metadata`:
  - Godot.NET.Sdk: source `https://api.nuget.org/v3/index.json`, contentHash `ZzETraZAWcCaNiuUtrYPt1Ud4C9VdSaDyUewr88uGjqYE4irALsGzbs+0ecTZzxtL1Co4QdkVjhOSqaN7MDgGw==`
  - Godot.SourceGenerators: source `https://api.nuget.org/v3/index.json`, contentHash `PeYESFlRxlmeClrPhlMINhVvt2HiKnx2Ux/FYA10rimDevHljji3/jmRZOMo9XDNQsZzPH4uQmDyPgQgzTFvAg==`
  - GodotSharp: source `https://api.nuget.org/v3/index.json`, contentHash `EPvfayB7b7MrBNdASvy86jRS5AbM9dprkVivcRD80g+ngn2M8KAIrBQH4NhyQL+pwxni0xVnuqhD9AFpZeNQpw==`
  - GodotSharpEditor: source `https://api.nuget.org/v3/index.json`, contentHash `Fuf2rNvajla9N8Z+ksxsSIt326wsjpB2F2uZCtxkdfWIsApabCHy5fsE2EKxOlQ4NaINGdgMIv62D0n583qe1A==`
- Marker check: 0 files under `%USERPROFILE%/.nuget/packages` newer than the run's marker (that folder's newest file is from 2026-12-01 20:05:18).
- HTTP cache note: with no NUGET_* variable set, the editor-path restore used the default NuGet HTTP cache in local application data, exactly as the real editor would; it grew from 60 MB to 63 MB during the proof. Scratch went to the run's own `tmp` (TEMP).
- Run payload: `checkout` 271 MB, `source.tar` 40 MB.

### Second verify command, attempt 1 (revision daa805f): failed, then fixed

- Tested revision `daa805fa3954e6c93f8efa613c6b7ee65cd57ae3`. Exit 1: the five-file `node --test` run reported tests 67, pass 66, fail 1. The failing case was `Git failures stop with exit code 1` in `src/godot-game/tools/workspace-cleanup.test.cjs`, a file this task had not changed (identical to origin/dev).
- Cause (pre-existing, environment-dependent): the verify command runs the node tests after `--print-env`, which sets TEMP to the checkout's `.local/temp`. The test creates its "outside any repository" folder under `os.tmpdir()`, so Git found the enclosing worktree and cleanup exited 0 instead of 1. Reproduced at that revision: with the isolation TEMP the single case fails (pass 0, fail 1); with TEMP/TMP/TMPDIR unset it passes (pass 1, fail 0).
- Fix (deviation, Rule 3, blocking the task's verify): commit `c63fbf7` sets `GIT_CEILING_DIRECTORIES` to the temporary parent for that test's duration. After the fix: `workspace-cleanup.test.cjs` with the isolation env 29/29 pass; the single case without the isolation TEMP still passes. The file has no hash binding (`sha256: null`, kind `outside-validator`, in required-cases.json).
- Commit: `c63fbf7` fix(quick-261203-j2s): keep the cleanup Git-failure test outside the checkout under isolation TEMP

### Second verify command, final run (revision c63fbf7): pass

- Free space before: not re-read between the fix and this run; the readings around it were D: 49.1 GiB / C: 11.2 GiB (before the first editor proof) and D: 48.4 GiB / C: 11.2 GiB (after this run).
- Command: the second `<automated>` command of Task 1, verbatim. Tested revision `c63fbf71f2f97b530fd10a8be6c040b26539bc36`. Exit status 0.
- Key lines:
  - `node --test` (workspace-paths, workspace-migrate, workspace-cleanup, export-guards, shared-files): `tests 67`, `pass 67`, `fail 0`.
  - `export-layout.cjs --self-test`: `tests 1`, `pass 1`, `fail 0`. `node --check` scenarios/export/content: ok.
  - Feed-helper grep gate: 0 files. Lock scope: only `src/godot-game/game/packages.lock.json` differs from origin/dev; 3 nuget.org contentHash prefixes in it.
  - Locked restore of KingdomZombies.slnx: exit 0. Strict solution build: `Build succeeded.`, `0 Warning(s)`, `0 Error(s)`.
  - `bootstrap.cjs --probe pins`: `"status":"pass"` (run `.local/runs/verification/fbe127d4-9252-436d-8df4-11e88d293cb9`); `pins-controls.json` holds 14 controls, all pass, including `extra-nuget-source:PINS_MISMATCH`, `missing-packages-folder:PINS_MISMATCH` and `stale-package-bytes:PACKAGE_HASH`.
  - `bootstrap.cjs --probe engine`: `"status":"pass"` (run `.local/runs/verification/5984149e-0b3f-45c2-a58d-6b683505bb0d`); the repository NuGet.config restore was followed by `verifyGodotPackages` on the shared `global-packages` folder.

### First verify command, final run (revision c63fbf7): pass

- Free space before: D: 48.4 GiB, C: 11.2 GiB. Default HTTP cache before: 63 MB.
- Tested revision `c63fbf71f2f97b530fd10a8be6c040b26539bc36`. Exit status 0. Fresh Bash call from the worktree root without `--print-env`.
- Latest run directory: `.local/temp/editor-proof/run-20261203T135900Z-815`; its `commit` file = `c63fbf71f2f97b530fd10a8be6c040b26539bc36`.
- Build log: `Build succeeded.`, `0 Warning(s)`, `0 Error(s)`, `Time Elapsed 00:00:04.89`; no NU1403 and no other NU1xxx line.
- Copy's `.local/nuget/global-packages` metadata: the same four sources (`https://api.nuget.org/v3/index.json`) and contentHash values as the first run listed above, each equal to toolchain.json.
- Marker check: 0 files under `%USERPROFILE%/.nuget/packages` newer than the marker.
- HTTP cache note: the default NuGet HTTP cache in local application data served the downloads, as for the real editor; it stayed at 63 MB (already populated by the first run).
- The earlier run `.local/temp/editor-proof/run-20261203T135135Z-3279` (revision daa805f) is kept; free space stayed above the minimums, so no older run payload was deleted.

### End state

- Shared `nuget/packages` after: dir mtime 2026-11-23 17:08:54.517794400 +0100, newest file 2026-11-23 17:08:54.5488008, 1904 files (unchanged).
- Shared `nuget/feed` after: dir mtime 2026-11-13 18:02:56.373352400 +0100, newest file 2026-08-17 03:57:16, 4 files (unchanged).
- Shared `nuget/global-packages`: created by this task; 42 package folders after the solution restore and the probes.
- Free space after: D: 48.1 GiB, C: 11.2 GiB.
- `dotnet build-server shutdown` run. User PATH has 0 entries naming `kz-261203-j2s`. `git status --porcelain -- src docs README.md .claude .codex .github` is empty.

### Notes for Tasks 2 and 3

- Research assumption A1 is confirmed: with the isolation env, the MSBuild SDK resolver put `godot.net.sdk/4.7.2` (nuget.org bytes) into the shared `global-packages` folder, and `verifyGodotPackages` passes for all four packages there.
- Changed files that Task 3's binding pass must cover (ac08 source sets): `src/godot-game/tests/verification/WorkspacePaths.cs`, `ConfigurationTests.cs`, `PinsTests.cs`, and the tools `bootstrap.cjs`, `toolchain.json`, `workspace-paths.cjs`, `workspace-migrate.cjs` and their tests, `workspace-cleanup.test.cjs`, and the asset-pipeline `export.cjs`, `content.cjs`, `scenarios.cjs` and `cases/export-layout.cjs` (its `setup` text is unchanged).
- The xunit provenance rows (`.phase1/packages/xunit...`) now resolve to `<shared>/nuget/global-packages`, which the solution restore filled; the C# cases that read them were not run in Task 1.
- `git grep` for `ce2beb0b75bf` and `phase1/feed/Godot` still finds the docs/code registers, EngineGeneratedTests.cs and ExemptionValidator.cs; those are Task 3's provenance retarget. No Task 1 file names them any more.
- `src/godot-game/tests/verification/PinEdgeTests.cs` and `.github/workflows/basic-checks.yml` were not edited (Task 3).
- The editor-proof run directories under `.local/temp/editor-proof/` and the notes in `.local/temp/j2s-notes/` are kept for Task 3, which deletes them after its evidence is recorded.
- A dotnet restore of KingdomZombies.slnx rewrites the five lock files with CRLF line endings in the working tree; Git normalizes them (`eol=lf`), so `git diff` stays empty, but `git status` can list them as modified until `git checkout -- <file>` is run.

## Task 2

### Starting state (2026-12-03)

- Branch feature/261203-j2s-nuget-auto-restore at 2791819 (`docs(quick-261203-j2s): record task 1 evidence`). Precondition met: tracked tree clean for src, docs, README.md, .claude, .codex, .github; `setup.sh --check` gives Node v24.22.1.
- Free space at start: C: 12G, D: 49G (df -h).

### Commits

- `aa5399b` test(quick-261203-j2s): add failing tests for the hook Node launcher and the hook-command guard (RED)
- `db4b13f` feat(quick-261203-j2s): run every agent hook on the repository's shared Node through one launcher (GREEN)

### RED

- `node --test src/godot-game/tools/node-setup/hook.test.cjs` at the RED commit: tests 9, pass 1, fail 8. The one pass was the guard's self-check on built machine-path fixtures; every launcher, node-path.ps1, .cmd and tracked-command case failed (hook.sh and node-path.ps1 did not exist, the settings still held the baked Codex-runtime resolver).

### What changed

- `shared-root.sh` gains `kz_shared_node TOP` and `shared-root.ps1` gains `Get-KzSharedNode $top`: the one shared-Node resolution (first `"node":` line of toolchain.json, `uname` folder, KZ_SHARED_LOCAL when the rule accepts it, else the main checkout's `.local` through the Git common dir). `session-path.sh` and `session-path.ps1` now call them.
- Output identity of the session hooks was checked against the previous revision's scripts: `session-path.sh --codex` (no override), the `CLAUDE_ENV_FILE` line (override = main checkout `.local`) and `session-path.ps1` (both cases) are byte-identical (`cmp`); a refused override prints nothing in both.
- New `src/godot-game/tools/node-setup/hook.sh` (launcher) and `node-path.ps1` (prints the shared node.exe for the Codex .cmd).
- `.claude/settings.local.json`: all 19 hook commands rewritten to `sh "$CLAUDE_PROJECT_DIR"/src/godot-game/tools/node-setup/hook.sh "$CLAUDE_PROJECT_DIR"/.claude/hooks/<file>`; the diff touches exactly those 19 lines (38 +/- lines), so order, matchers, timeouts, `worktree` and `permissions` are unchanged. `.claude/settings.json` is unchanged.
- `.codex/hooks.json`: the check-update entry runs `hook.sh` on `.codex/hooks/gsd-check-update.js` (`command`) and the `.cmd` under `git rev-parse --show-toplevel` in try/catch with exit 0 (`commandWindows`); the session-path entry is unchanged. `.codex/hooks/gsd-check-update.cmd` resolves Node through `node-path.ps1` (stdin from NUL), then GSD_NODE_PATH, then `where $PATH:node.exe`; otherwise one stderr hint naming `src\godot-game\tools\node-setup\setup.ps1` and exit 0.
- Docs: `docs/workflow/setup.md` (Shared Node section, agent sessions): the "GSD-owned settings keep their own hooks" sentence is replaced by a paragraph on the launcher, its resolution order, the fail-open hint and how to restore commands after a GSD update. `src/godot-game/tools/README.md` node-setup row names the hook launcher.
- Not modified: every file under `.claude/hooks/` (including `gsd-node-runner.sh`) and `.codex/hooks/*.js` (C-14).

### Verify command (revision db4b13f)

- Command: the Task 2 `<automated>` command, verbatim, in a fresh Bash call from the worktree root.
- Tested revision `db4b13f0bf1594d26382b5e3e8d66718e2025607`. Exit status 0.
- `node --test` of hook.test.cjs and session-path.test.cjs: `tests 27`, `pass 27`, `fail 0`, `skipped 0` (hook.test.cjs 9 cases, including the Windows node-path.ps1 and gsd-check-update.cmd case; session-path.test.cjs 18 cases unchanged).
- The three settings files parse. `node-setup/hook.sh` count in `.claude/settings.local.json`: 19 (baseline 0). `codex-runtimes` in settings.local.json and the .cmd: 0 (baseline 15 and 1). Drive-qualified paths in `.codex/hooks.json` and the .cmd: 0 (baseline 2 and 1). Files changed under `.claude/hooks`, `.codex/hooks/gsd-check-update.js` and `-worker.js` since origin/dev: 0.
- Final step: `printf '{}' | PATH="$nonode" sh src/godot-game/tools/node-setup/hook.sh .claude/hooks/gsd-read-guard.js` with every PATH folder holding node removed (`command -v node` prints nothing): exit 0, no output; the launcher found the shared Node through the Git common dir and ran the real guard on it.

### Extra launcher runs (same revision)

- Exact settings command form (PreToolUse `gsd-read-guard.js`), run with `bash -c` and a backslash `CLAUDE_PROJECT_DIR` as Claude Code passes it on Windows, node-free PATH, Write payload on stdin: exit 0.
- No Node at all (KZ_SHARED_LOCAL = an empty folder under `.local/temp/j2s-notes/`, node-free PATH): exit 0, stdout empty, one stderr line:
  `hook.sh: no Node for gsd-read-guard.js; install the shared Node: sh src/godot-game/tools/node-setup/setup.sh (docs/workflow/setup.md)`
- The real Codex check-update script was not run (it starts the GSD update worker); the test runs a copy of the .cmd on a fake `gsd-check-update.js`, which received the shared Node, its argument and stdin, and returned its exit status 3.

### End state

- Free space after: C: 12G, D: 49G (df -h). No heavy step ran in this task.
- `git status --porcelain -- src docs README.md .claude .codex .github` is empty after the code commit.

### Notes for Task 3

- New tracked files that the ac-08 binding pass must add to its source list (the existing node-setup files are `outside-validator` rows with `sha256: null` in `src/godot-game/tools/verification/required-cases.json`): `src/godot-game/tools/node-setup/hook.sh`, `src/godot-game/tools/node-setup/node-path.ps1`, `src/godot-game/tools/node-setup/hook.test.cjs`.
- Changed tracked files in this task: `shared-root.sh`, `shared-root.ps1`, `session-path.sh`, `session-path.ps1` (node-setup), `.claude/settings.local.json`, `.codex/hooks.json`, `.codex/hooks/gsd-check-update.cmd`, `docs/workflow/setup.md` (only the agent-sessions paragraph of the Shared Node section; the NuGet paragraphs are untouched for Task 3), `src/godot-game/tools/README.md` (node-setup row).
- `session-path.test.cjs` was not changed; its `repository()` copy list did not need the new files.
- The docs group was not run in this task; Task 3's docs run covers the new setup.md paragraph and its links to `hook.sh` and `node-path.ps1`.
- Scratch under `.local/temp/j2s-notes/` (`cmp/`, `empty-root/`, `t2-run.log`, `t2-verify.log`) is ignored and left for Task 3's cleanup with the other notes.

## Task 3

### Starting state (2026-12-03)

- Branch feature/261203-j2s-nuget-auto-restore at 869d57c (`docs(quick-261203-j2s): record task 2 evidence`). Precondition met: both evidence commits present; tracked tree clean for src, docs, README.md, .claude, .codex, .github; `$NUGET_PACKAGES` after `--print-env` = `<shared>/nuget/global-packages`, whose `godot.sourcegenerators/4.7.2/godot.sourcegenerators.4.7.2.nupkg` has SHA-256 d6f51b66fa17550bcfcbc38aae340e71f1c7298b24236df0935e4edcd67454be.
- Free space at start: C: 12G, D: 49G (df -h).

### Commits

- `8bc5453` feat(quick-261203-j2s): retarget generator provenance to the nuget.org nupkg and document the packages folder (steps 2-6)
- `26bb012` build(quick-261203-j2s): rebind the asset catalog to the feed-free export modules (step 7, asset-bindings --write)
- `5f797ef` build(quick-261203-j2s): rebind ac-08 source sets and add the hook launcher files (step 7, ac08-bindings --write round 1)
- `8cfdcf3` fix(quick-261203-j2s): build the guard's user and home folder fixtures from fragments (deviation 1)
- `edb433d` fix(quick-261203-j2s): recompute the register baseline hashes after the provenance retarget (deviation 2)
- `7b8c52d` build(quick-261203-j2s): rebind ac-08 source sets after the baseline hash update (ac08-bindings --write after deviation 2)

### Step 2: provenance retarget

- One scratch script did exact raw-text replacement in the five registers: 501 `package` values `.phase1/feed/Godot.SourceGenerators.4.7.2.nupkg` became `.phase1/packages/godot.sourcegenerators/4.7.2/godot.sourcegenerators.4.7.2.nupkg`; 504 archive generator hashes `ce2beb0b75bf…` became d6f51b66…54be (spans 449, callsite 47, layout 5, syntax 2, engine-adaptations 1).
- Before writing, sha256 of `JSON.stringify(observations)` reproduced every recorded `observationsSha256`. Recomputed after the replacement, identical in both producer registries and equal to the plan's values: inspection03-08035ba `269b35849296…` → 14904963247c16e0f21d006ddcc47e65cb71423547ca47995873b72ea7336132; inspection26-lifecycle `ae4e2c92aa34…` → 3f4b09774dd7cfa8293d946e63cd8dc2ba25c88737b96888ba39d93494963b2c; inspection23-final-5943a86f6eb2 `c7bb484774af…` → 03517d89de63974e193fb403c9c39fc2553b2b33425a9d80632dfcbfc9eaeb14. Each old value was also replaced once in `src/godot-game/tools/verification/required-cases.json`. `observationInventorySha256` (3f118fc3…) is unchanged.
- C# constants (step 3): EngineGeneratedTests.cs (two package expectations, `ObservationHash`), ExemptionValidator.cs (engine package identity in the origin check and ValidateOriginCells, packageSha256 cell, the inspection23 and inspection26 constants), PinEdgeTests.cs (`project/NuGet.config actual declarations`).
- `docs/code/provenance/`, `.planning/phases/` and existing `.planning/quick/` files untouched (history gate below).

### Step 5: register file rebind

- Old (HEAD) → new sha256, replaced in the verification catalog (the gameplay catalog held none): spans b0c4055a… → 52b295fc89bb52d704f154753f751a153ebb242ea68dd1f4bceee00cb3aa1174 (3 occurrences), callsite a2bd4104… → 4e5b07f68ff974aa008f362f4a531a2a9b2e203585062ad57219e7043c8e260c (4), layout 86e8a8fe… → bd7b23cd053e7799fd6e078803e32db43c256d18cad97c9a77f21852ad33d1e0 (1), engine-adaptations 7fbc633b… → 3270840b69600c6c5e484bed838a385b7d102e457e3b98952c3131ebd06eb545 (1). The syntax register (c8439845… → 762505e2…) is unbound.

### Step 6: docs and CI

- `.github/workflows/basic-checks.yml` caches `.local/nuget/global-packages`.
- `docs/workflow/setup.md`: per-checkout list without the feed; isolation paragraph names `.local/nuget/global-packages/` and the native-only engine archive; tool/locked-restore paragraph says nothing is prepared before restore; migration step 3 says the legacy feed and package cache are deleted; new `## NuGet packages` section (globalPackagesFolder, cleared fallbacks, nuget.org only, `%USERPROFILE%\.nuget\packages` untouched, the NUGET_PACKAGES override and editor scratch caveat, integrity, retired folders, NU1403 recovery). Task 2's agent-sessions paragraph is unchanged.
- verification.md, cleanup.md (keep row and linked-worktree paragraph), repository-layout.md (`nuget/` row, historical rows), src/godot-game/README.md (NuGet.config row) and README.md (line 33) updated. Retired-feed wording gate: 0 lines (baseline 9).

### Step 7: bindings

- `asset-bindings.cjs --check` was stale after Task 1 (`export-layout.cjs` and `check.cjs` moduleSha256, `SUPPORT_CASE_BINDING export.layout`); `--write` cascaded into the asset catalog, delivery.json and pack-index.json (`PASS asset-bindings modules=423 valid=180`), committed as 26bb012.
- `ac08-bindings.cjs --write` round 1 (5f797ef): six C# test source hashes, `sourceSetSha256`, three new `outside-validator` rows (`node-setup/hook.sh`, `hook.test.cjs`, `node-path.ps1`, sha256 null like the other node-setup rows), caller `repositorySha256` 4db3e177… → 1b6da694… (five verification and one gameplay row). `--check` passed after one round. After deviation 2, round 2 (7b8c52d) rebound the five changed C# tests (`repositorySha256` → 2ddaa0b1299fbb72aa2b59d164543fc70416168a45ae63bb99b25027f76d2ce4); `--check` passed again. Two rounds in total, within the limit of three.

### Deviations

1. [Rule 1] Verify attempt 1 (revision 5f797ef) stopped at the diff-scoped machine-path gate. Task 2's `src/godot-game/tools/node-setup/hook.test.cjs` held two guard fixtures with literal user and home folder text (`/Users/u/.cache/codex-runtimes/...` inside `drive(...)`, `/home/u/.nvm/...`). Commit 8cfdcf3 builds them with a `userFolder(folder, rest)` fragment helper, like the existing `drive()` helper. hook.test.cjs 9/9 pass; the gate finds 0 lines.
2. [Rule 1, plan gap] Verify attempt 2 (revision 8cfdcf3, 14:15:33Z-14:25:49Z) passed every gate up to check.cjs, docs 36/36 and pins 27/27, but the 33 cases gave `FAIL 23/33` with ten failures: ac-08.complete, edge.rule-03.adjacency, R-50.positive, rules.generated-callsite-origin, rules.suppression-duplicate, rules.godot-companion-positive and -negative, rules.exemptions, engine.generated-origin and engine.generated-boundary. Cause: the C# tests also pin `CanonicalHash` of fixed register rows, which hold the retargeted package identity; the plan did not list them. A node recomputation (compact JSON) reproduces all four old values at origin/dev; the new values equal the actual values the failing assertions printed. Commit edb433d updates them in EngineGeneratedTests.cs, ExemptionTests.cs, ExemptionValidator.cs, GeneratedCallSiteAdapterTests.cs and GodotCallSiteAdapterTests.cs:
   - engine-adaptations `local`: 392edce1377f… → 5f72531bb3fcf67774a9612502feecefb96b45aef194b854a9e125e74bde146a
   - generated-layout `members`: 7a761b178f59… → c97ce48c1c197cedc1fb176b810fd72b9b9ac5b3da5b9ab4e10df0848107344b
   - generated-callsite first 18 `local` rows: 1900d6a9acc3… → c5ddb21a867794cc870301762abd57c9d6e81237570003bfc7c2eef98b3ff989
   - engine-generated-spans first 220 `local` rows: 980c2a80d56f… → 6e5bc2ddd50044ee31cdd5e89614a8587bb2f03a4915db33f871036ed242fce4

### Timeouts under concurrent load (no code change)

- At revision 7b8c52d, a probe of the 33 cases alone (from 14:27Z, about 26 minutes) gave `FAIL 31/33` (summary nonce 17ec77f6-f251-44ab-805e-a32b24e62e72): CHILD_TIMEOUT in the last bounded stage of ac-08.complete (repository-companion-cohort-4, deadline 75000 ms) and rules.godot-companion-negative (companion-negative-calls-4, 60000 ms), after every earlier stage of both had passed. The two alone: `PASS 2/2` (5a079f71-cee5-43b6-b4bd-ee80c36b5850).
- Verify attempt 3 (revision 7b8c52d, 15:22:38Z-16:14:24Z) passed every gate up to check.cjs, docs `PASS 36/36` (6a573f49-fbaf-4dd7-b637-1aa1601231fd) and pins `PASS 27/27` (3731df47-dd4b-4ff7-ace9-1039759b19ff); the 33 cases gave `FAIL 29/33` (1272a828-b8b4-443a-805e-d7f9188129fc), four CHILD_TIMEOUT (ac-08.complete, rules.generated-syntax-boundary, rules.godot-companion-negative, engine.generated-boundary) and no assertion failure. During this run the Phase 7 worktree ran its own phase-end `game-tests/check.cjs --failed` and a `verification/check.cjs --cases ac-08.complete,...` run on the same machine. The four alone during that load (16:14:54Z-16:35:37Z): `FAIL 1/4` (a76aa880-db7e-4dd8-baa1-c3e61a2a9005), three timeouts. The Phase 7 runs had ended by 16:35Z.

### Verify command, final run (revision 7b8c52d): pass

- Command: the Task 3 `<automated>` command, verbatim, with each captured check.cjs output also printed. Tested revision `7b8c52dec48eb1ced6f36d67260cf9f7b42a72ff`, 16:35:46Z-17:22:26Z, no Phase 7 check run active. Exit status 0.
- Free space before: D: 58.0 GiB, C: 11.2 GiB (cleanup dry run before attempt 3; nothing heavy ran in between apart from attempt 3 and the four-case rerun).
- Gates: retired identity, archive hash and old observation hashes in docs/code (provenance excluded) and src: 0 files (baseline 9). Packages-folder identity in docs/code: 501 (baseline 0). Retired-feed docs wording: 0. `global-packages` and `NUGET_PACKAGES` in setup.md: present. Machine paths in non-planning lines added since origin/dev: 0. Tracked tree clean.
- `PASS ac08-bindings 7b8c52dec48e rows=615 checked=301 sourceStages=19 callers=6 repositorySha256=2ddaa0b1299fbb72aa2b59d164543fc70416168a45ae63bb99b25027f76d2ce4`
- `PASS asset-bindings modules=423 valid=180`
- `PASS current-replay 57 historical, 23 changed, 22 added; sourceInputsSha256 7df4e2f00b2a9d7cf5eddf190b82c6a634e197ba865a97c47cc20ff278f6fec6`
- `node --test` bindings.test.cjs, workspace-paths.test.cjs, hook.test.cjs: tests 47, pass 47, fail 0.
- Rebind gates: `PASS ac08 current, callers=6 staged=9 registries=4`, `PASS assets modules=423 base=423 check passed`, `PASS history 560 records unchanged`.
- `check.cjs --group docs`: `PASS 36/36 selected obligations`, summary nonce 7b866544-1a5c-4627-90fd-2c948934344e.
- `check.cjs --group pins`: `PASS 27/27 selected obligations`, nonce f02d4a9f-8429-4aed-b3da-c8b03351c6a8.
- `check.cjs --cases` (the 33 exemption, generated-adapter and engine-generated cases): `PASS 33/33 selected obligations`, nonce 787edef5-2dc8-4053-b024-ce4e247d2e69.
- User PATH entries naming `kz-261203-j2s`: 0.
- Free space after: D: 40.5 GiB, C: 11.2 GiB (cleanup dry run).

### Shared folders after the checks

- Shared `nuget/packages`: dir mtime 2026-11-23 17:08:54.517794400 +0100, newest file 2026-11-23 17:08:54.5488008, 1904 files; identical to the Task 1 "before" values.
- Shared `nuget/feed`: dir mtime 2026-11-13 18:02:56.373352400 +0100, newest file 2026-08-17 03:57:16, 4 files; identical to the Task 1 "before" values.
- Shared `nuget/global-packages`: 42 package folders.

### Cleanup

- `dotnet build-server shutdown` in the `--print-env` shell: MSBuild server and VB/C# compiler server shut down; no dotnet process was left running.
- Deleted with `workspace-cleanup.cjs --apply --path`: `.local/temp/editor-proof` (621 MB, both Task 1 proof runs; their results are in the Task 1 section) and `.local/temp/j2s-retarget` (the retarget, docs-edit and canonical-hash scripts). Free space after: D: 41.1 GiB, C: 11.2 GiB. `.local/temp/j2s-notes` is deleted after this section is committed. Other `.local/temp` and `.local/runs` content is test-run output left for task-end cleanup.
- User PATH: 0 entries under this worktree.
