# Quick Task 261207-shh: Structure, code style and architecture review - Research

**Researched:** 2026-12-07
**Domain:** C#/.NET file and type organization, Godot 4.7 C# guidance, size and responsibility metrics
**Confidence:** HIGH for the guideline wording (every page was opened this session) and for the project rules (files read this session). MEDIUM for the quick counts (regular expressions, not a compiler).

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

**Scope**
- Analyze the game runtime C# only: `src/godot-game/core`, `src/godot-game/game` (root, `foundation`, `inspection`, `proofs`) and `src/godot-game/multiplayer-abstractions`, about 186 `.cs` files.
- `src/godot-game/tests/verification`, the `src/godot-game/tools/code-rules` analyzers and the Node tools are not analyzed as code. They are read only where the report evaluates the project's own rules.

**Depth of the improvement part**
- Prioritized findings with evidence, plus a proposed target folder tree and a list of the worst files and classes to split.
- No file-by-file move map.

**The project's own rules**
- Challenge them. Compare the 85-rule register, the 12 custom analyzers and `.editorconfig` with Microsoft and Godot guidelines.
- Name the rules that hurt readability and the rules that are missing (for example one type per file, namespace matches folder).

**Report location**
- A tracked page in `docs/code` (for example `docs/code/structure-review.md`), linked from the code index `docs/code/README.md`.
- It must pass the documentation checker.

**Report content**
- Three parts: what is good, what is bad, what to improve.
- Only useful information: no filler, nothing stated twice.
- Guidelines and standards come from web search and are cited with links.
- The goal the report serves: code that is easy to read and understand.

### Claude's Discretion
- The task changes no C# code, project files, analyzers or rules. It delivers the report only; refactoring is a later task.
- Exact file name of the report, its section order and how findings are prioritized.
- Which metrics to collect as evidence (files per folder, types per file, lines per file and per type, public members per type).

### Deferred Ideas (OUT OF SCOPE)
None listed in CONTEXT.md.
</user_constraints>

## Summary

Three findings change how the report must phrase the creator's complaints.

1. **"One type per file" is already a project rule and it passes.** `.editorconfig:118-119` reads `# One type per file, named after the file` / `dotnet_diagnostic.MA0048.severity = error` (register R-32, retained). The files still hold many types because the extra types are **nested** inside the file's one top-level type: 381 nested type declarations in 77 of the 186 files, none of the 186 files has two top-level types. MA0048 does not look at nested types, so the rule is met in letter and missed in purpose. The guideline the code breaks is the Framework Design Guidelines page on nested types, and no project rule covers it.
2. **No project rule requires the flat layout, but many checkers pin exact file paths.** No rule, analyzer or layout page asks for one folder per project. The cost of moving files comes from path lists: `EngineAccessPolicy.cs:1098-1101` grants engine access only to `"src/godot-game/game/foundation/" + type + ".cs"` in namespace `"KingdomZombies.Foundation"`, and 33 verification files, `required-cases.json` (all 186 paths) and `visibility-exemptions.json` (19 paths) name runtime files literally.
3. **Namespaces already match folders, because each project has exactly one folder and one namespace.** IDE0130 is not configured. A throwaway probe on the pinned SDK 10.0.404 showed how it behaves with this repository's lowercase folder names (see Pitfall 2).

The three-project split (core, multiplayer-abstractions, game) follows the dependency rule and is enforced by executable checks. The readability problems are inside each project: no sub-namespaces, feature names carried by file-name prefixes, nested types used as a grouping device, and no rule on file or type size.

**Primary recommendation:** the report should measure and challenge four things: nested types used outside their container, missing feature folders and sub-namespaces, missing type and file size limits, and the path-pinned checkers that make restructuring expensive.

## Guidelines and project status

Status words: **Enforced** (a build or test fails), **Partly**, **Missing**, **Contradicted**. Every guideline text below was read on the linked page this session.

### A. Files, folders, namespaces

