# Review round 3: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `1755ca14299706f2bdbedb4df44192b310b8fc44`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Round 3, lane L01: secret, border of the explored ground, errands, saved counters

#### 1. What was read

- Commit `1755ca14299706f2bdbedb4df44192b310b8fc44`, base `c59bb8a3`.
- **Read completely:** `GuardErrand`, `CampaignProjections`, `ExploredGround`, `SpawnRandom`, `ZombieSpawner`, `RunCampaign`, `CampaignChecks`, `SessionOpening`, `SessionRoster`, `FoundationHostAdmission`.
- **Read almost completely:** `UpkeepDuty` (without the last lines, the small helpers `Become`, `Record` and `Find`).
- **Changed part and its surroundings:** `RunCampGuards` (`Fire`), `SnapshotHistoryValidation` (counters, receipts, combat), `CampaignAudit` (head and diff), `core/docs/README.md`, `CampaignData`, `FoundationSession`, `FoundationCoordinator`.
- **Callers outside the lane:** complete `RunCampEquipment`, `CampEquipmentTransfers`, `ReplayRandom`, `ProjectileMark`, `MapIdReader`. In part `RunCampPolicy`, `RoleDuty`, `SideAllocation`, `HaulBoard`, `SessionCommands`, `RunActionDispatch`, `ProtocolFrame`, `CampaignCostTests`.
- **Only the diff, with the setups around it:** the 13 test files of the lane.
- No file of the lane was left out.

Paths below are relative to `src/godot-game/`. "Broken copy" means a copy of the core in my scratch folder with one rule taken out, run against the built tests.

#### 2. Results of round 2

5 accepted, 0 refused.

| Finding | Result | Proof |
| --- | --- | --- |
| R2-L01-01 (P2) | accepted | The short seed is gone from `RunCampaign`, `SpawnRandom`, the save and the audit. Broken copies: the secret cut to 6 digits, and the old 32-bit number put back in front of the hash: 9 tests fail each time. Details in section 4 |
| R2-L02-01 (P3) | accepted | 7 broken copies of the strip rule are all seen: no strip, strip on one side only, terrain mark in the strip, mark without a name, no mark at a known target, each edge of the map. Own shots at a zombie: with its center explored the hit is public, also when it kills; with its center 0.1 u behind the border it is not |
| R2-L03-01 (P3) | accepted | 120 random camps: with the old core 54 guards at their posts could improve at the stash and did not; 51 of them still had not after 600 s more. With the new core there are none. The three scenes of round 2 now give the bat and helmet, 60 arrows and the better bow, and the field backpack |
| R2-L03-02 (P3) | accepted | I took out each of the three rules. Each time exactly the test that was written for it fails |
| R2-L04-01 (P2) | accepted | Own run: a guest sends 12 commands of 10 kinds with the numbers 2^62 and 2^63-1. After each one, and 1 s later, the save loads and gives equal bytes. A rule of the game refused 6 of them with the first number and 8 with the second, so these prove only that a refusal changes nothing. Movement, drawing and bag were accepted with both, attack with the first. Broken copy "check every binding": 2 tests fail. "Check nobody": 2 tests fail |

#### 3. New findings

No P0, P1 or P2. One P3.

##### R3-L01-01 (P3, confirmed): no test proves that a guard who may not leave its post still puts on better gear from its bag

- **Place:** the rule is `core/camp/duty/UpkeepDuty.cs`, the last statement of `Equipment` (`return Worth(...) ? Collect(... inPlace: !here) : null`). The missing case belongs to `tests/verification/GuardErrandTests.cs`.
- **Condition:** a guard stands at its post with better gear in its bag and a free cell. `GuardErrand.MayLeave` is false, because its side is attacked or another guard of the side is away.
- **Why now:** commit `ebd75a7e` split the old single way in two. A guard that may leave changes in place through `Errand` and `Choose`. One that may not leave uses the last statement. The new tests with free cells (`bat` and `bow`, `full: false`) only play the first way.
- **What a test would miss:** I let the last statement give null for a guard at its post. All 1,942 tests of ten class filters pass (`Camp*`, `Warrior*`, `Rally*`, `Assault*`, `Guard*`, `Survivors*`, `Zombie*`, `Haul*`, `Portal*`, `Wave*`), and so do the 409 tests of my 14 classes.
- **Consequence of that fault for a player:** during an attack a guard would keep its nearly broken club, although a metal bat lies in its backpack. Own scene, zombie 90 u away in Attack:

| Core | Side not attacked | Side attacked |
| --- | --- | --- |
| present | bat in hand after 500 ms | bat in hand after 500 ms |
| broken | bat in hand after 500 ms | no bat within 15 s, the zombie is at 67.5 u |

- **Rule:** specification 7.2, "switch to better suitable equipment whenever safe"; the summary of `UpkeepDuty.Equipment`. It is the same kind of gap as R2-L03-02.
- **The code itself is right.** Only the test is missing.
- **Repair:** one test: a guard at its post with a wall, worn clubs, a bat in a backpack with free cells, and an attacker on its side as in `Errand_AttackOnTheWayToGear_SendsTheGuardBack`. It holds the bat within 1 s and does not leave. A second row can use a mate that is on its trip instead of the attacker.

#### 4. Answers to the own questions

**U-96 and U-100: can a guest still find the draw of a zombie that he has not seen?**

