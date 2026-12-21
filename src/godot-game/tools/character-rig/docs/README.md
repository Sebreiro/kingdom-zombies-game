# Character rig generator

This tool writes the skeletal rigs of the eight humanoid bodies (CH-01 survivor, CH-02 to CH-08 zombies), the inventory icon of every item, and the content documents that deliver them. The figures are placeholders drawn by code. Hand-drawn art replaces them later; the rig contract below is what that art must keep.

## Commands

Run from the checkout root.

```sh
node src/godot-game/tools/character-rig/generate.cjs --write
node src/godot-game/tools/character-rig/generate.cjs --check
node src/godot-game/tools/character-rig/generate.cjs --out <folder>
node --test src/godot-game/tools/character-rig/generate.test.cjs
```

- `--write` writes every generated file into the game.
- `--check` fails when a generated file differs from the tool's output. The self-test runs the same comparison.
- `--out` writes only the rig scenes and sheets into another folder, for a preview project.

The output is deterministic: the same tool gives the same bytes. After `--write` changes a file, rebind the content index with the [asset binding tool](../../verification/asset-bindings.cjs).

## What it writes

| Files | Content |
| --- | --- |
| `game/assets/characters/rig/ch01.svg` to `ch08.svg` | One vector sheet per body: body parts, every wearable fitted to that body, held items, work tools, the crown |
| `game/assets/characters/rig/ch01.tscn` to `ch08.tscn` | One rig scene per body |
| `game/assets/characters/rig/arrow.svg` | The flying arrow |
| `game/assets/characters/rig/icons.svg` | The inventory icon of every item, 64 pixels per grid cell |
| `*.svg.import` beside each sheet | Import settings: lossless, with mipmaps |
| `game/content/packs/bodies-a.json`, `bodies-b.json`, `bodies-c.json` | The bodies: scene and sheet with hashes, height, strides, bones, layers |
| `game/content/animation/fits-a.json` | Which rig layers show each item; the icon sheet and each item's place on it |
| `game/content/animation/locomotion-melee.json`, `bow.json` | Clip list, tree inputs, strike styles, bow timing |

## Tool layout

| Module | Purpose |
| --- | --- |
| [generate.cjs](../generate.cjs) | Command line; file names, import settings, write and check |
| [lib/bodies.cjs](../lib/bodies.cjs) | Measurements, posture, colors and strides of the eight bodies |
| [lib/draw.cjs](../lib/draw.cjs) | Drawing primitives: outlines, color math, gradients |
| [lib/figure.cjs](../lib/figure.cjs) | The undressed figure: silhouettes of limbs, torso and head, skin, face, hair |
| [lib/wardrobe.cjs](../lib/wardrobe.cjs) | Everything a body wears or holds, drawn from that body's silhouette |
| [lib/icons.cjs](../lib/icons.cjs) | The inventory icons: held things from the wardrobe drawing, worn pieces seen from the front in the wardrobe's colors |
| [lib/sheet.cjs](../lib/sheet.cjs), [lib/layers.cjs](../lib/layers.cjs) | Packing the parts into the sheet; the layer list and its draw order |
| [lib/rig.cjs](../lib/rig.cjs) | Bones, meshes and bone weights |
| [lib/pose.cjs](../lib/pose.cjs), [lib/clips.cjs](../lib/clips.cjs) | Joint angles of each pose and the keyframes of each clip |
| [lib/tree.cjs](../lib/tree.cjs) | The animation tree |
| [lib/tscn.cjs](../lib/tscn.cjs), [lib/build.cjs](../lib/build.cjs) | Scene text and the assembly of one body |
| [lib/documents.cjs](../lib/documents.cjs) | The content documents |

## Icon contract

`fits-a.json` lists every item of `items.json` under `icons` with its icon key (`appearance.canonicalIcon`) and its rectangle on the sheet. The rectangle has the shape of the item's inventory footprint. The inventory, the quick slots and the camp food page read it. The older pixel atlases in `assets/equipment` stay for the inspection hub.

## Rig contract

The game ([RigActor](../../../game/foundation/rig/RigActor.cs), [RigMotion](../../../game/foundation/rig/RigMotion.cs)) depends on these names. A hand-made rig that keeps them works without a code change.

```text
Rig (Node2D)             origin at the feet, facing right; the game mirrors it for the other facing
├─ Skeleton (Skeleton2D) Hips, Spine, Chest, Neck, Head; arms and legs as Front and Back chains;
│                        NockFront and NockBack under the hands carry the bow string and the nocked arrow
├─ Art (Node2D)          Polygon2D layers skinned to the bones, drawn back to front in tree order
├─ Clips (AnimationPlayer)
└─ Tree (AnimationTree)  process callback manual: the game advances it on the game clock
```

- **Size.** 128 rig pixels per world unit; the game scales the rig down. The root has metadata `body`, `height`, `stride_walk`, `stride_jog` and `stride_run` (the height and the distance one cycle covers, in rig pixels).
- **Hands.** The logical right hand is the near arm (`Front`), the left hand the far arm (`Back`), on either facing.
- **Equipment layers.** A layer with metadata `slot` and `item` starts hidden. The game shows the layers of what the actor wears or holds. Slots: `headwear`, `face`, `torso`, `legs`, `armor`, `gloves`, `boots`, `backpack`, `belt`, `left`, `right`, `left-arrow`, `right-arrow` (the nocked arrow), `tool` (`hammer`, `axe`) and `crown`. The crown layer is named `Crown`.
- **Clips.** `idle`, `walk`, `jog`, `run`, `jump`, `strike_<near>_<far>` with each hand `none`, `punch`, `thrust` or `swing`, `bow_hold_front`, `bow_drawn_front`, `bow_hold_back`, `bow_drawn_back`, `hammer`, `chop`, `carry`, `reach`, `eat`, `spit`, `sit`, `gather`, `death`, `flinch`. A bow clip runs from aiming straight down to straight up across its length.
- **Tree inputs.** The game positions every clip by a seek value and never plays one by time.

| Parameter under `parameters/` | Meaning |
| --- | --- |
| `Loco/transition_request` | `idle`, `move` or `air` |
| `IdleSeek`, `GaitSeek`, `JumpSeek`, `ActSeek`, `FullSeek` `/seek_request` | Position in the current clip, in seconds |
| `Gait/blend_position` | 0 walk, 1 jog, 2 run |
| `Act/transition_request` with `UpperMix/blend_amount` | Upper-body action over the legs: a strike clip, `hammer`, `chop`, `carry`, `reach`, `eat`, `spit`, `bow_front`, `bow_back` |
| `BowFront/blend_amount`, `BowBack/blend_amount` | How far the bow is drawn |
| `Full/transition_request` with `FullMix/blend_amount` | Whole-body state: `sit`, `gather`, `death` |
| `Flinch/add_amount` | Hit reaction |

## Looking at a rig

Open a rig scene in the Godot editor, or open the Characters page of the inspection hub: it shows any body with any clip and equipment.
