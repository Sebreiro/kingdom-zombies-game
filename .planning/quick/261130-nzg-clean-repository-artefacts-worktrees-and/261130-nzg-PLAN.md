---
phase: quick-261130-nzg
plan: 01
type: execute
wave: 1
depends_on: []
# Task 1 changes only ignored/untracked folders and machine state (nothing committed); the files below are the
# committed changes of Tasks 2 and 3.
files_modified:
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
autonomous: true
requirements: [QUICK-261130-NZG]

estimate:
  tokens: 180000
  raw_tokens: 180000
  tasks: 3
  confidence: low

must_haves:
  truths:
    - "The main checkout has no legacy `.phase1`-`.phase4` folders, no ignored `bin/`, `obj/` or `.godot/` output, no `.planning/tmp/`, and no empty legacy-layout folders `src/core`, `src/multiplayer-abstractions`, `tests` or `tools`; `.local/tools`, `.local/downloads` and `.local/nuget` remain, and the cleanup dry run with `--build` reports 0 outputs to delete."
    - "`git worktree list` shows only the main checkout; `hopeful-austin-f6bc67`, `eager-ellis-f3c86f` and the orphan `kz-06-survivors-inventory-and-combat` folder are gone, removed without `--force` and with no tracked or untracked work lost."
    - "Local branches are `dev`, `main`, `archive/05-scope-amendment` and `feature/261130-nzg-disk-cleanup`, except any branch that failed the containment gate, which is kept and listed in the SUMMARY for the creator. Every deleted branch had no OPEN pull request and a tip shown to be contained in a remote-known commit: equal to the `headRefOid` of a MERGED or CLOSED pull request, or contained in an `origin/*` ref (a branch without a pull request: contained in `origin/dev`). Its tip SHA and gate route are in the SUMMARY, and no remote branch was deleted."
    - "The user `Path` holds exactly the 3 real entries, its previous raw value and registry kind are saved outside the repository, and it still holds 3 entries after the docs check has run `dotnet` with a CLI home that had never run before."
    - "Every child environment the tools build for `dotnet` (`isolationEnv`, `--print-env` and the asset pipeline `environment()`) sets `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0`, `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` and `DOTNET_NOLOGO=1`, even when the parent environment says otherwise, and tools tests cover it."
    - "The cleanup command's first lines report free space on the checkout drive and on the user profile drive, and its tests check that line."
    - "`docs/workflow/cleanup.md` has a `## During a task` section with free-space thresholds before heavy steps, deletion of superseded runs and temporary copies after each plan, wave or repair iteration once the evidence is recorded, the latest-run-per-check rule, CLI-home deletion and the no-persistent-environment rule with the dotnet cause. `ai-collaboration.md` and `local-testing.md` link to it. `local-testing.md` and `verification.md` carry the dated creator-approved amendment. The docs check group passes."
    - "The SUMMARY records what was deleted with sizes, what was kept and why, and free space on C: and D: before and after."
  artifacts:
    - path: src/godot-game/tools/workspace-paths.cjs
      provides: "isolationEnv and ISOLATION_KEYS with the three dotnet first-run opt-outs"
      contains: "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"
    - path: src/godot-game/tools/asset-pipeline/check.cjs
      provides: "environment(directory) with the same dotnet first-run opt-outs after it strips inherited DOTNET_ keys"
      contains: "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"
    - path: src/godot-game/tools/workspace-paths.test.cjs
      provides: "tests that every dotnet child environment turns off the PATH and certificate writes"
      contains: "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"
    - path: src/godot-game/tools/workspace-cleanup.cjs
      provides: "free-space report line in every run of the cleanup command"
      contains: "statfsSync"
    - path: docs/workflow/cleanup.md
      provides: "the during-task cleanup rule (owner of the rule)"
      contains: "## During a task"
  key_links:
    - from: src/godot-game/tools/verification/check.cjs
      to: src/godot-game/tools/workspace-paths.cjs
      via: "environment(root) spreads workspace.isolationEnv(root), so the docs, rules and phase runners inherit the opt-outs"
      pattern: "workspace\\.isolationEnv\\("
    - from: src/godot-game/tools/lan-checks/revisions.test.cjs
      to: src/godot-game/tools/workspace-paths.cjs
      via: "check.environment(project) -> isolationEnv; the per-copy DOTNET_CLI_HOME override no longer triggers a user PATH write (source of 62 of the 87 bad entries)"
      pattern: "check\\.environment\\(project\\)"
    - from: src/godot-game/tools/workspace-paths.cjs
      to: "--print-env shells (docs/workflow/setup.md)"
      via: "printEnv emits every ISOLATION_KEYS entry, so manual dotnet sessions get the opt-outs too"
      pattern: "ISOLATION_KEYS"
    - from: docs/workflow/ai-collaboration.md
      to: docs/workflow/cleanup.md
      via: "Workspace Cleanup bullet linking cleanup.md#during-a-task"
      pattern: "cleanup\\.md#during-a-task"
    - from: docs/workflow/local-testing.md
      to: docs/workflow/cleanup.md
      via: "repair-cycle step 6 and the evidence paragraph link cleanup.md#during-a-task"
      pattern: "cleanup\\.md#during-a-task"
---

<objective>
Free the disk space that Phases 1-6 consumed in the main checkout, its worktrees and agent caches on C:, stop the .NET first-run step from polluting the user `Path`, and add a rule that makes agents clean up during phase work rather than only at task end.

Purpose: test artefacts filled the disk and stopped work (C: 7.7 GB free, 87 of 90 user `Path` entries are dead `.dotnet\tools` folders of deleted task copies). The creator approved every deletion in the quick task CONTEXT; this plan carries them out with live confirmation and prevents the two causes from recurring.