- No way found. The host draws 128 random bits (`FoundationCoordinator.cs:86`). The campaign keeps their SHA-256, and each zombie starts from a SHA-256 of that, the wave ID and the place.
- A guest may find the 32-bit start of one zombie. It says nothing about another one, because SHA-256 stands between.
- The two old seeds (wildlife, succession) come from the same secret by a weak hash. Together they tell at most 64 of the 128 bits, so at least 2^64 secrets stay possible. This is a calculation, not an experiment.
- The secret is in no public row and no message: `Hidden_Facts_AreInNoByte` and `Phase08_E164` search for it. The error text is only `RUN_SNAPSHOT_CAMPAIGN_SECRET`; a broken copy that adds the secret to it is seen. The audit file is only in a debug build. I did not search a real log of a game.
- Two keys never give one text. The secret has always 64 digits without `|`, and the place is a number after the last `|`. The wave ID holds kind, day or number, and portal, so it is unique in a run. Broken copies "no place" and "no separator" are seen.

**Why does a step of `retreat-morning` cost 13.1 ms now and 8.3 ms before?**

It is neither the code nor the zombies, but the load of the PC. I built four Release cores and ran the measurement four times with each, in turn:

| `retreat-morning` | Median of a step, 4 runs in ms | Memory of a step in MB |
| --- | --- | --- |
| new code, new zombies | 17.3, 26.6, 20.8, 21.5 | 4.84 to 4.87 |
| old code, new zombies | 19.1, 20.0, 23.2, 19.7 | 4.83 to 4.86 |
| old code, old zombies | 21.5, 23.8, 21.8, 19.6 | 5.01 |
| new code, old zombies | 22.4, 24.7, 28.3, 21.3 | 5.01 to 5.12 |

- The times are high and spread, because others used the PC. They show no order between old and new code. A small difference below about 3 ms cannot be seen in them.
- The memory hardly depends on the load. It follows the zombies and not the code, and the new zombies need a little less. `squad-morning` shows the same: 5.00 with the new ones, 5.16 with the old ones, for both codes.
- `night` uses built zombies and no draw. It costs 1.9 to 4.3 ms with all four cores and 1.11 MB, so its fall from 7.9 to 2.4 ms can only be load.
- By reading: before, an open guard also planned twice (`Worth`, then the stash plan). New is at most one more trial in a step. `CampaignProjections.Open` is not part of a step at all: only `RunProjections` calls `Seen`, for each flying shot and at most 24 marks. I did not measure it alone.

**U-97: does the strip change anything for an honest player?**

- No. A living survivor sees 25 u, so everything up to 24 u from him is open. The picture shows 16 u to each side.
- The hit at a known portal or zombie in the strip stays public and sounds (`BowSoundTests.Arrow_GoneBeforeItsEnd_StillSoundsAtTheTarget`), also when the zombie dies of it (own shot).
- Only an arrow that ends in the ground between 24 u and 25 u has no row. Nobody sees that place.
- At the edge of the map the strip is cut off, and with several explored pieces each has its own strip. Both have tests that fail without the rule.

**`UpkeepDuty.Errand` and `GuardErrand.Choose`**

- *Change in place without end:* no. Each planned change is strictly better, and the decision sets the time. In 480 random camps of 300 s no guard changed more than 6 times.
- *Never again:* no. A failed try waits 20 s and then looks again. The broken copy without the time is seen.
- *Can `TakeTrial` starve a guard?* No. Every guard that takes the trial starts a trip, changes, or waits 20 s. So each step serves another guard.
- *Attack in the middle of a change in place:* there is no middle. The decision and the change happen in the same step.
- *A guard that may not leave:* it changes in place, or waits 20 s. It then looks at the stash when it may leave. This is R3-L01-01: right, but without a test.
- *Trips for nothing:* 27 to 43 of about 590 trips for gear in a run, with the old core 22 and 25 of about 480. I looked at 98 of the new ones: in 80 another guard had taken the item first. The other 18 lasted one step and then nothing was left to take. I assume that it was taken in that same step. More guards want something now. No guard made more than 5 trips.

**U-98: which other number of a save can a guest choose himself?**

- The numbers of his attacks, meals, camp commands, item actions and respawn, the number of the chosen container (it is the number of the action), the end of a sprint, and the aim. All are only compared, and the save asks only for "above 0". The aim is limited to 1e9.
- His name and player ID are limited to the same length by the network as by the save (256 and 128).
- Tried with the highest number: movement, drawing, attack, bag and the refused commands of section 2. Meals, containers and respawn: by reading only.

**Do the changed golden values and setups still prove what the names say?**

Yes. `Phase08_E152` still has living, retreating and dead zombies, flying and ended shots and a waiting defense at its points. The hits before two starts make this independent of the draw. The far place in `CampaignSoundTests` moved from 60 u to 65 u and still proves silence; the near place is the same. `Phase08_E011` still asks both runs for no barrier and walks both ways. The twelve golden zombies fail for each changed draw.

#### 5. Questions and suggestions

- `tests/verification/CampaignCoherenceTests.cs:822-823` says "Two hits 60 s before the last start". It is 40 s now (`_provoked`), and there are also two hits 20 s before the third start. One line to correct.
- An archer with a bow and no arrow anywhere waits at the stash and never puts on the helmet that he carries, and takes no better bow from the stash (12 cases in 120 random camps). `RoleDuty.Decide` answers first with "waiting". This is so in `dev`, too. Is it wanted? The summary of `UpkeepDuty.Equipment` names the waiting ones as if they got a decision.

#### 6. Checks

