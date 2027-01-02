# Fields of plan 09-25, START 0ce47de2

This page is the list that U-06 asks for, and the handover between the two agents of plan 09-25. START is the commit before the first change. An old hash is the hash of a file at START.

## State

| Task | State |
| --- | --- |
| 1: `run.json` and the participant limit | done |
| 2: the other 15 shared files | done |
| 3: the two client files | done |
| 4: purposes, ranges and the hash chain | done, see `09-25-SUMMARY.md` |

## Numbers

`fields()` counted 5012 at START. "Fields" counts every object, list, row and value of the file, like `fields()`.

| File | Before | After |
| --- | --- | --- |
| `run.json` | 247 | 236 |
| `survivors.json` | 77 | 46 |
| `items.json` | 678 | 588 |
| `combat.json` | 177 | 147 |
| `inventory.json` | 85 | 29 |
| `jobs.json` | 302 | 204 |
| `food-wildlife.json` | 97 | 89 |
| `map-sites.json` | 826 | 636 |
| `structures.json` | 430 | 259 |
| `towers.json` | 151 | 144 |
| `zombies.json` | 158 | 156 |
| `zombie-loot.json` | 271 | 265 |
| `time.json` | 26 | 26 |
| `buildings.json` | 194 | 194 |
| `zombie-progression.json` | 142 | 142 |
| `portals-assaults.json` | 86 | 86 |
| `session-save.json` | 36 | 36 |
| `presentation.json` | 916 | 9 |
| `local-preferences.json` | 113 | 71 |

The last four had no field without an effect. `fields()` counted 4312 after task 2 and counts 3363 after task 3; the four places in `text-data.cjs` say so. `ZOMBIE_FIELD_COUNT` went from 571 to 563, and `REMAINING_FIELD_COUNT` from 1151 to 202.

## Each field that nothing read

The effect test found these. The cases are those of U-06: **rule** is a sentence or a flag that only repeats a rule, **one value** could hold one value only, **copy** repeats a value that the game reads from another field, **art** points to an art or schema file. When a whole object went, its members are not listed.

