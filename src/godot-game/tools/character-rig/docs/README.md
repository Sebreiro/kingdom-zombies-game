# Character rig generator

This tool writes the skeletal rigs of the eight humanoid bodies (CH-01 survivor, CH-02 to CH-08 zombies), the inventory icon of every item, and the content documents that deliver them. The figures are placeholders drawn by code. Hand-drawn art replaces them later; the rig contract below is what that art must keep.

## Commands

Run from the checkout root.

```sh
node src/godot-game/tools/character-rig/generate.cjs --write
node src/godot-game/tools/character-rig/generate.cjs --check
node src/godot-game/tools/character-rig/generate.cjs --out <folder>
node --test src/godot-game/tools/character-rig/generate.test.cjs src/godot-game/tools/character-rig/forage.test.cjs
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
| `game/assets/characters/rig/arrow.svg`, `arrow-stuck.svg` | The flying arrow, and the same arrow with its head buried in what it hit. Both have the same size, so the game swaps the texture and keeps the place |
| `game/assets/characters/rig/icons.svg` | The inventory icon of every item, 64 pixels per grid cell |
| `*.svg.import` beside each sheet | Import settings: lossless, with mipmaps |
| `game/content/packs/bodies-a.json`, `bodies-b.json`, `bodies-c.json` | The bodies: scene and sheet with hashes, height, strides, step phases, bones, layers |
| `game/content/animation/fits-a.json` | Which rig layers show each item; the icon sheet and each item's place on it |
| `game/content/animation/locomotion-melee.json`, `bow.json` | Clip list, tree inputs, strike styles, contact times, bow timing |
| `game/content/packs/items-25-31.json` | The item pack of the items 25 to 31: their names, text keys and footprints, and the place of each icon on the icon sheet. It is bound by the hash of the sheet |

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
| [lib/flesh.cjs](../lib/flesh.cjs) | How thick each body is around its bones, for the fall of a dead body |
| [lib/silhouette.cjs](../lib/silhouette.cjs) | The drawn outline of a body in any pose, so a falling, lying or striking body stays on the ground |
| [lib/pose.cjs](../lib/pose.cjs), [lib/keys.cjs](../lib/keys.cjs) | The joint channels of a pose; key curves and easing |
| [lib/solve.cjs](../lib/solve.cjs) | Turns an authored pose into joint angles of one body: feet on the ground, hands on a spot, head on the target |
| [lib/gaits.cjs](../lib/gaits.cjs), [lib/stances.cjs](../lib/stances.cjs) | Walk, jog, run and walking backward; idles, fidgets, turn, skid, jump, landing |
| [lib/strikes.cjs](../lib/strikes.cjs), [lib/actions.cjs](../lib/actions.cjs) | Strikes of each hand; the pack, pockets, eating, work, sitting |
| [lib/bow.cjs](../lib/bow.cjs), [lib/falls.cjs](../lib/falls.cjs) | The draw of the bow at every elevation; dying and the additive layers |
| [lib/heavies.cjs](../lib/heavies.cjs) | The heavy blows, the kick and the two stumbles |
| [lib/tumbles.cjs](../lib/tumbles.cjs) | Thrown down and up again: the falls, the two lying poses and the rises, fitted to the ground |
| [lib/wounds.cjs](../lib/wounds.cjs) | The additive reactions to a blow, the wind-up of a zombie, and the hand on a wound |
| [lib/clips.cjs](../lib/clips.cjs) | The clip list of a body, its metadata and which tree input uses which clip |
| [lib/tree.cjs](../lib/tree.cjs) | The animation tree |
| [lib/tscn.cjs](../lib/tscn.cjs), [lib/build.cjs](../lib/build.cjs) | Scene text and the assembly of one body |
| [lib/documents.cjs](../lib/documents.cjs) | The content documents |

## Icon contract

`fits-a.json` lists every item of `items.json` under `icons` with its icon key (`appearance.canonicalIcon`) and its rectangle on the sheet. The rectangle has the shape of the item's inventory footprint. The inventory, the quick slots and the camp food page read it. The older pixel atlases in `assets/equipment` stay for the inspection hub.

The items 25 to 31 have no pixel atlas. Their pack `items-25-31.json` names the icon sheet as its atlas, with the width and height of the sheet, because a vector sheet has no pixel size of its own.

## Rig contract

The game ([RigActor](../../../game/foundation/rig/RigActor.cs), [RigMotion](../../../game/foundation/rig/RigMotion.cs)) depends on these names. A hand-made rig that keeps them works without a code change.

```text
Rig (Node2D)             origin at the feet, facing right; the game mirrors it for the other facing
├─ Skeleton (Skeleton2D) Hips, Spine, Chest, Neck, Head; arms and legs as Front and Back chains;
│                        Pack under the chest carries the backpack and PackFlap its open flap;
│                        NockFront and NockBack under the hands carry the bow string and the nocked arrow
├─ Art (Node2D)          Polygon2D layers skinned to the bones, drawn back to front in tree order
├─ Clips (AnimationPlayer)
└─ Tree (AnimationTree)  process callback manual: the game advances it on the game clock
```

- **Size.** 128 rig pixels per world unit; the game scales the rig down. The root carries the numbers of the [metadata table](#metadata).
- **Hands.** The logical right hand is the near arm (`Front`), the left hand the far arm (`Back`), on either facing.
- **Equipment layers.** A layer with metadata `slot` and `item` starts hidden. The game shows the layers of what the actor wears or holds. Slots: `headwear`, `face`, `torso`, `legs`, `armor`, `gloves`, `boots`, `backpack`, `backpack-front`, `belt`, `cloak`, `left`, `right`, `left-arrow`, `right-arrow` (the nocked arrow), `tool` (`hammer`, `axe`), `crown` and `expression` (`blink`, `strain`, `pain`). The crown layer is named `Crown`. The hammer (IT-25) and the axe (IT-26) are also held items: in the slots `left` and `right` they use the drawings of the work tools.
- **Shield.** The shield (IT-31) has its outer side in the slot `right` and its inner side in the slot `left`, because the far hand shows it from behind. In the near hand it is drawn over the arm. Its mesh has weights on the nock bone of its hand: the guard clips pull that bone to the wrist, and the shield becomes narrow, as if it turned to the front.
- **Pack in front.** `backpack-front` draws the pack in front of the body, with its mouth behind the near arm and its flap before it. The game shows it instead of `backpack` from `bag_front[0]` seconds of `bag_open`, through `bag_search`, until `bag_front[1]` seconds of `bag_close`. At both moments the pack passes the near side of the body.
- **Cloth.** A layer with metadata `cloth` is a grid of points, and the number is the count of its columns. The points run row by row from the upper left, and the first row is what the shoulders hold. The hanging part of the cloak has two such layers: `IT30_Lining` for the far side and `IT30_Cloak` for the near side, which is the last one in the drawing order. While somebody wears the cloak, the game ([RigCloak](../../../game/foundation/rig/RigCloak.cs)) takes both layers off the skeleton and moves their points with the [cloth simulation](../../../game/foundation/cloth/ClothSheet.cs). Where the game does not do that, as in the inventory figure, they hang still from the chest.
- **Expressions.** An `expression` layer covers the drawn face: `strain` (open mouth) for exhaustion, `pain` for a hit, `blink` for a tenth of a second now and then. Show at most one.
- **Seeks.** The game positions every clip that shows by a seek value from the game clock. The two guards are one still pose and need none. One case plays by time: the locomotion state that fades out plays on for the 0.1 seconds of its cross-fade. A body that has fallen and lies still is not animated any more.

### Clips

Every body has every clip. The length is in seconds; "loop" means the last pose is the first.

| Clips | Length | Use |
| --- | --- | --- |
| `idle`, `idle_tired`, `idle_ready` | 6, loop | Standing: at rest, out of breath with the hands on the thighs, on guard after a fight |
| `fidget_a`, `fidget_b`, `fidget_c` | 3.2 | Looks around, shifts the weight, rolls the shoulders. A zombie jerks and sniffs instead |
| `walk`, `jog`, `run`, `back` | 1, loop | One cycle of two steps. Phase 0 is the touch-down of the near foot, 0.5 of the far foot, in every gait |
| `limp` | 1, loop | The walk with a hurt near leg: a short step on it, the body sinks over it, then it drags behind. It has the stride and the phase 0 of `walk` |
| `turn` | 1 | Progress of a turn on the spot. The game mirrors the rig at 0.5 |
| `skid` | 0.3 | Braking from a run, then the push the other way |
| `jump` | 0.8 | The time in the air: push, stretch, tuck, legs reaching for the ground |
| `land` | 0.3 | Knees and trunk take the landing |
| `strike_<right\|left>_<punch\|thrust\|swing>_<a\|b>` | 1 | One attack interval; `a` and `b` are two different blows to alternate; the public count of the strikes chooses the hand and the blow |
| `strike_both_<thrust\|swing>_<thrust\|swing>` | 1 | Weapons in both hands, right then left: the right blow lands at its style's contact time, the left at `contact_second` |
| `spit`, `eat`, `reach`, `death` | 1 | Progress of the act |
| `bag_open`, `bag_search`, `bag_close` | 0.55, 2 loop, 0.4 | The inventory of someone with a backpack |
| `pocket_open`, `pocket_search`, `pocket_close` | 0.55, 2 loop, 0.4 | The inventory of someone without one |
| `hammer`, `chop` | 1, loop | One blow |
| `carry`, `sit`, `gather` | 0.8, 4 and 2, loop | Carrying a load, sitting, picking in a plant on one knee |
| `forage` | 3, loop | Searching the ground on one knee: the near hand digs twice and drags the soil to the body, then it comes up and the head looks at what it holds |
| `bow_<hold\|draw_1\|draw_2\|draw_3\|drawn>_<front\|back>` | 1 | Aiming from straight down to straight up. The tree blends the five stages of the draw. The arrow line runs through the host's release point, 1.6 u above the feet |
| `guard_right`, `guard_left` | 0.1 | One still pose: the hand of that side holds a shield up in front of the chest |
| `heavy_<right\|left>_<punch\|thrust\|swing>` | 1.2 | The heavy blow in seconds: wind-up, held wind-up (`windup_heavy`), the blow (`contact_heavy`), and the way back |
| `kick` | 0.7 | The front kick of the shove, in seconds |
| `stagger_a`, `stagger_b` | 0.75 | Two stumbles, in seconds. The first 0.2 seconds are the blow, so a short one can be cut off by its fade |
| `fall_back_a`, `fall_back_b`, `fall_back_c` | 0.8 | Thrown on the back: felled like a tree, over one shoulder, down on the seat. The last picture is the lying pose |
| `fall_front_a`, `fall_front_b` | 0.8 | Thrown on the face: over hands and knees, or flat |
| `rise_back_a`, `rise_back_b`, `rise_front_a`, `rise_front_b` | 0.6 | Getting up. Every rise starts in the last picture of every fall of its side and ends on guard |
| `flinch`, `tired`, `lean` | 0.1 | Additive poses |
| `hit_head`, `hit_fold`, `hit_turn`, `hit_back` | 0.1 | Additive reactions: to a punch, a thrust, a swing and a blow from behind |
| `windup` | 0.1 | Additive: a zombie rears up before its blow. It lies over the strike clip at its `windup_<style>` |
| `hurt` | 0.1 | Additive: bent over a wound |
| `press_right`, `press_left` | 0.1 | One still pose: the hand of that side is pressed on the wound |

### Metadata

| Key on the rig root | Value |
| --- | --- |
| `body`, `height` | Body ID; height in rig pixels |
| `stride_walk`, `stride_jog`, `stride_run`, `stride_back` | Rig pixels one cycle covers |
| `steps_<gait>` | Phases of [near foot down, near foot up, far foot down, far foot up]; the footstep sounds use the first and the third |
| `contact_punch`, `contact_thrust`, `contact_swing`, `contact_second` | The moment a blow lands, as a fraction of the strike clip |
| `windup_punch`, `windup_thrust`, `windup_swing` | The moment the arm is drawn back farthest, as a fraction of the strike clip |
| `windup_heavy` | [from, until]: the seconds of a heavy blow in which the wind-up is held |
| `contact_heavy`, `contact_kick`, `windup_kick` | Seconds: the heavy blow lands, the kick lands, the knee of the kick is highest |
| `contact_hammer`, `contact_chop` | The moment a work blow lands, in seconds |
| `contact_forage` | The two seconds of `forage` in which the near hand is lowest, in the ground. The dig sound meets them |
| `bag_front` | [seconds of `bag_open`, seconds of `bag_close`] when the pack changes between back and front |
| `length_<clip>` | Length of the clip in seconds |
| `flesh_<bone>` | How thick the body is around a bone: triples of x, y and radius in rig pixels, from the joint of the bone. A dead body falls and lies on these spots, see [Ragdoll](../../../game/foundation/physics/Ragdoll.cs) |

### Tree parameters

| Parameter under `parameters/` | Meaning |
| --- | --- |
| `Loco/transition_request` | `idle`, `move`, `air`, `back`, `land`, `skid`, `turn`, `fidget`; they cross-fade in 0.1 seconds |
| `IdleSeek`, `GaitSeek`, `JumpSeek`, `BackSeek`, `LandSeek`, `SkidSeek`, `TurnSeek`, `FidgetSeek` `/seek_request` | Position in the clip of that state, in seconds |
| `Idle/blend_position` | -1 tired, 0 at rest, 1 on guard |
| `Gait/blend_position` | 0 walk, 1 jog, 2 run |
| `Limp/blend_amount` | 0 to 1: the hurt leg over the gaits. `GaitSeek` positions both |
| `Fidget/transition_request` | `fidget_a`, `fidget_b`, `fidget_c` |
| `Act/transition_request`, `ActSeek/seek_request`, `UpperMix/blend_amount` | Upper-body action over the legs: any strike, heavy blow, stagger, bag, pocket or work clip, `carry`, `reach`, `eat`, `spit`, `bow_front`, `bow_back` |
| `Full/transition_request`, `FullSeek/seek_request`, `FullMix/blend_amount` | Whole-body action: the same clips except `carry`, and `sit`, `gather`, `forage`, `death`, `kick`, the falls and the rises |
| `BowFront`, `BowBack`, `FullBowFront`, `FullBowBack` `/blend_position` | How far the bow is drawn, 0 to 1 |
| `GuardLeft/blend_amount`, `GuardRight/blend_amount` | How far the shield of that hand is up, 0 to 1. The pose takes the joints of that arm only, over the actions; the legs, the body and the other arm go on |
| `PressLeft/blend_amount`, `PressRight/blend_amount` | How far that hand is on the wound, 0 to 1. It takes the joints of that arm only, over the actions and under the shield |
| `Lean/add_amount` | -1 braking to 1 speeding up |
| `Tired`, `Hurt`, `Windup`, `Flinch`, `HitHead`, `HitFold`, `HitTurn`, `HitBack` `/add_amount` | 0 to 1 |

A strike of a standing actor uses the `Full` input, so the legs step into the blow; a moving actor uses the `Act` input.

## Looking at a rig

Open a rig scene in the Godot editor, or open the Characters page of the inspection hub: it shows any body with any clip and equipment.
