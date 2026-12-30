# Quick task 261230-0l7: notes of the rig runtime step

These notes tell the later steps how the rig plays a fight and where they can join. The code is in
`src/godot-game/game/foundation/rig` and `src/godot-game/game/foundation/world`. All times are times of the host.

## What plays when

| Published state | What the rig shows | Code |
| --- | --- | --- |
| `WindUp` without a hand | A zombie rears and draws its arm back until at most 80 ms before `LandsAt`, then swings. The drawn contact is at `LandsAt`. | `RigStrike.WindUp` |
| `WindUp` with a hand | `heavy_<hand>_<style>`. It holds between 0.20 and 0.32 s of the clip. The contact is at `LandsAt`. | `RigBlows.Heavy` |
| `ShoveAt` | `kick`, which begins with the knee up. 650 ms standing, 330 ms moving. | `RigBlows.Kick` |
| `Hit`, effect `none` | One of the four reactions: 20 ms delay, peak at 70 ms, over at 300 ms. | `RigReaction.Advance` |
| `Hit`, effect `stagger` | `stagger_a` or `stagger_b` for 37.5 ms for each tenth of push, 420 to 750 ms. | `RigReaction.Stagger` |
| `Fall` | A fall of 0.8 s, its last picture, and a rise that ends at `Until`. | `RigTumble` |
| `Hit.Push` | The drawn body follows the host between 25 and 140 ms after the hit. | `BodyPush` |
| `Hurt` | A zombie limps. A survivor bends and presses an empty hand on its side. | `RigWounds` |

A wind-up that disappears before its landing fades out and never reaches the contact.

## Order

`RigFight` decides it, the first one wins:

1. fall, lying body and rise;
2. a heavy blow, a kick or a strike that began after the last stumble or fall;
3. the stumble; it ends every blow that began before it;
4. the bow, the bag, eating, reaching and camp work.

Of a kick and a strike the later one shows. Either can show inside the wind-up of a heavy blow, but not from 120 ms
before its landing to 130 ms after it. Reactions and wounds are layers over all of this and make way for the ground.
`RigMix` keeps the last pose for 40 to 120 ms when one action takes over from another.

## Moments for other steps

| Moment | Time |
| --- | --- |
| `fall_back_a` meets the ground | 0.39 s after `Fall.At` |
| `fall_back_b` | hip at 0.31 s, flat at 0.5 s |
| `fall_back_c` | seat at 0.29 s, back at about 0.6 s |
| `fall_front_a` | knees and hands at 0.3 s, chest at about 0.6 s |
| `fall_front_b` | 0.39 s |
| A rise starts | 600 ms before `Fall.Until`; in a short fall it takes at most 45 % of the time |
| The kick makes contact | 50 ms after `ShoveAt` |
| The heavy blow and the blow of a zombie make contact | at `WindUp.LandsAt` |
| A plain strike of a player makes contact | 50 ms after `StrikeAt` |

The ground times come from the keys of the clips. They hold for falls of 1.34 s or longer; a shorter one plays the fall
faster. `RigTumble.Clips` tells which clip a fall shows. It needs `RigFacts.Offset`, the number that `RigLibrary` makes
from the name of the figure's node.

## Places on the body

There is no method for this yet, because nothing would use it. The effect step can add one to `RigActor`, which owns
the rig node. Global positions of these nodes are the drawn places:

- body: the bones below `Skeleton`, for example `Skeleton/Hips/Spine/Chest` and `Skeleton/Hips/Spine/Chest/Neck/Head`;
- hands: `HandFront` is the right hand and `HandBack` the left one, both below `Chest`;
- weapons: the polygons `HeldFront_<item>` and `HeldBack_<item>` below `Art`; body and clothes are the polygons
  `Body_<part>` and `<item>_<part>` there. `RigLayers` finds them by their metadata `slot` and `item`.

The polygons are skinned, so their own position does not move with the pose. Take the position from the bones. A good
height for a hit is `Head` for a punch, `Chest` for a swing and `Spine` for a thrust or a kick. A figure outside the
view keeps its last pose.

## Elapsed time

The time of a body enters at `FoundationAppearanceCrowd.Project`, in the call `art.Apply(elapsed: frame.Elapsed)`, and
goes on to `RigMotion.Advance`. A hit pause can give one body an earlier time there. Every blow, fall and reaction is
placed by that time, so it goes on where it should. After the pause the time should catch up within a few frames,
because a gap of more than 0.25 s counts as a break. `BodyPush` runs before this, in `AppearanceTimeline`, so a pause
there does not hold the push.

## Decisions

- A zombie with a weapon winds up with the blow of that weapon.
- Arrows, spit and a loss of health without a blow keep the plain flinch. It never shows beside a reaction.
- The two stumbles take turns with the number of the hit; the character decides which one is first. After a blow from
  behind only the second half of `stagger_b` shows, because its first half leans back.
- The bend of a hurt survivor is full only at rest. On guard and in a step it is 35 %, and in a blow it is gone,
  because the pose is additive and lifted the feet.
- A hurt zombie shows no `hurt` pose. A fast one limps half as much.
- A blow on a lying body turns its fall back for a moment, so the body jolts.
- A death in a fall goes on turning at 5 radians in a second. A death while lying or rising gets no turn.
- An actor stands on guard after a rise.
