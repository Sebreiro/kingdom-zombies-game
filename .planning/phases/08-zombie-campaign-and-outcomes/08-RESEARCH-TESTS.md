# Phase 8 research appendix: content data, specification text, tests, runner and tooling

The open questions in section 13 are answered in [08-DECISIONS.md](08-DECISIONS.md). [08-RESEARCH.md](08-RESEARCH.md) is the summary, and its plan list replaces section 12.4.

Researcher area C. Read on 2026-12-22 at `d48b9028` (branch on top of `dev` `4ddfe37e`). Facts were read in the current files or measured, unless a line says `[ASSUMED]`.
Status: sections 0 to 13 complete, 2026-12-22 13:40. What I ran: read-only commands, small Node scripts, `asset-bindings.cjs --check` (PASS, 180 bindings, 4 s) and `edge-check.cjs` for 06, 07 and 08 against the test assembly the orchestrator had built. I ran no build, no test suite and no game window. The `--pr` numbers are the orchestrator's runs, which I only read.

Path short forms: `G/` = `src/godot-game/`, `C/` = `src/godot-game/game/content/`, `T/` = `src/godot-game/tools/`, `V/` = `src/godot-game/tests/verification/`, `S/` = `src/godot-game/tests/scenarios/`, `P7/` = `.planning/phases/07-camp-economy-and-development/`, `P8/` = `.planning/phases/08-zombie-campaign-and-outcomes/`, `SPEC` = `specs/0.1/initial-spec.md`, `ASSETS` = `specs/0.1/assets-and-resources.md`.

## 0. Read this first

1. **A second creator task changes the same files right now.** Draft PR #36 (`feature/261222-q4v-living-characters`, plus the local branch `feature/261222-q4v-menu`) is based on the same `dev` commit. Details in 12.1. In short: Escape never leaves a run any more (new in-run menu), every arrow gets ballistics and a draw time, the pack index, `fields.md`, DT-03, DT-05 and DT-25 change, two specification tables are already edited there, and its plan reserves **specification section 17.5** (its PLAN progress item 8). Phase 8 must not hard-code "17.5", must leave runs through one shared helper, and needs at least one merge of `origin/dev` before its content, driver and binding plans.
2. **Config and specification must change in one plan.** The data gates compare the config tables with the specification tables (`T/asset-pipeline/cases/data-campaign.cjs`, `data-foundation.cjs`), and two schema files pin the SHA-256 of the whole specification. A plan that changes only one side leaves four or more cases red.
3. **Four campaign tables are not loaded by the game at all**: DT-12 zombies, DT-13 zombie-loot, DT-14 zombie-progression, DT-15 portals-assaults. DT-15 is 99,384 bytes and the game's document limit is 65,536 bytes (`G/core/content/RunDefinitions.cs:23`).
4. **The loader's errors do not name the value or the reason.** AC-18 and SPEC l.816 require file, field, value and reason. Today the message is `RUN_DEFINITION_INVALID <path>: <field>` (`G/core/content/RunDefinitions.cs:146-172`, `G/core/content/JsonFields.cs` `Invalid`).
5. **Eight prohibitions need executable proof** (P8/08-SPEC.md l.455-464). This is new: Phase 7 had none. The GSD verifier only accepts a `node --test` file with a known-bad and a known-good subject (section 11.3).
6. **164 edges, exactly one Tier-1 method each**, name `Phase08_E###_<Description>`. The census tool passes today for 06 (132) and 07 (168) and reports all of 08 missing, as expected.
7. **`basic.pure` has little room on a busy PC**: 167.5 s of a 240 s limit in the baseline run, 928 tests. Hosted CI and an idle PC are faster.
8. **The HUD clock of Phase 7 is a countdown** ("Day 1 · Night in 9:59", creator decision UA-5 of 2026-11-30). D-10 and AC-52 say no countdown. This needs its own decision entry (section 12.2, item 1).
9. **Headless LAN has two rules in the documents**: `docs/workflow/local-testing.md:7` keeps four peers for headless LAN, Phase 7 used host + one guest (07-CONTEXT D-27, for that phase only). AC-01, AC-18 and AC-56 need four.
10. **11 Phase 4 inspection rows belong to Phase 8** and are still `planned`. ROADMAP l.579 says to include them.

## 1. Data inventory

### 1.1 What the game loads today

`G/core/content/RunDefinitions.cs:58-62` `DocumentPaths` = 11 documents. `Load` l.84-116 reads them in the order inventory, survivors, items, run, combat, food, time, jobs, sites, structures, guards.

| DT | File (`C/config/`) | Bytes | Fields | Loaded by the game | Reader |
| --- | --- | ---: | ---: | --- | --- |
| DT-01 | `run.json` | 3,917 | 206 | partly | `RunDefinitions.cs`; stash l.20-45, starting survivors, wildlife cap, succession. Not read: `activeZombieCap` l.7, `defaultMap` l.9, `livingPortals` l.13, `outcomes` l.47 |
| DT-02 | `time.json` | 678 | 25 | partly | `G/core/camp/definitions/RunCampDefinitions.cs:54-69`. Read: `daylightSeconds` 600, `nightSeconds` 300, `dawnEvents`, `activeGamePauses`, `dailyEventPolicy`, `transitionTiming`, `visualTransitionChangesDuration`, `stageBoundary`. Not read: `openingWaveFreeDays` 1 l.6, `escalationIntervalDays` 3 l.7, `stageOriginDay` 1 l.8, `stageOriginIndex` 0 l.9, `firstScheduledNight` 2 l.11, `regularWavesPerLivingPortalPerNight` 1 l.12, `graceSuppressesProvocation` and `graceSuppressesRetaliation` false l.13-14 |
| DT-05 | `combat.json` | 4,135 | 151 | partly | `G/core/content/CombatDefinitionsReader.cs`. Not read: attack `spitter.spit` (12 damage, 3 s, 16 u, 6 stamina), projectile `spit` (8 u/s, 3 s life, 16 u, stops at terrain and first eligible hit, allies pass), `contactLimits` {structure 6, survivor 3}, `handRules.npcZombieAutoRefill`, `handRules.fallback`, `cosmeticAcid` |
| DT-07 | `jobs.json` | 8,885 | 278 | partly | Section `army` l.281-313 is read by no C# file |
| DT-09 | `map-sites.json` | 19,287 | 814 | fully | `G/core/camp/definitions/CampWorldReader.cs:83-119`; values pinned in `V/CampDefinitionsTests.cs:194-232`; matches AC-02 |
| DT-03/04/06 | `survivors.json` 1,799 B, `items.json` 15,550 B, `inventory.json` 2,551 B | | | yes | `RunDefinitions.cs` |
| DT-08/10/11 | `food-wildlife.json` 2,556 B, `structures.json` 14,173 B, `towers.json` 4,000 B | | | yes | `RunDefinitions.cs`, `G/core/camp/definitions/` |
| DT-12 | `zombies.json` | 4,845 | 158 | **no** | |
| DT-13 | `zombie-loot.json` | 6,284 | 271 | **no** | |
| DT-14 | `zombie-progression.json` | 3,453 | 148 | **no** | |
| DT-15 | `portals-assaults.json` | 99,384 | 86 + documentation | **no** | l.97-2272 is `fieldDocumentation` |
| DT-16 | `session-save.json` | 193,774 | 163 | no | Phase 9 sample; `requiredState` names rally squads, wave queues, warnings |
| DT-17 | `presentation.json` | 1,045,030 | 917 | no | |
| DT-25 | `local-preferences.json` | 122,056 | 112 | no | PR #36 starts to use it (music volume) |

The sum of all documented fields is 4,708. That number is hard-coded (`T/asset-pipeline/cases/text-data.cjs:152`).

World and effect data that the client already loads (`G/game/foundation/world/FoundationAppearanceAssets.cs:52,102-106,155-158`): `C/world/map.json` (edges, ground, terrain, layers, **lighting** curve, portals, walls, towers, clearings, plants, wildlife zones, rallies, reveal, interaction), `C/world/portal-assemblies.json` (six portals, `spawnOffset`, `blocker`, `projectileRect`, `ruinPassable`, `ruinPermanent`), `C/packs/effects-portals.json`.

### 1.2 Values of the campaign tables

**DT-14 `zombie-progression.json`** (174 lines)

| Lines | Content |
| --- | --- |
| 4-14 | `intervalDays` 3, `originDay` 1, `stageRule` floor((day-originDay)/intervalDays) clamped, `extendStages` true, `mutateLivingStats` false, `playerCountScaling` false |
| 15-111 | five stages: `regularPerPortal`/`retaliationPerPortal` 6/6, 12/10, 24/16, 40/24, 50/32; `qualityRef` Q0-Q4; seven `variantWeights` that sum to 100 (stage 0: 75, 20, 0, 0, 0, 5, 0) |
| 112-120 | `variantOrder` shambler, runner, brute, armored, spitter, archer, bloater |
| 121-129 | `regular`: **`source` each-surviving-portal l.122**, once per eligible night, start nightfall, `releaseSeconds` 90 l.125 |
| 130-144 | `retreat`: same side first, then any side; leaves with belongings; self-defense; no teleport; stops after the last portal |
| 145-173 | `queues`: **`activeLivingCap` 300 l.146**, `includes` l.147-151, `corpseCap` false, **`full` l.153**, `priority` defense, retaliation, regular l.154-158, `concurrentPerPortal` 1 l.159, regular expires at dawn, destroyed source cancels, `saved` list with **`warnings` l.167** |

**DT-15 `portals-assaults.json`** (l.1-96 is the data)

| Lines | Content |
| --- | --- |
| 7-29 | profiles nearest/middle/farthest: health 2500/5000/8000, defenders 6/10/14, `minimumStage` 0/1/2, **`activeDefenderCap` 40/60/80 l.13, l.20, l.27** |
| 30-38 | defense: higher of day stage and portal minimum, real damage only, `proximityTriggers` false, **`warningSeconds` 2 l.34**, `releaseSeconds` 10, `cooldownSeconds` 30 |
| 39-52 | retaliation: **`sources` every-surviving-portal l.41, `warningTo` all-players l.42, `warningSeconds` 10 l.43**, `releaseSeconds` 60, never merged, destroyed source cancels |
| 53-57 | regular: `releaseSeconds` 90, start at the eligible nightfall, **`source` every-surviving-portal l.56** |
| 58-62 | blocking: survivors blocked at all jump heights, zombies pass, destroyed = permanent open route |
| 63-96 | rally: price 25, payer = acting player's carried items, squad 8, 4 melee + 4 archers, one per side, recall 0, 5 u inside the wall, interaction 3 u, threat 15 u, archers 16 u, rebalance 20 s, **`unavailable` l.84-88 has only three reasons** |

**DT-12 `zombies.json`** (173 lines): common rules l.4-43; archetypes l.44-143 (health / speed / unarmed damage / interval s / weapon factor): shambler 65/1.5/8/1.2/1; runner 45/2.7/6/.65/.9; brute 240/1/22/1.6/1.35; armored 120/1.3/10/1.2/1; spitter 80/1.2/6/1.4/.85 + `spitter.spit`; archer 65/1.4/6/1.1/1; bloater 180/1/12/1.5/1. Targeting l.144-160 (threat 12 u). Bloater l.161-172 (3 u, 20 s, cosmetic only).

**DT-13 `zombie-loot.json`** (338 lines): generation before spawn, never on death, mandatory items first, optional failure is skipped, `guaranteedFailure` = reject with file, field, value and reason; money and trousers always. Qualities Q0-Q4 l.45-161 (money 1-3 … 5-12; body armor 5…55 %; minimum condition 60…90 %). Guarantees l.162-189: archer bow + 24-48 arrows (hand stack up to 30, rest in the trousers), armored usable body armor, incidental bow 15-30 arrows. Optional rolls l.190-317 (arrows 35 %, food 25 %, pouch 10 %, spare weapon 10 %, …), backpack l.318, second weapon l.325, bow loadout l.332.

