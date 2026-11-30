# Quick Task 261130-nzg: Disk cleanup and during-implementation cleanup rule - Research

**Researched:** 2026-11-30
**Domain:** Workspace tooling (`src/godot-game/tools`), .NET CLI first-run behaviour, workflow docs
**Confidence:** HIGH (all in-repo claims read this session; the .NET env-var behaviour is cited from Microsoft docs and confirmed by a sentinel file on disk)

Research was read-only. I ran only the dry runs (`workspace-cleanup.cjs`, `workspace-migrate.cjs`) and read the user PATH. Nothing was changed.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- Legacy `.phase1/`: run the full `workspace-migrate.cjs --apply`, including deleting the 8.2 GB Linux VM (the phase that next needs Linux testing recreates it under `.local/tools/linux-vm`). Then remove the empty `.phase2-4` folders.
- Worktrees: remove ALL linked worktrees and the orphan. The creator approved removing `eager-ellis-f3c86f` even though the cleanup command marks it `keep` (its commits are in merged PR #10). Use the project command where it accepts the target; otherwise `git worktree remove` (no `--force` unless only ignored files block it, which the creator approved by asking to delete all worktrees).
- Local branches: delete all merged/closed task branches (`feature/*`, `fix/04-*`, `claude/*`); KEEP `dev`, `main`, `archive/05-scope-amendment`, and the new task branch. Do not delete any remote branch.
- C: caches — delete all four groups: old Claude temp session dirs (keep the current session's `e89c243faecf3e0c` dir and `bundled-skills`), global npm and NuGet caches (`npm cache clean --force` / `dotnet nuget locals all --clear` or deleting the folders), `.codex\visualizations`, `.codex\archived_sessions`, `.codex\.tmp`, and `.cache\codex-runtimes`.
- User PATH: rewrite to the 3 real entries; save the old value to a backup file outside the repository first (e.g. `D:\EnvVariables\path-backup-2026-11-30.txt`, the creator already keeps an `EnvVariables` folder) and broadcast the change.
- Build outputs: delete with `workspace-cleanup.cjs --apply --build`, then remove the empty leftover legacy-layout folders (`src/core`, `src/multiplayer-abstractions`, `tests`, `tools` at the checkout root if they hold nothing tracked).
- New rule: add it to `docs/workflow/cleanup.md` (the owner of cleanup rules) with pointers from `docs/workflow/ai-collaboration.md` (workspace-cleanup section) and, if it fits, the repair cycle in `docs/workflow/local-testing.md`. Keep `AGENTS.md` as an index only. Content: check free space on the checkout drive and the system/temp drive before every heavy step; stop and clean when below a threshold; after each plan/wave/repair iteration, record the evidence and then delete superseded runs, temp copies, `revision-control-*` fixture copies and probes; never keep more than the latest run per check unless a record cites it; delete per-iteration `cli-home` folders; never leave persistent environment changes.

### Claude's Discretion
- Exact thresholds (suggested: pause heavy work below 20 GB free on the checkout drive or 10 GB on the system drive) and wording.
- Whether to make a tool print free space (only if trivial; no new code is required).
- How to prevent the dotnet first-run PATH pollution — fix if it is a small, safe change.

### Deferred Ideas (OUT OF SCOPE)
- None listed. Machine cleanup actions are not committed; the SUMMARY records what was deleted, sizes and free space before/after.
</user_constraints>

## Summary

1. **Runners never delete their own run folders.** Every runner creates a fresh `<nonce>`/`<uuid>` folder per run under `.local/runs/<tool>/`. Only the tools *tests* remove their temporary controls (`t.after(...rmSync)`). A killed or timed-out test leaks its `revision-control-*` copy. The new rule has to supply the deletion during the task, because no code does it.
2. **The PATH pollution comes from the .NET SDK first-run step "add global tools to PATH".** It runs once per `DOTNET_CLI_HOME`. Its sentinel is stored inside that home (`.phase1/cli-home/.dotnet/10.0.404.toolpath.sentinel` exists on disk). Every new CLI home therefore appends `<home>\.dotnet\tools` to the *registry* user PATH, and that entry outlives the deleted folder. 62 of the 87 bad entries come from `lan-checks/revisions.test.cjs`, which builds with a new CLI home inside each `revision-control-*` copy. No tool sets `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH`. Several set `DOTNET_SKIP_FIRST_TIME_EXPERIENCE`, which Microsoft documents as unsupported since .NET Core 3.0. The smallest single fix is `isolationEnv()` in `workspace-paths.cjs`. Two more places build their own environment and need the same line.
3. **Both apply commands are currently safe.** `workspace-migrate.cjs` dry run: 0 refusals, exit 0. `workspace-cleanup.cjs --build` dry run lists exactly the CONTEXT inventory. `eager-ellis-f3c86f` is refused by the project command, and a refused `--remove-worktree` aborts the *whole* `--apply`. Handle it separately.

**Primary recommendation:** Run in this order: migrate, then cleanup `--apply --build`, then the worktrees (hopeful-austin and the orphan through the tool; eager-ellis by hand after emptying its ignored outputs), then branches with `-D`, then PATH and the C: caches. In code, add `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0` (plus `DOTNET_NOLOGO=1` and `DOTNET_GENERATE_ASPNET_CERTIFICATE=false`) to `isolationEnv` and `ISOLATION_KEYS`, and mirror it in `WorkspacePaths.Isolate` (C#) and `asset-pipeline/check.cjs environment()`. Add a "During a task" section to `cleanup.md`, and amend the "preserve until task end" sentences in `local-testing.md` and `verification.md` that would contradict it.

## 1. Where runners write, and whether they accumulate

All locations resolve through `workspace-paths.cjs` `locations()`: `runs: (tool, ...parts) => path.join(local, 'runs', tool, ...parts)`, `temp: (...parts) => path.join(local, 'temp', ...parts)`, `cliHome: path.join(local, 'temp', 'cli-home')` [VERIFIED: src/godot-game/tools/workspace-paths.cjs:102-104].

| Writer | Location | Accumulates? | Self-deletes? |
|---|---|---|---|
| `verification/check.cjs` | `where.runs('verification', nonce)` (:729) | Yes, one per run | No |
| `verification/bootstrap.cjs` | `runs('verification', nonce)` (:18) | Yes | No |
| `gameplay-checks/check.cjs` | `runs('gameplay-checks',platform,nonce)` (:93), `runs('gameplay-checks','completions',<uuid>.json)` (:77) | Yes | No |
| `lan-checks/check.cjs` | `runs('lan-checks',identity.platform,nonce)` (:84) | Yes | No |
| `game-tests/check.cjs` | `runs('game-tests', invocation)` (:120), plus the legacy adapters' own run folders | Yes, one per invocation (repairs `--failed` add more) | No |
| `asset-pipeline/check.cjs` | `content.runsPath(nonce)` (:237), `runsPath('acceptance',invocation)` (cases/runner.cjs:343); exports write `export/`, `publish/` and source copies inside the run dir (export.cjs:535-546) | Yes. The heaviest (per memory: up to 5 GB per on-screen run, 74 GB in one Phase 4 checkout) | No |
| asset-pipeline cases | `tempPath('audio-approved'/'audio-candidates'/'audio-publication'/'audio-interface', uuid)`, `tempPath('lifecycle-red'/'compiled-proof', uuid)`, `tempPath('tdd', ...)` | Yes | Only `editorImportSelfTest` scratch (check.cjs:664-665 `finally{fs.rmSync(dir...)}`) |
| `verification/rebind-gates.cjs` | `temp('rebind-gates')` (:301) | Reused fixed folder | No |
| CLI home | `.local/temp/cli-home` per checkout; `asset-pipeline/check.cjs environment()` uses `<run dir>/home` per run (:151) | Per checkout; per run for the asset pipeline | No |
| `lan-checks/revisions.test.cjs` | `temp('lan-checks')/revision-control-XXXX` with its own `.local/temp/cli-home` and `build-records` | Removed per test by `t.after(()=>remove(root))` (:19). Leaks when the run is killed or `rmSync` fails | Yes (tests only) |
| `lan-checks/timing.test.cjs`, `game-tests/runner.test.cjs` | `temp('lan-checks')/stopped-control-*`, fixture dirs | Removed in `t.after` | Yes (tests only) |

Grep of non-test `rmSync` in tools: only asset-pipeline staging rollback (content.cjs:564/584/626), the editor-import scratch, a clock probe, the bootstrap lock and an observe request. **No runner prunes old runs.** [VERIFIED: grep of src/godot-game/tools, non-test files]

## 2. PATH pollution: root cause and fix

**Evidence (user PATH read this session, grouped):**
```
62 D:\GitWorktrees\KZ\*\.local\temp\lan-checks\revision-control-*\.local\temp\cli-home\.dotnet\tools
 7 D:\GitWorktrees\KZ\*\.local\temp\cli-home\.dotnet\tools
 2 ...\.claude\worktrees\*\.phase1\cli-home\.dotnet\tools
 + single entries: .phase1\cli-home, .phase1\temp\<run>\.phase1\cli-home (x4), .phase3\revision-control-*,
   tests\phase1\bin\Debug\net10.0\.phase1/cli-home, .local\temp\phase05-*\(copy\.local\temp\cli-home|.dotnet), Temp scratch clones, /tmp/kz-repository-layout
```
The `.phase1\temp\<run>` entries come from `verification/check.cjs`, which already sets `DOTNET_SKIP_FIRST_TIME_EXPERIENCE: '1'` [VERIFIED: verification/check.cjs:130-133]. That variable does not stop the PATH write.

**Mechanism:**
- `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH`: "Specifies whether to add global tools to the `PATH` environment variable. The default is `true`. To not add global tools to the path, set to `0`, `false`, or `no`." [CITED: learn.microsoft.com/en-us/dotnet/core/tools/dotnet-environment-variables]
- `DOTNET_SKIP_FIRST_TIME_EXPERIENCE`: "This environment variable is no longer supported in .NET Core 3.0 and later. Use `DOTNET_NOLOGO` as a replacement." [CITED: same page]
- `DOTNET_CLI_HOME` holds "First-run sentinel/lock files" [CITED: same page]. On disk, `.phase1/cli-home/.dotnet/` contains `10.0.404.toolpath.sentinel`, `10.0.404.dotnetFirstUseSentinel` and `10.0.404.aspNetCertificateSentinel` [VERIFIED: ls this session]. So every new CLI home repeats the PATH write.

**Where the environment is built (every dotnet spawn passes through one of these):**
1. `workspace-paths.cjs` `isolationEnv(root, extra = {})` [VERIFIED: src/godot-game/tools/workspace-paths.cjs:111-125], verbatim:
   ```js
   return {
     ...process.env,
     DOTNET_CLI_HOME: where.cliHome,
     NUGET_PACKAGES: process.env.PHASE1_PACKAGE_CACHE ?? where.nuget.packages,
     NUGET_HTTP_CACHE_PATH: where.nuget.http,
     NUGET_SCRATCH: where.nuget.scratch,
     TEMP: temp, TMP: temp, TMPDIR: temp,
     [OVERRIDE]: where.shared,
     ...extra,
   };
   ```
   and `const ISOLATION_KEYS = ['DOTNET_CLI_HOME', 'NUGET_PACKAGES', 'NUGET_HTTP_CACHE_PATH', 'NUGET_SCRATCH', 'TEMP', 'TMP', 'TMPDIR', OVERRIDE];` (:248-249), which `printEnv` (`--print-env`, used for manual sessions per setup.md:78-90) emits.
   Used by: asset-pipeline cases (bodies-a, defenses, export-profile, hub, main-buildings, ui-camp, ui-inventory, ui-kit), game-tests/basic.cjs, game-tests/edge-check.cjs, gameplay-checks/check.cjs, lan-checks/check.cjs (`environment(root)` :38, which revisions.test.cjs spreads at :98 before overriding only `DOTNET_CLI_HOME`/TEMP), verification/bootstrap.cjs, verification/check.cjs, verification/rebind-gates.cjs. **This is the single smallest place, and it covers the 62-entry source.**
2. `asset-pipeline/check.cjs` `environment(directory)` [VERIFIED: :145-153]: it **deletes every `DOTNET_*` key** (`/^(GODOT|DOTNET|NUGET|MSBUILD|COMPlus|CORECLR|XDG)_/i`) and sets `DOTNET_CLI_HOME:path.join(directory,'home')` per run. A flag set in `isolationEnv` does not reach it, so it needs its own line. `export.cjs:547-550` spreads it into `authoring`, which already adds `DOTNET_GENERATE_ASPNET_CERTIFICATE:'false',DOTNET_NOLOGO:'1'`.
3. C# `WorkspacePaths.Isolate(ProcessStartInfo start)` [VERIFIED: src/godot-game/tests/verification/WorkspacePaths.cs:111-122] sets `DOTNET_CLI_HOME`, `NUGET_PACKAGES`, `NUGET_HTTP_CACHE_PATH`, `NUGET_SCRATCH` and `KZ_SHARED_LOCAL`, using `start.Environment[key: "DOTNET_CLI_HOME"] = CliHome;` style. It is called by `BuildFixture.cs:184` and `GraphFixture.cs:131`. This is a probable source of the 7 per-worktree `.local\temp\cli-home` entries (one per checkout). Changing it touches the test project, which per local-testing.md makes the Phase 1 rule suite an affected regression input.

**Recommended change:**
- `isolationEnv`: add `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH: '0', DOTNET_NOLOGO: '1', DOTNET_GENERATE_ASPNET_CERTIFICATE: 'false'` **before** `...extra`. Append the three keys to `ISOLATION_KEYS` so `--print-env` shells get them too.
- `asset-pipeline/check.cjs environment()`: add `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH:'0'` to the returned object. It already strips inherited DOTNET keys.
- `WorkspacePaths.Isolate`: add `start.Environment[key: "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"] = "0";`. Follow the named-argument style already used there.
- Do **not** add more `DOTNET_SKIP_FIRST_TIME_EXPERIENCE`; it is unsupported. The existing uses are harmless, and removing them is optional.

**Existing test to extend:** `workspace-paths.test.cjs:237` `test('isolationEnv and --print-env export the shared root and per-checkout folders', ...)`. It already asserts `lines.map(...)` deep-equals `paths.ISOLATION_KEYS` (:246), so adding the keys stays consistent automatically. Add `assert.ok(lines.includes("export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='0'"))`. Run it with `node --test src/godot-game/tools/workspace-paths.test.cjs`. No C# test checks `Isolate`'s keys. No test pins the asset-pipeline `environment()` keys (grep found none). An optional real-SDK control: after `revisions.test.cjs` runs (it builds with the real SDK), the user PATH length is unchanged. That control is slow, so keep it as a manual check in the SUMMARY.

## 3. Placement and shape of the new rule

**Docs read:** `cleanup.md` (81 lines, sections: When to clean up / Record evidence before deleting it / What to delete and keep / Worktrees / Processes and environment / Cleanup command), `ai-collaboration.md` (`## Workspace Cleanup` :16-20, three bullets), `local-testing.md` (`## Phase workflow` steps 5-7 are the repair cycle; `## Evidence and broader verification` :66-68), `verification.md` (:15) and `shared-game-tests.md` (`## Phase-end procedure` steps 4-5).

**Placement:** add a new `## During a task` section in `cleanup.md` directly after `## When to clean up`. The anchor is `#during-a-task`, a lowercase slug per docs/code/README.md:21. Then add one-line pointers:
- `ai-collaboration.md` `## Workspace Cleanup`: one bullet pointing to `cleanup.md#during-a-task`.
- `local-testing.md` step 6 (repair cycle): one sentence pointing to the section.

**Contradictions the planner MUST resolve (otherwise the rule conflicts with creator-approved policy text):**
- `local-testing.md:68`: "Preserve original reports, tested revisions, invocation IDs, logs, images, failures and repair attempts until the task ends. Then record their results and reproduction steps and delete the local files..." This must change to "record, then delete superseded runs during the task; keep the latest run per check and any run a record cites until task end".
- `verification.md:15`: "Preserve earlier attempts through [task cleanup](cleanup.md)". Reword to match.
- `shared-game-tests.md` step 4, "If a failure requires a repair, keep its original report": this stays compatible if the rule allows deleting a superseded report's bulky build outputs once its result is recorded. The small `summary.json` and logs can stay until the final pass. Prefer the minimal wording "keep the report files; the rule deletes build outputs".
- `cleanup.md:58` already says "Do not leave persistent user or machine environment changes, such as `PATH` entries that point at task folders." Extend it with the dotnet cause and a check. Do not duplicate it.

**Suggested rule content** (based on CONTEXT plus the creator's earlier instruction in memory `disk-cleanup-no-ask`: delete old build outputs without asking, keep cited reports and anything under 12 h old):
- Before each heavy step (rendered or LAN game-run groups, exports, VM or Linux checks, `--phase-end`/`--full`/strict builds), check free space on the checkout drive and on the system/temp drive. Below 20 GB on the checkout drive or 10 GB on the system drive, clean first; if cleaning cannot reach the threshold, stop and report.
- After each plan, wave or repair iteration: record the evidence (as "Record evidence before deleting it" requires), then delete superseded run folders and their build-output subfolders (`export`, `publish`, `portable`, `templates`, `proof-build`, `*-package`, `imported-game`, source copies), leaked `.local/temp/lan-checks/revision-control-*`, `stopped-control-*` and `controls/*`, asset-pipeline `tempPath` scratch, per-run `home`/`cli-home` folders and probes. Keep only the latest run per check plus any run a record cites.
- Never delete while a runner from the same checkout is active (the existing lock rule). Never delete outside `.local/` and the task's own scratch.
- After runs, confirm the user PATH has no new `\.dotnet\tools` entry under a task folder.

**Conventions to follow:**
- Plain, imperative sentences. One owner per rule: `cleanup.md` owns the rule, other docs link to it. `AGENTS.md` stays an index.
- Tables for location/action lists. No restating of the command reference.
- Dates and creator approvals are stated inline when they change policy, e.g. "Amendment, creator-approved on 2026-11-30".
- Links are relative with exact-case paths, and headings must be unique (duplicate implicit slugs are rejected).

**Doc checks:** `DocumentationTests.Check_RepositoryIndex_ResolvesAuthority` (case `ac-10.complete`, group `docs`) validates links, anchors and headings across the real repository. Run it with:
- `node src/godot-game/tools/verification/check.cjs --group docs` (listed in src/godot-game/tools/README.md:34), or
- `node src/godot-game/tools/game-tests/check.cjs --case basic.repository`. This runs `DocumentationTests.Check_RepositoryIndex_ResolvesAuthority` and `DocumentationProjectTests.Check_ActualProjectPages_MatchesEvaluatedReferences` [VERIFIED: game-tests/basic.cjs:13-18]. It needs the built test assembly, so run it after `--case basic.strict-build` or use `--pr`.

## 4. Free-space check feasibility

This is trivial. `workspace-cleanup.cjs` already imports `fs`, `os` and `path` (:4-6). In `execute()`, after the header `log(...)` (:539), add one line built from `fs.statfsSync(root)` and `fs.statfsSync(os.tmpdir())` (free = `bavail * bsize`). The repo pins Node 24.22.1, and `statfsSync` exists there [ASSUMED: added in Node 18.15/19.6]. The tests capture output through `invoke()` and match substrings (`out: lines.join('\n')`, workspace-cleanup.test.cjs:48-51), so an extra line breaks no assertion. The dry run then doubles as the "check before heavy step" command. Optional; the doc rule is the deliverable.

## 5. Gotchas for the cleanup execution

**Order:** run `workspace-migrate.cjs --apply` **before** `workspace-cleanup.cjs --apply --build`. Until the migration, cleanup keeps the `.phase1` durable children: `LEGACY_DURABLE = new Set(['cache', 'cli-home', 'dotnet-home', 'feed', 'http-cache', 'packages', 'tools'])` [VERIFIED: workspace-cleanup.cjs:15].

**Migrate dry run (this session): exit 0, no refusals.** It plans: delete `.phase1/tools/linux-vm` (8.2 GB, last); delete verified duplicates (Godot win64 zip 111 MB, SHA512-SUMS, `phase4-exports` 1.1 GB, Godot win64 tools 257 MB, `packages` 576 MB, `http-cache` 60 MB, `cli-home` 36 MB, stray lock json, empty `dotnet-home`); **move** `.phase1/tools/linux-prep` to `.local/downloads/linux-prep` (398 MB, kept rather than deleted) and `.phase1/feed` to `.local/nuget/feed`. `pruneEmpty` then removes empty `.phase1/cache`, `.phase1/tools` and **all of `.phase1`..`.phase4` when empty** [VERIFIED: workspace-migrate.cjs:328-336], so no manual rmdir is needed for `.phase2-4`. Refusal triggers [VERIFIED: :230-279]:
- HEAD lacks `workspace-paths.cjs`.
- `.local/` is not ignored by the root `.gitignore`.
- `KZ_SHARED_LOCAL` names another folder (currently unset).
- A runner lock exists in *any* worktree (`.phase1/check.lock`, `.phase2/desktop.lock`, any file in `.local/locks`).
- Any live process whose executable or command line is under `.phase1`..`.phase4` (e.g. a Godot or dotnet build server started from `.phase1/tools`).
- A live recorded VM pid.
Apply also takes `.local/locks/toolchain.lock` (`wx`). Run `dotnet build-server shutdown` first (the USAGE text says so). Deletion uses `fs.rmSync(..., {force:false, maxRetries:3})`, and Node's rm handles long paths and read-only files on Windows.

**Cleanup dry run `--build` (this session):** deletes `.local/locks` (empty), `.local/temp`, 10 `.planning/tmp/*.json`, `src/core/{bin,obj}`, `src/godot-game/.godot`, `src/multiplayer-abstractions/{bin,obj}`, `tests/phase1/{bin,obj}` and `tools/code-rules/{bin,obj}`. `--apply` refuses entirely while any file exists in `.local/locks`, the shared `locks/` or the legacy locks, so do not run it concurrently with migrate. It does **not** remove the parent folders. Afterwards `src/core`, `src/multiplayer-abstractions`, `tests/phase1`, `tests` and `tools/code-rules`, `tools` are empty, with 0 tracked files each [VERIFIED: `git ls-files` count 0 this session]. Remove them with non-recursive `rmdir` (deepest first) so a non-empty folder fails loudly.

**Worktrees** (dry run this session):
- `hopeful-austin-f6bc67`: `removable (clean and pushed)`.
- Orphan `D:\GitWorktrees\KingdomZombies\kz-06-survivors-inventory-and-combat`: `would remove orphan (no files remain)` (`worktrees.root` = `D:/GitWorktrees`).
- `eager-ellis-f3c86f`: `keep (commits not on any remote branch)`. **If passed to `--remove-worktree` with `--apply`, the command prints "nothing was deleted because a requested worktree or orphan was refused" and aborts everything** (:545-550). Use two invocations:
  1. `node src/godot-game/tools/workspace-cleanup.cjs --apply --worktrees-only --remove-worktree .claude/worktrees/hopeful-austin-f6bc67 --remove-orphan "D:\GitWorktrees\KingdomZombies\kz-06-survivors-inventory-and-combat"`. The tool deletes ignored outputs with `fs.rmSync` before `git worktree remove`, which avoids the long-path failure.
  2. eager-ellis: `git status --porcelain` is empty. Its ignored outputs are old-layout `.phase1/`, `src/core/{bin,obj}`, `tests/phase1/{bin,obj}` and `tools/code-rules/{bin,obj}`. Following memory `worktree-removal-long-paths`, first delete those with Node `fs.rmSync` (long-path safe), then `git worktree remove .claude/worktrees/eager-ellis-f3c86f` without `--force` (ignored files do not block it). If a folder remains, ask before deleting it by hand.
- Run `git worktree prune` afterwards. `--apply` already prunes records whose folders are missing.

**Branches:** only `claude/eager-ellis-f3c86f`, `claude/hopeful-austin-f6bc67` and `claude/quizzical-blackburn-35f367` are ancestors of `dev`. All `feature/*` and `fix/04-*` branches were squash-merged and are **not** reachable, so `git branch -d` refuses them. Use `git branch -D` after confirming each PR is MERGED/CLOSED (`gh pr list --state all --head <branch>`). Remove worktrees before deleting branches. Keep `dev`, `main`, `archive/05-scope-amendment` and `feature/261130-nzg-disk-cleanup`.

**C: caches and PATH:**
- If the shell has the project isolation env loaded (`NUGET_PACKAGES` pointing at `.local/nuget/packages`), `dotnet nuget locals all --clear` would wipe the **project's shared** NuGet cache. Prefer deleting `%USERPROFILE%\.nuget\packages` and `%LOCALAPPDATA%\NuGet` directly, or check `NUGET_PACKAGES` is unset first. `npm` is not on PATH, so delete `%LOCALAPPDATA%\npm-cache` directly.
- Codex folders may be locked while the Codex app runs. Report locked items as such rather than forcing.
- PATH: back up `[Environment]::GetEnvironmentVariable('Path','User')`, then `[Environment]::SetEnvironmentVariable('Path','C:\Users\User\AppData\Local\Microsoft\WindowsApps;C:\Users\User\.dotnet\tools;D:\Soft\GameEngines\Godot','User')`. This writes the registry and broadcasts WM_SETTINGCHANGE [ASSUMED]. PowerShell script files are blocked by execution policy on this machine, so use `powershell -NoProfile -Command` or `-ExecutionPolicy Bypass -File`. Running shells keep the old PATH until restarted.
- Apply the dotnet env fix before any further phase run, or the next `revisions.test.cjs` run adds a new entry.

## Validation

| Check | Command |
|---|---|
| Env fix | `node --test src/godot-game/tools/workspace-paths.test.cjs` |
| Cleanup tool (if free-space line added) | `node --test src/godot-game/tools/workspace-cleanup.test.cjs` |
| Docs links/anchors | `node src/godot-game/tools/verification/check.cjs --group docs` or `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build,basic.repository` |
| C# change (if `Isolate` edited) | strict build: `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` |
| Machine state | user PATH count = 3; `git worktree list` shows only the main checkout; dry runs of both tools show nothing pending; free space on C: and D: before/after in the SUMMARY |

Use the repo node: `D:/Work/Games/KingdomZombies/.local/tools/node/node-v24.22.1-win-x64/node.exe`. Do not delete `.local/tools`.

## Security

No auth, input or crypto surface. The env change narrows side effects: it stops writes to the registry user PATH and the ASP.NET dev-certificate generation. The cleanup deletions rely on the tools' existing guards (link and junction refusal, tracked-file and ignore checks, lock checks).

## Assumptions Log

| # | Claim | Risk if wrong |
|---|---|---|
| A1 | `fs.statfsSync` exists in Node 24 | Low: free-space line fails at once in tests; optional feature |
| A2 | The 7 per-worktree `.local\temp\cli-home` entries came from C# `Isolate` or Node runners (either, not distinguishable after the fact) | Low: fixing both covers it |
| A3 | `[Environment]::SetEnvironmentVariable(...,'User')` broadcasts the change | Low: a sign-out or new shell picks it up anyway |
| A4 | Amending the "preserve until task end" sentences in local-testing.md and verification.md is within the creator's request | Medium: these are creator-approved policy texts; mark the edit as "Amendment, creator-approved on 2026-11-30 (quick task 261130-nzg)" |

## Sources

- learn.microsoft.com/en-us/dotnet/core/tools/dotnet-environment-variables (updated 2026-11-11): `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH`, `DOTNET_SKIP_FIRST_TIME_EXPERIENCE` (unsupported since 3.0), `DOTNET_NOLOGO`, `DOTNET_GENERATE_ASPNET_CERTIFICATE`, `DOTNET_CLI_HOME`.
- In-repo files read this session: workspace-paths.cjs, workspace-cleanup.cjs, workspace-migrate.cjs, dotnet.cjs, lan-checks/check.cjs, lan-checks/revisions.test.cjs, asset-pipeline/check.cjs, asset-pipeline/export.cjs, verification/check.cjs, game-tests/check.cjs, game-tests/basic.cjs, WorkspacePaths.cs, workspace-paths.test.cjs, docs/workflow/{cleanup,ai-collaboration,local-testing,verification,shared-game-tests}.md, docs/code/README.md, src/godot-game/tools/README.md.
- Dry runs this session: `workspace-cleanup.cjs --build`, `workspace-cleanup.cjs --worktrees-only --remove-worktree ... --remove-orphan ...`, `workspace-migrate.cjs`.

**Valid until:** about 2026-12-30, or until any of the tools above change.
