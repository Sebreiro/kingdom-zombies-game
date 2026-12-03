# Quick Task 261203-j2s: Download pinned NuGet packages automatically from nuget.org into the .local folder - Context

**Gathered:** 2026-12-03
**Status:** Ready for planning

<domain>
## Task Boundary

Opening the Godot project directly in the Godot 4.7.2 editor (without running the repository bootstrap) fails restore with NU1403 "Package content hash validation failed" for Godot.SourceGenerators, GodotSharp and GodotSharpEditor 4.7.2.

Cause: the five `packages.lock.json` files pin the four Godot packages (Godot.NET.Sdk, Godot.SourceGenerators, GodotSharp, GodotSharpEditor) to the bytes of the nupkgs inside the official Windows engine archive. `src/godot-game/NuGet.config` maps those IDs to a local feed `../../.local/nuget/feed` that only the bootstrap creates. Without the feed, NuGet uses whatever 4.7.2 copy is in the machine-wide cache `%USERPROFILE%\.nuget\packages`, and the Windows-archive, Linux-archive and nuget.org builds of the same version are byte-different, so the lock hash fails.

Goal: a new developer clones, opens the project in the Godot editor, and restore downloads the exact pinned versions automatically, with hash pinning (lock files) kept.

</domain>

<decisions>
## Implementation Decisions

### Package source
- The four Godot packages come from nuget.org (signed by the reserved Godot owner), at exact version 4.7.2, like every other dependency.
- Lock files keep `RestorePackagesWithLockFile`; regenerate the five `packages.lock.json` so their `contentHash` values are the nuget.org bytes. Lock hashes stay the integrity pin.

### Package folder (creator answer, verbatim intent: "By default .local/nuget but env var as an option - so AI could use it in some cases")
- Default: `src/godot-game/NuGet.config` sets `globalPackagesFolder` to the checkout's own `.local/nuget/...` packages folder (relative to the config file), and clears `fallbackPackageFolders`, so editor restores never read or write `%USERPROFILE%\.nuget\packages`.
- Option: an environment variable overrides the folder. NuGet's standard `NUGET_PACKAGES` already takes precedence over `globalPackagesFolder`; the runners' existing `isolationEnv` (workspace-paths.cjs) sets it to the shared root, so agents and runners keep using the one shared copy across worktrees. Document this override for agents.
- The default folder in the main checkout must be the same folder the runners use (shared root = main checkout `.local/nuget/packages` or whatever workspace-paths.cjs resolves), so the editor and runners share one copy there.

### Old verified-archive feed
- Remove it: the `godot-verified-archive` package source and its source mapping, the bootstrap step that verifies/copies the four archive nupkgs into `.local/nuget/feed`, and `toolchain.json` `managedPackages` / `managedPackageArchive` / package-signature notes that only serve it. Update tests that assert the feed, setup/verification/cleanup/layout docs that describe it.
- The engine archive itself (native Godot executable, GodotSharp directory) remains pinned and verified by the bootstrap; only the nupkg feed goes.

### One-time migration — superseded after research (orchestrator decision 2026-12-03)
- Do NOT evict anything from the existing shared `<shared>/nuget/packages`. The Phase 7 worktree and other branches still on the old locks use that folder with the archive bytes; the creator required that Phase 7 is not affected.
- Instead the new layout uses a NEW packages folder name, `<shared>/nuget/global-packages` (workspace-paths.cjs `NUGET_PACKAGES` for runners; `NuGet.config` `globalPackagesFolder` = `../../.local/nuget/global-packages`). Old branches keep `packages`; new branches download nuget.org bytes into `global-packages`. No eviction code, no migration command. The old `packages` folder and the old `feed` folder are left alone (cleanup keeps `.local/nuget/`); docs may note they can be deleted once no branch uses the old locks.
- Regenerate the game lock against an EMPTY `global-packages` folder (research: `--force-evaluate` writes stale hashes back if old bytes are present).