Output:
- Machine and checkout cleanup with measured results in the SUMMARY (not committed).
- Tools commit: dotnet first-run opt-outs in every tool-built child environment, plus a free-space line in the cleanup command, with tests.
- Docs commit: `## During a task` in `docs/workflow/cleanup.md`, pointers, the dated amendment in `local-testing.md` and `verification.md`, and the isolation variable list in `setup.md`.

Decision sources: every action below implements a locked "Creator decision" from 261130-nzg-CONTEXT.md (`<decisions>`; the CONTEXT has no D-NN numbering, so tasks cite the decision by name). Claude's discretion items (thresholds, free-space tool line, dotnet fix scope) are resolved and justified in the task actions.

Tracer-first does not apply: the three tasks are independent deliverables with no shared layer. Each is verified end to end on its own, and Task 3's docs check doubles as the real-SDK control for Task 2 (it runs `dotnet` with a CLI home that has never run, then the user `Path` count is checked).
</objective>

<execution_context>
@D:/Work/Games/KingdomZombies/.claude/gsd-core/workflows/execute-plan.md
@D:/Work/Games/KingdomZombies/.claude/gsd-core/templates/summary.md
</execution_context>

<context>
@.planning/STATE.md
@AGENTS.md
@.planning/quick/261130-nzg-clean-repository-artefacts-worktrees-and/261130-nzg-CONTEXT.md
@.planning/quick/261130-nzg-clean-repository-artefacts-worktrees-and/261130-nzg-RESEARCH.md
@docs/workflow/cleanup.md
@docs/workflow/ai-collaboration.md

Environment facts (checked while planning, 2026-11-30):
- Work happens in the main checkout on branch `feature/261130-nzg-disk-cleanup` (from origin/dev 16163c9). No worktree isolation; run every command from the checkout root in the Bash tool (Git Bash).
- The CONTEXT step "check out `dev` and pull" is done: the orchestrator checked out local `dev` and ran `git pull --ff-only` (already up to date at 16163c9) before creating the task branch. Step A only re-confirms it.
- `node` is not on PATH. Prefix commands with `export PATH="$PWD/.local/tools/node/node-v24.22.1-win-x64:$PATH" &&` (the pinned Node 24.22.1; `fs.statfsSync` works there: D: 119.2e9 bytes free, C: 8.2e9 bytes free at planning time).
- PowerShell from Git Bash: `powershell -NoProfile -Command '...'` with a single-quoted bash string so `$` is not expanded; strip `\r` from its output before comparing (`| tr -d '\r'`). PowerShell script files are blocked by execution policy.
- `gh` 2.103.3 is at `/c/Program Files/GitHub CLI/gh` and on PATH.
- Live state at planning: `git worktree list` = main + `.claude/worktrees/eager-ellis-f3c86f` (detached 5f68ae8) + `.claude/worktrees/hopeful-austin-f6bc67` (detached 88953aa); `worktrees.root` = `D:/GitWorktrees`, which holds only `KingdomZombies/kz-06-survivors-inventory-and-combat`. 21 local branches; `feature/261123-orf-worktree-removal-failure` and `feature/261123-tfx-test-fixture-cleanup` still have remote branches, so their PR state must be read live.
- `src/godot-game/tests/verification/WorkspacePaths.cs` is sha256-pinned in `src/godot-game/tools/verification/required-cases.json` (`repository-sources-17`); every file this plan edits is an `outside-validator` row with `sha256: null`, so no manifest rebind is needed.

Grep-gate baselines at HEAD 16163c9 (each gate below must change from these values):
- `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH` in workspace-paths.cjs, workspace-paths.test.cjs, asset-pipeline/check.cjs, docs/workflow/setup.md, docs/workflow/cleanup.md: 0 each.
- `Free space` and `statfsSync` in workspace-cleanup.cjs: 0; `Free space` in workspace-cleanup.test.cjs and docs/workflow/cleanup.md: 0.
- `^## During a task` in cleanup.md: 0; `cleanup.md#during-a-task` in ai-collaboration.md, local-testing.md, verification.md: 0 each; `261130-nzg` in local-testing.md and verification.md: 0 each.
- Negative gates: `repair attempts until the task ends` in local-testing.md: 1 (must become 0); `Preserve earlier attempts` in verification.md: 1 (must become 0).
</context>

<tasks>

<task type="auto">
  <name>Task 1: Clean the checkout, worktrees, branches, user Path and agent caches (machine state, no commit)</name>
  <files>Ignored or untracked only, deleted and not committed: .phase1/, .phase2/, .phase3/, .phase4/, .local/temp/, .local/locks/, .planning/tmp/, src/core/, src/multiplayer-abstractions/, tests/, tools/, src/godot-game/.godot/, .claude/worktrees/eager-ellis-f3c86f/, .claude/worktrees/hopeful-austin-f6bc67/. Outside the repository: user Path (registry), the backup file, and the C: caches named in the action.</files>
  <read_first>
    - .planning/quick/261130-nzg-clean-repository-artefacts-worktrees-and/261130-nzg-CONTEXT.md (Inventory at start, Creator decisions)
    - .planning/quick/261130-nzg-clean-repository-artefacts-worktrees-and/261130-nzg-RESEARCH.md (section 5 Gotchas for the cleanup execution)
    - docs/workflow/cleanup.md (Worktrees, Cleanup command)
  </read_first>
  <precondition>The checkout is on `feature/261130-nzg-disk-cleanup`, `git status --porcelain` lists only the untracked `.planning/quick/261130-nzg-clean-repository-artefacts-worktrees-and/` folder, and `gh auth status` succeeds; if any fails, stop and report.</precondition>
  <reversibility rating="one-way">The deletions are irreversible, but each is already settled in CONTEXT.md (261130-nzg-CONTEXT.md, "Creator decisions (locked)"), so no new checkpoint:decision is inserted. The Path rewrite is reversible from the backup file.</reversibility>
  <action>
