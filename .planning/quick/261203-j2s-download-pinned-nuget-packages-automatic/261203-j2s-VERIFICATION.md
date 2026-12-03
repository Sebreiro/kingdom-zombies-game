---
phase: quick-261203-j2s
verified: 2026-12-03T18:45:00Z
status: human_needed
score: 8/8 must-haves verified
covered_files:
  - ".claude/settings.local.json"
  - ".codex/hooks.json"
  - ".codex/hooks/gsd-check-update.cmd"
  - ".planning/quick/261203-j2s-download-pinned-nuget-packages-automatic/261203-j2s-PLAN.md"
  - ".planning/quick/261203-j2s-download-pinned-nuget-packages-automatic/261203-j2s-SUMMARY.md"
  - "docs/code/engine-generated-spans.json"
  - "docs/workflow/setup.md"
  - "src/godot-game/NuGet.config"
  - "src/godot-game/game/packages.lock.json"
  - "src/godot-game/tests/verification/WorkspacePaths.cs"
  - "src/godot-game/tools/game-tests/basic.cjs"
  - "src/godot-game/tools/node-setup/hook.sh"
  - "src/godot-game/tools/node-setup/hook.test.cjs"
  - "src/godot-game/tools/node-setup/node-path.ps1"
  - "src/godot-game/tools/node-setup/shared-root.sh"
  - "src/godot-game/tools/verification/bootstrap.cjs"
  - "src/godot-game/tools/verification/toolchain.json"
  - "src/godot-game/tools/workspace-migrate.cjs"
  - "src/godot-game/tools/workspace-paths.cjs"
covered_digest: "v4:sha256:e8313b9f62c8e477842208e92fdf2a8e68dacee7280eadb29f8b12a88bba30cc"
behavior_unverified: 0
overrides_applied: 0
human_verification:
  - test: "Open src/godot-game/game/project.godot from a checkout in the real Godot 4.7.2 editor, started without the --print-env variables, and build (planner-deferred human-check from Task 1)."
    expected: "Restore finishes without NU1403; the four Godot 4.7.2 packages land in that checkout's .local/nuget/global-packages with source api.nuget.org; nothing new under %USERPROFILE%/.nuget/packages."
    why_human: "The automated proof runs the editor's dotnet build command on a git-archive copy; only the real editor shows that the editor's own build invocation and environment behave the same."
  - test: "Remove the user PATH entry 'D:/GitWorktrees/KingdomZombies/kz-261203-j2s-nuget-auto-restore/.local/temp/cli-home\\.dotnet\\tools' (HKCU\\Environment Path, keep the value type ExpandString)."
    expected: "The user PATH has no entry under this worktree."
    why_human: "The verifier added it, not the task: an ad-hoc 'dotnet nuget list source' read-only check ran without DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0 (the toolpath sentinel in .local/temp/cli-home/.dotnet is dated 19:32:56 +0100). The verifier's attempt to remove the entry was denied by the permission classifier."
---

# Quick Task 261203-j2s: Download pinned NuGet packages automatically — Verification Report

**Goal:** a new developer clones the repository, opens the Godot project in the Godot 4.7.2 editor, and NuGet restore downloads the exact pinned Godot package versions from nuget.org into the repository-local `.local/nuget/global-packages`, with no NU1403. Lock-file hashes stay the integrity pin; `NUGET_PACKAGES` stays an override for agents and runners; the verified-archive feed is removed; the shared `.local/nuget/packages` and `feed` folders are not evicted; agent hooks run on the repository's shared Node through `hook.sh` with no machine-specific Node paths.
**Verified:** 2026-12-03, worktree `kz-261203-j2s-nuget-auto-restore`, HEAD `1f968b972718849f78ef940ce4325314693b8218`
**Status:** human_needed
**Re-verification:** No — initial verification

## Goal Achievement

### Observable Truths

