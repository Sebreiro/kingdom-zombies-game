---
phase: quick-261203-j2s
plan: 01
subsystem: toolchain-and-agent-hooks
tags: [nuget, godot, lock-files, provenance, bindings, agent-hooks, node, docs]
status: complete
requires: []
provides:
  - Godot 4.7.2 packages restore from nuget.org into .local/nuget/global-packages (editor path, no bootstrap, no NU1403)
  - NuGet.config with nuget.org only, globalPackagesFolder ../../.local/nuget/global-packages and cleared fallback folders
  - bootstrap NuGet.config declaration checks and verifyGodotPackages (sha256 + contentHash of all four Godot packages)
  - agent hook launcher src/godot-game/tools/node-setup/hook.sh and node-path.ps1, with the hook-command guard test
  - generator provenance retargeted to the nuget.org nupkg and rebound
affects: [src/godot-game, docs/code, docs/workflow, docs/architecture, .claude, .codex, .github]
tech-stack:
  added: []
  patterns:
    - NUGET_PACKAGES (isolationEnv) overrides the checkout-relative globalPackagesFolder for runners and agents
    - One shared-Node resolution (kz_shared_node / Get-KzSharedNode) for the session hooks and the hook launcher
    - Fail-open hook launcher (exit 0 with one stderr hint when no Node exists)
key-files:
  created:
    - src/godot-game/tools/node-setup/hook.sh
    - src/godot-game/tools/node-setup/node-path.ps1
    - src/godot-game/tools/node-setup/hook.test.cjs
    - .planning/quick/261203-j2s-download-pinned-nuget-packages-automatic/261203-j2s-EVIDENCE.md
  modified:
    - src/godot-game/NuGet.config
    - src/godot-game/game/packages.lock.json
    - src/godot-game/tools/verification/toolchain.json
    - src/godot-game/tools/verification/bootstrap.cjs
    - src/godot-game/tools/workspace-paths.cjs
    - src/godot-game/tools/workspace-migrate.cjs
    - src/godot-game/tools/asset-pipeline/scenarios.cjs
    - src/godot-game/tests/verification/WorkspacePaths.cs
    - src/godot-game/tests/verification/EngineGeneratedTests.cs
    - src/godot-game/tests/verification/ExemptionValidator.cs
    - docs/code/engine-generated-spans.json
    - docs/code/generated-callsite-adaptations.json
    - src/godot-game/tools/verification/required-cases.json
    - .claude/settings.local.json
    - .codex/hooks.json
    - .codex/hooks/gsd-check-update.cmd
    - docs/workflow/setup.md
decisions:
  - "New shared packages folder name global-packages; the old shared nuget/packages and nuget/feed folders are left untouched for branches on the old locks (Phase 7)"
  - "workspace-migrate deletes the legacy .phase1/feed and .phase1/packages instead of moving them, because .phase1/packages now maps to global-packages"
  - "The C# fixed-row CanonicalHash baselines of the four changed registers are recomputed with the retarget (the plan listed only the identity, package hash and observation constants)"
  - "Guard-test machine-path fixtures are built from fragments so the diff-scoped machine-path gate stays clean"
metrics:
  duration: "about 3 h 45 min (2026-12-03 13:40-17:25 UTC, three sequential executors)"
  completed: 2026-12-03
actuals:
  tokens: 179000
  tasks: 3
  commits: 14
plan_head_before: f1d63440e45b64fdce8686a237b91b02947c331f
plan_head_after: e3c82c5d6b328066a7789dbeacffaff2adb9d1f7
---

# Quick Task 261203-j2s: Download pinned NuGet packages automatically Summary

The Godot 4.7.2 editor now restores the four Godot packages from nuget.org into the checkout's `.local/nuget/global-packages/` with lock-hash pinning kept, without the repository bootstrap and without NU1403; the verified-archive feed is retired, every agent hook runs on the repository's own Node through one fail-open launcher, and the generator provenance is retargeted to the nuget.org nupkg and rebound.

