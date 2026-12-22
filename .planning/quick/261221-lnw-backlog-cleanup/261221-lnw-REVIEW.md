---
phase: 261221-lnw-backlog-cleanup
reviewed: 2026-12-22T00:35:50Z
depth: standard
files_reviewed: 271
files_reviewed_list:
  - docs/architecture/README.md
  - docs/architecture/decisions/0001-enforcement.md
  - docs/architecture/decisions/0002-boundaries.md
  - docs/architecture/decisions/0003-state-and-engine.md
  - docs/architecture/repository-layout.md
  - docs/code/review.md
  - docs/content/windows-inspection.md
  - docs/workflow/setup.md
  - docs/workflow/shared-game-tests.md
  - docs/workflow/verification.md
  - src/godot-game/KingdomZombies.slnx
  - src/godot-game/build/Directory.Xunit.targets
  - src/godot-game/core/KingdomZombies.Core.csproj
  - src/godot-game/game/content/pack-index.json
  - src/godot-game/game/content/packs/delivery.json
  - src/godot-game/game/docs/README.md
  - src/godot-game/game/export_presets.cfg
  - src/godot-game/game/foundation/FoundationRoot.cs
  - src/godot-game/game/foundation/RootObservation.cs
  - src/godot-game/game/foundation/automation/FoundationAutomation.cs
  - src/godot-game/game/foundation/automation/FoundationDiagnostics.cs
  - src/godot-game/game/foundation/automation/FoundationDrawObserver.cs
  - src/godot-game/game/foundation/automation/FoundationNativeRegression.cs
  - src/godot-game/game/foundation/automation/FoundationObservationScope.cs
  - src/godot-game/game/foundation/session/FoundationCoordinator.cs
  - src/godot-game/game/foundation/session/FoundationFixtureEntry.cs
  - src/godot-game/game/inspection/data/DataTextSupport.cs
  - src/godot-game/game/proofs/ProofScene.cs
  - src/godot-game/game/proofs/ProofScene.tscn
  - src/godot-game/game/proofs/ProofSequence.cs
  - src/godot-game/production/assets/export-profile.json
  - src/godot-game/production/assets/export-toolchain.json
  - src/godot-game/tests/scenarios/camp-drivers.test.cjs
  - src/godot-game/tests/scenarios/camp-headless-lan.cjs
  - src/godot-game/tests/scenarios/camp-headless.cjs
  - src/godot-game/tests/scenarios/camp-inspection.cjs
  - src/godot-game/tests/scenarios/camp-lan.cjs
  - src/godot-game/tests/scenarios/camp-solo.cjs
  - src/godot-game/tests/scenarios/survivors-drivers.test.cjs
  - src/godot-game/tests/scenarios/survivors-headless.cjs
  - src/godot-game/tests/scenarios/survivors-inspection.cjs
  - src/godot-game/tests/scenarios/survivors-lan.cjs
  - src/godot-game/tests/scenarios/survivors-packaged.cjs
  - src/godot-game/tests/scenarios/survivors-rendered.cjs
  - src/godot-game/tests/scenarios/survivors-solo.cjs
  - src/godot-game/tests/verification/AnalyzerSourceConsumerTests.cs
  - src/godot-game/tests/verification/Analyzers/BodyCommentAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/BodyLengthAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/ContinuationIndentAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/GodotGeneratedCodeTests.cs
  - src/godot-game/tests/verification/Analyzers/LineLengthAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/LocalNewDeclarationAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/MemberOrderAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/NamedArgumentAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/NestedTypeAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/NullForgivingAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/PartialTypeAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/PrimaryConstructorAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/RegionDirectiveAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/SizeLimitAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/ThisQualificationAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/UsingOrderAnalyzerTests.cs
  - src/godot-game/tests/verification/AppearanceStateTests.cs
  - src/godot-game/tests/verification/ArchitecturePolicy.cs
  - src/godot-game/tests/verification/ArchitectureRuleTests.cs
  - src/godot-game/tests/verification/AssetPipelinePaths.cs
  - src/godot-game/tests/verification/AudioPresentationTests.cs
  - src/godot-game/tests/verification/BoundedJson.cs
  - src/godot-game/tests/verification/BuildFixture.cs
  - src/godot-game/tests/verification/BuildingPresentationTests.cs
  - src/godot-game/tests/verification/CampAttachmentTests.cs
  - src/godot-game/tests/verification/CampAudioTests.cs
  - src/godot-game/tests/verification/CampClearingTests.cs
  - src/godot-game/tests/verification/CampClockTests.cs
  - src/godot-game/tests/verification/CampCoherenceTests.cs
  - src/godot-game/tests/verification/CampConvergenceTests.cs
  - src/godot-game/tests/verification/CampCopyTests.cs
  - src/godot-game/tests/verification/CampDefinitionsTests.cs
  - src/godot-game/tests/verification/CampEquipmentTests.cs
  - src/godot-game/tests/verification/CampFixtureTests.cs
  - src/godot-game/tests/verification/CampGatherTests.cs
  - src/godot-game/tests/verification/CampGuardTests.cs
  - src/godot-game/tests/verification/CampHaulTests.cs
  - src/godot-game/tests/verification/CampHuntTests.cs
  - src/godot-game/tests/verification/CampInteractionTests.cs
  - src/godot-game/tests/verification/CampLayoutTests.cs
  - src/godot-game/tests/verification/CampMintingTests.cs
  - src/godot-game/tests/verification/CampMovementTests.cs
  - src/godot-game/tests/verification/CampOrderTests.cs
  - src/godot-game/tests/verification/CampPaymentTests.cs
  - src/godot-game/tests/verification/CampPopulationTests.cs
  - src/godot-game/tests/verification/CampRebuildTests.cs
  - src/godot-game/tests/verification/CampRecruitTests.cs
  - src/godot-game/tests/verification/CampRefillTests.cs
  - src/godot-game/tests/verification/CampRepairTests.cs
  - src/godot-game/tests/verification/CampReservesTests.cs
  - src/godot-game/tests/verification/CampReviewTests.cs
  - src/godot-game/tests/verification/CampRoleChangeTests.cs
  - src/godot-game/tests/verification/CampRolesTests.cs
  - src/godot-game/tests/verification/CampSafetyTests.cs
  - src/godot-game/tests/verification/CampSaleTests.cs
  - src/godot-game/tests/verification/CampScenarioFixtureTests.cs
  - src/godot-game/tests/verification/CampSeamTests.cs
  - src/godot-game/tests/verification/CampSerialGroup.cs
  - src/godot-game/tests/verification/CampSitePanelTests.cs
  - src/godot-game/tests/verification/CampStructureTests.cs
  - src/godot-game/tests/verification/CampTabTests.cs
  - src/godot-game/tests/verification/CampUpgradeTests.cs
  - src/godot-game/tests/verification/CampWildlifeTests.cs
  - src/godot-game/tests/verification/CampWireTests.cs
  - src/godot-game/tests/verification/CampWorkerTests.cs
  - src/godot-game/tests/verification/CampWorldCueTests.cs
  - src/godot-game/tests/verification/CampWorldTests.cs
  - src/godot-game/tests/verification/ChildProcess.cs
  - src/godot-game/tests/verification/ComplexityRuleBuildTests.cs
  - src/godot-game/tests/verification/ConfigurationTests.cs
  - src/godot-game/tests/verification/ContentInspectorTests.cs
  - src/godot-game/tests/verification/ContentNativePermissionTests.cs
  - src/godot-game/tests/verification/ControlledElapsed.cs
  - src/godot-game/tests/verification/ControlledRandom.cs
  - src/godot-game/tests/verification/DocumentationAnchors.cs
  - src/godot-game/tests/verification/DocumentationDecisions.cs
  - src/godot-game/tests/verification/DocumentationFixture.cs
  - src/godot-game/tests/verification/DocumentationLinks.cs
  - src/godot-game/tests/verification/DocumentationPath.cs
  - src/godot-game/tests/verification/DocumentationProjectTests.cs
  - src/godot-game/tests/verification/DocumentationProjects.cs
  - src/godot-game/tests/verification/DocumentationTests.cs
  - src/godot-game/tests/verification/DocumentationValidator.cs
  - src/godot-game/tests/verification/DotnetLaunch.cs
  - src/godot-game/tests/verification/EnforcementTests.cs
  - src/godot-game/tests/verification/EngineBoundaryTests.cs
  - src/godot-game/tests/verification/EngineCaseTests.cs
  - src/godot-game/tests/verification/EngineEvidencePolicy.cs
  - src/godot-game/tests/verification/EngineEvidenceTests.cs
  - src/godot-game/tests/verification/EngineRun.cs
  - src/godot-game/tests/verification/FoundationCapturePublicationTests.cs
  - src/godot-game/tests/verification/FoundationConnectionReplacement.cs
  - src/godot-game/tests/verification/FoundationDiscoveryReplacement.cs
  - src/godot-game/tests/verification/FoundationHarnessConnection.cs
  - src/godot-game/tests/verification/FoundationIdentityReplacement.cs
  - src/godot-game/tests/verification/FoundationLanAdmissionTests.cs
  - src/godot-game/tests/verification/FoundationLanAuthorityTests.cs
  - src/godot-game/tests/verification/FoundationLanInputTests.cs
  - src/godot-game/tests/verification/FoundationLanLifecycleTests.cs
  - src/godot-game/tests/verification/FoundationLanOrderingTests.cs
  - src/godot-game/tests/verification/FoundationLanProtocolTests.cs
  - src/godot-game/tests/verification/FoundationLanRunnerTests.cs
  - src/godot-game/tests/verification/FoundationLanServicesTests.cs
  - src/godot-game/tests/verification/FoundationLifecycleTests.cs
  - src/godot-game/tests/verification/FoundationMovementTests.cs
  - src/godot-game/tests/verification/FoundationRunnerTests.cs
  - src/godot-game/tests/verification/FoundationScenarioClock.cs
  - src/godot-game/tests/verification/FoundationServiceSubstitutionProof.cs
  - src/godot-game/tests/verification/FoundationTestConnection.cs
  - src/godot-game/tests/verification/FoundationWireFrameTests.cs
  - src/godot-game/tests/verification/HubResourceRetentionTests.cs
  - src/godot-game/tests/verification/InventoryLayoutTests.cs
  - src/godot-game/tests/verification/KingdomZombies.Verification.Tests.csproj
  - src/godot-game/tests/verification/Models/BoundaryEntity.cs
  - src/godot-game/tests/verification/Models/BoundaryKind.cs
  - src/godot-game/tests/verification/Models/BoundaryMapper.cs
  - src/godot-game/tests/verification/Models/BoundaryOptions.cs
  - src/godot-game/tests/verification/Models/BoundarySnapshotDto.cs
  - src/godot-game/tests/verification/NamespaceRuleTests.cs
  - src/godot-game/tests/verification/PinEdgeTests.cs
  - src/godot-game/tests/verification/PinsTests.cs
  - src/godot-game/tests/verification/ProofProtocol.cs
  - src/godot-game/tests/verification/RandomContractTests.cs
  - src/godot-game/tests/verification/RepositoryFiles.cs
  - src/godot-game/tests/verification/RestoreAtomicityTests.cs
  - src/godot-game/tests/verification/RestoreConcurrencyProof.cs
  - src/godot-game/tests/verification/RestoreMutationProof.cs
  - src/godot-game/tests/verification/RigMotionTests.cs
  - src/godot-game/tests/verification/RunnerContractTests.cs
  - src/godot-game/tests/verification/RunnerProcessFixture.cs
  - src/godot-game/tests/verification/RuntimeSources.cs
  - src/godot-game/tests/verification/RuntimeSourcesTests.cs
  - src/godot-game/tests/verification/SessionLayoutTests.cs
  - src/godot-game/tests/verification/SnapshotProofData.cs
  - src/godot-game/tests/verification/SnapshotShapePolicy.cs
  - src/godot-game/tests/verification/SnapshotTests.cs
  - src/godot-game/tests/verification/SourceFileFormat.cs
  - src/godot-game/tests/verification/StateInputTests.cs
  - src/godot-game/tests/verification/StructureRuleBuildTests.cs
  - src/godot-game/tests/verification/SurvivorsAccessTests.cs
  - src/godot-game/tests/verification/SurvivorsAppearanceTests.cs
  - src/godot-game/tests/verification/SurvivorsBowTests.cs
  - src/godot-game/tests/verification/SurvivorsDeathTests.cs
  - src/godot-game/tests/verification/SurvivorsExternalInteractionTests.cs
  - src/godot-game/tests/verification/SurvivorsFixtureTests.cs
  - src/godot-game/tests/verification/SurvivorsInventoryInteractionTests.cs
  - src/godot-game/tests/verification/SurvivorsInventoryTests.cs
  - src/godot-game/tests/verification/SurvivorsLoadTests.cs
  - src/godot-game/tests/verification/SurvivorsMeleeTests.cs
  - src/godot-game/tests/verification/SurvivorsMovementTests.cs
  - src/godot-game/tests/verification/SurvivorsNestingTests.cs
  - src/godot-game/tests/verification/SurvivorsPopulationTests.cs
  - src/godot-game/tests/verification/SurvivorsPublicationTests.cs
  - src/godot-game/tests/verification/SurvivorsRecoveryTests.cs
  - src/godot-game/tests/verification/SurvivorsSnapshotTests.cs
  - src/godot-game/tests/verification/SurvivorsStashTests.cs
  - src/godot-game/tests/verification/SurvivorsSuccessionTests.cs
  - src/godot-game/tests/verification/SurvivorsUiStateTests.cs
  - src/godot-game/tests/verification/SurvivorsWorldTests.cs
  - src/godot-game/tests/verification/ThemeLayoutTests.cs
  - src/godot-game/tests/verification/ThresholdTests.cs
  - src/godot-game/tests/verification/TypeBoundaryScanner.cs
  - src/godot-game/tests/verification/VectorSheetCheckTests.cs
  - src/godot-game/tests/verification/Verification/AnalyzerVerifier.cs
  - src/godot-game/tests/verification/Verification/InheritedAnalyzerVerifier.cs
  - src/godot-game/tests/verification/Verification/StructureRuleFixtures.cs
  - src/godot-game/tests/verification/WorkspacePaths.cs
  - src/godot-game/tests/verification/WorldInspectorTests.cs
  - src/godot-game/tests/verification/docs/README.md
  - src/godot-game/tools/README.md
  - src/godot-game/tools/asset-pipeline/case-support.cjs
  - src/godot-game/tools/asset-pipeline/cases/animation.cjs
  - src/godot-game/tools/asset-pipeline/cases/audio.cjs
  - src/godot-game/tools/asset-pipeline/cases/bodies-a.cjs
  - src/godot-game/tools/asset-pipeline/cases/bow-work.cjs
  - src/godot-game/tools/asset-pipeline/cases/census.cjs
  - src/godot-game/tools/asset-pipeline/cases/data-camp.cjs
  - src/godot-game/tools/asset-pipeline/cases/export-profile.cjs
  - src/godot-game/tools/asset-pipeline/cases/hub.cjs
  - src/godot-game/tools/asset-pipeline/cases/main-buildings.cjs
  - src/godot-game/tools/asset-pipeline/cases/runner.cjs
  - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
  - src/godot-game/tools/asset-pipeline/cases/ui-camp.cjs
  - src/godot-game/tools/asset-pipeline/cases/ui-inventory.cjs
  - src/godot-game/tools/asset-pipeline/cases/ui-kit.cjs
  - src/godot-game/tools/asset-pipeline/cases/ui-session.cjs
  - src/godot-game/tools/asset-pipeline/cases/world.cjs
  - src/godot-game/tools/asset-pipeline/check.cjs
  - src/godot-game/tools/asset-pipeline/evidence.cjs
  - src/godot-game/tools/asset-pipeline/export.cjs
  - src/godot-game/tools/asset-pipeline/hub-smoke.cjs
  - src/godot-game/tools/asset-pipeline/prerequisites.test.cjs
  - src/godot-game/tools/asset-pipeline/python.cjs
  - src/godot-game/tools/asset-pipeline/python.json
  - src/godot-game/tools/asset-pipeline/required-cases.json
  - src/godot-game/tools/asset-pipeline/reviewed-source.targets
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tools/game-tests/basic.cjs
  - src/godot-game/tools/game-tests/catalog.cjs
  - src/godot-game/tools/game-tests/catalog.json
  - src/godot-game/tools/game-tests/catalog.test.cjs
  - src/godot-game/tools/game-tests/edge-check.cjs
  - src/godot-game/tools/game-tests/runner.test.cjs
  - src/godot-game/tools/game-tests/suites.cjs
  - src/godot-game/tools/gameplay-checks/check.cjs
  - src/godot-game/tools/gameplay-checks/evidence.cjs
  - src/godot-game/tools/gameplay-checks/rendered.cjs
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/lan-checks/catalog.cjs
  - src/godot-game/tools/lan-checks/check.cjs
  - src/godot-game/tools/lan-checks/network.cjs
  - src/godot-game/tools/lan-checks/required-cases.json
  - src/godot-game/tools/lan-checks/reviewed-source.targets
  - src/godot-game/tools/lan-checks/scenarios.cjs
  - src/godot-game/tools/lan-checks/selection.test.cjs
  - src/godot-game/tools/repository-layout.test.cjs
  - src/godot-game/tools/verification/bootstrap.cjs
  - src/godot-game/tools/verification/check.cjs
  - src/godot-game/tools/verification/linux-vm/start-vm.cjs
  - src/godot-game/tools/workspace-paths.cjs
  - src/godot-game/tools/workspace-paths.test.cjs
  - .planning/ROADMAP.md
  - .planning/REQUIREMENTS.md
  - .planning/PROJECT.md
  - .planning/STATE.md
