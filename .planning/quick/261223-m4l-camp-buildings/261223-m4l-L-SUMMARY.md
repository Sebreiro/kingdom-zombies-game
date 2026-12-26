---
quick_id: 261223-m4l
row: L
title: Fix row L, people at work and the look of the clearings
status: complete
completed: 2026-12-25
plan_head_before: 046d84d4
plan_head_after: 2bb4e433
---

# 261223-m4l, fix row L: summary

Work branch `feature/261223-m4l-fix-l`, merged into the task branch, base `046d84d4`, last commit `2bb4e433`. No `.planning` file changed.

All five repairs are in. Open point: `camp.headless` gave 22 of 23 in one run. The failed case, `main-tiers`, passed alone on the same commit. The cause is described under "The failed case".

The pictures were looked at during the work and are not kept in the repository.

## Repairs

### L-01 People at work face their work (`7c0ff30e`)
- Cause: a person turned only by walking. Somebody already in reach kept the old side.
- Change: `WorkFacing` turns a person that does not walk in this step toward the target of its work. It covers building, repairing, clearing, gathering, foraging, crafting, sawing, hauling, delivering, collecting equipment, restocking and the hunter at a carcass. Controlled, waiting and idle people are not turned. The hunter's own turning during a shot is as before.
- Tests: `CampFacingTests` (new).
- Pictures: `L01-barracks-building-01.png`, `L01-workshop-building-01.png`, `L01-sawmill-building-01.png`. All three workers face the frame.

### L-02 Workers of one site stand beside each other (`a749dc0f`)
- Cause: every worker stopped at the same edge of the reach.
- Change: `WorkPlaces` gives places 0.7 u apart from the edge of the reach inward, on each side separately. A standing worker keeps its place. With no free place a worker stays where it is. Work counts from the full reach as before. Two sentences in section 17.9 of the specification.
- Limit: a step longer than one place (tests that step 1000 ms) has no places; all stop at the edge as before.
- Tests: `CampWorkPlacesTests` (new).
- Pictures: the same three. The workers overlap a little, but each one can be seen.

### L-03 The trees of the right clearings (`7c3c6e81`)
- Cause: both trees of a right clearing stood on the far side of its centre. The first worker stops 6 u before the centre.
- Change: right trunk middles are at 45.25 / 49.0, 120.25 / 124.0 and 210.25 / 214.0, with leaves. Owner is `content/world/map.json`; `config/map-sites.json`, `fields-world.json` and `docs/content/fields.md` follow.
- Larger than the brief in two points:
  1. The number `offset` of a tree now means the middle of its trunk. It was the left edge of the picture. A mirrored left edge would be -7.5 u, outside the clearing of 6 u, and the rules refuse that. The left trees did not move; only their numbers changed (-3 to 1, 2 to 4.75). The core reader now accepts parts of a unit. `world.cjs` and the inspection view use the new meaning.
  2. A tree fell to the side given by the centre of the clearing. Both right trees are now on one side of it, so the rule is now "away from the neighbour".
- Surroundings: the bush `right.berry.2` stands in front of the oak, as on the left. No fallen tree reaches a wall or tower site.
- Tests: `CampClearingTreesTests` (new): stop at most 2 u from a trunk at all six clearings with three workers, mirrored middles, direction and length of the fall.
- Pictures: `L03-right1-*`, `L03-right2-*`, `L03-right3-*`, `L03-left1-*` (untouched, chopping, falling, stumps), `sheet-L03-right1-falling.png`, `sheet-L03-right3-falling.png`, `sheet-L03-right23.png`.
- The capture copy destroyed right portals 1 and 2 at the start so that clearings 2 and 3 could be reached. The repository does not have this change.

### L-05 Markers of wall and tower sites (`ed7cfeff`)
- Cause: two empty rows under the picture of the wall marker. Under the tower marker there are two empty rows and one row with a single pixel.
- Change: `defenses.json` describes an `anchor` for each marker, as the pack of the new buildings does. The game refuses a pack without it. The signs of the new buildings did not change.
- Differs from the brief: the tower marker stands on its lowest row of stones, not on the single pixel below. With that pixel as the base the stones would still hang one row too high. The pixel is now 1 row under the ground line.
- Tests: `SiteMarkerArtTests` (new) compares the anchor with the pixels of the sheet.
- Pictures: `L05-left-wall1-tower1.png`, `L05-right-wall1-tower1.png`, `L05-left-wall2-tower2.png`, `L05-right-wall2-tower2.png`.

