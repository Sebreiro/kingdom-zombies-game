# Quick Task 261221-lln: Make world proportions realistic - Research

**Researched:** 2026-12-21
**Domain:** Godot 2D presentation scale (camp pixel-art sprites drawn next to vector skeletal rigs), plus a few core hit boxes
**Confidence:** HIGH for measurements and code locations (measured from the tracked atlases with the pinned Python/Pillow, code read this session); MEDIUM for the chosen per-object targets (they are discretion calls inside the CONTEXT rule)

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- Reference size: The character stays exactly as it is now and is the reference (treated as an adult of about 1.75 m). Everything else is rescaled around it. Camera framing and combat feel stay unchanged.
- Strictness: Real-world ratios with light stylizing for side-view readability: structures may be up to about 1.2x real size. Guides: a door about 1.2x character height (about 2.0-2.1 m), a storey about 2.7-3 m, a chest about knee-to-hip height (0.5-0.6 m tall, about 0.8-1.0 m wide).
- Footprint: Collision, interaction areas and spacing follow the new drawn size. Positions stay anchored (ground line and placement point unchanged); the camp layout tightens where needed. Tests that pin old sizes are updated to the new sizes.
- Scope: Every object drawn in the world: buildings and other structures, the chest and other containers, trees and props, zombies, animals, corpses, dropped items, weapons and tools in hand, projectiles. Each is measured against the character.

### Claude's Discretion
- Exact real-world target size per object, within the strictness rule above.
- Where sizes are defined (content data, code constants, generated art) and how the rescale is applied.
- Objects already within about 10% of their realistic size stay as they are.

### Deferred Ideas (OUT OF SCOPE)
- None recorded in CONTEXT.md.
</user_constraints>

## Summary

The cause is a scale mismatch between two art systems. In quick task 261219-m5e the characters became vector rigs 2.0 u tall. The camp art (buildings, chest, crates, fire, guards, animals, bushes, stumps) is still the pixel art that was sized for the D-13 scale pilot, where the survivor was **30 authored px (3.75 u)** tall. The pilot says: "30px natural adult fits35px shelter doorway" [VERIFIED: game/content/packs/scale-pilot.json `scaleDecision.survivorVisibleHeight: 30`, `rationale`]. The camp presenter still draws that art at 2 world px per authored px (16 px/u). So every pilot-calibrated object is about 1.9x too large next to the new 2 u body, and the hall door is 5 u (4.4 m). The chest is worse because its donor sprite was never to scale: 2.1 u tall, taller than the survivor.

1 u = 0.875 m, because the survivor is 257 rig px / 128 = 2.0 u = 1.75 m. Measured against that, the main hall, its chest, crates and campfire, the camp archers, both animals and their carcasses, the berry bush and the stump are outside the rule. Rigs (survivors, zombies, corpses), held items, arrows, walls, towers, trees, the fruit tree and the portal are already realistic within about 10%, or they are fantasy objects. Dropped items other than carcasses have no world sprite.

**Primary recommendation:** Apply the rescale as a **presentation-only scale table in the game layer**, a new engine-free `CampArtScale` beside `CampArtCatalog`. Each table entry is a factor that multiplies `AuthoredArtScale` per object. Draw the main building from its **component parts** (facade, crates, fire, chest at their `sourceComposition` positions) instead of the baked 160x88 composition, so the chest and props can take their own scale. Keep every site X, map coordinate, interaction radius, wall and tower collision, and guard post. The only gameplay change is the per-species animal arrow box in Core, which needs spec amendment 17.3 and the same hash cascade as r7k. Do not regenerate atlases: their recipes live in untracked external bundles, and every PNG is sha256-pinned.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Drawn size of camp art | Game presenter (`game/foundation/camp/cues/FoundationCampWorld.cs` + new `CampArtScale`) | Inspection hub (unchanged) | Sprites are built in one place: `Sprite(...)` with `Scale = facing*AuthoredArtScale` |
| Cue/label height above sites | `CampArtCatalog.TopPixels` | `FoundationCampCueState` (line 172) | Must multiply by the same factor |
| Wall/tower collision, interaction radii, site X | Content `config/map-sites.json` + Core | — | Unchanged (walls/towers keep, positions anchored) |
| Animal arrow hit box | Core `CampWildlifeResources.Box` | `HuntDuty`, `RunProjectiles` (both call `Box`) | Only gameplay geometry that must follow new drawn size |
| Rig sizes (characters, held items, arrows) | `tools/character-rig` generated scenes | `RigActor.WorldScale` | Reference; untouched |

