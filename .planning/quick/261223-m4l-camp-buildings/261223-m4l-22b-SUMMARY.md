---
quick_id: 261223-m4l
row: 22b
title: The inspection hub shows the new buildings, foods and tools
status: complete
requires: [row 06, row 18, row 22, row 27]
provides: [hub building samples, hub sale of four foods, corpse preview of hammer axe potatoes]
key-files:
  created:
    - src/godot-game/game/inspection/camp/CampStageFrame.cs
    - src/godot-game/game/inspection/camp/CampSiteLevel.cs
    - src/godot-game/game/inspection/camp/CampSiteSample.cs
    - src/godot-game/game/inspection/camp/CampSiteWire.cs
    - src/godot-game/game/inspection/camp/CampSiteStage.cs
    - src/godot-game/tools/asset-pipeline/camp-buildings.cjs
    - src/godot-game/tests/verification/CampHubSamples.cs
    - src/godot-game/tests/verification/CampSiteSampleTests.cs
  modified:
    - src/godot-game/game/content/ui/camp-panels.json
    - src/godot-game/game/inspection/CampLayouts.cs
    - src/godot-game/game/inspection/camp/CampChecks.cs
    - src/godot-game/game/inspection/CorpsePreview.cs
    - src/godot-game/tools/asset-pipeline/cases/ui-camp.cjs
    - src/godot-game/tools/asset-pipeline/cases/corpses.cjs
actuals:
  tokens: 211000
  tasks: 3
  commits: 5
plan_head_before: b1ef5c2c
plan_head_after: c6d81aae58297b6f2d52f207b923df4c658a8158
completed: 2026-12-25
---

# Quick task 261223-m4l, row 22b: the inspection hub follows the new items

The hub sells the four foods of the game, shows the real panels of the camp buildings in eight new states, and shows
the hammer, the axe and potatoes on a corpse and in a pile. The strict build passes on the last commit and the hash
chain is closed. **Nobody has seen the new states. No game, no C# test, no `layouts.camp` and no `appearance.*` case
ran in this row.**

| Commit | Subject |
| --- | --- |
| `1b07fb1a` | Show the four foods and the camp buildings in the hub |
| `37e55c0c` | Show the hammer, the axe and potatoes in the corpse preview |
| `31f86a90` | Keep the site panel on the hub page in a wide window |
| `3d7e9dbd` | Bind the texts and the field list to the new hub samples |
| `c6d81aae` | Close the hash chain after the hub samples |

The commit before the row is `b1ef5c2c`. `actuals.tokens` is the size of the whole diff divided by 4. The generated
text and field rows are a part of it.

## What was out of date and what changed

| Place | Before | Now |
| --- | --- | --- |
| Sale samples | three foods | four; Potatoes (IT-28) cost 1, as in `food-wildlife.json`, in the order of that file |
| Sale picture | only the 24 pixel icons | an item outside them gets the drawing of the game |
| Main tab, site panels, bench, bell, alarm sign | the hub had no sample at all | eight samples that run the panel classes of the game |
| Corpse preview, both hands | IT-02 to IT-10 | also IT-25, IT-26 and IT-28 |
| Corpse preview, piles shown on the page | the same pile twice, old weapons | `pile-000` holds hammer and axe, `pile-001` potatoes and axe; the pile beside the body is the second one |

- **The building samples run the game.** `FoundationSitePanel`, `CampMainTab`, `HudRunScene` with `HudPaneAlarm`, the
  models, the texts, the theme and the item drawings are the real ones. Only the host rows behind them are made by hand
  (`CampSiteWire`). They pass the wire checks and the readers of a guest when the hub opens the document. A press sends
  nothing. The keyboard focus stays where the hub had it.
- **One change outside the hub:** `CampMainTab` has a second constructor that takes a `CampPeopleFeed`, as
  `CampPeopleTab` got in row 22. The camp window calls it with the same values as before.
- **The 12 `site.*` samples and the 7 `rally.*` samples** show walls, towers and the main building of the older data. This
  task did not change those facts, so they stay.

### Lists that I checked and left

| List | Reason |
| --- | --- |
| `ui-identity.json` items | the registered 24 pixel icons; new items have no pixel icon |
| Inventory samples (`inventory.json`) | built on those 24 icons; no fact in them changed |
| Rig page | already lists hammer, axe and potatoes |
| Wood (IT-27) and metal scraps (IT-29) on a corpse | they have no held drawing and no hand slot (`AppearanceStateTests.Hands_NewItems_HoldOnlyThoseWithAHeldDrawing`), and a pile has only equipment slots. `zombie-loot.json` lists neither |
| Tooltip and hand tile samples | the hub has none. The bench sample shows the real tiles: Hammer with Damage 14, Axe with Damage 22. No sample shows Armor |

