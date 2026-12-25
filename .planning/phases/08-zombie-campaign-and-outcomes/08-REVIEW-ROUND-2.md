# Review round 2: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `c59bb8a34f224eed86b68946665f4401e7507f48`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Round 2, lane L01: secret of a run, waves, saved campaign, session

#### 1. What was read

- Commit `c59bb8a34f224eed86b68946665f4401e7507f48`.
- **Read completely:** `CampaignChecks`, `RunCampaign`, `PortalDefenders`, `PortalRetaliation`, `RegularWaves`, `WaveLimits`, `ZombieSpawner`, `RunSuccession`, `CampaignProjections`, `RunProjections`, `FoundationSession`, `SessionOpening`, `SessionRoster`, `RunSnapshotCodec` (without the first 30 lines), `SnapshotHistoryValidation`, `SnapshotPopulationValidation`, `FoundationFixtureEntry`, `FoundationGuestReplica`, `FoundationHostAdmission`, `FoundationPublicWorld`.
- **Callers outside the lane:** complete `ReleaseQueue`, `CampaignClock`, `NearestPortals`, `PortalDamage`, `SpawnRandom`, `ReplayRandom`. In part `FoundationCoordinator`, `HostileProjections`, `PortalReader`, `RunCampResources`, `ZombieBelongings`, `LoadoutRolls`.
- **Only the diff:** `FoundationCampInteraction` and `CampAudioPlayer` (one comment each), `world-states.json` (one text), and all 38 test files of the lane.
- **Not read:** `pack-index.json` (generated digests, lane L09).

Paths below are relative to `src/godot-game/`.

#### 2. Results of round 1

13 accepted, 0 refused. "Broken copy" means: a copy of the core in the scratch folder with the repair taken out, run against the built tests. The unchanged copy passed 386 of 386 tests first.

| Finding | Result | Proof |
| --- | --- | --- |
| R1-L01-01 | accepted | The old program `contact 1` and `contact 3` is refused now with `RUN_SNAPSHOT_CAMPAIGN_ZOMBIES`. Broken copy: 2 cases "35 a contact ..." fail |
| R1-L01-02 | accepted | 11 and 256 waves of 1,000 are refused. 10 waves load, and the first step takes 1.0 s. Broken copies: `CampaignChecks_ImpossibleWaves_AreRefused` fails without the limit, `Queue_WithoutRoom_TakesNoWave` fails without the room check of each of the three rules |
| R1-L01-03 | accepted | `issued 999990`: 60 s of play over the last IDs, every save loads. Broken copies without the end of the zombies, of the orders and of the items: one test fails each time |
| R1-L01-04 | accepted | With dusk and dawn in reversed order `Phase08_E017` fails |
| R1-L01-05 | accepted | A ready time of 1e27 is refused. Broken copy: `Slot_StruckTargetInASave_IsChecked` fails |
| R1-L02-01 | accepted | The seed no longer follows from the session ID. With the session ID put back as the source, `CampaignRoot_Seeds_FollowTheSecretAndNotTheSessionId` and `Host_EachRun_HasSeedsThatNobodyCanCompute` fail. The seed can still be found in another way: R2-L01-01 |
| R1-L02-02 | accepted | Broken copy: `Restore_GuestWhoDiedBeforeReady_KeepsTheRun` fails. 100 random runs, in which about half of the guests are not ready, gave 1,912 restores without a refusal |
| R1-L02-03 | accepted | Without the guard in `DawnRetreat.Send`, `Phase08_E123` fails |
| R1-L02-04 | accepted | Without `WhileOpen` in the step, `AfterDefeat_WaitingRespawn_GetsNobody` fails |
| R1-L04-01 | accepted | Without the check against the tables, `Portal_UnknownToTheTables_RefusesTheRun` fails. It has both cases, a changed save and a changed table |
| R1-L04-03 | accepted | The comment names `RunCampClock.ReplayedCycles` and 128 days. The constant is `MaximumEvents / 2` = 128 |
| R1-L10-01 | accepted | It is the same fault as R1-L02-01, same place and same cause |
| R1-L18-01 | accepted | By reading `FoundationFixtureEntry.cs:80-97`. `Hits_HostWithoutASurvivor_AnswerAccessLost` passes, covers both hits and checks that other actions still fail |

#### 3. New findings

##### R2-L01-01 (P2, confirmed): a guest can find the seed of the campaign from the look of the first zombies

- **Place:** `core/campaign/RunCampaign.cs:223` (`SeedOf` turns the secret of 128 bits into 32 bits) and `core/campaign/loadout/SpawnRandom.cs:15` (every zombie of the run follows from this one number, the public form of the wave ID and the index).
- **Condition:** a changed guest client, or a program beside the client, that notes the type and the visible gear of the first zombies. Everything else it needs is public:
  - The zombie ID is in the public row, and it gives the wave and the index: in the first night the odd numbers are left and the even ones right.
  - The wave ID is `wave.regular.<day>.<portal>`, and the weights and the loot tables are in the content.
  - There are only 2^32 seeds, so the program can try them all.
- **Steps:** own program `brute` with the built core.
  1. A run with a random secret from `RandomNumberGenerator`, as the host makes it, played through night 2.
  2. Only `ReadRunPublic()` was read: ID, type, letters of the gear and facing of 11 zombies.
  3. All 2^32 seeds were tried. Exactly one fits: 1840093701. The real `Campaign.Seed` was 1840093701.
  4. With it, type and visible gear of all 24 zombies of night 5 were predicted: 24 of 24 right.
- **Time:** 26 minutes with 10 threads, while other work ran on the PC, with plain code that makes a new `System.Random` for each try. One day has 15 minutes, so the answer comes before night 5 even with this slow program. A table made once before the game would make it much faster (not tried).
- **Consequence:** the guest knows the type and the belongings of every zombie of every later wave: regular waves, defenders and retaliations. So it knows which zombie carries good loot before it exists. It learns no time and no unexplored place, and it can change nothing.
- **Rule:** 08-PLAN-OUTLINE "Never on the wire: seed"; `core/docs/README.md`, "What a guest never gets: the seed"; T-08-118 (high); U-82, whose reason is that a changed guest client must not compute all future zombies.
- **Why the reasoning of U-82 is not enough:** it protects the source of the seed. The seed itself is too short to stay secret while the results of its draws are public.
- **What the tests miss:** `Host_EachRun_HasSeedsThatNobodyCanCompute` only compares with the seeds that follow from the session ID. Its name promises more.
- **About the severity:** by the word of the brief ("hidden facts to a guest") it could be P1, as R1-L02-01 was. I give P2, because the guest needs an own program and long work for it, and T-08-35 accepts guessable rolls as low. The orchestrator may change it.
- **Correction:** keep the long secret in the campaign and in the save instead of the 32-bit seed, and take the start of each stream from a real hash (for example SHA-256) of secret, wave ID and index. One found stream then says nothing about another one. This changes the saved format and the fixed digests of tests; no player has a save yet. The other way is a decision entry that accepts this risk by name and corrects the two sentences in the README and the name of the test.
- **Same form, not tried:** the seeds of the wildlife (`core/camp/resources/RunCampResources.cs:21`) and of the succession (`core/population/RunSuccession.cs:12`) also have 32 bits. Both are older than this phase.

There is no other finding.

#### 4. Questions

##### Own questions of the lane

1. **Can a guest still compute the seed?** Not from the session ID, times, messages, saved files or error texts: the secret goes from `FoundationCoordinator.cs:86` only into the core, and `Hidden_Facts_AreInNoByte` searches every message for the secret and the three seeds. From the look of the zombies: yes, R2-L01-01. The delay of the defenders is a table value and not drawn. When a retaliation comes also needs no seed.
2. **Is the secret real, and does a run go on equally?**
   - It comes from `RandomNumberGenerator.GetHexString(32)`, new for each `Start`. A coordinator can start only once (`RequireFresh`), so a new run always gets a new secret.
   - The secret is not saved. The three seeds are, and that is enough: 1,912 restores gave equal bytes, and the runs went on equally.
3. **Can a wave be dropped or be late for lack of room?**
   - Not with tables that the loader accepts. `PortalReader.CheckCrowd` refuses a cooldown below the release time and every table whose `WaveLimits.Highest` is above 256 waves or 10,000 zombies.
   - I tested the queue rule of `Highest` with 120,000 random queues against a model of one portal: the bound was reached and never passed. The packaged tables give 18 waves and 468 zombies.
   - Only a run saved with other tables can lose a wave. Then the player sees nothing, the wave does not come. The comment of `HasRoom` says this.
4. **Can a save of the game be refused by the new checks?**
   - None found. The 100 random runs had joins, guests who were never ready, deaths, 45 defeats (35 of them after a victory) and 1,912 restores.
   - Long runs: all counters stop at the limit that the check accepts (`WaveLimits.cs:25`, `ZombieSpawner.cs:93`, `RallyActions.cs:48`).
   - Ready times: every cooldown comes from a table with at most 600 s, the same number as in `ValidReady`.
5. **Do the test files with `secret:` only pass the argument?** Yes for the mechanical ones. Each passes the text that gave the old seeds. Expectations changed only in these files, all for a named reason:
   - `CampaignRootTests`: seeds, and 39 zombies for each wave instead of the highest number in the test of 256 waves, because of the new limit.
   - `CampaignWireTests`: arrows on unexplored ground (U-83).
   - `CampaignHudTests`: one more member of the crowd report (`Heard`).
   - `CampaignFixtureTests`: a stash without gear for the guards (U-84).
   - `CampaignClockTests`, `CampVictoryTests`, `CampDefeatTests`, `CampaignCostTests`: only stronger checks.

##### Common questions, where the files touch them

- **Can a test pass without its case?** Not the new ones that I broke: 15 of 15 broken rules were found.
- **Hidden facts for a guest?** R2-L01-01.
- **Restored run?** Goes on equally, see above.
- **Wrong comment or page?** The two sentences in R2-L01-01. The numbers in the comment of `WaveLimits` are right.

#### 5. High threats

| Threat | Code | Test that fails without it |
| --- | --- | --- |
| T-08-26 forged waves, portals, zombies | `CampaignChecks.Validate` | `Malformed_CampaignPart_IsRefusedWhole`, `Portal_UnknownToTheTables_RefusesTheRun` (both seen to fail) |
| T-08-27 forged counts | `CampaignChecks.ValidateWaves` with `WaveLimits.MaximumWaiting` | `CampaignChecks_ImpossibleWaves_AreRefused` (seen to fail) |
| T-08-72 exception in a step | `CampaignChecks.ValidatePortals` | `Portal_UnknownToTheTables_RefusesTheRun` (seen to fail) |
| T-08-97 commands after the defeat | `FoundationSession.AddParticipant`, `RunSuccession.WhileOpen` | `AfterDefeat_WaitingRespawn_GetsNobody` (seen to fail), `Phase08_E121` (not broken again) |
| T-08-118 hidden waves and seed | The projections, and the secret of the run | `Hidden_Facts_AreInNoByte` for the messages. Not complete for the seed: R2-L01-01 |
| T-08-161 changed snapshot | `RunSnapshotCodec.Decode` checks a candidate before it is installed | `Malformed_CampaignPart_IsRefusedWhole` |

#### 6. Questions and suggestions

- `FoundationHostAdmission.Availability` has the number 4 for "Full", while `HasPlace` reads `PlayerLimit`. Today both are the same.
- The list of waves in a save may still hold a wave that should have started long ago. With the new limit it only gives up to 10,000 zombies in one step, and the steps after it take 0.7 s. This needs a changed save.

- When all survivors are taken or dead, a guest who joins by address reads "Full: this session already has four participants", although it has fewer (`FoundationHostAdmission.cs`, `Reserve`). The session list now says "Unavailable" for this case. The text is older than this round.

#### 7. Checks

- Built tests: `CampaignFixtureTests`, `CampaignConvergenceTests`, `FoundationLanAdmissionTests`, `SurvivorsSuccessionTests`, `CampaignRootTests`, `CampaignWireTests`: 135 of 135 pass.
- Copy of the core, unchanged: 386 of 386 in 9 classes. Then 15 broken rules, one at a time: each was found by at least one test.
- Programs of round 1 again: `contact`, `issued`, `mass`, `hold`, `long`, `cross`, `struck` (150 restores in a fight, equal bytes).
- Random change of saves: 12,844 changes, 2,469 loaded and were played for 0 to 60,000 ms. No step threw and no own save was refused. The time limit of 420 s ended it before the third start ("retreat"), and it changed one value at a time.
- Random sessions: 100 runs, no fault.
- `brute`: result in R2-L01-01.
- Not done: no engine test, no game, no real network, no `check.cjs`. The client files were only read.
- The sources of the programs are in `.local/temp/review-round-2/L01-try/`. The copy of the core and all `bin` and `obj` folders are deleted. No tracked file was changed.

## Round 2, lane L02: strike places, reach, arrows and aims

#### 1. Scope

- Commit `c59bb8a34f224eed86b68946665f4401e7507f48`. The worktree stood at `f82525ca`, which changes only `.planning/`.
- Read completely: the 8 production files of the lane. Also, as callers: `ZombieStrikes.cs`, `CampActionPhase.cs`, `SideAllocation.cs`, `CampaignProjections.cs`, `ExploredGround.cs`, `PortalDamage.cs`, `RunTrajectoryContact.cs`, `ProjectileArrow.cs`, `SnapshotCombatRecords.cs`, `StuckArrows.cs`. In parts: `RoleDuty`, `AssaultDuty`, `RunCampGuards.Fire`, `RunProjections`, `SnapshotPopulationValidation`, `SnapshotHistoryValidation`, `RunBowDraw`, `SoundBows`.
- Test files, only the diff: `BowSoundTests`, `FarCrowdTests`, `SpitAndAcidTests`, `SurvivorsBowTests`, `SurvivorsMeleeTests`, `TrajectoryTests`, `ZombieAmmunitionTests`, `ZombieRetreatTests`. In `FarCrowdTests`, `SpitAndAcidTests`, `SurvivorsMeleeTests` and `ZombieRetreatTests` the change is only `secret:`.
- `ZombieTargetTests`: the diff and lines 780 to 960, not the whole file (1,899 lines).
- Files not read at all: none.

#### 2. Results of round 1

"Broken copy" means a copy of the core with one rule broken, run with the built tests. The unchanged copy passed all 426 tests.

| Old ID | Answer | Proof |
| --- | --- | --- |
| R1-L05-01 | accepted | 120 random starts of my own (16 zombies of 7 types, some tired, some with a weapon that breaks, 3 people, one of them walks, runs and jumps, a wall that can fall, 215 deaths): never more than 3 at a person or 6 at a structure. The class of round 1 put back: 7 test cases fail, among them the two new tests about a person who moves away |
| R1-L05-02 | accepted | Same runs: a zombie that is ready, can pay and has a person with a free place in reach waits at most one step (16 ms). Broken copies: a cooling zombie gets pairs again (6 tests fail), a tired zombie takes a place (1 fails), the wait keeps `StruckId` (1 fails) |
| R1-L06-02 | accepted | 59,520 launches with aims from 1e-300 to 1e9 subunits away, 3 speeds, 4 gravities: right speed and no error in the flight. Each of the three parts of the repair taken out alone makes at least one test fail |
| R1-L09-02 | accepted | `Reaches` always true: 6 tests fail. Without the rule for civilians: 1 fails. The border is the one of `PickTarget` |
| R1-L10-02 | accepted, with a rest: R2-L02-01 | The ID and the place of the impact are gone from the public data. Without the portal rule in `Seen(mark)`: 1 test fails |
| R1-L10-03 | accepted, with the same rest: R2-L02-01 | Beyond the border the arrow has no row. With the old rule: 3 tests fail. In the last 1 u before the border the described condition still exists |
| R1-L08-01 | accepted | `mark > 0` instead of `mark > campaign.LastMark`: `Phase08_E099` fails now |

#### 3. New finding

##### R2-L02-01 (P3, confirmed): in the last 1 u of explored ground an arrow still tells of a hidden portal or zombie (rest of R1-L10-02 and R1-L10-03)

- **Place:** `src/godot-game/core/projections/CampaignProjections.cs:87-100` (both `Seen`), with the wrong promise in `src/godot-game/tests/verification/CampaignWireTests.cs:325-328`.
- **Condition:** the front of a hit box is on explored ground, but its center is not. For a portal the front is 1 u before the center (survivor more than 24 u and at most 25 u from the center). For a zombie it is 0.25 u.
- **What happens at a portal:** the arrow has a row until one step before the front, because it is over explored ground. Then row and impact are both missing, although the next place of the flight is explored too. A flight that hits nothing never ends like this.
- **What happens at a zombie:** the impact has a row with the kind `Survivor` and no target ID, while `Hostiles` has no row. So it says directly that a hidden zombie stands there.
- **Confirmed** with the built core, steps of 16 ms and the public world:

| Shot | Explored up to | Last row of the arrow | Next place | Impact | Portals / zombies |
| --- | --- | --- | --- | --- | --- |
| from 74,900 | 98,900 | X 98,738 | 99,122, unexplored, tells nothing | none | none |
| from 75,300 | 99,300 | X 98,753, Y 2,996 | 99,138, **explored** | none | none |
| from 75,800 | 99,800 | X 98,677, Y 7,217 | 99,035, **explored** | none | none |
| from 60,000 at a zombie | 84,000 | X 83,846 | | X 83,884, `Survivor`, `TargetId` null | none |

- **Consequence:** a changed client learns that a portal or a zombie stands there, and where to about 0.4 u. An ordinary player sees nothing: the strip is about 24 u away and the picture shows 16 u to each side. The strip is at most 1 u wide, so P3.
- **Rule:** section 17.7 ("unexplored ground hides portals and enemies"), AC-51 ("immediately below ... the reveal boundary"). U-83 decides that a hit on a portal is public only when the portal is. Its reason, that an arrow then ends at the border, does not hold in this strip.
- **Why no test sees it:** `Arrow_AtAPortal_TellsNothingAboutAHiddenOne` runs this case (75,999), but it only checks that no impact has a row. Its comment says "nothing says that it hit something", which is wrong there. `Spits_AndImpacts_AreSplitAndFiltered` expects the nameless impact (row 7).
- **Possible repair (not tried):** let a shot and its end be public only where the ground is explored 1 u further on both sides too (`Visible(x - 1000)` and `Visible(x + 1000)`, the half width of the widest hit box). Then every arrow ends for the viewer 1 u before the border, with or without a hidden target. Known portals keep their impacts, because their center is explored. Row 7 of the older test changes. Add a test that compares the last row with a flight that hits nothing. If this is not worth it, say so in U-83 and correct the comment of the test.

#### 4. Own questions

- **Limits and starvation.** They hold while targets and zombies move, die, turn away or get tired (section 2). `ContactSlots.cs:72-80` counts each cooling zombie at what it struck, and `:106-109` removes the tired ones. No place stays for ever: it ends with `AttackAvailableAt`, a dead zombie holds none, a shot and the wait clear `StruckId`, and a save cannot have a ready time later than 600 s from now (`SnapshotPopulationValidation.cs:154`, `:168`).
- **Order and restore.** `Compare` (`ContactSlots.cs:117`) orders every pair of zombie and target completely, and the counts do not depend on an order. This is by reading; I did not shuffle a collection. 40 pairs of equal runs, one of them restored every 7 steps, had equal bytes after each of 150 steps.
- **An arrow over the border.** It disappears without a sound and leaves no arrow in the ground (`StuckArrows.cs`, `SoundBows.Fly`, test `Arrow_GoneWithoutAnEnd_IsSilent`). Beyond the border nothing tells a hidden fact. In the last 1 u before it something does: R2-L02-01.
- **Reach of a melee warrior.** `CampActionPhase.cs:99-104` takes the longest usable weapon or the fists, on both sides and with the height. Reaches from the table are pinned at 1.1, 1.4 and 1.6 u. Portals keep their own rule in `AssaultDuty.Attack`. A warrior never strikes a barrier; terrain between him and a zombie still makes him strike the air, as in `dev`.
- **Aims.** Straight up, straight down, almost upright, zero length and 1e9 away are safe, also from a guest and in a save (`Attack_WildAimOfAGuest_NeverStopsTheRun`, `Restore_WildProjectile_NeverStopsTheRun`). Not a number, infinity and more than 1e9 are refused by `CombatAim.Valid` or by the reader of the request.

#### 5. High threats

| Threat | Code | Test that fails without it |
| --- | --- | --- |
| T-08-103, an exception in the step | `ArrowLaunch.Share` and `Upright`, `Trajectory.After` | `Launch_AlmostVertical_IsStraight`, `Enters_AlmostNoSpeedOrFall_StaysInRange`, `Restore_WildProjectile_NeverStopsTheRun` |
| T-08-103, the last projectile number | `RunProjectiles.LaunchFrom`, `RunCampGuards.Fire`, `PrepareBow`, `PrepareSpit` | `LastItemNumber_StopsTheZombiesAndNotTheRun` (for `LaunchFrom`; I did not break the others) |

`Attack_WildAimOfAGuest_NeverStopsTheRun` stays green when only one part of the aim repair is taken out, because launch and flight protect the run independently. That is no gap: the tests above see each part.

#### 6. Questions and suggestions

- `LaunchFrom` checks the last projectile number, and its only caller `RunCampGuards.Fire` checks it already. One of the two is enough.
- A warrior with a bat and a knife stops at the reach of the bat. The knife then misses and still costs its stamina until the zombie comes closer. This is as in `dev`, and a test pins it. Is it wanted?
- U-92 (c) says that an arrow can appear again only over a gap between two explored areas. By reading, it also happens when somebody explores the ground under an arrow that is still in the air. The sound is just as harmless there.
- A table with a gravity above 0 but near 1e-22 passes the reader, and `Arc` then divides by zero. The packaged table is far from that.

#### 7. Checks that I ran

| Check | Result |
| --- | --- |
| Unchanged copy of the core with 14 test classes | 426 passed |
| 14 broken rules, one at a time | all 14 seen by at least one test |
| The last one, `LaunchFrom` without its number check | not seen by my first two choices of classes, then seen by `CampaignCoherenceTests` |
| Own project: 120 random starts of 250 steps | no limit broken, longest wait 16 ms |
| Own project: 40 pairs of runs with restores | all equal |
| Own project: 59,520 launches | no error |
| Own project: public world of shots at the border | R2-L02-01 |

Not run: the engine, a game window, `check.cjs`, `CampaignCostTests`. My scripts are in `.local/temp/review-round-2/L02-try/` and `L02-probe/`; the copy of the core, `bin` and `obj` are deleted. No tracked file changed.

## Review round 2, lane L03: errands of the guards, hauling, squads, containers

Paths start at `src/godot-game/`, unless they start with `.planning/` or `specs/`.

#### 1. Scope

- Commit `c59bb8a34f224eed86b68946665f4401e7507f48`. The worktree stood at `f82525ca`, which changes only `.planning/`.
- **Read completely (16):** `CampActionPhase`, `RunCampEquipment`, `RunCampPayment`, `GuardErrand`, `HaulBoard`, `RoleDuty`, `UpkeepDuty`, `AssaultProgress`, `RallyActions`, `RallyOffer`, `InventoryBatch`, `ItemIndex`, `RunInventoryRules` (from line 30), `CampEquipmentTransfers` (caller), `ContainerDepthTests`, `GuardErrandTests`.
- **Read only the diff and the code around it (20):**
  - Production: `RunCamp`, `RunCampResources`, `GatherDuty` and `RunInventory`. Only a renamed argument, a comment or one new property changed there.
  - Tests: `AssaultReturnTests`, `CampFixtureTests`, `CampHaulTests`, `CampHuntTests`, `CampRecruitTests`, `CampRefillTests`, `CampReservesTests`, `CampRolesTests`, `CampSafetyTests`, `CampSeamTests`, `HaulPlanTests`, `RallyOrderTests`, `ReleaseQueueTests`, `WarriorAllocationTests`, `WarriorHaulTests`. Also `CampaignCostTests` (R1-L07-03).
- **Not read:** none of the 34 files.
- Callers read: `RunCampPolicy`, `RunCampSupplies`, `RunCampSafety`, `HaulDuty`, `SideAllocation`, `SideAttacks`, `AssaultDuty`, and parts of `RunCombat`, `RunStash`, `RunSavedLayout`, `RunCampPeople`, `SessionRevisions`, `RallyText`.

#### 2. Results of round 1

"Seen" means: I put the fault back into a private copy of the core, and the real built tests failed.

| Old ID | Answer | Proof |
| --- | --- | --- |
| R1-L07-01 | accepted | The number of items ends the walk (`RunInventoryRules.cs:243-257`). Without it the tests run into my limit of 240 s. A limit that is one too low is seen by 10 tests |
| R1-L07-02 | accepted | All five broken lines are seen: repeated ID, ID 0 or below, ID not given out, saved limit in `ValidContainerDepth`, saved limit in `FitsNewCarried` |
| R1-L07-03 | accepted | A board that compares only the number of items is seen by `CampaignCost_HaulBoard_FollowsEachChangeOfTheBundle` |
| R1-L08-02 | accepted | Seen by `Newcomer_WhileASquadIsOut_GoesToTheEmptySide` |
| R1-L08-03 | accepted | Seen by `Member_WithANewJob_LeavesTheOrder` |
| R1-L08-04 | accepted | The comment names the squad. A search for `Charge` finds six callers, all covered by the list |
| R1-L09-01 | accepted, with a gap | The described scenes work, with and without walls: 14 tests fail without the errand. One group of guards still never goes: R2-L03-01. Some rules of the errand have no test: R2-L03-02 |
| R1-L14-01 | accepted | The old count is seen by `Phase08_E108`, a fight that counts as home by `FightInsideTheBorder_IsNotBack`. Random runs found no wrong number (section 7) |

Accepted 8, refused 0.

#### 3. New findings

No P0, P1 or P2. Two P3.

##### R2-L03-01 (P3, confirmed): a guard with better gear in its bag that it cannot put on in place never goes to the stash (gap in the repair of R1-L09-01)

- **Place:** `core/camp/duty/UpkeepDuty.cs:168-174` (`Equipment`). `Worth` only asks whether a plan over the carried gear exists, not whether it can work. The code returns there, so `Errand` at line 178 is never reached.
- **Condition:** a guard away from the stash carries something better than what it wears, and it has no free cell for the old item. Examples: a better weapon or bow in a full backpack, or a field backpack inside the small one. The small one fits nowhere in the clothes, so this happens also when the bag holds nothing else.
- **How it gets there:** cargo does not count here, so this is gear that a player left: a player controlled the warrior, put the item into the bag and then left or lost control.
- **What happens:** every 20 s the guard plans the change in place (Stage 1), the change fails, the 20 s start again. It never looks at the stash.
- **Consequence:** it takes no better gear, no arrows and no food reserve. An archer goes only when it has no arrow at all (`EssentialRestocking`). At the stash the same change would work, because the old item goes into the stash there.
- **Rule:** specification 7.2, "switch to better suitable equipment whenever safe" and "Reserve ... 60 for a warrior archer"; U-84.
- **Confirmed** with my own project against the built core, one guard, no walls, no zombie:

| Guard | In the stash | Result |
| --- | --- | --- |
| Clubs in hand, metal bat in a backpack with free cells | helmet | wears bat and helmet |
| The same, backpack and clothes full | helmet | after 300 s still the clubs, no helmet, never left its post |
| Archer, 5 arrows, better bow in a backpack with free cells | 120 arrows | 60 arrows, better bow |
| The same, backpack and clothes full | 120 arrows | after 600 s still 5 arrows and the worn bow, no trip |
| Archer, 5 arrows, field backpack in its small one, nothing else added | 120 arrows | after 600 s still 5 arrows, no trip |

- **Second sign:** in 120 random camps, 83 guards could have improved at the stash after 300 s and still had a plan over carried gear.
- **Severity:** P3, because it needs gear that a player left and the arrows are filled at 0. The orchestrator can raise it: the rule is the one of R1-L09-01.
- **Repair:** decide in place only when the change really works (try it like `GuardErrand.Fits`, with `atStash: false`). Otherwise go on to the errand. There, also count a carried change that works only at the stash; now `Choose` keeps only items that lie in the stash. Keep the wait of 20 s after a failed try, because each try checks the inventory. Tests: rows 2, 4 and 5 of the table.

##### R2-L03-02 (P3, confirmed): three rules of the errand have no test

- **Place:** the missing cases belong to `tests/verification/GuardErrandTests.cs`.
- **Proof:** I broke one rule at a time. All 1,910 tests of ten class filters pass each time (`Camp*`, `Warrior*`, `Rally*`, `Assault*`, `Guard*`, `Survivors*`, `Zombie*`, `Haul*`, `Portal*`, `Wave*`).

| Broken rule | Fault that stays unseen |
| --- | --- |
| The wait after a refused look (`UpkeepDuty.cs:406`) | The first guard without room uses the one trial of `HaulBoard.TakeTrial` in every step, so no other guard ever gets a turn. My scene: the second guard has 0 berries after 120 s instead of 3 |
| A warrior under player control does not count as away (`GuardErrand.cs:34`) | A player takes over a warrior on its trip. The record of the trip stays, so no other guard of this side leaves. My scene: the second guard has no bat after 14 s; with the rule it has one |
| An attack ends a trip for gear (`UpkeepDuty.cs:145`) | The guard walks on to the stash while zombies attack its side. Only the trip for arrows is tested. I did not play a scene for this one |

- **Rule:** U-84 ("Only while ... his side is not attacked, and at most one guard of a side at a time"); the summaries of `GuardErrand.MayLeave`, `Choose` and `GoesOn`.
- **Repair:** one test for each row. The code itself is right in all three.

#### 4. Answers to the own questions

**`GuardErrand` and `TakeTrial`**

- *Order and starvation:* the guards take turns in ID order, one look in each step (`HaulBoard.cs:70-75`). A refused guard waits 20 s, so the next one gets its turn. Only the guards of R2-L03-01 never get one.
- *A post without a guard during a night:* possible, and U-84 allows it. A side with one guard is empty during its trip. The trip ends when a zombie in Attack stands on explored ground of the side (`SideAttacks`). More than one warrior can be away for urgent trips, for example several archers without arrows.
- *An errand at dusk:* it goes on. The rule for nightfall does not name these trips (`RunCampPolicy.cs:378-381`), and the stash is inside.
- *Death on the way:* the dead one is not in `Ordinary()`, so it blocks nobody. Its belongings stay with the body, because items move only at the stash.
- *Two guards for one item:* on one side only one goes. On two sides both can go, and the second one comes back with nothing. In my random runs 18 of 577 trips brought nothing. The examples that I read fit this cause.
- *Full stash:* the trip starts only when the exchange works in a trial (`GuardErrand.Fits`). *Empty stash:* nothing is wanted and nobody goes.

**Can an item be lost or doubled?** No case found. The quantity of each kind was equal before and after in all 120 random camps, without animal bodies, and 1,407 restores gave equal bytes. A squad member keeps its items and its cargo list (`AssaultProgress.Record`). A new job first brings cargo and old gear to the stash (`RoleDuty.CargoFirst`).

**Cost of a step:** yes, a guard with an open interval that finds nothing looks again in every step, because only a start or a refusal sets the time. That look compares at most two items of each kind (`ItemIndex.BestInStash`). The dear part, the trial with a check of the whole inventory, happens once in a step at most. The commit names about 1 ms for 70 guards; I did not measure it.

**Squad count "Returning":** right in each case.

- A member who dies, gets a player or a new job leaves the order (`AssaultProgress.Leave`) and with it the count.
- One who arrives is no longer counted. One who fights inside the border is counted, as `Close` also waits for it.
- When a wall falls, the present border counts.
- The number can be 0 while the order is open only in the root of a command. `RallyText.Action` has its own text for that.

**Changed tests of `dev`:** all four files are named, and none is weaker.

- `CampRefillTests`: U-85. It now also checks the health of the target.
- `CampRolesTests`: U-84. Only the setup changed.
- `CampFixtureTests`: U-83. Only the setup changed.
- `CampSeamTests`: U-93. The place of the portals moved into the check above.

**Common questions:** no hidden fact goes to a guest from these files. A restored run goes on the same (`Errand_NextTrip_WaitsForTheInterval` compares the bytes in each step, also my random runs). I found no wrong comment that misleads.

#### 5. High threats

| Threat | Code | Test |
| --- | --- | --- |
| T-08-91, old price or target, repeated send | `RallyActions.cs:42-51`; one receipt for a sequence in `SessionCommands` | E101, E104, E106, `Refusal_EveryReason_CostsNothing` |
| T-08-92, order from afar | `RallyActions.Reaches`, before every other reason | E102, `Refusal_EveryReason_CostsNothing` |
| T-08-93, two players pay | One publication under the lock; `RallyOffer.Status` gives `SquadOut` | E107 |
| T-08-106, late recall | `RallyActions.Recall` compares the order ID; numbers only grow | E113 |

The repairs did not touch the first four checks. The only new line is the refusal at the highest order number. `CampaignCoherenceTests.HighestNumbers_AreGivenOutAndTheRunGoesOn` fails without it. I did not break the four checks again; round 1 did.

#### 6. Questions and suggestions

- **A condition without effect:** `GuardErrand.GoesOn` allows a hungry warrior to go on for food (`GuardErrand.cs:82`). `NecessaryFood` runs before it and already keeps this trip (`UpkeepDuty.cs:56-62`; the order stands in `jobs.json:216-221`). Without the condition all 1,910 tests pass. It can go, or the comment can name the other rule.
- **The trial for arrows** (`Fits` for `RunCombatRefill.ArrowItem`) can hardly say no: with less than 30 arrows the stack in the hand always has room. No repair needed.
- **`ItemIndex.BestInStash`:** "Any other item of the kind is never better" is not true when a save has backpacks of one kind with two sizes (`RunSavedLayout`). This needs a changed item table and saved runs, so it is a point for Phase 9.
- **A lone guard at night:** the creator may want that the only guard of a side stays at its post after dusk unless it lacks something urgent. U-84 does not mention it.
- **Table in `08-REVIEW.md`:** the row for `CampRefillTests` speaks of a melee warrior at 15 u. The test has an archer that lost its bow and strikes with its fists.