findings:
  critical: 0
  warning: 1
  info: 3
  total: 4
  necessity: 0
status: issues_found
---

# Quick Task 261221-lnw: Code Review Report

**Reviewed:** 2026-12-22T00:35:50Z
**Depth:** standard
**Files Reviewed:** 271 (the 267 changed source and doc files outside `.planning`, plus `ROADMAP.md`, `REQUIREMENTS.md`, `PROJECT.md` and `STATE.md`. The deleted `game/proofs/Phase1.tscn` was checked against its replacement.)
**Status:** issues_found

## Summary

I reviewed the `origin/dev...HEAD` diff of branch `feature/261221-lnw-backlog-cleanup` (23 commits) against the seven focus areas in the brief. I traced every renamed name to both its writer and its reader, and ran several read-only checks. I found no producer/consumer mismatch and no broken hash. The rename is consistent across the C#/Node/GDScript/PowerShell boundary.

What I verified, and how:

1. **Producer/consumer pairs.** I grepped every new name (all `KZ_PROOF_*`, `KZ_SOLO_*`, `KZ_LAN_*`, `KZ_PROFILE_ROOT`, `KZ_ATTEST_ID`, `KZ_FIXTURE_OWNER`, `KZ_PACKAGE_VARIANT`, `KZ_PACKAGE_CACHE`, `KZ_PYTHON`, `KZ_CAPTURE_*`, `KZ_INPUT_*`, `KZ_VM_*`, `ENGINE_PROOF_*`, `PACKAGED_*`, `assembly-observation`, `gameplay-portable-probe.gd`, `KzWindowCapture`, `survivors-action/-workspace/-focused`, the `survivors` observation field, `asset-fixture-catalog`, `--hub-smoke`, `fourPlayerVariant`, `asset-handoff`, `nightly.certification`). Each has a matching writer and reader, or is self-contained in one file, as the capture and VM names are.
   - Repo-wide, the only old-name hits left are on the documented keep list, plus the GSD-tooling `PHASE1_SECTION` (not project code) and IN-01 below.
   - No code filters environment variables by a `PHASE`/`KZ_` prefix except `RestoreMutationProof.cs:69-70`. It now strips `KZ_PROOF_*` and also names `KZ_PACKAGE_CACHE` explicitly, which keeps the old behaviour. No env allowlist (`export.cjs:44-64`, `asset-pipeline/check.cjs:75-77`, `workspace-paths.cjs:255`) names a renamed variable.