## The camp samples of the hub now (40)

| Index | ID | What it shows |
| --- | --- | --- |
| 0 to 8 | `people.normal`, `start`, `cash`, `crowd`, `controlled`, `pending`, `refused`, `destroyed`, `alarm` | the People tab, unchanged since row 22 |
| 9 to 12 | `sale.normal`, `empty`, `stock-changed`, `quantity` | food sale, now with potatoes (stock 9, and 0 in `empty`) |
| 13 to 24 | `site.repair-low`, `repair-high`, `repair-active`, `no-worker`, `unsafe`, `upgrade`, `build`, `locked`, `cash`, `ruin`, `complete`, `destroyed-main` | walls, tower and main building, unchanged |
| 25 to 31 | `rally.ready`, `no-target`, `insufficient`, `active`, `returning`, `cash`, `right` | rally, unchanged |
| 32 | `building.not-built` | Sawmill: an empty site. Build for 50 is on |
| 33 | `building.being-built` | Barracks: being built. Two workers, 26 of 40, health 75 of 300 |
| 34 | `building.night` | Barracks: people sleep inside. Four of ten, upgrade for 120 is on |
| 35 | `building.damaged` | Sawmill: damaged at work. Health 140 of 375, wood 23 of 40, repair is on, the upgrade needs a higher main building |
| 36 | `building.destroyed` | Sawmill: destroyed. Rebuild at tier 2 for 100 is on |
| 37 | `building.bench` | Workshop: a full queue and a master who waits. Wood 1 of 10, 14 in the stash, two products on the shelf |
| 38 | `building.main` | Main building: a calm night. Seven people inside, the bell is on, the upgrade lacks money |
| 39 | `building.alarm` | Main building: the alarm is on. The bell is off, the paid level waits, the alarm sign of the HUD |

The new samples stand under UI-18, which now lists 20 states.

## Changed check lines

| Place | Old fact | New fact | Decided by |
| --- | --- | --- | --- |
| `CampChecks` `CAMP_FOOD_ROSTER`, `CAMP_SALE_ROSTER` | 3 | 4 | potatoes are the fourth food (`food-wildlife.json`) |
| `CampChecks` `CAMP_FOOD_ID`, `CAMP_FOOD_BASELINE` | IT-08, IT-09, IT-10 | also IT-28 with price 1 | the same |
| `CampChecks` `Validate` | four surfaces | five, `building` is new | this row |
| `ui-camp.cjs` `CAMP_BASELINES` | three foods | four | potatoes |
| `ui-camp.cjs` `CAMP_SAMPLE_ROSTER`, `CAMP_DATA_SCOPE`, result | 32 samples, 4 surfaces | 40 samples, 5 surfaces | this row |
| `ui-camp.cjs` `CAMP_PEOPLE_ALARM` | only `people.alarm` has the alarm | also `building.alarm` | this row |
| `ui-camp.cjs` `CAMP_PEOPLE_PLACES` | a barracks that does not stand allows too many people | only a barracks that once stood | stricter; a building site is new here |
| `ui-camp.cjs` `PEOPLE_EXPECT_TYPE` | only the types integer and text | also `nonnegative-number`; placeholder names may have capitals | the texts of the building panels use both |
| `ui-camp.cjs` sale unit price and icon | three prices, pixel icon | IT-28 costs 1, its icon comes from `fits-a.json` | potatoes |
| `CorpsePreview` `CORPSE_BINDING_SET` | 6 files | 8, with `items-25-29.json` and `icons.svg` | rows that added the items |
| `corpses.cjs` pile icon check | pixel packs only | also the vector sheet: sheet, cell and size | the same |

New checks without an old line:

- `ui-camp.cjs`: `CAMP_SALE_FOODS`, the `building` harness block with 198 expected rows, and four fault controls
  (`missing-food`, `building-health`, `bench-ninth`, `empty-site-store`).
- `camp-buildings.cjs`: the numbers against `buildings.json`, `structures.json`, `food-wildlife.json`; the sample list,
  health, frame and bench rules.
- `corpses.cjs`: `camp-item-*` for a pile and a corpse with the new items.

## Tests

| Test | Old fact | New fact |
| --- | --- | --- |
| `CampPeopleSampleTests` | private helpers | the helpers moved to `CampHubSamples`; no fact changed |
| `CampSiteSampleTests` | new | eight states, bench, bell, the list of states, three refused faults |

`HubResourceRetentionTests` pins 26 load sites. I moved loads and added none.

## Counts and the places that pin them

