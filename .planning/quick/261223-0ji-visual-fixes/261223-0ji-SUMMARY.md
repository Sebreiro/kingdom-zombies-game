---
phase: quick-261223-0ji
plan: 01
subsystem: presentation-sound-hub
tags: [characters, layers, plants, spectator, hint, inspection, sound]
status: complete
requires: [quick-261222-q4v, quick-261222-i0x]
provides:
  - "The survivor shows from the first picture of a run, for the host and for guests"
  - "Survivors and name labels are drawn in front of the scenery"
  - "Berries and fruit hang on their plants, checked against the drawings"
  - "Respawn status and transfer message lie clear of the buttons and the hint"
  - "The inspection hub shows whole bodies, full clip names and a correct title"
  - "Generated sounds for blows on wooden and metal structures"
  - "On a guest the name stays over the drawn figure"
metrics:
  completed: 2026-12-23
---

# Quick Task 261223-0ji: small visual flaws and a sound for blows on walls Summary

The flaws that showed in the window test pictures of quick task 261222-q4v are fixed, and a blow on a wall has a sound. Rules, balance and saved content are as before. The list of flaws is in the [plan](261223-0ji-PLAN.md).

## Causes and changes

| Id | Cause | Change |
| --- | --- | --- |
| F1 | Every world scene held a yellow stand-in shape. The real figure was built one frame later and stayed hidden until all figures of the world existed; a joining guest saw the scene before the first world state | The stand-in is gone. The own figure is built first and in the same frame as the world, each figure shows as soon as it exists, and a guest keeps the join screen until the first world state arrives |
| F2 | The status beside Respawn had room for one line, so a second line lay behind the follow buttons | Quick task 261222-i0x made room for two lines. Every settled test picture now checks that the texts of the card stay clear of its buttons |
| F3 | The map placed the fruit by the edge of the tree picture instead of its crown. The berries of all four bushes had the same mistake | Fruit and berries hang on the plant and the fallen fruit lies at the trunk. A test compares every fruit and berry pixel with the drawing of its plant |
| F4 | Characters were drawn on a layer behind the front rocks and leaves, and the name label on the layer of its character | Survivors are drawn in front of rocks, leaves and banners, and name labels in front of all scenery. Zombies still come out from behind the portal rocks |
| F5 | The transfer message had a fixed place that the hint reaches into | It lies 8 px under the real bottom edge of the hint. Every settled test picture checks this too |
| F6 | The status line of the rig page was as wide as the figure's area and wrapped behind the controls | It is one line over the whole page, and the controls start below it |
| F7 | The font of the hub has no long dash | The title uses a plain dash |
| F8 | The zoom of the rig page was chosen for a survivor | One zoom that fits the tallest figure with a raised weapon |
| F9 | Only arrows had sounds for structures | Two generated cues, `hit.wall.wood` and `hit.wall.metal`, five variants each |
| F10 | A guest draws figures a little in the past, but placed the name at the newest position, up to 36 px ahead of a walking survivor | The name goes with the drawn figure. The two-player scenario checks it in every drawn frame of a walk |

## Decisions

- **The berries are fixed too.** The creator named the fruit; the berries floated beside their bushes for the same reason.
- **The wall sound waits for its attacker.** No zombie strikes a structure by hand yet: that comes with plan 08-18. The game already listens for it. It plays when a structure loses health while a zombie beside it strikes, with wood or metal by the material of the structure. An arrow keeps its own sound, and a repair or any other loss stays silent. Until that plan is merged the sound can only be heard in the generated files (`tools/character-audio/generate.cjs --out <folder>`).
- **One zoom for all bodies in the hub.** The figures stay comparable in size when the body changes.
- **Only the name follows the figure.** The actor nodes stay at the newest position, because the network checks compare them with the state.
- **Quick task 261222-i0x is marked as verified.** Its verifier left one question, how dark the world behind the inventory may be. The creator merged pull request 38 and asked for the row to be corrected.

## Review

Fresh agents reviewed the change in steps. The first pass covers everything up to `6f2fd223`, the next ones `0a82f823`, `9766d40c`, `09575209`, `c5c023e6` and `39498d95`. They found no P0 or P1. Most P2 and P3 findings concerned the wall sound: a blow on a person or a wound elsewhere could start or silence it, its reach was too short for walls, the first main building and frames made no sound, and a guest could hear a blow twice or miss it. The others were a weak check of the first picture and old comments. All are fixed, and the last three passes are clean.

Two notes of the reviews stay open, both older than this task: a very long profile name can make the text of the follow status three lines high, and an inventory or camp window opened within the 2 s of the transfer message can lie under that message.

## Checks

`39498d95` is the last commit that changes the game, its content or its tests. Only documents follow it.

| Check | Revision | Result |
| --- | --- | --- |
| Hosted "Basic game checks", Windows and Ubuntu | `39498d95` | passed |
| All 84 headless cases (Tier 2) | `39498d95` | 84/84 in three runs, see below |
| `camp.solo.sales`, `camp.solo.night`, `camp.solo.sites`, `survivors.solo.world`, `survivors.lan.population` with a game window | `09575209` | 5/5, before dev with quick task 261222-i0x and F2, F5 and F10 came in |
| Scenario driver tests | `39498d95` | 582/582 |
| `asset-bindings.cjs --check` | `39498d95` | 180 valid |

- **No full window run.** The creator decided on 2026-12-23 that this pull request needs none. So no picture of the real game shows F2, F5 and F10 yet, nor a survivor in front of the rock at the edge of the world (F4). A headless check covers F10 on real Godot nodes. For F2 and F5 the space was only calculated from the font and the layout: their new picture check has run on test data, not yet on a real picture. F1 and F3 were seen in pictures. F6 to F8 are measured on the real page without a window.
- **Two failures from dev.** After the merge of dev, `data.foundation` and `data.items-combat` failed on `c5c023e6` with 82/84. Quick task 261222-i0x had added section 17.6 to the specification without the checksums in the two field tables. `b371368a` corrects them; no field or value changes.
- **Three runs instead of one.** A first try on `39498d95` in three parallel parts gave 56 passes. The parts rebuilt the same folder at the same time, so 27 cases never started and one missed a file. These 28 passed in one run afterwards.
- **An expectation that changed on purpose.** `WorldProportionTests.Plants_ScaleAboutTheirBase` held the old, floating position of the berries. The rule that it checks is the same.
- **Three tests of dev that failed by chance are repaired.** The settings test asks again while the game replaces the preferences file, the food sales test waits for the cooldown of the sale cue, and the packaged game check accepts a survivor who blinks in the observed frame.

## How to reproduce

The commands are in the "How to reproduce" section of [pull request 40](https://github.com/Sebreiro/kingdom-zombies-game/pull/40). The local reports were deleted after this record was written.

## Not covered

- Nobody has listened to the two wall sounds. They were measured only.
- `--full`, Linux beyond the hosted checks, a network of several computers and four players at once were not run.
