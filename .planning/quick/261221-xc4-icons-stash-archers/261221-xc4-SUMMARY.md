---
phase: quick-261221-xc4
plan: 01
subsystem: inventory-and-camp-presentation
tags: [icons, inventory, stash, economy, archers, rig]
status: complete
requires: [quick-261219-m5e, quick-261221-lln]
provides:
  - "One generated vector icon sheet for all 24 items, drawn from the character art"
  - "Initial stash with at least five of every item and 2000 money; money stacks to 500"
  - "Tower and main-building archers drawn with the survivor rig; specification amendment 17.4"
affects:
  - src/godot-game/tools/character-rig
  - src/godot-game/game/foundation/inventory
  - src/godot-game/game/foundation/camp
  - src/godot-game/game/content/config
  - specs/0.1/initial-spec.md
key-files:
  created:
    - src/godot-game/tools/character-rig/lib/icons.cjs
    - src/godot-game/game/assets/characters/rig/icons.svg
    - src/godot-game/game/foundation/camp/cues/CampArcher.cs
    - src/godot-game/game/foundation/camp/cues/CampArcherArt.cs
    - src/godot-game/tests/verification/CampArcherTests.cs
  modified:
    - src/godot-game/game/foundation/inventory/FoundationInventoryArt.cs
    - src/godot-game/game/content/config/run.json
    - src/godot-game/game/content/config/items.json
    - specs/0.1/initial-spec.md
    - specs/0.1/assets-and-resources.md
decisions:
  - "The creator chose 2000 money in total, in stacks of 500"
  - "The creator chose an archer with a cap and coat; trousers, boots and the bow complete the outfit"
  - "The branch starts on top of pull request 33, which must be merged first"
  - "An arrow of a tower or main-building archer leaves at the survivor's release height above the archer's feet"
metrics:
  completed: 2026-12-22
plan_head_before: 3ceff624
plan_head_after: 3a4ffdc1
---

# Quick Task 261221-xc4: item icons, starting stash and tower archers Summary

The three requests of the creator are done in one pull request. The steps and decisions are in the [plan](261221-xc4-PLAN.md).

## What changed

| Request | Result |
| --- | --- |
| Inventory icons | The character art generator writes one vector sheet with an icon for each of the 24 items. A held item reuses the drawing the character holds. Clothing, armor and bags use the colors and details of the worn piece, seen from the front. The inventory grid, equipment slots, quick slots and the food page read this sheet |
| Starting stash | All 24 items, five or more of each, 113 stacks on 5 pages. Money is 2000 in four stacks of 500 (the money stack limit was 100) |
| Archers | Tower and main-building archers are the survivor rig in a coat, cap, trousers and boots with a bow. They aim at the target, release and nock. Specification amendment 17.4 |

## Behaviour changes that follow

- Camp survivors take equipment from the stash by the existing rules. With the new stash they put on armor, helmets, bags and metal bats soon after the start, so they are tougher early, and the stash holds five of each only when the run begins.
- Arrows of the archers now leave from the archer's bow height on every tower level, so their start points moved slightly.

## Review

A fresh agent reviewed the branch. It found no blocker. Three findings were scenarios that still expected the old stash; they were fixed. Smaller findings were fixed or documented: a false release from an arrow on the ground, a clock that goes back, and three documents.

Not covered by a test: pruning, the per-frame build limit and disposal in `CampArcherArt`. Icon rotation and icons lying in the hand slots were looked at in the rendered captures only.

The agent looked at the rendered captures of the inventory, stash pages, food page, tower and main building.

## Checks

All commands run from the repository root with `KZ_GODOT` set to the pinned Godot 4.7.2 console executable. The results are for the code at `3a4ffdc1`, before the merge described in [After the merge of dev](#after-the-merge-of-dev).

| Check | Command | Revision | Exit | Result |
| --- | --- | --- | --- | --- |
| All 110 required checks without a game window | `node src/godot-game/tools/game-tests/check.cjs --case <the 110 ids>` (ids from `--list`: status `required`, no game window) | 3a4ffdc1 | 0 | PASS 110/110, run `7925f0d7` |
| Pull request set | `node src/godot-game/tools/game-tests/check.cjs --pr` | 290576a7 | 0 | PASS 4/4, run `14bf7eb7` |
| Pure tests | `node src/godot-game/tools/game-tests/check.cjs --tier 1` | 290576a7 | 0 | PASS 1/1, run `bd048d89` |
| Window tests, full set | `node src/godot-game/tools/game-tests/check.cjs --tier 3 --review .local/temp/review.json` | bb49f4bb | 1 | 59/64 passed, run `542d3139`; the 5 failures are explained below |
| Window tests, the 5 failures again | `node src/godot-game/tools/game-tests/check.cjs --case <the 5 ids> --review .local/temp/review.json` | 290576a7 | 1 | NEEDS_REVIEW: 5/5 objective checks passed, run `38687e43`; the open review is the hub image judgment |
| Asset bindings | `node src/godot-game/tools/verification/asset-bindings.cjs --check` | 3a4ffdc1 | 0 | PASS, valid=180 |

Every one of the 64 window tests passed in one of the two runs. The full window set was not repeated in one run on `3a4ffdc1`: the commits after `bb49f4bb` change test tools, test sources and documents, not the game.

Failures in the earlier runs and their causes:

| Run | Failure | Cause and result |
| --- | --- | --- |
| Window set at `bb49f4bb` | `rendered.resources` | The new `icons.svg` was not in the list of declared resources. Fixed in `290576a7` with a control case |
| Window set at `bb49f4bb` | `phase07.lan.purchase`, then `sales` and `sites` | The host window lost the focus and received no input; the other two failed as a result. Passed when run again |
| Window set at `bb49f4bb` | `hub-navigation` | Its 180 s limit ran out after 94 s of preparation. Passed when run again |
| `--tier 2` at `290576a7`, 80/83, run `755588e7` | `lan-checks.network.lifecycle`, `idle-poll` | `DESKTOP_LOCKED`: another window test run on the same computer held the desktop. Passed in the 110-check run |
| `--tier 2` at `290576a7` | `asset-pipeline.appearance.crowds` | The engine crashed at exit (0xC0000005). Pull request 33 fixes this in `52969303`, so its head was merged into this branch. Passed in the 110-check run |

## After the merge of dev

Pull request 35 reached `dev` first and renamed the tests by purpose. Commit `bdd17ee7` merges pull request 33 with `dev` (`8d7c565e`) into this branch: the values of this branch are kept under the new names. `a8d69afe` regenerates the asset bindings.

At `a8d69afe`, `--pr` passed 4/4 (run `0cae7ae1`), the docs group 40/40 (run `cd7f7ca3`) and the asset bindings are valid (180). After pull request 33 was squashed into `dev`, `4cd88125` merged `dev` again without a file change. At `4cd88125`, the 21 headless scenarios of `survivors.headless` and `camp.headless` passed (exit 0, run `5a543098`). The creator chose to run only these critical tests, so the other checks without a window and the window tests did not run on the merged code.

## Known gaps

- The count of a one-cell money stack (`500`) covers most of its coin icon. The text size is fixed at 16 px by the interface contract, and `100` had the same width before.
- The hub image judgments of tier 3 are open for the creator, as before.
- In the main-building sheet, which only the inspection view shows, the `chest-open` and `chest-closed` frames look swapped. This was found, not changed.