The detailed per-task record is [261203-j2s-EVIDENCE.md](261203-j2s-EVIDENCE.md). Paths are relative to the worktree root; `<shared>` is the main checkout's `.local` folder.

## Commits

| Commit | Subject | Task |
| --- | --- | --- |
| `af1ccdb` | feat(quick-261203-j2s): restore Godot packages from nuget.org into .local/nuget/global-packages | 1 |
| `daa805f` | build(quick-261203-j2s): pin the nuget.org Godot package hashes in the game lock | 1 |
| `c63fbf7` | fix(quick-261203-j2s): keep the cleanup Git-failure test outside the checkout under isolation TEMP | 1 (deviation) |
| `2791819` | docs(quick-261203-j2s): record task 1 evidence | 1 |
| `aa5399b` | test(quick-261203-j2s): add failing tests for the hook Node launcher and the hook-command guard | 2 (RED) |
| `db4b13f` | feat(quick-261203-j2s): run every agent hook on the repository's shared Node through one launcher | 2 (GREEN) |
| `869d57c` | docs(quick-261203-j2s): record task 2 evidence | 2 |
| `8bc5453` | feat(quick-261203-j2s): retarget generator provenance to the nuget.org nupkg and document the packages folder | 3 |
| `26bb012` | build(quick-261203-j2s): rebind the asset catalog to the feed-free export modules | 3 |
| `5f797ef` | build(quick-261203-j2s): rebind ac-08 source sets and add the hook launcher files | 3 |
| `8cfdcf3` | fix(quick-261203-j2s): build the guard's user and home folder fixtures from fragments | 3 (deviation) |
| `edb433d` | fix(quick-261203-j2s): recompute the register baseline hashes after the provenance retarget | 3 (deviation) |
| `7b8c52d` | build(quick-261203-j2s): rebind ac-08 source sets after the baseline hash update | 3 |
| `e3c82c5` | docs(quick-261203-j2s): record task 3 evidence | 3 |

## Task 1: nuget.org packages into .local/nuget/global-packages, feed retired

- NuGet.config: nuget.org only (`*` mapping), `globalPackagesFolder` `../../.local/nuget/global-packages`, cleared `fallbackPackageFolders`; the verified-archive source and its four-ID mapping are gone. toolchain.json pins the nuget.org sha256 and a new `contentHash` for each Godot package; the managed-archive key is gone. bootstrap.cjs checks the NuGet.config declarations, acquires only the native archive and runs `verifyGodotPackages` after the engine probe restore. workspace-paths.cjs, WorkspacePaths.cs, workspace-migrate.cjs and the asset pipeline no longer name the feed; `.phase1/packages` maps to `nuget/global-packages`.
- Lock regeneration (`dotnet restore KingdomZombies.slnx --force-evaluate -p:NuGetAudit=false` against an empty shared `global-packages`): only the game lock changed, three lines:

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

  The locked restore then passed (exit 0).

### Editor-path proof (first Task 1 verify command)

| Item | Run 1 | Run 2 (final) |
| --- | --- | --- |
| Tested revision | `daa805fa3954e6c93f8efa613c6b7ee65cd57ae3` | `c63fbf71f2f97b530fd10a8be6c040b26539bc36` |
| Latest run directory | `.local/temp/editor-proof/run-20261203T135135Z-3279` | `.local/temp/editor-proof/run-20261203T135900Z-815` |
| `commit` file | equal to HEAD | equal to HEAD |
| Exit status | 0 | 0 |
| Build log | `Build succeeded.`, 0 warnings, 0 errors, 00:00:09.29; no NU1403 | `Build succeeded.`, 0 warnings, 0 errors, 00:00:04.89; no NU1403, no NU1xxx |
| Marker check | 0 files under `%USERPROFILE%/.nuget/packages` newer than the marker | 0 files |
| Default NuGet HTTP cache in local application data | 60 MB → 63 MB (served the downloads, as for the real editor) | stayed 63 MB |