2. **Marker lengths.** `bootstrap.cjs:22-23,349,352` slice by `ASSERT_MARKER.length`/`IDENTITY_MARKER.length`. `EngineEvidencePolicy.cs:12,64` and `EngineRun.cs:73,199` use `SurfaceMarker.Length`. `survivors-packaged.cjs:410-412` slices by the literal's `.length`. No hard-coded offset remains.
3. **`check.cjs` fixture-only gate** (`verification/check.cjs:76-78`). The only caller of `--timeout-ms`/`--inputs` is `RunnerProcessFixture.cs:63`, and it sets `KZ_PROOF_MUTATION` (`:75`). `RunnerContractTests.cs:378-396` deletes the variable first, so the test is hermetic. It covers rejection without the variable and acceptance with it, and it still rejects bad values when the variable is set. I confirmed that Node keeps `process.env.X=''` as `''`, not `undefined`, so the empty-string branch of the test is valid on Windows.
4. **Export preset and cascade.** I recomputed the hash of `export_presets.cfg` with the feature replaced and got `d1f8e700...b8d2`. That matches `export-profile.cjs:12` and `export-profile.json:13`. `"Windows inspection"` occurs once in the cfg, so the `wrong-preset-name` control (`export-profile.cjs:323`) still mutates the name line. `asset-bindings.cjs --check` prints `PASS asset-bindings valid=180`. The `required-cases.json` size change (582589 to 582588 bytes) matches the 1-byte shorter catalog id.
5. **`CampWorldTests.cs` against `7639e7d7^:Phase07WorldTests.cs`.** The seven `Phase07_E005`..`E011` bodies are identical apart from the type adaptations (`RunWorld.Defense` became `WorldDefense`, `RunCombat.Aim` became `CombatAim`, `RunProjectiles.Impact` became `ProjectileImpact`, `Phase06MeleeTests` became `SurvivorsMeleeTests`, and so on). Every assertion and expected value is unchanged. See WR-01 for the tests that were not restored.
6. **Uniform-replace damage.** No `CampCamp`, `SurvivorsSurvivors`, `KZ_SURVIVORS_`, `KZ_CAMP_` or `camp.camp` appears in the added lines.
   - New module-level identifiers do not shadow locals. In `camp-drivers.test.cjs:13`, `const survivors` is used only at `:122-123`; every other `survivors` is an object key. In `catalog.test.cjs`, `const camp = catalog => ...` has no shadowing local.
   - The new tags `camp` and `survivors` did not exist on `origin/dev`. In the composed catalog, all 29 `camp` rows are `camp.*`. The 18 extra `survivors` rows are the owner-6 hand-off rows that `catalog.cjs:296` tagged `phase06` before.
   - `check.cjs --list` validates. `node --test lan-checks/selection.test.cjs game-tests/catalog.test.cjs` passes 45 of 45.
