---
phase: 07-camp-economy-and-development
plan: "30"
subsystem: repository-bindings
status: complete
tags: [bindings, current-replay, asset-bindings, ac-08, identity-closure, mtp-pin, d-23, a-12]
requires: ["07-29"]
provides: [current producer replay for the Phase 7 game sources, MTP proof-project pin, FoundationRoot identity closure, republished field reference, asset cascade, ac-08 bindings with K=25 source stages]
affects: ["07-31"]
tech-stack:
  added: []
  patterns: [binding chain in the 06-24 order, one derivation per commit, scripted hash-only identity closure]
key-files:
  created: []
  modified:
    - docs/code/engine-generated-spans.json
    - docs/code/generated-callsite-adaptations.json
    - docs/content/fields.md
    - src/godot-game/game/content/fixtures/crowds.json
    - src/godot-game/game/content/pack-index.json
    - src/godot-game/game/content/packs/compatibility.json
    - src/godot-game/game/content/packs/delivery.json
    - src/godot-game/game/content/packs/player-identities.json
    - src/godot-game/game/content/packs/text-data.json
    - src/godot-game/game/content/packs/ui-camp.json
    - src/godot-game/game/content/packs/ui-identity.json
    - src/godot-game/game/content/packs/ui-inventory.json
    - src/godot-game/game/content/packs/ui-legacy-stash.json
    - src/godot-game/game/content/packs/ui-map-warnings.json
    - src/godot-game/tests/verification/ExemptionTests.cs
    - src/godot-game/tools/asset-pipeline/content.cjs
    - src/godot-game/tools/asset-pipeline/required-cases.json
    - src/godot-game/tools/gameplay-checks/required-cases.json
    - src/godot-game/tools/verification/required-cases.json
decisions:
  - "07-30 rebinds the Phase 7 bindings in six commits (C1-C6) after the reviewed revision 54f1965; only the 19 files_modified binding outputs and .planning/ changed after it"
  - "The phase1-baseline-mtp pin is rebound to the Phase 7 proof project (csproj a1a1131d32b8, sourceInputsSha256 2c017042b8e1); R-67.positive passes again"
  - "ac-08 now has K=25 source stages (393 checked, 710 rows); R-50.positive and rules.exemptions callerStages overallMs grew from 1236000 to 1524000"
metrics:
  started: 2026-12-02T18:12:32Z
  completed: 2026-12-02T18:30:00Z
  duration: 18 min
  tasks: 3
  files: 19
actuals:
  tokens: 593000
  tasks: 3
  commits: 6
plan_head_before: 9cd1638c32a46c26139693aff27ac0841ade4bb8
plan_head_after: 577bdd98e30e951c3828073c4403204a7f646100
---

# Phase 7 Plan 30: Binding chain rederivation Summary

**The binding chain ran once after the clean 07-29 review, in the 06-24 order: current producer replay with its registry pins, the MTP proof-project pin, the FoundationRoot identity closure with the republished field reference, the asset cascade, six new theory rows per theory, and the ac-08 bindings (K=25). All three `--check` modes pass on one HEAD, and the chain gate prints `CHAIN IN ORDER`.**

- Reviewed start revision (HEAD at plan start): `9cd1638c32a46c26139693aff27ac0841ade4bb8`. The reviewed source is 54f1965 (07-REVIEW.md). Between the two, only `.planning/` changed.
- Merge base with origin/dev: `c012a6c61a92c899384c9d49ddd3c6c96fdfa445` (as planned).
- Final HEAD before the docs commit: `577bdd98e30e951c3828073c4403204a7f646100`.
- `git diff --name-only 54f1965 HEAD -- . ':!.planning'` lists exactly the 19 files in the plan's files_modified.
- No game window, rendered group, rule suite, `--pr` or `--phase-end` run happened.

## Preflight (Task 1 step 1), beside the Planning baseline

Free space: checkout drive 84.2 GiB, user profile drive 11.6 GiB (minimums 20 and 10).

