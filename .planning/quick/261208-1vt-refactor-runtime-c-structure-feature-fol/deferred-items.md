# Deferred items of quick task 261208-1vt

## From plan 01

- **Asset-pipeline guarded-host evidence parses the old policy format (latent).**
  `src/godot-game/tools/asset-pipeline/evidence.cjs` `guardedHostTuples` reads the
  `private static readonly HashSet<string> _presenters` block of `EngineAccessPolicy.cs` and expects every entry to
  start with a `src/` path literal; `src/godot-game/tools/asset-pipeline/cases/runner.cjs`
  `nativeHostExtentControls` writes fixture entries in the same path form. Since plan 01 the presenter keys live in
  `_presenterKeys` (a `string[]`) as `FullTypeName|Signature`, so both fail with `EVIDENCE_NATIVE_HOST_POLICY` or
  `EVIDENCE_NATIVE_HOST_EXTENT` if run. Neither is in `check.cjs --pr`, the verification test project or the CONTEXT
  proof set. Editing `cases/runner.cjs` changes its `moduleSha256` in the asset `required-cases.json`, so adapt both
  files to the new key format (inspection = keys starting `KingdomZombies.Inspection.`, Foundation = keys starting
  `KingdomZombies.Foundation.`) before or within the plan 29 binding chain (`asset-bindings.cjs --write`).
  **Closed (verified in plan 110):** the functions guardedHostTuples and nativeHostExtentControls no longer exist; nothing reads the old policy format.
- **`FoundationLanPermissionTests.CheckPublicTypes` wrong-path visibility negative (plan 02).** The
  `src/core/AdjacentLan.cs` / `src/multiplayer-abstractions/AdjacentLan.cs` assertion checks the R-34 visibility
  registry, which is still keyed by path in plan 01. It stays as is until plan 02 keys the registry by full type name;
  plan 02 must then rewrite it as path independence plus identity, like the engine-access negatives.
  **Resolved in plan 02** (`7d1236ad`): the unchanged source is now accepted at a moved path, and a clone of each
  public file in the adjacent namespace `<Root>.AdjacentLan` is rejected with the exact R-34 message.

## From plan 05

- **Asset-pipeline input lists scan `foundation/` one level deep (latent).** Since plan 05 only `FoundationRoot.cs`,
  `FoundationInput.cs`, `FoundationCopy.cs`, `FoundationDisplay.cs` and the two scenes sit directly in
  `src/godot-game/game/foundation/`; the other 72 files are in feature folders below it. Two asset-pipeline input lists
  still read only the top level, so they now hash 6 foundation files instead of 78:
  - `src/godot-game/tools/asset-pipeline/cases/text-data.cjs` `foundationInputs()` (`fs.readdirSync` of
    `BASE + 'foundation'`, `.cs/.tscn/.tres`), used by `nativeInputs()`;
  - `src/godot-game/tools/asset-pipeline/check.cjs` `fingerprint()` (the `src/godot-game/foundation` entry of its
    directory loop; the `inspection` entry has the same shape and becomes top-only once stage G adds inspection
    subfolders; the `.godot/mono/temp/bin/Debug` entry must stay one level deep).
  `cases/audio.cjs` `audioPreviewFiles()` already walks recursively. The `fs.cpSync` copies of the whole `foundation`
  folder (hub, world, bodies-a, text-data, check.cjs) copy subfolders. Neither list is in `check.cjs --pr`, the
  verification test project or the CONTEXT proof set; making them recursive changes the modules' `moduleSha256` in the
  asset `required-cases.json`, so do it before or within the plan 29 binding chain (`asset-bindings.cjs --write`).
  **Resolved in plan 110:** foundationInputs() and fingerprint() walk their subfolders (the Debug entry stays one level); a recursive scan hashes every foundation and inspection source.
  The gameplay-check equivalent (`tools/gameplay-checks/rendered.cjs` `validateResources`) was made recursive in plan
  05 because `FoundationRunnerTests` exercises it.
- **MTP producer pin `phase1-baseline-mtp` is stale from plan 05 on.** `docs/code/generated-callsite-adaptations.json`
  pins the SHA-256 of `src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj` (and its
  `sourceInputsSha256`); every plan that edits the linked `Compile Include` list changes it. `VerifyProducer` then
  fails before the historical replays in `EngineGeneratedTests.Check_EmittedEngineSpans_RequiresAuthenticatedOrigin`
  (and before `CURRENT_PRODUCER_INPUTS` in `FoundationPermissionTests.EventAccess_...`). Plan 29 re-pins it by hand
  (RESEARCH F7 step 2). Until then a focus run can reach the replays with a temporary, uncommitted re-pin of the two
  hashes (see the plan-05 SUMMARY).

## From plan 07

- **SCR0015 must allow a Godot signal delegate (plan 27 decision).** The structure tool's `measure` reports 320
  non-private nested types at the plan-07 start tree, one more than the inventory's 319. The extra one is
  `KingdomZombies.Proofs.LifecycleFixture+PulseEventHandler`, declared as
  `[Signal] public delegate void PulseEventHandler(int value);` inside the GodotObject type `LifecycleFixture`. The
  inventory did not count delegates (its 381 nested types are the tool's 383 minus this delegate and the private
  `FoundationCampCueState+Art+Reader`). Godot's source generator needs a `[Signal]` delegate nested in its GodotObject
  type to emit the signal, and global rule 6 keeps the generated output of `LifecycleFixture` byte-identical, so the
  delegate can be neither promoted nor made private. Plan 27's SCR0015 must therefore allow a nested delegate that
  carries `[Signal]` inside a GodotObject-derived type, for the same reason SCR0014 allows the GD0002 container case
  (a requirement of Godot's generator, not a wider allowance), and its documentation must say so. Without that
  allowance, plan 27 would face an unfixable violation; the final `measure` will keep reporting this one NESTED row
  unless plan 27 also teaches the tool the same allowance.

## Found by plan 107 (2026-12-16), not part of this task

- `asset-pipeline/scenarios.cjs` `inheritedCatalog` reads `tools/phase{1,2,3}/required-cases.json`, paths from before the workspace move; they are absent already at baseline 13a969f0. The receipt controls therefore end at `historical-inherited-copied-receipt`, and `runner.prelaunch`, `runner.selection`, `runner.prelaunch-source` and `acceptance.*` cannot run end to end. Older than this refactor; not fixed here.
