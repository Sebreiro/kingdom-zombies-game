---
phase: quick-261203-j2s
reviewed: 2026-12-03T18:30:00Z
depth: quick
files_reviewed: 39
files_reviewed_list:
  - .claude/settings.local.json
  - .codex/hooks.json
  - .codex/hooks/gsd-check-update.cmd
  - .github/workflows/basic-checks.yml
  - src/godot-game/NuGet.config
  - src/godot-game/tests/verification/ConfigurationTests.cs
  - src/godot-game/tests/verification/EngineGeneratedTests.cs
  - src/godot-game/tests/verification/ExemptionTests.cs
  - src/godot-game/tests/verification/ExemptionValidator.cs
  - src/godot-game/tests/verification/GeneratedCallSiteAdapterTests.cs
  - src/godot-game/tests/verification/GodotCallSiteAdapterTests.cs
  - src/godot-game/tests/verification/PinEdgeTests.cs
  - src/godot-game/tests/verification/PinsTests.cs
  - src/godot-game/tests/verification/WorkspacePaths.cs
  - src/godot-game/tools/asset-pipeline/cases/export-layout.cjs
  - src/godot-game/tools/asset-pipeline/content.cjs
  - src/godot-game/tools/asset-pipeline/export.cjs
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tools/node-setup/hook.sh
  - src/godot-game/tools/node-setup/hook.test.cjs
  - src/godot-game/tools/node-setup/node-path.ps1
  - src/godot-game/tools/node-setup/session-path.ps1
  - src/godot-game/tools/node-setup/session-path.sh
  - src/godot-game/tools/node-setup/shared-root.ps1
  - src/godot-game/tools/node-setup/shared-root.sh
  - src/godot-game/tools/verification/bootstrap.cjs
  - src/godot-game/tools/verification/toolchain.json
  - src/godot-game/tools/workspace-cleanup.test.cjs
  - src/godot-game/tools/workspace-migrate.cjs
  - src/godot-game/tools/workspace-migrate.test.cjs
  - src/godot-game/tools/workspace-paths.cjs
  - src/godot-game/tools/workspace-paths.test.cjs
  - docs/workflow/setup.md
  - docs/workflow/verification.md
  - docs/workflow/cleanup.md
  - docs/architecture/repository-layout.md
  - README.md
  - src/godot-game/README.md
  - src/godot-game/tools/README.md
findings:
  critical: 0
  warning: 3
  info: 7
  total: 10
status: issues_found
---

# Phase quick-261203-j2s: Code Review Report

**Reviewed:** 2026-12-03T18:30:00Z
**Depth:** quick (the pattern scan, plus targeted reads of the hook launcher, the bootstrap pin checks and the docs the caller named)
**Files Reviewed:** 39
**Status:** issues_found

## Summary

Scope: the branch diff `origin/dev..HEAD` for the listed files. Register JSON, required-cases JSON and lock files were only touched as hash rebinds, so they were not reviewed line by line. No heavy builds or suites were run.

The quick pattern scan found no secrets, no debug output, and no unexpected `eval` or `exec`. The two empty `catch {}` blocks (`node-path.ps1`, the Codex `commandWindows`) are deliberate fail-open handlers. The NuGet move is consistent across the places that resolve the packages folder: `NuGet.config`, `workspace-paths.cjs`, `WorkspacePaths.cs`, `bootstrap.cjs`, the asset pipeline, the CI cache path and the legacy map. The docs mostly match the code.

Main concerns:
1. The fail-open launcher's "hint" can't be seen. Exit 0 with stderr is not shown to the user in Claude Code. A missing Node therefore turns off every blocking guard without any visible sign, and that includes the secret-read guard. The old inline commands also failed open, but they failed with a visible non-blocking error (exit 127), so this change makes the failure less visible.
2. Godot.NET.Sdk is outside the lock pin. Only the opt-in `--probe engine` checks it, and only after a restore has already loaded its MSBuild files.
3. The rewritten NuGet.config pin check is matched by regex. It does not catch a removed `<clear />` or an `<add>` element written in another form.

## Warnings

### WR-01: The fail-open hint is invisible, so a missing Node silently turns off the blocking guards (secret-read, write, worktree-path, agent-isolation, commit validation)

**Fix status:** fixed in `72bbb3a`: hook.sh exits 1 (shown, not blocking) for no Node, a missing hook file and an unsupported type; no exit 2; tests and setup.md updated.

**File:** `src/godot-game/tools/node-setup/hook.sh:13-20`, `src/godot-game/tools/node-setup/hook.sh:47-50`
**Issue:** Failing open is the intended design and is not flagged here. The defect is that the hint the design relies on never reaches anyone. Claude Code shows hook stderr to the user only for non-zero exits other than 2. For exit 0, stderr goes only to the transcript or debug view. So when no Node is found, or the hook file is missing, each of these hooks becomes a silent no-op:
- `gsd-secret-read-guard.js`: blocks `.env` and `.secrets` reads. It replaced the installer's `Read()` deny rules, so nothing else enforces this.
- `gsd-write-guard.js`, `gsd-worktree-path-guard.js`, `gsd-agent-isolation-guard.js`.
- `gsd-validate-commit.sh`: exits 2 on bad commit messages.