| Gate | Planning (9f1f3a8) | Expected at start | Actual at start (9cd1638) |
| --- | --- | --- | --- |
| `current-replay.cjs --check` | PASS 23 changed, 22 added | FAIL | `FAIL current-replay: currentProducerReplay differs from current sources (57 historical, 24 changed, 40 added; sourceInputsSha256 fa5b49fc8f4f4b544eb3ab5836d252b704afe6489f2cde1f3fbcc2a6bc1302b2)` |
| `asset-bindings.cjs --check` | FAIL check.cjs stale moduleSha256 | FAIL SUPPORT_SOURCE_IDENTITY | `FAIL asset-bindings: Error: SUPPORT_SOURCE_IDENTITY src/godot-game/foundation/FoundationRoot.cs` (thrown in `normalizeCurrent`, content.cjs:348) |
| `ac08-bindings.cjs --check` | PASS sourceStages=19 | FAIL | `FAIL ac08-bindings 9cd1638c32a4: 174 difference(s): missing row src/godot-game/core/RunCamp.cs \| missing row …` |
| Registry pins | REGISTRY PINS OK | STALE | `STALE REGISTRY PINS mtp csproj` (the spans file was unchanged until C1, so its pins were still equal to it) |
| MTP safety | UNSAFE links=+0 | SAFE links=+N | `MTP REBIND SAFE links=+8 surface=e076067d5288` |
| Identity | IDENTITY OK 24 18 4 DOCS true | throws IDENTITY_BINDING_SOURCE | `Error: IDENTITY_BINDING_SOURCE` |
| Support stamp only | false | false | not run before C3 (content.cjs equal to the merge base, so `false` by construction) |
| Module drift probe | check.cjs stale moduleSha256 | no module drift | `no module drift`: the c012a6c `check.cjs` drift was gone at 07-30 start (07-03 Task 4 rebound it) |
| Theory probe | 19 301 no theory difference | K C theory … lacks … | `25 393 theory Check_RepositoryStage_RequiresBoundedCompleteOriginalConjunction lacks repository-sources-19 \| … lacks repository-sources-24 \| Check_CallerStage_RequiresCompleteOriginalConjunction lacks r50-repository-sources-19 … 24 \| … lacks exempt-repository-sources-19 … 24` |
| Stale-pin gate (full) | NO STALE PINS 0 | STALE | `STALE 46 of 69`: 45 files pinned only in the verification required-cases.json (ac-08), and FoundationRoot.cs pinned in pack-index.json, ui-identity.json, content.cjs and required-cases.json |
| Stale-pin gate (Task 2 form, outside the ac-08 catalogs) | — | STALE | `STALE 1 of 69: src/godot-game/game/foundation/FoundationRoot.cs <- pack-index.json, ui-identity.json, content.cjs` |
| Chain gate | missing commit | exit 1 | not run (no commit yet) |

## Commits

| C | Hash | Subject | Files | Tool line |
| --- | --- | --- | --- | --- |
| C1 | ab89ea4 | chore(07-30): re-derive the current producer replay for the Phase 7 game sources | docs/code/engine-generated-spans.json (238/71), verification required-cases.json (2/2) | `WROTE current-replay 57 historical, 24 changed, 40 added; sourceInputsSha256 fa5b49fc8f4f4b544eb3ab5836d252b704afe6489f2cde1f3fbcc2a6bc1302b2` |
| C2 | 276f450 | fix(07-30): bind the MTP producer inventory to the Phase 7 proof project | docs/code/generated-callsite-adaptations.json (2/2), verification required-cases.json (4/4) | `MTP REBIND SAFE links=+8 surface=e076067d5288` |
| C3 | 2d4ceb1 | chore(07-30): rebind the identity closure and republish the field reference | 13 files (below) | `CLOSURE 7 rounds 13 files`; second run `CLOSURE 0 rounds 0 files` |
| C4 | 9bc78e1 | chore(07-30): rederive the asset binding cascade after the Phase 7 sources | pack-index.json (16/16), packs/delivery.json (1/1) | `WROTE src/godot-game/game/content/packs/delivery.json src/godot-game/game/content/pack-index.json` then `PASS asset-bindings modules=423 valid=180` |
| C5 | 7ea9bbc | test(07-30): add ExemptionTests theory rows for the grown ac-08 source stages | ExemptionTests.cs (18/0) | 18 added `[InlineData("(r50-\|exempt-)?repository-sources-N")]` rows, N = 19…24 |
| C6 | 577bdd9 | chore(07-30): rederive the ac-08 bindings and caller stages | gameplay-checks required-cases.json (1/1), verification required-cases.json (1242/274) | `WROTE ac08-bindings rows=710 callers=6 repositorySha256=ccbe78343137826557cb5eb92600c436860a8e34faced419d28148f802acaca3` |

