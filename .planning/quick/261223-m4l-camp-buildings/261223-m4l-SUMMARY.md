---
phase: quick-261223-m4l
plan: 00
subsystem: camp-people-items-presentation
tags: [barracks, sawmill, workshop, bell, night, jobs, foraging, items, people-tab, tooltip, performance]
status: complete
requires: [quick-261222-i0x, quick-261222-q4v, quick-261223-0ji, phase-08]
provides:
  - "Barracks, sawmill and workshop at fixed places of the camp"
  - "The places of the camp are the only limit on people: main building 6/8/10, barracks 10/20/30"
  - "At night everyone who is not a guard sleeps inside; buildings show how many people are inside"
  - "A bell at the main building calls everyone who is not a guard to defend the camp"
  - "Jobs worker, lumberjack and workshop master; making someone unemployed is free"
  - "Gatherers search the ground outside the camp when there is nothing to pick"
  - "Items hammer, axe, wood, potatoes and metal scraps"
  - "A job list with minus and plus in the People tab; damage and armor in the item tooltip"
metrics:
  completed: 2026-12-26
---

# Quick Task 261223-m4l: camp buildings, new jobs and a night indoors. Summary

The camp has three new buildings, three new jobs and a bell, and its people sleep indoors. The request of the creator and the answers to the questions are in the [context](261223-m4l-CONTEXT.md), the rules in section 17.9 of the [specification](../../../specs/0.1/initial-spec.md), the 38 steps in the [plan](261223-m4l-PLAN.md), the decisions made without the creator in the [decisions record](261223-m4l-DECISIONS.md), and the proof in the [verification](261223-m4l-VERIFICATION.md).

## What the creator asked for and what the game does

| Asked | In the game | Rows |
| --- | --- | --- |
| Barracks give places; the main building 6 / 8 / 10, the barracks 10 / 20 / 30 | The places are the only limit on people. The old limit of the fireside is gone. A new run starts with 6 people on 6 places | 07, 09 |
| At night everyone who is not a guard sleeps inside; buildings show how many are inside | They walk in at dusk, cannot be hit there and come out at dawn. The label over the building and its panel show the number | 11, 16 |
| A bell | At the main building. Everyone who is not a guard comes out, takes a better weapon from the stash, defends, and goes back 20 seconds after the last threat | 12, 18 |
| A sawmill with 2 / 4 / 6 lumberjacks, an own store, sound and animation | The store holds only wood (20 / 40 / 60; the creator corrected "food" to "wood"). The saw moves and sounds while people work. In the evening they carry the wood to the stash | 13, 16, 17 |
| A workshop with one worker and a queue | One click adds a product to a queue of eight: axe, hammer, bow, arrows, wooden club. The master fetches wood, works by day and carries the products home in the evening | 14, 18 |
| Only workers build and repair, with hammers from the stash | Yes; the stash of a new run has 10 hammers and 10 axes | 08 |
| Making someone unemployed costs nothing | Yes, and a job change works wherever the person is | 08, 10 |
| Gatherers also search the ground | With nothing to pick, they go outside the camp and bring small amounts of potatoes, arrows, metal scraps and wood | 15, 17b |
| Hammer and axe do damage | 14 and 22. They wear only in a fight | 02, 05 |
| A good interface for many jobs and people | A job list with minus and plus in the People tab | 19, 21 |
| Damage and armor in the item tooltip | `Damage n`, `Armor n%` | 23 |
| Zombies attack the buildings | Not here. The creator put it on the backlog (roadmap item 999.19). Until then the zombies of the campaign walk past the three buildings; only arrows and spit that meet one on their way damage it (U-74) | 01 |

All numbers are in configuration files (`buildings.json`, `jobs.json`, `run.json`, `items.json`, `combat.json`).

## Together with the zombie campaign