## Measurement Table

Conversions [VERIFIED: read this session]:
- Rig: `RigNames.RigPixelsPerUnit = 128` and `RigActor.WorldScale = 0.125f`, so 16 world px per u. `ch01.tscn:8225 metadata/height = 257`.
- Camp art: `FoundationSpectator.cs:16 PixelsPerUnit = 16` and `:21 AuthoredArtScale = 2`, so 1 authored px = 2 world px = 0.125 u.
- Camera: `WorldCamera.Zoom = 2.5`.

Sizes are the visible alpha bounding box (alpha >= 128), measured from the atlas rects in `game/assets/**` with the pinned Python 3.12.14 + Pillow. In the table, `Factor` multiplies the current `AuthoredArtScale` (1 = unchanged). The ratio is drawn height / 2.0 u. The targets use the CONTEXT guides; other targets are `[ASSUMED]` real-world sizes.

| Object | Size defined at | Current visible (art px → u → m) | Ratio | Real target | Factor | New size (u / m) |
|---|---|---|---|---|---|---|
| Survivor CH-01 (reference) | rig `ch01.tscn` height 257 rig px; `RigActor.WorldScale` 0.125 | 2.01 u tall (32 world px); hit box 0.5 u wide (`RunTrajectoryContact.cs:13,16` `HeightSubunits = 2000`, `HalfWidthSubunits = 250`) | 1.00 | 1.75 m | keep | 2.0 u / 1.75 m |
| Zombies CH-02..CH-08, humanoid corpses | rig scenes, heights 241.52-276.906 rig px | 1.89-2.16 u | 0.94-1.08 | 1.65-1.9 m | keep | — |
| Held items (rig wardrobe `tools/character-rig/lib/wardrobe.cjs:295-353`) | rig px boxes | knife 0.37 u, club 0.70, machete 0.73, bat 0.85, bow 1.38, hammer 0.52, axe 0.64, meat 0.29 | — | 0.3-1.5 m | keep | — |
| Arrow projectile | `arrow.svg` width 94, `FoundationAppearance.cs` Sprite scale 0.125 | 0.73 u (0.64 m) | — | 0.7-0.8 m | keep | — |
| **Main hall tier 2/3** (`tier-2/3-intact` etc., wood/metal facade 128x62) | `packs/main-buildings.json` parts, `FoundationCampWorld.ProjectSite` | 149x72 px → 18.6 x 9.0 u (16.3 x 7.9 m); door ~22x40 px → 2.75 x 5.0 u (4.4 m) | 4.5 | door 2.0-2.2 m, storey ~2.6 m + roof | **0.5** | 9.3 x 4.5 u (8.2 x 3.9 m); door 2.5 u (2.19 m) |
| Main construction frames `main-1..3-frame(-damaged)` | `packs/defenses.json` | 158x88 → 19.75 x 11 u | 5.5 | as hall | **0.5** | 9.9 x 5.5 u |
| Main rubble (defeated: wood/metal-rubble) | main-buildings parts | 122x12 → 15.3 x 1.5 u | — | as hall | **0.5** | 7.6 x 0.75 u |
| Scaffold overlay (repair/upgrade) | `scaffold` 29x16, `FoundationCampWorld.cs:175-182` | 3.6 x 2.0 u (1.75 m tall trestle) | 1.0 | ~0.9 m | **0.5** | 1.8 x 1.0 u |
| **Chest / stash** `chest-closed` (`chest-open`) | main-buildings part; baked into tier compositions at `sourceComposition.chest [130,68]` | 19x17 px → 2.38 x 2.12 u (2.08 x 1.86 m) | **1.06** | 0.5-0.6 m tall, 0.8-1.0 m wide | **0.35** | 0.83 x 0.74 u (0.73 x 0.65 m); open 0.53 u tall |
| Crates `boxes` (tier 1-3) | part 28x19, `sourceComposition.boxes [2,68]` / tier-1 facade at `[4,68]` | 3.5 x 2.38 u (3.1 x 2.1 m) | 1.19 | crate stack ~0.7 m | **0.35** | 1.23 x 0.83 u (1.07 x 0.73 m) |
| Campfire `fire` | part 30x12, `sourceComposition.fire [63,72]` | 3.75 x 1.5 u (3.3 x 1.3 m) | 0.75 | ring ~1.1 m, flames ~0.5 m | **0.35** | 1.31 x 0.53 u (1.15 x 0.46 m) |
| Tier-1 main (crates + fire + chest, no house) | `tier-1-*` compositions 147x19 | as above | — | props | **0.35** per prop | as above |
| Walls 1/2/3 (+frames, ruins) | `packs/defenses.json`; collision `config/map-sites.json` `collisionRect [-2,-5,4,5]` | 4.0x3.9 u (3.4 m) / 3.6x4.9 u (4.3 m) / 6x6 u (5.25 m) | 1.9-3.0 | palisade 3-4 m (1.2x → 4.8 m) | keep (wall-3 is 9% over) | — |
| Towers 1/2/3 (+frames) | defenses; collision `[-1,-6,2,6]` | 5x5.5 u (4.8 m) / 9x8 u (7 m) / 12x10 u (8.75 m) | 2.75-5 | watch platform 5-8 m (1.2x → 9.6 m) | keep | — |
| Site markers `site-wall`/`site-tower` | defenses | 4x1 u / 7x2.5 u | — | ground marker | keep | — |
| **Camp archers** (`guards.json` torso/arms 0-4) | `FoundationCampWorld.ProjectGuard` | 15x21 px → 1.9 x 2.62 u (2.3 m) | 1.31 | 1.75 m | **0.75** | 1.97 u (1.72 m) |
| Oak / birch trees (trunk + leaves map nodes) | `world/map.json` native nodes (leaves top -148 / -134 map px), `packs/world.json` | oak 18.5 u (16.2 m), trunk base 14 px = 1.75 u; birch 16.75 u (14.7 m) | 8-9 | mature oak/birch 15-25 m | keep | — |
| **Stump** (`stump`, `stump-birch`) | world part 25x16, `DrawTree` | 3.1 x 2.0 u (2.7 x 1.75 m) | 1.0 | cut stump 0.5-0.8 m | **0.5** | 1.56 x 1.0 u (1.37 x 0.88 m) |
| Tree mark | `tree-mark` 6x8 at y = -48 art px (`FoundationCampWorld.cs:248`) | 0.75 x 1 u, 6 u above ground | — | cue icon | keep size; optional: lower to ~1.5 u | — |
| **Berry bush** base + 4 stock layers | map.json nodes (`left.berry.1.base` at `[-95,-20]`) | 30x19 px → 3.75 x 2.38 u (3.3 x 2.1 m) | 1.19 | 1-1.5 m | **0.625** | 2.34 x 1.48 u (2.05 x 1.3 m) |
| Fruit tree base + stock | map.json nodes | 73x80 → 9.1 x 10 u (8 x 8.75 m) | 5.0 | 5-7 m (1.2x → 8.4 m) | keep (within ~5%) | — |
| Portal back/front | map.json nodes; `map-sites.json` `projectileRect [-1,-9,2,9]` | 45x67 → 5.6 x 8.4 u (4.9 x 7.3 m) | 4.2 | fantasy, no real counterpart | keep (see Open Questions) | — |
| **Rabbit** living (`common.r.9243`; walk `common.r.10160`..) | `CampArtReader.cs:290`, `packs/common.json` | 10x14 px → 1.25 x 1.75 u (1.1 x 1.5 m) | 0.88 | ~0.35-0.4 m sitting with ears | **0.25** | 0.31 x 0.44 u (0.27 x 0.38 m) |
| **Deer** living (`common.r.9140` eat, walk 31x29, run 28-29x29-31) | `CampArtReader.cs:291`, common.json | 31x29 → 3.9 x 3.6 u (3.4 x 3.2 m) | 1.81 | ~2.0 m incl. head/antlers, 2 m long | **0.625** | 2.4 x 2.3 u (2.1 x 2.0 m) |
| Rabbit carcass `common.r.9577` | `corpses-wildlife.json endpoints.rabbit` | 16x5 → 2.0 x 0.62 u | — | 0.4 m long | **0.25** | 0.5 x 0.16 u |
| Deer carcass `common.r.10791` | `endpoints.deer` | 27x10 → 3.4 x 1.25 u | — | 1.8 m long | **0.625** | 2.1 x 0.78 u |
| Dropped items (non-carcass loot) | — | not drawn in the world (`ProjectCarcass` draws only `carcass.*` Pile rows) | — | — | n/a | — |
| Terrain/dressing (hill, cliff, rocks, log, grass, cloud) | map.json native | not drawn by the in-game presenter (hub world preview only) | — | — | out of scope | — |
| Placeholder `Building` polygon | `FoundationWorld.tscn` 96x64 px, door 16x24 px | hidden whenever a Main row is drawn (`FoundationCampWorld.cs:72-75`) | — | — | keep | — |