| # | Guideline (verbatim where quoted) | Source | Mechanical check | Project status |
|---|---|---|---|---|
| A1 | "each type should be placed in its own file, and file names should reflect the name of the type within the file" | StyleCop SA1402, SA1649: https://github.com/DotNetAnalyzers/StyleCopAnalyzers/blob/master/documentation/SA1402.md | SA1402 + SA1649, or Meziantou MA0048 "File name must match type name" https://github.com/meziantou/Meziantou.Analyzer/blob/main/docs/Rules/MA0048.md | **Enforced** for top-level types: `.editorconfig:119`, R-32. Bypassed by nesting (A2). |
| A2 | "In general, nested types should be used sparingly." "DO NOT use public nested types as a logical grouping construct; use namespaces for this." "DO NOT use nested types if the type is likely to be referenced outside of the containing type." "If a type has a public constructor, it should probably not be nested." | Framework Design Guidelines, Nested Types: https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/nested-types | CA1034 "Nested types should not be visible" https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1034 fires only for externally visible types and exempts nested enums. Not enabled by default in .NET 10. | **Missing.** No rule on nested types. CA1034 would stay silent here because the nested types are `internal` or `private` (309 and 56 of 365 at the first nesting level). A custom check is needed: nested type referenced outside its container, or a cap on nested types per type. |
| A3 | "This style rule uses the folder structure of the project to enforce namespace naming requirements." Default option value `true`. | IDE0130: https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0130 | `dotnet_style_namespace_match_folder = true`, `dotnet_diagnostic.IDE0130.severity = error`. Command-line builds also need `<CompilerVisibleProperty Include="RootNamespace" />` and `<CompilerVisibleProperty Include="ProjectDir" />` (same page). | **Missing.** Not in `.editorconfig`; no `CompilerVisibleProperty` in the build files. Nothing fixes namespaces independently of folders: the three `.csproj` files set no `RootNamespace`. |
| A4 | Namespace template `<Company>.(<Product>\|<Technology>)[.<Feature>][.<Subnamespace>]` (the pipe is escaped only for this table). "Organize the hierarchy of namespaces around groups of related technologies." | Framework Design Guidelines, Names of Namespaces: https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/names-of-namespaces | IDE0130 once folders exist | **Missing.** One namespace per project: `KingdomZombies.Core` (80 files), `KingdomZombies.Foundation` (76), `KingdomZombies.Inspection` (15). The feature level lives in file-name prefixes: `RunCamp*` 29 files, `FoundationCamp*` 17, `FoundationInventory*` 7. |
| A5 | "groups of files organized by type, rather than purpose, tend to lack cohesion"; a feature folder holds "perhaps five to 15 items in it, all of which are closely related to one another." | Steve Smith, MSDN Magazine, September 2016 (Microsoft-published article, web-app context): https://learn.microsoft.com/en-us/archive/msdn-magazine/2016/september/asp-net-core-feature-slices-for-asp-net-core-mvc | Files per folder count | **Missing.** 80 and 76 files per folder. Godot gives the same advice for its own files (B3). |
| A6 | Small types beside a class: "By default, it allows delegates, enums, structs and interfaces to be placed together with a class." Parts of one partial type may share a file. | StyleCop SA1402 (same page as A1) | SA1402 `topLevelTypes` setting; MA0048 option `MA0048.only_validate_first_type` (default `false`) | **Stricter than StyleCop** at top level: MA0048 checks every top-level type. No recognized guideline opened this session allows several classes or records in one file. The Microsoft conventions page and the .NET runtime style page say nothing on types per file. |
| A7 | A partial type split over files is named `Type.Part.cs`: MA0048 cuts the file name at the first dot (`Sample.Tests.cs` is treated as `Sample`). | MA0048 page (A1) | MA0048 | **Enforced and used**: 12 types span several files (`RunCampDuty` 6, `FoundationCoordinator` 5, `RunCampDefinitions` 4). The split hides the size of the type, so size must be measured per type, not per file. |