#### 7. Checks

| Check | Result |
| --- | --- |
| 15 test classes against an unchanged copy of the core | 360 passed |
| 37 broken rules, one at a time (some only against the classes that touch them) | 28 seen, 9 not seen |
| 7 of these 9 again with 1,910 tests | 2 seen: "idle at the stash counts as away" (by `CampaignCoherenceTests`) and the highest order number. 5 not seen: the three of R2-L03-02, the condition for the hungry warrior, and "missing essentials go on during an attack" (I did not find out what a player would notice) |
| The rest | "A civilian counts" changes nothing, because a civilian has no side. "Arrows always fit" see section 6, not run again |
| 120 random camps, 2 to 13 guards, 300 s each, random gear, bags and stash, half of them with walls | No item lost or doubled, 1,407 restores equal, no guard with more than 5 trips, 18 of 577 trips without a result |
| 2 random runs of 8 game minutes with squads, joins, deaths, job changes and recalls | The number on the way was right in every root; 17 returns ended, 31 restores equal |
| Scenes of the two findings | Results in section 3 |

- Not done: no build of the solution, no `check.cjs`, no game, no engine test, no measurement of a step.
- Scripts and logs: `.local/temp/review-round-2/L03-try/` (`mutate.cjs`, `wide.cjs`, `fuzz/`, `fuzz2/`, `gap/`, `mut.txt`, `wide.txt`, `fuzz.txt`). The copy of the core, `bin` and `obj` are deleted; `mk.cjs` makes the copy again. No tracked file changed.

## Round 2, lane L04: Tables, their loaders, saved counters

#### 1. Lane, commit, files

- Commit: `c59bb8a34f224eed86b68946665f4401e7507f48`. Compared with `8bea977d`.
- **Read completely (16):** `CampWorldReader`, `RunCampDefinitions`, `CampTerritoryRecords`, `CampaignFields`, `CampaignRules`, `PortalPlaceReader`, `PortalReader`, `ProgressionReader`, `SpitReader`, `ZombieLootReader`, `ZombieReader`, `CombatDefinitionsReader`, `RunDefinitions`, `CampaignTableExtremesTests`, `CampaignTableRuleTests`, `SavedCounterTests`. `PortalRow.cs` is deleted.
- **Diff only (9):** `jobs.json`, `portals-assaults.json`, `session-save.json`, `CampCoherenceTests`, `CampCopyTests`, `CampDefinitionsTests`, `CampTerritoryTests`, `CampaignCoherenceTests`, `CampaignDefinitionsTests`. I also printed all values of `portals-assaults.json`.
- **Checked by script, not read by eye (2):** `fields-economy.json`, `fields-zombies.json` (generated, 544 KB for the second). Both are equal to a new run of their generator.
- Read as callers: `WaveLimits`, `CampaignChecks`, `PortalDefenders`, `PortalRetaliation`, `RegularWaves`, `ReleaseQueue`, `ZombieBelongings`, `LoadoutRolls`, `WeightedPool`, `ArrowLaunch`, `ZombieStrikes`, `JsonFields`, `WeightTable`, `InventoryDefinitionsReader` (whole); parts of `SnapshotHistoryValidation`, `SessionRoster`, `SessionCommands`, `SessionPersistence`, `FoundationRunRouter`, `RunCombat`, `RunCampTerritory`, and the diffs of the content gates.

"The experiment" is `.local/temp/review-round-2/L04-try/` (own console project against the built `KingdomZombies.Core.dll`).

#### 2. Results of round 1

| Old ID | Answer | Proof |
| --- | --- | --- |
| R1-L10-04 | accepted | No `PortalRows` or `PortalRow` is left in the source. Both older tests still compare number, place and state (U-93) |
| R1-L03-01 | accepted | A cooldown of 0 and of 9.999 is refused, 10 loads (`ContradictingNumbers_AreRefused`) |
| R1-L03-02 | accepted | A blank quality and too long portal IDs are refused. Other IDs still pass: new finding R2-L04-02 |
| R1-L03-03 | accepted | Each number of money stacks is tried. Arrows always take the first free places, so the highest amount covers the smaller ones. The spawn uses the same order (`ZombieBelongings.AddMandatory`) |
| R1-L03-04 | accepted | 8,232 single edits of campaign fields: no other type of error. The one wrong field name is R2-L04-04 |
| R1-L03-05 | accepted | `BodiesOfTheTable_AreTheDrawnOnes` compares with `RigBodies.For` and has a control with swapped bodies |
| R1-L03-06 | accepted | All seven references are compared with their fixed file, one test case for each |
| R1-L03-07 | accepted | The text is built from the numbers of DT-13; the gate compares both too |
| R1-L04-02 | accepted | `WaveLimits.Highest` is right: my own simulation of a portal under fire (60,000 random time sets) never passed the bound and reached it 33,860 times |
| R1-L06-01 | accepted | 0 is refused, and hands and spit are always payable. The same fault with a weapon is open: R2-L04-03 |
| R1-L13-03 | accepted | `CampCopyTests` has the case, and `campaignRowControls` has five controls |
| R1-L19-01 | accepted | Both tables, both gates, the loader and the field reference hold the new word; the old words are refused by name |
| R1-L19-02 | accepted | The entry is `portals-ready-times-...`; the gate refuses "warnings" |
| R1-L19-03 | accepted | Changed fields cite 17.7; `checkEvidence` refuses a replaced sentence as evidence |
| R1-L19-04 | accepted | `TEXT_SINGULAR` with one named exception and controls |

#### 3. New findings

##### R2-L04-01, P2, confirmed: a guest can make every save of the host unloadable (fault of the repair for U-91)

- **Place:** `src/godot-game/core/snapshot/SnapshotHistoryValidation.cs:38-39` (row `INTENT`), from commit `aee41c8f`. The value comes from `src/godot-game/core/session/SessionCommands.cs:110`.
- **Condition:** a changed guest client sends one `move` with a sequence above 4,611,686,018,427,387,903. The host accepts it: the only checks are "above 0" (`ProtocolFrame.cs:52`) and "higher than the one before" (`SessionRoster.FreshIntent`, `FoundationRunRouter.cs:42`).
- **Consequence:** the host goes on without a message, but each save that it writes while this guest is connected is refused with `RUN_SNAPSHOT_COUNTER_INTENT`. Only when the guest has left do new saves load again.
- **Why the rule is too wide:** the reason is "at the end of such a counter each step fails". That is true only for the binding `local`, and only in `SessionRevisions.Advance`, which adds 1. A search finds no call of `FoundationSession.Advance` in `src/godot-game/game`; the game uses `Step`. `Step` never adds to a sequence. So for a guest the check prevents nothing.
- **Rule:** U-91 itself ("no run that plays comes near the half" is wrong, because a guest chooses this number), and the principle that a run never writes a save that is refused (U-36, U-38).
- **Steps** (experiment 4): a guest joins, sends `move` with the sequence, two steps, save, restore:

| Sequence | Answer to the guest | Restore | After `StopHeldMovement` | After the guest left |
| --- | --- | --- | --- | --- |
| 5 | Accepted | loads | loads | loads |
| 4611686018427387903 | Accepted | loads | loads | loads |
| 4611686018427387904 | Accepted | `COUNTER_INTENT` | `COUNTER_INTENT` | loads |
| 9223372036854775807 | Accepted | `COUNTER_INTENT` | `COUNTER_INTENT` | loads |

- **Test gap:** `SavedCounterTests` changes only `Intents/0`, the row of the host, and only in the bytes of a save.
- **Repair:** check only the row with the binding `local`, or let the host refuse such a sequence before it is stored. Add a test that sends it from a guest.
- Nothing loads runs before Phase 9, so no player meets it today. Therefore P2.

##### R2-L04-02, P3, confirmed: the map table still accepts IDs with which a run cannot start or cannot be loaded

- **Place:** `src/godot-game/core/campaign/definitions/PortalPlaceReader.cs:28-43` (`CheckNames`) and `src/godot-game/core/camp/definitions/CampWorldReader.cs:195` (`PlaceRow` reads the ID with `Text`, which accepts a blank).
- **Condition and consequence** (experiment 2; every row loads without a message):

| ID | Place | Result |
| --- | --- | --- |
| `zombie-000001` | portal | run plays, restore gives `RUN_SNAPSHOT_CAMPAIGN_ZOMBIES` |
| one space | portal | the run does not start: `RUN_WORLD_FIXTURE_ID` |
| `main` | portal | the run does not start: `RUN_WORLD_FIXTURE_ID` |
| one space | wall, clearing, plant | run plays, restore gives `RUN_SNAPSHOT_CAMP_STRUCTURE`, `_CLEARING`, `_PLANT` |

- **Cause:** the summary of `CheckNames` says "Refuses a portal ID with which a save could not be loaded", but it checks only the composed wave ID. A blank portal ID passes, because `wave.retaliation. . ` is not blank as a whole.
- The first row is new in this phase: the repair in `CampaignChecks.ValidateZombies` refuses barriers with the ID of a zombie, and a barrier has the ID of its portal. The blanks of walls, clearings and plants are older.
- **Rule:** the own question of the lane, R1-L03-02, U-36 and U-38.
- **Repair:** ask `RunCamp.ValidId` for each ID of the map itself, and refuse `main` and the form `zombie-` plus six digits.

##### R2-L04-03, P3, confirmed: a zombie with a weapon can still be unable to strike for ever

- **Place:** `src/godot-game/core/campaign/definitions/ZombieReader.cs:45-48`.
- **Condition:** `common.stamina` is below the cost of a weapon in `combat.json`. The new check looks only at the hands and the spit. With the packaged costs (knife 4, bow 6, club 7, machete 8, bat 10) a stamina of 9 loads. The other way round, a bat with a cost of 101 loads too.
- **Consequence:** the zombie stands at a wall or a person and never strikes, without a message. A zombie with a weapon does not use its hands. This is the consequence of R1-L06-01 again.
- **Steps** (experiments 5 and 8): a brute with a bat at a wall, 10 s. Stamina 9: 0 strikes, 240 health left. Stamina 10: 5 strikes. Stamina 100: 5 strikes.
- **Test gap:** `ContradictingNumbers_AreRefused` pins stamina 9 as a good value (`CampaignTableRuleTests.cs:42`), and `CampaignTableExtremesTests` plays the lowest stamina but checks only that the save loads.
- **Repair:** take the dearest weapon into `dearest`. A pair of weapons pays the sum of both, so two of the dearest one-handed weapons are the safe limit (packaged: 2 x 10 x 1.5 = 30, far below 100).

##### R2-L04-04, P3, confirmed: a wrong range of the spit is reported with a field that does not exist

- **Place:** `src/godot-game/core/campaign/definitions/SpitReader.cs:53-54`.
- **Condition:** `targetRangeUnits` of the projectile `spit` is missing, negative or no number.
- **Consequence:** the message is `attacks.spitter.spit.targetRangeUnits, value missing, must be a number from 0 to 79228162514264337593543950335`. The row `attacks.spitter.spit` has no such field; the real one is `projectiles.spit.targetRangeUnits`. The author looks in the wrong row. The upper limit says nothing either.
- **Cause:** the field is read inside `Within("attacks.spitter.spit")`, but its parent is the projectile. The class is new in this repair.
- **Rule:** AC-18 (file, field, value and reason).
- **Test gap:** `BrokenValues_AreNamedByEveryReader` has no row for this field, and `EveryField_IsReadAndNamed` does not cover `combat.json`.
- **Repair:** read it in `ReadFlight` with the limits 1 to 1000.

##### R2-L04-05, P3, confirmed: portals with different blockers load, and then no run starts

- **Place:** `src/godot-game/core/camp/definitions/CampWorldReader.cs:225`; the rule stands only in `src/godot-game/core/camp/territory/RunCampTerritory.cs`, `BarrierShape`.
- **Condition:** the `blocker.rect` of one portal in `map-sites.json` differs from the others, for example 71 instead of 70 high.
- **Consequence:** the table loads, and the start of the run throws `RUN_CAMP_PORTAL_BLOCKER` without file, field and value.
- **Rule:** AC-18 and the own question. The fault is older than this phase (`dev`), but the phase reads the same rectangle now (`PortalPlaceReader.ReadPlace`).
- **Steps:** experiment 3.
- **Repair:** compare each blocker with the first one in the loader.

##### R2-L04-06, P3, confirmed: the field reference gives limits that the game refuses, and its new comment says the opposite

- **Place:** `src/godot-game/tools/asset-pipeline/cases/data-campaign.cjs:49-52`; from there `fields-zombies.json` and the packaged `docs/content/fields.md`.
- **Condition:** an author uses the documented minimum. The comment says: "The lowest value that the game loads, for a number that must be higher than 0. Every other number may be 0 here."
- **Consequence:** the repair wrote a real minimum for three numbers only. I loaded each documented minimum of the four campaign tables on its own: 105 are refused. A few are fixed or follow another number (`originDay`, `squadSize`, and the new minimum 0.001 of the cooldown, which must be at least `releaseSeconds`). Most are plain: 0 for health, walk speed, stamina, each release time, defenders, wave sizes, price, money. The documented maximum 1,000,000 is refused for 118 numbers.
- **Rule:** the own question "do schema, loader, gates and field reference say the same"; the last sentence of R1-L03-01 ("the documented range must follow"). A comment that misleads is P3.
- **Repair:** give the generator the limits of the loader, and add a test that loads each documented limit. At the least correct the comment.

#### 4. Answers to the own questions

- **Values beside each limit; does each error name file, field, value and reason?** Yes for the four campaign tables: 14 values for each field (0, 1, -1, 0.5, the 32-bit limit and one more, 1e300, text, blank, null, missing, list, object, true). `combat.json` has the wrong name of R2-L04-04, and a broken `attackId` or `projectileId` gives the short message of the older reader (`JsonFields.IndexById`). By reading: an unknown field is ignored without a message, as in all older tables, and a doubled property or map ID gives only the field name (U-31).
- **Is there still a table that loads and gives a broken run?** Yes, all with unusual values: R2-L04-02, 03 and 05. I found none that never ends or that fills the waves of a save.
- **Do schema, loader, gates, field reference and 17.7 say the same?** For the changed words (squad, ready times, wave source, arrows) yes. For the limits of numbers no: R2-L04-06.
- **Can a normal long run reach the new limits?** No. 100 days are 150,000 s. Revision, time, events and loot places have a limit of 4.6 x 10^18, and the draws of the succession 500,000 deaths of players. For zombie numbers I calculated an impossible worst case, all six portals hit without a pause for 100 days: about 430,000 of 999,999. At the end of that counter no zombie comes any more and the run goes on (`HighestNumbers_AreGivenOutAndTheRunGoesOn`). The one limit that can be reached is the sequence of a guest: R2-L04-01.
- **Is each changed table value covered by a decision, and do the versions fit?** Yes. The only changed values are two words for the squad (D-05) and one entry for Phase 9 (17.7, D-04 and D-08). No number changed. The format of a save is the same, so its version stays 1. The changed wire data belongs to other lanes.
- **Common question 6 (wrong comments):** three: `PortalPlaceReader.cs:28` (02), `data-campaign.cjs:49` (06), and "no run that plays comes near the half" in `SnapshotHistoryValidation.cs:26` (01).

#### 5. High threats

The table threats T-08-16 to T-08-20 are medium or low. T-08-SC (no package added) still holds: no lock file and no package list changed since `8bea977d`. The one changed project file (`KingdomZombies.Verification.Tests.csproj`) only leaves out one more source file. T-08-102 (a repeated sequence) is not weakened by the changes of this lane.

#### 6. Questions and suggestions

1. `CampaignTableExtremesTests.cs:63` counts all fields together. A count for each field would show a field that never played.
2. `regenerationPerSecond` may be 0. Then a zombie strikes about 33 times with its hands and never again. Is this a wanted setting?
3. `CheckCrowd` always names `cooldownSeconds`, also when the wave sizes are the reason. The text names the other tables, so this is only a question of comfort.

#### 7. Checks that ran

| Check | Result |
| --- | --- |
| Built tests: `CampaignTableRuleTests`, `CampaignTableExtremesTests`, `SavedCounterTests`, `CampaignDefinitionsTests`, `CampDefinitionsTests`, `CampTerritoryTests`, `CampCopyTests`, `CampaignCoherenceTests`, `CampCoherenceTests` | 273 of 273 passed |
| Gate functions called directly: `data.foundation`, `data.economy`, `data.zombies`, `data.remaining`, `text.catalog` | all pass; 307, 372, 657 and 1,278 fields; 583 texts |
| Generated files against their generators (texts, `fields.md`, both schemas, pack index, delivery) | equal, nothing stale |
| Experiment, parts 1 to 11 | as in the findings. `Program.cs` holds only parts 8 to 11 now: I replaced parts 1 to 7 after their run, so the steps in the findings are what is left of them |
| Simulation of the queue, `queue.cjs` | 60,000 runs, never over the bound |