Carry out the CONTEXT "Creator decisions (locked)" in this order. Confirm each scope from live output first (MUTABLE-SCOPE AUTHORITY): the CONTEXT inventory is a guide, the live `git worktree list`, dry runs and `gh` answers decide. Write every measurement into a scratch notes file in the session scratchpad as you go; the SUMMARY needs them. Delete folders with Node `fs.rmSync(path, {recursive: true, force: false, maxRetries: 3})` (it handles Windows long paths and read-only files), never with `rm -rf` or Explorer. If any step refuses or fails unexpectedly, stop that step, keep what is there and report it; do not improvise a broader deletion.

Step A, baseline. Record free space on D: (checkout) and C: (user profile) with a Node one-liner over `fs.statfsSync` (`bavail * bsize`, report GiB with one decimal and raw bytes). Record `git worktree list --porcelain`, `git branch --list --format='%(refname:short) %(objectname:short)'`, and the user Path entry count. Run `git fetch --prune`, then confirm `git merge-base --is-ancestor dev origin/dev` succeeds (local `dev` holds no unpushed commit) and record `git rev-parse dev origin/dev`. Then run `dotnet build-server shutdown` so no build server holds files in the checkout or a worktree.

Step B, legacy folders (decision "Legacy .phase1/"). Run `node src/godot-game/tools/workspace-migrate.cjs` (dry run). Expect exit 0, no refusal, the `.phase1/tools/linux-vm` deletion (about 8.2 GB) listed, `linux-prep` and `feed` listed as moves. Record the listed items and sizes. Then run it with `--apply` and expect exit 0. Confirm `.phase1` to `.phase4` no longer exist (the tool prunes empty legacy folders). If an empty `.phase2`-`.phase4` remains, remove it with non-recursive `rmdir`. Confirm `.local/locks` holds no file before Step C.

Step C, build outputs and scratch (decision "Build outputs"). Run `node src/godot-game/tools/workspace-cleanup.cjs --build` (dry run) and check its list against the CONTEXT inventory: `.local/locks`, `.local/temp`, the 10 `.planning/tmp/*.json` files, `src/core/{bin,obj}`, `src/multiplayer-abstractions/{bin,obj}`, `tests/phase1/{bin,obj}`, `tools/code-rules/{bin,obj}`, `src/godot-game/.godot`. Anything unexpected listed as delete, stop and report. Then run with `--apply --build` and expect exit 0. For each of `src/core`, `src/multiplayer-abstractions`, `tests`, `tools`: confirm `git ls-files -- <dir>` prints nothing and `find <dir> -type f` prints nothing, then remove only empty directories with `find <dir> -depth -type d -empty -delete` and confirm the folder is gone. If a file remains, keep the folder and report it.

Step D, worktrees (decision "Worktrees"). Run `node src/godot-game/tools/workspace-cleanup.cjs --worktrees-only` (dry run) and record each status. Expected: `hopeful-austin-f6bc67` removable, `eager-ellis-f3c86f` keep (commits not on any remote branch), and the orphan `D:/GitWorktrees/KingdomZombies/kz-06-survivors-inventory-and-combat` listed as `would remove orphan`. Do not pass eager-ellis to the tool: one refused target aborts the whole `--apply`.
  1. Run `node src/godot-game/tools/workspace-cleanup.cjs --apply --worktrees-only --remove-worktree .claude/worktrees/hopeful-austin-f6bc67 --remove-orphan D:/GitWorktrees/KingdomZombies/kz-06-survivors-inventory-and-combat` and expect exit 0. If the tool reports `failed` for a process holding files, run `dotnet build-server shutdown` again and rerun once.
  2. eager-ellis, removed by hand because the creator approved it although the tool keeps it. First confirm live: `git -C .claude/worktrees/eager-ellis-f3c86f rev-parse HEAD` equals the tip of local branch `fix/04-godot-docs-project-policy`; `gh pr list --state all --head fix/04-godot-docs-project-policy --json number,state` shows PR #10 MERGED; `git -C .claude/worktrees/eager-ellis-f3c86f status --porcelain` prints nothing (no tracked change, no untracked file). Then list its ignored entries with `git -C .claude/worktrees/eager-ellis-f3c86f status --porcelain --ignored` (lines starting with `!!`). For each ignored path: check that it resolves inside the worktree and contains no `.git` entry at any depth (if one does, stop and report it), record its size, then delete it with `fs.rmSync`. Finally run `git worktree remove .claude/worktrees/eager-ellis-f3c86f` without `--force`. If git still refuses or leaves a folder behind, stop and report; do not force or delete it by hand.
  3. Run `git worktree prune` and confirm `git worktree list` shows only the main checkout and `D:/GitWorktrees/KingdomZombies` has no child left. Leave the empty `D:/GitWorktrees/KingdomZombies` and `.claude/worktrees` folders in place.

Step E, local branches (decision "Local branches"). Keep `dev`, `main`, `archive/05-scope-amendment` and `feature/261130-nzg-disk-cleanup`. For every other local branch in the live list (expected: the `feature/*`, `fix/04-*` and `claude/*` branches), record its full tip SHA with `git rev-parse <branch>` and run `gh pr list --state all --head <branch> --json number,state,headRefName,headRefOid`. A MERGED or CLOSED state alone does not prove that local commits made after the PR are safe, so apply this containment gate to each branch:
  1. Any PR for the branch is OPEN: keep it.
  2. At least one PR is MERGED or CLOSED: delete with `git branch -D <branch>` only when the tip equals the `headRefOid` of one of those PRs, or `git branch -r --contains <tip>` lists at least one `origin/` ref (the same test as `git merge-base --is-ancestor <tip> origin/<ref>`). `-D` is needed because a squash-merged tip is not an ancestor of `dev`.
  3. No PR (typical for `claude/*`): delete with `git branch -d <branch>` only when `git merge-base --is-ancestor <branch> origin/dev` succeeds. If git refuses `-d`, keep the branch and do not escalate to `-D`.
  4. Any other case, including a tip that equals no PR `headRefOid` and is in no `origin/*` ref: keep the branch. Record it in the notes under `Kept branches` with its tip SHA, each PR number, state and `headRefOid`, and the containment result, so the orchestrator can ask the creator. Never delete it to make the Task 1 verify gate pass.
