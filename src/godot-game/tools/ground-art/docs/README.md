# Ground art generator

This tool draws the ground of the map: the surface the characters walk on, the earth below it, and the small things that stand on it. It also says which kind of ground lies where. **Everything is computed from code and seeds.** No picture of another game or of a photograph is in it.

## Commands

Run from the checkout root. The tool needs only Node.

```sh
node src/godot-game/tools/ground-art/generate.cjs --write
node src/godot-game/tools/ground-art/generate.cjs --check
node src/godot-game/tools/ground-art/generate.cjs --out <folder>
node src/godot-game/tools/ground-art/generate.cjs --preview <folder>
node --test src/godot-game/tools/ground-art/generate.test.cjs
```

- `--write` writes the generated files into the game.
- `--check` fails with `GROUND_ART_STALE` and the file names when a file differs from the tool's output. The self-test runs the same comparison.
- `--out` writes the files below another folder. With `--check` it checks that folder.
- `--preview` writes PNG pictures to look at: `kinds.png` with every kind in its three variants, and the whole map in eight parts as the game lays it out. They are not game files.

The output is deterministic: every picture has a fixed seed, so the same tool gives the same bytes. After `--write` changes a file, rebind the content index with the [asset binding tool](../../verification/asset-bindings.cjs).

## What it writes

| File | Content |
| --- | --- |
| `game/assets/world/ground.svg` | The sheet: whole-pixel rectangles at 8 sheet pixels per world unit, the scale of the trees and rocks |
| `game/assets/world/ground.svg.import` | Its import file |
| `game/content/world/ground.json` | The kinds, the place of every picture on the sheet, and the stretches of the map |

## The kinds

| Kind | Where | Step sound (`step`) |
| --- | --- | --- |
| `yard` | The trodden earth of the camp | `ground` |
| `grass` | The meadows between the camp, the forests and the portals | `grass` |
| `forest` | Under the trees of the clearings: leaves, moss, roots and a mushroom now and then | `leaves` |
| `gravel` | Stony stretches | `gravel` |
| `mud` | Wet hollows with puddles and reeds | `mud` |
| `ash` | The burnt earth around every portal and at both ends of the map: cracks that glow, and bones | `ash` |
| `stone` | The stone base that a portal stands on | `stone` |

A picture of a kind (a tile) is 64 sheet pixels wide, which is 8 world units, and 38 high: 6 rows above the ground line, for grass, stones and stalks, and 32 rows below it. Its lowest rows go over to one dark colour (`deep` in the document), with which the game fills everything below the pictures. Each kind has three variants, so a long stretch does not repeat itself at once.

## The map

[lib/map.cjs](../lib/map.cjs) lists the stretches from the left edge of the map to the right edge, in world units. The two sides of the camp differ. A stretch is at least 5 units wide.

The game lays the ground out by these rules, and `--preview` uses the same ones:

1. Each stretch is filled with tiles from its left end. The last tile is cut off at the end of the stretch.
2. The tile with the number `index` in a stretch that starts at the unit `start` takes the variant `(start * 7 + index * 5 + floor(index * index / 2))` modulo 3.
3. Over every border between two stretches lies a joint: a picture half as wide as a tile, in which each pixel comes from the left or from the right kind, so the border is ragged. The sheet has one joint for each ordered pair of kinds that meet on the map.

Only the game also draws whole tiles of the first and the last kind beyond the edges of the map, because a view wider than 16:9 reaches over the right edge.

The step sounds for each `step` name come from the [character audio generator](../../character-audio/docs/README.md). A new kind needs a contact model there, or the name of an existing one.

## Tool layout

| File | Content |
| --- | --- |
| [generate.cjs](../generate.cjs) | The commands, the sheet, the document and the preview |
| [lib/kinds.cjs](../lib/kinds.cjs) | The palette and the drawing of each kind and of a joint |
| [lib/map.cjs](../lib/map.cjs) | The stretches of the map |

The pixel canvas and the encoder of the sheet are those of the [building art generator](../../building-art/docs/README.md).