The factors keep every object at least 1.25 screen px per authored px: factor x 2 x zoom 2.5 is 2.5, 1.75, 3.75, 1.25 and 3.125. With `TextureFilter.Nearest` and the 1280x720 base (`stretch/mode="canvas_items"`), no art pixel is skipped. Columns can come out uneven, but the main building is already drawn at a non-integer screen scale today (2 x 2.5 = 5 is integer, 1 x 2.5 is not).

## Derived Geometry: what follows automatically and what needs an edit

| Item | Source | Follows automatically? |
|---|---|---|
| Sprite size and anchor of every camp part | `FoundationCampWorld.Sprite()` (`Scale = new Vector2(facing*scale, scale)`, scale = `AuthoredArtScale`) plus anchor offsets `-part.AnchorX * scale` (`:164-165`), `DrawCommon` offsets (`:394-395`), `DrawNodes` node positions (`:382`), `DrawTree` pivot (`:225-230`), guard anchor (`:364-365`) | **No.** Pass a per-object factor to `Sprite` and multiply the same factor into each anchor offset, so the bottom-centre ground contact stays on `Scene.Ground` (540). |
| Map-node groups (plants, portal) | node positions are **absolute map px** (`node.X * scale`), and the group sits at `scene.Local(0)` | **No.** Scale offsets about a pivot. Use the base node's bottom-centre, or the plant `x` from map-sites x 8. |
| Label/cue top above a site | `CampArtCatalog.TopPixels` = rect height x `AuthoredArtScale` (`:90-102`), used by `FoundationCampCueState.cs:172` | **No.** Multiply by the factor; for Main use the composed height. |
| Main guard posts (tier 3) | Core `GuardGeometry.MainMounts` (attachments `[-30,40]`,`[146,40]` x 125 subunits/px gives ±11 u) and Game `CampArtCatalog.Post` (`MainHeight = 88`, `±11_000`) | They stay anchored, so no change is required. The hall now ends at ±4.65 u, so the archers stand 6 u up in the air at ±11 u. **Recommend** drawing the `tower-1` defenses part under each main post. This is presentation only and matches Core's model: "Each attachment is a platform of the profile-tier tower frame". |
| Stash reach | `config/inventory.json` `mainBuildingUnits: 4` (also saved in snapshots: `SnapshotRangesData.StashUnits`) | **Keep.** The new hall half-width is 4.65 u. The chest at composition x 130 lands at +3.8 u at factor 0.5, inside the 4 u reach. Today it is drawn at +7.7 u, outside the reach. |
| Plant/wall/tower `interactionRadius` 3 u, clearing `extent` 6 u, rally offsets | map-sites.json | **Keep.** Positions are anchored and each radius is already within the drawn width. |
| Wall/tower `collisionRect`, portal blocker/projectile rect, defense arrow box 2.5 u | map-sites.json, Core | **Keep.** These objects keep their size. |
| Animal arrow box | Core `CampWildlifeResources.cs:20,23`: `AnimalHalfWidthSubunits = 250`, `AnimalHeightSubunits = 1000`, one box for both species; `Box()` is the only source, called by `HuntDuty.cs:116` and `RunProjectiles.cs:262` | **Edit.** Make it per species: rabbit ±0.2 u x 0.4 u, deer ±1.0 u x 1.6 u `[ASSUMED]`. Hunters aim at the box centre automatically. |
| Seat layout | `packs/camp-access.json` seats: "Inspection samples; no gameplay" | Not used by the game, so no change. |

