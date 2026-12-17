# Quick Task 261208-1vt: Runtime C# structure refactor - Research (code-rule tooling, analyzers, editorconfig, verification)

**Researched:** 2026-12-08
**Domain:** Roslyn analyzers, .editorconfig scoping, CA150x / IDE0130, Godot C# source generators, the repository's binding and replay chains
**Confidence:** HIGH for in-repo mechanics and measurements; MEDIUM for NDepend counting edge cases
**Scope note:** This file covers tooling and verification mechanics only. The inventory of runtime types and splits is the second researcher's file. The review report is not quoted here.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
#### What the report asks for that is IN scope
Everything in the report's "What is bad", "Rules that are missing" and "What to improve" sections, except the two exclusions below:
- Feature folders with sub-namespaces, following the report's target folder trees (adjusted as the splits add files). Folder names are single lowercase words, and the namespace segment is the PascalCase form (`camp` → `Camp`).
- Nested types used outside their container become top-level types in files of their own, in their feature folder.
- Types with several responsibilities are split into cohesive types (the report's ten reviewed types and every other type that breaks the new limits).
- Missing rules are added at error: the nested-type rule, namespace matches folder (IDE0130 with `dotnet_style_namespace_match_folder = true` and the `CompilerVisibleProperty` items), the size limits below, and CA1502 / CA1505 / CA1506 at Microsoft's documented default thresholds.
- The game project's `.editorconfig` problem is fixed so that the root `.editorconfig` `[*.cs]` rules reach the game project, and the code is corrected for what the build then reports.
- The report's order of work is followed: make the checkers independent of file paths first, then folders and namespaces, then the game `.editorconfig` correction and IDE0130, then the type splits and nested-type moves, then the remaining rules.

#### What is OUT of scope (creator's explicit exclusions)
- **SCR0001, a name on every argument (R-38): do not change.** The analyzer, its tests and the code's named arguments stay as they are. New code also follows it.
- **The "Four more rules" (SCR0003 / R-23, R-24; SCR0002 / R-36; SCR0008 / R-33; SCR0009 / R-09): do not change.** No positional records, no comments in member bodies, the present member order and the 8-space continuation indent all stay in force, and new code follows them.

#### Size limits (creator's numbers)
- **500 lines maximum per file and per type.** Type lines run from the first line of its declaration to its closing brace (nested types inside it count toward it), as the report measured. Lines of a file are its newline characters.
- **At most 20 methods and at most 15 fields per type, by NDepend's definitions** (creator chose these). Methods: methods and constructors declared in the type; property, indexer and event accessors, compiler-generated members and nested types' members do not count. Fields: instance fields and mutable static fields; constants, `static readonly` fields, enum values and compiler-generated backing fields do not count. Research confirms NDepend's exact rules ND1001/ND1002 and the planner records the final counting definition in the rule documentation.
- Enforced at error by a custom analyzer in `src/godot-game/tools/code-rules`. **All code complies in this task: there is no exemption list.**

#### Partial types (creator's rule)
- **Only a type that derives from `GodotObject` (Node, Node2D, Control, Resource, RefCounted and the rest) may be `partial`, because Godot's C# source generators require it. Every other C# type must not be `partial`.** Research confirms Godot 4.7's requirement (the GD0001 diagnostic or its equivalent).
- A new rule enforces this at error.
- **Never split a type into partial parts to meet a limit.** The 12 regular types that are split over `Type.Part.cs` files today become separate, real types.
- Claude's discretion: a GodotObject-derived type keeps its hand-written declaration in one file; the size limits count every hand-written part.

#### Proof that behavior is unchanged (creator's choice)
- Strict build with all analyzers, the whole verification test project, the headless gameplay checks and the basic `--pr` selection, all without a game window.
- **No rendered game run** for this task. The phase-end rendered testing rule of the local testing strategy does not apply to this refactor.
- Generated catalogs and hash chains that hash source files (for example `required-cases.json`, the asset and ac-08 binding chains) are re-derived with their own tools and their `--check` modes pass.

#### Delivery
- Push the branch and open a **draft PR to `dev`** at the first implementation commit; keep it updated; mark it ready for review when the work and the checks above are done. Never merge it.
- The task is too large for a single plan. The planner splits it into several sequential plans, each with 1-3 focused tasks, in the report's order of work. **Each plan runs in a fresh executor subagent** (creator's standing preference).