### B. Godot (all pages are the Godot 4.7 documentation; the project pins `Godot.NET.Sdk/4.7.2` in `game/KingdomZombies.csproj:1`)

| # | Guideline | Source | Mechanical check | Project status |
|---|---|---|---|---|
| B1 | LF, UTF-8 without BOM, "4 spaces instead of tabs", "Consider breaking a line into several if it's longer than 100 characters", Allman braces, PascalCase for namespaces, types and members, camelCase for locals and parameters, `_` prefix for private fields, "Use explicit access modifiers", "Use properties instead of non-private fields", avoid unneeded `this.`. The page says it follows "C# version 12.0" and defers to the Microsoft conventions for the rest. | C# style guide: https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_style_guide.html | IDE0055, IDE1006, source checker | **Enforced** (R-03, R-05 to R-08, R-27 to R-29, SCR0011). Line limit is 120 (SCR0007), looser than Godot's 100. The page says nothing on files per type or folders. |
| B2 | "the class you wish to attach to your node should have the same name as the `.cs` file." | C# basics: https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_basics.html | MA0048 | **Enforced.** Any split of a node script must keep `Type.cs` for the attached class. |
| B3 | "group assets as close to scenes as possible"; "Use snake_case for folder and file names (with the exception of C# scripts)." | Project organization: https://docs.godotengine.org/en/4.7/tutorials/best_practices/project_organization.html | None official | **Partly.** Existing folders are single lowercase words (`foundation`, `inspection`, `proofs`). `game/foundation` holds 76 C# files in one folder. |
| B4 | "If at all possible, you should design scenes to have no dependencies." "Scripts and scenes, as extensions of engine classes, should abide by *all* OOP principles." (the page lists SOLID with single responsibility) | Scene organization: https://docs.godotengine.org/en/4.7/tutorials/best_practices/scene_organization.html | None | **Review only.** The qualitative checklist (`docs/code/review-checklist.md`, "Names, cohesion, API need") is still Pending. |
| B5 | "Godot provides more lightweight objects for creating APIs which nodes use." (Object, RefCounted, Resource instead of a node for everything) | Node alternatives: https://docs.godotengine.org/en/4.7/tutorials/best_practices/node_alternatives.html | Type boundary scan | **Enforced and exceeded.** No file in core or multiplayer-abstractions imports Godot; in `game`, 48 of 99 files do. R-58, R-59 (`TypeBoundaryScanner`) and `EngineAccessPolicy` enforce it. |
| B6 | Autoload problems: "one object is now responsible for all objects' data"; use one when it is "managing its own information and not invading the data of other objects". | Autoloads versus regular nodes: https://docs.godotengine.org/en/4.7/tutorials/best_practices/autoloads_versus_regular_nodes.html | `[autoload]` section in `project.godot` | **Met.** `game/project.godot` has no `[autoload]` section. |
| B7 | Community, not official: state is kept apart from presentation; each node that needs state gets a state machine ("logic block") and the view binds to it. | Chickensoft GameDemo README: https://github.com/chickensoft-games/GameDemo | None | **Same direction** as the project's core/game split. The longer Chickensoft article "Enjoyable Game Architecture" returned 404 to the fetch tool and was not read. |

### C. Single responsibility and size

