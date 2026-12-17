---
phase: quick-261208-1vt
reviewed: 2026-12-17T00:00:00Z
depth: deep
files_reviewed: 24
files_reviewed_list:
  - src/godot-game/tools/code-rules/SizeLimitAnalyzer.cs
  - src/godot-game/tools/code-rules/TypeCounts.cs
  - src/godot-game/tools/code-rules/StructureOptions.cs
  - src/godot-game/tools/code-rules/PartialTypeAnalyzer.cs
  - src/godot-game/tools/code-rules/NestedTypeAnalyzer.cs
  - src/godot-game/tools/code-rules/GodotTypes.cs
  - src/godot-game/tests/verification/ContentNativePermissionTests.cs
  - src/godot-game/tests/verification/Analyzers/SizeLimitAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/PartialTypeAnalyzerTests.cs
  - src/godot-game/tests/verification/Analyzers/NestedTypeAnalyzerTests.cs
  - src/godot-game/tools/asset-pipeline/cases/census.cjs
  - src/godot-game/tools/asset-pipeline/runner.cjs
  - src/godot-game/tools/asset-pipeline/evidence.cjs
  - src/godot-game/tools/lan-checks/runner-fixture.cjs
  - src/godot-game/tests/verification/FoundationLanRunnerTests.cs
  - src/godot-game/tools/game-tests/catalog.cjs
  - src/godot-game/tools/verification/check.cjs
  - src/godot-game/tools/verification/asset-bindings.cjs
  - src/godot-game/tools/verification/rebind-gates.cjs
  - src/godot-game/game/foundation/session/FoundationFixtureEntry.cs
  - src/godot-game/game/foundation/automation/FoundationAutomation.cs
  - src/godot-game/game/foundation/automation/FoundationDiagnostics.cs
  - .editorconfig
  - src/godot-game/game/.editorconfig
findings:
  critical: 0
  high: 1
  medium: 4
  low: 6
  info: 3
  total: 14
status: issues_found
---

# Quick 261208-1vt: Code Review Report

**Reviewed:** 2026-12-17
**Depth:** deep
**Range:** 13a969f0..HEAD (9c80a065)
**Status:** issues_found

Severity mapping used in this report: critical and high are BLOCKER-class (CR-/HI-), medium and low are WARNING-class (WR-), info is IN-.

## Summary

The runtime refactor itself held up under adversarial checking. I compared old and new member bodies with a Roslyn token-shape hash (4118 old versus 4692 new bodies). I also compared literal and operator multisets and hand-diffed the highest-risk splits. The splits I diffed were `InspectionRoot` to `InspectionPreviews`, `FoundationCoordinator` to `FoundationPeerLink`, `FoundationSession` to `SessionOpening`, `FoundationRoot` to `RootScene`, `CharacterPresentation` to `CharacterBowState`, `HuntDuty`, and `RunWorld.Validate`. I found no reordered side effects and no `?.` replacement of a read that changes behavior. The `lock (` count is 30 in old and new, and every lock still uses the shared `FoundationSession.Gate`. The static counters (`AudioPreview._nextEpoch`, `HubResources._sessions`, the two world epoch counters) are preserved. Every `res://*.cs` reference in `.tscn` and `project.godot` still resolves. Reflection users in the tests and native harnesses still find their members. The new analyzers (SCR0013 to SCR0015) are logically correct and no runtime file exceeds 500 lines. The `#if DEBUG` usings fix is correct.

The defects are in the proof and the selectors, not the runtime code:

1. The `content.native-permissions` proof was cut from 252 cases to 18, and the validators now accept any count above zero.
2. The impact selector no longer covers the moved world code.
3. Nine native-harness cases were never run at either revision.
4. The analyzer tests left the fast tiers.

No critical (data loss, security) issue was found.

## High

### HI-01: `content.native-permissions` proof no longer proves what its title and rationale claim

