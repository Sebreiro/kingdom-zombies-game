# Building art generator

This tool draws the pictures of the three camp buildings that are not the main building: the barracks, the sawmill and the workshop. It makes one sheet, its import file and one pack. No picture comes from outside the repository.

## Commands

Run from the checkout root.

```sh
node src/godot-game/tools/building-art/generate.cjs --write
node src/godot-game/tools/building-art/generate.cjs --check
node src/godot-game/tools/building-art/generate.cjs --out <folder>
node src/godot-game/tools/building-art/generate.cjs --preview <folder>
node --test src/godot-game/tools/building-art/generate.test.cjs
```

- `--write` writes the three files into the game.
- `--check` fails with `BUILDING_ART_STALE` and the file names when a file differs from the tool's output. The self-test runs the same comparison, and `basic.repository` runs the self-test in every pull request.
- `--out` writes the three files below another folder. With `--check` it checks that folder.
- `--preview` writes pages for looking at the pictures. They are not game files.

The output is deterministic: every drawing has a fixed seed, so the same tool gives the same bytes.

## What it makes

| File below `game/` | Content |
| --- | --- |
| `assets/buildings/camp-buildings.svg` | The sheet: 69 parts in rows, with two empty pixels between parts and at the edge |
| `assets/buildings/camp-buildings.svg.import` | The import file of the sheet |
| `content/packs/camp-buildings.json` | The pack: the sheet with its size and hash, the levels, the markers and every part with its rectangle and anchor |

The sheet and the pack are bound content. After a change, close the hash chain: run the three authoring steps of `text-data.cjs`, then [asset-bindings.cjs](../../verification/asset-bindings.cjs) with `--write` as its own commit.

## The pixel grid

The sheet is an SVG file, but every shape in it is a whole-pixel rectangle: a `path` element with the commands `M`, `h`, `v` and `z` and whole numbers. One sheet pixel is one world pixel, 16 for each world unit. That is the pixel size of the main building. The game draws the buildings with the nearest filter, like the main building, the walls and the towers beside them, so they look like one family. A pixel is one colour or empty: there is no half-clear pixel, no gradient and no curve.

The sheet must pass the rules of the content index for a vector sheet: it starts with the `svg` tag, it has no declaration, no comment, no script, no image and no outside reference, and it stays under 700 000 bytes. The self-test repeats these rules.

The colours are one palette of 59 colours in [pieces.cjs](../lib/pieces.cjs), taken from the main building and the defense sheet. Most of them stand in a ramp from dark to light: wood, stone, metal, fresh wood, brick, and the cloth of the beds. A piece is first drawn in the middle tones of its ramp. Shadow, light and grain then move single pixels along the ramp: a shadow under every eave, darker wood near the ground, the light of a lantern or the forge, streaks of grain on every plank and log. That is how the main building is painted, so the pictures do not look flat beside it. The self-test asks for at least 30 colours in every level picture. The grain comes from the number source with a fixed seed, never from a source that differs between runs.

## The parts

| Key | Picture |
| --- | --- |
| `site-<kind>` | The marker of an unbuilt site: a plot with stakes that carry a red rag, a rope and a post with the sign board of the kind |
| `<kind>-<level>` | The intact level |
| `<kind>-<level>-damage-light`, `-damage-heavy` | The level with light and with heavy damage |
| `<kind>-<level>-destroyed` | The ruin, as wide as the level and at most 24 pixels high |
| `<kind>-<level>-frame`, `-frame-damaged` | The frame of the level while it is built, and the damaged frame |
| `sawmill-<level>-working-<index>` | The working frames of the sawmill, index 0 to 7 |

The kinds are `barracks` (levels 1 to 3), `sawmill` (levels 1 to 3) and `workshop` (level 1). The levels are the `tiers` rows of `game/content/config/buildings.json`; the self-test compares them.

The ground line is the bottom row of every picture. The anchor of a part is the ground middle of its level picture, counted from the left and top edge of the part. The barracks stands left of the main building and has its door on its right side. The workshop and the sawmill stand right of it and have the workbench and the saw bay on their left side. The game mirrors no picture.

A working frame is the whole saw bay with every pixel filled. The game draws it over the level picture, so a damaged sawmill still shows its damage while it works. The game holds no frame count: it takes the frames from the pack. On one level the bay has the same place and the same pixels in the intact picture and in both damage pictures.