### Derived values

- Replay `sourceInputsSha256`: `fa5b49fc8f4f4b544eb3ab5836d252b704afe6489f2cde1f3fbcc2a6bc1302b2`. 24 changed, 40 added. The added list: FoundationActorArt, FoundationAppearance, FoundationAppearanceAssets, FoundationCampAudio.Player, FoundationCampAudio, FoundationCampCopy.Load, FoundationCampCopy, FoundationCampCueState, FoundationCampCues, FoundationCampInteraction, FoundationCampLayout, FoundationCampProtocol, FoundationCampQuote, FoundationCampRoster, FoundationCampSites, FoundationCampWindow.Food, FoundationCampWindow.Main, FoundationCampWindow.People, FoundationCampWindow, FoundationCampWorld, FoundationCoordinator.RunWire, FoundationEquipmentProjection, FoundationHud.Live, FoundationHudState, FoundationInventoryArt, FoundationInventoryGrid, FoundationInventoryInteraction, FoundationInventoryWorkspace.External, FoundationInventoryWorkspace.Input, FoundationInventoryWorkspace.Layout, FoundationInventoryWorkspace, FoundationPublicWorld, FoundationRunFrame, FoundationRunReadback, FoundationRunView, FoundationSitePanel, FoundationSpectator, FoundationSpectatorPanel, FoundationViewInbox and FoundationWorldInput (all `src/godot-game/foundation/*.cs`, logical paths).
- Spans registry hash: `b0c4055ac014…` → `ed2b20a198e0510f4234eb4b2952787be1a85992b972ff8143faf830c4febcba` (both producer-stage `registries.spans` rows).
- Csproj hash: `5ced3273a80cf7152602e8393fc6a8250585622ff907df1a5163c8cab74afab4` → `a1a1131d32b8e963caf80c4adf8ee3cc3bd53bcf1be54f9708eab1afffb65eac`.
- MTP `sourceInputsSha256`: `571639791a2dc0e006d1e29c313b5c5efc45548599cab64d99599dce8ca17648` → `2c017042b8e12397816605c23e0caaeb1ebd6e23febd4cd893e91dcee3939c73`. Before editing, the compact `JSON.stringify(sourceInputs)` form was confirmed to reproduce the old value (`reproduced true`). The ac-08 cohort mirror took the same value.
- Calls registry hash: `a2bd41043b09…` → `dc43a4cf774f46c635e4f5d82e393476e8a4150eaf6c46eea98bbf862d15598d` (both producer-stage `registries.calls` rows and `callerAuthority`).
- ac-08: R = 710 rows, C = 393 checked, K = 25 source stages, callers 6. `repositorySha256` = `ccbe78343137826557cb5eb92600c436860a8e34faced419d28148f802acaca3` (gameplay-checks caller was `4db3e1776ebc…`). The callers' `overallMs`: R-50.positive and rules.exemptions `callerStages` 1236000 → 1524000 (+6 × 48000). No other `overallMs` changed.

### Closure (C3), first run

