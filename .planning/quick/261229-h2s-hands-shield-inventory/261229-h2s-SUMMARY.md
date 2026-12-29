---
phase: quick-261229-h2s
plan: 01
subsystem: combat-inventory-presentation
tags: [hands, shield, bow, inventory, durability, main-building, lan]
status: complete
requires: [quick-261228-g7t]
provides:
  - "A button and an interval of its own for each hand of a player's survivor"
  - "The wooden shield IT-31, which stops arrows and spit from the front while it is held up"
  - "The action Cancel shot"
  - "A count plate on filled containers and more facts in the item details"
  - "A dark inside behind the openings of the main building"
metrics:
  completed: 2026-12-30
---

# Quick Task 261229-h2s: a button for each hand, a shield and clearer item facts Summary

Each hand of a player's survivor has its own button and its own interval, a wooden shield stops arrows, and a drawn bow can be let down. The inventory marks filled containers and tells what an item costs or gives. The rules are section 17.14 of the [specification](../../../specs/0.1/initial-spec.md); how it is built is in the [hands and items guide](../../../src/godot-game/game/docs/hands-and-items.md); the decisions made without the creator are in [DECISIONS](261229-h2s-DECISIONS.md) (U-01 to U-39).

## What the creator asked for

| Request | Result |
| --- | --- |
| Right hand by the left mouse button, left hand by the right one | The actions "Right hand" and "Left hand" replace "Attack". Each hand uses what it holds: a weapon strikes, an empty hand punches, the bow draws, a shield goes up. Each hand waits only for its own interval; a held button strikes again when that interval is over. Both buttons can be changed on the controls page, and an old "Attack" button is read as "Right hand" |
| A one-hand shield to cover from arrows | IT-31 Wooden shield, for either hand. Held up by the button of its hand, it stops an arrow or a spit that comes from the front. A stop costs 5 stamina and 1 durability. The workshop makes it from 3 wood; the starting stash holds five |
| A button to cancel a bow shot | The action "Cancel shot" (Q) lets the string down without a shot; so does the button of the hand that holds the arrows. Nothing is paid and no arrow leaves the stack |
| A mark on the icon of a container that has items | An orange plate in the lower left corner with the number of items directly inside, on every icon of the inventory. An empty container has none |
| Stamina in the description of weapons and of every item that drains it | "Stamina N per strike" for melee weapons, "per shot" for the bow, "Stamina 5 per block" for the shield, in the detail card and the HUD tooltip |
| Health in the description of food | "Health +N" and "Stamina +N" |
| "Durability" in place of "condition" | Everywhere a player sees the wear of an item. One sound title keeps the word, because the creator's approval of the sounds covers it (U-15) |
| The backdrop shows through windows and doors of the main building | From tier 2 on a dark inside is drawn behind the door, the windows and the holes of damage, in every state and at every time of day |
| Full tests only at the end, after a fix only the failed ones | Done so; the table below names each part |
| Draft pull request first, ready and green at the end | [PR 63](https://github.com/Sebreiro/kingdom-zombies-game/pull/63) |

## How it works

- **Core** (`core/combat`): `RunHands` names the hand of an attack and keeps the last strike of each hand in memory only. `RunShields` decides when a shield is up, when it comes down by itself and when it stops a projectile. Nothing of this is saved, so the save format keeps version 2.
- **Network**: protocol version 10 (search tag `KZ10?`). An attack names its hand; the new request `guard` raises or lowers a shield. The public rows show the striking hand and the raised shields, the private status has the interval of each hand and the count of a container.
- **Client** (`game/foundation`): `FoundationHandInput` turns a held button into strikes, a draw or a raised shield; `RigGuard` draws the guard pose; `CampArtInside` draws the inside of the main building.
- **Content**: the item IT-31, the `shields` table in `combat.json`, the sixth workshop product, texts for the notices and the item facts.
- **Proof**: the saved scenario `survivors.headless.shield` and the debug fixture mode `shield`.

## Known limits

- The creator has not played it. Pictures of the shield poses, the stopped arrow, the HUD tile, the count plate and the hall were looked at by an agent.
- A stop does not ask for the height of the contact: an arrow that would hit the legs is stopped too (specification 17.14).
- A character without a player raises its shield only while an enemy is within 16 u, so arrows from farther away hit it (U-38).
- While its holder eats, a shield raised in the right hand is not drawn for about a second, but still stops (U-36).
- A press made while a hand still recovers can send one request too many; the HUD may then say "Attack cooling down." once after a strike that did happen (U-34).
- After a weapon changes the hand, a press during the weapon's old interval is refused and holding does not strike later; the button must be pressed again.
- The content reader accepts a shield with a wear of 0 (U-37).
- Other harness scenes of the asset pipeline (`ui-kit`, `main-buildings`, `world`, `text-data`) still quit without the step against the engine's exit crash; see [engine defects](../../../docs/workflow/engine-defects.md).

## With Phase 9 (PR 61)

Both branches change the same places, so the one that is merged second has work to do. The order is the creator's decision; PR 63 first is the simpler way, by the word of the Phase 9 session.

- Protocol number: this task has 10; Phase 9 takes 11 if it comes second.
- Both add a specification section 17.14; the second takes the next number.
- Phase 9 moves the control bindings to `local-preferences.json` and removes `controls` from `survivors.json`; the three new actions must move with them.
- Phase 9 asks for a purpose of every rule-file field in `field-notes.json`; the `shields` table and IT-31 need entries then.
- Phase 9 stores rule files in saves; if this task lands after it, the new table needs a conversion step.

## Review

Fresh agents reviewed the branch three times: the hands, the shield rule, and the late repairs. Everything they confirmed is repaired: the shield of a survivor that passed to a waiting player stayed up, and a button held from before the hand was ready never struck. The last review, of `b907e1fa`, found no defect in the game code; it reverted each repair once to see that the new tests fail without it. Since then only a test, the camp sample, the asset harnesses and documents changed.

## Checks

All 226 active cases have a pass: 88 with a game window and 138 without one. The runner selected 199 of them against `origin/dev`; the 27 other cases of the asset pipeline were added, so no active case was left out. The whole set ran once, in parts. After a repair or a failure only the failed and the affected cases ran again, as the creator asked. Reports are `.local/runs/game-tests/<id>`; they are deleted with the task. The commits `5655cc8c` and `e28e4517` differ from `5b4a1762` by one test, the camp sample, the asset harness scenes, documents and the stored checksums; the game code is the same.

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

Cases that failed first:

| Case | Error | What is known |
| --- | --- | --- |
| `asset-pipeline.layouts.camp` | `CAMP_BENCH_CONFIG`, then `INVENTORY_METADATA content/config/food-wildlife.json` | A fault of this task. The camp sample listed five workshop products, and the project of the case lacked the food table that the item facts now read. Repaired (U-39) |
| `asset-pipeline.layouts.inventory` | `CHILD_FAILED common.bow inventory-native {"code":3221225501}` | The check itself had passed; the engine crashed while it quit. This is the finalizer crash in [engine defects](../../../docs/workflow/engine-defects.md). The inventory, session and audio harness scenes have the known step against it now; the case passed six times in a row after that |
| `basic.headless` | `SUBJECT_TIMEOUT input ack solo click-world` | Frames of up to 336 ms while two other test runs and a build loaded the PC. It passed alone, and CI passes it on both systems |
| The 4 held-out inspection cases | `RENDERED_HELPER_DEADLINE`, then `RENDERED_PROCESS_INVENTORY` | The time budget of the group ran out while another session compiled at 100 % CPU; three of the four had passed inside the run. On a quiet PC the group passed. Its cases took 231, 147, 206 and 437 s there, against allowances of 320, 150, 230 and 470 s, so this group needs a quiet PC |
| `asset-pipeline.text.compatibility`, in the rerun of the affected cases | its limit of 60 s | Other test runs loaded the PC; it passed three times alone |

After the repair of the two asset cases, 27 asset and repository cases that the repair could change and the two document cases ran again on the same files (commit `768466f5` in a second worktree, the tree of `5b4a1762`): the layouts, the audio cases, data, text, source, the census and `basic.repository`. All have a pass.

Also run: the solution builds with 0 warnings; `asset-bindings.cjs --check` with 180 valid bindings; the tests of the catalog (59) and of the scenario drivers (212 and 151); `check.cjs --pr` on the last commit; CI on the pull request is green on Windows and Ubuntu.

## Not tested

- Planned cases of later phases, among them LAN with four players.
- Linux beyond the basic checks of CI. All other runs were on Windows.
- How it plays. The numbers of the shield (5 stamina and 1 durability for a stop, a durability of 100, 3 wood) are a first balance for the creator to judge.
- Frame times were not compared with `dev`.