7. **Roadmap backlog.** Entries 999.1, 999.2, 999.4, 999.13 and 999.17 are removed. 999.3, 999.5, 999.7, 999.11, 999.12, 999.14 and 999.15 are intact; 999.3 and 999.14 get only the D3 identifier swaps. The new 999.18 matches CONTEXT. No link or text outside history names a removed entry, and the STATE 999.1 row is gone. The RENDERED.md closure line is appended without rewriting line 9.

The one real defect is a test-coverage gap that this task found and then left untracked (WR-01).

## Warnings

### WR-01: Eight behavior tests deleted with `Phase07WorldTests` stay missing, and the gap is untracked; two rejection paths now have no test at all

**Status:** fixed in commit `1fd6c6d5` (fix option 1). The eight tests are restored as `CampTerritoryTests.cs`, with every assertion and expected value unchanged. `CampWorldTests` now shares its `Session`, `World`, `Point`, `Root` and `Live` helpers so that both classes stay within the 20-method limit (SCR0013). All 15 tests of both classes pass. The decision record notes the restore at `0001-enforcement.md:44`, so line 30 is true again, and `deferred-items.md` now gives the correct count and marks the gap resolved.

**File:** `src/godot-game/tests/verification/CampWorldTests.cs:1-285`; `docs/architecture/decisions/0001-enforcement.md:30`; `.planning/quick/261221-lnw-backlog-cleanup/deferred-items.md`; `261221-lnw-06-SUMMARY.md` ("Findings")