Package metadata in the copy's `.local/nuget/global-packages` (the folder its NuGet.config names relative to itself), identical in both runs and equal to toolchain.json:

| Package | Source | contentHash |
| --- | --- | --- |
| Godot.NET.Sdk | `https://api.nuget.org/v3/index.json` | `ZzETraZAWcCaNiuUtrYPt1Ud4C9VdSaDyUewr88uGjqYE4irALsGzbs+0ecTZzxtL1Co4QdkVjhOSqaN7MDgGw==` |
| Godot.SourceGenerators | `https://api.nuget.org/v3/index.json` | `PeYESFlRxlmeClrPhlMINhVvt2HiKnx2Ux/FYA10rimDevHljji3/jmRZOMo9XDNQsZzPH4uQmDyPgQgzTFvAg==` |
| GodotSharp | `https://api.nuget.org/v3/index.json` | `EPvfayB7b7MrBNdASvy86jRS5AbM9dprkVivcRD80g+ngn2M8KAIrBQH4NhyQL+pwxni0xVnuqhD9AFpZeNQpw==` |
| GodotSharpEditor | `https://api.nuget.org/v3/index.json` | `Fuf2rNvajla9N8Z+ksxsSIt326wsjpB2F2uZCtxkdfWIsApabCHy5fsE2EKxOlQ4NaINGdgMIv62D0n583qe1A==` |

The proof used no NUGET_* variable, so scratch went to the run's own `tmp` and the downloads went through the default NuGet HTTP cache in local application data, exactly as the editor in a fresh clone does.

### Second Task 1 verify command

- Attempt 1 at `daa805f`: exit 1, node --test 66/67; `workspace-cleanup.test.cjs` "Git failures stop with exit code 1" failed because the isolation TEMP put its "outside any repository" folder inside the worktree (pre-existing, environment dependent). Fixed in `c63fbf7` (`GIT_CEILING_DIRECTORIES`).
- Final at `c63fbf71f2f97b530fd10a8be6c040b26539bc36`: exit 0. node --test (workspace-paths, workspace-migrate, workspace-cleanup, export-guards, shared-files) tests 67, pass 67, fail 0; export-layout self-test 1/1; feed-helper grep 0 files; only the game lock differs from origin/dev, with 3 nuget.org contentHash prefixes; locked restore exit 0; strict solution build `Build succeeded.`, 0 warnings, 0 errors; `bootstrap.cjs --probe pins` `"status":"pass"` (run `.local/runs/verification/fbe127d4-9252-436d-8df4-11e88d293cb9`, 14 controls including `extra-nuget-source:PINS_MISMATCH`, `missing-packages-folder:PINS_MISMATCH`, `stale-package-bytes:PACKAGE_HASH`); `bootstrap.cjs --probe engine` `"status":"pass"` (run `5984149e-0b3f-45c2-a58d-6b683505bb0d`).

## Task 2: agent hooks on the repository's own Node

- `shared-root.sh`/`.ps1` gain `kz_shared_node`/`Get-KzSharedNode`; `session-path.sh`/`.ps1` use them with byte-identical output. New `hook.sh` launcher and `node-path.ps1`. All 19 hook commands in `.claude/settings.local.json` run `sh "$CLAUDE_PROJECT_DIR"/src/godot-game/tools/node-setup/hook.sh "$CLAUDE_PROJECT_DIR"/.claude/hooks/<file>` (diff touches only those 19 lines). The Codex check-update entry and `.cmd` resolve the repository Node with no machine path. No file under `.claude/hooks/` and no `.codex/hooks/*.js` changed.
- RED at `aa5399b`: hook.test.cjs tests 9, pass 1, fail 8.
- Verify at `db4b13f0bf1594d26382b5e3e8d66718e2025607`: exit 0; hook.test.cjs + session-path.test.cjs tests 27, pass 27, fail 0; three settings files parse; launcher count 19 (baseline 0); `codex-runtimes` 0 (baseline 15 + 1); drive-qualified paths in the Codex files 0 (baseline 2 + 1); real `gsd-read-guard.js` run through the launcher with a node-free PATH: exit 0.
- No Node at all (empty shared root, node-free PATH): exit 0, one stderr line `hook.sh: no Node for gsd-read-guard.js; install the shared Node: sh src/godot-game/tools/node-setup/setup.sh (docs/workflow/setup.md)`.