### Claude's Discretion
- **Nested-type rule:** nested types must be `private` (the Framework Design Guidelines: do not nest a type that is likely referenced outside its container). A private nested type cannot be used outside, so this one per-type check replaces the whole-compilation "used outside" check and the count cap.
- Names of the new types, the exact final folder trees, and which members go to which new type, guided by the report's proposed splits.
- How the checkers become independent of file paths (for example one manifest keyed by type and member names).
- Whether to remove `root = true` from `src/godot-game/game/.editorconfig` or to make the root rules reach the game project another way, after research shows what Godot needs from that file.
- Rules apply to the three runtime projects. Test, tool and analyzer projects are not required to meet the new limits in this task.
- The four scene-attached scripts (`FoundationRoot`, `InspectionRoot`, `LifecycleFixture`, `Phase1`) keep their file paths so no scene changes; they shrink by moving code into plain types.

### Deferred Ideas (OUT OF SCOPE)
SCR0001/R-38 and SCR0002, SCR0003, SCR0008, SCR0009 (see above). CONTEXT.md has no separate deferred section.
</user_constraints>

## Project Constraints (from AGENTS.md)

- Phase branch and PR rules in `docs/workflow/ai-collaboration.md`; draft PR to `dev`, never merge.
- Workspace cleanup before finishing (`node src/godot-game/tools/workspace-cleanup.cjs`; dry run, then `--apply`; during-task `--apply --path .local/runs/...`).
- Unattended decisions rule applies under `/gsd-autonomous` (`docs/workflow/unattended-decisions.md`).
- Code rules: executable definitions in `docs/code/README.md` are the authority; documentation must pass the documentation checker (portable links, slugs, explicit anchors).
- Shell guard: run git commands alone; no `source`, no for-loops in long commands containing git.

## Summary

The rule machinery is strict and hash-pinned, so the expensive part of this task is not the analyzers but keeping three chains valid: (1) the **historical Godot producer replays** in `verification.engine`, which compile frozen historical game sources against the *current* core, analyzers and `.editorconfig` files and require exit 0; (2) the **baked engine-generated permits**, which match Godot-generated files by text SHA-256, so the Godot-visible surface of the five GodotObject types must stay byte-identical; (3) the **ac-08 / asset / current-replay binding chains**, which hash every tracked source and must be re-derived in a fixed order from a clean HEAD.

The new rules fit the existing analyzer project cleanly as SCR0013-SCR0015. The rule register cannot take them: it is frozen at the 85 donor rules. IDE0130 and CA1502/1505/1506 need only `.editorconfig` lines; SDK 10.0.404 already passes `RootNamespace` and `ProjectDir` to analyzers. Godot writes `game/.editorconfig` only when it creates a new project, so removing `root = true` is safe. Doing that exposes 1135 existing diagnostics in the game project, 1015 of them whitespace (IDE0055).

**Primary recommendation:** Gate every new rule (SCR0013-15, IDE0130, CA150x) with a path-scoped section `[src/godot-game/{core,game,multiplayer-abstractions}/**.cs]` in the root `.editorconfig`. Make historical replays restore the historical 4-line `root = true` game `.editorconfig`. In the first plan, run a spike of `verification.engine` after the first core namespace move, before committing to folder moves of core types used by historical sources.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|---|---|---|---|
| Size / partial / nested rules | `tools/code-rules` analyzer (build) | `tests/verification/Analyzers` | Build-time enforcement at error, like SCR0006 |
| Namespace-folder, CA150x | Root `.editorconfig` runtime section | `Directory.Build.targets` | Built-in analyzers need only severity + option |
| Rule documentation | `docs/code/` local-rules section | `AnalyzerReleases.Unshipped.md` | Register frozen at 85 (see F3) |
| Behavior-unchanged proof | `tools/game-tests/check.cjs` | `tools/verification/*.cjs --check` | Existing selection and binding tools |

## Findings by focus question