## Tests, Contracts, Hashes and Docs That Pin Sizes

- **Unaffected if walls, towers and posts keep:**
  - `Phase07WorldCueTests.cs:122-123` (wall/tower `TopPixels == height * 2`), `:474-476` (tower post height, main posts ±11 000).
  - `Phase07AttachmentTests.cs:37-38,103` (±11 000).
  - `Phase07CampDefinitionsTests.cs:335` (attachments `-30,40`/`146,40`).
  - asset-pipeline `cases/main-buildings.cjs` `BUILDING_GUARD_INDEPENDENT` (pins attachment positions; also fingerprints `inspection/BuildingPreview.cs`, `main-assemblies.json`, `camp-access.json`, `BuildingPresentationTests.cs`). Leave those files alone and the case stays green.
- **Will change:**
  - `Phase07WildlifeTests.cs:736` (`ShouldBeInRange(0, AnimalHeightSubunits)`) and `:806` (aims at `AnimalHeightSubunits / 2`). Move both to the per-species box.
  - Add new pure tests for the scale table and for the composed main building (see Validation).
- **Spec:** `specs/0.1/initial-spec.md` §17.1 says "Buildings, the map, wildlife... keep their pixel art", and §17.2 says "An animal's arrow box stays 1 u tall". Add **§17.3 Realistic world proportions** (requested by the creator). It changes the drawn scale of the listed objects and the animal box, and keeps camera and positions.
- **Hash cascade (r7k precedent)** [CITED: `.planning/quick/261220-r7k-rig-followups/261220-r7k-SUMMARY.md:72`]:
  - Changing the spec bytes changes the sha that `content/schema/fields-foundation.json` and `fields-items-combat.json` pin. Verified this session: both files contain the current `initial-spec.md` sha256 `f730a55d…`.
  - In r7k this then required refreshing `packs/text-data.json`, `packs/delivery.json`, `packs/compatibility.json` and `content/pack-index.json` (sha256 and `bytes`).
  - After that, check with `node src/godot-game/tools/verification/asset-bindings.cjs --check` and `node src/godot-game/tools/verification/check.cjs --group pins`.
  - With the recommended approach, **no content JSON other than this cascade changes.** Every factor lives in game code.