**File:** `src/godot-game/tests/verification/ContentNativePermissionTests.cs:24,37,58`; `src/godot-game/tools/asset-pipeline/cases/census.cjs` (`validatePermissionDiscovery`, ~702-770); `src/godot-game/tools/asset-pipeline/evidence.cjs` (`validateNativeHostProof`, ~765-790)
**Issue:** The 252-case `Check_PresenterNative` theory was removed. Only 3 tests now carry `Trait("AssetPipelineCase","content.native-permissions")`. They are model and price tests (for example `Repair_ActualDefensePrice_IsIndependentOfDamage`). None of them exercises presenter-permission guarding on the native host.
- `validatePermissionDiscovery` only requires more than 0 discovered tests with a matching namespace and type.
- `validateNativeHostProof` only requires `selection.class` and `selection.trait` to be present and the counts to be equal and above 0.
- The old exact 252 pin is gone, so deleting 2 of the 3 tests, or all but one, still passes the case.
- The case title and rationale still say "Exact final ... guarded members". The 29-SUMMARY acknowledges this as open.
- The case therefore reports PASS for a property it no longer measures. The measured evidence is a 14x reduction (252 to 18 cases) with no reviewer-visible record of which guarded members lost coverage.
- `Repair_ActualDefensePrice_IsIndependentOfDamage` also reflects over the prebuilt `src/godot-game/game/.godot/mono/temp/bin/Debug/KingdomZombies.dll`. A stale or missing DLL gives a misleading result. This dependency existed before the refactor, but it is now a larger share of the proof.

**Fix:** Either restore a bounded theory over the guarded presenter members (even a reduced, explicit list), or rename the case to what it now proves. If the case stays, replace the "greater than 0" checks with an exact expected count (3 or 18) pinned in the catalog. Have the case fail when the trait-marked tests do not cover each guarded member named in the case rationale.

## Medium

### WR-01: Impact selector `asset-world` no longer covers the split world code

**File:** `src/godot-game/tools/game-tests/catalog.json:2373` (source `catalog.cjs` ruleInputs/impact data)
**Issue:** The `asset-world` impact lists `src/godot-game/game/inspection/WorldPreview.cs` and `src/godot-game/game/content/world/`. The refactor moved the world preview logic into `game/inspection/world/*.cs` (`WorldCanvas`, `WorldChecks`, `WorldEffectScene`, `WorldItemScenes`, `WorldMapScene`, `WorldPortalScene` and others). A change confined to those files does not select the world asset cases. This is a hidden behavior regression of the selection layer caused by the move. Similar prefix-coverage risk exists for `liveAssetInputs` (`animation.cjs` lists `InspectionRoot.cs`, but the character code is now in `game/inspection/character/`). The `CatalogInputs_NamedPaths_ExistInTheCheckout` test only checks that the named paths exist, not that they still cover the code they were meant to cover.
**Fix:** Add `src/godot-game/game/inspection/world/` to `asset-world`, and the character and crowd folders to the animation, corpse and crowd inputs. Prefer folder prefixes so future splits stay covered.

### WR-02: Nine tier-2 native-harness cases were not exercised by the final proof

**File:** `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-TRUE-BASELINE.md`; `261208-1vt-29-SUMMARY.md`
**Issue:** The 9 SAME_FAIL_ENV cases are `export.layout`, `audio.feasibility`, `media.conversion`, `media.scale`, `bodies.b-wide`, `bodies.complete-fit`, `buildings.defense-state`, `export.profile` and `runner.prelaunch-source`. They fail identically at baseline because of missing retained Phase 4 inputs. The reflection-heavy native harnesses for bodies, defenses, media scale and audio run in these cases. They were not executed at either revision, so "same result as baseline" is vacuous for exactly the code that moved most (`BuildingPreview`, `CharacterPreview`, `AudioPreview`). My static check found every reflected C# member name still present, which is not proof of identical behavior (for example a changed accessibility, or a field that became a property).
**Fix:** Before merge, run these 9 cases on a machine with the retained inputs, or record them as an explicit accepted gap in the verification report.