### F1. Godot partial requirement
- GD0001: "A type that derives from `GodotObject` is not declared partial." "Source generators can't add generated code to types that aren't declared partial." GD0002: "A type that derives from `GodotObject` is contained in a non-partial type declaration." [CITED: docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/diagnostics/GD0001.html, GD0002.html]
- **Rule definition:** `partial` is allowed iff the type derives from `Godot.GodotObject` **or** contains, at any depth, a nested GodotObject-derived type (GD0002). The runtime has no such container today [VERIFIED: generated AssemblyScriptTypes lists only FoundationRoot, InspectionRoot, LifecycleFixture, Phase1, ProofResource].
- Implementation: `compilation.GetTypeByMetadataName("Godot.GodotObject")`; walk `BaseType` comparing `SymbolEqualityComparer.Default.Equals(t.OriginalDefinition, godotObject)`. In core and multiplayer-abstractions the symbol is null, so every `partial` there is an error. Test stubs declare `namespace Godot { public class GodotObject {} public class Node : GodotObject {} }` (AnalyzerVerifier references only the net10 ref pack, no GodotSharp) [VERIFIED: tests/verification/AnalyzerVerifier.cs read].
- Generated partials exist and must be skipped: `GodotPlugins.Game.generated.cs` declares `internal static partial class Main`; ScriptMethods files declare **public nested** `MethodName`/`PropertyName`/`SignalName` classes [VERIFIED: game/.godot/mono/temp/obj/Debug/generated/... read]. Use `context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None)` for SCR0013-15 (unlike existing rules, which use `Analyze | ReportDiagnostics`), and count only trees where `context.IsGeneratedCode` is false. This is safe because `ExemptionValidator` already rejects hand-written files with generated names or markers (`_generatedSuffixes = [".g.cs", ".g.i.cs", ".designer.cs", ".generated.cs"]`, l.344; case `rules.generated-claims`) [VERIFIED: ExemptionValidator.cs read].
- `Phase1` is `public partial class Phase1 : Node` and is **not sealed**. MA0053 flags it once root rules reach the game. Sealing it may change generated output. Check the generated-file hashes (P2) before you keep the change.

### F2. NDepend definitions (ND1000-ND1002)
Source: NDepend default rules explorer [CITED: ndepend.com/default-rules/webframe.html].
- ND1001 "Avoid types with too many methods": `from t in JustMyCode.Types where !t.IsInterface && t.NbMethods > 20 && t.Fields.Any(f => !f.IsLiteral)`, then `methods = t.Methods.Where(m => !(m.IsGeneratedByCompiler || m.IsConstructor || m.IsClassConstructor || m.IsPropertyGetter || m.IsPropertySetter || m.IsEventAdder || m.IsEventRemover))`, `where methods.Count() > 20`. The description reads "constructors, property and event accessors excluded" and "Types with only constant fields are skipped".
- ND1002 "Avoid types with too many fields": `threshold = 15` (30 for Unity), `!t.IsEnumeration`, `fields = t.Fields.Where(f => !f.IsGeneratedByCompiler && !f.IsLiteral && !(f.IsStatic && f.IsInitOnly) && JustMyCode.Contains(f))`, `where fields.Count() > threshold`.
- ND1000 counts lines of code (>200 LoC). It is not used; the creator's 500 physical lines replace it.
- **Two discrepancies with CONTEXT.md:** (a) the creator's text counts constructors but NDepend excludes them; (b) NDepend skips interfaces and "stateless" types (no non-constant field) for ND1001. **Recommendation:** count constructors (the creator's explicit wording, and stricter), skip interfaces, and do not adopt the stateless skip. [ASSUMED: creator intent; record in rule docs and confirm.]
- **Recommended Roslyn counting (SCR0013):**
  - Methods = hand-written `MethodDeclarationSyntax` (static, abstract, extern and explicit interface implementations included; a partial method counted once per symbol) + `ConstructorDeclarationSyntax` + `OperatorDeclarationSyntax` + `ConversionOperatorDeclarationSyntax` + `DestructorDeclarationSyntax`. Not counted: accessors (get/set/init/add/remove), local functions, lambdas, `IsImplicitlyDeclared` record members, nested types' members.
  - Fields = each declarator of hand-written `FieldDeclarationSyntax` except `const` and `static readonly`. Instance `readonly`, mutable static and `volatile` fields count. Not counted: field-like events (`EventFieldDeclarationSyntax`), auto-property backing fields, enum members.
  - Type lines = `endLine − startLine + 1` of the declaration node `Span`: leading doc-comment trivia excluded, attributes included, summed over hand-written parts. File lines = count of `\n`.
  - Limits fail at >500 lines, >20 methods, >15 fields. Boundary tests: 499/500/501, 20/21, 15/16.

### F3. Recipe to add the three analyzers
Next free IDs: **SCR0013 (size limits), SCR0014 (partial only on GodotObject), SCR0015 (nested types private)**. `AnalyzerReleases.Unshipped.md` lists SCR0001..SCR0012, all `Sebreiro.CodeRules | Error` [VERIFIED: tools/code-rules/AnalyzerReleases.Unshipped.md read].