The creator decided that the zombie campaign (#37) goes into `dev` first. It was merged into this branch on 2026-12-26. Where both branches had a rule, section 17.9 says which one holds:

- At dawn people stay inside while a zombie is near the door. The people list, the barracks and a waiting order say why, and the bell calls them out. Lumberjacks stay in the sawmill in the same way in the evening (U-65, U-72, U-75).
- A defender goes to the guard post nearest to the nearest zombie that the players can know of (U-61, U-66).
- Minus takes a warrior at home before one who is out with the squad (U-64).
- People who flee close together share one "Danger" sign (U-69).
- The LAN protocol number is 6 and the number of the saved state is 2 (U-63).

## Older faults repaired on the way

- **#45:** nine small details of the generated character pictures were not drawn.
- **A guest's late world (U-48):** after a short time of slow network a guest drew everything 0.7 seconds late for about 17 seconds. Now it is about one second.
- **Speed with 40 people (U-50):** a day frame took 19.4 ms and takes 12.0 ms; at night 4.5 instead of 9.9 ms, in the alarm 15.6 instead of 23.5 ms (Debug build). A camp of 6 people is unchanged.
- **The verification runner (U-43):** it could hang when it stopped a child process.
- **The hub check (U-53):** its time limit counted the preparation too and left almost no room.
- **People at work (U-54):** they turn to their work and stand beside each other, and at every clearing each axe meets a tree. Before, some hammered with the back to the building, all stood on one spot, and on the right side they chopped the air.
- **On the ground (U-54):** the wooden walls, the wooden tower, the signs of their sites and the portals stand on the ground line. Before, they hung a little above it.
- **HUD text (U-54)** has an outline, so it is readable over bright leaves.
- **The test selection (U-55):** six data checks are now chosen when only the specification or a field table changes.

Three older faults were filed and not repaired: #46 and #47 (saved runs, U-24) and #51 (Chinese characters and emoji in the player list of the HUD, U-56).

## Reviews

Every group of rows was reviewed by a fresh agent (reviews A to J), and the findings were repaired in rows 09b, 12b, 15b, 16b, 17b, 18b to 18d, 19b, 22b, 23b and G to K. A separate agent then compared the code with the request, the plan and the specification; it found no gap in the game. After that, pictures of the real game showed seven more flaws. Fix row L and two later repairs closed them; reviews found one of the repairs incomplete, and fix rows M and N closed that. A last review (O) of the repairs on the ground line asked for a stronger test and the same repair in the inspection hub; both are done. The final pass ran on the result, with the merges of `dev` (#48 and #49). After the merge with the zombie campaign three more fresh reviews read the merged game. They asked for the rules at dawn and at the bell, and for the words and signs of U-69 and U-72; all of it is done.

## Checks

All 202 selected cases passed on the game with the zombie campaign on 2026-12-26: 88 with a game window and 114 without one. One complete run was done; the failed cases and the cases of the repaired places ran again on `b8bb53d1` and `76e5e742` (U-68). No failure came from the rules of the game. Before the merge all 163 cases of that time had passed on `71bd723f`.

| Check | Result |
| --- | --- |
| `check.cjs --pr` | 4/4, with 3869 of 3869 .NET tests |
| Selected cases | 202 of 202 |
| Self-tests of the scenario drivers and the catalog | 1091 of 1091 |
| Asset bindings | 180 valid |
| Four art and sound generators | their files are current |

The reports are in the [summary of row 38c](261223-m4l-38c-SUMMARY.md), those of the pass before the merge in the [summary of row 38b](261223-m4l-38b-SUMMARY.md).

## What is left for a person

Nothing here blocks the merge.

1. Listen to the four new sounds: `node src/godot-game/tools/character-audio/generate.cjs --out .local/temp/listen` writes them as WAV files (`camp.bell`, `saw.stroke`, `workshop.work`, `forage.dig`).
2. Play with two computers: does a guest hear the saw, and is the bell loud enough there?
3. Play a day with about 40 people: does it feel smooth?
4. Decide whether 40 people are enough (U-03).