| File | Field | Case | What happened |
| --- | --- | --- | --- |
| `run.json` | `playerLimit` | copy, one value | removed. The limit is `session.participantLimit` of `session-save.json` (Rec-16) |
| `run.json` | `defaultMap` | one value | removed. There is one map |
| `run.json` | `livingPortals` | one value | removed. The portals stand in `map-sites.json` |
| `run.json` | `outcomes` | rule | removed, six members |
| `run.json` | `succession.reconnectPreviousPriority` | rule | removed |
| `survivors.json` | `controls` | copy | removed, 15 members. The shipped buttons stand in `local-preferences.json`. The check of the map key compares that file with section 13.2 now |
| `survivors.json` | `foodRecoveryTiming` | rule | removed |
| `survivors.json` | `appearance.pack`, `appearance.bodyIds` | art | removed. The game takes the bodies from its rig |
| `survivors.json` | `appearance.crown` | rule | removed |
| `items.json` | `definitions[].nameKey` | one value | removed, 30 rows. It is always `item.<id>.name`, and the catalog and the rig generator make it from the id now |
| `items.json` | `definitions[].handlingSound`, `definitions[].breakSound` | copy | removed, 60 values. The game takes its sounds from `content/audio/events.json` |
| `items.json` | `definitions[].name` | stays | a text of `en.json` has it, and `FoundationInventoryArt` shows it |
| `items.json` | `definitions[].descriptionKey` | stays | `InventoryScenes` of the inspection hub shows it. The core does not read it |
| `combat.json` | `attacks[].releaseSound`, `attacks[].impactSound` | copy | removed. The game takes its sounds from `content/audio/events.json`. `bow-work.cjs` compares the clip file with its own two ids |
| `combat.json` | `cosmeticAcid` | rule | removed, five members |
| `combat.json` | `criticalHits`, `headshots`, `penetration`, `bleeding` | rule | removed. Each says that the game does not have this |
| `combat.json` | `handRules.fallback`, `handRules.npcZombieAutoRefill` | rule | removed |
| `combat.json` | `projectiles[].targetRangeUnits` | stays | the spit reads it. The arrow has `null` there, so the test needs one row of a list with an effect |
| `inventory.json` | `hauling` | copy | removed, 11 members. The game reads `hauling` of `jobs.json`. `economySource` compares the load share and the order of the loot with section 5.5 now, before with this copy |
| `inventory.json` | `ranges.siteUnits`, `ranges.rallyUnits` | copy | removed. A building has its own `interactionRadius`; `WorldRanges` is unchanged |
| `inventory.json` | `legacy` | rule | removed, 17 members |
| `inventory.json` | `stash.automaticPlacement`, `identityPolicy`, `accessSeconds`, `privateControlledInventories`, `dragPolicy`, `numberFormat`, `conditionDisplay` | rule | removed |
| `inventory.json` | `inspectionLayoutObligations` | art | removed |
| `jobs.json` | `army`: `allocation`, `combatPriority`, `nightfall`, `noWall`, `noWallRally`, `payer`, `playerDirectAttack`, `rebalanceEligible`, `recall`, `returning`, `sidePreference`, `target`, `targetDestroyed`, `targetDestroyedByOthers`, `unavailable`, `unavailableCharge` | rule | removed. `unavailable` repeated the list of `portals-assaults.json`, which stays and is checked against its own list |
| `jobs.json` | `assignment`: `eligible`, `menu`, `preserve` | rule | removed |
| `jobs.json` | `equipment`: `arrowHandIncluded`, `civilianFleeFirstRetained`, `dualWield`, `emptyHandRefill`, `equivalentPreference`, `fallback`, `meleePrimaryBow`, `noStowSpace`, `protectionPreference`, `resultingLoad`, `storageContents`, `storagePreference` | rule | removed |
| `jobs.json` | `hauling`: `addingItemCancelsCleanup`, `allEventuallyEligible`, `arrival`, `bag`, `capacity`, `cosmeticFadeDeletesLoot`, `daylightExteriorOnly`, `death`, `eligible`, `nonemptyExpires`, `primaryAndSafetyFirst`, `returnWhenNoFit`, `unfitting` | rule | removed |
| `jobs.json` | `money`: `atomicRecheck`, `expenses`, `quote`, `stashWithdrawal` | rule | removed |
| `jobs.json` | `recruitment`: `creation`, `externalCamps`, `involuntaryOverCap`, `location`, `waitingPlayer` | rule | removed |
| `jobs.json` | `safety`: `alliesObstructArrows`, `alliesObstructTravel`, `border`, `campWallBlock`, `campWallPass`, `daylightExteriorJobs`, `daytimeDanger`, `fight`, `interior`, `nightfall`, `wallLoss`, `warriorsRetainCombatWhileHauling` | rule | removed |
| `jobs.json` | `work`: `constructionClearingUnit`, `continuousSave`, `dispatch`, `idleSpecialistsBuild`, `interruptedReservation`, `purchaserDeathDisconnect`, `repairUnit`, `replacement`, `resumeInterrupted`, `specialistPriority`, `warriorPriority` | rule | removed |
| `food-wildlife.json` | `consumption.quickSlots` | copy | removed. The slots stand in `inventory.json` |
| `food-wildlife.json` | `sale.location`, `sale.carriedFood`, `sale.quantity`, `sale.competition` | rule | removed |
| `food-wildlife.json` | `wildlife.dangerSource`, `wildlife.meat`, `wildlife.corpseHauling` | rule | removed |
| `food-wildlife.json` | `food[].name` | stays | a text of `en.json` has it |
| `map-sites.json` | `terrain` | copy | removed. It repeats `edges`; the ground of the picture stands in `world/map.json` |
| `map-sites.json` | `rallies` | copy | removed, both rows. The distance is `army.rallyInsideWallUnits` of `jobs.json`, and the check of `world/map.json` compares with that value now |
| `map-sites.json` | `interaction` | art | removed. Its two labels are also a source in `world/map.json`, so no text loses its last source |
| `map-sites.json` | `mapResource`, `units`, `pixelsPerUnit`, `plants[].artBase`, `plants[].stockLayers` | art | removed. `world/map.json` owns them, and `CampGuardTests` reads the scale from there |
| `map-sites.json` | `walls[].artBoundsDoNotCollide`, `towers[].artBoundsDoNotCollide` | rule | removed. The note stays in `world/map.json` |
| `map-sites.json` | `reveal`: all but `radiusUnits` | rule | removed, seven members |
| `map-sites.json` | `rules`: `authored`, `variable`, `mandatoryNpcPlatformingGaps`, `designUnit`, `zombiePortal`, `destroyedPortal` | rule | removed |
| `map-sites.json` | `boundaries.wallLoss` | rule | removed |
| `map-sites.json` | `wildlifeZones[].placement`, `retainExisting`, `visibleBorder` | rule | removed |
| `structures.json` | `tiers[]`: `obligationRef`, `material`, `assemblyResource`, `assemblyTierId`, `artResource`, `states`, `frame`, `workAnchor`, `collision.source`, `collision.factionBlocker` | art | removed. The game takes the pictures from `main-buildings.json` and `defenses.json`. The three main tiers keep an empty `collision`, because the reader asks for the object and refuses a shape in it |
| `structures.json` | `tiers[].appearance` | stays | a text of `en.json` has it |
| `structures.json` | `construction`: 13 members | rule | removed. The rules that a reader compares stay |
| `structures.json` | `repair`: 9 members | rule | removed |
| `structures.json` | `appearance`, `assemblyResources` | art | removed |
| `structures.json` | `settings` | stays | `CheckSettings` compares its four texts |
| `towers.json` | `intrinsic.suppliedByPrice`, `intrinsic.partOfTower` | rule | removed |
| `towers.json` | `mainAttachments.attachments[].health` | one value | removed. `shareMainHealth` says it and is read |
| `towers.json` | `resources.mainAssembly`, `resources.defenseAssembly`, `resources.guardPack` | art | removed. `resources.sockets` stays |
| `zombies.json` | `common.skin`, `common.equipmentAppearance` | art | removed. The rig has the tones |
| `zombies.json` | `archetypes[].label` | stays | a text of `en.json` has it |
| `zombie-loot.json` | `generation.continuingSources`, `generation.exceptions` | rule | removed, two lists with two rows each |