Files to edit, in this order:
1. `tools/code-rules/<Name>Analyzer.cs`. Copy the `BodyLengthAnalyzer` descriptor shape exactly (`public const string DiagnosticId = "SCR0006";`, `category: "Sebreiro.CodeRules"`, `defaultSeverity: DiagnosticSeverity.Error`, `isEnabledByDefault: true`) [VERIFIED: BodyLengthAnalyzer.cs read]. Named arguments are required (SCR0001). Aggregate partial parts with `RegisterSymbolStartAction` / symbol-end, or with CompilationStart + CompilationEnd tagged `WellKnownDiagnosticTags.CompilationEnd`.
2. **Gating.** Read a custom key through `context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree).TryGetValue("sebreiro_structure_rules", out var v)`, and act only when `v == "true"`. Reasons: descriptors must stay `Error` + enabled-by-default (`AnalyzerSourceConsumerTests` asserts it), the analyzer is attached to every project (`Directory.Build.targets` ProjectReference), and its own consumer test compiles `tools/code-rules/*.cs`, where `EngineGeneratedSyntax.cs` is 1368 lines. `ExemptionValidator.CheckSetting` accepts plain keys without `:` that are not `.severity` keys [VERIFIED: ExemptionValidator.cs l.162-202, 455-484 read].
3. `AnalyzerReleases.Unshipped.md`: three rows.
4. `tests/verification/Analyzers/AnalyzerSourceConsumerTests.cs`: extend `_diagnosticIds` (l.72-73). Keep the method name `Analyze_OwnedAnalyzerSources_PassesAllTwelveRules`, because `required-cases.json` pins the test name. Renaming it forces a catalog re-derive.
5. `tests/verification/AnalyzerVerifier.cs`: add an optional `AnalyzerConfigOptionsProvider` parameter. Today it calls `WithAnalyzers` with no options, so a gated rule would never fire in tests.
6. New `tests/verification/Analyzers/{SizeLimit,PartialType,NestedType}AnalyzerTests.cs`. Follow the `BodyLengthAnalyzerTests` pattern (`VerifyAsync(caseId:, diagnostic:, source: $$"""...""")`, markup `{|SCR0013:Name|}`). Tag them `[Trait("Tier", "1")]` so `basic.pure` runs them. Do **not** add catalog cases: `check.cjs` states acceptance comes "from the independent manifest, never the discovered test count", and the 686-case count is quoted in docs.
7. Root `.editorconfig`: append (every value must be `error` or the ExemptionValidator rejects it):
   ```
   [src/godot-game/{core,game,multiplayer-abstractions}/**.cs]
   sebreiro_structure_rules = true
   dotnet_style_namespace_match_folder = true
   dotnet_diagnostic.IDE0130.severity = error
   dotnet_diagnostic.CA1502.severity = error
   dotnet_diagnostic.CA1505.severity = error
   dotnet_diagnostic.CA1506.severity = error
   ```
   Check first: lines 139-140 already hold `[src/godot-game/{core,multiplayer-abstractions}/**.cs]` (MA0004). The section header differs, so there is no `section|key` duplicate. Keep the new header distinct and never repeat a key within one section.
8. `Directory.Build.targets`: add `<CompilerVisibleProperty Include="RootNamespace" />` and `<CompilerVisibleProperty Include="ProjectDir" />` (locked decision). They are redundant, because `Microsoft.NET.Sdk.Analyzers.targets:137-141` already declares both. Duplicates produce a repeated `build_property.RootNamespace` line with no warning [VERIFIED: probe build, SDK file read].
9. Docs: `docs/code/README.md` l.11 "Twelve inherited syntax analyzers"; `tools/README.md` l.16 "Twelve C# syntax/style analyzers"; `tools/code-rules/docs/README.md`. Add a "Repository rules" section with explicit anchors to `docs/code/rule-matrix.md` **outside** `<!-- rule-bindings:start/end -->` (RuleMatrix.cs validates only inside), or a new page.
10. **Do not touch `register.json`.** `RegisterValidator.cs:823` fails with `CAPTURE: MATRIX_INVENTORY` unless exactly the 85 donor IDs from the archived donor matrix are present (`ArchiveHash` pinned). An R-86 is impossible without changing the captured archive [VERIFIED: RegisterValidator.cs l.783-833 read].

