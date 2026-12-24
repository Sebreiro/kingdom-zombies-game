---
phase: 261223-m4l-camp-buildings
plan: 23b
subsystem: specification, camp numbers, asset plan
tags: [specification, config, assets, documentation]
requires: [rows 01, 02, 06, 07 to 22]
provides: [section 17.9 as built, sawmill and forage numbers, asset plan as built]
affects: [rows 24 to 34, Phase 8 merge]
key-files:
  modified:
    - specs/0.1/initial-spec.md
    - specs/0.1/assets-and-resources.md
    - src/godot-game/game/content/config/buildings.json
    - src/godot-game/game/content/schema/fields-buildings.json
    - src/godot-game/game/content/schema/fields-foundation.json
    - src/godot-game/game/content/schema/fields-items-combat.json
    - docs/content/fields.md
    - src/godot-game/game/content/packs/text-data.json
    - src/godot-game/game/content/packs/compatibility.json
    - src/godot-game/game/content/packs/delivery.json
    - src/godot-game/game/content/pack-index.json
decisions:
  - "One wood takes 60 seconds; the stores 20 / 40 / 60 stay, a full crew fills them to about 90 % by the evening"
  - "Forage: nothing 7; potatoes 1 to 2 weight 4; arrows 1 to 3 weight 2; metal scraps 1 weight 3; wood 1 weight 3"
  - "New rules for older sections stand in 17.9 and name the old sentence; the old sentence stays in place"
status: complete
completed: 2026-12-24
actuals:
  tokens: 171800
  tasks: 3
  commits: 5
plan_head_before: 8c3f6d0a
plan_head_after: dbf0f34112a37dca30ed5079cac4417b8d7dc9b3
---

# Row 23b: The specification, the numbers and the asset plan say what was built. Summary

Section 17.9 states the rules of the built game, one wood takes 60 seconds, foraging is a small extra, and the asset plan names the new pictures, sounds and the job list. The hash chain is closed and the strict build passes on the last commit. No test ran and the game was not started.

**One place of the built game does not do what the creator asked. It is not written into the specification.** The creator said that the item tooltip shows damage and armor and that this covers every item. The tooltip of the hand tiles in the HUD does not: `src/godot-game/game/foundation/hud/HudPaneActions.cs`, `DrawTile`, about line 168, shows name, count and condition only. All tiles of the inventory windows and the products of the workshop show the lines. The row notes planned this for a client fix row, and it was not done there.

| Commit | Content |
| --- | --- |
| `af4fe4f2` | Section 17.9 as built, with the field tables that quote it |
| `2de4133e` | The numbers of U-21 and U-23, with their tables and sentences |
| `86bfd9bc` | The asset plan |
| `062c1c9f` | Field reference and text pack |
| `dbf0f341` | Bindings alone |

`tokens` is the size of the whole diff divided by four. Most of it is generated JSON on long lines.

## Numbers of task 2

The program is `.local/temp/261223-m4l/row23b/Program.cs`, its output `output.txt` beside it. It compiles the real `ForageRandom.cs`, `ForageSettings.cs`, `ForageFind.cs` and `ReplayRandom.cs`, so seed, distance and find are the draws of the game. Walk, daylight check, delivery and the saw arithmetic are a step model of 50 ms that I wrote after `ForageDuty`, `ForageSearch` and `CampSawmill`, with the numbers from the configuration files. It is not the game itself. Averages of 1,000 runs, one gatherer, own load 5 kg, no berries, no danger.

| Foraging from dawn to dusk | Searches | Wood | Potatoes | Arrows | Scraps |
| --- | ---: | ---: | ---: | ---: | ---: |
| Wanted (U-23) | | 3 | 6 | 4 | 3 |
| Old numbers, no wall (border 12 u) | 20.0 | 6.2 | 11.4 | 7.3 | 4.5 |
| New numbers, no wall (border 12 u) | 21.2 | 3.3 | 6.7 | 4.4 | 3.4 |
| New numbers, first wall (25 u) | 17.6 | 2.7 | 5.5 | 3.7 | 2.8 |
| New numbers, second wall (75 u) | 10.7 | 1.6 | 3.2 | 2.2 | 1.6 |
| New numbers, first wall, starts at second 200 | 11.6 | 1.8 | 3.6 | 2.4 | 1.8 |
| New numbers, first wall, own load 28 kg | 15.6 | 2.4 | 4.8 | 3.3 | 2.5 |

