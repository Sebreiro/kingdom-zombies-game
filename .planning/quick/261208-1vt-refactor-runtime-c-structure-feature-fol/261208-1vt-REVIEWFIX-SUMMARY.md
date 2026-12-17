# Quick 261208-1vt review fix: WR-01, WR-10, HI-01

Commits: 0236eb50 (impact data, tests, case text), b2c26624 (regenerated delivery fixture catalog and pack index).

## WR-01 impact selectors

- `src/godot-game/tools/game-tests/catalog.json`: the `asset-world` impact now also names the folder `game/inspection/world/` (the file `WorldPreview.cs` stays).
- `src/godot-game/tools/game-tests/catalog.cjs`: the shared `characterInputs` (animation, bow-work, corpse rows) name the folder `game/inspection/character/`; the corpse rows also name `game/inspection/crowd/`. Folder prefixes, so later splits stay covered.
- `catalog.test.cjs`: new test `AssetCatalog_InspectionFeatureFolderChange_ReselectsItsAssetRows` (a change in `world/`, `character/` or `crowd/` reselects the asset rows). It fails on the data before the fix and passes after. `CatalogInputs_NamedPaths_ExistInTheCheckout` still passes (36/36 catalog tests).
- Not changed: the asset-pipeline case modules keep their per-run integrity fingerprint lists (for example `INPUTS` of `animation.cjs`). They are not selectors, the named files still exist, and `world.cjs`, `ui-session.cjs` and others already walk the whole `game` folder. Editing them would only widen run fingerprints and rehash the case modules.
- Not added: a generic "named C# file whose type moved" check. The split files are new classes in feature namespaces (not partials of the named class), so detecting them needs a name or folder convention list in a second file.

## WR-10 and HI-01 case text

`content.native-permissions` (kept id): title is now "Held-out content boundaries, packaged-path controls and the trait-selected content tests"; rationale, the build and discovery action, the last action and the expected text describe the census and packaged-path controls plus the discovered cases of the trait-marked tests (18 cases, strict build first). Changed in both `cases/census.cjs` and `required-cases.json`; one diagnostic label in `evidence.cjs` ("compiled selected case outcomes"). `asset-bindings.cjs --write` (clean tree) regenerated `delivery.json` and `pack-index.json`.

Not done: a discovery guard rejecting a selection smaller than the current one. Any such floor needs a typed count in a second file, or a source-derived set that shrinks together with a deleted test; the existing greater-than-zero checks stay. The reduced proof (guarded presenter permission theory removed in stage S) remains a creator decision.

## Proofs

- Node tests: asset-pipeline and game-tests `*.test.cjs`, 70/70.
- `asset-bindings.cjs --check`: PASS valid=180 (after `--write` and at HEAD).
- Asset cases PASS: source.tracer, source.tracer-failures, source.provenance, source.publication, content.native-permissions (18/18), source.case-discovery, source.packaged-expectations, acceptance.artifacts-source, text.catalog, text.compatibility, text.support-catalog, text.support-native, world.map, world.effects, world.inspector, world.replacement.
- `game-tests/check.cjs --pr`: PASS 4/4 (includes the strict build); no C# was touched.
- Doc helpers not needed: no document changed.
- Selection note: because `delivery.json` and the required-cases catalog are declared inputs of every asset row, the full selection for these two commits is 144 rows; only the listed subset was run.