Not done: no build of the solution, no `check.cjs`, no engine test, no game. R2-L04-01 was sent through `DispatchRunAction` of the session, not over a real network; the way from the packet to this call was read. I did not run the new tests against the old code; whether they would fail without the repair follows from reading them and from the results of round 1. `bin` and `obj` of the experiment are deleted, and no tracked file changed.

## L05, review round 2: maps, surfaces, prompt, outcome and input of the client

#### 1. Lane, commit and files

Reviewed commit: `c59bb8a34f224eed86b68946665f4401e7507f48`.

**Read completely (28 production files):** all production files of the lane page, from `FoundationRoot.cs` to `FoundationCoordinator.cs`.

**Read only as a diff (7 test files):** `CampaignMapTests` (only the argument `secret:`), `CampaignSurfaceTests`, `MapViewTests`, `OutcomeCardTests`, `RallyPromptTests`, `SurvivorsUiStateTests`, `ViewPlacesTests` (a new file, so its diff is the whole file).

**Not read:** none of the lane.

**Callers and neighbours, read as far as the questions needed it:** `RootScene`, `FoundationRuntimeState`, `FoundationInput`, `FoundationConnectionLifetime`, `FoundationWorldInput`, `CampaignWorkspace`, `FoundationBagWorkspace`, `BagOpening`, `FoundationRunMenu`, `RunMenuPanel`, `OutcomeState`, `OutcomeRows`, `FoundationGuestReplica`, `FoundationRunPublisher`, `FoundationHostAdmission`, `SessionRoster`, `RunPopulation`, `RallyOfferView`, `RallyReach`, `headless.cjs` (`verifyMap`, `verifyRunMenu`), `campaign-window.cjs` (parts).

#### 2. Results of round 1

"Copy" means: the rule was broken in a scratch copy of the source, and the test class of the repository ran against that copy.

| Old ID | Result | Proof |
| --- | --- | --- |
| R1-L11-01 | accepted | `FoundationHostAdmission.cs:24-29` and `FoundationMenu.cs:297`. Copy with "fewer than four players = Available": `Availability_EachState_…` fails for "defeat" and "no free survivor". The test also sends a real `hello` and compares the answer. |
| R1-L11-02 | accepted | Read: the comment stands on the method that it describes. |
| R1-L12-01 | accepted | Read: `verifyMap` in `headless.cjs` presses E, M and I under the open menu, waits 1000 ms after I (the bag needs at most 900 ms, `BagOpening.cs:18`) and checks inventory, camp window, site, map and menu. The row itself was not run by me. |
| R1-L12-02 | accepted | Read: the test has a name for what it proves, and its comment names the judge that proves the window focus. |
| R1-L13-02 (P2) | accepted | Copy with the strip at the fixed height 700: `Places_EveryWindow_…` fails for 1920x1129, 1920x1200 and 1600x1200. Own sweep of `ViewPlaces` over heights 720 to 1300 and widths 1280 to 3440: no strip or card outside the view, strip always 4 px below the action row. |
| R1-L13-04 | accepted | Read and calculated: the own line has its own width limit and the node name `Own_`; the judges `campaign-window.cjs` and `survivors-rendered.cjs` follow. `LaneText_OwnLine_IsNotCut` passes. |
| R1-L15-02 | accepted | Copy with `Allowed` without its rule: `Pointer_OverTheCard_MarksNothing` fails. The two callers (`FoundationInventoryWorkspace.cs:365`, `InventoryPaneMenu.cs:182`) are proved only by reading. |
| R1-L15-03 | accepted | Read, and the sweep above: card and defeat screen stand in the middle; for a spectator the card starts at x 512 or later. |
| R1-L15-04 | accepted | Read: comment and bound of the test agree with `InventoryLayers.cs`. |

Accepted 9, refused 0.

#### 3. New findings

None.

#### 4. Answers to the questions

**`_choice.Waits` (U-94).**
- Key releases: `FoundationRoot.cs:83` swallows the events, but `_Process` asks the real key state every frame (`:133`), so a release is not lost. A key that is still down when the new run starts is blocked until it is released (`_input.Clear()`).
- End of the wait: a host closes at the latest after the drain time. Measured with a guest that never answers: 1504 ms. A solo session closes at once. If the start fails, `_next` is already empty (`OutcomeChoice.cs`, `Step`), so the menu works again.
- Closing the window is no input event, so it still works.

**`MapWindow.Clear` after a changed view size.** The map is rebuilt in the same frame, the focus goes to Close and the content is drawn again. An open in-run menu moves itself to the front later in the same frame and takes the focus back. The scroll place goes back to the top, see section 6.

**Surfaces at 1280x720, 1280x753, 1280x800 and 1680x720.** Calculated with the real classes: the strip stands at y 700, 733, 780 and 700; the lower edge of the prompt at 640, 673, 720 and 640; the map starts at the same x as the strip (24, or 224 at 1680). No overlap and no wrong anchor. The click area of the victory card uses the real position of the card, so it follows the picture. The spectator card does not follow a resize, see section 6.

**Rally wait (U-86).** `RallyPanel.Press` needs a shown prompt, so a hidden prompt sends nothing. Experiment with 4000 random runs in which the offer changes and the prompt hides and shows: 78344 presses, 0 of them before the new offer was visible for 1 s. The copy without the shift in `RallyPrompt.cs:34` gave 15421 such presses, and the test `OfferChange_BehindTheMap_…` fails on it. When I also let the offer disappear at random, 33 of 69437 presses came earlier than 1 s of visible time. The printed example is a player who left the reach and came back, which the comment at `RallyPrompt.cs:17-23` allows; I did not look at the other 32 one by one. See section 6.

**U-87.** No wrong case found with a real host and guest in one process.

| Case | Result |
| --- | --- |
| Running run, only views arrive | guest leaves after 9.75 s |
| Damaged states | guest leaves after 9.75 s |
| No packet of the game at all | guest leaves after 9.75 s |
| Guest never saw the defeat state | guest leaves after 9.75 s |
| Guest knows the defeat, host lives | still connected 20 s later |
| Old packets sent again | 0 count as a sign of life |

Copy in which views always count: `RunningRun_HostSendsOnlyViews_IsLostAfterTenSeconds` fails. Copy in which views never count: guests of a lost run lose a living host.

**Common questions.** (1) The changed tests of the lane have fixed cases, and the six broken copies made each of the tested classes fail. (2) No hidden fact found in the changed files; the map reads only the published model. (3) No changed test of the lane is weaker. (6) No wrong comment found. (4) and (5) do not touch these files.

#### 5. High threats

| Threat | Code | Test |
| --- | --- | --- |
| T-08-147, click or drag through the card | `FoundationRoot.cs:92`, `FoundationInventoryWorkspace.cs:243-268`, `OutcomePointer.cs` | `OutcomeCardTests` (rule only); the callers need a window row |
| T-08-116, T-08-146, a guest closes the card | `FoundationCoordinator.cs:173`, `OutcomeState` | `OutcomeCardTests` |
| T-08-136, the map shows a hidden fact | `MapModel`, `MapBody.cs`, `MapStrip.cs` | `CampaignMapTests`, `MapViewTests` |
| T-08-141, T-08-142, terms and double press at the rally | `RallyPrompt.cs` | `RallyPromptTests` |
| T-08-SC | no package was added | - |

#### 6. Questions and suggestions (not blocking)

1. **Spectator card after a resize.** `FoundationSpectatorPanel.cs:110` and `:172` read the view height only once, when the card is built, and the transfer notice has a fixed x (`:136`). Built at 1280x800 and then made 1280x720, the card would end at y 776, below the view. These lines are the same as in `dev`, and U-89 speaks of the campaign surfaces, so this is no finding of the phase. `ViewPlaces.Low` could place it. By reading, not seen in a window.
2. **Rally wait with a lost offer.** If the offer is null for 1 s or longer behind a panel, the next offer needs no wait (`RallyPrompt.cs:52-55`). I found no way in play: opening the bag keeps the camp scope, and a lost connection closes the panels. A line in the comment would help.
3. **Scroll place of the map.** A resize sets it back to the top. It matters only with long texts.
4. **Marked slots under a still mouse.** If the card appears during a drag and the mouse does not move, marked slots stay until the next redraw or move. A drop there still does nothing.

#### 7. Checks

- Built tests of the repository (`KingdomZombies.Verification.Tests.dll`), 11 class filters: the seven lane classes, `FoundationLanAdmissionTests`, `CampaignHudTests`, `CampConvergenceTests` and `CampaignConvergenceTests`. 209 tests, 209 passed, 0 skipped.
- Scratch project with the test sources and one broken rule at a time. Unbroken copy: `ViewPlacesTests` 10, `OutcomeCardTests` 28, `RallyPromptTests` 35, `FoundationLanAdmissionTests` 7, `CampDefeatTests` 50, all passed. Broken copies: strip fixed 3 failures, rally shift removed 1, `Waits` always false 1, `Allowed` without rule 1, availability by number of players 2, views always count 1.
- Scratch program for the view places, the rally prompt, the frozen connections and the drain time. Results stand in section 4.
- The sources stay in `.local/temp/review-round-2/L05-try/`; `bin` and `obj` are deleted. `git status` is clean.

**Not looked at:** no game, no window row, no engine test and no `check.cjs` ran. Everything about focus, drawing order and real clicks in Godot is by reading only.

## Review round 2, lane L06: figures, steps, sounds, stains and draw order

#### 1. Lane, commit, files

Reviewed commit `c59bb8a34f224eed86b68946665f4401e7507f48`, compared with `8bea977d`. Paths start at `src/godot-game/`.

**Read completely (17):** `game/foundation/automation/FoundationNativeRegression.cs`; `game/foundation/camp/cues/`: `CampArtSprite.cs`, `FoundationCampWorld.cs`; `game/foundation/rig/`: `RigActor.cs`, `RigFacts.cs`, `RigLibrary.cs`, `RigMotion.cs`; `game/foundation/world/`: `FoundationActorArt.cs`, `FoundationAppearance.cs`, `FoundationAppearanceAssets.cs`, `FoundationAppearanceCrowd.cs`; `game/foundation/campaign/`: `CrowdBudget.cs`, `CrowdReport.cs`, `CrowdSteps.cs`, `EffectLedger.cs`, `surfaces/SplashView.cs`; `tests/verification/CrowdStepsTests.cs`. Also `SoundStage.cs` and `CampaignEars.cs`, so 19 in all.

**Only the diff, with the changed tests around it (4):** `CampaignClockTests.cs`, `CampaignSoundTests.cs`, `CharacterSoundTests.cs`, `EffectLedgerTests.cs`.

**Not read:** none.

Outside the lane, read completely: `RigLegs.cs`, `RigGait.cs`, `RigTurn.cs`, `RigBeats.cs`, `AppearanceCast.cs`, `AppearanceTimeline.cs`, `FoundationStuckArrows.cs`, `StuckArrows.cs`, `BackdropView.cs`, `CharacterSounds.cs`, `SoundSheet.cs`, `SoundVoices.cs`, `SoundSteps.cs`, `SoundSpace.cs`, `SoundRank.cs`, `HostileProjections.cs`. Read in part: `PortalView.cs`, `RootScene.cs`, `campaign-window.cjs`, `campaign-records.cjs`.

#### 2. Results of round 1

| Old ID | Result | How it was proved |
| --- | --- | --- |
| R1-L16-01 | accepted | `stageLook` now compares `campArt` for a living portal, the clip and the ruin. Its self-test refuses a ruin or rocks during the clip, a missing part and a record without the list. `campaign-window.test.cjs`: 138 passed |
| R1-L16-02 | accepted | Carcass pile, animal and ruin have layer 1, the stain 0. The described condition is gone. The new test compares only constants (R2-L06-01), and a new comment is wrong for stumps and trees (R2-L06-02) |
| R1-L17-01 | accepted | With the old range (30 u) 8 tests of `CrowdStepsTests` fail; without any far steps 7 of them fail and both cases of the silence test. The use of the class in the game has no check (R2-L06-01) |
| R1-L17-02 | accepted | The test wants the exact list of sounds at both places. I let every new zombie play `zombie.attack`: the case at 70,000 fails. Without the steps both cases fail |
| R1-L17-03 | accepted | The comment is right: `CrowdBudget.Order` puts the own survivor first among those within 28 u, and `Builds` always allows the first one |

#### 3. New findings

No P0, P1 or P2.

##### R2-L06-01 (P3, confirmed by search): nothing checks that the game uses two of the repairs

- **Places:** `game/foundation/world/FoundationAppearanceCrowd.cs:98-99` (`_steps.Advance`, repair of R1-L17-01) and `game/foundation/camp/cues/FoundationCampWorld.cs:443` (`drawn.ZIndex = CampArtSprite.Layer`, repair of R1-L16-02).
- **Trigger:** one of these lines goes away or breaks, for example in a merge with `dev`. `FoundationCampWorld.cs` was changed by such a merge twice.
- **Consequence:** a horde is silent beyond the figures again, or a stain lies over carcasses again. All tests stay green:
  - The test project leaves both files out (`KingdomZombies.Verification.Tests.csproj:16` and `:24`).
  - `CrowdStepsTests` and `CampaignEars` make their own `CrowdSteps`. `EffectLedgerTests.Stain_AmongTheThingsOnTheGround_LiesBehindThem` compares `CampArtSprite.Layer` with other numbers and never sees that a sprite gets it.
  - The new record value `Crowd.Heard` is judged nowhere. `campaign-records.cjs:49` and `CampaignHudTests.cs:859` only know its name, so a constant 0 passes.
- **Rule:** the same kind of gap as R1-L16-01; common question 1.
- **Not done:** I did not run the game without the lines, because the brief forbids it.
- **Repair:** in a headless row in which zombies come from a portal, want at least one record with `Crowd.Heard` above 0 while a public zombie is between 30 u and 48 u from the camera. For the layer, record the layer of a drawn carcass and judge it, or name the picture as the only proof in 08-42.

##### R2-L06-02 (P3, confirmed by reading): the comment on the stain layer is wrong for stumps and trees

- **Place:** `game/foundation/campaign/EffectLedger.cs:39`: "everything else on the ground is in front of it". The comment came with `6e6d4331`.
- **What is true:** the stump of a felled tree has no layer of its own, so it has 0 (`FoundationCampWorld.cs:239-247`). `CampaignEffects` is a later child of the world than `CampWorld`, so the stain is painted over the stump. The trees of a clearing have layer -20 and -19 in `map.json`, so the stain is in front of them too.
- **Trigger:** a bloater dies within 3 u of a tree or a stump of a clearing (50, 125 and 215 u on both sides).
- **Consequence:** the half transparent green covers the lowest 6 px of a stump or a trunk for up to 20 s. No rule of the game changes. A maintainer relies on an order that is not there. Plan 08-25, line 182, wants plants in front of a stain; whether a tree is one of them, nobody decided.
- **Repair:** give the stump `CampArtSprite.Layer` and name the trees of the clearings as an exception, or name both in the comment.

#### 4. Own questions

- **`CrowdSteps` and the change between figure and no figure.** Good.
  - A step: I changed over at every frame of 1.1 s, with 20 offsets, in both directions. The gap between two steps at the change is 80 to 1,072 ms (normal: 528 ms). So at most one step is lost or early, as the test says.
  - A landing: in 57 changes around a jump exactly one lost its landing, the one in the frame of the landing itself. None came twice.
  - The dead: the class reads only `frame.Actors` (`CrowdSteps.cs:33`), and bodies are in `Corpses`.
  - A loaded save or a guest who joins: the first moment and a jump in time give no sound (`RigMotion.Since`). A state that is drawn 200 times again gave none either.
- **A far zombie on unexplored ground (U-88).** It is not heard. `HostileProjections.Alive` leaves it out of the public world, and the steps read nothing else. Loudness and direction come from the public place, so they tell nothing new.
- **Cost.** 300 far zombies cost 0.27 ms in a debug build while other work ran. There is one table look-up for each character in each frame. The two tables swap and are emptied (`CrowdSteps.cs:49-50`), so nothing grows. The numbers of a body are read once (`RigLibrary.Facts`), and that rig is freed at once. Up to 16 rigs of a body wait for reuse; the others are freed.
- **Draw order.** From back to front: sky -100 with the backdrop as its children, trees of the clearings -20 and -19, ground, walls, stumps and stain 0, then stuck arrows, animals, carcasses, ruin and the back of a portal 1, plants 2 and 3, portal loop 2, debris 3, zombies and the front of a portal 5, survivors 7, spit 45, arrows 46. So the backdrop stays behind the trees. `BackdropView.Light` tints the backdrop layers and `CampWorld`, whose children the trees are, so the night reaches both.
- **`Blows_OfTheLargestCrowd`.** It still fails for a real loss of speed: with 5 ms more in each heard frame it fails. The fastest frame was 1.89 ms here, so a loss below about factor 2 is not seen; the limit of 4 ms is as before. It also wants at least 40 heard blows, so an empty frame cannot pass.