- Built tests: 14 classes of the lane, 484 of 484 pass. Unchanged copy of the core: 409 of 409, and 1,942 of 1,942 in the wide run.
- 26 broken rules, one at a time: 25 seen, 1 not seen (R3-L01-01).
- 120 random camps with 2 to 13 guards, 300 s each: four runs with the new core (two of them with extra output), two with the old one. No item lost or doubled, every restore gave equal bytes (about 1,409 in each run). The runs are not equal, because the order of the item table changes with each start.
- One of these runs with the old core was not planned: the build had taken the old file from a neighbour folder. I saw it by the checksum, kept the run as a control and repeated it with the right core.
- Cost: 16 runs of the full measurement, section 4.
- Not done: no build of the solution, no `check.cjs`, no engine test, no game, no real network. The 26-minute search for a seed of round 2 was not repeated: the number that it looks for does not exist any more.
- The sources and logs are in `.local/temp/review-round-3/L01-try/`. The copies of the core and all `bin`, `obj` and `out` folders are deleted. No tracked file was changed.

## Round 3, lane L02: Tables, loaders, field reference, schemas, bindings

#### 1. Lane, commit, files

- Commit: `1755ca14299706f2bdbedb4df44192b310b8fc44`. Compared with `c59bb8a3`.
- **Read completely (14):** `CampWorldReader`, `MapIdReader`, `CampaignRules`, `PortalPlaceReader`, `SpitReader`, `ZombieReader`, `CombatDefinitionsReader`, `RunDefinitions`, `CampaignTableExtremesTests`, `CampaignTableLimitsTests`, `CampaignTableNumbers`, `CampaignTableRuleTests`, `MapIdTests`, `campaign-limits.json`.
- **Diff only (3):** `ZombieArchetypeTests.cs`, `tools/README.md`, `data-campaign.cjs` (its lines 1 to 178 also completely; of the rest only the start of each long line, nothing there changed).
- **Checked by script, not read by eye (6):** `fields.md`, `fields-zombies.json`, `pack-index.json`, `compatibility.json`, `delivery.json`, `text-data.json`. All are generated. I compared them with a new run of their generators in memory and looked at single rows of `fields.md`.
- Read as callers: `CampaignFields`, `ArrowLaunch`, `PortalRetaliation`, `StableIdentity` (whole); parts of `CampaignChecks`, `ZombieLootReader`, `PortalReader`, `ProgressionReader`, `RunWorld`, `RunCampGuards`, `RunCampTerritory`, `CampWildlifeResources`, `RunInventoryRules`, `RunDeathAndLoot`, `RunCombatRefill`, `RunCombat`, `ContactSlots`, `SessionRevisions`.

"The experiment" is `.local/temp/review-round-3/L02-try/`, an own console project against the built `KingdomZombies.Core.dll`. `bin` and `obj` are deleted.

#### 2. Results of round 2

| Old ID | Answer | Proof |
| --- | --- | --- |
| R2-L04-02 | accepted | Each named row (`zombie-000001`, a blank, `main`) is refused in all six groups of the map with file, field, value and reason. I also tried 35 other IDs in each of six places: the only ones that load and then break a run are IDs with a control character, and only for a wildlife zone. The finding did not name them: R3-L02-01 |
| R2-L04-03 | accepted | 29.999 is refused and 30 loads. `DearestAttack_TakesTheLowestStaminaOfTheTable` strikes with 30 and not with 29.9 under the heaviest load, so the calculated price is the real one. The bow, the spit, the hands and a recovery of 0 are covered too |
| R2-L04-04 | accepted | Missing, -1 and 1001 are reported as `projectiles.spit.targetRangeUnits` with "from 1 to 1000". 16.5 is reported at `reachUnits` and names the range |
| R2-L04-05 | accepted | Another box is refused at `portals.N.blocker.rect`; the same new box for all six loads. No other single number of the map makes a run fail at its start, except the known edges |
| R2-L04-06 | accepted | With the field reference of `c59bb8a3` the new test class fails 8 of 8. I moved each limit of all 261 numbers by one step, in four directions, and changed each "whole number" mark: the test names every one of the 261 fields each time |

#### 3. New findings

##### R3-L02-01, P3, confirmed: a wildlife zone whose ID holds a control character loads, and then the first step of every run fails

- **Place:** `src/godot-game/core/camp/definitions/MapIdReader.cs:22-31` (`Read`) and `:37-54` (`ReadZones`). Both check the ID only with `RunCamp.ValidId`: not blank and at most 128 characters.
- **Condition:** the `id` of a row of `wildlifeZones` in `map-sites.json` holds a control character, for example a line break or a tab in the middle, U+007F or U+0085.
- **Consequence:** the table loads without a message. The first step throws `RUN_CAMP_INVENTORY`, without file, field or value, and each later step throws again. So no run can be played.
- **Cause:** an animal owns its meat from the first dawn. The place of this meat is an `AnimalBody` with the ID of the animal, and that ID begins with the ID of the zone. `RunInventoryRules.cs:57` checks it with `IsPileId`, which uses `StableIdentity`, and `StableIdentity.cs:48` refuses control characters. The loader uses the weaker rule. The other places of the map with the same characters play, save and load.
- **Rule:** AC-18, U-36, and the comment of the class itself: "An ID that breaks a run or its save is refused here with file, field, value and reason, before a run starts" (`MapIdReader.cs:15-19`). The gap itself is older than this phase (`RunInventoryRules` of the base commit has the same check), like R2-L04-05 was.
- **Steps:** experiment, parts `ids` and `zone`. A normal run from `FoundationSession.CreateFromResources` with one renamed zone:

| Zone ID | Table | Run |
| --- | --- | --- |
| `left.wildlife.1` | loads | plays 1,200 s, 24 animals |
| `left\nwildlife` | loads | throws in step 0 at 0 ms, and again in the next step |
| `left\twildlife` | loads | the same |
| `left\u007Fwildlife`, `left\u0085wildlife` | loads | the same |

- **Test gap:** `MapIdTests.IdThatARunCannotHold_IsRefused` tries only texts of nothing but spaces or a tab, not one inside a word.
- **Repair:** let `MapIdReader.Read` refuse an ID that `StableIdentity` refuses, with the reason "must not hold a control character". Add one row, for example `left\nzone`, to the list of the test. Doing it for all groups is the simplest and refuses no packaged ID.

#### 4. Answers to the own questions

- **Values at and beside each limit.** Each table that loads gives a run that starts, plays, saves and loads, except R3-L02-01 and the known map edges. I tried 33 values for each of the 294 numbers of the map (3,746 of 9,702 loaded and played) and 17 values for each number of `combat.json` (402 of 969). Each refusal of a campaign field names file, field, value and reason. Older map fields (`sourceIndex`, `unlocks`, `requiresDestroyedPortals`, a doubled ID) still give only the field name, as U-31 allows.
- **Do loader, schema, field reference, gates and 17.7 say the same?** Loader, schema and field reference: yes for all 261 numbers of the four campaign tables. The gates compare the packaged values exactly, so they are never looser. Two of their extra rules are not those of the loader: `BLOW_WITHOUT_STAMINA` (`data-campaign.cjs:77`) leaves out the load factor, and `EMPTY_SELECTION` (`:74`) refuses 100 % fists, which the game loads and plays. Neither can pass a wrong packaged table. 17.7 gives rules and not limits, so nothing contradicts.
- **Is a packaged value changed?** No. No file below `game/content/config` changed since `c59bb8a3`.
- **Can a new rule refuse a right table?** The packaged tables are far from each new limit: stamina 100 of at least 30, recovery 12, gravity 11.2, equal blockers. No packaged ID is touched. A gravity between 0 and 0.001 loaded before and is refused now; the reason is right, and 594 arcs with a gravity of 0, 0.001 and 1000 give no error any more.
- **Are the generated files fresh?** Yes. `fields.md`, `fields-zombies.json`, `fields-economy.json`, the texts and the pack index equal their generators, no hash in the delivery or compatibility pack is stale, and `asset-bindings.cjs --check` passes 180 bindings.
- **Does `CampaignTableLimitsTests` really hold the reference to the loader?** Yes for the numbers. A new field without a limit stops the generator (`CAMPAIGN_LIMIT_MISSING`), a missing row breaks the comparison of the keys (`CampaignTableLimitsTests.cs:33`), and a wrong limit is named. A deleted `follows` is noticed for 149 of 150 numbers. The one it misses is `/originDay`, which can only be 1, so nothing is lost. What the test cannot see is a `follows` text that names a wrong value which exists. I compared the texts with the readers and found none that is wrong.
- **`MapIdReader.Owner`.** I compared it with every place where the core composes an ID. IDs that share the world with a place are main, stash, zombies, corpses, piles, dropped arrows and carcasses, and all of them are in it. IDs of people, animals, archers, waves and orders are not in it. Places with such names (`survivor-01`, `left.tower.1.guard-0`, `left.wildlife.1.d1.deer.0`, `assault.left.1` and others) played, saved and loaded. It also refuses some IDs that would be fine: see the first suggestion.

#### 5. Questions and suggestions

1. `Owner` refuses every ID that begins with `run.` or `carcass.` or holds `.drop.`, also `run.wall`, `carcass.hill` and `left.drop.point`. A run never gives these, so the reason in the message is not quite true. Being careful here is fine; "is kept for belongings on the ground" would be exact.
2. The parts of `combat.json` that belong to the campaign (spit, contact limits, arrow gravity) still have the general limits in the field reference, for example 0.000001 to 1,000,000 for `staminaCost`. The list of known tables on the lane page does not name the combat table. The texts of `campaign-limits.json` send an author there.
3. The rule about waves that wait (`PortalReader.CheckCrowd`) has no word in the field reference. A stage with 1,000 regular zombies loads, and one with 1,000 regular and 1,000 retaliation zombies does not. The message of the loader explains it well.
4. By reading: if portal names contain dots in an unlucky way (destroyed `a.b` with source `x`, and destroyed `a` with source `b.x`), two retaliation waves get one ID and the second one does not come (`PortalRetaliation.cs:48`). No normal name does this. I did not try it with two fallen portals.

#### 6. Checks that ran

| Check | Result |
| --- | --- |
| Built tests: `CampaignTableLimitsTests`, `CampaignTableRuleTests`, `CampaignTableExtremesTests`, `MapIdTests`, `ZombieArchetypeTests` | 90 of 90 passed, 31 s |
| `CampaignTableLimitsTests` with the field reference of `c59bb8a3` | 0 of 8 passed, as it should be |
| The same test method with changed references (`mutdoc.cjs`): lowest and highest limit one step down and up, whole-number mark changed | each of the 261 fields named in all five runs; unchanged copy passes 4 of 4 |
| The same with every `follows` deleted | 149 of 150 named; `/originDay` is not |
| Experiment `ids`: 35 IDs in 6 places, 3,200 s of play, four saves loaded | only two rows fail, both R3-L02-01 |
| Experiment `map`, `combat`, `rows` (each row of the map removed, each list empty) | only the known edges fail |
| Experiment `zone`, `fists`, `more` | as described above |
| Gates called directly: `data.foundation`, `data.economy`, `data.zombies`, `data.remaining`, `text.catalog` | all pass |
| `asset-bindings.cjs --check` | pass, 180 bindings |

