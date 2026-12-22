# Interface art generator

This tool draws the sheet with the rust and blood shapes of the "Last camp" interface style. The game draws all straight parts of the style itself (steel panels, rivets, tape, hazard line, bars), so the sheet holds only the shapes that code in the game cannot draw simply.

## Commands

Run from the checkout root.

```sh
node src/godot-game/tools/interface-art/generate.cjs --write
node src/godot-game/tools/interface-art/generate.cjs --check
node src/godot-game/tools/interface-art/generate.cjs --out <folder>
node --test src/godot-game/tools/interface-art/generate.test.cjs
```

- `--write` writes the sheet and its import file into the game.
- `--check` fails with `INTERFACE_ART_STALE` and the file name when a file differs from the tool's output. The self-test runs the same comparison, and `basic.repository` runs the self-test in every pull request.
- `--out` writes into another folder, for a preview. With `--check` it checks that folder.

The output is deterministic: every region has a fixed seed, so the same tool gives the same bytes.

## The sheet

`game/assets/ui/camp/last-camp.svg` is 1024 x 640 pixels with a transparent background. It is imported at its own size with mipmaps, so it is drawn at about twice the size it is shown.

| Region | Place (x, y, width, height) | Use |
| --- | --- | --- |
| `rust` | 0, 0, 640, 640 | Soft rust patches and runs, stretched over a steel panel |
| `blood-a` | 656, 0, 176, 176 | The splash in the lower right corner of a large panel |
| `blood-b` | 848, 0, 176, 144 | A second, smaller splash |
| `smear` | 656, 192, 352, 96 | A dry wipe |

[StylePainter](../../../game/foundation/style/StylePainter.cs) draws `rust` and `blood-a` by the same numbers. Change both together; the self-test compares them.