At planning, all 17 candidates passed. The 14 `feature/*` and `fix/04-*` tips each equal the `headRefOid` of a MERGED or CLOSED PR (#2-#16; `feature/05-ci-and-repeatable-game-testing` matches #15, not #11). The 3 `claude/*` branches have no PR and are in `origin/dev`. The live check decides. Never run `git push --delete` or any other remote branch deletion. For each deletion, record the branch, tip SHA, PR number and state, and the gate route that allowed it (matching `headRefOid`, the containing `origin/` ref, or `origin/dev`). A deleted tip stays recoverable with `git branch <name> <sha>` until git gc.

Step F, user Path (decision "User PATH"). Read the raw value and kind with `powershell -NoProfile -Command '$k = Get-Item HKCU:\Environment; $k.GetValueKind("Path"); $k.GetValue("Path", $null, "DoNotExpandEnvironmentNames")'`. Write the backup to `D:\EnvVariables\path-backup-2026-11-30.txt` (if that file already exists, use `path-backup-2026-11-30-2.txt`; create `D:\EnvVariables` only if missing): first line the registry kind, then the raw value on one line, then one entry per line. Confirm with `test -s` that the backup exists and its entry count matches the live count (expected 90). Classify every entry: the 3 real entries are `C:\Users\User\AppData\Local\Microsoft\WindowsApps`, `C:\Users\User\.dotnet\tools` and `D:\Soft\GameEngines\Godot`; every other entry must point into a task folder (a path containing `.dotnet\tools`, `.dotnet/tools`, `cli-home`, `.phase`, `.local\temp`, `.claude\worktrees`, `D:\GitWorktrees`, `tests\phase1\bin`, a `Temp` folder, or starting with `/tmp/`). If any entry is neither real nor a task-folder entry, stop before rewriting and report it. Otherwise run `powershell -NoProfile -Command '[Environment]::SetEnvironmentVariable("Path", "C:\Users\User\AppData\Local\Microsoft\WindowsApps;C:\Users\User\.dotnet\tools;D:\Soft\GameEngines\Godot", "User")'` (this writes the registry and broadcasts the setting change), read it back and confirm 3 entries. Running shells keep their old Path until restarted; note that in the SUMMARY.

Step G, C: caches (decision "C: caches"). Measure each target with `du -sm` before deleting, then delete with `fs.rmSync`. Targets: every child of `C:\Users\User\AppData\Local\Temp\claude` except `e89c243faecf3e0c` (the current session) and `bundled-skills`, skipping and reporting any child modified in the last 12 hours because another live session may own it; `C:\Users\User\AppData\Local\npm-cache`; `C:\Users\User\.nuget\packages`; `C:\Users\User\AppData\Local\NuGet`; `C:\Users\User\.codex\visualizations`; `C:\Users\User\.codex\archived_sessions`; `C:\Users\User\.codex\.tmp`; `C:\Users\User\.cache\codex-runtimes`. Delete the NuGet and npm folders directly, not with `dotnet nuget locals all --clear` (a shell with the project isolation loaded would clear the project's shared `.local/nuget` cache instead). If a folder is locked (for example while the Codex app runs), report the locked item and continue; do not stop processes or force. Never touch `C:\Users\User\.dotnet`, `.local/tools`, `.local/downloads` or `.local/nuget`.

Step H, result. Record free space on D: and C: again, the user Path count, `git worktree list`, the remaining local branches, and run `node src/godot-game/tools/workspace-cleanup.cjs --build` (dry run) expecting `Dry run: 0 output(s) would be deleted`. Keep the notes for the SUMMARY: per step, what was deleted with its size, what was kept and why, and free space before and after on both drives.
  </action>
  <verify>
    <automated>export PATH="$PWD/.local/tools/node/node-v24.22.1-win-x64:$PATH" && test -z "$(ls -d .phase1 .phase2 .phase3 .phase4 .planning/tmp src/core src/multiplayer-abstractions tests tools src/godot-game/.godot 2>/dev/null)" && test -d .local/tools && test -d .local/nuget && wt="$(git worktree list --porcelain)" && test "$(printf '%s\n' "$wt" | grep -c '^worktree ')" -eq 1 && br="$(git branch --list --format='%(refname:short)')" && test -z "$(printf '%s\n' "$br" | grep -v -x -e dev -e main -e archive/05-scope-amendment -e feature/261130-nzg-disk-cleanup)" && n="$(powershell -NoProfile -Command '([Environment]::GetEnvironmentVariable("Path","User") -split ";" | Where-Object { $_ }).Count')" && test "$(printf '%s' "$n" | tr -d '\r')" = 3 && out="$(node src/godot-game/tools/workspace-cleanup.cjs --build)" && printf '%s\n' "$out" | grep -q 'Dry run: 0 output(s) would be deleted'</automated>
  </verify>
  <done>No legacy `.phaseN`, build-output, `.planning/tmp` or empty legacy-layout folder remains; the shared `.local` caches remain. Only the main checkout is a worktree and the orphan folder is gone. Only the four kept local branches remain, every deleted branch passed the Step E containment gate, and no remote branch was touched. The user Path has 3 entries and the backup file named in the action exists with the old value. The listed C: caches are deleted or reported as locked or recently used. The notes hold sizes and free space before and after on C: and D:. Any branch, worktree or folder kept because live confirmation failed is a reported deviation, and the gate above then fails until the creator decides.</done>
</task>

<task type="auto" tdd="true">
  <name>Task 2: Stop dotnet first-run Path and certificate writes in tool-built environments, and report free space in the cleanup command</name>
  <files>src/godot-game/tools/workspace-paths.cjs, src/godot-game/tools/workspace-paths.test.cjs, src/godot-game/tools/asset-pipeline/check.cjs, src/godot-game/tools/workspace-cleanup.cjs, src/godot-game/tools/workspace-cleanup.test.cjs</files>
  <read_first>
    - src/godot-game/tools/workspace-paths.cjs (isolationEnv near line 108-125, ISOLATION_KEYS and printEnv near line 248-260)
    - src/godot-game/tools/workspace-paths.test.cjs (helpers scratch/repository/withShared near lines 15-43; the print-env test near line 237)
    - src/godot-game/tools/asset-pipeline/check.cjs (environment(directory) near lines 145-153; module.exports near line 710)
    - src/godot-game/tools/workspace-cleanup.cjs (imports lines 1-9, USAGE lines 21-30, execute() header log near line 539)
    - src/godot-game/tools/workspace-cleanup.test.cjs (invoke() near line 48; the first dry-run test near line 60)
  </read_first>
  <behavior>
    - The print-env test also finds the lines `export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0'`, `export DOTNET_GENERATE_ASPNET_CERTIFICATE='false'` and `export DOTNET_NOLOGO='1'`, and its existing check that the exported keys equal `ISOLATION_KEYS` still holds.
    - A new test sets `process.env.DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = '1'` and `DOTNET_GENERATE_ASPNET_CERTIFICATE = 'true'` for its duration (restored in `t.after`), then `paths.isolationEnv(<scratch repository>)` returns `'0'` and `'false'` for them and `'1'` for `DOTNET_NOLOGO`, and `require('./asset-pipeline/check.cjs').environment(<scratch dir>)` returns the same three values.
    - The first cleanup dry-run test also matches `/^Free space: checkout drive \d+\.\d GiB \(.+\), user profile drive \d+\.\d GiB \(.+\)$/m` in its output; every other cleanup test keeps passing unchanged.
  </behavior>
  <action>
Claude's-discretion item "How to prevent the dotnet first-run PATH pollution", resolved here. Root cause (RESEARCH section 2): the .NET SDK first run adds `<DOTNET_CLI_HOME>\.dotnet\tools` to the registry user Path once per new CLI home and generates an ASP.NET development certificate. Every runner, test copy and asset-pipeline run creates a new CLI home. The existing `DOTNET_SKIP_FIRST_TIME_EXPERIENCE` has been unsupported since .NET Core 3.0; do not add more uses of it, and leave the existing ones alone.

RED first. Extend the tests as the behavior block describes and run `node --test src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs`. The new assertions must fail. Put the new environment test in workspace-paths.test.cjs, named for the invariant that every dotnet child environment the tools build turns off the first-run Path and certificate writes. Use the file's existing `scratch`, `repository` and `withShared(t, '')` helpers so the real shared root is never touched. Then make it pass:

1. `workspace-paths.cjs` `isolationEnv`: add `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH: '0'`, `DOTNET_GENERATE_ASPNET_CERTIFICATE: 'false'` and `DOTNET_NOLOGO: '1'` after the TEMP/TMP/TMPDIR keys and before `...extra`. Callers may still override them, and inherited `process.env` values are overridden. Extend the comment above the function in one sentence: these keys stop the .NET first run from writing the user Path and the certificate store, a persistent machine change that outlives the deleted CLI home. Append the three keys to `ISOLATION_KEYS` so `--print-env` shells get them.
2. `asset-pipeline/check.cjs` `environment(directory)`: add `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH:'0'`, `DOTNET_GENERATE_ASPNET_CERTIFICATE:'false'` and `DOTNET_NOLOGO:'1'` to the returned object. The function strips inherited `DOTNET_*` keys and gives every run its own CLI home, so keys from `isolationEnv` never reach it. Keep the file's compact style. `export.cjs` `cleanEnvironment` copies only named keys, so its `RUNTIME_SEARCH_OVERRIDE` guard is unaffected.
3. `workspace-cleanup.cjs` (Claude's-discretion item "free-space report", trivial and tested): add a small function that returns one line, `Free space: checkout drive <n.n> GiB (<root>), user profile drive <n.n> GiB (<os.homedir()>)`. Compute it from `fs.statfsSync(...)` as `bavail * bsize / 1024 ** 3` with one decimal. When `statfsSync` throws, return `Free space: unavailable (<error code or message>)` and never fail the run. Log it right after the `Workspace cleanup (dry run|apply): <root>` header, so every dry run, `--apply` and `--worktrees-only` run shows it. Measure the user profile drive (`os.homedir()`), not `os.tmpdir()`: under the project isolation TEMP points into `.local/temp`, and on Windows the agent caches and system temp live under the profile on C:. Add one sentence to USAGE saying the run first prints free space on the checkout and user profile drives. Do not hard-code thresholds; `docs/workflow/cleanup.md` owns them (Task 3).

Do NOT change `src/godot-game/tests/verification/WorkspacePaths.cs` (C# `Isolate`). Record this decision in the SUMMARY. The file is sha256-pinned in `verification/required-cases.json`, so editing it needs a manifest rebind and makes the Phase 1 rule suite an affected regression. It is also not needed: `ProcessStartInfo.Environment` starts from the parent process environment, so C# fixtures started by any runner inherit the opt-outs from `isolationEnv`, and manual sessions get them through `--print-env`, which Task 3 documents.

Commit Task 2 as one commit after the tests pass (message names quick task 261130-nzg; end with the Co-Authored-By line from the session instructions).
  </action>
  <verify>
    <automated>export PATH="$PWD/.local/tools/node/node-v24.22.1-win-x64:$PATH" && node --test src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs && test "$(grep -v '^\s*//' src/godot-game/tools/workspace-paths.cjs | grep -c 'DOTNET_ADD_GLOBAL_TOOLS_TO_PATH')" -ge 2 && grep -q "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH:'0'" src/godot-game/tools/asset-pipeline/check.cjs && grep -q 'statfsSync' src/godot-game/tools/workspace-cleanup.cjs && out="$(node src/godot-game/tools/workspace-cleanup.cjs --worktrees-only)" && printf '%s\n' "$out" | grep -Eq '^Free space: checkout drive [0-9]+\.[0-9] GiB'</automated>
  </verify>
  <done>Both test files pass (workspace-paths gains one test, cleanup keeps its 27 tests with the added assertion), the RED run was observed failing first, and the pass counts are in the SUMMARY. `isolationEnv`, `--print-env` and the asset pipeline `environment()` set the three opt-outs. The cleanup command prints the free-space line. WorkspacePaths.cs is unchanged, with the reason in the SUMMARY. One commit.</done>
</task>

<task type="auto">
  <name>Task 3: Write the during-task cleanup rule, reconcile the preserve-until-task-end text, run the docs check and the Path control</name>
  <files>docs/workflow/cleanup.md, docs/workflow/ai-collaboration.md, docs/workflow/local-testing.md, docs/workflow/verification.md, docs/workflow/setup.md</files>
  <read_first>
    - docs/workflow/cleanup.md (whole file, 81 lines)
    - docs/workflow/local-testing.md (header amendments lines 3-7, Phase workflow step 6 line 16, Evidence paragraph line 68)
    - docs/workflow/verification.md (Shared test policy, line 15)
    - docs/workflow/ai-collaboration.md (## Workspace Cleanup, lines 16-20)
    - docs/workflow/setup.md (isolation variable paragraph line 76 and the --print-env block lines 78-91)
    - docs/workflow/shared-game-tests.md (Phase-end procedure step 4: a failed run's report feeds --failed REPORT)
  </read_first>
  <action>
Implements CONTEXT "New rule: clean during implementation (not only at task end)" and Claude's-discretion "Exact thresholds". Follow the repository doc conventions: plain imperative sentences; cleanup.md owns the rule and other pages only link to it; tables for location and action lists; relative exact-case links; lowercase anchors; unique headings. AGENTS.md stays unchanged (index only, per CONTEXT); its row already routes to cleanup.md.

1. `docs/workflow/cleanup.md`:
   - In `## When to clean up`, add one sentence: during a task, the `During a task` section below applies as well, and task-end cleanup still follows.
   - Insert a new section `## During a task` directly after `## When to clean up` (anchor `#during-a-task`). It states:
     (a) Free-space check. Before every heavy step, check free space on the checkout drive and the user profile drive. Heavy steps: rendered or LAN game-run groups, asset-pipeline runs and exports, VM or Linux checks, `--phase-end` or `--full` runs, the rebind gates. Use the cleanup dry run `node src/godot-game/tools/workspace-cleanup.cjs`: its first line after the header reports both values, and its list shows what can go. Thresholds: 20 GiB on the checkout drive and 10 GiB on the user profile drive (C: on the development PC). Below either one, clean as in (b) before starting. If that cannot reach the threshold, stop heavy work and report the numbers to the creator. Data outside the checkout's `.local/` and the task's own scratch is the creator's call. Give the reason in one clause: one rendered run adds up to 5 GB and one Phase 4 checkout reached about 74 GB.
     (b) After each plan, wave or repair iteration: first record the evidence as `#record-evidence-before-deleting-it` requires, then delete the iteration's superseded outputs. Present them as a table of location and action: superseded run folders under `.local/runs/<tool>/`; the build-output subfolders (`export`, `publish`, `portable`, `templates`, `proof-build`, `*-package`, `imported-game`, source copies) of kept runs older than 12 hours, keeping their logs, observations, images and summaries (creator instruction of 2026-11-29); `.local/temp/build-*` scratch; leaked `.local/temp/lan-checks/revision-control-*`, `stopped-control-*` and `controls` copies, each with its own CLI home; asset-pipeline scratch folders under `.local/temp` (audio, lifecycle, compiled-proof and tdd scratch); per-run `home` and per-copy `cli-home` folders inside runs and copies; probes and `.planning/tmp/`. The checkout's own `.local/temp/cli-home` may stay until task end.
     (c) Keep only the latest run per check, plus every run a record cites. Also keep a failed run's `game-tests` report file until its `--failed` rerun and the final selected-set pass are recorded, because `--failed REPORT` reads that file; its build outputs may go earlier. This keeps the shared-game-tests step 4 "keep its original report" compatible.
     (d) Never delete while a runner, build or game from the same checkout runs (a file in `.local/locks/` or a live process). Never delete outside the checkout's `.local/`, `.planning/tmp/` and the task's own scratch. Delete with Node `fs.rmSync` (recursive, with retries) because Windows long paths defeat other tools. Mid-task deletion is per folder, because `--apply` deletes all of `.local/runs` and `.local/temp`, including the latest runs.
     (e) After heavy steps, check that no persistent environment change appeared (link to `#processes-and-environment`).
   - In `## Processes and environment`, extend the existing sentence about persistent `PATH` entries without duplicating it. Say that the .NET SDK first run adds `<DOTNET_CLI_HOME>\.dotnet\tools` to the user `PATH` once for every new CLI home and creates a development certificate. `isolationEnv`, `--print-env` and the asset pipeline set `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0` and `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` to prevent this, so any new code that starts `dotnet` with its own `DOTNET_CLI_HOME` must set them too, and direct `dotnet` commands run only after `--print-env` (setup). Add the Windows check `[Environment]::GetEnvironmentVariable('Path','User')`: it must hold no entry under a task folder, and if one appears, remove it and report it. Mention that quick task 261130-nzg removed 87 such entries.
   - In `## Cleanup command`, add one sentence: every run first prints free space on the checkout and user profile drives.
2. `docs/workflow/ai-collaboration.md` `## Workspace Cleanup`: add one bullet. While a phase or quick task is in progress, check free space before heavy steps and delete superseded runs after each plan, wave or repair iteration, as [workspace cleanup](cleanup.md#during-a-task) describes.
3. `docs/workflow/local-testing.md`:
   - After the 2026-11-28 amendment paragraph, add a bold paragraph `**Amendment, creator-approved on 2026-11-30 (quick task 261130-nzg):**`. It says that superseded runs are deleted during the task once their results are recorded, following the [during-a-task rule](cleanup.md#during-a-task), because test outputs filled the disk and stopped work. The amended passages are step 6 and the first evidence paragraph. Where the older text differs, this amendment governs.
   - Step 6: append one sentence. After recording each repair iteration's results, delete its superseded runs as [workspace cleanup](cleanup.md#during-a-task) describes, before the next launch.
   - `## Evidence and broader verification`, first sentence of the first paragraph (it starts with "Preserve original reports" and keeps every attempt until the end of the task): replace it with two sentences. First: keep the reports, tested revisions, invocation IDs, logs, images and failures of the latest run per check, and of every run a record cites, until the task ends. Second: record the results of superseded runs and repair iterations, then delete their local files during the task as [workspace cleanup](cleanup.md#during-a-task) describes. Keep the following sentence about recording results and reproduction steps at task end, and the rest of the paragraph, unchanged.
4. `docs/workflow/verification.md` `## Shared test policy`, line 15, the second sentence (about earlier attempts and task cleanup): reword it. Record exact outcomes and replay steps of every attempt in the phase record. Keep the latest run per check and every run a record cites until the task ends. Delete superseded attempts during the task as [workspace cleanup](cleanup.md#during-a-task) describes (amendment, creator-approved on 2026-11-30, quick task 261130-nzg). Keep the rest of the paragraph unchanged.
5. `docs/workflow/setup.md` line 76 (the list of isolation variables every child receives): add `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0`, `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` and `DOTNET_NOLOGO=1`, with one clause on why (no user `PATH` entry or development certificate from the .NET first run). Mention that `--print-env` exports them too.

Then run the docs check and the real-SDK Path control for Task 2:
   - Before: record whether `.local/temp/cli-home/.dotnet` exists (expected absent, because Task 1 deleted `.local/temp`) and the user Path count (expected 3).
   - Run `node src/godot-game/tools/verification/check.cjs --group docs` (allow up to 20 minutes; it builds the C# test project). It must print `PASS N/N selected obligations` with equal counts. Record N and the run summary path.
   - After: the user Path count is still 3 (the control). Record whether `.local/temp/cli-home/.dotnet` now exists, which shows the first run happened, and whether a `*.toolpath.sentinel` was written. If the count grew, the Task 2 fix is incomplete: restore the 3-entry value as in Task 1 Step F, report it and fix it before finishing.
   - Commit Task 3 as one commit (message names quick task 261130-nzg; end with the Co-Authored-By line from the session instructions).
   - Apply the new rule to this task. After the SUMMARY notes hold the docs-check result, run `node src/godot-game/tools/workspace-cleanup.cjs --apply --build`. Then confirm the dry run with `--build` prints `Dry run: 0 output(s) would be deleted`, and record the final free space it prints.
  </action>
  <verify>
    <automated>export PATH="$PWD/.local/tools/node/node-v24.22.1-win-x64:$PATH" && grep -q '^## During a task$' docs/workflow/cleanup.md && grep -q 'DOTNET_ADD_GLOBAL_TOOLS_TO_PATH' docs/workflow/cleanup.md && grep -q 'Free space\|free space' docs/workflow/cleanup.md && grep -q 'cleanup.md#during-a-task' docs/workflow/ai-collaboration.md && grep -q 'cleanup.md#during-a-task' docs/workflow/local-testing.md && grep -q 'cleanup.md#during-a-task' docs/workflow/verification.md && grep -q '261130-nzg' docs/workflow/local-testing.md && grep -q '261130-nzg' docs/workflow/verification.md && test "$(grep -c 'repair attempts until the task ends' docs/workflow/local-testing.md)" -eq 0 && test "$(grep -c 'Preserve earlier attempts' docs/workflow/verification.md)" -eq 0 && grep -q 'DOTNET_ADD_GLOBAL_TOOLS_TO_PATH' docs/workflow/setup.md && docs="$(node src/godot-game/tools/verification/check.cjs --group docs)" && printf '%s\n' "$docs" | grep -Eq '^PASS ([0-9]+)/\1 selected obligations' && n="$(powershell -NoProfile -Command '([Environment]::GetEnvironmentVariable("Path","User") -split ";" | Where-Object { $_ }).Count')" && test "$(printf '%s' "$n" | tr -d '\r')" = 3</automated>
  </verify>
  <done>cleanup.md owns the `## During a task` rule with the 20 GiB / 10 GiB thresholds, the per-iteration deletion table, the latest-run-per-check rule, the `--failed` report exception and the dotnet Path cause and check. ai-collaboration.md and local-testing.md link to `cleanup.md#during-a-task`. local-testing.md and verification.md carry the 2026-11-30 creator-approved amendment, and neither keeps the old preserve-until-task-end wording. setup.md lists the three opt-outs. The docs group passes N/N. The user Path still has 3 entries after a fresh CLI home ran `dotnet`. One commit. The checkout ends with 0 pending outputs.</done>
</task>

</tasks>

<threat_model>
## Trust Boundaries

| Boundary | Description |
|----------|-------------|
| agent -> local file system | Recursive deletions in the checkout, linked worktrees, the worktrees root and the user profile on C: |
| agent -> git refs | Local branch and worktree record deletion; remote refs must stay untouched |
| agent -> user registry environment | Rewrite of HKCU `Path` |
| tools -> .NET SDK first run | Child `dotnet` processes started with a new `DOTNET_CLI_HOME` write the registry `Path` and the certificate store |

## STRIDE Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation Plan |
|-----------|----------|-----------|----------|-------------|-----------------|
| T-261130-nzg-01 | Tampering | Task 1 folder deletions | high | mitigate | Dry runs before every `--apply`; project tools' guards (tracked-file, ignore, lock, nested-repository and junction checks); manual deletions limited to the paths listed in Task 1, each checked for a nested `.git` and an inside-the-worktree path; `find -empty -delete` removes only empty directories; `fs.rmSync` with `force: false` |
| T-261130-nzg-02 | Repudiation | Task 1 Step E branch deletion | medium | mitigate | Live `gh pr list` per branch with no OPEN PR; `git branch -D` only when the tip equals a MERGED/CLOSED PR `headRefOid` or `git branch -r --contains <tip>` lists an `origin/` ref; a branch without a PR only via `git branch -d` after `merge-base --is-ancestor origin/dev`; a branch failing the gate is kept and listed for the creator; tip SHAs and gate routes recorded in the SUMMARY for recovery; no remote ref deletion |
| T-261130-nzg-03 | Denial of service | Task 1 Step F Path rewrite | medium | mitigate | Raw value and registry kind backed up outside the repository before the write; every dropped entry must classify as a task-folder entry or the rewrite stops; read-back count check |
| T-261130-nzg-04 | Tampering | eager-ellis worktree removal outside the tool | medium | mitigate | Live HEAD equals the `fix/04-godot-docs-project-policy` tip with PR #10 MERGED; empty `git status --porcelain`; only `!!` ignored paths deleted; `git worktree remove` without `--force`; stop and report on any refusal |
| T-261130-nzg-05 | Denial of service | Task 1 Step G Claude temp deletion | low | mitigate | Keep the current session dir and `bundled-skills`; skip children modified in the last 12 hours (possible live sessions); report locked Codex items instead of forcing |
| T-261130-nzg-06 | Elevation of privilege | dotnet first run from tool-built environments | medium | mitigate | Task 2 sets `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0`, `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` and `DOTNET_NOLOGO=1` in `isolationEnv`, `ISOLATION_KEYS` and asset-pipeline `environment()`, with tests; Task 3 runs a real-SDK control |
| T-261130-nzg-07 | Information disclosure | Path backup file | low | accept | Holds only local folder paths, lives outside the repository in the creator's own `EnvVariables` folder and is never committed |
| T-261130-nzg-SC | Tampering | npm/pip/cargo installs | low | accept | No package is installed by this plan; no package legitimacy checkpoint is needed |
</threat_model>

<verification>
Run from the checkout root after all three tasks:
- `export PATH="$PWD/.local/tools/node/node-v24.22.1-win-x64:$PATH" && node --test src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs` passes.
- `node src/godot-game/tools/verification/check.cjs --group docs` printed `PASS N/N selected obligations` (recorded in Task 3).
- The user Path count is 3, measured after the docs check ran `dotnet` with a new CLI home.
- `git worktree list` shows one entry, and `git branch --list` shows only `dev`, `main`, `archive/05-scope-amendment` and `feature/261130-nzg-disk-cleanup`.
- `node src/godot-game/tools/workspace-cleanup.cjs --build` prints the free-space line and `Dry run: 0 output(s) would be deleted`.
- `git status --porcelain` shows only the quick-task planning folder; the two task commits are on the branch. The orchestrator pushes and opens the PR.
</verification>

<success_criteria>
- Free space on D: and C: before and after is recorded. C: gains at least the deleted C: cache sizes (about 5 GB in the CONTEXT inventory). D: gains the `.phase1` deletions (about 10 GB in the migrate list), the build outputs and the two worktrees (about 1.7 GB).
- Nothing tracked, nothing on a remote, and no shared `.local/tools`, `.local/downloads` or `.local/nuget` cache was deleted.
- The two causes of the incident are addressed: the tools no longer let the .NET first run write the user Path, and agents have a documented during-task cleanup rule with a concrete free-space check command.
- Every CONTEXT creator decision is carried out, or kept and reported with the live reason that blocked it.
</success_criteria>

<output>
Create `.planning/quick/261130-nzg-clean-repository-artefacts-worktrees-and/261130-nzg-SUMMARY.md` when done. Include: a table per Task 1 step of what was deleted (path, size), what was kept and why; free space on C: and D: before and after (GiB and bytes); deleted branches with tip SHA, PR number and state, and the Step E gate route; a `Kept branches` table (tip SHA, PR numbers, states, `headRefOid`s, reason) for any branch that failed the gate, so the orchestrator can ask the creator; the `dev` and `origin/dev` SHAs from Step A; removed worktrees; Path entry counts and the backup file name; the WorkspacePaths.cs decision; test pass counts and the RED observation; the docs check result N/N with its revision; the Path control result; and a **How to reproduce** list of the exact commands from the checkout root for the orchestrator's PR description.
</output>