**Common questions.** 1: R2-L06-01. 2: no hidden fact, see U-88 above. 3: the changed tests are stricter than before, except the measure of the blows, which is explained. 4: no new table value. 5: see the loaded save above. 6: R2-L06-02.

#### 5. High threats

| Threat | Code | Test |
| --- | --- | --- |
| T-08-61, rigs for a very large world | `CrowdBudget`; the far legs have no node (`CrowdSteps.cs`) | `CrowdBudgetTests`, `CrowdStepsTests.LargestCrowd_InAFrame_CostsLittle`. The use in the scene: R2-L06-01 |
| T-08-158, a sound tells of defenders or a retaliation | `CampaignSounds.Cues`; character sounds only from public rows | `Defenders_RetaliationAndDestruction_AreSilent`, now with the characters |
| T-08-SC, installed packages | No package reference and no lock file changed since round 1 | Not a test. The diff shows one line of one project file: the list of left-out files of the test project |

#### 6. Questions and suggestions

1. **For 08-42.** Stuck arrows have layer 1 and are an earlier child than `CampWorld`. Since the repair an animal, a carcass or the ruin covers an arrow that sticks in the ground beside it; before, the arrow was in front. Both can look right. If not, layer 2 for the arrows restores the old order.
2. `campaign-records.cjs`, `livingSound`: the list knows `jump` but not `land` and `effort`. Another survivor who lands is now heard up to 48 u, so `land.light:survivor-…` would count as news. I found no row in which that happens.
3. `game/docs/README.md`, "Figures": "still heard up to 48 units" is the limit of all sounds. The step of a zombie ends at about 38 u.

#### 7. Checks

- Built tests, 8 classes (`CrowdStepsTests`, `CharacterSoundTests`, `CampaignSoundTests`, `EffectLedgerTests`, `CrowdBudgetTests`, `CampaignClockTests`, `RigMotionTests`, `PlantArtTests`): 221 passed, 0 failed. The DLL is from 13:48, ten minutes before the reviewed commit.
- `node --test campaign-window.test.cjs`: 138 passed, 0 failed.
- Own copy of the test project in `L06-mut`, with changed copies of `CrowdSteps` and `CharacterSounds`. 11 cases each:

| Change | Failed cases |
| --- | --- |
| none | 0 |
| far steps end at 30 u | 8 |
| characters with a figure are followed too | 3 |
| no far steps | 9 |
| a new zombie shouts | 1 |
| 5 ms more in each heard frame | the test of the blows, run alone |

- The first run of the last change, with all 11 cases, was too slow. I stopped my own process and ran the one case alone.
- Own console project in `L06-try`: change of figure, landing, repeated state, jump in time, and steps at 4 to 100 ms a frame. Far legs and figure gave the same number of steps in all 15 cases.
- `bin` and `obj` of both projects are deleted. No tracked file was changed.
- **Not looked at:** the running game, a window, real sound output, frame times in the engine, Linux, an exported package.

## Round 2, lane L07: headless rows, judges and records

#### 1. Scope

- Commit: `c59bb8a34f224eed86b68946665f4401e7507f48` (HEAD `f82525ca` changes only `.planning/`).
- Read completely: `campaign-records.cjs`, `campaign-prohibitions.cjs`, `campaign-headless-lan.cjs`.
- Read as the complete diff since `8bea977d`, plus the parts around it: `campaign-headless.cjs`. Read in full there: lines 44 to 280 and 975 to 1125 (without a few lines), the readers of a fight (1210 to 1690), and the rows `nights`, `defenders`, `retaliation`, `exploration`, the lost run and the push at a portal. **Not read completely:** the unchanged rows and judges of the other parts of this file (4,436 lines, for example `archetypes`, `retreat`, `returns`). Reason: no change there, and round 1 read them.
- Read only the diff: `campaign-drivers.test.cjs`, `campaign-prohibitions.test.cjs` (plus lines 30 to 100).
- The eight JSON files: compared by script (good against bad, member by member) and judged; the start of `hidden-place.good.json` read. Not read line by line, because the records repeat.
- Followed into other lanes: `MusicDanger.cs`, `FrameBrief.cs`, `CampaignAuditFile.cs`, `ViewProjections.cs`, `HostileProjections.cs`, `ContactSlots.cs`, `ZombieStrikes.cs`, `RallyActions.cs`, `SoundVoicePool.cs`, `CampCombatFixture.cs` (parts), `FoundationDiagnostics.cs` (parts).

Paths below are in `src/godot-game/tests/scenarios/` if nothing else is named. My scripts are in `.local/temp/review-round-2/L07-try/`.

#### 2. Results of round 1

20 accepted, 1 refused.

| Old ID | Answer | Proof |
| --- | --- | --- |
| R1-L21-01 | Accepted | `old.cjs`: two victims in one moment give `spit a ended twice`. The reader has the same key (`endKey`), and `CombatSpan_TwoVictimsAndACrowd_AreBothTold` covers it |
| R1-L21-02 | Accepted | `old.cjs`: a full evening gives `nobody took anything before the dawn`. The row now hires a gatherer |
| R1-L21-03 | Accepted | The answer must be `AccessLost`. In `RallyActions` and the camp actions no price, money or distance gives this answer. `livingRun` proves that the same three requests are taken in a living run |
| R1-L21-04 | Accepted | `old.cjs`: harm by a zombie of another wave gives `harmed nobody`. The reader names only zombies whose strike began since the last record |
| R1-L21-05 | Accepted | Names come from the audit, and `World`, `Brief` and `campaign` need a decision for each member. Tried with an injected member |
| R1-L21-06 | Accepted | `old.cjs`: the old list gives `nobody came to -99000`. The second run now pushes against the left portal |
| R1-L21-07 | Accepted | `old.cjs`: a changed health in one audit row is refused. The audit writes a row as soon as a health changes (`CampaignAuditFile.Changed`) |
| R1-L21-08 | Accepted | `allSteps` keeps the runs, `resetRow` begins a new list; the self-test covers both |
| R1-L21-09 | Accepted | `old.cjs`: hole, wrong sign and empty refuge post are all refused |
| **R1-L21-10** | **Refused** | The new live check passes in 278 of 300 tries when the game has no limit. See R2-L07-01 |
| R1-L21-11 | Accepted | `assault` and `lan.orders` send the second portal with the right price and need the exact answer `StaleQuote`; without the rule the answer would be `Accepted` |
| R1-L22-01 | Accepted | `leak.cjs` on real records: a hidden zombie row and a marker are refused. The self-test does it for all nine members with a place |
| R1-L22-02 | Accepted, with a rest | The judges now read the whole record. Some exceptions are wider than their reason: R2-L07-02 |
| R1-L22-03 | Accepted | `agreement` compares every member that the world has, and also a member that only one peer has |
| R1-L22-04 | Accepted | `old.cjs`: danger music and a single record are refused. The judge has an end time |
| R1-L22-05 | Accepted | `old.cjs`: one record gives `no record between 1000 and 2000`. A camp cue is compared with its number |
| R1-L22-06 | Accepted | The same repair as R1-L21-01, correct |
| R1-L22-07 | Accepted | `old.cjs`: `the victory at 2000 came after the defeat at 900` |
| R1-L22-08 | Accepted | `old.cjs`: `no zombie was kept` |
| R1-L22-09 | Accepted | `old.cjs`: condition 0 is refused. `lastWear` gives 1 for weapons and 19 to 39 for armor at 65 health, with the numbers from the content files |
| R1-L22-10 | Accepted | The comment now says where each health comes from, and it is right |

#### 3. New findings

0 P0, 0 P1, 1 P2, 3 P3. None shows a fault of the game; each one is a fault that a check misses, or a wrong comment.

##### R2-L07-01 (P2, confirmed): R1-L21-10 refused, the live check of the three strike places passes in a game without the limit

- **Where:** `campaign-headless.cjs:1905`, `crowdAround` (the `while (!combat.read().contacts.some(limitHolds))` loop), `limitHolds` at 344, and `around` in `combatSpan` at 1434 with `ReachSlack` at 1383.
- **Condition:** two things come together.
  1. The loop stops at the first record in which three zombies strike and more than three stand "around". Nobody looks at what comes after it.
  2. `around` counts with `reachOf`, which has 300 subunits more than the real reach (`ReachSlack`). So a fourth zombie that is still walking and cannot strike yet already counts as one that has to wait.
- **Consequence:** in a game in which every zombie may strike, the fourth one comes near while three strike. For this moment the record looks like a kept limit. The row stops there and passes. `08-SCENARIOS.md` promises for `campaign.headless.defenders`: "more than three zombies reach the player, and exactly three strike him".
- **Steps:** `node .local/temp/review-round-2/L07-try/unlimited.cjs`. It writes records of six zombies that walk to a player, gives them to the real `combatSpan` and `contactLimits`, and stops like the row. 300 random crowds each:

  | Limit in the simulated game | Passes | Caught |
  | --- | --- | --- |
  | 3 (right) | 300 | 0 |
  | 4 | 278 | 22 |
  | none | 278 | 22 |

  The crowds are simulated, not recorded, so the real share can differ. The way it happens does not depend on the crowd.
- **Limit:** `ZombieTargetTests.Slot_ManyTargetsTogether_KeepsEachLimit` proves the rule in C#. So only the live proof is empty.
- **Authority:** AC-10, T-08-171, question 1 of the brief.
- **Repair:** watch on for 2,000 ms of host time after the first such moment and judge all rows. `unlimited-longer.cjs` does this: limit 3 passes 300 of 300, limit 4 and no limit are caught 300 of 300. Count `around` without the slack too. Add a self-test in which the fourth strike comes 200 ms later. The player must live that long; if he dies first, the row should say so, as it does now.

##### R2-L07-02 (P3, confirmed): five exceptions of the silence rules excuse more than their reason says

- **Where:** `campaign-records.cjs:206-222`, `everChanging`, used by `newsSince`.
- **Condition:** something that tells of the wave stands in a block that is left out as a whole.
- **Consequence:** `retaliationNotice` and `defenderCue` pass, and no other judge looks there. The comment says "What changes in every record of a game in which nothing happens", but most of these members do not change then.
- **Steps:** `leak.cjs` takes the real records of the two silent spans of run `b619d299` (host in `lan.waves`, solo in `retaliation`) and adds one thing to each record. All four pass `retaliationNotice`, `hiddenPlace` and `hiddenFacts`:

  | Injected | Excused by | What really changed in the two spans |
  | --- | --- | --- |
  | A person gets `Activity: Defending`, `Reason: RetaliationComing` | `World.(Actors\|People\|Wildlife)` | `Actors`: `X`, `Facing`, `Movement`. `People`: only `AtMainBuilding` |
  | `Views.camp.Header.Attack = 'from the left in 60 s'` | `Views.(nearby\|camp)` | `Views.camp`: only `Revision`. `Views.nearby`: only `Header.Count` |
  | `snapshot.NextAttack = {In: 60000}` | `snapshot` | `Revision`, and place, facing and time of the actors |
  | `campArt` gets `camp:alarm` | `campArt` | only entries of wildlife |

  By reading, the fifth: `sounds.Played` holds names without a number and `sounds.Started` is excused. So a warning sound that already played before the event, and plays again, is not new. Only the camp cues have a number.
- **Limit:** guards of the present game answer at 16 u at most, and the known ground reaches 24 u, so I expect no such fault today. In LAN, a name that the audit also has is still found by `hiddenFacts`.
- **Authority:** AC-23, AC-25, prohibitions 4 and 5; the rest of R1-L22-02.
- **Repair:** name the members instead of the blocks, for example `World.Actors[..].(X|Y|Facing|Movement|Bag..|Eat..|Reach..)`, `World.People[..].AtMainBuilding`, `snapshot.Revision` and `snapshot.Participants[..].Actor.(PositionSubunits|Facing|ElapsedMilliseconds)`, `Views.nearby`, and `campArt` entries of wildlife. If a job really changes a member in ten quiet seconds, add it with its reason. For the sounds, compare how often a name stands in the list.

##### R2-L07-03 (P3, confirmed): `retaliation` asks after the destruction whether the portal was known, so a leak excuses itself

- **Where:** `campaign-headless.cjs:1999`, row `retaliation`, `const known = reading(peer).world.Portals.some(portal => portal.Id === one)`, read after the 10 s.
- **Condition:** the fall of an unknown portal puts it into the public world and onto the map.
- **Consequence:** then `known` is true, and `lookOf` allows the row, the ruin and the marker of this portal. The row says "no record has anything new for the player" and passes. This row also has no `hiddenPlace`, so a zombie row on unknown ground passes too (`zombieInSight` does not look at the place).
- **Steps:** `leak.cjs` on the real solo records of the row. Before the hit no portal is public (`portals before` is empty). With the row and the ruin of `left.portal.1` in every record: as the row calls the judge, it passes. With `known` from the record before the hit, it gives `news World.Portals[left.portal.1].Id=left.portal.1`.
- **Limit:** `exploration`, `lan.waves` and `lan.exploration` pass `known: false` and also run `hiddenPlace`. They would find the same leak. So only this row is blind.
- **Authority:** AC-26, question 1.
- **Repair:** read `known` before the hit. The scenario has this portal unknown, so `known: false` with an assertion is even better. Run `placeSpan` with `hiddenPlace` in this row, or name on the page that the other rows judge the places.

##### R2-L07-04 (P3, confirmed by reading): the comment of `silence` stands above `calm`

- **Where:** `campaign-headless.cjs:1670`, above `async function calm` (1672).
- **Fault:** "The newest record as the state before an event, with an open span of everything after it." describes `silence`, which now has no comment. `calm` was put between them. So the text says that `calm` gives a record and a span. This is the same kind of fault as R1-L23-07.
- **Repair:** move the sentence to `silence`.

#### 4. Answers to the own questions

- **Which entry is so wide that a real leak or warning is excused?**
  - `everChanging`: yes, five entries, R2-L07-02. The others (counters, host time, input, sky, explored ground, loudness, discovery, and the entry for values judged on their own) fit their reason.
  - `ownTwins`: no real gap found. The patterns excuse only a member name at an exact place. A name of a zombie, a corpse, a pile or a portal in its value is still found through `heard` and `texts`.
  - `openPlaces`: right. `People`, `Guards` and `CampEvents` have no place, and the names in them are judged through `named`.
  - `livingSound`: right, only the sounds of people themselves and the stand-ins.
  - `zombieInSight`: it does not check the place. That is safe only where `hiddenPlace` runs too, which is missing in `retaliation` (R2-L07-03).
- **Can a hidden fact reach a guest in a skipped member or as a number?** I found none in the game. Not judged by any rule: numbers in decided members, for example `Brief.Zombies` or `AimX` of a warrior (tried, both pass). `FrameBrief.Of` counts the rows of the public world, so the count tells nothing more than the rows. Short records are searched for member names, the seed and wave IDs, but not for names of hidden zombies, because `placeRow` gives null for them.
- **Do the rows build their cases, and fail when a case does not come?** Yes for the new cases: food taken before the dawn, jump and run at both portals, three taken requests in a living run, wrong target. The crowd comes or the row fails, but the case proves nothing (R2-L07-01).
- **Are the waits for calm music and the picture bounded? Can they hide a guest that stays behind?** Yes, bounded: `calm` and `caughtPicture` use `seen` with 15 s. `silence` after `calm` still refuses danger music that already plays. They can hide a delay: a guest whose picture is up to 15 s behind passes, also after the real time without steps, and the evidence does not hold the delay. See suggestion 1.
- **R1-L21-03 and R1-L21-11 without a self-test:** the live proof is enough. Both are one comparison with an exact answer, and the game gives another answer when the rule is lost.

Common questions: (1) see R2-L07-01 and 03. (2) no leak found. (4) yes, the new limits (`lastWear`, prices, dawn stock) come from the content files; 16 u and 4 u for danger music are constants in `MusicDanger.cs` too, and equal. (6) R2-L07-04, and the sentence about `everChanging` in R2-L07-02.

#### 5. High threats

