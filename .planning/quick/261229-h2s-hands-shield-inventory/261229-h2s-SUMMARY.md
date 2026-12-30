---
phase: quick-261229-h2s
plan: 01
subsystem: combat-inventory-presentation
tags: [hands, bow, inventory, durability, main-building, lan]
status: complete
requires: [quick-261228-g7t]
provides:
  - "A button and an interval of its own for each hand of a player's survivor"
  - "The action Cancel shot"
  - "A count plate on filled containers and more facts in the item details"
  - "A dark inside behind the openings of the main building"
metrics:
  completed: 2026-12-30
---

# Quick Task 261229-h2s: a button for each hand and clearer item facts Summary

Each hand of a player's survivor has its own button and its own interval, and a drawn bow can be let down. The inventory marks filled containers and tells what an item costs or gives. The rules are section 17.14 of the [specification](../../../specs/0.1/initial-spec.md); how it is built is in the [hands and items guide](../../../src/godot-game/game/docs/hands-and-items.md); the decisions made without the creator are in [DECISIONS](261229-h2s-DECISIONS.md).

The task also built a wooden shield. On 2026-12-30 the creator decided: "remove shield for now. It is not what I wanted. We will discuss it later." The shield is out of code, content, tests and documents (U-40). The finished shield work is kept on the branch `feature/261229-h2s-shield` (commit `14cbb2af`).

## What the creator asked for

