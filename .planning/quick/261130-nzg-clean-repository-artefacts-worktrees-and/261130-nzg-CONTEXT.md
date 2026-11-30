# Quick Task 261130-nzg: Clean repository artefacts, worktrees and agent temp data; add a during-implementation disk cleanup rule - Context

**Gathered:** 2026-11-30
**Status:** Ready for planning

<domain>
## Task Boundary

The creator asked to: check out `dev` and pull; find repository artefacts and untracked/ignored files that can be deleted and delete them; delete all worktrees because no work is in progress; delete other temporary files the repository and AI agents produced (free space on C: and D: dropped during Phases 1–6); and add a rule that makes AI agents clean data *during* phase implementation, because test artefacts have filled the disk and stopped work.

Branch: `feature/261130-nzg-disk-cleanup` from `origin/dev` (16163c9). Disk at start: C: 7.7 GB free of 195 GB, D: 112 GB free of 905 GB.

</domain>

<decisions>
## Implementation Decisions

### Inventory at start (measured by the orchestrator, 2026-11-30)
- Main checkout `.local/`: downloads 1.3 GB, nuget 580 MB, tools 364 MB (keep, shared caches); temp/locks empty.
- Legacy `.phase1/` 11 GB: `tools/linux-vm` 8.2 GB, `cache/phase4-exports` 1.1 GB, `packages` 576 MB, `tools/linux-prep` 398 MB, Godot dupes ~370 MB, `http-cache`, `cli-home`, `feed`. Empty `.phase2/`, `.phase3/`, `.phase4/`.
- Ignored build leftovers from the pre-consolidation layout: `src/core/{bin,obj}`, `src/multiplayer-abstractions/{bin,obj}`, `tests/phase1/{bin,obj}`, `tools/code-rules/{bin,obj}` (whole `src/core`, `src/multiplayer-abstractions`, `tests/`, `tools/` folders contain only these), `src/godot-game/.godot` (8.5 MB). `.planning/tmp/` (10 phase-4 probe JSON files).
- Worktrees: `.claude/worktrees/hopeful-austin-f6bc67` (1.4 GB, clean and pushed), `.claude/worktrees/eager-ellis-f3c86f` (305 MB, detached at 5f68ae8 which only local branch `fix/04-godot-docs-project-policy` holds; PR #10 for that branch is MERGED, so the content is in `dev`), orphan `D:\GitWorktrees\KingdomZombies\kz-06-survivors-inventory-and-combat` (4 KB, no record).
- Local branches: every `feature/*`, `fix/04-*` and `claude/*` branch belongs to a MERGED or CLOSED PR (#1–#16).
- User PATH: 90 entries / 11.7k chars; 87 are `<task folder>/.dotnet/tools` entries left by dotnet first-run in worktrees, temp copies and `.phase1/cli-home`. Real entries: `C:\Users\User\AppData\Local\Microsoft\WindowsApps`, `C:\Users\User\.dotnet\tools`, `D:\Soft\GameEngines\Godot`.
- C: agent data: `AppData\Local\Temp\claude` ~80 MB of old session dirs; `AppData\Local\npm-cache` 431 MB; `.nuget\packages` 727 MB; `AppData\Local\NuGet` 189 MB; `.codex\visualizations` 1.7 GB; `.codex\archived_sessions` 598 MB; `.codex\.tmp` 56 MB; `.cache\codex-runtimes` 1.7 GB.
- Recycle bins are empty; most other C: usage (Documents 93 GB, Downloads 13 GB, AMD/Razer caches) is not agent-produced and is out of scope.

### Creator decisions (locked)
- Legacy `.phase1/`: run the full `workspace-migrate.cjs --apply`, including deleting the 8.2 GB Linux VM (the phase that next needs Linux testing recreates it under `.local/tools/linux-vm`). Then remove the empty `.phase2-4` folders.
- Worktrees: remove ALL linked worktrees and the orphan. The creator approved removing `eager-ellis-f3c86f` even though the cleanup command marks it `keep` (its commits are in merged PR #10). Use the project command where it accepts the target; otherwise `git worktree remove` (no `--force` unless only ignored files block it, which the creator approved by asking to delete all worktrees).
- Local branches: delete all merged/closed task branches (`feature/*`, `fix/04-*`, `claude/*`); KEEP `dev`, `main`, `archive/05-scope-amendment`, and the new task branch. Do not delete any remote branch.
- C: caches — delete all four groups: old Claude temp session dirs (keep the current session's `e89c243faecf3e0c` dir and `bundled-skills`), global npm and NuGet caches (`npm cache clean --force` / `dotnet nuget locals all --clear` or deleting the folders), `.codex\visualizations`, `.codex\archived_sessions`, `.codex\.tmp`, and `.cache\codex-runtimes`.
- User PATH: rewrite to the 3 real entries; save the old value to a backup file outside the repository first (e.g. `D:\EnvVariables\path-backup-2026-11-30.txt`, the creator already keeps an `EnvVariables` folder) and broadcast the change.
- Build outputs: delete with `workspace-cleanup.cjs --apply --build`, then remove the empty leftover legacy-layout folders (`src/core`, `src/multiplayer-abstractions`, `tests`, `tools` at the checkout root if they hold nothing tracked).

### New rule: clean during implementation (not only at task end)
- Add it to `docs/workflow/cleanup.md` (the owner of cleanup rules) with pointers from the places agents read during phase work (`docs/workflow/ai-collaboration.md` workspace-cleanup section and, if it fits, the repair cycle in `docs/workflow/local-testing.md`). Keep `AGENTS.md` as an index only.
- Content: check free space on the checkout drive and the system/temp drive before every heavy step (game run groups, exports, LAN/VM checks, full test gates); stop and clean when below a threshold; after each plan/wave/repair iteration, record the evidence the summary needs and then delete superseded runs, temp copies, `revision-control-*` fixture copies and probes from that iteration; never keep more than the latest run per check unless a record cites it; delete per-iteration `cli-home` folders; never leave persistent environment changes (the dotnet first-run PATH entries are the concrete failure).

### Claude's Discretion
- Exact thresholds (suggested: pause heavy work below 20 GB free on the checkout drive or 10 GB on the system drive) and wording.
- Whether to make a tool print free space (only if trivial; a documented rule is the required deliverable — no new code is required).
- How to prevent the dotnet first-run PATH pollution (e.g. `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0`, `DOTNET_NOLOGO`, `DOTNET_SKIP_FIRST_TIME_EXPERIENCE` in the runner environment) — research whether `dotnet.cjs` / runners set it and fix if it is a small, safe change.

</decisions>

<specifics>
## Specific Ideas

- Previous Phase 4 run output reached ~74 GB in one checkout; Phase 6 left dozens of `.local/temp/lan-checks/revision-control-*` copies, each with its own `cli-home`.
- Machine cleanup actions (PATH, C: caches, worktrees, branches, `.phase1` migration) are not committed; record in the SUMMARY what was deleted, sizes, and free space before/after on C: and D:.

</specifics>

<canonical_refs>
## Canonical References

- `docs/workflow/cleanup.md` — current task-end cleanup rules and command
- `docs/workflow/ai-collaboration.md` — phase branch/PR, workspace cleanup, task worktrees
- `docs/workflow/local-testing.md` — run grouping and phase repair cycle
- `docs/workflow/setup.md` — `.local/` layout, migration, VM
- `src/godot-game/tools/workspace-cleanup.cjs`, `workspace-migrate.cjs`, `workspace-paths.cjs`, `dotnet.cjs`

</canonical_refs>