| # | Truth (PLAN must_haves) | Status | Evidence |
| --- | --- | --- | --- |
| 1 | Fresh `git archive HEAD` copy builds with the editor's command and no NUGET_* variables; no NU1403; the four Godot 4.7.2 packages land in the copy's `.local/nuget/global-packages` from api.nuget.org with the pinned contentHash; nothing new under `%USERPROFILE%/.nuget/packages` | ✓ VERIFIED (not rerun) | Committed EVIDENCE.md Task 1 records two passing runs (last at `c63fbf7`). Since `c63fbf7` the editor-proof pathspec changed only in `game/content/pack-index.json` and `game/content/packs/delivery.json` (pack data, not restore inputs); `NuGet.config`, the lock files, `Directory.*`, `global.json` and the csproj files are unchanged. Independent check here: with NUGET_* and KZ_SHARED_LOCAL unset, `dotnet nuget config get globalPackagesFolder` from `src/godot-game/game` prints `../../.local/nuget/global-packages` and `dotnet nuget list source` lists only nuget.org. Real-editor open stays a human item. |
| 2 | NuGet.config: only nuget.org (`*` mapping), globalPackagesFolder `../../.local/nuget/global-packages`, cleared fallbackPackageFolders; archive source and four-ID mapping gone | ✓ VERIFIED | Read `src/godot-game/NuGet.config` (18 lines): exactly those elements, `<clear />` first in `packageSources`. |
| 3 | Runners/bootstrap/`--print-env` set NUGET_PACKAGES to the shared `nuget/global-packages` (PHASE1_PACKAGE_CACHE still overrides); nothing reads, writes or deletes shared `nuget/packages` or `nuget/feed` | ✓ VERIFIED | `workspace-paths.cjs:93` `packages: path.join(shared,'nuget','global-packages')`, `:121` `NUGET_PACKAGES: process.env.PHASE1_PACKAGE_CACHE ?? where.nuget.packages`; `--print-env` here gave `NUGET_PACKAGES=D:\Work\Games\KingdomZombies\.local\nuget\global-packages`. `git grep` over src/.github: `nuget/packages` and `nuget/feed` appear only in tests, a comment, the historical `.phase1/feed` legacy identity (checkout-local), and `RETIRED_FEED` for old rendered-source records. `workspace-cleanup.cjs` keeps `.local/nuget` (`KEPT_LOCAL`). Shared `nuget/packages` dir mtime 2026-11-23 17:08:54 and `nuget/feed` dir mtime 2026-11-13 18:02:56 (unchanged since the SUMMARY "before" values; no top-level folder added or removed); 0 files in either newer than this verifier's marker after the restore and build. |
| 4 | Game lock pins the three nuget.org contentHashes (three changed lines); other four locks unchanged; locked restore and strict solution build pass | ✓ VERIFIED | `git diff --stat origin/dev -- '*packages.lock.json'`: only the game lock, 3+/3-; 3 new hash prefixes found. Rerun here (isolation env, SDK 10.0.404): `dotnet restore KingdomZombies.slnx --locked-mode --disable-parallel -p:NuGetAudit=false` exit 0; again with `--force-evaluate` exit 0, five projects restored, 0 NU/error lines; `dotnet build KingdomZombies.slnx --no-restore --disable-build-servers ... -v:q` exit 0 and again with `--no-incremental` exit 0, `Build succeeded. 0 Warning(s) 0 Error(s)` (16.9 s). |
| 5 | bootstrap: no Windows archive on Linux, no nupkg copy; rejects extra source / missing packages folder / missing cleared fallback; PACKAGE_HASH unless all four packages match sha256 and contentHash | ✓ VERIFIED | `bootstrap.cjs:191-200` declaration checks (incl. WR-03 `<clear />` requirement), `:352-359` `verifyGodotPackages` (sha256 + `.nupkg.metadata` contentHash, PACKAGE_HASH), `:427` called after the engine-probe restore; reject controls at `:232-258`. Also wired into `game-tests/basic.cjs:58` right after the locked restore (WR-02). Direct call here: `verifyGodotPackages(toolchain, <shared>/nuget/global-packages)` passes; all four `.nupkg.metadata` sources are `https://api.nuget.org/v3/index.json`. `--probe pins/engine` were run by earlier executors at 1f968b9 / c63fbf7 (not rerun by instruction). |
| 6 | Provenance rows name `.phase1/packages/godot.sourcegenerators/4.7.2/...nupkg` with the nuget.org SHA-256; old hashes gone; history and provenance unchanged; docs/pins/33 cases pass | ✓ VERIFIED | New identity lines: spans 448 + callsite 46 + layout 5 + syntax 2 = 501. `ce2beb0b75bf`, `phase1/feed/Godot` and the three old observation hashes: 0 files in docs/code (provenance excluded) and src. `git diff origin/dev -- docs/code/provenance .planning/phases` empty; no other `.planning/quick` file modified. Gate results (docs 36/36, pins 27/27, 33/33) taken from the executors' run at 1f968b9 per instruction. |
| 7 | 19 hook commands run through `hook.sh` with original order/matchers/timeouts; Codex hook uses repository Node with no machine path; no node on PATH → shared Node; no Node at all → one stderr hint (exit 1 per WR-01, accepted); guard test fails on machine paths | ✓ VERIFIED | 19 of 19 `"command":` lines in `.claude/settings.local.json` have the exact launcher form; `git diff origin/dev` of that file changes only those 19 lines. No drive paths, `/Users/`, `/home/` or `codex-runtimes` in the three hook files. Behavioral run here: node-free PATH → `sh -x` shows `exec .../.local/tools/node/node-v24.22.1-win-x64/node.exe .claude/hooks/gsd-read-guard.js`, exit 0; node-free PATH + empty `KZ_SHARED_LOCAL` → exit 1, exactly one stderr line `hook.sh: no Node for gsd-read-guard.js; install the shared Node: sh src/godot-game/tools/node-setup/setup.sh (docs/workflow/setup.md)`; missing hook → exit 1 with hint. `node --test hook.test.cjs basic.test.cjs` on Node 24.22.1: 13 tests, 13 pass, 0 fail (includes the tracked-command guard and the `.cmd`/`node-path.ps1` test). |
| 8 | Docs describe the packages folder, NUGET_PACKAGES override, retired folders, hook launcher and restore after a GSD update; bindings and rebind gates pass | ✓ VERIFIED | `docs/workflow/setup.md:72` (launcher, exit 1 hint, GSD-update restore procedure), `:109-116` (NuGet packages: folder, override, integrity coverage incl. Godot.NET.Sdk limits, old folders, NU1403 recovery). Bindings/rebind gate results taken from the executors' run at 1f968b9 per instruction. |

