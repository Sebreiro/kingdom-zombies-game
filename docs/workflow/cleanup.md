# Workspace cleanup

AI agents must leave the checkout and the machine as they found them, apart from the committed work. Without cleanup, phase runs, probes and worktrees pile up: one checkout held about 74 GB of ignored Phase 4 run output. These rules apply to every phase plan, quick task and ad-hoc task. The [agent guide](../../AGENTS.md) indexes them.

## When to clean up

Clean up at task end: when a phase plan, quick task or other requested piece of work is finished and its commits are pushed. Do not wait for phase completion or for the pull request to merge.

When pausing an unfinished task for another session, keep the outputs the continuation needs and name them in the continuation record. The agent that finishes the task cleans up. Never delete outputs while a game run, test runner or build from the same checkout is still running.

While a task is in progress, the [during a task](#during-a-task) rules apply as well; task-end cleanup still follows.

## During a task

Test outputs filled the disk and stopped work during Phases 1–6: one rendered run adds up to 5 GB, and one Phase 4 checkout reached about 74 GB. Clean up while the task runs, not only at its end.

Check free space before every heavy step: rendered or LAN game-run groups, asset-pipeline runs and exports, VM or Linux checks, `--phase-end` or `--full` runs and the rebind gates. Run the cleanup dry run `node src/godot-game/tools/workspace-cleanup.cjs`. The line after its header reports free space on the checkout drive and on the user profile drive; its list shows what task-end cleanup would delete, not what may go during the task.

| Drive | Minimum free space before a heavy step |
| --- | --- |
| Checkout drive | 20 GiB |
| User profile drive (C: on the development PC) | 10 GiB |

Below either minimum, delete the payload the table below lists before starting. If that cannot reach the minimum, stop heavy work and report both numbers to the creator. During a task, everything outside the checkout's `.local/runs` and `.local/temp` is left to task-end cleanup or the creator.

During a task, delete only bulky payload: copies, builds, package caches and homes. Keep every report, summary, log, observation, image and completion file until task end, including those of superseded runs, because later commands and records read them:

- `gameplay-checks/check.cjs --complete` links the initial rendered report and every repair report in order and rejects missing repair baselines ([foundation checks](foundation-checks.md)).
- The LAN checks preserve failed reports until task end ([LAN foundation checks](lan-foundation-checks.md)).
- `game-tests/check.cjs --failed REPORT` reads the failed run's report, and the [phase-end procedure](shared-game-tests.md#phase-end-procedure) keeps the original report.
- A summary, verification record or pull request may cite any report.

The [task-end rules](#what-to-delete-and-keep) delete those reports after their results are recorded.

After each plan, wave or repair iteration, first record its evidence as [record evidence before deleting it](#record-evidence-before-deleting-it) requires. Then delete these entries:

| Entry | Written by | Delete |
| --- | --- | --- |
| `export`, `publish`, `portable`, `source`, `templates`, `proof-build` and `*-package` folders inside case folders under `.local/runs/asset-pipeline/` | [export.cjs](../../src/godot-game/tools/asset-pipeline/export.cjs) and [export-portability.cjs](../../src/godot-game/tools/asset-pipeline/cases/export-portability.cjs) | In superseded runs; in the latest run once it is older than 12 hours (creator instruction of 2026-11-29) |
| `imported-game` folders under `.local/runs/lan-checks/` and `.local/runs/game-tests/` | [network.cjs](../../src/godot-game/tools/lan-checks/network.cjs) and the game-tests suites | As above |
| `home`, `temp`, `cache`, `packages` and `http-cache` folders inside case folders under `.local/runs/asset-pipeline/` | The per-case environment of [check.cjs](../../src/godot-game/tools/asset-pipeline/check.cjs) | Once the case finished |
| `.local/temp/lan-checks/revision-control-*`, `.local/temp/lan-checks/stopped-control-*`, `.local/temp/lan-checks/controls/*` and `.local/temp/gameplay-checks/controls/*` | Tools tests and runner controls; each copy has its own CLI home, and a killed test leaves it behind | When no tools test or runner control runs |
| Folders under `.local/temp/asset-pipeline/`, such as `lifecycle-red`, `compiled-proof`, `tdd` and `audio-technical-*` | Asset-pipeline cases and `audio.cjs --technical` | Once the case or command finished |

Keep the checkout's own `.local/temp/cli-home` until task end.

Delete each entry with the cleanup command, never by hand, so the same safety checks apply. Name every folder; the command does not expand patterns:

```sh
node src/godot-game/tools/workspace-cleanup.cjs --path .local/runs/asset-pipeline/RUN/CASE/export
node src/godot-game/tools/workspace-cleanup.cjs --apply --path .local/runs/asset-pipeline/RUN/CASE/export
```

`--path` accepts only entries inside this checkout's `.local/runs` or `.local/temp`. Like the full run, it deletes nothing while a file exists in this checkout's `.local/locks/`, in the shared root's `locks/` folder or at a legacy `.phase1/check.lock` or `.phase2/desktop.lock`. It also refuses a link, a missing entry, an entry that Git does not ignore or that holds a tracked file, and a folder with a `.git` entry or a worktree at any depth; one refusal stops every deletion. Other processes from the same checkout, such as builds and games started by hand, take no lock; stop them first. Do not use `--apply` without `--path` during a task: it deletes all of `.local/runs` and `.local/temp`, including the reports above.

After heavy steps, check that no persistent environment change appeared, as [processes and environment](#processes-and-environment) describes.

## Record evidence before deleting it

Ignored outputs are deleted at task end, including reports that a record cites. Before cleanup:

- Put every result the task relies on into its committed record (summary, verification record or pull request): the command, tested revision, exit status, pass/fail/blocked counts, failures and the key identities the report printed. A report path in a record names local evidence that no longer exists after cleanup.
- Write reproduction steps: the exact commands from the checkout root, required setup, run groups, manual steps and expected results, so the creator can rerun every check.
- Move anything a later task needs as input, such as approved assets or scenario definitions, into a tracked location. Ignored folders are not storage between tasks: no test may read them, as the [fresh-clone rule](local-testing.md#test-inputs-on-a-fresh-clone) says.

Every pull request description has a **How to reproduce** section with those steps.

Within one task, keep reports immutable and reuse them as [verification](verification.md) allows. Reports do not survive into later tasks, so evidence reuse across tasks needs tracked or otherwise durable evidence storage, which the evidence reuse validation in Phase 11 (TEST-12) must define before relying on older reports.

## What to delete and keep

| Location | Content | At task end |
| --- | --- | --- |
| `.local/tools/`, `.local/downloads/`, `.local/nuget/` | Node, CPython, PowerShell and the Linux VM; their pinned archives, the Godot export templates file and VM preparation archives; NuGet `global-packages`, HTTP cache and scratch, and the retired `packages` and `feed` folders. No tool reads a `godot` folder in `tools/` or `downloads/` any more: Godot is installed outside the repository ([setup](setup.md#godot)) | Keep |
| `.local/runs/`, `.local/temp/` and every other `.local/` entry | Runs, completions, controls, probes, generated media, temporary files, CLI homes and drafts such as pull request bodies, and the game builds in `.local/builds/` ([game builds](#game-builds)) | Delete |
| `.local/locks/` | Runner and toolchain locks; see the lock rule below | Delete only when empty; a file there blocks `--apply` |
| Legacy `.phase1/` folders `cache`, `cli-home`, `dotnet-home`, `feed`, `http-cache`, `packages`, `tools` | Toolchain caches from before the `.local/` layout | Keep until `workspace-migrate.cjs` retires them; see [setup](setup.md#moving-a-checkout-to-the-local-folder) |
| Everything else in legacy `.phase1/`, and `.phase2/` and every later legacy `.phaseN/` folder | Old runs, temporary files and scratch | Delete |
| `.planning/tmp/` | GSD workflow probes | Delete |
| `bin/`, `obj/`, `.godot/` | Build and import caches | Optional; delete them to reclaim space |
| Files the task wrote outside the checkout, such as scripts or downloads in the system temp folder | Task scratch | Delete |
| Tracked files, `.planning/state.json`, `.gsd/` and files the task did not create | Project and tool state | Keep |

The command keeps and reports a folder that contains a repository or cannot be scanned. Tools tests remove the temporary folders, control repositories and shared roots they create after each test, so a test run leaves no such folder behind. After cleanup, rerun the [setup](setup.md) isolation step before direct builds; it recreates `.local/temp`.

The `.local/` folder sits at the root of every checkout. In a linked worktree, `.local/tools/`, `.local/downloads/` and `.local/nuget/` normally stay empty, because those caches are shared once per repository from the main checkout's `.local/` (the shared root). A Godot editor opened in a linked worktree without `--print-env` fills that worktree's `.local/nuget/global-packages/`; that is safe, Git ignores it, and it is removed with the worktree. Runs and temp always stay in the checkout that produced them. Cleanup in a worktree never touches the shared root. [workspace-paths.cjs](../../src/godot-game/tools/workspace-paths.cjs) resolves every location; the [layout policy](../architecture/repository-layout.md#commands-and-generated-state) describes the sharing.

The repository [ignore rules](../../.gitignore) cover `.local/` and, until the migration retires them, the legacy top-level `.phaseN` folders. Do not write task outputs to other ignored locations. A new output location is a `.local/runs/<tool>` or `.local/temp/<purpose>` folder resolved through `workspace-paths.cjs`; anything else needs an update to the ignore rules, this page and the cleanup command together.

## Game builds

Make a game build for the creator to start by hand only when the creator asks for one. It goes in the main checkout's `.local/builds/`, in its own subfolder `.local/builds/<task>-<name>/`, for example `.local/builds/261220-r7k-rig-followups/`. Do not put builds in a folder outside the repository.

- Use the main checkout's `.local/` (the shared root), not a linked worktree's: a worktree's `.local/` is deleted with the worktree. `workspace-paths.cjs` resolves the folder as `builds`.
- Keep the executable, its `.pck` file and its data folder together in the subfolder.
- Builds are not kept. The cleanup command deletes `.local/builds/` like every other `.local/` entry when it next runs in the main checkout, so old builds do not pile up. The creator asks for a new build when one is needed.
- Report the full path of the build to the creator.

## Worktrees

- Create task worktrees as the [worktree location rule](ai-collaboration.md#task-worktrees) describes.
- Remove the worktree as soon as its phase, quick task or other task is finished and its changes are committed and pushed, in the same session and before reporting completion. Do not leave it for a later task or for the merge. If the task stops before that, name the worktree in the continuation record; the agent that finishes the task removes it.
- Remove it from another checkout with `node src/godot-game/tools/workspace-cleanup.cjs --apply --worktrees-only --remove-worktree <path>`. Removal deletes everything ignored inside it, including caches that are not links; `--worktrees-only` leaves the other checkout's own outputs alone. The branch and pull request remain.
- Removal checks again for a runner lock in the worktree, then deletes the worktree's ignored outputs and checks that its folder can be moved, while Git still records the worktree. On Windows a process working in the folder or holding a file there, such as a .NET build server whose temp folder is the worktree's `.local/temp`, makes either step fail. The command then reports `failed`, keeps the record and the tracked files, and exits with 1; stop the process (for build servers, `dotnet build-server shutdown`) and rerun. The move check locks the worktree record while the folder is aside; if it cannot move the folder back, the record stays locked so no prune drops it, and the message names the folder to move back before `git worktree unlock`.
- Remove only worktrees created for the task. A dry run lists every linked worktree; ask the creator before removing any other, because another session may be using it.
- If Git still dropped the record and left the folder, the dry run lists that folder as `orphan`, and the failure names the next step. Remove it with `--remove-orphan <path>`, never by hand. The command accepts only a direct child of `<worktrees root>/<main checkout folder name>/` with no worktree record, repository, runner lock or scan error, for which one remote branch tip accounts for every remaining file: a file that tip tracks is byte-identical to it, even when a `.gitignore` pattern matches the file, and any other file is ignored by the repository's `.gitignore` files (judged in the checkout running the command) and tracked by no remote branch. A partly deleted folder qualifies, because nothing in it is lost. The lock check runs again right before deletion.
- Delete a local task branch only after its pull request is merged or closed.
- Do not use `git worktree remove --force` or delete a worktree folder by hand without the creator's approval. The command refuses worktrees with uncommitted changes, hidden index flags, unpushed commits, a runner lock, a nested worktree or repository, or a folder it cannot scan.

## Processes and environment

Before finishing, stop the game instances, servers, build servers and helper processes the task started. The owned Linux VM follows [its setup rules](setup.md#local-vm-hardware-acceleration). Do not leave persistent user or machine environment changes, such as `PATH` entries that point at task folders. The .NET SDK first run adds `<DOTNET_CLI_HOME>\.dotnet\tools` to the user `PATH` once for every new CLI home and creates a development certificate; quick task 261130-nzg removed 87 such entries. `isolationEnv`, `--print-env`, the asset pipeline and the child processes of the verification tests ([WorkspacePaths.cs](../../src/godot-game/tests/verification/WorkspacePaths.cs)) set `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0` and `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` to prevent this. Any new code that starts `dotnet` with its own `DOTNET_CLI_HOME` must set them too, and direct `dotnet` commands run only after `--print-env` (see [setup](setup.md)). On Windows, check the user `PATH` with `[Environment]::GetEnvironmentVariable('Path','User')`: it must hold no entry under a task folder. If one appears, remove it and report it.

## Cleanup command

From the repository root, after `git fetch --prune` so the pushed state is current:

```sh
node src/godot-game/tools/workspace-cleanup.cjs
node src/godot-game/tools/workspace-cleanup.cjs --apply
```

Every run prints free space on the checkout drive and the user profile drive after its header, once Git and the planning scans have run; `--apply` prints it again after deleting. The first command is a dry run that lists each output as `delete` or `keep` with a reason, and each linked worktree as `removable`, `prune` or `keep`, and each unrecorded folder in the task worktree folder as `orphan`. Inspect it before applying.

| Option | Effect |
| --- | --- |
| `--apply` | Deletes the listed outputs and runs `git worktree prune`, which removes the records of every unlocked worktree whose folder is gone, including other sessions'. |
| `--build` | Also lists ignored `bin/`, `obj/` and `.godot/` folders for deletion. |
| `--worktrees-only` | Skips this checkout's outputs; only lists, prunes and removes worktrees. |
| `--remove-worktree <path>` | Removes that linked worktree if it is clean and pushed; repeatable. |
| `--remove-orphan <path>` | Removes that orphaned task worktree folder if every remaining file is ignored or pushed; repeatable. |
| `--path <path>` | Handles only that entry inside this checkout's `.local/runs` or `.local/temp`, for [deleting during a task](#during-a-task); repeatable, and not combinable with the options above except `--apply`. It never lists, prunes or removes worktrees. |

Apart from removing a worktree named with `--remove-worktree` or an orphan named with `--remove-orphan`, the command never deletes outside the checkout, a tracked file, a root that contains tracked files, a root Git does not ignore, a folder with a worktree or repository (`.git` entry or bare layout) at any depth, or a folder it cannot scan. It unlinks junctions and symbolic links without following them. A worktree counts as clean only with no tracked changes, no untracked files (whatever the Git configuration hides; only the repository's own `.gitignore` files mark files as disposable, not `core.excludesFile` or `info/exclude`), no assume-unchanged or skip-worktree files and no rebase, merge, cherry-pick, revert or bisect in progress.

`--apply` deletes nothing while a file exists in this checkout's `.local/locks/` (the check lock), in the shared root's `locks/` folder (the toolchain and desktop locks, shared by every checkout) or at a legacy `.phase1/check.lock` or `.phase2/desktop.lock`. It also deletes nothing when a requested worktree, orphan or `--path` entry is refused, including for a lock in that worktree. Inspect a lock before removing it. The cleanup command removes no lock. The next game-window run removes the desktop lock of a killed run by [its rule](lan-foundation-checks.md). If a run is killed while it does so, the empty file `desktop.lock.takeover` stays, and it counts as a lock too. As long as it lies there no run removes an old desktop lock; delete it by hand when no game-window run is active. Other processes take no lock; stop them first. The command exits with 1 when it refuses, when a deletion or removal fails or when Git fails, and with 2 for invalid arguments. In the completion report, state what was deleted and what was kept and why. The command's tests run with `node --test src/godot-game/tools/workspace-cleanup.test.cjs`. The repository-wide `tests` gate of [rebind-gates.cjs](../../src/godot-game/tools/verification/rebind-gates.cjs) runs them with every other tools test; quick task 261123-ltj records its pass count at its tested revision. They cover the `.local/` keep and delete rows, both lock scopes, the legacy rows, the build filter, a worktree held by a process (Windows only), a lock that appears after planning, a stuck move check, `--path` deletion and refusals and orphan removal, including an orphan with no ignored file left and a tracked file under an ignored pattern.