**Proved:** everything in sections 2 and 3, and every answer with a number. **Only read, not tried:** that the new tests for R2-L04-02 to R2-L04-05 would fail without their repairs (the old code loaded these tables or gave another text), and suggestion 4.

Not done: no build of the solution, no `check.cjs`, no engine, no game, no window. The experiments build their runs in the core, not through the game window. No tracked file changed.

## Lane L03, review round 3

#### 1. Scope

Reviewed commit: `1755ca14299706f2bdbedb4df44192b310b8fc44`. Base of the round: `c59bb8a3`.

- **Read completely:** `campaign-solo.cjs`, `campaign-lan.cjs`, `campaign-window.cjs`, `DrawnZombies.cs`, `CampArtSprite.cs`, `RallyPrompt.cs`, `ViewPlaces.cs`, `MapBody.cs`, `MapWindow.cs`, `FoundationSpectatorPanel.cs`, `InventoryPanePointer.cs`, `FoundationCampWorld.cs`.
- **Read in large part:** `FoundationInventoryWorkspace.cs` lines 1 to 420. The rest was not read.
- **Only the diff:** `EffectLedger.cs`, `game/docs/README.md`, `camp-lan.cjs`, `camp-solo.cjs`, `survivors-lan.cjs`, `survivors-rendered.cjs`, `survivors-solo.cjs`, `campaign-window.test.cjs`, `EffectLedgerTests.cs`, `ViewPlacesTests.cs`.
- **Not opened at all:** no file of the lane.

#### 2. Results of round 2

| Old ID | Answer | How proved |
| --- | --- | --- |
| R2-L06-01 | accepted | Three broken copies of the judges `farSteps` and `carcassLayer` each turn a self-test red. Without the far steps `Heard` is 0 while the judge wants 1 or more. By reading: the layer in the record comes from the real sprite. I did not run the headless row with a broken game |
| R2-L06-02 | accepted | By reading: the comment agrees with the layers in the code (trees -20 and -19, stain 0, stumps, animals and portals above) |
| R2-L08-01 | accepted | Experiment: the old flaky case ran 2,200 times, 1,800 of them in six processes at once. Every time the error was `CAMPAIGN_ROW_LIMIT`. 19 times the wait ended a moment early, which was the old fault. The whole test file ran 75 times in three processes at once, 0 red. Without the limit 3 tests are red, without the last check 5 |
| R2-L08-02 | accepted | Experiment: one heap, mirrored places, a missing figure, invisible figures, y 5000 and x -50 are all refused, the recorded picture passes. The old limit of 60 px turns the self-test red |
| R2-L08-03 | accepted | Experiment: a judge that ignores the request, one that counts every kind of request, and one that allows a squad before the key each turn the self-test red. `RecentReceipts` keeps 8 results, and the row sends no squad request before, so the number stays 0 on a right game |
| R2-L08-04 | accepted | By reading: the comment is right now |

Accepted 6, refused 0.

#### 3. New findings

##### R3-L03-01 (P3): The solo night leaves the player in front of the wall while it evaluates its records, and a slow evaluation kills him

- **Place:** `src/godot-game/tests/scenarios/campaign-solo.cjs:309-319`.
- **Condition:** at 1,541 s of host time the player still stands 3 u in front of the wall. The script then reads and parses all draws of the last 16 s (`drawsSince`), computes `busiestSpan`, `crowdTimes` and `legPace`, and only then walks behind the wall. The game runs on in real time. Several shamblers are then at 32 to 36 u, a few units from him.
- **Consequence:** if this pause is too long, the player dies and the row fails on a right game. The bloater comes at about 1,618 s, so the effects `burst` and `stain` are missing. This depends on the speed of the PC and on the number of pictures.
- **Proved (simulation in the core, not in the game):** with the hits, the archers, the walls and the walk of the row:

| Pause before the walk | Player dead | Lowest health when he starts to walk |
| --- | --- | --- |
| 1.0 to 2.0 s | 0 of 22 variants | 58 |
| 2.5 s | 0 of 6 | 4 |
| 3.0 s | 1 of 6 | dead |
| 3.5 s | 3 of 6 | dead |
| 4.5 s | 4 of 6 | dead |
| 6.0 s | 5 of 8 | dead |

- **Proved (measured with the real `drawsSince` on artificial records of 108 KB, the size that follows from 2.2 GB for the LAN night):** 60 pictures per second need 0.7 s, 240 need 2.6 to 3.0 s. Three other reviewers used the PC at that time.
- **Assumed:** at the normal rate the row passes on this PC, as the dry runs did. The extra run with `KZ_CAMPAIGN_FAST_FRAMES=1`, which `08-SCENARIOS.md:565` orders, allows up to 240 pictures per second. If the game reaches that rate, the pause is at the limit. The game also writes more records during the pause, and the next wait must read them. A run of the row with this setting would prove it.
- **Rule:** a row must not depend on the speed of the PC.
- **Repair:** go behind the wall first and evaluate then. The marks and the draws are in the file, so nothing is lost: move `await behind(BehindWall)` of line 319 to the place right after the `after(...)` of line 309. Take the draw for the error text of line 311 before the walk. `busiestSpan` ends at `CrowdUntil` anyway.

