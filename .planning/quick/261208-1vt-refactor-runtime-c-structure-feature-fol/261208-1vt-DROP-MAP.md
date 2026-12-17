# Drop map of quick task 261208-1vt (row 100)

## Purpose and status

Status: approved by the creator on 2026-12-16 with the answers in the section 'Creator's decisions of 2026-12-16', which override the lists and recommendations below wherever they differ. Nothing on the lists below has been deleted or edited yet; rows 101 to 104 do that work.

- HEAD of the run: `8dc9d8a23a36424c5aa1d51cdc889d28aace9c61` (branch `feature/261208-1vt-code-structure-refactor`).
- Basis: the amendment of 2026-12-15 in `261208-1vt-CONTEXT.md` (drop the hand-maintained policy layer; keep analyzers, behavior tests, headless gameplay checks, `RequireThread`, BannedSymbols, editorconfig rules, core and multiplayer-abstractions without a Godot reference, the inspection hub) and rows 101 to 104 of `261208-1vt-PLAN.md`.
- Counts: 200 files in `src/godot-game/tests/verification` (116 behavior, 19 analyzer, 65 policy); 30 delete, 26 edit, 144 keep; 72 files outside that folder that read a dropped file or must change with one (13 delete, 55 edit, 4 keep, the rest listed with their row); 5 moved entries (behavior tests that live in a file that is dropped or edited, plus the project file).
- The classification is `261208-1vt-100-CLASSES.json`; every reason in it names its evidence. Categories: behavior (the code under test runs), analyzer (SCR rules and their tests), policy (a test that mirrors a list, a hash, a catalog, a document or a source line).

## Creator's decisions of 2026-12-16 (override everything below where they differ)

Answers to the 13 questions, given one by one. Rows 101 to 104 plan from these.

1. Replace and trim: the fourth `--pr` repository method is NOT replaced by a graph test (see the follow-up under 7). `DocumentationValidator` is cut to link and index checks; the two documentation test classes stay.
2. Delete `generated-syntax-adaptations.json`, `engine-adaptations.json` and `GeneratedSyntaxAdapterTests` with the other generated-code pins.
3. Test-side `GeneratedCallSiteAdapters.cs` goes with its tests; in the two runtime files edit only the justification text, and remove a block only if the strict build stays clean without it.
4. Drop exactly the source-scanning tests listed in question 4 (and the one `Source(...)` check); keep every other test of those files.
5. Keep both `HubResourceRetentionTests` tests and `RuntimeSources.cs`.
6. DIFFERS from the recommendation: delete `docs/code/register.json` and `rule-matrix.md` as well as their validator and tests (row 103), and remove the pages that link them and every link to them (row 104).
7. DIFFERS from the recommendation: drop the hand-maintained project list: delete `ProjectEvaluator`, `GraphTests`, `GraphFixture` and `projects.json`. Follow-up answer: the `--pr` repository row keeps only the documentation methods (`DocumentationTests`, `DocumentationProjectTests`); `Rule34_DeclaredVisibility_Accepted` is removed with no replacement. Everything that reads `projects.json` or the graph classes (see the readers in this map: `structure.cjs`, `gameplay-checks/check.cjs`, `repository-layout.test.cjs` and others) must be edited in the same row.
8. Keep the runner and `PinsTests`; drop only the hash and exact-source-line pins (`PinEdgeTests` 1, `RunnerContractTests` 5).
9. Delete `RandomContractTests.Symbols_ExactAdapterBoundary_RejectsAdjacentUses` and `ControlledInputPolicy.cs`.
10. Accept the loss of `TestMethodNameTests` and `TestSourceIndex`.
11. DIFFERS from the recommendation: delete the three `docs/code/provenance/*` files and every link to them.
12. Drop the 423 module-hash pins in the asset-pipeline `required-cases.json`; keep the case list and evidence scenarios.
13. DIFFERS from the recommendation: delete `Phase07WorldTests` (it reads `.tscn` lines).

## Run at HEAD