The old inline commands failed with exit 127 when no Node existed: a non-blocking error whose stderr Claude Code shows. The new launcher therefore keeps the fail-open behavior but removes the only signal. The same applies to `no hook file` (line 13): if a GSD update renames a hook, the guard disappears without any message (the guard test only catches this when someone runs it).
**Fix:** Keep the call non-blocking but visible. Exit 1, which Claude Code shows as a hook error without blocking the tool call, for "no Node" and "no hook file". Keep exit 0 only for the intentional unsupported-type case, if at all. Optionally, fail closed for a short allowlist of security guards:
```sh
if [ -z "$node" ]; then
  echo "hook.sh: no Node for $name; install the shared Node: sh src/godot-game/tools/node-setup/setup.sh (docs/workflow/setup.md)" >&2
  case $name in gsd-secret-read-guard.js) exit 2 ;; esac   # optional: fail closed for the secret guard
  exit 1                                                     # non-blocking, but shown to the user
fi
```
Update `assertHint` in `hook.test.cjs:68-73` and the setup.md paragraph (line 85) to match.

### WR-02: Godot.NET.Sdk bytes are not pinned on the editor or CI path, and the engine probe checks them only after they have run

**Fix status:** fixed in `6c0b8da`: the game-test basic preparation (CI `check.cjs --pr` and every game-test strict build) runs verifyGodotPackages right after restore, with an accept/reject control in basic.test.cjs; setup.md states the exact coverage. No signatureValidationMode/trustedSigners (creator decision).

**File:** `src/godot-game/tools/verification/bootstrap.cjs:404-405`; `docs/workflow/setup.md:114`
**Issue:** The task states that lock-file hashes are the pin. `packages.lock.json` covers only the three package references. Godot.NET.Sdk is an MSBuild project SDK: the NuGet SDK resolver downloads it from nuget.org, and no lock check applies. Its `Sdk.props` and `Sdk.targets` run in every editor build, every CI build (`basic-checks.yml` restores the cached `.local/nuget/global-packages` without calling `verifyGodotPackages`) and every runner build. The only check is `verifyGodotPackages`, and it runs only in `bootstrap.cjs --probe engine`, after the unlocked `dotnet restore` on line 404 has already evaluated the SDK's MSBuild files. Before this change, Godot packages came only from the bootstrap-verified feed. Now the SDK's bytes are trusted from nuget.org's immutability and a repository signature that no `trustedSigners` or `signatureValidationMode` setting requires. setup.md:114 describes the probe accurately, but the "pinned" wording in the README and CONTEXT overstates the coverage.
**Fix:** Run the existing read-only `verifyGodotPackages(manifest, where().nuget.packages)` in the runners' restore step (for example in `game-tests/check.cjs --pr` right after restore) so CI and agent runs fail on SDK drift. In `engineProbe`, call it once before the first restore whenever the folder already holds the packages. Optionally add `<add key="signatureValidationMode" value="require" />` with a nuget.org repository `trustedSigners` entry to `NuGet.config`. Say in setup.md:114 that the editor path does not verify the SDK.

### WR-03: The NuGet.config pin check misses a removed `<clear />` and `<add>` elements written in another form

**Fix status:** fixed in `86a5383`: comments ignored, packageSources must start with `<clear />`, every `<add>` counted in any form, only the nuget.org source allowed; three new reject controls.

**File:** `src/godot-game/tools/verification/bootstrap.cjs:180-190`
**Issue:** `declarations()` now fails with "NuGet.config must declare only the official feed", but sources are counted only with `/<add\s+key="..."\s+value="..."[^>]*\/>/`. Three edits that NuGet accepts all pass the check:
- An extra source written as `<add key="x" value="https://..."></add>`, which is not self-closing.
- An extra source with `value` before `key`.
- A `<packageSources>` block with its `<clear />` removed. User- and machine-level sources are then inherited, and a user-level `packageSourceMapping` with a more specific pattern (for example `Godot*` mapped to an inherited source) takes precedence over the repository's `*`.

The new `extra-nuget-source` control only tests the self-closing form, so it cannot catch this.
**Fix:** Require `<clear />` as the first child of `<packageSources>` (and of `<packageSourceMapping>`). Count every `<add` element in the section regardless of attribute order or closing form, for example `/<add\b[^>]*>/g`, then read `key` and `value` with separate attribute regexes. Add controls for a missing `<clear />` and for a non-self-closing `<add>`.

## Info

### IN-01: The launcher comment says "no git process", but `kz_shared_node` runs git on every call

**Fix status:** fixed in `cd6b6af`: the comment now says the checkout is found without git but kz_shared_node runs git per call.

**File:** `src/godot-game/tools/node-setup/hook.sh:22`, `src/godot-game/tools/node-setup/shared-root.sh:93`
**Issue:** Line 22 says the checkout is found without git "because hooks run on every call". Line 35 then calls `kz_shared_node`, which runs `git rev-parse --git-common-dir` (plus `uname`, `sed`, `head` and `cygpath` twice) on every hook call. The comment gives a wrong picture of the per-call cost.
**Fix:** Reword the comment, or, if avoiding git per call matters, cache the resolved Node path.

