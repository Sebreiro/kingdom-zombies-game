---
quick: 261208-1vt
verified: 2026-12-17
head: 9c80a065e80ce189fb274f921254677be40e5b63
merge_base: 13a969f0
status: human_needed
goals: "1 PASS, 2 PASS, 3 PARTIAL, 4 PASS"
---

# Quick 261208-1vt Verification: runtime C# structure refactor

Verified against the repository at HEAD 9c80a065 (code identical to 60ef61dc; the commits after it touch only `.planning`). SUMMARY claims were checked against the tree, `structure.cjs measure`, `git grep`, the run summaries under `.local/runs/game-tests/`, and a link scan. Nothing was edited or committed besides this file. The whole test suite and the native and rendered groups were not run, as instructed. Their results come from the recorded run folders.

## Goal 1: runtime C# in feature folders, nested types extracted, oversized types split. PASS

- `core` has feature folders (`camp/{actions,clock,definitions,duty,guards,people,resources,sites,territory}`, `combat`, `content`, `inventory`, `population`, `projections`, `session`, `snapshot`, `world`). `game` has `foundation`, `inspection` and `proofs`.
- Namespaces follow the folders (`KingdomZombies.Core.Camp.Definitions` and so on). IDE0130 is at error with `dotnet_style_namespace_match_folder = true` and a PascalCase naming rule (`.editorconfig` 142-150).
- Largest runtime files by newline count: 500 (`game/foundation/camp/cues/FoundationCampWorld.cs`), 494, 483, 471, 470 and below, all within 500. The count was made independently with `wc -l`. `multiplayer-abstractions` files are 20-39 lines.
- No `Type.Part.cs` files remain (`find core game multiplayer-abstractions -name '*.*.cs'` finds nothing; the 41 baseline part files are gone).
- The only nested type with a visibility modifier of public, internal or protected is `LifecycleFixture.PulseEventHandler`. It is a Godot `[Signal]` delegate, the documented SCR0015 exception.
- Scene-attached script paths are unchanged. Every `res://*.cs` reference in the `.tscn`, `.tres` and `project.godot` files resolves, and no scene file differs from 13a969f0.
- The 5 `partial` types are `FoundationRoot` (Control), `InspectionRoot` (Node2D), `LifecycleFixture` (Node), `Phase1` (Node) and `ProofResource` (Resource).
- `game/.editorconfig` lost its `root = true`, so the root `[*.cs]` rules now reach the game project. `GeneratedReportAdapter.cs` holds the one remaining `[SuppressMessage]` in the runtime, with a justification.

## Goal 2: size, nesting and partial rules and CA metrics in force. PASS

- SCR0013, SCR0014 and SCR0015 exist (`SizeLimitAnalyzer.cs`, `PartialTypeAnalyzer.cs`, `NestedTypeAnalyzer.cs`). They are listed at Error in `AnalyzerReleases.Unshipped.md` (fifteen analyzers, SCR0001-SCR0015). The analyzer project is added to every project by `Directory.Build.targets`, and the file count of `*Analyzer.cs` is 15.
- `.editorconfig` runtime section (lines 152-162): `sebreiro_structure_rules = true`, `sebreiro_max_file_lines = 500`, `sebreiro_max_type_lines = 500`, `sebreiro_max_type_methods = 20`, `sebreiro_max_type_fields = 15`, and `CA1502`, `CA1505` and `CA1506` at `error`. There is no CodeMetricsConfig file.
- `node .../structure.cjs measure` printed `MEASURE scope all files 667 types 713` and `MEASURE CLEAN`.
- Strict build: `basic.strict-build` is pass in run 8ebf5b0e, whose revision is 60ef61dc. The 29-SUMMARY states the build had zero analyzer findings. I did not rebuild.
- Residual: CA1505 and CA1506 are proven only by the strict build. There is no dedicated test (the creator accepted this; only CA1502 has `ComplexityRuleBuildTests`).