Measured once on HEAD `8dc9d8a23a36424c5aa1d51cdc889d28aace9c61` with the whole verification project and the headless gameplay groups. Nothing was repaired, edited or re-pinned; the failures below are recorded as found. The record is `261208-1vt-100-RUN.json` (the amendment's second reference for plan 29).

**Whole verification project (proof gate, label plan-100).** Verdict `GATE FAIL NEW_FAILURE`, expected for this row. `check.cjs --pr` passed (exit 0, 133 s); the surface check passed (32 ok, 0 bad, 0 missing); the whole test project ran 7045 s (about 1 h 57 min) and the failures were re-run alone in 36 s; the gate took 7215 s in all.

| | At 13a969f0 (baseline) | At HEAD |
| --- | --- | --- |
| Tests | 2350 | 2376 |
| Passed | 1987 | 2009 |
| Failed | 363 | 367 |
| Skipped | 0 | 0 in the gate record (the test host line reports 362 failed and 5 skipped; the gate lists all 367 as failures) |

Classes of the 367 failures: 363 BASELINE (the same names as at 13a969f0), 3 DRIFT, 0 INTERFERENCE, 1 NEW. Baseline failures that no longer fail: 0. 22 more tests pass than at the baseline (2009 against 1987).

Failures per test class, with the category and disposition of the file in this map:

| Test class | Failed | Class | Category / disposition | Cause as measured |
| --- | --- | --- | --- | --- |
| `ExemptionTests` | 193 | BASELINE | policy / delete | `CALLER_CASE_REQUIRED` 151, `REPOSITORY_DIRECTORY` 35, `PRODUCER_STAGE_DIRECTORY` 7 (stage directories of the ac-08 repository chain are missing) |
| `ContentNativePermissionTests` | 89 | BASELINE | behavior / edit | `DirectoryNotFoundException` on a path under the temp folder (the `Load_*` tests, which this map keeps; cause not investigated further) |
| `EngineGeneratedTests` | 61 | 60 BASELINE, 1 DRIFT | policy / delete | `PRODUCER_STAGE_DIRECTORY` 60; the drift one fails on the pinned producer hash |
| `CharacterPresentationTests` | 5 | BASELINE | behavior / edit | `ANIMATION_NATIVE_REPORT_REQUIRED` (the native report of the asset run is missing) |
| `RunnerProcessFixture` | 4 | BASELINE | policy / edit | "Not run (due to explicit test filtering)" |
| `CharacterBowTests` | 3 | BASELINE | behavior / keep | `BOW_NATIVE_REPORT_REQUIRED` |
| `CharacterFitTests` | 3 | BASELINE | behavior / keep | `CHARACTER_NATIVE_REPORT_REQUIRED` |
| `WorldInspectorTests` | 2 | BASELINE | behavior / keep | `WORLD_INSPECTOR_REPORT_REQUIRED` |
| `RunnerContractTests` | 2 | 1 BASELINE, 1 DRIFT | policy / edit | one deliberate-failure test; the drift one fails on a repository source hash |
| `FoundationPermissionTests`, `GodotCallSiteAdapterTests`, `SuppressionTests` | 1 each | BASELINE | policy / delete | the same missing stage directories |
| `GeneratedCallSiteAdapterTests` | 1 | DRIFT | policy / delete | fails on the pinned hash of the test project |
| `FoundationLanRunnerTests` | 1 | NEW | behavior / keep | see below |

So 258 of the 367 failures sit in files on the delete list (`ExemptionTests`, `EngineGeneratedTests`, `FoundationPermissionTests`, `GeneratedCallSiteAdapterTests`, `GodotCallSiteAdapterTests`, `SuppressionTests`). Dropping those files removes 70 percent of the failures without a repair. The 89 in the `Load_*` tests of the edit file `ContentNativePermissionTests` stay with the kept tests; the other behavior failures need the native reports of the asset run, which do not exist in this checkout.

NEW failure: `FoundationLanRunnerTests.Evidence_MalformedSubjects_AreRejected` (behavior, kept). It fails with `CHILD_TIMEOUT` after 35 s in `tools/lan-checks/runner-fixture.cjs` and fails again when re-run alone, so it is not interference. This row changes no source file; the cause (a child process timeout on a loaded machine, or a real change) was not measured. It is listed, not repaired.

Drift (known pins): `EngineGeneratedTests.Check_EmittedEngineSpans_RequiresAuthenticatedOrigin` and `GeneratedCallSiteAdapterTests.Check_GeneratedCallSites_HavePinnedOrigin` fail on the stale `phase1-baseline-mtp` pin (the hash of the test project that every `Compile Include` edit changes, deferred item of plan 05); `RunnerContractTests.Reconcile_WrongAndEmptySelections_Rejected` fails on the `REPOSITORY_SOURCE_HASH` pin of the ac-08 chain. All three pins are in the dropped layer. The catalog drift: `catalog.cjs` and `catalog.json` still list the `register` and `engine` groups with cases bound to files that fail here (`verification.engine` fails in the headless run for the same reason).

**Headless groups (`check.cjs --tier 2`, 101 required checks, 58 min).** Status `fail`, 75 of 101 pass, no change of the checkout during the run (`sourceChanged` false). The gameplay checks are green:

| Group | Result |
| --- | --- |
| `basic.headless` | pass |
| `phase06.headless.*` (world, start, inventory, combat, lifecycle, lan-privacy) | 6 of 6 pass |
| `phase07.headless.*` (clock, sales, roles, gathering, hunting, safety, hauling, walls, repairs, main-tiers, guards, clearing, lan.races, lan.orders, lan.spectator) | 15 of 15 pass |
| `lan-checks.network.*` and `lan-checks.runner.tracer` | 6 of 6 pass |
| `phase06.packaged` | fail: `SUPPORT_SOURCE_IDENTITY src/godot-game/foundation/FoundationInput.cs` (a source-hash pin of a moved runtime file, not a missing export template) |
| `asset-pipeline.*` | 24 fail, the rest pass: `SUPPORT_SOURCE_IDENTITY` 10 (`source.publication`, `export.feasibility`, `content.source-relations`, `content.domain-relations`, `content.census`, `content.native-permissions`, `source.packaged-expectations`, `text.catalog`, `export.hub-consumer`, `export.portability`), `CHILD_FAILED` 4, `CAPTURED_ROOT_REQUIRED` 2, `IDENTITY_BINDING_SOURCE` 2, and one each `EXPORT_SOURCE_CASE`, `RESOURCE_MISSING`, `SCENARIO_MODULE`, `EVIDENCE_NATIVE_HOST_POLICY` (the stale guarded-host format of plan 01), `TEXT_OWNED_AUDIO_RETIREMENT`, `SUPPORT_CASE_BINDING` |
| `verification.engine` | fail (origin-fixed) |

The 26 failures are pins of source identity, source text and the dropped engine-policy layer, plus the old `.phase4` capture roots; no gameplay check fails. This confirms the amendment's reading that the headless gameplay checks are the part worth keeping and that the hash and policy pins are the part that no longer holds.

## What check.cjs --pr needs

`check.cjs --pr` selects four catalog rows (`basic.strict-build`, `basic.repository`, `basic.pure`, `basic.headless`) plus three node controls (`basic.test.cjs`, `catalog.test.cjs`, `runner.test.cjs`).

| Check | What it reads that the amendment drops | What breaks |
| --- | --- | --- |
| `basic.strict-build` | the test project with its 162 `Compile Include` lines, among them every dropped file | The build fails the moment one listed file is deleted; row 102 must write the project with globs that pull no engine-touching file in. `FoundationLinkedSources.cs` goes with it and `BuildFixture.cs` line 48 copies its list. |
| `basic.repository` | four hard-coded test methods in `basic.cjs`: `GraphTests.Evaluate_DeclaredProjectsAndTypes_Accepted` (kept), `DocumentationTests.Check_RepositoryIndex_ResolvesAuthority` (kept; reads `RegisterValidator` and `DocumentationValidator`), `DocumentationProjectTests.Check_ActualProjectPages_MatchesEvaluatedReferences` (kept; reads `DocumentationValidator`) and `ArchitectureRuleTests.Rule34_DeclaredVisibility_Accepted` (goes with the visibility exemptions) | `verifyTestResults` fails when a listed method is not discovered. Row 103 replaces the fourth method; the two documentation methods stay only if `DocumentationValidator.cs` is edited to stop reading the rule matrix, the register and the suppression policy (question Q1, Q6). |
| `basic.pure` | `--filter-trait Tier=1` over the project: 799 Tier=1 test methods in 78 files (748 of them in the Phase06 and Phase07 files); 13 are on the delete list (`CurrentReplayTests` 4, `ReplayFixtureSettingsTests` 6, `RegisterSizeLimitTests` 3); the edit list removes at least 2 more (`Rule34_DeclaredVisibility_Accepted`, one `EngineBoundaryTests` test) | The filter still finds hundreds of tests, so the check stays meaningful. Nothing fails by itself, but the project must build first. |
| `basic.headless` | the game only (Tier 2, Godot headless) | Reads no dropped file. |
| `basic.test.cjs`, `catalog.test.cjs`, `runner.test.cjs` | `catalog.test.cjs` reads `tools/verification/required-cases.json` (lines 124, 265, 333, 378, 397) and expects `verification.rules` and its ids; `runner.test.cjs` reads the `lan-checks` and `gameplay-checks` `required-cases.json` (lines 201, 404) | They fail until row 103 edits the manifests and the expectations together. |

Catalog fields. `catalog.cjs` builds the `verification.<group>` rows from the groups of `tools/verification/required-cases.json` through its `ruleInputs` map (rules, graph, engine, runner, pins, platform, register, docs, state) and throws `CATALOG_EMPTY_VERIFICATION_GROUP` for a group with no case. The manifest has 686 cases. Cases that bind to a test in a file on the delete list: rules 38 of 457, engine 7 of 22, register 46 of 47; graph, runner, pins, platform, docs and state lose none. So `register` is almost empty and `engine` loses a third; row 103 removes the `register` group and its `ruleInputs` entry (and the `engine` entries that name `engine-generated-spans.json` and `generated-callsite-adaptations.json`), and edits `catalog.json` so its `impact` entries and the generated rows agree. Eight cases carry `repositoryStages`, `callerStages` or `producerStages`; they bind to `ExemptionTests`, `GodotCallSiteAdapterTests` and `EngineGeneratedTests` and go with those files. The `inputs` list of the manifest is the whole-repository hash pin the amendment drops.

Two more manifests carry bindings to deleted tests: `tools/gameplay-checks/required-cases.json` has a `core.permissions` case bound to `FoundationPermissionTests` (and `repositorySha256` pins), and `tools/lan-checks/required-cases.json` has a `core.permissions` case bound to `FoundationLanPermissionTests`. `check.cjs --tier` fails on both until they are edited in row 101.

Proposal for row 103, the smallest `--pr` that stays meaningful: (1) the strict solution build with the analyzers, (2) the analyzer tests, (3) `basic.pure` with the Tier=1 behavior tests, (4) the repository check reduced to the project graph and the documentation links (`GraphTests`, `DocumentationTests`, `DocumentationProjectTests`; the fourth method replaced by a graph test that remains), (5) one headless smoke (`basic.headless`), (6) the three node controls with edited expectations. The catalog keeps the `rules`, `graph`, `runner`, `pins`, `platform`, `docs` and `state` groups.

## Delete list

| File | Kind | Size | Row | Why | Read by |
| --- | --- | --- | --- | --- | --- |
| `src/godot-game/tests/verification/AnalyzerInputIdentityTests.cs` | policy | 70 lines, 1 tests | 103 | One test: hashes the repository snapshot through tools/verification/check.cjs and the inputs list of required-cases.json, so it exercises the whole-repository hash pin the amendment drops. | planning-history 8, tools/verification 1 |
| `src/godot-game/tests/verification/ConsumerPolicyTests.cs` | policy | 89 lines, 2 tests | 101 | 2 tests: Check_EvaluatedBranches_RejectsActiveEngineCalls checks EngineAccessPolicy and Check_ConditionalSuppression_RejectsAnalyzerEscape checks ExemptionValidator.CheckSource against the exemption registry; both mirror dropped lists. | docs 1, planning-history 7, tools/verification 1 |
| `src/godot-game/tests/verification/ControlledInputPolicy.cs` | policy | 90 lines, 0 tests | 103 | Only user is RandomContractTests.Symbols_ExactAdapterBoundary_RejectsAdjacentUses, which pins the exact path src/godot-game/core/ReplayRandom.cs and adjacent file names; question Q9. | planning-history 7, tests/verification 1, tools/verification 1 |
| `src/godot-game/tests/verification/CurrentReplayTests.cs` | policy | 151 lines, 8 tests | 101 | 8 tests (4 Tier=1) check the historical-replay snapshot path lists of current-replay.cjs, the historical source replay the amendment drops. | planning-history 3, tools/verification 1 |
| `src/godot-game/tests/verification/EngineAccessPolicy.cs` | policy | 857 lines, 0 tests | 101 | 857 lines, no test: 132 runtime type names and the per-member key list for engine access plus the semantic check; the first item of the amendment. | docs 2, planning-history 100, planning-project 1, tests/verification 8, tools/asset-pipeline 2, tools/verification 1 |
| `src/godot-game/tests/verification/EngineGeneratedTests.cs` | policy | 1580 lines, 5 tests | 101 | 1580 lines, 5 tests, 59 rows: pins engine-generated-spans.json span by span and replays the historical generator output; the second item of the amendment. | planning-history 60, planning-project 2, tests/verification 6, tools/game-tests 1, tools/verification 3 |
| `src/godot-game/tests/verification/EngineOperationTests.cs` | policy | 64 lines, 2 tests | 101 | 2 tests call EngineAccessPolicy.Check on synthetic subjects (method-group escape, inherited members); they exist only to test the engine-access list. | planning-history 6, tools/verification 1 |
| `src/godot-game/tests/verification/ExemptionTests.cs` | policy | 1408 lines, 24 tests | 102 | 1408 lines, 24 tests, 186 rows: the exemption registry mirror (exemptions.json permissions, stage rows, pins); 193 of the 363 baseline failures. | docs 2, planning-history 62, planning-project 2, tests/verification 1, tools/game-tests 1, tools/gameplay-checks 1, tools/lan-checks 1, tools/verification 3 |
| `src/godot-game/tests/verification/ExemptionValidator.cs` | policy | 708 lines, 0 tests | 102 | 708 lines, no test: validates suppression and generated-origin claims against exemptions.json and FoundationLinkedSources; the registry mirror. | docs 3, planning-history 58, planning-project 2, tests/verification 7, tools/game-tests 1, tools/lan-checks 1, tools/verification 1 |
| `src/godot-game/tests/verification/FoundationLanPermissionTests.cs` | policy | 274 lines, 2 tests | 101 | 2 tests: Permissions_AdjacentLanMisuse_IsRejected holds a 45-tuple native table and an 8-type public list and Permissions_GameplayAdapters_RejectMissingGuardAndAdjacentSignature checks five adapter signatures; both mirror the engine-access key list. | planning-history 32, tools/lan-checks 1, tools/verification 1 |
| `src/godot-game/tests/verification/FoundationLinkedSources.cs` | policy | 174 lines, 0 tests | 102 | 174 lines, 162 hard-coded engine-free source paths compiled by the test project; the third item of the amendment (row 102 replaces it by globs). | planning-history 34, quick-tools 1, tests/verification 3, tools/verification 1 |
| `src/godot-game/tests/verification/FoundationPermissionTests.cs` | policy | 186 lines, 1 tests | 101 | 1 test (EventAccess_ProductionCalls_RequireAuthenticPrecedingGuard) scans production sources against the engine-access key tables with forged neighbors; mirror of the list. | planning-history 31, tests/verification 1, tools/gameplay-checks 1, tools/verification 2 |
| `src/godot-game/tests/verification/GeneratedCallSiteAdapterTests.cs` | policy | 105 lines, 2 tests | 101 | 2 tests pin generated call-site origins and permissions to generated-callsite-adaptations.json. | planning-history 30, tools/verification 1 |
| `src/godot-game/tests/verification/GeneratedExportLayoutTests.cs` | policy | 267 lines, 2 tests | 101 | 2 tests authenticate Windows SDK export sources and exact line permissions (generated-layout-adaptations.json spans). | planning-history 15, tools/asset-pipeline 1, tools/verification 1 |
| `src/godot-game/tests/verification/GeneratedLayoutAdapterTests.cs` | policy | 200 lines, 3 tests | 101 | 3 tests pin generated layout bytes, origin hashes and member targets to generated-layout-adaptations.json. | planning-history 12, tools/verification 1 |
| `src/godot-game/tests/verification/GeneratedSurfaceScanner.cs` | policy | 160 lines, 0 tests | 101 | Validates xUnit producer identities against generated-callsite-adaptations.json; used only by deleted tests and by RegisterValidator, which row 103 edits. | planning-history 13, planning-project 1, tests/verification 2, tools/verification 1 |
| `src/godot-game/tests/verification/GeneratedSyntaxAdapterTests.cs` | policy | 158 lines, 2 tests | 101 | 2 tests pin two generated syntax spans to generated-syntax-adaptations.json (not named by the amendment but the same mechanism; question Q2). | planning-history 10, tools/verification 1 |
| `src/godot-game/tests/verification/GodotCallSiteAdapterTests.cs` | policy | 131 lines, 1 tests | 101 | 1 test: sixteen observed Godot call-site permissions, an adjacent-call span pin. | planning-history 30, tests/verification 2, tools/verification 2 |
| `src/godot-game/tests/verification/RegisterSizeLimitTests.cs` | policy | 72 lines, 3 tests | 101 | 3 tests (Tier=1) read the engine-generated-spans.json registry at its size limit; the registry goes with row 101. | planning-history 4, planning-project 1, tools/verification 1 |
| `src/godot-game/tests/verification/RegisterTests.cs` | policy | 635 lines, 36 tests | 103 | 36 tests call RegisterValidator.Validate on mutated copies of register.json (proof paths, exemptions, matrix rows, resolutions): the register test bindings the amendment drops (question Q6). | planning-history 16, tools/game-tests 1, tools/verification 1 |
| `src/godot-game/tests/verification/ReplayFixtureSettings.cs` | policy | 47 lines, 0 tests | 101 | Holds the 33 historical .editorconfig bytes of 13a969f0 for the historical source replay; only EngineGeneratedTests and its own test use it. | tests/verification 2 |
| `src/godot-game/tests/verification/ReplayFixtureSettingsTests.cs` | policy | 76 lines, 6 tests | 101 | 6 tests (Tier=1) pin the historical .editorconfig byte hash and the global-usings generator of the historical replay. | none |
| `src/godot-game/tests/verification/RuleBindingTests.cs` | policy | 190 lines, 10 tests | 103 | 10 tests bind 77 rule ids to proof methods through register.json and rule-matrix.md; the test bindings and equality the amendment drops. | planning-history 9, tools/verification 1 |
| `src/godot-game/tests/verification/RuleBindingValidator.cs` | policy | 187 lines, 0 tests | 103 | Reconciles register.json mechanism symbols and proof methods; used only by RuleBindingTests and DocumentationValidator (edited by row 103). | docs 1, planning-history 8, tests/verification 2, tools/verification 1 |
| `src/godot-game/tests/verification/RuleDefinitions.cs` | policy | 79 lines, 0 tests | 103 | Names the source symbol or editorconfig line of each rule id for the binding validator (literal paths into the test project and .editorconfig); only RuleBindingValidator uses it. | planning-history 7, tests/verification 1, tools/verification 1 |
| `src/godot-game/tests/verification/RuleMatrix.cs` | policy | 93 lines, 0 tests | 103 | Renders the rule-matrix.md rows for the text equality check against docs/code/rule-matrix.md. | docs 2, planning-history 18, tests/verification 2, tools/verification 1 |
| `src/godot-game/tests/verification/SuppressionTests.cs` | policy | 120 lines, 3 tests | 102 | 3 tests scan every FoundationLinkedSources path and the exemption registry with ExemptionValidator. | docs 2, planning-history 37, planning-project 1, tests/verification 2, tools/lan-checks 1, tools/verification 1 |
| `src/godot-game/tests/verification/TestMethodNameTests.cs` | policy | 89 lines, 6 tests | 103 | 6 tests index every test method and compare names with the required-cases.json catalog (the test-name catalog); question Q10 for the naming convention itself. | docs 3, planning-history 11, tests/verification 1, tools/verification 1 |
| `src/godot-game/tests/verification/TestSourceIndex.cs` | policy | 80 lines, 0 tests | 103 | Indexes test methods by name for the catalog and rule-binding checks; used only by the deleted binding tests. | docs 3, planning-history 8, tests/verification 4, tools/verification 1 |
| `src/godot-game/tests/verification/Verification/AdapterTargets.cs` | policy | 33 lines, 0 tests | 101 | Reads [SuppressMessage] Target constants for generated-adapter tests; users are ConfigurationTests (generated-origin test, deleted part), GeneratedCallSiteAdapterTests, GeneratedLayoutAdapterTests and GeneratedSurfaceScanner. | planning-history 5, tests/verification 4, tools/verification 1 |
| `docs/code/engine-generated-spans.json` | docs | outside tests/verification | 101 | Generated-code span pins: 220 exact spans of emitted generator output; the second item of the amendment. | docs 4, planning-history 77, planning-project 1, proof-gate 1, quick-tools 2, tests/verification 4, tools/asset-pipeline 1, tools/game-tests 1, tools/lan-checks 1, tools/other 1, tools/verification 4 |
| `docs/code/generated-callsite-adaptations.json` | docs | outside tests/verification | 101 | Generated call-site permission pins (16 Godot call sites, xUnit producer origins); named by the amendment. | docs 1, planning-history 60, planning-project 1, quick-tools 4, tests/verification 8, tools/asset-pipeline 1, tools/game-tests 1, tools/lan-checks 1, tools/verification 2 |
| `docs/code/generated-layout-adaptations.json` | docs | outside tests/verification | 101 | Generated layout line and member pins; named by the amendment. | docs 2, planning-history 20, planning-project 1, tests/verification 4, tools/asset-pipeline 2, tools/verification 1 |
| `docs/code/generated-syntax-adaptations.json` | docs | outside tests/verification | 101 | Two generated syntax spans of the same mechanism, not named by the amendment (question Q2). | docs 1, planning-history 9, planning-project 1, tests/verification 2, tools/verification 1 |
| `docs/code/engine-adaptations.json` | docs | outside tests/verification | 102 | Exemption registry sibling (KZ-EX ids such as KZ-EX-GODOT-REPORT-01) read by ConfigurationTests, ExemptionValidator and RegisterSizeLimitTests; not named by the amendment but the same mechanism as exemptions.json (question Q2). | docs 3, planning-history 9, runtime 1, tests/verification 4, tools/verification 1 |
| `src/godot-game/tools/verification/current-replay.cjs` | tools/verification | outside tests/verification | 101 | Historical source replay tool of CurrentReplayTests; the amendment drops the historical replays. | planning-history 54, planning-project 2, tools/other 1, tools/verification 2 |
| `src/godot-game/tools/code-rules/EngineGeneratedSyntax.cs` | analyzers | outside tests/verification | 101 | 1368 lines of generated-span tables compiled into the analyzers; replaced by the generated-code exclusion. | analyzers 1, planning-history 35, quick-tools 2, tests/verification 1, tools/lan-checks 1, tools/verification 1 |
| `src/godot-game/tools/code-rules/GeneratedLayout.cs` | analyzers | outside tests/verification | 101 | Generated layout span permission for LineLengthAnalyzer; replaced by the generated-code exclusion. | analyzers 1, docs 1, planning-history 19, planning-project 1, tests/verification 1, tools/asset-pipeline 2, tools/verification 1 |
| `src/godot-game/tools/code-rules/GeneratedSyntax.cs` | analyzers | outside tests/verification | 101 | Router from the analyzers to EngineGeneratedSyntax.IsPermitted; goes with the tables. | analyzers 6, docs 1, planning-history 14, tests/verification 2, tools/verification 1 |
| `docs/code/visibility-exemptions.json` | docs | outside tests/verification | 102 | Public-type list (19 rows) and its mirror in ArchitecturePolicy; named by the amendment. | docs 3, planning-history 42, quick-tools 1, tests/verification 6, tools/asset-pipeline 1, tools/lan-checks 1, tools/verification 1 |
| `docs/code/exemptions.json` | docs | outside tests/verification | 102 | Exemption registry (suppression permissions, locks, stage rows) mirrored by ExemptionValidator and ExemptionTests; named by the amendment; replaced by [SuppressMessage] justifications. | docs 7, planning-history 20, tests/verification 8, tools/asset-pipeline 1, tools/game-tests 1, tools/lan-checks 1, tools/verification 1 |
| `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/local-mtp-pin.cjs` | quick-tools | outside tests/verification | 101 | Rewrites generated-callsite-adaptations.json to repin the stale phase1-baseline-mtp entry; the file it edits goes with row 101. | quick-tools 1 |
| `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/focus-repinned.cjs` | quick-tools | outside tests/verification | 101 | Wraps local-mtp-pin.cjs for proof-gate --focus runs; meaningless once generated-callsite-adaptations.json is gone. | none |

Why these go, by group:

- Engine-access list and its mirrors (row 101): `EngineAccessPolicy.cs` is the key list; `ConsumerPolicyTests`, `EngineOperationTests`, `FoundationPermissionTests` and `FoundationLanPermissionTests` test the list against a fixture of the list; `EngineBoundaryTests` and `ContentNativePermissionTests` lose their mirror tests (edit list).
- Generated-code span pins (row 101): `EngineGeneratedTests`, `GeneratedCallSiteAdapterTests`, `GeneratedLayoutAdapterTests`, `GeneratedSyntaxAdapterTests`, `GodotCallSiteAdapterTests`, `GeneratedExportLayoutTests`, `GeneratedSurfaceScanner`, `CurrentReplayTests`, `ReplayFixtureSettings(Tests)`, `AdapterTargets`, the four `docs/code/*adaptations/spans` JSON files, the three `tools/code-rules` generated-syntax sources and `current-replay.cjs`; the analyzers lose only their `IsPermitted` call.
- Registry mirrors (row 102): `ExemptionTests`, `ExemptionValidator`, `FoundationLinkedSources`, `SuppressionTests`, `visibility-exemptions.json`, `exemptions.json`, `engine-adaptations.json`.
- Catalogs, hash chains and text equality (row 103): `RegisterTests`, `RuleBindingTests`, `RuleBindingValidator`, `RuleDefinitions`, `RuleMatrix`, `TestMethodNameTests`, `TestSourceIndex`, `AnalyzerInputIdentityTests`, `ControlledInputPolicy`, `RegisterSizeLimitTests` (row 101 in the table because it pins the span files too).
- Two scratch pin tools in the quick folder (`local-mtp-pin.cjs`, `focus-repinned.cjs`) exist only to re-pin the dropped producer hash.

## Edit list

| File | Kind | Size | Row | Why | Read by |
| --- | --- | --- | --- | --- | --- |
| `src/godot-game/tests/verification/AppearanceStateTests.cs` | behavior | 236 lines, 6 tests | 102 | 5 of 6 tests assert corpse and appearance behavior (kept); Visibility_CompilerValidControls_EnforcesExactIdentity feeds ArchitecturePolicy.Visibility with a copy of visibility-exemptions.json and goes. | planning-history 15, tests/scenarios 1, tools/asset-pipeline 1, tools/verification 1 |
| `src/godot-game/tests/verification/ArchitecturePolicy.cs` | policy | 290 lines, 0 tests | 102 | Holds both the public-type list mirror (Visibility, VisibilityRepository, 19 hard-coded names) that goes and the Model, Mapping, ServiceLocator and Enum checks of Rule63 to Rule81 that stay. | docs 7, planning-history 33, tests/verification 11, tools/asset-pipeline 1, tools/verification 1 |
| `src/godot-game/tests/verification/ArchitectureRuleTests.cs` | policy | 427 lines, 20 tests | 102 | 4 of 20 tests (Rule34_DeclaredVisibility_Accepted, Rule34_AdjacentPublicModel_Rejected, Visibility_RegistryShape_KeysByFullTypeNameOnly, Scan_ProductionVisibility_RejectsUnregisteredPublicType) pin visibility-exemptions.json and go; the 16 Rule63 to Rule81 model tests stay. | docs 3, planning-history 14, tests/verification 2, tools/game-tests 2, tools/verification 1 |
| `src/godot-game/tests/verification/AssetPipelinePaths.cs` | behavior | 105 lines, 0 tests | 101 | Path helper of the content Load tests (stays); line 74 lists GeneratedCallSiteAdapters.cs and GeneratedReportAdapter.cs by file name in an exclusion list that row 101 must update if it removes either file. | planning-history 4, tests/verification 2, tools/verification 1 |
| `src/godot-game/tests/verification/BuildFixture.cs` | analyzer | 212 lines, 0 tests | 102 | Isolated build copy used by all analyzer and rule tests; line 48 copies every path of FoundationLinkedSources.Paths, which row 102 deletes, so that loop must be replaced by a glob copy. | docs 1, planning-history 41, tests/verification 15, tools/lan-checks 1, tools/verification 1 |
| `src/godot-game/tests/verification/CharacterPresentationTests.cs` | behavior | 370 lines, 15 tests | 102 | 13 of 15 tests assert character presentation behavior (kept); PublicBoundary_ExpectedDeclaration_PreservesExactIdentity and PublicBoundary_ExpandedRegistry_IsRejected use ArchitecturePolicy.Visibility and visibility-exemptions.json and go. | planning-history 19, tools/asset-pipeline 1, tools/verification 1 |
| `src/godot-game/tests/verification/ConfigurationTests.cs` | policy | 753 lines, 15 tests | 103 | 15 tests: Check_GameCompileItems_NameExistingFiles (Compile Include names, row 102 owns the list), Check_RuntimeEditorConfig_EnforcesNamespaceRules (pins .editorconfig lines) and Check_GeneratedReportAdapter_HasPinnedOrigin plus Analyze_GeneratedReportPermission_RejectsOutsideMethod (generated-origin pins, row 101) go; the BannedSymbols, strict-policy and real-consumer build tests stay. The static helpers Dotnet(...) and Projects[] are used by AnalyzerSourceConsumerTests, EnforcementTests, EngineRun, AnalyzerVerifier and ContinuationIndentAnalyzerTests and must be moved to a support file (for example DotnetLaunch.cs) before the file shrinks. | planning-history 18, planning-project 1, runtime 1, tests/verification 11, tools/verification 1 |
| `src/godot-game/tests/verification/ContentInspectorTests.cs` | behavior | 999 lines, 44 tests | 101 | 44 tests: 8 Load_* and ResourcePath_* tests start the content pack loader and assert behavior (moved list, kept); 35 Authorize_* tests and Observe_Inspection_RecordsActualGeneratedDiagnostics mirror the engine-access key list and generated diagnostics and go. | docs 2, planning-history 32, tests/verification 2, tools/asset-pipeline 1, tools/verification 1 |
| `src/godot-game/tests/verification/ContentNativePermissionTests.cs` | behavior | 1996 lines, 20 tests | 101 | 20 tests: 19 Load_*, Repair_* and ResourcePath_* tests start ContentPack and the layouts (moved list, kept); Check_PresenterNative_RequiresExactGuardedMember with its 262 InlineData rows mirrors the engine-access keys and goes. | docs 1, planning-history 31, planning-project 1, tools/asset-pipeline 4, tools/verification 1 |
| `src/godot-game/tests/verification/DocumentationValidator.cs` | policy | 155 lines, 0 tests | 103 | Documentation validator that also calls RuleBindingValidator, RuleMatrix and the SuppressionPolicy checks (rule-matrix equality, register bindings); those calls go, the link and anchor validation stays. | docs 3, planning-history 20, tests/verification 5, tools/game-tests 1, tools/verification 1 |
| `src/godot-game/tests/verification/EnforcementTests.cs` | analyzer | 970 lines, 73 tests | 103 | 73 tests: the Rule01 to Rule45 consumer builds and format checks stay; Configure_FourColumnTabWidth_AcceptsPolicy, Configure_TabWidthDrift_RejectsPolicy, Configure_AsyncSuffixRequirement_RejectsPermissionDrift, Configure_AsyncEnumerableSuffix_RejectsPermissionDrift (exact .editorconfig lines) and Check_RegisteredLocks_AcceptsOnlyFinalNewlinePermission, Check_AdjacentLockPaths_RejectsMissingNewline (exemptions.json locks) go. | docs 2, planning-history 13, planning-project 1, tests/verification 1, tools/verification 1 |
| `src/godot-game/tests/verification/EngineBoundaryTests.cs` | policy | 141 lines, 4 tests | 101 | 3 of 4 tests (Check_GatewayBypass_RejectsExactSubject, Check_EngineSource_RequiresDeclaredGuardedAdapters, Check_EngineAccessEntries_ResolveToDeclaredMethods, the last Tier=1) call EngineAccessPolicy and go; Run_CoreState_PreservesEngineIndependence keeps the core-without-Godot proof. | planning-history 9, tools/verification 1 |
| `src/godot-game/tests/verification/GeneratedCallSiteAdapters.cs` | policy | 26 lines, 0 tests | 101 | Eight [assembly: SuppressMessage] blocks whose justifications say "exact origin and adjacent boundary tested"; go only if the strict build stays clean without them (question Q3). | docs 2, planning-history 2, tests/verification 4, tools/verification 1 |
| `src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj` | policy | 177 lines, 0 tests | 102 | 162 Compile Include lines mirror FoundationLinkedSources; row 102 replaces them with globs plus Compile Remove for engine-touching files and keeps InternalsVisibleTo. | build-config 1, docs 2, planning-history 64, planning-project 1, quick-tools 1, tests/verification 8, tools/asset-pipeline 1, tools/game-tests 1, tools/gameplay-checks 1, tools/lan-checks 1, tools/other 1, tools/verification 3 |
| `src/godot-game/tests/verification/Phase06InventoryInteractionTests.cs` | behavior | 394 lines, 14 tests | 103 | 14 Tier=1 tests: 11 assert inventory interaction behavior and stay; ProjectionWiring_WorkspaceSource_RecordsEachDrawAndReprojectsStaleReadback, PointerRelease_WorkspaceSource_RoutesByCommandToken and ItemInput_EveryPressBranch_HasDispatchCase parse runtime source of FoundationInventoryWorkspace and InventoryPanePointer and pin literal statements (question Q4). | planning-history 12, tools/verification 1 |
| `src/godot-game/tests/verification/Phase07SitePanelTests.cs` | behavior | 1287 lines, 24 tests | 103 | 24 tests: 23 behavior tests stay; SiteSource_SubmitAndRequest_StaySingle counts SubmitRunAction( and RequestRunCamp( occurrences in runtime source text (literal source pin, question Q4). | planning-history 12, planning-project 1, tools/verification 1 |
| `src/godot-game/tests/verification/Phase07WorldCueTests.cs` | behavior | 1148 lines, 24 tests | 103 | 24 tests: 22 behavior tests stay; CueSource_WindowHooks_RouteInterfaceSounds asserts literal source lines of FoundationCampWindow and FoundationCampLayout and CueAudio_PresentationDraw_SpreadsWithoutRandom ends with a source-text check (question Q4). | planning-history 9, tests/scenarios 1, tests/verification 1, tools/verification 1 |
| `src/godot-game/tests/verification/PinEdgeTests.cs` | policy | 116 lines, 5 tests | 103 | 5 tests on toolchain pins: Pins_EmptyRequiredInventory_RejectsVacuousRun rewrites required-cases.json cases and goes with the catalog; the other four reject adjacent toolchain pins and stay (question Q8). | planning-history 16, tools/asset-pipeline 1, tools/verification 1 |
| `src/godot-game/tests/verification/RandomContractTests.cs` | behavior | 367 lines, 13 tests | 103 | 13 tests (9 Tier=1): replay, parse and boundary tests assert behavior and stay; Symbols_ExactAdapterBoundary_RejectsAdjacentUses pins the exact adapter path through ControlledInputPolicy and goes (question Q9). | docs 3, planning-history 7, tests/verification 1, tools/verification 1 |
| `src/godot-game/tests/verification/RegisterValidator.cs` | policy | 1077 lines, 0 tests | 103 | 1077 lines: Validate and the binding checks go; Read, Parse and RequireSize (the size-limited JSON helpers) are still used by DocumentationProjects, SourceFileFormat, RunnerContractTests and PinEdgeTests and stay or move. | docs 1, planning-history 20, planning-project 2, tests/verification 15, tools/game-tests 1, tools/verification 1 |
| `src/godot-game/tests/verification/RunnerContractTests.cs` | policy | 796 lines, 39 tests | 103 | 39 tests on tools/verification/check.cjs reconcile and select: the five that load required-cases.json rows (Select_DeclaredPhases_RetainsImplementedCases, Select_InvalidDeclaredPhase_RejectsUnselectedCorruption, Run_DeclaredPhase_PublishesSeparateDeferredOwners, Run_RequiredPhase_RejectsUnresolvedAndMissingEvidence, Reconcile_WrongAndEmptySelections_Rejected) follow the catalog change; the evidence-reconcile tests stay (question Q8). | planning-history 35, tools/game-tests 1, tools/verification 1 |
| `src/godot-game/tests/verification/RunnerProcessFixture.cs` | policy | 354 lines, 4 tests | 103 | Writes a fixture required-cases.json (lines 209 to 248) whose shape follows the catalog change of row 103; 4 child-process tests of check.cjs stay. | planning-history 15, tests/verification 2, tools/game-tests 1, tools/verification 1 |
| `src/godot-game/tests/verification/SourceFileFormat.cs` | policy | 255 lines, 0 tests | 103 | Format checker used by EnforcementTests and SuppressionPolicy; ReadFinalNewlineExemptions reads exemptions.json (line list) and RequireEditorSetting pins .editorconfig lines: both go, the byte format check stays. | docs 4, planning-history 18, tests/verification 8, tools/verification 2 |
| `src/godot-game/tests/verification/SuppressionPolicy.cs` | policy | 85 lines, 0 tests | 102 | CheckRepository calls ExemptionValidator.CheckRepository (registry mirror, goes); CheckConfiguration, which rejects NoWarn and disabled analyzers in build files, stays with the warnings-as-errors rule. | docs 2, planning-history 6, tests/verification 4, tools/verification 1 |
| `src/godot-game/tests/verification/ThresholdTests.cs` | policy | 208 lines, 4 tests | 103 | 4 tests: Validate_NumericLimitOverflow_ReportsExactRule and Validate_PermutedNumericAndScopeInputs_PreservesVerdicts read numeric limits from register.json and go; the two analyzer boundary tests stay and move to .editorconfig thresholds in rows 27 and 28. | docs 1, planning-history 9, tools/verification 1 |
| `src/godot-game/tests/verification/TypeBoundaryScanner.cs` | policy | 156 lines, 0 tests | 101 | EngineAccess and the EngineAccessPolicy.Repository call of ValidateRepository go; Validate, RequireType and ValidateRepository keep the metadata boundary checks used by GraphTests and EngineBoundaryTests. | docs 6, planning-history 11, runtime 1, tests/verification 5, tools/verification 1 |
| `src/godot-game/tools/code-rules/BodyLengthAnalyzer.cs` | analyzers | outside tests/verification | 101 | Calls GeneratedSyntax.IsPermitted (line 53); the call is removed when the generated-code exclusion lands. The analyzer itself stays (SCR kept). | none |
| `src/godot-game/tools/code-rules/ContinuationIndentAnalyzer.cs` | analyzers | outside tests/verification | 101 | Calls GeneratedSyntax.IsPermitted (line 80); the call is removed. The analyzer stays. | none |
| `src/godot-game/tools/code-rules/LineLengthAnalyzer.cs` | analyzers | outside tests/verification | 101 | Calls GeneratedLayout and GeneratedSyntax.IsPermitted (lines 38 and 46); the calls are removed. The analyzer stays. | none |
| `src/godot-game/tools/code-rules/MemberOrderAnalyzer.cs` | analyzers | outside tests/verification | 101 | Calls GeneratedSyntax.IsPermitted (line 63); the call is removed. The analyzer stays. | none |
| `src/godot-game/tools/code-rules/NamedArgumentAnalyzer.cs` | analyzers | outside tests/verification | 101 | Calls GeneratedSyntax.IsPermitted (line 51); the call is removed. The analyzer stays. | none |
| `src/godot-game/tools/code-rules/ThisQualificationAnalyzer.cs` | analyzers | outside tests/verification | 101 | Calls GeneratedSyntax.IsPermitted (line 47); the call is removed. The analyzer stays. | none |
| `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/proof-gate.cjs` | proof-gate | outside tests/verification | 101 | Reads engine-generated-spans.json and runs --surfaces and the drift list; row 101 retires --surfaces and the drift list; planId already patched by this plan. | none |
| `docs/code/register.json` | docs | outside tests/verification | 103 | Test bindings (proof method names and paths per rule) go; what is left is documentation (row 104). | analyzers 1, docs 8, planning-history 30, tests/verification 8, tools/game-tests 1, tools/lan-checks 1, tools/verification 1 |
| `docs/code/rule-matrix.md` | docs | outside tests/verification | 103 | Generated rows are compared by text equality with RuleMatrix.cs; the equality check goes, the table is documentation (row 104). | docs 8, planning-history 24, planning-project 2, tests/verification 3, tools/verification 1 |
| `src/godot-game/tools/verification/required-cases.json` | tools/verification | outside tests/verification | 103 | Test-name catalog and repository hash inputs go; what remains selects the toolchain and any kept case (check.cjs of tools/verification). | docs 1, planning-history 55, quick-tools 1, tests/verification 8, tools/asset-pipeline 3, tools/game-tests 2, tools/lan-checks 5, tools/verification 4 |
| `src/godot-game/tools/verification/ac08-bindings.cjs` | tools/verification | outside tests/verification | 103 | Bindings stage that reads required-cases.json and test names; rewritten without the catalog. | planning-history 61, planning-project 1, tools/other 1, tools/verification 4 |
| `src/godot-game/tools/verification/rebind-gates.cjs` | tools/verification | outside tests/verification | 103 | Rebinds gates to the test-name catalog and hashes; rewritten without them. | docs 1, planning-history 15, tools/other 1, tools/verification 2 |
| `src/godot-game/tools/game-tests/basic.cjs` | tools/game-tests | outside tests/verification | 103 | Hard-codes four repository methods of check.cjs --pr, including ArchitectureRuleTests.Rule34_DeclaredVisibility_Accepted, which goes (row 102); row 103 replaces the method list. | none |
| `src/godot-game/tools/game-tests/catalog.cjs` | tools/game-tests | outside tests/verification | 103 | ruleInputs and sharedRuleInputs name the engine spans, the exemptions, the register and deleted test files as impact inputs of the rule suites. | none |
| `src/godot-game/tools/game-tests/catalog.json` | tools/game-tests | outside tests/verification | 103 | Impact lists of catalog cases name deleted data files and test files. | none |
| `src/godot-game/game/GeneratedCallSiteAdapters.cs` | runtime | outside tests/verification | 101 | Eight [assembly: SuppressMessage] blocks for the generated xUnit and MTP members, justified by pinned origins; they go only if the strict build stays clean without them (master-plan row 101 note, question Q3). | none |
| `src/godot-game/game/GeneratedReportAdapter.cs` | runtime | outside tests/verification | 102 | Runtime file: its comment names ConfigurationTests and its Justification names docs/code/engine-adaptations.json; text only, the suppression and all behavior stay (question Q3). | none |
| `src/godot-game/tools/code-rules/AnalyzerReleases.Unshipped.md` | analyzers | outside tests/verification | 101 | Release notes list the generated-span permission of six analyzers; the entries go with the call removals. | none |
| `src/godot-game/tools/asset-pipeline/evidence.cjs` | tools/asset-pipeline | outside tests/verification | 103 | Lines 766 to 830 read EngineAccessPolicy.cs, ContentNativePermissionTests.cs (the Check_PresenterNative method name), exemptions.json, generated-callsite-adaptations.json and engine-generated-spans.json for the content.native-permissions evidence. | none |
| `src/godot-game/tools/asset-pipeline/cases/runner.cjs` | tools/asset-pipeline | outside tests/verification | 103 | Line 837 names tools/verification/check.cjs and PinEdgeTests.cs, line 1112 names EngineAccessPolicy.cs and ContentNativePermissionTests.cs in a case input list. | none |
| `src/godot-game/tools/asset-pipeline/cases/census.cjs` | tools/asset-pipeline | outside tests/verification | 103 | Line 724 reads tools/verification/required-cases.json for the content census; line 746 names ContentNativePermissionTests, the class that stays (Load tests). | none |
| `src/godot-game/tools/asset-pipeline/cases/export-layout.cjs` | tools/asset-pipeline | outside tests/verification | 101 | Reads generated-layout-adaptations.json, GeneratedLayout.cs, required-cases.json and GeneratedExportLayoutTests.cs as export-layout case inputs (lines 6 to 16). | none |
| `src/godot-game/tools/asset-pipeline/export.cjs` | tools/asset-pipeline | outside tests/verification | 101 | Line 25 lists GeneratedLayout.cs and generated-layout-adaptations.json as export inputs. | none |
| `src/godot-game/tools/asset-pipeline/scenarios.cjs` | tools/asset-pipeline | outside tests/verification | 103 | Line 748 locates tools/verification/required-cases.json in a base revision to find the catalog. | none |
| `src/godot-game/tools/gameplay-checks/required-cases.json` | tools/gameplay-checks | outside tests/verification | 101 | Case core.permissions binds FoundationPermissionTests.EventAccess_ProductionCalls_RequireAuthenticPrecedingGuard and carries callerStages with repositorySha256 pins over ExemptionTests; check.cjs --tier would fail once the test is deleted. | none |
| `src/godot-game/tools/lan-checks/required-cases.json` | tools/lan-checks | outside tests/verification | 101 | Case core.permissions binds FoundationLanPermissionTests.Permissions_AdjacentLanMisuse_IsRejected; the case goes with the test. | none |
| `src/godot-game/tools/lan-checks/selection-impact.cjs` | tools/lan-checks | outside tests/verification | 103 | Lines 3 to 13 hard-code the dropped analyzer, registry, test and project files as the selection-impact sources and select rows by .ExemptionTests. and .SuppressionTests. | none |
| `src/godot-game/tools/verification/check.cjs` | tools/verification | outside tests/verification | 103 | Evidence runner: lines 177 to 178, 327 to 336 and 524 to 530 hard-code ExemptionTests and EngineGeneratedTests method names and the two span registries. | none |
| `src/godot-game/tools/verification/asset-bindings.cjs` | tools/verification | outside tests/verification | 103 | Reads required-cases.json and ac08-bindings.cjs (lines 15, 140); follows the bindings change. | none |
| `src/godot-game/tools/verification/bindings.test.cjs` | tools/verification | outside tests/verification | 103 | Node tests of ac08-bindings, rebind-gates and current-replay (lines 389 to 440); updated or deleted with them. | none |
| `src/godot-game/tools/asset-pipeline/required-cases.json` | tools/asset-pipeline | outside tests/verification | 103 | 423 moduleSha256 pins of asset-pipeline modules; rows 101 and 103 edit evidence.cjs, cases/runner.cjs, cases/export-layout.cjs, export.cjs, check.cjs and cases/text-data.cjs, so the pins are re-derived with asset-bindings.cjs --write or dropped (question Q12). | none |
| `src/godot-game/tools/asset-pipeline/check.cjs` | tools/asset-pipeline | outside tests/verification | 103 | Deferred item of plan 05: fingerprint() reads src/godot-game/foundation one level deep, so it hashes 6 of 78 foundation files; fixed by deleting the C# source fingerprint or making it recursive. | none |
| `src/godot-game/tools/asset-pipeline/cases/text-data.cjs` | tools/asset-pipeline | outside tests/verification | 103 | Deferred item of plan 05: foundationInputs() (line 301) lists only the top level of game/foundation; fixed by deleting the C# source input list or making it recursive. | none |
| `docs/code/provenance/manifest.json` | docs | outside tests/verification | 104 | Provenance manifest names RuleMatrix.cs, SourceFileFormat.cs, TestMethodNameTests.cs, TestSourceIndex.cs and the six analyzers with line spans; entries for deleted files go (question Q11). | none |
| `docs/code/provenance/analyzer-adoption.json` | docs | outside tests/verification | 104 | Lists GeneratedLayout.cs, GeneratedSyntax.cs and the six edited analyzers with adoption records; entries for deleted files go (question Q11). | none |
| `docs/code/provenance/xunit-entrypoint-path-adaptation.json` | docs | outside tests/verification | 104 | Records the xUnit entry-point path adaptation behind GeneratedCallSiteAdapters.cs; goes or is trimmed with it (question Q11). | none |
| `docs/code/README.md` | docs | outside tests/verification | 104 | Code index names ArchitecturePolicy, DocumentationValidator, ExemptionValidator, SourceFileFormat, TypeBoundaryScanner and the span registry as mechanisms. | none |
| `docs/code/review.md` | docs | outside tests/verification | 104 | Review index names ArchitecturePolicy, ArchitectureRuleTests, RandomContractTests, visibility-exemptions.json, register.json and rule-matrix.md. | none |
| `docs/code/review-checklist.md` | docs | outside tests/verification | 104 | Checklist names exemptions.json and register.json. | none |
| `docs/architecture/README.md` | docs | outside tests/verification | 104 | Architecture index names ArchitecturePolicy, EngineAccessPolicy and TypeBoundaryScanner. | none |
| `docs/architecture/boundaries.md` | docs | outside tests/verification | 104 | Names ArchitecturePolicy, TypeBoundaryScanner, visibility-exemptions.json and rule-matrix.md. | none |
| `docs/architecture/decisions/0001-enforcement.md` | docs | outside tests/verification | 104 | Decision record; row 104 amends it with the creator decision and removes links to deleted files. | none |
| `docs/architecture/decisions/0001-development-baseline.md` | docs | outside tests/verification | 104 | Names ThresholdTests, exemptions.json, register.json and rule-matrix.md. | none |
| `docs/architecture/decisions/0002-boundaries.md` | docs | outside tests/verification | 104 | Names ArchitecturePolicy and TypeBoundaryScanner. | none |
| `docs/architecture/decisions/0003-state-and-engine.md` | docs | outside tests/verification | 104 | Links rule-matrix.md. | none |
| `docs/workflow/verification.md` | docs | outside tests/verification | 104 | Names tools/verification required-cases.json, the catalog, the proof protocol and the hash stages (lines 11 to 36). | none |
| `docs/workflow/foundation-checks.md` | docs | outside tests/verification | 104 | Names required-cases.json cases and the catalog (lines 24 to 71). | none |
| `docs/workflow/lan-foundation-checks.md` | docs | outside tests/verification | 104 | Names required-cases.json and the catalog (lines 3 to 44). | none |
| `docs/workflow/platform-proof.md` | docs | outside tests/verification | 104 | Names BuildFixture.cs and ConsumerPolicyTests.cs (lines 7 to 55). | none |
| `docs/workflow/code-review.md` | docs | outside tests/verification | 104 | Names exemptions.json, register.json and rule-matrix.md (lines 10 to 27). | none |
| `src/godot-game/tools/README.md` | tools/other | outside tests/verification | 104 | Tool index names engine-generated-spans.json, current-replay.cjs, ac08-bindings.cjs and rebind-gates.cjs (lines 9 to 23). | none |
| `src/godot-game/build/README.md` | docs | outside tests/verification | 104 | Names exemptions.json and register.json (line 3). | none |
| `src/godot-game/tools/code-rules/docs/README.md` | analyzers | outside tests/verification | 104 | Names register.json (line 7). | none |
| `src/godot-game/multiplayer-abstractions/docs/README.md` | runtime | outside tests/verification | 104 | Runtime-project doc page naming TypeBoundaryScanner (line 5); documentation only. | none |
| `.planning/REQUIREMENTS.md` | planning-project | outside tests/verification | 104 | Phase 1 requirement lines (RULE and TEST rows) describe the register, exemptions and catalog mechanisms. | none |

Rows and tests that go from the large files: `ContentInspectorTests` 35 `Authorize_*` tests and `Observe_Inspection_RecordsActualGeneratedDiagnostics` go, the 8 `Load_*` and `ResourcePath_*` tests stay; `ContentNativePermissionTests` loses `Check_PresenterNative` and its 262 rows, the 19 behavior tests stay (class name kept because `census.cjs` 746 and `data-camp.cjs` 148 name it); `EngineBoundaryTests` loses 3 tests, `Run_CoreState_PreservesEngineIndependence` stays; `ArchitectureRuleTests` loses 4 of 20 tests (the Rule34 visibility ones); `EnforcementTests` 6, `RunnerContractTests` 5, `Phase06InventoryInteractionTests` 3, `ThresholdTests` 2, `PinEdgeTests` 1, `RandomContractTests` 1 (`Symbols_ExactAdapterBoundary_RejectsAdjacentUses`), `Phase07SitePanelTests` 1, `Phase07WorldCueTests` 2, `AppearanceStateTests` 1, `CharacterPresentationTests` 2. The static `Dotnet(...)` and `Projects[]` helpers of `ConfigurationTests` are used by `AnalyzerSourceConsumerTests`, `EnforcementTests`, `EngineRun`, `AnalyzerVerifier` and `ContinuationIndentAnalyzerTests`; they must move into a support file before the file shrinks (row 103). Edits of outside files that keep their interface (documents, provenance, tool scripts) are in the table with their row.

## Files outside tests/verification that read a dropped file

| Reader | Kind | Reads (dropped files) | Lines | Row | Also on a list |
| --- | --- | --- | --- | --- | --- |
| `src/godot-game/tools/code-rules/BodyLengthAnalyzer.cs` | analyzers | GeneratedSyntax.cs | 53 | 101 | edit list |
| `src/godot-game/tools/code-rules/ContinuationIndentAnalyzer.cs` | analyzers | GeneratedSyntax.cs | 80 | 101 | edit list |
| `src/godot-game/tools/code-rules/docs/README.md` | analyzers | register.json | 7 | 103 | edit list |
| `src/godot-game/tools/code-rules/GeneratedSyntax.cs` | analyzers | EngineGeneratedSyntax.cs | 34 | 101 | delete list |
| `src/godot-game/tools/code-rules/LineLengthAnalyzer.cs` | analyzers | GeneratedLayout.cs, GeneratedSyntax.cs | 38,46 | 101 | edit list |
| `src/godot-game/tools/code-rules/MemberOrderAnalyzer.cs` | analyzers | GeneratedSyntax.cs | 63 | 101 | edit list |
| `src/godot-game/tools/code-rules/NamedArgumentAnalyzer.cs` | analyzers | GeneratedSyntax.cs | 51 | 101 | edit list |
| `src/godot-game/tools/code-rules/ThisQualificationAnalyzer.cs` | analyzers | GeneratedSyntax.cs | 47 | 101 | edit list |
| `src/godot-game/KingdomZombies.slnx` | build-config | KingdomZombies.Phase1.Tests.csproj | 6 | 102 | no |
| `docs/architecture/boundaries.md` | docs | ArchitecturePolicy.cs, TypeBoundaryScanner.cs, visibility-exemptions.json, rule-matrix.md | 3,15,17 | 101/102/103 | edit list |
| `docs/architecture/decisions/0001-development-baseline.md` | docs | ThresholdTests.cs, exemptions.json, register.json, rule-matrix.md | 17,13 | 102/103 | edit list |
| `docs/architecture/decisions/0001-enforcement.md` | docs | exemptions.json, register.json, rule-matrix.md | 11,15 | 102/103 | edit list |
| `docs/architecture/decisions/0002-boundaries.md` | docs | ArchitecturePolicy.cs, TypeBoundaryScanner.cs | 11 | 101/102 | edit list |
| `docs/architecture/decisions/0003-state-and-engine.md` | docs | rule-matrix.md | 15 | 103 | edit list |
| `docs/architecture/README.md` | docs | ArchitecturePolicy.cs, EngineAccessPolicy.cs, TypeBoundaryScanner.cs | 7,10 | 101/102 | edit list |
| `docs/code/engine-generated-spans.json` | docs | ContentInspectorTests.cs | 9170 | 101 | delete list |
| `docs/code/exemptions.json` | docs | KingdomZombies.Phase1.Tests.csproj, engine-generated-spans.json, engine-adaptations.json | 299,322,323 | 101/102 | delete list |
| `docs/code/generated-callsite-adaptations.json` | docs | ContentInspectorTests.cs, GeneratedCallSiteAdapters.cs, KingdomZombies.Phase1.Tests.csproj | 1204,8,23,39,54,69,84,692 | 101/102 | delete list |
| `docs/code/generated-layout-adaptations.json` | docs | GeneratedCallSiteAdapters.cs | 92,111,131,150,169,188 | 101 | delete list |
| `docs/code/provenance/analyzer-adoption.json` | docs | generated-layout-adaptations.json, GeneratedLayout.cs, GeneratedSyntax.cs | 36,21,26 | 101 | edit list |
| `docs/code/provenance/manifest.json` | docs | RuleMatrix.cs, SourceFileFormat.cs, TestMethodNameTests.cs, TestSourceIndex.cs, rule-matrix.md | 617,246,1765,1767,1775,1777,1785,659 | 103 | edit list |
| `docs/code/README.md` | docs | ArchitecturePolicy.cs, DocumentationValidator.cs, ExemptionValidator.cs, SourceFileFormat.cs, TypeBoundaryScanner.cs, engine-generated-spans.json, exemptions.json, register.json, rule-matrix.md | 16,17,15,9,13,14 | 101/102/103 | edit list |
| `docs/code/register.json` | docs | ArchitecturePolicy.cs, ArchitectureRuleTests.cs, DocumentationValidator.cs, EnforcementTests.cs, ExemptionTests.cs, ExemptionValidator.cs, RandomContractTests.cs, SourceFileFormat.cs, SuppressionPolicy.cs, SuppressionTests.cs, TestMethodNameTests.cs, TestSourceIndex.cs, TypeBoundaryScanner.cs, engine-generated-spans.json, engine-adaptations.json | 1700,1729,1730,2990,3018,3019,1712,1718 | 101/102/103 | edit list |
| `docs/code/review-checklist.md` | docs | exemptions.json, register.json | 8,7 | 102/103 | edit list |
| `docs/code/review.md` | docs | ArchitecturePolicy.cs, ArchitectureRuleTests.cs, RandomContractTests.cs, visibility-exemptions.json, register.json, rule-matrix.md | 12,17,20,13,15,10,5,19 | 102/103 | edit list |
| `docs/code/rule-matrix.md` | docs | ArchitecturePolicy.cs, ArchitectureRuleTests.cs, DocumentationValidator.cs, EnforcementTests.cs, EngineAccessPolicy.cs, ExemptionTests.cs, ExemptionValidator.cs, RandomContractTests.cs, RegisterValidator.cs, RuleBindingValidator.cs, RuleMatrix.cs, SourceFileFormat.cs, SuppressionPolicy.cs, SuppressionTests.cs, TestMethodNameTests.cs, TestSourceIndex.cs, TypeBoundaryScanner.cs, engine-generated-spans.json, generated-callsite-adaptations.json, generated-layout-adaptations.json, generated-syntax-adaptations.json, engine-adaptations.json, visibility-exemptions.json, exemptions.json, register.json | 51,77,80,81,82,83,91,100 | 101/102/103 | edit list |
| `docs/workflow/cleanup.md` | docs | ContentNativePermissionTests.cs, rebind-gates.cjs | 66,129 | 101/103 | no |
| `docs/workflow/code-review.md` | docs | exemptions.json, register.json, rule-matrix.md | 12,10 | 102/103 | edit list |
| `docs/workflow/platform-proof.md` | docs | BuildFixture.cs, ConsumerPolicyTests.cs | 17,55,7,27 | 101/102 | edit list |
| `docs/workflow/verification.md` | docs | required-cases.json | 21 | 103 | edit list |
| `src/godot-game/build/README.md` | docs | exemptions.json, register.json | 3 | 102/103 | edit list |
| `.planning/debug/phase07-guest-site-panel-close.md` | planning-project | Phase07SitePanelTests.cs | 12,60,64,76,79 | 103 | no |
| `.planning/PROJECT.md` | planning-project | rule-matrix.md | 92 | 103 | no |
| `.planning/ROADMAP.md` | planning-project | EngineGeneratedTests.cs, ExemptionTests.cs, ExemptionValidator.cs, GeneratedSurfaceScanner.cs, RegisterSizeLimitTests.cs, RegisterValidator.cs, engine-generated-spans.json, current-replay.cjs, rule-matrix.md | 766,746 | 101/102/103 | no |
| `.planning/STATE.md` | planning-project | ContentNativePermissionTests.cs, ExemptionTests.cs, current-replay.cjs, ac08-bindings.cjs | 366,257,39,239,249 | 101/102/103 | no |
| `.planning/WINDOWS.md` | planning-project | ConfigurationTests.cs, EnforcementTests.cs, EngineAccessPolicy.cs, EngineGeneratedTests.cs, ExemptionValidator.cs, KingdomZombies.Phase1.Tests.csproj, RegisterValidator.cs, SuppressionTests.cs, generated-callsite-adaptations.json, generated-layout-adaptations.json, generated-syntax-adaptations.json, GeneratedLayout.cs | 29,33,37,226,278,330,40,369 | 101/102/103 | no |
| `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/proof-gate.cjs` | proof-gate | engine-generated-spans.json | 22 | 101 | edit list |
| `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/focus-repinned.cjs` | quick-tools | generated-callsite-adaptations.json, local-mtp-pin.cjs | 10,27,15 | 101 | delete list |
| `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/local-mtp-pin.cjs` | quick-tools | generated-callsite-adaptations.json | 10 | 101 | delete list |
| `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/namespace-move.cjs` | quick-tools | FoundationLinkedSources.cs, engine-generated-spans.json, generated-callsite-adaptations.json, EngineGeneratedSyntax.cs, visibility-exemptions.json, required-cases.json | 949,28,947,29,40,30,47,948 | 101/102/103 | keep (must change) |
| `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/structure.cjs` | quick-tools | KingdomZombies.Phase1.Tests.csproj | 37 | 102 | keep (must change) |
| `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/structure/Residue.cs` | quick-tools | engine-generated-spans.json, generated-callsite-adaptations.json, EngineGeneratedSyntax.cs | 23,24 | 101 | keep (must change) |
| `src/godot-game/game/GeneratedReportAdapter.cs` | runtime | ConfigurationTests.cs, engine-adaptations.json | 3,9 | 102/103 | edit list |
| `src/godot-game/multiplayer-abstractions/docs/README.md` | runtime | TypeBoundaryScanner.cs | 5 | 101 | edit list |
| `src/godot-game/tests/scenarios/phase06-drivers.test.cjs` | tests/scenarios | Phase07WorldCueTests.cs | 526 | 103 | no |
| `src/godot-game/tests/scenarios/phase06-inspection.cjs` | tests/scenarios | AppearanceStateTests.cs | 388 | 102 | no |
| `src/godot-game/tests/verification/AnalyzerInputIdentityTests.cs` | tests/verification | required-cases.json | 26 | 103 | delete list |
| `src/godot-game/tests/verification/Analyzers/ContinuationIndentAnalyzerTests.cs` | tests/verification | ConfigurationTests.cs | 1606 | 103 | keep (must change) |
| `src/godot-game/tests/verification/AnalyzerSourceConsumerTests.cs` | tests/verification | BuildFixture.cs, ConfigurationTests.cs | 55,66,32,35,49,52,64 | 102/103 | keep (must change) |
| `src/godot-game/tests/verification/AppearanceStateTests.cs` | tests/verification | ArchitecturePolicy.cs, visibility-exemptions.json | 177,179,184,188,199,167,171 | 102 | edit list |
| `src/godot-game/tests/verification/ArchitecturePolicy.cs` | tests/verification | visibility-exemptions.json | 21 | 102 | edit list |
| `src/godot-game/tests/verification/ArchitectureRuleTests.cs` | tests/verification | ArchitecturePolicy.cs, BuildFixture.cs, visibility-exemptions.json | 18,37,88,98,105,322,29,79 | 102 | edit list |
| `src/godot-game/tests/verification/AssetPipelinePaths.cs` | tests/verification | GeneratedCallSiteAdapters.cs | 74 | 101 | edit list |
| `src/godot-game/tests/verification/BoundaryFixture.cs` | tests/verification | ArchitecturePolicy.cs, ArchitectureRuleTests.cs, BuildFixture.cs, TypeBoundaryScanner.cs | 175,107,25,136,160,29,71,125 | 101/102 | keep (must change) |
| `src/godot-game/tests/verification/BuildFixture.cs` | tests/verification | FoundationLinkedSources.cs, KingdomZombies.Phase1.Tests.csproj | 48,58 | 102 | edit list |
| `src/godot-game/tests/verification/CharacterPresentationTests.cs` | tests/verification | ArchitecturePolicy.cs, visibility-exemptions.json | 223,225,249,241,247 | 102 | edit list |
| `src/godot-game/tests/verification/ConfigurationTests.cs` | tests/verification | BuildFixture.cs, KingdomZombies.Phase1.Tests.csproj, AdapterTargets.cs, engine-adaptations.json | 217,245,252,265,288,292,437,495 | 101/102 | edit list |
| `src/godot-game/tests/verification/ConsumerPolicyTests.cs` | tests/verification | EngineAccessPolicy.cs, ExemptionValidator.cs | 31,34,38,60,66 | 101/102 | delete list |
| `src/godot-game/tests/verification/ContentInspectorTests.cs` | tests/verification | ArchitecturePolicy.cs, EngineAccessPolicy.cs, visibility-exemptions.json | 155,159,161,894,906,913,85,90 | 101/102 | edit list |
| `src/godot-game/tests/verification/ContentNativePermissionTests.cs` | tests/verification | AssetPipelinePaths.cs, ContentInspectorTests.cs, EngineAccessPolicy.cs | 1560,1956,1146,1189,1276 | 101 | edit list |
| `src/godot-game/tests/verification/CurrentReplayTests.cs` | tests/verification | EngineGeneratedTests.cs | 18,20,35,52,69,79 | 101 | delete list |
| `src/godot-game/tests/verification/docs/README.md` | tests/verification | KingdomZombies.Phase1.Tests.csproj | 5,12 | 102 | keep (must change) |
| `src/godot-game/tests/verification/DocumentationDecisions.cs` | tests/verification | DocumentationValidator.cs | 17 | 103 | keep (must change) |
| `src/godot-game/tests/verification/DocumentationProjects.cs` | tests/verification | RegisterValidator.cs | 16,56,101 | 103 | keep (must change) |
| `src/godot-game/tests/verification/DocumentationProjectTests.cs` | tests/verification | DocumentationValidator.cs | 16,95 | 103 | keep (must change) |
| `src/godot-game/tests/verification/DocumentationTests.cs` | tests/verification | DocumentationValidator.cs, RegisterValidator.cs | 22,38,40,105,106,117,300 | 103 | keep (must change) |
| `src/godot-game/tests/verification/DocumentationValidator.cs` | tests/verification | RuleBindingValidator.cs, RuleMatrix.cs, SourceFileFormat.cs, SuppressionPolicy.cs, SuppressionTests.cs, rule-matrix.md | 125,126,132,127,128,24 | 102/103 | edit list |
| `src/godot-game/tests/verification/EnforcementTests.cs` | tests/verification | BuildFixture.cs, ConfigurationTests.cs, SourceFileFormat.cs | 18,22,26,156,168,177,665,672 | 102/103 | edit list |
| `src/godot-game/tests/verification/EngineBoundaryTests.cs` | tests/verification | BuildFixture.cs, EngineAccessPolicy.cs, TypeBoundaryScanner.cs | 18,28,39,48,55,62,67,70 | 101/102 | edit list |
| `src/godot-game/tests/verification/EngineGeneratedTests.cs` | tests/verification | AssetPipelinePaths.cs, BuildFixture.cs, ConfigurationTests.cs, ContentInspectorTests.cs, ExemptionValidator.cs, GeneratedCallSiteAdapters.cs, RegisterValidator.cs, ReplayFixtureSettings.cs, engine-generated-spans.json, generated-callsite-adaptations.json, EngineGeneratedSyntax.cs, GeneratedSyntax.cs, exemptions.json, register.json, required-cases.json | 286,377,383,749,825,941,45,62 | 101/102/103 | delete list |
| `src/godot-game/tests/verification/EngineOperationTests.cs` | tests/verification | EngineAccessPolicy.cs | 22,32,37,40,56 | 101 | delete list |
| `src/godot-game/tests/verification/EngineRun.cs` | tests/verification | ConfigurationTests.cs | 24 | 103 | keep (must change) |
| `src/godot-game/tests/verification/ExemptionTests.cs` | tests/verification | BuildFixture.cs, ConfigurationTests.cs, EngineGeneratedTests.cs, ExemptionValidator.cs, FoundationPermissionTests.cs, GeneratedCallSiteAdapters.cs, GeneratedSurfaceScanner.cs, GodotCallSiteAdapterTests.cs, RegisterValidator.cs, SourceFileFormat.cs, generated-callsite-adaptations.json, exemptions.json, register.json, required-cases.json | 44,48,56,64,345,346,32,143 | 101/102/103 | delete list |
| `src/godot-game/tests/verification/ExemptionValidator.cs` | tests/verification | EngineGeneratedTests.cs, FoundationLinkedSources.cs, KingdomZombies.Phase1.Tests.csproj, RegisterValidator.cs, SourceFileFormat.cs, generated-callsite-adaptations.json, generated-layout-adaptations.json, engine-adaptations.json, exemptions.json, register.json | 242,244,248,249,531,113,114,150 | 101/102/103 | delete list |
| `src/godot-game/tests/verification/FoundationLanPermissionTests.cs` | tests/verification | ArchitecturePolicy.cs, EngineAccessPolicy.cs | 214,219,223,228,22,31,35,57 | 101/102 | delete list |
| `src/godot-game/tests/verification/FoundationPermissionTests.cs` | tests/verification | ArchitecturePolicy.cs, EngineAccessPolicy.cs, EngineGeneratedTests.cs, GodotCallSiteAdapterTests.cs | 121,124,126,131,135,58,60,78 | 101/102 | delete list |
| `src/godot-game/tests/verification/GeneratedCallSiteAdapterTests.cs` | tests/verification | BuildFixture.cs, EngineGeneratedTests.cs, AdapterTargets.cs, generated-callsite-adaptations.json | 64,97,21,28,42,19 | 101/102 | delete list |
| `src/godot-game/tests/verification/GeneratedExportLayoutTests.cs` | tests/verification | ConfigurationTests.cs, generated-layout-adaptations.json, GeneratedLayout.cs | 157,158,159,190,249,129 | 101/103 | delete list |
| `src/godot-game/tests/verification/GeneratedLayoutAdapterTests.cs` | tests/verification | ConfigurationTests.cs, AdapterTargets.cs, generated-layout-adaptations.json | 59,60,61,157,161,168,46,182 | 101/103 | delete list |
| `src/godot-game/tests/verification/GeneratedSurfaceScanner.cs` | tests/verification | GeneratedCallSiteAdapters.cs, KingdomZombies.Phase1.Tests.csproj, RegisterValidator.cs, AdapterTargets.cs, generated-callsite-adaptations.json | 58,43,51,59 | 101/102/103 | delete list |
| `src/godot-game/tests/verification/GeneratedSyntaxAdapterTests.cs` | tests/verification | ConfigurationTests.cs, generated-syntax-adaptations.json, GeneratedSyntax.cs | 38,67,104,110,135,119 | 101/103 | delete list |
| `src/godot-game/tests/verification/GodotCallSiteAdapterTests.cs` | tests/verification | ConfigurationTests.cs, EngineGeneratedTests.cs, generated-callsite-adaptations.json | 51,58,63,108,127,30,74,27 | 101/103 | delete list |
| `src/godot-game/tests/verification/GraphFixture.cs` | tests/verification | BuildFixture.cs, KingdomZombies.Phase1.Tests.csproj | 15,161 | 102 | keep (must change) |
| `src/godot-game/tests/verification/GraphTests.cs` | tests/verification | ArchitecturePolicy.cs, BuildFixture.cs, TypeBoundaryScanner.cs | 233,609,615,619,38,62,195,225 | 101/102 | keep (must change) |
| `src/godot-game/tests/verification/NamespaceRuleTests.cs` | tests/verification | BuildFixture.cs | 17,22,34,39,48 | 102 | keep (must change) |
| `src/godot-game/tests/verification/Phase07ReviewTests.cs` | tests/verification | Phase07WorldCueTests.cs | 154 | 103 | keep (must change) |
| `src/godot-game/tests/verification/PinEdgeTests.cs` | tests/verification | RegisterValidator.cs, RunnerProcessFixture.cs, required-cases.json | 37,35,75,77,88,96,109,36 | 103 | edit list |
| `src/godot-game/tests/verification/ProjectEvaluator.cs` | tests/verification | KingdomZombies.Phase1.Tests.csproj | 70 | 102 | keep (must change) |
| `src/godot-game/tests/verification/RandomContractTests.cs` | tests/verification | ArchitecturePolicy.cs, BuildFixture.cs, ControlledInputPolicy.cs | 293,300,301,313,319,322,170,181 | 102/103 | edit list |
| `src/godot-game/tests/verification/RegisterSizeLimitTests.cs` | tests/verification | RegisterValidator.cs, engine-generated-spans.json, generated-callsite-adaptations.json, engine-adaptations.json, exemptions.json, register.json | 10,20,21,22,31,38,34,35 | 101/102/103 | delete list |
| `src/godot-game/tests/verification/RegisterTests.cs` | tests/verification | RegisterValidator.cs, exemptions.json, register.json | 19,26,78,147,221,249,591 | 102/103 | delete list |
| `src/godot-game/tests/verification/RegisterValidator.cs` | tests/verification | ArchitecturePolicy.cs, ArchitectureRuleTests.cs, DocumentationValidator.cs, EnforcementTests.cs, ExemptionTests.cs, ExemptionValidator.cs, GeneratedSurfaceScanner.cs, RandomContractTests.cs, SourceFileFormat.cs, SuppressionPolicy.cs, SuppressionTests.cs, TestMethodNameTests.cs, TestSourceIndex.cs, TypeBoundaryScanner.cs, engine-generated-spans.json, register.json, rule-matrix.md, required-cases.json | 109,118,121,122,123,124,177,379 | 101/102/103 | edit list |
| `src/godot-game/tests/verification/ReplayFixtureSettingsTests.cs` | tests/verification | ReplayFixtureSettings.cs | 18,28,29,38,47,59 | 101 | delete list |
| `src/godot-game/tests/verification/RestoreMutationProof.cs` | tests/verification | BuildFixture.cs | 17 | 102 | keep (must change) |
| `src/godot-game/tests/verification/RuleBindingTests.cs` | tests/verification | RegisterValidator.cs, RuleBindingValidator.cs, RuleMatrix.cs, exemptions.json, register.json, rule-matrix.md, required-cases.json | 18,19,153,158,21,66,73,103 | 102/103 | delete list |
| `src/godot-game/tests/verification/RuleBindingValidator.cs` | tests/verification | RuleDefinitions.cs, TestSourceIndex.cs | 59,171 | 103 | delete list |
| `src/godot-game/tests/verification/RuleDefinitions.cs` | tests/verification | ArchitecturePolicy.cs, DocumentationValidator.cs, ExemptionValidator.cs, SourceFileFormat.cs, SuppressionPolicy.cs, TestSourceIndex.cs, TypeBoundaryScanner.cs | 32,33,52,46,28,29,30,49 | 101/102/103 | delete list |
| `src/godot-game/tests/verification/RuleMatrix.cs` | tests/verification | RegisterValidator.cs, engine-generated-spans.json, generated-callsite-adaptations.json, generated-layout-adaptations.json, generated-syntax-adaptations.json, engine-adaptations.json, visibility-exemptions.json | 57,54,53,69 | 101/102/103 | delete list |
| `src/godot-game/tests/verification/RunnerContractTests.cs` | tests/verification | RegisterValidator.cs, RunnerProcessFixture.cs, required-cases.json | 658,676,18,20,30,40,46,146 | 103 | edit list |
| `src/godot-game/tests/verification/SourceFileFormat.cs` | tests/verification | RegisterValidator.cs, exemptions.json | 52 | 102/103 | edit list |
| `src/godot-game/tests/verification/SuppressionPolicy.cs` | tests/verification | ExemptionValidator.cs, SourceFileFormat.cs | 15,16 | 102/103 | edit list |
| `src/godot-game/tests/verification/SuppressionTests.cs` | tests/verification | ExemptionValidator.cs, FoundationLinkedSources.cs, KingdomZombies.Phase1.Tests.csproj, SuppressionPolicy.cs | 26,36,40,58,59,63,98,100 | 102 | delete list |
| `src/godot-game/tests/verification/TestMethodNameTests.cs` | tests/verification | BuildFixture.cs, RegisterValidator.cs, TestSourceIndex.cs, required-cases.json | 20,27,69,17,39,42,43,47 | 102/103 | delete list |
| `src/godot-game/tests/verification/ThresholdTests.cs` | tests/verification | RegisterValidator.cs, SourceFileFormat.cs, exemptions.json, register.json | 23,24,25,26,43,119,81,84 | 102/103 | edit list |
| `src/godot-game/tests/verification/TypeBoundaryScanner.cs` | tests/verification | EngineAccessPolicy.cs | 15,22 | 101 | edit list |
| `src/godot-game/tests/verification/Verification/AnalyzerVerifier.cs` | tests/verification | ConfigurationTests.cs | 23 | 103 | keep (must change) |
| `src/godot-game/tools/asset-pipeline/cases/animation.cjs` | tools/asset-pipeline | CharacterPresentationTests.cs | 5,153 | 102 | no |
| `src/godot-game/tools/asset-pipeline/cases/census.cjs` | tools/asset-pipeline | ContentNativePermissionTests.cs, required-cases.json | 746,724 | 101/103 | edit list |
| `src/godot-game/tools/asset-pipeline/cases/corpses.cjs` | tools/asset-pipeline | AppearanceStateTests.cs, ArchitecturePolicy.cs, visibility-exemptions.json | 5,57 | 102 | no |
| `src/godot-game/tools/asset-pipeline/cases/data-camp.cjs` | tools/asset-pipeline | ContentNativePermissionTests.cs | 148 | 101 | no |
| `src/godot-game/tools/asset-pipeline/cases/export-layout.cjs` | tools/asset-pipeline | GeneratedExportLayoutTests.cs, generated-layout-adaptations.json, GeneratedLayout.cs, required-cases.json | 16,6,13 | 101/103 | edit list |
| `src/godot-game/tools/asset-pipeline/cases/export-profile.cjs` | tools/asset-pipeline | KingdomZombies.Phase1.Tests.csproj | 24 | 102 | no |
| `src/godot-game/tools/asset-pipeline/cases/hub.cjs` | tools/asset-pipeline | ContentInspectorTests.cs | 23,27,33,514 | 101 | no |
| `src/godot-game/tools/asset-pipeline/cases/runner.cjs` | tools/asset-pipeline | ContentNativePermissionTests.cs, EngineAccessPolicy.cs, PinEdgeTests.cs | 1112,837 | 101/103 | edit list |
| `src/godot-game/tools/asset-pipeline/evidence.cjs` | tools/asset-pipeline | ContentNativePermissionTests.cs, EngineAccessPolicy.cs, engine-generated-spans.json, generated-callsite-adaptations.json, exemptions.json | 786,806,766,828,827,826 | 101/102 | edit list |
| `src/godot-game/tools/asset-pipeline/export.cjs` | tools/asset-pipeline | generated-layout-adaptations.json, GeneratedLayout.cs | 25 | 101 | edit list |
| `src/godot-game/tools/asset-pipeline/scenarios.cjs` | tools/asset-pipeline | required-cases.json | 18,147,748,749 | 103 | edit list |
| `src/godot-game/tools/game-tests/basic.cjs` | tools/game-tests | ArchitectureRuleTests.cs | 18 | 102 | edit list |
| `src/godot-game/tools/game-tests/catalog.cjs` | tools/game-tests | ArchitectureRuleTests.cs, DocumentationValidator.cs, EngineGeneratedTests.cs, ExemptionTests.cs, ExemptionValidator.cs, KingdomZombies.Phase1.Tests.csproj, RegisterTests.cs, RegisterValidator.cs, RunnerContractTests.cs, RunnerProcessFixture.cs, engine-generated-spans.json, generated-callsite-adaptations.json, exemptions.json, register.json, required-cases.json | 67,77,70,76,82,71,69,75 | 101/102/103 | edit list |
| `src/godot-game/tools/game-tests/catalog.test.cjs` | tools/game-tests | required-cases.json | 124,265,333,378,397 | 103 | no |
| `src/godot-game/tools/gameplay-checks/check.cjs` | tools/gameplay-checks | KingdomZombies.Phase1.Tests.csproj | 55 | 102 | no |
| `src/godot-game/tools/gameplay-checks/required-cases.json` | tools/gameplay-checks | ExemptionTests.cs, FoundationPermissionTests.cs | 42,39 | 101/102 | edit list |
| `src/godot-game/tools/lan-checks/catalog.cjs` | tools/lan-checks | required-cases.json | 20,21,44 | 103 | no |
| `src/godot-game/tools/lan-checks/inherited.cjs` | tools/lan-checks | required-cases.json | 6,13 | 103 | no |
| `src/godot-game/tools/lan-checks/inherited.test.cjs` | tools/lan-checks | required-cases.json | 18,21,64 | 103 | no |
| `src/godot-game/tools/lan-checks/required-cases.json` | tools/lan-checks | FoundationLanPermissionTests.cs | 112 | 101 | edit list |
| `src/godot-game/tools/lan-checks/revisions.test.cjs` | tools/lan-checks | required-cases.json | 29,31,48,51,52,65 | 103 | no |
| `src/godot-game/tools/lan-checks/selection-impact.cjs` | tools/lan-checks | BuildFixture.cs, ExemptionTests.cs, ExemptionValidator.cs, KingdomZombies.Phase1.Tests.csproj, SuppressionTests.cs, engine-generated-spans.json, generated-callsite-adaptations.json, EngineGeneratedSyntax.cs, visibility-exemptions.json, exemptions.json, register.json | 6,13,5,4,3 | 101/102/103 | edit list |
| `src/godot-game/tools/lan-checks/selection.test.cjs` | tools/lan-checks | required-cases.json | 14,40,41 | 103 | no |
| `src/godot-game/tools/README.md` | tools/other | engine-generated-spans.json, current-replay.cjs, ac08-bindings.cjs, rebind-gates.cjs | 22,21,23 | 101/103 | edit list |
| `src/godot-game/tools/repository-layout.test.cjs` | tools/other | KingdomZombies.Phase1.Tests.csproj | 10 | 102 | no |
| `src/godot-game/tools/verification/ac08-bindings.cjs` | tools/verification | ExemptionTests.cs, KingdomZombies.Phase1.Tests.csproj, SourceFileFormat.cs, required-cases.json | 3,31,18,19,13,14 | 102/103 | edit list |
| `src/godot-game/tools/verification/asset-bindings.cjs` | tools/verification | required-cases.json, ac08-bindings.cjs | 15,140 | 103 | edit list |
| `src/godot-game/tools/verification/bindings.test.cjs` | tools/verification | engine-generated-spans.json, current-replay.cjs, ac08-bindings.cjs, rebind-gates.cjs | 389,15,424,425,440,441,12,14 | 101/103 | edit list |
| `src/godot-game/tools/verification/check.cjs` | tools/verification | EngineGeneratedTests.cs, ExemptionTests.cs, FoundationPermissionTests.cs, GodotCallSiteAdapterTests.cs, engine-generated-spans.json, generated-callsite-adaptations.json, required-cases.json | 524,177,178,327,328,329,330,332 | 101/102/103 | edit list |
| `src/godot-game/tools/verification/current-replay.cjs` | tools/verification | EngineGeneratedTests.cs, engine-generated-spans.json | 9,28,2,18 | 101 | delete list |
| `src/godot-game/tools/verification/projects.json` | tools/verification | KingdomZombies.Phase1.Tests.csproj | 8 | 102 | no |
| `src/godot-game/tools/verification/rebind-gates.cjs` | tools/verification | required-cases.json, ac08-bindings.cjs | 21,22,23,215,365,393 | 103 | edit list |
| `src/godot-game/tools/verification/required-cases.json` | tools/verification | AnalyzerInputIdentityTests.cs, AppearanceStateTests.cs, ArchitecturePolicy.cs, ArchitectureRuleTests.cs, AssetPipelinePaths.cs, BuildFixture.cs, CharacterPresentationTests.cs, ConfigurationTests.cs, ConsumerPolicyTests.cs, ContentInspectorTests.cs, ContentNativePermissionTests.cs, ControlledInputPolicy.cs, CurrentReplayTests.cs, DocumentationValidator.cs, EnforcementTests.cs, EngineAccessPolicy.cs, EngineBoundaryTests.cs, EngineGeneratedTests.cs, EngineOperationTests.cs, ExemptionTests.cs, ExemptionValidator.cs, FoundationLanPermissionTests.cs, FoundationLinkedSources.cs, FoundationPermissionTests.cs, GeneratedCallSiteAdapters.cs, GeneratedCallSiteAdapterTests.cs, GeneratedExportLayoutTests.cs, GeneratedLayoutAdapterTests.cs, GeneratedSurfaceScanner.cs, GeneratedSyntaxAdapterTests.cs, GodotCallSiteAdapterTests.cs, KingdomZombies.Phase1.Tests.csproj, Phase06InventoryInteractionTests.cs, Phase07SitePanelTests.cs, Phase07WorldCueTests.cs, PinEdgeTests.cs, RandomContractTests.cs, RegisterSizeLimitTests.cs, RegisterTests.cs, RegisterValidator.cs, RuleBindingTests.cs, RuleBindingValidator.cs, RuleDefinitions.cs, RuleMatrix.cs, RunnerContractTests.cs, RunnerProcessFixture.cs, SourceFileFormat.cs, SuppressionPolicy.cs, SuppressionTests.cs, TestMethodNameTests.cs, TestSourceIndex.cs, ThresholdTests.cs, TypeBoundaryScanner.cs, AdapterTargets.cs, engine-generated-spans.json, generated-callsite-adaptations.json, generated-layout-adaptations.json, generated-syntax-adaptations.json, engine-adaptations.json, current-replay.cjs, EngineGeneratedSyntax.cs, GeneratedLayout.cs, GeneratedSyntax.cs, visibility-exemptions.json, exemptions.json, register.json, rule-matrix.md, ac08-bindings.cjs, rebind-gates.cjs | 4538,7470,13937,4650,7490,4658,7491,1448 | 101/102/103 | edit list |

Historical documents under `.planning/phases` and `.planning/research` that mention a dropped file: 1670 hits; they are history and stay unedited.

The table lists every file outside the historical folders that names a dropped file, after filtering names that only share a basename with another file. A reader that is itself on the edit list changes in the same plan as the file it reads. The 1670 hits under `.planning/phases` and `.planning/research` are history and stay unedited (stated under the table).

Chains the table hides:

- Asset-pipeline binding chain: `tools/asset-pipeline/evidence.cjs` (lines 766 to 830) reads `EngineAccessPolicy.cs`, the `Check_PresenterNative` rows of `ContentNativePermissionTests`, `exemptions.json`, `generated-callsite-adaptations.json` and `engine-generated-spans.json` (function `guardedHostTuples`); `cases/runner.cjs` 837 and 1112 (`nativeHostExtentControls`) write fixtures in the same format; `cases/census.cjs` 724 and 746, `cases/export-layout.cjs`, `export.cjs` 25 and `scenarios.cjs` 748 read the dropped generated-layout data or `required-cases.json`; `tools/asset-pipeline/required-cases.json` pins 423 module hashes, so every edit of these modules changes a pin (re-derive with `asset-bindings.cjs --write` or drop the pins, question Q12). The two deferred items of plan 05 (`text-data.cjs foundationInputs()` and `check.cjs fingerprint()` read `game/foundation` one level deep) and the stale `evidence.cjs guardedHostTuples` format of plan 01 belong to the same chain and are listed for row 103; dropping the C# source input lists removes them.
- `proof-gate.cjs`: the surface check (`--surfaces`, 32 surfaces) reads `engine-generated-spans.json`; the drift list names the `phase1-baseline-mtp` pin; `planId` now accepts one to three digits (this row's patch). Row 101 removes the surface check and the drift entry.
- Catalog: `tools/game-tests/catalog.cjs` (`ruleInputs`, `register` and `engine` entries), `catalog.json`, `basic.cjs` (four methods), `lan-checks/selection-impact.cjs` (hard-codes dropped sources), `verification/check.cjs` (lines 177 to 178, 327 to 336, 524 to 530 name `ExemptionTests` and `EngineGeneratedTests` methods), `ac08-bindings.cjs`, `rebind-gates.cjs`, `asset-bindings.cjs`, `bindings.test.cjs`.
- Analyzers: `BodyLength`, `ContinuationIndent`, `LineLength`, `MemberOrder`, `NamedArgument` and `ThisQualification` call `GeneratedSyntax.IsPermitted` (and `LineLength` also `GeneratedLayout.IsPermitted`), which route to `EngineGeneratedSyntax.cs` (1368 lines). Row 101 edits six analyzer sources that the amendment otherwise keeps; `AnalyzerReleases.Unshipped.md` follows.
- Runtime: `game/GeneratedCallSiteAdapters.cs` and `game/GeneratedReportAdapter.cs` carry `[assembly: SuppressMessage]` blocks with justifications that name tests and `engine-adaptations.json` (question Q3).
- CI: `.github/workflows/basic-checks.yml` runs `check.cjs --pr` on every pull request and names no dropped file; it stays and relies on row 103 keeping `--pr` meaningful.

## Behavior tests that must be kept and moved

| Test | Reaches game code only through | Row | Keep and move to | Why |
| --- | --- | --- | --- | --- |
| 19 tests: Load_ActualCommon_AuthenticatesCanonicalTwoMiBDocument, Load_CommonSize_RequiresExactAuthenticatedPath, Repair_ActualDefensePrice_IsIndependentOfDamage, Load_CurrentTypedModel_*, ResourcePath_CurrentCanonical_*, Load_KnownHeader_*, Load_CurrentIcon_*, Load_CurrentMedia_*, Load_CurrentAtlas_*, Load_CurrentQueries_*, Load_CurrentDependency_*, Load_CurrentModel_*, Load_ContextualRegion_*, Load_ContextualRegions_*, Load_FontSemantics_*, Load_ActualFonts_*, Load_FontSource_*, Load_NativeLayout_*, Load_SelectedDomain_* | `src/godot-game/tests/verification/ContentNativePermissionTests.cs` | 101 | stay in ContentNativePermissionTests.cs (class name kept so census.cjs line 746 and data-camp.cjs line 148 keep working); only Check_PresenterNative_RequiresExactGuardedMember, its 262 rows and the EngineAccessPolicy/ConsumerCompilation usings go | They load ContentPack and the layouts from the compiled game assembly and assert content behavior; they share the file and its helpers with the presenter rows that are dropped. |
| 8 tests: Load_PartialPack_PreservesBowAndCensus, Load_ReorderedShards_*, Load_BadExpectations_*, Load_MalformedIndex_*, ResourcePath_Aliases_Reject, Load_MissingMediaAndRecheck_*, Load_DuplicateNames_*, Load_InvalidIndependentOutput_* | `src/godot-game/tests/verification/ContentInspectorTests.cs` | 101 | stay in ContentInspectorTests.cs; the 35 Authorize_* tests and Observe_Inspection_RecordsActualGeneratedDiagnostics go | They start the portable pack loader (ContentPack) and assert diagnostics and census behavior; the Authorize_* tests around them mirror the engine-access key list. |
| Run_CoreState_PreservesEngineIndependence | `src/godot-game/tests/verification/EngineBoundaryTests.cs` | 101 | stays in EngineBoundaryTests.cs (or moves next to GraphTests) | Runs Core state and snapshot code and the metadata boundary check that core never loads GodotSharp; the amendment keeps core without a Godot reference. |
| every behavior test of the project: Phase06*, Phase07*, FoundationLan*Tests (and their doubles), Snapshot*, Restore*, StateInput, RandomContract (behavior part), Character*, *PresentationTests, *LayoutTests, WorldInspector, HubResourceRetention (Keep_* tests), Content* load tests, EngineCase and EngineEvidence | `src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj` | 102 | stay where they are; row 102 replaces the 162 Compile Include lines by globs and Compile Remove for engine-touching files | They compile core, game and multiplayer-abstractions types only because the project file lists each source by path; no glob may pull an engine-touching file in (the strict build shows it at once). |
| Build_GenuineGodotAndHandwrittenCompanion_AcceptsExactOutput and Build_HandwrittenGodotBody_RetainsExactDiagnostic (2 tests, VerifyGameCompanion) | `src/godot-game/tests/verification/ExemptionTests.cs` | 101 | a new, smaller analyzer test beside Analyzers/NamedArgumentAnalyzerTests.cs that builds a Godot partial class with hand-written code and still sees SCR0001 (row 101, no exact generator hashes); not kept inside ExemptionTests | They are the only tests that prove an analyzer still reports hand-written code next to genuine generator output; the other 22 tests of the file mirror the exemption registry. Master-plan row 101 asks for this proof (one deliberate violation, reverted). |

The behavior tests reach game code through the `Compile Include` list of `KingdomZombies.Phase1.Tests.csproj` (162 lines). Row 102 replaces the list by globs. Rule for the globs: no glob may pull an engine-touching file in (a file that references Godot types belongs to the dropped engine-access policy and its tests; the behavior tests include only core, multiplayer-abstractions and the pure game folders). `AssetPipelinePaths.cs` line 74 lists `GeneratedCallSiteAdapters.cs` and `GeneratedReportAdapter.cs` by name in an exclusion list; row 101 must update it if either file goes.

## Keep list

| Kind | Why it stays | Files |
| --- | --- | --- |
| analyzer | 2 tests build files against IDE0130 and the PascalCase naming rule; the amendment keeps IDE0130 and the naming rules. | 1: `NamespaceRuleTests.cs` |
| analyzer | 2 tests run all twelve analyzers over the analyzer sources and keep SCR0006 reported; analyzer self-check, no list. | 1: `AnalyzerSourceConsumerTests.cs` |
| analyzer | Analyzer test harness inherited by every Analyzers/** test. | 1: `Verification/InheritedAnalyzerVerifier.cs` |
| analyzer | Feeds source text to one of the SCR0001 to SCR0012 analyzers and asserts diagnostics (AnalyzerVerifier / InheritedAnalyzerVerifier); the amendment keeps the analyzers and their tests. | 12: `Analyzers/BodyCommentAnalyzerTests.cs`, `Analyzers/BodyLengthAnalyzerTests.cs`, `Analyzers/ContinuationIndentAnalyzerTests.cs`, `Analyzers/LineLengthAnalyzerTests.cs`, `Analyzers/LocalNewDeclarationAnalyzerTests.cs`, `Analyzers/MemberOrderAnalyzerTests.cs`, `Analyzers/NamedArgumentAnalyzerTests.cs`, `Analyzers/NullForgivingAnalyzerTests.cs`, `Analyzers/PrimaryConstructorAnalyzerTests.cs`, `Analyzers/RegionDirectiveAnalyzerTests.cs`, `Analyzers/ThisQualificationAnalyzerTests.cs`, `Analyzers/UsingOrderAnalyzerTests.cs` |
| analyzer | Roslyn analyzer test harness used by the analyzer tests. | 1: `Verification/AnalyzerVerifier.cs` |
| analyzer | Selects the .NET CLI directory for fixture builds; shared support of BuildFixture and GraphFixture. | 1: `DotnetLaunch.cs` |
| behavior | 15 tests start bow, ammunition and timing code and assert behavior; behavior. | 1: `CharacterBowTests.cs` |
| behavior | 19 tests run the snapshot codec against detached states; behavior. | 1: `SnapshotTests.cs` |
| behavior | 3 tests check LAN evidence and child-process failure handling through the runner fixture; behavior of the proof runner, not a list. | 1: `FoundationLanRunnerTests.cs` |
| behavior | 3 tests check foundation evidence and child failure handling through the runner fixture; proof-runner behavior. | 1: `FoundationRunnerTests.cs` |
| behavior | 3 tests start the theme layout presenter; behavior. | 1: `ThemeLayoutTests.cs` |
| behavior | 3 tests start two native engine lifetimes and require every surface assertion; behavior of the proof scene. | 1: `EngineEvidenceTests.cs` |
| behavior | 4 Tier=1 tests: Keep_OpenHubSession_RetainsWrapperUntilLastClose and Keep_NoHubSession_RetainsNothing assert HubResources behavior; Load_EveryHubLoadSite_IsRetainedForTheSession (counts 25 ResourceLoader sites) and Session_InspectionRoot_OpensBeforeLoadsAndClosesOnExit scan runtime source but guard the documented engine-defect workaround of the inspection hub (question Q5, recommended: keep all four). | 1: `HubResourceRetentionTests.cs` |
| behavior | 4 tests start the compiled building presenter and assert tier, capacity and rejection; behavior. | 1: `BuildingPresentationTests.cs` |
| behavior | 4 tests start the session presenter; behavior. | 1: `SessionLayoutTests.cs` |
| behavior | 5 Tier=1 tests of the RuntimeSources helper with temporary fixture trees; the helper stays. | 1: `RuntimeSourcesTests.cs` |
| behavior | 5 tests advance the example state with controlled inputs; behavior. | 1: `StateInputTests.cs` |
| behavior | 5 tests start the inventory presenter contracts; behavior. | 1: `InventoryLayoutTests.cs` |
| behavior | 5 tests start the native character fit presenter and assert item fitting; behavior. | 1: `CharacterFitTests.cs` |
| behavior | 7 tests start the compiled audio presenter and assert ownership, epochs and bindings; behavior. | 1: `AudioPresentationTests.cs` |
| behavior | 7 tests start the compiled camp layout presenter and assert stash, sale and warning behavior; behavior. | 1: `CampLayoutTests.cs` |
| behavior | 8 tests restore snapshot roots and assert atomic publication; behavior. | 1: `RestoreAtomicityTests.cs` |
| behavior | 8 tests start the world inspector and assert reader bounds and selection behavior; the inspection hub stays. | 1: `WorldInspectorTests.cs` |
| behavior | 9 tests run the native proof scene in a real engine process and assert surface evidence; engine behavior, not a list. | 1: `EngineCaseTests.cs` |
| behavior | Barrier-based writer and reader coordination for RestoreAtomicityTests. | 1: `RestoreConcurrencyProof.cs` |
| behavior | Checks compiled state and DTO members for the snapshot tests (reflection on compiled types, no list of source lines). | 1: `SnapshotShapePolicy.cs` |
| behavior | Connection double for FoundationLanAuthorityTests. | 1: `FoundationTestConnection.cs` |
| behavior | Connection test double for the LAN behavior tests. | 1: `FoundationConnectionReplacement.cs` |
| behavior | Controlled clock for the LAN tests. | 1: `FoundationScenarioClock.cs` |
| behavior | Controlled random draw double used by RandomContractTests and StateInputTests. | 1: `ControlledRandom.cs` |
| behavior | Controlled test clock used by RandomContractTests and StateInputTests. | 1: `ControlledElapsed.cs` |
| behavior | Discovery test double for the LAN service tests. | 1: `FoundationDiscoveryReplacement.cs` |
| behavior | Evidence rules for the native proof runs of EngineCaseTests and EngineEvidenceTests. | 1: `EngineEvidencePolicy.cs` |
| behavior | Exact proof inputs for the snapshot tests. | 1: `SnapshotProofData.cs` |
| behavior | Finds runtime files by type name in any folder; it is the helper that removes path pins, used by behavior and kept tests (question Q5 if the source-scanning tests go). | 1: `RuntimeSources.cs` |
| behavior | Foundation session lifecycle behavior (closed authority, held keys); behavior. | 1: `FoundationLifecycleTests.cs` |
| behavior | Harness connection used by the LAN protocol, admission and ordering tests. | 1: `FoundationHarnessConnection.cs` |
| behavior | Helper class of FoundationLanRunnerTests that checks the capture publication boundary; behavior. | 1: `FoundationCapturePublicationTests.cs` |
| behavior | Identity test double for the LAN service tests. | 1: `FoundationIdentityReplacement.cs` |
| behavior | Isolated workspace and temp path rules for all tests; infrastructure. | 1: `WorkspacePaths.cs` |
| behavior | LAN foundation behavior test: drives the coordinator, protocol, admission or input code through test connection doubles and asserts behavior; kept by the amendment. | 7: `FoundationLanAdmissionTests.cs`, `FoundationLanAuthorityTests.cs`, `FoundationLanInputTests.cs`, `FoundationLanLifecycleTests.cs`, `FoundationLanOrderingTests.cs`, `FoundationLanProtocolTests.cs`, `FoundationLanServicesTests.cs` |
| behavior | Locked package versions of the test project; not a list of the dropped items. | 1: `packages.lock.json` |
| behavior | Movement command behavior through the production input helper; behavior. | 1: `FoundationMovementTests.cs` |
| behavior | Mutates the snapshot store in an isolated compiled copy for RestoreAtomicityTests. | 1: `RestoreMutationProof.cs` |
| behavior | Owns one native process for EngineCaseTests and EngineEvidenceTests, which stay. | 1: `EngineRun.cs` |
| behavior | Phase 6 game-behavior tests: they start core and game types (inventory, combat, snapshot, population) and assert what the game does; the amendment keeps every behavior test. | 19: `Phase06AccessTests.cs`, `Phase06AppearanceTests.cs`, `Phase06BowTests.cs`, `Phase06DeathTests.cs`, `Phase06ExternalInteractionTests.cs`, `Phase06FixtureTests.cs`, `Phase06InventoryTests.cs`, `Phase06LoadTests.cs`, `Phase06MeleeTests.cs`, `Phase06MovementTests.cs`, `Phase06NestingTests.cs`, `Phase06PopulationTests.cs`, `Phase06PublicationTests.cs`, `Phase06RecoveryTests.cs`, `Phase06SnapshotTests.cs`, `Phase06StashTests.cs`, `Phase06SuccessionTests.cs`, `Phase06UiStateTests.cs`, `Phase06WorldTests.cs` |
| behavior | Phase 7 camp-economy behavior tests: they start run, camp, wire and snapshot code and assert what the game does; the amendment keeps every behavior test. | 39: `Phase07AttachmentTests.cs`, `Phase07CampAudioTests.cs`, `Phase07CampCopyTests.cs`, `Phase07CampDefinitionsTests.cs`, `Phase07CampFixtureTests.cs`, `Phase07CampInteractionTests.cs`, `Phase07CampSeamTests.cs`, `Phase07CampTabTests.cs`, `Phase07CampWireTests.cs`, `Phase07ClearingTests.cs`, `Phase07ClockTests.cs`, `Phase07CoherenceTests.cs`, `Phase07ConvergenceTests.cs`, `Phase07EquipmentTests.cs`, `Phase07GatherTests.cs`, `Phase07GuardTests.cs`, `Phase07HaulTests.cs`, `Phase07HuntTests.cs`, `Phase07MintingTests.cs`, `Phase07MovementTests.cs`, `Phase07OrderTests.cs`, `Phase07PaymentTests.cs`, `Phase07PopulationTests.cs`, `Phase07RebuildTests.cs`, `Phase07RecruitTests.cs`, `Phase07RefillTests.cs`, `Phase07RepairTests.cs`, `Phase07ReservesTests.cs`, `Phase07ReviewTests.cs`, `Phase07RoleChangeTests.cs`, `Phase07RolesTests.cs`, `Phase07SafetyTests.cs`, `Phase07SaleTests.cs`, `Phase07ScenarioFixtureTests.cs`, `Phase07StructureTests.cs`, `Phase07UpgradeTests.cs`, `Phase07WildlifeTests.cs`, `Phase07WorkerTests.cs`, `Phase07WorldTests.cs` |
| behavior | Proof record writer and checkout root used by every test; infrastructure. | 1: `ProofProtocol.cs` |
| behavior | Runs provider substitutions through the production composition; helper of FoundationLanServicesTests. | 1: `FoundationServiceSubstitutionProof.cs` |
| behavior | Wire frame codec exercise used by FoundationLanProtocolTests. | 1: `FoundationWireFrameTests.cs` |
| behavior | xUnit collection definition that serializes the Phase 7 tests; infrastructure for behavior tests. | 1: `Phase07SerialGroup.cs` |
| policy | 50 tests: project-graph and compiled-metadata boundary rules (core and abstractions without a Godot reference), Rule51 to Rule78 controls; the amendment keeps this boundary. Uses TypeBoundaryScanner.ValidateRepository. | 1: `GraphTests.cs` |
| policy | 9 tests validate the SDK, generator, engine tool and compiler pins of toolchain.json through bootstrap.cjs; toolchain pins are not named by the amendment (question Q8). | 1: `PinsTests.cs` |
| policy | Builds port, provider and service-locator subjects for GraphTests under the real inherited policy; GraphTests stay. | 1: `BoundaryFixture.cs` |
| policy | Compiled proof models for the Rule63 to Rule81 structure tests of ArchitectureRuleTests; those tests stay, so the models stay. | 5: `Models/BoundaryEntity.cs`, `Models/BoundaryKind.cs`, `Models/BoundaryMapper.cs`, `Models/BoundaryOptions.cs`, `Models/BoundarySnapshotDto.cs` |
| policy | Compiles real isolated graph controls for GraphTests, which verify that core stays free of engine references; kept. | 1: `GraphFixture.cs` |
| policy | Evaluates the five project files and holds their expected list; support of GraphTests and the documentation project check; not named by the amendment (question Q7). | 1: `ProjectEvaluator.cs` |
| policy | Fixture document used by DocumentationProjectTests; stays with the documentation checks. | 1: `docs/README.md` |
| policy | Markdown link and anchor checker with its fixtures: validates documents against the file system, no hand-maintained mirror of dropped items; not named by the amendment. | 8: `DocumentationAnchors.cs`, `DocumentationDecisions.cs`, `DocumentationFixture.cs`, `DocumentationLinks.cs`, `DocumentationPath.cs`, `DocumentationProjects.cs`, `DocumentationProjectTests.cs`, `DocumentationTests.cs` |
| policy | Reads the evaluated compiler inputs of one project; RandomContractTests, BoundaryFixture and ArchitecturePolicy.Model keep using it after the engine-access and exemption users are gone. | 1: `ConsumerCompilation.cs` |
| outside | Names the dropped data files only in its excluded-outputs list and one self-check array (lines 28 to 40, 947 to 949); harmless when they no longer exist, listed as keep (must change) so a later row can trim the list. | 1: `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/namespace-move.cjs` |
| outside | Names KingdomZombies.Phase1.Tests.csproj as the tests project (line 37); the file stays, only its Compile Include lines change. | 1: `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/structure.cjs` |
| outside | Names three dropped files in a SkippedFiles list (lines 20 to 26); harmless when they are gone, listed so a later row can trim it. | 1: `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/structure/Residue.cs` |
| outside | Runs the basic checks (check.cjs --pr path) on every pull request; it names no dropped file, so it stays and relies on row 103 keeping --pr meaningful. | 1: `.github/workflows/basic-checks.yml` |

Preserved parts of the amendment: analyzers SCR0001 to SCR0012 and their tests (`Analyzers/**`, `Verification/**`), the behavior tests (`Phase06*`, `Phase07*`, `FoundationLan*Tests`, state, snapshot, restore, character presentation, content load tests), the headless gameplay checks, `RequireThread` calls, BannedSymbols, the `.editorconfig` rules, core and multiplayer-abstractions without a Godot reference (`Run_CoreState_PreservesEngineIndependence`), the inspection hub (`game/inspection` and its tests, including `HubResourceRetentionTests`). Kept without being named by the amendment, with a question: `GraphTests`, `GraphFixture`, `BoundaryFixture`, `ProjectEvaluator`, `PinsTests`, `RuntimeSources`, `RuntimeSourcesTests` and the `Documentation*` checks.

## Questions for the creator

Each question lists what the amendment leaves open and the answer I recommend. A question without an answer keeps its recommended answer only after the creator says so.

1. **`Rule34_DeclaredVisibility_Accepted` and the documentation validators.** The amendment drops the visibility exemptions; `ArchitectureRuleTests` loses its 4 visibility tests, and `basic.cjs` names `Rule34_DeclaredVisibility_Accepted` as one of the four `--pr` repository methods. `DocumentationTests` and `DocumentationProjectTests` (kept, also hard-coded in `basic.cjs`) call `DocumentationValidator`, which reads the rule matrix, `RuleMatrix`, `RuleBindingValidator` and `SuppressionPolicy`. Recommended: replace the fourth method by a graph test that stays, and cut `DocumentationValidator` to the link and index checks (no rule matrix, no register); keep the two documentation methods.
2. **Same mechanism, not named by the amendment.** `docs/code/generated-syntax-adaptations.json`, `docs/code/engine-adaptations.json` and `GeneratedSyntaxAdapterTests` are pins of generated source text like the four named JSON files. Recommended: delete them with the generated-code pins (rows 101 and 102).
3. **`[assembly: SuppressMessage]` blocks.** `game/GeneratedCallSiteAdapters.cs`, `game/GeneratedReportAdapter.cs` (runtime) and `tests/verification/GeneratedCallSiteAdapters.cs` carry suppression blocks whose justifications name the dropped tests and `engine-adaptations.json`. Recommended: delete the test-side file with its tests; in the two runtime files edit only the justification text (no behavior change), and remove a block only when the strict build stays clean without it. The refactor must not change runtime behavior, which is why I do not propose deleting runtime code.
4. **Source-scanning tests inside the kept behavior files.** `Phase06InventoryInteractionTests` (`ProjectionWiring_WorkspaceSource_...`, `PointerRelease_WorkspaceSource_...`, `ItemInput_EveryPressBranch_HasDispatchCase`), `Phase07SitePanelTests.SiteSource_SubmitAndRequest_StaySingle` and `Phase07WorldCueTests.CueSource_WindowHooks_RouteInterfaceSounds` (plus the `Source(...)` check at the end of `CueAudio_PresentationDraw_SpreadsWithoutRandom`) pin literal runtime source lines. The amendment says tests that pin literal runtime source lines go, but these files are the frozen behavior tests. Recommended: drop exactly these tests (and the one `Source(...)` check) and keep every other test of the files.
5. **`HubResourceRetentionTests`.** `Load_EveryHubLoadSite_IsRetainedForTheSession` counts 25 `ResourceLoader` sites in runtime source and `Session_InspectionRoot_OpensBeforeLoadsAndClosesOnExit` scans source order. They guard the workaround of a known engine defect for the inspection hub, which stays after release. Recommended: keep both (no silent delete); they are the only guard of that workaround. If the creator wants them gone, `RuntimeSources.cs` goes with them.
6. **`register.json`.** `RegisterTests`, `RegisterValidator` and `RegisterSizeLimitTests` go. Recommended: keep `docs/code/register.json` and `rule-matrix.md` as plain documentation with no validator, edited so they name no deleted test (row 103), or delete both and the pages that link them (row 104). Recommended: keep the documents, drop the validator.
7. **Project graph.** `ProjectEvaluator`, `GraphTests`, `GraphFixture` and `projects.json` hold a hand-maintained project list and are kept by this map, because the graph test is the smallest meaningful `--pr` repository check. Recommended: keep.
8. **Toolchain pins and the evidence runner.** `PinsTests`, `PinEdgeTests`, `RunnerContractTests` and the runner `tools/verification/check.cjs` pin tool identities and the runner contract. Recommended: keep the runner and `PinsTests`; drop only the catalog rows and tests that pin file hashes or exact source lines (`PinEdgeTests` 1, `RunnerContractTests` 5).
9. **`RandomContractTests` and `ControlledInputPolicy`.** `Symbols_ExactAdapterBoundary_RejectsAdjacentUses` and `ControlledInputPolicy.cs` pin a literal runtime path of the controlled-random adapter. Recommended: delete both; `Build_UncontrolledSources_ReportsBannedApi` (BannedSymbols) and the golden-vector tests stay.
10. **`TestMethodNameTests`.** Deleting it removes the test-method naming-convention check (it reads `TestSourceIndex`). Recommended: accept the loss and rely on `.editorconfig` naming rules; if the creator wants the convention kept, keep both files and drop only the register binding (the tests read `required-cases.json`).
11. **Provenance JSONs.** `docs/code/provenance/*` (three files) name dropped tests and hashes. Recommended: edit the entries (row 104), do not delete the provenance record.
12. **Asset-pipeline pins.** `tools/asset-pipeline/required-cases.json` pins 423 module hashes and rows 101 and 103 edit six of those modules. Recommended: drop the module-hash pins together with the other whole-repository hash pins instead of re-deriving them with `asset-bindings.cjs --write`; keep the case list and the evidence scenarios. This also settles the two deferred items of plan 05 (recursive `foundation` input lists) by deleting the C# source inputs.
13. **Content judged game content and kept.** `Phase07WorldTests` reads `.tscn` scene lines; it checks game content, not a policy list, and is kept. Say so if it should go.

## Hand-off to rows 101 to 104

Order: 101, then 102, then 103, then 104. Each row ends with the strict build and the `--pr` selection that is left at that point (the whole test project run once at the final review, as the task's rule says). A row never deletes a file a later row still needs to build.

- **Row 101: engine-access list, generated-code pins, `--surfaces`, drift list.**
  - Delete (tests/verification): `EngineAccessPolicy.cs`, `ConsumerPolicyTests.cs`, `EngineOperationTests.cs`, `FoundationLanPermissionTests.cs`, `FoundationPermissionTests.cs`, `EngineGeneratedTests.cs`, `GeneratedCallSiteAdapterTests.cs`, `GeneratedLayoutAdapterTests.cs`, `GeneratedSyntaxAdapterTests.cs`, `GodotCallSiteAdapterTests.cs`, `GeneratedExportLayoutTests.cs`, `GeneratedSurfaceScanner.cs`, `CurrentReplayTests.cs`, `ReplayFixtureSettings.cs`, `ReplayFixtureSettingsTests.cs`, `Verification/AdapterTargets.cs`, `RegisterSizeLimitTests.cs`. Outside: the four generated JSON files, `current-replay.cjs`, `EngineGeneratedSyntax.cs`, `GeneratedLayout.cs`, `GeneratedSyntax.cs`, the two quick-folder pin scripts.
  - Edit: `ContentInspectorTests`, `ContentNativePermissionTests`, `EngineBoundaryTests`, `TypeBoundaryScanner`, `tests/verification/GeneratedCallSiteAdapters.cs`, `AssetPipelinePaths.cs` (line 74), the six analyzer sources that call `GeneratedSyntax.IsPermitted`, `AnalyzerReleases.Unshipped.md`, `game/GeneratedCallSiteAdapters.cs` (question Q3), `proof-gate.cjs` (surface check and drift list), `export-layout.cjs`, `export.cjs`, and the `core.permissions` cases of the `gameplay-checks` and `lan-checks` `required-cases.json`.
  - Readers to change in the same plan: the `engine` entries of `catalog.cjs`, `check.cjs` lines 177 to 178, 327 to 336 and 524 to 530 (or row 103 if the two rows are merged), `evidence.cjs` 766 to 830 and `cases/runner.cjs` 837 and 1112 only if the pins are kept (question Q12).
  - Moved first: the 2 companion tests of `ExemptionTests` (`Build_GenuineGodotAndHandwrittenCompanion_AcceptsExactOutput`, `Build_HandwrittenGodotBody_RetainsExactDiagnostic`) become a smaller analyzer test before `ExemptionTests` goes (row 102 deletes the file, so row 101 creates the replacement); the 19 and 8 load tests stay in `ContentNativePermissionTests` and `ContentInspectorTests`.
  - Proof: strict build with analyzers, the analyzer tests, one deliberate violation reported by an analyzer and reverted.
- **Row 102: linked sources, type lists, visibility exemptions, exemption registry, `[SuppressMessage]`.**
  - Delete: `ExemptionTests.cs`, `ExemptionValidator.cs`, `FoundationLinkedSources.cs`, `SuppressionTests.cs`, `visibility-exemptions.json`, `exemptions.json`, `engine-adaptations.json`.
  - Edit: `KingdomZombies.Phase1.Tests.csproj` (162 `Compile Include` lines become globs; no glob pulls an engine-touching file in), `BuildFixture.cs` (line 48 copies the linked list), `ArchitecturePolicy.cs`, `ArchitectureRuleTests.cs`, `AppearanceStateTests.cs`, `CharacterPresentationTests.cs`, `SuppressionPolicy.cs`, `game/GeneratedReportAdapter.cs` (text only).
  - Readers: `structure.cjs` line 37, `tools/verification/projects.json`, `gameplay-checks/check.cjs` 55, `asset-pipeline/cases/export-profile.cjs` 24, `repository-layout.test.cjs` 10 and `GraphFixture.cs` name the test project and keep working because its path does not change.
  - Proof: strict build, the behavior tests of the Phase 6 and 7 groups (one focused run), `GraphTests`.
- **Row 103: catalogs and hash chains, register bindings, rule-matrix equality, `.editorconfig`/source-line/path pins, `check.cjs --pr`, asset-pipeline chain and its two deferred items.**
  - Delete: `AnalyzerInputIdentityTests.cs`, `ControlledInputPolicy.cs`, `RegisterTests.cs`, `RuleBindingTests.cs`, `RuleBindingValidator.cs`, `RuleDefinitions.cs`, `RuleMatrix.cs`, `TestMethodNameTests.cs`, `TestSourceIndex.cs`.
  - Edit: the 18 files listed under row 103 in the edit table (`ConfigurationTests` first, to move `Dotnet` and `Projects`), `required-cases.json` of `verification` and `asset-pipeline`, `register.json`, `rule-matrix.md`, `basic.cjs`, `catalog.cjs`, `catalog.json`, `check.cjs`, `ac08-bindings.cjs`, `rebind-gates.cjs`, `asset-bindings.cjs`, `bindings.test.cjs`, `evidence.cjs`, `cases/runner.cjs`, `cases/census.cjs`, `scenarios.cjs`, `cases/text-data.cjs`, `asset-pipeline/check.cjs`, `selection-impact.cjs`, the source-scanning tests of Q4.
  - Order dependency: runs after 101 and 102 because it removes the last readers of their files; `catalog.test.cjs`, `runner.test.cjs` and `basic.test.cjs` expectations change with the manifests.
  - Proof: `check.cjs --pr` (strict build, repository, pure, headless) with the proposal of the section "What check.cjs --pr needs", the node controls, and the asset-pipeline check that still runs.
- **Row 104: documents and the decision record.**
  - Edit: the 22 files under row 104 (provenance JSONs, `docs/code/README.md`, `review.md`, `review-checklist.md`, the architecture index, `boundaries.md` and four decision records, four workflow pages, `tools/README.md`, `build/README.md`, the `docs/README.md` pages of `code-rules` and `multiplayer-abstractions`, `.planning/REQUIREMENTS.md`) and the decision record of the amendment. The 1670 historical hits under `.planning/phases` and `.planning/research` stay.
  - Proof: `DocumentationTests`, `DocumentationProjectTests` and `check.cjs --pr` repository row.

Tracking for the later rows: the next free threat id is T-1vt-978 and the next free row number is 105. This map is the amendment's first reference for plan 29; the run record `261208-1vt-100-RUN.json` is its second.

## Appendix: every file of tests/verification

| File | Lines | Tests | Rows | Runtime types | Kind | Disposition | Row |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `AnalyzerInputIdentityTests.cs` | 70 | 1 | 0 | 0 | policy | delete | 103 |
| `Analyzers/BodyCommentAnalyzerTests.cs` | 344 | 14 | 0 | 0 | analyzer | keep | - |
| `Analyzers/BodyLengthAnalyzerTests.cs` | 372 | 19 | 0 | 0 | analyzer | keep | - |
| `Analyzers/ContinuationIndentAnalyzerTests.cs` | 1629 | 119 | 0 | 1 | analyzer | keep | - |
| `Analyzers/LineLengthAnalyzerTests.cs` | 198 | 19 | 0 | 0 | analyzer | keep | - |
| `Analyzers/LocalNewDeclarationAnalyzerTests.cs` | 294 | 13 | 0 | 0 | analyzer | keep | - |
| `Analyzers/MemberOrderAnalyzerTests.cs` | 643 | 22 | 0 | 0 | analyzer | keep | - |
| `Analyzers/NamedArgumentAnalyzerTests.cs` | 308 | 18 | 0 | 0 | analyzer | keep | - |
| `Analyzers/NullForgivingAnalyzerTests.cs` | 95 | 5 | 0 | 0 | analyzer | keep | - |
| `Analyzers/PrimaryConstructorAnalyzerTests.cs` | 164 | 9 | 0 | 0 | analyzer | keep | - |
| `Analyzers/RegionDirectiveAnalyzerTests.cs` | 109 | 5 | 0 | 0 | analyzer | keep | - |
| `Analyzers/ThisQualificationAnalyzerTests.cs` | 256 | 11 | 0 | 0 | analyzer | keep | - |
| `Analyzers/UsingOrderAnalyzerTests.cs` | 362 | 20 | 0 | 0 | analyzer | keep | - |
| `AnalyzerSourceConsumerTests.cs` | 107 | 2 | 0 | 0 | analyzer | keep | - |
| `AppearanceStateTests.cs` | 236 | 6 | 8 | 1 | behavior | edit | 102 |
| `ArchitecturePolicy.cs` | 290 | 0 | 0 | 20 | policy | edit | 102 |
| `ArchitectureRuleTests.cs` | 427 | 20 | 0 | 6 | policy | edit | 102 |
| `AssetPipelinePaths.cs` | 105 | 0 | 0 | 0 | behavior | edit | 101 |
| `AudioPresentationTests.cs` | 223 | 7 | 17 | 1 | behavior | keep | - |
| `BoundaryFixture.cs` | 198 | 0 | 0 | 3 | policy | keep | - |
| `BuildFixture.cs` | 212 | 0 | 0 | 2 | analyzer | edit | 102 |
| `BuildingPresentationTests.cs` | 88 | 4 | 15 | 1 | behavior | keep | - |
| `CampLayoutTests.cs` | 90 | 7 | 0 | 1 | behavior | keep | - |
| `CharacterBowTests.cs` | 450 | 15 | 32 | 1 | behavior | keep | - |
| `CharacterFitTests.cs` | 96 | 5 | 7 | 1 | behavior | keep | - |
| `CharacterPresentationTests.cs` | 370 | 15 | 27 | 1 | behavior | edit | 102 |
| `ConfigurationTests.cs` | 753 | 15 | 0 | 2 | policy | edit | 103 |
| `ConsumerCompilation.cs` | 165 | 0 | 0 | 0 | policy | keep | - |
| `ConsumerPolicyTests.cs` | 89 | 2 | 0 | 0 | policy | delete | 101 |
| `ContentInspectorTests.cs` | 999 | 44 | 24 | 6 | behavior | edit | 101 |
| `ContentNativePermissionTests.cs` | 1996 | 20 | 358 | 40 | behavior | edit | 101 |
| `ControlledElapsed.cs` | 15 | 0 | 0 | 1 | behavior | keep | - |
| `ControlledInputPolicy.cs` | 90 | 0 | 0 | 1 | policy | delete | 103 |
| `ControlledRandom.cs` | 24 | 0 | 0 | 1 | behavior | keep | - |
| `CurrentReplayTests.cs` | 151 | 8 | 0 | 0 | policy | delete | 101 |
| `docs/README.md` | 13 | 0 | 0 | 0 | policy | keep | - |
| `DocumentationAnchors.cs` | 30 | 0 | 0 | 0 | policy | keep | - |
| `DocumentationDecisions.cs` | 45 | 0 | 0 | 0 | policy | keep | - |
| `DocumentationFixture.cs` | 57 | 0 | 0 | 0 | policy | keep | - |
| `DocumentationLinks.cs` | 115 | 0 | 0 | 0 | policy | keep | - |
| `DocumentationPath.cs` | 107 | 0 | 0 | 0 | policy | keep | - |
| `DocumentationProjects.cs` | 182 | 0 | 0 | 0 | policy | keep | - |
| `DocumentationProjectTests.cs` | 114 | 8 | 0 | 0 | policy | keep | - |
| `DocumentationTests.cs` | 373 | 32 | 0 | 0 | policy | keep | - |
| `DocumentationValidator.cs` | 155 | 0 | 0 | 0 | policy | edit | 103 |
| `DotnetLaunch.cs` | 39 | 0 | 0 | 0 | analyzer | keep | - |
| `EnforcementTests.cs` | 970 | 73 | 0 | 1 | analyzer | edit | 103 |
| `EngineAccessPolicy.cs` | 857 | 0 | 0 | 132 | policy | delete | 101 |
| `EngineBoundaryTests.cs` | 141 | 4 | 0 | 5 | policy | edit | 101 |
| `EngineCaseTests.cs` | 99 | 9 | 0 | 0 | behavior | keep | - |
| `EngineEvidencePolicy.cs` | 80 | 0 | 0 | 0 | behavior | keep | - |
| `EngineEvidenceTests.cs` | 92 | 3 | 0 | 0 | behavior | keep | - |
| `EngineGeneratedTests.cs` | 1580 | 5 | 59 | 3 | policy | delete | 101 |
| `EngineOperationTests.cs` | 64 | 2 | 0 | 1 | policy | delete | 101 |
| `EngineRun.cs` | 87 | 0 | 0 | 1 | behavior | keep | - |
| `ExemptionTests.cs` | 1408 | 24 | 186 | 2 | policy | delete | 102 |
| `ExemptionValidator.cs` | 708 | 0 | 0 | 2 | policy | delete | 102 |
| `FoundationCapturePublicationTests.cs` | 96 | 0 | 0 | 2 | behavior | keep | - |
| `FoundationConnectionReplacement.cs` | 26 | 0 | 0 | 2 | behavior | keep | - |
| `FoundationDiscoveryReplacement.cs` | 20 | 0 | 0 | 2 | behavior | keep | - |
| `FoundationHarnessConnection.cs` | 53 | 0 | 0 | 4 | behavior | keep | - |
| `FoundationIdentityReplacement.cs` | 22 | 0 | 0 | 2 | behavior | keep | - |
| `FoundationLanAdmissionTests.cs` | 281 | 1 | 0 | 3 | behavior | keep | - |
| `FoundationLanAuthorityTests.cs` | 229 | 1 | 0 | 7 | behavior | keep | - |
| `FoundationLanInputTests.cs` | 232 | 6 | 0 | 10 | behavior | keep | - |
| `FoundationLanLifecycleTests.cs` | 352 | 2 | 0 | 4 | behavior | keep | - |
| `FoundationLanOrderingTests.cs` | 109 | 1 | 0 | 6 | behavior | keep | - |
| `FoundationLanPermissionTests.cs` | 274 | 2 | 5 | 23 | policy | delete | 101 |
| `FoundationLanProtocolTests.cs` | 255 | 2 | 0 | 9 | behavior | keep | - |
| `FoundationLanRunnerTests.cs` | 70 | 3 | 0 | 0 | behavior | keep | - |
| `FoundationLanServicesTests.cs` | 197 | 3 | 0 | 10 | behavior | keep | - |
| `FoundationLifecycleTests.cs` | 62 | 1 | 0 | 4 | behavior | keep | - |
| `FoundationLinkedSources.cs` | 174 | 0 | 0 | 162 | policy | delete | 102 |
| `FoundationMovementTests.cs` | 107 | 2 | 0 | 5 | behavior | keep | - |
| `FoundationPermissionTests.cs` | 186 | 1 | 0 | 6 | policy | delete | 101 |
| `FoundationRunnerTests.cs` | 39 | 3 | 0 | 0 | behavior | keep | - |
| `FoundationScenarioClock.cs` | 7 | 0 | 0 | 0 | behavior | keep | - |
| `FoundationServiceSubstitutionProof.cs` | 189 | 0 | 0 | 10 | behavior | keep | - |
| `FoundationTestConnection.cs` | 58 | 0 | 0 | 2 | behavior | keep | - |
| `FoundationWireFrameTests.cs` | 136 | 0 | 0 | 6 | behavior | keep | - |
| `GeneratedCallSiteAdapters.cs` | 26 | 0 | 0 | 1 | policy | edit | 101 |
| `GeneratedCallSiteAdapterTests.cs` | 105 | 2 | 0 | 1 | policy | delete | 101 |
| `GeneratedExportLayoutTests.cs` | 267 | 2 | 0 | 0 | policy | delete | 101 |
| `GeneratedLayoutAdapterTests.cs` | 200 | 3 | 0 | 0 | policy | delete | 101 |
| `GeneratedSurfaceScanner.cs` | 160 | 0 | 0 | 1 | policy | delete | 101 |
| `GeneratedSyntaxAdapterTests.cs` | 158 | 2 | 0 | 1 | policy | delete | 101 |
| `GodotCallSiteAdapterTests.cs` | 131 | 1 | 0 | 0 | policy | delete | 101 |
| `GraphFixture.cs` | 222 | 0 | 0 | 1 | policy | keep | - |
| `GraphTests.cs` | 650 | 50 | 0 | 5 | policy | keep | - |
| `HubResourceRetentionTests.cs` | 157 | 4 | 0 | 4 | behavior | keep | - |
| `InventoryLayoutTests.cs` | 92 | 5 | 0 | 1 | behavior | keep | - |
| `KingdomZombies.Phase1.Tests.csproj` | 177 | 0 | 0 | 0 | policy | edit | 102 |
| `Models/BoundaryEntity.cs` | 30 | 0 | 0 | 0 | policy | keep | - |
| `Models/BoundaryKind.cs` | 11 | 0 | 0 | 0 | policy | keep | - |
| `Models/BoundaryMapper.cs` | 10 | 0 | 0 | 0 | policy | keep | - |
| `Models/BoundaryOptions.cs` | 16 | 0 | 0 | 0 | policy | keep | - |
| `Models/BoundarySnapshotDto.cs` | 16 | 0 | 0 | 0 | policy | keep | - |
| `NamespaceRuleTests.cs` | 56 | 2 | 0 | 0 | analyzer | keep | - |
| `packages.lock.json` | 215 | 0 | 0 | 0 | behavior | keep | - |
| `Phase06AccessTests.cs` | 300 | 8 | 0 | 23 | behavior | keep | - |
| `Phase06AppearanceTests.cs` | 170 | 5 | 0 | 11 | behavior | keep | - |
| `Phase06BowTests.cs` | 413 | 10 | 4 | 24 | behavior | keep | - |
| `Phase06DeathTests.cs` | 269 | 7 | 0 | 26 | behavior | keep | - |
| `Phase06ExternalInteractionTests.cs` | 275 | 6 | 4 | 18 | behavior | keep | - |
| `Phase06FixtureTests.cs` | 198 | 8 | 2 | 17 | behavior | keep | - |
| `Phase06InventoryInteractionTests.cs` | 394 | 14 | 0 | 17 | behavior | edit | 103 |
| `Phase06InventoryTests.cs` | 568 | 21 | 0 | 16 | behavior | keep | - |
| `Phase06LoadTests.cs` | 239 | 7 | 0 | 17 | behavior | keep | - |
| `Phase06MeleeTests.cs` | 356 | 14 | 0 | 15 | behavior | keep | - |
| `Phase06MovementTests.cs` | 175 | 4 | 0 | 7 | behavior | keep | - |
| `Phase06NestingTests.cs` | 417 | 14 | 0 | 12 | behavior | keep | - |
| `Phase06PopulationTests.cs` | 393 | 9 | 0 | 12 | behavior | keep | - |
| `Phase06PublicationTests.cs` | 1095 | 13 | 0 | 26 | behavior | keep | - |
| `Phase06RecoveryTests.cs` | 262 | 4 | 0 | 21 | behavior | keep | - |
| `Phase06SnapshotTests.cs` | 469 | 8 | 0 | 26 | behavior | keep | - |
| `Phase06StashTests.cs` | 333 | 9 | 0 | 35 | behavior | keep | - |
| `Phase06SuccessionTests.cs` | 273 | 7 | 0 | 22 | behavior | keep | - |
| `Phase06UiStateTests.cs` | 334 | 7 | 3 | 22 | behavior | keep | - |
| `Phase06WorldTests.cs` | 313 | 6 | 0 | 11 | behavior | keep | - |
| `Phase07AttachmentTests.cs` | 490 | 8 | 0 | 22 | behavior | keep | - |
| `Phase07CampAudioTests.cs` | 252 | 6 | 0 | 11 | behavior | keep | - |
| `Phase07CampCopyTests.cs` | 362 | 10 | 0 | 3 | behavior | keep | - |
| `Phase07CampDefinitionsTests.cs` | 447 | 15 | 0 | 17 | behavior | keep | - |
| `Phase07CampFixtureTests.cs` | 636 | 17 | 32 | 29 | behavior | keep | - |
| `Phase07CampInteractionTests.cs` | 623 | 15 | 0 | 26 | behavior | keep | - |
| `Phase07CampSeamTests.cs` | 1253 | 27 | 0 | 34 | behavior | keep | - |
| `Phase07CampTabTests.cs` | 1115 | 21 | 0 | 28 | behavior | keep | - |
| `Phase07CampWireTests.cs` | 975 | 22 | 0 | 41 | behavior | keep | - |
| `Phase07ClearingTests.cs` | 1092 | 14 | 0 | 23 | behavior | keep | - |
| `Phase07ClockTests.cs` | 454 | 12 | 0 | 16 | behavior | keep | - |
| `Phase07CoherenceTests.cs` | 1814 | 15 | 0 | 38 | behavior | keep | - |
| `Phase07ConvergenceTests.cs` | 563 | 7 | 0 | 36 | behavior | keep | - |
| `Phase07EquipmentTests.cs` | 755 | 14 | 0 | 31 | behavior | keep | - |
| `Phase07GatherTests.cs` | 1155 | 13 | 0 | 24 | behavior | keep | - |
| `Phase07GuardTests.cs` | 1174 | 18 | 0 | 37 | behavior | keep | - |
| `Phase07HaulTests.cs` | 1009 | 14 | 0 | 32 | behavior | keep | - |
| `Phase07HuntTests.cs` | 1130 | 11 | 0 | 47 | behavior | keep | - |
| `Phase07MintingTests.cs` | 153 | 5 | 0 | 13 | behavior | keep | - |
| `Phase07MovementTests.cs` | 339 | 12 | 0 | 27 | behavior | keep | - |
| `Phase07OrderTests.cs` | 871 | 11 | 0 | 25 | behavior | keep | - |
| `Phase07PaymentTests.cs` | 324 | 9 | 0 | 25 | behavior | keep | - |
| `Phase07PopulationTests.cs` | 387 | 8 | 0 | 19 | behavior | keep | - |
| `Phase07RebuildTests.cs` | 500 | 10 | 0 | 15 | behavior | keep | - |
| `Phase07RecruitTests.cs` | 567 | 8 | 0 | 27 | behavior | keep | - |
| `Phase07RefillTests.cs` | 317 | 9 | 0 | 18 | behavior | keep | - |
| `Phase07RepairTests.cs` | 915 | 9 | 0 | 24 | behavior | keep | - |
| `Phase07ReservesTests.cs` | 1095 | 18 | 0 | 42 | behavior | keep | - |
| `Phase07ReviewTests.cs` | 556 | 13 | 0 | 28 | behavior | keep | - |
| `Phase07RoleChangeTests.cs` | 287 | 8 | 0 | 11 | behavior | keep | - |
| `Phase07RolesTests.cs` | 1439 | 26 | 0 | 33 | behavior | keep | - |
| `Phase07SafetyTests.cs` | 1165 | 22 | 0 | 41 | behavior | keep | - |
| `Phase07SaleTests.cs` | 487 | 9 | 0 | 27 | behavior | keep | - |
| `Phase07ScenarioFixtureTests.cs` | 317 | 8 | 6 | 18 | behavior | keep | - |
| `Phase07SerialGroup.cs` | 13 | 0 | 0 | 0 | behavior | keep | - |
| `Phase07SitePanelTests.cs` | 1287 | 24 | 0 | 26 | behavior | edit | 103 |
| `Phase07StructureTests.cs` | 728 | 15 | 0 | 26 | behavior | keep | - |
| `Phase07UpgradeTests.cs` | 418 | 7 | 0 | 14 | behavior | keep | - |
| `Phase07WildlifeTests.cs` | 981 | 17 | 3 | 46 | behavior | keep | - |
| `Phase07WorkerTests.cs` | 1552 | 20 | 0 | 32 | behavior | keep | - |
| `Phase07WorldCueTests.cs` | 1148 | 24 | 0 | 23 | behavior | edit | 103 |
| `Phase07WorldTests.cs` | 586 | 16 | 0 | 26 | behavior | keep | - |
| `PinEdgeTests.cs` | 116 | 5 | 0 | 0 | policy | edit | 103 |
| `PinsTests.cs` | 142 | 9 | 0 | 0 | policy | keep | - |
| `ProjectEvaluator.cs` | 329 | 0 | 0 | 3 | policy | keep | - |
| `ProofProtocol.cs` | 83 | 0 | 0 | 0 | behavior | keep | - |
| `RandomContractTests.cs` | 367 | 13 | 0 | 4 | behavior | edit | 103 |
| `RegisterSizeLimitTests.cs` | 72 | 3 | 0 | 0 | policy | delete | 101 |
| `RegisterTests.cs` | 635 | 36 | 0 | 0 | policy | delete | 103 |
| `RegisterValidator.cs` | 1077 | 0 | 0 | 1 | policy | edit | 103 |
| `ReplayFixtureSettings.cs` | 47 | 0 | 0 | 0 | policy | delete | 101 |
| `ReplayFixtureSettingsTests.cs` | 76 | 6 | 0 | 0 | policy | delete | 101 |
| `RestoreAtomicityTests.cs` | 172 | 8 | 0 | 3 | behavior | keep | - |
| `RestoreConcurrencyProof.cs` | 93 | 0 | 0 | 3 | behavior | keep | - |
| `RestoreMutationProof.cs` | 102 | 0 | 0 | 4 | behavior | keep | - |
| `RuleBindingTests.cs` | 190 | 10 | 0 | 0 | policy | delete | 103 |
| `RuleBindingValidator.cs` | 187 | 0 | 0 | 0 | policy | delete | 103 |
| `RuleDefinitions.cs` | 79 | 0 | 0 | 1 | policy | delete | 103 |
| `RuleMatrix.cs` | 93 | 0 | 0 | 0 | policy | delete | 103 |
| `RunnerContractTests.cs` | 796 | 39 | 0 | 1 | policy | edit | 103 |
| `RunnerProcessFixture.cs` | 354 | 4 | 0 | 1 | policy | edit | 103 |
| `RuntimeSources.cs` | 79 | 0 | 0 | 0 | behavior | keep | - |
| `RuntimeSourcesTests.cs` | 128 | 5 | 0 | 2 | behavior | keep | - |
| `SessionLayoutTests.cs` | 87 | 4 | 0 | 2 | behavior | keep | - |
| `SnapshotProofData.cs` | 70 | 0 | 0 | 4 | behavior | keep | - |
| `SnapshotShapePolicy.cs` | 38 | 0 | 0 | 4 | behavior | keep | - |
| `SnapshotTests.cs` | 467 | 19 | 0 | 7 | behavior | keep | - |
| `SourceFileFormat.cs` | 255 | 0 | 0 | 0 | policy | edit | 103 |
| `StateInputTests.cs` | 153 | 5 | 0 | 2 | behavior | keep | - |
| `SuppressionPolicy.cs` | 85 | 0 | 0 | 0 | policy | edit | 102 |
| `SuppressionTests.cs` | 120 | 3 | 0 | 2 | policy | delete | 102 |
| `TestMethodNameTests.cs` | 89 | 6 | 0 | 0 | policy | delete | 103 |
| `TestSourceIndex.cs` | 80 | 0 | 0 | 0 | policy | delete | 103 |
| `ThemeLayoutTests.cs` | 58 | 3 | 0 | 0 | behavior | keep | - |
| `ThresholdTests.cs` | 208 | 4 | 0 | 0 | policy | edit | 103 |
| `TypeBoundaryScanner.cs` | 156 | 0 | 0 | 3 | policy | edit | 101 |
| `Verification/AdapterTargets.cs` | 33 | 0 | 0 | 0 | policy | delete | 101 |
| `Verification/AnalyzerVerifier.cs` | 157 | 0 | 0 | 0 | analyzer | keep | - |
| `Verification/InheritedAnalyzerVerifier.cs` | 77 | 0 | 0 | 0 | analyzer | keep | - |
| `WorkspacePaths.cs` | 310 | 0 | 0 | 0 | behavior | keep | - |
| `WorldInspectorTests.cs` | 159 | 8 | 3 | 1 | behavior | keep | - |