**Issue:** Plan 06 restored only the seven `Phase07_E###` edge tests. The original file at `7639e7d7^` also held these behavior tests (method lines in the original file):
- `TravelLimit_SnapshotAndPlacement_AcceptEdgesOnly` (:53)
- `TravelLimit_MismatchedDesignEdges_RejectSessionStart` (:83)
- `AuthoredCamp_ProductionStart_SeedsSitesPortalsAndClearings` (:268)
- `AuthoredCamp_DestroyedPortal_LeavesNoBarrier` (:305)
- `AuthoredCamp_SnapshotRoundTrip_RederivesBarriers` (:326)
- `AuthoredCamp_PlainSession_StaysEmpty` (:351)
- `SurvivorBarriers_WorldReplacement_StayDerived` (:366)
- `SurvivorBarriers_InvalidGeometry_Rejects` (:382)

Only `TravelLimit_DesignEdges_MatchEveryLayer` read `.tscn` lines and falls under the recorded deletion (`0001-enforcement.md:44`). The same decision record says the refactor kept "Every behavior test" (`:30`). That claim is now false: eight behavior tests are gone.

The loss is concrete. `git grep` over `src/godot-game/tests` finds no reference to `RUN_WORLD_EDGES` (thrown at `core/session/SessionOpening.cs:64`) or to `RUN_CAMP_PORTAL` (thrown at `core/camp/territory/RunCampTerritory.cs:39`). Those two rejection paths, mismatched packaged DT-09 edges and an invalid or duplicate destroyed-portal list, have no test anywhere. The "barriers are never captured" snapshot invariant is also no longer asserted (no test file contains the `"Barrier"` capture check).