| # | Guideline or threshold | Source | Kind | Project status |
|---|---|---|---|---|
| C1 | "each software module should have one and only one reason to change"; "Gather together the things that change for the same reasons. Separate those things that change for different reasons."; "This principle is about people." | Robert C. Martin, 8 May 2014: https://blog.cleancoder.com/uncle-bob/2014/05/08/SingleReponsibilityPrinciple.html | Principle, not measurable | **Review only** (R-63, R-81 qualitative parts, Pending). |
| C2 | "DO ensure that each type is a well-defined set of related members, not just a random collection of unrelated functionality." | Framework Design Guidelines, type design: https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/type | Principle | **Review only.** |
| C3 | Cyclomatic complexity of a method more than 25 | CA1502: https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1502 | Official default threshold | **Missing** (see note below). |
| C4 | Maintainability index less than 10. Ranges: 20-100 green "good maintainability", 10-19 yellow, 0-9 red. | CA1505: https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1505 and https://learn.microsoft.com/en-us/visualstudio/code-quality/code-metrics-values | Official default threshold | **Missing.** |
| C5 | Class coupling: 95 unique type references for a type, 40 for other symbols | CA1506: https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1506 | Official default threshold | **Missing.** |
| C6 | "A type is five or more levels deep in its inheritance hierarchy." | CA1501: https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1501 | Official default threshold | **Missing**; low value here because classes are sealed by default (R-31). |
| C7 | Method length: `MA0051.maximum_lines_per_method = 60`, `MA0051.maximum_statements_per_method = 40` (values shown on the rule page) | MA0051: https://github.com/meziantou/Meziantou.Analyzer/blob/main/docs/Rules/MA0051.md | Analyzer vendor value | **Enforced** by the custom SCR0006: `BodyLengthAnalyzer.cs:44` `private const int MaxLines = 60;`, counting blank lines. MA0051 itself is off (`.editorconfig:131-132`); the 40-statement limit is not carried over. |
| C8 | Type size: more than 200 lines of code, more than 20 methods, more than 15 fields; method with 8 or more parameters | NDepend default rules: https://www.ndepend.com/default-rules/NDepend-Rules-Explorer.html?ruleid=ND1000 | Tool vendor default, not a standard | **Missing.** No rule limits file length, type length or member count. 57 files exceed 400 lines, 11 exceed 1000, the largest is `core/ContentPack.cs` at 3455. |

C3 to C6 are all "Enabled by default in .NET 10: No" on their pages. The SDK file `analysislevel_10_recommended.globalconfig` (10.0.404) contains no entry for CA1501, CA1502, CA1505, CA1506 or CA1034, so `Directory.Build.props:10` `<AnalysisLevel>10.0-recommended</AnalysisLevel>` does not turn them on. Thresholds are set in an `AdditionalFiles` text file named `CodeMetricsConfig.txt` with lines such as `CA1502: 10` or `CA1505(Type): 15` (CA1502 and CA1505 pages).

Microsoft publishes no threshold for file length, type length or member count. Numbers such as "a class should fit on one screen" or "methods of 20 lines" have no source opened this session; the report must label any such number as folklore or cite the tool it came from.

### D. C# style baseline

Sources: Microsoft "Common C# code conventions" https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions, "Identifier names" https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/identifier-names, and the .NET runtime C# coding style https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/coding-style.md. The Microsoft page states the conventions are "an example of common C# conventions, and not an authoritative list" and "You can take our conventions as-is, or modify them to suit your team's needs."

**Agrees and is enforced:** file-scoped namespaces (IDE0161, R-11); usings outside the namespace, `System` first (IDE0065, SCR0010); four spaces, Allman braces (IDE0055); braces always (IDE0011; stricter than runtime rule 18); `_camelCase` private fields and PascalCase constants (IDE1006); no `this.` (SCR0011; runtime rule 4 "We avoid `this.` unless absolutely necessary"); `var` only when the type is apparent (IDE0007, IDE0008; runtime rule 10); collection expressions (IDE0300 family); internal and private types sealed (CA1852, MA0053; runtime rule 19); XML comments on public members (CS1591).

**Differs from the mainstream guideline** (candidates for the "rules that hurt readability" part):