### F4. IDE0130 and the game `.editorconfig`
- Probe on SDK 10.0.404 (throwaway project, `dotnet_style_namespace_match_folder = true`, IDE0130 at error, `EnforceCodeStyleInBuild`). Results were the same with and without extra CompilerVisibleProperty items. `camp/` accepts `Probe.Camp` and `Probe.camp`, because the match ignores case. `camp/definitions/` accepts `Probe.Camp.Definitions`. `sub_folder/` requires `Probe.sub_folder`. `kebab-case/` gets no diagnostic. A missing segment is an error. **IDE0130 does not enforce PascalCase.** If wanted, add an IDE1006 naming rule with `applicable_kinds = namespace`. Linked files outside ProjectDir (Phase1.Tests links) get no IDE0130. [VERIFIED: probe output]
- Current layout: 0 IDE0130 violations in the three runtime projects. Root namespaces are `KingdomZombies.Core`, `KingdomZombies.Multiplayer.Abstractions` and `KingdomZombies` for the game, whose csproj sets no RootNamespace [VERIFIED: csproj files read].
- Godot writes `.editorconfig` (`root = true`, `[*]`, `charset = utf-8`) only in `ProjectDialog::ok_pressed()` when `mode == MODE_NEW`. It never reads or rewrites the file afterwards [CITED: github.com/godotengine/godot editor/project_manager/project_dialog.cpp]. **Do:** reduce `src/godot-game/game/.editorconfig` to `[*]\ncharset = utf-8\n` and keep the file, because its path is referenced by `BuildFixture.cs` l.47, `layout.cjs`, `EngineGeneratedTests._producerRecipePaths` and ac-08.
- Measured cost (root rules applied to game, build exit 1): **1135 diagnostics.** IDE0055 1015, IDE0008 36, IDE0007 33, IDE0305 31, IDE0300 5, IDE0022 5 (FoundationNativeRegression.cs 313-320, InspectionRoot.cs 519), IDE0301 4, IDE1006 2 (CharacterPreview.cs 424, IdentityKit.cs 79), IDE0005 2, MA0053 1 (Phase1), IDE0061 1. Top files: CampLayouts 130, IdentityKit 114, SessionLayouts 100, InventoryLayouts 94, WorldPreview 78. Fix IDE0055 mechanically with `dotnet format whitespace` / `dotnet format style --diagnostics IDE0055` on the game project. Then fix the rest by hand.
- Wait for the root-rule fix before moving FoundationRoot or InspectionRoot code (P2). IDE0022 in InspectionRoot.cs changes a Godot-type file.

### F5. CA1502 / CA1505 / CA1506
- Defaults: CA1502 cyclomatic complexity >25; CA1505 maintainability index <10; CA1506 coupling >95 for types and >40 for other symbols. None is enabled by default in .NET 10. A `.severity = error` line is enough under `AnalysisLevel 10.0-recommended`. No `CodeMetricsConfig.txt` is needed, and none should be added, since defaults are locked [CITED: learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1502, ca1505, ca1506].
- Measured at error over the solution:

| Project | CA1502 | CA1506 | CA1505 |
|---|---|---|---|
| core | CharacterPresentation.ConfigureBow 26, RunCampPeople.Validate 28, RunSnapshotCodec.ValidSurvivor 26 | FoundationSession 116, RunProjections 161, RunSnapshotCodec 150 | 0 |
| game | FoundationActorArt.DrawLiving 39, FoundationAutomation.Deliver 28, FoundationDiagnostics.Observe 37, FoundationProtocol.ValidRunFrame 49 | FoundationCampWindow 121, FoundationInventoryWorkspace 115, FoundationRoot 124, WorldPreview 109 | 0 |
| multiplayer-abstractions, analyzer | 0 | 0 | 0 |
| tests | 5 | 32 | 0 |

- Scope CA150x to the runtime section (F3 step 7). Tests would fail otherwise. CA1506 on `FoundationRoot` may include coupling from the Godot-generated parts [ASSUMED]. Moving logic into plain types must bring it to 95 or below without changing its Godot-visible surface.

### F6. Verification commands
Isolation first: `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)"`. In PowerShell use `node src/godot-game/tools/workspace-paths.cjs --print-env powershell | Out-String | Invoke-Expression`. Then from the repository root:

| Purpose | Command | Measured / recorded time |
|---|---|---|
| Strict build | `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` | game incremental ~17 s |
| PR selection | `node src/godot-game/tools/game-tests/check.cjs --pr` | ~113-117 s |
| Analyzer unit tests | `... check.cjs --tier 1` (includes basic.pure with `--filter-trait Tier=1`) | minutes |
| Whole verification project | `node src/godot-game/tools/verification/check.cjs --phase 1` (or `--group rules`, `engine`, `graph`, `pins`, `register`, `runner`, `docs`, `state`) | Phase 7 run 1: rules 4634 s, engine 1055 s, graph 1009 s, others 68-124 s |
| Headless gameplay | `check.cjs --group phase07.headless` (15, ~353 s), `--group phase06.headless` (~40 s), `--group lan-checks.network`, `--case basic.headless` | |
| Binding checks | `node src/godot-game/tools/verification/current-replay.cjs --check`, `asset-bindings.cjs --check`, `ac08-bindings.cjs --check` | |
| Stale path residue | `node src/godot-game/tools/verification/rebind-gates.cjs --base 13a969f0 --pattern '<old-path-regex>' residue build assets ac08 docs` | |
| Disk | `node src/godot-game/tools/workspace-cleanup.cjs` (min 20 GiB checkout drive, 10 GiB C:) | |