| Threat | Code | Test |
| --- | --- | --- |
| T-08-166 | `lacks`, `judge` in `campaign-prohibitions.cjs` | `CampaignJudges_EmptyOrIncomplete_AreViolations`, and new `CampaignJudges_EachOne_HasASample` |
| T-08-171 | The needs of each judge | The `..._Violates` tests. Gap: R2-L07-01 |
| T-08-172 | `campaignContent`, `lastWear`, `plantsRefilled` | `LastWear_WeaponsAndArmor_HaveTheirLimits`, `PlantsRefilled_...` |
| T-08-176 | `RallyActions.cs` (`StaleQuote`) | `RallyOrderTests`, and now the rows `assault` and `lan.orders` |
| T-08-177 | `placesOf`, `hiddenPlace` | `HiddenPlace_UnknownPlace_Violates`, `RecordPlaces_EveryMemberWithAPlace_IsJudgedOrNamed` |
| T-08-181 | `secretMember`, `hiddenFacts`, `searchRun` | `LanFacts_HiddenWord_NamesRoleAndWord`, `LanAudit_GuestFile_Rejected`, `CampaignWireTests` (now with the secret of the run) |
| T-08-182 | `raceToSend`, `rallyCharge` | `LanRace_TwoSends_OneSquadOut` |
| T-08-183 | `AccessLost` in `lan.waves`, refused Continue in `lan.outcomes` | The two rows |
| T-08-184 | One changed place for each bad sample | `Prohibitions_EveryRule_HasOneBadAndOneGoodSubject`. My script found exactly one changed place, besides the note, in each of the four changed pairs |

#### 6. Questions and suggestions

1. After `realTime` write the delay of each guest (`Brief.Elapsed` minus `campaign.Crowd.Elapsed`) into the evidence, and give the second `caughtPicture` a short limit, for example 2 s. The first one, after fast steps, needs its 15 s.
2. The secret of a run (U-82) is not in the audit, so the live search can find neither its name nor its value. `CampaignWireTests` searches for it, which is enough. One sentence on the page would help.
3. `revealed` looks for a hole only in the last row. A hole that is walked over later is not seen.

#### 7. Checks

| Check | Result |
| --- | --- |
| `node --test campaign-drivers.test.cjs` | 131 of 131 pass |
| `node --test campaign-prohibitions.test.cjs` | 19 of 19 pass |
| `old.cjs`, 14 broken samples of round 1 | All 14 refused |
| `replay.cjs`, the four silent spans of run `b619d299` | That run is older than the repairs and stepped 1,000 ms, so most spans end with `no record between ...`, as they must. The host in `lan.waves` passes. No excused danger music in the host and solo spans |
| `leak.cjs`, real records with one injected fact each | See R2-L07-02 and 03 |
| `unlimited.cjs`, `unlimited-longer.cjs` | See R2-L07-01 |
| Good and bad prohibition files by script | One changed place each, right answers |

Not looked at: no live record of a repaired row is on this computer (the runs after the baseline hold only builds and tests), so I could not check the repaired rows against their own records. No C# test, no engine test and no game was run. The tracked files are unchanged.

## L08: Window rows, their judges and the draw record. Round 2

#### 1. Scope

- Commit: `c59bb8a34f224eed86b68946665f4401e7507f48`. The later commit `f82525ca` changes only `.planning/`.
- Paths below are relative to `src/godot-game/`.
- Read completely: `DrawnZombies.cs`, `FoundationDrawFigures.cs`, `FoundationDrawObserver.cs`, `DrawnZombiesTests.cs`, `campaign-solo.cjs`, `campaign-lan.cjs`, `campaign-window.cjs`, `survivors-rendered.cjs`.
- Only the diff read: `camp-drivers.test.cjs`, `campaign-window.test.cjs` (the diff since `3d36196d~1` completely, plus lines 1-120 of the file).
- `campaign-window/draws.json`: not read as text. A script listed its 29 draws and their members, and I compared `nightCrowd` number by number.
- Not read: no file of the lane was left out.
- No game, no window, no build of the solution, no `check.cjs`.

#### 2. Results of round 1

All nine are accepted.

| Old ID | Result | How proved |
| --- | --- | --- |
| R1-L14-02 | accepted | `keyIgnored` compares squad, order, money and request, and the row calls it. A self-test fails when the call is taken out. The check can now fail without a fault of the game: see R2-L08-03 |
| R1-L15-01 | accepted | `dropKept` refuses "moved under the card" and "never moves". With either half taken out, `DropKept_DragThatProvesNothing_IsAViolation` fails. Without the call, `RowFiles_EachJudge_IsCalled` fails |
| R1-L23-01 | accepted | With the recorded draw `nightCrowd`: no figures, one figure missing, all invisible and all outside the view are each refused. With each half taken out a self-test fails. What is still not judged: see R2-L08-02 |
| R1-L23-02 | accepted | Every wait of the row files has a limit (section 4). With the limit or the `hopeless` rule of `passUntil` taken out, 9 and 4 tests fail |
| R1-L23-03 | accepted | A row that never ends stopped after 214 ms with a limit of 200 ms, the message named the wait, and the next row ran. Without the limits `WindowRows_EachRow_HasItsLimit` fails. The self-test of this repair is unstable: see R2-L08-01 |
| R1-L23-04 | accepted | By reading only: a hurt player goes behind the wall first (`campaign-solo.cjs`, after `watch(CrowdUntil)`), and the wait has the rest of the time plus 10 s |
| R1-L23-05 | accepted | `clipSeen` refuses no pictures, 19 pictures and every gap above 1,000 ms, also at the start and at the end. With the rule taken out a test fails |
| R1-L23-06 | accepted | By reading: the page says "The roster at the upper right" |
| R1-L23-07 | accepted | By reading: the comment stands above `drawMark` and `drawsSince` |

#### 3. New findings

##### R2-L08-01 (P2) The self-test of the row limit fails now and then without a fault

- File: `tests/scenarios/campaign-window.test.cjs:1262-1288`, row "a loop of short waits" with the pattern `/: a loop$/` (line 1269). Cause in `tools/lan-checks/rendered.cjs:27-33` and `campaign-window.cjs:926`.
- Trigger: the last wait of the loop gets a budget of 1 ms. When more than 1 ms passes before the first look at the clock, `until` throws `RENDERED_DEADLINE a loop` itself. `limitedRows` then gives `CAMPAIGN_ROW_LIMIT ... : RENDERED_DEADLINE a loop`, and the pattern does not allow that text.
- Consequence: a red self-test on a correct commit, more often on a busy PC. It can stop a check run for nothing. The limit itself works, and the message of a real row is still clear.
- Rule: a red row needs a cause with proof (08-40-PLAN, must-have on red rows). This one has no fault behind it.
- Confirmed. The same loop, called 600 times with the limit of the test: 45 times the other text (7.5 %). In 20 processes at once: 6 to 19 % of the calls. In the whole test file it was red in 2 runs that had an unrelated change in memory. 25 unchanged runs of the whole file in a row were green, so it is rare on a quiet PC.
- Repair: allow both texts in the pattern, for example `/: (?:RENDERED_DEADLINE )?a loop$/`.

##### R2-L08-02 (P3) The judge of the night crowd accepts figures at wrong places

- File: `tests/scenarios/campaign-window.cjs:603-618` (`figuresOf`, `figuresShown`, `crowdDrawn`).
- Trigger: every zombie in the view has a visible figure, but the figures stand at wrong places. The judge asks only for a figure per zombie and for three `screenX` inside the window.
- Consequence: these three broken copies of `nightCrowd` pass: all figures at x 640, all places mirrored, all figures at y 5000 (far below the window). A crowd in one heap or below the ground would be accepted as the picture of AC-20. Scale, colour and an empty rig are not in the record either (`FoundationDrawFigures.cs:88-109`).
- Rule: T-08-188, a picture judge that accepts everything. It does not accept everything any more, so this is P3.
- Confirmed with `.local/temp/review-round-2/L08-try/judges.cjs`.
- Repair: compare with the place from the state. The record has all that is needed: `640 + ((X - OriginX) * 16 / 1000 - cameraX) * 2.5` gave the recorded `screenX` within 0.01 px for the 6 figures I compared. Allow some pixels for the older picture of a guest, and ask for a `screenY` inside the window.

##### R2-L08-03 (P3) E in the open inventory can send a request, and then the rally row fails on a correct game

- File: `tests/scenarios/campaign-solo.cjs:542-552`, `campaign-window.cjs:1264-1274`.
- Trigger: exactly one target is within 3 u of the player when the row presses E in the open inventory: one camp member, or the food that the row dropped there. `FoundationInventoryWorkspace.Handle` (`FoundationInventoryWorkspace.cs:39-43`) calls `OpenNearby`, and with exactly one target that sends a `select` request (`InventoryPaneExternal.cs:77-107`). This raises `runAction.sequence`. With two or more targets it only shows the list and sends nothing.
- Consequence: `keyIgnored` says "Request went from 7 to 8". The row is red, a window run is lost, and the game did what it should. The comment "the key E does nothing at the rally then" is also not right: E opens the nearby part of the inventory.
- How likely: in the frames of a passed headless run (`b619d299`), with 8 ready warriors by day, exactly one camp member stood within 3 u of the left rally in 67 of 875 sampled frames (about 8 %). In 516 all eight stood there. That run is older than the current rule for guards that fetch things, so the share can differ today.
- Rule: L14 asked for no squad, no money and no rally request. A `select` is none of these.
- Confirmed by reading the way of the key and by the judge with a request number one higher. Not seen in a game.
- Repair: compare only the requests of the rally (`camp-assault`, `camp-recall`) in `runActions`, or wait until two or more targets are near.

##### R2-L08-04 (P3) The comment on the cost of the record is wrong

- File: `game/foundation/automation/DrawnZombies.cs:11-14`: "the cost follows what a player can see and not how many zombies the world has".
- Trigger: any draw record with many zombies far away. `Near` reads every zombie of every chunk completely, with clothes and strikes (`HostileRows.Read`), and looks at the distance only after that.
- Consequence: none for a player. A reader of the frame measurement of 08-42 would trust a wrong sentence.
- Confirmed by measurement with the built test assembly, for one call: 5 far zombies 16 us, 60 far zombies 95 us, 300 far zombies 287 us and 185 KiB, 300 near zombies 287 us and 202 KiB. Only the search for the node of a figure follows the view.
- Repair: say that only the search for the figures follows the view, or test the `X` of the chunk before the rest is read.

#### 4. Answers to the questions of the lane

- **Does each loop and wait end, with a text?** Yes. Loops of host time go through `passUntil` or have a limit with a named error. Loops over draws ask the budget of the row. The two endless `for (;;)` loops of the night rows end by a set of tried zombies and by the end of the night.
- **Is there always time for the reset?** Yes in practice, but it is not enforced. The row limit is taken away before the reset (`campaign-window.cjs:927`). The reset has 20 s (solo) and 30 s (LAN) in the sum, and every wait in it has its own limit. The group has 5 more minutes (`tools/game-tests/scenario-group.cjs:13`). A very slow reset could use more, but the finished rows are saved before each reset (`scenario-group.cjs:70`).
- **Screen or state?** `FoundationDrawFigures` takes the place and the visibility from the real node on the screen. The state only says which nodes are looked for. A figure without a node is missing in the record, so the judge sees that.
- **Invisible, unscaled or wrongly placed figures?** Invisible ones are refused. Wrong places pass (R2-L08-02). Scale and an empty rig are not in the record.
- **Cost with 300 zombies?** About 0.3 ms and 200 KiB for each record, only while the observer is attached. In a normal game the observer is not attached and returns before this work, so the cost is nothing.
- **Does the test code exist in a release build?** Partly. `KingdomZombies.csproj:15` removes only `FoundationAutomation.cs` and `FoundationNativeRegression.cs`. The observer, `FoundationDrawFigures` and `DrawnZombies` are compiled in, but they start only with the `KZ_LAN_*` variables of a test run. The survivors part of the sample is null outside DEBUG, so the figures are empty then. I read this and did not run a release build. The pattern is older than this phase.
- **`builtAppearance` for the older rows?** Yes. Figures exist up to 28 u and the rule asks up to 27 u, so 1 u is left for a guest that is up to 100 ms behind and for a moving camera. The view ends at 16 u. A guest with a longer delay makes a draw "not settled", and the row looks again. A fresh body of a zombie is found by its corpse or by its zombie ID.
- **Does each window row work step by step?** I found no step that cannot work. The titles, control names and text IDs that the rows use exist in the game. `camp-siege` starts with 6 warriors, three of them archers, so 15 warriors need exactly the nine roles that the solo night gives. One step can fail by chance: R2-L08-03.
- **Nine archers in the LAN night?** Right: `supplied` counts the three archers that are there, so it buys six more and uses 360 of 540 arrows. See the question about the solo night in section 6.

#### 5. High threats

| Threat | Code | Test |
| --- | --- | --- |
| T-08-147 click or drag through the card | `cardTakesMouse`, `cardGivesMouseBack`, `placeUnderCard` in the row files | `PlaceUnderCard_...`, `DropKept_...`; the real drag runs in 08-42 |
| T-08-186, T-08-191 input to a wrong window | The driver sends only to its own process IDs, and `pressOffer` waits for a focused draw | Existing driver tests in `camp-drivers.test.cjs`, passed |
| T-08-187 long texts written into the worktree | `prepareExpanded` | Path test in `campaign-window.test.cjs`, passed |
| T-08-188 a judge that accepts everything | Judges in `campaign-window.cjs` | Good and bad samples for each judge, and `RowFiles_EachJudge_IsCalled`. Gap: R2-L08-02 |
| T-08-192 hidden facts on a guest | `finish` in `campaign-lan.cjs` calls `hiddenFacts` for every guest draw and `noGuestAudit` | `LanFinish_HiddenFactOrGuestAudit_FailsTheRow`, passed |
| T-08-194 a guest that continues for all | `guestCard` | Samples with a Continue button on the guest, passed |

T-08-190 and T-08-195 are low: `limitedRows` and `passUntil` give each row and each wait an end with a name.

Hand-off: H-39 stays open until 08-42. H-40 holds (see `builtAppearance`). H-54 stays for 08-42.

#### 6. Questions and suggestions

- **Solo night.** It buys nine archers in addition to the three of the start, and nine times 60 is all of the 540 arrows. This works, because an archer with 30 arrows does not fetch more (`GuardErrand.cs`, below half of 60). When two of the old archers shoot before the new ones have their arrows, the last one could wait for ever. The comment above `SiegeArchers` says a tenth archer is one too many, and this row has twelve. One sentence at `NightArchers` would help.
- **Self-tests that hang.** With the budget of `limitedRows` taken out, `campaign-window.test.cjs` does not fail but never ends (I stopped it). A `timeout` on `LimitedRows_RowThatNeverEnds_FailsByItself` would give a clear failure.
- **`cellOf`, `rallyFacts` and `keyIgnored`** are fine for other rows too, when the request rule of R2-L08-03 is changed.

#### 7. Checks run

| Check | Result |
| --- | --- |
| `node --test campaign-window.test.cjs` | 138 of 138 passed |
| The same file 25 times in a row | 25 green |
| `node --test camp-drivers.test.cjs` | 392 of 392 passed |
| `node --test survivors-drivers.test.cjs` | 198 of 198 passed |
| `DrawnZombiesTests` in the built test assembly | 1 of 1 passed |
| 15 repairs taken out in memory, one at a time (`L08-try/mutate.cjs`) | 13 gave a failing test. Two, both in the budget of `limitedRows`, made the test file hang until I stopped it |
| Broken copies of the draw `nightCrowd` (`L08-try/judges.cjs`) | 4 refused, 3 accepted (R2-L08-02) |
| The loop of R2-L08-01, 600 times alone and 150 times in each of 20 processes | 45 of 600, and 9 to 28 of 150, gave the other text |
| Cost of `DrawnZombies.Near` (`L08-try/cost`, own project, `bin` and `obj` deleted) | Numbers in R2-L08-04 |
| Places of camp members at the left rally in saved frames (`L08-near4.cjs`) | Numbers in R2-L08-03 |

- In the mutation run the row "a loop of short waits" also failed twice where the change had nothing to do with it. That led to R2-L08-01.
- No tracked file changed: `git status --short` is empty.

## Lane L09, round 2: runner, desktop lock, content tools, pages and bindings

#### 1. Scope

- Commit `c59bb8a34f224eed86b68946665f4401e7507f48`, compared with `8bea977d`.
- **Read completely:** `desktop-lock.cjs`, `suites.cjs`, `scenario-group.cjs`, `gameplay-checks/check.cjs`, `windows-input.ps1`, `lan-checks/rendered.cjs` (from line 20), `core/docs/README.md`, `tests/verification/docs/README.md`. Also `game-tests/check.cjs` (from line 45), `report.cjs`, `processes.cjs`, `workspace-paths.cjs`, `foreground.cjs`, because the repairs depend on them.
- **Read the diff and the parts around it:** `network.cjs` (lines 1 to 200), `headless.cjs`, `catalog.test.cjs`, `runner.test.cjs`, `data-camp.cjs`, `data-campaign.cjs`, `data-foundation.cjs`, `text-data.cjs`, `Foundation.tscn`, `CampArtLayout.cs`, `CampArtModel.cs`, `PlantArtTests.cs`, the test project file, `game/docs/README.md`, and the six workflow pages. In the pages the changed paragraphs were compared with the code.
- **Checked by the generators, not read line by line:** `fields.md`, `text-data.json`, `delivery.json`, `compatibility.json`.