- **Docs:** `specs/0.1/assets-and-resources.md:168` lists donor sample dimensions only, so it needs no change. The `FoundationSpectator.AuthoredArtScale` summary ("Integer scale…") stays true as the base scale.

## Common Pitfalls

1. **The chest is baked into the hall image.** `tier-N-*` compositions (160x88) contain the facade, crates, fire and chest. The chest overlaps the facade at x 130-144, y 68-78, so it cannot be cropped out. Compose at runtime from the parts named in each tier's `sourceComposition` (`facade`, `position`, `fire`, `chest`, `boxes`) and the state variants:
   - facade: `{wood|metal|boxes}`, `-damage-light`, `-damage-heavy` and `-rubble`
   - crates: `boxes` and `boxes-*`
   - chest: `chest-closed`

   Positions are scaled by the hall factor about the bottom-centre anchor (80,88). Each prop is then drawn at its own factor and anchored at its own bottom-centre. Before relying on the state-to-part mapping, check it once (scratch, pinned Python) by recomposing at factor 1 and comparing with each baked composition. The defeated state shows rubble plus a fragment.
2. **File-size analyzer.** `FoundationCampWorld.cs` is at exactly 500 lines, and SCR0013 allows at most 500 newlines per file and per type; SCR0006 allows at most 60 lines per member body. Put the scale table and the main-building composer in **new files** (for example `CampArtScale.cs` and `CampMainComposition.cs`), and use named arguments (analyzer).
3. **Ground line.** Every offset that is multiplied by `AuthoredArtScale` today must use the same factor as the sprite. Otherwise the feet or base float or sink. The ground is `CampCueStyle.GroundScreenY = 540`.
4. **Absolute map-node positions.** Plant and portal nodes are stored in absolute map px. Scaling them about `scene.Local(0)` would move the bush toward x = 0, so scale about the plant's own pivot.
5. **Guards above a smaller hall.** At tier 3 the hall is now shorter than the archers' 6 u post. Without a platform they visibly float (see Derived Geometry).
6. **LAN and save.** All drawing is local presentation; peers are version-locked. Snapshots store `StashUnits` (unchanged) but no art size or animal box, so saves stay compatible. The animal box is host Core logic, so guests just see results.
7. **Inspection hub must remain.** Do not change `inspection/BuildingPreview.cs`, `WorldPreview`, or `ScaleComparison.tscn`. They inspect authored art, and the asset-pipeline fingerprints pin them.
8. **Engine defects** (`docs/workflow/engine-defects.md`): the Windows editor import race, the item-preview managed handle and the hub exit texture leak. None is triggered by this change. Do not create new `AtlasTexture`/`ImageTexture` per frame: reuse `_assets.Part(...)` the way the presenter already does, because the hub-exit leak was caused by textures left to the finalizer.
9. **Nearest filtering at small factors.** Keep every factor at or above 0.2 (at least 1 screen px per art px at 1280x720 with zoom 2.5).