## Goal 3: hand-maintained policy layer removed. PARTIAL

Gone from the tree (`git grep` outside `.planning`, `.claude` and `.codex` returns no match and `git ls-files` shows no file):
- `EngineAccessPolicy`
- `engine-generated-spans.json`, `generated-callsite-adaptations.json`, `generated-layout-adaptations.json`, `EngineGeneratedSyntax`
- `FoundationLinkedSources`, `visibility-exemptions.json`, `exemptions.json`
- `register.json`, `rule-matrix.md`
- `projects.json`, `GraphTests`, `ProjectEvaluator`
- `ac08-bindings`, `current-replay`, `Phase07WorldTests`
- `docs/code/provenance/`
- `bindingSources`, `moduleSha256`

`docs/code/` now holds only `README.md`, `review.md` and `review-checklist.md`. The exemption form is documented as a justified `[SuppressMessage]` or an `.editorconfig` comment (`docs/code/README.md` line 14). The verification project takes the foundation sources by glob (`../../game/foundation/**/*.cs`).

Residuals that fall short of the amendment's "no list, no second file":
1. `src/godot-game/tools/verification/required-cases.json` still holds 532 case declarations, each with a `test` name (`KingdomZombies.Phase1.Tests...`). Its hash pins are gone, and the cases bound to deleted tests were cut (642 down to 587 at plan 103, 532 now). The master plan's wording "test-name catalog" was read as "cases bound to deleted tests". Whether the creator meant the whole name binding is open. A renamed analyzer or behavior test still has to be edited in this file. The runtime-source link is gone.
2. `tests/verification/KingdomZombies.Phase1.Tests.csproj` replaces the `Compile Include` lines with a glob, but it still has a hand-typed `Compile Remove` list of engine-touching game files (lines 14-21). The master plan allowed this form (row 102). `ConfigurationTests.Check_GameCompileItems_NameExistingFiles` guards stale entries. It is still a file-path list that must follow moves.
3. `tools/verification/rebind-gates.cjs:16` and `DocumentationValidator.cs:140` still name the deleted `docs/code/provenance/`. This is harmless but stale.
4. Some tests still read runtime paths that were not moved (`HubResourceRetentionTests` reads `InspectionRoot.cs`, `RandomContractTests` reads `core/ProofKind.cs`, `ArchitectureRuleTests` uses `core/ExampleState.cs`). These paths are stable observable ones, not moved files.
5. `asset-pipeline/required-cases.json` keeps 29 `sha256` pins on content packs. These are content data, not source, and are outside the amendment's list.

Everything on the amendment's "Drop" list that names a file or a registry is removed. Residual 1 is the one real doubt.

## Goal 4: everything that passed at 13a969f0 passes now through the runner. PASS, with caveats

Evidence (run summaries read directly, all at revision 60ef61dc, code-identical to HEAD):

| Run | Result |
| --- | --- |
| `--pr` (8ebf5b0e) | pass 4/4 (strict-build, repository, pure, headless) |
| `--tier 1` (b2e9e53e) | pass |
| `phase06.headless` (f83ee5e4) | pass 6/6 |
| `phase07.headless` (21130fbc) | pass 15/15 |
| `--tier 2` (47099c9f) | 92/101. The 9 failures are the baseline environment failures (`export.layout`, `audio.feasibility`, `media.conversion`, `media.scale`, `bodies.b-wide`, `bodies.complete-fit`, `buildings.defense-state`, `export.profile`, `runner.prelaunch-source`), identical at 13a969f0 per TRUE-BASELINE. |