| Project rule | What it requires (quoted from the analyzer) | Mainstream position | Assessment for the report |
|---|---|---|---|
| R-38, SCR0001 `NamedArgumentAnalyzer.cs:10` | "every argument at every call site is named" except params, extension receivers, attribute, indexer and delegate arguments | Microsoft presents named arguments as a tool for ambiguous calls: "it makes sense to use named arguments to disambiguate the two" https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/named-and-optional-arguments. None of the three style pages mandates them. | Strongest candidate. It produces `Math.Min(val1: total, val2: ...)` and `ids.Add(item: structure.Id)` (`core/RunCampSites.cs:345,553`); five such BCL patterns alone occur 560 times in `core`. Lines grow and wrap, which interacts with the 120-column and 60-line limits. |
| R-23, R-24, SCR0003 | "no primary constructor on a class or struct, and no positional record class or record struct" | Microsoft conventions show both forms (`public record Person(string FirstName, string LastName);`); runtime rule 20 regulates primary constructor parameters instead of banning them. | 189 nested records are written with explicit members; the report should measure how much DTO code this adds. |
| R-36, SCR0002 | "no comment inside a member body" | Microsoft: "Place the comment on a separate line, not at the end of a line of code." Comments inside bodies are normal. | Removes the place where a non-obvious step can be explained; pushes toward extra tiny methods or no explanation. |
| R-33, SCR0008 `MemberOrderAnalyzer.cs:9` | "members are ordered by access first, then by kind"; "Nested types come last, whatever their access" | Runtime rule 15: "Fields should be specified at the top within type declarations." StyleCop SA1201 orders by kind first https://github.com/DotNetAnalyzers/StyleCopAnalyzers/blob/master/documentation/SA1201.md | Private fields and constants sit after public methods, so the state of a class is not visible at its top. In a 1000-line file the nested DTOs are at the very end. |
| R-09, SCR0009 | continuation lines "indented 8 spaces" | Microsoft: "indent them one tab stop (four spaces)." | Minor; costs width together with named arguments. |
| R-27 | static private fields use `_camelCase` | Runtime and Microsoft use `s_`; Microsoft adds that `s_` "isn't the default Visual Studio behavior, nor part of the Framework design guidelines". | Not a problem; do not report. |
| R-26, SCR0005 | "no null-forgiving operator anywhere" | No opened guideline covers it. | Neutral; do not report. |

### E. Architecture

| Guideline | Source | Project status |
|---|---|---|
| "The overriding rule that makes this architecture work is The Dependency Rule. This rule says that source code dependencies can only point inwards. Nothing in an inner circle can know anything at all about something in an outer circle." "Typically the data that crosses the boundaries is simple data structures." | Robert C. Martin, 13 August 2012: https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html | **Enforced.** `tools/verification/projects.json` allows core and multiplayer-abstractions no project reference and lets `game` reference both; `TypeBoundaryScanner` checks compiled types (R-55 to R-62); `DisableTransitiveProjectReferences` (R-53); banned symbols keep time, randomness and service location explicit (R-39 to R-42, R-60). |

The dependency rule is enforced only between assemblies. Inside `KingdomZombies.Core` there is one namespace and every type is `internal`, so nothing limits coupling between features (camp, combat, inventory, snapshot). Sub-namespaces per feature (A4) are the precondition for any later inner boundary check.

## The twelve custom analyzers (`src/godot-game/tools/code-rules`)

| ID | Analyzer | Enforces | Register |
|---|---|---|---|
| SCR0001 | `NamedArgumentAnalyzer` | Every argument named (see D) | R-38 |
| SCR0002 | `BodyCommentAnalyzer` | No comment inside a member body | R-36 |
| SCR0003 | `PrimaryConstructorAnalyzer` | No primary constructors, no positional records | R-23, R-24 |
| SCR0004 | `RegionDirectiveAnalyzer` | No `#region` | R-25 |
| SCR0005 | `NullForgivingAnalyzer` | No `!` operator | R-26 |
| SCR0006 | `BodyLengthAnalyzer` | Member body of at most 60 lines, blank lines counted; local functions also count toward the parent | R-37 |
| SCR0007 | `LineLengthAnalyzer` | Line of at most 120 characters | R-10 |
| SCR0008 | `MemberOrderAnalyzer` | Access first, then kind; nested types last | R-33 |
| SCR0009 | `ContinuationIndentAnalyzer` | Continuation lines indented 8 spaces | R-09 |
| SCR0010 | `UsingOrderAnalyzer` | `System` first, then alphabetical | R-14 |
| SCR0011 | `ThisQualificationAnalyzer` | No `this.` | R-28 |
| SCR0012 | `LocalNewDeclarationAnalyzer` | `var x = new Foo();`, never `Foo x = new();` | R-18 |

