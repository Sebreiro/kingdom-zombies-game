# Development setup

**Current Phase 1 closure boundary (creator instruction, 2026-11-14):** The [one-time exception](../../.planning/phases/01-code-rules-and-documentation/01-CLOSURE-EXCEPTION.md) accepts the retained complete Windows baseline plus actual focused Linux strict/native/rule/state/graph evidence without a host restart. The narrow GODOT_LINUXBSD test correction passed separately on both OSes. A complete Linux suite, its original graph capacity failure and fourteen individually unreviewed human components remain explicit [follow-ups](../../.planning/phases/01-code-rules-and-documentation/01-CLOSURE-FOLLOWUPS.md), not passes. Current routine local testing uses the development OS only, without a VM; see [local testing strategy](local-testing.md).

The exact baseline is [toolchain.json](../../src/godot-game/tools/verification/toolchain.json). The existing [Godot project](../../src/godot-game/game/project.godot) hosts a minimal C# proof scene. These setup references introduce no gameplay. Preserve the implemented runner and rules. The original Phase 1 full-baseline procedure below is historical; its closure exception and the current local testing strategy govern what is required now. Measured coverage and the eight explicit later-phase declarations are Phase 11 obligations under TEST-12. The catalog declares those eight with `acceptancePhase: 11`. [Verification](verification.md) owns current commands and evidence interpretation; VM setup below is optional historical preparation, not a routine phase-completion gate.