```
src/godot-game/tools/asset-pipeline/content.cjs: foundation/FoundationRoot.cs 23679/96e0f4c449da -> 25997/2838e869f17b x1
src/godot-game/game/content/packs/ui-identity.json: 96e0f4c449da -> 2838e869f17b x1
src/godot-game/game/content/packs/delivery.json: 6e7c5548603b -> 830767ded5a4 x1
src/godot-game/game/content/packs/player-identities.json: 6e7c5548603b -> 830767ded5a4 x1
src/godot-game/game/content/packs/ui-camp.json: 6e7c5548603b -> 830767ded5a4 x1
src/godot-game/game/content/packs/ui-inventory.json: 6e7c5548603b -> 830767ded5a4 x1
src/godot-game/game/content/packs/ui-legacy-stash.json: 6e7c5548603b -> 830767ded5a4 x1
src/godot-game/game/content/packs/ui-map-warnings.json: 6e7c5548603b -> 830767ded5a4 x1
src/godot-game/tools/asset-pipeline/required-cases.json: 6e7c5548603b -> 830767ded5a4 x1
src/godot-game/game/content/fixtures/crowds.json: 00a19d61448f -> 3196913206bb x1
src/godot-game/game/content/packs/delivery.json: f9b9ed89a053 -> 562dee8fa22e x1
src/godot-game/game/content/packs/delivery.json: bb0bd39be6f6 -> 744f55001d40 x1
src/godot-game/tools/asset-pipeline/required-cases.json: bb0bd39be6f6 -> 744f55001d40 x2
src/godot-game/game/content/packs/delivery.json: 562dee8fa22e -> 02c993f8ee8b x1
docs/content/fields.md: regenerated db8622f0a73a -> 933cf95f18b0
src/godot-game/game/content/packs/text-data.json: regenerated dd0451d6a30c -> 766f10e42c3d
src/godot-game/game/content/packs/compatibility.json: dd0451d6a30c -> 766f10e42c3d x1
src/godot-game/game/content/packs/delivery.json: dd0451d6a30c -> 766f10e42c3d x1
CLOSURE 7 rounds 13 files
```

Second run: `CLOSURE 0 rounds 0 files`, and `git status --porcelain` was unchanged. The 13 files are exactly Phase 6's closure set (`292306a`/`707837a`); every file of the set changed. Only FoundationRoot.cs differed from its pins: the FoundationInput.cs, ScaleComparison.tscn and InspectionInput.cs stamps and binding sources were current. The literals `Key.Enter or Key.Space or Key.KpEnter` (FoundationRoot.cs), `_held.Contains(item: 68)` (FoundationInput.cs) and `Keycode: Key.Escape` (InspectionInput.cs) are present. No `UNOWNED_PIN`.

Task 2 step 1 inventory: `git diff --stat c012a6c HEAD -- src/godot-game/game/content docs/content src/godot-game/tools/asset-pipeline` listed only 07-03's files (pack-index.json, packs/compatibility.json, packs/delivery.json, packs/text-data.json, text/en.json, text/expanded.json, cases/text-data.cjs, the asset required-cases.json). `docs/content/fields.md` had not changed since the merge base; C3 is its first Phase 7 change.

Gate lines after C3: `SUPPORT STAMP ONLY true`, `HASH-ONLY CLOSURE 2d4ceb1cec0a`, `IDENTITY OK 24 18 4 DOCS true`, `PROTECTED CONTENT UNCHANGED`, `NO STALE PINS OUTSIDE THE AC-08 CATALOGS 81` (after C4).

## Heavy runs

| Run | Invocation | Result |
| --- | --- | --- |
| Strict build before C1 (Task 1 step 2) | game-tests fe38ccd5-1153-48e5-a013-c79a85ba3c57 | `PASS 1/1 objective checks`. Build start 18:15:37Z; `SelfRegisteredExtensions.cs` modified 18:15:48Z (later than the start). |
| Tier-2 asset cases (Task 2 step 5), on C4 | game-tests 33a825cf-b95c-4593-bd2e-a13da3faf8db | `FAIL 3/4 objective checks`, the tolerated environment result. text.catalog PASS (asset-pipeline 2695e2ea-92bd-479d-8d4a-35b2126d3f3e); text.compatibility PASS (9495be1c-2168-4fe1-84d9-b43e61248efd); text.support-catalog PASS (d2c7344c-c0fc-4004-a10b-f982f43a3ed4); content.census FAIL `PYTHON_PIN missing C:/Users/User/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe` (c9377410-0716-45a9-bc5f-4fc8badfcae2). Recorded, not fixed. |
| Strict build before C5 (Task 3 step 1) | game-tests 54663a55-dd6a-493a-a1d7-5cb9bc0df60e | `PASS 1/1 objective checks` |
| R-67.positive check (extra, not a plan gate) | DLL `--filter-method *Scan_ActualRepository_AcceptsExactPermissions`, PHASE1_ROOT = the worktree, on 577bdd9 | Passed 1/1 (SuppressionTests). The stale `phase1-baseline-mtp` pin is rebound. |

## Final gate lines (HEAD 577bdd9)

