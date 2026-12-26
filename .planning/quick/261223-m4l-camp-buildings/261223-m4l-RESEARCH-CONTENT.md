# Quick Task 261223-m4l: Camp buildings - Research, content half

**Researched:** 2026-12-23
**Domain:** content data, specification pins, generated art and sound, camp interface, tests (the simulation half is in the other research file)
**Confidence:** HIGH for the pipeline facts (read in the worktree), MEDIUM for the routes that depend on the simulation half, LOW where marked `[ASSUMED]`

Path short forms: `G` = `src/godot-game`, `AP` = `G/tools/asset-pipeline`, `V` = `G/tests/verification`, `S` = `G/tests/scenarios`, `SPEC` = `specs/0.1/initial-spec.md`.
Line numbers are those of the worktree at `da159fd9`. They were read with `sed`, `grep` and `node -e` in this session, not all with the Read tool, so open each file again before editing. `origin/dev` is now two commits ahead (`1e9532ba`, #42), see Pitfall 1.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

Decisions marked **(creator)** were answered by the creator on 2026-12-23 and are locked. The others are Claude's discretion and may be corrected in review.

#### Places are a population limit
- **(creator)** "Cannot be more NPC than sleeping places. So 5 NPC and player at the beginning. Guards included too in this. It is not like sleeping places it is like a population." The places of the main building and the barracks limit the whole population: survivors of every job, guards included, plus the players.
- **(creator)** Main building: 6 / 8 / 10 places at levels 1 / 2 / 3. Barracks: 10 / 20 / 30. Every number is in the configuration.
- **(creator)** A new run starts with 5 survivors and the player.
- **(creator)** Each player in the game takes one place. The place is only reserved: players play the night as today and do not go inside.
- A player is never refused. When players join, or a building with places is destroyed, and the population is above the places, nobody is removed. Recruiting is blocked until a place is free.

#### Night
- **(creator)** During the night, survivors who are not guards go to the main building or the barracks and stay inside. Each building shows how many people are inside.
- Inside means: not drawn in the world and not attackable. If the building is destroyed, everyone inside is put outside. Guards stay on duty as today. They come out at dawn.

#### Bell
- **(creator)** The main building has an option to ring a bell. All survivors who are not guards leave the buildings and defend the camp. They return when there is no threat.
- **(creator)** Weapons: each takes a free club, or a bow with arrows, from the stash on the way out and puts it back when the threat is gone. If none is left, workers use the hammer, lumberjacks the axe and the others their fists.
- Any player at the main building can ring it, at any time of day. The alarm ends by itself after a configured calm time with no hostile near the camp.

#### Sawmill
- **(creator)** Stands inside the first wall, on the right side, further right than the workshop and before the tower. The exact place is set so that the drawings fit.
- **(creator)** Three levels with 2 / 4 / 6 lumberjacks. Lumberjacks need an axe. They go inside in the morning and produce wood during the day. The work has a sound and an animation.
- **(creator)** The sawmill has its own store that holds only wood. Its size grows with the level.
- **(creator)** In the evening the lumberjacks carry the wood to the main stash.

#### Workshop
- **(creator)** Stands on a predefined place inside the first wall, right of the main building. One level, one worker (the master).
- **(creator)** It consumes wood and produces axes, hammers, bows, arrows and wooden weapons for guards.
- **(creator)** Its interface lists the products. One click adds a product to the queue.
- **(creator)** The master takes wood from the stash into the workshop and fetches more when it is used up. Work happens only during the day. Products stay in the workshop's inventory, and the master carries them to the stash at the end of the day.

#### Worker job
- **(creator)** New job Worker. Only workers build and repair. A worker takes a hammer from the stash.
- **(creator)** A new run has 10 hammers and 10 axes in the stash.
- Workers also do the clearing work. Unemployed survivors keep the idle hauling.

#### Unemployed
- **(creator)** Making someone unemployed costs nothing.

#### Gatherers
- **(creator)** Besides berries, gatherers go outside the camp and search the ground. They bring small amounts of potatoes, arrows, metal scraps and wood, so that they have work during the day when there are no berries.

Correction by the creator: the sawmill's own store holds **wood**, not food.

### Claude's Discretion
- Morning is dawn. Evening is a configured time before nightfall, so that the carrying is done before the night.
- The stores of sawmill and workshop are simple counted stores shown in the building's panel. Goods become normal stash items when they are carried over.
- Prices, build times, health, production times, recipes, store sizes, foraging amounts and job prices: balanced by Claude and kept in the configuration.
- Barracks, sawmill and workshop are paid with money and built by workers, like walls and towers.
- Wood and metal scraps have no further use in this task than the ones named above. Potatoes are a food.
- The work is split into several plans that run one after another on one branch and one pull request.

### Specific Ideas (binding context)
- The change is written as a dated amendment in a new section. Sections 17.7 and 17.8 belong to Phase 8 (pull request 37), so this task takes **17.9**.
- Pictures, animations and sounds are generated in the repository by Claude, not taken from recordings or packs.
- Phase 8 is changing at the same time: `FoundationCampWorld.cs`, `CampArtCatalog.cs`, `FoundationCampInteraction.cs`, `CampWindowSignal.cs`, `FoundationCampWindow.cs`, `RootScene.cs`, `FoundationRoot.cs`, the HUD clock and vitals, `en.json` and `expanded.json` with their hash chain, and the specification. Keep changes in these files small and local.

### Deferred Ideas (OUT OF SCOPE)
None listed in CONTEXT.md. Out of scope by the creator's words: other uses of wood and metal scraps; more than one workshop level.
</user_constraints>

## Summary

The content half is mostly a hash-chain task. The specification text is the source of the configuration: six data cases rebuild expected values from tables in `SPEC` and compare whole-file and per-section hashes. Five new items, three new jobs, a fourth food, a new start count and a free unassignment each move a table that a data case parses, so each needs the table edited in place, a pin recomputed and one or two field tables regenerated. Text is not hand-edited either: `text-data.cjs --author` writes `en.json`, `expanded.json`, `fields.md` and `text-data.json` from a copy table in the tool (verified: `catalogRows()` reproduces the committed `en.json` exactly, 522 rows).

For pictures and sounds no recorded material may be added, and the two existing building atlases are pixel sheets whose recipes are not in the repository. So the new buildings need a fourth small code generator (SVG sheet plus a pack document), and the four new sounds go into the existing `character-audio` generator, as the wall sounds of quick 261223-0ji did.

The registered asset census (180 obligations, 24 `IT` rows) must stay untouched. The new items are run items outside the register, with a pack document of their own that points at the generated icon sheet.

**Primary recommendation:** do all specification, configuration, field-table and text-table edits in ONE plan before the simulation work (one pass through the hash chain, one merge surface with Phase 8), then art, sound and interface as separate plans after the simulation publishes its rows, and repair plus extend the tests in a last plan with a single long run.

## Architectural Responsibility Map

| Capability | Primary owner | Secondary | Rationale |
|---|---|---|---|
| Item, job, food, building numbers | `G/game/content/config/*.json` + `SPEC` tables | field tables in `G/game/content/schema/` | data cases compare both sides |
| Reading and bounds of the numbers | `G/core/content/*Reader.cs`, `RunDefinitions.cs` | simulation half (new reader for buildings) | core embeds the files by an explicit list, `G/core/KingdomZombies.Core.csproj:16-17` |
| Text | `AP/cases/text-data.cjs` copy table | `FoundationCampCopy.RequiredIds` | en.json is generated |
| Item icons, held tools, character clips | `G/tools/character-rig` | `G/game/foundation/rig` | existing generator |
| Building pictures and sawmill frames | new `G/tools/building-art` | `G/game/foundation/camp/cues` | no generator exists for buildings |
| Sounds | `G/tools/character-audio` | `G/game/foundation/sound/characters` | generated cues, not `events.json` |
| Interface | new files under `G/game/foundation/camp/tabs` | existing tabs (small hooks only) | several files are at the 500-line limit |
| Who is inside, who works, queue, alarm state | simulation half (public rows) | this half only draws and sounds them | one-line dependencies below |

## 1. Five new items end to end

**Route:** ids `IT-25` Hammer, `IT-26` Axe, `IT-27` Wood, `IT-28` Potatoes, `IT-29` Metal scraps. "Wooden weapons for guards" are the existing Wooden club `IT-04`, Bow `IT-07` and Arrows `IT-02`; no further item. The ids are forced: `G/core/content/InventoryDefinitionsReader.cs:56` builds the expected id as `IT-{index + 1:D2}`. The census stays at 24 `IT` rows (`G/core/content/ContentCensus.cs:23` `("IT", 24)`, `:52` `rows.Length != 180`).

Proposed rows `[ASSUMED]` (balance is Claude's discretion):

| id | name | footprint | maxStack | kg | slot | condition | 5.3 purpose text |
|---|---|---|---|---|---|---|---|
| IT-25 | Hammer | 1×2 | 1 | 0.8 | either-logical-hand | null | "Hand tool for building work" |
| IT-26 | Axe | 1×3 | 1 | 1.4 | either-logical-hand | null | "Hand tool for sawmill work" |
| IT-27 | Wood | 1×2 | 10 | 1.0 | null | null | "Material" |
| IT-28 | Potatoes | 1×1 | 10 | 0.15 | null | null | "Food" |
| IT-29 | Metal scraps | 1×1 | 10 | 0.3 | null | null | "Material" |

The purpose text decides the slot: `AP/cases/data-foundation.cjs:231` gives `either-logical-hand` when the lower-case purpose `includes('hand')||includes('melee')`, else null unless it starts with a clothing word. Items without an attack or armor row must have `conditionMaximum` null (`data-foundation.cjs:283`), and the reader wants a condition exactly for IT-03..07 and IT-18..20 (`InventoryDefinitionsReader.cs:118`), so tools do not wear out.

**Hammer and axe in a fight:** recommended is NO new attack row. They strike with the "Survivor fists" row and are drawn as a tool swing. A real attack row would need a 4.3 table row, the fixed name pattern at `data-foundation.cjs:235`, the fixed pair list at `G/core/content/CombatDefinitionsReader.cs:63-64` (Phase 8 edits that reader), a condition and break sounds. This is a rules decision: see Open Question 1 and the simulation half.

Ordered checklist:

1. `SPEC` 5.3: add five table rows after Field backpack; change "This is a 24-definition initial item set" in place to 29 (the roster function at `data-foundation.cjs:40` requires exactly 24 rows today; raise to 29).
2. `G/game/content/config/items.json`: five definitions in the IT-04 row shape (`id, name, nameKey "item.IT-25.name", descriptionKey, footprint, maxStack, weightKilograms, rotatable, slot, storage, conditionMaximum, appearance{pack, item, canonicalIcon, fitFile, fitItem}, handlingSound, breakSound`). `handlingSound` stays `"AU-18"` or `"AU-30"`, `breakSound` null.
3. `G/core/content/InventoryDefinitionsReader.cs`: `_itemSlots` (`:75-78`, length is compared at `:50`) gets five entries; the storage, stack and condition id lists (`:95-97`, `:118`) need no change for these values.
4. Food: `G/core/content/ItemDefinition.cs:28` `IsFood => Id is "IT-08" or "IT-09" or "IT-10"` gets `"IT-28"`; `G/core/content/RunDefinitions.cs:262` `rows.Count == 3` becomes 4; `G/game/content/config/food-wildlife.json` `food[]` gets a potato row; `SPEC` 6.2 table gets a Potatoes row; `AP/cases/data-camp.cjs` `ECONOMY` food list (`:12-27`) and the label list in `economySource` (`:69`, labels 'Berries','Fruit','Meat') get the fourth entry; `G/game/foundation/rig/RigHands.cs:22,:69` food picture for eating (reuse the fruit drawing tinted, or add a potato held layer).
5. New pack document `G/game/content/packs/items-25-29.json`, written by the rig generator, whose atlas is the generated `icons.svg`. Needed because `data-foundation.cjs:41` takes the known items only from `['items-01-10','items-11-24']` and `:189-196` requires for every definition: a pack entry, equal name and description keys, `appearance.pack === 'content/packs/'+pack.id+'.json'`, `canonicalIcon` in `pack.parts`, atlas hash equal `pack.atlas.sha256`. Add the third pack name at `:41` and to `inputs()` (`:169`). `[ASSUMED]` that a pack whose atlas is an SVG passes the other pack consumers; see Open Question 2.
6. `G/tools/character-rig/lib/icons.cjs:343-368` `DRAWINGS`: five entries. Hammer and axe reuse the wardrobe drawings (`lib/wardrobe.cjs:455-463` `items.hammer`, `items.axe`) through `held(...)`; wood, potatoes and scraps are three new small drawings. Without an entry `iconSheet` throws `RIG_ICON_MISSING <id>` (`:372-387`). `generate.test.cjs:284-288` already demands that the icons equal the `items.json` order and footprints.
7. Held tools: add `IT-25`, `IT-26` to `HELD` in `G/tools/character-rig/lib/layers.cjs:13`, to `ITEMS` in `lib/documents.cjs:21-24` (fits; then `fitFile`/`fitItem` are set, as `data-foundation.cjs:196` demands for every item in `fits-a.json`), strike style `'swing'` at `lib/documents.cjs:166` and `G/game/foundation/rig/RigStrike.cs:116-117`. In `RigHands.cs:102-131` `Work()` shows the `tool` layer; hide the hand layer of the same tool while it shows, or the tool is drawn twice (`G/game/foundation/rig/RigLayers.cs:86-88` puts `left`, `right` and `tool` independently).
8. Labels and tints: `G/game/foundation/inventory/InventoryItemLabels.cs:68-91` has one hard-coded row per item, add five.
9. Start stash: `SPEC` 2.1 table rows Hammer 10 and Axe 10 (the case rebuilds `initialStash` from that table, `data-foundation.cjs:91`), `G/game/content/config/run.json` rows in the shape of the belt row at `run.json:26`: `{"item": "IT-25", "quantity": 10, "stackQuantity": 1, "stacks": 10, "condition": "not-applicable", "contents": "empty"}`. The condition is "full" only for items with a maximum condition (`RunDefinitions.cs:335-341`, `data-foundation.cjs:74`), so tools take `"not-applicable"`.
10. Field tables: `G/game/content/schema/fields-items-combat.json` has 23 rows per item (546 for `items.json`; shown by `node -e`), each with `default` equal to the config value and `source.evidence` a line of section 5.3 (`data-foundation.cjs:144`). Add 115 rows by a one-off script that clones the IT-24 rows; every row's `dependencies` list gains `packs/items-25-29.json`. `fields-foundation.json` has 6 rows per stash row: add 12.
11. Inspection hub: `G/game/inspection/inventory/InventoryChecks.cs:23` and `G/game/inspection/IdentityKit.cs:90` fail on `GetArrayLength() != 24`. Change both to check the first 24 definitions only (the registered ones). `AP/cases/ui-kit.cjs:80` maps every definition to a pixel pack and `:253` says "all24"; limit it to the registered 24 the same way.
12. Text rows `item.IT-2x.name/.description` appear by themselves from `--author` (`text-data.cjs:116-124` builds them from `items.json` names and the 5.3 purpose).

Selling: the Food tab sells foods; the potato price comes from its `food-wildlife.json` row (`salePrice` like Berries 8/15/1). Wood, scraps and tools are not sellable: SPEC 5.3 "No equipment-selling service is included; the sale menu accepts food only."

## 2. Specification amendment 17.9 and pins

Convention, `SPEC:1044-1046`: "Dated changes to the text above. An amendment replaces the sentences it names; those sentences stay in place because the configuration documents quote their sections." Precedent 17.4 edited the tables of 2.1 and 5.3 in place and wrote "The table in section 2.1 has the current quantities."

**Route:** append `### 17.9 Camp buildings, wood and worker jobs (2026-12-23)`. Edit in place ONLY what a data case parses; name every replaced sentence in 17.9 and leave it standing.

| Edit in place | Why (parser) | Pin that moves |
|---|---|---|
| 2.1 `**Confirmed defaults:** eight recruited survivors total` → five; stash table + Hammer, Axe | `data-foundation.cjs:87` reads the count word by `/defaults:\*\* (\w+) recruited/`; `:91` rebuilds the stash | whole file |
| 5.3 five rows, "24-definition" → 29 | `data-foundation.cjs:40` | whole file |
| 6.2 Potatoes row | `data-camp.cjs:69` | section 6.2 + whole file |
| 6.4 capacity rows: places 6/8/10, total cap wording | `data-camp.cjs:71` reads rows 'Recruitment price', 'Unassigned capacity at main tier 1 / 2 / 3', 'Total recruited-survivor cap' | section 6.4 + whole file |
| 7.1 rows: Unassigned price 0; new rows Worker, Lumberjack, Workshop master | `data-camp.cjs:70` reads the price as the first number of column 2 for the labels 'Unassigned','Gatherer','Hunter','Melee warrior','Warrior archer' | section 7.1 + whole file |

Named but left standing (17.9 replaces them): `SPEC:61` "Crafting, raw material harvesting, ...", `:155`, `:544`, `:957` "no wood", `:441` fireside wording, `:449` unassigned price 5, `:483`/`:485` unassigned build, `:332` only through the in-place count. Acceptance scenarios A-12 and A-17 are named with their changed outcome.

Pins and how to recompute (all verified by `node -e` against the current tree):

- Whole file: `sourceSha256` in `G/game/content/schema/fields-foundation.json` and `fields-items-combat.json` equals the sha256 of the `SPEC` bytes (today all three are `eada17e6f50c39cb9ea509eeb32ddfe9eef5b336e3507f1de73f3817b2b9e807`; checked at `data-foundation.cjs:142`). Recompute after the LAST spec edit, and again after every merge with Phase 8 or dev.
- Per section: `SOURCE_PINS` at `AP/cases/data-camp.cjs:9` holds sha256 of `section(text,id)` (text from `### id ` to the next heading); today 7.1 `db258e90...`, 6.4 `bb770386...`, 6.2 `db196b9b...`. Change the three pins.
- `G/game/content/schema/fields-economy.json` is exactly `JSON.stringify(makeSchema(ECONOMY, text), null, 2) + '\n'` (byte-equal, 9,444 lines; `makeSchema` and `ECONOMY` are exported, `data-camp.cjs` exports line). No author switch exists, so regenerate with a one-off `node -e` that writes this expression.
- Then the text and binding chain of section 7, in the order given there.

Lesson on record: quick 261222-i0x added 17.6 without the two whole-file hashes and two headless cases failed until corrected (`.planning/quick/261223-0ji-visual-fixes/261223-0ji-SUMMARY.md`).

Phase 8 touches `SPEC` in nine hunks and appends 17.7 at the end (`git diff origin/dev origin/feature/08-zombie-campaign-and-outcomes -- specs/0.1/initial-spec.md`); none of its hunks is in 2.1, 5.3, 6.2, 6.4 or 7.1, but its hunk at line 494 is in 7.4 and both branches append after 17.6, so the second merge has one text conflict at the end of the file plus every hash.

## 3. Where each new value lives

| Values | File | Field table | Data case | Spec section |
|---|---|---|---|---|
| start survivors 5, stash hammers/axes | `config/run.json` (`startingSurvivors`; reader bound `RunDefinitions.cs:279` `minimum: 8, maximum: 8` → 5) | `fields-foundation.json` | `asset-pipeline.data.foundation` | 2.1 |
| five items | `config/items.json` | `fields-items-combat.json` | `asset-pipeline.data.items-combat` | 5.3 |
| potato food row | `config/food-wildlife.json` | `fields-economy.json` | `asset-pipeline.data.economy` | 6.2 |
| jobs worker, lumberjack, workshop-master; unassigned price 0; `work.workerRole` `'unassigned'` → `'worker'`; places 6/8/10 replacing `unassignedCapByMainTier:[8,12,16]` | `config/jobs.json` | `fields-economy.json` | `asset-pipeline.data.economy` (`ECONOMY` at `data-camp.cjs:12-27`, sections map `:31`) | 6.4, 7.1 |
| everything about the three buildings, the bell and foraging | NEW `config/buildings.json` | NEW `schema/fields-buildings.json` | NEW pure Tier 1 test (no new asset-pipeline case) | 17.9 |

**Route for building data: a new file.** Reasons: `structures.json`, `map-sites.json` and `fields-world.json` belong to `asset-pipeline.data.world`, which rebuilds nine tier rows with `obligationRef:'BL-'+(i+1)` positionally (`data-camp.cjs:103-104`), demands `IDs.size===42` (`:140`), reads the assemblies and art packs and runs a strict build plus a compiled test. None of those files has changed on dev since `18e77bcf` (`git log`), so there is no precedent for extending them and every extension lands in Phase 8's merge surface. A new file costs: one line in `G/core/KingdomZombies.Core.csproj:16-17`, one reader (simulation half), one field table, and the binding list of `text-data.json` grows by itself (it enumerates `content/config/*.json` and `content/schema/*.json`).

Contents of `buildings.json` `[ASSUMED]` starting values, all tunable:

- `barracks`: site x −6.7; tiers 1..3: places 10/20/30, price 60/120/200, health 300/450/600, workerSeconds 40/60/80.
- `sawmill`: site x +13.1; tiers 1..3: lumberjacks 2/4/6, store 20/40/60 wood, price 50/100/160, health 250/375/500, workerSeconds 40/60/80; `secondsPerWood` 30 per lumberjack.
- `workshop`: site x +6.6; one tier: price 80, health 300, workerSeconds 50; woodStore 10; productStore 8; recipes `[{product:"IT-26",wood:2,seconds:40},{product:"IT-25",wood:2,seconds:40},{product:"IT-07",wood:3,seconds:60},{product:"IT-02",quantity:10,wood:1,seconds:30},{product:"IT-04",wood:2,seconds:40}]`; queue limit 8.
- `day`: `eveningLeadSeconds` 45. `alarm`: `calmSeconds` 20, `threatRangeUnits` 30.
- `foraging`: `secondsPerSearch` 20, rows `{item, quantity, weight}` for IT-28, IT-02, IT-29, IT-27.
- `mainPlaces` stays in `jobs.json` (6.4) because the data case already reads that table.

A `source.section` must match `/^\d+\.\d+$/` in the existing cases, and `17.9` matches. Every field row needs an `evidence` line that occurs in the section text, so write 17.9 with one table row per configured value.

Dependency (simulation half): the reader class and the bounds for `buildings.json`, and whether the site coordinates must also appear in `map-sites.json` for the territory code.

## 4. Building pictures

Facts: `G/game/assets/buildings/main-tiers.png` and `defenses.png` are 1024×512 pixel atlases; their pack documents name Pillow recipes (`recipes/build-main.py`) that are not in the repository. `G/game/foundation/camp/cues/CampArtCatalog.cs:46-81` picks a part by Kind, State and health and returns null for kinds other than Main, Wall, Tower. `G/game/foundation/FoundationAppearanceAssets.cs:97-105` parses a fixed pack list. Part set per tier in `packs/defenses.json`: intact, damage-light, damage-heavy, destroyed, frame, frame-damaged, plus one site marker per kind and the shared scaffold overlay.

**Route:** new generator `G/tools/building-art/` in the shape of `interface-art` (`generate.cjs --write | --check | --out <folder>`, `generate.test.cjs`, `README.md`), output:

- `G/game/assets/buildings/camp-buildings.svg` (+ `.svg.import`), one sheet;
- `G/game/content/packs/camp-buildings.json` with `atlas`, `tiers`, `parts` in the `defenses.json` row shape (`{"id","kind","tier","states":{"intact","damage-light","damage-heavy","destroyed"},"frame","damagedFrame","footprint"}`), kinds `barracks`, `sawmill`, `workshop`.

Parts: barracks 3 tiers × 6 states, sawmill 3 tiers × 6 states + working frames, workshop 1 tier × 6 states, three site markers = 45 parts + frames.

Layout, measured with `node -e` from the pack rects and the layout code (world units, 16 px per unit, `FoundationSpectator.cs:16`):

| Thing | Extent on x |
|---|---|
| main building with crates and chest | −4.61 .. +4.35 (hall facade −4 .. +4, 3.88 high) |
| berry bush at ±10 | ±8.8 .. ±11.2 |
| fruit tree at ±16 | trunk narrow, canopy 12 wide, 13 high |
| tower at ±21, tier 3 | ±15 .. ±27 |
| free ground | −8.8 .. −4.61 (4.2), +4.35 .. +8.8 (4.45), +11.2 .. +15 (3.8) |

So: barracks at x = −6.7, at most 4.0 u wide; workshop at +6.6, at most 4.0 u wide; sawmill at +13.1, at most 3.6 u wide; heights up to about 4 u. The plant positions `[10,50,16]` are pinned by `worldSource` against section 3.1, so the plants do not move. Site interaction radius is 3 u and the main building's 4 u wins the E key, so the centres above keep each site reachable without standing in the main radius.

Checklist: (1) generator + self-test, added to the list in `G/tools/game-tests/basic.cjs:22-24` and to the `repository` and `foundation` impact paths in `G/tools/game-tests/catalog.json`; (2) pack in `FoundationAppearanceAssets.cs:97-105` and `CampArtReader.cs` (447 lines, add a small reader file instead of growing it); (3) new kinds in `CampArtCatalog.Structure` (397 lines; Phase 8 file, keep to one branch per kind that calls a new `CampBuildingArt` class); (4) scale entry in `cues/CampArtScale.cs`; (5) the declared resource lists that name generated sheets: `G/tools/gameplay-checks/rendered.cjs:390-391` and `S/survivors-packaged.cjs:34`; (6) `G/tools/README.md` row and `docs/architecture/repository-layout.md`; (7) `asset-bindings.cjs --write`.

Dependency (simulation half): the public site rows must carry Kind `Barracks`/`Sawmill`/`Workshop`, tier, state, health and, for the count shown at night, the number inside.

## 5. Sawmill animation and character clips

- **Sawmill working animation:** a frame cycle of 4 frames (saw blade and log move) chosen by the elapsed time while the site row says "working". `cues/FoundationCampWorld.cs:59` `Project(JsonElement world, long elapsed)` already receives the elapsed time, and wildlife frames are chosen by time the same way. No new node type, no shader. Dependency: a public working flag on the sawmill row.
- **Lumberjacks** are inside while they work, so they need no new clip. Walking to and from the stash with wood uses `carry` (0.8 s).
- **Workers** use `hammer` with the `hammer` tool layer, **clearing** uses `chop` with `axe` (`RigHands.cs:102-131`), unchanged.
- **Foraging** reuses `gather` (2 s, "picking on the ground" in the rig clip table). No new clip.
- **Workshop master** is inside while working; carrying uses `carry`.
- **Bell:** no character clip; the bell is a part of the main building panel, not a world object.

So the rig generator changes only for icons, held tools and the pack document of section 1. If a `gather` variant is wanted later it is one clip in `G/tools/character-rig`, not needed now.

## 6. Sounds

All four are generated cues; `content/audio/events.json` (30 recorded events AU-01..AU-30, part of the census) is not touched. Precedent `da159fd9`: `G/tools/character-audio/lib/effects/melee.cjs`, the variant table at `generate.test.cjs:24-37` (`'hit.wall.wood': 3, 'hit.wall.metal': 3`), `G/game/foundation/sound/library/SoundCues.cs`, a rule class of its own (`sound/characters/SoundWalls.cs`, 150 lines) called from `CharacterSounds.cs:57`, and `V/CharacterSoundTests.cs`. A positional one-shot is played with `sheet.Put(source:, at:, cue:, delay:, gain:)` (`sound/characters/SoundSheet.cs:77`).

| Sound | Cue | Route |
|---|---|---|
| Bell | `camp.bell` (3 variants) | struck metal: inharmonic partials with a long decay; played at the main building when the alarm starts |
| Sawing | `saw.stroke` (3 variants, about 0.5 s) | NOT a loop. One-shot per saw stroke, started by the same elapsed-time cycle as the picture, at the sawmill position, while the row says working |
| Workshop | `workshop.work` (3 variants) | wood rasp and tap, one-shot at an interval while the master works inside |
| Foraging | `forage.dig` (3 variants) | soft soil scrape on the contact of the `gather` clip |

Why no loop: only music and ambience have looped streams (`sound/players/SoundBank.cs:49-56` sets `LoopMode` for `catalog.Music` and `catalog.Ambience`; `GameSound.cs:160-162` has two `SoundLoopPlayer`s, neither positional). Repeated one-shots need no new player.

Checklist: (1) new effect file `G/tools/character-audio/lib/effects/camp.cjs` registered in `effects/index.cjs`; (2) four rows in the variant table of `generate.test.cjs`; (3) `node G/tools/character-audio/generate.cjs --write` (about 30 s; rewrites `game/assets/audio/character.res` and `content/audio/generated.json`); (4) constants in `SoundCues.cs`; (5) one new rule class `sound/characters/SoundCamp.cs` + one call in `CharacterSounds.cs`; (6) tests in `V/CharacterSoundTests.cs`; (7) `asset-bindings.cjs --write`.

Measuring: `G/tools/character-audio/lib/measure.cjs` gives peak, true peak, RMS, weighted and integrated loudness, spectrum balance and attack (`report(channels, rate)`, `:172`); `generate.cjs --out <folder>` writes WAV files and pictures for listening. The recorded packs are measured by `node AP/cases/audio.cjs --technical` (`audio.cjs:321`), which does not cover generated cues. Hand the `--out` folder to the creator; state in the summary that nobody has listened.

Dependency (simulation half): the public world must show the alarm start, the working sawmill and workshop, and a foraging contact, or the rules cannot hear them.

## 7. Interface and text

Limits: window frame (24, 112, 1232, 528); content-local elements end by y 464; text 16 px or larger; buttons 48 px high; 4 px focus outline; Tab wraps; Enter and Space activate (`.planning/phases/07-camp-economy-and-development/07-UI-SPEC.md:50,:95,:204-205,:282-283`). Files at the limit: `tabs/CampPeopleTab.cs` 499 lines, `tabs/FoundationCampWindow.cs` 497, `cues/FoundationCampWorld.cs` 446, `tabs/FoundationSitePanel.cs` 416 - all new interface code goes into new files, with one call each in the old ones.

| Addition | Where | Notes |
|---|---|---|
| Ring the bell + alarm state | Main tab, Orders column (616,0,600,464): one more 112 px block; today "At most three blocks ... from y 44, at a 112 px pitch" | new `tabs/CampBellBlock.cs`; 44 + 4×112 = 492 > 464, so the bell goes into the Status column (16,0,584,464) under the status lines |
| Places and people inside | Main tab Status line and the site panel of barracks | replaces the fireside line `camp.site.fireside 'Fireside places {places}'` |
| Barracks / sawmill / workshop panels | site panel (opened with E at the site) | `FoundationCampSites.cs:323` `site.Kind is not ("Wall" or "Tower")` and `:60-69` need the new kinds; panel bodies in new `tabs/CampBuildingPanel.cs`, `tabs/CampWorkshopPanel.cs` |
| Workshop product list and queue | workshop panel | one 48 px button per recipe (5 rows from y 44 at 52 px pitch end at y 300), queue line and store counts below; each button is a focus stop in layout order |
| "N inside" over a building at night | world label in `cues/` | new small class; text 16 px; dependency: count on the site row |
| Three more jobs in the People tab | `FoundationCampRoster.cs:29-41` `Roles` (5 entries) | LAYOUT BREAK: job rows are 48 px at a 4 px gap from y 144 (`CampPeopleTab.cs:115-118`), five end at y 400, eight would end at y 556 > 464. Route: two columns of four rows (column width 344, gap 16), the requirement text moved into the reason line for the focused job `[ASSUMED]` - needs a look by the creator. The roster then shows eight job groups plus Controlled. |
| Population text | `camp.people.population 'Population {population} / {cap}'` | cap becomes the places; `camp.people.fireside` and the `recruit-blocked.fireside` / `job-blocked.fireside` rows fall away or are reworded |

Text chain: `AP/cases/text-data.cjs` is the author. Add a separate block `BUILDINGS_COPY` on new lines next to `CAMP_COPY` (`:44-108`), merged into the copy map, plus placeholder types in `TYPES` (`:111-114`); do not edit the long `CAMP_COPY` lines except the reworded rows, because Phase 8 edits this file (49 lines). The source reference `CAMP_SOURCE` (`:109`) points at the Phase 7 UI contract; give the new block the CONTEXT file of this task as source. Register every new id in `G/game/foundation/camp/FoundationCampCopy.cs` `RequiredIds` (`:22-`) and in the `CopyIds` list of the class that formats it.

Keys to add `[ASSUMED]` wording: `camp.role.worker`, `camp.role.lumberjack`, `camp.role.workshop-master`, `camp.people.group.*` for the three, `camp.people.requirement.hammer`, `.axe`, `camp.people.requirement-item.hammer`, `.axe`, `camp.people.places`, `camp.people.recruit-blocked.places`, `camp.activity.sleeping`, `.sawing`, `.crafting`, `.foraging`, `.alarm`, `.carrying-wood`, `camp.structure.barracks`, `.sawmill`, `.workshop`, `camp.site.places`, `camp.site.inside`, `camp.site.lumberjacks`, `camp.site.store`, `camp.bell.ring`, `camp.bell.active`, `camp.bell.ended`, `camp.workshop.queue`, `camp.workshop.add`, `camp.workshop.queue-full`, `camp.workshop.no-wood`, `camp.workshop.no-master`, `camp.workshop.product`, `camp.wait.worker` reworded ("Waiting for a worker."), `camp.success.order` reworded, `camp.explain.clearing` reworded (it says "No wood is produced").

Hash chain, in this order, each a separate commit where noted:

1. edit spec, config, field tables, `text-data.cjs`;
2. `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author` (writes `content/text/en.json`, `expanded.json`, `content/packs/text-data.json`), then `--author-documentation` (`docs/content/fields.md`), then `--author-compat` (`compatibility.json`) - `text-data.cjs:159-168`;
3. `node src/godot-game/tools/character-rig/generate.cjs --write` (icons, fits, the new item pack, and it rebinds `content/animation/bow.json` and `locomotion-melee.json` to the hashes of `items.json` and `combat.json`, `lib/documents.cjs:172,:206`);
4. the packs that bind `items.json` by hash: `packs/ui-camp.json`, `ui-inventory.json`, `ui-legacy-stash.json` and `config/session-save.json` (shown by `node -e`); how they are rewritten is Open Question 3;
5. commit everything;
6. `node src/godot-game/tools/verification/asset-bindings.cjs --write`, which refuses a tree with other uncommitted changes and rewrites only `AP/required-cases.json`, `content/packs/delivery.json`, `content/pack-index.json`; commit these three alone;
7. `node src/godot-game/tools/verification/asset-bindings.cjs --check`.

## 8. Existing tests and scenarios that change

Counts are occurrences found by a word search (`node -e` over the files; a heuristic, not a list of failing tests). Columns: eight survivors / fireside / unassigned / other.

| File (lines) | eight | fireside | unassigned | other | What changes |
|---|---|---|---|---|---|
| `V/CampPopulationTests.cs` (388) | 18 | 47 | 12 | price-5: 3 | places replace fireside; start 5 |
| `V/CampTabTests.cs` (1116) | 23 | 31 | 12 | foods 5 | header text, job rows, 4 foods |
| `V/CampRoleChangeTests.cs` (289) | 19 | 8 | 10 | price-5: 5 | unassign costs 0 |
| `V/CampWorkerTests.cs` (1553) | 4 | 6 | 15 | | builders are workers |
| `V/CampRolesTests.cs` (1440) | 7 | 0 | 5 | roles 5 | eight roles |
| `V/CampDefinitionsTests.cs` (450) | 2 | 7 | 6 | kinds 6 | jobs.json shape |
| `V/CampSitePanelTests.cs` (1253) | 4 | 9 | 2 | | new kinds in the panel |
| `V/CampStructureTests.cs` | | 10 | | kinds 7 | |
| `V/CampConvergenceTests.cs`, `CampUpgradeTests.cs`, `CampRecruitTests.cs` | 2 | 6 / 5 / 4 | 2 | | places |
| `V/CampSeamTests.cs`, `CampCoherenceTests.cs` (1815) | 7 / 4 | | 5 | foods 3 | |
| `V/CampSaleTests.cs`, `CampPaymentTests.cs` | | | | foods 7, price-5: 2 | potatoes; price 0 |
| `V/CampHaulTests.cs`, `CampSafetyTests.cs`, `CampEquipmentTests.cs` | | | 4 / 5 / 4 | | hauling stays with unemployed; building moves |
| `V/CampGuardTests.cs`, `CampRepairTests.cs`, `CampOrderTests.cs`, `CampWorldCueTests.cs` | | | | kinds 15 / 11 / 8 / 8 | builders, new kinds |
| `V/AppearanceStateTests.cs`, `SurvivorsPopulationTests.cs`, `SurvivorsSnapshotTests.cs` | 3 / 2 | | | 24 items: 8 / 2 | 29 items, 5 survivors |
| `S/camp-headless.cjs` (2031) | 3 | 14 | 23 | | assign workers before orders |
| `S/camp-solo.cjs` (2215) | 1 | 14 | 10 | | same, rendered |
| `S/camp-drivers.test.cjs` (4232) | 10 | 17 | 7 | roles 8 | driver decisions |
| `S/camp-headless-lan.cjs`, `camp-lan.cjs` | 1 | 9 / 5 | 3 / 2 | | |
| `S/survivors-headless.cjs`, `survivors-lan.cjs`, `survivors-packaged.cjs` | 2 / 2 | | | 24 items: 2 | start count, resource list |

Also: the shared fixture `G/core/combat/CampCombatFixture.cs` (`CreateCamp`, used by nine test files) and `V/CampFixtureTests.cs`, `V/CampScenarioFixtureTests.cs` - give the fixture workers with hammers so that the many order tests keep one line of setup. Inspection hub: `G/game/inspection/camp/CampChecks.cs:119` fixed role list `["unassigned","gatherer","hunter","melee","archer"]`, `:164`/`:189` three foods, `:137` fireside per level; `AP/cases/ui-camp.cjs:15` expects foods `[['IT-08',1],['IT-09',2],['IT-10',4]]`. Tools with a 24-item assumption: `AP/cases/ui-kit.cjs` (10 hits), `items.cjs` (6), `ui-inventory.cjs` (4), `corpses.cjs` (4), `world.cjs` (4), `export-portability.cjs` (4).

Catalog rows whose text or steps change (`G/tools/game-tests/catalog.json`, 58 rows): `camp.headless.sales`, `.roles`, `.gathering`, `.hauling`, `.walls`, `.repairs`, `.main-tiers`, `.clearing`, `camp.headless.lan.races`, `.orders`, `camp.solo.people`, `.sites`, `.repairs`, `.main`, `.night`, `camp.lan.purchase`, `.sites`, `survivors.headless.start`, `survivors.solo.world`, `survivors.lan.population`. Requirement texts that 17.9 overrides: `.planning/REQUIREMENTS.md:90` CHAR-01 "eight total recruited survivors", `:168` NPC-02 fireside limits, `:173` NPC-07 "Unassigned workers alone", `:284` exclusion row.

## 9. New cases and the final verification

New catalog rows (row shape as `camp.headless.roles`: `id, adapter "scenario", group, runGroup, order, owner, tier, title, requirements, sourceIds, importance, rationale, tags, procedure, driver, setup, actions, expected, reset, roles, evidence, phaseEnd`). Put them in the existing groups and drivers so that no new game process group is started:

| id | tier | driver | covers |
|---|---|---|---|
| `camp.headless.places` | 2 | `S/camp-headless.cjs` | 5 at start, recruiting blocked at the limit, barracks raises it |
| `camp.headless.night-inside` | 2 | same | non-guards inside at night, counts, out at dawn, building destroyed |
| `camp.headless.bell` | 2 | same | ring, weapons taken and returned, ends after calm time |
| `camp.headless.sawmill` | 2 | same | lumberjacks need axes, wood made, carried in the evening |
| `camp.headless.workshop` | 2 | same | queue, wood consumed, products to the stash |
| `camp.headless.workers` | 2 | same | only workers build, hammer taken, unassign costs 0 |
| `camp.headless.foraging` | 2 | same | gatherers bring the four items when plants are empty |
| `camp.solo.buildings` | 3 | `S/camp-solo.cjs` | the three pictures, panels, workshop clicks, bell button |
| `camp.solo.night-inside` | 3 | same | figures gone at night, "N inside" label |
| `camp.lan.buildings` | 3 | `S/camp-lan.cjs` | guest sees the same counts, queue and alarm |

The procedure file for these rows is a new `261223-m4l-SCENARIOS.md` in the task folder `[ASSUMED]`; the `camp` impact list names the Phase 7 scenarios file, add the new one. Pure tests: new files `V/CampPlacesTests.cs`, `CampNightTests.cs`, `CampBellTests.cs`, `CampSawmillTests.cs`, `CampWorkshopTests.cs`, `CampForagingTests.cs`, `BuildingDefinitionsTests.cs` (the Tier 1 validation of `buildings.json` against 17.9), `BuildingArtTests.cs`, each with `[Trait("Tier","1")]` and edge tests named like `Phase06_E001_Description` (`docs/workflow/local-testing.md`).

After each plan: the strict build only, from `src/godot-game`:
`dotnet build KingdomZombies.slnx --no-restore --disable-build-servers -p:UseSharedCompilation=false -nodeReuse:false -p:NuGetAudit=false -v:q`
plus the generator checks that plan touched.

End of task, in this order, one command at a time (never two `check.cjs` runs in one worktree):

1. the strict build above;
2. `node src/godot-game/tools/character-rig/generate.cjs --check`, `node src/godot-game/tools/character-audio/generate.cjs --check` (about 25 s), `node src/godot-game/tools/interface-art/generate.cjs --check`, `node src/godot-game/tools/building-art/generate.cjs --check`;
3. `node src/godot-game/tools/verification/asset-bindings.cjs --check`;
4. `node src/godot-game/tools/game-tests/check.cjs --pr` (strict build, repository, pure, headless smoke);
5. `node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.data.foundation,asset-pipeline.data.items-combat,asset-pipeline.data.economy,asset-pipeline.data.world,asset-pipeline.text.catalog,asset-pipeline.text.compatibility` (the hash chain, fails fast);
6. `node src/godot-game/tools/game-tests/check.cjs --tier 2` (84 required headless cases today, 91 with the new ones);
7. write the review file (local JSON: `revision`, `reviewer`, `status: clean`; refused for another revision), then the new and changed window cases: `node src/godot-game/tools/game-tests/check.cjs --case camp.solo.buildings,camp.solo.night-inside,camp.lan.buildings,camp.solo.people,camp.solo.sites,camp.solo.main,camp.solo.night --review FILE`;
8. the rest of the selected set: `node src/godot-game/tools/game-tests/check.cjs --tier 3 --review FILE` (64 required window cases today). The window run needs the desktop: agree with parallel sessions first.

Expected time `[ASSUMED]` from earlier summaries: `--pr` about ten minutes, `--tier 2` and `--tier 3` each well over half an hour; one scenario group has a 20 minute default budget and a 60 minute cap. Repeat only failed cases with `--failed REPORT`.

## 10. Documents to update

- `specs/0.1/initial-spec.md` (17.9 and the in-place tables), `specs/0.1/assets-and-resources.md:107` (K16 says "These props do not create purchasable hammer/axe items or new tool requirements."), `:242` AN-12 "Unassigned CH-01", `:317` BL-14 "Tiered 8/12/16 capacity" - add a dated note line, do not renumber the register.
- `.planning/PROJECT.md:47` (24 baseline item definitions), `:49` (eight starting survivors, four assigned roles), `:66`, `:150`; `.planning/REQUIREMENTS.md:90`, `:168`, `:173`, `:180`, `:284` - an amendment note that names 17.9; requirement ids stay.
- `docs/content/fields.md` (generated, step 2 of the chain), `docs/content/README.md` and `production.md` (new generator and pack).
- `src/godot-game/tools/README.md` (fourth generator), `docs/architecture/repository-layout.md`, `src/godot-game/game/docs/README.md:21` (sound players paragraph), the three generator READMEs where their outputs change (rig: icons, held tools, item pack; audio: four cues).
- `.planning/phases/07-camp-economy-and-development/07-UI-SPEC.md` is a closed phase record: do not edit; the task's own UI notes go into the task folder.
- `.planning/STATE.md` quick-task row with a link to the SUMMARY file, not the folder (a folder link fails `basic.repository`).

## 11. Plan split for this half

| Plan | When | Content | Phase 8 shared files |
|---|---|---|---|
| C1 Data and text | BEFORE the simulation plans | merge `origin/dev` first; spec 17.9 + tables; `items.json`, `run.json`, `jobs.json`, `food-wildlife.json`, new `buildings.json` + field table; reader count pins; data-case edits; ALL new copy keys; rig icons, held tools, item pack; hub count checks; whole hash chain once | spec, `data-camp.cjs`, `data-foundation.cjs`, `fields-*.json`, `text-data.cjs`, `en.json`, `expanded.json`, `RunDefinitions.cs`, `FoundationCampCopy.cs` - all here and nowhere else |
| C2 Building art | after the simulation publishes site rows (generator part can start earlier) | `building-art` generator, sheet, pack, `CampBuildingArt`, sawmill frames, "N inside" label | `CampArtCatalog.cs`, `FoundationCampWorld.cs`: one call each |
| C3 Sounds | after the simulation | four cues, `SoundCamp.cs`, tests, `--out` folder for the creator | none |
| C4 Interface | after the simulation protocol | bell block, building panels, workshop queue, people tab with eight jobs, places text | `FoundationCampWindow.cs`, `FoundationCampInteraction.cs`: one hook each |
| C5 Tests and documents | last | repair the files of section 8, fixture with workers, new pure tests and catalog rows, documents of section 10, the one long run of section 9 | camp scenario drivers, `catalog.json` |

C1 changes behaviour that existing tests pin (5 survivors, price 0), and tests run only at the end, so the tree compiles after C1 but its tests are red until C5; say so in the C1 summary. If a later plan needs one more copy key, it repeats chain steps 2, 5, 6, 7 of section 7.

## Common Pitfalls

1. **The branch is behind dev.** `1e9532ba` (#42) changed `CampArtCatalog.cs`, `CampArtLayer.cs`, `CampArtLayout.cs`, `CampArtModel.cs`, `CampArtPart.cs`, `CampCueReadback.cs`, `CampCueSite.cs`, `FoundationCampWorld.cs`, `CampWorldCueTests.cs`, `WorldProportionTests.cs`, and mirrors walls and towers to the left side. Merge dev before C1; re-measure the left free ground for the barracks afterwards.
2. **Whichever of this task and Phase 8 merges second redoes the chain**: both edit the same long lines of `data-camp.cjs` (`SOURCE_PINS`, `ECONOMY`), both whole-file hashes, `fields-economy.json`, `text-data.cjs`, `en.json`, `expanded.json`, `RunDefinitions.cs`. Resolve the conflict by taking both rule changes, then recompute hashes and rerun steps 2 to 7 of section 7; never merge the generated files by hand.
3. **`asset-bindings.cjs --write` refuses a dirty tree** and expects exactly 180 valid outputs. Commit first; do not add obligations.
4. **A new asset-pipeline case id changes `required-cases.json`** (54 cases with full metadata) and its copy in `delivery.json`. Validate `buildings.json` with a pure test instead.
5. **Parallel `check.cjs` runs lock each other's build output** (28 cases did not start in an earlier run). One at a time.
6. **500 lines per file, 20 methods, 15 fields, named arguments.** `CampPeopleTab.cs` has one line left.
7. **Generated sprites and filtering.** `FoundationCampWorld.cs:433` sets `TextureFilter Nearest` for camp sprites; a vector sheet drawn with Nearest looks jagged. Set the filter per sprite kind in the new class.
8. **An agent cannot hear.** Every new cue is reported with its measurements and a WAV folder for the creator; no claim that it sounds right.

## Assumptions Log

| # | Claim | Section | Risk if wrong |
|---|---|---|---|
| A1 | Item values (footprint, stack, weight) and all numbers in `buildings.json` | 1, 3 | balance only; values are data |
| A2 | Hammer and axe strike with the fists row, drawn as a tool swing | 1 | a real weapon row is a larger change in spec 4.3, combat reader and data case |
| A3 | A pack whose atlas is the SVG icon sheet is accepted by all pack consumers | 1 | a different way to satisfy `itemReferences` is needed |
| A4 | Start stash gets only hammers and axes; wood, potatoes, scraps start at 0 | 1 | earlier request (xc4) wanted at least five of every item at start |
| A5 | People tab with two columns of four job rows | 7 | layout must be redesigned; eight rows do not fit one column (measured) |
| A6 | Copy wording and key names | 7 | reworded in review; each change reruns the chain |
| A7 | Site centres −6.7, +6.6, +13.1 fit after #42 | 4 | re-measure after merging dev |
| A8 | Run times of the long checks | 9 | scheduling only |
| A9 | New scenarios file in the task folder is accepted as `procedure` | 9 | catalog test may demand a phase folder path |

## Open Questions

1. **Do hammer and axe have attack values of their own?** Known: the creator said workers "use the hammer". Unclear: damage and reach. Recommendation: fists values now (A2); ask the creator in review. Belongs to the simulation half.
2. **Which other code reads every item pack?** `G/core/content/PackLinkCheck.cs:321-323` and `G/game/inspection/inventory/InventoryLayouts.cs:158-159` choose a pixel pack by index (below 10 or not). Not verified what they do for index 24 to 28. Check before C1 fixes the route of section 1 step 5.
3. **How are the `items.json` hashes in `ui-camp.json`, `ui-inventory.json`, `ui-legacy-stash.json` and `session-save.json` rewritten?** No author switch was found (`grep` for `includes('--` shows only `text-data.cjs`, `hub.cjs`, `check.cjs`). Quick 261221-xc4 changed `items.json`-dependent files; read its commits (`git log -- src/godot-game/game/content/packs/ui-inventory.json`) for the procedure.
4. **How were the per-index rows of `fields-items-combat.json` and `fields-foundation.json` authored?** Only `describeFields` (a flattener) is exported. A one-off clone script is assumed.
5. **Does the roster column scroll with nine groups?** Not read.
6. **Is `map-sites.json` needed for the three new site positions** (territory, portals, interaction)? Simulation half decides; if yes, `asset-pipeline.data.world` and `fields-world.json` enter C1 after all.
7. **Eating a potato:** which held picture `RigHands.Food` shows for IT-28 was not designed.
8. **Tier 3 selection for a quick task:** whether `--tier 3` or a narrower `--base origin/dev` selection is wanted for the final run is the coordinator's call; the creator waived the full window run in 261223-0ji.

## Sources

Primary (read in the worktree this session): the files cited inline; `docs/workflow/verification.md`, `local-testing.md`, `shared-game-tests.md`, `docs/content/README.md`, `production.md`, `src/godot-game/tools/README.md` and the three generator READMEs; `node src/godot-game/tools/game-tests/check.cjs --list` (326 cases: 84 required tier 2, 64 required tier 3, 27 required tier 1); `node -e` checks named in the text; `git diff --stat origin/dev origin/feature/08-zombie-campaign-and-outcomes`; summaries of quick tasks 261221-xc4, 261222-q4v, 261222-i0x, 261223-0ji.

No outside source was used. No package is installed by this task (no Package Legitimacy Audit needed). Security domain: no new input surface in this half; the new config file is read with the same strict reader rules as the others.

**Valid until:** the next merge of dev or Phase 8 into the branch (line numbers and hashes move).