Per plan: strict build + `--tier 1` + `verification/check.cjs --group engine`. Run `--group rules` and `--group graph` only at the plans that move files, because they are expensive.

### F7. Hashed catalogs and binding chains
- **Re-derive order** (06-24 / 07-30 precedent). Each step is its own commit, and the code is committed first, because every `--write` refuses a dirty tree:
  1. `current-replay.cjs --write`. It must first stop throwing `historical input missing` for moved files (P3).
  2. MTP producer pin `phase1-baseline-mtp` in `docs/code/generated-callsite-adaptations.json`, edited by hand, when Phase1.Tests `Compile Include` links change.
  3. FoundationRoot support stamp and identity closure, if `FoundationRoot.cs` changes (P5).
  4. `asset-bindings.cjs --write`.
  5. ExemptionTests `InlineData` rows for any new ac-08 stage ids (`"(r50-|exempt-)?repository-sources-N"`). ac-08 checks 16 sources per stage, and each new stage adds about 48 s to callers.
  6. `ac08-bindings.cjs --write`, last.
  
  Then run all three `--check` commands on one HEAD.
- `required-cases.json` (686 cases) pins **test names**, not runtime paths. It changes only if a pinned test is renamed or moved.
- `EngineAccessPolicy.cs` entries are path-keyed (`"src/godot-game/game/inspection/" + type + ".cs|KingdomZombies.Inspection|"...`). `FoundationLinkedSources.cs` and the 47 `Compile Include` links in `KingdomZombies.Phase1.Tests.csproj` must move together with the files. The CONTEXT order puts "checkers independent of file paths" first: key these by namespace and type name.
- `KingdomZombies.csproj` l.15 `<Compile Remove="foundation/FoundationAutomation.cs;foundation/FoundationNativeRegression.cs" />` fails silently on a stale path. Add a verification assertion that each listed path exists.
- `GeneratedCallSiteAdapters.cs` / `GeneratedReportAdapter.cs` suppress SCR0001/SCR0007 by `~M:` targets on full names (`KingdomZombies.Foundation.FoundationRoot`, `KingdomZombies.Inspection.InspectionRoot`, `KingdomZombies.Proofs.Phase1`, `GodotPlugins.Game.Main`). Keep the Godot types' namespaces unchanged. The folders `foundation`, `inspection` and `proofs` already match them.

## Common Pitfalls

**P1. Historical producer replays break on core changes (biggest risk).** `EngineGeneratedTests.PrepareReplay` builds each historical Godot cohort with `BuildFixture(game: true)` and requires `build.Exit.ShouldBe(expected: 0)`. The cohorts are phase1-baseline (43 inputs), inspection03-08035ba (44), inspection26-lifecycle (46) and inspection23-final (57). The fixture copies the **current** core, multiplayer-abstractions, analyzers, root and game `.editorconfig` and `Directory.Build.*` [VERIFIED: EngineGeneratedTests.cs l.830-834 read]. The frozen historical sources use `using KingdomZombies.Core;` with:
- `FoundationSession`, `FoundationSnapshot`, `FoundationActorState`, `FoundationParticipantState`, `FoundationMovementCommand` (all 4 cohorts);
- `ContentPack` members `Category(string)`, `ExpectedPath`, `Load`, `Mappings(JsonElement)`, `MaxDocumentBytes`, `MaxResourceBytes`, `Paths(byte[]?)`, `ResourcePath(string)` (3 cohorts);
- `CharacterPresentation`, `AppearanceState` (inspection23-final);
- `SessionAdvertisement`, `IConnectionService`, `ConnectionPacket`, `IDiscoveryService`, `PlayerProfile`, `IIdentityService` from multiplayer-abstractions.

[VERIFIED: scan of engine-generated-spans.json snapshots]

Moving those types to sub-namespaces, removing those members, or applying the new rules or root style rules to historical game files makes `verification.engine` fail. **Do:**
- (a) In `PrepareReplay`, write the historical 4-line `root = true` game `.editorconfig` into the fixture. That blocks root rules, IDE0130, CA150x and the gating key for historical game files.
- (b) Add a fixture-only generated `global using` file listing the new core namespaces, or keep these types in the root `KingdomZombies.Core` namespace [ASSUMED: the fixture hook is feasible].
- (c) Keep a `ContentPack` facade with the listed static members, or adapt the fixture.