### IN-02: An explicit GSD_NODE_PATH no longer takes precedence in the Codex .cmd

**Fix status:** fixed in `1fb25c5`: GSD_NODE_PATH that names a file comes first (a folder is ignored), with a test and the order in setup.md.

**File:** `.codex/hooks/gsd-check-update.cmd:8`
**Issue:** Previously `GSD_NODE_PATH` was checked first. Now it is used only when `node-path.ps1` finds no shared Node, so a user's explicit override is ignored when the shared Node exists. The REM on line 4 also says "when it names a file", but `IF EXIST` also accepts a folder.
**Fix:** Either check `GSD_NODE_PATH` first again, or document the new order in setup.md.

### IN-03: `bootstrap.cjs --probe pins` now needs a prior restore, and its result depends on the state of the package cache

**Fix status:** fixed in `a096ea3`: the stale-package-bytes control uses stand-in packages in its run folder (removed in `finally`), so the probe needs no restore; README.md:33 updated.

**File:** `src/godot-game/tools/verification/bootstrap.cjs:221-241`; `README.md:33`
**Issue:** `pinControls` copies the four restored packages from the shared `global-packages` and fails with `PACKAGES_MISSING` when they are absent. On a fresh checkout, the static pins probe therefore fails until a restore has run, although README.md:33 says a fresh checkout "needs no other preparation". A stale cache also surfaces as `PACKAGE_HASH` from a probe that is otherwise declaration-only. The `stale-packages` copy is removed only on success, so a failed run leaves it in the run folder.
**Fix:** Document the restore-first order for `--probe pins`, or skip the real-cache leg (and keep the synthetic `stale-package-bytes` control) when the packages are absent. Remove the copy in a `finally`.

### IN-04: Running the editor without `--print-env` while a runner restores in the main checkout is unsafe, and only the docs guard against it

**Fix status:** skipped: the creator chose to leave it (setup.md already warns).

**File:** `src/godot-game/NuGet.config:4`; `docs/workflow/setup.md:113`
**Issue:** In the main checkout, the editor (default `%TEMP%\NuGetScratch`) and the runners (shared `nuget/scratch`) extract into the same `global-packages` folder but use different NuGet lock directories, so concurrent extraction of the same package is not serialized. setup.md:113 warns about this, but it is a common setup: the editor open while an agent runs checks.
**Fix:** Repeat the warning where developers open the editor, or have the runners detect a running Godot editor process for this checkout before restore.

### IN-05: workspace-migrate deletes the whole legacy `.phase1/packages` cache, not just the Godot packages

**Fix status:** skipped: the creator chose to leave it (the cache regenerates).

**File:** `src/godot-game/tools/workspace-migrate.cjs:129-130`
**Issue:** Only the four Godot package folders hold retired archive bytes. Deleting the whole cache also drops every other package, which must be downloaded again. This is not a correctness problem, since the cache can be regenerated.
**Fix:** Optional: move the cache and delete only the `godot.net.sdk`, `godot.sourcegenerators`, `godotsharp` and `godotsharpeditor` folders.

### IN-06: The test does not run the Codex `commandWindows` wrapper

**Fix status:** skipped: the creator chose to leave it (low risk).

**File:** `.codex/hooks.json:9`; `src/godot-game/tools/node-setup/hook.test.cjs:168-205`
**Issue:** The test runs the `.cmd` directly through `cmd.exe /c`, not the PowerShell `-Command "..."` wrapper Codex runs. The wrapper copies the existing session-path entry, so the risk is low. But if the host shell were PowerShell, it would expand `$top` and `$null` inside the outer double quotes before the inner PowerShell sees them.
**Fix:** Add one Windows test step that runs the `commandWindows` string as Codex does.

### IN-07: Leftover "verified feed" wording outside the diff

**Fix status:** fixed in `1f968b9`: the setup text now reads "pinned tools, a restored package folder and a checkout with a clean strict build".

**File:** `src/godot-game/tools/game-tests/catalog.cjs:151`
**Issue:** The case setup text still says "Use pinned tools, the verified feed and a checkout with a clean strict build." The feed is retired.
**Fix:** Change it to "pinned tools, a restored package folder and a checkout with a clean strict build".

## Documentation accuracy

Checked against the code. Inaccuracies are listed under the findings above (README.md:33 under IN-03, the setup.md:114 integrity bullet under WR-02, and the setup.md:85 hint behavior under WR-01). These statements match the code:
- setup.md's NuGet packages section and its migration step 3.
- cleanup.md: worktree `global-packages` is kept at task end and removed with the worktree, because `KEPT_LOCAL` has `nuget` and `removeIgnoredOutputs` deletes ignored output on `--remove-worktree`.
- repository-layout.md: the `nuget/` row and the legacy rows match `LEGACY_MAP`.
- verification.md.
- src/godot-game/README.md and tools/README.md.

---

_Reviewed: 2026-12-03T18:30:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: quick_