## Task 3: provenance retarget, bindings, docs, final checks

- 501 `package` values in the five registers name `.phase1/packages/godot.sourcegenerators/4.7.2/godot.sourcegenerators.4.7.2.nupkg`; 504 archive generator hashes became `d6f51b66fa17550bcfcbc38aae340e71f1c7298b24236df0935e4edcd67454be`. Observation hashes recomputed (recorded values reproduced first): inspection03 → `14904963247c…`, inspection26 → `3f4b09774dd7…`, inspection23 → `03517d89de63…`. Register file hashes rebound in the verification catalog (spans 3, callsite 4, layout 1, engine-adaptations 1). C# constants, pin-edge location (`project/NuGet.config actual declarations`), CI cache path (`.local/nuget/global-packages`) and docs updated; retired-feed docs wording 0 lines (baseline 9).
- `asset-bindings --write` (stale after Task 1) cascaded into the asset catalog, delivery.json and pack-index.json. `ac08-bindings --write` needed two rounds (the second after deviation 2) and added the three node-setup rows.
- Final verify at `7b8c52dec48eb1ced6f36d67260cf9f7b42a72ff` (16:35:46Z-17:22:26Z): exit 0.
  - Gates: retired identity/hash/old observation hashes 0 files (baseline 9); packages-folder identity 501 (baseline 0); docs wording 0; non-planning machine-path lines 0; tracked tree clean.
  - `PASS ac08-bindings 7b8c52dec48e rows=615 checked=301 sourceStages=19 callers=6 repositorySha256=2ddaa0b1299fbb72aa2b59d164543fc70416168a45ae63bb99b25027f76d2ce4`
  - `PASS asset-bindings modules=423 valid=180`
  - `PASS current-replay 57 historical, 23 changed, 22 added; sourceInputsSha256 7df4e2f00b2a9d7cf5eddf190b82c6a634e197ba865a97c47cc20ff278f6fec6`
  - node --test bindings, workspace-paths, hook: tests 47, pass 47, fail 0
  - Rebind gates: `PASS ac08 current, callers=6 staged=9 registries=4`; `PASS assets modules=423 base=423 check passed`; `PASS history 560 records unchanged`
  - Docs group: `PASS 36/36 selected obligations`, nonce `7b866544-1a5c-4627-90fd-2c948934344e`
  - Pins group: `PASS 27/27 selected obligations`, nonce `f02d4a9f-8429-4aed-b3da-c8b03351c6a8`
  - The 33 exemption, generated-adapter and engine-generated cases: `PASS 33/33 selected obligations`, nonce `787edef5-2dc8-4053-b024-ce4e247d2e69`
  - User PATH entries naming this worktree: 0

## Free space

| Point | C: | D: |
| --- | --- | --- |
| Task 1 start | 12G | 50G |
| Before lock regeneration | 11.2 GiB | 49.5 GiB |
| Before editor proof run 1 | 11.2 GiB | 49.1 GiB |
| Before editor proof run 2 / after the second verify command | 11.2 GiB | 48.4 GiB |
| Task 1 end | 11.2 GiB | 48.1 GiB |
| Task 2 start and end (no heavy step) | 12G | 49G |
| Task 3 start | 12G | 49G |
| Before Task 3 verify attempt 2 | 11.2 GiB | 48.0 GiB |
| After attempt 2 | 11.2 GiB | 47.1 GiB |
| Before attempt 3 | 11.2 GiB | 58.0 GiB |
| After the final verify | 11.2 GiB | 40.5 GiB |
| After deleting the proof and retarget scratch | 11.2 GiB | 41.1 GiB |