### WR-03: Policy-layer removal leaves previously enforced rules unguarded

**File:** `.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-DROP-MAP.md`; `src/godot-game/tools/verification/required-cases.json` (686 to 532 cases)
**Issue:** The removal was creator-approved, but the following no longer have any automated guard:
- The enum and type boundary rule for Core `SnapshotDto` and `ProofKind` (R-78, the project-graph tests).
- The core engine-type leak checks (`ac-12`, `ac-13`) and the analyzer-reference rule (R-54).
- The engine gateway-bypass and source-policy checks. `RequireThread` calls remain in the code, but nothing verifies they stay.
- The public-visibility rule (R-34).

Core isolation from Godot now rests on the missing Godot reference in the core csproj plus `BannedSymbols.Pure.txt`, which bans only `T:Godot.GodotObject`. The `R-08` and `R-30` EnforcementTests still exist in the repo but are no longer cataloged, so they do not run in the catalog selection.
**Fix:** Record the accepted gaps in `docs/architecture/decisions/0001-enforcement.md` (it already lists the removed provenance files). Optionally broaden `BannedSymbols.Pure.txt` to namespaces (`N:Godot`) if the analyzer version supports it. Re-catalog or delete the orphaned `R-08` and `R-30` tests.

### WR-04: New analyzer tests removed from Tier 1 and `--pr`

**File:** `src/godot-game/tests/verification/Analyzers/SizeLimitAnalyzerTests.cs`, `PartialTypeAnalyzerTests.cs`, `NestedTypeAnalyzerTests.cs` (the `[Trait("Tier","1")]` lines removed in commit 54324fea)
**Issue:** 39 tests (21, 8 and 10) covering the three analyzers that enforce the new structure policy now run only in a whole-project run. The commit rationale was the roughly 56 s cost. The consistency argument (the other 13 analyzer test classes carry no Tier trait) is true but does not remove the gap: a regression in SCR0013-0015 is caught only by the strict build of the repo itself, which cannot detect an analyzer that silently stops reporting.
**Fix:** Keep one representative fast test per analyzer in Tier 1, or reduce the per-test compilation cost by sharing a compilation per class.

## Low

### WR-05: Generated-code handling is inconsistent across analyzers

**File:** `src/godot-game/tools/code-rules/BodyLengthAnalyzer.cs`, `ContinuationIndentAnalyzer.cs`, `LineLengthAnalyzer.cs`, `MemberOrderAnalyzer.cs`, `NamedArgumentAnalyzer.cs`, `ThisQualificationAnalyzer.cs` (now `GeneratedCodeAnalysisFlags.None`) versus `BodyCommentAnalyzer`, `LocalNewDeclarationAnalyzer`, `NullForgivingAnalyzer`, `PrimaryConstructorAnalyzer`, `RegionDirectiveAnalyzer`, `UsingOrderAnalyzer` (still `Analyze | ReportDiagnostics`)
**Issue:** The `GeneratedSyntax` and `GeneratedLayout` permits were removed, so Godot source-generator output is now relied on to be skipped by the first six and to pass the other six. This is documented in ADR 0001 ("Nine analyzers skip generated code... the other six report in generated code too"), but a Godot SDK bump that changes generated code shape (for example a `!` in a generated member) breaks the build, and the current build gives no early warning.
**Fix:** Use one policy for all analyzers, or add a test that compiles a typical Godot generated file against all fifteen.

### WR-06: `StructureOptions.HasGeneratedHeader` stops at the first leading comment

**File:** `src/godot-game/tools/code-rules/StructureOptions.cs` (`HasGeneratedHeader`)
**Issue:** The method returns on the first leading comment trivia whether or not it contains `<auto-generated`. A file that starts with `// Copyright` followed by `// <auto-generated/>` is treated as hand-written. Roslyn's own `GeneratedCodeUtilities` scans all leading comments. In practice the compiler's generated-code detection also applies, so the impact is limited to hand-marked files.
**Fix:** Continue the loop over the remaining leading trivia and return true on the first comment that contains `<auto-generated`.