## Cheapest Reliable Visual Check

- **Pure, no window:**
  - A new `WorldProportionTests` (tests/verification) reads the packaged rects through `CampArtCatalog` and the new `CampArtScale`. It asserts each object's drawn height in u against the target band above, and that the composed hall door is no taller than 2.4 m.
  - It also checks that the composed main building keeps its bottom at y = 0 and the chest inside the 4 u stash reach.
  - This proves the numbers without Godot.
- **Rendered (no export build, runs the project in the pinned Godot):**
  - Run these cases from `tools/game-tests/catalog.json`: `phase07.solo.main` (upgrade the main building to tier 3, i.e. hall tiers and the tier-3 archers), `phase07.solo.window` (main building and stash), `phase07.solo.sites` (trees, stumps, wall frame), `phase07.solo.repairs` (tower archer) and `phase06.solo.world`.
  - Command: `node src/godot-game/tools/game-tests/check.cjs --case <id> --review FILE` (`--review` is required for rendered selections, per the runner usage text).
  - The runner's `capture()` writes `capture-N.png` checkpoints under `.local/runs/`, which can be viewed with the image reader.
  - Per `docs/workflow/local-testing.md` (phase workflow step 1), run them once at the end, after code review, not per task. Builds stay on request only.

## Project Constraints (from AGENTS.md and linked docs)