C: stayed above the 10 GiB minimum and D: above 20 GiB at every heavy step.

## Shared folders (Phase 7 unaffected)

| Folder | Before (Task 1 start) | After (Task 3 checks) |
| --- | --- | --- |
| `<shared>/nuget/packages` | dir mtime 2026-11-23 17:08:54.517794400 +0100; newest file 2026-11-23 17:08:54.5488008; 1904 files | identical |
| `<shared>/nuget/feed` | dir mtime 2026-11-13 18:02:56.373352400 +0100; newest file 2026-08-17 03:57:16; 4 files | identical |
| `<shared>/nuget/global-packages` | absent | created; 42 package folders |

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Cleanup Git-failure test under the isolation TEMP**
- Found during: Task 1, second verify command
- Issue: `workspace-cleanup.test.cjs` created its "outside any repository" folder under `os.tmpdir()`, which the isolation env points inside the worktree, so Git found the worktree.
- Fix: `GIT_CEILING_DIRECTORIES` set to the temporary parent for that test.
- Commit: `c63fbf7`

**2. [Rule 1 - Bug] Literal machine-path text in Task 2's guard fixtures**
- Found during: Task 3 verify attempt 1 (diff-scoped machine-path gate)
- Issue: `hook.test.cjs` held `/Users/u/...` and `/home/u/...` literals, contrary to the plan's fragment rule.
- Fix: `userFolder(folder, rest)` fragment helper; hook.test.cjs 9/9 pass.
- Commit: `8cfdcf3`