##### R3-L03-02 (P3): The open map jumps to the top when the window changes its size in two pictures in a row

- **Place:** `src/godot-game/game/foundation/campaign/surfaces/MapWindow.cs:40-57`, `MapBody.cs:54-83`.
- **Condition:** the map is open and scrolled, and the player drags the edge of the window. The map scrolls only when its rows do not fit (`MapLayout.Scrolls`), so with long texts or many players.
- **How it happens:** in the first picture the map keeps `place`, builds a new body and stores the place with `ScrollTo`. The body uses it only with its next `Show`. If the size has changed again in the next picture, `Observe` reads `_body.Scrolled` first. That is still 0, because the stored place is not used yet. The body is cleared and the place is lost.
- **Consequence:** the map stands at the top after the drag. Commit `6efda95a` says that the open map keeps its place. One single change, such as maximize, works.
- **Confirmed by reading the order of the calls.** I did not run it in the engine. No test covers `ScrollTo` or `Scrolled`.
- **Assumed:** that a drag changes the view in two pictures in a row. The view follows the shape of the window, so I expect it for nearly every picture.
- **Rule:** the promise of `6efda95a`.
- **Repair:** `internal int Scrolled => _place ?? _scroll.ScrollVertical;` in `MapBody.cs`.

#### 4. Answers to the questions of the lane

- **U-99, spectator card.** Clean. `PlaceCard` runs with every `Draw`, so the card follows each change of the size (`FoundationSpectatorPanel.cs`, `PlaceCard`). In 1280x720 the place is the old one, x 24 and 24 px to the lower edge, and `ViewPlacesTests.cs:37` fixes it. `ViewPlacesTests.cs:51` proves the distance and no overlap with the victory card for other shapes. The transfer notice keeps its fixed x and stays under the hint, as before.
- **`MapWindow` and `ScrollTo`.** A map that was closed starts at the top, and new content keeps the place. Both are right. Two changes of the size in a row lose the place: R3-L03-02.
- **`ClearUnderCard`.** Clean. It only takes away the colour of marked slots (`InventoryPanePointer.cs:218`). It changes no drag, so no item and no slot can be lost, and its cost is small. If the card goes away under a mouse that does not move, the marks come back with the next move.
- **Night rows since U-96.**
  - `campaign.lan.night`: in 25 simulated variants both players had at least three zombies in view in 100 % of the fullest ten seconds, 12 to 14 on average. Nobody died before 1,541 s. The host died in 2 variants after 1,542 s; the row plays no step after that, so this does no harm.
  - `campaign.solo.night`: the crowd is safe, 13 on average, and the documented dry run had 14. The bloater of `left.portal.3` burst in view in every variant in which the player lived. The weak step is R3-L03-01. I did not simulate the pictures of the spit and the splash.
- **`campaign.lan.rally` and `campaign.lan.outcomes`.** By reading I found no step that depends on the zombies of the new draw. In the rally the way out and back must end before the word would go by itself; the judge `wordGone` checks that, so a slow PC makes the row red but never falsely green.
- **`crowdDrawn` and `keyIgnored`.** I found no broken picture that passes. A guest who is more than 30 px late makes the row look again and does not fail it.
- **Self-tests that depend on the speed.** None found: 75 runs in parallel, 0 red.

#### 5. Suggestions

- A small test for `MapBody` or `MapWindow` with two changes of the size would hold R3-L03-02.
- In 08-42 look at the health of the player in the solo night at 1,541 s and at the start of the walk. The record has both.

#### 6. Checks run

| Check | Result |
| --- | --- |
| `node --test campaign-window.test.cjs` | 143 passed, 0 failed |
| The same file 75 times, three processes at once | 0 red |
| `node --test camp-drivers.test.cjs survivors-drivers.test.cjs` | 590 passed, 0 failed |
| Built tests of view places, effects, drawn zombies, rally prompt, outcome pointer, crowd steps | 81 passed, 0 failed |
| 11 broken copies of the judges, changed only in memory | all 11 red; a copy without a real change is green |
| Old flaky case | 2,200 times the right error |
| Night simulation LAN | 25 variants, all with the crowd |
| Night simulation solo | 4 variants of the crowd, 54 runs of the later part with different pauses |
| Reading time of `drawsSince` | see R3-L03-01 |

**Limits of the simulation.** It runs the built core without the game. I put the recruits, the walls and the tower into the state directly instead of buying them. My first LAN simulation showed almost no zombies in view. It was wrong: it had put the warriors with clubs on one side. With the sides of the real row it agrees with the documented numbers. The wall and tower values come from the third tier of the game.

No window, no engine, no `check.cjs`, no build of the solution. No tracked file changed. `bin` and `obj` of my experiments are deleted; their sources are in `.local/temp/review-round-3/L03-try/`.

## Review round 3, lane L04: scenario drivers and test runner

- Reviewed commit: `1755ca14299706f2bdbedb4df44192b310b8fc44`. Base of the round: `c59bb8a3`.
- Real records used: `.local/runs/game-tests/850d6e08-…` (commit `f18a2794`), only read.
- Result: all 7 results of round 2 accepted. No P0, P1 or P2. Four new P3.

#### 1. Files

**Read completely:** `campaign-records.cjs`, `campaign-prohibitions.cjs`, `survivors-packaged.cjs`, `suites.cjs`, `desktop-lock.cjs`, `runner-fixture.cjs`, `windows-input.ps1`, `check.cjs`, and `08-SCENARIOS.md` (not a lane file, needed for question 8).