- Phase branch/PR rules (`docs/workflow/ai-collaboration.md`), workspace cleanup at task end (`docs/workflow/cleanup.md`), and unattended-decisions in `/gsd-autonomous`.
- Analyzers are the rule authority: named arguments, at most 60-line bodies, at most 500-line files and types, complexity limits, and banned symbols.
- Tests may read only tracked files, their own outputs and documented setup (`local-testing.md#test-inputs-on-a-fresh-clone`).
- The memory notes: keep the inspection hub, builds only on request, build after each plan, and run the full tests once at final review.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | Real sizes used as targets: palisade 3-4 m, watchtower 5-8 m, oak/birch 15-25 m, fruit tree 5-7 m, berry bush 1-1.5 m, sitting rabbit 0.35-0.4 m, deer ~2 m to the head, crate stack ~0.7 m, campfire ~1.1 m, stump 0.5-0.8 m | Table | A factor may be off by about 20%; adjust after the visual check |
| A2 | Per-species animal boxes: rabbit ±0.2 x 0.4 u, deer ±1.0 x 1.6 u | Derived Geometry | Hunting hit rate changes; needs creator acceptance (spec 17.3) |
| A3 | The state-to-part mapping of the main composition (facade/boxes variants, chest unchanged in damage, rubble + fragment when defeated) is read from the atlas image and the part names, not from the untracked recipe `recipes/build-main.py` | Pitfall 1 | The composed building differs from the baked one; verify by recomposing at factor 1 |
| A4 | The visible door opening of the facade is about 22x40 authored px (read from an 8 px grid overlay) | Table | The hall factor might be 0.45-0.55 instead of 0.5 |

## Open Questions

1. **Portal (7.3 m tall).** It has no real-world counterpart, and shrinking it means changing `projectileRect` height 9 u in `map-sites.json`, with a content hash cascade. Recommendation: keep it. If the creator wants it smaller, use factor 0.6 and a `projectileRect` height of 5 u.
2. **"Camp layout tightens where needed".** With positions anchored and walls and towers unchanged, nothing has to move. The gaps between the hall (±4.65 u) and the first tower/wall (±21/±25 u) simply grow. Recommendation: move nothing. Tightening would change map-sites X values, test pins and the cascade.
3. **Tier-3 main archers.** Drawing a `tower-1` platform under each post is recommended. The alternative is to accept floating archers, which already float slightly today.

## Validation Architecture

| Property | Value |
|---|---|
| Framework | xUnit + Shouldly in `src/godot-game/tests/verification` (runner `tools/verification/check.cjs`, cases carry `[Trait("Case")]`/`[Trait("Group")]`) |
| Quick run | `node src/godot-game/tools/verification/check.cjs --case <new case id>` |
| Full suite | `node src/godot-game/tools/game-tests/check.cjs --pr`, plus the rendered cases above once at the end |

Wave 0 gaps:
- `WorldProportionTests.cs`: a new case for the factor bands, ground anchoring, chest within stash reach and the composed hall height. Register it in the catalog group and raise `FLOORS` if the group's case count rises.
- Wildlife box test update: `Phase07WildlifeTests.cs:736,806`.

## Security Domain

No authentication, input-validation, cryptography or network-protocol change. The change is presentation constants and one host-side hit-box constant. ASVS V5 does not apply (no new external input). STRIDE: no new trust boundary.

## Environment Availability

| Dependency | Available | Note |
|---|---|---|
| Pinned Python 3.12.14 + Pillow 13.0.0 | yes, `D:/Work/Games/KingdomZombies/.local/tools/python/3.12.14/python/python.exe` | Used for these measurements and for the optional recomposition check |
| Node (shared) | yes | runners |
| Godot 4.7.2 via `KZ_GODOT` | not probed | needed only for the rendered cases |

## Sources

- Code and content read this session: `FoundationCampWorld.cs`, `CampArtCatalog.cs`, `CampArtModel.cs:108-141`, `RigActor.cs`, `RigNames.cs`, `FoundationSpectator.cs`, `RunTrajectoryContact.cs:8-20`, `CampWildlifeResources.cs:14-25,77-85`, `GuardGeometry.cs`, `FoundationWorld.tscn`, `packs/main-buildings.json`, `defenses.json`, `world.json`, `guards.json`, `common.json`, `corpses-wildlife.json`, `scale-pilot.json`, `camp-access.json`, `world/map.json`, `config/map-sites.json`, `config/inventory.json`, `specs/0.1/initial-spec.md` §17.
- Measurements: scratch scripts with the pinned Python over `game/assets/buildings/main-tiers.png`, `defenses.png`, `world/environment.png`, `common/donor-kit.png` (not kept in the repo).
- r7k summary and diff (`65b98bd8`) for the hash cascade.

**Valid until:** the next change to the camp art packs, the rig height or `WorldCamera.Zoom`.