- `PASS current-replay 57 historical, 24 changed, 40 added; sourceInputsSha256 fa5b49fc8f4f4b544eb3ab5836d252b704afe6489f2cde1f3fbcc2a6bc1302b2`
- `PASS asset-bindings modules=423 valid=180`
- `PASS ac08-bindings 577bdd98e30e rows=710 checked=393 sourceStages=25 callers=6 repositorySha256=ccbe78343137826557cb5eb92600c436860a8e34faced419d28148f802acaca3`
- `25 393 no theory difference`
- `REGISTRY PINS OK spans=ed2b20a198e0 calls=dc43a4cf774f csproj=a1a1131d32b8`
- `MTP REBIND SAFE links=+8 surface=e076067d5288`
- `IDENTITY OK 24 18 4 DOCS true`
- `SUPPORT STAMP ONLY true`
- `HASH-ONLY CLOSURE 2d4ceb1cec0a`
- `NUMSTAT OK ab89ea46239c chore(07-30): re-derive the current producer replay`, `NUMSTAT OK 276f45008636 fix(07-30): bind the MTP producer inventory`
- `REPLAY ONLY`
- `PROTECTED CONTENT UNCHANGED`
- `NO STALE PINS OUTSIDE THE AC-08 CATALOGS 83`
- `NO STALE PINS 83`
- `ALONE ab89ea46239c …`, `ALONE 276f45008636 …`, `ALONE 2d4ceb1cec0a …`, `ALONE 9bc78e1e002c …`, `ALONE 7ea9bbc76435 …`, `ALONE 577bdd98e30e …`, `CHAIN IN ORDER`
- `git status --porcelain`: nothing outside `.planning/`.

## Hand-offs received (dispositions, verbatim from the plan)