**3. [Rule 1 - Plan gap] Fixed-row CanonicalHash baselines of the retargeted registers**
- Found during: Task 3 verify attempt 2 (`FAIL 23/33`, ten assertion failures)
- Issue: the C# tests pin CanonicalHash of fixed register rows, which contain the retargeted package identity; the plan listed only the identity, package hash and observation constants.
- Fix: four baselines recomputed (old values reproduce at origin/dev with a node recomputation; new values match the C# actual values): engine-adaptations `local` → `5f72531b…`, layout `members` → `c97ce48c…`, callsite first 18 rows → `c5ddb21a…`, spans first 220 rows → `6e5bc2dd…`, in EngineGeneratedTests.cs, ExemptionTests.cs, ExemptionValidator.cs, GeneratedCallSiteAdapterTests.cs and GodotCallSiteAdapterTests.cs (the last three are outside the plan's file list); ac-08 rebind round 2 in `7b8c52d`.
- Commit: `edb433d`

### Environment notes

- At `7b8c52d`, the 33 cases hit CHILD_TIMEOUT (no assertion failure) while the Phase 7 worktree ran its own phase-end checks on the same machine: probe `FAIL 31/33`, verify attempt 3 `FAIL 29/33`, the four alone under load `FAIL 1/4`; the two first timed-out cases alone passed `PASS 2/2`. Once the Phase 7 runs ended, the unchanged revision passed the full chain with `PASS 33/33`. Case deadlines were not changed.
- Task 2's planned output identity checks and Task 1's notes are in the evidence file.

## Known Stubs

None.

## Cleanup

- `dotnet build-server shutdown` run after Task 1 and after Task 3 (MSBuild and compiler servers shut down; no dotnet process left).
- Deleted with `workspace-cleanup.cjs --apply --path`: `.local/temp/editor-proof` (621 MB, both proof runs), `.local/temp/j2s-retarget` (scratch scripts), then `.local/temp/j2s-notes` (notes and verify logs, after the evidence commit). Other `.local/temp` and `.local/runs` output is left for task-end cleanup and worktree removal.
- User PATH: 0 entries under this worktree. Shared `nuget/packages` and `nuget/feed` unchanged.

## How to reproduce

From the worktree root in Git Bash, with the pinned SDK 10.0.404 installed and api.nuget.org reachable:

1. Node: `eval "$(sh src/godot-game/tools/node-setup/setup.sh --check)"` (prints the PATH line for the shared Node 24.22.1; use `setup.sh` without `--check` to install it).
2. Editor-path proof (truth 1), in a fresh shell that has not evaluated `--print-env`. It makes a fresh `git archive HEAD` copy and builds it exactly as the Godot 4.7.2 editor does; expected: exit 0, `Build succeeded` with no NU1403, the four packages from api.nuget.org with the toolchain.json contentHash in the copy's `.local/nuget/global-packages`, nothing new under `%USERPROFILE%/.nuget/packages`:

```sh
r="$(pwd -W 2>/dev/null || pwd)" && b="$r/.local/temp/editor-proof" && p="$b/run-$(date -u +%Y%m%dT%H%M%SZ)-$$" && mkdir -p "$p/tmp" "$p/cli-home" "$p/checkout" && git rev-parse HEAD > "$p/commit" && git archive --format=tar -o "$p/source.tar" HEAD -- src/godot-game/game src/godot-game/core src/godot-game/multiplayer-abstractions src/godot-game/tools/code-rules src/godot-game/build 'src/godot-game/Directory.*' src/godot-game/global.json src/godot-game/NuGet.config src/godot-game/KingdomZombies.slnx src/godot-game/.config .editorconfig && tar -x -C "$p/checkout" < "$p/source.tar" && test -f "$p/checkout/src/godot-game/NuGet.config" && test ! -e "$p/checkout/.local" && printf '%s\n' "$p" > "$b/latest" && touch "$p/marker" && (cd "$p/checkout/src/godot-game/game" && env -u NUGET_PACKAGES -u NUGET_HTTP_CACHE_PATH -u NUGET_SCRATCH -u KZ_SHARED_LOCAL -u PHASE1_PACKAGE_CACHE DOTNET_CLI_HOME="$p/cli-home" TEMP="$p/tmp" TMP="$p/tmp" TMPDIR="$p/tmp" DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0 DOTNET_GENERATE_ASPNET_CERTIFICATE=false DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 dotnet build KingdomZombies.csproj -c Debug -p:GodotTargetPlatform=windows > "$p/build.log" 2>&1) && q="$(cat "$b/latest")" && test "$(cat "$q/commit")" = "$(git rev-parse HEAD)" && grep -q 'Build succeeded' "$q/build.log" && ! grep -q 'NU1403' "$q/build.log" && eval "$(sh src/godot-game/tools/node-setup/setup.sh --check)" && node -e "const fs=require('fs'),path=require('path'),q=process.argv[1],t=JSON.parse(fs.readFileSync('src/godot-game/tools/verification/toolchain.json','utf8'));for(const k of t.godotPackages){const m=JSON.parse(fs.readFileSync(path.join(q,'checkout','.local','nuget','global-packages',k.id.toLowerCase(),k.version,'.nupkg.metadata'),'utf8'));if(m.contentHash!==k.contentHash||!/api\.nuget\.org/.test(m.source))throw Error('package '+k.id)}" "$q" && { [ ! -d "$USERPROFILE/.nuget/packages" ] || [ -z "$(find "$USERPROFILE/.nuget/packages" -newer "$q/marker" -print -quit)" ]; }
```

   Afterwards delete the run with `node src/godot-game/tools/workspace-cleanup.cjs --apply --path .local/temp/editor-proof`.
3. Package, lock and bootstrap checks (expected: node --test fail 0, locked restore and strict build succeed, both probes `"status":"pass"`):

```sh
unset PHASE1_PACKAGE_CACHE && eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)"
node --test src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-migrate.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs src/godot-game/tools/asset-pipeline/export-guards.test.cjs src/godot-game/tools/asset-pipeline/shared-files.test.cjs
(cd src/godot-game && dotnet restore KingdomZombies.slnx --locked-mode --disable-parallel -p:NuGetAudit=false)
(cd src/godot-game && dotnet build KingdomZombies.slnx --no-restore --disable-build-servers -p:UseSharedCompilation=false -nodeReuse:false -p:NuGetAudit=false -v:q)
node src/godot-game/tools/verification/bootstrap.cjs --probe pins
node src/godot-game/tools/verification/bootstrap.cjs --probe engine
```

4. Hook launcher (expected: 27 pass, 19 launcher commands, the node-free run exits 0):

```sh
node --test src/godot-game/tools/node-setup/hook.test.cjs src/godot-game/tools/node-setup/session-path.test.cjs
grep -o 'node-setup/hook.sh' .claude/settings.local.json | wc -l
nonode="$(printf '%s' "$PATH" | tr ':' '\n' | while IFS= read -r d; do [ -e "$d/node" ] || [ -e "$d/node.exe" ] || printf '%s:' "$d"; done)" && printf '{}' | PATH="$nonode" sh src/godot-game/tools/node-setup/hook.sh .claude/hooks/gsd-read-guard.js; echo $?
```

5. Bindings, rebind gates and the C# groups (expected: every line `PASS`; docs 36/36, pins 27/27, cases 33/33). Run on an otherwise idle machine: under a concurrent phase-end run in another worktree, the bounded stages of ac-08.complete and the companion cases can hit CHILD_TIMEOUT.

```sh
node src/godot-game/tools/verification/ac08-bindings.cjs --check
node src/godot-game/tools/verification/asset-bindings.cjs --check
node src/godot-game/tools/verification/current-replay.cjs --check
node --test src/godot-game/tools/verification/bindings.test.cjs src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/node-setup/hook.test.cjs
node src/godot-game/tools/verification/rebind-gates.cjs --base origin/dev ac08 assets history
node src/godot-game/tools/verification/check.cjs --group docs
node src/godot-game/tools/verification/check.cjs --group pins
node src/godot-game/tools/verification/check.cjs --cases ac-08.complete,edge.rule-03.adjacency,edge.rule-03.empty,R-50.positive,R-50.negative,rules.xunit-producer-root,rules.xunit-producer-relocation,rules.xunit-producer-seed,rules.xunit-producer-bypass,rules.xunit-producer-shape,rules.xunit-producer-hash,rules.suppression-pragma,rules.suppression-semantic,rules.suppression-duplicate,rules.suppression-configuration,rules.suppression-effective,rules.generated-claims,rules.exemption-executable-positive,rules.exemption-executable-negative,rules.godot-companion-positive,rules.godot-companion-negative,rules.exemptions,rules.generated-callsite-origin,rules.generated-callsite-boundary,rules.generated-layout-origin,rules.generated-layout-boundary,rules.line.invalid-utf8,rules.generated-syntax-origin,rules.generated-syntax-boundary,engine.generated-origin,engine.generated-boundary,engine.handwritten-partial,engine.fake-generated
```

6. Manual check (optional): open `src/godot-game/game/project.godot` in the Godot 4.7.2 editor started without the `--print-env` variables and build. Restore finishes without NU1403, and the packages land in the checkout's `.local/nuget/global-packages/`.
7. Finish with `dotnet build-server shutdown` in the `--print-env` shell and check that the user PATH has no entry under the checkout: `powershell -NoProfile -Command '[Environment]::GetEnvironmentVariable("Path","User")'`.

## Self-Check: PASSED

- Files: `src/godot-game/tools/node-setup/hook.sh`, `node-path.ps1`, `hook.test.cjs` and the evidence file exist.
- Commits: all 14 commits above are ancestors of HEAD `e3c82c5`.

## Review fixes

The fixes for [261203-j2s-REVIEW.md](261203-j2s-REVIEW.md). WR-01, WR-02, WR-03, IN-01, IN-02, IN-03 and IN-07 are fixed. IN-04, IN-05 and IN-06 were left as they are. That was the orchestrator's decision, not the creator's: IN-04 is a documented editor caveat, IN-05 removes only a legacy cache, and IN-06 is a test-coverage gap only.

| Commit | Finding | Change |
| --- | --- | --- |
| `72bbb3a` | WR-01 | hook.sh exits 1 instead of 0 when there is no Node, no hook file, or a hook of an unsupported type. Claude Code shows the one-line hint and does not block the call. Exit 2 is never used. hook.test.cjs and setup.md are updated to match. |
| `cd6b6af` | IN-01 | The launcher comment now says that kz_shared_node runs git on every call. |
| `86a5383` | WR-03 | The bootstrap NuGet.config check ignores comments and requires `packageSources` to start with `<clear />`. It counts every `<add>` element in any attribute order or closing form, and it allows only the nuget.org source. The pins probe has three new controls: `extra-nuget-source-reversed`, `extra-nuget-source-element` and `missing-nuget-clear`. |
| `6c0b8da` | WR-02 | `game-tests/basic.cjs` preparation runs `verifyGodotPackages` on the restore's `NUGET_PACKAGES` right after restore and before the build, and records `godot-packages.json`. This is the CI `check.cjs --pr` path and the strict build at the start of every game-test run. basic.test.cjs has an accept and reject control. setup.md states the exact coverage: lock, runner and engine-probe checks, and an editor-only restore that relies on nuget.org at the exact version. |
| `1fb25c5` | IN-02 | The Codex `gsd-check-update.cmd` uses `GSD_NODE_PATH` first when it names a file; a folder is ignored. A hook.test.cjs step covers both cases, and setup.md gives the order. |
| `a096ea3` | IN-03 | The `stale-package-bytes` control builds stand-in packages in its run folder and removes them in `finally`. `--probe pins` therefore needs no prior restore. README.md:33 is updated. |
| `1f968b9` | IN-07 | The verification case setup text no longer says "verified feed". |

The ac-08 and asset bindings needed no rebind. The fixed files carry `sha256: null` (outside-validator) rows. `ac08-bindings --write` converged in round 1 with no diff, so there is no rebind commit.

The gates ran at `1f968b972718849f78ef940ce4325314693b8218` in this worktree, in the `--print-env` isolation shell. Free space before the heavy steps was C: 11.2 GiB and D: 41.1 GiB. After the 33 cases it was C: 12G and D: 36G.

- `PASS ac08-bindings 1f968b972718 rows=615 checked=301 sourceStages=19 callers=6 repositorySha256=2ddaa0b1299fbb72aa2b59d164543fc70416168a45ae63bb99b25027f76d2ce4`
- `PASS asset-bindings modules=423 valid=180`
- `PASS current-replay 57 historical, 23 changed, 22 added; sourceInputsSha256 7df4e2f00b2a9d7cf5eddf190b82c6a634e197ba865a97c47cc20ff278f6fec6`
- node --test, bindings + workspace-paths + hook: tests 47, pass 47, fail 0. The wider set (adds session-path, basic, catalog, runner, workspace-migrate, workspace-cleanup, export-guards, shared-files): tests 157, pass 157, fail 0.
- `bootstrap.cjs --probe pins`: `"status":"pass"`, run `a5ae9c60-1d69-4ce9-8d37-86f1e296fa3d`, 17 controls.
- Rebind gates: `PASS ac08 current, callers=6 staged=9 registries=4`; `PASS assets modules=423 base=423 check passed`; `PASS history 560 records unchanged`
- Docs group: `PASS 36/36 selected obligations`, nonce `f7b24524-0a4d-4949-89f4-b58a0c0b9e2e`
- Pins group: `PASS 27/27 selected obligations`, nonce `d8300390-ffd4-42f3-9ae7-286fac406761`
- The 33 cases: `PASS 33/33 selected obligations`, nonce `15889dd7-f60e-4dcd-b41c-bbf03dbbe9cb` (17:44:48Z to 18:28:25Z). No CHILD_TIMEOUT. Only idle MSBuild and compiler server nodes were running.
- User PATH: 0 entries under this worktree.

In step 4 of How to reproduce, the run with no node on PATH still finds the shared Node and exits 0. Only when no Node exists at all (shared Node not installed and none on PATH) does the launcher now exit 1 with its hint, where it used to exit 0.