Spike this in the first plan.

**P2. Godot-visible surface must stay byte-identical.** `EngineGeneratedSyntax.cs` holds 442 baked permits, keyed by generated-file suffix and whole-file SHA-256. If any method with a marshallable signature, Variant field, property, signal, declaration order, namespace or class name of FoundationRoot, InspectionRoot, LifecycleFixture, Phase1 or ProofResource changes, the generated text changes. The strict build then fails with SCR0001/0007/0009/0011 inside generated files, and the cohort surface hashes fail. No tool re-derives the cohorts. **Check after every change to a Godot type:** sha256 the files under `game/.godot/mono/temp/obj/Debug/generated/Godot.SourceGenerators/` and compare with the `surfaces` in `docs/code/engine-generated-spans.json`. Moving private helper bodies out is safe only if the moved member was not itself a generated-listed method or field. FoundationRoot's 18 generated methods (`_Ready ... Capture`) and fields (`_lastDirection, _generation, _inputEvents, _remainder, _capture`) stay.

**P3. `current-replay.cjs` l.58 throws `historical input missing: <path>`** for any moved or deleted cohort file. The 57 historical inputs include `foundation/FoundationCoordinator.{Admission,GuestPublication,Lifetime}.cs`, `FoundationHud.cs`, `inspection/*Preview.cs`, `IdentityKit`, `InventoryLayouts` and `proofs/*`. The tool and `CurrentReplayTests` / `EngineGeneratedTests.ReplaySnapshotPaths` (`REPLAY_HISTORICAL_INPUTS`) must accept a removed input whose snapshot is kept. A full re-snapshot grows the spans registry to about 4.7-5 MB, under its `SpansSizeLimit = 8_000_000` [VERIFIED: RegisterValidator.cs read].

**P4. BuildFixture vs IDE0130.** `BuildFixture.CleanSource` declares `namespace KingdomZombies.Core;` and the game fixture writes it to `game/Subject.cs`, where the expected namespace is `KingdomZombies`. `engine.handwritten-partial` writes `game/proofs/companion/LifecycleFixture.cs` with `namespace KingdomZombies.Proofs`, expected `KingdomZombies.Proofs.Companion`. Both become IDE0130 errors when the rule reaches the game. Adapt them: put the game Subject in namespace `KingdomZombies`, and put the companion in `proofs/` with a different file name. The companion is also a second hand-written part of a Godot type, so SCR0013 must allow Godot partials across files while counting all parts. 18 call sites use `BuildFixture(game|tests: true)`.

**P5. Byte pins in the asset pipeline.** `asset-pipeline/content.cjs` l.346-347 pins bytes and sha256 of `foundation/FoundationRoot.cs` (25744, fc0fe19f...), `foundation/FoundationInput.cs` (3256) and `inspection/InspectionInput.cs` (2061). Keep FoundationInput.cs and InspectionInput.cs unchanged at their paths. Changing FoundationRoot.cs requires the support-stamp and identity closure (`node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author-documentation`, 13 files). `ui-kit.cjs` l.295 `THEME_FILES` names `InspectionRoot.cs`, `InspectionShell.cs` and `InspectionInput.cs`, and `runner.cjs` l.851 names `FoundationRoot.cs` and `core/RunProjections.cs`. Update both when files move.

**P6. Other traps.**
- `InternalsVisibleTo` exists only from core to `KingdomZombies.Phase1.Tests`.
- Rename the `Hud` alias in `FoundationHud.Live.cs`.
- MA0048 compares the file name up to its first dot, so `Type.Part.cs` passes today. After the refactor the file name must equal the type name.
- Source format: LF, no BOM, final newline, no tabs, no trailing whitespace (`SourceFileFormat.cs`).
- Windows paths over 260 characters already occur under fixture `.local/temp/build-<32hex>/` plus generated paths. Keep folder names short.
- Keep `HubResources.Keep` around every `ResourceLoader.Load` when splitting inspection types (engine defect; `HubResourceRetentionTests` scans for it).
- Future `[GeneratedRegex]` or `[LoggerMessage]` would need `partial`, which SCR0014 forbids. None exist today.

## Assumptions Log