### WR-07: LAN runner timing caps tripled without a root cause

**File:** `src/godot-game/tools/lan-checks/runner-fixture.cjs:41` (35000 to 90000 ms); `src/godot-game/tests/verification/FoundationLanRunnerTests.cs` (40000 to 120000 ms)
**Issue:** Measured `node --test revisions.test.cjs` takes about 35.8 s (three real git and SDK cycles: 12.1 s, 4.5 s and 19.0 s). The old 35 s cap sat right at that figure, so the raise is justified for the margin. But the DROP-MAP recorded a NEW failure (`Evidence_MalformedSubjects_AreRejected` CHILD_TIMEOUT at 35 s) that was not root-caused. A cap this much larger can hide a real slowdown, such as repeated worktree creation.
**Fix:** Add a note that the cap is 2.5x the measured time. Optionally log the measured duration so a future drift above 60 s is visible.

### WR-08: Widened setters and mutable exposure after the splits

**File:** `src/godot-game/game/foundation/session/FoundationCoordinator.cs` (`BindingId`, `Error`, `InstalledRevision`, `Session`, `Active`, `PendingPublication`); `src/godot-game/game/foundation/session/FoundationSession.cs` (`Publication`, `Intents`, `FoodRequests`)
**Issue:** Formerly `private set` members now have public or internal setters so that the extracted helper types (`FoundationPeerLink`, `SessionOpening` and the Session* partners) can write them. Any caller in the assembly can now mutate session state outside the shared `Gate` lock. No existing caller does so, but the encapsulation that earlier guaranteed lock discipline is gone.
**Fix:** Use `internal set` at most, and pass state to the helpers through narrow methods or a small interface instead of open setters.

### WR-09: Dead local in `HuntDuty.Prey()`

**File:** `src/godot-game/core/**/HuntDuty.cs` (`Prey()`)
**Issue:** `RunWorld world = _bundle.World;` is assigned and unused. It was already present before the refactor and was carried through the move.
**Fix:** Remove the local.

### WR-10: Case title and rationale text not updated for the reduced proof

**File:** `src/godot-game/tools/asset-pipeline/cases/census.cjs` (`content.native-permissions` title and rationale)
**Issue:** The text still says "Exact final ... guarded members", which no longer matches the 3-test selection. This is the documentation side of HI-01.
**Fix:** Update it together with HI-01.

## Info

### IN-01: `game/.editorconfig` no longer `root = true`

**File:** `src/godot-game/game/.editorconfig`
**Issue:** The root `[*.cs]` strict style rules and the `[*]` end-of-line and whitespace rules now reach the game project. This was intended and explains the many incidental `var` to explicit-type edits. I confirmed there are no `.gd` or tab-indented files in that folder. No action needed.

### IN-02: Asset-binding cascade simplification is consistent

**File:** `src/godot-game/tools/verification/asset-bindings.cjs`, `rebind-gates.cjs`
**Issue:** Module-hash binding, the `ac08` gate and the project-graph hash were removed together with their expected constants. No remaining references to the removed items were found outside `.planning`, `.local` and the ADR text. `refreshGuide` is a new write path that rewrites delivery guide rows from current bytes. It is guarded by the existing dirty-tree refusal.

### IN-03: Positive checks

- `FoundationAutomation.Deliver`: the DEBUG branch split into `DeliverFixture` and `DeliverPhase06` preserves the original `else if` order and conditions. `phase06-focused` now returns 0 explicitly, which the old code reached by falling out of the chain.
- `FoundationDiagnostics.Observe`: the extracted view helpers keep the same anonymous-object member names and order, so the `frames.ndjson` schema is unchanged. `RunPose` and `RunAction` replicate the original null conditions.
- `FoundationFixtureEntry` and `FoundationMenu`: the `#if DEBUG` usings fix is correct. The non-DEBUG publish path no longer references the debug-only namespaces.

---

_Reviewed: 2026-12-17_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_
