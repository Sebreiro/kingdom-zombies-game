# Repository layout policy

## Ownership

All authored game runtime code, scenes, shipped assets, reference artwork and C# game/architecture verification tests belong beneath [src/godot-game](../../src/godot-game/README.md). Its `game/` directory is the actual Godot project and resource root. Core, service contracts, tests and build policy are workspace siblings outside that resource tree. Keep distinct project assemblies and the [checked dependency boundaries](boundaries.md).

Game-specific verification, gameplay, LAN and asset-production programs belong under [src/godot-game/tools](../../src/godot-game/tools/README.md), beside their self-tests. Name folders by responsibility: `verification`, `gameplay-checks`, `lan-checks`, `asset-pipeline` for the Phase 4 asset tooling, and one folder for each content generator: `character-rig`, `character-audio`, `interface-art`, `building-art` and `ground-art`. Keep these outside the Godot runtime resource tree. Phase numbers belong to delivery records and historical evidence, not current tool-folder names.

All current tools belong in the game workspace. The analyzer's generic rules are reusable, and the analyzer project has no game assembly references, so it lives in `src/godot-game/tools/code-rules` with the other tools. A future product-independent package extraction would earn a separate repository-level home. Game behavior tests also belong in the workspace. Put explanatory rules, architecture and workflow documents under `docs/`, approved game specifications under `specs/`, and delivery records under `.planning/`.

The root contains the repository map, agent instructions and repository-wide Git/editor configuration. Do not add a root game solution, C# project, banned-symbol list, package manifest or shared .NET build policy. The solution, SDK pin, NuGet sources, local tool manifest and conventional `Directory.*` files belong at the game workspace root; specialized policy belongs in its [build folder](../../src/godot-game/build/README.md).

The [layout regression checks](../../src/godot-game/tools/repository-layout.test.cjs) check solution membership/placement and automated .NET invocation. The [module page check](../../src/godot-game/tests/verification/DocumentationProjects.cs) and the [type checks](../../src/godot-game/tests/verification/TypeBoundaryScanner.cs) keep the five project identities and allowed references honest. Changes to physical layout must update these consumers together, without weakening their rules.

## Runtime folders and namespaces

Runtime C# in the core, game and multiplayer-abstractions projects lives in feature folders. Each folder name is one lowercase word, such as `session`, `camp` or `tabs`. A folder name must not repeat a GodotSharp type name or a type name of the project.

A file's namespace is the project root namespace followed by the PascalCase form of each folder segment. The root namespaces are `KingdomZombies.Core`, `KingdomZombies` for the game and `KingdomZombies.Multiplayer.Abstractions`. For example, `game/foundation/camp/tabs/` declares `KingdomZombies.Foundation.Camp.Tabs`.

The runtime section of the root [.editorconfig](../../.editorconfig) makes both rules errors for these three projects only:

- IDE0130 with `dotnet_style_namespace_match_folder` rejects a namespace that does not follow its folder. It compares without regard to case.
- An IDE1006 naming rule for namespaces rejects any segment that is not PascalCase, for example `KingdomZombies.Core.session`.

The analyzers read each project's root namespace and folder through the `CompilerVisibleProperty` items in the [shared targets](../../src/godot-game/Directory.Build.targets). [NamespaceRuleTests](../../src/godot-game/tests/verification/NamespaceRuleTests.cs) proves both rules in real builds. Test projects stay outside the section.

