---
phase: 261223-m4l-camp-buildings
plan: 16b
subsystem: building-pictures
tags: [building-art, character-rig, picture-polish, hash-chain, saw-animation]

requires:
  - "Row 16 tasks 1 and 2: the generator building-art, the sheet, the pack, CampBuildingReader"
  - "Row 04: the rig generator and the finding of issue 45"
  - "Row 06: the closure walk and the helpers row06-pins.cjs and row06-proof.cjs"
provides:
  - "Building pictures painted with ramps of near shades (59 colours), larger sign boards, a bunk window on the barracks"
  - "The sawmill at work in 8 frames with a stroke of 12, 14 and 15 pixels, a drive wheel and dust"
  - "The pack camp-buildings with 69 parts; the sawmill 54, 58 and 58 pixels wide"
  - "A lineup page with the real neighbours in the draw order of the game, and a page at game size"
  - "The nine small details of the character pictures drawn (issue 45)"
  - "The closed hash chain: asset-bindings valid=180, no stale pin"
affects: [row 16 task 3, row 17 (saw sound and frame times), row 30 (BuildingArtTests), row 35 (first look in the game), the master plan line that says four working frames]

actuals:
  tokens: 464214
  tasks: 3
  commits: 6
plan_head_before: 9002a732d5c87c2b76c7e958a4499d93eecf8d91
plan_head_after: 0cbacc32edd27c35f1dc7cf983c82f49298fa6a2

key-files:
  created:
    - src/godot-game/tools/building-art/lib/sawmill.cjs
  modified:
    - src/godot-game/tools/building-art/lib/pieces.cjs
    - src/godot-game/tools/building-art/lib/buildings.cjs
    - src/godot-game/tools/building-art/lib/states.cjs
    - src/godot-game/tools/building-art/lib/preview.cjs
    - src/godot-game/tools/building-art/generate.test.cjs
    - src/godot-game/tools/building-art/docs/README.md
    - src/godot-game/game/assets/buildings/camp-buildings.svg
    - src/godot-game/game/content/packs/camp-buildings.json
    - src/godot-game/tools/character-rig/lib/draw.cjs
    - src/godot-game/tools/character-rig/lib/figure.cjs
    - src/godot-game/tools/character-rig/lib/wardrobe.cjs
    - src/godot-game/game/assets/characters/rig/ch01.svg to ch08.svg, icons.svg
    - src/godot-game/game/content/packs/bodies-a.json, bodies-b.json, bodies-c.json, items-25-29.json
    - src/godot-game/game/content/animation/bow.json, fits-a.json, locomotion-melee.json
    - docs/content/fields.md
    - src/godot-game/game/content/packs/text-data.json, compatibility.json, delivery.json
    - src/godot-game/game/content/pack-index.json
    - src/godot-game/tools/asset-pipeline/required-cases.json

requirements-completed: []
requirements-addressed: [CHAR-01, BUILD-01]

completed: 2026-12-24
status: complete
---

# Quick task 261223-m4l, row 16b: Picture polish Summary

**The building pictures are painted again with grain, shadow and light in 59 colours, the three sign boards are larger and name the building, the sawmill works in eight frames with a saw stroke of 12 to 15 pixels, a turning drive wheel and dust, and the nine small details of the character pictures that were never drawn are drawn. The hash chain is closed (`valid=180`, no stale pin) and the strict build passes on the last commit. No test ran and the game was not started: the pictures were seen in a browser, not in the game.**

## What was built

Base of the row: `9002a732`. Not pushed. Nothing under `.planning/` or `.local/` was committed. The planning files of the orchestrator were not touched.

| # | Commit | Subject |
| --- | --- | --- |
| 1 | `a56fadf1` | Paint the camp buildings as rich as the main building and make the saw work |
| 2 | `38d2fb0a` | Rebind the content index after the polished building pictures |
| 3 | `0d7be620` | Draw the nine small details of the character pictures (issue 45) |
| 4 | `ee06d15f` | Rebind the content index after the character details |
| 5 | `247d73cb` | Make light damage of a camp building show at game size |
| 6 | `0cbacc32` | Rebind the content index after the light damage pictures |