**All changes since the base and the code around them, not the whole file:** `campaign-headless.cjs`, `campaign-headless-lan.cjs`, `campaign-drivers.test.cjs`, `camp-headless.cjs`, `camp-headless-lan.cjs`, `survivors-headless.cjs`, `scenario-group.cjs`, `runner.test.cjs`, `catalog.cjs`, `catalog.json`, `catalog.test.cjs`, `rendered.cjs`, `engine-defects.md`, `shared-game-tests.md`. Reason: these are long files, and most of their code did not change in this round.

**Compared by script, not read line by line:** the four JSON samples. Each bad sample differs from its good one in exactly one place beside `note`.

#### 2. Results of round 2

| Old ID | Verdict | How proved |
| --- | --- | --- |
| R2-L07-01 (P2) | accepted | Experiment. The real core rules with the real reader and judge, limit of three changed in a private copy. Limit 4: caught 24 of 24. No limit: caught 24 of 24. Right game: passes 114 of 114 timings, and 40 of 40 with frames of 60 and 150 ms |
| R2-L07-02 (P3) | accepted | Experiment. 13 changes put into the real silent part of `retaliation`. 12 are refused, also all leaks of round 2. The 13th was an invented name `left.wildlife.alarm`, which the excuse for animals covers. No such name exists in the game |
| R2-L07-03 (P3) | accepted | Reading. `campaign-headless.cjs:2118` asserts before the hit that nobody knows the portal, `:2130` passes `known: false`, and the places of the whole span are judged |
| R2-L07-04 (P3) | accepted | Reading. The comment stands at `silence` now |
| R2-L09-01 (P2) | accepted | Experiment. The control `repeatability` passed 3 times alone and 4 times in parallel. The refusal needs 0.63 to 0.81 s, the limit was 1 s and is 25 s now. `lan-runner` selects the five rows when `desktop-lock.cjs` changes (test passes) |
| R2-L09-02 (P3) | accepted | Tests and a stopped group. A row without its evidence fails, and a missing end file gives a `NOTE`. See R3-L04-01 for the drivers that were left out |
| R2-L09-03 (P3) | accepted | Reading, and `RunGroups_ResetFailsAndTheCleanupHangs_KeepsTheReason` passes |

#### 3. New findings

##### R3-L04-01 (P3): a stopped inspection group loses every finished row

- **Place:** `src/godot-game/tests/scenarios/campaign-inspection.cjs:89` and `:343`, `camp-inspection.cjs:94` and `:277`, `survivors-inspection.cjs:93` and `:550`.
- **Condition:** the runner stops an inspection group at its time limit after some rows were finished.
- **Consequence:** each row names `inspection-cleanup.json` and `inspection/terminal.json`. Only `close` writes them. The three drivers export no `endFiles`, so every finished row becomes `fail: Scenario evidence missing`. Before `0b09f54a` these rows kept their pass. This concerns 35 rows (18, 11 and 6), and the longest group may need 49 minutes again. The error is on the safe side: no wrong pass.
- **Rule:** `docs/workflow/shared-game-tests.md`, "A finished case of a stopped group": the driver declares files that are written only at the end, and the case still passes.
- **Why no test sees it:** `runner.test.cjs:338` leaves out `-inspection` and `-packaged` without a reason. For `packaged` this is right, because its `close` writes nothing.
- **Proof:** confirmed. I ran the real runner with a stopped group and the real `endFiles` of `campaign-inspection.cjs`, which is `undefined`. The finished row failed because of `inspection/terminal.json`. The other two drivers also export `undefined`. No real inspection window was opened.
- **Repair:** export `endFiles: [/^inspection-cleanup\.json$/, /^terminal\.json$/]` from the three drivers, and let the test check them too.

##### R3-L04-02 (P3): two row allowances break their own rule

- **Place:** `src/godot-game/tests/scenarios/campaign-headless.cjs:28-34`, table "Measured seconds" in `08-SCENARIOS.md:328-336`.
- **Condition:** the full run `850d6e08` measured more than the table says, and the table was not changed.
- **Consequence:** the rule is 1.4 times the slowest measured pass, rounded up to 10 s.

| Row | Table | Measured in `850d6e08` | Allowance now | By the rule |
| --- | --- | --- | --- | --- |
| `defenders` | 36.7 s | 46.7 s | 60 s | 70 s |
| `archetypes` | 189.4 s | 224.8 s | 270 s | 320 s |
| `retaliation` | 38.3 s | 41.0 s | 60 s | 60 s |
| `defeat` | 43.8 s | 46.8 s | 70 s | 70 s |
| `sources` | 86.0 s | 86.6 s | 130 s | 130 s |

  The danger is small when the whole group runs, because only the sum is a limit. A selection of one row has less room than the rule wants. The self-test compares the allowances only with the table, so it stays green.
- **Rule:** the comment above `caseAllowanceMs` and `shared-game-tests.md` ("from the slowest measured full run").
- **Proof:** confirmed from the `durationMs` of the run.
- **Repair:** write the new seconds into the table, set 70 s and 320 s, and change the sum: 2,150 s instead of 2,090 s.

##### R3-L04-03 (P3): the page says that two rows prove both contact limits, but no row proves the limit of six