Plan 06 recorded this only in its SUMMARY "Findings" and in `deferred-items.md`, which says "nine" non-edge tests but lists eight plus the deliberately dropped `.tscn` test. Nothing in `.planning/ROADMAP.md` tracks it, so it will be lost once the quick-task folder becomes history. The other edge census (`edge-check.cjs`) cannot catch it because these tests have no SPEC edge ID.

**Fix:** Do one of the following:

1. **Preferred, the same mechanical adaptation as plan 06.** Restore the eight tests into `CampWorldTests.cs` with their helpers (`Authored`, `Start`, `Placed`, `Barrier`, `Defense`, `Portal`, `Edit`, `Survivor`, and the `Limit`/`MapSitesPath` constants).
   - Map the split types as in the seven restored tests (`RunWorld.SurvivorBarrier`/`Blocker` to their extracted names, `RunCampSites.*` and `FoundationSession.RunPublication` to `RunPublication`, `Phase06LoadTests` to `SurvivorsLoadTests`).
   - Keep every assertion and expected value. Example of the shape to keep:
     ```csharp
     Should.Throw<InvalidDataException>(actual: () => FoundationSession.CreateFromResources(sessionId: "world",
             playerId: "player", actorId: "actor", read: (path, limit) => { /* edges [-319, 320] */ }))
             .Message.ShouldBe(expected: "RUN_WORLD_EDGES");
     ```
