# Quick Task 261208-1vt: Refactor runtime C# structure: feature folders, extracted nested types, split oversized types, new size and nesting rules - Context

**Gathered:** 2026-12-08
**Status:** Ready for planning

<domain>
## Task Boundary

A pure refactoring of the game runtime C# (`src/godot-game/core`, `src/godot-game/game`, `src/godot-game/multiplayer-abstractions`) and of the code-rule tooling that keeps it in shape. It acts on the structure review that quick task 261207-shh wrote. No game behavior changes: gameplay, save and snapshot formats, the network protocol, content data, scene script paths and what the player sees stay exactly as they are.

**The review report is not on this branch and must never be copied or merged into it.** Read it only with:

```
git show feature/261207-shh-code-structure-review:docs/code/structure-review.md
```

Do not write its text into any file of this branch, the scratchpad included. Quote only what a plan needs (a table row, a name list) in your own words.

Branch: `feature/261208-1vt-code-structure-refactor`, created from `origin/dev` at `13a969f0`, the same revision the report reviewed. The report's branch `feature/261207-shh-code-structure-review` is not merged into it.

</domain>

<decisions>
## Implementation Decisions

### What the report asks for that is IN scope
Everything in the report's "What is bad", "Rules that are missing" and "What to improve" sections, except the two exclusions below:
- Feature folders with sub-namespaces, following the report's target folder trees (adjusted as the splits add files). Folder names are single lowercase words, and the namespace segment is the PascalCase form (`camp` → `Camp`).
- Nested types used outside their container become top-level types in files of their own, in their feature folder.
- Types with several responsibilities are split into cohesive types (the report's ten reviewed types and every other type that breaks the new limits).
- Missing rules are added at error: the nested-type rule, namespace matches folder (IDE0130 with `dotnet_style_namespace_match_folder = true` and the `CompilerVisibleProperty` items), the size limits below, and CA1502 / CA1505 / CA1506 at Microsoft's documented default thresholds.
- The game project's `.editorconfig` problem is fixed so that the root `.editorconfig` `[*.cs]` rules reach the game project, and the code is corrected for what the build then reports.
- The report's order of work is followed: make the checkers independent of file paths first, then folders and namespaces, then the game `.editorconfig` correction and IDE0130, then the type splits and nested-type moves, then the remaining rules.

### What is OUT of scope (creator's explicit exclusions)
- **SCR0001, a name on every argument (R-38): do not change.** The analyzer, its tests and the code's named arguments stay as they are. New code also follows it.
- **The "Four more rules" (SCR0003 / R-23, R-24; SCR0002 / R-36; SCR0008 / R-33; SCR0009 / R-09): do not change.** No positional records, no comments in member bodies, the present member order and the 8-space continuation indent all stay in force, and new code follows them.

### Size limits (creator's numbers)
- **500 lines maximum per file and per type.** Type lines run from the first line of its declaration to its closing brace (nested types inside it count toward it), as the report measured. Lines of a file are its newline characters.
- **At most 20 methods and at most 15 fields per type, by NDepend's definitions** (creator chose these). Methods: methods and constructors declared in the type; property, indexer and event accessors, compiler-generated members and nested types' members do not count. Fields: instance fields and mutable static fields; constants, `static readonly` fields, enum values and compiler-generated backing fields do not count. Research confirms NDepend's exact rules ND1001/ND1002 and the planner records the final counting definition in the rule documentation.
- Counting settled after research (the creator's chosen option said "methods and constructors"): **constructors count** toward the 20 methods, although NDepend's ND1001 leaves them out. NDepend's skip of "stateless" types (no non-constant field) is **not** adopted, so static helper classes are counted too. Interfaces are skipped for the method count, as in ND1001. Enums are skipped for the field count, as in ND1002.
- Enforced at error by a custom analyzer in `src/godot-game/tools/code-rules`. **All code complies in this task: there is no exemption list.**

### Partial types (creator's rule)
- **Only a type that derives from `GodotObject` (Node, Node2D, Control, Resource, RefCounted and the rest) may be `partial`, because Godot's C# source generators require it. Every other C# type must not be `partial`.** Research confirms Godot 4.7's requirement (the GD0001 diagnostic or its equivalent).
- A new rule enforces this at error.
- **Never split a type into partial parts to meet a limit.** The 12 regular types that are split over `Type.Part.cs` files today become separate, real types.
- Claude's discretion: a GodotObject-derived type keeps its hand-written declaration in one file; the size limits count every hand-written part.

### Proof that behavior is unchanged (creator's choice)
- Strict build with all analyzers, the whole verification test project, the headless gameplay checks and the basic `--pr` selection, all without a game window.
- **No rendered game run** for this task. The phase-end rendered testing rule of the local testing strategy does not apply to this refactor.
- Generated catalogs and hash chains that hash source files (for example `required-cases.json`, the asset and ac-08 binding chains) are re-derived with their own tools and their `--check` modes pass.

### Delivery
- Push the branch and open a **draft PR to `dev`** at the first implementation commit; keep it updated; mark it ready for review when the work and the checks above are done. Never merge it.
- The task is too large for a single plan. The planner splits it into several sequential plans, each with 1-3 focused tasks, in the report's order of work. **Each plan runs in a fresh executor subagent** (creator's standing preference).

### Claude's Discretion
- **Nested-type rule:** nested types must be `private` (the Framework Design Guidelines: do not nest a type that is likely referenced outside its container). A private nested type cannot be used outside, so this one per-type check replaces the whole-compilation "used outside" check and the count cap.
- Names of the new types, the exact final folder trees, and which members go to which new type, guided by the report's proposed splits.
- How the checkers become independent of file paths (for example one manifest keyed by type and member names).
- Whether to remove `root = true` from `src/godot-game/game/.editorconfig` or to make the root rules reach the game project another way, after research shows what Godot needs from that file.
- Rules apply to the three runtime projects. Test, tool and analyzer projects are not required to meet the new limits in this task.
- IDE0130 does not check the case of a namespace segment, so a naming rule also enforces PascalCase namespace segments (for example an `.editorconfig` naming rule for namespaces, or a check in a new analyzer).
- The historical source replays (`verification.engine`, `current-replay.cjs`) must keep passing. Research found they rebuild old game sources against today's core, analyzers and `.editorconfig` files. The planner chooses the least invasive way to keep them green, after a spike in the first plan; changing the replay so it restores its historical settings is preferred over keeping types in old namespaces.
- Promoted nested types and split-out types get project-unique names that carry their feature (for example `CampPeopleState`, not `State`), so no two types of one project share a simple name and no name clashes with a Godot type (`Node`, `Tree`, `Signal`, `Window`). This removes the 12 same-namespace collisions the inventory found and the ambiguous-name errors that several imported namespaces would cause.
- Types whose full name or path is observable (the research inventory lists them: `InspectionRoot`'s `GetType().FullName` meta value, the presenter types that content packs name, `ContentPack`, `FoundationRoot`, `FoundationInput`, `InspectionInput`, the phase-1 proof files) keep their path and full name and become facades over the split-out code. Serialized JSON shapes do not change.
- The four scene-attached scripts (`FoundationRoot`, `InspectionRoot`, `LifecycleFixture`, `Phase1`) keep their file paths so no scene changes; they shrink by moving code into plain types.

### Amendment 2026-12-15 (creator): drop the hand-maintained policy layer

The creator reviewed the task after plan 91 and decided that the enforcement went too far. A rule must not need a developer to type a name, path, count or hash into a second file. Rules come from the compiler, the project split, `.editorconfig` and analyzers, and they report in the IDE. This amendment overrides every earlier line of this file and of the master plan that says otherwise.

**Keep (no list, IDE feedback):**
- `core` and `multiplayer-abstractions` without a Godot reference; `BannedSymbols*.txt`; the `.editorconfig` style and naming rules; warnings as errors.
- The rules this task set out to add: IDE0130 with PascalCase namespaces, the size limits, `partial` only on GodotObject types, nested types private, CA1502 / CA1505 / CA1506.
- The existing analyzers SCR0001 to SCR0012 and the exclusions above (SCR0001, SCR0002, SCR0003, SCR0008, SCR0009 stay unchanged).
- Every test of game behavior (Phase 06 and 07, LAN, snapshot, presentation and the like) and the headless gameplay checks.
- The `RequireThread` guard calls already in the runtime code stay as they are. No runtime code changes because a list goes.

**Simplify:**
- The verification project takes game sources by a glob, not by one `Compile Include` line per file.
- The size limits read their thresholds from `.editorconfig`.
- An exemption is a `[SuppressMessage]` with a justification at the site, not a row in a registry.
- Godot generator output is excluded from the SCR analyzers instead of being pinned span by span.

**Drop (delete, do not replace):**
- The engine-access key list in `EngineAccessPolicy.cs` and every mirror of it (`ContentNativePermissionTests` presenter rows, the tables and counts in `FoundationLanPermissionTests`, `FoundationPermissionTests`, `ContentInspectorTests`).
- The generated-code span pins (`EngineGeneratedSyntax` tables, `engine-generated-spans.json`, `generated-callsite-adaptations.json`, `generated-layout-adaptations.json`) and the historical source replays.
- `FoundationLinkedSources`, the public-type list (`visibility-exemptions.json` and its mirror in `ArchitecturePolicy`), the exemption registry mirror.
- The test-name catalog and the whole-repository hash pins in `required-cases.json`, the test bindings of `register.json`, the text equality of `rule-matrix.md`.
- Tests that pin exact `.editorconfig` lines, literal runtime source lines, or runtime file paths.
- Per-plan SHA-256 pins in plan documents, summaries and the resume note.

**Consequences for the proof:** "behavior unchanged" is proven by the strict build, the behavior tests and the headless gameplay checks. Failures are compared with the 13a969f0 baseline for the tests that remain. Global rules 6 (generated output byte-identical), 7 (historical replays), 8 (linked source lists) and 9 (engine-access keys and mirrors) of the master plan stop applying once stage S is done. The pull request is then no longer a pure refactor: it also removes policy tests, and its description must say so.

**Not decided here (deferred idea):** a list-free analyzer that requires `RequireThread` before an engine call. It is not part of this task.

**Unverified at amendment time:** how far `check.cjs --pr`, `proof-gate.cjs`, the asset-pipeline binding chain and the game-test catalog read the files to be dropped. Plan 100 maps this before anything is deleted, and the creator approves its delete list.

</decisions>

<specifics>
## Specific Ideas

- The report's measured starting point (revision `13a969f0`): 186 runtime files, 66033 lines; 41 files over 500 lines; 155 top-level and 381 nested types, 256 nested types used outside their container; 12 types split over 41 `Type.Part.cs` files.
- The report's first splits, in order: `RunCampDuty`, `RunCampDefinitions`, `ContentPack`, `FoundationCoordinator`, `FoundationCampCueState`. Then `WorldPreview`, `CharacterPreview`, `IdentityKit`, `InventoryLayouts`, `FoundationSession` and every other type over the limits.
- The report's pin table names what a move or split breaks: `EngineAccessPolicy` (folder rules and 476 member entries), `FoundationLinkedSources` and the `Compile Include` items of `KingdomZombies.Phase1.Tests.csproj`, `required-cases.json`, `visibility-exemptions.json`, the `Compile Remove` item of `KingdomZombies.csproj` (a stale path there fails silently), `register.json`, `rule-matrix.md` and page links. 27 verification C# files and 12 tool files contain runtime file paths.
- Five types carry their own JSON field readers (`Text` in `ContentPack`, `WorldPreview`, `CharacterPreview`, `FoundationCampCueState`, `RequireText` in `RunCampDefinitions`); the split may share one reader.
- In `FoundationHud.Live.cs` the `using` alias `Hud` must be renamed once the namespace `KingdomZombies.Foundation.Hud` exists.
- The developer inspection hub stays (creator's standing preference); its types are split like any other.

</specifics>

<canonical_refs>
## Canonical References

- The review report, read only through `git show feature/261207-shh-code-structure-review:docs/code/structure-review.md`.
- [Code index](../../../docs/code/README.md), [register](../../../docs/code/register.json), [rule matrix](../../../docs/code/rule-matrix.md), [exemptions](../../../docs/code/exemptions.json), [visibility exemptions](../../../docs/code/visibility-exemptions.json).
- [Game tools](../../../src/godot-game/tools/README.md) and the analyzers in `src/godot-game/tools/code-rules`.
- [Verification](../../../docs/workflow/verification.md), [local testing strategy](../../../docs/workflow/local-testing.md), [engine defects](../../../docs/workflow/engine-defects.md).
- [AI collaboration](../../../docs/workflow/ai-collaboration.md) for branch, PR and worktree rules; [workspace cleanup](../../../docs/workflow/cleanup.md).
- Framework Design Guidelines on nested types and namespace names; IDE0130; CA1502, CA1505, CA1506; NDepend ND1000-ND1002; Godot 4.7 C# source generator requirements.

</canonical_refs>