All twelve work on syntax inside one file. None looks at file size, type size, nesting, folders or namespaces. Of the 85 register rules, 6 are inapplicable (R-43, R-57, R-76, R-79, R-80, R-85); the rest come from a web back end (LangProj) and were retained or adapted. The register has no rule for folder structure, sub-namespaces, nested types or type size.

## Project rules the report will challenge

| Rule or checker | File | Effect on the three complaints |
|---|---|---|
| R-32, MA0048 at error | `.editorconfig:118-119` | Top-level only. Together with R-34 (types internal unless registered) it leaves nesting as the cheap way to add a DTO, enum or state record without a new file. |
| Engine access allow-list | `tests/verification/EngineAccessPolicy.cs:1098-1101`: `"src/godot-game/game/foundation/" + type + ".cs"`, `"KingdomZombies.Foundation"`, `TypeDeclarationSyntax>().Count() == 1` | Hard-codes the flat folder, the single namespace and "not nested" for every engine-touching type. Moving a file into a subfolder or sub-namespace revokes its engine permission until the policy is edited. |
| Public type registry (R-34) | `docs/code/visibility-exemptions.json` (19 exact paths), `tests/verification/ArchitecturePolicy.cs:22-47` | Path and namespace of every public type are pinned twice. |
| Linked source list | `tests/verification/FoundationLinkedSources.cs` (47 paths) | The proof project compiles `game/foundation` files by literal path. |
| Case catalog | `tools/verification/required-cases.json` | Names all 186 runtime files (467 mentions), with hashes for some. |
| Compile exclusion | `game/KingdomZombies.csproj:15` `<Compile Remove="foundation/FoundationAutomation.cs;foundation/FoundationNativeRegression.cs" />` | Two more literal paths. |
| Layout policy | `docs/architecture/repository-layout.md` | Covers the workspace level only. It says nothing about folders inside a project, so it neither requires nor forbids subfolders. |

In total 33 verification C# files and 15 tool files name runtime source paths. The report should state this as the real cost of the restructuring and recommend that path pins be derived from one manifest or from namespaces before files move.

## Quick counts (regular expressions over the 186 scoped files; approximate)

| Measure | Value |
|---|---|
| Files per folder | core 80, game/foundation 76, game/inspection 15, multiplayer-abstractions 7, game/proofs 6, game root 2 |
| Namespaces | exactly one per folder; the 2 game root files declare none |
| Files with two or more top-level types | 0 |
| Files with nested types | 77, holding 381 nested declarations (365 at the first level: 189 records, 125 classes, 33 enums, 17 record structs, 1 interface) |
| First-level nested types referenced as `Outer.Nested` from another type's file | 186 of 365 |
| Worst nesting | `core/RunSnapshotDocument.cs` 39 nested types; `core/RunItemActions.cs` 17 (14 used outside); `game/foundation/FoundationCampCueState.cs` 17 in 1861 lines |
| File length | over 200 lines: 106; over 400: 57; over 600: 34; over 1000: 11 |
| Largest files | `core/ContentPack.cs` 3455; `game/inspection/WorldPreview.cs` 2123; `game/inspection/CharacterPreview.cs` 2059; `game/foundation/FoundationCampCueState.cs` 1861 |
| Types split over several files | 12 |

## Common Pitfalls

### Pitfall 1: Reporting "several classes per file" as a missing one-type-per-file rule
**What goes wrong:** the report recommends MA0048 or SA1402, which is already on and green.
**How to avoid:** name the finding "nested types used as a grouping construct and referenced outside their container" and cite the nested-types guideline (A2). Recommend a check MA0048 and CA1034 cannot give.

### Pitfall 2: Recommending IDE0130 without the folder-name facts
Probe on SDK 10.0.404 (throwaway project, `RootNamespace` `Kz.Core`, IDE0130 at warning, both `CompilerVisibleProperty` items):