2. **If not restored here:** add a ROADMAP backlog entry (999.19) naming the eight tests and the two uncovered error codes. Also correct `0001-enforcement.md:30`, or add a dated note there, so the decision record stops saying every behavior test was kept.

## Info

### IN-01: Error code `NO_FAILED_CASES_BEFORE_PHASE_11` still carries a phase number, and the residue gate cannot see it

**Status:** fixed in commit `6940d54b`. The code is renamed to `NO_FAILED_CASES_BEFORE_NIGHTLY` in `lan-checks/check.cjs:34` and `selection.test.cjs:34`, its only writer and reader. Planning history is unchanged. The optional widening of the residue pattern was not applied.

**File:** `src/godot-game/tools/lan-checks/check.cjs:34`; `src/godot-game/tools/lan-checks/selection.test.cjs:34`; `261221-lnw-VERIFY-COMMANDS.md:42`

**Issue:** The creator decision was to rename "every" delivery-phase number in identifiers, and this diagnostic code is not on the documented keep list (`repository-layout.md:128`). The enclosing test was renamed to `Select_DeferredAdmissionAndTimingBeforeNightly_...` (`selection.test.cjs:13`), but the code it asserts still says `PHASE_11`. The residue gate pattern `PHASE[0-9]+_` requires a digit directly after `PHASE`, so it misses `PHASE_11`. This is the only remaining phase-numbered identifier I found outside the keep list.