#### 2. Results of round 1

| Old ID | Result | How it was proved |
| --- | --- | --- |
| B-01 | accepted | `gameplay-checks/runner-fixture.cjs integrity` passes, and it runs the resource controls that were red |
| R1-L13-01 | accepted | `asset-bindings.cjs --check`: "valid=180". `bindings.test.cjs`: 15 of 15, before 14 of 15 |
| R1-L20-01 | accepted | The page names `HostileProjections` as builder and `HostileRows` as reader, as the code does. The rows `Spits` exist in `FoundationProtocol.cs:50, 215` |
| R1-L20-02 | accepted | The page says that `fixture-portal-attack` proves neither weapon nor reach (`CampCombatFixture.cs:115`) and that a release holds `NoticeProof` |
| R1-L20-03 | accepted | The page names the equality proofs of `CampaignCostTests`, and the class stands in that row of the table. All named classes exist, and every new test class of the phase is in the table |
| R1-L20-04 | accepted | The page limits "takes a frame and returns a frame" to the list of `RunCampaign.Settle`. This and the order agree with `RunCampaign.cs` and `SessionRevisions.cs` |
| R1-L20-05 | accepted | `08-ENGINE-SOUND-EXIT.md` holds the scene, the scripts, the command and the output. The numbers of the page agree with it. The measurement was not repeated, because the engine may not be started here |
| R1-L20-06 | accepted | 18 rows are pinned, and all 18 agree with the catalog. A wrong requirement in memory is now seen for each of the four rows that were missing |

#### 3. New findings

No P0 or P1. One P2, two P3.

##### R2-L09-01 (P2) The new desktop lock makes the required row `lan-checks.runner.repeatability` fail on a busy PC

- **Place:** `src/godot-game/tools/gameplay-checks/desktop-lock.cjs:28-36, 42-43, 70` with `src/godot-game/tools/lan-checks/runner-fixture.cjs:101-102`.
- **Condition:** a run asks for the desktop while a living run holds it, and the PC has load.
- **Fault:** before the refusal, `acquireLock` now starts PowerShell to ask when the owner started. The control in `runner-fixture.cjs:101` gives the second process only 1,000 ms to be refused. This limit was made for the old lock, which started no PowerShell. The repair `5898b31a` did not change it.
- **Consequence:** the test `FoundationLanRunnerTests.Runs_FreshSessions_RetainExactOwnership` fails with `CHILD_TIMEOUT` although the lock is right. It is the proof of the Critical, required row `lan-checks.runner.repeatability`, so a run that contains the row can be red by chance.
- **Why nobody saw it:** a change of `desktop-lock.cjs` selects only the three `gameplay-checks.runner` rows, not this one. I asked `select` with `phase-end` and only this file.
- **Rule:** a required row must not depend on chance; R1-L23-03 is the repair that caused it.
- **Confirmed**, with other reviewers working on the PC (load 99 to 100 %):
  - The built test class failed in 1 of 3 runs, the fixture alone in 3 of 4 runs, each time with `CHILD_TIMEOUT`.
  - Time until the refusal, 12 tries each in turns: today 1,237 to 1,834 ms, without the question for the start time 603 to 940 ms. So the old way stayed below the limit each time, and the new one never did.
  - **Not measured:** a quiet PC. There the row may pass.
- **Repair:** give the control a limit that fits the lock, for example 25 s, because the question itself may take 20 s (`desktop-lock.cjs:33`). Let a change of `desktop-lock.cjs` also select the `lan-checks.runner` rows.

##### R2-L09-02 (P3) In a killed group a row passes although a file that it names as evidence is missing

- **Place:** `src/godot-game/tools/game-tests/suites.cjs:219-236` (`finishedRows`).
- **Condition:** a scenario group is killed or ends without `results.json`. A finished row names at least one file that exists and one that does not.
- **Fault:** the row stays `pass`. The missing file is taken out of `artifacts`, so the later `reconcile` cannot see it, and is only named in `message`. The code expects a file that only the end of the group writes, but it accepts every missing file. In a complete group the same row fails (`scenario-group.cjs:106-115`).
- **Consequence:**
  - A driver that forgets to write a picture gets a pass here and a fail in a complete run.
  - Every window row of a killed group passes without `native-input-<pid>.json`, the record of the physical input. `survivors-rendered.cjs:554` names it, and only `driver.close` writes it.
  - `check.cjs` prints only rows that did not pass, and `--failed` repeats only those. So nobody is told, and the row is never run again.
- **Rule:** `report.cjs`, `reconcile`: a pass needs its evidence. `shared-game-tests.md:33` does not name the exception.
- **Confirmed** with the real `runGroups` and a small driver. A first case that names `scene.log` and `picture-never-taken.png`, followed by a case that hangs, gives: `pass`, "Scenario group timed out after this case and before it wrote .../picture-never-taken.png".
- **Repair:** let the driver declare the files that only its end writes, and fail the row for every other missing file. Or let such a row be `blocked`, so `--failed` repeats it. At least print the message of these passes and name the exception on the page.

##### R2-L09-03 (P3) The reason of a failed reset is lost when the group is killed in its cleanup

- **Place:** `src/godot-game/tools/game-tests/scenario-group.cjs:59-62` (the branch `if (blocked)` ends with `continue` before `finished(results)` in line 70).
- **Condition:** a reset fails, and then the cleanup hangs until the limit. Both often have one cause, a game that does not answer any more.
- **Fault:** the rows after the reset are never written to `finished.json`. The report says "Scenario group timed out" for them, and "Scenario reset failed: ..." appears nowhere.
- **Consequence:** somebody looks for a slow row, but the reset was the first fault. The result is not green, so no fault is hidden, only its cause. `shared-game-tests.md:33` ("writes its results after each case") is not right for these rows.
- **Confirmed** with the real `runGroups`: a reset with the error "mock reset broke" and a `close` that hangs. The words "mock reset broke" are not in the results.
- **Repair:** call `finished(results)` in the blocked branch too, before `continue`.

#### 4. Own questions

**Desktop lock (`desktop-lock.cjs`)**

- **A living run:** no way was found to take its lock. An empty, half or unreadable file counts as a living owner (line 39).
- **An older lock format:** it has no `host`, so it is never taken (line 40). A person must remove it, and the pages say so.
- **Another account:** `runs` treats "access denied" as living (line 22). The start time cannot be read then, so the owner stays (line 43). Tried with process 4 of the system: not taken.
- **A race for one old lock:** 20 rounds with 8 processes at the same moment gave no two owners at one time, no round without an owner and no file left behind.
- **A change to or from summer time:** no error. The Windows conversion was tried with both hours that are named 02:30 and gave a difference of 0 s.
- **A `.takeover` file of a killed run:** no run removes an old lock any more until somebody deletes it (line 55). This is safe, `cleanup.md:136` describes it, and the cleanup command refuses while it is there.
- **Games of a dead group:** I suspected that the lock becomes free while its game windows still stand. On Windows this is not so. A child that was started like the games was gone after a crash of the group and after a kill.

**`finishedRows` and `finished.json`**

- A row can pass with missing evidence: R2-L09-02. A row without any evidence file fails, and an empty file fails in `reconcile`.
- When every row was finished, the last one fails, so a group that dies in its cleanup is not green (line 230).
- An older group that ends normally behaves as before: `results.json` is read in the same way. Only a group that ends early has other results than before.

**`waitFor` and the mouse button**

- `waitFor` (`network.cjs:117-118`) can only make a limit shorter. It sends no input. Without a budget nothing changes.
- The new release (`windows-input.ps1:252-263`) only sends "button up" for a button that this driver holds, and it does not move the pointer. A foreign window can get a single "up", which is no click. No new way to press something in a foreign window was found.

**Pages**

- The changed statements agree with the code, except for the sentence in R2-L09-03 and the missing exception in R2-L09-02. All 144 relative links of the nine pages lead to a file.
- The changes since `8bea977d` add no phase or plan number to the product. Older camp comments still have plan numbers from phase 7. The rule names in `data-foundation.cjs:42-54` are headings of the specification.

**Generator and binding checks:** all green, see section 7.

**Self-tests of the tools:** green except for `lan-checks.runner.repeatability`, R2-L09-01, and two tests that need Godot.

**Common questions:** no game value, network data or saved run is part of these files. No changed test of the lane is weaker. The changed map part of `headless.cjs` is stronger: it waits 1,000 ms, longer than the 900 ms of `BagOpening`, and it presses three keys under the menu instead of one.

#### 5. High threats

| Threat | Code | Test |
| --- | --- | --- |
| T-08-190, limits per row and group | `network.cjs:117`, `rendered.cjs:28`, `scenario-group.cjs:20` | `LimitedRows_RowThatNeverEnds_FailsByItself`, `RunGroups_GroupKilledInACase_KeepsTheFinishedOnes` |
| T-08-191, input to the wrong window | `windows-input.ps1`: `Get-OwnedWindow`, `Move-OwnedPointer`, `Deliver-Key` | No test runs the script. The window run of 08-42 is the proof |
| T-08-134, generated content | `asset-bindings.cjs`, `text-data.cjs` (`validateCatalog`), `data-foundation.cjs` (`checkEvidence`) | `bindings.test.cjs`; the controls `replaced-evidence` and `packaged-doc` |
| T-08-SC, no new package | The test project file changed only in one line that leaves out `FoundationDrawFigures.cs` | The comparison of the project file |

#### 6. Questions and suggestions

- `windows-input.ps1:203-205`: the check of the window and of its size stands before the new release. When the window is minimized or gone, a held button still stays down until the driver closes. By reading, this lasts only until the group ends, because the reset fails too. The same is true for a held key and is older. The release could stand before these checks.
- A kill of the whole group also kills the input script, so a key or button that is down then gets no release. R1-L23-03 named this. The limits of the rows make it rare, but nothing prevents it.
- The message `DESKTOP_LOCKED` could name a `.takeover` file when there is one. Otherwise a person removes only the old lock.
- `clearLock` runs before `finishedRows` (`suites.cjs:247-248`). If the removal of the file fails with an error, all finished results are lost again. The other order would keep them.
- `writeFinished` replaces its file after each row. If another program holds the file at that moment, the error ends the whole group. An error here could be ignored, because the file is only a help.
- `engine-defects.md:189` gives "30 frames". The measurement had 207 ms for them. A time, for example 200 ms, would also be right for a faster run.
- No test reads the start time of a real process. If the PowerShell call stopped working, a lock with a reused process ID would stay. That is safe, but nobody would notice.

#### 7. Checks

| Check | Result |
| --- | --- |
| `asset-bindings.cjs --check` | pass, 180 |
| `bindings.test.cjs` | 15 of 15 |
| `data.foundation`, `data.items-combat`, `data.economy`, `data.zombies`, `data.remaining`, `text.catalog`, `text.support-catalog`, called directly without the runner | all pass; `text.catalog` has 4,711 fields |
| Own search for replaced sentences and parts of sentences in the evidence of all 4,711 fields | none |
| `game-tests/*.test.cjs` | 85 of 87. The two `PreparedProject_...` tests need Godot, and `KZ_GODOT` is not set in this shell. Not counted as a fault |
| `lan-checks/*.test.cjs` | 13 of 13 |
| `tools/*.test.cjs` and `asset-pipeline/*.test.cjs` | 93 of 93 |
| `gameplay-checks/runner-fixture.cjs` `integrity` and `repeatability` | pass |
| `lan-checks/runner-fixture.cjs repeatability` | 3 of 4 runs failed: R2-L09-01 |
| Built tests `FoundationLanRunnerTests`, 3 runs | 1 of 3 runs failed: R2-L09-01 |
| Built tests `PlantArtTests`, `CampWorldCueTests`, `CampaignFixtureTests` | 96 of 96 |
| `edge-check.cjs 08` | ran and printed its table of edges; only the end was read |
| Syntax of `windows-input.ps1` | no error |
| Own scripts for the lock, the race, the killed group, the failed reset and the missing evidence, with a shared root of their own | see sections 3 and 4 |

**Not looked at:** no window, no engine and no build. `data.world`, `text.compatibility` and `text.support-native` were not run, because they start compiled programs or the engine. My scratch folder is deleted.

## R2-L10: the whole change again, at the seams

Result: **no new finding (LANE CLEAN)**. Four suggestions stand in section 6.

#### 1. Lane, commit, files

- Lane L10, reviewed commit `c59bb8a34f224eed86b68946665f4401e7507f48`, base `f52d3ca0`. The checkout was `f82525ca`, which changes only `.planning/`.
- **Read completely (core):** `RunCampaign`, `CampaignFrame`, `CampaignMoment`, `CampaignClock`, `CampaignData`, `CampaignChecks`, everything in `campaign/waves`, `outcome`, `army`, `discovery`, `portals/PortalDamage`, `zombies` (`FallenRows` almost completely), `CampActionPhase`, `RunCamp`, `RoleDuty`, `GuardErrand`, `SessionRevisions`, `FoundationSession`, `SessionOpening`, `RunProjections`, `CampaignProjections`, `HostileProjections`, `RunSnapshotCodec`, `RunSnapshotDocument`, `SnapshotCombatRecords`, `SessionPersistence`.
- **Read completely (client):** `CampaignProtocol`, `CampaignWorld`, `RallyPrompt`, `RallyText`, `EffectLedger`.
- **Read in part:** `SessionAuthority` (most), `UpkeepDuty` (first part), `RunProjectiles` (boxes, impacts and the diff), `ProjectileMark` (first part), `RallyOfferView` (signatures).
- **Only the diff:** the rest of `core/combat` up to `RunDeathAndLoot`; the repairs `8bea977d..c59bb8a3` in camp, inventory, projections, snapshot and population; `FoundationCoordinator`, `FoundationGuestReplica`, `FoundationHostAdmission`, `FoundationPublicWorld`, `FoundationFixtureEntry`, `FoundationRoot`, `RootCampaign`; the changed tests of `dev`, mostly only their removed lines.
- **Not read:** `core/campaign/definitions` and `loadout` (rules of L03 and L07), the bodies of `HaulDuty` and `RunCampGuards`, the map, sky, sound and card views, the campaign drivers, `CampaignCostTests`. Reason: one-lane subjects with their own reviewers.

#### 2. Results of round 1

This lane has none. Accepted 0, refused 0.

#### 3. New findings

None.

#### 4. Own questions

##### 4.1 AC-01 to AC-57

How to read this table:

- "Code" is under `src/godot-game/core/campaign/` unless a path says something else.
- "Test" is the test that should fail without the rule. I found it by the validation map, its name and partly its text. I did not break the rules one by one, so this column is **by reading**, not by mutation.
- All classes named here passed today, except where "driver" or "window" stands.
- "Repair" says whether a repair of round 1 touched the behavior, and with which result.