`git diff --shortstat 9002a732 HEAD`: 34 files changed, 3042 insertions, 1371 deletions. No C# file changed.

### Task 1: the building pictures

All changes are in the generator `src/godot-game/tools/building-art/`; the sheet and the pack are its output.

**Shading.** The palette has ramps from dark to light for wood (11 tones), stone, metal, fresh wood, brick and the cloth of the beds. A piece is drawn in the middle tones; then single pixels move along the ramp:

- grain streaks on every plank (down the plank) and every log (along the log), from the number source with a fixed seed;
- a lit edge and a shaded edge on every plank, log, post and beam; knots;
- a shadow of three rows under every eave and awning;
- wood three steps darker toward the ground;
- the light of a lantern and of the forge on the wall around it;
- roof sheets with a groove, a rise and a ridge that lean away from the roof middle, a lit line under the upper edge and a dark row over the lower edge;
- field stones with a lit top and a dark foot, each with its own tone; bricks each with its own tone;
- the barracks shows the cut ends of its logs at both corners.

Colours in a level picture, counted with `.local/temp/261223-m4l/row16b-colours.cjs`:

| Picture | Before | After |
| --- | --- | --- |
| barracks 1, 2, 3 | 15, 16, 19 | 38, 39, 48 |
| sawmill 1, 2, 3 | 18, 18, 16 | 35, 35, 31 |
| workshop 1 | 19 | 42 |
| the whole sheet | 23 | 59 |
| main building, facade `wood` (level 2), 128 by 62 | 3088 exact colours; 180 when each channel is rounded to 32 steps | the same |
| main building, facade `metal` (level 3) | 3606 exact; 293 rounded | the same |

The main building is a painted picture with soft colour steps, so its count stays far higher. On the family page the two no longer look like two styles (see "What is still weak" for the rest of the gap). The self-test now asks for at least 30 colours in every level picture.

**Signs.** The boards are 17 by 12 (bed), 17 by 10 (saw) and 15 by 14 (hammer) pixels; before they were 11 by 8. The bed has a tall headboard, a white pillow, a red blanket with a fold and a footboard. The saw is a hand saw with a handle and teeth on a slanted lower edge. The hammer is drawn at a slant with a head three pixels thick on a handle two pixels thick. Where the board is:

- barracks 1 and 2: the board stands on the roof over the door, because a door as high as a survivor leaves no wall over it. The pictures are 10 pixels higher for it. Barracks 3: on the upper floor over the door.
- sawmill: on the plank wall right of the bay. Workshop: on the wall between the awning and the chimney.
- the same board stands on a post of the site marker and lies in the ruin.

The buildings say their kind a second time: the barracks shows a bunk bed with two pillows, a red and a blue blanket through a wide opening; the workshop has a tool rack with a rope coil, a hammer and an axe, an anvil and a lit forge; the sawmill shows its saw and its drive wheel.

**The saw at work.** Eight working frames for each sawmill level (before: four). One pass is one turn of the drive wheel and one stroke down and up.

| Level | Bay (working frame size) | Anchor of a working frame | Stroke of the saw frame |
| --- | --- | --- | --- |
| 1 | 26 by 30 | (23, 30) | 12 pixels |
| 2 | 28 by 32 | (25, 32) | 14 pixels |
| 3 | 28 by 34 | (23, 34) | 15 pixels |

- Frame 0: the saw frame at the top (the start of the cut; the saw sound starts here). Frames 1 to 4: down to the log; dust sprays from the cut and falls under the bench. Frames 5 to 7: up again; the dust sinks and the pile under the bench settles.
- The way up passes the same places as the way down, so the pass is a loop without a jump. The self-test proves it, and it proves the stroke of at least 10 pixels, frame 0 at the top, and that the drive wheel stands differently in every frame.
- Three things move: the pale top bar of the saw frame (11 pixels wide, 3 high) on the dark bay, the drive wheel of 11 pixels whose spokes change between upright and slanted and whose yellow crank pin goes once around with a rod to the saw frame, and the dust.
- The saw at rest stands as in frame 1, with no dust in the air.