**Score:** 8/8 truths verified (0 present, behavior-unverified)

### Required Artifacts

| Artifact | Status | Details |
| --- | --- | --- |
| `src/godot-game/NuGet.config` | ✓ VERIFIED | contains `globalPackagesFolder`; nuget.org only |
| `src/godot-game/game/packages.lock.json` | ✓ VERIFIED | contains `EPvfayB7…NpQpw==`; restored in locked mode |
| `src/godot-game/tools/verification/toolchain.json` | ✓ VERIFIED | `feeds` = nuget.org only; four `godotPackages` with sha256 + contentHash; no managed-archive key |
| `src/godot-game/tools/verification/bootstrap.cjs` | ✓ VERIFIED | `verifyGodotPackages` exported and called (engine probe, basic preparation) |
| `src/godot-game/tools/workspace-paths.cjs` | ✓ VERIFIED | `global-packages`; legacy `.phase1/packages` → `nuget/global-packages` |
| `src/godot-game/tests/verification/WorkspacePaths.cs` | ✓ VERIFIED | `global-packages`; compiled in the strict build |
| `src/godot-game/tools/node-setup/hook.sh` | ✓ VERIFIED | sources shared-root.sh, calls `kz_shared_node`; exercised directly |
| `src/godot-game/tools/node-setup/hook.test.cjs` | ✓ VERIFIED | reads `.claude/settings.local.json`; passes |
| `.claude/settings.local.json` | ✓ VERIFIED | 19 launcher commands |
| `.codex/hooks/gsd-check-update.cmd` | ✓ VERIFIED | `GSD_NODE_PATH` (file) → `node-path.ps1` → PATH; no machine path |
| `docs/code/engine-generated-spans.json` | ✓ VERIFIED | new identity, `d6f51b66…454be` |
| `docs/workflow/setup.md` | ✓ VERIFIED | `global-packages` section present |

### Key Link Verification

| From | To | Via | Status |
| --- | --- | --- | --- |
| NuGet.config | workspace-paths.cjs | `../../.local/nuget/global-packages` from `src/godot-game` = `<main>/.local/nuget/global-packages` = `locations().nuget.packages` | WIRED |
| workspace-paths.cjs | runner children | `isolationEnv` NUGET_PACKAGES (observed in `--print-env`) | WIRED |
| engine-generated-spans.json | WorkspacePaths.cs | `.phase1/packages` legacy row → `nuget/global-packages` | WIRED |
| settings.local.json | shared-root.sh | hook.sh → `kz_shared_node` (observed exec of the shared node.exe) | WIRED |
| gsd-check-update.cmd | shared-root.ps1 | node-path.ps1 → `Get-KzSharedNode` (covered by hook.test.cjs) | WIRED |
| game-tests/basic.cjs | bootstrap.cjs | `verifyGodotPackages(manifest, context.env.NUGET_PACKAGES)` between restore and build | WIRED |

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
| --- | --- | --- | --- |
| Locked restore | `dotnet restore KingdomZombies.slnx --locked-mode [--force-evaluate] --disable-parallel -p:NuGetAudit=false` (isolation env) | exit 0 both times | ✓ PASS |
| Strict solution build | `dotnet build KingdomZombies.slnx --no-restore [--no-incremental] --disable-build-servers -p:UseSharedCompilation=false -nodeReuse:false -p:NuGetAudit=false -v:q` | exit 0, 0 warnings, 0 errors | ✓ PASS |
| Hook and basic tests | `node --test src/godot-game/tools/node-setup/hook.test.cjs src/godot-game/tools/game-tests/basic.test.cjs` (Node 24.22.1) | 13/13 pass | ✓ PASS |
| Launcher, node-free PATH | `PATH=<node-free> sh hook.sh .claude/hooks/gsd-read-guard.js` | runs on shared Node, exit 0 | ✓ PASS |
| Launcher, no Node at all | same + empty `KZ_SHARED_LOCAL` | exit 1, one stderr hint | ✓ PASS |
| Package pins in shared folder | `verifyGodotPackages(toolchain, <shared>/nuget/global-packages)` | pass | ✓ PASS |
| No writes to user/old caches | `find` newer than verifier marker in `%USERPROFILE%/.nuget/packages`, `<shared>/nuget/packages`, `<shared>/nuget/feed` | 0 / 0 / 0 | ✓ PASS |
| `dotnet build-server shutdown` | in the `--print-env` env | MSBuild and compiler servers shut down | done |