| Request | Result |
| --- | --- |
| Right hand by the left mouse button, left hand by the right one | The actions "Right hand" and "Left hand" replace "Attack". Each hand uses what it holds: a weapon strikes, an empty hand punches, the bow draws. Each hand waits only for its own interval; a held button strikes again when that interval is over. Both buttons can be changed on the controls page, and an old "Attack" button is read as "Right hand" |
| A one-hand shield to cover from arrows | Built, then taken out by the creator's decision of 2026-12-30. Not in this pull request; kept on the branch `feature/261229-h2s-shield` for the later discussion |
| A button to cancel a bow shot | The action "Cancel shot" (Q) lets the string down without a shot; so does the button of the hand that holds the arrows. Nothing is paid and no arrow leaves the stack |
| A mark on the icon of a container that has items | An orange plate in the lower left corner with the number of items directly inside, on every icon of the inventory. An empty container has none |
| Stamina in the description of weapons and of every item that drains it | "Stamina N per strike" for melee weapons and "per shot" for the bow, in the detail card and the HUD tooltip |
| Health in the description of food | "Health +N" and "Stamina +N" |
| "Durability" in place of "condition" | Everywhere a player sees the wear of an item. One sound title keeps the word, because the creator's approval of the sounds covers it (U-15) |
| The backdrop shows through windows and doors of the main building | From tier 2 on a dark inside is drawn behind the door, the windows and the holes of damage, in every state and at every time of day |
| Full tests only at the end, after a fix only the failed ones | Done so; after the removal of the shield only a required minimum ran, as the creator asked. The tables below name each part |
| Draft pull request first, ready and green at the end | [PR 63](https://github.com/Sebreiro/kingdom-zombies-game/pull/63) |

## How it works

- **Core** (`core/combat`): `RunHands` names the hand of an attack and keeps the last strike of each hand in memory only. Nothing of this is saved, so the save format keeps version 2. A leaving player's survivor rests at once (`RunPosture.Rest`): the string of a drawn bow comes down and the bag closes.
- **Network**: protocol version 9 (search tag `KZ9?`). An attack names its hand. The public rows show the striking hand; the private status has the interval of each hand and the count of a container.
- **Client** (`game/foundation`): `FoundationHandInput` turns a held button into strikes or a draw; `CampArtInside` draws the inside of the main building.
- **Content**: the two hand actions and "Cancel shot" with their buttons, texts for the notices and the item facts.

## Known limits

- The creator has not played it.
- A press made while a hand still recovers can send one request too many; the HUD may then say "Attack cooling down." once after a strike that did happen (U-34).
- After a weapon changes the hand, a press during the weapon's old interval is refused and holding does not strike later; the button must be pressed again.
- Four harness scenes of the asset pipeline (`ui-kit`, `main-buildings`, `world`, `text-data`) still quit without the step against the engine's exit crash; see [engine defects](../../../docs/workflow/engine-defects.md).
- The held-out inspection cases need a quiet PC: they ran close to their time allowances.

## With Phase 9 (PR 61)

Both branches change the same places, so the one that is merged second has work to do. The creator decided on 2026-12-30 that PR 63 goes in first.

- Protocol number: this task has 9; Phase 9 takes 10.
- Both add a specification section 17.14; Phase 9 takes the next number.
- Phase 9 moves the control bindings to `local-preferences.json` and removes `controls` from `survivors.json`; the three new actions must move with them.

## Review

Fresh agents reviewed the branch four times: the hands and the inventory, the shield rule, the late repairs, and the removal of the shield. Everything they confirmed is repaired. The review of the removal read every changed line of the game code and found no defect: nothing of the kept features changed, the rows of the host and the readers of the client agree again field by field, and no kept behaviour lost its only test.

## Checks

The checks ran in two rounds. The full set ran once on the state with the shield. After the shield was taken out, only a required minimum ran, as the creator asked ("Don't run all tests - only required minimum").

### Before the removal: all 226 active cases

All 226 cases that were active then have a pass: 88 with a game window and 138 without one. The runner selected 199 of them against `origin/dev`; the 27 other cases of the asset pipeline were added. After a repair or a failure only the failed and the affected cases ran again. The removal changed the game code of the hands, the cancel, the inventory and the main building only by taking the branches of the shield out, as its review confirmed. Reports were `.local/runs/game-tests/<id>`; they are deleted.

| Part | Cases | Passed | Commit | Report |
| --- | --- | --- | --- | --- |
| Asset pipeline without a window | 53 | 51, then `layouts.camp` and `layouts.inventory` after their repair | `5655cc8c`, `5b4a1762` | `84d46855`, `36fcae9b` |
| Basic, verification, foundation and LAN core without a window | 35 | 34, then `basic.headless` alone | `e28e4517`, `5b4a1762` | `6144cba9`, `36fcae9b` |
| Survivors and camp without a window, packaged game | 32 | 32 | `5b4a1762` | `725ab07f` |
| Campaign without a window | 18 | 18 | `5b4a1762` | `819ad900` |
| Window: rendered gameplay checks | 9 | 9 | `5b4a1762` | `619ae7e8` |
| Window: survivors solo | 6 | 6 | `5b4a1762` | `a5776a61` |
| Window: camp solo | 10 | 10 | `5b4a1762` | `c66c0a42` |
| Window: campaign solo and expanded | 7 | 7 | `5b4a1762` | `f8da5b67` |
| Window, LAN: survivors, camp | 7 | 7 | `5b4a1762` | `758d69af` |
| Window, LAN: campaign | 3 | 3 | `5b4a1762` | `640e4f58` |
| Window, LAN: rendered LAN checks | 10 | 10 | `5b4a1762` | `cf99cf09` |
| Window: inspection hub of survivors, in three parts | 18 | 14, then the 4 held-out cases on a quiet PC | `5b4a1762` | `c8d3bdb6`, `156a865c`, `ea299dfa`, `25e8f2b2` |
| Window: inspection hub of the camp | 6 | 6 | `5b4a1762` | `3f1e8996` |
| Window: inspection hub of the campaign, in two parts | 11 | 11 | `5b4a1762` | `3bc28d78`, `3bb6c676` |
| Window: hub navigation | 1 | 1; its pictures looked at | `5b4a1762` | `1f49ff7d` |

Cases that failed first in that round:

| Case | Error | What is known |
| --- | --- | --- |
| `asset-pipeline.layouts.camp` | `CAMP_BENCH_CONFIG`, then `INVENTORY_METADATA content/config/food-wildlife.json` | The camp sample had not followed the sixth workshop product of the shield, which is gone again. The second cause stays repaired: the project of the case lacked the food table that the item facts read (U-39) |
| `asset-pipeline.layouts.inventory` | `CHILD_FAILED common.bow inventory-native {"code":3221225501}` | The check itself had passed; the engine crashed while it quit. This is the finalizer crash in [engine defects](../../../docs/workflow/engine-defects.md). The inventory, session and audio harness scenes have the known step against it now |
| `basic.headless` | `SUBJECT_TIMEOUT input ack solo click-world` | Frames of up to 336 ms while two other test runs and a build loaded the PC. It passed alone |
| The 4 held-out inspection cases | `RENDERED_HELPER_DEADLINE`, then `RENDERED_PROCESS_INVENTORY` | The time budget of the group ran out while another session compiled at 100 % CPU. On a quiet PC the group passed; its cases took 231, 147, 206 and 437 s there, against allowances of 320, 150, 230 and 470 s |

### After the removal: the required minimum

The catalog has 225 active cases now; the scenario of the shield is gone. The rigs, the animations, the items, the combat rules, the buildings, the camp sample and the starting stash are byte-equal to `origin/dev` again.

| Check | Result | Commit |
| --- | --- | --- |
| Solution build | 0 warnings, 0 errors | `3b639414` |
| `asset-bindings.cjs --check` | 180 valid bindings | `3b639414` |
| `basic.repository` and the 25 asset cases whose files changed: data (6), text (4), the layouts of camp, inventory and identity, source (3), census, permissions, body fit, animation (4), corpses, crowds | 26 of 26 | `3b639414` |
| `docs.navigation`, `docs.portable` | 2 of 2 | `3b639414` |
| Scenarios without a window: survivors (7), the packaged game, LAN protocol, discovery and network (4), camp workshop and hauling, campaign archetypes and LAN waves | 16 of 16 | the last commit |
| `check.cjs --pr`: strict build, repository, all 4,144 pure tests, the basic headless run | 4 of 4 | the last commit |
| Node tests: catalog (59), scenario drivers (212, 151, 183, 474, 19), rig generator (18, 2) | all pass | `3f9e91dc` |
| CI on the pull request | green on Windows and Ubuntu | the last commit |

## Not tested

- After the removal: every case with a game window, the other scenarios without a window, and the audio and session layout cases. They passed in the first round; the removal did not change their inputs beyond what the checks above cover, by the review.
- Planned cases of later phases, among them LAN with four players.
- Linux beyond the basic checks of CI. All other runs were on Windows.
- How it plays.
- Frame times were not compared with `dev`.