The same runtime section carries the structure-rule gate `sebreiro_structure_rules` and the four size limits `sebreiro_max_file_lines`, `sebreiro_max_type_lines`, `sebreiro_max_type_methods` and `sebreiro_max_type_fields`. The [rule reference](../../src/godot-game/tools/code-rules/docs/README.md#structure-rules-scr0013-to-scr0015) says what they count, and [StructureRuleBuildTests](../../src/godot-game/tests/verification/StructureRuleBuildTests.cs) proves the three rules in a real build.

The same runtime section sets CA1502, CA1505 and CA1506 to error at their documented defaults: a method above cyclomatic complexity 25, a maintainability index below 10 and class coupling above 95 for a type or 40 for another symbol fail the build. The [rule reference](../../src/godot-game/tools/code-rules/docs/README.md#complexity-rules-ca1502-ca1505-ca1506) says what each counts, and [ComplexityRuleBuildTests](../../src/godot-game/tests/verification/ComplexityRuleBuildTests.cs) proves the CA1502 limit in a real build.

The game project's own `.editorconfig` holds only the charset line. It must not say `root = true`, because that would stop the root rules from reaching game code. Godot writes that file only when it creates a project.

## Commands and generated state

Open [game/project.godot](../../src/godot-game/game/project.godot) in Godot and [KingdomZombies.slnx](../../src/godot-game/KingdomZombies.slnx) in the C# IDE. Node runners start from the repository root. Direct .NET commands start from `src/godot-game`; SDK selection begins at the process working directory. All five C# projects inherit the workspace's shared build and package settings.

Generated, regenerable state lives in one ignored folder at the root of every checkout, `.local/`. [workspace-paths.cjs](../../src/godot-game/tools/workspace-paths.cjs) and its C# twin [WorkspacePaths.cs](../../src/godot-game/tests/verification/WorkspacePaths.cs) are the one resolver for its locations; tools do not build these paths themselves.

| Subfolder | Content | Scope |
| --- | --- | --- |
| `tools/` | Node, CPython, PowerShell 7 and the Linux VM. Godot is not kept here: it is installed by hand and found through `KZ_GODOT` or `PATH` ([setup](../workflow/setup.md#godot)) | Shared |
| `downloads/` | The Godot .NET export templates file in `downloads/export-templates/`, the one Godot setup download kept here ([setup](../workflow/setup.md#export-templates)); Node, CPython and PowerShell archives and VM preparation archives | Shared |
| `nuget/` | NuGet packages in `nuget/global-packages/` (the Godot editor's default in the main checkout), the HTTP cache and scratch; the retired `nuget/packages/` and `nuget/feed/` folders of branches on the old locks | Shared; an editor opened in a linked worktree without `--print-env` fills that worktree's own `nuget/global-packages/` |
| `builds/<task>-<name>/` | Game builds the creator asked for, one subfolder per build; not kept across cleanup ([rule](../workflow/cleanup.md#game-builds)) | Shared |
| `locks/` | The toolchain and desktop locks; the check lock | Shared; the check lock is per checkout |
| `runs/<tool>/` | Reports of `verification`, `gameplay-checks`, `lan-checks` and `asset-pipeline` | Per checkout |
| `temp/` | Temporary files, the CLI home and per-purpose scratch | Per checkout |

Shared folders exist once per repository, in the main checkout's `.local/` (the shared root). A linked worktree finds it through `git rev-parse --path-format=absolute --git-common-dir`, whose parent is the main checkout. The environment variable `KZ_SHARED_LOCAL` overrides it with an absolute folder for CI, extra clones, source copies and bare repositories; a folder that is not a Git checkout uses its own `.local/`. Bootstrap, the shared package reads of the C# tests and the asset pipeline's toolchain reads accept a location in the shared root only for their named purposes (the Godot tools and downloads, and NuGet packages) and only after resolving links. The asset pipeline also runs the pinned CPython and PowerShell 7 from the shared `tools/` ([setup](../workflow/setup.md#shared-python-and-powershell)). Every other path stays inside the checkout. Build and import outputs (`bin/`, `obj/`, `.godot/`) and the GSD-owned `.planning/tmp/`, `.planning/state.json` and `.planning/milestone.lock` stay where their tools expect them.

This layout moves where outputs are written, not historical execution evidence. Do not commit generated `bin/`, `obj/`, `.godot/`, caches or local reports. See [setup](../workflow/setup.md#workspace-folder), [workspace cleanup](../workflow/cleanup.md) and [verification](../workflow/verification.md).

## Historical paths

Completed phase summaries, review records, captured donor provenance and immutable reports retain their original paths and source identities. Interpret those references using this migration map; do not rewrite an old report to certify relocated code. Live scenario/selection definitions used by runners can rebind source paths. Quick task 261221-lnw renamed the identifiers that carried delivery-phase numbers, and the [renamed identifiers](#renamed-identifiers) table below resolves an old name found in an old report. This does not validate an old report against new inputs.

| Historical location | Current location |
| --- | --- |
| `src/godot-game/project.godot` and its runtime contents | `src/godot-game/game/` |
| `src/core/` | `src/godot-game/core/` |
| `src/multiplayer-abstractions/` | `src/godot-game/multiplayer-abstractions/` |
| `tests/phase1/` | `src/godot-game/tests/verification/` |
| `examples/` | `src/godot-game/references/` |
| Root `KingdomZombies.slnx`, `Directory.Build.*`, `Directory.Packages.props`, `global.json`, `NuGet.config` | Same names under `src/godot-game/` |
| Root `.config/dotnet-tools.json` | `src/godot-game/.config/dotnet-tools.json` |
| Root `BannedSymbols*.txt`, `Directory.Xunit.targets` | Same names under `src/godot-game/build/` |
| `tools/phase1/` | `src/godot-game/tools/verification/` |
| `tools/phase2/` | `src/godot-game/tools/gameplay-checks/` |
| `tools/phase3/` | `src/godot-game/tools/lan-checks/` |
| `tools/code-rules/` | `src/godot-game/tools/code-rules/` |
| `tools/dotnet.cjs`, `tools/repository-layout.test.cjs`, `tools/workspace-cleanup.cjs`, `tools/workspace-cleanup.test.cjs` | Same names under `src/godot-game/tools/` |
| `tools/phase4/` | `src/godot-game/tools/asset-pipeline/` |
| `production/phase4/` | `src/godot-game/production/assets/`, which holds only the remaining authoring records: the export profile, the export toolchain pin and the tracer source |
| `.phase1/cache/phase4-exports/` | Shared `.local/downloads/export-templates/` |
| `.phase1/cache/` | Shared `.local/downloads/godot/` |
| `.phase1/tools/linux-vm/` | Shared `.local/tools/linux-vm/`, recreated by the phase that needs a VM |
| `.phase1/tools/linux-prep/` | Shared `.local/downloads/linux-prep/` |
| `.phase1/tools/` | Shared `.local/tools/godot/` |
| `.phase1/feed/` | Retired: the checkout's `.local/nuget/feed/` held the verified-archive Godot packages |
| `.phase1/packages/`, `.phase1/http-cache/` | Shared `.local/nuget/global-packages/`, `.local/nuget/http/` |
| `.phase1/cli-home/`, `.phase1/dotnet-home/` | The checkout's `.local/temp/cli-home/` |
| `.phase1/temp/`, `.phase1/runs/`, `.phase1/check.lock` | The checkout's `.local/temp/`, `.local/runs/verification/`, `.local/locks/check.lock` |
| Other `.phase1/<name>` | The checkout's `.local/temp/verification/<name>` |
| `.phase2/runs/`, `.phase2/completions/` | The checkout's `.local/runs/gameplay-checks/`, `.local/runs/gameplay-checks/completions/` |
| `.phase2/desktop.lock` | Shared `.local/locks/desktop.lock` |
| Other `.phase2/<name>` | The checkout's `.local/temp/gameplay-checks/<name>` |
| `.phase3/runs/`, other `.phase3/<name>` | The checkout's `.local/runs/lan-checks/`, `.local/temp/lan-checks/<name>` |
| `.phase4/runs/`, `.phase4/acceptance/` | The checkout's `.local/runs/asset-pipeline/`, `.local/runs/asset-pipeline/acceptance/` |
| Other `.phase4/<name>` | The checkout's `.local/temp/asset-pipeline/<name>` |

For the legacy `.phaseN` folders the longest matching prefix wins. `workspace-paths.cjs` holds this map as `LEGACY_MAP`, and values compared with pinned or captured bytes keep their logical `.phaseN` spelling and resolve through it only where a file is opened. Phase 4 inputs that existed only in ignored folders were declared lost on 2026-11-23, so their mapped locations stay missing. [workspace-migrate.cjs](../../src/godot-game/tools/workspace-migrate.cjs) moves a main checkout's legacy caches once; see [setup](../workflow/setup.md#moving-a-checkout-to-the-local-folder).

### Renamed identifiers

Quick task 261221-lnw renamed every identifier that carried a delivery-phase number to a name that says what it is for. Use this table to read an old report, plan or log.

| Old identifier | Current identifier |
| --- | --- |
| Test project and assembly `KingdomZombies.Phase1.Tests` (`.csproj`, `.dll`, namespaces) | `KingdomZombies.Verification.Tests` |
| Proof scene `game/proofs/Phase1.cs`, `Phase1.tscn`, class and node `Phase1` | `game/proofs/ProofScene.cs`, `ProofScene.tscn`, class and node `ProofScene` |
| Proof variables `PHASE1_ROOT`, `PHASE1_RESULT_DIRECTORY`, `PHASE1_NONCE`, `PHASE1_INPUT`, `PHASE1_TOOL`, `PHASE1_PLATFORM`, `PHASE1_NODE`, `PHASE1_MUTATION`, `PHASE1_ENGINE_MODE` | `KZ_PROOF_*` with the same suffixes |
| Package override `PHASE1_PACKAGE_CACHE` | `KZ_PACKAGE_CACHE` |
| Engine proof markers `PHASE1_ASSERT`, `PHASE1_IDENTITY`, `PHASE1_SURFACE`, `PHASE1_FAILURE`, `PHASE1_EXPORT_REJECT` | `ENGINE_PROOF_*` with the same suffixes |
| Solo variables `PHASE2_NONCE`, `PHASE2_OUTPUT`, `PHASE2_FAIL_ENTRY_ONCE` | `KZ_SOLO_NONCE`, `KZ_SOLO_OUTPUT`, `KZ_SOLO_FAIL_ENTRY_ONCE` |
| LAN variables `PHASE3_NONCE`, `PHASE3_OUTPUT`, `PHASE3_RUN_ROOT`, `PHASE3_ROLE`, `PHASE3_PORT`, `PHASE3_INPUT_DRIVER` | `KZ_LAN_*` with the same suffixes |
| Profile root `PHASE3_PROFILE_ROOT` | `KZ_PROFILE_ROOT` |
| `KZ_PHASE4_ATTEST_ID`, `KZ_PHASE06_OWNED` (helper `OwnedPhase`), `KZ_PHASE06_PACKAGE_VARIANT` | `KZ_ATTEST_ID`, `KZ_FIXTURE_OWNER` (helper `FixtureOwned`), `KZ_PACKAGE_VARIANT` |
| Exception text `PHASE4_RUNTIME_OBSERVATION_OWNER` | `RUNTIME_OBSERVATION_OWNER` |
| Capture type `Phase4Capture`, variables `KZ_PHASE4_PID`, `KZ_PHASE4_WINDOW`, `KZ_PHASE4_PNG`, `KZ_PHASE4_DRAW_TOKEN` | `KzWindowCapture`, `KZ_CAPTURE_PID`, `KZ_CAPTURE_WINDOW`, `KZ_CAPTURE_PNG`, `KZ_CAPTURE_DRAW_TOKEN` |
| Physical input const `PHASE5_PHYSICAL_INPUT`, variables `KZ_PHASE5_INPUT_ACTION`, `_KEY`, `_PID`, `_SCRIPT`, `_X`, `_Y` | `PHYSICAL_INPUT`, `KZ_INPUT_*` with the same suffixes |
| Python override `KZ_PHASE4_PYTHON` | `KZ_PYTHON` |
| VM variables `PHASE1_VM_ACCELERATOR`, `PHASE1_VM_CPU`; VM user `phase1`; ready marker `PHASE1_LOCAL_LINUX_READY`; instance id `kingdomzombies-phase1-20261113` | `KZ_VM_ACCELERATOR`, `KZ_VM_CPU`; user `proof`; `KZ_LOCAL_LINUX_READY`; `kingdomzombies-proof-20261221` |
| Packaged probe markers `PHASE06_GAMEPLAY_RESOURCES`, `PHASE06_PROBE_FAILED`; observation folder `phase4-runtime`; export probe file `phase06-portable-probe.gd` | `PACKAGED_GAMEPLAY_RESOURCES`, `PACKAGED_PROBE_FAILED`; `assembly-observation`; `gameplay-portable-probe.gd` |
| Observation field `phase06`; request actions `phase06-action`, `phase06-workspace`, `phase06-focused` | `survivors`; `survivors-action`, `survivors-workspace`, `survivors-focused` |
| Phase 6 and Phase 7 test classes `Phase06<Name>`, `Phase07Camp<Name>`, `Phase07<Name>`, collection `Phase07SerialGroup` | `Survivors<Name>`, `Camp<Name>`, `Camp<Name>`, `CampSerialGroup` |
| Scenario drivers `tests/scenarios/phase06-*.cjs`, `phase07-*.cjs` | `survivors-*.cjs`, `camp-*.cjs` |
| Catalog groups, run groups and case IDs `phase06.*`, `phase07.*`, `phase11.certification` | `survivors.*`, `camp.*`, `nightly.certification` |
| Proof record IDs `phase06.publication.*` | `survivors.publication.*` |
| Tags `phase06`, `phase07`, `phase4-handoff` | `survivors`, `camp`, `asset-handoff` |
| LAN row field `phase11Variant` | `fourPlayerVariant` |
| Export preset `Phase4 Windows inspection` | `Windows inspection` |
| Fixture catalog id `phase4-fixture-catalog` | `asset-fixture-catalog` |
| Hub smoke tool `asset-pipeline/phase5-hub.cjs`, flag `--phase5-hub-smoke` | `asset-pipeline/hub-smoke.cjs`, `--hub-smoke` |
| MSBuild targets `_Phase4ReviewedSourceRoot`, `PinPhase4ReviewedSourceRoot`, `_Phase3ReviewedSourceRoot`, `PinPhase3ReviewedSourceRoot` | `_AssetReviewedSourceRoot`, `PinAssetReviewedSourceRoot`, `_LanReviewedSourceRoot`, `PinLanReviewedSourceRoot` |
| Solo report policy value `creator-authorized-temporary-pre-phase5`; key `deferredToPhase5` | `development-os-local-testing`; `deferred` |

Some names kept their phase numbers: the edge-test method prefixes `Phase06_E###_` and `Phase07_E###_` (keys into the edge tables of the phase specifications), the asset logical paths `tools/phase4/` and `production/phase4/`, the legacy `.phaseN` folders above and the historical selection keys read from `03-SELECTION.json`. A runner report written before the rename holds old case IDs, so `--failed` with such a report stops with an unknown case ID.

When integrating unfinished work from another feature branch, apply this mapping to new files, project references, runner paths and live navigation. Keep `res://` paths relative to the new `game/` resource root. Revalidate builds, permissions and affected scenarios; a previous branch's execution reports describe its original inputs.

Phase 4 content and pack records keep paths under `src/godot-game/`, `production/phase4/` and `tools/phase4/` as stable logical identities, so resource IDs and recorded recipe text do not change with the layout. The published game assets under `src/godot-game/game/` are the source of truth; paths that name the former authoring bundles in game data record origin only, and those bundles are no longer in the repository. [layout.cjs](../../src/godot-game/tools/asset-pipeline/layout.cjs) is the one map that resolves these identities to the physical folders above and back. Runner bindings, such as case-module paths and hashes, use physical paths.

The [Phase 4 integration guide](../workflow/phase4-layout-integration.md) was applied when the asset-production PR landed.
