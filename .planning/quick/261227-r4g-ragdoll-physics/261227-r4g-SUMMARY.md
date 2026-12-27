---
phase: quick-261227-r4g
plan: 01
subsystem: presentation-physics-inventory
tags: [ragdoll, physics, corpses, items, inventory, loot]
status: complete
requires: [quick-261222-q4v, quick-261223-m4l]
provides:
  - "Every character that dies falls as a ragdoll: players, camp people and all zombies"
  - "What it held falls out of its hands and lies beside it"
  - "Dropped items fall to the ground, everybody sees them, and they are taken up in the inventory"
  - "A field to drop items while dragging, and loot in reach beside the own inventory"
metrics:
  completed: 2026-12-27
---

# Quick Task 261227-r4g: ragdoll physics for the dead and for dropped items Summary

The dead fall as ragdolls, what they held falls beside them, and an item dropped from the inventory falls to the ground with the same physics. After a few seconds nothing of it moves or collides any more. The rules are section 17.12 of the [specification](../../../specs/0.1/initial-spec.md); how it is built is in the [game guide](../../../src/godot-game/game/docs/README.md#falling-bodies-and-dropped-items).

## What the creator asked for

| Request | Result |
| --- | --- |
| Ragdoll physics for dead characters, zombies and NPCs | A body leaves the animation in its last pose and movement, is pushed by the blow or the arrow, and falls with joints that bend only as far as a body can. This holds for all eight bodies |
| What was in the hands drops by physics | Both hands let go. The things turn, bounce and lie beside the body. They stay part of its loot and disappear when somebody takes them |
| Drop from the inventory with physics | The menu entry "Drop" stays. While an item is dragged, the inventory also shows the field "Drop on the ground". All 29 kinds of items have a picture on the ground |
| Physics stops after a few seconds | Bodies and items meet only the ground. They stop when they lie still, at the latest four seconds after the first touch, and never start again. One exception: a body falls once more when its backpack is taken or it gets one |
| Items on the ground, not in the air | The lowest point of everything that has stopped is exactly on the ground. Unit tests check this for 320 deaths and 6000 single things |
| Pick up by opening the inventory | The own inventory shows corpses and dropped items in reach in its third panel. Interact works as before |

## How it works

- **Physics** (`game/foundation/physics`): a small solver in plain C#, in fixed steps of the game clock. It needs no engine, so its rules are unit tests.
- **Bodies** (`game/foundation/rig`): the measures of a body and the outlines of held things come from the generated rigs.
- **Items** (`game/foundation/world`): the host names the kinds of the items of a pile in its public row, at most 24 and without the meat of a dead animal. The network protocol has version 7. Saves are unchanged.

## Measured

In the engine, development build:

| Scene | Time in a frame |
| --- | --- |
| 60 bodies that fall at the same moment | 8.6 ms on average, against 5.1 ms for the same 60 characters walking |
| The same 60 bodies at rest | 0.7 ms |
| 300 items on the ground | 0.7 ms before the repair that leaves unchanged piles alone |
| First sight of a body that nobody saw falling | About 10 ms once for each pose; 2 ms in an optimized build that has run for a while |

## Known limits

- About 9 of 100 bodies that fall with a backpack end with raised hips. They touch the ground; they only look less flat.
- The fall of a body can differ a little between two players, because it starts from what each of them sees. Where dropped items lie is the same for everybody.
- Deer and rabbits keep their drawn way of dying (U-09).

## Review

Fresh agents reviewed the change in three rounds, and one of them read every later repair. They found no P0 or P1 in the game. Everything they confirmed is repaired:

- A body hung in the air after its backpack was taken, and a body that nobody saw falling had its backpack in the ground.
- A blow in a jump threw a body about twice as far.
- An item could stop on one corner, and an old item of a large pile could fall from the air.
- The own inventory also offered the stash and other people, and its list could begin with a later page.
- The list of loot in reach put the dead of an attack before a dropped item, and the panel stayed open when the loot was gone.
- The member list of the public world in the campaign scenarios did not know the new field.

One rare case stays: when another player empties the only pile in the same moment in which it is opened, the panel can say "No nearby inventories" until the window is closed.

## Checks

All 191 selected cases have a pass: 88 with a game window and 103 without one. The whole selection ran once. After a repair only the failed cases ran again, as the creator asked. The two large verification groups `rules` and `state` did not run again as a whole; each of their failed checks passed alone.

| Part | Cases | First run | After reruns |
| --- | --- | --- | --- |
| Basic checks (`--pr`) | 4 | 4 | 4 |
| Survivors and camp without a window | 31 | 31 | 31 |
| Campaign without a window | 18 | 5 | 18 |
| Assets | 19 | 16 | 19 |
| Gameplay and LAN checks without a window | 25 | 18 | 25 |
| Verification | 6 | 3 | 6 |
| Game windows | 88 | 88 | 88 |

Why 26 cases failed the first time:

| Cases | Cause | Repair |
| --- | --- | --- |
| 13 of the campaign | The game stood still for 7 seconds at the start on a busy computer, and the cases after it depend on it | None, 12 passed again. `campaign.headless.defeat` had a weak script (U-12) |
| 6 of the LAN | Another session used the desktop | None, all passed later |
| `text.catalog`, `text.compatibility` | The generated field guide was old | Generated again |
| `gameplay-checks.runner.integrity` | The new class for item pictures named a content file itself | It reads through the same class as the inventory |
| `asset-pipeline.layouts.camp` | A fault of `dev` in the inspection hub | The repair of pull request 58 (U-13) |
| `verification.rules` | Four checks needed more than 90 seconds, one of them on every run | 150 seconds (U-14) |
| `verification.runner`, `verification.state` | Two checks were too slow beside other test runs | None, both passed on a quiet computer |

Revisions: the cases without a window ran on `28d54f51`, the repaired ones on `25ae6f3b`, `17a8e161`, `e08aed5b` and `cc0dff8b`, and all window cases on `55ad5dae`. The only change of source after the window cases is the repair of the hub sample (U-13), which no window case shows.

## Commits

| Commit | Content |
| --- | --- |
| `a6715a89`, `ef0a6c21`, `9e928737` | The solver, ragdolls for all bodies, held items |
| `9f16e4df`, `cd21e5b4`, `7e22b9ae` | Dropped items, loot in reach beside the own inventory |
| `b3cebd21` | Specification 17.12 and the game guide |
| `ee2204d0`, `e22005c9` | Findings of the reviews |
| `25ae6f3b`, `874ca4af`, `e08aed5b`, `cc0dff8b` | Findings of the full test run |

## What follows

Pull request 58 (cloth physics) changes the same character files. The second one to be merged resolves the conflicts, takes network version 8, generates the characters and checksums again, and lets the cloak stop when the body lies still.