**DT-07 `army`** (`jobs.json` l.281-313): rebalance 20 s, rally 5 u inside the wall, price 25, squad 8, 4+4, one assault per side, recall 0, threat 15 u, archer 16 u, `unavailable` = not-enough-ready, assault-already-on-side, no-surviving-portal. The gate `ARMY_REFERENCE` forces the DT-15 rally numbers to equal these, so the game can take rally numbers from the already loaded DT-07.

### 1.3 Values that the locked decisions change

| Value today | Where | Decision | Proposed value |
| --- | --- | --- | --- |
| Regular wave from every surviving portal | DT-15 l.56, DT-14 l.122, DT-02 l.12 (field name) | D-01 | nearest surviving portal of each side; rename the DT-02 field, for example `regularWavesPerSelectedPortalPerNight` |
| Retaliation from every surviving portal | DT-15 l.41 | D-01 | same source rule |
| 300 living zombies | DT-01 l.7, DT-14 l.146, l.147-151, l.153 | D-02 | remove. 300 stays only as the REL-04 stress number in SPEC l.37 and l.928 |
| 40/60/80 living defenders | DT-15 l.13, l.20, l.27 | D-02 | remove |
| `defense.warningSeconds` 2 | DT-15 l.34 | D-03 | value stays 2. 08-SPEC l.35 says the old name "represents their delay". I recommend the name `delaySeconds`, because no defender warning exists |
| `retaliation.warningSeconds` 10, `warningTo` all-players | DT-15 l.42-43 | D-08 | remove both |
| `queues.saved` contains "warnings" | DT-14 l.167 | D-08 | "ready-times" |
| Map key `Tab` | DT-25 l.134-138 (value l.136) and its documentation l.321, 1163, 2705, 2750, 2773, 2776; **also DT-03** `C/config/survivors.json` `controls.map`, `C/schema/fields-foundation.json:7300`, and the binding lists in `data-campaign.cjs:139` and `data-foundation.cjs:132` (no C# reads `controls`) | D-10 | `M` |
| `ui.feedbackWhilePanelOpen` contains `retaliation`; `effects`/`audio.priority` "warnings" | DT-17 | D-08, D-09 | remove `retaliation` from the feedback list |
| Rally reasons: three | DT-15 l.84-88, DT-07 l.300-304 | D-11, AC-38 | add insufficient carried money, squad returning, out of reach |
| HUD "Night in m:ss" | `T/asset-pipeline/cases/text-data.cjs:100` (`camp.clock.day`, `camp.clock.night`) | D-10, AC-52 | day, phase and stage without a time |
| Six portals, stages, weights, quality, loot, archetypes, health, 6/10/14, 90/10/60 s, 30 s cooldown | DT-12..DT-15 | unchanged | no change |

### 1.4 Every place that pins the retired values

Found by search for the field names, checked twice:

- Config: `C/config/portals-assaults.json`, `run.json`, `time.json`, `zombie-progression.json`.
- Schema: `C/schema/fields-foundation.json` (run, time), `C/schema/fields-zombies.json` (progression).
- Gate code: `T/asset-pipeline/cases/data-campaign.cjs`, `T/asset-pipeline/cases/data-foundation.cjs`.
- Generated page: `docs/content/fields.md` l.415, 633, 3523, 3685, 3691, 3697, 3702, 3710.
- No C# test, no game code and no other docs page names these fields.

Gate details:

- `data-campaign.cjs`: `ZOMBIES` baseline l.13-29; `relationships` l.62-70 with **`SHARED_CAP`** (DT-14 cap must equal DT-01 cap); literal `fields:577` in the `zombies` case l.87-109; `REMAINING` baseline l.116-141 (DT-15, DT-16, DT-17, DT-25 as minified single lines); `remainingRelationships` l.152-163 with **`DEFENDER_RELATIONSHIP`** (uses the caps) and `ARMY_REFERENCE`; `remainingSource` l.164 compares **SPEC 9.5 table rows including the cap column**; literal `fields:1278`; `SEMANTIC_UNIT_GROUPS` l.184-207 lists every one of 1,855 field IDs with its unit; `PRODUCER_PINS` l.143 pins four asset files by SHA.
- `data-foundation.cjs:83-134`: `run.activeZombieCap` comes from the SPEC text by the pattern `proposed active-zombie cap is (\d+)` (SPEC l.679); `time.regularWavesPerLivingPortalPerNight` comes from the first word of the SPEC §3.2 row "Regular waves" (SPEC l.167).
- `T/asset-pipeline/cases/ui-camp.cjs:214-220` pins the notification IDs of `C/ui/map-spectator-warnings.json`, among them `retaliation` and `portal`. These are inspection samples (1.6).

### 1.5 Audio, effects and text that already exist

- `C/audio/events.json`, all with samples: `zombie.move-attack-hit-death` (AU-09, 7 variants), `spit.release-impact` (AU-08), `portal.active-spawn` (AU-21, Ambience bus), `portal.destroy` (AU-22), `outcome` (AU-23, victory and defeat), `bloater.splash` (AU-29), `warning.day-night-retaliation-assault` (AU-20, routes day, night, retaliation, assault, recall). The game plays only AU-20 day and night (`G/game/foundation/camp/audio/FoundationCampAudio.cs:34-35`).
- The AU-20 `.retaliation` route is used by asset cases (`T/asset-pipeline/cases/audio.cjs:190,710,796`). Keep the route, and never play it in the game (D-08).
- `C/packs/effects-portals.json`: `portal.warning`, `portal.spawn` 1.5 s, `portal.hit` .2 s, `portal.destroy` 7.57 s, `spit.projectile`, `spit.splash`, `bloater.burst` .6 s, `bloater.stain` 20 s, `warning.nightfall`, `warning.retaliation`, `warning.portal-loss`, `outcome.victory`, `outcome.defeat`. The game must not use `portal.warning` for defenders (D-03), `warning.retaliation` (D-08) or `warning.portal-loss` (D-09).
- `C/text/en.json` (522 rows) has `outcome.{victory,defeat,continue,main-menu,load,new}`, `warning.{night,damage,muted,money,full,target,equipment,disconnect}`, `binding.map`, `count.{days,items,players,results,seconds}`. Campaign copy (stage, rally, returning count, reasons, map legend, defeat causes, earlier victory) does not exist yet.

### 1.6 Authoring samples that the game does not read

- `C/ui/map-spectator-warnings.json`: 35 samples, 11 notifications. The `retaliation` sample l.90-91 says "every surviving known portal releases an additional wave after 10 seconds". Pinned by `ui-camp.cjs:214-220`, `C/packs/ui-map-warnings.json` SHA bindings and `C/text/en.json:6444`.
- `C/ui/camp-panels.json` rally samples 24-30, `C/ui/session-save-outcomes.json` outcome samples, `C/fixtures/world-states.json`, `C/fixtures/crowds.json`.
- Recommendation: leave them unchanged. 08-SPEC l.35 calls them "historical authoring inputs". Say so in the amendment section. A change would touch three packs and their SHA chain for no game effect.

### 1.7 Loader facts for the plan that adds the four tables

- All config documents are already in the runtime index (`G/core/content/CompletedIndexReader.cs:191-212,321-343`). Adding a path to `DocumentPaths` needs no index entry.
- It does need: `EmbeddedResource` in `G/core/KingdomZombies.Core.csproj:16`, the exact list in `V/CampDefinitionsTests.cs:38-47`, and it is then read natively through `G/game/foundation/RootResources.cs:17` and `FoundationSession.RequiredRunResources` (`G/core/session/FoundationSession.cs:37-38`). `V/BuildFixture.cs:38` copies every path.
- Limits: 65,536 bytes per document, `MaxDepth` 16, unique properties, ID and version header, strings up to 128 characters. Unknown fields are ignored without an error.
- DT-15 over the limit, three ways: (a) **recommended**: move its `fieldDocumentation` into `C/schema/fields-zombies.json` (643 KB, room up to the 1 MiB tool limit); touches `data-campaign.cjs:167`, which expects the documentation inside the file, and the readers `text-data.cjs:14,16` and `G/game/inspection/data/DataTextSource.cs:65`, which already support both places; (b) a new schema file, which needs a new pack output (`CompletedIndexReader.cs:209-213,339-343`, `VALID_OUTPUTS` 180 → 181); (c) raise the limit to 128 KiB, pinned by `V/CampDefinitionsTests.cs:403,429` and used by `V/CampGuardTests.cs:72,1159`.
- `CampDefinitionsTests.RejectChange` l.408-416 is a ready helper for rejection tests.
- `C/config/presentation.json` (1,045,030 bytes) and `C/schema/fields-world.json` (996,676 bytes) are close to the 1,048,576 byte limit of the data tool. Do not add fields to DT-17.

## 2. Specification text to amend

### 2.1 How earlier tasks recorded amendments

- SPEC section 17 (l.1043-1084). Rule l.1045: "An amendment replaces the sentences it names; those sentences stay in place because the configuration documents quote their sections."
- One `### 17.x <title> (<date>, <task>)` section per change; first line "Requested by the creator."; bullets with a bold lead that quote the replaced words; a last bullet "**Unchanged.**". Existing: 17.1 l.1047, 17.2 l.1056, 17.3 l.1065, 17.4 l.1076.
- **Sentences stay, tables are edited in place.** Precedent 17.4: the tables in 2.1 (stash) and 5.3 (money stack) were changed to the current values in `4ddfe37e`, and 17.4 says so.
- `ASSETS` uses a note under the table: l.203 "**Amended 2026-12-21 (quick 261221-xc4, [specification 17.4](…)):** …".
- ROADMAP and REQUIREMENTS use dated lines: ROADMAP "**Amended <date> …**" bullets, REQUIREMENTS footer lines `*Updated <date>: …*` (l.537-540).
- **Number.** PR #36 plans to write 17.5 (its PLAN item 8 and its decision U-08). Rule for the plan: take the next free number when the content plan runs, after merging `origin/dev`. If PR #36 merged first, Phase 8 is 17.6. Refer to the section by its title in code comments and tests, not by its number.

### 2.2 `specs/0.1/initial-spec.md` (1,084 lines, 104,908 bytes, sha256 `53402ca8…1ecf0ccf`)

"Table" = edit in place. "Sentence" = keep and name it in the new amendment section.

| Line | Section | Current words (short) | Conflict | Kind | New rule to write |
| --- | --- | --- | --- | --- | --- |
| 127 | 2.3 | victory overlay offers Continue and Main menu | D-12 | sentence | card over the live world and any open panel; it takes only its own clicks; in LAN only the host's Continue closes it, for everyone |
| 129 | 2.3 | defeat offers load, new run, menu | D-12 | sentence | also shows the day, every cause and an earlier victory. Loading arrives with Phase 9 |
| 167 | 3.2 | Regular waves: "One per surviving portal per eligible night" | D-01 | **table**, parsed by `data-foundation.cjs:103` | "One per selected portal per eligible night: the surviving portal nearest to the main building on each side" (the first word must stay "One" for the parser, or the parser changes) |
| 189-191 | 3.4 | minimap reveals explored areas | D-10 | sentence | fixed full-world minimap; `M` toggles the expanded map; Escape closes it. The 24 u reveal and the secrecy rule stay |
| 496 | 7.4 | squad = "8 combat-ready warriors" | D-05 | **table** | 8 warriors who can fight; ready and armed first, 4 + 4 mix, then others, fists-only included |
| 503 | 7.4 | shortage, existing assault or no portal makes it unavailable | D-11 | sentence | add missing carried money, returning squad; the reason shows on approach |
| 505 | 7.4 | squad returns after the target | D-06 | sentence | the side's slot stays occupied until the remaining members are back |
| 507 | 7.4 | recall at the rally point | D-06, D-11 | sentence | one press, free, disabled "Returning" label with the count |
| 647 | 9.4 | "Each surviving portal receives one regular wave" | D-01 | sentence | as l.167 |
| 649-659 | 9.4 | dawn retreat rules | D-07 | sentence | add dusk: a zombie that has not left attacks again in place; an arrival in the same moment as dusk leaves first; the final destruction beats an exit |
| 663-667 | 9.5 | column "Maximum active defenders from this portal" 40/60/80 | D-02 | **table**, parsed by `data-campaign.cjs:164` and quoted with a SHA by DT-15 | remove the column |
| 671 | 9.5 | "a two-second warning" | D-03 | sentence | a silent two-second delay; defenders come from the damaged portal |
| 673 | 9.5 | "warning to all players", "every surviving portal", "ten-second warning" | D-01, D-08, D-09 | sentence | ready at once from the nearest surviving portal of each side; no warning, sound or notice |
| 679 | 9.6 | "proposed active-zombie cap is 300" | D-02 | sentence, **parsed by `data-foundation.cjs:89`** | no living-zombie limit |
| 681 | 9.6 | wait while the cap is full; one release at a time; priority | D-02, D-04 | sentence | only the cap part is replaced; one release per portal and the priority stay; a running release finishes first |
| 683 | 9.6 | "Spawning, queues, warnings …" survive saving | D-08 | sentence | "warnings" becomes ready times |
| 793, 794 | 12.2 | progression file "caps"; portals file "warnings" | D-02, D-08 | **table** | remove both words |
| 814 | 12.3 | population limits | D-02 | sentence | applies to the camp population, not to zombies |
| 828 | 13.1 | HUD "day/time, warnings" | D-10 | **table** | day, daylight or night, stage |
| 836 | 13.1 | rally point | D-11 | **table** | one nearby action with counts, mix, next known portal and price |
| 839, 841 | 13.1 | minimap; victory / defeat | D-10, D-12 | **table** | short wording as above |
| 862 | 13.2 | "Expand/minimize map view \| Tab" | D-10 | **table**, quoted with a SHA by DT-17 and DT-25 | `M` |
| 878 | 13.3 | retaliation has visible feedback; portals show "defense/retaliation warning" | D-03, D-08 | sentence | no such feedback. The sentence "Escape closes the current panel before opening the in-run menu" stays |
| 892 | 13.4 | required sounds include retaliation | D-08 | sentence | no retaliation sound |
| 896 | 13.4 | muted audio must not hide the start of retaliation | D-08 | sentence | retaliation has no signal at all |
| 941 | 14.3 A-02 | night 2: "one wave per surviving portal" | D-01 | **table**, parsed (2.6) | one wave at the nearest surviving portal of each side |
| 973 | 14.3 A-34 | "every surviving portal schedules extra retaliation after warning" | D-01, D-08 | **table** | the nearest surviving portal of each side, at once |
| 974 | 14.3 A-35 | "fill active-enemy cap" | D-02 | **table** | release above the former limits |
| 947, 976, 980, 985 | A-08, A-37, A-41, A-46 | small wording only | D-12, D-06, D-08 | **table** | A-41 "warnings"; A-46 "critical warnings remain visible" still holds for the remaining warnings |
| 1032 | 16 | list of proposed values contains caps and warnings | D-02, D-08 | sentence | name it |

Not a conflict: l.37 and l.928 ("300 active zombies") stay as the REL-04 stress number (D-02). l.169 (stage boundaries) stays.

Also worth recording in the amendment: the HUD countdown removal (12.2 item 1), if the orchestrator decides it that way.

### 2.3 `specs/0.1/assets-and-resources.md` (590 lines, no hash pin found)

Add one amendment note (pattern l.203) and correct the rows in place where a row is a plain requirement list:

| Line | Row | Words to replace |
| --- | --- | --- |
| 318 | BL-15 rally | "launching/assault active/recalling/returning/no target or insufficient squad feedback" → contextual action states |
| 319 | BL-16 portal | "provoked warning"; "source/side identifiable in warnings" |
| 349 | FX-05 | "provocation cue, retaliation cue" |
| 356 | FX-12 | "Nightfall, retaliation, portal loss, victory/defeat" → nightfall, victory/defeat, connection loss |
| 384 | UI-12 | "day/time/phase, warnings" → day, phase, stage |
| 391 | UI-19 | rally panel → contextual rally prompt |
| 392 | UI-20 | "scale/expand control" → fixed minimap, `M` |
| 396 | UI-24 | who may continue; causes |
| 398 | UI-26 | "Damage/nightfall/retaliation, portal destroyed" |
| 434 | AU-20 | "give retaliation a distinguishable warning" |
| 460, 474 | DT-01 "caps", DT-15 "warnings" | |
| 543, 553, 554 | acceptance groups A-01–A-03, A-33–A-36, A-37 | "wave warning cues", "retaliation warning/spawn, queue/cap data", "panel" |

Rows that already fit: l.94 K03 sky (moon texture exists), l.102 K11, l.116 K25 minimap symbols, l.330 EN-04, l.336 EN-10, l.492 and l.574 (300-zombie crowd).

### 2.4 `.planning/REQUIREMENTS.md` (540 lines)

- WORLD-03 l.147 is fine in its wording. 08-SPEC l.35 lists it for reconciliation because of the grace and wave rule; no text change is needed `[ASSUMED]`.
- **ZOMB-04 l.196** "Every surviving portal releases its scheduled eligible nightly wave" → D-01. **ZOMB-05 l.197** "warned defenders … cap rules" → D-02, D-03. **ZOMB-06 l.198** "at every surviving source" → D-01, D-08. **ZOMB-07 l.199** "living caps" → D-02. ARMY-02 l.207 "valid ready squad" → D-05.
- Traceability rows l.440, 443, 449-454, 480-490 stay `Pending` until the phase ends. Add one footer line `*Amended 2026-12-…: …*`.

### 2.5 `.planning/ROADMAP.md`

- Phase 8 heading l.577, handoff sentence l.579, goal l.581, requirements l.584.
- **Criterion 3 l.589** contradicts D-01, D-02, D-03 and D-08 ("Every surviving portal supplies …", "warnings/cooldowns/stage/caps", "priority/caps"). Rewrite it.
- **Delivery boundary l.596** names "warnings" twice and "warnings, accepted assault orders" in the snapshot proofs. Rewrite it.
- `**Plans:** TBD` l.593.

### 2.6 Formats that must not break

- `T/game-tests/catalog.cjs:91-93` reads every `| A-dd | x | y |` row (exactly three cells) from SPEC, and `| A-dd | reqs |` and `| REQ-dd | Phase N | status |` from REQUIREMENTS. A broken row stops the whole runner with `CATALOG_SOURCE_A01_A47`. The changed A-rows also change the text of the planned release rows, which is wanted.
- The repository check validates local Markdown links in all docs.

## 3. Content change chain

### 3.1 What pins what

| Pin | Where | Effect |
| --- | --- | --- |
| Whole-file SHA-256 of SPEC | `C/schema/fields-foundation.json:4`, `C/schema/fields-items-combat.json:4` (`sourceSha256`), checked by `data-foundation.cjs:141` | **Any** edit of SPEC, also a new amendment section, needs both values updated and then the cascade |
| Section text + SHA | schema economy: 6.1 6.4 7.1 7.2 3.3 7.3 5.5 7.4 6.2 6.3; world: 3.1 6.3 7.4 3.4 3.3 8.1 8.2 8.3 11.2; zombies: 9.1 9.2 9.3 9.4 9.6; DT-15: 9.5 9.4 3.1 7.4; DT-16: 10.1 10.2 10.3 11.2 11.1 13.1 10.4 5.6; DT-17: 13.2 3.4 13.1 13.3 13.4 9.1; DT-25: 12.3 13.2 13.4 | A changed **table** in 9.5, 13.1, 13.2, 7.4 or 12.x needs the quoted text and SHA updated in `SOURCE_PINS` (`data-campaign.cjs:31`), in the case modules `data-camp.cjs:59-95` and in every document that quotes the section |
| Generated page | `docs/content/fields.md` is packed inside `C/packs/text-data.json` | regenerated by the text tool |
| Pack SHAs | `packs/text-data.json` → `packs/compatibility.json` and `packs/delivery.json` → `pack-index.json` | carried by hand script and by `asset-bindings.cjs --write` |
| Producer pins | `data-campaign.cjs:143` (effects-portals, map, portal-assemblies, ui-kit) | only when these files change |
| Fixture pins | `C/fixtures/world-states.json` (12 file SHAs), `C/fixtures/crowds.json`, `T/asset-pipeline/required-cases.json` | only when packs or world files change |

§3.2 is not section-pinned. The in-place edits of 7.4, 9.5, 12.2, 13.1 and 13.2 are.

### 3.2 Order (from 07-03, 261221-lln PLAN l.482-495 and `4ddfe37e`)

1. Edit SPEC, the config tables, `data-campaign.cjs`, `data-foundation.cjs`, and the copy generator (`text-data.cjs`), all in one plan.
2. Save the old SHA-256 and size of SPEC, both schema files, `packs/text-data.json`, `packs/delivery.json`, `packs/compatibility.json` in a scratch JSON under `.local/temp/<name>/`.
3. Regenerate `C/schema/fields-zombies.json` and the DT-15, DT-25 (and DT-17) documentation. There is no command for this. The helpers are exported from `data-campaign.cjs` (`makeSchema`, `fieldsFor`, `remainingExpected`, `remainingSchema`), so a short scratch script can write them with `JSON.stringify(value, null, 2) + '\n'`.
4. `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author` writes `en.json`, `expanded.json`, `docs/content/fields.md` and `packs/text-data.json`. If only documentation changed: `--author-documentation`.
5. Set both `sourceSha256` values. Run a scratch script that replaces every old SHA (and the byte size in the same object) in `C/` and `docs/content/`, except `pack-index.json`, again and again until a pass changes nothing. Repeat step 4 if `fields.md` or `text-data.json` changed.
6. Commit. `asset-bindings.cjs` refuses to write with uncommitted changes outside its own files and `.planning/`, `.claude/`, `.codex/`, `.agents/` (`T/verification/asset-bindings.cjs:107`).
7. `node src/godot-game/tools/verification/asset-bindings.cjs --write`, then commit the bindings alone.
8. Gates: `asset-bindings.cjs --check` (4 s, "PASS asset-bindings valid=180"), then
   `node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.data.foundation,asset-pipeline.data.items-combat,asset-pipeline.data.zombies,asset-pipeline.data.remaining,asset-pipeline.data.economy,asset-pipeline.data.world,asset-pipeline.text.catalog,asset-pipeline.text.compatibility,asset-pipeline.text.support-catalog,asset-pipeline.text.support-native,asset-pipeline.layouts.camp,asset-pipeline.layouts.map-warnings,asset-pipeline.content.census`
9. Delete the scratch files.

### 3.3 Literals that change when fields are added or removed

`4708` (`text-data.cjs:152`), `577` (zombies case), `1278` (remaining case), and one unit entry per field in `SEMANTIC_UNIT_GROUPS` (`data-campaign.cjs:184-207`, else `SEMANTIC_FIELD_ID`). If the proposed changes of 1.3 are used as written, DT-01 loses 1 field, DT-14 loses 6 or more (cap, `full`, `includes` and its rows, each array element counts), DT-15 loses 5 and gains the new rally reasons. Take the real numbers from the tool, not from this note.

### 3.4 Time and conflicts

- Plan 07-03 needed 22 minutes for one full chain. The binding step alone took about 0.3 h with its checks (07-30).
- Files that conflict when two plans touch content: `C/pack-index.json` (7,793 lines), `C/packs/delivery.json`, `text-data.json` (one 232 KB file with a packed page), `compatibility.json`, `C/text/en.json`, `expanded.json`, `docs/content/fields.md` (2.6 MB), `T/asset-pipeline/required-cases.json`, `data-campaign.cjs` (long single lines), `text-data.cjs`.
- Rule: **one content owner at a time**, bindings written once at the end of each content plan and once in the late binding plan. PR #36 is a second content owner (12.1).
- Text rows: IDs that start with `count.` or `camp.` and contain `{count}` get plural forms (`text-data.cjs:116-124`). A new prefix such as `campaign.` needs that rule extended. A string property named name, label, title, text, reason, warning, message or description in `config/`, `ui/`, `audio/events.json` or `world/map.json` becomes a `source.<hash>` text row by itself.
- `G/game/foundation/camp/FoundationCampCopy.cs` has the list of required IDs and typed arguments; a missing string is added to the generator, never hard-coded in C#.

## 4. Catalog and runner

### 4.1 Row schema (`T/game-tests/catalog.json`, `row()` in `catalog.cjs:102-104`, checks in `validateCatalog` l.453-530)

| Field | Rule |
| --- | --- |
| `id` | unique, dotted lower-case; no phase number |
| `adapter` | `scenario` for driver groups. Others: `basic`, `verification`, `gameplay-checks`, `lan-checks`, `asset-pipeline`, `procedure` |
| `group`, `runGroup` | must be listed in the top arrays `groups` and `runGroups`, else `CATALOG_DANGLING_GROUP`. One driver process per `runGroup` |
| `order` | positive, unique in the run group, else `CATALOG_RUN_ORDER` |
| `owner` | phase number 8. The only place in tooling where it may appear |
| `tier` | 2 headless, 3 window; a `scenario` row needs tier 2 or 3. Tier 3 needs `needsGameWindow: true` and `freshProcessReason` |
| `importance` | Critical, High, Medium, Low. A **required** row may be Critical only if its ID is in `criticalSmoke` (`catalog.cjs:53-56`) or it has `smoke: true`, else `CATALOG_STATUS`. Phase 7 uses High |
| `title`, `rationale`, `setup`, `reset`, `procedure` | text; `procedure` must be an existing file (`CATALOG_PROCEDURE`) |
| `requirements` | known REQ IDs. `sourceIds`: known A-xx IDs |
| `tags`, `actions`, `roles`, `evidence`, `expected` | non-empty |
| `driver` | `src/godot-game/tests/scenarios/<file>.cjs`, must exist (`scenario-group.cjs:8`, `CATALOG_SCENARIO_DRIVER`) |
| `phaseEnd: true` | headless rows of the phase; rendered rows have none (07 decision, open question 5) |
| `status` | `required` (default) or `planned`; planned rows are never selected |
| `variantOf` | on `.four-player` rows, with `owner` 11 and `status` planned |

A driver module exports `open(context)`, `reset(state)`, `close(state)`, `cases` (keys equal the row IDs, in order) and `budgetMs(ids)`. Without a budget the group gets 20 minutes. The runner adds 5 minutes and caps the budget at 60 minutes (`scenario-group.cjs:12-25`). At the limit the whole group is reported as blocked.

### 4.2 Selection

- Modes: `--list`, `--pr`, `--full`, `--phase-end --phase N`, `--case`, `--group`, `--tier`, `--failed`, with `--review`, `--base`.
- Phase end (`catalog.cjs:641-643`): a non-verification row is selected if `phaseEnd` is true, or `acceptancePhase` is N, or `owner` is N, or importance is Critical, or its inputs changed, or an impact tag matches. A verification row is selected only when its inputs changed or a test source outside every group changed.
- Impact: `impact` maps a tag to path prefixes, `impactsByTag` spreads it (pure → foundation → solo-rendered, lan, headless; lan → lan-proof, lan-rendered; inspection → asset-rendered; build → pure, inspection). A changed path that is neither mapped nor neutral stops the runner with `SELECTION_UNKNOWN_IMPACT` (`catalog.cjs:553-571`).
- **The tag `asset-data` has no impact entry.** A change of `C/config/*` or `C/schema/*` does not select `asset-pipeline.data.*` at phase end. Name those cases by hand, or add an impact entry (open question 6).
- A changed C# helper under `V/` that has no trait selects **all six** `verification.*` groups (`unmappedVerificationSources`, `catalog.cjs:597-603`); `verification.rules` alone took 81 minutes in Phase 7. New helper classes should live inside trait-carrying test files, or be classified.
- Window rows need a clean tree and a matching clean review file (`check.cjs:66-73`). A source change during a run, also in `.planning`, turns passes into failures (`check.cjs:133-141`).

Selection simulated at `d48b9028` (a scratch script that calls the selection functions of `T/game-tests/catalog.cjs`, not kept): 325 rows, 174 required (27 / 83 / 64 per tier), 151 planned.

| Selection | Rows |
| --- | --- |
| `--phase-end --phase 8` without changes | 55 |
| With typical Phase 8 changes (core, foundation, config, text, packs, drivers) | **121**, plus the new rows |

The 121: tier 1: basic 3, gameplay core 3, gameplay runner 3, lan G0 13. Tier 2: basic.headless 1, `layouts.camp`, `layouts.map-warnings`, `text.catalog`, `text.compatibility`, `text.support-catalog`, `text.support-native`, camp.headless 12, camp.headless.lan 3, six headless LAN network groups, survivors.headless 6, survivors.packaged 1. Tier 3: hub navigation 1, camp.inspection 6, camp.lan 3, camp.solo 8, gameplay rendered 9, lan G2 4, G3 5, G4 1, survivors.inspection 18, survivors.lan 3, survivors.solo 6.

### 4.3 Measured time per run group (seconds, Phase 7 run 13 unless noted)

| Group | s | Group | s |
| --- | ---: | --- | ---: |
| basic (4 checks) | 118 | lan-checks headless | 523 |
| survivors.headless | 33 | lan-checks rendered | 100 |
| camp.headless (12) | 353 | gameplay-checks headless | 1,131 |
| camp.headless.lan (3) | 89 | gameplay-checks rendered | 279 |
| survivors.packaged | 81 | survivors.inspection (18) | 1,665 (2,595 in quick 261221-lln, budget 2,660) |
| survivors.solo / survivors.lan | 30 / 29 | camp.inspection (6) | 392 |
| camp.solo (8) / camp.lan (3) | 180 / 52 | hub navigation | 141 |
| asset-pipeline headless | 7,319 for 71 cases then, 54 now | verification rules | 4,865 for 451 cases, 365 now |
| verification engine / runner / pins / docs / state | 1,056 / 77 / 113 / 69 / 136 | total of that run | 19,955 |

One case (ms): camp.headless clock 2,964, sales 5,749, roles 2,621, gathering 2,527, hunting 10,179, safety 5,728, hauling 25,122, walls 26,752, repairs 60,612, main-tiers 37,778, guards 14,370, clearing 140,453. LAN races 27,206, orders 41,288, spectator 7,968. camp.solo window 7,667, people 15,221, sales 2,980, sites 72,771, repairs 16,017, main 6,939, night 31,352, danger 9,676. camp.lan purchase 8,383, sales 6,336, sites 19,246.
Driver budgets in use: headless session 60,000 + reset 10,000 + 60,000-200,000 per case; headless LAN session 120,000 + reset 20,000; solo window session 120,000 + reset 20,000 + 180,000-420,000; LAN window session 180,000 + reset 30,000 + 360,000. Rule used: at least 1.4 × the slowest measured pass.

### 4.4 Existing cases that Phase 8 is certain to touch

| Case or test | Why |
| --- | --- |
| `basic.headless` | pins the exact help text "Move: A / D or Left / Right arrows. Esc: Main menu." (`T/game-tests/headless.cjs:29`, source `G/game/foundation/hud/FoundationHud.cs:56-57`), the world hints and spawn −8000. A map hint changes it |
| `camp.headless.clock` | asserts `campClock` {Night, RemainingMilliseconds, Warning} and that AU-20 plays only for Dawn and Nightfall (`S/camp-headless.cjs:445,485-490,501-513`). D-10 removes the time; the AU-20 rule is a good guard for D-03 and D-08 and must stay |
| `camp.solo.window` | waits for `campClock.Warning` in the last 30 s of daylight (`S/camp-solo.cjs:666-668`) |
| `V/CampClockTests.cs:40,52-53`, `V/CampCopyTests.cs:91,162,191`, `S/camp-drivers.test.cjs:772-773` | pin the countdown text |
| `camp.headless.guards`, `.danger`, `.safety`, `.repairs`, `camp.solo.danger`, `.repairs`, `camp.headless.lan.spectator` | use the hostile stand-ins `fixture.camp.melee` and `fixture.camp.ranged`. They act only on a DEBUG trigger. Zombie behavior must not move them |
| `camp.headless.clearing` | uses the `camp-portal` fixture, whose first left portal is destroyed in the constructor. That must not create a retaliation event |
| `camp.solo.night` | takes the position of `right.portal.1` (x = 100 u) from the **public** row of the first frame (`S/camp-solo.cjs:2052-2053`). If the host publishes only explored portals (AC-26, AC-51; conflict 3 in [08-RESEARCH-CLIENT.md](08-RESEARCH-CLIENT.md)), that row is missing at the start and the case stops with `CAMP_PRECONDITION right.portal.1`. Take the position from `config.map.portals`, as `S/camp-headless.cjs:978,1833` does. `camp.headless.clearing` l.1923-1925 stays valid: the player stands at `left.portal.2` by then |
| `V/CampFixtureTests.cs:37-38,171-182,253`, `V/CampSeamTests.cs:263-276,377,896` | count six portals in the public rows; same cause |
| `V/CampRolesTests.cs` (lines listed in section 5.2 of [08-RESEARCH-CORE.md](08-RESEARCH-CORE.md)) | pin the old warrior post that R14 replaces on purpose. Record it as a specified change |
| `lan-checks` `network.tracer`, `network.idle-poll` | fail when the first frame takes more than 250 ms. A larger start world costs start time |
| `gameplay-checks.core.permissions`, `runner.integrity`, `rendered.resources` | native method inventory and declared resource list. Every new asset file must be declared |
| `asset-pipeline.data.*`, `text.*`, `layouts.*` | section 3 |
| `verification.docs`, `verification.state` | new docs links; randomness only through `ReplayRandom` (`G/core/ReplayRandom.cs`, contract `dotnet-10.0.15/next-int64-v1`, at most 1,000,000 draws) |

No existing headless scenario reaches the second nightfall (1,500 s): `clock` ends at 905 s and `clearing` soon after dawn 2. Regular waves therefore do not enter them.

### 4.5 What each new group needs today

| Step | Headless solo | Headless LAN | Solo window | LAN window |
| --- | --- | --- | --- | --- |
| Driver | `S/campaign-headless.cjs` | `S/campaign-headless-lan.cjs` | `S/campaign-solo.cjs` | `S/campaign-lan.cjs` |
| Group / run group | `campaign.headless` / same | `campaign.headless` / `campaign.headless.lan` | `campaign.solo` / same | `campaign.lan` / same |
| Tier, tags | 2, `campaign, headless` | 2, `campaign, headless` + `freshProcessReason` | 3, `campaign, rendered, solo-rendered, inspection` | 3, the same + `lan` |
| Roles | `solo` | `host, guest-1, guest-2, guest-3` | `solo` | `host, guest-1` |
| `phaseEnd` | true | true | none | none |
| Extra rows | | | | three planned `campaign.lan.<case>.four-player` rows, owner 11, run group `campaign.lan.four-player`, `variantOf` |

Shared work:

1. `groups` and `runGroups` arrays, `impact.campaign` (same prefixes as `impact.camp` plus `C/world/`, and `P8/08-SCENARIOS.md` instead of the Phase 7 page) in `catalog.json`.
2. `P8/08-SCENARIOS.md` as the procedure page. Copy the structure of `P7/07-SCENARIOS.md`.
3. Tests in `T/game-tests/catalog.test.cjs`: new `CampaignCatalog_*` tests modeled on `CampCatalog_*` (l.508-740): rows match the driver's `cases`, requirements covered, impact, release rows stay planned, groups, rendered contract, host + one guest, selection. Campaign rows must not carry the tag `camp` (l.546-580 compares the exact set of `camp` rows). `RenderedLan_DevelopmentPc…` l.85-123 lists the exact four-player rows of `lan-checks` and `survivors.lan` only, so new rows do not break it.
4. Driver self-tests `S/campaign-drivers.test.cjs`. `basic.repository` does not run driver self-tests (`T/game-tests/basic.cjs:16-20`), so each plan runs them by hand: `node --test src/godot-game/tests/scenarios/campaign-drivers.test.cjs`.
5. Release rows A-01, 02, 07, 08, 09, 14, 16, 17, 26, 31, 32, 33, 36, 37 (owner 8) stay `planned`; new rows name them in `sourceIds` (Phase 7 decision D-20). A-03, A-34 and A-35 belong to owner 9.

## 5. Phase 4 handoff

- Register: `T/asset-pipeline/handoff.json` key `"8"`, 11 IDs: `UIH.WORLD-ITEM-PREVIEW.{empty, loading, error, overflow, long-text}` and `UIH.UI-FIXTURE-PREVIEW.{empty, loading, error, partial, overflow, long-text}`. The two `.populated` rows belong to key 4.
- Catalog IDs `asset-pipeline.<id>`: owner 8, tier 3, group `asset-pipeline.G1-hub`, **`planned`**, no inputs, never run. None is failing or blocked; they have no driver.
- Procedures: `.planning/phases/04-asset-production/04-SCENARIOS.md` l.1808-1891 (orders 1047-1052) and l.2424-2522 (orders 1091-1097). Evidence: input acknowledgement, observation after draw, a decoded 1280×720 picture.
- Expected states: `C/fixtures/world-states.json` `backstops` (empty = filter with an absent ID; loading = pending resource read; error = one item atlas removed beside a valid world; overflow = every component selected and both edges at 8x; long-text = an identifier longer than one row) and `C/ui/map-spectator-warnings.json` `backstops`.
- What they need: the inspection hub only, not the campaign. Recipes to copy: `S/survivors-inspection.cjs` l.416-465 (empty, loading, error, partial, overflow, long-text; the error recipe edits a fixture and restores it in `cleanup`) and l.496-509, `S/camp-inspection.cjs` (278 lines; 85-140 s budget per case), `T/asset-pipeline/rendered-contracts.cjs:193-212`.
- Activation: one entry `[8, Object.freeze({group: 'campaign.inspection', driver: 'src/godot-game/tests/scenarios/campaign-inspection.cjs', tags: ['asset-handoff', 'inspection', 'asset-rendered'], inputs: […]})]` in `handoffActivations` (`catalog.cjs:295-306`; copy the inputs of entry 7). `catalog.test.cjs:347-382` expects owner 8 rows `planned` in `G1-hub`; change the owner list to `['5', '9']` and add an owner 8 test like l.287-317.
- Time: 11 rows at 51-68 s each ≈ 11 minutes `[ASSUMED]` from `camp.inspection` (6 rows, 392 s).
- **Recommendation: make them required in this phase.** ROADMAP l.579 says to include them, and `04-HANDOFF.md` says "Each owner imports its exact IDs and original procedures". The work is independent of the campaign code and can be done early. Known limit: the hub previews still show the old world proportions.

## 6. Edge census

- Tool: `T/game-tests/edge-check.cjs`. It reads the first `## Edge Coverage` section of `08-SPEC.md` (rows `| E### | category | R## | resolved|deferred | …`), lists the Tier-1 tests of the **built** assembly (30 s limit) and matches method names with `^Phase08_(E[0-9]{3,})_[A-Za-z0-9_]+$`.
- Phase 8: **164 edges, E001-E164, all `resolved`**; E026, E057, E099 and E161 are marked `backstop` (held-out tests) but count the same.
- Errors: `EDGE_TEST_UNEXPECTED` (ID not in the spec), `EDGE_TEST_DUPLICATE` (one ID in two methods; a theory in one method is fine), `EDGE_TEST_MISSING`.
- Naming after the cleanup of 261221-lnw: classes, files and case IDs carry no phase number. Only the **method prefix** `Phase08_E###_` is allowed (documented exception). Model: `Phase07_E162_FractionsAroundTransitionsRestoreExactly` in `V/CampCoherenceTests.cs`.
- State today (run by me): `edge-check.cjs 06` → 132, `07` → 168, `08` → all missing.
- The tool is in no catalog row. Quick task 261208-1vt silently removed seven edge tests. Run it for 06, 07 and 08 at the end of implementation and before the pull request is ready.

| R | Edges | R | Edges | R | Edges |
| --- | --- | --- | --- | --- | --- |
| R01 | E001-E008 | R09 | E058-E064 | R17 | E115-E121 |
| R02 | E009-E015 | R10 | E065-E071 | R18 | E122-E128 |
| R03 | E016-E022 | R11 | E072-E079 | R19 | E129-E135 |
| R04 | E023-E029 | R12 | E080-E086 | R20 | E136-E143 |
| R05 | E030-E036 | R13 | E087-E093 | R21 | E144-E151 |
| R06 | E037-E043 | R14 | E094-E100 | R22 | E152-E158 |
| R07 | E044-E050 | R15 | E101-E107 | R23 | E159-E164 |
| R08 | E051-E057 | R16 | E108-E114 | | |

Each range has the categories boundary, adjacency, empty, ordering, precision, idempotency, concurrency in that order. Exceptions: E008, E079, E139, E147 and E161 are `encoding`; R19 starts with adjacency and ends with boundary and precision; R23 has no boundary and no precision edge.

## 7. Test drivers, fixtures and the proposed scenario set

### 7.1 What exists

| Driver | Use for Phase 8 |
| --- | --- |
| `S/camp-headless.cjs` (2,023 lines) | Main source of helpers, exported as `helpers` (l.2001 on): `nextStep` l.49, `stream` l.69, `sample` l.98, `step` l.113, `advance` l.122, `waitCamp` l.135, `ledger` l.181 (events once by ID), `cueEntries` l.198, `convergence` l.210, `content(root)` l.228 (add the four campaign tables), `enter` l.253, `join` l.263, `campAction` l.273, `withdraw` l.284, `walkTo` l.340, `clockEdges` l.418 |
| `S/camp-headless-lan.cjs` (478) | host + guest-1 (l.19), `judgeRace` l.35, `privateMembers` pattern l.31, `converge` l.66, `session` l.91 |
| `S/survivors-headless.cjs` (676) | `launch` l.80, `lanPrivacy` l.465 = **host + three guests**, the model for four peers; profile names l.65 |
| `S/camp-solo.cjs` (2,201) and `S/camp-lan.cjs` (567) | window helpers: `shot`, `actionRowUncovered`, `walkTo`, `stepTo`, `restStepTo`, `record`, `eventsSince`, `oneCuePerEvent`, `allPlays`, `structureAttack`, `aimedAttack`, `shootUntilFallen`, `followUntil`; LAN `rolesFor`, `campPrivacy`, `contested`, `converge` |
| `S/camp-inspection.cjs`, `S/survivors-inspection.cjs` | inspection hub rows (section 5) |
| `T/lan-checks/rendered.cjs` `lines()` | reads the growing `frames.ndjson` and keeps the newest 256 rows per file; 16 MiB per row |
| `T/lan-checks/network.cjs` | `input`, `key`, `activate`, `waitFor`, `launch`, `claimWindowSlot` |

DEBUG automation routes (`G/game/foundation/automation/FoundationAutomation.cs:43,123-214`): focus, address, key, click-world, spectator-proof-lethal, fixture-step (1 to 180,000 ms through the real `session.Step`), fixture-attack, fixture-structure-attack, survivors-focused, survivors-action, survivors-workspace. A run is made with a fixture name in `fixture.request`.

Fixture modes (`G/core/combat/CampCombatFixture.cs`, `RunCombatFixture.cs:118`): `camp`, `camp-breach` (stand-ins inside the refuge), `camp-portal` (left.portal.1 destroyed in the constructor), `camp-works` (10 more money stacks). Pinned by `V/CampFixtureTests.cs` (theories l.113-265, rejected names l.302) and `V/CampScenarioFixtureTests.cs`.

### 7.2 Rules for stepping and observing

- Step at most 1,000 ms while an arrival, a shot, work or an event is awaited and within 5,000 ms of a clock edge; at most 300 ms during a melee approach; at most 180,000 ms otherwise (`P7/07-SCENARIOS.md` l.48-52, `STEP_BOUNDS` in `camp-headless.cjs:49`). Phase 8 adds clock edges: spawn times of a running release, the two-second defender delay, the 30 s cooldown, the 20 s rebalance.
- Public camp events stay visible for 10 s of host time. A cue plays only within 2,000 ms of its event. Rendered cases do not step in the 3,000 ms after a cue.
- One `fixture-step` integrates a held walk once, in one direction.
- Cost: about 55 ms real time per step `[ASSUMED]` from the clock case (905 s of game time in about 50 steps, 3.0 s). Night 2 begins at 1,500 s, so it can be reached in about 60 steps. **No late-clock fixture is needed for night 2.** Stages 1 to 4 begin at 2,700, 5,400, 8,100 and 10,800 s: prove them in Tier 1.
- **Frame files grow.** Every drawn frame appends one JSON line with the whole public world and the private views for a fixture-owned peer (`G/game/foundation/automation/FoundationDiagnostics.cs:122-128,136-190`). A row without a run is already 4.3 KB (measured, 501 rows). With dozens of zombies a row can reach tens of kilobytes at 60 rows a second `[ASSUMED]`. Keep the living population of headless cases below about 60 and prove counts above 300 in Tier 1. Pull streams with a timer (`record` in `camp-solo.cjs`), because only 256 rows are kept.

### 7.3 New observations and fixtures the scenarios need (seams)

For B (diagnostics rows, DEBUG only): HUD day, phase, stage; sun or moon and its horizontal position; map open, revealed ranges and markers; rally prompt side, state, stationed, ready, returning, price, reason; outcome card kind, causes, earlier victory, may-continue; played cues of zombies, spit, portals and outcomes in the same `campCues` list, so "no cue" can be proved.

For A (host, DEBUG only): the run's generation seed and the per-portal queue, readable only on the host; it must never be in the public world of a guest.

Fixtures (names are suggestions, no phase number):

| Fixture | Reason |
| --- | --- |
| action `fixture-portal-attack` {Target, Damage} | sends damage through the same path as a real hit. The nearest portal has 2,500 health; with real weapons every destruction costs minutes |
| mode `camp-last-portal` | five portals already destroyed without events, the sixth alive; for victory, retreat stop, precedence |
| mode `camp-siege` | walls, a tower and several armed warriors at the start; for behavior, blocking and allocation cases |
| none for the assault | the ordinary start is enough: 17.4 gives 2,000 money and at least five of each weapon; tier 1 has room for 8 unassigned survivors, so a solo player recruits two, buys eight warrior jobs (15 each) and waits for the stash visits |

Stand-ins must stay outside the new zombie behavior, and destroyed portals of a fixture constructor must not count as destruction events.

### 7.4 Proposed scenarios

Durations are estimates `[ASSUMED]` from 7.2 and 4.3. "E" lists edges whose Tier-1 method the scenario also shows in the running game; the edge itself is always proved in Tier 1.

**`campaign.headless`** — tier 2, one solo process, `phaseEnd: true`

| ID | Content | AC | Edges | s |
| --- | --- | --- | --- | ---: |
| `.nights` | through night 1 (no regular wave), dawn 2, night 2: one wave of six at each of the two nearest portals within 90 s, none at the other four; HUD values; dawn events once | 06, 07, 20 | E016-E022, E058-E064 | 60-90 |
| `.sources` | nearest portal destroyed before nightfall → next one; source destroyed during release → rest cancelled, living kept; dawn ends only regular work | 21, 22, 29 | E060, E061, E084 | 60 |
| `.defenders` | walk near without damage, zero damage, real damage; two silent seconds; ten-second release; second hit at 29,999 and 30,000 ms; priority over a waiting regular wave; far portal while a nearer one lives | 19, 23, 24, 27 | E065-E071 | 45 |
| `.retaliation` | one destruction in the opening grace, then two in one moment (four commitments); free and busy source; destroyed waiting source; last portal gives none; no cue, no notice | 25, 26, 27, 28 | E072-E086 | 45 |
| `.archetypes` | one of each variant from the real generator against walls, a tower, a player; contact limits 6 and 3; spit first hit, terrain, tie; bloater beside targets and control | 09, 10, 13, 15, 16 | E023-E029, E044-E050 | 60 |
| `.belongings` | worn items and money before and after death; arrows used and refilled from carried stacks; broken weapon; no stash use | 11, 12, 13, 14 | E030-E043 | 45 |
| `.retreat` | dawn orders, same side then other side, exit without corpse; one zombie kept outside until dusk attacks again; next dawn it leaves | 30, 31, 32 | E087-E093 | 60 |
| `.barriers` | whole map walk, both sides of an active portal with jump and sprint, one long step; open after destruction; clearing and portal both needed | 02, 03, 04, 05 | E001-E015 | 60 |
| `.assault` | allocation, rally place, send with 7 (refused) and 8, short of money with a full stash, repeated press, travel through night, target attacked and destroyed | 35, 36, 37, 38, 39, 40 | E094-E107 | 90 |
| `.returns` | recall, success, target destroyed by the player, obsolete target; Returning count; slot reuse; loss and takeover of a member | 41, 42, 43 | E108-E114 | 60 |
| `.defeat` | main destroyed with survivors; all survivors dead with the main standing; both; succession keeps the run alive | 44, 45, 48 | E115-E121, E129-E135 | 45 |
| `.victory` | fifth, then sixth portal with zombies alive; Continue; later dawn without retreat; later defeat shows the earlier victory | 08, 46, 47, 48 | E122-E128 | 60 |
| `.exploration` | player and NPC reveal at 23.999, 24, 24.001 u; spectator reveals nothing; markers of known and unknown portals | 26, 50, 51 | E136-E143 | 45 |

**`campaign.headless` / run group `campaign.headless.lan`** — tier 2, host + three guests, fresh processes, `phaseEnd: true`

| ID | Content | AC | s |
| --- | --- | --- | ---: |
| `.lan.start` | four players: eight survivors, one kit, same wave numbers as solo with the same seed | 01, 18, 56 | 40 |
| `.lan.waves` | night 2 and a retaliation on four peers; equal public zombies, queue secret; dawn exits | 20, 25, 26, 28, 30, 56 | 70 |
| `.lan.orders` | two rally presses race on one side and on two sides; loser not charged; recall by another player; returning label | 38, 41, 43 | 60 |
| `.lan.outcomes` | victory card on all peers; a guest cannot dismiss; host Continue closes for all; guest Main menu; defeat for all | 44, 46, 48, 49, 53 | 60 |
| `.lan.exploration` | separated players and an NPC reveal; union on all peers; no unknown portal or hidden zombie position in any guest frame | 50, 51 | 40 |

**`campaign.solo`** — tier 3, one 1280×720 window, real input

| ID | Content | AC | s |
| --- | --- | --- | ---: |
| `.map` | minimap, `M`, Escape, blocked movement and quick food while open; HUD day, phase, stage; sun | 06, 08, 50, 51, 52 | 40 |
| `.night` | dusk to moon, first wave on screen, attack on a wall, spit and acid pictures | 06, 10, 16, 20, 52 | 60 |
| `.portal` | walk against the barrier, hit effect, silent defenders, destruction, ruins, walk through, marker | 04, 05, 23, 25, 26 | 60 |
| `.rally` | approach both rallies, unavailable reasons, send, active, recall, Returning | 37, 38, 43, 52, 53 | 60 |
| `.victory` | card over the live world and over an open panel, no click-through, Continue | 08, 46, 47, 53 | 30 |
| `.defeat` | causes, day, earlier victory, menu and new run | 44, 45, 48, 53 | 30 |

**`campaign.lan`** — tier 3, host + guest-1 (D-49)

| ID | Content | AC | s |
| --- | --- | --- | ---: |
| `.night` | the same wave and map on both windows | 25, 50 | 40 |
| `.rally` | host sends, guest sees and recalls | 38, 43 | 40 |
| `.outcomes` | host Continue closes both cards; guest sees "host continues" state; guest Main menu | 46, 49, 53 | 40 |

plus three `planned` four-player rows (owner 11).

**`campaign.inspection`** — 11 handoff rows, about 11 minutes.

Only in Tier 1: AC-12 bounds and seeds, AC-17, AC-33, AC-34, AC-54, AC-55, the exact ties of AC-48 and the counts above 300 of AC-28. AC-57 is the phase-end run itself. Every other check has at least one scenario row; checked against the list AC-01 to AC-57.

Expected total: headless about 13 minutes, headless LAN about 5, windows about 7 plus the start of two groups, inspection about 11. All fit one 60-minute budget per run group.

### 7.5 Check against the other two appendices

[08-RESEARCH-CLIENT.md](08-RESEARCH-CLIENT.md) was written without PR #36. [08-RESEARCH-CORE.md](08-RESEARCH-CORE.md) covers it in 1.14 and 12.2. [08-RESEARCH.md](08-RESEARCH.md) settles these points:

| Point | Their text | My finding |
| --- | --- | --- |
| Escape with nothing open | Client appendix 9.1, conflict 12, open question 7: Escape leaves the run at once; keep it | true for today, but PR #36 replaces it with an in-run menu. Plan the map and the victory card against the new order, or the work is done twice |
| Arrow physics | Core appendix 3.5: no ground contact on this branch | PR #36 changes both. Spit should reuse its ground contact |
| Zombie rows | Client appendix 2.5: real zombies in a new `Hostiles` list, DEBUG stand-ins stay in `Actors` | agreed. Existing drivers stay valid, campaign drivers read `Hostiles` |
| Hidden facts for tests | Client appendix 12.2: a host-only audit file with sources, queues, all portals, exploration | agreed. It replaces the "readable only on the host" observation of 7.3. Drivers must fail if a guest writes one |
| Continue in headless runs | Client appendix 12.2: Continue is no run action, so a DEBUG request is needed | needed by `.victory` and `.lan.outcomes`; add to plan C5 |
| Frame log size | Client appendix 12.2: 100 to 380 KB per row with 300 zombies and 300 bodies; write the world every 100 ms | needed. The no-cue judges need every played cue, so the cue list must stay in every row |
| Countdown | both appendices: remove | same as 12.2 item 1 |

## 8. Known failures, flaky checks and durations today

### 8.1 State of the current revision

- No selected case is known to fail at `d48b9028`. Proof: `--pr` PASS 4/4 (orchestrator, run `73f5e46b`), hosted run 51050173537 success on both systems, edge census 06 and 07 pass (run by me).
- **No window run and no full tier 2 run exists for the current `dev` head.** Quick task 261221-xc4 ran 110/110 non-window checks at `3a4ffdc1` and 59/64 window checks, whose 5 failures passed on a rerun. After the merge into `dev` only `--pr`, the docs group, the bindings check and 21 headless scenarios were run. Treat a red window case in unchanged code as "maybe old", and prove it on the base commit before calling it a regression.

### 8.2 Flaky or sensitive checks

| Check | Cause seen |
| --- | --- |
| all window cases | another window covers the game or takes the focus; `DESKTOP_LOCKED`; LAN slots need a desktop of at least 2,700×1,780 |
| `camp.lan.purchase` | lost window focus |
| `rendered.hub-navigation` | 180 s limit on a busy PC |
| `survivors.inspection` | 2,595 s used of 2,660 s. Needs an idle PC |
| `lan-checks` `network.tracer`, `network.idle-poll` | first frame longer than 250 ms |
| `export.portability` | 45 s start limit |
| `basic.strict-build` on hosted Windows | 240 s limit per build step (`T/game-tests/basic.cjs:68-76`) |
| `basic.pure` | 240 s xUnit limit and 270 s process limit (`basic.cjs:13,138`) |
| input helper | PowerShell start slow; limit already raised to 30 s |

The PC is shared: two other worktrees of the same project run Godot and dotnet, and a virtual machine is active. Rendered runs need the shared desktop lock and an idle PC.

### 8.3 Durations

| What | Time | Source |
| --- | --- | --- |
| Strict build | 53 s (toolchain .8, restore 1.7, build 51) | run `73f5e46b`, busy PC |
| `--pr` | **276 s** (build 53, repository 30, pure 167, headless 25) | same |
| `basic.pure` | 167.5 s for 928 tests on the busy PC; 36.5 s for 820 tests on 2026-12-07 | history |
| Slowest pure tests | 39 analyzer tests 70.7 s, `CampCoherenceTests` 15 tests 27.3 s, `CampSeamTests` 5.9 s, `SurvivorsPublicationTests` 5.0 s; worst single 8.1 s | same run |
| `--tier 1` | about 220 s on the busy PC (build 53 + pure 167). The mode runs only `basic.pure`, not the other 26 tier 1 rows (`catalog.cjs:640`) | same run |
| All non-window checks (110) | about 1 hour | 261221-lln |
| All window checks (64) | about 75 minutes | 261221-lln |
| Phase 7 phase-end run | 19,955 s (5.5 h) with the verification and all asset groups | 07 run 13 |
| Phase 8 phase end, 121 rows + new ones | about 2 to 2.5 hours without the `verification.*` groups; with all six groups 1.5 to 2 hours more `[ASSUMED]` | 4.2, 4.3 |

Rule for `basic.pure`: 164 edge tests plus others at about 75 ms each on the busy PC add 15 to 25 s `[ASSUMED]`, so the group stays below 240 s only if no new test takes several seconds. Measure it after each wave. Do not raise the limit without a decision.

## 9. Lessons for the plan

Sources: `origin/feature/261206-qdh-phase-7-session-analysis` (the session analysis report on that branch), `P7/07-31-SUMMARY.md`, later quick tasks.

Facts: Phase 7 took 144.3 h, of which 47.2 h first pass and 97.1 h rework. The phase-end plan 07-31 alone took 95.5 h: 13 runs, 4 of them full runs of about 5.5 h, 37 repair rounds, 42 review rounds. 25 rounds existed only for notes (2.5 h). The first phase-end run had 23 failures caused by the work: 19 were faults in test scripts and 4 in game code, and none of those cases had ever run before. Ordinary plans took 0.3 to 1.0 h; the headless driver plan 07-27 took 4.2 h and four executor runs.

Rules for Phase 8:

1. **Run every new headless driver before the review**, on the final code. It costs minutes and finds the faults that cost days.
2. **Split driver work into plans of 3 to 5 scenarios.** One plan with all of them was the worst plan of Phase 7.
3. **Self-tests for window drivers.** Window drivers cannot run before the clean review, so their judges and selectors need `node --test` cases with recorded rows. Reuse the same judges in headless drivers, where they do run.
4. **Before the phase-end run, run the older no-window suites once**: `gameplay-checks` headless, `lan-checks` headless, `verification.state` (12 to 30 minutes). They caused 9 of the 23 failures. The creator refused this as a general rule, so it belongs in this phase's own plan as a step of the review plan.
5. **New window cases first** (local-testing step 4b), then all others.
6. **One content owner, bindings late.** Every early binding is redone.
7. Never edit a tracked file or `.planning` during a shared run: the runner turns passes into failures.
8. Budget from measurement: at least 1.4 × the slowest pass; at the limit the whole group is lost.
9. **Full rerun after a repair stays the rule** (`docs/workflow/local-testing.md:22`; proposal P-02 was not accepted). Collect all failures of a run before repairing (l.20).
10. Review rounds: proposal P-04 (a round with only notes counts as clean) was not accepted as a rule. The orchestrator may decide it for this run and record it.
11. Known causes of first-run failures: undeclared resource file; native-method inventory; randomness outside `ReplayRandom`; a private word such as `"Health"` in a public-field check; walking deadlines that assume more than 3 u/s; two cues for one click; a rule that judged control rectangles instead of visible pixels.
12. C# build traps: lines above 120 characters (SCR0007), continuation indent 16 (SCR0009), size and complexity limits. New feature code needs small classes from the start.
13. Never move or rename tests in bulk without comparing the edge census before and after.

## 10. Hosted CI

- `.github/workflows/basic-checks.yml`: only `pull_request` to `dev` (l.3-5); jobs windows-2025 and ubuntu-24.04 (l.18), 18 minutes each (l.14); installs Godot 4.7.2 .NET (l.51-84); runs `check.cjs --pr` (l.101); uploads evidence (l.106-115). It runs on every push to the draft pull request.
- Latest run on this branch (51050173537, `d48b9028`): Windows 6 min 49 s in total, checks 329 s; Ubuntu 4 min 57 s, checks 257 s; both PASS 4/4.
- The last 12 runs passed; of the last 400, 28 failed. Causes: broken documentation links or repository checks, pure tests, text pins of the headless smoke, the 240 s limit of a Windows build step, a failed dotnet download, the pure-test time limit.
- CI runs no scenario, no asset case, no edge census and no driver self-test. A green PR says little about the campaign.

## 11. Validation architecture (for 08-VALIDATION.md)

Model: `P7/07-VALIDATION.md` (457 lines): front matter; test infrastructure l.27; cadence l.44; waves l.55; scope audit l.73; requirement and edge ownership l.95; per-plan summary l.129; per-task map l.168; wave 0 l.294; acceptance crosswalk l.350; scenario groups l.383; handoff cases l.413; release rows l.426; known failures l.430; sign-off l.446.

### 11.1 Commands

| Purpose | Command |
| --- | --- |
| Strict build | `KZ_GODOT=<exe> node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` |
| One test class (after a build) | `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && KZ_PROOF_ROOT="$PWD" dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll --filter-class KingdomZombies.Verification.Tests.<Class> --no-ansi --progress off` (`dotnet test --filter` does not work) |
| All pure tests | `check.cjs --case basic.pure` |
| Headless scenarios | `check.cjs --case campaign.headless.nights,…` or `--group campaign.headless` |
| Driver self-tests, prohibitions | `node --test src/godot-game/tests/scenarios/<file>.test.cjs` |
| Catalog and runner tests | `node --test src/godot-game/tools/game-tests/catalog.test.cjs` |
| Edge census | `node src/godot-game/tools/game-tests/edge-check.cjs 08` |
| Content gates | section 3.2 step 8 |
| Phase end | `check.cjs --phase-end --phase 8 --review .local/temp/campaign-review.json` on a clean tree after a fetch of `origin/dev` |

### 11.2 Requirement map

New C# files go to `V/`, class = file name, `[Trait("Tier", "1")]`, namespace `KingdomZombies.Verification.Tests`. Class names are proposals.

| R | IDs | Behavior | Tier-1 class (new file) | Edges | Scenario rows |
| --- | --- | --- | --- | --- | --- |
| R01 | WORLD-01 | start, map, sites | `CampaignMapTests` | E001-E008 | `.barriers`, `.lan.start` |
| R02 | WORLD-02 | portal barrier and ruins | `PortalBarrierTests` | E009-E015 | `.barriers`, solo `.portal` |
| R03 | WORLD-03 | clock, stages, dawn, HUD | `CampaignClockTests` (extends `CampClockTests` data) | E016-E022 | `.nights`, solo `.map` |
| R04 | ZOMB-01 | seven archetypes, targets, contact limits | `ZombieArchetypeTests`, `ZombieTargetTests` | E023-E029 | `.archetypes`, solo `.night` |
| R05 | ZOMB-02 | belongings before spawn | `ZombieLoadoutTests` | E030-E036 | `.belongings` |
| R06 | COMBAT-04 | arrows, refill, fallback | `ZombieAmmunitionTests` | E037-E043 | `.belongings` |
| R07 | COMBAT-07 | spit and cosmetic acid | `SpitAndAcidTests` | E044-E050 | `.archetypes` |
| R08 | ZOMB-03 | progression data, no scaling, errors | `CampaignDefinitionsTests` | E051-E057 | `.lan.start` |
| R09 | ZOMB-04 | regular waves | `RegularWaveTests` | E058-E064 | `.nights`, `.sources` |
| R10 | ZOMB-05 | defenders | `PortalDefenseTests` | E065-E071 | `.defenders`, solo `.portal` |
| R11 | ZOMB-06 | retaliation | `RetaliationTests` | E072-E079 | `.retaliation`, `.lan.waves`, lan `.night` |
| R12 | ZOMB-07 | one release per portal, priority, expiry | `ReleaseQueueTests` | E080-E086 | `.defenders`, `.retaliation`, `.sources` |
| R13 | ZOMB-08 | dawn and dusk | `ZombieRetreatTests` | E087-E093 | `.retreat`, `.lan.waves` |
| R14 | ARMY-01 | allocation and fallback | `WarriorAllocationTests` | E094-E100 | `.assault` |
| R15 | ARMY-02 | rally order | `RallyOrderTests` | E101-E107 | `.assault`, `.lan.orders`, `.rally` |
| R16 | ARMY-03 | recall and return | `AssaultReturnTests` | E108-E114 | `.returns` |
| R17 | RUN-05 | defeat | `CampDefeatTests` | E115-E121 | `.defeat` |
| R18 | RUN-06 | victory | `CampVictoryTests` | E122-E128 | `.victory` |
| R19 | RUN-07 | same moment, history | `OutcomePrecedenceTests` | E129-E135 | `.victory`, `.lan.outcomes` |
| R20 | WORLD-06 handoff | exploration | `ExplorationTests` | E136-E143 | `.exploration`, `.lan.exploration` |
| R21 | surfaces | HUD, map, rally prompt, card | `CampaignHudTests`, `MapViewTests`, `RallyPromptTests`, `OutcomeCardTests` | E144-E151 | all window rows |
| R22 | WORLD-04, SAVE-03, SESSION-03 handoff | capture and restore | `CampaignCoherenceTests` | E152-E158 | — |
| R23 | evidence | identities, four peers, run record | `CampaignConvergenceTests` | E159-E164 | headless LAN group, phase-end run |

Notes:

- The E159-E164 edges are about evidence. Phase 7 proved the same kind as Tier-1 methods in its coherence and convergence classes (plan 07-32), so the same pattern works.
- `V/CampWireTests.cs` checks the public world shape; new public collections (zombies, portals, map, orders, outcome) extend it. The tests run one after another (`--parallel none`, `T/game-tests/basic.cjs:13`), so every added second counts fully against the 240 s limit.
- Reuse `V/ControlledRandom.cs`, `ControlledElapsed.cs`, `V/BuildFixture.cs`, `CampDefinitionsTests.RejectChange`, and the `CampSerialGroup` collection for tests that touch shared static state.
- `V/KingdomZombies.Verification.Tests.csproj` compiles `game/foundation/**` except engine files listed as `Compile Remove`. A new client class with Godot types needs an entry there; keep the state classes free of Godot types so they can be tested.

### 11.3 The eight prohibitions

Contract (`.claude/gsd-core/references/prohibition-probe.md:163-200`, `.claude/gsd-core/bin/lib/prohibition-enforcement.cjs:357, 556-642`): a plan's `must_haves.prohibitions` item carries `statement`, `status`, `verification: test` and the flat keys `check_kind: node-test`, `check_target`, `check_violation_fixture`, `check_clean_fixture`. The verifier runs `node --test` on the target with `GSD_PROHIB_SUBJECT=<fixture>`. It needs a red run on the bad subject whose failing test has its own name (not the file name), a green run on the clean subject, and a green run without the variable. In this version the **clean fixture is required**, a missing file counts as not proven, and each run has 30 seconds.

Proposal: one judge module `S/campaign-prohibitions.cjs` (pure functions), one target `S/campaign-prohibitions.test.cjs`, and 16 small tracked JSON subjects in `S/campaign-prohibitions/` (`<rule>.bad.json`, `<rule>.good.json`). The subject names its rule. Without the variable the file checks all eight good subjects and expects all eight bad ones to be rejected. **The same judges run on the live rows of the headless scenarios**, so the proof covers the game and not only the judge.

| Rule | R | What the judge compares |
| --- | --- | --- |
| no replacement loot, arrows or repaired gear on death | R05 | item IDs, quantities and durability of the last living row against the corpse row |
| acid changes nothing | R07 | health, status, position, durability, collision of the group beside the bloater against the control group |
| more players or a new stage change no difficulty and no living zombie | R08 | wave counts for one and four players with one seed; living zombies before and after an escalation dawn |
| defenders give no cue, sound or notice | R10 | cue, notice and HUD lists between the hit and the first spawn |
| retaliation has no warning or delay; destruction gives no notice | R11 | time between destruction and readiness; cue and notice lists |
| living population delays nothing and deletes nobody | R12 | release times and identities below and above the former limits |
| an invalid rally order costs nothing; a valid one never uses the stash | R15 | carried money of all players and the stash before and after |
| map and feedback show no unknown portal and no hidden zombie | R20 | markers and labels against the revealed ranges |

Add the test file to the short list of runner controls in `T/game-tests/basic.cjs:16-20` (under one second), so it also runs in CI `[proposal]`.

## 12. Conflicts, pitfalls and decomposition

### 12.1 Parallel work: pull request #36 (quick task 261222-q4v)

Update after these notes: the branch now has section 17.5 written (`a778eac4`), protocol version 4 and a public `Impacts` collection.

State on 2026-12-22 at 13:40: draft, mergeable, base `4ddfe37e`, creator request, expected to finish "ready to merge". Two local branches: `feature/261222-q4v-living-characters` (17 commits, 173 files at 13:40) and `feature/261222-q4v-menu` (65 files, not yet merged into the first); both got new commits while I worked. I read them only through `git show` and `git diff` in this worktree.
A **third** task has started: branch and worktree `261222-i0x-inventory-redesign`, no commit yet at 13:40. By its name it will change the inventory interface, which the window drivers use through control paths and which the victory card must sit above (D-12). Check it again before C7.

| Area | What it changes | Effect on Phase 8 |
| --- | --- | --- |
| Specification | already adds a "Backward walk speed" row and rewrites the bow row of the weapon table, directly above the natural spit row; section 17.5 is planned, not written yet; music is no longer excluded | section number and whole-file SHA conflict |
| Escape | Escape closes what is open, then opens an in-run menu; it never leaves a run. New `G/game/foundation/menu/FoundationRunMenu.cs` and `RunMenu*.cs`, `T/gameplay-checks/run-menu.cjs` (`leaveRun`), `network.leave`, `endRun` in the `survivors-headless.cjs` helpers | D-10 (Escape closes the map) and D-12 (cards) must fit this order. **All new drivers must reset through one helper**, never through their own Escape loop. `headless.cjs`, all camp and survivor drivers, `lan-checks` network, rendered and scenarios change |
| Observation rows | new `runMenu` block in `FoundationDiagnostics.cs` | same file as the campaign observations |
| HUD and root | `FoundationHud.cs`, `FoundationRoot.cs`, `RootScene.cs`, `Foundation.tscn`, `FoundationCampAudio.cs`, `CampAudioCatalog.cs`, `CampAudioPlayer.cs`, new `sound/` folder | merge conflicts with area B |
| Combat core | every arrow falls (11.2 u/s², life 4 s), a bow is drawn before the shot (new `draw` request), non-player archers shoot at full draw and solve an arc; new `Trajectory.cs`, `BowDraw.cs`, `RunBowDraw.cs`; `RunProjectiles.cs`, `RunCombat.cs`, `RunSurvivor.cs`, `FoundationSession.cs`, `SessionCalls.cs`, snapshot records, `FoundationProtocol.cs`, `FoundationPublicWorld.cs` | zombie archers must use the same bow path; the `spit` projectile gets `gravityUnitsPerSecondSquared: 0` in DT-05 there, so spit keeps flying straight. It also adds **ground contact** for every projectile (`RunProjectiles.cs`, target `ground`), which section 3.5 of the core appendix reports as missing today and wants for spit |
| Config | DT-05 `bowDraw`, gravity; DT-03 `backwardSpeedUnitsPerSecond`; DT-25 `musicPercent` | field totals (4,708 and others), `data-campaign.cjs` single-line baselines (the DT-25 line also holds `map: Tab`), `fields.md`, `pack-index.json` |
| Sounds | generated character sounds, including zombie ones (`T/character-audio/lib/effects/undead.cjs`, `C/audio/generated.json`) | who plays zombie voices must be decided once (area B) |
| Characters | rig generator, body and clip documents, `packs/bodies-*.json` | art for the seven archetypes |

Recommendation for the orchestrator:

1. Record the overlap in `08-DECISIONS.md` and STATE.
2. Fetch `origin/dev` before the content plan (C1), before the driver plans (C6, C7) and before the bindings plan (C10), and merge it into the phase branch when PR #36 has landed. A merge in the middle of the phase is cheaper than one after the phase-end run, because that run must then be repeated.
3. Write campaign drivers with `endRun`-style reset through one function in `campaign-headless.cjs` that calls the shared helper. Until PR #36 is merged that function wraps today's Escape order; afterwards only this function changes.
4. After every merge that touches SPEC or `C/`: repeat the SHA cascade and `asset-bindings.cjs --write`. Do not resolve `pack-index.json`, `text-data.json` or `fields.md` by hand; regenerate them.

### 12.2 Conflicts found, with the recommended answer

1. **HUD countdown.** The creator accepted "Day {n} · Night in {m:ss}" on 2026-11-30 (07-UI-SPEC l.129, l.332-335, UA-5), nine days after D-10. D-10 and AC-52 forbid a countdown. By U-01 the locked specification wins: show day, phase and stage, drop the time, and keep the "night is close" emphasis of the last 30 s (07-UI-SPEC l.335) only if the UI contract confirms that it is no countdown. Affected tests: 4.4. Needs its own decision entry because it removes a later creator choice.
2. Old source, cap and warning values in four config tables, two gates, SPEC, REQUIREMENTS, ROADMAP → sections 1.3, 1.4, 2.
3. Map key `Tab` in DT-25, DT-03, SPEC 13.2 and two gate lists → `M`.
4. DT-15 is larger than the game's document limit → move its documentation (1.7).
5. Error messages without value and reason → extend `JsonFields.Invalid` and the `Read` wrapper. Keep the start of the text (`RUN_DEFINITION_INVALID <path>: <field>`), because 71 `RejectChange` calls check it with `ShouldContain`. Exact-text checks that need the new wording: `V/CampDefinitionsTests.cs:394,402`, `V/CampGuardTests.cs:1170`, and the packaged-game case `S/survivors-packaged.cjs:474-489`.
6. DT-15 `ui.feedbackWhilePanelOpen: retaliation`, AU-20 `.retaliation`, `warning.retaliation` effect, hub samples → keep as historical assets, never use them in the game; prove it with the cue lists.
7. 08-SPEC names old paths (`src/core/FoundationSession.cs`, `src/godot-game/content/…`). Current: `G/core/session/FoundationSession.cs`, `C/…`, `G/game/foundation/…`. The asset tools still use the logical paths `src/godot-game/content/` and `tools/phase4/` on purpose (`content.inside` maps them).
8. Headless LAN peers: `local-testing.md:7` four, 07-CONTEXT D-27 two (Phase 7 only) → use four for the new group. The rendered group stays host + one guest.
9. The seven-weight and cap relations in the gates (`SHARED_CAP`, `DEFENDER_RELATIONSHIP`) must be removed together with the values, and their negative controls too (l.171 and following).
10. The spec's rule that a returning squad still blocks the side is missing from the `unavailable` lists of DT-07 and DT-15.

### 12.3 Pitfalls

- `C/config/presentation.json` has 3.5 KB of room up to the 1 MiB tool limit. Changing quoted section text there (13.2, 13.1) can cross it. Check the size after the cascade.
- `asset-data` cases are not selected by a config change (4.2).
- A changed text or audio source adds or removes hashed `source.*` rows in `en.json`; the count of 522 changes.
- `catalog.json` and `catalog.test.cjs` are shared by C4, C6 and C7. Keep these plans in sequence.
- Do not add public field names that match the privacy patterns of the drivers (`Stamp`, `StashMoney`, `Foods`, `ItemId`, `Quick`, `S/camp-headless-lan.cjs:31`; `"Health"` in some checks). Extend the pattern with the new private words: carried zombie items, queue, seed.
- A new `.md` page or link must point to files, not folders; the repository check validates it.
- The Phase 8 folder is read by tools: `edge-check.cjs` needs exactly one folder that starts with `08-`.
- Release rows (A-xx) stay planned; do not try to run them.
- Disk: 280 GB free on D: and 18 GB on C: today; the Phase 7 full run peaked at about 29 GiB. Bigger frame files will need more. Delete old run payload with `workspace-cleanup.cjs --apply --path`.

### 12.4 Recommended decomposition (my area)

The project runs executors one after another (`.planning/config.json` `use_worktrees: false`), so "parallel" means "in any order".

| Plan | Tasks (2 to 4) | Main files | Needs | Can run beside |
| --- | --- | --- | --- | --- |
| **C1 Campaign data and specification** | 1. amendment section, in-place tables, ASSETS note, REQUIREMENTS, ROADMAP; 2. config tables, map key, both gates, DT-15 documentation move, schema; 3. SHA cascade, bindings, gates of 3.2 | SPEC, ASSETS, `.planning/REQUIREMENTS.md`, `ROADMAP.md`, `C/config/*`, `C/schema/*`, `data-campaign.cjs`, `data-foundation.cjs`, `text-data.cjs`, `docs/content/fields.md`, packs | orchestrator decisions on 13.1 to 13.4; merge of `dev` | core plans of A that read no new table |
| **C2 Load the campaign tables** | 1. records and readers for DT-12 to DT-15 and the unread parts of DT-01, 02, 05, 07; 2. error text with value and reason; 3. `CampaignDefinitionsTests` (E051-E057, AC-17, AC-18) | `G/core/content/*`, `G/core/camp/definitions/*`, `KingdomZombies.Core.csproj`, `V/CampDefinitionsTests.cs` | C1 | C4. May be owned by A |
| **C3 Campaign copy and key** | 1. copy table and plural rule; 2. `--author`, bindings; 3. copy tests | `text-data.cjs`, `C/text/*`, packs, `FoundationCampCopy.cs` or a new campaign copy class | C1, 08-UI-SPEC | core plans |
| **C4 Inspection hub rows** | 1. `campaign-inspection.cjs` for 11 rows with self-tests; 2. activation and catalog tests | `S/campaign-inspection.cjs`, `catalog.cjs`, `catalog.test.cjs` | nothing | everything except C6, C7 |
| **C5 Campaign fixtures** | 1. `fixture-portal-attack`; 2. `camp-last-portal`, `camp-siege`; 3. DEBUG Continue request and host-only audit file (7.5, with area B); 4. fixture tests, stand-ins stay inert | `G/core/combat/*Fixture.cs`, `RunActionDispatch.cs`, `FoundationAutomation.cs`, `V/CampaignFixtureTests.cs` | wave, portal and zombie core plans | client plans |
| **C6a Headless drivers 1** | group setup, `08-SCENARIOS.md`, catalog, impact; `.nights`, `.sources`, `.defenders`, `.retaliation` | `S/campaign-headless.cjs`, `S/campaign-drivers.test.cjs`, `catalog.json`, `catalog.test.cjs` | C5, core waves | — |
| **C6b Headless drivers 2** | `.archetypes`, `.belongings`, `.retreat`, `.barriers` | same | C6a | — |
| **C6c Headless drivers 3** | `.assault`, `.returns`, `.defeat`, `.victory`, `.exploration` | same | C6a, army, outcome, exploration core | — |
| **C6d Headless LAN and prohibitions** | five LAN rows; judges, 16 subjects, target test | `S/campaign-headless-lan.cjs`, `S/campaign-prohibitions*` | C6a, protocol | — |
| **C7a Solo window drivers** | six rows, self-tests, no window run | `S/campaign-solo.cjs`, catalog | client plans, C6 | — |
| **C7b LAN window drivers** | three rows, three planned variants, self-tests | `S/campaign-lan.cjs`, catalog | C7a | — |
| **C8 Coherence and evidence** | capture and restore around each event and with fractions; E152-E164; edge census | `V/CampaignCoherenceTests.cs`, `V/CampaignConvergenceTests.cs` | all core plans | C7 |
| **C9 Whole-phase review** | older no-window suites once; review by a fresh agent; fixes; edge census 06, 07, 08; docs pages | — | all | — |
| **C10 Bindings** | merge of `dev`, cascade, bindings, hash cases | `pack-index.json`, packs | C9 clean | — |
| **C11 Phase end** | new window cases first, then the full selection, repair cycle, evidence page, cleanup | `P8/` evidence, STATE | C10 | — |

Expected effort: C1 about 1 h, C2 about 1 h, C3 0.5 h, C4 1 h, C5 0.7 h, each C6 and C7 plan about 1 h, C8 1 h `[ASSUMED]` from Phase 7 plan times.

Docs pages to update in the phase: `G/core/docs/README.md`, `G/game/docs/README.md`, `V/docs/README.md`, `docs/workflow/local-testing.md` (campaign groups, LAN peers), `docs/workflow/verification.md`.

## 13. Open questions with my recommendation

1. **HUD countdown (UA-5) against D-10.** Remove the time from the HUD clock. Record a decision, because a later creator choice is replaced.
2. **Section number of the amendment.** Take the next free number after merging `origin/dev`; expect 17.6.
3. **Name of the defender delay field.** Rename `warningSeconds` to `delaySeconds` in DT-15 and remove the retaliation warning fields. Alternative: keep the old name, as 08-SPEC l.35 allows. The cost is the same, because the schema is rebuilt anyway.
4. **DT-15 size.** Move `fieldDocumentation` into `fields-zombies.json`. Fallback: raise the document limit to 128 KiB and change two test pins.
5. **Headless LAN peers.** Host + three guests for the new group.
6. **Impact entry for `asset-data`.** Add `"asset-data": ["src/godot-game/game/content/config/", "src/godot-game/game/content/schema/", "specs/0.1/initial-spec.md"]`. An impact prefix wins over a neutral path such as `specs/` (`catalog.cjs:553-571`), and the named paths exist, so `CatalogInputs_NamedPaths_ExistInTheCheckout` accepts them. Otherwise the six data cases must be named by hand in a second command, because one command cannot mix `--phase-end` and `--case`.
7. **Handoff rows.** Make all 11 required now.
8. **Hub samples of the old rules.** Leave them unchanged and call them historical in the amendment.
9. **Prohibition proof.** One Node target with shared judges and 16 subjects.
10. **`basic.pure` limit.** Keep 240 s; measure after each wave; move tests above 3 s into a slower tier only with a recorded decision.
11. **Review rounds that contain only notes.** Not a project rule. Let the orchestrator decide for this run; I recommend that such a round needs no further round.
12. **Merge of PR #36.** Plan for it now (12.1).
