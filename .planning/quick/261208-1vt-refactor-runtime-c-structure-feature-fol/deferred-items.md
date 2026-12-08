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
- **`FoundationLanPermissionTests.CheckPublicTypes` wrong-path visibility negative (plan 02).** The
  `src/core/AdjacentLan.cs` / `src/multiplayer-abstractions/AdjacentLan.cs` assertion checks the R-34 visibility
  registry, which is still keyed by path in plan 01. It stays as is until plan 02 keys the registry by full type name;
  plan 02 must then rewrite it as path independence plus identity, like the engine-access negatives.
  **Resolved in plan 02** (`7d1236ad`): the unchanged source is now accepted at a moved path, and a clone of each
  public file in the adjacent namespace `<Root>.AdjacentLan` is rejected with the exact R-34 message.
