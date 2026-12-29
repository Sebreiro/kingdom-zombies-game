# Fields of plan 09-25, START 0ce47de2

This page is the list that U-06 asks for, and the handover between the two agents of plan 09-25. START is the commit before the first change. An old hash is the hash of a file at START.

## State

| Task | State |
| --- | --- |
| 1: `run.json` and the participant limit | done |
| 2: the other 15 shared files | open |
| 3: the two client files | open, for the second agent |
| 4: purposes, ranges and the hash chain | open, for the second agent |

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
| `inventory.json` | `hauling` | copy | removed, 19 members. The game reads `hauling` of `jobs.json`. `economySource` compares the load share and the order of the loot with section 5.5 now, before with this copy |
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
