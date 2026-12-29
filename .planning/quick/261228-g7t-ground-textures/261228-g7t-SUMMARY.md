---
phase: quick-261228-g7t
plan: 01
subsystem: presentation-world-sound
tags: [ground, textures, earth, steps, sound, hud, rally]
status: complete
requires: [quick-261227-r4g]
provides:
  - "Seven kinds of ground with pictures of their own, on the surface and in the earth below it"
  - "A ground line at screen row 624, directly above the action row"
  - "Step sounds that follow the kind of ground under the feet"
  - "A generator for the ground pictures and the ground map"
metrics:
  completed: 2026-12-29
---

# Quick Task 261228-g7t: ground of several kinds and a lower ground line Summary

The ground has pictures: seven kinds on the surface, each with its own earth below, and each with the steps that fit it. The ground line lies 84 px lower, so the empty band above the interface is gone. The rules are section 17.13 of the [specification](../../../specs/0.1/initial-spec.md); how it is built is in the [ground guide](../../../src/godot-game/game/docs/ground.md) and the [generator guide](../../../src/godot-game/tools/ground-art/docs/README.md).

## What the creator asked for

| Request | Result |
| --- | --- |
| Textures for the ground where characters walk | Every stretch of the map from -320 to 320 units has a pixel-art surface. Three variants of each kind alternate, and two kinds meet in a drawn joint |
| Textures for what is below the ground | The one dark colour is replaced by earth of the kind above it: roots, stones, layers, puddles or bones. It fades into one deep colour |
| Lower the ground so that only quick slots and interface fit | The ground line moved from screen row 540 to 624. The action row begins at row 648. The rally prompt, which stood there, is now at the top under the hint |
| Different kinds of ground | Camp yard, grass, forest floor, gravel, mud, ash and stone. Ash and stone lie around the portals, forest floor at the clearings, the yard in the camp |
| Different step sounds | Grass, leaves, gravel, mud and ash each have walk, run and backward steps; yard and stone keep the two sounds the game had. 15 new sounds |
| All textures and sounds made here | `tools/ground-art` draws the pictures; `tools/character-audio` computes the sounds. Nothing is a recording or a file from outside |

## How it works

- **Generator** (`tools/ground-art`): writes `game/assets/world/ground.svg` and `game/content/world/ground.json`, and `--check` proves that both are current.
- **Ground** (`game/foundation/ground`): reads the map, lays the tiles and answers which kind lies at a place. The pictures go on beyond both edges of the map.
- **Sound** (`game/foundation/sound`): a step asks the ground map for its kind; patches such as floors of buildings still come first.
- Saves and the network protocol are unchanged: the ground is the same fixed list for every player.

## Known limits

- The creator has not heard the 15 new step sounds. An agent cannot hear them.
- The campfire ends about 3 px above the ground line.
- No test checks where the trees of the backdrop stand, that the rally panel keeps its distance to the roster, or that the extra tiles beyond the map are drawn. Reviews and pictures cover them.
- `tests/scenarios/campaign-window/draws.json` still holds recorded rows of the old rally prompt (U-07).
- Frame times were not compared with `dev`.

## Review

Fresh agents reviewed the whole branch and then each later repair. They found no P0 or P1. Everything they confirmed is repaired: camp cues were hidden by the rally prompt, the victory card covered it, a long notice ran into it, it touched the roster box, bare earth showed beside the map in wide windows, and the trees of the backdrop stood 3 to 4 px above the line. The last review, of `16c2b6c5`, is clean.

## Checks

All 207 chosen cases have a pass: 88 with a game window and 119 without one. The runner selected 188 of the 225 active cases against `origin/dev`; 19 more of the asset pipeline were added, because sounds, the content index and the packaged game changed. The whole selection ran once. After a repair or a failure only the failed and the affected cases ran again, as the creator asked. Reports are `.local/runs/game-tests/<report>/summary.json` in the worktree and are deleted with it.

| Part | Cases | Passed | Commit | Report |
| --- | --- | --- | --- | --- |
| Basic, verification, foundation and LAN core without a window, asset data, text and world | 51 | 51 | `224f22e5` | `b2b3530c` |
| Survivors and camp without a window, packaged game; `basic.pure`, `basic.repository`, `basic.headless` and `verification.docs` again | 31 + 4 | 35 | `72629f23` | `f0b2ed86` |
| Campaign without a window | 18 | 17, then `campaign.headless.belongings` alone | `72629f23` | `fee85454`, `66bf35ca` |
| Asset pipeline: source, audio, corpses, crowds, census, permissions, export, hub source; `basic.pure` and `verification.docs` again | 19 + 2 | 21 | `16c2b6c5` | `f5a29c36` |
| Window: rendered gameplay checks | 9 | 9 | `72629f23` | `8ec15ac6` |
| Window: survivors solo | 6 | 6 | `72629f23` | `cbe1fce7` |
| Window: camp solo | 10 | 7, then the 3 failed ones | `72629f23` | `de210a7a`, `f070ef4c` |
| Window: campaign solo and expanded | 7 | 7; `campaign.solo.map` again on the last commit | `72629f23`, `16c2b6c5` | `c2ed48bc`, `e224aa13`, `4a8346dc` |
| Window, LAN: survivors, camp | 7 | 7 | `72629f23` | `1bb76b97`, `a0915d2d` |
| Window, LAN: campaign | 3 | 2, then `campaign.lan.night` alone | `72629f23`, `16c2b6c5` | `511f356d`, `4a8346dc` |
| Window, LAN: rendered LAN checks | 10 | 10 | `72629f23` | `e06c5c6e`, `024eb0fe`, `86f99f43` |
| Window: inspection hub of survivors, in three parts | 18 | 18 | `16c2b6c5` | `6999a714`, `96afe647`, `fc18bdc3` |
| Window: inspection hub of the camp | 6 | 6 | `16c2b6c5` | `91aa89fb` |
| Window: inspection hub of the campaign | 11 | 11 in two parts, after two failed runs | `16c2b6c5` | `d75ba4d6`, `9bc94414` |
| Window: hub navigation | 1 | 1; its pictures looked at | `16c2b6c5` | `3885f450` |

Cases that failed first and passed alone without a change of the game:

| Case | Error | What is known |
| --- | --- | --- |
| `campaign.headless.belongings` | `CAMPAIGN_NO_ARCHER 2` | Chance is likely, not proven: no corpse of an archer that had shot was judged in time |
| `camp.solo.window`, `camp.solo.main`, `camp.solo.danger` | too few draws, `CAMP_WAIT`, `RENDERED_DEADLINE` | Slow frames of 30 to 50 ms; another session was building at that time |
| `campaign.lan.night` | `CAMPAIGN_FRAMES 111 of 120` | Too few pictures in the span; passed on the next run |
| Inspection hub of the campaign, 11 cases | `RENDERED_PROCESS_INVENTORY` | All 11 cases passed inside both runs; the listing of processes of the test tool failed while it cleaned up. In two halves the group passed |

Also run: the solution builds with 0 warnings; `ground-art generate.cjs --check` and its 7 tests; the 17 tests of the sound generator; `asset-bindings.cjs --check` with 180 valid bindings; `check.cjs --pr` on the last commit.

## Not tested

- 18 cases of the asset pipeline that the runner left out as unaffected: items, the state of the main building, body fit, animation, other layouts and the icon of the application.
- Planned cases of later phases, among them LAN with four players.
- Linux. All runs were on Windows.
- How the steps sound.