- 40 samples and 5 surfaces: `ui-camp.cjs` `validateSource`. 8 building samples: there, `camp-buildings.cjs`
  `BUILDINGS`, `CampSiteSampleTests`, and UI-18 in `specs/0.1/assets-and-resources.md`.
- 4 sale samples and 4 foods: `ui-camp.cjs`, `CampChecks`, UI-17 in the same document.
- 9 People samples: unchanged.
- 5103 documented fields: unchanged. The new members are in the generated part of `docs/content/fields.md`.

## What the next rows must know

**Rows 33 and 34, case catalog and action texts (I changed none of them):**

| Place | Old text | New text |
| --- | --- | --- |
| `ui-camp.cjs` line 376 (`registerCase`), `required-cases.json` line 1022, `.planning/phases/04-asset-production/04-SCENARIOS.md` line 512 | `Project31 saved native states across four genuinely distinct compositions` | `Project40 saved native states across five genuinely distinct compositions` |
| `corpses.cjs` (`appearance.corpses`), `required-cases.json` line 1691 | `Remove and repopulate the current gear, the selected pile and the wildlife meat` | the same, and `hold the hammer, the axe and potatoes in both` |

**A choice for rows 33 and 34:** `layouts.camp` now reads `content/animation/fits-a.json`, but `catalog.cjs` does not
name it as an input. With it, `catalog.test.cjs` line 256 fails, because that test pins which cases a rig source
selects. I may not change that test here. `icons.svg` is an input, and the generator writes both files together. My
proposal: add the input and restate the pinned list for that file.

**A small gap for the packaged check:** `tests/scenarios/survivors-packaged.cjs` line 37 names the item packs that the
package must hold. Add `content/packs/items-25-29.json`; the corpse preview reads it now.

**Rows 30, 31, 32 and 35, first real runs:** `layouts.camp`, `appearance.corpses`, `appearance.crowds`,
`content.census`, `CampSiteSampleTests`, `CampPeopleSampleTests`.

- Most likely to fail first in `layouts.camp`: `building.*-place` (the panel at 808, 112, size 448 x 528), `-sign` (the
  alarm sign right of the labels) and `-focus`. They depend on the real layout, which no check of this row could see.
- `BuildingError` in the labels of a sample gives the reason when a part of the game refuses the sample.
- Look at `building.bench` and `building.alarm` with your own eyes. Look also at the size of the vector icons in a pile:
  1/8, so an axe is 24 pixels high beside a club of 18.

## Deviations

1. The plan named other buildings for some states. Built are: `not-built` and `destroyed` with the sawmill,
   `being-built` with the barracks. So a destroyed sawmill shows the line about its lost wood.
2. The commits carry `Co-Authored-By: Claude Opus 5.6`, as the session asks, not the name in the standing brief. Earlier
   rows did the same.
3. Strict builds that failed on the way: five, for line lengths, indentation, analyzer rules, one comment inside a method
   and wrong argument names in a new test. All were fixed in the code, no rule was weakened.
4. The first probe showed that the hub rows of a player away from the main building differed from the host: the host sends
   the number of people and places there too. Fixed in `CampSiteWire.AwayHeader`.

## Checks run, with result

| Check | Result |
| --- | --- |
| `basic.strict-build` on the last commit (run `6fbe9222`) | PASS 1/1 |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` |
| `row06-proof.cjs count` / `packs` / `support` / `stale` / `ids` | PASSED each |
| `row06-proof.cjs stale --base b1ef5c2c` | PASSED |
| `validateSource` of `ui-camp.cjs`, called from Node | 40 samples, 5 surfaces |
| `camp-buildings.cjs` with eight wrong documents | refused each with its own code |
| `node --test catalog.test.cjs` | 45 pass, 0 fail (one failed before I took `fits-a.json` out) |
| Harness texts of `ui-camp.cjs` (camp, map) and `corpses.cjs`, compiled in a scratch folder | 0 warnings, 0 errors each |
| Scratch probe: the 8 building samples through the compiled hub reader, the guest readers and the site and bell models, compared with the expected table | 198 of 198 rows agree; the 9 People samples are accepted; three faults are refused |

The probe is a console program in `.local/temp/261223-m4l/row22hub-probe`. It loads the built game assembly, starts no
engine and is no test run. It does not prove controls, layout, focus or pictures, and it did not check the `AlarmSign`
row, which has no model.

**Not run:** the game, any C# test, any scenario, `layouts.camp`, `appearance.corpses`, `appearance.crowds`,
`content.census`.

## Self-Check: PASSED

The created files exist, the five commits are on the branch, and the working tree holds only the plan and this summary.