### Research open questions — resolved (orchestrator, Claude's discretion)
- Provenance rows in `docs/code/*.json` and the tests referencing `.phase1/feed/Godot.SourceGenerators.4.7.2.nupkg` / sha256 `ce2beb…`: retarget to the packages-folder nupkg path in the same style as the existing xunit rows, with the nuget.org nupkg sha256, and rebind `required-cases.json` with the existing `ac08-bindings.cjs --write` tool. Use the path form that matches how those rows are resolved (check whether the legacy `.phase1/` mapping resolves `packages` → the new `global-packages`; update the historical path map if needed).
- Closed Phase 4 rendered-source evidence format (`godotFeed`): do not rewrite historical evidence; new runs stop passing a feed (`RestoreSources=<feed>` removed). If a validator requires `godotFeed`, make it optional for new runs without invalidating old records.
- Linux bootstrap no longer needs the Windows archive (managed packages came from it); remove that dependency.

### Agent hooks use the repository's own Node (creator request added 2026-12-03: "Put node path to the local project folder - where it's copy located so project use own node same as with powershell")
- Problem observed: hook processes do not get the session PATH that `session-path.sh` writes (that only affects later Bash tool calls). The tracked `.claude/settings.local.json` has 15 JS hook commands whose inline resolver tries `C:/Users/User/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/bin/node.exe` (no longer exists), then `command -v node` (no Node on system PATH), then /usr paths, so the command becomes `""` and the hook errors. The `.sh` hooks `gsd-session-state.sh`, `gsd-graphify-update.sh`, `gsd-phase-boundary.sh` call bare `node` (with `set -e` in some → exit 127). `.codex/hooks/gsd-check-update.cmd` bakes the same Codex runtime path and a D:/Work absolute script path.
- Fix: one tracked launcher in `src/godot-game/tools/node-setup/` (e.g. `hook.sh`) that resolves the repository's shared Node exactly like `session-path.sh` (toolchain.json version, `KZ_SHARED_LOCAL` rule via `shared-root.sh`, else `<git common dir>/../.local/tools/node/<folder>`), prepends its folder to PATH, then runs the hook: `.js` with that node, `.sh` with sh/bash. Fallback when the shared Node is not installed: an absolute `command -v node`; if none, fail open (exit 0 with a one-line stderr hint pointing at the setup command) so a missing Node never blocks tool calls. Factor the resolution so `session-path.sh` and the launcher share one implementation.
- Rewrite every hook command in `.claude/settings.local.json` to `sh "$CLAUDE_PROJECT_DIR"/src/godot-game/tools/node-setup/hook.sh "$CLAUDE_PROJECT_DIR"/.claude/hooks/<file>` keeping matchers, timeouts and order. Keep `.claude/settings.json` SessionStart hook. Make the Codex `.cmd` use the repository Node too (relative to the repo, no machine paths), with a PowerShell/cmd equivalent if needed.
- Add a node --test that fails if any hook command in `.claude/settings.local.json` or `.codex/hooks*` contains a machine-specific absolute Node path or bypasses the launcher, so a GSD reinstall that re-bakes paths is caught. Document in setup.md (agent sessions section) that GSD updates may rewrite these and how to restore.
- Note: `gsd-node-runner.sh` (GSD-owned) is not modified.

### Claude's Discretion
- Exact folder name under `.local/nuget/` (reuse the existing runner packages folder name).
- Whether generated-source provenance hashes or other recorded DLL hashes need refreshing — verify whether nuget.org DLLs differ from the archive ones and update records if so.
- How the env var override is documented (setup.md and AGENTS-facing docs).

</decisions>

<specifics>
## Specific Ideas

- Error seen by creator: NU1403 for Godot.SourceGenerators.4.7.2, GodotSharp.4.7.2, GodotSharpEditor.4.7.2 in `src\godot-game\game\KingdomZombies.csproj`.
- Phase 7 implementation lives in another worktree (`feature/07-camp-economy-and-development`); this task must not touch it. Work happens in worktree `D:/GitWorktrees/KingdomZombies/kz-261203-j2s-nuget-auto-restore`, branch `feature/261203-j2s-nuget-auto-restore` from `origin/dev`, PR to `dev`.

</specifics>

<canonical_refs>
## Canonical References

- `src/godot-game/NuGet.config`, `src/godot-game/Directory.Build.props`, `src/godot-game/*/packages.lock.json`
- `src/godot-game/tools/verification/toolchain.json`, `src/godot-game/tools/workspace-paths.cjs`
- `docs/workflow/setup.md`, `docs/workflow/cleanup.md`, `docs/architecture/repository-layout.md`, `docs/workflow/verification.md`
- NuGet docs: globalPackagesFolder / NUGET_PACKAGES precedence, lock files and NU1403, packageSourceMapping.

</canonical_refs>