| Folder | Namespace in file | Result |
|---|---|---|
| `camp/` | `Kz.Core.Camp` | accepted (case is ignored) |
| `camp/` | `Kz.Core` | `warning IDE0130: Namespace "Kz.Core" does not match folder structure, expected "Kz.Core.camp"` |
| `Items/` | `Kz.Core` | `warning IDE0130 ... expected "Kz.Core.Items"` |
| `camp_economy/` | `Kz.Core.CampEconomy` | `warning IDE0130 ... expected "Kz.Core.camp_economy"` |
| `camp-economy/` | `Kz.Core.CampEconomy` or `Kz.Core` | no diagnostic at all (the rule is silent for a folder that is not an identifier) |

**How to avoid:** propose single-word lowercase folder names (`camp`, `combat`, `inventory`), which satisfy Godot's folder guidance (B3), the existing repository style and IDE0130 with PascalCase namespaces. A kebab-case folder silently escapes the rule; a snake_case folder forces a snake_case namespace.

### Pitfall 3: Measuring size per file
Twelve types are split into `Type.Part.cs` files, so a per-file count understates the largest types (for example `RunCampDuty` in 6 files). Sum partial parts before ranking types.

### Pitfall 4: Presenting vendor numbers as standards
Only CA1501, CA1502, CA1505 and CA1506 have Microsoft-documented default thresholds. MA0051 and NDepend numbers are tool defaults. State the origin beside each number.

### Pitfall 5: Treating the folder move as cheap
See "Project rules the report will challenge". The improvement part should order the work: first make checkers path-independent, then add folders and sub-namespaces, then enable IDE0130, then split types.

## Assumptions Log

| # | Claim | Section | Risk if wrong |
|---|---|---|---|
| A1 | MA0048 ignores nested types. Basis: the rule page does not say; the repository holds 381 nested types with the rule at error and STATE.md records passing checks. | Summary, A1 | Low. If it did check them the build would already fail. |
| A2 | Enabling IDE0130 today would report nothing in the three runtime projects. Basis: one namespace per folder matches the default root namespace; inferred from the probe, not run on the real projects. | A3 | Low. A later step can confirm with one build. |
| A3 | CA1501, CA1502, CA1505 and CA1506 can be enabled with `dotnet_diagnostic.<id>.severity` on SDK 10.0.404. Basis: rule pages; not tried. | C3-C6 | Medium for a later enforcement task; none for the report. |
| A4 | Godot handles a node script class split into `Type.Part.cs` partial files. Not checked whether `FoundationCoordinator` (5 files) is an attached script. | B2, A7 | Medium. Check before recommending partial splits for node scripts. |
| A5 | The counts are regular-expression counts and may be off by a few declarations (for example types nested deeper than one level, or multi-line declarations). | Quick counts | Low. The report step measures again. |

## Open Questions (RESOLVED)

1. **Should the report recommend dropping SCR0001 (named arguments) or narrowing it?**
   - Known: no mainstream guideline mandates it; Microsoft recommends it for ambiguous calls.
   - Unclear: the creator inherited it on purpose from LangProj.
   - Recommendation: present it as the top "rule that hurts readability", with a narrowed alternative (name arguments only for literals and for adjacent parameters of the same type), and leave the decision to the creator.
2. **Which metric tool does the measuring step use?**
   - Known: the code metrics page names the `Microsoft.CodeAnalysis.Metrics` package; the how-to page was not opened. Enabling CA metric rules needs edits to tracked files, which this task forbids.
   - Recommendation: measure with a script (lines per file, lines per type with partial parts summed, members per type, nested types per type, outside references to nested types). Recommend the CA rules as a later enforcement step.

## Environment Availability

| Dependency | Required by | Available | Version |
|---|---|---|---|
| .NET SDK | optional metric or analyzer probes | yes | 10.0.404 (matches `src/godot-game/global.json`) |
| Node.js | counting scripts | yes | v24.22.1 |