| Value | Old | New |
| --- | --- | --- |
| `sawmill.secondsPerWood` | 30 | 60 |
| `foraging.nothingWeight` | 3 | 7 |
| IT-28 Potatoes, least / most / weight | 1 / 3 / 4 | 1 / 2 / 4 |
| IT-02 Arrows | 1 / 4 / 2 | 1 / 3 / 2 |
| IT-29 Metal scraps | 1 / 2 / 2 | 1 / 1 / 3 |
| IT-27 Wood | 1 / 2 / 3 | 1 / 1 / 3 |

Store of the sawmill at the evening (second 555), lumberjacks that walk in at dawn:

| Lumberjacks | Store | 30 s per wood | 60 s per wood |
| ---: | ---: | --- | --- |
| 2 | 20 | full at second 302 | 18 wood, 90 % |
| 4 | 40 | full at second 302 | 36 wood, 90 % |
| 6 | 60 | full at second 302 | 54 or 55 wood, 90 to 92 % |

The evening carry needs two trips for each lumberjack, about 6 of the 45 seconds. The store sizes stay.

Compared: a lumberjack makes about 9 wood a day, a forager about 3. All plants together give at most 44 food a day, 28 of it near the camp, at 3 seconds for each item; a forager brings about 6 potatoes.

## What was added and left out

Where the sentence of a summary and a later row differ, the later one is in the section:

- Wrong, because row 15b changed the code: "The gatherer searches from up to 2 u beside the spot." Code, configuration and section say 4 to 14 u.
- Wrong, because row 12b and the check at the job change publication changed it: a sleeper that gets a guard job leaves "at the next step". It is outside at once.
- Replaced by row 12b: A4 of row 12 (a weapon in the pack). Replaced by row 18c: the first two sentences of 18b.
- Changed as row 12 itself proposed: S3 (one try at the stash) and S9 (a guard that gets a civilian job during an alarm).
- "An axe, a wooden club and a bow do not fit a pack" (row 14) is too strong: the code tries the pack first and then a free hand. The section says that.
- Already said, so not repeated: the player carries no money and the stash holds 2,000 (sections 2.1 and 6.1), the bell costs nothing, clearing gives no wood, the 60 seconds and 3 wood of an axe.
- Left out as code detail: the names of actions and activities, the largest counter, how draws are keyed, the 100 ms rule of the saw sound.

Sections outside 17.9 have no edited sentence. The first line of section 17 says that replaced sentences stay in place, and 33 sections are pinned by hash, 11.2 among them. So the sentences for 11.2 stand in 17.9 under "Changed numbers". New references from 17.9 to older text: "An idle specialist may haul" (7.3) is limited for the workshop master, and wood and metal scraps have the tile colour of clothing (17.6). The older replacements (fireside limits, unassigned builders, people menu, item counts, starting survivors, acceptance scenarios) were there and still name each sentence word for word.

The job change table has one new row (on the way to a building at night) and three changed rows (sleeper made guard, guard on a post, answering the bell).

## Pinned old numbers, for rows 24 to 34

None. I searched `src/godot-game/tests`, the scenarios, `src/godot-game/tools` and `game/inspection` for the keys, for 30 seconds of a wood and for the old amounts and weights. No test exists yet that states them. `CampJobWire.cs` line 82 names the stores 20, 40, 60 and 10, which did not change.

## Facts for rows 28 to 30

- Sawmill: 60,000 ms of lumberjack daylight give one wood. Two lumberjacks give one wood in 30 s. A full store drops the begun part; an evening keeps it.
- Foraging: the weights add up to 19 with nothing at 7. Potatoes 1 or 2, arrows 1 to 3, scraps and wood always 1. Distance 4,000 to 14,000 subunits.
- Bell, shelter, making room, workshop and job change: each rule of the bullets of 17.9 is one statement that a test can take.
- Saved run: goods above a smaller store stay, a longer queue stays, work done counts against the new time, a finished product keeps its number of items.

## The chain