| AC | Code | Test | Repair |
| --- | --- | --- | --- |
| 01 | `RunCampaign.cs` (start), `session/SessionOpening.cs` | `CampaignMapTests` E006, E007; `CampaignRoot_NewAuthoredRun_...` | Seeds come from a secret (U-82); start is equal |
| 02 | `definitions/PortalPlaceReader.cs`, site map of `core/camp` | `CampaignMapTests` E001, E002, E008 | no |
| 03 | `core/camp/territory/RunCampTerritory.cs` | `PortalBarrierTests.PairedSites_NeedPortalAndTrees`, `ClearedTrees_LeaveTheBerries` | no |
| 04 | `RunCampTerritory.cs:96,113` | `PortalBarrierTests` E009, E010, E013 | no |
| 05 | same, `portals/PortalDamage.cs:42` | `DestroyedPortal_AcrossDawnAndRestore_StaysOpen`, `NpcRoute_AfterDestruction_Passes`, E012 | no |
| 06 | `CampaignClock.cs:18`, client `SkyCycle.cs` | `CampaignClockTests` E016, `Stage_OfADay_FollowsTheTable`; `CampaignHudTests.Sky_*`, `Clock_*` | no |
| 07 | `CampaignClock.cs:64`, `core/camp/clock/RunCampClock.cs` | `CampaignClockTests` E017 to E021 (E019 also names the autosave event) | no |
| 08 | No panel has a way to stop `SessionRevisions.Step`; only `Campaign.Ended` ends it | `CampDefeatTests` E121; `CampaignHudTests` E144; live: solo `.map`, window, open | no |
| 09 | `zombies/ActorProfile.cs`, `ZombieShots.cs:78` | `ZombieArchetypeTests` (`Archetype_EachRow_...`, E027), `Ammo_NonArcherWithBow_...` | Reach of weapons (U-85); tests agree |
| 10 | `zombies/ZombieTargets.cs:35`, `ContactSlots.cs:27`, `NearThreats.cs` | `ZombieTargetTests` E023, E024, `Threat_TwelveUnits_IsInclusive`, `Slot_ManyTargetsTogether_KeepsEachLimit` | Strike places rebuilt (U-92); limits hold |
| 11 | `loadout/ZombieBelongings.cs`, `loadout/LoadoutRolls.cs` | `ZombieLoadoutTests` E030, E033, E035 | no |
| 12 | same | `ZombieLoadoutTests` E030 to E032, E034, `..._AreAlwaysValid` | Tables with impossible items are refused earlier; same result |
| 13 | `zombies/ZombieShots.cs:63,101` | `ZombieAmmunitionTests` E037, E038, E041, `Contact_BrokenWeapon_IsReplaced` | no |
| 14 | `core/camp/duty/GuardErrand.cs:25-79`, `UpkeepDuty.cs`; zombies have no stash path | `GuardErrandTests`, `CampRefillTests`, `ZombieAmmunitionTests` E039 | **Closed by a repair:** guards fetch gear and arrows again (U-84) |
| 15 | `core/combat/RunProjectiles.cs:304-360` | `SpitAndAcidTests` E044, E045, E047, E048 | no |
| 16 | No gameplay code, only client `EffectLedger.cs` | `Bloater_DeathBesideOthers_ChangesNothing`, `EffectLedgerTests` (not run by me) | no |
| 17 | `definitions/ProgressionReader.cs`, `CampaignStage.cs` | `CampaignDefinitionsTests` (`PackagedTable_HoldsTheFiveStages`, E055, `Stages_AddedAndEditedRows_...`) | More tables are refused; the packaged one is equal |
| 18 | `definitions/*Reader.cs` | `CampaignProgression_BadValues_...`, `CampaignPortals_BadValues_...`, E057, `CampaignMapTests` E007 | as AC-17 |
| 19 | `waves/WaveInputs.cs`, `RunCampaign.cs:108` | `RetaliationTests.Trigger_BeforeEscalation_KeepsItsStage`, `CampaignDefinitionsTests` E054 | no |
| 20 | `waves/RegularWaves.cs:20` | `RegularWaveTests.NightTwo_Tracer_...`, E058, E062 | no |
| 21 | `waves/NearestPortals.cs` | `RegularWaveTests` E059, E060, E063, `NearestPortals_EachCase_...` | no |
| 22 | `portals/PortalDamage.cs:42` | `RegularWaveTests` E061, `Destruction_DropsTheWavesOfThePortal` | no |
| 23 | `waves/PortalDefenders.cs:28` | `PortalDefenseTests` E065 to E068 | A wave that finds no room in the limits is left out (`WaveLimits.cs:25`); cannot happen with the packaged tables |
| 24 | same | `PortalDefenseTests` E069, `Defense_DuringGraceAndNight_Works` | as AC-23 |
| 25 | `waves/PortalRetaliation.cs:20` | `RetaliationTests` E072, E073, E075, E078 | as AC-23 |
| 26 | same | `RetaliationTests` E074, E077, `Retaliation_SourceFalls_LosesOnlyItsWork` | no |
| 27 | `waves/ReleaseQueue.cs:19,54,85` | `ReleaseQueueTests` E080, E081, E083 | no |
| 28 | same; no count of living zombies is read | `ReleaseQueueTests` E086 | no |
| 29 | `RegularWaves.cs:75` | `Dawn_UnspawnedRegularWork_Expires`, `Dawn_WaitingRegularWave_...` | no |
| 30 | `zombies/DawnRetreat.cs:17,25`, `ZombieExit.cs:24` | `ZombieRetreatTests` E087, `Destination_FallsOnTheWay_...`, `Defender_SpawnedAfterDawn_...`, `Retreat_WallInTheWay_IsBroken` | no |
| 31 | `ZombieExit.cs:24`, `FallenRows.cs:15` | `Retreat_Tracer_...`, E089, E092, `LaterWave_AfterExits_UsesNewNumbers` | no |
| 32 | `DawnRetreat.cs:25` | `Nightfall_InsideALongStep_KeepsTheLateOnes`, `Retreat_AcrossTwoDays_OrdersOncePerDawn` | no |
| 33 | `ZombieExit` runs before `CampaignClock` | `ZombieRetreatTests` E088 | order unchanged |
| 34 | `PortalDamage` runs before `ZombieExit` | `ZombieRetreatTests` E090 | order unchanged |
| 35 | `army/SideAllocation.cs:29` | `WarriorAllocationTests` E094, E097 to E099 | Side stays, only the errand is new |
| 36 | `core/camp/duty/RoleDuty.cs:82`, `army/RallyOffer.cs:107` | `WarriorAllocationTests` E095, E096, `Engagement_WarriorReach_IsInclusive` | Melee reach (U-85) |
| 37 | `army/RallyOffer.cs:107,120,176` | `Offer_Place_FollowsTheOuterWall`, `Offer_Squad_PrefersArmedMix`, `Order_OfBothSides_StayApart` | no |
| 38 | `army/RallyActions.cs:22` | `RallyOrderTests` E101 to E106, `Refusal_EveryReason_CostsNothing` | One more refusal, `Unavailable`, only when the order counter is at its end |
| 39 | `army/AssaultDuty.cs:58`, `discovery/KnownPortals.cs:16` | `March_Nightfall_GoesOn`, `March_HostileOnTheWay_ComesFirst`, `Portal_PlayerAttack_NeedsNoOrder` | no |
| 40 | `RallyOffer.cs:176` | `Offer_InjuredOrUnarmed_FillVacanciesOnly`, E101 | A guard on a trip to the stash counts as ready and drops the trip at the send |
| 41 | `army/AssaultProgress.cs:23,71` | `Member_DeadOrControlled_LeavesWithoutReplacement`, `Member_TakenOverByRespawn_...` | no |
| 42 | `RallyActions.cs:64`, `AssaultProgress.cs:23` | `AssaultReturnTests` (`Return_EachCause_StartsOnce`, E114, `Return_CostsAndRefundsNothing`) | no |
| 43 | `AssaultProgress.cs:111`, `RallyOffer.cs` (`OnTheWay`), client `RallyText.cs:124` | `AssaultReturnTests` E108 to E111; `RallyPromptTests.Returning_WithOthersReady_OffersNoSend` | no |
| 44 | `outcome/OutcomeRules.cs:15` | `CampDefeatTests` E115 to E119; `OutcomeCardTests.Defeat_EachCause_HasItsLine` | no |
| 45 | same, `SessionRevisions.Step` stops when ended | `CampDefeatTests` E116, E120, E121 | New: views keep a guest connected after the end (U-87), with its own two tests |
| 46 | `OutcomeRules.cs:15`, `VictoryDismissal.cs:13` | `CampVictoryTests` E122, E125 | no |
| 47 | `DawnRetreat.cs:17` | `CampVictoryTests` E123, E127; `Retreat_AfterVictoryOrDefeat_GivesNoOrder` | no |
| 48 | `OutcomeRules.cs:15`, one judgment after all hits | `OutcomePrecedenceTests` E129, E131, E133, E134 | no |
| 49 | `VictoryDismissal.cs:13`, `CampaignProjections.cs:131` | `CampVictoryTests` E128, `CampaignWireTests.Continue_OnlyTheHost`, `Outcome_CapturedAndRestored_...` | no |
| 50 | `discovery/ExploredGround.cs:18`, client `MapModel.cs` | `ExplorationTests` E137, E143; `MapViewTests` | no |
| 51 | `ExploredGround.cs:18`, `core/projections/CampaignProjections.cs:28-101` | `ExplorationTests` E136, `Spectator_...`; `CampaignWireTests.Hidden_Facts_AreInNoByte` | **Stronger:** arrows and piles over unknown ground are hidden now (U-83) |
| 52 | client `CampaignWorkspace.cs`, `RallyPrompt.cs`, `RallyText.cs` | `CampaignHudTests.Map_KeyM_...`, `Clock_*`; `RallyPromptTests` | Press waits when the offer changes (U-86) |
| 53 | client `OutcomePointer.cs`, `OutcomeLayout.cs`, `ViewPlaces.cs` | `OutcomeCardTests`, `CampaignHudTests` E147; the real picture and sound: window, open | Places follow the window size (U-89) |
| 54 | `RunCampaign.cs:108`, `core/snapshot` | `CampaignCoherenceTests` E152, E155, E157 | no; also my own run in 4.3 |
| 55 | same | `CampaignCoherenceTests` E156; `CampaignConvergenceTests` E158 | no |
| 56 | `core/projections`, client `FoundationPublicWorld.cs` | `FourPeers_WholeCampaign_Converge`, E163; headless drivers, not run by me | no |
| 57 | no code; the closing run of the phase | plan 08-42, open | open for every change |

Section 17.7: each of its rules matches a row above. D-01: 20, 21, 25. D-02: 28. D-03: 23. D-04 and D-08: 25 to 29. D-05: 37, 40, 41. D-06: 43. D-07: 30 to 34. D-09: 05, 51. D-10: 06, 50, 52. D-11: 38, 52. D-12: 44, 46, 49, 53. "Configuration": 17, 18. I saw no difference between that text and the code.

##### 4.2 The order of one host step

`core/session/SessionRevisions.cs:29-251`:

1. Return at once when the run is lost.
2. `RunProjectiles.Advance`: walking in slices, shots in flight, impacts and deaths; then participants and the check of the inventory.
3. `HostileContacts.Follow`.
4. `RunCamp.Advance`: old events, clock, territory, sites, resources, tower guards, decisions of the people.
5. `CampActionPhase.Act`: defending strikes, upkeep, assault, role, gather, hunt, haul, build.
6. `ZombieStrikes.Act` with `ContactSlots.Grant`; `ApplyDeaths` for the new dead; inventory and world checks.
7. `RunCampaign.Settle`: `PortalDamage` → `ZombieExit` → `CampaignClock.Cross` (at each boundary the releases before it, then nightfall or dawn) → `PortalDefenders` → `PortalRetaliation` → `ReleaseQueue` → `OutcomeRules.Judge` → only while not lost: `SideAllocation` → `AssaultProgress` → `ExploredGround` → `ZombieTargets` → `DropHits`.
8. Loot and rest, `RunSuccession`, `AssaultProgress.ReleaseControlled`, `RunPosture`, `RunCamp.Reconcile`, publication.

A command passes the same `Settle` with an empty interval.

I found no rule that reads a moved value too early or too late:

- The camp works with the campaign of the **start** of the step (`CampInterval.Campaign`). `GuardErrand`, `AssaultDuty` and `RoleDuty` all use this same one. A send or a recall is a publication of its own, so the next step sees it.
- Every hit of the step is made in points 2, 5 and 6, before `PortalDamage` and `Judge`. A last portal and a last survivor therefore meet in one judgment.
- The defended side, the strike places and the errand do not depend on each other within one step.
- A survivor who takes over the last member of a squad on its way back leaves an order "Returning" with 0 on the way for one publication. The wire accepts this row and the prompt shows the blocked text. The next step closes the order.

##### 4.3 Save, load, go on

| Fact that no save holds | Is it derivable? |
| --- | --- |
| Hits on portals of the step (`PortalHits`) | Yes: `DropHits` empties them before each publication, so a save never meets one |
| The time when a portal is free again | Yes: from `StartedAt` and the inputs of its waves |
| Stage | Yes: from the day |
| Counts of the rally, `OnTheWay`, next portal | Yes: calculated from warriors, orders, activities and explored ground |
| Haul board and its tried trips | Yes: made new in each step |
| Ends of arrows (`CombatState.Marks`, 1 s, 3 s in the ground) | No, on purpose: only a picture and a sound (`ProjectileMark.cs`) |
| The secret of the run | No, on purpose: the save has the seed that comes from it, and nothing else needs the secret |

**Own proof.** A small program of mine played whole fights with the built core: 19 warriors, two paid assaults, destroyed portal, defenders, retaliation, two nights. Every eighth step it restored the save into a fresh session and let both go on side by side for about twelve steps.

| Run | Comparisons | Different saves | Different public worlds |
| --- | --- | --- | --- |
| `camp-siege`, 1,600 s, steps of 250 ms | 7,040 | 0 | 2, only `Impacts` (the arrow ends from the table) |
| `camp-siege`, 700 s, random steps of 1 to 899 ms | 1,947 | 0 | 0 |
| `camp-siege`, 300 s, steps of 1,000 ms | 324 | 0 | 0 |
| `camp-last-portal`, 1,100 s, random steps | 2,972 | 0 | 0 |

Limits of this proof: public rows were sorted by ID first, and a public difference counted only 2.5 s after the save. No run ended with a victory or a defeat, and only the host was connected. `CampaignCoherenceTests` and `CampaignConvergenceTests` cover those cases.

##### 4.4 Four peers

None that I found. The picture of the host and of each guest comes from the same document (`RunProjections.Public`, `RunProjections.cs:44`), and nothing in it depends on the reader.

- **Counts and "Returning":** calculated once in `RallyOffer.For` and sent as numbers. A client calculates none of them again.
- **Arrows, spits and impacts at the border:** the core filters them (`CampaignProjections.cs:87,96`), so an arrow disappears for everybody in the same revision.
- **Explored ground and outcome:** plain rows of the same document.
- **Private and allowed to differ:** money, reach and the reason of a refusal. A guest can press with an old offer; the host then answers `StaleQuote` and takes no money.
- **Own proof for hidden facts:** two more runs of 330 s with the ground explored to 120 u at the start. In every step I compared the public world with the full state: 28,331 zombie rows inside explored ground, each living one present; 1,547 outside, none named; no arrow, impact, pile, survivor body or portal outside; no ID of an unknown portal in the text.

##### 4.5 Changed tests of `dev`

I listed all existing files that changed under `src/godot-game/tests` and compared their removed lines with the tables of `08-REVIEW.md`.

- **No changed expected value and no weaker check is missing.** The files without a row lost only lines that came back with `secret:`, which the rule at line 1143 excludes.
- Six files that only grew have no row, although others of this kind have one: `FoundationLanAdmissionTests`, `SurvivorsBowTests`, `SurvivorsUiStateTests`, `TrajectoryTests`, the helper `SoundStage` (new parameter `y = 0`, old calls unchanged) and `verification/docs/README.md`. See suggestion 1.
- `PlantArtTests` changed only through the merge of `dev` (#48).

#### 5. High threats

| Threat at the seams | Code | Test |
| --- | --- | --- |
| A guest learns hidden facts | `CampaignProjections.cs:28-101`, `RunProjections.cs:159,175` | `CampaignWireTests.Hidden_Facts_AreInNoByte`, `Arrow_AtAPortal_...`; own proof in 4.4 |
| A player calculates the future waves | `RunCampaign.cs:223`, `FoundationCoordinator.cs:86` (random secret of 32 hexadecimal digits) | `CampaignWireTests.Host_EachRun_HasSeedsThatNobodyCanCompute`, `CampaignRoot_Seeds_FollowTheSecret...` |
| A command is paid or done twice | `RallyActions.cs:22,64` | `RallyOrderTests` E106, `CampaignConvergenceTests` E158 |
| A guest continues for all | `VictoryDismissal.cs:13` | `CampaignWireTests.Continue_OnlyTheHost` |
| A forged save changes the campaign | `CampaignChecks.cs` | `CampaignRootTests.CampaignChecks_*`, `CampaignCoherenceTests.Malformed_...` |

#### 6. Questions and suggestions (do not block)

1. `08-REVIEW.md` says that every changed test file of `dev` has a row, and also that a check that was only added needs none. Add the six names of 4.5 to the existing row "Only added tests or helpers".
2. The rows `Defenses` and `Loot` of the public world have another order after a load than before it: the save sorts by ID, the running session keeps the order of building. All peers still see the same document, and I found no rule that depends on the order. Sorting them in `RunProjections.Public`, as the portals are, would make a comparison before and after a load in phase 9 simpler.
3. The seed has only 32 bits. A player with a changed client could in theory try all seeds against the zombies he has seen. For a LAN game among friends I see no reason to act.
4. An arrow in the ground is gone after a load. This is on purpose; phase 9 should not take it for a fault.

#### 7. Checks with real results

- Built tests, first run: 12 classes (`CampaignConvergence`, `CampaignCoherence`, `CampaignWire`, `AssaultReturn`, `OutcomePrecedence`, `RallyPrompt`, `GuardErrand`, `WarriorAllocation`, `ZombieTarget`, `CampaignRoot`, `CampDefeat`, `RallyOrder`): 541 passed, 0 failed, 0 skipped.
- Built tests, second run: 24 classes, the other classes of the AC table (without `EffectLedgerTests`) and `HostileRows`, `FoundationLanAdmission`, `WarriorHaul`, `CampRefill`, `CampRoles`, `CampSeam`: 578 passed, 0 failed, 0 skipped.
- `node --test campaign-prohibitions.test.cjs`: 19 passed, 0 failed.
- `edge-check.cjs 08`: exit code 0.
- Own program `L10-try` (source kept, `bin` and `obj` deleted): results in 4.3 and 4.4.
- **Not done:** no build of the solution, no `check.cjs`, no game, no driver, no window row, no `CampaignCostTests`, and no mutation of a rule. "Which test fails without it" in 4.1 is therefore a reading, not a measurement.