**Everything else that was fixed.**

- Light damage did not show at game size. It now has holes in the roof with the dark loft in them, a bite out of one roof end that changes the outline, wider breaks and the marks of claws (commit 5).
- The ruin of the sawmill keeps the drive wheel and the ruin of the workshop keeps the stump of the chimney, so a ruin shows what it was. All ruins carry the larger sign.
- The leaning post of heavy damage falls across the door of the barracks and across the workbench of the workshop, not across the sign. On the sawmill it still crosses the left part of the sign; the open bay says the kind there.
- The marker of an unbuilt site is 16 to 20 pixels high (before 12): the large sign board on a post, stakes with a red rag, a rope.
- The tool rack of the workshop read as the letters T, F, K. It now shows a rope coil, a hammer and an axe.
- The windows of the upper floor of barracks 3, the door (frame, planks, battens with bolts, handle) and the lantern (larger, with its light on the wall) are drawn again.

**Preview pages.** `lineup.svg` reads the real neighbours from their packs and `world/map.json` and draws them in the order of the game. A new page `gamesize.svg` shows everything at one screen pixel for each sheet pixel. `working.svg` shows the eight frames of a pass in one row.

### Task 2: the character pictures (issue 45)

Nine calls spread a placed point of three values into `painter.circle`, so the radius landed in the fill and no circle was drawn. A search for `circle(...` found exactly these nine and no other. The painter has a new method `dot(point, r, fill, options)` in `lib/draw.cjs` that reads only x and y; the nine calls use it.

| Detail | File | Before | After |
| --- | --- | --- | --- |
| pupil of the survivor | `figure.cjs` | a white eye with no pupil | a dark pupil at the front of the eye; the face looks alive |
| eye of the zombies | `figure.cjs` | an empty dark socket | a pale eye in the socket |
| two boils of the bloater | `figure.cjs` | none | two yellow-green boils on the head |
| cap button | `wardrobe.cjs` | none | a button with its own rim on top of the cap |
| three crown jewels | `wardrobe.cjs` | none | a red and two blue jewels, each in a dark gold setting |
| clasp of both backpacks | `wardrobe.cjs` | none | a steel clasp on the flap |

Two details got new numbers after a look, because nobody had seen the old ones: the cap button (first a dark lump on the outline; now radius 1.5, 0.5 higher, cap colour with a rim of the line colour) and the jewels (now with a setting ring). The other radii and colours stay as written. No broken circle tag is left in any sheet (count 0 in the eleven sheets; before 7 to 9 in each body sheet and 1 in `icons.svg`).

What `--write` changed: the eight body sheets and `icons.svg` (the circles only), and hash lines only in `bodies-a.json`, `bodies-b.json`, `bodies-c.json`, `items-25-29.json`, `fits-a.json`, `bow.json` and `locomotion-melee.json`. No rectangle, no bounds and no scene (`.tscn`) changed. These files were not on the list of the plan; they are the pins of the sheets, and the diff was read before the commit.

## Final images