| Step | Result |
| --- | --- |
| `row02-tables.cjs all`, `row02-proof.cjs` | passed; 194 building rows; 37 of 37 case pins and 25 section pins current |
| `row06-pins.cjs . packs` | nothing to change |
| `text-data.cjs --author`, `--author-documentation`, `--author-compat` | done, committed |
| `row06-pins.cjs . catalog --write` | one hash in `delivery.json` |
| `asset-bindings.cjs --write`, own commit | `PASS asset-bindings valid=180` |

## Checks run, with result

| Check | Result |
| --- | --- |
| Strict build on `dbf0f341` | `PASS 1/1 objective checks`, run `841603ad-7eb4-4ad9-bf2a-a94f4e53d903`. The commits between were not built one by one. |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` |
| `row06-proof.cjs` count, packs, support, stale, ids | all passed; 5103 documented fields, no stale pin, 270 required ids, 252 camp rows |
| `row06-proof.cjs stale --base 8c3f6d0a` | passed, no stale pin |
| `row06-proof.cjs text` | fails with `ROW_REMOVED`, as known: its table is from row 06, and rows 18 to 22 removed text rows on purpose. Not updated. |
| Quotes of 17.9 | 31 quoted sentences found by the script, each exactly once in the text before 17.9; no carriage return |
| Links of the asset plan | 24 links, all files and anchors of the specification exist |
| Generators `--check` | rigs 37, audio 7, buildings 3, interface 2 files current |
| Node self-tests: building art, character audio, catalog | 75 pass, 0 fail |

Other documents: I searched `docs/`, the tool pages and the READMEs for the old People tab, the fire limits, item, cue and clip counts and versions. The earlier rows had updated the tool pages; only `docs/content/fields.md` changed, by its tool.

## Review of the row diff

I read the changed bullets again as a new reader. Fixed on the way: "never more people than places" contradicted the next sentences (players join, a barracks falls); the camp can recruit again when one of the six dies; "Every number" now says that it means the rules; the icon sheet of the new items is the common one.

## Not verified

- The running game. All rules were checked by reading code and summaries. The day totals come from my model.
- The sounds and pictures: nobody listened or looked in the game.
- The documentation case of the game tests did not run (only the strict build was allowed).

## Decisions for the orchestrator

1. The HUD hand tile tooltip (top of this page). Proposal: `DrawTile` asks `InventoryItemFacts` for the lines of the item, the type that the workshop panel uses for its products.
2. The forage numbers aim between no wall and the first wall. Behind the second wall a gatherer brings about half. The section says that it brings less. Nothing to do unless this is not wanted.
3. U-15 says that a job row always shows its price. As built, a row that is closed shows the reason, and the price stands in the details of the row. The section says it as built.
4. The commits end with `Co-Authored-By: Claude Opus 5.6`, as in the earlier rows. The brief names another model.

STATE.md, ROADMAP.md and the other planning files were not touched, and nothing was pushed. The program in `.local/temp/261223-m4l/row23b` can go at the end of the task.

## Every changed row of the asset plan

- Survivors: old "four assigned jobs plus unassigned; eight", new "seven assigned jobs plus the unemployed; six"
- Items: old "24", new "29"
- Do not create prod: old "crafting, raw resources,", new "crafting other than the five workshop products, raw resources other than wood, potatoes and metal scraps,"
- K16 — Worker actions: old "do not create purchasable hammer/axe items or new tool requirements.", new "are not items. The hammer and the axe that survivors carry are IT-25 and IT-26 with their own drawings ([specification 17.9](initial-spec.md#179-camp-buildings-jobs-and-places-2026-12-23-quick-261223-m4l))."
- Generate rectangle: old "24 separate drop animations.", new "a separate drop animation for each of the 29 items."
- CH-01: old "unassigned workers, gatherers, hunters, melee warriors, and warrior archers;", new "the unemployed and all seven jobs: gatherers, hunters, melee warriors, warrior archers, workers, lumberjacks, and workshop masters;"
- AN-11: old "away | Gatherer CH-01 | Adapt K17; food appears/disappears according to actual plant/inventory transfers", new "away; search the ground | Gatherer CH-01 | Adapt K17; food appears/disappears according to actual plant/inventory transfers. A gatherer that searches the ground has its own clip `forage` of 3 seconds on all eight bodies: on one knee, the near hand digs twice into the soil, then the head looks at what it holds. It is the tenth wo ..."
- AN-12: old "Unassigned", new "Worker"
- Every row requires: old "24", new "29"
- BL-01: old "8 baseline fireside places;", new "6 places for the camp;"
- BL-02: old "12 fireside places;", new "8 places for the camp;"
- BL-03: old "16 fireside places;", new "10 places for the camp;"
- BL-14: old "Tiered 8/12/16 capacity; no extra recruit assets for empty places; overflow survivors", new "Seats for idle survivors; the fire has no limit of its own; no extra recruit assets for empty places; survivors beyond the seats"
- UI-05: old "IT-01–IT-24 icons. The game draws the cells, tiles and slots in code, over panels with the rust and blood of last-camp.svg ([specification 17.6](initial-spec.md#176-in-game-screens-in-the-last-camp-style-2026-12-22-quick-261222-i0x)) | Empty/occupied cells, eleven slot placeholders, item drag ghost, rotated preview, valid/invalid fit, stack/split dialog, container breadcrumb/depth, durability, weight, quick-slot assignment, tooltips", new "IT-01–IT-29 icons. The game draws the cells, tiles and slots in code, over panels with the rust and blood of last-camp.svg ([specification 17.6](initial-spec.md#176-in-game-screens-in-the-last-camp-style-2026-12-22-quick-261222-i0x)) | Empty/occupied cells, eleven slot placeholders, item drag ghost, rotated preview, valid/invali ..."
- UI-12: old "indicators", new "indicators; the steady sign "Alarm is on" while the bell of the camp calls ([specification 17.9](initial-spec.md#179-camp-buildings-jobs-and-places-2026-12-23-quick-261223-m4l))"
- UI-16: old "Buy recruit, tiered fireside/total cap, role counts, individual roles, cost, waiting-for-gear, actual activity, population limit/insufficient cash/controlled survivor errors", new "A job list ([specification 17.9](initial-spec.md#179-camp-buildings-jobs-and-places-2026-12-23-quick-261223-m4l)): recruit button, people and places, unemployed, carried money; one row for each job with its count and limit, price and needed tool, and a minus and a plus; the people of the selected row with their activity; the rea ..."
- UI-18: old "workers absent/unsafe status, destroyed previous-tier state", new "the reason why work waits, destroyed previous-tier state. For barracks, sawmill and workshop ([specification 17.9](initial-spec.md#179-camp-buildings-jobs-and-places-2026-12-23-quick-261223-m4l)): what the building is for, what happens now, people inside, workers and stores, what the next level gives. For the workshop: five prod ..."
- UI-26: old "portal", new "start and end of the camp alarm, portal"
- Create `TXT-01`, a: old "24", new "29"
- DT-01: old "Eight", new "Six"
- DT-07: old "fireside tier limits,", new "places of the main building,"
- DT-10: old "refs | Generate from §8;", new "refs; barracks, sawmill, workshop, bell and foraging in their own file `buildings.json` | Generate from §8 and §17.9;"
- A-10–A-13: old "Tiered fireside seats, recruitment/job/limit/waiting labels, all four role", new "Fireside seats, recruitment/job/places/waiting labels, all seven job"
- A-22–A-25: old "24", new "29"
- - [ ] All 24 items: old "- [ ] All 24 items are identifiable in inventory and tooltips. Every worn/held item works on CH-01–CH-08 in required states; both hand orientations, mixed dual weapons, bows/arrows, clothing pockets, armor, and both backpacks are checked.", new: the same with "All 29 items"
- - [ ] All nine mai: old "attachments.", new "attachments. The seven levels of the barracks, the sawmill and the workshop have the same states."
- All 24 specificati: old "All 24 specification item definitions and all 47 acceptance scenarios have coverage. All 198 distinct numeric recovered-object locators in this document resolve in the supplied catalogs. The 30 donor groups, requirement-ID references, Markdown tables, and specification link were checked for missing entries or broken references. Remaining unchecked production work is explicitly identified through the evidence labels and completion checklist.", new: "All 24 item definitions of the first specification ..." and one more sentence that names the later items, buildings and sounds
- New lines (17): the row "Camp buildings" in 1.1 and the dated amendments with their tables in sections 6, 7.1 and 10.

## Every changed sentence of section 17.9

Made by a script from both versions. A sentence that only moved to another bullet is not listed.

**Places** (source: wording, read again as a new reader)

- old: The camp never has more people than places.
- old: Each barracks level gives 10 / 20 / 30 places.
- new: The places limit the people of the camp:
- new: nobody can be recruited beyond them.
- new: A barracks gives 10 / 20 / 30 places at levels 1 / 2 / 3.

**Start** (source: rule of recruiting, wording)

- old: Nobody can be recruited until the main building is level 2 or a barracks stands.
- new: While these six live, nobody can be recruited until the main building is level 2 or a barracks stands.

**Items** (source: U-05)

- new: Their tiles have the background colour of clothing (section 17.6).

**Jobs** (source: summaries 08, 15b; U-10, U-11)

- new: A worker without a usable hammer does no paid work, also in the middle of a task:
- new: it goes home and gets a hammer, and the order keeps its progress.
- new: A worker that clears trees needs only its hammer; the axe in its hand is part of the picture.
- new: An idle worker hauls and waits at the fire.
- new: A survivor that a player controls counts in the limit of its job.

**Making room** (source: summaries 18c, 18d; U-22, U-31)

- new: A survivor that has no room for the goods of its job or for food makes room at the stash.
- new: It first brings away loot, materials, spare clothes and broken things, then spare weapons, tools, arrows and armor, then food above its reserve.
- new: When that is not enough and the stash has clothes or a bag with more room, it takes them; an unemployed survivor does not do this.
- new: When the goods need a free hand, the thing in the hand goes into the pack, and only when it does not fit there, to the stash.
- new: The tool of the job never leaves the hand for this.
- new: Apart from a change to clothes or a bag with more room, a survivor never gives away what it wears, the tool of its job, its best weapon with its arrows, better armor or its food reserve.
- new: Spare clothes and bags go to the stash together with their content when nothing in them is needed.
- new: Nobody walks to the stash for this at night or during an alarm, and nobody walks there for food that does not fit into the pack.
- new: Only unemployed survivors and workers make room for loot.
- new: Guards leave their post to make room for food, but not for loot.
- new: When nothing helps, a lumberjack or a workshop master waits, and the panel of the building says that there is no room.
- new: Every other survivor goes on with its work.
- new: A survivor that found no room tries again when its things or the stash change, else after 20 seconds.

**Job change anywhere** (source: summaries 10, 15b, 19b; U-14, U-28)

- old: The last table of this section says what happens in eight cases.
- new: A request to change a job names the job in which the player saw the survivor.
- new: When the survivor has another job by then, the request is refused, costs nothing, and the player reads that the job changed a moment ago.
- new: A survivor that flees or comes home at nightfall first reaches safety; only a new guard job ends that at once.
- new: The last table of this section says what happens in nine cases.

**Night shelter** (source: summaries 11, 12b)

- old: A survivor that carries goods, or owes the stash a tool or a weapon, finishes that first.
- old: No such survivor works at night.
- old: The building is the nearest of the main building and the completed barracks with a free place.
- old: When all are full, the main building takes the rest.
- old: A destroyed building puts everyone inside it outside, unharmed.
- old: Only a survivor inside a standing building cannot be attacked.
- new: No such survivor works at night, and the panel of a paid order that waits for the morning shows "Paused for the night."
- new: A survivor that carries goods, or owes the stash a tool or a weapon after a job change, brings them to the stash first.
- new: What the stash does not take it carries inside and brings after dawn.
- new: When the way to the stash is not safe, it goes to shelter with what it carries and brings it after dawn.
- new: It makes no trip for food or arrows then.
- new: The building is the nearest of the main building and the standing barracks that has a free place and that the survivor may walk to.
- new: A building stands when it is completed and not destroyed; during an upgrade the old level stands.
- new: A barracks never holds more people than it has places, and a survivor on its way to a barracks holds a place there too.
- new: When no building has a free place, the main building takes the rest, also above its own places.
- new: When no building can be reached, the survivor waits where it is and does not work.
- new: On the way it flees or defends as before, and it does not walk while a zombie is within 12 u of its way.

**Inside a building** (source: summaries 11, 12b)

- new: Nothing hits a survivor inside, and it takes no damage.
- new: It attacks nobody, and no player can open its inventory.
- new: A sleeper ignores danger and hunger until dawn.
- new: A survivor inside still stands in the list of people.
- new: A sleeper comes out at dawn, at the bell, when it gets a guard job, when a player takes control of it, and when the building is destroyed.
- new: It is outside at once and unharmed, where it went in, and its place in the building is free at once.
- new: A guard is never inside.
- new: A survivor that a player releases at a full barracks goes to another building.

**Bell** (source: summaries 12, 12b, 18b, 19b; U-12, U-19, U-30, U-32)

- old: All survivors who are not guards and whom no player controls leave the buildings, the sawmill too, and defend the camp.
- old: On the way a survivor takes a weapon from the stash only when its damage is higher than the damage of the best weapon the survivor carries:
- old: first a free wooden club, else a bow with 20 arrows.
- old: The tool stays with the survivor.
- old: The alarm ends by itself after 20 seconds with no hostile within 30 u of the camp border.
- old: Then the borrowed weapons go back to the stash, and everyone returns to shelter or to work.
- old: A ring during an alarm is refused.
- new: Every player hears the bell, quieter when the player is far from the main building.
- new: Every player, also one without a survivor, reads one notice when the alarm starts and one when it ends.
- new: While the alarm is on, a small steady sign "Alarm is on" stands on every screen of the run.
- new: A player who joins during an alarm sees only the sign.
- new: All survivors who are not guards and whom no player controls leave the buildings, the sawmill too, stop their work at once and defend the camp.
- new: The work keeps its progress.
- new: Goods that a survivor carries stay with it and go to the stash after the alarm.
- new: A recruit that is bought during an alarm answers the bell too.
- new: A guard that got its job before the bell stays a guard and does not answer it.
- new: Each of the others stands at the guard post nearest to the nearest hostile, at a wall or at the main building.
- new: With no hostile anywhere it stands at the guard post nearest to itself.
- new: It fights a hostile at or within 12 u of it by the rules of a guard.
- new: Such a survivor eats food that it carries when it is hungry and no hostile is that near.
- new: It makes no trip for food or arrows, and nightfall does not send it inside.
- new: A ring during an alarm changes nothing and is no refusal.

**Weapons at the bell** (source: summaries 12, 12b)

- new: A survivor first takes the strongest weapon that it carries, in its hands or in its pack, into its hand.
- new: It takes a weapon from the stash only when the damage of that weapon is higher:
- new: first a free wooden club, else a bow with up to 20 arrows.
- new: A bow counts only with an arrow.
- new: A survivor with a bow of its own and no arrow first takes up to 20 arrows for it.
- new: Nobody takes more than one weapon, or a second weapon of a kind that it carries.
- new: After a survivor has tried at the stash it does not go there again.
- new: It does not walk to the stash while a hostile is within 12 u of the way; then it goes to its post with what it has.
- new: The tool stays with the survivor, in its hand or in its pack, and comes back into the hand after the alarm.
- new: A survivor that cannot keep its tool takes no weapon.
- new: An unemployed survivor takes no food and no other gear from the stash at the bell.

**End of the alarm** (source: summaries 12, 12b; U-18)

- new: The alarm ends by itself when for 20 seconds without a break no hostile has been within 30 u of the camp border or inside the camp.
- new: With no hostile that near at the ring, it lasts 20 seconds.
- new: Then everyone returns to shelter or to work.
- new: Only a survivor that took a weapon or arrows from the stash goes there first.
- new: It puts back everything it carries that is gear of another job and not of its own.
- new: So a hunter keeps the bow and the arrows, and a survivor whose new job needs the weapon keeps it.
- new: A return that the stash cannot take never stops work:
- new: the survivor keeps the weapon, goes on with its work and brings the weapon back as soon as the stash can take it, a sleeper after dawn.
- new: Until then it takes no second weapon.
- new: A survivor that dies drops the borrowed weapon with its body, like everything it carries.
- new: A borrower that a player takes over keeps the weapon.
- new: When the player leaves it, it answers the bell again, or it brings the weapon back.
- new: A ring after the end starts a new alarm.

**Sawmill** (source: summaries 13, 15b, 18d; U-21)

- old: Lumberjacks with an axe go inside at dawn.
- old: Each lumberjack inside makes one wood in 30 seconds of daylight.
- old: A full store stops the work.
- old: In the evening, the last 45 seconds of daylight (table in section 3.2), the lumberjacks carry the wood to the stash, 5 per trip.
- old: Wood that is left over stays in the store.
- old: A destroyed sawmill loses its store.
- new: By day, before the evening, a lumberjack with an axe that carries no goods goes inside when there is a place and the store is not full:
- new: at dawn, and again after an alarm or when it gets an axe.
- new: The level also limits the lumberjacks inside:
- new: Each lumberjack inside makes one wood in 60 seconds of daylight.
- new: So a full crew works the whole day and has the store about nine tenths full in the evening.
- new: Wood is counted exactly by the time that lumberjacks spend inside; nothing is random.
- new: A full store stops the work until the evening, and the part of a wood that was begun is lost.
- new: The lumberjacks inside wait there.
- new: A lumberjack outside that finds no place or a full store hauls.
- new: A lumberjack whose axe is gone leaves the sawmill at once and gets another one before it saws again.
- new: Without an axe no wood is made.
- new: In the evening, the last 45 seconds of daylight (table in section 3.2), every lumberjack with an axe carries wood to the stash, also one that had no place inside.
- new: It carries at most 5 per trip, and only what fits into its pack.
- new: Nobody carries wood before the evening.
- new: Wood that is left over stays in the store, with the part of a wood that was begun.
- new: While the way to the stash is not safe, the wood stays in the sawmill too.
- new: A lumberjack that still carries goods brings them to the stash first and does not saw until they are there.
- new: A destroyed sawmill loses its store, and its lumberjacks stand outside unharmed.
- new: An upgrade keeps the store.
- new: A sawmill works while it is day, at least one lumberjack is inside and the store is not full.

**Workshop** (source: summaries 14, 18b, 18d, 19b; U-16, U-17, U-30)

- old: One click adds one product to the queue and costs no money.
- old: By day the master carries wood from the stash to the workshop, 5 per trip, into a wood store of 10, and makes the queued products one after another.
- old: When the wood is used up, the master fetches more.
- old: The master carries them to the stash in the evening.
- new: One click adds one product to the queue.
- new: It costs no money and needs no master.
- new: A click on a product in the queue takes it out again and costs nothing.
- new: Wood is used only at the moment a product is finished, so a product that is taken back loses only the time worked on it.
- new: By day the master stays at the workshop while it stands:
- new: it fetches wood, works or waits there, and hauls no loot.
- new: This limits "An idle specialist may haul" in section 7.3.
- new: The master carries wood from the stash to the workshop, 5 per trip, into a wood store of 10, and makes the queued products one after another.
- new: It fetches wood only when the next product lacks it.
- new: The panel shows the wood in the workshop and in the stash, and how much of the first product is done, in percent.
- new: While no work is done, the panel names the true reason:
- new: the night, the alarm, danger, no safe way, no room, a full store, no wood, or a master that is on the way or busy.
- new: The master carries them to the stash in the evening, and by day as soon as the store is full; then it works on.
- new: A single tool or weapon that does not fit into the pack travels in a free hand.
- new: While the way to the stash is not safe, the products stay in the workshop, and the master works on with the wood that is there.
- new: A destroyed workshop loses its wood, its queue, the time worked and its finished products.
- new: What the master carries at that moment still goes to the stash.
- new: No recipe may cost more wood than the wood store of the workshop holds; the game refuses such a configuration when it loads.

**Foraging** (source: summaries 15, 15b, 17b; U-23, U-25)

- old: There the gatherer searches the ground for 20 seconds and brings what was found to the stash:
- old: One draw by the weights of the finds table below decides it; nothing has the weight 3.
- new: It tries the nearer border first, then the other one at the same distance.
- new: When a portal or the end of the map lies before the spot, it searches at the least distance.
- new: A trip starts only when the gatherer carries no goods, has room for at least one kind of find, and has enough daylight for the walk, the search and the way back with the heaviest find.
- new: There the gatherer digs and searches the ground for 20 seconds and brings what was found to the stash:
- new: One draw by the weights of the finds table below decides it; nothing has the weight 7.
- new: While the camp border is not farther out than the first wall, one gatherer that searches a whole day brings about 3 wood, 6 potatoes, 4 arrows and 3 metal scraps; behind a farther wall the ways are longer and it brings less.
- new: What does not fit into the pack is lost.
- new: After a search without a find the gatherer searches again from where it stands.
- new: Danger, nightfall, the bell, a meal, a job change or a player who takes control ends a search:
- new: the time searched is lost, and goods already found are kept.
- new: A gatherer hauls loot only when it can neither pick nor search.
- new: By day a gatherer that is outside with nothing to do walks home.
- new: The finds of a run are fixed by its seed:
- new: a loaded run finds what it would have found without the save.

**People tab** (source: summaries 19, 19b, 21, 22; U-15, U-27, U-33)

- old: The header shows the people and the places, and the recruit button.
- old: One press moves one survivor between the job and the unemployed.
- old: The game picks who; a selected person goes first.
- old: The people of the selected row are listed beside it.
- new: The header shows the people and the places, the number of the unemployed, the carried money and the recruit button with its price.
- new: The first row is the unemployed, then comes one row for each job, and the last row is the survivors that players control.
- new: Under that it shows the price of the job and the tool it needs, or the reason why nobody can get the job now; the details of the row always show the price.
- new: One press of plus gives the job to one unemployed survivor for that price.
- new: One press of minus makes one survivor of the job unemployed, for free.
- new: When the stash has no such tool left, plus still works, and the row says that the survivor will wait for one.
- new: The game picks who moves:
- new: the selected person first, then one that waits for a tool, then an idle one, then by the order of the list.
- new: It never picks a survivor that a player controls.
- new: After an accepted press no plus or minus works until the player's world shows the change, for at most ten seconds.
- new: The people of the selected row are listed beside it, each with its present activity.
- new: A person stays selected only while the list beside shows it.

**Panels, pictures and sounds** (source: summaries 16, 17, 18; U-13, U-26, U-29)

- old: The main building, the barracks and the sawmill show how many people are inside, in the world and in their panel.
- old: The three new buildings have pictures for building, damage and ruin.
- new: The main building, the barracks and the sawmill show how many people are inside:
- new: in the world by a label over the building while somebody is inside, and in their panel.
- new: The panel of a barracks, a sawmill or a workshop opens before the building is built too.
- new: It says what the building is for, what happens there now, its numbers and what the next level gives.
- new: At every site a paid order that waits gives its reason:
- new: the alarm, the night, danger, no safe way, nobody with the Worker job, workers that wait for a hammer, or workers that are busy.
- new: The three new buildings have pictures for each level, for building, damage and ruin, in the pixel style of the walls and towers.
- new: They stand in front of the plants and behind people, animals, bodies and arrows.
- new: The saw has five sounds and never plays the same one twice in a row.
- new: Saw, workshop and digging stay in the background:
- new: other sounds go before them, at most two of one kind play at once, and they are quieter while the player is in danger.
- new: A gatherer that searches the ground has a digging movement of its own.

**Item tooltip** (source: summaries 18, 23)

- new: A broken item keeps its line, and "Broken" stands below it.
- new: The products in the panel of the workshop show the same lines.

**Saved games** (source: core restore of rows 12 to 15b)

- old: A new save holds the buildings, the people inside, the stores, the queue and the alarm.
- new: A new save holds the buildings, the people inside, the stores, the queue with the time worked, the finished products with their number of items, the alarm, the survivors that took a weapon for it, and the foraging trips.

**Changed numbers** (source: summary 15b, sentences for 11.2)

- new: A saved game loads also after the numbers of this amendment were changed.
- new: This adds to section 11.2.
- new: A sawmill or a workshop with more goods than its store now holds keeps them; its work or its fetching waits until there is room.
- new: A queue above a lowered limit keeps all its products and takes no new click until it is below the limit.
- new: Work already done on a product counts against the new time of the recipe.
- new: The wood is taken at the finish by the current recipe, and finished products keep the number of items they were made with.
- new: When a building holds more people than it now has places for, the extra ones step outside unharmed and look for another place.
- new: A queued or finished product whose recipe is no longer in the configuration is missing required content.

**Configuration** (source: wording)

- old: Every number and every timing of this amendment is in a configuration file.
- new: Every number and every timing of the rules of this amendment is in a configuration file.

## Self-Check: PASSED

The five commits are ancestors of HEAD, the changed files exist, and only this summary is uncommitted.