- **Place:** `08-SCENARIOS.md:85`.
- **Condition:** somebody relies on the page after a change of the limit for structures.
- **Consequence:** `archetypes` only asks for two attackers at one structure (`campaign-headless.cjs:2274`). In the real run at most three struck one structure (`most.structure` is 3). A game without the limit of six would pass this run too. The rule itself is tested: `ZombieTargetTests.Slot_ManyTargetsTogether_KeepsEachLimit`.
- **Rule:** the page must say what a row proves.
- **Proof:** confirmed by the judge and the evidence of the run. I did not play a game without the limit of six.
- **Repair:** say that `defenders` proves the limit of three, that `archetypes` only refuses a seventh attacker if one comes, and that the C# test proves the limit of six.

##### R3-L04-04 (P3): the page still describes the secret of a run as it was before U-100

- **Place:** `08-SCENARIOS.md:121` and `:122`, also `:34` and `:111`.
- **Condition:** somebody reads the page to learn what the search for hidden facts covers.
- **Consequence:** line 121 says that the audit does not have the secret of the draws, so the live search cannot look for it. But the audit writes `campaign.Secret` (`CampaignAudit.cs:34`), the zombies are drawn from exactly this value (`ZombieSpawner.cs:49`), and `searchRun` looks for it in every record of a guest (`campaign-headless-lan.cjs:283` and `:293`). Line 122 still names "the seed of the run", and lines 34 and 111 also say "seed".
- **Rule:** documents describe the current code. Decision U-100.
- **Proof:** confirmed by reading.
- **Repair:** say that the audit has the hash from which the waves come and that the live search looks for it. The text behind the hash is the part that only `CampaignWireTests` can look for.

#### 4. Answers to the questions

1. **U-101: no leak passes that I could make.** I put 11 leaks into real records of guest-1, and `hiddenPlace` refused all of them: a corpse that never comes, a revision that is always ahead, a zombie, a hidden portal, a leak in the last record, a list that is not ahead or is behind, a name in another view or in the header, a pile, and a row that comes one world too late. The right case passes. In the real run lists were ahead in 52 to 803 records per guest, but none of them named anything unknown. If the last record of a right run had such a name, the row would fail. That is possible but did not happen.
2. **The fast judge gives the same answer as the slow one.** I compared `newsSince` with the version of `cd54ee32` on 19,979 broken records (null, text, numbers, empty and nested lists, new and renamed members) and on 17,540 real ones. There was no difference.
3. **The limit of three is really proved, the limit of six is not.** See R2-L07-01 and R3-L04-03. A zombie that dies, a moving target and slow frames came up in the simulated fights. Starved zombies did not: a strike costs 3 to 10 of 100 stamina and 12 come back each second.
4. **The silence rows are safe today.** In the LAN rows all windows of the host are silent. The only news on guests come from what players do themselves outside the silent part. In `retaliation` the next real news comes at 20,277 ms, when a warrior takes something from the open stash. The silent part ends at 18,293 ms. By my reading the start can move by at most one step of 1,000 ms, so about 1 s is left.
5. **`endFiles` is right for all drivers of a game, not for the inspection drivers.** The camp, survivors and campaign drivers, headless and in a window, declare the right names. An older group that ends normally behaves as before. See R3-L04-01 for a stopped one.
6. **The LAN limits are covered by measured times, two headless ones are not.** See R3-L04-02. A game that hangs still ends its row: each wait has its own limit, 15 s in `survivors-headless.cjs:35` and 8 s in the packaged driver. The runner also stops the group.
7. **`survivors-packaged.cjs` still proves what it proved, for all five launches.** The menu before a run is proved by `bootUnmodified`, and the menu after the run is now checked for its process, its nonce and the same profile. The real run `679a8f38` on this commit passes: start in frame 1, walk in frame 8, inventory in frame 129, menu in frame 151.
8. **The pages agree with the code except for R3-L04-02 to R3-L04-04.** The sums 2,090 s and 840 s, the 200 ms in `engine-defects.md`, and the text about end files are right.

#### 5. Suggestions, no findings

- **`retaliation`:** write the reserve of about 1 s before the stash changes into the page. A change of food or weapons in `camp-siege` could make this row red without a leak.
- **`windows-input.ps1`, `Drop-Held`:** a refused `reversal` also contains a release, but only a later release or the end of the driver frees that key. The comment promises a little more than that.

#### 6. Checks

| Check | Result |
| --- | --- |
| `campaign-drivers.test.cjs` | 137 of 137 |
| `campaign-prohibitions.test.cjs` | 19 of 19 |
| `survivors-drivers.test.cjs` | 198 of 198 |
| `camp-drivers.test.cjs` | 392 of 392 |
| `catalog.test.cjs` | 56 of 56 |
| `runner.test.cjs` | 27 of 29. Two `PreparedProject_…` tests failed because `KZ_GODOT` is not set in my shell |
| Fights with a changed limit of three | see R2-L07-01 |
| Silence judge on moved windows of five real rows | see answer 4 |
| Fast against slow judge | no difference |
| Control `repeatability` with its own lock folder | 7 of 7. With the old limit of 1 s it also passed 2 of 2 on this free PC |
| Syntax of `windows-input.ps1` | no error. The script was not run |
| Constants of `farSteps` and `carcassLayer` | agree with `SoundSpace.Audible` (48 u) and `EffectLedger.StainLayer` (0) |
| `git status --short` at the end | clean |

**Assumed, not proved:** that the start of the silent part in `retaliation` never moves by more than one step, and that `Drop-Held` works on a real desktop. I read that script but did not run it, because no window was allowed.

I changed no tracked file and took no desktop lock. The `bin` and `obj` folders of my experiments are deleted. The small scripts are still in `L04-try`.
