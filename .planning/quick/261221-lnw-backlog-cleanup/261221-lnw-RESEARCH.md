# Quick Task 261221-lnw: Backlog cleanup (999.1 rename, 999.17 leftovers, remove 999.13) - Research

**Researched:** 2026-12-21
**Domain:** Repository-wide identifier rename (C# xUnit project, Godot C# runtime, Node test tools, JSON registers, docs) plus planning-document edits
**Confidence:** HIGH for the inventory and the coupling points (all read from the worktree this session); MEDIUM for the proposed names (they are proposals under the locked scheme)

Provenance note: `[VERIFIED: path:lines]` means the file was opened with `Read` this session and the value is quoted verbatim beside the claim. `[OBSERVED: git grep/sed]` means the value was seen through a shell search or `sed` print of the worktree at `65b98bd8`, not through `Read`; treat it as reliable for planning but re-open the line before editing. `[ASSUMED]` means reasoning, not a read.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

#### Rename scope (999.1) - creator decision
- Rename **every** delivery-phase number in identifiers, not only the 999.1 list: `Phase1.cs`/`Phase1.tscn`, the `KingdomZombies.Phase1.Tests` project, all `PHASE1_`..`PHASE5_` and `KZ_PHASE4_` environment variables, the `phase1`/`phase2`/`phase3` case families, `phase06`/`phase07` scenario files and case IDs (for example `phase07.lan.purchase`), the `Phase4 Windows inspection` export preset, the Linux VM user `phase1` and its markers (`PHASE1_LOCAL_LINUX_READY`, instance id), and any other code, test, case-ID, env-var or current-documentation name that carries a phase number.
- Keep as written: the handling of legacy `.phaseN/` folders (`workspace-migrate.cjs`, `workspace-cleanup.cjs`, `workspace-paths.cjs` and their tests and docs, which must still recognise those old folders), and historical records under `.planning/phases/` and `.planning/quick/` (past plans, summaries, reviews). Planning records describe the past and are not rewritten.
- Renaming changes test fully qualified names and case IDs across the registers (catalogs, required-cases, selections). Rebind them in the same change so every register, catalog and guard stays consistent.

#### Naming scheme (999.1) - creator decision
- Name by purpose under one `KZ_` prefix for environment variables. Examples: `PHASE3_ROLE` -> `KZ_LAN_ROLE`, `PHASE1_NONCE` -> a proof-purpose name, `Phase1.cs` -> a name for what the scene does (for example `ProofScene`), `phase3` cases -> `lan`, the test project -> a purpose name such as `KingdomZombies.Verification.Tests`. Research proposes the full mapping; it must avoid collisions and keep names unambiguous.

#### 999.17 item 4 (lost expectedDiagnostic cross-check) - creator decision
- **Out of this PR.** Moved to a new single backlog item together with the analyzer-replacement review (below). Do not change `ProofProtocol.Record` or the analyzer tests here.

#### New backlog item - creator decision
- Add one new backlog entry (next free number, 999.18) to `.planning/ROADMAP.md`: "Review the custom analyzers against ready-made rules and restore the diagnostic-label check". Content:
  - Review each of the fifteen SCR analyzers against existing rules. Findings from 2026-12-21 research: close replacements exist for SCR0006 BodyLength (Meziantou MA0051, installed but switched off), SCR0007 LineLength (Roslynator RCS0056 with `roslynator_max_line_length`), SCR0004 RegionDirective (StyleCop SA1124), SCR0010 UsingOrder (StyleCop SA1208/SA1210 family), SCR0008 MemberOrder (StyleCop SA1201/SA1202 with `elementOrder`), SCR0011 ThisQualification (IDE0003; the `.editorconfig` comment says it is not reported at build, unverified on the current SDK). Partial: SCR0005 NullForgiving (Nullable.Extended.Analyzer NX0001 allows justified uses), SCR0015 NestedType (CA1034 only public), SCR0013 SizeLimit (Sonar S104/S1448), SCR0002 BodyComment (SA1108, NoCommentsAnalyzer), SCR0001 NamedArgument (RequireNamedArgs, posseth.NamedArguments). None: SCR0003 PrimaryConstructor, SCR0009 ContinuationIndent, SCR0012 LocalNewDeclaration, SCR0014 PartialType. Decide per rule whether to replace it (dropping its code and tests) or keep it; weigh behaviour differences and the cost of adding StyleCop or Sonar.
  - Restore or consciously drop the `expectedDiagnostic` cross-check lost in 261208-1vt (former 999.17 item 4, REVIEW-114 LO-02): option A, `ProofProtocol.Record` takes the expected ID and fails on mismatch; option B, accept the gap and make sure no doc says the runner checks the label. For the rules that stay custom.

#### 999.17 item 7 (P1-P4 hub judgments) - creator decision
- Close as superseded: later rendered runs (PRs 29-32) exercised the hub since. Record the closure in the 261208-1vt record (`261208-1vt-RENDERED.md`) with that reason.

#### 999.17 item 6 - confirmed
- `docs/code/engine-generated-spans.json` does not exist on `origin/dev` (checked 2026-12-21). Retire 999.2 and 999.4 by removing their entries.

#### Roadmap backlog edits
- Remove the entries 999.1, 999.17 (done here), 999.13 (retired), 999.2 and 999.4 (retired by 999.17 item 6). Fix any link elsewhere that points at a removed entry. Leave 999.3, 999.5, 999.7, 999.11, 999.12, 999.14, 999.15 untouched.

### Claude's Discretion
- 999.17 item 1: reword TEST-09 in `REQUIREMENTS.md` to describe the mechanism that exists now (keep it ticked if the current mechanism satisfies it), noting the reword date.
- 999.17 item 2: document the 90 s default case limit of `check.cjs`; make `--timeout-ms` and `--inputs` clearly fixture-only (hide from help or reject outside tests, whichever is smaller and keeps the fixtures working).
- 999.17 item 3: correct `docs/workflow/local-testing.md:33` to say selection is per group.
- 999.17 item 5: `PROJECT.md` "twelve custom analyzers" -> fifteen.
- Exact new names, as long as they follow the purpose scheme.

### Deferred Ideas (OUT OF SCOPE)
- None listed in CONTEXT.md. Item 4 (`expectedDiagnostic` cross-check) is moved to the new backlog 999.18, not implemented here.

### Specifics (from CONTEXT.md)
- The "ù" title note in the 999.13 text is not a defect (console code page); removing the entry loses nothing that is not already in quick task 261218-h68.
- Tests run once at the end (creator preference): build after each plan, one full relevant test run at verification.
- No game build unless the creator asks.
</user_constraints>

## Summary

The rename is large but almost entirely mechanical. After excluding history (`.planning/phases/**`, `.planning/quick/**`, `.planning/debug/**`, `.planning/WINDOWS.md`, `.planning/research/**`) and GSD tooling (`.claude/**`, `.codex/**`, `.agents/**`), **269 tracked files / about 4,860 lines** carry a phase-numbered identifier `[OBSERVED: git grep inventory script]`. Of these, **168 files / about 3,750 lines are the C# test project** (namespace `KingdomZombies.Phase1.Tests` in every file, 62 `Phase06*`/`Phase07*` class files and their cross-references), **12 files / about 440 lines are the scenario drivers**, and **7 files / about 385 lines are the shared game-test catalog and its tests**. The rest is spread thinly over the game runtime (9 files), proof scene (3), asset pipeline (26), LAN/solo tools (11), build files (3) and current docs (about 20).

The rename has five real coupling hazards, all found and mapped below: (1) environment variables and stdout markers crossing the C# / Node / GDScript / PowerShell boundary, two of which are parsed with **hard-coded string lengths** (`bootstrap.cjs:347,350` `slice(14)`/`slice(16)`, `EngineRun.cs:199` and `EngineEvidencePolicy.cs:61` `line[15..]`); (2) a **prefix strip** `StartsWith("PHASE1_")` in `RestoreMutationProof.cs:69` that must move to the new proof prefix; (3) the export preset name is covered by a **byte hash** of `export_presets.cfg` (`presetBeforeFeatureSha256`) in two places; (4) the asset binding **hash cascade** (`asset-pipeline/required-cases.json` -> `delivery.json` -> `pack-index.json`, plus guide pages `game/docs/README.md` and `docs/content/windows-inspection.md`), which `asset-bindings.cjs --write` regenerates but only from a clean, committed tree; (5) the `edge-check.cjs` tool, which keys the specification edge tests on the method prefix `Phase<NN>_E<NNN>_` and reads `.planning/phases/<NN>-*/<NN>-SPEC.md`.

Two identifier families are **not** delivery-phase names in the creator's sense and must stay, or the repository breaks: the asset pipeline's logical record paths `tools/phase4/...` and `production/phase4/...` (stable identities inside hash-pinned content packs, resolved by `layout.cjs`) and the legacy `.phaseN/` folder handling. The `lan-checks` catalog guard reads the historical `03-SELECTION.json` keys `selected.phase2`/`selected.phase3`; those key strings must stay, but no LAN or solo case ID carries a phase number any more, so no history file needs a rewrite.

**Primary recommendation:** Do the rename with one reviewed, uncommitted one-shot script driven by an explicit old->new table and a protected-pattern list (below), in a fixed order: explicit names first, then the uniform domain prefixes `Phase07Camp`->`Camp`, `Phase07`->`Camp`, `phase07`->`camp`, `Phase06`->`Survivors`, `phase06`->`survivors`. Then rebind hashes (`export-profile` hash, then commit, then `asset-bindings.cjs --write`, commit). Prove it with `rebind-gates.cjs` (`residue`, `history`, `lists`, `tests`, `build`, `assets`, `docs`), the scenario driver node tests, `game-tests/check.cjs --pr` and `--tier 2`. One creator decision is genuinely open (D1, edge-test method prefix).

## Creator Decisions Still Needed

| # | Question | Options | Recommendation |
|---|----------|---------|----------------|
| D1 | Rename the 293 specification edge-test methods `Phase06_E001_*` ... `Phase07_E168_*`? | (a) Keep the `Phase<NN>_E<NNN>_` prefix as a documented exception. (b) Rename to `Survivors_E001_*` / `Camp_E001_*` and give `edge-check.cjs` a prefix map. | **(a) Keep.** The number is the only key into `.planning/phases/<NN>-*/<NN>-SPEC.md` (edge IDs restart at E001 per phase, so `E001` alone collides between phases 6 and 7). `edge-check.cjs:34` builds `'^Phase' + phase + '_(E[0-9]{3,})_'` and `:51-54` opens `.planning/phases/<NN>-*/<NN>-SPEC.md`; `docs/workflow/shared-game-tests.md:31` tells future phases to use this naming. It is a reference to a roadmap-phase artifact, like `owner: 7` or `TEST-09`. If the creator wants (b), it costs 293 method renames + an `edge-check.cjs` map (`06`->`Survivors`, `07`->`Camp`, future phases need an entry) + `basic.test.cjs` + the doc rule. |
| D2 | Rename the two docs whose file names carry a phase number: `docs/workflow/phase4-layout-integration.md`, `docs/workflow/pre-phase5-testing.md`? | Keep / rename (e.g. `asset-layout-integration.md`, `local-testing-transition.md`) | **Keep.** Both are records of a past event; `pre-phase5-testing.md` exists only as a "compatibility entry point for existing plans and references" and 29 history files under `.planning/phases`/`.planning/quick` link to these two names `[OBSERVED: git grep -l]`; history may not be edited, and the docs link checker does not check history files, so a rename silently breaks those links. |
| D3 | The kept backlog entries 999.3 and 999.14 name renamed identifiers (`src/godot-game/tests/scenarios/phase06-inspection.cjs`, `phase07.lan.purchase`). CONTEXT says leave them "untouched". | Leave stale / substitute only the renamed identifiers | **Substitute only the renamed identifiers** (file path and case ID), not the evidence paths `.local/temp/phase07-review/...` or wording. Otherwise the kept entries point at files that no longer exist. Confirm with the creator; low risk either way. |
| D4 | `.planning/REQUIREMENTS.md` traceability rows 464-469 cite `07-VERIFICATION: ... phase07.headless.sales ...` | Keep as quotes of a history record / switch to new IDs | **Keep** the completed-row citations (they quote the frozen 07-VERIFICATION record), **update** forward-looking text (REQUIREMENTS line 360 amendment, ROADMAP Phase 11 criteria lines 656-658) and add an old->new ID map to `docs/architecture/repository-layout.md` so both readings resolve. |

If the planner runs without the creator, use the recommendations as defaults and list them in the PR's decisions section (per `docs/workflow/unattended-decisions.md`).

## Architectural Responsibility Map

| Capability | Primary tier | Secondary tier | Rationale |
|------------|-------------|----------------|-----------|
| Test project identity (csproj name, root namespace, assembly name) | C# build (`tests/verification`, `build/Directory.Xunit.targets`, `KingdomZombies.slnx`, Core `InternalsVisibleTo`) | Node tools that launch the DLL by path | MSBuild owns the name; 25+ Node call sites only hard-code the DLL path. |
| Native proof scene (`Phase1.cs`/`.tscn`) | Godot game project (`game/proofs`) | Verification `engine` group, `bootstrap.cjs` | Godot requires script file name = class name. |
| Proof protocol env vars `PHASE1_*` | Node runners (`verification/check.cjs`, `gameplay-checks/check.cjs`, `lan-checks/check.cjs`, asset cases) set them | C# tests (`ProofProtocol`, `EngineRun`, fixtures) read them | Producer/consumer pairs must change together. |
| Game automation env vars `PHASE2_*`, `PHASE3_*`, `KZ_PHASE4_ATTEST_ID`, `KZ_PHASE06_*` | Godot runtime (`game/foundation/automation`, `session`, `RootObservation`, `FoundationRoot`) reads | Drivers/tools (`gameplay-checks/rendered.cjs`, `lan-checks/network.cjs`, `tests/scenarios/*`, `asset-pipeline/scenarios.cjs`) set | Only provable by launching the game (tier 2/3). |
| Case IDs, groups, tags, impact keys | Shared catalog (`game-tests/catalog.json`, `catalog.cjs`) | Scenario drivers (`cases` keyed by ID, `budgetMs(ids)`), catalog tests, docs | Drivers and catalog must agree or `CATALOG_*`/driver load fails. |
| Content-pack hashes | Asset registers (`asset-pipeline/required-cases.json`, `game/content/packs/delivery.json`, `game/content/pack-index.json`) | `verification/asset-bindings.cjs` | Any byte change to a bound file needs the cascade rewrite. |
| Planning docs (ROADMAP backlog, REQUIREMENTS, PROJECT, STATE, RENDERED record) | `.planning/` | docs link checker (owned top-level `.planning/*.md`) | Not code; verified by the `docs` group. |

## Inventory

### Counts by category

| Category | Meaning | Files | Lines (approx.) | Action |
|----------|---------|------:|------:|--------|
| (a) | Identifier to rename | 269 | 4,860 (+ 293 edge-method lines if D1=b) | Rename per mapping below |
| (b) | Legacy `.phaseN/` folder handling | 5 code + 9 docs/data | ~175 code + ~45 docs | Keep |
| (b') | Asset logical record paths `tools/phase4/`, `production/phase4/`, plus historical layout keys `tests/phase1`, `tools/phase1..3` | ~40 | ~95 | Keep (stable identities in hash-pinned content; `layout.cjs`, `AssetPipelinePaths.cs`) |
| (c) | Prose naming a roadmap phase ("Phase 7 added...", "Phase 11 owns...") | 87 | 968 | Keep; only prose that names a renamed identifier changes |
| (d) | Roadmap-phase data and history references | many | — | Keep: `owner`, `acceptancePhase`, `phaseEnd`, `deferredTo`, `handoff.json` keys, `--phase-end --phase N`, `.planning/phases/...` path strings, `03-SELECTION.json` keys, `05-PHASE1-HANDOFF.md`, `.planning/debug/phase0*-*.md`, STATE.md decision log, WINDOWS.md |

Counts for (a) come from a script that grepped `phase-?0?[0-9]+` (case-insensitive) over tracked files outside history and GSD tooling, then removed the keep-patterns of (b), (b'), (d) and the edge-method prefix `[OBSERVED: scratchpad inv.cjs over git grep]`. Prose "Phase 7" (with a space) is not counted in (a).

### (a) Files to edit, by area (lines with a renamed identifier)

**C# test project — 168 files, ~3,750 lines** `[OBSERVED: git grep]`
- `src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj` (file rename only; content has no phase string).
- Every `.cs` file in `tests/verification/` (namespace line) — 143 files `namespace KingdomZombies.Phase1.Tests;`, 16 `...Tests.Analyzers;`, 5 `...Tests.Models;`, 3 `...Tests.Verification;`.
- 62 `Phase06*`/`Phase07*` class files (file + class + cross-references; heaviest: `Phase07HaulTests.cs` 252, `Phase07WorkerTests.cs` 238, `Phase07StructureTests.cs` 204, `Phase07RolesTests.cs` 202, `Phase07RebuildTests.cs` 167).
- String literals naming the namespace/assembly: `ArchitectureRuleTests.cs:130,289`, `EnforcementTests.cs:826,832,837`, `RunnerProcessFixture.cs:251`, `RestoreMutationProof.cs:75`, `BuildFixture.cs:59`, `ConfigurationTests.cs:367,392`, `DocumentationProjects.cs:26`.
- Env/marker readers: `ProofProtocol.cs` (7), `EngineRun.cs` (5), `RunnerProcessFixture.cs` (6), `ContentNativePermissionTests.cs` (3), `ContentInspectorTests.cs`, `FoundationServiceSubstitutionProof.cs`, `FoundationLanRunnerTests.cs`, `EngineCaseTests.cs`, `EngineEvidencePolicy.cs`, `EngineEvidenceTests.cs`, `RestoreMutationProof.cs`.
- `Analyzers/GodotGeneratedCodeTests.cs:37,44,55` (`Phase1.cs` path and file name).
- `FoundationLanInputTests.cs:147-152` (`Phase06MeleeTests.Start/Equip/Owner`).
- `tests/verification/docs/README.md:5,12` (project link and project-policy JSON).

**Build — 3 files**: `src/godot-game/KingdomZombies.slnx:6`, `src/godot-game/build/Directory.Xunit.targets:5,9,13,17,63`, `src/godot-game/core/KingdomZombies.Core.csproj:15` (`InternalsVisibleTo`).

**Godot game — 15 files**
- Proof scene: `game/proofs/Phase1.cs` (5), `game/proofs/Phase1.tscn` (2), `game/proofs/ProofSequence.cs` (6).
- Runtime automation: `game/foundation/FoundationRoot.cs:44`, `RootObservation.cs:19,20,60,73`, `automation/FoundationAutomation.cs` (16), `automation/FoundationDiagnostics.cs` (12), `automation/FoundationDrawObserver.cs:102,201,415`, `automation/FoundationNativeRegression.cs:27`, `automation/FoundationObservationScope.cs:24-26`, `session/FoundationCoordinator.cs:175,177`, `session/FoundationFixtureEntry.cs:16-19`.
- `game/inspection/data/DataTextSupport.cs:58` (`phase4-fixture-catalog`), `game/export_presets.cfg:2` (preset), `game/docs/README.md:5` (`../proofs/Phase1.cs`, hash-bound guide page).
- Content data: `game/content/packs/delivery.json:286` (embedded copy of `game/docs/README.md`, regenerated), `:334` (`"preset": "Phase4 Windows inspection"`, hand edit). `game/content/ui/legacy-stash-targets.json:6` "remains Phase12." is prose inside hash-bound content: **keep** (c).

**Scenario drivers — 12 files + 1, ~440 lines**: all 13 files in `src/godot-game/tests/scenarios/` (file renames; `phase07-inspection.cjs` has 2 lines, `phase07-drivers.test.cjs` 102, `phase06-drivers.test.cjs` 43, `phase07-headless.cjs` 42, `phase07-solo.cjs` 31, `phase06-headless.cjs` 19, `phase06-packaged.cjs` 15, `phase07-headless-lan.cjs` 14, `phase07-lan.cjs` 14, `phase06-solo.cjs` 9, `phase06-lan.cjs` 4, `phase06-rendered.cjs` 3, `phase06-inspection.cjs` 0 own lines but referenced by name).

**Shared game tests — 7 files, ~385 lines**: `tools/game-tests/catalog.json` (255), `catalog.test.cjs` (99), `catalog.cjs` (16), `runner.test.cjs:266,268`, `basic.cjs:12,156`, `edge-check.cjs:60`, `suites.cjs:100`, `basic.test.cjs` (only if D1=b).

**Verification tools — 4 files**: `tools/verification/check.cjs:12,13,142,311`, `bootstrap.cjs:87,346,347,350,352`, `linux-vm/start-vm.cjs:27,29,46,54,58`, `tools/repository-layout.test.cjs:10` (project list; line 58-62 legacy guard stays).

**Solo/LAN tools — 11 files**: `gameplay-checks/check.cjs:46,49,122,149`, `gameplay-checks/evidence.cjs:100`, `gameplay-checks/rendered.cjs:119-121`, `gameplay-checks/required-cases.json:10`, `lan-checks/check.cjs:51,54,55,59`, `lan-checks/network.cjs:101,102,122,123`, `lan-checks/required-cases.json` (12 test FQNs + 8 `phase11Variant`), `lan-checks/catalog.cjs:26-29` (`phase11Variant`; lines 18-20 keys stay), `lan-checks/scenarios.cjs:132`, `lan-checks/selection.test.cjs:13`, `lan-checks/reviewed-source.targets:4,6,8`.

**Asset pipeline — 26 files, ~83 lines**: `scenarios.cjs` (35: `KZ_PHASE4_*`, `KZ_PHASE5_INPUT_*`, `PHASE5_PHYSICAL_INPUT`, `Phase4Capture`, `phase2` variable, dead `family`, `phase4-fixture-catalog`), `check.cjs:407,408,416`, `phase5-hub.cjs` (file rename), `export.cjs:566,567,583`, `python.cjs:14,17`, `python.json:3`, `prerequisites.test.cjs:29`, `required-cases.json:3`, `reviewed-source.targets:4,6,8`, `case-support.cjs:31`, `evidence.cjs:482`, and in `cases/`: `census.cjs:603,605,615,624,643`, `runner.cjs:257`, `export-profile.cjs:12,21,71,114,323,324`, `text-data.cjs:318,350,357`, `hub.cjs:6,7`, `animation.cjs:529`, `audio.cjs:1098`, `data-camp.cjs:145`, `main-buildings.cjs:115,117`, `ui-camp.cjs:8,20`, `ui-inventory.cjs:11,123`, `ui-kit.cjs:291,373`, `ui-session.cjs:12`, `world.cjs:834`, `bodies-a.cjs:256`, `bow-work.cjs:251`. Production records: `production/assets/export-profile.json:8` (+ `sourceContract.presetBeforeFeatureSha256`), `production/assets/export-toolchain.json:6`.

**Workspace paths — 2 files**: `tools/workspace-paths.cjs:122` and `workspace-paths.test.cjs:97-99` (`PHASE1_PACKAGE_CACHE` only; the rest of these files is (b)).

**Docs — ~20 files**: `docs/architecture/README.md:7`, `docs/architecture/decisions/0001-enforcement.md:70`, `0002-boundaries.md:11` ("Phase1.Tests projects"), `0003-state-and-engine.md:11`, `docs/architecture/repository-layout.md:56` (statement that case identities are preserved), `docs/code/review.md:9`, `docs/content/windows-inspection.md:26` (preset, hash-bound guide), `docs/workflow/setup.md:17,36`, `docs/workflow/shared-game-tests.md:31 (only if D1=b),33`, `src/godot-game/tools/README.md:45` ("Existing protocol and case names keep their identities"), `.planning/REQUIREMENTS.md:79 (TEST-09),360`, `.planning/ROADMAP.md:656,658` (+ backlog edits), `.planning/PROJECT.md:79`, `.planning/STATE.md:413`.

## Mapping Tables (old -> new)

All new names were checked for collisions against the 1,018 type names in the solution, existing `KZ_*` variables (`KZ_DOTNET`, `KZ_GODOT`, `KZ_PERMISSION_CLASS`, `KZ_PERMISSION_TRAIT`, `KZ_RACE_INSTALL`, `KZ_RACE_NODE`, `KZ_REAL_GIT`, `KZ_RUN_WORLD_PROOF`, `KZ_SHARED_LOCAL`, `KZ_TEST_ASSEMBLY`, `KZ_XUNIT_COMMON`), existing tags/groups and file names `[OBSERVED: git grep]`. No collision was found. No code enumerates environment variables by a `KZ_` or `PHASE` prefix except `RestoreMutationProof.cs:69` (handled in M2).

### M1. Test project

| Old | New | Cross-references |
|-----|-----|------------------|
| `tests/verification/KingdomZombies.Phase1.Tests.csproj` | `tests/verification/KingdomZombies.Verification.Tests.csproj` (folder already purpose-named) | `KingdomZombies.slnx:6`; `ConfigurationTests.cs:367,392`; `DocumentationProjects.cs:26`; `BuildFixture.cs:59`; `export-profile.cjs:21`; `catalog.cjs:72`; `verification/check.cjs:12`; `repository-layout.test.cjs:10`; `tests/verification/docs/README.md:5,12`; `docs/architecture/README.md:7`; `docs/architecture/decisions/0001-enforcement.md:70` |
| assembly `KingdomZombies.Phase1.Tests.dll` | `KingdomZombies.Verification.Tests.dll` | `basic.cjs:12`; `verification/check.cjs:13`; `gameplay-checks/check.cjs:49,149`; `lan-checks/check.cjs:51,59`; `RestoreMutationProof.cs:75`; asset cases `animation.cjs:529`, `audio.cjs:1098`, `census.cjs:615`, `data-camp.cjs:145`, `hub.cjs:6`, `main-buildings.cjs:117`, `ui-camp.cjs:20`, `ui-inventory.cjs:123`, `ui-kit.cjs:373`, `ui-session.cjs:12`, `world.cjs:834` |
| namespace `KingdomZombies.Phase1.Tests` (+ `.Analyzers`, `.Models`, `.Verification`) | `KingdomZombies.Verification.Tests` (+ same suffixes) | all `tests/verification/**/*.cs`; string literals listed above; `lan-checks/required-cases.json` 12 `"test"` FQNs; `census.cjs:624` (`namespace='KingdomZombies.Phase1.Tests'`); `cases/runner.cjs:257`; `evidence.cjs:482` |
| `InternalsVisibleTo Include="KingdomZombies.Phase1.Tests"` | `"KingdomZombies.Verification.Tests"` | `core/KingdomZombies.Core.csproj:15` (the only friend assembly) |
| xUnit seed `KingdomZombies.Phase1.Tests/net10.0/xunit.v3.core.mtp-v2/4.0.2` and conditions on `MSBuildProjectName`/`RootNamespace` | `KingdomZombies.Verification.Tests/net10.0/xunit.v3.core.mtp-v2/4.0.2`, same conditions with new name | `build/Directory.Xunit.targets:5,9,13,17,63` — the seed literal appears twice (lines 5 and 13) and must stay identical, or the build fails with `KZXUNIT002` |

Verified basis: `Directory.Xunit.targets` lines 5, 13 and 17 read `<KzXunitLogicalSeed>KingdomZombies.Phase1.Tests/net10.0/xunit.v3.core.mtp-v2/4.0.2</KzXunitLogicalSeed>`, `Condition="'$(KzXunitPolicy)' != 'logical-project-seed-v1' Or '$(KzXunitLogicalSeed)' != 'KingdomZombies.Phase1.Tests/net10.0/xunit.v3.core.mtp-v2/4.0.2'"` and `Condition="'$(MSBuildProjectName)' != 'KingdomZombies.Phase1.Tests' Or '$(RootNamespace)' != 'KingdomZombies.Phase1.Tests'"` `[VERIFIED: src/godot-game/build/Directory.Xunit.targets:5-17]`. The csproj sets no `RootNamespace`, so it defaults to the new project name `[OBSERVED: cat csproj]`; `.editorconfig:144-145` enforces `dotnet_style_namespace_match_folder = true` / `IDE0130` as error, so every namespace must switch together `[OBSERVED: grep]`. `KingdomZombies.slnx:6` is `<Project Path="tests/verification/KingdomZombies.Phase1.Tests.csproj" />` `[VERIFIED: src/godot-game/KingdomZombies.slnx:6]`. `tests/verification/packages.lock.json` contains no project-name string `[OBSERVED: grep -c phase = 0]`.

### M2. Native proof scene, proof env vars, proof markers

| Old | New | Producer / consumer |
|-----|-----|---------------------|
| `game/proofs/Phase1.cs`, class `Phase1`, ctor `Phase1()` | `game/proofs/ProofScene.cs`, class `ProofScene` | Godot needs file = class name |
| `game/proofs/Phase1.tscn`, `[ext_resource ... path="res://proofs/Phase1.cs"]`, `[node name="Phase1" ...]` | `ProofScene.tscn`, `res://proofs/ProofScene.cs`, node `ProofScene` | scene has no `uid=`, and no `.uid` files are tracked `[VERIFIED: game/proofs/Phase1.tscn:1-6]` |
| `res://proofs/Phase1.tscn` | `res://proofs/ProofScene.tscn` | `EngineRun.cs:43`, `bootstrap.cjs:346` |
| `proofs/Phase1.cs` (hashed as `scriptSha256`) | `proofs/ProofScene.cs` | `bootstrap.cjs:352` |
| `src/godot-game/game/proofs/Phase1.cs`, `file: "Phase1.cs"` | `.../ProofScene.cs`, `"ProofScene.cs"` | `GodotGeneratedCodeTests.cs:37,44,55` |
| `PHASE1_ROOT` | `KZ_PROOF_ROOT` | set: `verification/check.cjs:142`, `gameplay-checks/check.cjs:46`, `lan-checks/check.cjs:54`, `basic.cjs:156`, `edge-check.cjs:60`, `asset-pipeline/case-support.cjs:31`, `cases/export-profile.cjs:114`, `cases/hub.cjs:7`, `cases/main-buildings.cjs:115`, `cases/ui-camp.cjs:8`, `cases/ui-inventory.cjs:11`, `cases/ui-kit.cjs:291`; read: `ProofProtocol.cs:15` |
| `PHASE1_RESULT_DIRECTORY` | `KZ_PROOF_RESULT_DIRECTORY` | set: `verification/check.cjs:311`, `gameplay-checks/check.cjs:46`, `lan-checks/check.cjs:54`, `cases/census.cjs:643`, `cases/data-camp.cjs:145`; read: `ProofProtocol.cs:22`, `EngineRun.cs:62`, `RunnerProcessFixture.cs:162,278`, `ContentInspectorTests.cs:31`, `ContentNativePermissionTests.cs:85,126,170`, `FoundationServiceSubstitutionProof.cs:32` |
| `PHASE1_NONCE` | `KZ_PROOF_NONCE` | set: `verification/check.cjs:311`, `gameplay-checks/check.cjs:46`, `lan-checks/check.cjs:55`, `bootstrap.cjs:87`, `EngineRun.cs:48`; read: `ProofProtocol.cs:33`, `Phase1.cs:14`, `ProofSequence.cs:23` |
| `PHASE1_INPUT`, `PHASE1_TOOL`, `PHASE1_PLATFORM` | `KZ_PROOF_INPUT`, `KZ_PROOF_TOOL`, `KZ_PROOF_PLATFORM` | set: the three `check.cjs` (verification:311, gameplay:46, lan:55); read: `ProofProtocol.cs:34-36` |
| `PHASE1_NODE` | `KZ_PROOF_NODE` | set: `verification/check.cjs:142`; read: `ProofProtocol.cs:58`, `RunnerProcessFixture.cs:47`, `FoundationLanRunnerTests.cs:50` |
| `PHASE1_MUTATION` | `KZ_PROOF_MUTATION` | set: `RunnerProcessFixture.cs:75`; read: `RunnerProcessFixture.cs:23,129` |
| `PHASE1_ENGINE_MODE` | `KZ_PROOF_ENGINE_MODE` | set: `EngineRun.cs:49`; read: `ProofSequence.cs:24,89` |
| prefix strip `key.StartsWith(value: "PHASE1_", ...)` | `"KZ_PROOF_"` | `RestoreMutationProof.cs:69` — strips every proof variable from the child; with the new prefix it no longer strips the NuGet override (`KZ_PACKAGE_CACHE`, M8), which is harmless `[VERIFIED: tests/verification/RestoreMutationProof.cs:67-73]` |
| stdout marker `PHASE1_ASSERT ` | `ENGINE_PROOF_ASSERT ` | `Phase1.cs:53` writes; `bootstrap.cjs:347` parses with **`line.slice(14)`** -> must become `slice('ENGINE_PROOF_ASSERT '.length)` (20) |
| `PHASE1_IDENTITY ` | `ENGINE_PROOF_IDENTITY ` | `Phase1.cs:25` writes; `bootstrap.cjs:350` **`slice(16)`** -> `slice('ENGINE_PROOF_IDENTITY '.length)` (22) |
| `PHASE1_SURFACE ` | `ENGINE_PROOF_SURFACE ` | `ProofSequence.cs:212` writes; read `EngineRun.cs:73`, `EngineEvidencePolicy.cs:33`, `EngineEvidenceTests.cs:73`, `EngineCaseTests.cs:97`; parsed with **`line[15..]`** at `EngineRun.cs:199` and `EngineEvidencePolicy.cs:61` -> new length 21 (use a named constant) |
| `PHASE1_FAILURE `, `PHASE1_EXPORT_REJECT ` | `ENGINE_PROOF_FAILURE `, `ENGINE_PROOF_EXPORT_REJECT ` | `ProofSequence.cs:43,21` write; no repo consumer found `[OBSERVED: git grep]` |

Verified basis for the offsets: `bootstrap.cjs:347` reads `filter(line => line.startsWith('PHASE1_ASSERT ')).map(line => JSON.parse(line.slice(14)))` and `:350` `filter(line => line.startsWith('PHASE1_IDENTITY ')).map(line => JSON.parse(line.slice(16)))`; `:346` passes `'--scene', 'res://proofs/Phase1.tscn'`; `:352` hashes `path.join(project, 'proofs/Phase1.cs')` `[VERIFIED: src/godot-game/tools/verification/bootstrap.cjs:346-352]`. `ProofProtocol.cs` reads `"PHASE1_ROOT"`, `"PHASE1_RESULT_DIRECTORY"`, `"PHASE1_NONCE"`, `"PHASE1_INPUT"`, `"PHASE1_TOOL"`, `"PHASE1_PLATFORM"`, `"PHASE1_NODE"` `[VERIFIED: src/godot-game/tests/verification/ProofProtocol.cs:15-58]`. `line[15..]` sites: `[OBSERVED: git grep EngineEvidencePolicy.cs:61, EngineRun.cs:199]`.

### M3. Test classes (62 files; file, class and every reference)

Rule: `Phase07Camp<X>` -> `Camp<X>`; `Phase07<X>` -> `Camp<X>`; `Phase06<X>` -> `Survivors<X>`. All 62 targets are unique and free.

| Phase 6 (20) | Phase 7 (42) |
|---|---|
| Phase06AccessTests → SurvivorsAccessTests | Phase07AttachmentTests → CampAttachmentTests |
| Phase06AppearanceTests → SurvivorsAppearanceTests | Phase07CampAudioTests → CampAudioTests |
| Phase06BowTests → SurvivorsBowTests | Phase07CampCopyTests → CampCopyTests |
| Phase06DeathTests → SurvivorsDeathTests | Phase07CampDefinitionsTests → CampDefinitionsTests |
| Phase06ExternalInteractionTests → SurvivorsExternalInteractionTests | Phase07CampFixtureTests → CampFixtureTests |
| Phase06FixtureTests → SurvivorsFixtureTests | Phase07CampInteractionTests → CampInteractionTests |
| Phase06InventoryInteractionTests → SurvivorsInventoryInteractionTests | Phase07CampSeamTests → CampSeamTests |
| Phase06InventoryTests → SurvivorsInventoryTests | Phase07CampTabTests → CampTabTests |
| Phase06LoadTests → SurvivorsLoadTests | Phase07CampWireTests → CampWireTests |
| Phase06MeleeTests → SurvivorsMeleeTests | Phase07ClearingTests → CampClearingTests |
| Phase06MovementTests → SurvivorsMovementTests | Phase07ClockTests → CampClockTests |
| Phase06NestingTests → SurvivorsNestingTests | Phase07CoherenceTests → CampCoherenceTests |
| Phase06PopulationTests → SurvivorsPopulationTests | Phase07ConvergenceTests → CampConvergenceTests |
| Phase06PublicationTests → SurvivorsPublicationTests | Phase07EquipmentTests → CampEquipmentTests |
| Phase06RecoveryTests → SurvivorsRecoveryTests | Phase07GatherTests → CampGatherTests |
| Phase06SnapshotTests → SurvivorsSnapshotTests | Phase07GuardTests → CampGuardTests |
| Phase06StashTests → SurvivorsStashTests | Phase07HaulTests → CampHaulTests |
| Phase06SuccessionTests → SurvivorsSuccessionTests | Phase07HuntTests → CampHuntTests |
| Phase06UiStateTests → SurvivorsUiStateTests | Phase07MintingTests → CampMintingTests |
| Phase06WorldTests → SurvivorsWorldTests | Phase07MovementTests → CampMovementTests |
| | Phase07OrderTests → CampOrderTests |
| | Phase07PaymentTests → CampPaymentTests |
| | Phase07PopulationTests → CampPopulationTests |
| | Phase07RebuildTests → CampRebuildTests |
| | Phase07RecruitTests → CampRecruitTests |
| | Phase07RefillTests → CampRefillTests |
| | Phase07RepairTests → CampRepairTests |
| | Phase07ReservesTests → CampReservesTests |
| | Phase07ReviewTests → CampReviewTests |
| | Phase07RoleChangeTests → CampRoleChangeTests |
| | Phase07RolesTests → CampRolesTests |
| | Phase07SafetyTests → CampSafetyTests |
| | Phase07SaleTests → CampSaleTests |
| | Phase07ScenarioFixtureTests → CampScenarioFixtureTests |
| | Phase07SerialGroup → CampSerialGroup (xUnit collection; `nameof` keeps it consistent) |
| | Phase07SitePanelTests → CampSitePanelTests |
| | Phase07StructureTests → CampStructureTests |
| | Phase07UpgradeTests → CampUpgradeTests |
| | Phase07WildlifeTests → CampWildlifeTests |
| | Phase07WorkerTests → CampWorkerTests |
| | Phase07WorldCueTests → CampWorldCueTests |

Out-of-folder references: `FoundationLanInputTests.cs:147-152`, `asset-pipeline/cases/bodies-a.cjs:256` (`'*Phase06AppearanceTests'` filter), `cases/bow-work.cjs:251` (`'*Phase06BowTests.*'`), `tests/scenarios/phase06-drivers.test.cjs:526` (comment), `game-tests/catalog.test.cjs:570,795,836` (`Phase07CampSeamTests.cs` path), `docs/workflow/shared-game-tests.md` (none besides the edge example).

Other test-side names: `Phase07ScenarioFixtureTests.cs:124,133,260` helper `Phase6(string mode)` -> `SurvivorsSession(string mode)`; `Phase07CoherenceTests.cs:502` log label `"PHASE9 zone="` -> `"COHERENCE zone="`; `Phase06PublicationTests.cs:291,343,381,642` `ProofProtocol.Record(id: "phase06.publication.*")` -> `"survivors.publication.*"` (uniform pass; no consumer reconciles these IDs).

### M4. Edge-test methods (depends on D1)

D1 = keep (recommended): protect `\bPhase0[67]_E[0-9]{3}` from every replacement pass. 132 `Phase06_E###` and 161 `Phase07_E###` methods stay; `edge-check.cjs`, `basic.test.cjs:23-33`, `shared-game-tests.md:31` stay.

D1 = rename: `Phase06_E` -> `Survivors_E`, `Phase07_E` -> `Camp_E`; change `edge-check.cjs:34` to `new RegExp('^' + PREFIX[phase] + '_(E[0-9]{3,})_...')` with `PREFIX = {'06': 'Survivors', '07': 'Camp'}` and a failure for an unmapped phase; update `basic.test.cjs:23-33` and the `shared-game-tests.md:31` rule. Verified basis: `edge-check.cjs:34` `const match = new RegExp('^Phase' + phase + '_(E[0-9]{3,})_[A-Za-z0-9_]+$').exec(methodName ?? '');` and `:51-54` read `.planning/phases/<phase>-*/<phase>-SPEC.md` `[VERIFIED: src/godot-game/tools/game-tests/edge-check.cjs:29-62]`.

### M5. Game automation environment variables (C# reads, Node/GDScript sets)

| Old | New | Set by | Read by |
|-----|-----|--------|---------|
| `PHASE2_NONCE` | `KZ_SOLO_NONCE` | `gameplay-checks/rendered.cjs:119` | `RootObservation.cs:19,73`, `FoundationCoordinator.cs:177`, `FoundationDiagnostics.cs:280` |
| `PHASE2_OUTPUT` | `KZ_SOLO_OUTPUT` | `gameplay-checks/rendered.cjs:119` | `RootObservation.cs:20,60`, `FoundationDiagnostics.cs:288` |
| `PHASE2_FAIL_ENTRY_ONCE` | `KZ_SOLO_FAIL_ENTRY_ONCE` | `gameplay-checks/rendered.cjs:121` | `FoundationCoordinator.cs:175` |
| `PHASE3_NONCE` | `KZ_LAN_NONCE` | `lan-checks/network.cjs:101`, `phase06-packaged.cjs:331` (+ GDScript `OS.get_environment("PHASE3_NONCE")` at `:177`) | `FoundationAutomation.cs:25,70`, `FoundationDiagnostics.cs:52,71,281`, `FoundationObservationScope.cs:25`, `FoundationFixtureEntry.cs:16` |
| `PHASE3_OUTPUT` | `KZ_LAN_OUTPUT` | `network.cjs:101`, `phase06-packaged.cjs:331` (+ GDScript `:176`) | `FoundationObservationScope.cs:24` |
| `PHASE3_RUN_ROOT` | `KZ_LAN_RUN_ROOT` | `network.cjs:101`, `phase06-packaged.cjs:331` | `FoundationObservationScope.cs:26` |
| `PHASE3_ROLE` | `KZ_LAN_ROLE` (creator example) | `network.cjs:102`, `phase06-packaged.cjs:331` | `FoundationAutomation.cs:36`, `FoundationDiagnostics.cs:53`, `FoundationDrawObserver.cs:415`, `FoundationFixtureEntry.cs:18` |
| `PHASE3_PORT` | `KZ_LAN_PORT` | `network.cjs:101-102` | `FoundationAutomation.cs:18` |
| `PHASE3_INPUT_DRIVER` | `KZ_LAN_INPUT_DRIVER` | `network.cjs:102`, `phase06-packaged.cjs:332` | `FoundationDiagnostics.cs:85`, `FoundationFixtureEntry.cs:19` |
| `PHASE3_PROFILE_ROOT` | `KZ_PROFILE_ROOT` (also set by the solo tool, so not `KZ_LAN_`) | `network.cjs:102`, `gameplay-checks/rendered.cjs:120` | `FoundationRoot.cs:44`, `FoundationNativeRegression.cs:27` |
| `KZ_PHASE4_ATTEST_ID` | `KZ_ATTEST_ID` | `asset-pipeline/scenarios.cjs:297`, `phase06-packaged.cjs:333` | `FoundationDiagnostics.cs:279` |
| `KZ_PHASE06_OWNED` | `KZ_FIXTURE_OWNER` | `phase06-headless.cjs:57`, `phase06-packaged.cjs:333` | `FoundationAutomation.cs:26` |
| `KZ_PHASE06_PACKAGE_VARIANT` | `KZ_PACKAGE_VARIANT` | `phase06-packaged.cjs:333` | GDScript in `phase06-packaged.cjs:155` |
| exception message `PHASE4_RUNTIME_OBSERVATION_OWNER` | `RUNTIME_OBSERVATION_OWNER` | — | `FoundationDiagnostics.cs:296` (no test asserts the text `[OBSERVED: git grep]`) |
| observation folder `phase4-runtime` | `assembly-observation` (avoid `runtime-observation`, already a file name at `asset-pipeline/check.cjs:387`) | `FoundationDiagnostics.cs:291` | `phase06-packaged.cjs:325,354,500,502` |

Note on `KZ_LAN_*`: the `PHASE3_*` family is also used by the solo fixture role (`FoundationFixtureEntry.cs:18` tests `is "solo"`) and by the packaged probe. `KZ_LAN_` follows the creator's example; if the creator prefers, `KZ_OBSERVE_*` is the neutral alternative. `FoundationDiagnostics.cs:280-281` reads `PHASE2_NONCE ?? PHASE3_NONCE`, so the two families must stay distinct names `[VERIFIED: src/godot-game/game/foundation/automation/FoundationDiagnostics.cs:279-296]`.

### M6. Automation protocol names (game C# <-> drivers) — uniform pass

| Old | New | Where |
|-----|-----|-------|
| observation JSON field `phase06` (`phase06 = ReadPhase06(...)`) | `survivors` | `FoundationDiagnostics.cs:114`; `FoundationDrawObserver.cs:102,201` (`TryGetProperty(propertyName: "phase06")`); drivers `row.phase06...`, `input.phase06...` (~150 sites) |
| `ReadPhase06`, `DeliverPhase06`, `SubmitPhase06` | `ReadSurvivors`, `DeliverSurvivors`, `SubmitSurvivors` | `FoundationDiagnostics.cs:134`, `FoundationAutomation.cs:157,188,205,212` |
| request actions `phase06-action`, `phase06-workspace`, `phase06-focused` | `survivors-action`, `survivors-workspace`, `survivors-focused` | `FoundationAutomation.cs:62-63,117,191,202,214`; drivers `phase06-headless.cjs:209,255,340,546,617`, `phase07-headless.cjs:272,275,1125,1133`; comments `lan-checks/network.cjs:122-123` |
| temp dir prefixes `kz-phase06-drivers-`, `kz-phase07-drivers-`, `kz-phase07-focus-` | `kz-survivors-drivers-`, `kz-camp-drivers-`, `kz-camp-focus-` | `phase06-drivers.test.cjs:36`, `phase07-drivers.test.cjs:43,2650` |

The nested key `Views.camp` already exists inside the `phase06` object; after the rename it reads `row.survivors.Views.camp` — no sibling collision `[OBSERVED: git grep]`.

### M7. Scenario drivers (13 files)

`phase06-drivers.test.cjs` → `survivors-drivers.test.cjs`; `phase06-headless.cjs` → `survivors-headless.cjs`; `phase06-inspection.cjs` → `survivors-inspection.cjs`; `phase06-lan.cjs` → `survivors-lan.cjs`; `phase06-packaged.cjs` → `survivors-packaged.cjs`; `phase06-rendered.cjs` → `survivors-rendered.cjs`; `phase06-solo.cjs` → `survivors-solo.cjs`; `phase07-drivers.test.cjs` → `camp-drivers.test.cjs`; `phase07-headless-lan.cjs` → `camp-headless-lan.cjs`; `phase07-headless.cjs` → `camp-headless.cjs`; `phase07-inspection.cjs` → `camp-inspection.cjs`; `phase07-lan.cjs` → `camp-lan.cjs`; `phase07-solo.cjs` → `camp-solo.cjs`.

References: `catalog.json` `driver` fields (48 scenario rows), `catalog.cjs:296,298,303` (`handoffActivations`), `catalog.json` impact `inspection` list (`phase5-hub.cjs`, see M9), `runner.test.cjs:266,268`, `catalog.test.cjs:299,328,387,500,501`, intra-driver `require('./phase0x-*.cjs')`, ROADMAP 999.3 (D3).

### M8. Shared catalog: groups, run groups, case IDs, tags, impact keys

Uniform rule `phase06.` → `survivors.`, `phase07.` → `camp.`; plus explicit `phase11.certification` → `nightly.certification`, tag `phase4-handoff` → `asset-handoff`.

| Old | New |
|-----|-----|
| groups `phase06.headless`, `phase06.solo`, `phase06.lan`, `phase06.packaged`, `phase06.inspection` | `survivors.headless`, `survivors.solo`, `survivors.lan`, `survivors.packaged`, `survivors.inspection` |
| groups `phase07.headless`, `phase07.solo`, `phase07.lan`, `phase07.inspection` | `camp.headless`, `camp.solo`, `camp.lan`, `camp.inspection` |
| group/runGroup `phase11.certification` | `nightly.certification` |
| run groups `phase06.lan.four-player`, `phase07.headless.lan`, `phase07.lan.four-player` and every per-case run group | `survivors.lan.four-player`, `camp.headless.lan`, `camp.lan.four-player`, ... |
| 19 `phase06.*` case IDs (`phase06.solo.world|movement|inventory|stash|combat|life`, `phase06.lan.population|conflicts|succession` and their `.four-player` forms, `phase06.headless.world|start|inventory|combat|lifecycle|lan-privacy`, `phase06.packaged`) | `survivors.*` with the same suffixes |
| 29 `phase07.*` case IDs (`phase07.headless.clock|sales|roles|gathering|hunting|safety|hauling|walls|repairs|main-tiers|guards|clearing`, `phase07.headless.lan.races|orders|spectator`, `phase07.solo.window|people|sales|sites|repairs|main|night|danger`, `phase07.lan.purchase|sales|sites` and their `.four-player` forms) | `camp.*` with the same suffixes |
| tags `phase06`, `phase07` | `survivors`, `camp` |
| `impact` keys `phase06`, `phase07` | `survivors`, `camp` |
| tag `phase4-handoff` | `asset-handoff` (`catalog.cjs:299`, `catalog.test.cjs`) |
| row field `phase11Variant` (lan-checks) | `fourPlayerVariant` (`lan-checks/required-cases.json` 8 rows, `lan-checks/catalog.cjs:26-29`, `lan-checks/scenarios.cjs:132`, `game-tests/catalog.cjs:240-284`, `catalog.test.cjs`) |
| `catalog.cjs` consts `phase2Scenarios`, `phase3Scenarios`, `phase4Scenarios` | `soloScenarios`, `lanScenarios`, `assetScenarios` (values stay the historical paths) |
| `catalog.cjs:339-347` local `phase11` | `nightly` |
| node test names `Phase06Rendered_*`, `Phase07Catalog_*`, `Phase07Drivers_*`, `HandoffActivation_Owner7_RunsSixExactHubRowsInPhase07Inspection` | uniform: `SurvivorsRendered_*`, `CampCatalog_*`, `CampDrivers_*`, `...InCampInspection` |
| `RenderedLan_DevelopmentPc_RunsHostAndOneGuestAndLeavesFourPlayerFormsToPhase11` (`catalog.test.cjs:85`), `Phase07Catalog_ReleaseRows_StayPlannedForPhase10` (`:608`), `LanRoles_DevelopmentPcAndPhase11Variants_...` (`phase06-drivers.test.cjs:1043`), `Select_DeferredAdmissionAndTimingBeforePhase11_...` (`lan-checks/selection.test.cjs:13`) | `...ToNightly`, `CampCatalog_ReleaseRows_StayPlannedForRelease`, `LanRoles_DevelopmentPcAndFourPlayerVariants_...`, `Select_DeferredAdmissionAndTimingBeforeNightly_...` |

Verified basis: `catalog.json:3` `"groups": ["basic.pr", "phase06.headless", "phase06.solo", "phase06.lan", "phase06.packaged", "phase11.certification", "release.environments", "phase07.headless", "phase07.solo", "phase07.lan"]` and `:4` `"runGroups": [..., "phase06.lan.four-player", ..., "phase07.headless.lan", ..., "phase07.lan.four-player"]` `[VERIFIED: src/godot-game/tools/game-tests/catalog.json:3-4]`. Full composed list (325 cases, of which 57 phase-numbered IDs and 61 phase-numbered run groups) `[OBSERVED: node check.cjs --list, read-only]`.

Keep in the catalog (d): `owner`, `acceptancePhase`, `phaseEnd`, `deferredTo`, `procedure` paths under `.planning/phases/...` (including `05-PHASE1-HANDOFF.md`), the `docs/workflow/local-testing.md#phase-11-nightly-full-regression-testing` anchor (a roadmap heading), `--phase-end --phase N`, `catalog.test.cjs:324-326` local `phase7` (the phase-end selection for roadmap phase 7).

### M9. Asset pipeline and export

| Old | New | Notes |
|-----|-----|-------|
| preset `Phase4 Windows inspection` | `Windows inspection` | `game/export_presets.cfg:2`; `production/assets/export-profile.json:8`; `production/assets/export-toolchain.json:6` (`pin.preset` passed to `--export-release`/`--export-debug` at `export.cjs:546,571`); `game/content/packs/delivery.json:334`; `cases/export-profile.cjs:71,323,324`; `docs/content/windows-inspection.md:26` (guide, regenerated into `delivery.json:279`) |
| `presetBeforeFeatureSha256: '7fe9294d...'` | recompute | `cases/export-profile.cjs:12` and `export-profile.json` `sourceContract.presetBeforeFeatureSha256` (line 13). Rule (`export-profile.cjs:89-90`): sha256 of `export_presets.cfg` text with `custom_features="asset_inspection"` replaced by `custom_features=""` |
| support catalog id `phase4-fixture-catalog` | `asset-fixture-catalog` | `asset-pipeline/required-cases.json:3`; `scenarios.cjs:45`; `cases/text-data.cjs:318,350,357` (JS, embedded C# and GDScript); `game/inspection/data/DataTextSupport.cs:58`. Changes the bytes of the hash-bound `required-cases.json` → asset-bindings cascade |
| `phase5-hub.cjs`, CLI flag `--phase5-hub-smoke` | `hub-smoke.cjs`, `--hub-smoke` (matches case id `rendered.hub-smoke`) | `asset-pipeline/check.cjs:407,408,416`; `game-tests/suites.cjs:100`; `catalog.json` impact `inspection` list; `phase07-drivers.test.cjs:2895` (comment) |
| PowerShell type `Phase4Capture` | `KzWindowCapture` | `scenarios.cjs:466-491` (10 uses in one script string) |
| `KZ_PHASE4_PID`, `KZ_PHASE4_WINDOW`, `KZ_PHASE4_PNG`, `KZ_PHASE4_DRAW_TOKEN` | `KZ_CAPTURE_PID`, `KZ_CAPTURE_WINDOW`, `KZ_CAPTURE_PNG`, `KZ_CAPTURE_DRAW_TOKEN` | all inside `scenarios.cjs` (set at 720, 794-795, 827; read in the PowerShell strings 478-497, 719, 826) |
| const `PHASE5_PHYSICAL_INPUT`; `KZ_PHASE5_INPUT_ACTION|KEY|PID|SCRIPT|X|Y` | `PHYSICAL_INPUT`; `KZ_INPUT_ACTION|KEY|PID|SCRIPT|X|Y` | `scenarios.cjs:503-596`; `phase07-drivers.test.cjs:3628-3633` slices the source between `'const PHASE5_PHYSICAL_INPUT'` and `'function desktopCommand'` and regex-matches the env names — update both strings and regexes |
| `KZ_PHASE4_PYTHON` | `KZ_PYTHON` | `python.cjs:14,17`; `python.json:3` (purpose text); `prerequisites.test.cjs:29`; `docs/workflow/setup.md:17` |
| MSBuild `_Phase4ReviewedSourceRoot`, `PinPhase4ReviewedSourceRoot` | `_AssetReviewedSourceRoot`, `PinAssetReviewedSourceRoot` | `asset-pipeline/reviewed-source.targets:4,6,8` |
| `_Phase3ReviewedSourceRoot`, `PinPhase3ReviewedSourceRoot` | `_LanReviewedSourceRoot`, `PinLanReviewedSourceRoot` | `lan-checks/reviewed-source.targets:4,6,8` (kept distinct from the asset copy) |
| temp autoload `phase06-portable-probe.gd` | `portable-probe.gd` | `export.cjs:566,567,583` |
| stdout markers `PHASE06_GAMEPLAY_RESOURCES `, `PHASE06_PROBE_FAILED ` | `PACKAGED_GAMEPLAY_RESOURCES `, `PACKAGED_PROBE_FAILED ` | GDScript and parser in `phase06-packaged.cjs:54,133,410,412` (parser uses `.length`, safe) |
| variable `phase1` (= `require('../../verification/check.cjs')`) | `verification` | `cases/census.cjs:603,605` |
| variable `phase2` (= `require('../gameplay-checks/rendered.cjs')`) | `soloRendered` | `scenarios.cjs:551,582,831` |
| dead field `family: id.startsWith('phase2/')?'phase2':id.startsWith('phase3/')?'phase3':null` | delete the property | `scenarios.cjs:303`; no reader of `.family` for these rows exists and no case id starts with `phase2/`/`phase3/` `[VERIFIED: src/godot-game/tools/asset-pipeline/scenarios.cjs:301-304]` — this is the last trace of the "phase2/phase3 case families" in 999.1 |

### M10. Solo/LAN/VM/workspace leftovers

| Old | New | Where |
|-----|-----|-------|
| report policy value `creator-authorized-temporary-pre-phase5` | `development-os-local-testing` | `gameplay-checks/check.cjs:122`, `gameplay-checks/evidence.cjs:100` (written only, never compared) |
| JSON key `deferredToPhase5` | `deferred` | `gameplay-checks/required-cases.json:10` (no reader `[OBSERVED: git grep]`) |
| VM user `phase1` | `proof` | `linux-vm/start-vm.cjs:46` |
| serial marker `PHASE1_LOCAL_LINUX_READY` | `KZ_LOCAL_LINUX_READY` (or `LOCAL_LINUX_READY`) | `start-vm.cjs:54` (no reader) |
| `instance-id: kingdomzombies-phase1-20261113` | `instance-id: kingdomzombies-proof-20261221` | `start-vm.cjs:58` — change together with the user (see Risky spots) |
| `PHASE1_VM_ACCELERATOR`, `PHASE1_VM_CPU` | `KZ_VM_ACCELERATOR`, `KZ_VM_CPU` | `start-vm.cjs:27,29` (no doc mentions them) |
| `PHASE1_PACKAGE_CACHE` | `KZ_PACKAGE_CACHE` | `workspace-paths.cjs:122`, `workspace-paths.test.cjs:97-99` |

Verified basis: `start-vm.cjs` `process.env.PHASE1_VM_ACCELERATOR || 'whpx'`, `process.env.PHASE1_VM_CPU || 'max'`, `- name: phase1`, `'echo PHASE1_LOCAL_LINUX_READY; uname -a'`, `'instance-id: kingdomzombies-phase1-20261113\nlocal-hostname: kingdomzombies-proof\n'` `[VERIFIED: src/godot-game/tools/verification/linux-vm/start-vm.cjs:27-58]`. `"deferredToPhase5": ["other-supported-os", "1920x1080", "dependency-aware-reuse-certification"]` `[VERIFIED: src/godot-game/tools/gameplay-checks/required-cases.json:10-14]`.

### M11. Current docs

| File:line | Change |
|-----------|--------|
| `docs/architecture/README.md:7` | test csproj link → new name |
| `docs/architecture/decisions/0001-enforcement.md:70` | test csproj link |
| `docs/architecture/decisions/0002-boundaries.md:11` | "Phase1.Tests projects" → "Verification.Tests projects" |
| `docs/architecture/decisions/0003-state-and-engine.md:11` | `game/proofs/Phase1.cs` link → `ProofScene.cs` |
| `docs/code/review.md:9` | `game/proofs/Phase1.cs` link |
| `docs/content/windows-inspection.md:26` | preset name (hash-bound guide page → cascade) |
| `docs/workflow/setup.md:17,36` | `KZ_PHASE4_PYTHON`, `phase06.packaged` |
| `docs/workflow/shared-game-tests.md:33` (`:31` only if D1=b) | `phase06.inspection` → `survivors.inspection` |
| `src/godot-game/game/docs/README.md:5` | `../proofs/Phase1.cs` (hash-bound guide page → cascade) |
| `src/godot-game/tests/verification/docs/README.md:5,12` | project link + project-policy JSON path |
| `src/godot-game/tools/README.md:45` | replace "Existing protocol and case names keep their identities so old evidence stays traceable." with a sentence that quick task 261221-lnw renamed them and that the map in `repository-layout.md` resolves old names |
| `docs/architecture/repository-layout.md:56` | "rebind source paths while preserving case identities" → note the 2026-12-21 identity rename; **add** a "Renamed identifiers" table (old → new: project, proof scene, env-var families, groups/case-ID prefixes, drivers, preset) after the historical path table |
| `.planning/REQUIREMENTS.md:360`, `.planning/ROADMAP.md:656,658` | case/group IDs → new IDs (D4) |
| `docs/workflow/platform-proof.md:156` (`PHASE1_IGNORE_DOWNLOADS=1 ...`), `/home/phase1/...` lines | **keep**: historical record of a past command and past VM paths (c) |

## Keep Lists

**(b) Legacy `.phaseN/` handling — do not touch:** `tools/workspace-migrate.cjs` (16 lines), `workspace-migrate.test.cjs` (76), `workspace-cleanup.cjs` (2), `workspace-cleanup.test.cjs` (56), `workspace-paths.cjs` (23, `LEGACY_MAP`, except line 122 `PHASE1_PACKAGE_CACHE`); `.gitignore:7-8` (`/.phase[0-9]*/`); `DocumentationValidator.cs:109` and `RepositoryFiles.cs:30` (`.phase1` exclusions); `asset-pipeline/export.cjs:363,369` (exclusion regexes); `production/assets/export-toolchain.json:8,11` (`.phase1/cache/phase4-exports/...` recorded pin paths); `production/assets/tracer-source.json:389` (recorded recipe text); `tools/repository-layout.test.cjs:58-62` (asserts the old `tools/phaseN` folders are gone); docs `repository-layout.md:58-92`, `cleanup.md` (4), `setup.md:157,161`, `engine-defects.md:68`, `tools/README.md:47`.

**(b') Asset logical identities — do not touch:** `tools/phase4/...` and `production/phase4/...` in `layout.cjs:8-11`, `AssetPipelinePaths.cs:66-83`, `core/content/CompletedIndexReader.cs:131,134`, `PackLinkCheck.cs:73,79,111`, `PackRowCheck.cs:157,159`, `content.cjs:8,128,129,281`, `export.cjs:10,21-27`, `evidence.cjs:142`, every `cases/*.cjs` input list, `game/content/pack-index.json`, `packs/delivery.json:29,103,128,296`, `packs/ui-identity.json:72,79`, `packs/effects-portals.json`, `packs/guards.json`, `export-profile.json:73`, docs `content/production.md:23,33`, `content/fields.md:8006,8011`, `repository-layout.md:73-74,96`. Basis: `layout.cjs:2-6` "Phase 4 content and pack records keep their original repository paths as stable logical identities: `tools/phase4/...`, `production/phase4/...` ... Resource IDs, archive members and pinned recipe bytes therefore never change with the layout." `[VERIFIED: src/godot-game/tools/asset-pipeline/layout.cjs:2-11]`. Renaming them is a content-data migration with re-hashing of packs, not an identifier rename.

**(d) Roadmap/history references — do not touch:** `lan-checks/catalog.cjs:3,18-21` (`selection.selected.phase3`, `selection.selected.phase2`, `selection.omitted.*`, `03-SCENARIOS.md`) — keys of the historical `.planning/phases/03-four-player-lan-foundation/03-SELECTION.json` `[VERIFIED: src/godot-game/tools/lan-checks/catalog.cjs:3-22]`; `asset-pipeline/handoff.json` keys `"4"`, `"6"`, `"7"` (owners); `RunnerContractTests.cs:383` `['--phase','1']` (proves an unknown option is rejected); `.planning/debug/phase04-*.md`, `phase07-*.md` (history root, `rebind-gates.cjs:17` `HISTORY_ROOTS`); `docs/workflow/engine-defects.md:66` link to one of them; `.local/temp/phase0x-review/...` evidence paths in ROADMAP 999.3/999.4 and STATE; STATE.md decision log; `.planning/WINDOWS.md`; `.planning/research/**`; `game/content/ui/legacy-stash-targets.json:6` and `docs/content/fields.md:8646` ("remains Phase12." prose inside hash-bound content).

## Registers and Guards (how each rebinds)

| Guard / register | Pins | Rebind |
|------------------|------|--------|
| `build/Directory.Xunit.targets` `KZXUNIT002`/`KZXUNIT005` | seed literal ×2, project name, root namespace | edit all five lines together (M1) |
| `ConfigurationTests.cs:367,392`, `DocumentationProjects.cs:26`, `repository-layout.test.cjs:8-14`, `tests/verification/docs/README.md:12` | project path list / project-policy JSON | new csproj path |
| `game-tests/catalog.cjs` validation (`CATALOG_GROUP`, `CATALOG_OWNER`, driver existence, `CATALOG_SCENARIO_DRIVER`) | group names, driver paths | consistent rename of `catalog.json` + `catalog.cjs` + driver files |
| `catalog.test.cjs` (99 lines) | case IDs, group names, tags, driver paths, `phase07Procedure` historical path (stays) | uniform pass; keep `.planning/phases/07-.../07-SCENARIOS.md` path |
| Scenario drivers (`cases` keyed by ID, `budgetMs(ids)`) + `*-drivers.test.cjs` | IDs, field names, env names, source slices | uniform pass + M5/M9 explicit names |
| 261217-sjc case-set guards: `verification/check.cjs:23` `FLOORS = { rules: 365, engine: 13, runner: 32, pins: 25, docs: 40, state: 44, [CONTROL]: 4 }`, catalog group checks | group sizes by `Group` trait | **no change**: no `Group`/`Case` trait name or count changes `[VERIFIED: src/godot-game/tools/verification/check.cjs:23]` |
| `basic.cjs` membership (`verifyMembership`) | derived from discovery at run time | no change |
| `lan-checks/catalog.cjs` `validate` | lan IDs == `03-SELECTION.json` `selected.phase3`; gameplay IDs == `selected.phase2`; each lan ID appears in `03-SCENARIOS.md` | **no change**: no LAN/solo case ID carries a phase number; the history file stays as is |
| `rebind-gates.cjs lists` | per-runner case **count** equals base | unchanged counts (gameplay 15, lan 31, asset 54) |
| `asset-pipeline/required-cases.json` hash in `pack-index.json` (`"path": "tools/phase4/required-cases.json"`, `"bytes": 582589`, `"sha256": "068beb10..."`) and `delivery.json` `fixtureCatalog` (sha256 + gzip/base64 copy) | bytes of the register | commit edits, then `node src/godot-game/tools/verification/asset-bindings.cjs --write`, commit the cascade alone |
| Guide pages `docs/content/windows-inspection.md`, `src/godot-game/docs/README.md` (= `game/docs/README.md`) embedded in `delivery.json.guides` | bytes + text | same `--write` |
| `export-profile.json`, `export-toolchain.json`, `delivery.json` themselves in `pack-index.json` | bytes | same `--write` (it re-normalizes the whole index from current bytes) |
| `export-profile.cjs` `CONTRACT.presetBeforeFeatureSha256` + `export-profile.json sourceContract.presetBeforeFeatureSha256` | sha256 of the preset file before the feature | recompute (command below) **before** the commit that precedes `--write` |
| `edge-check.cjs` | method prefix + `.planning/phases/NN-*/NN-SPEC.md` | none if D1=keep |
| `RestoreMutationProof.cs:69` | env prefix | `"KZ_PROOF_"` |
| `bootstrap.cjs:347,350`, `EngineRun.cs:199`, `EngineEvidencePolicy.cs:61` | marker lengths 14/16/15 | use `'<MARKER> '.length` / a named constant |

Historical `*SELECTION.json` files: only `03-SELECTION.json` is read by live code (`lan-checks/catalog.cjs:3`); `04-SELECTION.json` and older review/selection records are read by nobody `[OBSERVED: git grep SELECTION]`. Old shared-runner reports under `.local/runs/game-tests/` hold old IDs; `check.cjs --failed <old report>` will fail with an unknown ID after the rename — expected, document it in the PR.

Recompute the preset hash after editing `export_presets.cfg` (run from the checkout root):

```sh
node -e "const fs=require('fs'),c=require('crypto');const t=fs.readFileSync('src/godot-game/game/export_presets.cfg','utf8').replace('custom_features=\"asset_inspection\"','custom_features=\"\"');console.log(c.createHash('sha256').update(t).digest('hex'))"
```

`[ASSUMED]` that `runner.hash(text)` in `export-profile.cjs` is a plain sha256 of the UTF-8 string; confirm by reading `asset-pipeline/check.cjs` `hash` before relying on the one-liner, or let `--case export.profile-boundaries` report the expected value.

## Risky Spots

1. **Godot scene and script.** Godot C# needs the script file name to equal the class name; rename `Phase1.cs`→`ProofScene.cs`, class, `.tscn` and `res://` paths together. No `uid=` in the scene and no tracked `.uid` files, so no UID rewrite. A stale `src/godot-game/game/.godot/` cache in the worktree may still list `Phase1`; delete `.godot/` if the `engine` group reports a missing script class `[ASSUMED]`. `project.godot` main scenes (`res://foundation/Foundation.tscn`, `res://inspection/Inspection.tscn`) do not reference the proof scene `[OBSERVED: grep]`.
2. **Solution and project references.** Only `KingdomZombies.slnx:6` lists the test project; no other csproj references it (`ProjectReference` goes from tests to Core only). Core's `InternalsVisibleTo` is the only friend-assembly pin. After `git mv`, delete `tests/verification/bin` and `obj` in the worktree before the first build so no stale `KingdomZombies.Phase1.Tests.*` NuGet `obj` files or DLL confuse a manual run `[ASSUMED]`; all tools address the DLL by explicit path, so a stale old DLL is not picked up.
3. **Linux VM user.** No VM exists now: `D:/Work/Games/KingdomZombies/.local/tools/linux-vm` is absent `[OBSERVED: ls]`, and `docs/workflow/setup.md:157` says the next phase that needs a VM recreates it. So no re-provisioning is needed. If an old disk were reused, cloud-init runs the `users` module once per instance id; renaming the user without a new `instance-id` would leave the old `phase1` account and no `proof` account `[ASSUMED: cloud-init per-instance semantics]` — hence change both. `/home/phase1/...` paths in `platform-proof.md` are history and stay.
4. **Export preset.** The name itself does not change exported bytes, but `presetBeforeFeatureSha256` covers the whole preset file, and `export-profile.json`/`delivery.json` are pinned in `pack-index.json`. Order: edit preset + 3 JSON/JS mentions + recompute hash in both places → commit → `asset-bindings.cjs --write` → commit.
5. **Env vars read by both C# and Node.** `KZ_PROOF_*` (M2) and `KZ_SOLO_*`/`KZ_LAN_*`/`KZ_ATTEST_ID`/`KZ_FIXTURE_OWNER` (M5) cross the boundary. Non-rendered tests prove `KZ_PROOF_*` (every verification case) and part of `KZ_LAN_*`/`KZ_FIXTURE_OWNER` (tier 2 headless scenarios). `KZ_SOLO_*` is exercised **only** by the rendered `gameplay-checks.rendered.*` cases, and `KZ_CAPTURE_*`/`KZ_INPUT_*`/`KzWindowCapture` only by rendered hub/capture runs. Mitigate with the static pair check below.
6. **Uniform replace vs history paths.** `phase07` also occurs inside evidence paths that must stay: `.local/temp/phase07-review/...` (ROADMAP 999.3/999.4), `.planning/debug/phase04-*.md`/`phase07-*.md` (linked from `engine-defects.md:66`), `.local/temp/phase06-review.json` (STATE). `.planning/phases/06-survivors-.../`, `07-camp-...` paths do **not** match `phase0[67]` and are safe.
7. **`--inputs` / `--timeout-ms` gate (999.17 item 2).** If gated on `KZ_PROOF_MUTATION`, `RunnerProcessFixture.cs:63-75` still passes them and sets the variable, so the `control` fixtures keep working `[VERIFIED: src/godot-game/tests/verification/RunnerProcessFixture.cs:63-75]`.

Static pair check (run after the rename; every new name must appear on both sides):

```sh
git grep -n -E "KZ_(PROOF|SOLO|LAN|ATTEST|FIXTURE|PACKAGE|PROFILE)_?[A-Z_]*" -- src | sort
git grep -n -i -E "phase-?0?[0-9]+" -- src docs AGENTS.md README.md specs .planning/ROADMAP.md .planning/REQUIREMENTS.md .planning/PROJECT.md
```

The second command should only print (b), (b'), (d) and prose lines; the planner can turn it into `rebind-gates.cjs residue --pattern ... --allow <file>=N` with exact counts.

## 999.17 Items

| Item | Current text / location | Action |
|------|------------------------|--------|
| 1 TEST-09 | `.planning/REQUIREMENTS.md:79`: `- [x] **TEST-09**: Developers can prove the verification runner rejects deliberate failures and correctly distinguishes future planned cases from currently required cases.` `[VERIFIED: .planning/REQUIREMENTS.md:79]` | Keep ticked; reword, e.g. "Developers can prove the verification runner rejects deliberate failures (its `control` fixtures), and the shared test catalog keeps planned cases apart from required ones: a planned case is never selected and earns no result credit. *(Reworded 2026-12-21, quick task 261221-lnw: the runner's planned-case manifest was removed on 2026-12-17.)*" Support: `verification/check.cjs:19-23` control group; `game-tests/catalog.cjs:655` planned reason; `catalog.test.cjs:215` "full scope includes active low-priority checks without selecting planned procedures"; `docs/workflow/verification.md:46` "before the case manifest was removed on 2026-12-17" `[OBSERVED: sed/grep]`. Traceability row `:415` and A-47 row `:344` stay. |
| 2 check.cjs | `verification/check.cjs:24` `const CASE_ARGUMENT = '90s', CASE_OUTER_MS = 92_000;`; `:74` accepts `'--timeout-ms', '--inputs'`; `:93` usage omits them `[VERIFIED: src/godot-game/tools/verification/check.cjs:24,64-98]` | (i) Add to `docs/workflow/verification.md` (near the command table, lines 34-39): each case runs under xUnit `--timeout 90s` inside a 92-second outer limit. (ii) Smallest guard: in `parse` (or `main` before it), reject `--timeout-ms`/`--inputs` with `USAGE` unless `process.env.KZ_PROOF_MUTATION` is set; the only caller is `RunnerProcessFixture.cs:63`, which sets it. `RunnerContractTests.cs:383` already expects `['--timeout-ms','0']` and `['--timeout-ms','x']` to be rejected; they stay rejected. Optionally add `['--inputs','x']` to that list. They are already absent from the usage text. |
| 3 local-testing | `docs/workflow/local-testing.md:33` no longer holds the flagged wording; the phrase "runner's declared inputs" appears nowhere in the repository, and lines 36-41 now read "A verification group is an affected regression only when the phase branch changed an input that this group declares. A group has three kinds of input: ..." `[OBSERVED: grep + sed]` | **Already fixed** (by an earlier quick task); no edit. Record "item 3 already resolved" in the summary. |
| 5 PROJECT.md | `.planning/PROJECT.md:79` "... multiplayer-service boundaries, twelve custom analyzers and a source-bound proof runner." `[VERIFIED: .planning/PROJECT.md:79]` | "twelve" → "fifteen". Basis: 15 `[DiagnosticAnalyzer` attributes and IDs `SCR0001`–`SCR0015` in `tools/code-rules` `[OBSERVED: git grep]`. |
| 6 | `docs/code/` holds only `README.md`, `review-checklist.md`, `review.md`; no `engine-generated-spans.json`, `ExemptionValidator`, `RegisterValidator`, `current-replay` anywhere outside history `[OBSERVED: ls + git grep]` | Remove 999.2 and 999.4 entries. |
| 7 | `261208-1vt-RENDERED.md:9`: `P1-P4 hub judgments stay pending-review. The resource hub title shows "KingdomZombies ù Resource inspection" (possible glyph substitution; not checked against the baseline).` `[VERIFIED: .planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-RENDERED.md:9]` | **Append** (do not rewrite line 9; `verification.md` says "never rewrite historical records") a dated line, e.g. "Closed 2026-12-21 (quick task 261221-lnw, creator decision): the P1-P4 judgments are superseded; the screenshots are gone and the rendered runs of PRs 29-32 exercised the hub since. The title glyph is the console code page, not a game defect (261218-h68)." |

## Backlog Links and ROADMAP Edits

References to the removed entries outside history `[OBSERVED: git grep]`:
- `.planning/ROADMAP.md:733-741` (999.1), `743-751` (999.2), `763-771` (999.4), `813-815` (999.13), `838-846` (999.17) — remove the five sections. Line numbers per `[VERIFIED: .planning/ROADMAP.md:731-847]`.
- `.planning/STATE.md:413` deferred-items row `| Backlog 999.1 | Rename the phase-named identifiers ... | [ROADMAP backlog](ROADMAP.md#backlog) |` — remove the row (the `#backlog` anchor itself survives).
- `.planning/STATE.md:39-40` and `:398` mention "999.13" in past-activity text (no link) — history narrative, keep.
- No `ROADMAP.md#...999...` anchor link exists anywhere; no doc under `docs/` or `src/` names 999.1/2/4/13/17. Code comments name only 999.3 and 999.14 (kept).
- Empty folders `.planning/phases/999.1-rename-phase-named-identifiers/.gitkeep` and `999.4-compact-spans-source-snapshots/.gitkeep` exist; the retired `999.6-...` folder was also left in place by 261217-wdh. Leave them (history root; deleting trips the `history` gate) or delete them deliberately and pass `--keep` accordingly.
- Add 999.18 at the end of `## Backlog` in the existing format (`### Phase 999.18: Review the custom analyzers against ready-made rules and restore the diagnostic-label check (BACKLOG)`, `**Goal:** [Captured for future planning]`, `Scope:` with the two CONTEXT bullets, `**Requirements:** TBD`, `**Plans:** 0 plans`, `Plans:` / `- [ ] TBD (promote with /gsd-review-backlog when ready)`).
- D3: in kept 999.3 substitute `src/godot-game/tests/scenarios/phase06-inspection.cjs` → `survivors-inspection.cjs`; in kept 999.14 substitute `phase07.lan.purchase` → `camp.lan.purchase`. Leave every `.local/temp/phase07-review/...` path.

## Suggested Plan Split and Rename Procedure

Build after each plan; one full test run at the end (creator preference).

1. **Plan A — project, proof scene, proof protocol (M1, M2).** `git mv` csproj and `Phase1.*`; edit slnx/targets/Core csproj; namespace sweep; `KZ_PROOF_*`; `ENGINE_PROOF_*` with length-safe parsing; `RestoreMutationProof` prefix; docs for these. Build.
2. **Plan B — test classes (M3, M4 per D1).** `git mv` 62 files; class sweep with the three ordered rules and the `Phase0[67]_E\d{3}` protection. Build.
3. **Plan C — runtime protocol, drivers, catalog (M5–M8).** Explicit env/marker names first (`KZ_PHASE06_*`, `PHASE06_*` markers, `PHASE2_*`, `PHASE3_*`, `KZ_PHASE4_ATTEST_ID`, `phase4-runtime`), then `git mv` the 13 drivers, then the uniform pass over `src/godot-game/{game,tests/scenarios,tools}` and current docs; `phase11.*`, `phase4-handoff`, `phase11Variant`, catalog locals. Build.
4. **Plan D — asset pipeline and leftovers (M9, M10).** Preset + hash, `asset-fixture-catalog`, `hub-smoke`, capture/input/python env, targets, probe, dead `family`, VM, package cache, policy string, `deferredToPhase5`. Commit, then `asset-bindings.cjs --write`, commit the cascade alone. Build.
5. **Plan E — docs and planning (M11, 999.17, backlog).** Docs map table, tools README sentence, TEST-09, PROJECT, verification.md 90 s, check.cjs gate, ROADMAP removals + 999.18 + D3 substitutions, STATE row, RENDERED.md closure line.
6. **Verification** (below).

Uniform pass rules, in this order, applied only to files outside history/GSD folders, and never inside the protected patterns:
1. `Phase07Camp` → `Camp`
2. `Phase07` → `Camp`
3. `phase07` → `camp`
4. `Phase06` → `Survivors`
5. `phase06` → `survivors`

Protected patterns (skip any match inside these): `Phase0[67]_E[0-9]{3}` (if D1=keep), `\.local/temp/phase0[67]-review[^\s\`)]*`, `phase0[67]-review`, `\.planning/debug/phase0[0-9][^\s)]*`, `\.planning/phases/[^\s\`)"']*`, `05-PHASE1-HANDOFF`, `/home/phase1/`, `(?<![A-Za-z0-9?])\.phase[0-9]`, `\b(tools|production|tests)/phase[0-9]`. Do the explicit `KZ_PHASE06_*` / `PHASE06_*` mappings before rule 4–5 so they do not become `KZ_SURVIVORS_*`. Keep the one-shot script under `.local/temp/` and do not commit it (tools README: one-shot refactoring utilities are not reapplied).

## Common Pitfalls

1. **Magic marker lengths.** `slice(14)`, `slice(16)`, `line[15..]` silently mis-parse after a marker rename; replace them with `'<MARKER> '.length` or a named constant. Warning sign: `ENGINE_EVIDENCE`/`RUNTIME_INCOMPATIBLE` or JSON parse errors in the `engine` group or `bootstrap.cjs --probe engine`.
2. **Hash cascade order.** `asset-bindings.cjs --write` refuses a dirty tree except its three cascade files and `.planning`/`.claude`/`.codex`/`.agents`; commit code first. Warning sign: `rebind-gates.cjs assets` or `asset-bindings.cjs --check` fails.
3. **Double "Camp".** Applying `Phase07` → `Camp` before `Phase07Camp` → `Camp` yields `CampCampSeamTests`.
4. **History edits.** The `history` gate fails on any change under `.planning/phases/`, `.planning/quick/`, `.planning/debug/`, `docs/code/provenance/`. The 261208-1vt `RENDERED.md` closure line is a creator-directed exception: run the `history` gate before Plan E or report that single expected record.
5. **Edge-check regression (if D1=b).** Forgetting `edge-check.cjs` makes it report `EDGE_TEST_MISSING` for every edge.
6. **`lan-checks` history keys.** Renaming `selection.selected.phase3`/`phase2` in `lan-checks/catalog.cjs` breaks `validate` because `03-SELECTION.json` keeps those keys.
7. **Driver test source slices.** `phase07-drivers.test.cjs:3628` slices `scenarios.cjs` by `'const PHASE5_PHYSICAL_INPUT'`; rename the constant in both places.
8. **Prose vs identifier.** Do not touch "Phase 7" prose, `owner`/`acceptancePhase` values or `--phase-end --phase N`; they name roadmap phases, which still exist.
9. **Old reports.** `--failed <pre-rename report>` and old `--review` files hold old IDs; they will fail selection. Note this in the PR.

## Environment Availability

| Dependency | Required by | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| Node | all tools/tests | ✓ | v24.22.1 (pinned in CI `node-version: 24.22.1`) | — |
| .NET SDK | strict build, xUnit | ✓ | 10.0.404 | — |
| Godot 4.7.2 .NET | `verification.engine`, `bootstrap.cjs --probe engine`, tier 2 headless, `basic.headless` | ✓ on disk at `D:/Work/Games/KingdomZombies/.local/tools/godot/Godot_v4.7.2-stable_mono_win64` | 4.7.2 | none; **`KZ_GODOT` is not set and `godot` is not on PATH** — set `KZ_GODOT` to the executable inside that folder before engine/tier-2 runs (`godot-engine.cjs:3-4,63-81`) |
| Export templates | `survivors.packaged`, `export.*` cases | not checked | — | skip packaged/export cases unless the creator asks (no game build by default) |
| Linux VM | none in this task | ✗ (folder absent) | — | not needed |

## Validation Architecture

### Test framework
| Property | Value |
|----------|-------|
| Frameworks | xUnit v3 on Microsoft Testing Platform (`xunit.v3.core.mtp-v2` 4.0.2) for C#; `node:test` for tools |
| Config | `src/godot-game/build/Directory.Xunit.targets`, `tools/verification/check.cjs` (FLOORS), `tools/game-tests/catalog.json` |
| Quick run | `node --test src/godot-game/tools/game-tests/catalog.test.cjs src/godot-game/tools/game-tests/runner.test.cjs` |
| Full non-rendered suite | see commands below |

### Commands (run at the end, from the checkout root; set `KZ_GODOT` first)
1. Strict build: `cd src/godot-game && dotnet build KingdomZombies.slnx --no-restore --disable-build-servers -p:UseSharedCompilation=false -nodeReuse:false -p:NuGetAudit=false -v:q` (`docs/workflow/verification.md:48-51`; restore first with `--locked-mode` if the renamed project needs a new `obj`).
2. Rebind gates: `node src/godot-game/tools/verification/rebind-gates.cjs --base origin/dev history lists tests build assets docs` and `residue --pattern '<phase-identifier regex>' --allow <file>=N,...` (`rebind-gates.cjs:1-7`). `tests` runs every `src/godot-game/tools/**/*.test.cjs` only.
3. Scenario driver tests (not covered by the `tests` gate, whose glob is `tools/**/*.test.cjs`): `node --test src/godot-game/tests/scenarios/survivors-drivers.test.cjs src/godot-game/tests/scenarios/camp-drivers.test.cjs`.
4. Verification suite: `node src/godot-game/tools/verification/check.cjs --all` (all six groups incl. `engine` with the renamed scene and `KZ_PROOF_*`), plus `node src/godot-game/tools/verification/bootstrap.cjs --probe engine` for the `ENGINE_PROOF_*` markers and slice lengths.
5. Shared runner: `node src/godot-game/tools/game-tests/check.cjs --list` (catalog validation), `--pr` (strict build, repository, pure incl. renamed classes, headless smoke), `--tier 2` (headless scenarios: proves `KZ_LAN_*`, `KZ_FIXTURE_OWNER`, `survivors-*`/`camp-*` actions and observation field).
6. Asset: `node src/godot-game/tools/verification/asset-bindings.cjs --check`; `node src/godot-game/tools/asset-pipeline/check.cjs --list`; optionally `--case export.profile-boundaries,text.support-catalog,text.support-native` for the preset hash and catalog id (check whether they need Godot/templates before running).

### Needs rendered/LAN runs (creator decision; no game build by default)
- `KZ_SOLO_*` (only `gameplay-checks.rendered.*`), `KZ_CAPTURE_*`/`KzWindowCapture`, `KZ_INPUT_*`/`PHYSICAL_INPUT` (rendered hub drivers), `KZ_LAN_*` in rendered LAN, `survivors.packaged` (export templates). Cheapest proof: `node src/godot-game/tools/game-tests/check.cjs --case gameplay-checks.rendered.menu,survivors.solo.world,camp.inspection --review FILE` — or accept the static pair check plus `phase07`→`camp-drivers.test.cjs` source-regex tests as evidence and record the gap.

### Requirement → test map
| Item | Behavior | Type | Command |
|------|----------|------|---------|
| 999.1 project | builds, discovers same cases | build + verification | steps 1, 4 |
| 999.1 proof scene/env | engine evidence parses | engine group + probe | step 4 |
| 999.1 classes | same tier-1 set passes | pure | `--case basic.pure` via step 5 |
| 999.1 catalog/drivers | catalog valid; drivers load; IDs agree | node + tier 2 | steps 2, 3, 5 |
| 999.1 asset | cascade consistent, preset hash | asset | step 6 |
| 999.1 completeness | no phase identifier outside allow-list; history untouched | residue + history gates | step 2 |
| 999.17 docs | links/anchors valid | docs group | `check.cjs --group docs` (in step 2 `docs`) |
| 999.17 item 2 | gated options still work for fixtures | runner/control | `check.cjs --group runner` and `--case` of the control fixtures |

### Wave 0 gaps
None — existing infrastructure covers the change. Optional: a `residue` allow-list file (or command) as the permanent proof of completeness.

## Security Domain

`security_enforcement: true` (`.planning/config.json`). No authentication, sessions, crypto or network surface changes.

| ASVS category | Applies | Control |
|---------------|---------|---------|
| V5 Input validation | yes (CLI) | `verification/check.cjs parse` rejects unknown options; item 2 narrows `--inputs` (which weakens the source-changed guard) to fixture runs |
| V2/V3/V4/V6 | no | — |

| Threat | STRIDE | Mitigation |
|--------|--------|------------|
| Running the verification runner with a narrowed `--inputs` set to skip the changed-source guard | Tampering / Repudiation | Reject outside `KZ_PROOF_MUTATION` fixtures (item 2) |
| Machine paths leaking into new committed lines (e.g. `KZ_GODOT` value in docs) | Information disclosure | `rebind-gates.cjs newhost` gate |

## Package Legitimacy Audit

No packages are installed or changed by this task. **Packages removed:** none. **Flagged:** none.

## Assumptions Log

| # | Claim | Section | Risk if wrong |
|---|-------|---------|---------------|
| A1 | `runner.hash` in the export-profile case is plain sha256 of the text, so the one-liner reproduces `presetBeforeFeatureSha256` | Registers | Wrong hash; `export.profile-boundaries` reports `PROFILE_PRESET_OPTIONS` — recompute from its message |
| A2 | A stale `.godot/` cache can keep the old script class; deleting it fixes engine-run errors | Risky spots | Minor time loss |
| A3 | cloud-init creates users once per `instance-id`, so user and instance id must change together | Risky spots | Only matters if an old VM disk is reused; none exists |
| A4 | Proposed names (`Survivors*`, `Camp*`, `KZ_LAN_*`, `KZ_SOLO_*`, `ProofScene`, `Windows inspection`, `asset-fixture-catalog`, `hub-smoke`) are acceptable to the creator | Mapping | Rename again; choose before execution |
| A5 | Stale `bin`/`obj` of the old project do not break the build but may confuse manual runs | Risky spots | Minor |

## Open Questions

1. **D1–D4** above (edge-method prefix, phase-named doc files, identifiers inside kept backlog entries, REQUIREMENTS citations). Defaults are given.
2. **Rendered proof scope.** Whether to spend a rendered run on `KZ_SOLO_*`/capture/input names or accept the static pair check. Recommendation: accept static check + node driver tests for this quick task, list the gap in the PR, and let the next phase-end rendered run confirm.

## Sources

### Primary (read in the worktree this session)
- `.planning/quick/261221-lnw-backlog-cleanup/261221-lnw-CONTEXT.md`; `.planning/ROADMAP.md:725-847`; `.planning/REQUIREMENTS.md:79`; `.planning/PROJECT.md:79`; `.planning/quick/261208-1vt-.../261208-1vt-RENDERED.md`; `261208-1vt-REVIEW-114.md:110-141`.
- `src/godot-game/build/Directory.Xunit.targets`, `KingdomZombies.slnx`, `tools/game-tests/edge-check.cjs`, `tools/game-tests/catalog.json:1-4`, `tools/verification/check.cjs:19-24,60-101`, `tools/verification/bootstrap.cjs:344-352`, `tools/verification/linux-vm/start-vm.cjs:26-59`, `tools/asset-pipeline/layout.cjs:1-12`, `tools/asset-pipeline/scenarios.cjs:299-304`, `tools/asset-pipeline/cases/export-profile.cjs:10-12`, `tools/lan-checks/catalog.cjs:1-24`, `tools/gameplay-checks/required-cases.json:1-15`, `tests/verification/ProofProtocol.cs:13-60`, `RestoreMutationProof.cs:66-75`, `RunnerProcessFixture.cs:62-76`, `game/foundation/automation/FoundationDiagnostics.cs:276-297`, `game/proofs/Phase1.tscn`, `game/export_presets.cfg:1-4`, `docs/architecture/repository-layout.md:55-98`, `src/godot-game/tools/README.md:43-48`.
- Shell observations (`git grep`, `sed`, read-only `node check.cjs --list`) for all other line references.

### Secondary / tertiary
- None. No web sources were needed; the task is repository-internal.

## Metadata

**Confidence breakdown:**
- Inventory and coupling points: HIGH — exhaustive grep plus targeted reads; counts are approximate to within a few lines because of regex boundaries.
- Proposed names: MEDIUM — collision-checked, but naming is the creator's call.
- Pitfalls: HIGH for the magic offsets, hash cascade, prefix strip and history gate (all read); MEDIUM for Godot cache and cloud-init behaviour (assumed).

**Research date:** 2026-12-21
**Valid until:** next merge into `dev` that touches `src/godot-game/tests`, `tools/game-tests` or the asset registers (re-run the inventory grep before executing).