- `asset-bindings.cjs --check` (run by me): `PASS asset-bindings valid=180`.
- Plan 113: `bindingSources` is absent from all of `src` and `docs`. The 113 SUMMARY records the Inspection scene at 180/180 source-ready. The tier-2 run passes `content.census`, `source.tracer` and the other cases that failed at 158/180.
- The three late regressions (`phase06.packaged`, `text.compatibility`, `content.native-permissions`) are fixed in commits 49aa8865, 8e3e4d30 and 60ef61dc. The final runs show them passing.
- Caveats:
  - `content.native-permissions` now proves 18 tests, not the baseline 252-case presenter theory. That theory went with the engine access list, as the amendment requires. The registered case title and `actions` still speak of "every exact guarded member". It is listed as open in 29-SUMMARY, and the catalog was not regenerated. The 89 `Load_*` tests of `ContentNativePermissionTests` need `.local/temp/asset-pipeline/04-23-current-model`, which exists in no checkout, and they belong to no case, as at the baseline.
  - The run summaries say `clean=false`. An untracked `.planning` note sat in the checkout, and no tracked file changed.
  - Fewer tests overall: tier 1 is 802 tests (baseline 820) and `verification.engine` obligations fell from 22 to 13. These are deliberate removals of policy tests.
  - I did not re-run the node control batches. Their results are as recorded: batch A 539/539, B 89/89, C 90/90, D 1/1.

## Amendment text and docs

- REQUIREMENTS.md RULE-02 and RULE-03 (lines 29-30) and the "Amended by the creator on 2026-12-15" note (line 38) match what was done: the compiler, `.editorconfig`, build policy and analyzers, with a justified `[SuppressMessage]` or a comment as the only exemption. The decision record `0001-enforcement.md` has the matching sections: Amendment, What stays, What is dropped, Generated Godot code, Size/partial/nested, Complexity, Exemptions, Lock files and Proof.
- The analyzer count reads "fifteen" in `docs/code/README.md`, `tools/README.md`, `tools/code-rules/docs/README.md` and `0001-enforcement.md`. No "twelve/thirteen/fourteen analyzers" remains outside `.planning`.
- Link scan (my script over 54 tracked non-history `.md` files, 726 links): all file targets resolve (the 3 dead links are in `.planning/research/PITFALLS.md`, pre-existing external paths). There are 8 anchor mismatches, all to `0001-enforcement.md#amendment-2026-12-15`. The heading is "Amendment 2026-12-15 and 2026-12-16: the hand-maintained policy layer is dropped", so the anchor does not resolve. The files that carry the link are `.planning/REQUIREMENTS.md`, `0001-development-baseline.md`, `0003-state-and-engine.md`, `docs/code/README.md` (twice), `review-checklist.md`, `code-review.md`, `platform-proof.md` and `build/README.md`. The repository's own doc-links helper does not appear to check fragments.
- `.planning/PROJECT.md` line 79 still says "twelve custom analyzers" and line 94 lists only the old rules. This is history, and the orchestrator was to update it at the end.

## Gaps and findings

No BLOCKER. Every goal is met in substance.

| # | Severity | Finding |
| --- | --- | --- |
| 1 | WARNING (creator decision) | `required-cases.json` of `tools/verification` still binds 532 case ids to test names. This is arguably a leftover of the dropped "test-name catalog". |
| 2 | WARNING | The `Compile Remove` list in the Phase1.Tests csproj is still hand-typed paths (allowed by master plan row 102, but a list). |
| 3 | WARNING | `content.native-permissions` case text is stale: it promises guarded-member proof that no longer exists. Its coverage fell from 252 to 18 tests (known, open in 29-SUMMARY). |
| 4 | INFO | 8 doc links use an anchor that does not exist (`#amendment-2026-12-15`). Fix by linking `#amendment-2026-12-15-and-2026-12-16-the-hand-maintained-policy-layer-is-dropped` or renaming the heading. |
| 5 | INFO | Stale references to `docs/code/provenance/` in `rebind-gates.cjs` and `DocumentationValidator.cs`. `PROJECT.md` still says "twelve custom analyzers". |
| 6 | INFO | CA1505 and CA1506 have no dedicated proof beyond the clean strict build. |
| 7 | INFO | The PR description must say that policy tests were removed (the amendment's consequence). I did not check it. |