| From | Hand-off | Disposition |
| --- | --- | --- |
| 07-01, 07-06, 07-07, 07-10, 07-11, 07-12, 07-14, 07-15, 07-16, 07-17, 07-19, 07-20, 07-21, 07-22, 07-23, 07-26 | The binding chain is 07-30's; these plans run no binding writer. | Their Core C# and test classes are ac-08 sources (Task 3). Core lives in `src/godot-game/core/`, outside `src/godot-game/game`, so `current-replay.cjs` has nothing to derive for them. |
| 07-02 | Core `*.cs` and the Core csproj changed; bindings run once in 07-30. | Task 3. The Core csproj is an ac-08 `projects` entry with an unchanged path and no hash. |
| 07-03 | Rebind the new C# files, `EngineAccessPolicy.cs` and the test project through `current-replay.cjs` and `ac08-bindings.cjs`. | `FoundationCampCopy.cs` and `FoundationCampCopy.Load.cs` become added replay inputs (Task 1). The test project's new links rebind the `phase1-baseline-mtp` pin and its mirrors (Task 1, C2; 06-16 precedent). `EngineAccessPolicy.cs`, the new files and the linked-owner sets are derived by ac-08 (Task 3). |
| 07-03 text pack | 07-03 rebinds its text pack, compatibility, delivery and the asset cascade itself. | Kept. Task 2 rederives the cascade only for the later FoundationRoot changes. The text-pack carry recurs only through `--author-documentation` (`bcab8c2` form). Task 2 step 1 confirms no content file changed outside 07-03's set. |
| 07-03 finding | `asset-bindings.cjs --check` already failed on dev: `src/godot-game/tools/asset-pipeline/check.cjs stale moduleSha256`, left by c012a6c and still present at 9f1f3a8. | 07-03 Task 4 rebinds it. Task 1 records the module-drift probe at 07-30 start. If the line persists, it is recorded as pre-existing dev drift, and C4's `--write` rehashes it. |
| 07-03 finding | `asset-pipeline.content.census` fails on this machine: `PYTHON_PIN missing C:/Users/User/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`. | A known environment failure, recorded and not fixed (Task 2 step 5). The pin, the pipeline and the environment stay unchanged. Handed to 07-31's declared known failures. |
| 07-04 | `ac08-bindings.cjs --check` reports drift for the changed and new JS files (handoff rows). | Task 3. JS and JSON files are `outside-validator` rows with no ac-08 hash. Only the new paths (`phase07-inspection.cjs`, `phase07-drivers.test.cjs`) change the source set. |
| 07-05 | Rebind every changed C# file, the test project and `docs/code/engine-generated-spans.json`. | Tasks 1 and 3. |
| 07-08 | `current-replay.cjs --write` for the changed game C#. | Task 1. `FoundationNativeRegression.cs` hashes in the historical producer inventories of both `docs/code` registries are history and stay byte-identical (06-16 left the historical cohorts unchanged). The current replay carries the new bytes. |
| 07-09 | Rebind `FoundationRoot.cs` (pack-index), every changed C# file and `engine-generated-spans.json`. | Task 1 (replay), Task 2 (stamp, identity closure, field reference, cascade), Task 3. |
| 07-13 | Rebind `FoundationRoot.cs`, every changed C# file and the changed drivers. | Tasks 1–3. The changed Phase 6 drivers are `.cjs` files with no ac-08 hash. |
| 07-18, 07-24 | Every changed C# file needs `current-replay.cjs --write`. | Tasks 1 and 3. |
| 07-25 | `FoundationRoot.cs` changed: `current-replay.cjs --write`, then `asset-bindings.cjs --write` and `text-data.cjs --author-documentation`, then `ac08-bindings.cjs --write`; rebind every changed C# file. | Tasks 1–3, plus the content.cjs support stamp and the identity closure that the FoundationRoot change requires (06-21, 06-24 `292306a`/`707837a`). Camp art packs: 07-25 reads the packaged art packs and edits no content byte. Its `FoundationAppearance*.cs`, `FoundationActorArt.cs` and new presenters are replay inputs (Task 1). |
| 07-27 | `catalog.json`, both headless drivers, the driver tests and the two C# fixture files need `current-replay.cjs --write` and `ac08-bindings.cjs --write`. | `RunCombatFixture.cs` and `RunCombatFixture.Camp.cs` are Core: ac-08 only (Task 3), and the replay has nothing to derive. `Phase07ScenarioFixtureTests.cs` is ac-08 (Task 3). `catalog.json` and the drivers change only the source-set paths. |
| 07-28 | `FoundationDrawObserver.cs` needs `current-replay.cjs --write`. `catalog.json`, `phase06-rendered.cjs`, `phase06-solo.cjs`, `phase06-lan.cjs` and both new drivers need `ac08-bindings.cjs --write` last. All three `--check` modes report drift until 07-30. | Task 1 (observer) and Task 3 (new `phase07-solo.cjs` and `phase07-lan.cjs` paths). Task 3 step 3 runs all three `--check` modes green on one HEAD. |
| 07-32 | Every changed C# file needs `current-replay.cjs --write`; no gf/, content or FoundationRoot.cs file is touched. | Its Core and test files are ac-08 sources (Task 3). The replay is unaffected by 07-32. |
| 07-29 (row) | Fix-only changes to any file. | The chain derives from the reviewed HEAD generically. The closure guard (`UNOWNED_PIN`) and the stale-pin gate stop on any pin outside the known derivations. |

Outcomes: the module drift was absent at start, so C4 rehashed no module. The 07-29 SUMMARY's hand-off lists (rounds 1 to 5) are covered by the generic derivation: its changed C# files are in the replay and ac-08 results, and its catalog and driver changes are in ac-08's source set. 07-29 also required that 07-30 change only generated binding outputs; the 19-file diff against 54f1965 confirms this.

## Hand-offs to later plans (verbatim from the plan)

- **07-31 (phase end).**
  - **Known pre-existing failures.** Add `asset-pipeline.content.census` failing with `PYTHON_PIN missing C:/Users/User/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe` (environment, no pass credit). Any other case the selection runs that needs the pinned Python fails the same way: name each one by its message.
  - **Review coverage of the binding commits.** C1–C6 change non-planning files after 07-29's review. Before writing `.local/temp/phase07-review.json`, record a binding-delta check of C1–C6 in `07-REVIEW.md`, as 06-24's re-reviews did ("hash-only token diffs against recomputed values"). The evidence is this SUMMARY's gate lines: `CHAIN IN ORDER`, `HASH-ONLY CLOSURE`, `NUMSTAT OK`, `MTP REBIND SAFE`, `REGISTRY PINS OK`, `NO STALE PINS` and the three PASS lines. That way the reviewed source covers HEAD's non-planning state.
  - **Selection consequences (A-12, research Pitfall 10).** The `docs/code/` changes select `verification.rules` (ac-08.complete, R-50.positive, rules.exemptions, rules.godot-callsite-boundary), `verification.engine` (engine.generated-origin and engine.generated-boundary over both registries) and `verification.register` (ExemptionTests.cs). The pack, fields.md, delivery and pack-index changes reselect the Phase 4 asset rows, including the nine known owner-4 failures. The content.cjs change is stamp-only (`supportStampOnly`), so it does not reselect every content.cjs-tagged row. `R-50.positive` and `rules.exemptions` `overallMs` grew by 48 000 ms per new source stage. Budget for them.
  - **Repair rule.** Any later fix to a hashed file reruns this chain in the same order (replay with registry pins, MTP pin if the test project changed, stamp, closure and documentation, cascade, theory rows, ac-08), each derivation in its own commit (06-24 Deviation 5).