| # | Claim | Section | Risk if wrong |
|---|---|---|---|
| A1 | Constructors count toward the 20-method limit (the creator's text; NDepend excludes them) | F2 | More splits than needed, or a rule mismatch with intent |
| A2 | Do not adopt NDepend's stateless-type skip; do skip interfaces | F2 | Static helper classes need splitting |
| A3 | A fixture-only global-using / historical `.editorconfig` in `PrepareReplay` keeps historical replays green | P1 | Core namespace moves blocked; folder plan must change |
| A4 | CA1506 on FoundationRoot counts generated-part coupling | F5 | FoundationRoot cannot reach 95 without a surface change |
| A5 | Sealing `Phase1` does not change generated output | F1 | Generated hash mismatch (P2) |

## Open Questions

1. **Historical replay strategy (P1).** Should core types used by historical sources stay in the root namespace, or should the fixture adapt? Recommendation: spike in plan 1 by moving `ContentPack` to `KingdomZombies.Core.Content` and running `verification/check.cjs --group engine`.
2. **Constructor counting and the stateless skip (A1, A2).** Record the final definition in the rule docs. The planner should flag it for the creator in the PR description.
3. **PascalCase namespace enforcement.** IDE0130 ignores case. Add an IDE1006 namespace naming rule, or rely on review? Recommendation: add the IDE1006 rule in the runtime section.

## Validation Architecture

| Property | Value |
|---|---|
| Framework | xunit.v3 4.0.2 on Microsoft Testing Platform, Shouldly; Roslyn 5.0.0 analyzer harness `AnalyzerVerifier` |
| Quick run | `node src/godot-game/tools/game-tests/check.cjs --tier 1` |
| Full suite | `node src/godot-game/tools/verification/check.cjs --phase 1`, then `game-tests/check.cjs --pr`, `--group phase07.headless`, `--group phase06.headless`, `--group lan-checks.network`, then the three binding `--check` commands |

| Rule | Behavior | Test | Exists? |
|---|---|---|---|
| SCR0013 | file/type 500, methods 20, fields 15 boundaries; generated and accessor exclusions; Godot multi-part sum | `Analyzers/SizeLimitAnalyzerTests.cs` [Tier 1] | Wave 0 |
| SCR0014 | partial allowed on GodotObject subclass and its container; rejected elsewhere; null GodotObject symbol | `Analyzers/PartialTypeAnalyzerTests.cs` | Wave 0 |
| SCR0015 | nested non-private rejected; private accepted; generated nested public skipped | `Analyzers/NestedTypeAnalyzerTests.cs` | Wave 0 |
| Gating | rules silent without `sebreiro_structure_rules = true` | in each file via the AnalyzerVerifier options parameter | Wave 0 |
| Consumer | 15 IDs, all Error + enabled | `AnalyzerSourceConsumerTests` (update list) | exists |
| Compile Remove | each listed path exists | new verification assertion | Wave 0 |
| IDE0130 / CA150x | runtime projects build clean | `basic.strict-build` | exists |

## Security Domain

Not applicable. This is a build-time refactor with no authentication, input surface or cryptography changes. Save formats, snapshots and the network protocol must stay byte-compatible, and the existing headless and LAN groups prove that.

## Sources

- In-repo, read this session: `src/godot-game/Directory.Build.props`, `Directory.Build.targets`, root and game `.editorconfig`, the three runtime csproj files, `tools/code-rules/{BodyLengthAnalyzer.cs, GeneratedSyntax.cs, AnalyzerReleases.Unshipped.md}`, `tests/verification/{RegisterValidator.cs, ExemptionValidator.cs, RuleMatrix.cs, AnalyzerVerifier.cs, BuildFixture.cs, EngineGeneratedTests.cs, Analyzers/AnalyzerSourceConsumerTests.cs}`, `tools/verification/{current-replay.cjs, ac08-bindings.cjs, asset-bindings.cjs, rebind-gates.cjs}`, `tools/asset-pipeline/content.cjs`, `docs/code/{register.json, engine-generated-spans.json}`, the Godot generated output.
- SDK: `C:/Program Files/dotnet/sdk/10.0.404/Sdks/Microsoft.NET.Sdk/targets/Microsoft.NET.Sdk.Analyzers.targets:137-141`.
- [CITED] https://learn.microsoft.com/dotnet/fundamentals/code-analysis/style-rules/ide0130 ; .../quality-rules/ca1502 ; .../ca1505 ; .../ca1506
- [CITED] https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/diagnostics/GD0001.html ; .../GD0002.html
- [CITED] https://raw.githubusercontent.com/godotengine/godot/master/editor/project_manager/project_dialog.cpp
- [CITED] https://www.ndepend.com/default-rules/webframe.html (ND1000-ND1002 CQLinq)
- Measurements: throwaway IDE0130 probe and solution builds with temporary `.editorconfig` edits, all reverted.

**Valid until:** about 30 days, or until the analyzer project, `.editorconfig` files or the engine-generated registry change.