### L-04 HUD texts without a box (`5e3632b9`)
- Change: `HudRunScene.OpenText` gives an outline of size 5 in `StylePalette.EmptySlot` (#110f0d) in place of the 1 px shadow. It also applies to the two notices that use `OpenText`. No position changed.
- No automated test; proof by picture: `crop-L04-before.png`, `crop-L04-after.png`.

### Follow-up (`2bb4e433`)
The first run of the asset cases gave 15 of 18. `layouts.camp` and `data.remaining` pin `map.json` and `portal-assemblies.json` by checksum, and `text.catalog` compares the field reference. The pins and the reference now name the new files. No rule of these checks changed.

## Checks on `2bb4e433`

| Check | Result | Report | Time |
| --- | --- | --- | --- |
| `check.cjs --pr` | 4/4; `basic.pure` 2182 of 2182, `basic.repository` 2 of 2 | `bc6f08d8-70a9-44b7-80d7-b66d087d50d4` | 212 s |
| 18 `asset-pipeline` cases | 18/18 | `1053b119-5ecc-4e52-8c5c-1c70113fc713` | 17 min 45 s |
| `verification.pins`, `verification.docs` | 2/2 | `aaa96696-b373-4dd4-9d22-4f1d67b91dc3` | 4 min |
| `survivors.headless` | 7/7 | `ccab47e3-5cc7-4af3-a779-2a8b2411e2fb` | 2 min 19 s |
| `camp.headless` with the 3 cases of `camp.headless.lan` | **22/23**, `main-tiers` failed; LAN 3/3 | `4078e34f-39cf-45a5-a9ac-4fea02b66b05` | 13 min 18 s |
| `camp.headless.main-tiers` alone | 1/1 | `41447c6b-589c-47f9-80fa-cd16a4ec9790` | case 41 s |
| `camp-drivers.test.cjs` | 464 of 464 | log `L-drivers.txt` | 3 s |
| `asset-bindings.cjs --check` | PASS valid=180 | - | - |
| `character-rig`, `character-audio`, `interface-art`, `building-art` `--check` | 37, 7, 2, 3 files current | - | - |

The 18 cases: `data.` world, foundation, items-combat, economy, zombies, remaining; `text.` catalog, compatibility, support-catalog, support-native; `world.` map, effects, inspector, replacement; `content.census`; `buildings.main-state`; `layouts.` camp, map-warnings.

Earlier runs on `5e3632b9`: `--pr` 4/4 (`b6991672-fb55-4b77-85ff-b2f1c61932b3`), asset cases 15/18 (`a3ccd049-10d1-47ab-ac26-abc8b0f0537e`).

## The failed case
`SUBJECT_TIMEOUT back at right.wall.1`. The driver holds the right key until it sees the player between 25.5 and 27.5 u. The frames of the run show pauses of 0.8 to 1.8 s in the game at this moment (at 25.7, 27.8 and 29.8 u). The driver did not react inside the window, and the player walked on to the portal at 99 u until the 60 s ended. Another session was testing at the same time. The walk of a controlled player is not touched by this row. A driver that turns back after it passed the window would not have this weakness; I did not change it.

## Changed files
- Specification and docs: `specs/0.1/initial-spec.md`, `docs/content/fields.md`
- `src/godot-game/core/camp/`: `CampBundle.cs`, `RunCampPolicy.cs`, `definitions/CampWorldReader.cs`, `definitions/ClearingTree.cs`, `duty/BuildDuty.cs`, `duty/WorkFacing.cs` (new), `duty/WorkPlaces.cs` (new)
- `src/godot-game/game/content/`: `config/map-sites.json`, `fixtures/world-states.json`, `pack-index.json`, `packs/compatibility.json`, `packs/defenses.json`, `packs/delivery.json`, `packs/text-data.json`, `packs/ui-camp.json`, `packs/ui-map-warnings.json`, `schema/fields-foundation.json`, `schema/fields-items-combat.json`, `schema/fields-world.json`, `world/map.json`, `world/portal-assemblies.json`
- `src/godot-game/game/`: `foundation/camp/cues/CampArtCatalog.cs`, `CampArtModel.cs`, `CampArtReader.cs`, `CampArtTree.cs`, `foundation/hud/HudRunScene.cs`, `inspection/world/WorldMapScene.cs`
- `src/godot-game/tests/verification/`: `CampClearingTreesTests.cs`, `CampFacingTests.cs`, `CampWorkPlacesTests.cs`, `SiteMarkerArtTests.cs` (all new), `PlantArtTests.cs` (helpers shared, no expected value changed)
- `src/godot-game/tools/asset-pipeline/`: `cases/data-campaign.cjs`, `cases/ui-camp.cjs`, `cases/world.cjs`, `required-cases.json`

## For the final pass
- Run `camp.headless` once more on the merged commit when no other session tests.
- `HudRunScene.cs` changes in two other branches. This row changes only the body of `OpenText`.
- After the merge the checksums need a new pass if the other branch changed the specification, `map.json` or `defenses.json`.
- Not run: window cases, LAN cases with windows, `survivors.packaged`, the asset cases not listed above.
