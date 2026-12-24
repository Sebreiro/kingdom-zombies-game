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
| `assets/buildings/camp-buildings.svg` | The sheet: 57 parts in rows, with two empty pixels between parts and at the edge |
| `assets/buildings/camp-buildings.svg.import` | The import file of the sheet |
| `content/packs/camp-buildings.json` | The pack: the sheet with its size and hash, the levels, the markers and every part with its rectangle and anchor |

The sheet and the pack are bound content. After a change, close the hash chain: run the three authoring steps of `text-data.cjs`, then [asset-bindings.cjs](../../verification/asset-bindings.cjs) with `--write` as its own commit.

## The pixel grid

The sheet is an SVG file, but every shape in it is a whole-pixel rectangle: a `path` element with the commands `M`, `h`, `v` and `z` and whole numbers. One sheet pixel is one world pixel, 16 for each world unit. That is the pixel size of the main building. The game draws the buildings with the nearest filter, like the main building, the walls and the towers beside them, so they look like one family. A pixel is one colour or empty: there is no half-clear pixel, no gradient and no curve.

The sheet must pass the rules of the content index for a vector sheet: it starts with the `svg` tag, it has no declaration, no comment, no script, no image and no outside reference, and it stays under 700 000 bytes. The self-test repeats these rules.

The colours are one palette of 23 colours in [pieces.cjs](../lib/pieces.cjs), taken from the main building and the defense sheet.

## The parts

| Key | Picture |
| --- | --- |
| `site-<kind>` | The marker of an unbuilt site: a plot with stakes, a rope and the sign of the kind |
| `<kind>-<level>` | The intact level |
| `<kind>-<level>-damage-light`, `-damage-heavy` | The level with light and with heavy damage |
| `<kind>-<level>-destroyed` | The ruin, as wide as the level and at most 24 pixels high |
| `<kind>-<level>-frame`, `-frame-damaged` | The frame of the level while it is built, and the damaged frame |
| `sawmill-<level>-working-<index>` | The working frames of the sawmill, index 0 to 3 |

The kinds are `barracks` (levels 1 to 3), `sawmill` (levels 1 to 3) and `workshop` (level 1). The levels are the `tiers` rows of `game/content/config/buildings.json`; the self-test compares them.

The ground line is the bottom row of every picture. The anchor of a part is the ground middle of its level picture, counted from the left and top edge of the part. The barracks stands left of the main building and has its door on its right side. The workshop and the sawmill stand right of it and have the workbench and the saw bay on their left side. The game mirrors no picture.

A working frame is the whole saw bay with every pixel filled. The game draws it over the level picture, so a damaged sawmill still shows its damage while it works. Frame 0 is the start of the cut: the blade is at the top. Frames 1 and 2 bring it down with more dust, and frame 3 brings it back up. On one level the bay has the same place and the same pixels in the intact picture and in both damage pictures.

## How the states are made

[buildings.cjs](../lib/buildings.cjs) has one function for each kind. It draws the intact level and gives the facts of the drawing: the roof line, the walls that may break, the boxes that damage leaves alone, the posts. [states.cjs](../lib/states.cjs) makes the other five pictures from these facts by rule, so the six pictures of a level belong together. [canvas.cjs](../lib/canvas.cjs) has the pixel canvas and the encoder that merges equal pixels into rectangles.

To add a level or a kind:

1. Add its `tiers` row to `buildings.json` in the row that owns the rules.
2. Extend the drawing function of the kind, or add a function and its entry in `LEVELS` and `DRAW`.
3. Keep the width limit of the site: the self-test holds the widest level inside the free ground between the neighbours.
4. Look at the pictures (below), then run `--write`, the self-test and the chain closure.

## Looking at the pictures

```sh
node src/godot-game/tools/building-art/generate.cjs --preview .local/temp/building-art
```

The pages show every sheet pixel as a square of four screen pixels:

- `barracks.svg`, `sawmill.svg`, `workshop.svg`: the levels as rows, the six states as columns, then the marker. A page that is full goes on in a page with a number (`barracks-2.svg`).
- `working.svg`, `working-2.svg`: each working frame drawn over the intact picture and over the heavy damage picture.
- `lineup.svg`: the ground from -16 u to +16 u with the widest level of each building at its site, the neighbours as boxes and a box of 2 u for a survivor.
- `family.svg`: the new pictures beside crops of the main building sheet and the defense sheet at the same world scale.

Open a page in a browser, or render it with a headless browser at a window size of 1500 by 1000.

## Where the game reads the pack

`CompletedIndexReader` in `core/content` registers the pack with the id `camp-buildings`. On the client, `CampBuildingReader` in `game/foundation/camp/cues` reads the pack and `CampBuildingArt` chooses the part of a site row.