**Fix:** Rename it to `NO_FAILED_CASES_BEFORE_NIGHTLY` (or `NO_FAILED_CASES_NOT_DEFERRED`) in both lines. Optionally widen the residue pattern to `PHASE_?[0-9]+`.

### IN-02: The `KZ_LAN_*` family also drives solo and packaged non-LAN processes

**File:** `src/godot-game/game/foundation/session/FoundationFixtureEntry.cs:16-19`; `src/godot-game/tests/scenarios/survivors-packaged.cjs:331-332`

**Issue:** `KZ_LAN_ROLE` takes the value `"solo"` (`FoundationFixtureEntry.cs:18`). The packaged release-boot probe sets `KZ_LAN_NONCE`/`KZ_LAN_OUTPUT`/`KZ_LAN_ROLE` for a single process (`survivors-packaged.cjs:331`). The purpose name says LAN, but the variables really mean "owned automation observation". Research accepted this to follow the creator's `PHASE3_ROLE` -> `KZ_LAN_ROLE` example, and it causes no bug. It may mislead the next reader of the fixture entry.

**Fix:** None required. If the creator revisits naming, `KZ_OBSERVE_*` was the neutral alternative listed in RESEARCH M5. Otherwise add a one-line comment at `FoundationFixtureEntry.cs:16` saying that the solo fixture reuses the LAN observation variables.

### IN-03: Empty phase folders remain for removed backlog entries

**File:** `.planning/phases/999.1-rename-phase-named-identifiers/.gitkeep`; `.planning/phases/999.4-compact-spans-source-snapshots/.gitkeep`

**Issue:** Entries 999.1 and 999.4 are gone from `ROADMAP.md`, but their tracked phase folders (each holding only `.gitkeep`) stay. GSD phase listing and health checks may report them as orphan phases. This follows the earlier precedent of `999.6-...`, and research chose to leave them to keep the history gate clean, so this is a deliberate trade-off, not a defect.

**Fix:** None required for this PR. A later housekeeping task could delete all three orphan `999.x` folders in one deliberate history exception.

---

_Reviewed: 2026-12-22T00:35:50Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