One pass through the eight frames is one turn of the drive wheel and one stroke of the saw down and up:

- Frame 0 is the start of the cut: the saw frame stands at the top. The saw sound starts here.
- Frames 1 to 4 bring the saw frame down to the log. Dust sprays from the cut and falls under the bench.
- Frames 5 to 7 bring it back up. The dust sinks, and the pile under the bench settles.
- The way down and the way up pass the same places, so the pass is a loop without a jump.

The saw frame travels 12, 14 and 15 sheet pixels on levels 1, 2 and 3. Three things move, so the work is seen from far: the pale top bar of the saw frame, the drive wheel with its crank pin and the rod to the saw frame, and the dust. The self-test holds the count of frames, the stroke of at least 10 pixels and the loop.

## What says which building it is

Each kind has a sign board with a drawing: a bed with a pillow and a blanket, a hand saw with a handle and teeth, a hammer at a slant. The boards are 17 by 12, 17 by 10 and 15 by 14 pixels. The same board stands on the marker of the unbuilt site and lies in the ruin. The picture says it a second time: the barracks shows a bunk bed with pillows and blankets through a wide opening, the sawmill shows its saw and drive wheel in the open bay, and the workshop has an anvil, a tool rack and a lit forge. The ruin of the sawmill keeps the drive wheel and the ruin of the workshop keeps the stump of the chimney.

## How the states are made

[buildings.cjs](../lib/buildings.cjs) draws the barracks, the workshop and the markers, and [sawmill.cjs](../lib/sawmill.cjs) draws the sawmill with its saw bay. Each drawing function draws the intact level and gives the facts of the drawing: the roof line, the walls that may break, the boxes that damage leaves alone, the posts. [pieces.cjs](../lib/pieces.cjs) has the palette and the shared pieces. [states.cjs](../lib/states.cjs) makes the other five pictures from these facts by rule, so the six pictures of a level belong together. [canvas.cjs](../lib/canvas.cjs) has the pixel canvas and the encoder that merges equal pixels into rectangles.

To add a level or a kind:

1. Add its `tiers` row to `buildings.json` in the row that owns the rules.
2. Extend the drawing function of the kind, or add a function and its entry in `LEVELS` and `DRAW` of `buildings.cjs`.
3. Keep the width limit of the site: the self-test holds the widest level inside the free ground between the neighbours.
4. Look at the pictures (below), then run `--write`, the self-test and the chain closure.

## Looking at the pictures

```sh
node src/godot-game/tools/building-art/generate.cjs --preview .local/temp/building-art
```

The pages of a kind show every sheet pixel as a square of four screen pixels; the other pages say their own size:

- `barracks.svg`, `sawmill.svg`, `workshop.svg`: the levels as rows, the six states as columns, then the marker. A page that is full goes on in a page with a number (`barracks-2.svg`).
- `working.svg`, `working-2.svg`: each working frame drawn over the intact picture and over the heavy damage picture, three screen pixels for each sheet pixel, the eight frames of a pass in one row.
- `lineup.svg`, `lineup-1.svg`: the ground from -16 u to +16 u at the zoom of the game, with the highest level and with level 1 of each building at its site and the real pictures of the neighbours, read from their packs and from `world/map.json`: the main building with its watch platforms, the towers, the berry bushes, the fruit trees and the rally banners of the zombie campaign. They are drawn in the order of the game: the main building and the towers, then the plants, then the three buildings, so the crown of a fruit tree is behind a building. Characters, animals, bodies and arrows are in front of all of them in the game. The page also shows the edges of the free ground, a box of 2 u for a survivor and the label with the people inside.
- `family.svg`: the new pictures beside crops of the main building sheet and the defense sheet at the same world scale.
- `gamesize.svg`: the pictures at the size of the game, where one sheet pixel is one screen pixel: the camp line with level 1 and with the highest levels, every level with its states, the markers and the working frames. Look at this page before you ship a change: a detail that does not read here does not read in the game.

Open a page in a browser, or render it with a headless browser at a window size of 1500 by 1000.

## Where the game reads the pack

`CompletedIndexReader` in `core/content` registers the pack with the id `camp-buildings`. On the client, `CampBuildingReader` in `game/foundation/camp/cues` reads the pack and `CampBuildingArt` chooses the part of a site row.