| Prerequisite | Exact version | Source |
| --- | --- | --- |
| Node.js, x64 | 24.22.1 | [Official release](https://nodejs.org/download/release/v24.22.1/) and its `SHASUMS256.txt`; the [Node setup](#shared-node) installs it once per repository |
| .NET SDK, x64 | 10.0.404 | [Microsoft .NET 10 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0); use the platform archive/installer and the published checksum |
| .NET application runtime, x64 | 10.0.15 | Same Microsoft download page; supplied by the pinned SDK |
| .NET editor runtime, x64 | 8.0.16 | [Microsoft .NET 8 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/8.0); required alongside SDK 10 for Godot editor tools targeting `net8.0` |
| Godot .NET | 4.7.2 stable | The official release archive for the platform, installed by hand and found through `KZ_GODOT` or `PATH`; see [Godot](#godot). Keep the entire `GodotSharp` directory beside the executable |
| C# / target | 14.0 / net10.0 | Explicit project declarations; compiler `5.9.0-1.26529.119 (2ab2854867733112c84ac12c4273d7970ac3afdf)` comes from SDK 10.0.404 |
| Local coverage tool | 18.12.0 | [Microsoft dotnet-coverage](https://www.nuget.org/packages/dotnet-coverage/18.12.0), pinned in the repository tool manifest; collection is proved in a later plan |
| PowerShell, x64 | 7.6.9 | The [shared Python and PowerShell](#shared-python-and-powershell) install. The Phase 4 `content.native-permissions` check runs its test discovery through it, or through `pwsh` on `PATH` when the shared install is absent, and fails with `spawn pwsh ENOENT` without either |
| CPython, x64 | 3.12.14 | Runs the asset-pipeline image checks on the published game assets, from the [shared Python and PowerShell](#shared-python-and-powershell) install. [python.json](../../src/godot-game/tools/asset-pipeline/python.json) pins the build, the executable, `python312.dll` and Pillow 13.0.0, and every launch verifies them. Set `KZ_PHASE4_PYTHON` when the same build is installed elsewhere |

The installed SDK is a prerequisite. [global.json](../../src/godot-game/global.json) disables SDK roll-forward and prerelease selection. The bootstrap checks actual Node, SDK, compiler, engine version and managed runtime identities instead of treating declarations as proof. Roslyn NuGet development packages have separate version numbers; they are not the SDK compiler version.

## Godot

Install the Godot 4.7.2 .NET build once per machine, outside the repository. No tool downloads it.

1. Download the archive for the platform from the official release. The `url` values under `archives` in [toolchain.json](../../src/godot-game/tools/verification/toolchain.json) name it: [Windows x64](https://github.com/godotengine/godot-builds/releases/download/4.7.2-stable/Godot_v4.7.2-stable_mono_win64.zip) or [Linux x64](https://github.com/godotengine/godot-builds/releases/download/4.7.2-stable/Godot_v4.7.2-stable_mono_linux_x86_64.zip). Optionally compare its SHA-512 with the `sha512` value there, which is the one in the [official release checksum file](https://github.com/godotengine/godot-builds/releases/download/4.7.2-stable/SHA512-SUMS.txt).
2. Extract it into a folder outside the repository. Keep the whole extracted folder: the executable needs the `GodotSharp` folder beside it. On Linux, make the executable runnable with `chmod +x`.
3. Tell the tools where it is, in one of two ways:
   - Set the environment variable `KZ_GODOT` to the absolute path of the executable. On Windows that is the non-console `Godot_v4.7.2-stable_mono_win64.exe`; its console sibling `Godot_v4.7.2-stable_mono_win64_console.exe` must stay next to it, and the tools run that one for console output. On Linux it is `Godot_v4.7.2-stable_mono_linux.x86_64`.
   - Or put the folder on `PATH` with the executable named `godot` (`godot.exe` on Windows), for example through a link. On Windows only `godot.exe` is found: a file named `godot` without an extension cannot be started there and is skipped. A `PATH` entry that is not an absolute path is skipped too.
4. Check it: `node src/godot-game/tools/verification/bootstrap.cjs --probe engine`. It prints `"status":"pass"` when the SDK, compiler, packages and engine match the pins and the proof scene runs.

`KZ_GODOT` wins over `PATH`. Every Node tool ([godot-engine.cjs](../../src/godot-game/tools/godot-engine.cjs)) and the C# engine tests use the same rule: `KZ_GODOT` must be an absolute path of an existing file (on Windows a drive letter with a separator, such as `C:\`, or a UNC path; a path such as `\Godot\Godot.exe` is refused), each `PATH` entry must be absolute in the same sense after one surrounding pair of quotes is removed, and `--version` must print `4.7.2.stable.mono.official`, optionally followed by a dot and Godot's build id, which is not compared. Without Godot, or with a file that cannot be started, they stop with `GODOT_MISSING`, and with another build with `GODOT_VERSION`; both messages name this page. No test checks a hash of the Godot executable or of its archive. The GitHub Actions workflow downloads the archive itself, checks the SHA-512 from toolchain.json before it extracts it, and sets `KZ_GODOT` for the run.

### Export templates

The release-build checks (`survivors.packaged`, `export.portability` and `export.hub-consumer`) export the game, so they need the Godot 4.7.2 .NET export templates. Download them once per repository, on Windows x64:

1. Download [Godot_v4.7.2-stable_mono_export_templates.tpz](https://github.com/godotengine/godot-builds/releases/download/4.7.2-stable/Godot_v4.7.2-stable_mono_export_templates.tpz) from the official release (about 1.2 GB).
2. Put it in the main checkout's shared local folder as `.local/downloads/export-templates/Godot_v4.7.2-stable_mono_export_templates.tpz`. With `KZ_SHARED_LOCAL` set, use `downloads/export-templates/` inside that folder.
3. Optionally compare its SHA-512 with the line for that file in the release's [SHA512-SUMS.txt](https://github.com/godotengine/godot-builds/releases/download/4.7.2-stable/SHA512-SUMS.txt), for example with `sha512sum` in Git Bash.

The checks read the file from there and accept it when its `templates/version.txt` says `4.7.2.stable.mono`. Without it they stop with `GODOT_TEMPLATES_MISSING`, which names this page; with another version they stop with `TEMPLATE_VERSION`.

## Workspace folder

Every checkout keeps ignored, regenerable state in one root folder, `.local/`. [workspace-paths.cjs](../../src/godot-game/tools/workspace-paths.cjs) resolves every location in it; the [layout policy](../architecture/repository-layout.md#commands-and-generated-state) lists the subfolders. `tools/`, `downloads/` and `nuget/` live once per repository, in the main checkout's `.local/` (the shared root), which every linked worktree finds through `git rev-parse --path-format=absolute --git-common-dir`. Runs, temp, CLI homes and the check lock stay in each checkout's own `.local/`.

Set the environment variable `KZ_SHARED_LOCAL` to an absolute folder to choose the shared root explicitly. CI, extra clones that should not use another checkout's caches, source copies and checkouts whose Git common folder is not a `.git` folder (a bare repository or a submodule) need it; the helper stops with `SHARED_ROOT_UNRESOLVED` in the last case. A folder that is not a Git checkout uses its own `.local/`. Git must be on `PATH`: without it, the Node setup, bootstrap, the runners and the C# tests stop with `GIT_MISSING`, and none of them falls back to the checkout's own `.local/`.

One rule applies to `KZ_SHARED_LOCAL` everywhere: in `workspace-paths.cjs`, the Node setup scripts, both session hooks and the C# tests.

- On Windows the value must be drive-qualified (`<drive>:/kz-shared` or `<drive>:\kz-shared`) or a UNC path (`\\<server>\<share>\kz-shared`). A root-relative value (`\kz-shared`, `/kz-shared`) and the Git Bash form `/<drive>/kz-shared` are refused, not converted; in Git Bash, write `<drive>:/kz-shared`. Elsewhere the value must start with `/`.
- It must not contain a `.` or `..` segment and must not be a filesystem or drive root.
- It must not be the checkout or a folder inside it, except the checkout's own `.local/` and the folders below it.

Setup, bootstrap and the runners stop with `SHARED_ROOT_INVALID` and the reason. The session hooks treat an invalid value as no shared Node: they write nothing and never fail the session.

Nothing writes the shared root unless Git ignores it in the checkout that holds it. The Node setup, bootstrap, the runners, `--print-env` and the C# tests first run `git check-ignore` there and otherwise stop with `SHARED_ROOT_NOT_IGNORED`. Branches from before the `.local/` layout do not ignore it. While the main checkout is on such a branch, add this line to its repository-local exclude file, `.git/info/exclude`; no tool adds it for you:

```text
/.local/
```

On Windows, allow long paths in this repository once, because worktree and build paths can exceed the Windows path limit and removal then fails with "Filename too long":

```sh
git config core.longpaths true
```

## Shared Node

[toolchain.json](../../src/godot-game/tools/verification/toolchain.json) pins the Node archives by SHA-256 under `nodeArchives`. The [Node setup scripts](../../src/godot-game/tools/node-setup/setup.sh) download the pinned archive into the shared root's `.local/downloads/node/`, verify it before extraction and unpack it into `.local/tools/node/<archive folder>/`. They hold the shared `.local/locks/toolchain.lock` while writing and download nothing when Node is already installed. Each prints one PATH line for its shell on stdout and nothing else; messages go to stderr. They make no persistent user or machine `PATH` change.

| Shell | Install and put Node on `PATH` for this shell |
| --- | --- |
| Git Bash, Linux | `eval "$(sh src/godot-game/tools/node-setup/setup.sh)"` |
| PowerShell | `powershell -NoProfile -ExecutionPolicy Bypass -File src/godot-game/tools/node-setup/setup.ps1 \| Out-String \| Invoke-Expression` |

Both scripts take `--check` to verify the archive and the installed Node without writing, and `--archive <file>` to seed the shared downloads from a local copy that matches the pin. `setup.sh` also takes `--platform linux-x64`, which verifies and unpacks the Linux archive without running it, for VM preparation. On Git Bash, `setup.sh` verifies an existing install itself and otherwise delegates the installation to `setup.ps1`.

Agent sessions get the shared Node without a manual step:

- Claude Code runs the SessionStart hook in the tracked `.claude/settings.json`, [session-path.sh](../../src/godot-game/tools/node-setup/session-path.sh). It appends the `export PATH=...` line to the session environment file, which changes `PATH` for later Bash tool calls. PowerShell tool calls do not receive it; run the PowerShell line above there. Claude Code asks once to accept new project hooks.
- Codex cannot change `PATH` for a session. Its SessionStart hook in the tracked `.codex/hooks.json` prints the exact PATH line as session context, and the agent prefixes its shell commands with it. Trust the hook once with `/hooks`. Alternatively, start `codex` from a shell that has already evaluated the setup script's line.

Both hooks do nothing until the shared Node is installed, and never fail a session start.

Hook processes do not receive that session `PATH`. Every hook command in the tracked `.claude/settings.local.json`, and the Codex check-update hook, therefore runs through the launcher [hook.sh](../../src/godot-game/tools/node-setup/hook.sh): `sh "$CLAUDE_PROJECT_DIR"/src/godot-game/tools/node-setup/hook.sh "$CLAUDE_PROJECT_DIR"/.claude/hooks/<file>`. Codex on Windows runs `.codex/hooks/gsd-check-update.cmd`, which uses `GSD_NODE_PATH` when it is set and names a file, and otherwise finds Node with [node-path.ps1](../../src/godot-game/tools/node-setup/node-path.ps1). The launcher uses the shared Node, found by the same rule as the session hooks, then an absolute `node` on `PATH`. With neither, or when the hook file is missing or of an unsupported type, it prints one hint on stderr and exits 1. Claude Code shows that hint as a hook error and still runs the tool call. A missing Node therefore never blocks a tool call, and you can see that the hook did not run. Only exit 2 blocks. A GSD update or reinstall may rewrite these commands with machine-specific paths. `node --test src/godot-game/tools/node-setup/hook.test.cjs` then fails and names each command. To restore, rewrite each new or changed command to the launcher form and keep its matcher and timeout; do not restore the whole file from Git if the update added hooks.

## Shared Python and PowerShell

The Phase 4 asset pipeline runs CPython and PowerShell 7 from the shared root's `.local/tools/`, found through [workspace-paths.cjs](../../src/godot-game/tools/workspace-paths.cjs) like Node. No script installs them yet; install both by hand once per repository, on Windows x64.

| Tool | Archive in `.local/downloads/` | Official source | SHA-256 | Installed executable |
| --- | --- | --- | --- | --- |
| CPython 3.12.14 | `python/cpython-3.12.14+20260929-x86_64-pc-windows-msvc-install_only.tar.gz` | [python-build-standalone release 20260929](https://github.com/astral-sh/python-build-standalone/releases/download/20260929/cpython-3.12.14%2B20260929-x86_64-pc-windows-msvc-install_only.tar.gz) | `28728baf30b65e263f0b25c5a85be8226e7ab0d212fbadd6a8f0f796139fa804` | `.local/tools/python/3.12.14/python/python.exe` |
| PowerShell 7.6.9 | `pwsh/PowerShell-7.6.9-win-x64.zip` | [PowerShell release v7.6.9](https://github.com/PowerShell/PowerShell/releases/download/v7.6.9/PowerShell-7.6.9-win-x64.zip) | `ce7484804c0f0ad4dda10c958e71acdaf7eebfb22505c1b480f89e0e9f1da94d` | `.local/tools/pwsh/7.6.9/pwsh.exe` |

Run these steps from the main checkout's root, in Git Bash:

1. Download both archives into the folders above and compare `sha256sum` with the table.
2. Unpack CPython: `mkdir -p .local/tools/python/3.12.14 && tar -xzf .local/downloads/python/cpython-3.12.14+20260929-x86_64-pc-windows-msvc-install_only.tar.gz -C .local/tools/python/3.12.14`. The archive holds one `python/` folder.
3. Install Pillow into it: `.local/tools/python/3.12.14/python/python.exe -m pip install pillow==13.0.0`.
4. Unpack PowerShell: `mkdir -p .local/tools/pwsh/7.6.9 && unzip -q .local/downloads/pwsh/PowerShell-7.6.9-win-x64.zip -d .local/tools/pwsh/7.6.9`.
5. Check the install: `node -e "require('./src/godot-game/tools/asset-pipeline/python.cjs').verifyPython()"` exits 0 when the executable, `python312.dll`, the version and Pillow match [python.json](../../src/godot-game/tools/asset-pipeline/python.json).

Every launch fails with `PYTHON_PIN missing <path>` until CPython is installed, and with `PYTHON_PIN executable` or `PYTHON_PIN runtime library` when the bytes differ from the pin. The `content.native-permissions` check uses `pwsh` on `PATH` when the shared PowerShell is absent. Neither tool changes the user `PATH`. A setup script like the [Node setup](#shared-node) is a follow-up.

Confirmed defects in this engine version, with the workaround each one has in this repository, are listed in [engine defects](engine-defects.md). Check that page before you upgrade the engine or change how a harness starts it.

The bootstrap downloads nothing. It finds Godot as [Godot](#godot) describes and uses the shared root only for the NuGet folders. No machine-wide proxy or NuGet configuration changes are made.

All child processes receive the isolation variables from `workspace-paths.cjs`: `NUGET_PACKAGES`, `NUGET_HTTP_CACHE_PATH` and `NUGET_SCRATCH` in the shared root's `.local/nuget/`, `DOTNET_CLI_HOME` in the checkout's `.local/temp/cli-home/`, `TEMP`, `TMP` and `TMPDIR` in the checkout's `.local/temp/`, `KZ_SHARED_LOCAL` set to the resolved shared root, and `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=0`, `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` and `DOTNET_NOLOGO=1`, so the .NET first run in a new CLI home adds no user `PATH` entry and creates no development certificate. `--print-env` exports them too. NuGet needs the shared scratch folder for its cross-process locks once the package folder is shared. `NUGET_PACKAGES` points at the shared root's `.local/nuget/global-packages/`, where the four Godot packages restore from nuget.org like every other dependency; [NuGet packages](#nuget-packages) describes the folder and its checks. Each controlled child has a 60-second deadline and descendant cleanup.

For direct CLI setup commands outside the bootstrap, first establish the same isolation from the checkout root, with Node on `PATH`. `--print-env` creates the folders and prints the assignments for one shell. PowerShell:

```powershell
node src/godot-game/tools/workspace-paths.cjs --print-env powershell | Out-String | Invoke-Expression
Push-Location -LiteralPath 'src/godot-game'
dotnet tool restore --configfile NuGet.config
Pop-Location
```

Git Bash or Linux (Linux requires `unzip` and the x64 prerequisites):

```sh
eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)"
(cd src/godot-game && dotnet tool restore --configfile NuGet.config)
```

`node src/godot-game/tools/workspace-paths.cjs --print-roots` prints the resolved checkout, local and shared roots.

Tool restore uses only the declared official NuGet source. The four Godot packages come from nuget.org like every other dependency, so nothing is prepared before restore; additional phase tools are restored when their owning plans establish their proofs. Restore exactly the five committed project lock files from the checkout root on either platform:

```sh
cd src/godot-game
dotnet restore KingdomZombies.slnx --locked-mode --disable-parallel -p:NuGetAudit=false
```

Use the same source checkout and pinned prerequisites on each operating system. A clean checkout must not need LangProj, recovered donor folders or a Downloads cache. Keep each checkout's CLI home, runs and temp in its own `.local/`, share the package, HTTP and scratch folders through the shared root, and keep the entire extracted Godot folder. A missing or wrong Godot, missing prerequisites or failed locked restore blocks the dependent build/proofs. Do not substitute an unverified package name or silently update a lock to bypass failure. Bootstrap native subprocesses have bounded deadlines; the full case coordinator records each case's own deadline and cleanup. The prepared workspace Linux VM belongs to later platform execution and must not be terminated by unrelated proof cleanup.

Setup alone does not certify execution, coverage, exports or rendered gameplay. Under the creator's latest [platform rule](ai-collaboration.md#development-and-phase-end-testing), use the development OS for implementation checks, then execute the complete current phase scope on that OS and in a local VM running the other supported OS at phase end. Plan 01-17 owns fresh complete Phase 1 Windows/Linux-VM evidence after the review repairs; earlier 01-16/01-17 reports remain historical. Measured 90%/80% coverage, eight explicitly pending declarations and advanced certification belong to Phase 11 under TEST-12, through the [Phase 1 certification handoff](../../.planning/phases/05-ci-and-repeatable-game-testing/05-PHASE1-HANDOFF.md). Actual commands and evidence rules are in [verification](verification.md).

## NuGet packages

[NuGet.config](../../src/godot-game/NuGet.config) sets `globalPackagesFolder` to `../../.local/nuget/global-packages`, relative to itself, clears the fallback package folders and declares only nuget.org. Opening the project in the Godot editor therefore restores into the checkout's `.local/nuget/global-packages/` without the bootstrap and never into `%USERPROFILE%\.nuget\packages`. In the main checkout that is the shared folder the runners use.

- Override: `NUGET_PACKAGES` takes precedence over the config. `--print-env` and the runners set it to the shared root's folder, so agents in linked worktrees share one copy. Start an editor from a `--print-env` shell to make it share that folder too. Do not build in an editor started without it while a runner restores into the same folder, because their NuGet scratch folders then differ.
- Integrity: the game lock's `contentHash` pins the three referenced Godot packages, and NuGet stops with NU1403 on other bytes. Godot.NET.Sdk is an MSBuild project SDK, and no lock file covers it. The game-test runner's basic preparation (`game-tests/check.cjs --pr` in CI, and the strict build that other game-test runs start with) and `bootstrap.cjs --probe engine` check all four packages, including Godot.NET.Sdk, against the SHA-256 and `contentHash` in toolchain.json right after restore, and stop with PACKAGE_HASH before the build on other bytes. A restore from the editor or a direct `dotnet restore` makes no such check: for Godot.NET.Sdk it relies on nuget.org serving the exact version the project names. The nuget.org repository signatures carry the owner `godotengine`.
- Old folders: the shared `.local/nuget/packages/` and any `.local/nuget/feed/` hold the retired archive packages for branches that still use the old locks. Delete them once no branch uses those locks.
- NU1403 for a package in `global-packages` means its folder holds other bytes. Delete that package's `<id>/<version>` folder, starting with its `.nupkg.metadata`, and restore again.

## Local VM hardware acceleration

For the existing Windows-hosted Linux VM, QEMU's [WHPX backend](https://www.qemu.org/docs/master/system/whpx.html) uses Windows Hypervisor Platform. Enable **Windows Hypervisor Platform** in **Turn Windows features on or off**, then complete any requested Windows restart. The creator confirmed enabling this feature on 2026-11-14; live inspection still reported no active hypervisor before restart. No accelerated execution is inferred from the checkbox alone.

The owned runtime was the ignored `.phase1/tools/linux-vm/` folder. The [migration](#moving-a-checkout-to-the-local-folder) deletes it, and the phase that next needs a VM recreates it under the shared root's `.local/tools/linux-vm/`. The tracked launcher [start-vm.cjs](../../src/godot-game/tools/verification/linux-vm/start-vm.cjs) runs it from there and defaults to `whpx` and records the requested accelerator/CPU with the owned process identity; software `tcg` requires explicit selection. After restart, first confirm that the host hypervisor is active, start only the one owned VM, verify actual WHPX startup and genuine Linux access, then run the complete Phase 1 selection with unchanged deadlines. Preserve the existing disk, verified tools and caches; do not start a second process on the same live disk. Shut down the owned guest cleanly before a host restart. Hardware preparation supplies no test acceptance by itself.

## Moving a checkout to the .local folder

Checkouts made before the `.local/` layout keep their toolchain caches in the legacy ignored `.phase1/` folder. [workspace-migrate.cjs](../../src/godot-game/tools/workspace-migrate.cjs) moves them into the main checkout's `.local/` once. It always works on the main checkout, found through the Git common folder from any working directory. Run it after the pull request that introduced `.local/` has merged:

1. Switch the main checkout to `dev` and update it: `git switch dev` and `git pull`. A squash-merged branch is not an ancestor of `dev`, so deleting its local copy needs `git branch -D <branch>`. The migration refuses until the main checkout's HEAD contains `src/godot-game/tools/workspace-paths.cjs` and its `.gitignore` ignores `/.local/`, which holds only after the switch.
2. Stop running games, runners and the Linux VM, then run `dotnet build-server shutdown`. Build servers can hold files inside the package cache.
3. Dry run: `node src/godot-game/tools/workspace-migrate.cjs`. It writes nothing and lists one row per legacy item as `<action> <legacy path> -> <target> (<size>)`. The first row is the deletion of the legacy Linux VM folder with its size; the VM is not moved, and the phase that needs one recreates it. Before it lists a move, the dry run verifies the source against its pin: the Godot archives and checksum file, the export templates and the Godot editor. The VM preparation archives move unchanged. It also checks that every target's parent folders can be created. The legacy feed and package cache are deleted, not moved or verified: they hold the retired archive Godot packages, and restore downloads the nuget.org packages into `.local/nuget/global-packages/`. The HTTP cache moves, or is deleted as a duplicate when the shared copy already exists. `cli-home`, `dotnet-home` and stray files are deleted. Lines starting with `refuse:` name what blocks the move: a lock file, a process running from the legacy folder or the VM, a linked, tracked, unignored or repository-holding source, a source or existing target that fails its pin, a target parent that is not a folder, or a `KZ_SHARED_LOCAL` other than the main checkout's `.local/`. `--apply` runs exactly these checks first, so a dry run that exits 0 shows that `--apply` will not stop on a pin or target check.
4. Apply: `node src/godot-game/tools/workspace-migrate.cjs --apply`. After every check passes, it makes all moves (each one rename on the same volume), then all deletions, and deletes the legacy VM folder last. It holds the shared `.local/locks/toolchain.lock` while it changes anything, so the Node setup scripts, which take the same lock, do not write the same folders meanwhile, and workspace cleanup leaves the shared root alone while the lock exists. The bootstrap installs nothing there and does not take the lock. If it is interrupted, for example by a file in use, rerun it: it skips the rows already migrated or deleted and continues. A process that was killed leaves the lock behind; inspect it, then delete it before the rerun.
5. Run the cleanup dry run, `node src/godot-game/tools/workspace-cleanup.cjs`, and inspect it before `--apply`; see [workspace cleanup](cleanup.md).
