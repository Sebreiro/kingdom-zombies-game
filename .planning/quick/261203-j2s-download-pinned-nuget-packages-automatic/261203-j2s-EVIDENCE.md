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