Free space before the build: C: 12G, D: 36G (minimums 10 / 20 GiB); unchanged afterwards. Not rerun by instruction: check.cjs groups, rebind gates, bindings, the editor-path proof and the bootstrap probes.

### Requirements Coverage

| Requirement | Source Plan | Status | Evidence |
| --- | --- | --- | --- |
| QUICK-261203-J2S | 261203-j2s-PLAN.md | ✓ SATISFIED (real-editor open pending human check) | Truths 1-8 |

### Anti-Patterns Found

| File | Line | Pattern | Severity | Impact |
| --- | --- | --- | --- | --- |
| (none) | — | No TBD/FIXME/XXX in the files checked | — | — |

### Info

- `dotnet restore --locked-mode --force-evaluate` rewrote the four non-game lock files with CRLF line endings (content identical: `git diff --stat` empty). The verifier restored them with `git checkout --`; the tracked tree is clean. This is NuGet behaviour, not caused by this task, but it is worth knowing when following "How to reproduce".
- The shared `<shared>/nuget/packages` holds 3 files dated 2026-12-03 18:40:56 +0100 (`microsoft.codeanalysis.analyzers/3.11.0`). This worktree's runners never write there (NUGET_PACKAGES points at `global-packages`, which has no 3.11.0 folder). It is consistent with the Phase 7 worktree, which still uses that folder. Nothing was evicted: the top-level folder mtime is unchanged since 2026-11-23. Its file count (2599) does not match the SUMMARY's "1904 files", so the SUMMARY's count looks wrong or was counted another way. This does not affect the goal.
- Verifier side effect (see human_verification item 2): an ad-hoc read-only `dotnet nuget list source` ran without the first-run opt-outs. It added `D:/GitWorktrees/KingdomZombies/kz-261203-j2s-nuget-auto-restore/.local/temp/cli-home\.dotnet\tools` to the user PATH. No ASP.NET development certificate was created (the newest is from 2026-11-13). The task's own commands did not add the entry: the restore and build ran with `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0`.
- Verifier run output: `.local/temp/verifier/` (logs and marker) in this worktree.

### Human Verification Required

#### 1. Real Godot 4.7.2 editor restore

**Test:** Open `src/godot-game/game/project.godot` in the Godot 4.7.2 editor, started without the `--print-env` variables, and build.
**Expected:** No NU1403. The four Godot 4.7.2 packages from api.nuget.org land in the checkout's `.local/nuget/global-packages/`, and nothing new appears in `%USERPROFILE%\.nuget\packages`.
**Why human:** The automated proof runs the editor's `dotnet build` command. Only the real editor confirms that its own invocation behaves the same way.

#### 2. Remove the verifier's user PATH entry

**Test:** Remove `D:/GitWorktrees/KingdomZombies/kz-261203-j2s-nuget-auto-restore/.local/temp/cli-home\.dotnet\tools` from the user Path. Keep the value as REG_EXPAND_SZ and leave the other entries unchanged.
**Expected:** The user PATH has no entry under this worktree.
**Why human:** The verifier created it, and the permission classifier denied the verifier's attempt to remove it.

### Gaps Summary

There are no gaps in the task. The code, configuration and docs meet every must-have. Locked restore, the strict build, the hook and basic tests, and the launcher's node-free behaviour pass when rerun at `1f968b9`. Two items need a human: the optional real-editor check from the plan, and removing a user PATH entry that the verifier added by mistake. The second is not a defect in the task.

---

_Verified: 2026-12-03_
_Verifier: Claude (gsd-verifier)_