All in `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\`:

- `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-before-family.png` and `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-family.png`: the before and after pair of the buildings beside the old sheets.
- `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-before-working.png` and `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-working.png`, `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-working-2.png`: the saw frames before (four) and after (eight in a row).
- `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-gamesize.png`: everything at game size, and the camp line at twice the size.
- `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-lineup.png`: the camp line with the real neighbours.
- `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-barracks.png`, `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-barracks-2.png`, `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-sawmill.png`, `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-workshop.png`: every level in every state, and the markers.
- `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\characters-before-after.png`: each detail of body 1 and body 8 before (left), after (right) and small.
- `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\characters-cap-icon-before-after.png`: the cap icon before, after and at sheet size.

The rounds of the look: round 1 (first render of the new painting): the bed sign read as a flag, the upper windows of barracks 3 were orange blobs, the drive wheel and the rod were too dark, the dust was thin. Round 2: the tool rack read as letters, the workshop had no visible light damage, the ruins did not show their kind. Round 3: the loop test found that the way up and the way down differed by one pixel on level 3 (fixed). Round 4, at game size: light damage looked like the intact picture (fixed in commit 5). The last look found nothing more that this row may change.

## Checks run, with result

| Check | Result |
| --- | --- |
| `node --test tools/building-art/generate.test.cjs` | 12 tests, 12 pass (3 new: stroke and loop, colours, real neighbours) |
| `tools/building-art/generate.cjs --check` | `building art: 3 files current` |
| `node --check` of the seven building-art files and the three rig files | no output |
| `tools/character-rig/generate.cjs --check` | `character rigs: 37 files current` |
| `node --test tools/character-rig/generate.test.cjs` | 16 tests, 16 pass |
| `node --test tools/game-tests/catalog.test.cjs` | 45 tests, 45 pass |
| `row06-pins.cjs . packs` (three walks) | three `unchanged` lines each time |
| the three authoring steps (three walks) | no output, exit 0 |
| `row06-pins.cjs . catalog --write`, walk 1 and 3 | `delivery textPackBinding` changed; the catalog rows unchanged |
| the same, walk 2 (characters) | six catalog rows (three body packs, `fits-a`, `locomotion-melee`, `bow`): the hash changed, the byte count did not; `delivery.fixtureResources` and `textPackBinding` followed |
| `asset-bindings.cjs --write`, each walk, then a second round | `WROTE ...`, `PASS asset-bindings valid=180`; second round `WROTE nothing` |
| `asset-bindings.cjs --check` on the last commit | `PASS asset-bindings valid=180` |
| `row06-proof.cjs count packs support stale` | `stale pins: none; 183 files differ from origin/dev, 121 old hashes searched in 3142 files`, `ROW 06 PROOF PASSED` |
| `row06-proof.cjs stale --base 9002a732` | `stale pins: none; 41 files differ, 33 old hashes searched`, passed |
| `row06-proof.cjs stale` with the base at each middle commit | none stale, passed |
| strict build after task 1 (tree of `38d2fb0a`) | first run `FAIL ... Source changed during execution.` (a planning file of another agent was written; `git status` showed no change under `src`); second run `PASS 1/1 objective checks` (run `977a2bea-ada8-4376-903f-4575dccc7d29`) |
| strict build after task 2 (tree of `ee06d15f`) | `PASS 1/1 objective checks` (run `cfebfebe-f007-452f-84bf-11acc1c61649`) |
| strict build on the last commit `0cbacc32` | `PASS 1/1 objective checks` (run `ab186c16-3589-4e7d-8a85-a9d8cdd6029d`) |

The path of the binding tool is `src/godot-game/tools/verification/asset-bindings.cjs`. The verify lines of the row plan name it under `tools/asset-pipeline/`; that file does not exist. Nothing else ran: no test, no other `check.cjs` case, no `dotnet test`, no scenario, no game start, no export.

## For row 16 task 3, rows 17, 30 and 35: what changed

The pack shape, the part key names and the anchor rule are unchanged. `CampBuildingReader` and `CampBuildingArt` were not touched; they take the frame count from the pack.

- **Parts: 69** (before 57). Sheet 512 by 420, 372 702 bytes (budget 700 000).
- **Working frames: 8** for each sawmill level, keys `sawmill-<level>-working-0` to `-7`.
- **Frame times** with the cycle of 800 ms: 100 ms for each frame. `Working` examples: elapsed 0 gives `-working-0`, 99 gives 0, 100 gives 1, 400 gives 4 (the saw at the bottom), 700 gives 7, 800 gives 0, -5 gives 0.
- **For row 17 (sound):** frame 0 is still the saw at the top and the start of the cut. The blade is in the wood from frame 1 to frame 7 and deepest at frame 4 (400 ms of 800).
- **Sizes** (width by height): barracks 52x50, 60x54, 64x60 (before 52x40, 60x48, 64x60); sawmill 54x40, 58x46, 58x56 (before 48x40, 54x46, 56x56); workshop 60x50 (unchanged). Ruins 16, 20, 24 and 22 high (unchanged). Markers: `site-barracks` 52x18, `site-sawmill` 54x16, `site-workshop` 60x20 (before all 12 high).
- **Anchors:** a level picture, a ruin, a frame and a marker have (width / 2, height) as before. Working frames: (23, 30), (25, 32), (23, 34) for sawmill 1, 2, 3 (before (20, 26), (23, 28), (20, 32)).
- **Scale facts for row 30:** `barracks-3` is still 64 by 60 world pixels. `sawmill-3` at 13.1 now reaches from 11.2875 to 14.9125 (free ground 11.17188 to 15).
- **Self-test constants that changed:** `WIDEST.sawmill` 58 (before 56); marker height 14 to 20 (before 10 to 12); 69 parts; new `FRAMES = 8`, `LEAST_STROKE = 10`, `LEAST_COLOURS = 30`.
- **For row 35:** look at the saw in motion (it was judged from frame strips only), the sign boards and the bunk window at the default zoom, and the three clashes under "Decisions for the orchestrator".

Stale statements found by search (no test is stale; no test of the building pictures exists yet):

| File | Old statement | Now |
| --- | --- | --- |
| `261223-m4l-PLAN.md` line 684 | four working frames | eight |
| `261223-m4l-16-PLAN.md` lines 19, 193, 219, 227, 229, 235, 279, 390, 401 | 57 parts, four frames, keys `-working-0` to `-3` | 69 parts, eight frames, `-0` to `-7` |
| `261223-m4l-16-SUMMARY.md`, "Facts for BuildingArtTests" | 57 parts; anchors (20, 26), (23, 28), (20, 32); `Working` examples with four frames; sizes; "the bed sign sits on the eave" | the numbers above |

No source file, document or test outside the tool states the frame count or the part count (search for `working-<digit>`, "four frames", "57 parts" in `src`, `docs` and `specs`). The hash pins of the rig sheets are all in generated files and were rewritten by the tools; the proof found no old hash anywhere.

## Decisions for the orchestrator

No site moved and `map.json`, `buildings.json` and the specification are unchanged. The lineup page now shows what stands on the same ground. Images: `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-lineup.png` and the lower part of `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l16b\buildings-gamesize.png`.

1. **The fruit tree at 16 is drawn over the sawmill.** `FoundationCampWorld` draws structures in its root at z 0 and the authored plant nodes at their own z (the fruit tree base has z 2). The tree sprite reaches from 10 to 22. Its leaves cover the roof and the upper right part of the sawmill of every level; the bay with the saw and the sign stay visible. Fixing it needs a moved site, a moved tree or another z, which this row may not do.
2. **The rally poles.** The map has the nodes `left.rally.pole` and `right.rally.pole` at -72 and +72 map pixels with z 5. If the game draws the banner at this authored place, the left pole stands in front of the bunk window of the barracks (pole at about -7.3) and the right pole at the left edge of the sawmill (about 11.2). The real rally place moves with the walls, so this is true for a camp with no outer wall. Row 35 must look.
3. **The dressing rocks at -6 and +6** (z 12, foreground) would cover the lower half of the barracks and the workshop. The game does not draw `dressing` today (row 16 found no code for it); the lineup page shows them pale. If a later row draws dressing, these two rocks must move.
4. **The sawmill is wider** (58 pixels): 0.12 u is left to the berry bush and 0.09 u to a tower of level 3. It stands inside the free ground and the self-test holds it.
5. **The barracks sign stands on the roof** on levels 1 and 2. If the creator wants no board over the roof line, the other place is the door leaf.
6. **The master plan and the plan of row 16 state four frames and 57 parts** (table above). I changed no planning file.
7. **The verify lines of this row plan name a path that does not exist** (`tools/asset-pipeline/asset-bindings.cjs`); the tool is under `tools/verification/`.

## Deviations from the row plan

1. **Six commits, not four.** After the chain was closed for both tasks, the look at game size showed that light damage could not be told from the intact picture. That was fixed with its own picture commit and its own rebind commit.
2. **One new file in the building tool:** `lib/sawmill.cjs` (the sawmill and its saw bay). With it in `buildings.cjs` that file would have had about 550 lines.
3. **`lib/draw.cjs` of the rig tool changed** (the method `dot`). The plan names `wardrobe.cjs` and `figure.cjs` only.
4. **Sizes changed:** the sawmill is 6, 4 and 2 pixels wider (the bay needs room for the drive wheel beside the saw), barracks 1 and 2 are higher (the sign on the roof), the markers are higher (the large sign). The ground fit of the self-test holds.
5. **The limit of the widest sawmill and of the marker height in the self-test changed** with these sizes.
6. **The plan-commit ledger file of the executor protocol was not written** (as in rows 04 to 16). The base was read with `git rev-parse HEAD` before the first change; the commit count is measured.

No Contract was changed. No test file of the game changed.

## What is still weak

Only what this row could not fix:

- **Nobody has seen the pictures in the game.** The row may not start the game. The engine import of the changed SVG sheets, the nearest filter and the saw in motion are unseen. The saw was judged from strips of its eight frames, not as a moving picture.
- **The main building is still painted more softly.** It is a painted picture with about 3000 colours; the generator draws whole-pixel rectangles from 59. On the family page at three times the size the wood of the main building has softer steps. At game size no difference shows. Closing the rest would need noise on every pixel, which the rectangle sheet cannot carry inside its size budget.
- **The fruit tree covers the roof of the sawmill** (decision 1). The picture cannot fix a draw order.
- **The nine character details are smaller than a screen pixel at the default view.** A survivor is about 256 rig pixels high and 32 world pixels in the game, so a pupil of radius 1 is an eighth of a pixel there. The details show in the inventory icon of the cap, in the inspection hub and in any closer view. This is the scale of the game, not a drawing defect.

## What was NOT verified

- No test ran. The self-tests of the two tools, the catalog test and the strict build are the only checks.
- The pictures were seen in a headless browser, not in the game. The first game start is row 35 and the first test run row 36.
- `CampBuildingReader` never read the new pack; it compiles, and the pack shape did not change.
- The registered asset cases did not run; the proof called their pure functions from node.
- The draw order on the lineup page is read from `FoundationCampWorld.cs` and `map.json` by hand (structures at z 0, authored nodes at their z). The rally banner of the running game was not looked at.
- The merge with Phase 8 was not simulated. The generated files are not merged by hand: take either side, walk the closure again and run the proof.

## Known stubs

None new. `CampBuildingArt.Working` still has no caller until row 16 task 3.

## Threat flags

None. The sheet still holds `path` elements with whole-pixel rectangles only; the self-test repeats the rules of the content index. The sheet has 372 702 bytes of a budget of 700 000. No package was installed and nothing came from outside the repository.

## Self-check: PASSED

- `src/godot-game/tools/building-art/lib/sawmill.cjs` exists; `git status --short` shows only planning files of the orchestrator and this summary.
- The commits `a56fadf1`, `38d2fb0a`, `0d7be620`, `ee06d15f`, `247d73cb` and `0cbacc32` are on `feature/261223-m4l-camp-buildings`, on top of `9002a732`.
- The thirteen images named above exist in the scratchpad folder.
- `actuals.tokens` is the size of the row diff (1 856 857 characters; most of it is the generated sheets) divided by 4.