No field got a new reader. The only one that is read now and was not read before is `session.participantLimit` (task 1). For no removed field section 12.2 names a value that the code has with another number. The nine fields that plan 11 writes are there with their old values.

### The two files of one computer (task 3)

No code read these fields. The effects, the lights and the sound routes of the game come from `packs/effects-portals.json`, `world/map.json` and `content/audio/events.json`.

| File | Field | Case | What happened |
| --- | --- | --- | --- |
| `presentation.json` | `camera.horizontalUnits` | read now | the width of the view comes from it. It said 80, and the game has shown 32 since section 17.1. It says 32 now |
| `presentation.json` | `camera.smoothingSeconds`, `audio.gameplayConcurrentLimit`, `audio.repeatedEffectLimit` | read now | the numbers in the code are gone |
| `presentation.json` | `camera.aspect`, `clampToMap`, `independentPerPlayer`, `mapRef` | rule | removed |
| `presentation.json` | `minimap`, `preview` | rule | removed. The reveal distance stands in `map-sites.json` |
| `presentation.json` | `ui` | art | removed. The theme has these values, and there are no display settings (U-06) |
| `presentation.json` | `effects` | copy | removed with its 51 profiles, the light of the day and the fire light |
| `presentation.json` | `audio`: all but the two limits | rule, copy | removed with its 30 event rows |
| `local-preferences.json` | `bindings` | read now | the shipped buttons come from it. `Ctrl+Click` is `Ctrl` now and `Shift+Drag` is `Shift`, as in the game |
| `local-preferences.json` | the rows `aim` and `close-panel-menu` | one value | removed. The mouse and Escape cannot be changed |
| `local-preferences.json` | `bindings[].mode`, `rebinding`, `scope`, `hostBalanceOverride` | rule | removed |
| `local-preferences.json` | `display` | rule | removed. There are no display settings |
| `local-preferences.json` | `audio.minimumPercent`, `maximumPercent`, `independent` | one value | removed |
| `local-preferences.json` | `settingsRef` | art | removed |
| both | `fieldDocumentation` | | moved to `schema/fields-session.json` for the fields that stay |

## How the test decides

`ConfigurationFieldTests.Fields_EachHasAnEffect` runs for all 16 files. A field has an effect when one of these is true:

- An object in its place is refused, or another value of the same kind gives another result in the loaded definitions.
- A row of `en.json` has the field in its `sources` and the same text.
- The short table `_screens` in the test names a source file that needs the engine, and this source has the name of the member as a string. The table has one row, `descriptionKey`.

The rows of a list count as one field. A text and a number in the same place count as two.

A removed field that comes back is refused by the data scripts (`RETIRED_FIELDS` in `data-foundation.cjs`, 13 tables and 191 paths after task 2, 15 and 222 after task 3, one negative control each). The game does not refuse it, because of D-06.

## Comparison with START

A scratch class wrote each loaded value and the run hashes of `SavedDaysTests.Play` to a file, at START and after each table. The class is deleted. Both files have 2154 lines. No line is lost, changed or new. Two plays at START gave the same file, and `nightSeconds` 299 instead of 300 changed one value line and all six run lines, so the comparison sees a change.

These six lines are the same in the file of START and in the file after the last table:

| Game time | Hash of the run |
| --- | --- |
| 1500000 | `7f2239a1bc14a5a20e37e21de6b50fe9ecb74bffc267408581f4b5b218d2e991` |
| 1800000 | `8205c1c9b318243b632a21f52a70d0341f2643604afa6da7e90892afb9e3e607` |
| 2400000 | `fa9c7b725d267bbceb69aec5de2182f3d5f82eb35a460fdcfaf93b571ff871d7` |
| 2700000 | `3c7b4d5809136993a44b1ef0528b500322982f172458d9caf9f8f1843297a9d1` |
| 3300000 | `290e66cd326b67538832553ea948b28429d3f8f8da7a79d56735d7f16849920f` |
| 3600000 | `a9cf8201b493d4abd6c13c445888932bf445b370708b340f2e49833a81d7aa4c` |

## Old saves (D-06)

The scratch test `OldFiles_StillLoad` loaded the 17 files of START with the readers of now. The values are the same as with the new files. A run that started with the old files was saved and opened again. It kept the old files byte for byte and played on. 12 of the 17 files differ from the files of now. No reader refuses a removed field, and `compatibility` is unchanged.

## Changed tests, and why

| Test | Change |
| --- | --- |
| `CampHuntTests`, `CampRecruitTests`, `CampReservesTests`, `CampSafetyTests`, `SurvivorsInventoryTests`, `SurvivorsSnapshotTests`, `SurvivorsStashTests`, `SurvivorsSuccessionTests`, `OldLayoutTests` | the argument `playerLimit` of `StartSettings` is gone |
| `PersistenceCopyTable` | the sample names `session.participantLimit` |
| `CampaignTableRuleTests` | the list of fields that nobody reads has only `archetypes.label` |
| `CampGuardTests` | the scale of the pictures comes from `world/map.json`, the check is the same |
| `CampCoherenceTests` | the edit of the copy in `inventory.json` is gone; the edit in `jobs.json` stays |
| `ConfigurationMutation` | got `Show`, which lists the loaded values |
| `generate.test.cjs` of the rig | expects the name key that follows from the id |

## Files outside of `files_modified`

`tests/verification/OldLayoutTests.cs`, `PersistenceCopyTable.cs`, `CampGuardTests.cs` and `CampCoherenceTests.cs`; `tests/scenarios/campaign-headless-lan.cjs`; `tools/character-rig/lib/documents.cjs`; `core/camp/guards/GuardGeometry.cs` and `core/camp/duty/RoleDuty.cs` (comments only). `world.cjs` and `preview.cjs` did not change: they read `world/map.json`, not `map-sites.json`.

## Checks at the end of task 2

| Check | Result |
| --- | --- |
| `basic.strict-build` | PASS, also after the scratch class was deleted |
| The test classes of the plan, with `ConfigurationExampleTests`, `CampWorldCueTests`, `SiteMarkerArtTests`, `FrozenConfigurationTests`, `CampCoherenceTests`, `CampTerritoryTests`, `CampHaulTests` and the scratch class | 414 of 414 passed, 66 s |
| The three `Configuration*` test classes after the scratch class was deleted | 81 of 81 passed |
| Six data scripts | PASS: foundation, items, economy, world, zombies, remaining |
| `building-art/generate.test.cjs` and `character-rig/generate.test.cjs` | **FAIL: 31 of 32 passed, 1 failed** |
| `camp-drivers`, `campaign-drivers` and `survivors-drivers` | 840 of 840 passed |

The failed test is "the generator is deterministic and the game holds its current output", with `RIG_GENERATED_STALE`. `bow.json` and `locomotion-melee.json` store the hashes of `items.json` and `combat.json`. These four lines are the only difference in 37 generated files. The hash chain of task 4 repairs them (U-47). **Run this test again after the chain. It must be green then.**

The world script builds the solution by itself with a limit of 60 seconds. After a change of a table it ran into the limit once. Build first, then run it.

No game window and no scenario was run in tasks 1 and 2.

## For tasks 3 and 4

Written at the end of task 2. All points are done now. The catalog has 925 rows, because the two rows `binding.aim` and `binding.close-panel-menu` are gone.

- Old until the chain of task 4 ran: `docs/content/fields.md`, `packs/text-data.json`, `pack-index.json`, `packs/delivery.json` and every stored hash of a changed table or documentation file. `asset-bindings.cjs --check` fails until then.
- `--author` changes sources in `en.json` and `expanded.json`: the 30 rows `item.IT-xx.name` get `/definitions/<n>/name` instead of `/nameKey`, and the rows of the labels "Corpse" and "Stash" lose the source `map-sites.json /interaction/overlapSample`. No row loses its last source, so tasks 1 and 2 do not change the number of rows.
- `field-notes.json` needs no entry for a removed path.
- None of the changed fields touches `RUN_INVENTORY_BATCH`.

## Decisions without the creator

U-46 to U-49 in `09-DECISIONS.md`.
