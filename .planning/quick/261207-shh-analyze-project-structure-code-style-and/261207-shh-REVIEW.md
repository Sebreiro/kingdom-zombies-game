---
phase: quick-261207-shh
reviewed: 2026-12-07T22:34:22Z
depth: standard
files_reviewed: 4
files_reviewed_list:
  - docs/code/structure-review.md
  - docs/code/README.md
  - src/godot-game/tools/verification/required-cases.json
  - src/godot-game/tools/gameplay-checks/required-cases.json
findings:
  critical: 1
  warning: 6
  info: 11
  total: 18
  necessity: 0
status: issues_found
---

# Quick task 261207-shh: Code Review Report

**Reviewed:** 2026-12-07T22:34:22Z
**Depth:** standard
**Files Reviewed:** 4
**Status:** issues_found

## Summary

The deliverable is a Markdown report, so a defect here is a statement that is false, unsupported, contradictory or misleading. I checked the page against the tree at `HEAD` (runtime C# identical to `13a969f0`) with my own counting script (comments, strings and preprocessor lines blanked, brace matching, no compiler), with direct reads of the analyzers, checkers and configuration files, and against the research file for citations.

The measured facts are sound. Of about ninety concrete claims checked, all file, line, type, member and nested-type counts reproduce exactly or within three units. Every external URL and every quoted guideline sentence is in the research file, vendor numbers are labelled as tool defaults, and nothing from the research's "Not confirmed" list is cited. All twelve relative links resolve to tracked files with exact case.

The defects are in the "What to improve" part. One statement in the order of work contradicts the page's own finding about the game project's `.editorconfig` and would make steps 3 and 5 silently ineffective for 99 of the 186 files. The pin table and the pin count that size step 1 are incomplete and overcounted. Steps 1, 2 and 4 understate their cost, because step 1 treats only path pins while the later steps also break namespace, type-name and member-name pins.

The two `required-cases.json` diffs are clean: one new source row for the page, one `sourceSetSha256` and six `repositorySha256` values, nothing else. The index row in `docs/code/README.md` matches the two-column table of that file.

Project context: the worktree has no `CLAUDE.md`; `AGENTS.md` was applied. No `.claude/skills` or `.agents/skills` folder exists. The necessity rubric was read; it applies to executable code, none of which is in scope, so `necessity` is 0.

## Narrative Findings (AI reviewer)

## Critical Issues

### CR-01: "The configuration of the game folder is independent of this order" is false by the page's own finding

**File:** `docs/code/structure-review.md:250` (with lines 222, 224, 226, 246, 248)
**Claim:** "The configuration of the game folder is independent of this order."
**Repository:** `src/godot-game/game/.editorconfig` line 1 is `root = true` and the file has no `[*.cs]` section. Line 226 of the page concludes from this that the `[*.cs]` lines of the root `.editorconfig` do not apply to the 99 files of the game project. Step 3 (line 246) enables IDE0130 through the two settings given on line 222, and step 5 adds the CA1502, CA1505 and CA1506 lines of line 224. All of these are `.editorconfig` settings. Placed in the root file, they do not reach the game project, which holds 10 of the 21 proposed subfolders (`foundation` 8, `inspection` 2; `core` has 11). A reader who follows the order and defers the game file gets no IDE0130 diagnostic for any file under `game/`, with no error to show it.
**Fix:** Replace line 250 with: "Steps 3 and 5 depend on the configuration of the game folder: their `.editorconfig` settings reach the game project only after its `root = true` line is removed or the same settings are written into that file. Correct it before step 3. Earlier is cheaper, because every file written before the correction can add diagnostics to it." Add to the IDE0130 row on line 222: "In the game project the two settings apply only after the correction described under 'Configured rules that do not reach the game project'."

## Warnings

### WR-01: "A part file or a nested type therefore gets no engine access" is contradicted by the same checker

**File:** `docs/code/structure-review.md:236`
**Claim:** "A part file or a nested type therefore gets no engine access. A second list names file, type and member."
**Repository:** The second list (`_presenters`, `EngineAccessPolicy.cs:127`, used by `Presenter` at lines 1135-1147) grants access exactly to such members. Its 476 entries name 35 files, of which 9 are part files (`FoundationHud.Live.cs`, `FoundationInventoryWorkspace.Layout.cs`, `.Input.cs`, `.External.cs`, `FoundationCampCopy.Load.cs`, `FoundationCampAudio.Player.cs`, `FoundationCampWindow.Food.cs`, `.People.cs`, `.Main.cs`), and 25 entries name the nested type `KingdomZombies.Inspection.IdentityKit.ResourceView`. The folder rule also needs the type name and member name in `_production`, `_inspection` or `_adapters` (lines 90-126), which the cell does not say.
**Fix:** "Under the three folder rules a member may call the engine only when its file is `foundation/`, `inspection/` or `proofs/` plus the type name and `.cs`, the namespace is the single namespace of that folder, the type is not nested, and the type and member are in the rule's list. A part file or a nested type gets engine access only through a second list of 476 entries, each naming file, full type name and member signature."

### WR-02: The count of files that pin a runtime path is overcounted

**File:** `docs/code/structure-review.md:243`
**Claim:** "35 C# files of the verification project and 16 `.cjs` and `.json` files under `src/godot-game/tools` contain the path of a runtime file."
**Repository:** A file contains the literal path of one of the 186 runtime files (adjacent string literals joined) in 27 of 192 verification `.cs` files and 12 of 115 tool `.cjs`/`.json` files. The page's numbers reproduce only with a pattern that accepts any text `src/godot-game/(core|game|multiplayer-abstractions)/….cs` (36 and 16). That pattern also matches the prefix of `.csproj` paths (`src/godot-game/game/KingdomZombies.cs` in `PinsTests.cs`, `PinEdgeTests.cs`, `ProjectEvaluator.cs`, `DocumentationProjectTests.cs`, `bootstrap.cjs`, `projects.json`, `repository-layout.test.cjs`, `export-profile.cjs`) and invented fixture names (`src/godot-game/core/Subject.cs` in `BoundaryFixture.cs`, `EnforcementTests.cs`, `GraphTests.cs`, `TestMethodNameTests.cs`, `BuildFixture.cs`). Nine verification files and four tool files are counted without naming any runtime file. The research file gives a third pair, 33 and 15. The method note on line 360 does not say how the number was counted.
**Fix:** "In all, 27 C# files of the verification project and 12 `.cjs` and `.json` files under `src/godot-game/tools` contain the full path of a runtime file." Add the counting rule to line 360.

### WR-03: The pin table misses pins that the target trees break

**File:** `docs/code/structure-review.md:232-241`
**Claim:** "each move breaks one of the pins in the table"; row FoundationLinkedSources: "The runtime files that the proof project compiles, each by its path."
**Repository:**
- `src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj` holds the 47 `<Compile Include="../../game/foundation/….cs" Link="…" />` items (line 10 onward). This is the list the proof project really compiles; `FoundationLinkedSources.cs` describes itself as an independent enumeration of it (its line 6). The target tree moves almost all 41 `game/foundation` paths, so both files change, and the table names one.
- `docs/code/register.json` names `src/godot-game/core/SnapshotCodec.cs` 10 times and `docs/code/rule-matrix.md` 6 times; `docs/code/review.md` once. The core tree moves that file to `core/snapshot/`.
- `src/godot-game/game/proofs/ProofResource.tres` line 3 attaches `res://proofs/ProofResource.cs`. The row "Script paths in `.tscn` scenes" counts scenes only. The tree does not move this file, so the effect is on the count, not on the plan.
- The `Compile Remove` row: an MSBuild `Remove` of a path that matches nothing is not an error. The tree moves both files to `foundation/automation/`, so the pin does not break, it stops working, and the two debug-only files enter release builds. I found no check that detects this (searched `tests/verification/*.cs` and the tool scripts for `Compile Remove` and the two file names); I did not prove that none exists.
**Fix:** Add a row "Compile items of KingdomZombies.Phase1.Tests.csproj | The same 47 files, each as a relative path with a `Link` name | 47 paths". Add a row for the rule register and rule matrix (proof subject paths). Change the last row to "Script paths in `.tscn` scenes and `.tres` resources | 6 files, 5 scripts". Add to the `Compile Remove` row: "A path that matches no file is not an error, so a moved file silently returns to release builds."

### WR-04: Step 1 removes path pins only, but steps 2 and 4 also break namespace, type-name and member-name pins

**File:** `docs/code/structure-review.md:232, 243, 245, 247`
**Claim:** "Make the checkers independent of file paths. Every later step moves or renames files" and "The pins should come from one manifest, or from namespaces, before any file moves."
**Repository:** Step 2 changes the namespace of most types, and step 4 changes type names and moves members.
- `EngineAccessPolicy.cs:1098-1118` compares the namespace with `"KingdomZombies.Foundation"`, `"KingdomZombies.Inspection"` and `"KingdomZombies.Proofs"`. Under the target tree all 24 `game/foundation` files of the presenter list and `WorldPreview` and `CharacterPreview` get a new namespace: 310 of the 476 entries carry a full type name that changes.
- `docs/code/visibility-exemptions.json` pins full type names. Eight of the nine public `core` types change namespace in the target tree (`AppearanceState`, `CharacterPresentation`, `ContentPack`, `FoundationMovementCommand`, `FoundationActorState`, `FoundationSession`, `FoundationParticipantState`, `FoundationSnapshot`; only `ProofValue` stays).
- The presenter list names type and member signature for four of the types proposed for a split: `FoundationInventoryWorkspace` 56 entries, `CharacterPreview` 44, `WorldPreview` 42, `FoundationCampWindow` 34, together 176 of 476. Each member that moves to a new type needs its entry rewritten. Line 247 states no such cost.
- "Or from namespaces" is not a remedy for step 2: a pin derived from the namespace breaks when step 2 changes the namespace.
**Fix:** Retitle step 1 "Make the checkers independent of file paths, and give the namespace, type and member pins one manifest that the later steps edit". Add to step 2: "It changes the namespace of every moved type, so the namespace comparisons in EngineAccessPolicy, the full type names in its second list (310 of 476 entries) and in visibility-exemptions.json (8 of the 9 public `core` types) change with it." Add to step 4: "Four of the reviewed types hold 176 of the 476 entries of the engine access list; every member that moves needs its entry rewritten." Drop "or from namespaces".

### WR-05: "A move changes no type, so it can be reviewed as a move" omits the edits a sub-namespace forces on other files

**File:** `docs/code/structure-review.md:245`
**Claim:** "Add the folders and sub-namespaces of the target trees. A move changes no type, so it can be reviewed as a move."
**Repository:** A type in `KingdomZombies.Core.Camp` no longer sees a type in `KingdomZombies.Core.Population` without a `using` directive. `RunPopulation.Survivor` alone is named in 40 files outside `RunPopulation` (the page's own line 80). Consumers outside `core` are touched as well: 33 runtime files of the game project and 85 of the 192 verification files have a `using` of `KingdomZombies.Core`, and 18 runtime and 36 verification files one of `KingdomZombies.Foundation`. The 34 `using` alias directives and 6 `using static` directives carry full names (for example `using Art = KingdomZombies.Foundation.FoundationCampCueState.Art;` in `FoundationCampWorld.cs:10`). In `core`, IDE0005 (unused `using`) and SCR0010 (`using` order) are errors, so each added line has to be exact. So the step is a move plus `using` edits in most files of the three projects and in a large part of the test project.
**Fix:** "Add the folders and sub-namespaces of the target trees. No type body changes, but a sibling namespace is not visible without a `using` directive: most runtime files and the verification files that use the moved types (85 of 192 import `KingdomZombies.Core` today) get new `using` lines, and the 34 alias and 6 `using static` directives get new full names. The types split in step 4 need a folder to land in."

### WR-06: The cost given for SCR0009 measures other rules

**File:** `docs/code/structure-review.md:213`
**Claim:** Column "Cost measured here" for SCR0009: "7385 lines, 11.2% of all, are longer than the 100 characters that Godot's guide suggests."
**Repository:** The count is right (7385 of 66033 lines exceed 100 characters; none exceeds 120). It measures the 120-character limit of SCR0007 (R-10), which permits those lines, and the width added by SCR0001. It does not show what the 8-space continuation indent contributes: no line was counted that would fit, or would not wrap, with a 4-space continuation. The narrower option "Indent by four" is therefore offered without a measured benefit. SCR0007 itself is absent from the section, although line 12 names its limit as the one difference from Godot's guide.
**Fix:** Either measure the indent (lines of 101 to 104 characters that are continuation lines, or wrapped statements that fit on fewer lines at 4 spaces) or word the cell as: "Not measured separately. 7385 lines, 11.2% of all, exceed the 100 characters of Godot's guide; SCR0007 allows 120, SCR0001 lengthens calls, and SCR0009 starts each continuation line four columns further right than Microsoft's convention."

## Info

### IN-01: Three names given as members are nested classes

**File:** `docs/code/structure-review.md:113` (with line 109)
**Issue:** Line 109 says the table names members and that a dotted name is a member of a nested class. `Gather.Trip`, `Haul.Trip` and `Hunt.Trip` are `private sealed class Trip` (`RunCampDuty.Gather.cs:54`, `RunCampDuty.Haul.cs:51`, `RunCampDuty.Hunt.cs:145`), not members. All other names in the table (about 180) exist as members of the named types.
**Fix:** Name a method instead (each class has `Act`; `Gather.Act`, `Haul.Act`), or write "`Gather` (its nested class `Trip`)".

### IN-02: Six nested classes on line 93, eleven nested types on line 146

**File:** `docs/code/structure-review.md:93, 113, 146, 332`
**Issue:** "each of its six files holds one nested static class" is true at the first level, but the size table gives `RunCampDuty` 11 nested types. The other five are `Build.PaidWork` and `Roles.Post` (internal records) and three private `Trip` classes. Line 332 says "each nested class becomes a top-level type", which leaves `PaidWork` and `Post` nested in the new types.
**Fix:** Line 93: "each of its six files holds one nested static class, and five of these hold one more nested type." Line 332: add "`PaidWork` and `Post` stay nested until step 4 moves them out."

### IN-03: The register does not name LangProj as the source of R-38

**File:** `docs/code/structure-review.md:204`
**Issue:** `docs/code/register.json` contains no text "LangProj". For R-38 it records `disposition: retained` and `headingRefs` `src/backend/docs/CodeRules/code-style.md:483` and `code-architecture.md:265`, plus an archive hash at the top. The donor's name is in `docs/code/provenance/manifest.json`.
**Fix:** "R-38 is recorded in the [register](register.json) as retained unchanged from the inherited back-end rules (`src/backend/docs/CodeRules/code-style.md`)."

### IN-04: `using` order is not set to error by the root `.editorconfig`

**File:** `docs/code/structure-review.md:12`
**Issue:** The file sets `dotnet_sort_system_directives_first = true` without a severity and `csharp_using_directive_placement` (placement, not order) at error. The order is enforced by the custom analyzer SCR0010 (`UsingOrderAnalyzer.cs`, default severity error).
**Fix:** "…sets these to error: file-scoped namespaces, `using` placement, four spaces, Allman braces, naming, the `var` rules and sealed types. The custom analyzer SCR0010 enforces `using` order."

### IN-05: Line 60 gives a reason that line 226 withdraws for the game project

**File:** `docs/code/structure-review.md:60` (with line 226)
**Issue:** "No file declares two top-level types: MA0048 is set to error in the `.editorconfig`." By line 226 that setting does not reach the 99 game files; there MA0048 holds through its default warning severity and warnings as errors. The fact (0 of 186 files) is right; the reason covers 87 files.
**Fix:** "No file declares two top-level types: MA0048 fails the build in every project (see 'Configured rules that do not reach the game project' for how)."

### IN-06: "Nothing today, because each folder has one namespace" gives an insufficient reason for an untested result

**File:** `docs/code/structure-review.md:222`
**Issue:** One namespace per folder does not imply a match. IDE0130 would be silent because each namespace equals the default root namespace (the project file name) plus the folder: `KingdomZombies` + `foundation`, `KingdomZombies.Core` + nothing. The research file lists this result as assumption A2, "inferred from the probe, not run on the real projects". The page's line 217 covers "not tried", but the cell states the result as fact.
**Fix:** "Expected nothing today, because each namespace equals the project's default root namespace plus the folder name."

### IN-07: The proposed namespace `KingdomZombies.Foundation.Hud` hides an existing alias

**File:** `docs/code/structure-review.md:294`
**Issue:** `FoundationHud.Live.cs:5` declares `using Hud = KingdomZombies.Foundation.FoundationHudState;` and uses `Hud.Read`, `Hud.ClockView` and others. Once the file sits in namespace `KingdomZombies.Foundation.Hud`, the name `Hud` resolves to the namespace before the compilation-unit alias, and those uses stop compiling. It is the only alias or nested type name of the 186 files that equals a proposed namespace segment.
**Fix:** Add under the game tree: "The alias `Hud` in `FoundationHud.Live.cs` has to be renamed, because the namespace `Hud` hides it."

### IN-08: The rule options leave out the register and catalog edits

**File:** `docs/code/structure-review.md:200, 210-213, 226`
**Issue:** Each narrower option gives "an analyzer change" as its cost. R-09, R-23, R-33, R-36 and R-38 are `retained` in `docs/code/register.json` with the reason "Preserve rule and equivalent local positive/negative proofs" and bound negative proof methods (for R-38 `Invocation_PositionalArgument_Reports`). Narrowing a rule changes its disposition and proofs in the register and `rule-matrix.md`. For the game `.editorconfig`: the file is a hashed `configuration` row of `required-cases.json` (line 2929) and a named build input of `BuildFixture.cs:47` and `EngineGeneratedTests.cs:325`, so changing it also changes the fixture builds of the 41 linked files.
**Fix:** Add one sentence to line 163: "Every option also changes the rule's row in the register and the rule matrix, and its bound proofs." Add to line 226: "The file is a hashed input of the verification catalog and of the build fixtures."

### IN-09: Facts stated twice

**File:** `docs/code/structure-review.md:3 and 350; 60 and 64; 84-86 and 151-155; 332-336; 338-343`
**Issue:** The creator asked for no duplicated information.
- Scope, revision and date are on line 3 and again on line 350.
- "381 nested types" is in the sentence on line 60 and in the first row of the table below it.
- `RunSnapshotDocument`, `RunCampDefinitions` and `FoundationCampCueState` have the same Files, Nested types and Lines cells in the nested-type table and in the size table.
- Lines 332-336 list every file name of five types whose file counts are already in the size table.
- Lines 338-343: `WorldPreview` and `CharacterPreview` are in the review table, are announced on line 338 and listed again on lines 342-343.
**Fix:** Drop the scope bullet on line 350 except "without `bin`, `obj` and `.godot`"; drop the "All" row; drop the Files and Lines columns from the nested-type table; replace the file lists on lines 332-336 with the file count; merge line 338 into the list heading.

### IN-10: Sentences without support, and method notes that do not match

**File:** `docs/code/structure-review.md:159, 211, 358, 360`
**Issue:**
- Line 159: "A type with more than a hundred members cannot be held in mind as one thing" is an assertion with no source.
- Line 211: "A step that is not obvious has no place for its reason" overstates. SCR0002 forbids comments inside a member body; a documentation comment or a `//` comment above the member is allowed, and all 14 `//` lines of the code sit there.
- Line 358: "with at most three from `game/inspection`" never applies; the ten types follow from the first three criteria and include two from that folder.
- Line 360: "Path pins … are text counts over the same files and the files named in the pin table" does not describe the count of line 243, which runs over the verification project and the tools folder.
**Fix:** Line 159: delete the first sentence. Line 211: "The reason for a step that is not obvious can stand only above the member, away from the step." Line 358: delete the clause. Line 360: state the folders and the pattern used.

### IN-11: Step 5 and the missing-rules table give different costs for the same limit

**File:** `docs/code/structure-review.md:221, 223, 248`
**Issue:** The table says a size or nesting limit "starts with a list of exempt types that may only shrink". Step 5 says "A limit that the code already meets needs no list of exempt types." After the five proposed splits, most of the 82 types above 200 lines and 18 above 1000 lines remain, so a limit at any size the page discusses still needs the list.
**Fix:** Step 5: "Add the missing rules. Each limit starts with the list of exempt types that remain after step 4; the list may only shrink."

## Claims checked and found correct

Counted with my own script unless a file is named. "Exact" means the same number.

- Scope: 186 files, 66033 lines (exact). Files per folder 80 / 2 / 76 / 15 / 6 / 7 and one namespace per folder, none in the `game` root (exact). The two root files hold only assembly attributes.
- `using Godot`: 0 of 80, 0 of 7, 48 of 99 (30 + 14 + 4) (exact). 84 top-level types in `game`, five with a Godot base (`FoundationRoot : Control`, `InspectionRoot : Node2D`, `LifecycleFixture : Node`, `Phase1 : Node`, `ProofResource : Resource`).
- `ContentPack` names node types as strings and checks scene text (`ContentPack.cs:2334`, `2662-2664`).
- `project.godot` has sections `application`, `display`, `dotnet`, `physics`, `rendering` and no `autoload`.
- `projects.json`: no reference allowed for `core` and `multiplayer-abstractions`, both allowed for `game`. `boundaries.md` line 3 names the evaluated-item and compiled-type checks. `repository-layout.md` says nothing about folders inside a project.
- Root `.editorconfig`: MA0048, MA0053, CA1852, IDE0161, IDE0055, IDE1006, IDE0007/0008, IDE0021 to IDE0024 at error. `Directory.Build.props`: `TreatWarningsAsErrors`, `GenerateDocumentationFile`, `AnalysisLevel 10.0-recommended`.
- Prefix table: all ten rows exact (`Run` 59/43, `RunCamp` 29/16, `RunCombat` 5/4, `Foundation` 6/6, `Snapshot` 4/4, `Foundation` 71/58, `FoundationCamp` 17/12, `FoundationInventory` 7/4, `FoundationRun` 3/3, `FoundationHud` 3/2).
- 64 top-level types in `core`, 55 internal and 9 public; 155 top-level types in all (exact).
- No file with two top-level types (0 of 186).
- Nested types: 381 in 77 files; records 202, classes 128, enums 33, record structs 17, interfaces 1; internal 319, private 62; first level 365, deeper 16 (all exact; two bodiless `record X;` declarations counted by a separate pattern).
- Used outside the container: 256 (exact); in three or more files 80 (exact); only through `using static` 38 (exact); by container name 183 against 186 and only through an alias 35 against 32 (same total, the split depends on how an alias to the container is classed). Every nested type used outside is internal (0 private). `RunPopulation.Survivor` in 40 files and `FoundationSession.RunPublication` in 33 (exact).
- Nested-type table: all eight rows exact for files, nested types, used outside and lines. `RunCampSites` and `RunCampPeople` hold 12 each. All 13 nested types of `RunProjections` are private.
- `RunCampDuty`: `internal static partial class` in six files, 0 members, one `internal static class` per file, each with `Act`.
- Member evidence, all ten types: every name in the table exists in the named type (about 180 names), except the three `Trip` names of IN-01. Bodies read to confirm the described purpose: `WorldPreview.Open`, `OpenInspector` and the two constructors (lines 19, 389); `FoundationCampCueState.Art.Parse` (13 documents; `Art` is 1177 of 1843 lines; five other files use it); `FoundationCoordinator.FixtureAction`; `FoundationCampWindow.DrawContent` and `UpdateTab` (dispatch by active tab); `ContentPack.CompletedNativeSections`, `CompletedNativeNode`, `CompletedSelectorsAU`, `CompletedPrimaryActors`, `CompletedKindWorld` (dispatch by category); `RunCampDefinitions.RoleIds`, `UnassignedPriorities`, `KnownDawnEvents`; `RunSnapshotDocument` (18 properties, nested classes with properties only).
- `Text` exists in `ContentPack`, `WorldPreview`, `CharacterPreview`, `FoundationCampCueState`; `RequireText` in `RunCampDefinitions`.
- Scene scripts: 10 `.tscn` files, 5 attach a script, 4 classes; none of the 12 split types has a Godot base. `FoundationRoot.cs:23, 25` creates the workspace and the window with `root: this`; `FoundationServices.cs:31` creates the coordinator.
- Size thresholds: 106 / 57 / 34 / 11 files and 82 / 49 / 33 / 18 types, with the percentages (exact). Size table: all eleven rows exact for files, lines, members and nested types. 12 types in 41 part files (exact).
- No register rule has a numeric limit on file or type size (numeric rows: R-07 to R-10, R-37).
- SCR0001 excerpt: verbatim at `core/RunCampSites.cs:550-555`, in `Accrue`. The narrowed rewrite agrees with the signatures (`Contributors(…, long x, long reachSubunits)`, `WorkMilliseconds(Bundle, Interval, long)`, `ReachSubunits(RunDefinitions, RunWorld, Structure)`) and its lines stay within 120 characters.
- One-parameter calls: 369, 316, 195, 180, 148, sum 1208 (exact, whitespace-tolerant match).
- Analyzers read: SCR0001 (exemptions as stated), SCR0002, SCR0003 (`ParameterList` on class, struct, record, record struct), SCR0006 (60 lines), SCR0008 (access, then kind, nested types last), SCR0009 (8 spaces). All twelve have default severity error.
- Register: R-09, R-23, R-32, R-33, R-36, R-38 retained; R-24, R-34 adapted; mechanisms as the page says. `rule-matrix.md:39` lists R-22 with exemptions "None".
- Records: 223; 4095 lines by my count against 4106 (6.2% both); median 5 members and 15 lines (exact).
- Comments: 14 `//` lines in 7 files, 2975 documentation comment lines (exact). Lines over 100 characters: 7385, 11.2% (exact).
- First field or constant: 407, 321, 285, 203, 150 lines after the type's opening line (exact); first nested type of `WorldPreview` at 2074 (exact). `FoundationCoordinator` has 46 fields and constants.
- `src/godot-game/game/.editorconfig`: tracked, four lines, starts with `root = true`. Expression-bodied methods: none in `core`; five in `game` (`FoundationNativeRegression.cs:313, 314, 315, 320`, `InspectionRoot.cs:519`).
- Pin table: `EngineAccessPolicy` three folder rules and 35 files in the list; `FoundationLinkedSources` 47 paths (41 + 6); `required-cases.json` names all 186 runtime files, each with a hash; `visibility-exemptions.json` 19 types (9 / 3 / 7); `Compile Remove` 2 paths; 5 scenes, 4 scripts.
- Target trees: every one of the 80 `core` files and 76 `game/foundation` files is placed exactly once; no line names a file that does not exist. `camp` 19 files without its subfolders; `content` 2, `projections` 3, `world` 3; `foundation/camp` 18; `foundation/session` 15. The four attached scripts and `ProofResource.cs` stay where their scenes and resource expect them.
- `IdentityKit.ResourceView` is 925 of 1329 lines. `FoundationSession`'s documentation comment says "the single writer of the run and its camp" (line 12). The five longest files outside the five types are as listed.
- Citations: all 23 external URLs, all 15 quoted guideline sentences and the quoted record example are in the research file. NDepend and MA0051 numbers are labelled tool defaults; CA1502, CA1505 and CA1506 are labelled Microsoft's documented defaults. Nothing from "Not confirmed" (Chickensoft article, SonarQube S104 and S138, Cockburn) is cited.
- Links: all 12 relative links resolve to tracked files with exact case. All five section names used as cross-references exist. The page has no tab, no trailing whitespace, LF endings and a final newline.
- `docs/code/README.md`: one row added, two cells, same shape as the table.
- `required-cases.json` (verification): one new source row for `docs/code/structure-review.md`, one `sourceSetSha256`, five `repositorySha256` values. `required-cases.json` (gameplay-checks): one `repositorySha256` value. Nothing else changed.

## Not checked

- No web page was fetched again; the citation check is against the research file only.
- The two compiler probes (IDE0022 under a nested `root = true` file, IDE0130 with lowercase, snake_case and kebab-case folders) were not repeated. CR-01 rests on the page's own probe result and on the `root = true` line.
- No build, verification group or game run. The documentation checker was not run on the page.
- That MA0048 ignores nested types and has default severity warning, and that IDE0130 is silent on the present layout, were not tested.
- The claim that 591 lines of member bodies were read cannot be checked. The responsibility judgments were tested on the bodies listed above, not on every member.
- Whether the proposed type names in the split column collide with existing names, and whether Godot accepts a script class split over part files.
- Whether a check exists that would detect the `Compile Remove` item of WR-03 losing its target.
- Whether the hash values written to the two `required-cases.json` files are the correct hashes; only the shape of the diff was checked.

---

_Reviewed: 2026-12-07T22:34:22Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