## Validation

The deliverable is one Markdown page in `docs/code`. Its only gate is the documentation checker (`src/godot-game/tests/verification/DocumentationValidator.cs`) plus the source-format rules R-02 to R-06 (UTF-8, LF, no tabs, no trailing whitespace, final newline). Link rules are stated in `docs/code/README.md`: exact-case relative paths and lowercase heading slugs. The run command is in `docs/workflow/verification.md`, which was not opened this session.

## Security Domain

Not applicable: the task writes a documentation page and changes no code, configuration or dependency.

## Sources

### Official (opened this session)
- Microsoft, Common C# code conventions - https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions
- Microsoft, Identifier names - https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/identifier-names
- Microsoft, Named and optional arguments - https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/named-and-optional-arguments
- .NET runtime, C# coding style - https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/coding-style.md (rules 15, 19 and 20 were returned partly paraphrased by the fetch tool)
- Microsoft, IDE0130 - https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0130
- Microsoft, CA1034, CA1501, CA1502, CA1505, CA1506 - https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1034 (and `ca1501`, `ca1502`, `ca1505`, `ca1506` under the same path)
- Microsoft, code metrics values - https://learn.microsoft.com/en-us/visualstudio/code-quality/code-metrics-values
- Framework Design Guidelines (2nd edition reprint; the pages warn that some content may be out of date): nested types https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/nested-types, names of namespaces https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/names-of-namespaces, type design https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/type
- Godot 4.7 documentation: C# style guide, C# basics, project organization, scene organization, node alternatives, autoloads versus regular nodes (URLs in table B)

### Analyzer vendors (rule documentation, opened this session)
- StyleCop Analyzers SA1402, SA1649, SA1201 - https://github.com/DotNetAnalyzers/StyleCopAnalyzers/tree/master/documentation
- Meziantou.Analyzer MA0048, MA0051 - https://github.com/meziantou/Meziantou.Analyzer/tree/main/docs/Rules (the project pins version 3.0.312)
- NDepend default rules - https://www.ndepend.com/default-rules/NDepend-Rules-Explorer.html?ruleid=ND1000 (tool vendor; only the first part of a very long page was read)

### Named authors
- Robert C. Martin, The Single Responsibility Principle, 2014 - https://blog.cleancoder.com/uncle-bob/2014/05/08/SingleReponsibilityPrinciple.html
- Robert C. Martin, The Clean Architecture, 2012 - https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html
- Steve Smith, Feature Slices for ASP.NET Core MVC, MSDN Magazine 2016 - URL in A5 (web-application context; the argument about cohesion is general)

### Community
- Chickensoft GameDemo README - https://github.com/chickensoft-games/GameDemo (community, opinionated; does not name a Godot version)

### Not confirmed
- Chickensoft "Enjoyable Game Architecture" article (`chickensoft.games/blog/game-architecture`): HTTP 404 to the fetch tool. Do not quote it.
- SonarQube C# size rules (S104 file length, S138 method length): the rule pages could not be opened. A community thread gives 80 lines for S138; no default was confirmed for S104. Do not cite these numbers.
- Alistair Cockburn's ports-and-adapters article was not opened; the dependency rule is cited from Martin only.

## Metadata

- Search providers: all optional providers are off in `.planning/config.json`, so the built-in WebFetch and WebSearch were used directly; nothing was cached in the research store.
- Project files read: `.editorconfig`, `docs/code/README.md`, `rule-matrix.md`, `review.md`, `review-checklist.md`, `register.json` (all 85 rows summarized by script), `visibility-exemptions.json`, the build files, `BannedSymbols.txt`, the twelve analyzers' summaries, `EngineAccessPolicy.cs:1085-1125`, `SourceFileFormat.cs:1-110`, `projects.json`, the three runtime `.csproj` files, the architecture index, boundaries, layout policy and three decision pages.
- Research date: 2026-12-07. Valid until the pinned Godot, SDK or analyzer versions change.