Additional notes for 07-31:
- The six new source stages add 288 000 ms to R-50.positive and rules.exemptions (`overallMs` 1524000 each).
- C5 (ExemptionTests.cs) is a test-file change after the review: its diff is 18 added data rows, `repository-sources-19…24` in three forms, as the binding tool's `AC08_THEORY` contract requires.
- Pre-existing environment state found at cleanup, not created by 07-30 (see Cleanup). 07-31 or the creator should resolve it.

## Cleanup

- Free space before cleanup: checkout drive 83.5 GiB, user profile drive 11.6 GiB.
- The finished asset cases created no `home`, `temp`, `cache`, `packages` or `http-cache` folders, so none were deleted. The census run's `current-publication-controls` (376 MB) and the compatibility run's `native-controller`/`native-hub` (117 MB) are report content, kept for 07-31.
- `.local/temp/07-30` (the closure script and the gate scripts) deleted with `workspace-cleanup.cjs --apply --path .local/temp/07-30`.
- No `.local/temp/build-*` folder was created during this plan (none newer than the plan start).
- All reports under `.local/runs/` are kept.
- Processes: four idle `MSBuild.dll /nodemode:1 /nodeReuse:true` nodes exist, created at 18:02Z, before this plan started (18:12Z). 07-30 did not start them and left them running.
- User `PATH`: 07-30 added no entry. It holds two pre-existing entries under this worktree, both created 2026-11-30 (their `cli-home/.dotnet` folders date from then): `…\kz-07-camp-economy-and-development\src\godot-game\tests\verification\bin\Debug\net10.0\.local\temp\cli-home\.dotnet\tools` and `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development\.local\temp\cli-home\.dotnet\tools`. The executor's attempt to remove them, as cleanup.md asks, was denied by the session's permission classifier. They remain and are reported to the orchestrator.

## Deviations from Plan

1. **[Tooling] Gate commands run from ignored script files.** The plan's `node -e` gate commands were saved verbatim under `.local/temp/07-30/g/` and run with `node <file>`, because the session sandbox refused the long inline commands. Inside these files, `require('./…')` became `require(process.cwd()+'/…')`, and the escaped `\"` in the MTP regex became `"`. The logic is unchanged. The registry-pin and MTP writes in C1 and C2 used two small scripted derivations (`setspans.cjs`, `setmtp.cjs`) that set only the named fields and write the canonical `JSON.stringify(value, null, 2) + '\n'` form. They are deleted with `.local/temp/07-30`.
2. **[Extra check] R-67.positive was run directly** from the strict-build DLL. It is not a plan gate. It confirms the orchestrator's known item: R-67 passes after C2.
3. **[Environment] User PATH entries not removed** (see Cleanup). The removal was denied by the permission system, so the plan's "PATH unchanged" check holds only in the sense that 07-30 added nothing.
4. **[Metric] actuals.tokens** is chars/4 over the realized diff (2 374 618 chars). Most of it is the regenerated gzip/base64 payloads in pack-index.json, delivery.json and text-data.json, and the verification catalog rows. The estimate of 70 000 measured the planned work, not the generated bytes.

## Known Stubs

None.

## Self-Check: PASSED

- FOUND (ancestors of HEAD): ab89ea4, 276f450, 2d4ceb1, 9bc78e1, 7ea9bbc, 577bdd9
- FOUND: .planning/phases/07-camp-economy-and-development/07-30-SUMMARY.md; every key-files path is in `git diff --name-only 54f1965 HEAD`
- `.local/temp/07-30` no longer exists
