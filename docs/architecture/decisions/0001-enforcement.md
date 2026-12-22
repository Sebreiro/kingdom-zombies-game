# Executable enforcement and bounded adaptations

Status: Accepted implementation decision, amended on 2026-12-15 and 2026-12-16 (see the [amendment](#amendment-2026-12-15)); qualitative accuracy review Pending.

## Context

The [phase context](../../../.planning/phases/01-code-rules-and-documentation/01-CONTEXT.md) requires executable rules, exhaustive donor traceability and small Godot-compatible examples. Duplicating code policy in prose would create competing authorities.

## Decision

Use the [shared build](../../../src/godot-game/Directory.Build.targets), the project split, [.editorconfig](../../../.editorconfig), the build policy files and fifteen real Roslyn analyzers as the rule authority. Each analyzer keeps compliant and intended-negative tests in the test project. Qualitative obligations stay separately Pending in the [review checklist](../../code/review-checklist.md).

## Consequences

The creator's 2026-11-14 amendment preserves all working enforcement and uses focused feedback while batching Phase 1 closure work, then one final complete Phase 1 Windows run and representative actual Linux checks. A build or raw test pass is insufficient without the existing fresh-result reconciliation. New engine-touching foundation files are handled as the amendment sub-section [Adding an engine-touching foundation file](#adding-an-engine-touching-foundation-file) says, and [human review](../../code/review.md) remains separate. Measured 90%/80% coverage and exhaustive platform/runner certification are required Phase 11 work under TEST-12 since the 2026-11-23 amendment, through the [Phase 5 handoff](../../../.planning/phases/05-ci-and-repeatable-game-testing/05-PHASE1-HANDOFF.md).

<a id="amendment-2026-12-15"></a>
## Amendment 2026-12-15 and 2026-12-16: the hand-maintained policy layer is dropped

### Authority and reason

The creator's amendment of 2026-12-15 drops the hand-maintained policy layer; the rules come from the compiler, the project split, [.editorconfig](../../../.editorconfig) and the analyzers. A name, path, count or hash that a developer types into a second file duplicates what the compiler already knows, and every rule edit used to cost several synchronized edits. His decisions of 2026-12-16 settled each file below one by one.

### What stays

- `core` and `multiplayer-abstractions` have no Godot reference.
- The banned-symbol lists.
- The `.editorconfig` style and naming rules, warnings as errors, and IDE0130 with PascalCase namespaces.
- The fifteen analyzers SCR0001 to SCR0015 of the [analyzer project](../../../src/godot-game/tools/code-rules/Sebreiro.CodeRules.Analyzers.csproj).
- Every behavior test and every headless gameplay check.
- The `RequireThread` main-thread calls.

### What is dropped

- The engine-access key list and its mirrors.
- The generated-code span pins and the historical replays that restored old fixtures.
- The foundation linked-source list.
- The visibility and exemption registries.
- The rule register and the rule matrix with their validators, deleted by the creator's decision of 2026-12-16.
- The project graph, its evaluator, its tests and its policy file, deleted by his decision of 2026-12-16; the allowed project edges are the `ProjectReference` items of the five project files.
- The provenance files in `docs/code/provenance/`, deleted by his decision of 2026-12-16.
- The hash pins: the whole-repository pin and the module hashes of the asset pipeline.
- The tests that pinned exact `.editorconfig` lines, literal source lines or runtime paths.
- The world test that pinned the Godot copy of the travel limit to the Core constant, deleted by his decision of 2026-12-16. The other behavior tests of the same class were deleted with it by mistake; on 2026-12-22 they were restored unchanged as [CampWorldTests](../../../src/godot-game/tests/verification/CampWorldTests.cs) and [CampTerritoryTests](../../../src/godot-game/tests/verification/CampTerritoryTests.cs).

### Generated Godot code

Nine analyzers skip generated code: [SCR0001](../../../src/godot-game/tools/code-rules/NamedArgumentAnalyzer.cs), [SCR0006](../../../src/godot-game/tools/code-rules/BodyLengthAnalyzer.cs), [SCR0007](../../../src/godot-game/tools/code-rules/LineLengthAnalyzer.cs), [SCR0008](../../../src/godot-game/tools/code-rules/MemberOrderAnalyzer.cs), [SCR0009](../../../src/godot-game/tools/code-rules/ContinuationIndentAnalyzer.cs), [SCR0011](../../../src/godot-game/tools/code-rules/ThisQualificationAnalyzer.cs), [SCR0013](../../../src/godot-game/tools/code-rules/SizeLimitAnalyzer.cs), [SCR0014](../../../src/godot-game/tools/code-rules/PartialTypeAnalyzer.cs) and [SCR0015](../../../src/godot-game/tools/code-rules/NestedTypeAnalyzer.cs). The other six report in generated code too. No producer, path, member or span is pinned. [GodotGeneratedCodeTests](../../../src/godot-game/tests/verification/Analyzers/GodotGeneratedCodeTests.cs) proves that real Godot generator output is accepted and that a hand-written class body that only looks generated is still reported.

### Size, partial and nested-type rules

The creator decided three structure rules for the runtime projects. A file of more than 500 lines, a type of more than 500 lines, a type of more than 20 methods or a type of more than 15 fields fails the build ([SCR0013](../../../src/godot-game/tools/code-rules/SizeLimitAnalyzer.cs)): a type of that size cannot be read in one pass. `partial` is allowed only on a type that derives from `Godot.GodotObject` and on its containers ([SCR0014](../../../src/godot-game/tools/code-rules/PartialTypeAnalyzer.cs)): the Godot generator needs it on those types only. A nested type must be private ([SCR0015](../../../src/godot-game/tools/code-rules/NestedTypeAnalyzer.cs)): a nested type is an implementation detail.

SCR0015 has one exception: a nested delegate with `Godot.SignalAttribute` directly in a type that derives from `Godot.GodotObject`, because the Godot generator emits a public event of the delegate's type and a private delegate would stop the compiler with CS7025.

The limits are the `.editorconfig` keys `sebreiro_max_file_lines`, `sebreiro_max_type_lines`, `sebreiro_max_type_methods` and `sebreiro_max_type_fields` in the runtime section, next to the gate `sebreiro_structure_rules` that switches the three rules on there. Generated code is not counted and not reported. An exemption is the existing one (see "Exemptions" below); no list or hash exists for these rules. Complexity limits are set by compiler severities in the same `.editorconfig` section and are described where they are added. The [rule reference](../../../src/godot-game/tools/code-rules/docs/README.md#structure-rules-scr0013-to-scr0015) holds the counting and the messages.

### Complexity rules

The creator decided that a method above cyclomatic complexity 25 ([CA1502](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1502)), a type or member below maintainability index 10 ([CA1505](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1505)) and a type above 95 or another symbol above 40 coupled types ([CA1506](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1506)) fail the build in the three runtime projects, at Microsoft's documented defaults. A method with more than 25 independent paths cannot be read or tested as one unit. A low index marks code that is too long and too branched to maintain. High coupling marks a type or member that knows too many others.

The rules are compiler-style severities in the runtime section of the `.editorconfig`, from the code-metrics analyzers of the SDK, so the count of fifteen custom analyzers does not change. No metrics config file exists and no threshold is typed anywhere else. The exemption is the existing one (see "Exemptions" below). When the severities were switched on, two members violated them, `FoundationAutomation.Deliver` (28) and `FoundationDiagnostics.Observe` (29), and both were split without changing behavior. The [rule reference](../../../src/godot-game/tools/code-rules/docs/README.md#complexity-rules-ca1502-ca1505-ca1506) holds the details.

### Exemptions

An exemption is a `[SuppressMessage]` with a justification at the site, as in [GeneratedReportAdapter.cs](../../../src/godot-game/game/GeneratedReportAdapter.cs), or a comment beside the `.editorconfig` rule. There is no separate registry.

### Adding an engine-touching foundation file

The [test project](../../../src/godot-game/tests/verification/KingdomZombies.Verification.Tests.csproj) compiles `game/foundation` and the service ports without referencing the engine, minus its `Compile Remove` patterns. A new engine-touching foundation file fails the strict build until one `Compile Remove` pattern in that project file names it.

### Lock files

The final-newline rule of the [source checker](../../../src/godot-game/tests/verification/SourceFileFormat.cs) does not apply to any file named `packages.lock.json`; every other format rule still does.

### Proof

The strict build, the behavior tests and the headless gameplay checks prove the refactor. This pull request is no longer a pure refactor: it also deletes checks and pins, and the creator approved each deletion.
