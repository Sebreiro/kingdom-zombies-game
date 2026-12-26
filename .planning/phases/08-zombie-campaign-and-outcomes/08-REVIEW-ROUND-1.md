# Review round 1: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `8bea977d26d82b14d203f50d7691c26270dd0677`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Round 1, lane L01: Campaign root, clock and saved state

#### 1. What was read

- Commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0`.
- All 19 files of the lane were read completely.
- Also read completely for the callers: `SessionPersistence`, `SessionRevisions`, `RunCampClock`, `CombatState`, `ContactSlots`, `ZombieStrikes`, `ZombieShots`, `ZombieExit`, `FallenRows`, `HostileContacts`, `DawnRetreat`, `ZombieTargets`, `RegularWaves`, `ReleaseQueue`, `PortalDefenders`, `PortalRetaliation`, `ZombieSpawner`, `PortalDamage`, `OutcomeRules`, `ExploredGround`, `SideAllocation`, `AssaultProgress`, `CampaignMapTests`. Read in part: `CampaignConvergenceTests` (E158 to E164), `RunCombat`, `ZombieBelongings`, `PortalReader`, `ZombieTargetTests` (only the diff of `1776bddf`), `ReleaseQueueTests`.

Paths below are relative to `src/godot-game/`.

Nothing in the game calls `TryRestoreRunSnapshot` yet (only tests and the core). So findings 01, 02, 03 and 05 cannot reach a player of this build. They reach him as soon as Phase 9 loads a file. They are reported because T-08-26, T-08-27 and T-08-161 promise the protection in this phase.

#### 2. Findings

##### R1-L01-01 (P2, confirmed): a save with a contact of a zombie that does not exist yet loads, and later stops the host for good

- **Place:** `core/campaign/CampaignChecks.cs:183` (`ValidateZombies` checks records against bodies, but nobody checks `World.Hostiles` against bodies) and `core/campaign/waves/ZombieSpawner.cs:35` (`taken` holds only the IDs of the population).
- **Condition:** the saved world has a row in `Hostiles` with the ID `zombie-00000N`, there is no body with this ID, and N is higher than `LastZombie`.
- **What happens:** the save loads. When the spawner reaches number N, it adds a second contact with the same ID. `tick.World.Validate()` in `SessionRevisions.FinishStep` (`core/session/SessionRevisions.cs:176`) throws `InvalidDataException RUN_WORLD_FIXTURE_ID` out of `Step`. Nothing is published, so the next step tries the same spawn and throws again.
- **Consequence:** the time of the run stands still for ever, for the host and for all guests.
- **Rule:** T-08-26 and T-08-161 (high); U-64 ("refuse the ones that can break a run"). The comment of `NextId` names this danger for bodies ("two bodies with one ID would break the run") but forgets the contacts.
- **Steps:** own program, `contact 1`: siege run at 1,500,500 ms, one extra contact `zombie-000008` (`LastZombie` is 7). It loads. Then 596 of 600 steps of 100 ms throw, the first one after 500 ms, and the time stays at 1,500,900 ms. With number +3, 446 of 600 steps throw. The random search in section 8 found the same fault without a hint.
- **Correction:** refuse a contact with the form of a zombie ID that has no body, or add the contact IDs to `taken`. The first one is better, because a contact without a body also keeps people in danger.

##### R1-L01-02 (P2, confirmed): the limits of the waves do not limit the release

- **Place:** `core/campaign/CampaignChecks.cs:33` (`MaximumWaves`) and `:166` (`ValidTimes`).
- **Condition:** the limits count each wave alone: 256 waves with 1,000 zombies each and a window of 1 ms, all ready long ago. Each one is valid, so one step may release 256,000 zombies.
- **What happens:** `ReleaseQueue.Drain` starts one overdue wave after the other in the same step.

| Save | First step of 16 ms | Second step |
| --- | --- | --- |
| 10 waves of 1,000 | 0.8 s, 10,007 zombies | 0.5 s |
| 60 waves of 1,000 | 2.7 s, 60,007 zombies | 8.5 s |
| 256 waves of 1,000 | 9.9 s, 256,007 zombies | not done after more than 150 s, stopped |

- **Consequence:** a small damaged or changed save (some 10 kB) freezes the host. This is the case that T-08-27 (high) names: "Forged counts and windows make the release loop long".
- **It is no state of the rules either:** the comment of `ReleaseQueue.Drain` says that "every start that was possible has happened". So a waiting wave whose ready time is past, at a source without a running wave, cannot come from play. The same is true for a started wave whose window is over.
- **Test:** `CampaignChecks_ImpossibleWaves_AreRefused` checks each limit alone, and `ReleaseQueueTests.Release_ForgedWaves_EndWithoutAnError` has one overdue wave only. Neither sees the sum.
- **Correction:** refuse the overdue states (a started wave with `StartedAt + WindowMs <= now`; a waiting wave with `ReadyAt <= now` and no started wave at its source). Test setups that use such a wave on purpose need a change (`Release_ForgedWaves_...` starts one at 0 ms). Or limit the sum of the unspawned zombies.

##### R1-L01-03 (P3, confirmed): a run with high numbers writes saves that it cannot load again

- **Place:** `core/campaign/CampaignChecks.cs:38-41` (comment and `MaximumIssued`), `:186` (`Ascending`), `core/campaign/waves/ZombieSpawner.cs:72` (`AddRange` at the end).
- **Condition a:** a loaded save has `LastZombie` near 999,999. The ID has six digits, then seven. In ordinal order `zombie-1000000` stands before `zombie-999999`, but the spawner puts it at the end. The next save is refused with `RUN_SNAPSHOT_CAMPAIGN_ZOMBIES`.
- **Condition b:** a loaded save has a counter at exactly 1,000,000,000. The check accepts it, the next wave, zombie or order makes 1,000,000,001, and the next save is refused with `RUN_SNAPSHOT_CAMPAIGN_COUNTERS`.
- **Consequence:** the player plays on and saves, and the save is worthless. No honest run reaches such numbers, so only a changed save gets there. That is why it is P3.
- **Comment and test:** the comment says "from here every rule can still count on". `CampaignCoherenceTests.HighestNumbers_LeaveRoomForTheNext` (line 466) lets exactly one zombie spawn from the limit and never saves and loads the run after it, so it cannot see either fault.
- **Steps:** program `issued 999996`: loads, and the save after 30 s is refused. The last IDs are `zombie-999999, zombie-1000000`. Condition b came from the random search (`LastZombie=1000000000`, refused after the next spawns).
- **Correction:** the lowest cost is a limit for `LastZombie` far below 999,999 for a loaded save, or a sorted insert plus a limit for the load that is higher than the one from which a run may start.

##### R1-L01-04 (P3, confirmed): `Phase08_E017` cannot fail when dusk and dawn act in the wrong order

- **Place:** `tests/verification/CampaignClockTests.cs:63`.
- **Condition:** the test steps from 599,000 to 901,000 ms, over dusk 1 and dawn 2. The first night with a wave is night 2, and there are no zombies. So nothing happens at either boundary except the two markers, and each marker is written alone. `Crossed` asks `CampaignClock.Due` again and does not see in which order `Cross` acted.
- **Fault that the test misses:** `CampaignClock.Cross` runs the list from the newest to the oldest. The claim "gives the same markers, waves, trigger number" compares two empty lists of waves.
- **Steps:** program `cross`: the rules of both boundaries in the right and in the reversed order. From 599,000 ms the campaigns are byte for byte equal, so E017 stays green. From 1,499,000 ms (dusk 2 and dawn 3) they differ.
- **Rule:** edge E017 ("dusk first and dawn second"); question 1 for every lane.
- **Not checked:** whether another test would see the reversed order. `Phase08_E085` and `Nightfall_InsideALongStep_KeepsTheLateOnes` have only one boundary in a step.
- **Correction:** the same test over dusk 2 and dawn 3, with a check that the regular waves have released zombies and that these are in retreat at the end. The code itself is right today, see question 3 of the lane.

##### R1-L01-05 (P3, confirmed): a saved strike time without an upper limit now holds a strike place for ever

- **Place:** `core/snapshot/SnapshotPopulationValidation.cs:152` and `:170-171`.
- **Condition:** a save where zombies have `StruckId` and an `AttackAvailableAt` far in the future, for example 1e27. Only "not negative" and "later than the strike" are checked.
- **What happens:** since `1776bddf` such a zombie keeps its place at the struck target while it stands in reach. Three of them take all places at a person. In `dev` and before the commit the missing limit cost only the strikes of that zombie itself.
- **Consequence:** nobody can strike this person (or structure) any more. U-74 and the commit say that a place is held "for one interval at most, so nobody is blocked for ever".
- **Steps:** program `hold`: five zombies in reach of `survivor-02`, three with `StruckId`. With a ready time of now + 1,000 ms the two free zombies get places after one hour. With 1e27 the same three still hold all places after one hour, and the two others get none.
- **Correction:** accept `AttackAvailableAt` only up to `StrikeAt` or now plus the longest duration of a table (600 s, `RunDefinitions.MaximumDurationSeconds`), and add the case to `Slot_StruckTargetInASave_IsChecked`.

#### 3. Questions

##### For every lane

1. **Can a test pass without a case?** Yes: `Phase08_E017` (R1-L01-04), and the tests of the limits of waves see only one large wave (R1-L01-02). The other tests of the lane name what they expect: E152 compares the facts of each capture point, and `Baselines_HaveWhatThePointsNeed` guards the four starts.
2. **Hidden facts for a guest?** Not from this lane. `StruckId` is in no projection: `core/projections/HostileProjections.cs:151` sends time, aim and count of a strike only. The markers of the campaign are searched for in E022, the seed, the waves and hidden portals in E164.
3. **Changed tests of `dev`?** The three test files of the lane are new. Their later changes (four setups that count a defense, U-43 and U-64) lose no check.
4. **Table values from the table?** Yes. The fixed limits in `CampaignChecks` are not values of a table, and the readers have the same upper limits (`PortalReader.cs:90`, `ProgressionReader.cs:16-19`, `RunDefinitions.cs:21`), so no accepted table makes a value that a save refuses.
5. **Does a restored run go on in the same way?** Yes. 150 restores in a row, one after each step of about 100 ms in a night fight, all with at least one `StruckId`, gave equal bytes after the next step. E155 does the same around 32 capture points.
6. **Wrong comments?** `CampaignChecks.cs:38-39` (R1-L01-03).

##### Own questions

1. **Can a changed save make an impossible state or stop the host later?** Yes, in two ways that do harm (R1-L01-01, R1-L01-02) and two that do less (R1-L01-03, R1-L01-05). A random search over 16,112 single changes of the campaign, the hostile rows, two people, the combat part and the contacts let 3,070 load. Each of these then ran 0, 16, 100, 1,000, 5,000 and 60,000 ms and was saved and loaded after each step. Only R1-L01-01 threw, and only R1-L01-03 b refused its own save.
2. **Does an older save without `StruckId` load, and are wrong values refused?** An older save loads (all rows without the member) and goes on. Zombies in the middle of a cooldown lose their place for the rest of that one interval, which is acceptable. Refused: empty text, blank, 129 characters, a number, an object, a list, a wrong member name, a strike target without `StrikeAt`, without a ready time or with an aim, and a strike in the future. Accepted: an ID that nobody has, the ID of the zombie itself or of another zombie, and 128 characters. These do no harm, because `ContactSlots.KeepStruck` only compares the text with targets in reach. The ready time without a limit is R1-L01-05. The host itself never writes a refused combination: `RunCombat.Pay` clears the member, and only `StrikeAt` sets it after a payment without an aim (`core/combat/RunCombat.cs:111` and `:277-281`).
3. **One long step like many short ones?** Yes for the campaign. From 1,499,500 ms, one step and steps of 1,000 ms over 1, 200, 302, 901, 1,202 and 1,802 s (up to three dusks and two dawns) gave the same markers, waves, trigger number and last zombie number. Places and fights differ, because people decide once for each step. U-32 and U-64 do not touch this, and the game steps once for each frame.

#### 4. High threats

| Threat | Code | Test that fails without it | Verdict |
| --- | --- | --- | --- |
| T-08-26 forged waves, portals, zombies, outcome | `CampaignChecks.Validate`, called in `RunSnapshotCodec.ValidateRun` | `CampaignRootTests.CampaignChecks_*` and `CampaignCoherenceTests.Malformed_CampaignPart_IsRefusedWhole` | Gap: R1-L01-01 |
| T-08-27 forged counts and windows | `CampaignChecks.ValidateWaves`, `ValidTimes`, `ValidInputs`, `ValidateExplored` | `CampaignChecks_ImpossibleWaves_AreRefused`, `CampaignChecks_ImpossibleSpans_AreRefused` | Not prevented: R1-L01-02 |
| T-08-161 changed snapshot | `RunSnapshotCodec.Decode` builds and checks a candidate before `SessionPersistence.InstallRunDocument` | `Malformed_CampaignPart_IsRefusedWhole` compares root, bytes and revision | Refusal as a whole is proved. Gaps in what is refused: 01, 02, 05 |
| T-08-162 names as keys | Leases, orders and payers use IDs only | `CampaignConvergenceTests.Phase08_E161_...` with equal, foreign and decomposed names | Proved |
| T-08-163 a restore repeats something | Day markers in `CampaignClock.Due`, `LastDefenseAt` and `Defenses`, receipts in `SessionPersistence` | `Phase08_E153`, `Phase08_E155`, `Phase08_E157`, `Phase08_E021` | Proved |
| T-08-SC packages | Only resources were added to the `.csproj` of the core. No lock file changed | Not a test; checked in the diff | Fine |

The medium threats T-08-28, 29, 30, 164 and 165 have the tests that the plans name. T-08-165 is weak in the same places as T-08-27.

#### 5. Edge cases

E001 to E008 and E152 to E164: all proved, and each test can fail. Outside the list of this lane, but in a file of it: E017 is weak (R1-L01-04). E016 and E018 to E022 are proved.

#### 6. Hand-off rows

- **H-03:** fine. A quality that is gone gets the closest earlier one in ID order (`ZombieBelongings.QualityOf`), and the check asks only for a valid ID. `ChangedTables_KeepWaitingWaves` and `CampaignChecks_ChangedTable_IsNoReason` cover it.
- **H-04:** two started waves at one source and a defense above the counter are refused. `Defenses` is always below `NextTrigger`, which has the limit 1,000,000,000. Missing: overdue waves (R1-L01-02) and the limit itself (R1-L01-03).
- **H-05:** an older save loads, and wrong forms are refused. Open: the ready time (R1-L01-05).
- **H-44:** known. The size of `CampaignChecks` is no fault.

#### 7. Questions and suggestions

- The summary of `CampaignChecks` names two odd states that are accepted on purpose. U-64 names three more. One sentence with a link to `Harmless_States_NeverMakeAWaveTwice` would help the next reader.
- `Slot_StruckTargetInASave_IsChecked` could also have a text of 129 characters. The code is right.
- The number of the saved format stays 1, although a save of `dev` without `Campaign` no longer loads (it is refused as a damaged document). No player has such a save. Is a new number wanted when Phase 9 writes the first files?

#### 8. Checks

- Built tests: `CampaignClockTests`, `CampaignRootTests`, `CampaignCoherenceTests`, `CampaignMapTests`, `CampaignConvergenceTests`: 223 of 223 pass in 17.6 s. Methods `*Slot_*`: 10 of 10 pass.
- Own console project in `.local/temp/review-round-1/L01-try/` against the built `KingdomZombies.Core.dll`: `struck`, `issued`, `mass`, `contact`, `long`, `cross`, `hold` and `fuzz` (286 s). Its `bin` and `obj` are deleted; the source and `fuzz.txt` stay.
- `cross` calls the real rules, but the loop of `CampaignClock.Cross` is copied into the program, because the order had to be turned around.
- Not looked at: the parts of a save outside the campaign, the hostile rows, two people, the fights and the contacts. The random search changed one value at a time, took about a third of the possible changes and did not touch the camp, the items, the loot or the receipts. Pairs of changes were not tried. No engine test, no game and no `check.cjs` ran.

## Lane L02: session and outcome (round 1)

#### 1. Scope

- Commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- All 15 files of the lane were read completely. None is left out.
- Callers and consumers in other lanes were read as far as needed. Only in part: `SnapshotHistoryValidation`, `RunSnapshotCodec`, `RunItemActions` (to line 306), `RunProjectiles` (to line 200), `CampCombatFixture` (to line 200), `FoundationCoordinator` (60-330), `FoundationRunRouter` (60-260), `OutcomeCard` (from line 60).
- `docs/code/README.md` was not read.

Result: P0: 0, P1: 1, P2: 0, P3: 3.

#### 2. Findings

##### R1-L02-01 (P1): every guest can compute the seed of the campaign from the public session ID

- **Place:** `src/godot-game/core/campaign/RunCampaign.cs:223` (`SeedOf`). The key comes from `core/session/SessionOpening.cs:83` and `:114-115`.
- **Condition:** every LAN run. The seed is the plain FNV-1a hash of `"campaign:" + sessionId`. Each guest gets the session ID, and the LAN advertisement contains it too (`game/foundation/network/DiscoveryCodec.cs:16`).
- **Consequence:** a changed guest client knows the type and the belongings of each regular zombie before it exists. It does not learn the time or the place from this, and it can change nothing.
- **Rule:** 08-PLAN-OUTLINE line 295 "Never on the wire: seed"; T-08-118 (high); `core/docs/README.md`, "What a guest never gets: the seed".
- **Confirmed.** Own program with the built core and a new GUID as session ID: the computed seed was equal to `Campaign.Seed`. Type and belongings of 12 of 12 zombies of night 2 were predicted correctly before they appeared.
- **What the tests miss:** `CampaignWireTests.Hidden_Facts_AreInNoByte` writes the fixed seed 1873124990 into the run, so it cannot see how a real seed is made.
- **About the severity:** P1 follows from the definition in the brief ("hidden facts to a guest"). Threat T-08-35 (08-07-PLAN) accepts guessable rolls as low, because "a player gains nothing from knowing it". The result above shows that this reason is not right. The practical damage is small, so the orchestrator may lower it.
- **Correction:** draw a random seed on the host for a new run and give it to `RunCampaign.Initial`. The saved run already contains the seed. Tests can pass a fixed one.
- The same fault is in the answer of lane L10 as R1-L10-01. I found it before I saw that answer. Count it once.

##### R1-L02-02 (P3): a saved run with a dead player who was not ready yet cannot be loaded

- **Place:** `src/godot-game/core/snapshot/SnapshotPopulationValidation.cs:59-62`.
- **Condition:** a guest has joined (`AddParticipant`) but has not confirmed the first state (`MarkReady`), and his survivor dies in this time. The capture then holds a participant without a living lease and with `Ready` false. The check asks for `participant.Ready && death`.
- **Consequence:** `TryRestoreRunSnapshot` refuses a capture that a valid session made, with `RUN_SNAPSHOT_PARTICIPATION`. The whole run is refused. No code of the game calls capture or restore today, only the core and the tests, so no player can lose a run by it now. That is why it is P3. It becomes P0 when saving is added.
- **Rule:** a captured run must be restorable (question 5 of the brief).
- **Age:** the rule is the same on `dev` (lines 57-60 there). Phase 8 did not write it.
- **Confirmed.** Own program: join without `MarkReady`, death by real strikes, capture, restore gives false. The same steps with `MarkReady` give true. A random test also met it in 7 of 54 runs, and in 0 of 60 runs in which each guest was made ready at once.
- **Correction:** remove `participant.Ready &&` from the condition, or explain why a player who is not ready cannot have a death. Add a test with a guest who is not ready.

##### R1-L02-03 (P3): `Phase08_E123` still cannot fail because of a retreat order at the victory (H-09)

- **Place:** `src/godot-game/tests/verification/CampVictoryTests.cs:62-64`.
- **Condition:** the test looks at the zombie only after one more step of 1,000 ms. In that step `ZombieExit` finds no living portal and ends every retreat. A wrong order from the victory step is gone before the check.
- **Missed fault:** `DawnRetreat.Send` gives a retreat order at the dawn although all portals are destroyed (guard at `DawnRetreat.cs:36`).
- **Rule:** E123, "orders no retreat"; the test must be able to fail for its subject.
- **Confirmed.** I removed the guard in a copy of the core. E123 stayed green. Three tests of `ZombieRetreatTests` failed: `Phase08_E087` (case "all"), `Phase08_E089` and `Retreat_AfterVictoryOrDefeat_GivesNoOrder`. So the rule is protected, but not by the test that carries the number of the edge case. This is why it is P3 and not P1.
- **Correction:** check mode and destination in `won` before line 62, and keep the check after the extra step.

##### R1-L02-04 (P3): no test covers the empty waiting list after a defeat in a step

- **Place:** `src/godot-game/tests/verification/CampDefeatTests.cs:382-409`; the unprotected code is `core/session/SessionRevisions.cs:184`.
- **Condition:** `AfterDefeat_WaitingRespawn_GetsNobody` makes the main building fall with `Batter`, which goes through `TryPublish` (line 106). In a normal game the building falls in a step, which uses the other call of `WhileOpen` (line 184).
- **Missed fault:** without `WhileOpen` in line 184, the request of a dead player stays in the lost run, and his private view stays at "Waiting".
- **Rule:** hand-off row H-08.
- **Confirmed.** With this call removed, all 1,077 tests of 51 classes that touch succession, the end of a run or leaving players stayed green. Own program with a hostile arrow on the main building: 0 waiting requests with the real core, 1 with the changed core.
- **Limit:** the effect is small. When the next player leaves, `TryPublish` empties the list, and in my program the waiting player got no survivor in either case.
- **Correction:** run the test a second time with an arrow and a step, as `DefeatTracer_ArrowDestroysTheMain_StopsTheRun` does.

#### 3. Questions

**For every lane**

1. *Can a test pass without having seen a case?* Yes, two: R1-L02-03 and R1-L02-04. The other tests of the lane check the state before and after, and 17 of 18 broken rules of my second set were found.
2. *Hidden facts for a guest?* Yes, the seed (R1-L02-01). In the files of this lane I found no other: `SessionAuthority.ReadRunPublic` (38-55) keeps the public world only for the same root.
3. *Changed `dev` tests?* None of the three test files of the lane existed on `dev`, so there is nothing to compare.
4. *Table values?* The files of the lane contain no balance value of their own. The respawn delay comes from the definitions.
5. *Does a restored run go on the same way?* Yes, with the exception R1-L02-02. In 60 random runs, 1,177 restores gave the same bytes, and the runs went on equally.
6. *Wrong comment, name or page?* None found in the lane. The order in `core/docs/README.md` agrees with `RunCampaign.Settle`.

**For this lane**

- *Does defeat always win over victory in the same moment?* Yes. `OutcomeRules.Judge` runs after everything that can kill or destroy, and it looks at the defeat first. A copy with the reversed order failed 11 cases.
- *Which commands still change something after a defeat?* Only `MarkReady`, `RemoveParticipant` and `Close`, as U-07 plans it. `TryAccept` may still store the held movement of a player, but nobody moves. `PlaceFixtureSuccessors` (`SessionAuthority.cs:139-157`) has no check of the end, but it exists only in debug builds.
- *Can a guest close the victory card or start a run?* No. `VictoryDismissal.cs:19` accepts only the binding "local", no message for it exists, and a guest has no session object. The defeat screen gives a guest only the main menu.

#### 4. High threats

| Threat | Code | Test that fails without it |
| --- | --- | --- |
| T-08-96, a guest closes the shared card | `VictoryDismissal.cs:19`; `FoundationCoordinator.DismissVictory` needs a session | `Phase08_E128_Continue_BelongsToTheHost` (seen to fail with the check removed) |
| T-08-97, commands after the defeat | `Open` in `SessionCommands.cs:252`, `SessionAuthority.cs:105`, `SessionPostures.cs:139`; the ended branch in `SessionAuthority.cs:182-187`; `FoundationSession.AddParticipant` (112-119); the start of `SessionRevisions.Step` | `Phase08_E121_AfterDefeat_NothingChanges`. It failed for join, rest, reach, respawn and wire actions, each with its check removed. For the step: `DefeatTracer`, `AfterDefeat_HeldMovement_MovesNobody`, `Phase08_E120` and others. The check in `SessionCommands` was only read, not removed. |

#### 5. Edge cases E115 to E135

- **E123 is weak:** R1-L02-03.
- All others can fail. By experiment: E120 to E122, E124 to E135. By reading only: E115 to E119.

#### 6. Hand-off rows

- **H-01:** no fault found. In 114 random runs with waves, deaths, defeats and restores, `RunInventoryRules.IsValid` was true after each operation, until a run ended or stopped at R1-L02-02.
- **H-02:** no fault found. `HostileContacts.Follow` changes only contacts of existing bodies. `RunWorld.Validate` passed after each operation of the same runs.
- **H-08:** the code is right in both ways and joining a lost run has its own text. The test covers only one way: R1-L02-04.
- **H-09:** no, it still cannot: R1-L02-03.

#### 7. Questions and suggestions

- After a defeat by the main building, the private view of a dead player says "Ready" (`RunSuccession.ViewStatus`, 200-221), but a request gets "Defeated". The defeat screen covers this view, so a player should not see it. `ViewStatus` could ask for `Campaign.Ended` first.
- `CampaignChecks.ValidateOutcome` accepts a saved run whose defeat is earlier than its victory. Is this wanted? It belongs to L01.

#### 8. Checks

- Built tests of the repository, `CampDefeatTests`, `CampVictoryTests`, `OutcomePrecedenceTests`: 81 of 81 passed. The test DLL is from 04:18, after the last commit that changed the core or the tests (04:10).
- Copy of the core in the scratch folder, unchanged, with `ZombieRetreatTests` added: 119 of 119 passed.
- 19 broken rules, each in the copy of the core, one at a time. The first is the missing guard in `DawnRetreat`: found by `ZombieRetreatTests`, not by E123. Of the other 18, 17 were found by tests and 1 was not (R1-L02-04).
- The surviving one was repeated with 51 classes: 1,077 of 1,077 passed with and without the fault. The full test set was not run.
- Random test of the session: 54 runs with guests who are sometimes not ready (7 stopped at R1-L02-02, no other fault), then 60 runs with ready guests (no fault; 27 defeats, 23 of them after a victory). It checked the outcome, the end of all changes after a defeat, the inventory, the world and the restore.
- Small programs for R1-L02-01, R1-L02-02 and R1-L02-04, results as written above.
- Not done: no start of the game, no engine test, no real network. The client parts were only read.
- Scratch sources are in `.local/temp/review-round-1/L02-try/`. The copies of the core and of the test output, and all `bin` and `obj` folders, are deleted. No tracked file was changed.

## Round 1, lane L03: Tables and their loaders

#### 1. Lane, commit, files

- Commit read: `8bea977d` (`HEAD` was `b57a98f7`; `src/` has no difference between the two). Base: `f52d3ca0`.
- All 27 files of the lane were read completely.
- Read in part, as callers and consumers: `CampaignChecks` (whole), `SnapshotHistoryValidation`, `SnapshotPopulationValidation`, `RunSnapshotCodec`, `SessionOpening` (whole), `ZombieBelongings` (whole), `LoadoutRolls` (whole), `WeightedPool` (whole), the wave rules, `PortalDamage` (whole), `InventoryCellSearch` (whole), `ActorProfile` (whole), `ZombieTargets`, `RallyOffer`, `JsonFields` (whole), `InventoryDefinitionsReader` (whole), `RigBodies`, `EffectLedger`, `SplashView`, `RegularWaveTests` (E058 to E064), `PortalDefenseTests` (E068), and the packaged tables DT-02, 05, 12, 13, 14, 15.

The packaged tables are correct. Every finding needs a changed table. The files are the place where the creator changes the balance (U-06), so a table that the loader accepts must work.

"The experiment" below is my small program in `.local/temp/review-round-1/L03-try/Program.cs`. It loads the real `KingdomZombies.Core.dll` with edited tables.

#### 2. Findings

##### R1-L03-01, P2: `cooldownSeconds` 0 loads and gives a run that no save can hold

- **Place:** `src/godot-game/core/campaign/definitions/PortalReader.cs:133` (`defenseCooldown: Time(..., minimum: 0)`); the limit that it breaks is `src/godot-game/core/campaign/CampaignChecks.cs:33` and `:129` (`MaximumWaves = 256`).
- **Condition:** `defense.cooldownSeconds` in `portals-assaults.json` is 0. `docs/content/fields.md:3585` also gives 0 as the allowed minimum. Then each step with a hit on a portal adds one defense wave (`PortalDefenders.Provoke`), and a portal releases only one wave for each `releaseSeconds` (10 s). The rest waits.
- **Consequence:** After about 260 steps with a hit, the queue has more than 256 waves. A snapshot of this run is written, but the restore refuses it with `RUN_SNAPSHOT_CAMPAIGN_WAVES`. A farthest portal has 8,000 health, so 300 blows of 8 damage take only 2,400 of it. The same growth, only slower, comes from every cooldown that is much shorter than the release time.
- **Rule:** The own question of the lane, U-36 and U-38 (the loader refuses a table that a restore would refuse), T-08-16 ("relations are checked").
- **Confirmed.** Experiment D: 300 hits of 8 damage on `left.portal.3`, one each 100 ms. With 30 s the save restores. With 0 s there are 298 waves, the portal has 5,600 health, and the restore fails.
- **Possible repair:** a lower limit for the cooldown, for example not shorter than `releaseSeconds`, with a test like `CampaignCounts_AboveTheSavedLimit_AreRefused`. The documented range must follow.

##### R1-L03-02, P3: The loader accepts texts that a restore refuses

- **Places:**
  - `src/godot-game/core/campaign/definitions/CampaignFields.cs:97-102`, used for `qualityId` in `ZombieLootReader.cs:118`: `Word` accepts a text of spaces only. `CampaignChecks.cs:178` asks `RunCamp.ValidId`, which refuses it.
  - `src/godot-game/core/campaign/definitions/PortalReader.cs:344-350`: portal IDs come from the map with up to 128 characters. A retaliation wave has the ID `wave.retaliation.<portal>.<portal>`, and each zombie keeps it. `CampaignChecks.cs:192` allows 128 characters for the whole ID, so two portal IDs may have 110 together.
- **Condition:** a quality named `" "`, or portal IDs of about 56 characters and more.
- **Consequence:** The run starts and plays, but its save cannot be restored after the first wave (quality) or the first retaliation (portal IDs).
- **Rule:** as in 01: U-36, U-38 and the own question.
- **Confirmed.** Experiment C: blank quality, one hit, restore gives `RUN_SNAPSHOT_CAMPAIGN_WAVES`. Experiment E: portal IDs of 63 characters, wave ID of 144 characters, restore gives `RUN_SNAPSHOT_CAMPAIGN_ZOMBIES`.

##### R1-L03-03, P3: The proof that the guaranteed items fit tests only the highest amounts, and a smaller amount can fail

- **Place:** `src/godot-game/core/campaign/definitions/ZombieLootReader.cs:287-305`. The comment in lines 15 to 18 ("so no wave can fail over them later") is not true. The plan says the same ("the check and the generator cannot disagree").
- **Condition:** The search takes the first free cell. With fewer money stacks the first arrow stack can stand upright and take the place of the second one. Example: arrows 1x3 cells, trousers 3x3 cells, money up to 1,500 and archer arrows up to 90. Three money stacks and two arrow stacks fit; two money stacks and two arrow stacks do not.
- **Consequence:** The table loads. Later a wave rolls an archer with 501 to 1,000 money and more than 60 arrows, and `ZombieBelongings.Demand` throws `RUN_LOADOUT_GUARANTEE archer IT-02` in the middle of a night. This is exactly threat T-08-17.
- **Confirmed.** Experiment F: the load passes, and 4 of 24 combinations inside the accepted ranges throw. With the packaged item sizes (money 1x1, arrows 1x2) a brute force over all grids up to 5x5 found no such case, so it needs a change of `items.json` too.
- **Test gap:** `CampaignLoot_MandatoryItemsWithoutRoom_AreRefused` checks only the highest amounts.
- **Possible repair:** run the check for each number of money stacks from 1 to the highest; the number of stacks is small.

##### R1-L03-04, P3: Two bad values end in an error without file, field, value and reason

- **Places:** `src/godot-game/core/campaign/definitions/ZombieLootReader.cs:224` and `:247`; `src/godot-game/core/content/RunDefinitions.cs:196-198` (the list of caught errors has no `InvalidOperationException`).
- **Condition (a):** `weaponPool` is `["fists"]` with the weights `[100]`. `ReadWeapons` accepts it. The roll `spare-weapon` then has no item, and `given.Min(...)` throws on the empty list.
- **Condition (b):** a text with half of a surrogate pair, for example `"\ud800"`. `GetString` throws. The older tables have the same fault.
- **Consequence:** `Load` throws `InvalidOperationException: Sequence contains no elements`. The menu still shows "Could not start the scene", but the log names no table and no field, so the author of the table does not know what is wrong.
- **Rule:** AC-18. U-31 (1) leaves open only wrong `id`, `version`, repeated properties and broken JSON.
- **Confirmed.** Experiments A, B and B2.
- **Possible repair:** refuse a pool without a weapon by name, and add the error type to the filter in `Read`.

##### R1-L03-05, P3: `bodyRef` is checked and loaded, but it changes nothing

- **Place:** `src/godot-game/core/campaign/definitions/ZombieReader.cs:73-79` and `ArchetypeSettings.cs:19` (`BodyId` has no reader outside the tests); the real mapping is a second list in `src/godot-game/game/foundation/rig/RigBodies.cs:24-37`.
- **Condition:** two archetypes swap their bodies in `zombies.json`, for example `shambler` with CH-08 and `bloater` with CH-02. The loader accepts it: its rule only asks for seven different bodies.
- **Consequence:** The players see the old bodies. The table says one thing and the game shows another, without a message. No test compares the table with `RigBodies.For` (`RigMotionTests.cs:304-309` has its own list).
- **Rule:** the own question "is no value of a table repeated in the code"; U-31 (2) decided the same case for the acid stain: "a change in the file would do nothing".
- **Confirmed.** Experiment G and a search for `BodyId` and `bodyRef` in `core`, `game` and the tests.
- **Possible repair:** a test that compares both lists, as `EffectLedgerTests.cs:357-370` does for the effects, or the loader demands the body of each archetype.

##### R1-L03-06, P3: Wrong references to other files are accepted

- **Places:** `PortalReader.cs:292-305` (`worldRef`, `mapRef`, `progressionRef`), `ProgressionReader.cs:161-167` (`regular.openingGraceRef`), `ZombieReader.cs:101-116` (`common.combatRef`, `common.weightPenaltyRef`) and `:134-146` (`bloater.effectPackRef`).
- **Condition:** one of these fields names another file, has a number, or is missing.
- **Consequence:** The run starts and uses the fixed file. Somebody who points a table to another map or stage table gets no message that the change has no effect. The loader checks every other fixed word of these tables.
- **Rule:** AC-18: "Reject malformed rows, ... invalid count/weight bounds or references with file, field, value and reason before play".
- **Confirmed.** Experiment H: all of them wrong or missing at once, and the load passes. No C# code reads these names.
- **Possible repair:** `Words` with the fixed path for each.

##### R1-L03-07, P3 (H-21): The loader demands the text "24-48" also when the archer has other numbers

- **Place:** `src/godot-game/core/campaign/definitions/ZombieReader.cs:70` (`"archer" => "usable-bow-and-24-48-arrows"`); the real numbers are in `zombie-loot.json`, `guarantees.archer.arrows`, read in `ZombieLootReader.cs:169`.
- **Condition:** the arrows of the archer change in DT-13.
- **Consequence:** DT-12 keeps the wrong text, and it cannot be corrected, because the loader refuses every other text. The game itself uses the numbers of DT-13, so a player sees no fault.
- **Rule:** the own question "no number of a table is repeated in the code".
- **Confirmed.** `CampaignLoot_MandatoryItemsWithoutRoom_AreRefused` itself loads a table with `[24, 60]`, and no message comes.
- **Possible repair:** a text without numbers, for example `usable-bow-and-arrows`, in the table, the loader, the schema and the generator.

#### 3. Answers

##### Questions for every lane

1. **Can a test pass without a case?** Not in the two test classes of this lane. `Refused` compares the complete message, so an edit without effect fails, and `Rolls` checks the exact number of zombies before its loop. Two edge tests are weak, see section 5.
2. **Hidden facts to a guest?** No. The loaders publish nothing; all types are internal.
3. **Changed tests of `dev`?** `CampDefinitionsTests` changed only in the list of documents, from 11 to 15 rows, and is in the table (U-15). It is not weaker. The rows of the second table for `CampaignDefinitionsTests` lost no check: `SameButStops` still compares every member except the stop position and then checks the stop position on its own.
4. **Is each value read from the table?** Yes for every number that a rule uses. Exceptions: the body of an archetype (05) and the text "24-48" (07). `PortalSettings.RevealRange` and `ProgressionSettings.WavesPerSource` are read, but no rule uses them; the reveal range that counts is `SiteMap.RevealSubunits` (`ExploredGround.cs:54`), which has the same source.
5. **Does a restored run go on in the same way?** For the tables yes. A wave keeps its own inputs, and `ActorProfile.HealthLimit` uses the limit of the loader and not the present table. The exceptions are the tables of 01 and 02.
6. **Wrong comments?** One: the summary of `ZombieLootReader` (03).

##### Own questions

- **Is each public value read from the table, and is no number repeated in the code?** See answer 4. The limits of the loader and of the restore are shared constants for the wave size, the damage, the health and the stamina. The cooldown, the quality ID and the length of the wave ID have no such link.
- **Can a table pass the loader and give a run that no save can hold?** Yes, in three ways: 01 and both places of 02. I also checked these, and they are safe: portal health, archetype health and stamina, damage of weapons, fists and spit, release windows and the defender delay (at most 600 s in both), stage numbers, spawn places (`SessionOpening.cs:62` fixes the map edges to 320 u), stop positions, projectile lifetime and gravity.

#### 4. High threats

The lane has no threat with the severity high. Its threats of plan 08-04:

| Threat | Severity | Code | Test | State |
| --- | --- | --- | --- | --- |
| T-08-16 | medium | `CampaignFields.Refuse` and the four readers | `CampaignProgression_BadValues_...`, `CampaignPortals_BadValues_...`, `CampaignLoot_BadValues_...` | Works, with the gaps 01, 02, 04 and 06 |
| T-08-17 | medium | `ZombieLootReader.CheckMandatory` | `CampaignLoot_MandatoryItemsWithoutRoom_AreRefused` | Gap 03 |
| T-08-18 | medium | `CampaignFields.Retired`, `ProgressionReader.CheckSource` | `CampaignProgression_ZombieCap_IsRefusedWithReason`, `CampaignPortals_RetiredRules_AreRefusedWithReason` | Proved |
| T-08-19 | low | `RunDefinitions.Read` (65,536 bytes, depth 16) | `CampaignTables_AllFifteenDocuments_FitTheLimit` checks the constant and a missing file; no test gives a file that is too large or too deep | Code is right, test is thin |
| T-08-20 | low | `MaximumShown = 64` | The refusal of `rally.unavailable` compares a cut value | Proved, accepted |

`T-08-SC`: no package and no lock file changed in this lane.

#### 5. Edge cases

E051 to E055, E058 to E060 and E062 to E064 are proved, and their tests can fail. Two are weak:

- **E056** (`Phase08_E056_StageQuestions_NeverChangeAnything`): it asks a pure function of an immutable record several times. That can hardly fail. The meaning of the edge, a repeated update or a restore changes no queued wave, is proved by E054, E063 and `Stages_AddedAndEditedRows_ChangeFutureWavesOnly`. No gap in total.
- **E061** (`Phase08_E061_LostSource_SendsNoMore`): the test destroys the portal by an edit of the snapshot, and the same edit removes the wave by hand (`Taken(rows: ... "Waves", index: 1)`). So it does not prove that the game cancels the rest of the wave. With a real blow this is proved for defense waves by E068 and for retaliation by `Retaliation_SourceFalls_LosesOnlyItsWork`, and `PortalDamage.Apply` does not look at the kind. I found no test with a real blow during a regular release, which is the case that AC-22 names.

#### 6. Hand-off rows

- **H-21:** finding 07.
- **H-33:** no fault. `SplashView` reads the radius and the lifetime of the stain from `zombies.json`, and `EffectLedger.Positive` refuses 0. The core checks both before a run. The other times and amounts are constants, but `EffectLedgerTests.cs:357-370` compares the ones I looked at with the pack.
- **H-51:** the reason is right (U-31). Finding 04 is another case, because there not even the file is named.

#### 7. Questions and suggestions

1. The new checks of this phase in the older tables (`contactLimits`, `projectiles.spit`, `spawnOffset`, `projectileRect`, `portals.revealRadius`) give only the field name, without value, reason and portal. The summary of 08-04 says so, but no U entry covers it. Is this enough for AC-18?
2. DT-07 repeats two more rules of the assault that nobody compares with DT-15: `unavailableCharge` and `playerDirectAttack`. The comment of `PortalReader` says that every repeated assault number must be the same.
3. A zombie never strikes when `unarmedStaminaCost` is above `stamina`, and a spit never arrives when speed times lifetime is shorter than its reach. The loader could refuse both.
4. `PortalSettings.RevealRange` and `ProgressionSettings.WavesPerSource` could go, because no rule reads them.
5. A real blow in E061 instead of the edited snapshot would prove AC-22 directly.

#### 8. Checks that ran

| Check | Result |
| --- | --- |
| Built tests, `CampaignDefinitionsTests` | 26 of 26 passed |
| Built tests, `CampDefinitionsTests` | 15 of 15 passed |
| Built tests, `RegularWaveTests` | 13 of 13 passed |
| Experiment with ten edited tables, `L03-try/Program.cs`, with two control runs | The controls passed; results A to H as in the findings |
| Brute force of the cell search, `L03-try/pack.cjs` | 19 cases where fewer money stacks do not fit, none with the packaged item sizes |

Not done: no build of the solution, no `check.cjs`, no engine test, no game window. I drove experiments C, D and E with hits that I put into the moment by hand, not with a played attack. I did not check the generator of the tables (L19) and the views beyond the points above. `bin` and `obj` of the experiment are deleted.

## L04: portals, waves and belongings, round 1

#### 1. Scope

- Commit: `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- All 23 files of the lane were read. In some of the six test files the first 20 to 34 lines (mostly `using` lines) were skipped, except in `RetaliationTests.cs`, where they were looked at later.
- Read in other lanes as far as needed: the clock, `RunCampaign`, `CampaignChecks`, the table readers, `ZombieExit`, `DawnRetreat`, `InventoryBatch`, `RunCampTerritory`, `CampaignProjections`, `SessionRevisions`, parts of the combat rules.

#### 2. Findings

Three findings: 0 P0, 0 P1, 1 P2, 2 P3.

##### R1-L04-01 (P2, confirmed): a restored run with a portal that the map table does not have is accepted, and then a step throws at a dusk

- **Place:** `src/godot-game/core/campaign/waves/ZombieSpawner.cs:105` (`Profiles[source]` without a guard). The missing check is in `src/godot-game/core/campaign/CampaignChecks.cs:100-107`: it compares the portals of the campaign only with the portals of the territory in the same snapshot, not with the map table. `src/godot-game/core/projections/CampaignProjections.cs:156` has the same unguarded read, but only for a portal that the players know.
- **Trigger:** a snapshot in which one portal ID is changed everywhere in the same way, or a snapshot loaded after a portal ID in `map-sites.json` was changed. The table loader accepts such a new ID.
- **Consequence:** the restore says yes. When a wave of that portal gives its first zombie, `Settle` throws `KeyNotFoundException` out of `FoundationSession.Step`. `Step` does not publish, so the time stays before the dusk, and by the code every later step that reaches the dusk throws again, so the run cannot go on (this second throw was followed in the code, not run; a 16 ms step that ends before the dusk still works). `PortalDamage` and `PortalDefenders` guard the same read, so a hit on this portal has silently no effect.
- **Reach today:** `TryRestoreRunSnapshot` is internal and nothing in `game/` calls it. So no player can trigger it yet; it starts to matter with saved runs. That is why it is P2 and not higher.
- **Rule:** threat T-08-72 (high, plan 08-15: "Exception inside a step", "an unknown source is skipped and its wave removed"), T-08-26 (forged portals are refused as a whole), specification 11.2 ("Unknown required definitions or corrupt data produce actionable errors").
- **Steps:** own console project `L04-try`.
  1. Unchanged table, `right.portal.1` replaced by `right.gate.1` in the whole captured snapshot: restore `True`, steps of 1,000 ms stop at 1,499,000 ms with `KeyNotFoundException ... 'right.gate.1'`.
  2. The ID replaced only in the campaign list: refused with `RUN_SNAPSHOT_CAMPAIGN_PORTALS`. Only this one-sided case has a test (`CampaignCoherenceTests.cs:523`, `CampaignRootTests.cs:363`).
  3. Unchanged snapshot, table with `right.gate.1`: restore `True`, exception on the way to the dusk at 1,500,000 ms, stack `ZombieSpawner.Body` line 105, `Spawn` 47, `ReleaseQueue.Release` 45, `RunCampaign.Settle` 95.
  4. Control without a change: the dusk gives 2 zombies.
- **Repair:** let `CampaignChecks.ValidatePortals` (or `RunCampTerritory.Validate`) require the IDs of `Definitions.Camp.Sites.Portals`, and add the two cases as tests.

##### R1-L04-02 (P3, confirmed): a table with a cooldown below the release time can pile up more waves than a snapshot may hold

- **Place:** `src/godot-game/core/campaign/definitions/PortalReader.cs:131-133` (cooldown from 0, no comparison with `releaseSeconds`) and `src/godot-game/core/campaign/CampaignChecks.cs:33` and `:129` (`MaximumWaves = 256`). The queue grows in `PortalDefenders.cs:55-65`.
- **Trigger:** `cooldownSeconds` smaller than `releaseSeconds` in `portals-assaults.json`, and hits on one portal for a long time without destroying it. The packaged table (cooldown 30 s, release 10 s) cannot do it.
- **Consequence:** a portal releases one wave at a time, so the others wait. With more than 256 waiting waves the snapshot of the run itself is refused with `RUN_SNAPSHOT_CAMPAIGN_WAVES`. The comment at `CampaignChecks.cs:24-25` promises that "a changed table never refuses a snapshot".
- **Rule:** specification 12.1 (balance values are editable) and the comment of the class. U-36 repaired the same kind of gap for the size of a wave; no U entry covers the number of waves.
- **Steps:** one hit of 1 damage per second on `left.portal.3`, through `RunCampaign.Settle`, then `CampaignChecks.Validate`:

| Cooldown | Result |
| --- | --- |
| 30 s (packaged) | 3,000 s, at most 3 waves, accepted |
| 5 s | 257 waves after 2,551 s, `RUN_SNAPSHOT_CAMPAIGN_WAVES` |
| 1 s | 257 waves after 285 s, `RUN_SNAPSHOT_CAMPAIGN_WAVES` |

- **Limit of the proof:** this experiment leaves out the fights. In a full session with the same hits the defenders ended the run after 138 s with 125 waves, and that snapshot was accepted. So it needs a changed table and also a camp that survives long enough.
- **Repair:** refuse a cooldown below the release time in the reader, or do not count a new defense while the portal still has a wave that has not started.

##### R1-L04-03 (P3, confirmed): the comment of `RegularWaves` names a wrong limit

- **Place:** `src/godot-game/core/campaign/waves/RegularWaves.cs:9-12`: "A step over more than 64 whole days ... replays only its newest dusks and dawns; the nights before them have no waves."
- **Fact:** the limit is about 128 days: `ReplayedCycles = RunCamp.MaximumEvents / 2` (`RunCampClock.cs:174`) with `MaximumEvents = 256` (`RunCamp.cs:23`). The number 64 comes from the text of plan 08-15.
- **Steps:** one step from day 1, then `CampaignClock.Due`: 65 days give 65 dusks from day 1, 100 days give 100 from day 1, 127 days give 127 from day 1. Only 131 days start at day 3 (129 dusks).
- **Consequence:** none in play. A reader who relies on the comment expects missing waves where there are waves.
- **Repair:** write 128, or name `RunCampClock.ReplayedCycles` instead of a number.

#### 3. Answers

**Six questions for every lane**

1. **Can a test pass without its case?** I found none in the lane. The tests compare exact IDs, times, counts and weights, so an empty list fails.
2. **Hidden facts to a guest?** None found from this lane. Waves, triggers and `LastDefenseAt` create no event, and the public portal row has only five fields (`CampaignProjections.cs:150-158`).
3. **Changed `dev` tests?** The lane has none: all 23 files are new in this phase. `Phase08_E011_NoPortalNoBarrier` was changed later under U-43 (another survivor strikes each portal) and lost no check. The changes to `RegularWaveTests` under U-41 and U-43 check the place less exactly after the release, but still exactly at the release.
4. **Values from the table?** Yes. Delay, release, cooldown, counts, weights, quality, spawn place and the chances of the belongings all come from `RunDefinitions`.
5. **Does a restored run go on the same way?** Yes with the same table: each zombie has its own stream from seed, wave and place (`SpawnRandom.cs:15-24`), and tests compare the restored run. The exception is R1-L04-01.
6. **Wrong comment or doc?** Yes, R1-L04-03, and the promise at `CampaignChecks.cs:24-25` (R1-L04-02). The order in `core/docs/README.md:21-31` is correct.

**Own questions of the lane**

- **Do living zombies influence a release?** No. Neither `ReleaseQueue.cs` nor `ZombieSpawner.cs` reads how many zombies live. E068 and E086 cover crowds of 40, 90 and 301.
- **Exactly one retaliation per destroyed portal?** Yes. `PortalRetaliation.cs:66-72` compares the start of the moment with now, and a portal falls only once. Two portals in one moment give their own IDs. Each destruction gives one wave per side that still has a portal, as the specification says.
- **Can a wave be lost, doubled or start in the past?** Not in play. `ReadyAt` is never before the settled time, the day markers and the ID check at `RegularWaves.cs:44` stop a second one, and the waves of a fallen portal end on purpose (`PortalDamage.cs:100-103`).

#### 4. High threats

| Threat | Code | Test that would fail |
| --- | --- | --- |
| T-08-32 | `InventoryBatch.cs:22-65` | `InventoryBatch_WrongLot_IsRefused`, `InventoryBatch_LotsThatTouchEachOther_AreRefused`, `InventoryBatch_TwoLots_GetTheirOwnNumbers`, E036 |
| T-08-66 | `RunCombat.PickPortal` and `StrikeTargets`: the host computes reach, side and damage | `Melee_AtTheFace_DamagesThePortal`, `Melee_BodyInReach_ComesFirst`, `Melee_BlockerBetween_StopsTheStrike` |
| T-08-68 | `PortalDamage.cs:72-80` | E015, E067 |
| T-08-71 | `CampaignChecks.ValidInputs` and the loop `ReleaseQueue.cs:54-79` | `Release_ForgedWaves_EndWithoutAnError` (1,000 zombies) |
| T-08-72 | `ReleaseQueue.cs:27-32` drops a source that is not a living portal of the campaign | The same test, but **not complete**: a source without a row in the map table still throws, see R1-L04-01 |
| T-08-82 | `PortalDefenders.cs:44-49` | E067 |
| T-08-83 | No event and no public row for a wave; `CampaignProjections.cs:150-158` | E079 |
| T-08-SC | The two changed `.csproj` files change only embedded tables and compiled files. No lock file and no package file changed | No test needed; checked with a diff of these files |

#### 5. Edge cases

E009 to E015, E030 to E036 and E065 to E086: all proved. This is a judgement from reading the tests and from their passing run. I did not break each rule to see its test fail.

#### 6. Hand-off rows

- **H-01:** holds for the spawner. `InventoryBatch.Insert` checks the new rows before they are added.
- **H-03:** harmless. `ZombieBelongings.QualityOf` takes the closest earlier quality, and `ZombieBelongings_UnknownQuality_UsesTheClosestEarlierOne` proves it.
- **H-19:** known, not reviewed again.
- **H-50:** known, not reviewed again.

#### 7. Questions and suggestions

- "The closest earlier quality" uses the order of text, so `Q10` stands before `Q2`. It matters only if a table gets ten or more qualities.
- E079 looks for the words "retaliation", "wave.", "trigger" and "defenders" in the public data. A new field such as `LastDefenseAt` would pass this search. The fixed fields of the portal row protect it today; adding "defense" to the words would be cheap, if no allowed public word contains it.

#### 8. Checks

- The six test classes of the lane, built Debug tests: 123 of 123 passed, 0 failed, 0 skipped, 5.0 s.
- `L04-try`: steps over 60 to 200 days, cooldowns of 30, 5, 1 and 0 s in a full session, cooldowns of 30, 5 and 1 s through `Settle`, a changed map table, and three changed snapshots. Results are in section 2. `bin` and `obj` are deleted. `Program.cs` holds only the last experiment (the changed snapshots).
- Diff of project, package and lock files between base and revision: only two `.csproj` files, no package.
- **Not looked at:** the game window, engine tests, `CampaignCostTests`, Linux.

## L05: Zombies, round 1

#### 1. Lane, commit, files

- Lane L05. Commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- 17 of 17 files of the lane read completely.
- Read as callers and consumers: `RunCombat`, `RunCombatRefill`, `RunBowDraw`, `RunLocomotion`, `SessionRevisions`, `RunCampaign`, `CampaignClock`, `CampaignMoment`, `NearestPortals`, `ZombieBelongings`; parts of `RunVitals`, `RunInventory`, `CampaignChecks` and `SnapshotPopulationValidation`; the tests `CampaignClockTests` (E016 to E022), `ZombieAmmunitionTests` and `SpitAndAcidTests`.

#### 2. Findings

Two findings, both P2, both confirmed.

##### R1-L05-01, P2: the limits of three and six are not kept while a target or a zombie moves

- **Place:** `src/godot-game/core/campaign/zombies/ContactSlots.cs:71-93` (only targets in reach become contacts) with `KeepStruck`, `:103-113`, and `Grant`, `:35-47`.
- **Condition:** a zombie strikes a target, and the target is out of its reach before the interval of the strike ends. The zombie then has no contact with the target, so its strike takes no place there. Another zombie gets the place and strikes in the same interval. Three ways lead to it:
  1. The person walks. Zombies stop exactly at their reach, so one small step away from them is enough.
  2. The person jumps. Any height counts for the distance (`Contact_HeightTerrainAndRuins_Count`). Followed in the code, not run.
  3. The weapon of the striker breaks with that strike. Its reach falls from 1.6 u (bat) to 1.1 u (fists), and it stands too far from the wall.
- **Consequence:** a player between two groups gets up to twice the damage in one interval by taking a step. A wall can be struck by more than six.
- **Rule:** AC-10 (six per structure, three per survivor), DT-05 `contactLimits` ("Maximum simultaneous melee-zombie contacts per target"), and U-74: "The place stays at the struck target until the strike interval ends." The code keeps it only while the target is in reach. The comment at `:98-102` describes the code, not U-74.
- **Confirmed** with a console project that uses the built core and real sessions:
  - Player at 60,000, three shamblers at 58,900, three at 61,300. After 16 ms: three strikes, health 76. The player walks right with normal input. At 64 ms the other three strike too: health 52, six strikes in 48 ms.
  - Player put 100 subunits to the right and then back to the middle: all six touch the player inside the interval of their strikes. That also breaks the narrower measure of the test (`Busy`, `ZombieTargetTests.cs:1521`), which allows three.
  - Seven shamblers with bats at a wall, the first bat with condition 1: six strike at 16 ms, the seventh at 32 ms. With condition 50 the seventh waits.
  - 150 random starts with 12 zombies of mixed types, a wall and a walking player: 98 broke a limit, with at most 7 strikers at the person and 8 at the wall in one interval. The same starts with a standing player: 0.
- **Why no test sees it:** in `Slot_ManyTargetsTogether_KeepsEachLimit` and in E023 the people stand and the zombies have only fists. `Busy` also leaves out every striker that no longer reaches its target.
- **Possible repair:** before the grant, subtract from the free places of each target all living zombies that cool down with this `StruckId`, in reach or not.

##### R1-L05-02, P2: a zombie that cannot strike takes a place and keeps a ready one from its target

- **Place:** `src/godot-game/core/campaign/zombies/ContactSlots.cs:90-93` and `:103-113`. When `KeepStruck` finds no struck contact, all contacts of the cooling zombie stay as ordinary ones. They even come before those of a ready zombie that is farther away.
- **Condition:** a zombie cools down, and its struck target died, fell or left its reach, or its last attack was a shot or a spit (`StruckId` is null). Another person or structure is in its reach.
- **Consequence:** nobody strikes the second target although a ready zombie stands at it. This is the second half of the fault that U-74 describes ("nobody could strike the second one"). It lasts until the interval ends, up to 3 s after a spit.
- **Rule:** U-74; the summary of `Slot_OfAZombieThatTurnsAway_StaysAtTheStruckPerson` ("They hold none at the second person, so another zombie strikes that one at once").
- **Confirmed** in the same project:
  - Three shamblers kill an NPC at 16 ms and turn to the player, who is also in their reach. A ready shambler stands at the player. Nobody strikes the player before 1,216 ms, and then the three strike. Without the three, the ready one strikes at 96 ms.
  - Three spitters spit at 16 ms, then the player is in contact with them and with a ready shambler. The shambler does not strike before the test ends at 3.3 s. Without the spitters it strikes at 48 ms.
  - In the 150 starts with a walking player a ready zombie in reach waited up to 1,904 ms although fewer than three strikers were busy at the player. With a standing player: 0 ms.
- **Why no test sees it:** in every slot test the first target stays alive and in reach, and no zombie shot before.
- **Possible repair:** a cooling zombie gets no contact at all. With the count of finding 01 its place at the struck target is already kept. Not tried in code. A repair changes digests of `CampaignCostTests`.

#### The proof for commit `1776bddf`

- **One step:** `Grant` never gives more than six or three pairs for one target, because `free` starts at the limit, falls by one for each pair, and no pair is given at 0. One zombie has at most one pair (`TryAdd`). My runs found 0 grants above a limit.
- **Several steps, target stays in reach:** the limit holds. A cooling zombie then has exactly one contact, at `StruckId`, and these sort first. At most the limit of them exist, so all get their place, and only the rest is free for new strikes. The order of turns has no effect, because `TargetId` is only the second sort key. 150 random starts agree.
- **Several steps, target leaves the reach:** the limit does not hold (finding 01).
- **Blocked for ever:** no zombie is blocked for ever by a cooling one. `AttackAvailableAt` is a fixed time, and only a new attack or `ZombieShots.Wait` moves it. `Wait` needs a zombie without a contact whose hands cannot be freed. But the claim "a place is held for one interval at most" is true only for the struck target; other targets are blocked too (finding 02).
- **By design:** with more than six zombies at one wall, the nearest and then the lowest IDs win each time, so the seventh can wait as long as six others live there. The plan 08-18 wants that.

#### 3. Questions

**Every lane**

1. A test that passes without its case: only the slot tests, see the two findings. The others count events or check exact values.
2. Hidden facts for a guest: `StruckId` stands only in the core and the snapshot (`RunSurvivor`, `SnapshotSurvivorData`); no projection reads it. This lane publishes nothing else.
3. Changed tests of `dev`: none of the three test files of this lane exists in `dev`.
4. Table values: limits, reach, speeds and ranges come from the tables. Two values stand in code by decision: the half width of the main building (`ZombieTargets.cs:32`, U-21) and the name of the spitter (`ZombieShots.cs:79`).
5. Restored run: target, direction, stop, cooldown and `StruckId` are saved. E025, E026, E028, E092 and `Strike_SplitTime_GivesTheSameHealth` prove it. A save from before `StruckId` loads and loses the kept place for at most one interval.
6. Wrong text: U-74 and the message of `1776bddf` promise more than the code does (both findings). No other wrong comment found.

**Own questions**

- **Strike places:** see the proof above. The limits are not kept in every order, and nobody is blocked for ever.
- **Retreat:** a zombie in retreat does strike and shoot people, but only those in the reach of its bare hands or held weapon (`ZombieStrikes.cs:62-65`, `ContactSlots.cs:75-78`). AC-30 ("self-defense") and plan 08-23 want this. It never turns or stops for a person.
- **Items:** an exit removes exactly what the leavers carry (`ZombieExit.Leave`, `RunInventory.WithoutCarriedBy`). A dead zombie cannot exit, because only living bodies count (`ZombieExit.cs:95`). `FallenRows` acts only when the corpse has no loot target any more. A hand that must be freed puts the item away or on a pile. I found no doubled or lost item.

#### 4. High threats

| Threat | Code | Test that fails without it |
| --- | --- | --- |
| T-08-77 | `ZombieReader.cs:81` (speed from 0.001), load curve in `RunLocomotion.Load` | `Wall_SlowestZombieWithSevereLoad_ComesToTheFace` for the movement; I did not look for a test of the table limit |
| T-08-87 | `RunCombat.StrikeAt` and `PayStrikes` return no candidate; `ZombieStrikes.Strike` returns the same frame | E029, `Strike_WithoutStamina_Waits`, `Strike_NoHandOrNoRecord_WaitsInThisStep`, `Contact_BrokenWeapon_IsReplaced` |
| T-08-102 | Cooldown and receipt of the sequence; `RunItemTransfer.RemoveOne` for each shot | E040, E042 |
| T-08-103 | `RunCombat.PrepareSpit` and `PrepareBow` (`LastArrowId`), `ZombieShots.Aim` returns null | `Spit_Refused_CostsNothing`, `Spit_TargetGone_IsNotReleased` |
| T-08-104 | `ZombieShots.Act` (cooldown first, `Idle`, `Wait`) | `Refill_NothingToTake_DoesNotRepeatEachStep` |
| T-08-111 | `SnapshotPopulationValidation.IssuedZombie`, `SnapshotHistoryValidation` | `Snapshot_ForgedLeaver_IsRefused` |
| T-08-112 | `RunInventory.WithoutCarriedBy`, `ZombieExit.Leave` | `Retreat_Tracer_ZombieLeavesWithItsBelongings`, `FallenRow_ManyDead_KeepsEveryItem` |
| T-08-113 | `ZombieExit.Remove` and `Leave` in one frame | `Retreat_Tracer_...`, `Exit_HitInTheSameStep_Restores` |
| T-08-SC | The two changed project files have only resource and compile lines; no lock file changed | none needed |

"Fails without it" comes from reading the tests. I did not break the code for each threat.

#### 5. Edge cases

E016 to E029, E037 to E050 and E087 to E093 each have a test with exact values that can fail. One is weak:

- **E023** proves reach and limits only for a person and zombies that stand still, with fists. It passes with finding 01 in the code.

#### 6. Hand-off rows

- **H-01:** no fault found. An exit removes whole trees of items, and all items a zombie moves go through `ValidInventory` in `AdvanceCamp`, because the strikes run inside it.
- **H-02:** no fault found. `Follow` changes only contact points, from positions that the travel limit bounds.
- **H-05:** an old save loads, and a blank value or one without a strike or with a shot is refused (`Slot_StruckTargetInASave_IsChecked`). The rule itself has the two findings.
- **H-11:** works. A tower behind a completed wall is no goal; the wall is (`NearThreats.cs:55`, `Tower_BehindAWall_IsNotExposed`).
- **H-12:** works. Bow with arrows: shoots, also in contact. Bow without arrows or two broken weapons: frees a hand and strikes.
- **H-13:** the row is stricter than the rule. Beyond the reach of its hands it attacks nobody; in reach it does, by AC-30 and plan 08-23.

#### 7. Questions and suggestions

- A zombie with too little stamina also holds a place while it waits. It is short, and the plan wants it to wait. If finding 02 is repaired, decide whether this stays.
- Zombies stop at exactly their reach, and any height counts. So a player who jumps is out of reach of all zombies that stand at that distance. Is that wanted?
- A test for both findings could use the measure of my last experiment: a walking player, mixed weapons, and all strikers of the interval counted, in reach or not.

#### 8. Checks

- Built tests of `ZombieTargetTests`, `ZombieRetreatTests`, `ZombieArchetypeTests`, `SpitAndAcidTests`, `ZombieAmmunitionTests`, `CampaignClockTests`: 191 of 191 pass.
- Own console project `.local/temp/review-round-1/L05-try/` against the built `KingdomZombies.Core.dll`. `Program.cs` holds only the last experiment (the 150 random starts); the earlier ones were replaced, and their setups stand in the findings. `bin` and `obj` are deleted.
- Tried without a finding: 60 people at places with many decimals. The zombie always struck.
- Not looked at: the picture and sound of a strike, the cost of a step, Linux, a live run with guests. No repair was tried in code.

## Round 1, lane L06: combat, arrows and movement

#### 1. Lane

- Commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- All 18 files of the lane were read completely.
- Read as callers and consumers: `ZombieShots`, `ZombieStrikes`, `ZombieTargets`, `ZombieMovement`, `ZombieGoal`, `NearThreats`, `ContactSlots`, `HostileContacts`, `ActorProfile`, `FallenRows`, `PortalDamage`, `RunCombatRefill`, `RunDamage`, `RunBowDraw`, `ArrowLaunch`, `Trajectory`, `CombatAim`, `SessionRevisions`, `ZombieReader`, `CombatDefinitionsReader`, `SnapshotCombatRecords`, `SnapshotHistoryValidation`, `SnapshotPopulationValidation`. Parts only: `SessionCommands`, `RunProjections`, `CampaignProjections`, `RunActionDispatch`, `RunCampGuards`, `CampWildlifeResources`, `FoundationCoordinator`, `FoundationRoot`, `StuckArrows`, `ZombieArchetypeTests` (E027 and the tests beside it), `ZombieTargetTests` (`StruckId`), `CampaignWireTests` (spits).

#### 2. Findings

No P0 and no P1. Two P2.

##### R1-L06-01 (P2, confirmed): the zombie table may set the unarmed stamina cost to 0, and then no zombie strikes with its hands

- **Place:** `src/godot-game/core/campaign/definitions/ZombieReader.cs:34` (`minimum: 0`) together with `src/godot-game/core/population/RunVitals.cs:14` (`amount <= 0 ... ? null`). The range is also in `docs/content/fields.md:2972` (`"minimum":0`).
- **Condition:** a designer sets `common.unarmedStaminaCost` to 0 in `zombies.json`. The loader accepts it and the field page says that 0 is allowed.
- **What happens:** `RunCombat.Pay` calls `RunVitals.Spend` with 0. `Spend` answers null for every amount that is not above 0, so `PayStrikes` returns `InsufficientStamina`. The strike is refused in every step.
- **Consequence:** every zombie without a usable weapon stands at people, walls and the main building and does nothing. No message says why. A cost of 0 should mean "free", and here it means "never".
- **Rule:** specification 12.3 (a wrong configuration is refused before a run starts). Every other stamina cost has the minimum 0.001: `CombatDefinitionsReader.cs` for the weapons, the fists and the spit, `RunDefinitions.cs:248-249` for sprint and jump. This is the only cost that is really paid and may be 0 (`walkStaminaCost` is fixed at 0 and never paid).
- **Proof:** own project, table with one changed value, brute 1,000 subunits beside one person, 600 steps of 16 ms:

```text
cost 3: strikes 5 person 0
cost 0: strikes 0 person 100
```

- **Missed by the tests:** a search in the C# tests finds no test that sets this field.
- **Repair:** minimum 0.001 in `ZombieReader`, and the same minimum in the field description, with a test that 0 is refused. Or let `Spend` take 0 as paid; then check its callers for sprint and jump.

##### R1-L06-02 (P2, confirmed; older than the phase): an aim almost straight up stops the run for ever

- **Place:** `src/godot-game/core/combat/RunProjectiles.cs:181` and `:311` (ground box with a half width of 1,000,000,000,000) with the division in `src/godot-game/core/combat/Trajectory.cs` (`Across`, line 91).
- **Condition:** a projectile has a horizontal speed that is not 0 but extremely small. A player with a bow gets this with an aim such as `AimX = own x + 0.0000000001`, `AimY = 1000000000`. `CombatAim.Valid` allows it. The normal client does not send such an aim, so this needs a changed client, for example one guest.
- **What happens:** the attack is accepted and the arrow is in the published state. In the next step 1e12 divided by the speed is larger than a `decimal` can hold. `OverflowException` leaves `FoundationSession.Step`. `FoundationCoordinator.Update:137` and `FoundationRoot._Process` do not catch it.
- **Consequence:** the arrow stays in the state, so every later step throws too. The time stands still, and `BroadcastState` is not reached any more. One guest can end the run of all players. A snapshot with this arrow restores without an error, so by the code a loaded run would stop in the same way; I did not step the restored run.
- **Rule:** specification 10.2 (shared authority) and T-08-103 (severity high: "an exception in the step"), which plan 08-21 marks as mitigated.
- **Proof:** own project, person at 20,000 with bow and arrows:

```text
dx=1E-10 y=1000000000 Accepted STEP THROWS OverflowException t=16 (three times, the time stays 16)
restore True
dx=0 y=1000000000, dx=1 y=1000000000, dx=1E-10 y=5000: every step ok
```

- **Origin:** the same lines are in the base revision, from pull request #36. This phase did not make the fault. It sends spit through the same code, but a spit takes its aim from the place of its target. I found no way to reach the fault with a spit in normal play.
- **Repair:** give the ground no sides (only its height counts, so no division by the horizontal speed), or treat a horizontal speed below a small limit as 0. Add a test with this aim. If the orchestrator files older faults as an issue, this one belongs there with a high priority.

#### 3. Answers

##### Questions for every lane

1. **Can a test pass without a case?** One assertion can: `SpitAndAcidTests.PublicWorld_Spit_IsNoArrow` checks the end row of the spit with `ShouldAllBe` on a filtered list, which is also true for an empty list. The case is proved elsewhere: `CampaignWireTests.Spits_AndImpacts_AreSplitAndFiltered` names the rows exactly. So it is no finding.
2. **Hidden facts for a guest?** None from this lane. `StruckId`, `PortalHits`, source and damage of a projectile are not in the public rows (`RunProjections.cs:84-88` and the row builders). Spit and zombie arrows are filtered by explored ground (`CampaignProjections.Seen`). L10 owns the details.
3. **Changed tests of `dev`?** `SurvivorsWorldTests` has only 16 added lines (one new theory). No older check changed.
4. **Public values from the table?** Yes. Health, speed, stamina, fists, weapon factor, spit, ranges and contact limits come from DT-05 and DT-12 through `ActorProfile` and `SpitSettings`. The hit boxes, the release height and the times of the end rows are constants, as in `dev`.
5. **Does a restored run go on in the same way?** Yes, in what I tried: 60 random fights, each with a second run that was restored every 25 steps, byte for byte equal (section 8). The end rows for the picture are not saved, which is documented in `ProjectileMark`.
6. **Wrong comments or names?** None found in the lane.

##### Own questions of the lane

- **Does one spit hit once, and does the splash belong to the right moment?** Yes. `RunProjectiles.Advance:133-158` puts each projectile with an end into `spent` and skips its other contacts. The mark takes time and place from the same contact (`ProjectileMark.cs`, constructor), not from the end of the step. In the random fights 363 spits flew and none had two ends.
- **Does acid damage only what the specification names?** The acid of a bloater damages nothing. The core has no rule for it, and `ZombieReader.CheckBloater` refuses values other than 0. The spit does 12 raw damage to the first survivor or defense and nothing else (`RunProjectiles.Apply`). A living, unfinished structure also takes it, as it takes enemy arrows; this follows section 4.2 ("the defense blocking their path").

#### 4. High threats

| Threat | Code that prevents it | Test that would fail |
| --- | --- | --- |
| T-08-48 (unknown role or speed 0 stops the step) | `ActorProfile.Of` falls back to the common values; `ZombieReader` and `RunDefinitions` ask for speeds of at least 0.001 | `ZombieArchetypeTests.Profile_EverybodyElse_KeepsTheCommonNumbers` for the role |
| T-08-102 (repeated attack spends or creates arrows) | `SessionCommands.AcceptAttack` answers from the receipt; `PrepareBow` removes one arrow only for an accepted shot | `Phase08_E042_...`, `Phase08_E040_...` |
| T-08-103 (counter or exception in the step) | `PrepareSpit:65` and `PrepareBow:205` refuse the highest number; `ZombieShots.Aim` gives null for a target that is gone | `Spit_Refused_CostsNothing` (counter, only for spit), `Spit_TargetGone_IsNotReleased`. **Not complete: R1-L06-02** |
| T-08-104 (inventory check in each step) | `ZombieShots.Act` returns first while the zombie cools down; `Wait` sets the next try after the interval of the fists | `Refill_NothingToTake_DoesNotRepeatEachStep` |
| T-08-SC (package) | No lock file and no package list changed against the base | `git diff --name-only` for these files |

`T-08-46`, `47`, `49`, `50`, `101` and `105` are medium or low. Their code and tests exist: `Restore_ForgedValues_AreRefused`, `Profile_EverybodyElse_...`, `Contacts_OnlyDifferingOnes_AreReplaced`, `Restore_ChangedTable_...`, `Projectile_ArrowRows_KeepTheirType`, `PublicWorld_Spit_IsNoArrow`.

#### 5. Edge cases

E027 and E037 to E050: all proved. Each has one method with exact values that would change with a broken rule. I judged this by reading; I did not break the rules one by one again.

#### 6. Hand-off rows

- **H-05:** correct. An older save without `StruckId` loads. A blank value, one without a strike and one beside an aim are refused (`SnapshotPopulationValidation.ValidMotion`, `ZombieTargetTests.Slot_StruckTargetInASave_IsChecked`). An ID that nobody has is accepted and does nothing, because `ContactSlots.KeepStruck` finds no contact for it.
- **H-18:** known; the reason is right. The filter `RunTrajectoryContact.Passes` is correct: both speeds along the ground are constant in a slice.
- **H-52:** known; the reason is right.

#### 7. Questions and suggestions

- **Suggestion:** no reader checks that a zombie can pay for an attack at all (for example stamina 1 and cost 3), or that a spit can fly its reach in its lifetime. Today's values are fine: at most 17,750 subunits to a wall, 24,000 in 3 s.
- **Suggestion:** test the highest projectile number also for the bow of a zombie, not only for spit.
- **Suggestion:** in `PublicWorld_Spit_IsNoArrow` ask for exactly one end row of the spit.
- **Question for 08-42:** the run keeps at most 24 end rows, a number from before the crowds. In a big siege a row can go before its 3 s. The client keeps its own list of 40 stuck arrows, so I expect no visible fault, but nobody has looked.

#### 8. Checks

| Check | Result |
| --- | --- |
| Built tests `SpitAndAcidTests`, `ZombieAmmunitionTests`, `SurvivorsWorldTests`, `ZombieArchetypeTests` | 72 passed, 0 failed, 0 skipped, 4.6 s |
| Own project: aim with a tiny offset | Overflow in each step, see R1-L06-02 |
| Own project: unarmed stamina cost 0 | No strike, see R1-L06-01 |
| Own project: 60 random fights, up to 900 steps of 1 to 59 ms, 8 zombies with random weapons, conditions and arrows, 3 people, one wall | No fault. 363 spits, 295 arrows, 145 piles, 78 deaths. Checked: every fired arrow leaves exactly one item less, one end for each projectile, 12 raw damage for each spit, and the restored second run stays equal |

The source of the own project is in `.local/temp/review-round-1/L06-try/` (`Program.cs`; `H.cs` and the project files are adapted from the folder of L05). `bin` and `obj` are deleted.

**Not looked at:** the pictures and sounds of spit and arrows, the network with a real guest (the aim was given to the session directly), the time of a step, Linux, engine tests. Player attacks on portals were read but not tried; L04 owns them. The random fights had no portal hits and no attacks by a player.

## L07: Inventory rules and cost of a step, round 1

#### 1. Lane

- Commit `8bea977d`, base `f52d3ca0`.
- 16 of 16 files read completely.
- Also read: `RunSavedLayout`, `RunItemTransfer`, `SnapshotInventoryRecords`, `SessionPersistence`, `RunCampSafety`, `RunTrajectoryContact`, `SideAttacks`, `WarriorHaulTests` (lines 1 to 260), and parts of `RunCampPolicy`, `RunVitals`, `GatherDuty`, `HuntDuty`, `ZombieSpawner`, `ZombieBelongings`, `ZombieLoadoutTests`.

**Result of the comparison of the three commits:** equal answers for every valid inventory that I tried. For damaged ones there are three differences. One is a real fault (R1-L07-01). The two others cannot be reached (section 7).

#### 2. Findings

##### R1-L07-01, P2: a ring of containers in a save with a very high level limit blocks the session for ever

- **Place:** `src/godot-game/core/inventory/RunInventoryRules.cs:249-258` (`ValidContainerDepth`), new in `3f4f4a2a`.
- **Condition:** two containers lie in each other, and the level limit is very high. The loop has only the limit as its end. With `int.MaxValue` the test `levels <= maximum` is always true and `levels++` overflows, so the loop never ends. The old code remembered the visited containers and refused the ring at once.
- **How such a limit gets in:** `SnapshotInventoryRecords.cs:59` accepts every `MaximumContainerLevels` above 0. The table reader does the same (`InventoryDefinitionsReader.cs:39-40`, maximum `int.MaxValue`).
- **Consequence:** a damaged save is not refused. `TryRestoreRunSnapshot` holds the lock of the session while it checks, so the session stops. Today only tests restore a run, so a player cannot reach it before Phase 9.
- **Rule:** hand-off row H-06 (the same answer as before, also for a damaged inventory); `code-review.md`, "unsafe parsing".
- **Confirmed.** I added two pouches in each other to a captured run, changed the limit and restored it:

| Limit in the save | Old rule | New code, real restore |
| --- | --- | --- |
| 3 | refused, 0.0 s | refused, 0.0 s |
| 50,000,000 | refused, 0.0 s | refused after 3.0 s |
| 2,147,483,647 | refused, 0.0 s | still running after 60 s |

- **Repair:** let the number of items also end the walk and refuse then. For example use `inventory.PathTo(item.Id)`: null (ring) is refused, else compare the length of the path with the limit. Add a test with a ring and the limit `int.MaxValue`.

##### R1-L07-02, P3: no test sees a break of the rewritten ID check or of the saved level limit

- **Place:** `RunInventoryRules.cs:130` and `:140` (`Counted`, new in `3f4f4a2a`) and `:68-69`. The test that should see it is `ContainerDepthTests.cs:21-51`: its IDs are always 1 to 8 and it never has a saved layout. The same gap exists for the saved limit in `RunStash.cs:252` (`FitsNewCarried`).
- **Fault that stays unseen:** an inventory with one ID twice counts as valid, which is the guard against doubled items. An ID of 0 or below, an ID that was not given out yet, and a saved limit that is ignored also stay unseen.
- **Rule:** own question 2 of the lane (a repeated ID, a saved layout).
- **Confirmed.** I built a private copy of the core with one broken line at a time and ran the real built tests on it. Each of these five passes all 412 tests of 20 inventory, camp and campaign classes, and all 1,933 tests of a wider set:
  - `RepeatsAnId` ignored
  - `Id <= 0` ignored
  - `Id >= NextItemId` ignored
  - saved limit ignored in `ValidContainerDepth`
  - saved limit ignored in `FitsNewCarried`
- **Remark:** the snapshot test with a copied row does not reach this check, because `layouts.Add` in `SnapshotInventoryRecords.cs:52` refuses the row first.

##### R1-L07-03, P3: the test of the haul board does not see answers that stay after a pickup

- **Place:** `src/godot-game/tests/verification/CampaignCostTests.cs:229-256` and `Offered` at `:1649-1654`.
- **Cause:** each case of the test changes the number of the items or the sources. A real pickup of a whole item only moves it, so the number stays equal. Also, `Offered` prints each item as `InventoryItem { }`, because all members of the record are internal. So the test compares only how many items a source offers, not which ones.
- **Fault that stays unseen:** a board that keeps its answers after a pickup. The next person then sees items that are gone, old quantities and an old rank, and can choose or reserve wrongly.
- **Rule:** the summary of the test ("answers like a new board after each change of the bundle"); own question 3 of the lane.
- **Confirmed.** I changed `HaulBoard.cs:98` so that it compares only the number of items. All 412 tests pass, and the wider 1,933 too. The code itself is right: in 80,738 random questions a shared board and a new board gave equal IDs, quantities and places.
- **Repair:** print ID, quantity and place in `Offered`, and add a case in which an item moves from the pile to a person.

#### 3. Answers

##### Questions for every lane

1. **Passing without a case:** the three new tests guard this with counts (`FreeCellTests.cs:43-45`, `ContainerDepthTests.cs:49-50`, `HaulPlanTests.cs:48-50`). The gaps are R1-L07-02 and R1-L07-03.
2. **Hidden facts:** nothing in this lane goes to a guest. `SideAttacks.cs:36` counts only zombies on explored ground, and `WarriorHaulTests.Post_OnlyAnAttackOnTheOwnSide_StopsTheTrip` tests it.
3. **Changed tests of `dev`:** no test file of this lane existed at the base. In `CampaignCostTests` one check was replaced on purpose: processor time instead of clock time (`78bb7887`, U-26). No other check was removed.
4. **Table values:** grid, level limit, stack limits and return weight come from the definitions. I found no copied value.
5. **Restored run:** all kept answers (`ItemIndex`, `_checked`, `HaulBoard`, `_fits`) are built again and are not saved. The scenes of `CampaignCostTests` restore to equal bytes, and `WarriorHaulTests.Restore_WithATripAndAnAttack_GoesOnTheSame` plays both runs on.
6. **Wrong comments:** two are true only for a valid inventory, see section 7.

##### Own questions

**Same answer as before?** Old and new code side by side, with random inventories:

| Rule | Cases | Different |
| --- | --- | --- |
| `FindCell`, valid and damaged contents, turned items, foreign grids | 300,000 | 0, except 32,847 grids with a coordinate next to `int.MaxValue` (section 7) |
| `IsValid`: repeated ID, missing parent, bag in itself, wrong size, wrong slot, unknown item, saved layout | 400,000 (116,110 valid) | 0 |
| `IsValid`, chains and rings with saved limits 1 to 11 | 200,000 (93,700 with a ring) | 0 |
| `CellIn` | 4,382,276 | 0 |
| `Plan`, valid start, first set | 60,001 | 0 |
| `Plan`, valid start, nested bags, cargo, saved layouts | 150,000 (35,272 with a refused pickup, 6,835 partial merges) | 0 |
| `Plan`, invalid start | 60,000 | 94 (section 7) |
| `FitsNewCarried` against a real placement | 200,000 | 0 |

**Why one check of the plan is enough:** a picked item is worn at its root afterwards, so `Take` never moves it again. Its cell, its size and its depth stay. An error therefore stays until the last check.

**Would the tests see a wrong answer?** I ran 37 broken versions. 28 are seen, 9 are not.

- `FreeCellTests`: sees a foreign grid, a wrong left edge, a missing turn and a wrong order.
- `ContainerDepthTests`: sees a limit that is one too low or one too high.
- `HaulPlanTests`: sees a missing check, a missing second pass and a lost cargo list.
- `CampaignCostTests`: sees an item that blocks its own cell, old anchors and a kept answer after a death.
- **Not seen, and a gap:** the six versions of R1-L07-02 and R1-L07-03.
- **Not seen, one older rule:** the hand pairs of a corpse (`RunInventoryRules.cs:67`). It is not part of these commits, see section 7.
- **Not seen, no gap:** a kept answer that ignores other definitions. They never change in a session.
- **Not seen, no gap:** without the first question of `HaulDuty.Fits` only the cost changes, not the result.

**Can a kept answer be used for another inventory?** No.

- `ItemIndex` belongs to one item list. `WithReferences` shares it only for the same list (`RunInventory.cs`, `WithReferences`).
- `_checked` belongs to one inventory and compares the living people.
- `HaulBoard` compares the inventory by reference (`HaulBoard.cs:98`).
- `_fits` in `HaulDuty` lives for one decision, before anything moves.

#### 4. High threats

| Threat | Code | Test that fails without it |
| --- | --- | --- |
| T-08-44-01, danger stop | `RunVitals.cs:127-132` | `FarCrowd_WalkRest_EndsAtTheBorder`, `FarCrowd_WalkRest_EqualsThePlainRule`. Red with a band that is 2 subunits narrower |
| T-08-44-01, route | `RunCampSafety.cs:62-70` | `FarCrowd_Route_EqualsThePlainRule`. Red with a narrower left edge |
| T-08-44-01, hit | `RunTrajectoryContact.cs:50-57` | `FarCrowd_Arrow_EqualsThePlainRule`. Red with 249 instead of 251 |
| T-08-SC | No package and no lock file changed (`git diff` against the base) | None needed |

#### 5. Edge cases

The lane has none of its own.

#### 6. Hand-off rows

- **H-06:** equal for valid inventories. For damaged ones see R1-L07-01 and section 7.
- **H-16:** known. The code does what U-67 says, and the tests see a wrong side.
- **H-19:** known, not measured again.
- **H-20:** known. `RunCampLoot.Plan` still gives an empty plan after such a deposit, as before.
- **H-47:** true, and the test page says so openly (`tests/verification/docs/README.md:26`). No finding. See the suggestion below.
- **H-50:** known. Both limits are 3.

#### 7. Questions and suggestions

- **`FindCell` with a coordinate next to `int.MaxValue`:** the new code throws `ArgumentOutOfRangeException` (`InventoryCellSearch.cs:110`), the old one gave a cell or null. The subtraction of `left` overflows. Every inventory passes `IsValid` first, which refuses such a cell, so nobody can reach it. A test `cell.X < bounds.Width` before the row would remove it.
- **`Plan` with an invalid start:** the comment (`RunCampLoot.cs:232-234`) is true only for a valid inventory. If a corpse has an item in a wrong slot, the old plan dropped the first pickups and the new one keeps them. I found no way to such a state: `RunSnapshotCodec` and `ValidInventory` refuse it. The comment could name the condition.
- **Hand pairs of a corpse:** no test of my set sees it when `ValidHandPairs(corpses)` is left out. The rule is older than these commits.
- **Digests:** the short scenes could compare one digest in the regular run. Then a changed rule would be seen at once, but each wanted change needs a new value.

#### 8. Checks

- Built tests of the repository, seven classes (`FreeCellTests`, `ContainerDepthTests`, `HaulPlanTests`, `FarCrowdTests`, `WarriorHaulTests`, `SurvivorsInventoryTests`, `SurvivorsSnapshotTests`): 80 of 80 pass.
- My comparison program in `.local/temp/review-round-1/L07-try/`: results in section 3.
- 37 broken versions with `mutate.cjs` on a private copy of the core, 412 tests each: results in `mutations.log`. The versions `baseline`, `cell-other-grid` and `repeat-id` ran before that log. The unbroken copy passes all 412.
- The six versions with a gap again with a wider set of 1,933 tests: all pass, so none is seen. The unbroken copy passes too.
- **Not looked at:** no Release measurement, no comparison of the 24 digests, no engine test, no Linux. In the wider set I left out the `Foundation*` classes, `CampaignCostTests` and the classes with other name patterns, so a test there could still see one of the gaps.

## Round 1, lane L08: squads and the rally

#### 1. Scope

- Lane L08, commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`. The worktree stood at `b57a98f7`; the later commits change only `.planning/`.
- All 17 files of the lane were read completely.
- Callers read completely: `SessionRevisions`, `RunCampPolicy`, `CampActionPhase`, `RunCampaign`, `CampaignChecks`, `KnownPortals`, `PortalDamage`, `RunCombatRefill`, `RallyPrompt`. Read in part: `SessionCommands`, `RoleDuty`, `UpkeepDuty`, `HaulDuty`, `HaulBoard`, `RunCombat`, `RunSuccession`, `RunPopulation`, `CampEconomyActions`, `CampaignProjections`, `RallyOfferView`, `RallyText`.

Result: no P0, no P1, 1 P2, 3 P3. I found no wrong behavior in the code of the lane. The findings are three gaps in the tests and one wrong comment.

#### 2. Findings

##### R1-L08-01 (P2, confirmed): the test for a repeated mark passes when the rule is broken

- **Place:** `src/godot-game/tests/verification/WarriorAllocationTests.cs`, `Phase08_E099_RepeatedMark_MovesNobodyAgain`. The rule is `mark > campaign.LastMark` in `src/godot-game/core/campaign/army/SideAllocation.cs:36`.
- **Condition:** the first mark leaves two warriors on each side. The test then settles the same interval again. The sides are even, so a second rebalance moves nobody, with the rule or without it. The second half of the test uses an empty interval, which is another rule (`interval.Now > interval.Previous`).
- **Consequence:** the test does not see its main subject. With the rule broken, the camp would even out the sides in every step after 20 s instead of once in 20 s, and warriors would change sides all the time after losses or new recruits.
- **Authority:** E099 (R14, a held-out test: "repeat an already committed rebalance interval update and check for a second assignment"), AC-35.
- **Proof:** I built a copy of the core with `mark > 0` instead of `mark > campaign.LastMark`. All tests of `WarriorAllocationTests`, `RallyOrderTests` and `AssaultReturnTests` passed. In a run of 2,004 tests only `CampaignFixtureTests.Audit_EachMember_MatchesTheState` failed. It compares a list of audit values and has another subject. Because of that one test this is P2 and not P1.
- **Repair:** after the first mark, write uneven sides again and keep `LastMark` = 1. Then step inside the same 20 s: the sides must stay. At 40,000 ms they must change.

##### R1-L08-02 (P3, confirmed): no test for a new warrior while a squad is out

- **Place:** `src/godot-game/core/campaign/army/SideAllocation.cs:62-64` (`Allot`, the count `lead` without members of an order). The missing test belongs to `WarriorAllocationTests`.
- **Condition:** the left squad of 8 is out, one warrior is stationed on the right, and a new warrior comes. It must go to the left side, because nobody is stationed there.
- **Consequence of the fault that no test sees:** the new warrior goes to the right side, and the left side stays without a guard until the next mark, at most 20 s.
- **Authority:** R14 and AC-35 ("Prefer fewer stationed").
- **Proof:** with the condition `!Ordered(...)` removed from `lead`, all 2,004 tests passed.

##### R1-L08-03 (P3, confirmed): no test for a member that changes its job

- **Place:** `src/godot-game/core/campaign/army/AssaultProgress.cs:26-27` (`serves`). The missing test belongs to `RallyOrderTests`.
- **Condition:** a member of an order stands at the main building and a player makes it a gatherer. This is possible just after a send, when the member still stood at the stash. The comment of `Settle` says that somebody who is "no warrior any more" leaves the order.
- **Consequence of the fault that no test sees:** a civilian stays on the order. It walks to the portal, and the side stays busy until it is back.
- **Authority:** section 7.4 (a squad has warriors) and the leave rule of plan 08-19.
- **Proof:** with `serves: survivor => true`, all 2,004 tests passed.

##### R1-L08-04 (P3, confirmed): the comment of the payment leaves out the squad

- **Place:** `src/godot-game/core/camp/RunCampPayment.cs:11-14`.
- **Condition:** the comment says that this is the single payment for "every paid camp handler" and lists recruit, job change, construction, upgrade, repair, rebuild and clearing. Since this phase `RallyActions.Assault` pays here too.
- **Consequence:** a reader who looks for everything that costs money misses the squad.
- **Authority:** question 6 of the brief; `docs/code/review.md`, R-83.

#### 3. Answers

**Questions for every lane**

1. *Can a test pass without its case?* Yes, one: E099 (R1-L08-01). The loops in `AssaultReturnTests` that stop early have a check after them (`waited > 0`, or the order is gone).
2. *Hidden facts to a guest?* None found. `RallyOffer.For` gives `Next` only for an explored portal, and an unknown portal and no portal both answer `NoTarget`. A guessed portal answers `StaleQuote` like any wrong one (`RallyActions.cs`, `Assault`). `SideAttacks.cs:36` counts only zombies on explored ground.
3. *Changed tests of `dev`?* The three test files of the lane are new on this branch.
4. *Values from the table?* Yes. Price, squad size, mix, ranges, the distance inside the wall and the 20 s come from `Definitions.Campaign.Assault`. The two rally IDs are constants.
5. *Does a restored run go on in the same way?* Yes. `Order_CapturedOnTheWay_ContinuesTheSame` and `Return_CapturedOnTheWay_ContinuesTheSame` compare the bytes. In my random runs 134 restores gave equal bytes.
6. *Wrong comments?* One, R1-L08-04.

**Own questions**

- *Is the money taken exactly once, from the right player, and never for a refused order?* Yes. The payer is the survivor of the control that sent the command (`SessionCommands.cs:193`), and `RunCampPayment.Charge` changes nothing unless the order is accepted. Money, order and activities go out in one publication. A repeated sequence gives the old answer. Random runs: 65 accepted sends took 25 from the sender each time, and 807 refused sends and 51 recalls took nothing from anybody.
- *Two players send at the same time: who pays?* The one who gets the lock of the session first (`SessionCommands.cs:166`). The second one reads the new root, gets `SquadOut` and pays nothing. With the lock removed, `Phase08_E107_TwoPlayers_FirstWins` and `TwoRecalls_GiveOneReturn` fail.
- *Can a player take over a member without a broken order?* Yes. Both ways to publish call `AssaultProgress.ReleaseControlled` after the players got their survivors (`SessionRevisions.cs:108` and `:186`). The member leaves in the same publication, and an order without members ends. Until the next publication the survivor keeps the activity `Assaulting`. This has no effect, because the camp rules skip a survivor with a player. In the random runs, with 139 joins, no published order had a member with a player.

#### 4. High threats

| Threat | Code | Test that fails without it |
| --- | --- | --- |
| T-08-91, old price or target, repeated send | `RallyActions.Assault` (compares price and target), `SessionCommands.cs:185-191` (one answer for each sequence) | Price: `Refusal_EveryReason_CostsNothing(StaleQuote)`, `Request_WrongForm_IsInvalid`. Target: E101, E104. Repeated send: E106 (read, not broken by hand) |
| T-08-92, order from afar, for the other side, or by an old control | `RallyActions.Reaches`, `SessionCommands.CurrentControl` | Reach: E102, E104 (`wall`), `Refusal_EveryReason_CostsNothing(OutOfReach)`. Control: the row `AccessLost` (read, not broken by hand) |
| T-08-93, two players pay | The lock in `ApplyCampAction`, and `Order` in `RallyOffer.For` | E107 fails without the lock |
| T-08-106, a late recall hits a newer squad | `RallyActions.Recall` compares the order ID; `LastOrder` only grows | E113 and `Recall_WrongRallyOrOrder_ChangesNothing` fail without the comparison |
| T-08-SC, new packages | No package reference and no lock file changed against the base | Checked with `git diff` |

#### 5. Edge cases

- E099: weak, see R1-L08-01.
- E094 to E098 and E100 to E114: they check their case with exact values and can fail. A broken rule made E097, E098, E101 to E104, E107, E108, E111 and E113 fail. For the others I have no such proof and only read them: E094, E095, E096, E100, E105, E106, E109, E110, E112, E114. My script printed only the first four failed tests for each rule, so some of these may have failed too.

#### 6. Hand-off rows

- **H-14:** right. When everybody is inside the border, all are back, so the order ends at once and "no refund" applies (section 7.4, D-06). Against a second press by mistake `RallyPrompt` waits 1 s after the line changed.
- **H-15:** confirmed as not tested. With the other border checked too, all 2,004 tests passed. No finding: plan 08-22, task 3, asks only for the border of the own side. The effect is small: the side is free a little early, and the warrior walks to its post by its normal duty.
- **H-16:** known. The reasons in U-67 and U-68 are right. `SideAttacks` does what U-67 says, and `WarriorHaulTests` fails for each rule of it that I broke.

#### 7. Questions and suggestions

- `AssaultDuty.Attack` says that a member "at a meal" does not attack. No test sees it when this check is gone. No rule of the specification asks for it, so this is only a suggestion for a test.
- After a recall with everybody inside the border the message is "Squad recalled. 0 warriors are returning." (`en.json:3031`, `RallyText.Done`). A text like "The squad is back" would be clearer. This belongs to L14.
- A test for H-15 would fix the decision in place.

#### 8. Checks

| Check | Result |
| --- | --- |
| 11 test classes against an unchanged copy of the core | 399 passed |
| 17 class filters (`Camp*`, `Survivors*`, `Portal*`, `Zombie*`, `Rally*`, `Assault*`, `Warrior*` and others) against the same copy | 2,004 passed |
| 42 broken rules, one at a time, in a copy of the core | 35 seen by a test, 7 not seen |
| The 7 not seen | `mark > 0` (R1-L08-01), count without orders (02), job change (03), the other border (H-15), attack during a meal and attack with any activity (section 7), attack of a returning order. The last one changes nothing, because the activity check stops it too |
| 6 of these 7 again with the 2,004 tests | One seen: `mark > 0`, by `CampaignFixtureTests`. The attack of a returning order was not run again |
| Random runs: 6 runs, up to 15 game minutes each, up to four players who send, recall, join and leave, with job changes, deaths and real defenders | No broken rule. Checked after each action: free members, one order for each side, squad of 8, payer and price, shown answer equal to the real one, equal bytes after a restore |

- "Attack with any activity" is hardly a fault during a fight: the strike at the zombie comes first and uses up the time until the next attack. So I report no gap for AC-39.
- In the random runs all sends came one after the other. Only E107 and `TwoRecalls_GiveOneReturn` use two threads.
- The random runs moved players and gave them money through the saved state, and all ground up to 220 u was explored from the start.
- **Not looked at:** the headless and window drivers of the rally, the drawing of the panel, and any run of the game. No solution build and no `check.cjs`.
- My scripts are in `.local/temp/review-round-1/L08-try/` (`mutate.cjs`, `mutate2.cjs`, `fuzz/Program.cs`, results in `all.txt`, `broad.txt`, `fuzz/fuzz.txt`). The copy of the core, `bin` and `obj` are deleted; `mk.cjs` makes the copy again. No tracked file changed.

## Review round 1, lane L09: camp duties and guards

#### 1. Lane, commit, files

- Lane L09. Commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- 16 of 23 files read completely: the 15 files under `core/camp/` and `WarriorHaulTests.cs`.
- 7 files not read completely: `CampAttachmentTests.cs`, `CampEquipmentTests.cs`, `CampHaulTests.cs`, `CampRefillTests.cs`, `CampRolesTests.cs`, `CampSeamTests.cs`, `CampTabTests.cs`. These are older tests. I read every changed line and the helpers around the changes, not the rest.
- Paths below are relative to `src/godot-game/`.

#### 2. Findings

Two findings: 0 P0, 0 P1, 1 P2, 1 P3.

##### R1-L09-01, P2, confirmed: a guard of a camp without walls no longer visits the stash, so it takes no better gear and fills no arrows

- **Place:** `core/camp/duty/RoleDuty.cs:82-97` (`GuardPost`). The rules that depend on the place are `core/camp/duty/UpkeepDuty.cs:133` and `:162` (an upgrade from the stash needs `AtStash`) and `Stock` (`UpkeepDuty.cs`, from line 294, the top-up needs `AtStash`).
- **Condition:** no completed living wall on the side of the warrior, so every new camp, and a camp whose walls fell. No zombie is needed.
- **Cause:** on `dev` the post without a wall was X 0, inside the 4 u reach of the stash. Now it is 9 u out, and the guard stands 6 to 12 u from the centre. No rule sends a guard to the stash for an upgrade or a top-up. A trip starts only for a missing essential, for hunger without food, or with 0 arrows.
- **Consequence:** the player puts a metal bat into the stash and the warrior keeps its club. An archer stays on one arrow while 120 lie in the stash, and goes into the next fight with it. It also carries no food reserve.
- **Proof:** own console project, the same program against the Core of the base and of the reviewed commit. Two survivors, authored camp, no zombie, no walls, 120 s (300 s for the third row):

| Scene | Base | Reviewed commit |
| --- | --- | --- |
| Melee warrior with a club, one bat and berries in the stash | takes the bat and 3 berries, X 0 | keeps only the club, X -6,000 |
| Archer with 5 arrows, 120 in the stash | 60 arrows, X 0 | 5 arrows, X -6,000 |
| Archer with 1 arrow, 120 in the stash, 300 s | 60 arrows and 3 berries, X 0 | 1 arrow, no berries, X -6,000 |
| Both scenes with walls at 25 u | no bat, 5 arrows, X -21,000 | the same |

- **Limit of the finding:** the last row shows that `dev` already had this gap behind a wall. The phase extends it to every camp without walls.
- **Rule:** specification 7.2: "NPCs automatically obtain suitable gear from the stash and switch to better suitable equipment whenever safe", and "Reserve ... 60 for a warrior archer". 7.2 also demands a real stash visit, so the visit has to be started by a rule.
- **Why the tests are green:** `GuardBesideStash` (`tests/verification/CampEquipmentTests.cs:528`) moves the stash anchor to the guard post at -9 u. No world of the game has the stash there. U-23 and U-46 allow this setup, but their reason ("a guard stood beside the stash only because the post was there") does not say that the behaviour is lost with it. The entries settle the setup, not the loss.
- **Repair:** when the 20 s gate is open, no hostile is near and the stash has a better item or the reserve is below its target, start the existing trip (`CollectingEquipment` or `RestockingArrows`). Add one test with the stash at its real place and the guard at its real post. A trip must not start while the side is attacked (compare U-67).

##### R1-L09-02, P3, confirmed: a melee warrior strikes the air from 15 u on

- **Place:** `core/camp/CampActionPhase.cs:59-83` (`Strike`). It calls `RunCombat.Prepare` for every hostile within `SideAllocation.Threat`. For a melee warrior that is 15 u, but its weapon reaches only 1.0 to 1.6 u. `Prepare` takes stamina, sets the cooldown and raises `Strikes` also when nobody is in reach.
- **Condition:** a melee warrior answers a zombie farther away than its weapon reaches.
- **Consequence:** it swings during the whole approach and arrives with less stamina. Measured from 15 u against a body that stands still, until the first hit:

| Weapon | Strikes | Stamina at the first hit |
| --- | --- | --- |
| Knife | 11 | 57.7 |
| Club | 6 | 86.8 |
| Machete | 7 | 65.2 |
| Bat | 6 | 82.3 |

- **Older part:** the fault is older than the phase. From 12 u base and reviewed commit are equal (knife: 9 strikes, 65.3 stamina). The phase raises the range from 12 to 15 u.
- **Rule:** U-75 is titled "Nobody strikes a target out of reach after the first target died", but its limit for melee is the engagement range, not the reach of the weapon. The comment at `CampActionPhase.cs:20-24` says "the nearest living hostile in its reach". `WarriorAllocationTests.Strike_TargetDiedInTheStep_HitsOnlyWithinReach("melee", 15_000, true)` pins a strike at the air under a name that says the opposite.
- **Repair:** call `Prepare` for a melee fighter only when the target is within `RoleDuty.StrikeReach`, and still turn it. Then change the 15,000 row of the test. If the creator wants the swings, correct the comment, the test name and U-75.

#### 3. Answers

**Questions for every lane**

1. *Can a test pass without having seen a case?* Not in the new tests of the lane that I read. The five older equipment tests see a world that the game does not have (finding 01).
2. *Hidden fact for a guest?* None found in this lane. A warrior stops its work only for a zombie in Attack on explored ground (`SideAttacks`, U-67), so its behaviour shows no waiting wave.
3. *Changed tests of `dev` in the table, none weaker?* All seven changed files are covered by rows or by U-15, U-23 and U-46. The assertions stayed, but the new setup of `CampEquipmentTests` hides finding 01.
4. *Table values read from the table?* Yes. Refuge and local reach come from the world settings (`RoleDuty.cs:93-95`), 15 u and 16 u from `Assault` (`SideAllocation.Reach`), 12 u from `DangerUnits`.
5. *Does a restored run go on the same way?* Yes for sides, posts and the 20 s mark. E025 and E098 to E100 compare it, and I found no state outside the snapshot.
6. *Wrong comment or name?* Yes, the ones in finding 02.

**Own questions**

- *Does anybody strike or shoot at something out of reach?* Archers and towers do not: an archer needs a loaded bow and 16 u (`SideAllocation.Reach`), a tower its own range (`RunCampGuards.Target`). Melee warriors do, up to 15 u (finding 02).
- *Do the camp duties of `dev` behave as before without a zombie?* Gathering, hunting, building and hauling: I found no difference by reading. Guards: no (finding 01). The new posts themselves are intended (R14).

#### 4. High threats

| Threat | Code that prevents it | Test that would fail |
| --- | --- | --- |
| T-08-87 | `ZombieStrikes.Act` skips a missing or dead body, `Strike` returns the same frame when `RunCombat.StrikeAt` gives no candidate | `ZombieTargetTests.Phase08_E029_DeadTargetTakesNothingMore` (dead target), `Strike_NoHandOrNoRecord_WaitsInThisStep` (broken weapons), `Strike_WithoutStamina_Waits`. A missing target has no strike test of its own; the pair comes from `ContactSlots`, which reads the real state |
| T-08-91 | `RallyActions.cs:42-51`: price and target are compared at the commit, the price is the one of the host. One receipt per sequence: `core/session/SessionCommands.cs:185-192` | `RallyOrderTests.Phase08_E104_ChangedFacts_AreCheckedAgain`, `Phase08_E106_RepeatedSequence_ChargesOnce`, `Refusal_EveryReason_CostsNothing("StaleQuote")` |
| T-08-92 | `RallyActions.cs:36` and `:74` with `Reaches` (`:118`), before every other reason. The control lease is checked first: `core/session/SessionCommands.cs:168-173` | `Phase08_E102_RallyInTheRequest_IsCheckedForReach` (exact borders, other side), `Refusal_EveryReason_CostsNothing("AccessLost")` (old control, dead player) |
| T-08-93 | One publication under the session gate (`core/session/SessionCommands.cs:166`); the second request sees the order and gets `SquadOut` (`RallyOffer.cs:156`) | `Phase08_E107_TwoPlayers_FirstWins`, also with two tasks at the same time |

I judged these tests by reading them. I did not break the code to see them fail.

#### 5. Edge cases

E025 and E094 to E100: all proved. Each test compares exact values on both sides of its border and could fail.

#### 6. Hand-off rows

- H-10 (Known): matches the code of `RunCampGuards.Target` and U-44.
- H-16 (Known): matches U-67 and U-68.
- H-18 (Known): cost only, no wrong result seen.

#### 7. Questions and suggestions

- Should a guard behind a wall also visit the stash for better gear? The gap is as old as Phase 7, and one repair of finding 01 can cover both.

#### 8. Checks

- Built test classes `CampAttachmentTests`, `CampEquipmentTests`, `CampHaulTests`, `CampRefillTests`, `CampRolesTests`, `CampSeamTests`, `CampTabTests`, `WarriorHaulTests`, `WarriorAllocationTests`, `CampReservesTests`, `CampSafetyTests`, `CampGuardTests` in one run: 235 total, 235 passed, 0 failed, 0 skipped, 11.7 s. All 12 classes exist in the test sources.
- Own console project `.local/temp/review-round-1/L09-try/`: `Program.cs` holds the scenes of both findings. It ran against the Core in the test output folder and against a Core that I built from an export of the base (`git archive`). To repeat it, export the base into `base/` again and run `run.sh`. The first run of the scenes was not usable, because the survivors still had an old walk; I removed the walk from the snapshot and ran again. The tables show the later runs.
- `bin`, `obj` and the base export are deleted. `git status --short` is empty.
- Not looked at: the unchanged parts of the seven older test files, the game with a window, engine tests, headless scenarios, and any run with a broken copy of a rule. The stamina cost of finding 02 was measured against a body that does not move, not against a walking zombie.

## L10: Explored ground and public world

#### 1. Scope

- Lane L10, commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0`.
- All 20 files of the lane were read completely.
- Read beside them, because each public member was followed to its filter: `ViewProjections`, `HudProjections`, `ItemProjections`, `CampaignAudit`, `RallyOffer`, `RunCampaign`, `SpawnRandom`, `RegularWaves`, `ZombieSpawner`, `SessionOpening`, `PortalDamage`, `RunCampGuards`, `RunCampSafety`, `CampClearActions`, `CampTerritoryRecords`, `CampaignProtocol`, `HostileRows`, `ProjectileMark`, `ProjectileArrow`. In part: `RunCampTerritory`, `RunProjectiles`, `RunCampPeople`, `BuildDuty`, `HostileRowsTests`, `CampaignHudTests`.

#### 2. Findings

##### R1-L10-01 (P1): every guest can compute the seed of the campaign from the public session ID

- **Place:** `src/godot-game/core/campaign/RunCampaign.cs:223` (`SeedOf`) and `:58`; the key comes from `core/session/SessionOpening.cs:83`.
- **Condition:** always, in each LAN run. The seed is the plain FNV-1a hash of `"campaign:" + sessionId`. The session ID is in every public state (`FoundationSnapshot.SessionId`, and `SessionId` of the envelope). Nothing secret goes into the hash.
- **Consequence:** `SpawnRandom.For(seed, wave ID, index)` decides the type and the belongings of each zombie. The wave IDs follow from the day and the portal (`wave.regular.2.left.portal.1`), and the weights are in the content. So a changed guest client knows the type of every zombie of every future wave, and can also compute its belongings, before the wave exists. A normal client shows nothing of it.
- **Rule:** 08-PLAN-OUTLINE line 295 "Never on the wire: seed, waves, ..."; threat T-08-118 (high); question 2 of the brief. The formula is written in plan 08-06, but no U entry says that the seed may be derivable.
- **Confirmed.** Own program against the built `KingdomZombies.Core.dll`: a run with a random GUID as session ID, as `FoundationCoordinator.cs:83` makes it. The hash of `roster.SessionId` from `ReadRunPublic()` was equal to `Campaign.Seed`. The types of all 12 zombies of night 2 were computed from it, and 12 of 12 were right (shambler, runner, archer).
- **What the tests miss:** `CampaignWireTests.Hidden_Facts_AreInNoByte` writes a fixed seed (1873124990) into the run and searches for its digits. It never looks at the seed that a real run gets, so it cannot see this fault.
- **Correction:** give a new run a random seed of its own that never leaves the host, and pass it to `RunCampaign.Initial`. It is already saved, so a restored run needs nothing. Tests can pass a fixed one. A test should prove that two runs with the same session ID and different secrets have different seeds.
- **Note:** `RunSuccession.Start` (which survivor a dead player gets) and `RunCampResources.Initial` (wildlife) use the same pattern. They are unchanged from `dev`, but the same correction fits them.

##### R1-L10-02 (P2): the end of an arrow names a portal that nobody has explored

- **Place:** `src/godot-game/core/projections/RunProjections.cs:86-87` and `core/projections/CampaignProjections.cs:47-63` (`Target`).
- **Condition:** a survivor stands more than 24 u and at most 25 u from the center of a living portal and shoots it. The hit box of a portal is 1 u wider than its center on each side (`map-sites.json`, `projectileRect` [-1, -9, 2, 9]). The impact lies on the front face, which is explored, while the center, which decides about the portal, is not. The filter looks only at the place of the impact, and `Target` hides zombies, corpses and piles, but no portal.
- **Consequence:** host and guests get an impact with `Kind` `Portal` and `TargetId` `right.portal.1`, while `Portals` is empty and the rally offers no target. The ID and the place of an unexplored portal are out for one second. The gap is small, at most 1 u, and that is why this is P2 and not P1.
- **Rule:** specification 17.7 "unexplored ground hides portals and enemies"; AC-51 "immediately below ... the reveal boundary"; plan 08-24, line 162: the impact "of a survivor's arrow at an unexplored portal" is left out.
- **Confirmed.** Real steps of 16 ms with an arrow of a survivor at the speed and the gravity of the table:

  | Survivor at | Explored up to | Portal rows | Impact |
  | --- | --- | --- | --- |
  | 75,000 | 99,000 | none | X 99000, `Portal`, `right.portal.1` |
  | 75,500 | 99,500 | none | the same |
  | 75,999 | 99,999 | none | the same |
  | 76,000 | 100,000 | `right.portal.1` | the same, correct |

- **What the tests miss:** `Spits_AndImpacts_AreSplitAndFiltered` puts the portal impact at 100,000, the center. A real arrow never ends there.
- **Correction:** leave out an impact of the kind `Portal` while the center of its portal is not explored. A null target is not enough: the guest refuses a nameless `Portal` impact (`FoundationEquipmentProjection.cs`, `ImpactFrom`), and the kind alone would tell the same.

##### R1-L10-03 (P2): an arrow of a survivor shows where a hidden portal or zombie stands

- **Place:** `src/godot-game/core/projections/CampaignProjections.cs:103-107` (`Seen`), used in `RunProjections.cs:175-180`.
- **Condition:** a survivor shoots over unexplored ground. A bow reaches about 55 u, exploration only 24 u. The flight is public everywhere, but an impact on unexplored ground has no row. So the arrow is in one state and gone in the next, high above the ground.
- **Consequence:** an arrow that misses ends at ground height. One that disappears in the air has met something. Its last place and its velocity give the place of a hidden portal or a hidden living zombie to about one step of flight (0.4 u). This works in the normal picture too, for each player, with one arrow at a time.
- **Rule:** specification 17.7; AC-51 "Undiscovered portals and live enemies in unexplored territory never appear"; T-08-119 (side channels). The accepted rest of T-08-119 covers only gaps in numbers, "not who, where or at whom". Plan 08-24 lets the arrow of a survivor have a row there, but neither the plan nor U-53 mentions that its disappearance tells a place. If the creator accepts it, it needs its own U entry.
- **Confirmed for a portal.** Survivor at 60,000, ground explored up to 84,000, shot at 30 degrees. Last public row: X 98,797.9, Y 5,616.9, falling. Next state: no arrow, `Impacts` empty, `Portals` empty. The hidden portal has its face at 99,000. The left side gives the mirror image. For a hidden zombie it follows from the same code (`RunProjectiles.Trace` stops at it, and `Impacts` is filtered in the same way); I did not run that case.
- **Correction:** the smallest one is one rule for all flights: a row only while the arrow is on explored ground. Then every arrow ends for the viewer at the border. `Spits_AndImpacts_AreSplitAndFiltered` expects arrow 5 at 30,000 to be public and would have to change with an entry.

##### R1-L10-04 (P3): `PortalRows` is dead code, and its class calls it public

- **Place:** `src/godot-game/core/camp/territory/CampTerritoryRecords.cs:10` and `:41-45`; type `core/camp/territory/PortalRow.cs`.
- **Condition:** 08-24 moved the public portal rows to `CampaignProjections.Portals`. Only `CampSeamTests.cs:284` and `CampTerritoryTests.cs:102` still call `PortalRows`.
- **Consequence:** no player sees it. The summary "builds their public rows" is wrong for portals now, and the method gives all six portals without a filter. Who uses it for a public value again opens the leak that 08-24 closed. The two tests check a row that the game no longer sends.
- **Rule:** R-34 (every API is necessary), R-83/R-84 (names and descriptions are right).
- **Confirmed** by a search for all callers.
- **Correction:** remove the method and the type, and let the two tests read `Camp.Territory.Portals`.

#### 3. Answers to the questions

**For every lane**

1. *Pass without a case?* Not in the test classes of this lane. `Hidden_Facts_AreInNoByte` has a positive control and counts its hidden zombies and items first. It has the two blind spots of findings 01 and 02.
2. *Hidden facts for a guest?* Yes: the seed (01), an unexplored portal (02), a hidden portal or zombie by a stopped arrow (03). No wave, queue, delay or retaliation was found in a public or private row.
3. *Changed tests of `dev`?* `CampWireTests` and `WorldProportionTests` are in the table (U-19, U-24). The new exact texts are at least as strict as the old ones. No other changed value in these two files.
4. *Table values?* The reveal distance and the map edges come from DT-09 (`ExploredGround.cs:54-58`), the maximum of a portal from its profile (`CampaignProjections.cs:156`). The 300 ms of a flinch are a picture constant and not in a table.
5. *Restored run?* The spans come back byte for byte and `Reveal` keeps the instance (E142). Impacts are not saved on purpose (`ProjectileMark`).
6. *Wrong comments?* Finding 04. The summary of `CampaignProjections.Target` is right about what the code does; it only shows that portals are missing.

**Own questions**

- *Each member followed to its filter:*

  | Public member | Filter | Result |
  | --- | --- | --- |
  | `Hostiles`, `Strikes`, `Flinches`, `Heights` | `HostileProjections.Alive`, before the chunks are cut | good, no gap in chunk IDs |
  | `Bodies`, `Corpses` | `Dead`; a hidden zombie corpse is taken out of `Corpses` by the complete set `fallen` | good |
  | `Loot` | `HiddenLoot` and `bodies` | good |
  | `Actors` | only survivors and test stand-ins; zombies are out | good |
  | `Arrows`, `Spits` | `Seen` | finding 03 |
  | `Impacts` | place of the impact, `Target` | finding 02 |
  | `Guards`, `People`: `TargetId` | `Target` | good for zombies, corpses and piles. A person can name a portal only through an order, and its portal is explored |
  | `Portals` | `Visible` | good |
  | `Rallies` | `RallyOffer.For` gives null for unknown and for none, and `NoTarget` for both | good |
  | `Sites`: `Waiting` | not filtered. `Danger` needs a hostile within 12 u of a route that a buyer walked, so this ground is explored; `Route` needs a portal before an ordered site | no leak found |
  | `CampEvents` | kinds of the camp only, no wave and no portal | good |
  | `Clock`, `Outcome`, `Explored`, `Defenses`, `Plants` | public by decision | good |
  | `Wildlife` | not filtered by plan. Animals flee only from survivors, so they do not tell of zombies | good |
  | Private views | nearby and external rows need reach; the camp scope drops `OutOfReach` rows, so `PortalBlocks` shows only beside the site | good |
  | Roster | the session ID | finding 01 |

- *Is every filter in the core, before the bytes are made?* Yes. `RunProjections.Public` is the only builder, `SessionAuthority.ReadRunPublic` keeps its result for one publication, and `FoundationPublicWorld` only splits and joins it. The client filters nothing.

#### 4. High threats

| Threat | Code | Test that fails without it |
| --- | --- | --- |
| T-08-39 | `SessionAuthority.cs:47-51` builds once for each publication; `FoundationRunPublisher` shares its parts | `HostileRowsTests.PublicWorld_SameRevision_BuildsOnce`; `CampConvergenceTests` reads `SharedParts`; `HostileRows_BuildCost_IsMeasured` gives the time |
| T-08-116 | `FoundationCoordinator.cs:171-180` needs an own session; no message exists | `CampaignWireTests.Continue_OnlyTheHost` counts packets and revisions |
| T-08-117 | No message carries progression data; added members are refused | `CampaignDefinitionsTests.Phase08_E057_StaleGuestProgression_HostDataDecides` (named by the plan; I read its cases, not all of its helpers) |
| T-08-118 | `CampaignProjections.Visible` and `Target` | `Hidden_Facts_AreInNoByte`, `Hostiles_AtTheEdge_FollowTheGround`. **Not complete:** findings 01 to 03 |
| T-08-SC | No package and no lock file changed. The two changed project files only add tables and leave out client files | The diff of project, lock and package files against the base |

The plan 08-12 has no other threat with the severity high.

#### 5. Edge cases

- E136 to E143: all proved, each can fail. E136 checks 75,999 and 76,000 and both sides of the border, E137 the single free subunit, E143 a dead survivor, a zombie, a stand-in, an animal and a tower.
- E144 (`CampaignHudTests`): proves 7 of 8 states with every key. The eighth, the open in-run menu, is left to `basic.headless`, and the comment says so.
- E147 (`CampaignHudTests`): proved for both catalogs and for names with braces.

#### 6. Hand-off rows

- **H-22** (known, accepted): the reason is right for gaps in the numbers of arrows, zombies and corpses. It does not cover an arrow that disappears in its flight, because that gives a place (finding 03).
- **H-23** (look): loot rows, target IDs and zombie arrows are hidden as U-53 says, and the tests check each one at the border. Two cases are missing: portal impacts (02) and the flight of the other arrows (03).

#### 7. Questions and suggestions

- A tier 3 tower shoots 28 u far and exploration reaches 24 u. A tower without a wall before it could shoot at a zombie on unexplored ground, and its arrow would show the direction. The correction of finding 03 removes most of it. I did not try it.
- `CampWireTests`: the comment of `CampEnvelope_EachCampKind_DecodesAndUnknownKindRejects` says "version 2 is incompatible", but the test refuses version 4. The sentence is older than this phase.
- `CampProjections.CampPortals` only calls `CampaignProjections.Portals`. The caller could use it directly, as it does for the rallies.

#### 8. Checks

- Built tests, one command: `CampaignWireTests`, `ExplorationTests`, `CampaignMapTests`, `CampWireTests`, `WorldProportionTests`, `HostileRowsTests`. Result: 171 of 171 passed in 9.6 s.
- Own console program in `.local/temp/review-round-1/L10-try/`, with the three experiments of findings 01, 02 and 03. `Program.cs` holds the last one (03) now; `bin` and `obj` are deleted.
- Diff of project, lock and package files against the base.

Not done: no real LAN, no window, no driver. The wire checks and the client readers in other lanes were read only as far as the findings need them. The time of the public build was not measured again.

## Review round 1, lane L11: network, session of the client and convergence

#### 1. Scope

- Commit: `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- All 18 files of the lane were read completely, with one small gap: about 15 lines of the head (usings) of `FoundationWireFrameTests.cs`.
- Also read outside the lane: the rest of `foundation/session` and most of `foundation/network`, `FoundationPublicWorld`, `CampaignWorkspace`, `CampaignWorld`, the core projections and publication, `CampDefeatTests`, parts of `CampaignCoherenceTests`, `CampaignWireTests` and `CampaignDefinitionsTests`, and the guest judges of the LAN drivers.

#### 2. Findings

P0: 0, P1: 0, P2: 0, P3: 2.

##### R1-L11-01 (P3): a lost run is offered as "Available" in the session list

- **Place:** `src/godot-game/game/foundation/menu/FoundationMenu.cs`, `Advertise()`, the argument `availability: count >= 4 ? "Full" : "Available"` (line 297).
- **Trigger:** a host with fewer than four players stays on the defeat screen. Another player opens Join LAN.
- **Consequence:** the list shows the lost camp as "Available" and the Join button works. The host then refuses everybody (`FoundationHostAdmission.Reserve`, "Ended: ..."), and the player reads "The camp has fallen" only after the attempt. The word "Unavailable" exists already: `DiscoveryCodec.cs:47` accepts it, and `MenuBrowserPane.cs:104` closes the Join button for it. Nobody sends it.
- **Authority:** specification section 10.1, line 692: the list shows the "compatibility/join status". Runs that are lost are new in this phase. U-50 decided only the text of the refusal, not the list.
- **State:** confirmed by reading the code from the sender to the button. Not seen in a window.
- **Repair:** send "Unavailable" when the public world has a defeat. `FoundationHostAdmission.Lost()` already reads this.

##### R1-L11-02 (P3): a doc comment describes the wrong method

- **Place:** `src/godot-game/tests/verification/CampConvergenceTests.cs:297`.
- **Trigger:** commit `a93888fd` put the helpers `Parts` and `Quiet` between a comment and its method.
- **Consequence:** `Parts` has two summaries. The first one, "Builds the camp-role request for a gatherer job at 8.", belongs to `Role` (line 316), which has none now.
- **Authority:** brief, question 6 (a wrong comment that misleads).
- **State:** confirmed by reading.
- **Repair:** move line 297 to line 316.

#### 3. Answers

##### Questions for every lane

1. **Can a test pass without a case?** None found in this lane. The tests check that their lists are not empty (`Frames(...).Any(...)`, `items.ShouldNotBeEmpty()`), and `Hidden_Facts_AreInNoByte` finds known facts with the same search. All convergence tests compare with the world of the host, not only guests with each other.
2. **Hidden facts to a guest?** None found. The filter is in the core before anything is encoded (`HostileProjections.Alive`, `Dead`, `CampaignProjections.Visible`), and the chunks are cut after the filter, so they have no gaps.
3. **Changed tests of `dev`?** All changes of the lane are in the table (protocol number 4 to 5, the removed argument `attempt` of `Encode`, new tests and helpers). None is weaker.
4. **Public values from the table?** The lane has only limits of the wire and times of the connection as constants. No balance value stands in it.
5. **Restored run?** Yes. E155 and E157 compare the bytes of the saved run and of the restored run after each step.
6. **Wrong comments or pages?** One: R1-L11-02. `lan-foundation-checks.md` does not describe the new sign of life; see suggestion 2.

##### Can an old view or state keep a dead connection open, or close a living one?

**No to both.**

- **Old view:** `FoundationViewInbox.Offer` refuses each number that is not above the last one of its scope. The time is set only after it accepted (`FoundationGuestReplica.cs`, `ReceiveGuestRun`). Before that the connection must live and session, binding, player, actor and attempt must be right. Own experiment: 106 old packets were sent again 3 s later, in a running and in a lost run. None counted.
- **One theoretical exception:** a repeated part of a view that is not complete yet is accepted for less than 5 s. The channel is reliable and does not repeat, and the stage ends after 5 s. So it cannot keep a connection open.
- **Old state:** refused by `candidate.Revision <= _remote.Revision` before the time is set.
- **Living connection:** the host goes on with its views after the end (`FoundationRunPublisher.RefreshRunViews`). Own experiment: after the main building fell, and after everybody died in one moment, two guests stayed connected for 60 s of game time or longer. When one left, the other stayed.
- **The tests can fail:** in a copy without the new line, all guests lost the host after 10 s, also the one who joined during the defeat. In a copy that counts every view, the old packets counted, so the second half of `AfterDefeat_GuestStaysConnectedUntilTheHostIsSilent` would fail too.
- **`f178580f`:** `CampaignWorkspace.Known` keeps only the defeat and its record for the picture, until a new world comes. It never touches the time of the last response, so the loss after 10 s still happens. `AfterDefeat_ConnectionDrops_KeepsTheDefeat` proves it.
- Not proved: a real broken cable between two computers (U-76 says so).

##### Can a damaged message stop the other side?

**No case found.** An own program changed each member of real messages (wrong type, null, huge, not finite, missing, added) and random bytes:

| Direction | Messages | Result |
| --- | ---: | --- |
| Guest to host, running run | 11,228 | No exception, host and the other guest go on |
| Guest to host, lost run | 11,228 | No exception, host goes on |
| Guest to host while it closes | 11,228 | No exception |
| Host to guest | 12,362 | No exception. Only a valid `end` closed the guest |

The host refused about 10,500 messages in each of the first two rows and answered about 740 with a status, for example "InvalidAction", "OutOfReach" or "Accepted". All three players were still there at the end, and the lost run stayed lost. While the host closes, only the reading of a message is reached. Of the changed states 572 were still legal and were installed by the guest. Not covered: `world-part` (covered by `Rows_Malformed_AreRefused`), real item actions, and the picture that a changed but legal world gives.

##### Does a late guest see the same world?

**Yes.** Every guest gets the same bytes (`FoundationRunPublisher.Shared`), and `PublicWorld_TwoGuests_GetTheSameBytes` and `FourPeers_WholeCampaign_Converge` compare them with the host. A guest who had a place before the defeat and confirms after it becomes ready, sees the defeat and stays (own experiment).

#### 4. High threats

| Threat | Code | Test |
| --- | --- | --- |
| T-08-39 | `SessionAuthority.ReadRunPublic` and `FoundationRunPublisher.Shared` keep the result of one revision | `PublicWorld_SameRevision_BuildsOnce`, `PublicWorld_TwoGuests_GetTheSameBytes` |
| T-08-116 | `FoundationCoordinator.DismissVictory`: no session, no effect | `Continue_OnlyTheHost` counts the packets |
| T-08-117 | `FoundationProtocol.Shape` and `UnmappedMemberHandling.Disallow` | `Phase08_E057_StaleGuestProgression_HostDataDecides` |
| T-08-118 | `CampaignProjections.Visible` in the core | `Hidden_Facts_AreInNoByte`, with known facts as control |
| T-08-161 | `CampaignChecks` | `Malformed_CampaignPart_IsRefusedWhole` |
| T-08-162 | Identity by ID, never by label | `Phase08_E161_EqualAndForeignNames_NeverMixIdentities` |
| T-08-163 | One restore of the whole root | `Phase08_E155_...`, `Phase08_E157_RestoredTwice_RepeatsNothing` |
| T-08-191 | Input only to own process IDs, wait for a focused draw | Self-tests of the drivers pass. I did not read the input driver itself; that is lane L23 |
| T-08-192 | `hiddenFacts`, `noGuestAudit` in `campaign-headless-lan.cjs:142` and `:152` | `LanFacts_HiddenWord_NamesRoleAndWord` and the audit self-test |
| T-08-194 | `guestCard` in `campaign-window.cjs:1258` | `campaign-window.test.cjs:765`; the card of a host is refused |
| T-08-SC | No package | The diff changes no lock or package file. Two `.csproj` files only list content and source files |

#### 5. Edge cases

E152 to E164: all proved. One remark: the text search for labels in E161 cannot find names with characters outside ASCII, because the raw JSON escapes them. The comparison of the whole evidence in the same test covers it.

#### 6. Hand-off rows

- **H-07:** no fault found, see section 3. A real connection loss was not tried.
- **H-08:** no fault found. `RunSuccession.WhileOpen` empties the queue, and a refused guest gets his own text (`Join_LostRun_SaysThatTheCampHasFallen`). The list before it is R1-L11-01.
- **H-24:** Known, no change.
- **H-48:** Known. Nothing ran on Linux here.

#### 7. Questions and suggestions

1. **A guest whose world stands still is not told.** Since `d9c3a561` the views also count during a running run. In an own experiment a guest got views but no world, or only damaged worlds. He stayed connected for 120 s with the old picture and no message. Before the commit he lost the connection after 10 s. I found no real message of the host that a guest refuses, so this is no finding. Is it wanted? If not, count a view only when the known world has an end, as the comment in `ReceiveGuestRun` suggests.
2. `docs/workflow/lan-foundation-checks.md` could say in one sentence what counts as a response of the host (U-72).
3. `FoundationConnectionLifetime.DrainEnd` catches fewer kinds of errors than `FoundationCoordinator.Receive` (no `ArgumentException`, no `OverflowException`). Older than the phase. 11,228 damaged messages gave none of them.

I also looked at the size of one row: a chunk of 128 zombies that all strike. By estimate it has about 18 KB, below the limit of 32 KB, also with long names of the players. Not measured.

#### 8. Checks

- Built test classes, one run: 341 passed, 0 failed (`CampaignConvergenceTests`, `CampaignSurfaceTests`, `HostileRowsTests`, `CampConvergenceTests`, `CampCoherenceTests`, `FoundationLanProtocolTests`, `FoundationWireFrameTests`, `SurvivorsPublicationTests`, `CampDefeatTests`, `OutcomeCardTests`, `CampaignWireTests`, `CampaignCoherenceTests`).
- `CampaignDefinitionsTests`: 26 passed, 0 failed.
- `node --test` of `campaign-drivers`, `campaign-window` and `campaign-prohibitions`: 237 passed, 0 failed.
- Own program in `.local/temp/review-round-1/L11-try/`: connection, old packets, damaged messages, and two changed copies of `FoundationGuestReplica.cs`. It compiles the client sources together with the built core. `bin` and `obj` are deleted. `mk.cjs` and `run.sh` build it again.
- One command of mine contained `check.cjs --help`, which the brief forbids. The permission check blocked the whole command, so nothing ran.
- Not looked at: the game in a window, a real network between two computers, Linux, and the full cost measurement of U-14.

## Review round 1, lane L12: client frame and input

All paths are below `src/godot-game/` when they do not start with another folder.

#### 1. Lane

- Reviewed commit: `8bea977d26d82b14d203f50d7691c26270dd0677`. HEAD is `b57a98f7`; the later commits change only `.planning/`.
- Base: `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- Lane files read completely: 14 of 14. Many callers and consumers were read too, some of them only in part.
- Not opened: the list of acceptance criteria in `08-SPEC.md`. I used the UI contract, the plans, the decisions and chapter 17.7 of the version 0.1 specification.

#### 2. Findings

No P0, no P1, no P2. Two P3. Both are about tests; I found no fault in the behaviour of the game.

##### R1-L12-01 (P3): E144 does not prove E and I under the in-run menu

- Place: `tests/verification/CampaignHudTests.cs:203-207`; the missing step is in `tools/game-tests/headless.cjs:351-359`.
- Trigger: a change that lets E or I through while the in-run menu is open.
- Consequence: the bag or a camp panel would open under the menu, and no check that I found would fail. The comment says that `basic.headless` proves the eighth state. `verifyMap` presses only M and Escape there, `verifyRunMenu` (150-222) has no E or I step, and I found none in the scenario drivers.
- Authority: E144 and the UI contract "Order of input owners": the open in-run menu has all four keys.
- The game is right today: `game/foundation/menu/FoundationRunMenu.cs:95-112` returns true for every key while the menu is open.
- Repair: press I and E next to M in `verifyMap` and require that the bag, the camp window and the map stay closed.
- State: confirmed by reading and by a search over the drivers. I did not run the game with such a fault.

##### R1-L12-02 (P3): the test "window loses focus" cannot fail for its subject

- Place: `tests/verification/CampaignSurfaceTests.cs:63-87`, `Map_WindowLosesFocus_StaysOpen`.
- Trigger: a change in `RootScene.LoseFocus` or `FoundationWorldInput.LoseFocus` that closes the map.
- Consequence: the test stays green. It only repeats equal frames, and both classes are excluded from the test project (csproj, the `Compile Remove` lines for `Root*.cs` and `FoundationWorldInput.cs`). The name claims a proof that is not there.
- Authority: hand-off row H-25 says itself "No test".
- The game is right by reading: `RootScene.cs:113-117` does not touch the map.
- The real proof is the judge `mapKept` (`tests/scenarios/campaign-window.cjs:1228`, used in `campaign-lan.cjs:166`). It has its own negative cases, but its window run comes only in 08-42.
- Repair: name the test after what it proves (equal frames keep the map, a lost connection closes it) and point to the window row for the focus.
- State: confirmed by reading.

#### 3. Questions

##### Six questions for every lane

1. **Can a check pass without its case?** Yes for the two findings above. The E144 table itself can fail: I broke `CampaignWorkspace` in four ways and the same 28 cells found each one (section 8).
2. **Does a guest get a hidden fact?** I found none. `CampaignViewFrame` and `CampaignObservation` hold only the public world and the player's own views; the core filters before the encoding (`core/projections/CampaignProjections.cs:28`, `:71`).
3. **Changed `dev` tests?** This lane has no changed older test. The new controls line is in the table (U-18). The old sample of that line in `survivors-drivers.test.cjs:617` is synthetic and harmless.
4. **Table values?** The lane code has no hard-coded balance value. The size limit of a pack is a limit of the client.
5. **Restored run?** The lane saves nothing. The map, the card and the defeat follow the published world.
6. **Wrong comment, name or page?** The comment at `CampaignHudTests.cs:206-207` and the test name in R1-L12-02. Nothing else found.

##### Own questions

**a) Who gets a key, and does one press act twice?** By reading, the owner is the one of the UI contract in every state. I found no press that acts twice.
- Order: in-run menu, then defeat, map and card, then camp (`RootScene.cs:243`, `FoundationRoot.cs:73-131`).
- M or Escape that closes the map comes back as used, so Escape does not open the in-run menu too. Held keys end when a window opens or closes.
- A defeat closes an open in-run menu in the same frame (`RootScene.cs:192`).

**b) Can the defeat of an old run show in a new run or in a joined game? No.** The parts:
- `_lost` is written only in `CampaignWorkspace.Known` (`CampaignWorkspace.cs:86-94`) and cleared in `Reset` (`:151-160`).
- Every way out of a run goes through `FoundationRoot.ReturnToMenu` (`FoundationRoot.cs:426`), which first calls `RootScene.Reset`, then `RootCampaign.Reset`, then `CampaignWorkspace.Reset`.
- `Enter`, `Browse` and `JoinAddress` need `_coordinator is null`, so a new session cannot start before that Reset.
- Even without the Reset, the first world of the next run clears `_lost`, and `ShowWorld` (`FoundationRoot.cs:373-378`) shows no campaign view before a world exists.
- A guest cannot get another run on the same coordinator: the session ID is checked (`FoundationGuestReplica.cs:81`).
- Limit of the proof: the unit test covers `Known` and `Reset`. That the scene root calls `Reset` is proved by reading only; the row `campaign.solo.defeat` presses "New run" and has not run yet.

#### 4. High threats

| Threat | Code | Test | Result |
| --- | --- | --- | --- |
| T-08-116, a guest closes the card for all | `core/campaign/outcome/VictoryDismissal.cs` takes only the binding `local`; `FoundationCoordinator.cs:171-180` needs the own session | `CampaignWireTests.Continue_OnlyTheHost` | Holds, test passed |
| T-08-117, a guest brings its own progression | No message carries progression; `FoundationProtocol.Shape` refuses extra members | `CampaignDefinitionsTests`, the E057 test | Holds, test passed |
| T-08-118, hidden facts in the bytes | `CampaignProjections` filters before the encoding | `CampaignWireTests.Hidden_Facts_AreInNoByte`, with a positive control | Holds, test passed |
| T-08-SC, packages | The diff changes no lock file and no `.props` file; the two changed `.csproj` files get no package | Diff only | Holds |

Medium threats, looked at too: T-08-41 (E144 table), T-08-42 (`verifyMap`), T-08-43 (view frame), T-08-44 (`Art_BrokenPack_NamesPackAndPart`), T-08-45. No fault found; T-08-41 has the gap of R1-L12-01.

#### 5. Edge cases

- E144: seven states proved, the eighth (in-run menu) is weak, see R1-L12-01.
- E057: proved, and the test can fail.

#### 6. Hand-off rows

- H-07: no fault found. The defeat stays through `Known`. The real loss of a cable was not tried.
- H-25: right by reading. The unit test does not prove it (R1-L12-02); the picture belongs to 08-42.
- H-26: right by reading. A missing, empty or too large file, a missing atlas and a missing part name the pack. The engine part is not run by me.
- H-27: no fault found. Mouse motion and releases reach the defeat screen, and nothing below it acts.
- H-49: the repair only splits the path; the game reads the same file. I did not run the older check.

#### 7. Questions and suggestions (no findings)

1. No test in `OutcomeCardTests` covers the `null` branch of `Known`: a next, not lost world without a Reset, and then no world. My broken copy `NextWorldKeepsLost` differs from the real class only there. Two more lines in `AfterDefeat_ConnectionDrops_KeepsTheDefeat` would cover it.
2. `CampaignArt.Place` (`CampaignArt.cs:72-83`) reads `offsetTopLeftExact` late; its error would not name the pack or the part. The packs are read at the start of the game, so a player would not meet it in a run.
3. After "New run" the host waits up to about 1.5 s. By reading, Escape does not cancel that wait, and an opened Sound page would stay over the new run. This is code of L15.
4. Closing the map with M or Escape has no sound, while its button has `ui-cancel`. Is that wanted?
5. The victory card goes away for up to 10 s when a guest loses its connection. U-76 keeps only the defeat, so this follows the decision.

#### 8. Checks

- Built tests, one command, classes `CampaignHudTests`, `CampaignSurfaceTests`, `OutcomeCardTests`, `CampaignWireTests`, `WorldInputPolicyTests`, `CampaignDefinitionsTests`: 118 passed, 0 failed, 0 skipped, 9.2 s.
- Own console project in `.local/temp/review-round-1/L12-try/`: copies of `CampaignWorkspace`, one real and seven broken, with my own copy of the 28 E144 cells and a small stand-in for the panels. This is not a run of the repository tests against broken code.

| Copy | Wrong E144 cells | `Known` |
| --- | --- | --- |
| Real | 0 | Defeat kept without a world; gone after the next world; gone after Reset |
| Escape unused in the defeat | 1 | as real |
| Escape unused when it closes the map | 2 | as real |
| M reaches an open panel | 2 | as real |
| The card captures the world | 4 | as real |
| Reset keeps the defeat | 0 | Old defeat after Reset while no world exists; gone with the first world |
| The next world keeps the defeat | 0 | Old defeat comes back when that next world goes |
| Nothing kept | 0 | Defeat lost with the connection |

- The last three do not touch the keys, so 0 wrong cells is right for them. By reading, `AfterDefeat_ConnectionDrops_KeepsTheDefeat` would catch "Reset keeps" and "Nothing kept", but not "The next world keeps".
- `bin` and `obj` of the project are deleted. No tracked file changed.
- Not done: no `node --test`, no engine run, no window run, no LAN run with two machines, no build of the solution. The spectator focus, the drawing and the real focus loss are judged by reading only.

## L13: maps, clock, sky and texts (round 1)

#### 1. Scope

- Commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- The worktree stood at `b57a98f7` during the last checks. The only commit after `8bea977d` is a `docs(08-40)` commit.
- Files of the lane: 30. Read completely: 30. Not read: none.
- Parts of files of other lanes were read to follow calls (HUD action row, spectator card, root scene, outcome, rally).

#### 2. Findings

##### R1-L13-01, P2: the asset bindings are stale, and a repository test is red

- **Place:** `src/godot-game/game/docs/README.md` (whole file) against `src/godot-game/game/content/packs/delivery.json` (`guides`, row `src/godot-game/docs/README.md`) and `src/godot-game/game/content/pack-index.json`.
- **Condition:** always, on a clean tree. Commit `20b57774` changed the guide after the baseline. Nobody ran `asset-bindings.cjs --write` after it. The pack holds 5515 bytes of the guide, the file has 9088.
- **Consequence:** `asset-bindings.cjs --check` fails with 4 problems (177 valid outputs, 180 expected). The test "asset cascade check passes on the current tree" in `bindings.test.cjs` fails (14 of 15 pass). The packaged guide has the old text. The baseline row "pass. 180 bindings" in `08-REVIEW.md:25` is true for `b6de22a4`, but not for the reviewed commit.
- **Rule:** T-08-134, "bindings are written on a committed tree"; `src/godot-game/tools/README.md:25`.
- **Repair:** run `asset-bindings.cjs --write` on a clean tree, commit the result and run the check again. Do it after the last change of that guide.
- **Confirmed:** `node src/godot-game/tools/verification/asset-bindings.cjs --check` and `node --test src/godot-game/tools/verification/bindings.test.cjs`.
- **Not checked:** which rows of `check.cjs` contain this test, and what the game itself does with the stale pack.

##### R1-L13-02, P2: the minimap strip crosses the action row when the window is a little higher than 16:9

- **Place:** `src/godot-game/game/foundation/campaign/surfaces/MapStrip.cs:62-65, 85-86`.
- **Condition:** the strip stands at the fixed rows y 700-716. The action row hangs on the lower edge (`HudPaneActions.cs:30-32`, from -72 to -24). `project.godot:23-24` uses `canvas_items` with `expand`, so the height of the view changes with the window. The two overlap for a view height above 724 and below 788.
- **Example:** a maximised window on a 1920x1200 screen, with about 1920x1129 inside, gives a view of 1280x753. The action row is then at y 681-729 and the strip lies across it.
- **Consequence:** the strip is drawn over the hand, ammunition and food tiles for the whole run.
- **No fault at:** exactly 16:9 (1280x720, 1920x1080) and 1280x800.
- **Rule:** `08-UI-SPEC.md:279` (4 px clear of the action row) and UA-1 (`:71`, 4 px above the screen edge).
- **Repair:** place the strip from the height of the view (height - 20), as the action row does, and place it again when the size changes.
- **Confirmed** by calculation from the code. Nobody has seen it in a window. The window judge `campaign-window.cjs` works with 1280x720 only, so it cannot see this.

##### R1-L13-03, P3: no test covers the refusal of a wrong singular (H-43)

- **Place:** `src/godot-game/game/foundation/camp/CampCopyReader.cs`, `CheckPlaceholders` (loop over `row.Plural`); `src/godot-game/tools/asset-pipeline/cases/text-data.cjs`, `campaignRow`; `src/godot-game/tests/verification/CampCopyTests.cs:263-275`.
- **Condition:** somebody removes the loop over the plural forms, or the check in `campaignRow`.
- **Consequence:** no named case fails. The malformed catalogs in `Parse_MalformedCatalog_RejectsAtomically` have a missing placeholder of the whole row and an unknown form `few`, but no singular without `{count}`. The control `plural` of `text-data.cjs` breaks only the expanded catalog.
- **Rule:** hand-off row H-43.
- **Repair:** add a case that sets `plural.one` of `campaign.rally.out` to a text without `{count}` and expects `CAMP_COPY_PLACEHOLDER campaign.rally.out`; add the same control for `campaignRow`.
- **Confirmed** by reading. The mutation itself was not run. The shipped data are right (see section 8).

##### R1-L13-04, P3: with the expanded catalog the map cuts a text that is no player name

- **Place:** `src/godot-game/game/foundation/campaign/surfaces/MapBody.cs:166-185` (`AddNames`).
- **Condition:** the expanded catalog and the map open. `campaign.map.you` becomes "P1 · You — Extended inspection label: P1 · You". It is 338 px wide and gets the limit of 240 px for names.
- **Consequence:** a fixed text ends in an ellipsis. The rendered judge does not see it: `campaign-window.cjs:123` and `survivors-rendered.cjs:88` exempt every `Player_N` label, and the own line has this name too.
- **Rule:** `08-UI-SPEC.md:246-247` ("nothing may clip", "only player names may be cut").
- **Repair:** do not cut the own line, or write the exception into the contract. The shipped English text is 61 px wide and is not cut. The expanded catalog is test data only, so players do not see this today.
- **Confirmed:** measured with the packaged body font at 16 px in a scratch project (see section 8). The game itself was not started.

#### 3. Common and own questions

1. **Can a judge or a test pass without a case?** Yes, in two places: R1-L13-03 and the exemption in R1-L13-04. The tests of the maps, the clock and the texts that I read have fixed cases.
2. **Hidden fact to a guest?** None found. `MapModel.cs:57-94` reads only public rows and filters by the explored spans again.
3. **Changed `dev` tests?** `CampClockTests` and `CampCopyTests` match their rows in the table and are not weaker.
4. **Public table values?** The lane shows the day, phase and stage that the host sends. The factors of the backdrop are constants in `SkyCycle.cs:20-22`; a test compares them with `map.json`.
5. **Does a restored run continue the same?** Yes. The sky and the maps are pure functions of the public world and keep no own state that matters.
6. **Wrong comment, name or document?** The baseline row about the bindings no longer describes the reviewed commit (R1-L13-01). The name of one backdrop test promises more than it checks (section 7).
7. **Does the clock or a map tell something that no survivor has explored?** No. The stage follows from the day only (`core/campaign/CampaignStage.cs:5-11`). Unknown portals give no marker and no line in the report.
8. **Does every text fit with the expanded catalog?** The clock, portal names, legend and note wrap as planned. The own line on the map does not (R1-L13-04).

#### 4. High threats

| Threat | Code | Test |
| --- | --- | --- |
| T-08-134, generated content | `text-data.cjs` (`campaignRow`, `validateCatalog`), `asset-bindings.cjs` | `bindings.test.cjs`: **red now**, R1-L13-01 |
| T-08-136, hidden facts in the map | `MapModel.cs:57-94` | `MapViewTests.cs:85` (defenses), `:520` (unknown portal), `:556` (zombies and squads): pass |
| T-08-SC, packages | The two changed `.csproj` files only embed four configuration files and leave out scenes; no lock file changed | `git diff --stat` of project and lock files: no package added |

#### 5. Edge cases E145 to E150

All proved in the rules. The tests that I read: E145 `RallyPromptTests.cs:57`, E146 `:77`, E147 `CampaignHudTests.cs:106`, E148 `OutcomeCardTests.cs:365`, E149 `:210`, E150 `CampaignHudTests.cs:312`. None of them runs in a window.

#### 6. Hand-off rows

- **H-25:** right by reading: the map takes the focus, the spectator card gets it back, and the loss of the window focus does not touch the map. There is still no test.
- **H-28:** no further view of this lane has the fault by reading. `MapBody.Text` measures again (`UpdateMinimumSize`), and the scratch project showed right sizes for hidden and visible labels. `EngineNoticeTests` covers notices only, not `MapBody` or the clock.
- **H-32:** still open; nobody has seen the sky and the maps in a window. Please add a window higher than 16:9 to 08-42 (R1-L13-02).
- **H-43:** confirmed as a gap, R1-L13-03.
- **H-48:** nothing to add.

#### 7. Questions and suggestions

- `CampaignHudTests.Backdrop_EveryCameraPlace_LeavesNoGap` (`:781`) compares the places with the period, but never the period with the width of the picture. The hills are right today (896 px x 3 = 2688). One line that reads the picture size would keep it so.
- Clouds cover only the authored part of the view. A very wide window has none at the right. No fault.
- Question: can `HudState.Read` give null for one frame after a respawn? Then `HudRunScene.Observe` (`:70-78`) hides the clock for that frame. I found no way to reach it.

#### 8. Checks run

| Check | Result |
| --- | --- |
| Built tests `MapViewTests`, `CampClockTests`, `CampCopyTests`, `CampaignHudTests`, `RallyPromptTests`, `OutcomeCardTests` | 145 of 145 pass |
| `asset-bindings.cjs --check` | **fails**, 4 problems, repeated twice |
| `node --test bindings.test.cjs` | 14 pass, **1 fails** |
| Own Node check of both catalogs | 583 rows each; every form has its placeholders; expanded texts at least twice as long |
| Text widths with the packaged font | Clock 256 px at most of 262, own line 338 px in the expanded catalog |

**One check outside the usual way.** For the text widths and H-28 I started the installed Godot engine once, headless, with a small scratch project of my own in `L13-try/engine`. The brief describes experiments only as C# console projects. The run did not load the game or an engine test of the repository, and it ended by itself. The scratch project copied the way the views build their labels, not the views themselves.

I deleted `L13-try` and `l13-probe.cjs`. `git status` is clean.

**Not looked at:** anything in a window, sound, Linux, engine tests, and the rows of `check.cjs`. The generated files were checked by script, not line by line.

## L14: rally prompt, camp window and notices (round 1)

#### 1. Scope

- Commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- The worktree stood at `b57a98f7` during the last checks. The only commit after `8bea977d` is a `docs(08-40)` commit.
- Files of the lane: 30. Read completely: 30. Not read: none.
- Parts of other files were read to follow the calls (core rally and assault rules, workspace routing, input, drivers).

Paths below start at `src/godot-game/`, unless they start with `.planning/` or `specs/`.

#### 2. Findings

No P0 and no P1.

##### R1-L14-01, P2: "Returning" counts warriors that are already home

- **Place:** `core/campaign/army/RallyOffer.cs:78`. Shown by `game/foundation/campaign/RallyText.cs:120-121` (action line) and `:99` (message after a recall). Described in `game/foundation/campaign/RallyRow.cs:47-48`.
- **Condition:** a squad walks home and its members arrive at different times. This is usual after a fight, or when one member defends itself outside.
- **Consequence:** the prompt reads "Returning · 8 warriors on the way" while seven stand at their post and one is outside. The number does not go down as warriors arrive; it falls only when a member is lost. The player cannot see how long the side stays busy.
- **Rule:** `specs/0.1/initial-spec.md:1127` ("shows how many are still on the way") and `:836` ("the number still on the way"); D-11 in `.planning/phases/08-zombie-campaign-and-outcomes/08-SPEC.md:32`.
- **Authority for the present code:** only the plans (`08-22-PLAN.md`, text below its rule table; `08-24-PLAN.md:154`). A search found no U entry and no hand-off row for this difference from the specification.
- **Repair:** count the members for which `AssaultProgress.Back` is false, and keep the order open as now. Or record a decision and change the text and the specification.
- **Confirmed:** `Phase08_E108_LastMember_FreesTheSlot` (`tests/verification/AssaultReturnTests.cs:369-407`) puts seven members at -11,000 inside the border and one outside, and expects `OnTheWay` 8 at line 394. The test is green, so it fixes the wrong number.
- **About the severity:** by the letter of the brief a broken locked rule is P1. I chose P2 because the state, the block and the end of the order are right; only the number is wrong. The orchestrator can raise it.

##### R1-L14-02, P3: the window case reads the rally after E under the inventory and never compares it

- **Place:** `tests/scenarios/campaign-solo.cjs:542` (`during`), with the comment at `:534`.
- **Condition:** always. `during` is assigned and used nowhere else in the file.
- **Consequence:** the comment says that "the key E does nothing at the rally then", but no line proves it. If E sent the squad there, the case would fail only later and under another name, or not at all if the later steps happen to fit. The same case is the only one that presses E at a rally in the game with the inventory open.
- **What limits it:** `CampaignHudTests.Interact_RallyHook_GetsTheKeyFirst` proves that the workspace does not ask the rally while a panel or the map is open. The second guard, `_shown` in `game/foundation/campaign/surfaces/RallyPanel.cs:58, 105`, has no test.
- **Rule:** E146 as plan 08-29 states it (`08-29-PLAN.md:33`): under a panel there is "no command".
- **Repair:** after line 542, assert that `during.State` is `None`, `during.Order` is null, and the carried money equals `purse`.
- **Confirmed:** by reading and by a search for `during` in the file. The window case was not run.

#### 3. Answers

##### The six questions

1. **Can a judge or test pass without its case?** One reading is never compared (R1-L14-02). The tests of the lane name exact values. `EngineNoticeTests` is not in the game-test catalogue, but `verification.engine` runs it (`08-REVIEW.md:27`, 14 obligations with `engine.notices`).
2. **Does a guest get a hidden fact?** None found in this lane. "Unexplored" and "none left" both give `Next` null and the same text (`Target_UnknownOrNone_ReadsTheSame`). Price and status are in the private `camp` scope only.
3. **Changed tests of `dev`:** the test files of this lane are new, so no older test of `dev` was made weaker here.
4. **Public values from the table:** the prompt takes price, squad size and counts from the rows and the offer. Fixed numbers in the client are times and sizes of the view (1 s, 2 s, 6 s, layout).
5. **Restored run:** the prompt keeps nothing in the save. A new control or a reset clears it (`NewControlOrReset_ForgetsEverything`), and it then follows the world. A returning order goes on the same (`Return_CapturedOnTheWay_ContinuesTheSame`).
6. **Wrong comment, name or page:** the comment at `campaign-solo.cjs:534` claims more than the case proves (R1-L14-02). `RallyRow.OnTheWay` has an honest comment, but its name and the shown text say something else (R1-L14-01).

##### The own questions

- **Does a press of E always mean the offer that the player saw?** Yes while the prompt is visible: the request carries the shown rally, price, target or order (`RallyPrompt.Press`), a changed form waits 1 s, and only one request is on its way. There is one gap behind the map or a panel; see question 1 in section 7.
- **Does the prompt show the reason of the host?** Yes. The reason comes from the status of the host. `RallyText.Blocks` holds it back while the public row and the private offer disagree, and then the prompt also takes no key. It never makes up a reason.

#### 4. High threats

| Threat | Code | Test that would fail |
| --- | --- | --- |
| T-08-141, terms of a press | `RallyPrompt.Press` sends the shown terms; core `RallyActions` refuses another price, target or order for free | `Press_ShownTerms_AreSentUnchanged`; `Phase08_E104_ChangedFacts_AreCheckedAgain`; `Recall_WrongRallyOrOrder_ChangesNothing` |
| T-08-142, double press, held key, changed offer | `FoundationWorldInput` (fresh press only); one request in flight and the 1 s wait in `RallyPrompt` | `Press_InFlight_SendsNothing`; `OfferChange_SendToRecall_WaitsOneSecond` (999 and 1000 ms) |
| T-08-SC, packages | The plan adds no package | Not a matter of a test |

#### 5. Edge cases

- E108: the end of the order is proved, but the test fixes the wrong count (R1-L14-01).
- E146: "no rally, no scope, no survivor, spectator" is proved. "Under a panel or the map" is proved in the routing only. "Under the defeat screen" (`World.Defeated: false`, `RallyPanel.cs:51`) has no test of its own that I found.
- E109 to E114 and E145: all proved.

#### 6. Hand-off rows

- **H-14 (Look):** no fault. A recall with everybody inside goes from `Out` to `None`, as the contract says, and `Recall_InsideTheBorder_GoesStraightToSend` proves it. No money comes back, which is the rule.
- **H-28 (Look):** no further view with the fault was proved. `StyleDecor.Notice`, `RallyPanel`, `MapBody` and `OutcomeRows` ask for a new measurement. `CampPeopleTab.cs:257, 388, 421` measure wrapped labels after a text change; this is older code and I did not test it in the engine.
- **H-44 (Known):** nothing to add.

#### 7. Questions and suggestions

1. **Question: should the 1 s wait start when the prompt comes back?** `RallyPrompt.Observe` runs the wait behind the map and behind panels, on purpose (comment at `RallyPanel.cs:43-46`). Experiment: the player sees "Send squad", opens the map, another player sends, and the map closes 1.5 s later. The first frame after that already takes E as "Recall squad". UA-11 says that nobody recalls a paid squad by accident. The time away from a rally has the same rule and a test for it.
2. **Suggestion:** if a recall is accepted and the first world after it already has the next order of the side, the message takes its number from the new squad ("Squad recalled. 8 warriors are returning."). Shown by experiment; very rare in play. `RallyText.Done` could use the order ID.
3. **Suggestion:** `RallyPanel.DrawNotice` (`RallyPanel.cs:251-256`) drops a rally refusal when an older camp or inventory notice still fills the slot. By reading only.
4. **Suggestion:** when a newer camp answer replaces the open rally request in the same frame, the player gets no message (`RallyPrompt.cs:76-79`). By reading only.
5. **Suggestion:** "Squad recalled. 0 warriors are returning." is correct after a recall inside the camp, but reads oddly.

#### 8. Checks

**Run:**

- Built test DLL with `RallyPromptTests`, `HeldPressTests`, `CampInteractionTests`, `CampSitePanelTests` and `AssaultReturnTests`: 118 tests, 118 passed, 0 skipped, 7.5 s.
- Own console project `.local/temp/review-round-1/L14-try/`: 20,000 random runs of one prompt with late worlds, late answers, a second player and steps away. 106,459 presses, 9,833 of them refused by the simulated host. No press without a shown key, no second request in flight, no press within 1 s of a visible change, no wrong kind, no prompt that stays stuck. The host is my own small model, not the core. `bin` and `obj` are deleted.
- `git status --short` at the end: empty.

**Not run or not looked at:**

- `EngineNoticeTests` and all window and headless cases (not allowed in this review). The pass of `verification.engine` is quoted from `08-REVIEW.md:27`; I did not repeat it.
- The driver self-tests.
- The look of the prompt, the banner and the notices in the running game.

## L15 — victory card, defeat screen and menus

#### 1. Lane

- Reviewed commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`. The worktree stood at `b57a98f7`, which changes only files in `.planning/`.
- 29 of 29 files of the lane were read completely. None was left out.
- Also read, as callers: `CampaignWorkspace`, `RootCampaign`, `RootScene`, `FoundationRoot`, `FoundationWorldInput`, `FoundationInput`, `SurfaceContext`, `VictoryDismissal`, `InventoryPaneMenu`, `InventoryPaneStorage`, `InventoryPaneScroll`, `InventoryScreenFrames`, `FoundationInventoryInteraction`, and the parts of `campaign-solo.cjs`, `campaign-window.cjs` and `camp-solo.cjs` that check the card.

Paths below start at `src/godot-game/`.

#### 2. Findings

##### R1-L15-01 — P1 — The only check of a real drag onto the card cannot fail

- **Place:** `tests/scenarios/campaign-solo.cjs:639-641` (`cardTakesMouse`, step `drag`), judged by `clickedOnly` in `tests/scenarios/campaign-window.cjs:1116`.
- **Condition:** The step drags the worn small backpack (IT-23) from its slot onto the card, in the normal inventory (key I, no third panel). The player owns three storages there: shirt 2 × 1, trousers 2 × 2 and this backpack 4 × 4. The backpack needs 2 × 3 cells. No storage can take it:
  - shirt and trousers: `DoesNotFit` (`FoundationInventoryInteraction.cs:123`);
  - the backpack itself: `Cycle`, because its own Id is in `Ancestors` (`FoundationInventoryInteraction.cs:124`, set in `InventoryPaneStorage.cs:223`).
  
  No equipment slot and no quick slot lies under the card either: the equipment panel ends at x 396 and the card starts at x 424. So every point under the card gives "no action", with or without the card.
- **Consequence:** If `OutcomeCard.Covers` is removed from `FoundationInventoryWorkspace.Input` (line 244), the step still passes: no request, no changed item. A player could then drop an item into a cell that the card hides, and no check would see it. No other check covers this line:
  - `OutcomeCardTests.Pointer_DragOverTheCard_KeepsTheItem` (line 232) tests the pure `Decide` and then gives the model a hand-made `Outside`. It never runs the workspace.
  - The workspace is not compiled into the test project (`KingdomZombies.Verification.Tests.csproj:19`).
  - 08-30-SUMMARY says that a drag of an item over the card was not tried.
- **Rule:** High threat T-08-147 (08-30-PLAN: "one check in each raw reader; … rendered check 9"), rendered check 9 of 08-UI-SPEC (line 675), and the rule that a check must be able to fail. `08-SCENARIOS.md:397` names the backpack, but that choice makes the check empty.
- **Status:** confirmed. Steps: read `CheckGrid`, the storage sizes in `game/content/config/items.json` (IT-11, IT-12, IT-23) and the start outfit in `run.json:15`. A small calculation over every cell and both rotations gave only `DoesNotFit` or `Cycle`. The game was not started. The code of the game itself is correct here; only its proof is empty.
- **Repair:** Drag an item that fits, for example the club (1 × 3) from `CarriedStorage`, onto a free cell of a storage that lies under the card. Take the point from the drawn `ItemCells` of that storage cut by the card, not from `emptyPoint`. Then repeat the same drag after Continue and require that the item does move. This second step proves that the place was a legal target.

##### R1-L15-02 — P3 — Slots can be marked as targets while the pointer is over the card

- **Place:** `game/foundation/inventory/FoundationInventoryWorkspace.cs:365`; second place `game/foundation/inventory/InventoryPaneMenu.cs:182`.
- **Condition:** The rule "nothing is marked over the card" is applied only in `Input` (lines 243-262), when the mouse moves.
  1. The player holds a dragged item still over the card and the inventory is drawn again. `Draw` calls `PaintSlots(item: _model.Drag?.Item)` without asking the card. A redraw is allowed during a drag (line 156 passes `dragging`, and `Waits` is false then). Any changed own view starts one, for example worn or used-up items, or a new nearby row.
  2. The player confirms a split amount with Enter while the pointer rests over the card. `ConfirmSplit` calls `PaintPreview` with the raw mouse position. It marks the covered cell and all slots.
- **Consequence:** Green or red slots, and in case 2 also the outline under the card, although a release there does nothing. They stay until the mouse moves. **No item moves or is lost:** the release goes through `Input` and counts as outside.
- **Rule:** 08-UI-SPEC line 507: "While the pointer is over the card, no cell or slot is marked as a target." The comment in `campaign/OutcomePointer.cs:22` ("nothing is marked") says the same.
- **Status:** confirmed by reading; not seen in a window.
- **Repair:** Give the workspace one method for "the pointer as the inventory may use it" (raw point, or `OutcomeCard.Nowhere` over the card) and use it in `Input`, in `Draw` and in `ConfirmSplit`.

##### R1-L15-03 — P3 — The card and the defeat screen are not in the middle of a window that is not 16:9

- **Place:** `game/foundation/campaign/OutcomeLayout.cs:84`, `:113`, with the fixed numbers at `:124` (`ScreenHeight = 720`) and `:129` (`Middle = 640`).
- **Condition:** `game/project.godot:24` uses the stretch aspect `expand`. A 1920 × 1200 window has a view of 1280 × 800, a 21:9 window has about 1706 × 720.
- **Consequence:** The defeat surface stands 40 px too high at 16:10 and about 213 px too far left at 21:9, on a cover that fills the whole view. The card is moved left in the same way at 21:9. All stays readable and usable.
- **Rule:** 08-UI-SPEC lines 517 and 538 ("a centred `Surface`", "the card stays centred") and the comment at `OutcomeLayout.cs:64` ("It is centred on the screen").
- **Against it:** The same document gives "centred on x 640" (line 512), and the specification asks for a readable layout only at 1280 × 720 and 1920 × 1080. 08-30-SUMMARY line 151 knows the behaviour and says "as the other screens do". That reason is only partly right: the start menu, the in-run menu and the inventory (`InventoryScreenFrames(width, height)`) do follow the window. The map strip and the rally panel do not.
- **Status:** confirmed by calculation; not seen in a window.
- **Repair:** Pass the view size to `Card` and `Defeat`, or record a decision that the campaign surfaces keep the 1280 × 720 frame, and correct the comment.

##### R1-L15-04 — P3 — Wrong comment about the layer of the drag outline

- **Place:** `game/foundation/inventory/InventoryLayers.cs:23-26`, repeated in `tests/verification/OutcomeCardTests.cs:67-70`.
- **Condition:** The comment says "Inside a bag window it counts from the layer of that window". The outline is never inside a bag window: its only creator adds it to the workspace layer (`InventoryPanePointer.cs:53-54`).
- **Consequence:** The next person who changes a layer keeps a limit that does not exist (bag window + outline must stay under the card) and looks for a second creator. Nothing is wrong on the screen.
- **Rule:** Comments must be true (question 6 of the brief).
- **Status:** confirmed by reading.
- **Repair:** Write "It is always a child of the workspace" and drop the bag window from the comment and the bound of the test.

#### 3. Answers

**For every lane**

1. *Can a judge or test pass without its case?* Yes, one: R1-L15-01. The steps `click` and `press` of the same function can fail, because the player holds a bow and a press would start a draw. The engine-free tests of the lane have real expectations.
2. *Does a guest get a hidden fact?* No. The card shows only the day and fixed texts (`OutcomeState.cs:128-140`), and the defeat only its day and its two causes, which every player may know.
3. *Changed older tests:* `SurvivorsInventoryInteractionTests.Read` became `internal`; `RunMenuModelTests` only got new tests. No expectation is weaker.
4. *Table values:* The lane uses none from the balance tables. The 500 ms guard is a constant with one place (`OutcomeState.Guard`), as the UI contract gives it.
5. *Restored run:* The card and the defeat are read from the outcome in the run root (`OutcomeState.Of`). A restored run shows the same; `CampDefeatTests` and `OutcomePrecedenceTests` compare saved runs.
6. *Wrong comment, name or document:* R1-L15-04, the comment in R1-L15-03, and the test name in section 7.

**For this lane**

- *Does a click or drag on the card ever reach the world or a bag?* No, by reading. World: `FoundationRoot.cs:92` turns a press on the card into no press, and the card is the last child with `MouseFilter.Stop` (`SurfaceContext.KeepInFront`). Bag: `FoundationInventoryWorkspace.cs:243-268` turns the release into one outside every cell. A moved bag window keeps its place. The bag half has no check that can fail (R1-L15-01).
- *Can a player lose items when the card or the defeat screen comes during a drag?* No. A drag is only a local preview; the item stays on the host until a request is sent. The card changes nothing in the drag. On a defeat `CampaignWorkspace.PanelsConnected` becomes false, `Observe` calls `Release` (`FoundationInventoryWorkspace.cs:132-135`), and that sends no request.

#### 4. High threats

| Threat | Code that prevents it | Test that fails without it |
| --- | --- | --- |
| T-08-96, a guest closes the card | `core/campaign/outcome/VictoryDismissal.cs:19` (`bindingId is "local"`) | `CampVictoryTests.Phase08_E128_Continue_BelongsToTheHost` |
| T-08-97, a lost run is changed | `Campaign.Ended` before each entry: `SessionCommands.cs:252`, `SessionAuthority.cs:182` and `:301`, `SessionPostures.cs:139`, `SessionRevisions.cs:36`, `FoundationSession.cs:116` | `CampDefeatTests.Phase08_E121_AfterDefeat_NothingChanges`, 32 entries. Each is first tried in a living run and must answer something else |
| T-08-146, a guest gets Continue | `campaign/OutcomeState.cs` (buttons follow `frame.Hosting`) and T-08-96 on the host | `OutcomeCardTests.Phase08_E148_…`, `Phase08_E128_…`, and `CampaignWireTests` line 429 (the guest's own call changes nothing) |
| T-08-147, click or drag through the card | `FoundationRoot.cs:92`, `FoundationWorldInput.cs:224`, `FoundationInventoryWorkspace.cs:244`, last child with `Stop` | **Click and press:** only the window case `campaign.solo.victory`, steps `click` and `press`; they can fail. **Drag: no test** (R1-L15-01). The engine-free tests prove the rule `OutcomePointer`, not its three callers: the helper `OutcomeCardTests.Press` (line 721) is a copy of `FoundationRoot.cs:92` |
| T-08-SC, new package | No package or lock file changed; two project files changed 3 lines without a package | Not needed |

#### 5. Edge cases

E124–E135 and E148–E151 each have their test `Phase08_E###_…`, and each test can fail. E149 proves the edge as a rule only, not in the three callers (see T-08-147). Otherwise all proved.

#### 6. Hand-off rows

- **H-25** (map stays open when the window loses the focus; the spectator card gets the focus back): read. The way back works while the same button still exists. One gap: question 2 below.
- **H-27** (the defeat screen lets the mouse motion and releases through): safe. Every panel is closed, and the world takes no input while the run is lost.
- **H-44** (types near the size limit): known, nothing added.

#### 7. Questions and suggestions

1. **New run, double click, LAN host (assumed).** After New run the old session may need up to 1.5 s to close. The start menu shows in that time, and its button Join LAN overlaps the place of New run. A second click could open the LAN page, and `OutcomeChoice` would drop the new run without a word. To prove: a window test with two clicks 200 ms apart and a slow guest. A short text such as "Starting a new run…" and closed buttons would solve it.
2. **Spectator, map open.** If the row that had the focus is built again while the map is open, `SpectatorCardCover` has nothing to give the focus back to, and the keyboard has no focus until the next Tab or click. The first button of the card would be a good fallback.
3. The test name `OutcomeCardTests.Card_OpenItemMenu_LiesOverIt` can be read in two ways. It proves that the card lies over the menu.
4. A small engine-free helper "pointer for the inventory" (see R1-L15-02) could be tested without a window, so T-08-147 would not depend on a window case alone.

#### 8. Checks run

| Check | Result |
| --- | --- |
| Built tests, classes `OutcomeCardTests`, `RunMenuModelTests`, `SurvivorsInventoryInteractionTests`, `CampVictoryTests`, `CampDefeatTests`, `OutcomePrecedenceTests` | 128 passed, 0 failed, 0 skipped |
| `node --test campaign-window.test.cjs` | 96 passed, 0 failed |
| Calculation of all cells for a dragged backpack in the three storages, both rotations | only `DoesNotFit` or `Cycle` |
| Difference of project and lock files from the base | no package added |

Not looked at: anything drawn. No window case was started and no picture was seen, so the colours, the look of the layers and the behaviour of the engine with real mouse events are read from code only. No code was broken on purpose to see a test fail. The full suite was not run. No file of the repository was changed.

## Lane L16: Portals and effects in the picture (round 1)

#### 1. Lane, commit, files

Reviewed commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`. All paths below start at `src/godot-game/` if nothing else is said.

All 18 files of the lane were read completely:

- `game/foundation/camp/cues/`: `CampArtCatalog.cs`, `FoundationCampWorld.cs`
- `game/foundation/campaign/`: `EffectKind.cs`, `EffectLedger.cs`, `EffectPicture.cs`, `EffectReport.cs`, `EffectSource.cs`, `PortalFlash.cs`, `PortalLook.cs`, `PortalReport.cs`, `PortalRow.cs`, `PortalStage.cs`
- `game/foundation/campaign/surfaces/`: `PortalClip.cs`, `PortalNodes.cs`, `PortalView.cs`, `SplashView.cs`
- `tests/verification/`: `EffectLedgerTests.cs`, `PortalStageTests.cs`

Files outside the lane that were also read completely: `RootCampaign.cs`, `CampaignViewFrame.cs`, `CampaignWorld.cs`, `CampaignArt.cs`, `CampaignPack.cs`, `SurfaceContext.cs`, `CampWorldGroups.cs`, `FoundationAppearance.cs`, `AppearanceTimeline.cs`, `FoundationEquipmentProjection.cs`, `EquipmentProjectionZombies.cs`, `CampaignProjections.cs`, `HostileProjections.cs`, `PortalDamage.cs`, `RunDeathAndLoot.cs`, `FallenRows.cs`, `PortalBarrierTests.cs`. Read in part: `FoundationRoot.cs`, `RootScene.cs`, `CampaignWorkspace.cs`, `RunCombat.cs`, `RunProjectiles.cs` and the campaign drivers.

#### 2. Findings

No P0, P1 or P2.

##### R1-L16-01 (P3): no automated check covers that the camp layer stays empty during the destruction of a portal

- **Where:** `game/foundation/camp/cues/FoundationCampWorld.cs:287-293`. The missing check belongs to `tests/scenarios/campaign-window.cjs:499-512` (`stageLook`) and `:517-541` (`quietDestruction`).
- **Trigger:** somebody removes or breaks the early `return` for `Stage: "Destroying"`. An example is a merge with `dev`, which already changed this file once (`be5930c6`).
- **Consequence:** `CampArtCatalog.Portal` gives the ruin as soon as `DestroyedAt` is a number (lines 223-237). So the finished ruin would stand under the whole 7.571 s clip. No test and no judge would notice.
- **Why nothing notices it:**
  - The test project leaves `FoundationCampWorld.cs` out (`Compile Remove` in `KingdomZombies.Verification.Tests.csproj`).
  - `PortalStageTests` tests the pure rule and `CampArtCatalog.Portal`, not the layer.
  - The record has the needed value (`campArt`), but only `camp-solo.cjs` reads it, and for a portal only `right.portal.1:active` (line 2077).
  - `stageLook` and `quietDestruction` read `campaign.Portal`. `PortalView` writes that row from its own look (`PortalView.cs:74`), so it says nothing about the camp layer.
- **Rule:** plan 08-26 gives the camp layer the back, the front and the ruin, and "nothing while the destruction plays" (08-26-SUMMARY, table of who draws what). The summary proved "never both and never neither" only with a temporary try (line 97).
- **State:** the missing coverage is confirmed by searching all C# and Node tests for `campArt`, `CampArt`, `FoundationCampWorld` and `Destroying`. The code itself is right today. I did not run the game with the lines removed, because the brief forbids it.
- **Repair:** in `stageLook`, also compare `draw.input.campArt`: `<id>:active` for a living portal, no entry that starts with `<id>:` while `Destroying`, `<id>:common.s0.16752` for `Ruin`. Add one bad sample for each to `campaign-window.test.cjs`.

##### R1-L16-02 (P3): a stain is painted over a carcass pile, although the plan says loot stays in front of it

- **Where:** `game/foundation/campaign/surfaces/SplashView.cs:188` and `:215` (layer 0), together with `game/foundation/camp/cues/FoundationCampWorld.cs:338-357` and `:430-438` (a pile gets no `ZIndex`, so 0 too).
- **Trigger:** a bloater dies within 3 u of a rabbit or deer carcass on the ground.
- **Consequence:** both have layer 0, and `CampaignEffects` is a later child than `CampWorld`. So the half transparent green drops lie over the lowest 6 px of the pile for up to 20 s. Nothing in the rules changes.
- **Rule:** plan 08-25, line 182: "people, zombies, plants, portals and loot stay in front of it (layers 1 and above)". Human and zombie corpses are right (layer 5 and above); only carcass piles are not. The foot of a wall, a tower and the main building is covered in the same way, but that fits spec line 232 ("stains on walls and ground").
- **State:** confirmed by reading the layers and the order of the nodes. Not seen in a window.
- **Repair:** give the group of a carcass pile a layer of 1, or change the sentence of the plan if the look in 08-42 is fine.

#### 3. Answers

**The six questions**

1. *Can a test pass without having seen a case?* No for the two test classes of the lane: they use fixed values, and the values are compared with the packed files. For the drivers, `effectCounts` demands at least one spit, splash, burst and stain and a stain seen to its end (`campaign-headless.cjs:371-373`). The gap is R1-L16-01.
2. *Does a guest get a hidden fact?* No. A portal row exists only for explored ground and has only `Id`, `X`, `Health`, `Maximum` and `DestroyedAt` (`CampaignProjections.Portals`). The views read nothing else.
3. *Is each changed test of `dev` in the table, and none weaker?* The lane has no changed `dev` test; `EffectLedgerTests` and `PortalStageTests` are new.
4. *Is each public value of a table read from the table?* Yes for the two that a table holds: lifetime and radius of the stain come from `zombies.json` (`SplashView.cs:153-180`). Durations of splash, burst and clip are constants that tests compare with the pack. See question Q1 for the damage steps.
5. *Does a restored run go on the same?* Yes for the picture: the stage and the clip follow from `DestroyedAt` and the time (`PortalStage.Of`), and splash, burst and stain from the time of the impact or death. Only a flash is not repeated, on purpose.
6. *Is a comment, name or document wrong?* The sentence of plan 08-25 in R1-L16-02, and one sentence of the README that is a little too strong (section 7, S1).

**Own questions**

- *Is each picture a function of the public world and the time?* Yes, with one exception. Stage, loop, debris, clip, ruin, spit, splash, burst and stain are. The flash of a hit (150 ms) needs the health that this computer saw before (`PortalFlash.cs`), so a guest who joins during a flash does not see it. Plan 08-26 allows this and the class says it.
- *Is a defense or a retaliation visible before its first zombie?* No. `PortalStage.Clips` has only `portal_idle` and `portal_permanent_destroy`, and the test `AllLooks_UseOnlyTheTwoClips` holds this. A search of `game/foundation` found no use of `portal.warning`, `portal.spawn` or `warning.portal-loss`.
- *Can flash and flicker together pass three changes a second?* No. A port of both rules to Node gave at most 3 in 60,000 random runs with steps of 1 to 400 ms.

#### 4. High threats

| Threat | Code | Test |
| --- | --- | --- |
| T-08-66 Attack on a portal | `core/combat/RunCombat.cs`, `StrikeTargets` and `PickPortal`; `core/campaign/portals/PortalDamage.cs:19-35` (`Boxes`). The host takes reach, direction and damage from its own state | `Melee_AtTheFace_DamagesThePortal`, `Melee_BlockerBetween_StopsTheStrike` |
| T-08-68 Bad hit row in a step | `core/campaign/portals/PortalDamage.cs:53-61`: an unknown portal, a dead portal and damage of 0 or less are skipped | `Phase08_E015_JointHitsDestroyOnce` sends the unknown `right.portal.4` and damage 0 and -5 |
| T-08-SC Package installs (all three plans) | Of project, lock and package files only two `.csproj` files changed: more embedded tables in `KingdomZombies.Core.csproj`, more left-out files in the test project. No package reference changed | `git diff --stat` of base and commit |

Plans 08-25 and 08-26 have no other high threat.

#### 5. Edge cases

E009 to E015: all proved. Each test uses real positions, health or times and would fail if its rule broke. This was judged by reading; I did not break the rules one by one.

#### 6. Hand-off rows

- **H-32** (nobody has seen it in a window): still true for this lane. It stays for 08-42, together with R1-L16-02 and Q2.
- **H-33** (do the views read their values?): looked at, no fault. `SplashView` reads the stain from `zombies.json`, a wrong value is refused by the loader (`Stain_BadTable_IsRefusedByTheLoader`), and the other effect numbers are compared with the pack (`Pack_Values_EqualTheLedger`).

#### 7. Questions and suggestions

- **Q1.** The steps 75 % and 40 % are constants in `PortalStage`. `presentation.json` has the same numbers in `effects.materialDamageThresholds` (`[0.75, 0.4, 0]`), but the game does not read them there. The values agree today. A test could compare the two, as for the other packed values.
- **Q2 for 08-42.** Debris pieces are 14 to 36 px high and their upper corner is at y -6 or -9 (`PortalView.cs:214`). So most of a piece lies below the ground line, and the first six stand only at the left side. The inspection hub has the same layout.
- **S1.** `game/docs/README.md`, "Zombie campaign on the screen", says that a view "keeps no history that a guest who joins late would miss". The flash of a portal is a small exception; one half sentence would make it exact.
- **S2.** `CampArtCatalog.cs:235-237`: if the packed part of the ruin is missing, the result has neither nodes nor a ruin. Then `FoundationCampWorld` reports `:active` for a destroyed portal and draws nothing. This needs a broken pack; an error with the name of the part would be easier to find.
- **S3.** The limit of 24 effects together cannot be reached, because three kinds with at most four each give 12. Already named in the 08-25 summary.

#### 8. Checks

- Built test classes `EffectLedgerTests`, `PortalStageTests`, `PortalBarrierTests`, `CampWorldCueTests`: 115 passed, 0 failed, 0 skipped.
- `OutcomeCardTests.AfterDefeat_ConnectionDrops_KeepsTheDefeat`: 1 passed (outside the lane, looked at because the views lose their world there).
- `node --test tests/scenarios/campaign-window.test.cjs`: 96 passed, 0 failed.
- Node scripts that only read: packed clips, places and debris in `effects-portals.json` and `portal-assemblies.json`; layers in `map.json`; the random test of flash and flicker (a port, not the C# code).
- `git diff` of base and commit for project, lock and package files.

**Not done:** no build, no `check.cjs`, no start of the game, no picture looked at. So nothing here says how the effects look. No own C# project was made. No tracked file was changed.

## Review round 1, lane L17: figures of a crowd and sounds

#### 1. Lane

- Commit reviewed: `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- Files of the lane: 30. Read completely: 30. Not read completely: none.

Paths below are relative to `src/godot-game/` if they do not start with another folder.

#### 2. Findings

##### R1-L17-01 (P2, confirmed): the footsteps of zombies between 28 u and 38 u are lost

- **Place:** `game/foundation/campaign/CrowdBudget.cs:18` and `:21`; used in `game/foundation/world/FoundationAppearanceCrowd.cs:139-144`. The beats are read only from figures (`:88-91`).
- **When:** a zombie walks more than 28 u from the camera (30 u if it already had a figure). It also concerns the landing of a survivor (`land.*`).
- **What happens:** without a figure there is no `RigMotion`, so there is no step beat and no sound. But the sound rules still play a zombie step up to 38 u. At `dev` each character had a figure at any distance, so these steps were heard. Now a horde comes in silence, and its steps start suddenly at 28 u, about four times louder than the limit of hearing (0.049 against 0.012). The moans still sound (up to 34 u).
- **Cause:** plan 08-13, line 222, says that the range of 28 u loses no step, because steps from 28 u on are quieter than the limit. This is true for `step.*` (reach 0.7). It is false for `zombie.step` and `land.*` (reach 1, `game/foundation/sound/characters/SoundRank.cs`). The summary of 08-13 does not name the loss.
- **Rule:** specification 17.5, "Sound": every character action has a sound, positioned where it happens. `SoundSpace.cs:7` says that a sound goes silent one and a half screens away (48 u).
- **Proof:** own console project on the built test DLL, with `SoundStage` and `CharacterSounds`. 20 `StepWalk` beats at each distance:

| Distance | `zombie.step` heard | Loudest | Survivor `step.*` heard | Survivor `land.*` heard |
| --- | --- | --- | --- | --- |
| 26 u | 20 of 20 | 0.0599 | 20 of 20 | 20 of 20 |
| 28 u | 20 of 20 | 0.0493 | 0 | 20 of 20 |
| 30 u | 20 of 20 | 0.0399 | 0 | 20 of 20 |
| 34 u | 20 of 20 | 0.0247 | 0 | 20 of 20 |
| 38 u | 20 of 20 | 0.0127 | 0 | 20 of 20 |
| 40 u | 0 | - | 0 | 0 |

  The sound half is measured. That no beat exists without a figure comes from reading the code; the game was not started.
- **Test that misses it:** no test joins the range of the figures with the range of the sounds. `CrowdBudgetTests` only fixes the number 28,000.
- **Repair:** either give beats to moving zombies up to about 38 u without a figure (a `RigMotion` needs no node), or decide that steps end at 28 u, make them fade out before it, and write that down. In both cases add a test that joins the two ranges, and correct the reason in the plan or summary.

##### R1-L17-02 (P2, confirmed): the silence test does not check the characters

- **Place:** `tests/verification/CampaignSoundTests.cs:241-247`, with the comment at `:202-207`; `tests/verification/CampaignEars.cs:74-81`.
- **When:** each run of `Defenders_RetaliationAndDestruction_AreSilent`.
- **What happens:**
  - At place 40,000 the nearest zombie is 48.35 u away, so no zombie sound exists. `ears.Characters` holds two breaths of the own survivor and nothing else. The list without the own survivor is empty, and `ShouldAllBe` on an empty list always passes.
  - At place 70,000 a zombie is heard (one `zombie.moan`; the nearest is 18.35 u away), but the check runs only for place 40,000.
  - `CampaignEars` passes no `Beats`, so `zombie.step`, which the test allows, can never occur.
- **Fault that a test would miss:** a new character sound at the start of defenders or of a retaliation (T-08-158), for example a shout of a new zombie near the player. The comment says "Only the zombies themselves are heard" and "nothing else", and neither is checked.
- **What does work:** `Played` and `Cues` are real checks. `Nightfall_InTheSameLoop_IsHeard` is their control, and `ForbiddenRoutes_AreNeverBound` forbids telling names of cues. So the test is weak in this part only.
- **Rule:** the brief and the review rules: a check must have seen a case.
- **Proof:** the same steps as in the test, run by reflection on the built DLL. Result: `place 40000: characters [breath.calm.in x1; breath.calm.out x1]`, `place 70000: characters [zombie.moan x1; breath.calm.in x1; breath.calm.out x1]`.
- **Repair:** run the character check for place 70,000 too, and first require that at least one zombie sound was heard there. Correct the comment.

##### R1-L17-03 (P3, confirmed by reading): the comment on the own figure is wrong

- **Place:** `game/foundation/world/FoundationAppearance.cs:63-66`.
- **When:** the own survivor is more than 28 u from the camera, for example while the camera travels after a respawn.
- **What happens:** the comment says "The local character has its figure from the first call on". `FoundationAppearanceCrowd.cs:139-141` filters by distance before it puts the own survivor first, so there is no figure then. The summary of 08-13, line 70, says the same as the code. The player sees no fault, because the place is outside the view. A maintainer can rely on a figure that is not there.
- **Rule:** question 6 of the brief.
- **Repair:** add "when it is near the camera".

#### 3. Answers

##### The six questions

1. **Can a judge or test pass without a case?** Yes, in one part: R1-L17-02. The other tests of the lane first need a sound, a figure or a step. `Steps_InTurns_AreAllHeard` asks for more than 5 steps first.
2. **Does a guest get a hidden fact?** No, not through this lane. Figures and sounds read only the public world. `SoundTerrain` reads `Health` and `DestroyedAt` of public portal rows, and only explored portals are public.
3. **Are all changed `dev` tests in the table, and none weaker?** Yes. Only two tests lost lines. `RigMotionTests.Bodies_MapActorsToRigs` is in 08-REVIEW.md:1125 and is now more exact. The spit test of `CharacterSoundTests` is at :1126; `Spit_IsNoArrow` and `Spit_ThatEnds_SplashesOnce` (`BowSoundTests.cs:130`, `:163`) and `CharacterSoundTests.cs:539-540` replace it. The other files only gained tests, as :1130 says.
4. **Are public values read from the table?** The routes, gains and the range of 40 u of `CampaignSounds` come from `content/audio/events.json`. `SoundTerrain.cs:106-108` holds half widths of wall, tower and portal as constants. The portal value of 1 u is equal to `projectileRect` of every portal in `map-sites.json`. The wall and tower values were not compared. See the suggestions.
5. **Does a restored run go on like the saved one?** Yes for this lane. A figure from later than the restored state has a negative wait and moves at once (`CrowdBudget.cs:102`). `CampaignSounds` is silent for the first world of a session, so an old destruction does not sound again.
6. **Is a comment, name or page wrong?** Yes: R1-L17-03, the comment in R1-L17-02, and the reason in plan 08-13 in R1-L17-01.

##### Own questions of the lane

- **(a) Does a near figure always get its rig, and does a reused rig keep nothing?** Yes, by reading. At least one missing figure is built in each frame, nearest first (`CrowdBudget.cs:50-62`). `RigActor.Enter` (`game/foundation/rig/RigActor.cs:55-75`) resets clothes, crown, tool, arrows, face, head side and blends. Rigs of bodies never go to the pool (`CrowdBudget.cs:68-71`). `builtAppearance` checks the first half in the window. No automated test checks the second half; see the suggestions.
- **(b) Does a wave, a defense or a retaliation make a sound of its own?** No. The only campaign cues are the portal destruction, victory and defeat (`CampaignSounds.Cues`), and `EventCue` maps none of these events. The test of it has the weak part of R1-L17-02.

#### 4. High threats

| Threat | Code that prevents it | Test that fails without it |
| --- | --- | --- |
| T-08-61, rigs for a very large world | `CrowdBudget.Near`, `Keeps`, `Builds`, `Turns`, used in `FoundationAppearanceCrowd.cs:57-73` and `:134-145` | `CrowdBudgetTests` for the pure rules. No automated test fails if `FoundationAppearanceCrowd` stops using `Near` or `Keeps`. The cost was measured once with a probe |
| T-08-157, a guest writes hidden facts | `CampaignAuditFile.Write(audit, ownsRun)` | `CampaignSoundTests.Audit_Guest_NeverCreatesTheFile` |
| T-08-158, a sound tells of defenders or retaliation | `CampaignSounds.Cues`, `FoundationCampAudio.EventCue` | `Defenders_RetaliationAndDestruction_AreSilent` for camp and campaign sounds, `ForbiddenRoutes_AreNeverBound`; weak for character sounds (R1-L17-02) |
| T-08-SC, installed packages | No package and no lock file changed | Not a test. The diff of the project files shows only embedded documents and compile lists |

#### 5. Edge cases

None of its own. Nothing to report.

#### 6. Hand-off rows

- **H-29** (Known): the code is as described. `Turns` counts on frames up to 130 ms (`CrowdBudget.cs:99`, `:115`).
- **H-30** (08-42): still open. Not measured here.
- **H-31** (08-42): still open. The headless driver checks that all 8 bodies are loaded at the start (`campaign-headless.cjs:844-847`), but not the time.
- **H-40** (Look): right. `builtAppearance` (`survivors-rendered.cjs:134-142`) asks for each row nearer than 27 u, and figures reach 28 u. A row without a place counts as near.
- **H-48** (Known): nothing of this lane depends on the platform.

#### 7. Questions and suggestions

1. The reset of a reused rig (T-08-64) was proved by a probe that is not in the repository, and plan 08-42 looks at pictures. A small headless check that compares the visible layers of a reused and a new rig would keep the proof.
2. `campaign-window.cjs:607` records `Crowd`. A window judge could require that `Built` is smaller than the number of characters of a large world. Then T-08-61 would have a test of the wiring.
3. `AppearanceCast.cs:26-34`: only tests use the overload `Follow(frame, own)`. The game calls the one with four arguments. The older tests could use the path of the game, and the overload could go.
4. `SoundTerrain.cs:106-108`: read the half widths from the documents, or add a test that compares them.

#### 8. Checks

- Built tests of the 8 test classes of the lane (`CrowdBudgetTests`, `AppearanceCastTests`, `AppearanceTimelineTests`, `BowSoundTests`, `CampaignSoundTests`, `CharacterSoundTests`, `RigMotionTests`, `StuckArrowsTests`): 215 passed, 0 failed, 0 skipped.
- `node --test --test-name-pattern="appearance|figure|sound" tests/scenarios/survivors-drivers.test.cjs`: 1 passed, 0 failed. This counts only the file, so it does not show that a case with such a name ran.
- Own console project: the table of R1-L17-01 and the counts of R1-L17-02.
- Diffs of the changed tests and of the two project files against the base.
- **Not looked at:** the running game, a window, real sound output, frame times, Linux, and an exported package. The half widths of walls and towers were not compared with the documents.

## Round 1, lane L18: test fixtures, audit and diagnostics

#### 1. Scope

- Reviewed commit: `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- 17 of 17 files read completely.
- Followed into other lanes, only in part: `RunActionDispatch`, `SessionCommands`, `SessionPersistence`, `SnapshotHistoryValidation`, `RunCampaign`, `PortalDamage`, `HostileProjections`, `CombatState`, `ProtocolFrame`, `FoundationRunRequests`, `FoundationRunRouter`, `FoundationRunAccess`, `FoundationRoot`, `RootScene`, `RootCampaign`, `CampaignSoundTests` (lines 195 to 475), the room class in `SurvivorsPublicationTests`, `campaign-headless.cjs` and `campaign-headless-lan.cjs` (the places that send the portal hit or read the audit).

#### 2. Findings

##### R1-L18-01 (P3): a portal hit of a host without a living survivor gets no answer and stops the game of the test

- **Place:** `src/godot-game/game/foundation/session/FoundationFixtureEntry.cs:80-83` (comment at 50-55), with `game/foundation/automation/FoundationAutomation.cs:167-179` and `game/foundation/FoundationRoot.cs:138-140`.
- **Condition:** a driver sends `fixture-portal-attack` while the survivor of the host is dead and no new one was taken yet. `LocalRunControl` then has generation 0, and `FixtureAction` returns false before it asks the session.
- **Consequence:** the driver gets no `AccessLost`. `Deliver` throws `DRIVER_ACTION`, and `Tick` leaves the request in place. `Tick` is the first call of `_Process`, so by the code each later frame should throw at the same place: no step of the run, no frame record, no audit. A scenario whose host dies just before a hit would end in a time limit that does not name the cause. This is the waiting that U-61 wanted to remove. No player is affected; the code exists only in test builds.
- **Authority:** U-61 (a), "a refused action is acknowledged, with its answer in `runAction.status`"; the answer table in 08-31-SUMMARY, `AccessLost` for "no control"; the comment of the method, "each of its answers counts as delivered".
- **Also wrong in the comment:** it names the portal hit as the only exception, but line 90 also counts `AccessLost` of `fixture-structure-attack` as delivered.
- **State: the missing answer is confirmed.** A small console program loaded the built test assembly and used its room in the mode `camp-last-portal`. With a living host survivor: delivered `True`, feedback `(1, fixture-portal-attack, Accepted, False)`. After a real arrow of the stand-in killed him: control `(, 0, 1)`, delivered `False`, the feedback still that of the arrow. The effect on the frames is read from the code and was not run in the game.
- **Why no test sees it:** `PortalAttack_FromTheDriver_ShowsItsAnswer` uses only a living host. `PortalAttack_EndedRun_IsRefused` asks the session directly and not the coordinator.
- **Repair:** for `fixture-portal-attack` without a control, write `(sequence, action, "AccessLost", false)` into `RunActionFeedback` and return true. Add that case to `PortalAttack_FromTheDriver_ShowsItsAnswer`, and name both exceptions in the comment.

There is no other finding.

#### 3. Questions

**For every lane**

1. **Can a test pass without a case?** I found none in this lane. `ReleaseBuild_HasNoFixtureAndNoAudit` runs the same search with `DEBUG` and must find every name (`CampaignFixtureTests.cs:661-665`). `Audit_Facts_NeverReachAGuest` first proves that the audit has each secret (line 630). The test of the stand-ins requires more than five compared values (line 293).
2. **Does a guest get a hidden fact?** Not through this lane. `ReadCampaignAudit` needs `coordinator.Session`, which a guest does not have (`FoundationFixtureEntry.cs:39-42`). `CampaignObservation` holds the reports of the views, and `FrameBrief` reads only the public world.
3. **Changed tests of `dev`.** `CampFixtureTests` is in the table. The only changed expectation is the public list of portals (now `CampFixtureTests.cs:181-185`). The state of all six portals is still checked in lines 174 to 180, so nothing was lost.
4. **Public values from the table?** Yes. The portals of `camp-last-portal` come from the map, wall and tower health from `TierOf`, stack sizes from the items, and `X` and `Maximum` in the audit from `PortalProfile`. The limit 10,000 and the stock of ten are values of the fixture.
5. **Does a restored run go on in the same way?** For the fixtures yes: `Fixtures_RestoredSnapshot_IsTheSame` compares bytes and audit, and `PortalAttack_SameSequence_HitsOnce` repeats the hit in the restored run.
6. **Wrong comment?** One, in R1-L18-01.

**Own questions**

- **Is every helper for tests absent from a release build?** The fixtures, the audit, the audit file and the driver actions are. I compiled the sources of the core, the abstractions and the game without `DEBUG` and without the two removed files in a scratch project: 0 errors. Neither assembly has one of the searched names (list in section 8). `FrameBrief`, `FrameLogRule`, `CampaignObservation` and the frame record stay in a release build. They work only when the environment names a checked test folder, and they hold public facts.
- **Can a guest reach a fixture action or the audit?** The wire takes only `fixture-portal-attack`, and only with `DEBUG` (`ProtocolFrame.cs:107-109`). The host refuses it because the binding is not "local" (`CampCombatFixture.cs:81`). The other fixture actions are no known wire action. The audit is in no message.
- **Is the audit complete and exact?** It has every member of its contract in 08-31, with the values of the state. Two limits are written down: `PortalHits` holds the arrows of one publication, and zombies that only walk give at most one row per second. `freshAudit` in `campaign-headless.cjs:180` fits the 100 ms of `CampaignAuditFile.Due`: a read always follows the newest record. Members of the state that are not in the contract stand in section 7.

#### 4. High threats

| Threat | Code | Test that fails without it |
| --- | --- | --- |
| T-08-151, fixtures or audit in a release build | `#if DEBUG` around `CampaignAudit`, `CampCombatFixture`, `RunCombatFixture`, `CampaignAuditFile`, and in `RunActionDispatch:50-58`, `ProtocolFrame:107-109`; `Compile Remove` in `KingdomZombies.csproj:15` | `ReleaseBuild_HasNoFixtureAndNoAudit`, `ReleaseBuild_NamesNoFileThatIsLeftOut` |
| T-08-152, a guest sends the portal hit | `CampCombatFixture.cs:81` | `PortalAttack_Refused_ChangesNothing` (row "guest"), `PortalAttack_FromGuest_TravelsAndIsRefused` |
| T-08-153, hidden facts reach a guest | `FoundationSession.ReadCampaignAudit` is read only by `FoundationFixtureEntry.cs:41` for the file | `Audit_Facts_NeverReachAGuest`. It searches every packet to the guest before compression, his views and his world |
| T-08-157, a guest writes the audit | `FoundationDiagnostics.cs:150` (no session, no audit) and `CampaignAuditFile.cs:43` | `Audit_Guest_NeverCreatesTheFile` for the file class; the LAN judge at `campaign-headless-lan.cjs:154` looks into the folder of each peer |
| T-08-158, a sound tells of defenders or a retaliation | Lane L17 owns the sound code; I read only the tests | `Defenders_RetaliationAndDestruction_AreSilent`, with `Nightfall_InTheSameLoop_IsHeard` as control, and `ForbiddenRoutes_AreNeverBound` |
| T-08-SC, packages | The project file of the core adds no package, only four embedded tables | Not checked for other projects |

I did not break the code to see these tests fail. The column follows from reading them.

#### 5. Edge cases

The lane has none of its own.

#### 6. Hand-off rows

- **H-34:** good. `FoundationDiagnostics` names `FoundationAutomation` only inside `#if DEBUG` (lines 141 to 153, 183 to 187, 193 to 249), and the scratch build without `DEBUG` compiles.
- **H-35:** the receipt is safe. Generation 0 is otherwise used only by `AttackUncontrolled`, which refuses a survivor with a lease, and its callers name hostiles. A restore accepts it (`SnapshotHistoryValidation.cs:142`). The acknowledgement has the gap of R1-L18-01.

**Decisions:** U-61 see above. U-69: both actions stand in `_testOnly`. U-71: the observer still records `DamageTint`. U-13: spit uses the one `ProjectileImpact` with a type; I saw no second impact list in the files that I read, and did not search further.

#### 7. Questions and suggestions

- `arrowsOfMembers` in `campaign-headless.cjs:3120` counts `PortalHits` over the audit rows. The audit is read every 100 ms and an impact lives for one publication, so the number is too low. Nothing judges it. A name such as "seen arrows" would say so in the evidence.
- The audit does not have `LastNightDay`, `LastDawnDay`, and `Direction` and `StopX` of a zombie. No campaign driver reads the two days. Is that on purpose?
- `ReleaseBuild_NamesNoFileThatIsLeftOut` has the two file names in its text. A third file in `Compile Remove` would not be tested. The test could read the names from the project file.

#### 8. Checks

| Check | Result |
| --- | --- |
| Built tests: `CampaignFixtureTests`, `CampFixtureTests`, `CampaignSoundTests`, `CampaignHudTests` | 148 of 148 passed, 9.1 s |
| Scratch build in Release of core, abstractions and game sources, with GodotSharp 4.7.2 and its generators | 0 errors. The first try without the generators had 3 errors, all about the generated signal `Pulse` |
| Search in both assemblies for 28 names, among them all of `_testOnly` | `KingdomZombies.dll`: only `FrameBrief`, `CampaignObservation`. `KingdomZombies.Core.dll`: only `FixtureMode` |
| Probe of the portal hit with a living and a dead host survivor | See R1-L18-01 |

The scratch build used plain SDK projects and not the real ones, so it says nothing about the analyzers, the export or the package.

**Not looked at:** no game and no window was started, so `FoundationDrawObserver` and `ClickControl` were only read. No driver was run. The sources of the sound code (L17) and the judges (L21, L22) were not reviewed.

## Review round 1, lane L19 (specification, tables, content gates) and spot check of lane G

#### 1. Lane, commit, files

- **Lane:** L19, plus lane G as a spot check.
- **Base:** `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`. **Reviewed:** `8bea977d26d82b14d203f50d7691c26270dd0677`.
- **Lane files:** 20. Read completely: 2 (`specs/0.1/initial-spec.md`, `config/portals-assaults.json`).

Not read completely:

| File | What was read | Reason |
| --- | --- | --- |
| `specs/0.1/assets-and-resources.md` | Complete diff; the rest by search | Only a few rows changed |
| `config/jobs.json`, `local-preferences.json`, `presentation.json`, `run.json`, `session-save.json`, `survivors.json`, `time.json`, `zombie-progression.json` | Complete diffs, plus parts | The rest is unchanged; the gates compare the whole table with literals |
| `schema/fields-economy.json`, `fields-foundation.json`, `fields-items-combat.json`, `fields-world.json`, `fields-zombies.json` | Diffs of the first four in part (long lines cut); searches | Generated. `fields-economy` and `fields-zombies` are equal to a new run of their generator |
| `cases/data-campaign.cjs` | Nearly everything | Very long literal lines were cut off in the output |
| `cases/data-camp.cjs`, `cases/data-foundation.cjs` | Diff and parts | The rest is older code |
| `cases/text-data.cjs` | Lines 1-245 and the diff; the native C# harness from 246 only in part | The harness runs only in the engine |

#### 2. Findings

##### R1-L19-01, P2: both tables, both gates, the loader and the field reference still hold the squad rule that D-05 replaced

- **Places:**
  - `src/godot-game/game/content/config/portals-assaults.json:67`: `"shortage": "fill-with-other-ready-warriors"`
  - `src/godot-game/game/content/config/jobs.json:294`: `"shortageMix": "other-ready-warriors"`
  - `src/godot-game/core/campaign/definitions/PortalReader.cs:173`: the loader accepts only the old word
  - `src/godot-game/tools/asset-pipeline/cases/data-campaign.cjs:130` and `data-camp.cjs:22`: the gates accept only the old word
  - `docs/content/fields.md:286` and `:3615`, which are also packed into the game
- **Trigger:** a designer reads the table or the field reference, or writes the correct rule into the table.
- **Consequence:** the tables state a rule that is no longer valid. If someone corrects the table, both the game loader and the gate refuse it.
- **The game itself is right:** `RallyOffer.Choose` (`src/godot-game/core/campaign/army/RallyOffer.cs`, from line 172) takes healthy armed warriors first and then fills with injured and unarmed ones. Only the label is wrong.
- **Authority:** specification section 17.7, "Squad (D-05)" (`initial-spec.md:1122`), replaces "fill shortages with other ready warriors". Section 17.7, "Configuration" (`:1129`), says "The configuration files hold these rules."
- **Status:** confirmed. The gate function `baseline` refuses a table with a corrected value (`L19-try/mutate.cjs`, last line).
- **Repair:** one new word for both tables, `PortalReader`, both gates and the schemas, for example `fill-with-other-warriors-who-can-fight`. Refuse the old word as retired, as is done for the wave source. Then generate the field reference and the bindings again.

##### R1-L19-02, P3: DT-17 still lists saved "warnings" of the portals

- **Place:** `src/godot-game/game/content/config/session-save.json:145`: `"portals-warnings-spawn-counts-wave-queues"` in `saves.requiredState`. The gate pins it at `data-campaign.cjs:136`; the field reference repeats it at `docs/content/fields.md:4824`.
- **Trigger:** Phase 9 builds saving from this list.
- **Consequence:** the list asks for a state that no longer exists and does not name the ready times that must be saved. The game does not load this table today, so a player sees nothing.
- **Authority:** section 17.7, "Releases and ready times (D-04, D-08)" (`initial-spec.md:1121`): the saved "warnings" are now the ready times of the waves. DT-14 `queues.saved` was changed for this reason, and its gate refuses "warnings".
- **Status:** confirmed by reading.
- **Repair:** for example `portals-ready-times-spawn-counts-wave-queues` in the table, gate and schema.

##### R1-L19-03, P3: the packaged field reference gives replaced sentences as the evidence for the new values

- **Places:** `docs/content/fields.md:3511` and `:3603`. The default is `nearest-surviving-portal-of-each-side`, but the evidence is "Each surviving portal receives one regular wave on an eligible night". Lines `:3533` and `:3545` (queues) have the evidence "The proposed active-zombie cap is 300".
- **Cause:** `fieldsFor` in `data-campaign.cjs` always takes the first sentence of the cited section. The old sentences stay in the specification on purpose. No row and no schema names section 17.7 (`grep -c "17\.7"` gives 0).
- **Trigger:** a reader compares a value with its evidence.
- **Consequence:** the evidence says the opposite of the value, and nothing points to the section that is valid.
- **Authority:** section 17.7 replaces both sentences. Question 6 of the brief (a doc page that is wrong about the code).
- **Status:** confirmed by reading.
- **Repair:** give the changed fields the section 17.7 and its sentence as their source.

##### R1-L19-04, P3: the text gate accepts a counted text without its own singular

- **Place:** `src/godot-game/tools/asset-pipeline/cases/text-data.cjs`, function `campaignRow` (about lines 151-153).
- **Trigger:** a new row such as `'Squad out: {count} warriors'` is written as a plain string. The function then uses the same text for one and for many.
- **Consequence:** the game would show "1 warriors", and no gate fails. No text is wrong today: I checked the counted rows with warriors, items, zombies and survivors in `en.json`.
- **Authority:** hand-off row H-43.
- **Status:** confirmed (`L19-try/text.cjs`). The plain string was accepted, and so was a singular equal to the plural.
- **Relation to R1-L13-03:** that finding says that no test covers the refusals that exist. This one is a refusal that is missing. One repair can solve both.
- **Repair:** demand an own singular for a row with `{count}`, with a named exception for texts that do not change (such as "Stationed {stationed} · Ready {count}"), and add a negative control.

#### 3. Questions

**Six questions for every lane**

1. **Can a judge pass without a case?** Not in the gates: numbers of fields, controls and rows are literals (571 + 1278 fields, 4,711 in total; `data-campaign.cjs:234`). One loop in a test can; see section 5.
2. **Does a guest get a hidden fact?** The lane has only tables, texts and gates, and nothing here is sent. The texts have no countdown and no retaliation; `CampaignHudTests.cs:131` checks 62 rows for this.
3. **Is each changed `dev` test in the table?** The changed gates of this lane are in the table of U-81 in `08-REVIEW.md` (hashes, field counts, squad reasons). None is weaker; see "Is a gate looser?" below.
4. **Is each public value read from the table?** For this lane: the loader reads the amounts, and fixed words are compared with literals (`PortalReader.cs:173`). The word in R1-L19-01 is checked but does not control the squad choice.
5. **Does a restored run go on the same way?** The lane has no run state. See R1-L19-02 for the list of what must be saved.
6. **Is a comment, name or doc page wrong?** Yes: R1-L19-01, R1-L19-02 and R1-L19-03.

**Do specification, tables and gates say the same?** Yes for the wave source, stages, portal health, defenders, the silent two-second delay, the removed limits, the six squad reasons and the map key. No for the squad shortage (R1-L19-01) and the saved warnings (R1-L19-02).

**Does a gate compare a value with itself?** Not for a value of the game. The tables are compared with literals inside the gates. Two small cases:
- `documentationOf` takes `id`, `version` and `productionChoices` of the `portals-assaults` documentation from the expected value. Harmless.
- `catalogRows()` both writes and checks `en.json`, and nothing automatic compares it with 08-UI-SPEC. I compared the 60 rows of `CAMPAIGN_COPY` by script: all stand literally in the UI-SPEC.

**Is a gate looser (U-81)?** I found none.

| Old check | New check |
| --- | --- |
| Shared cap of 300 (`SHARED_CAP`) | `LIVING_CAP`: the three queue fields and the field in `run.json` are refused, with controls |
| `activeZombieCap` equals the specification | `RETIRED_FIELD`: refused in the table and in its documentation, with controls |
| Defender cap is at least the wave size | The cap field is refused and the number of defenders must be above 0, with three controls |
| Three squad reasons | Six reasons, and both tables must agree |
| none | `WAVE_SOURCE`, `RETIRED_WARNING`, `MAP_KEY`, `SOURCE_MAP_KEY`, `SOURCE_WAVE_PORTALS`, `DOCUMENT_SIZE`, `SHARED_DOCUMENTATION`; the delay is read from the text of 17.7 |

#### 4. High threats

- **T-08-SC (08-03, 08-04, 08-05), no package added:** holds. No package lock file, `package.json`, `Directory.Packages.props` or `nuget.config` changed. The two changed project files have no changed `PackageReference`. There is no own test; the evidence is the diff.
- The other threats of the three plans (T-08-11 to T-08-25) are medium or low.

#### 5. Edge cases

E051-E056 and E058-E064 have tests with real assertions. One part is weak:

- **E054:** `CampaignDefinitionsTests.cs:665` checks the waves of the next dusk in a `foreach` without their number, so an empty list would pass. `Stages_AddedAndEditedRows_ChangeFutureWavesOnly` (`:678`) proves the same fact with a number, so this is not a finding.

#### 6. Hand-off rows

- **H-21:** confirmed, already reported as R1-L03-07. The gates also pin the two values separately and never compare them.
- **H-42:** not measured. `text.compatibility` needs the engine, which this review must not start.
- **H-43:** confirmed as a gap: R1-L13-03 (no test) and R1-L19-04 (a refusal is missing).
- **H-46:** no gate of the asset pipeline became looser. `survivors-packaged.cjs` belongs to L20 and was not checked here.

#### 7. Questions and suggestions (not blocking)

- Only the delay is read from section 17.7. When I changed the release times or the squad rule in a copy of that section, none of the source checks (`sourceCheck`, `remainingSource`, `economySource`, `foundationSource`) failed. A changed specification is still noticed, because `fields-foundation.json` holds the hash of the whole file, but nothing says which rule changed. A hash for 17.7, as for the other cited sections, would help.
- `specs/0.1/assets-and-resources.md:560` (A-41 to A-44) still says "warning visual states", while A-41 now speaks of the ready times of waves.
- The name "retaliation warning" of AU-20 (`:436`) stays on purpose, because `expected-obligations.json` repeats it. A short note there would help a reader.
- The control `squad-reasons` breaks only DT-15. A second one for DT-07 would show that both sides are guarded.

#### 8. Checks run

| Check | Result |
| --- | --- |
| Case functions called directly by a scratch script, not through `check.cjs`: `data.foundation` | PASS, 307 fields, 23 controls |
| `data.economy` | PASS, 372 fields, 327 controls |
| `data.zombies` | PASS, 657 fields, 571 source assertions, 1,064 controls |
| `data.remaining` | PASS, 1,278 fields, 2,326 controls |
| `text.catalog` | PASS, 583 strings, 4,711 fields, 11 controls |
| Built tests `CampaignDefinitionsTests`, `RegularWaveTests`, `CampCopyTests`, `CampDefinitionsTests` | 26/26, 13/13, 11/11, 15/15 passed |
| Quotes of old sentences in 17.7 against the base specification | All exist there |
| `src/godot-game/tools/verification/asset-bindings.cjs --check` | FAIL, 4 problems, all from the known R1-L13-01 |

**Lane G:**
- Equal to a new run of their generator: `en.json`, `expanded.json`, `docs/content/fields.md`, `fields-zombies.json`, `fields-economy.json`.
- `pack-index.json` differs in one file only, `src/godot-game/docs/README.md` (size and hash). `delivery.json` has one old guide, the same file. Both are R1-L13-01.
- All six hashes in `compatibility.json` match. The specification hash in `fields-foundation.json` and `fields-items-combat.json` is current.
- No new fault in the generated files.

**Not run or not looked at:** `data.world`, `data.items-combat`, `text.compatibility`, the support cases, all engine tests, the game. `fields-foundation`, `fields-items-combat` and `fields-world` were not generated again. Pictures and sounds of lane G were checked only through their hashes in the pack index.

No tracked file was changed. Scratch files are in `.local/temp/review-round-1/L19-try/`.

## Lane L20: runner, catalog, inspection rows and documentation

#### 1. Scope

- Commit `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0`. The two commits after it change only planning pages.
- 14 lane files. 13 were read completely.
- Not read completely: `src/godot-game/tools/game-tests/catalog.json`. The campaign rows, groups, impact lists and neutral paths were read; the rows of older phases were read only where this phase changed them.

#### 2. Findings

No P0, P1 or P2. Six P3.

##### R1-L20-01 (P3) The game page says that `HostileRows` sends the zombies

- **Place:** `src/godot-game/game/docs/README.md:56`
- **Condition:** somebody reads the page to find where the host cuts zombies and corpses into chunks.
- **Fault:** "HostileRows sends zombies and their corpses in chunks of at most 128". `game/foundation/network/HostileRows.cs` only checks and reads an arriving chunk; its own class comment (from line 12) says so. The host builds the chunks in `core/projections/HostileProjections.cs:24, 56, 67` (`ChunkSize`).
- **Consequence:** the reader looks on the receiving side for the sending code, which is also where the filter for guests stands. The core page names the right file.
- **Rule:** general question 6. **Confirmed** by reading both files.
- **Repair:** "HostileProjections builds the chunks; HostileRows checks and reads them".

##### R1-L20-02 (P3) Two wrong statements about the helpers for tests

- **Place:** `src/godot-game/game/docs/README.md:60`
- **Fault a:** "They exist only in debug builds" also covers `proofs/NoticeProof.tscn`, the last helper of the paragraph. `NoticeProof.cs` has no `#if DEBUG`, `game/KingdomZombies.csproj` removes only `FoundationAutomation.cs` and `FoundationNativeRegression.cs` from a release, and `export_presets.cfg:8,10` exports all resources without an exclusion.
- **Fault b:** `fixture-portal-attack` does not hit "through the normal way of an attack". `CampCombatFixture.TriggerPortal` (`core/combat/CampCombatFixture.cs:115-118`) writes a `PortalHit` with a chosen damage straight into the state. There is no weapon, no reach and no strike or arrow. Only what follows the hit is the normal way.
- **Consequence:** (a) a wrong picture of what a release holds; `CampaignFixtureTests` does not name this class, so no test corrects it. The scene does nothing for a player. (b) A reader believes that the headless rows prove reach and weapon against a portal with this action.
- **Rule:** general question 6. **Confirmed** by reading; no release was built.

##### R1-L20-03 (P3) The test page describes `CampaignCostTests` wrongly

- **Place:** `src/godot-game/tests/verification/docs/README.md:26`
- **Fault:** "In the regular run it only checks that a step stays far below its old cost." The regular run also compares the faster rules with a plain search: index (line 98), loot source (113), haul board (188, 229), stash and container items (291, 319), free cell (360), place of a new unit (418, 458), and more.
- **Consequence:** somebody who changes a cost limit or leaves the class out thinks that only time is lost. Really the proof that the faster rules give equal results is lost too. The table in line 22 names three other classes for these proofs and not this one.
- **Rule:** general question 6. **Confirmed** by reading `CampaignCostTests.cs:47-650`.

##### R1-L20-04 (P3) The core page gives one form for all rules, and many have another

- **Place:** `src/godot-game/core/docs/README.md:9`
- **Fault:** "All of them are static rules over immutable state: a rule takes a frame and returns a frame." This is true for the parts of `RunCampaign.Settle`. It is not true for `ZombieStrikes.Act` (`zombies/ZombieStrikes.cs:24`, publication and interval to `CampBundle`), `HostileContacts.Follow` (`:18`, bundle to bundle), `ZombieMovement.Control` (`:19`, returns an intent), `ZombieShots.Act` (`:37`), `AssaultDuty.Act` (`army/AssaultDuty.cs:58`), `RallyActions` (`army/RallyActions.cs:22, 60`), and `definitions/`, which reads tables.
- **Consequence:** a reader looks for these rules in `Settle`. They run inside the camp tick and the movement, so the time at which they act is misjudged. The section "Order" of the same page is right.
- **Rule:** general question 6. **Confirmed** by reading the signatures.

##### R1-L20-05 (P3) The linked record of the sound defect holds no evidence

- **Place:** `docs/workflow/engine-defects.md:175`
- **Fault:** the entry links `08-REVIEW.md`, "Repairs before the baseline", point 16, as its record. That row says only "Cause proved, harmless, not repaired" and links back to this page. No file of the phase holds the scene, the command, the runs or the output of `--verbose`. Line 5 of the page asks for the full investigation in a `.planning` record.
- **Consequence:** at the next engine version nobody can repeat the measurement (three sounds, six runs, 30 frames), and the statement about the engine's audio step has no source.
- **Rule:** line 5 of the same page. **Confirmed** by a search for the class names and for "6 of 6" in the phase folder. Plan summaries 08-26, 08-28, 08-29 and 08-30 mention only the message and that sounds still played.

##### R1-L20-06 (P3) Four headless rows are missing in the fixed table of the catalog test

- **Place:** `src/godot-game/tools/game-tests/catalog.test.cjs:707-722` (`campaignContract`)
- **Condition:** the requirements or the source IDs of `campaign.headless.nights`, `.sources`, `.defenders` or `.retaliation` are changed by mistake.
- **Fault:** the table pins requirements and sources of 14 of the 18 headless rows. The first four are absent, and nothing says why. All ten window rows are pinned.
- **Consequence:** the test stays green with a wrong assignment. I changed `requirements` of each of the four rows in memory to `RUN-06`: all 19 requirements still count as covered, so `CampaignCatalog_Requirements_CoverAllNineteen` does not notice either. IDs, order, driver, limits and the run itself are pinned, so no row can be skipped by this.
- **Rule:** a check should be able to fail for its subject. **Confirmed** for the coverage check by the experiment, for the table by reading. The present values are right.

#### 3. Questions

**General**

1. **Pass without a case?** Not found. A row needs its evidence files for a pass, membership is exact, and a planned row refuses selection (`catalog.cjs`, `scenario-group.cjs`, `basic.cjs`). Each inspection recipe waits for the text that the hub really shows.
2. **Hidden facts for a guest?** Not found in this lane. `campaign-headless-lan.cjs:142` searches each record, `campaign-lan.cjs:52-62` each draw.
3. **Changed `dev` tests?** None is weaker. The package check has four documents more, and `headless.cjs` has a new map part. The gates refuse the removed values now.
4. **Table values read from the table?** The lane has no game values. The package check compares the packaged bytes with the source.
5. **Restored run?** Not a subject of this lane.
6. **Wrong comments or pages?** Yes: findings 01 to 05.

**Own**

- **Can a row be skipped or pass without a run?** No way was found. All 18 headless rows have `phaseEnd`, so a later phase end runs them even if no input changed. The window rows are chosen by their impact lists.
- **Do the pages describe the code?** Mostly. The order of the rules, the filter, the randomness, the keys, the sounds, the row names, the edge tests and the group table are right. The exceptions are findings 01 to 05.
- **`AnalyzerVerifier` (U-79):** no two checks need different answers. `Resolve` has no parameter and always asks for the same project; extra references are added for each check on an immutable list. If the one question fails, all later analyzer checks of the process fail too. That is loud and never a false pass.

#### 4. High threats

| Threat | Code | Test |
| --- | --- | --- |
| T-08-191 input to the wrong window | `windows-input.ps1:82-103` (process ID, start time, owner of the window), `:169, 181, 186, 235-241` (foreground and point); `survivors-rendered.cjs:351` waits for a focused draw made after the acknowledgement; `campaign-lan.cjs:278` sends E only after a focused draw | The race test in `campaign-window.test.cjs` (from about line 940). The real window part has not run: 08-42 |
| T-08-192 hidden facts in guest draws | `campaign-lan.cjs:52-62`: `hiddenFacts` on every draw and `noGuestAudit`; all three rows end there (220, 408, 528). A guest without draws fails | `campaign-drivers.test.cjs:1588-1610` and `1690-1698`, each with a rejected sample |
| T-08-194 Continue on a guest | `campaign-window.cjs:1258` `guestCard`, used at `campaign-lan.cjs:458` | `campaign-window.test.cjs:765-767`: the card of a host is rejected |
| T-08-SC no new package | No lock file, central package file, `package.json` or tool pin differs from the base. Two project files differ, without a package | The comparison with the base |

#### 5. Edge cases

This lane has none of its own. `edge-check.cjs 08`: 164 edges, each with a test.

#### 6. Hand-off rows

- **H-41:** true. The budget is 21 minutes for 11 rows by calculation. Only the window run of 08-42 can prove it.
- **H-46:** no gate is looser. The changed ones have new refusals: retired fields, retired warnings, old wave sources, a cap for defenders, document size.
- **H-55:** known. The order of the rows keeps other rows away from the two items.

#### 7. Questions and suggestions

- `game/docs/README.md:54`: "within 28 units" is the distance at which a rig is built. It is kept up to 30 (`CrowdBudget.cs:18, 21`).
- The planned rows `campaign.lan.*.four-player` still say "two screens" and "both screens". Owner 11 should change that when he activates them.
- The row `overflow` of the world inspector names the action "Select every component", but its recipe selects one, zooms and pans. The plan asked for exactly this. Perhaps change the text.
- The package check still leaves out DT-02, DT-07, DT-09, DT-10 and DT-11, which the game loads too. This is older than the phase.
- `tests/verification/docs/README.md` still has the title "Phase 1 proof reference".

#### 8. Checks run

| Check | Result |
| --- | --- |
| `node --test` for `catalog.test.cjs`, `basic.test.cjs` | 62 of 62 pass |
| `node --test` for the five driver self-tests in `tests/scenarios` | 827 of 827 pass |
| Prohibition `death-loot` with its good and its broken sample | good: no failure, broken: red |
| `edge-check.cjs 08` | pass, 164 edges |
| Built tests `CampaignFixtureTests`, `HubResourceRetentionTests`, `NamedArgumentAnalyzerTests` | 78 of 78 pass |
| Own script: which changed file selects which row | no gap for the campaign rows |
| Own script: wrong requirement in the four rows | not noticed (finding 06) |

**Not looked at:** no window row, no engine test, no release build and no package was run. So the inspection recipes were compared with the hub code only by reading. Whether the row `loading` catches its short state is open until 08-42. The older rows of the catalog were not reviewed.

## Round 1, lane L21: headless drivers

#### 1. Scope

- Reviewed commit: `8bea977d26d82b14d203f50d7691c26270dd0677`, base `f52d3ca0eb629f4a786e732564f5ddc6b0001f5e`.
- Read completely: `campaign-headless.cjs`, `campaign-headless-lan.cjs` (2 of 7 files).
- Read only as the change against the base, as the lane table counts older files: `camp-headless.cjs`, `camp-headless-lan.cjs`, `survivors-headless.cjs`, `camp-drivers.test.cjs`, `survivors-drivers.test.cjs`. Their older parts were not read.
- Followed into other lanes, in part: `campaign-prohibitions.cjs` (complete), `campaign-drivers.test.cjs` (the tests of the judges below), `RallyActions.cs`, `CampEconomyActions.cs`, `RunProjectiles.cs`, `FrameBrief.cs`, `CampDefeatTests.cs`, `RallyOrderTests.cs`, `08-SCENARIOS.md`.
- Real records: baseline run `b619d299-34a1-4cd6-9ca3-666bca62cfcd`, only read.

All paths below are in `src/godot-game/tests/scenarios/` if nothing else is named. P0: 0, P1: 0, P2: 4, P3: 7. No finding shows a fault of the game itself. Each one is a fault that a row would miss.

#### 2. Findings

##### R1-L21-01 (P2): `oneHitPerSpit` accepts a spit that hits two targets in one moment

- **Place:** `campaign-headless.cjs:345`, the key `impact.Id + ' ' + impact.At`. The collector has the same key at `campaign-headless.cjs:1345`.
- **Condition:** one spit gives two impacts with the same `Id` and `At`, for example at two survivors who stand together.
- **Consequence:** the second impact overwrites the first one in the map. The judge sees one end and returns null. AC-15 says that a spit "never damages two targets", and E047 says that a splash never gives a second direct hit. Both cases have one moment, so the row misses exactly this fault. It finds a second end only when the times differ.
- **Authority:** AC-15, E047, T-08-171.
- **Confirmed.** `oneHitPerSpit({spits: ['7'], impacts: [{Id: '7', At: 5000, Type: 'Spit', Kind: 'Survivor', TargetId: 'survivor-01'}, {the same with 'survivor-02'}]})` returns `null`. With 5,001 for the second one it returns `spit 7 ended twice`. The self-test `OneHitPerSpit_SecondEndOrZombieHit_Violates` tries only different times.
- **Limit:** the present game does not do it. `RunProjectiles.Advance` keeps the used arrows in `spent`. `SpitAndAcidTests` is named on the scenario page for the exact tie.
- **Repair:** add `Kind` and `TargetId` to both keys, and one self-test with two targets at one time.

##### R1-L21-02 (P2): `nights` says that the dawn refills the plants, but no plant ever lost anything

- **Place:** `campaign-headless.cjs:1638-1639`, message "the dawn refills the plants". Page `08-SCENARIOS.md`, row `campaign.headless.nights`: "Each dawn ... refills the plants".
- **Condition:** always. The row has 16 warriors and no gatherer, and the player picks nothing. The opening stock is already the dawn stock.
- **Consequence:** the check compares the start value with itself. If the dawn refilled nothing, the row would still pass. This part of AC-07 has no proof in this row.
- **Authority:** AC-07, T-08-171.
- **Confirmed with the baseline.** I read all complete records of the solo process of the run. In all 18 game runs of the group no plant was ever below its `dawnStock`, so also not in the 15,761 records of `nights`.
- **Limit:** `CampGatherTests` (`Phase07_E026`, `E029`, `E031`) covers the refill rule.
- **Repair:** pick at one plant before the dawn (or give one gatherer job), and assert first that a stock is below its dawn value. Else take the sentence out of the page and the check out of the row.

##### R1-L21-03 (P2): the three requests after a defeat would be refused in a living run too

- **Place:** `campaign-headless.cjs:3714-3723` (`requireLost`), used by `defeat` (first run), `victory` and `campaign.headless.lan.outcomes`.
- **Condition:** the player has no money and does not stand at the needed place. The check only asks `status !== 'Accepted'`.
- **Consequence:** the mitigation of T-08-178 is "three real requests after the end must be refused". Without the rule for ended runs the game would still refuse all three, for want of money or for the distance. So the row cannot see that this rule is lost.
- **Authority:** T-08-178, AC-44, step 2 of plan 08-36 ("an ordinary job purchase").
- **Confirmed for the state, by reading for the statuses.** Last records of the baseline: first run of `defeat` X = 3,076 and money 0; `victory` X = -30,071 and money 0; host of `lan.outcomes` X = -30,104 and money 0. `CampEconomyActions.cs:285-342` gives `OutOfReach` or `InsufficientMoney` for the job and the recruit, and `RallyActions.cs:36-39` gives `OutOfReach` for the squad (the left rally is at -9,000 without a wall, the reach is 3,000).
- **Limit:** the recorded answers are `AccessLost`, so the game is right today. `CampDefeatTests.Phase08_E121_AfterDefeat_NothingChanges` proves the rule with requests that are not refused before the end. The Respawn of the second run is a real proof (`Defeated`).
- **Repair:** compare with the exact answer, `AccessLost`. That is one line and tells both cases apart.

##### R1-L21-04 (P2): in `nights` the harm of another wave counts as the harm of the Regular wave

- **Place:** `campaign-headless.cjs:1549-1560` (`walkOf`) with `waveWalks` at 605.
- **Condition:** `walkOf` takes every loss of health of the main building and of every structure on the side of the wave, whoever caused it. The row itself brings two defense waves to the walls at the same time (U-66).
- **Consequence:** a Regular wave that comes to the wall and then stands idle passes, because the crowd damages the wall within 20 s. The page says "Only the zombies of the Regular waves are judged", and that is wrong for the harm.
- **Authority:** the scenario page, "Crowd in `nights`"; U-66; T-08-171.
- **Confirmed.** I gave `walkOf` rows in which `zombie-9` of `wave.regular.2.left.portal.1` stands at the wall without a strike, `zombie-1` of a defense wave stands beside it, and `left.wall.1` loses health once. `waveWalks` returns null. In the baseline the harm list of the left wave has two losses of `left.wall.1` at 1,493,628 and 1,494,880, before the wave began at 1,500,000.
- **Limit:** in the baseline zombies of the Regular waves died in the time that counts, so the recorded pass itself is right.
- **Repair:** count a structure only when a zombie of the wave had a strike that could reach it, as `combatSpan` does. Or count only the deaths of the own zombies and their strikes.

##### R1-L21-05 (P3): `hiddenFacts` misses several hidden members and does not search `Brief`

- **Place:** `campaign-headless-lan.cjs:125-128` (list) and 142-150 (function).
- **Condition:** a hidden fact comes under a name that is not in the list, or in a part of the record that is not searched. Only the public world, `Views` and `campaign` are searched by name.
- **Consequence:** these members of the audit pass on a guest: `Defenses` in a portal row (how many defense waves were called), `Orders` with `Members` and `Payer`, `Warriors`, `Inputs`, `Weights`, `Quality`, `Mode`, `LastZombie`, `LastMark`. `Brief: {Waves: [{ReadyAt: 5}]}` and `spectator: {Waves: ...}` pass too. A short record has no world, so there `Brief` is the only part of the state, and the comment says "complete or short".
- **Authority:** T-08-181 (high), the page: "every record ... is searched, complete or short".
- **Confirmed** with nine records of my own. Only `Seed` in the world was refused.
- **Limit:** the seed and every wave ID are also searched as text in the whole record. That works: the seeds of the baseline fit into 32 bits, so `JSON.parse` keeps them exact. An unknown portal name anywhere is found by `hiddenPlace`. `FrameBrief` has nine fixed members, and none is hidden.
- **Repair:** search the whole record by name, and take the hidden names from the keys of an audit row minus the public ones, so a new member of the audit is covered at once.

##### R1-L21-06 (P3): `barriers` does not check that the jump and the sprint happened, and never touches the left barrier

- **Place:** `campaign-headless.cjs:2537-2568` (`pushAgainst`), 2625-2628 (`siteRun`).
- **Condition:** (a) the jump key or the sprint key does nothing. (b) In the second run `walk` stops by itself at -98,000, and the face of the portal is at -99,000.
- **Consequence:** (a) the row passes without a jump or a sprint. `behindBarrier` looks only at X, and also accepts a list in which nobody came near the portal. The evidence keeps no height and no movement. (b) `requireRule('behindBarrier', ...)` in the second run cannot fail.
- **Authority:** AC-04 ("at supported jump/sprint limits"), E009, T-08-171.
- **Confirmed.** A list of `[0, -10]` gives null. In the baseline the jump did happen (110 records in the air at X = 99,000, 1.5 u high), but the driver never asks. For the sprint the records show only the pose `idle` with Shift down. Before the fall of `left.portal.1` the smallest X was -98,108.
- **Limit:** the key stays down in both parts, and it carries the survivor to the other edge after the fall, so the standing push is a real proof. `PortalBarrierTests` covers the limits.
- **Repair:** require a record with `runPose.Height > 0` at the face, require `stoppedAt` to be the face, begin one sprint a few units before the portal, and walk to -99,500 in the second run.

##### R1-L21-07 (P3): `frozen` cannot see a change of health inside a span, although its comment says so

- **Place:** `campaign-headless.cjs:3691-3705` (`stillRecords`), comment "everybody with his place and his health in each complete record".
- **Condition:** `health` is read once from one audit row and then written into every record of the span.
- **Consequence:** within one span the health of a person or a zombie is equal by construction. Only the two audit rows of the two spans are compared. A change between the defeat and the first of them (about 40 records) is not seen. The page says "in more than 20 records ... no health ... changes".
- **Authority:** T-08-178, question 6.
- **Confirmed by reading.** The judge itself finds a changed health (tried), but it never gets one within a span. Places, sites, money and host time are taken from each record.
- **Repair:** take the health from the audit row that belongs to each record, starting with the row of the defeat. Or correct the comment and the page.

##### R1-L21-08 (P3): four rows write no steps of host time, three more only those of their second run

- **Place:** `campaign-headless.cjs:914` (`state.steps = []` in `resetRun`), called by `leaveFrom` (3580) or between two runs before `campaignEvidence` reads `state.steps`.
- **Consequence:** the page says "Every row keeps ... the steps of host time". In the baseline `returns`, `defeat`, `victory` and `exploration` have `steps: []`. `retreat`, `barriers` and `assault` lose the steps of the first run. A red row is then harder to repeat.
- **Authority:** the scenario page, "Evidence kept" and "Evidence".
- **Confirmed** by the 18 evidence files. `campaign.headless.lan.outcomes` knows the problem and saves the list first (`campaign-headless-lan.cjs:782-784`).
- **Repair:** keep the steps of each run in `leaveFrom` and between the runs, as the LAN row does.

##### R1-L21-09 (P3): two judges of places accept a wrong state

- **Places:** `campaign-headless.cjs:3981-3983` (`revealed`) and 3175, 3188 (`borderFallback`).
- **Conditions and consequences, all confirmed with changed good samples:**
  - `revealed` compares only the first and the last end of the ground. A hole of 25 u in the middle, there from the first row on, gives null.
  - `borderFallback` compares `Math.abs(row.Border)`. A left border at +25,000 gives null. The rally of the same row is compared with its sign.
  - `borderFallback` needs a guard only at the last post. When no guard was seen at the refuge post after the fall of the wall, it gives null, although the sentence above it says that the post follows the wall.
- **Authority:** AC-50 and AC-36.
- **Limit:** the baseline has the right values for all three (border -12,000 and post -9,000 after the fall, one closed ground).
- **Repair:** ask for one span in the last row when nobody jumped, compare the border with its sign, and ask for a guarded post in each state that lasts longer than `PostWithinMs`.

##### R1-L21-10 (P3): the limit of three attackers at one survivor was never near its case

- **Place:** `campaign-headless.cjs:336`. The page says for `archetypes`: "at most three one survivor".
- **Condition:** the judge needs two attackers at one structure, but nothing for survivors.
- **Consequence:** in the baseline `most` is `{structure: 6, survivor: 1}`. The structure limit was reached, the survivor limit was not even tried with two. The page counts it as shown, and it is not in the list "What only a pure test proves".
- **Authority:** AC-10, T-08-171.
- **Confirmed** with the evidence of the row and with a sample without any strike at a survivor, which passes.
- **Repair:** name the unit test for the survivor limit on the page. A live proof is not needed.

##### R1-L21-11 (P3): the threat table says that a wrong target is sent for real, but no row does it

- **Place:** `campaign-headless.cjs:3040-3070` (`firstSquad`); threat T-08-176 (high) in plan 08-36: "Old price, wrong target, repeated send ... The row sends each of them for real".
- **Condition:** the row sends no target (`null` while no portal is known), a price that is one too low, and a second send. It never sends another portal than the shown one.
- **Consequence:** the live half of this mitigation is missing. If the game took any named portal, the row would not see it.
- **Confirmed by reading** all calls of `sendTerms` in both drivers.
- **Limit:** the rule has its proof in `RallyActions.cs:43-47` and `RallyOrderTests.cs:152` (`left.portal.9`) and 229 (`target`, `StaleQuote`).
- **Repair:** one more command with `left.portal.2` and the expected answer `StaleQuote`, or a correction of the threat table.

#### 3. Answers

**For every lane**

1. **Can a judge pass without a case?** Yes, in the places of findings 01 to 07, 09 and 10. An empty list or a missing member is refused everywhere (`campaign-prohibitions.cjs:19-41`), and `CampaignJudges_EmptyOrIncomplete_AreViolations` proves it for every judge. The gaps are samples that are full but do not hold the event.
2. **Hidden facts for a guest?** None found in the records. In all sessions of guest-1 and guest-3 `Brief.Zombies` is the number of the zombies that the guest has rows for, so the count tells nothing more. Finding 05 is about the search.
3. **Changed tests of `dev`.** The three changed drivers and the two test files are in the table, and each change is described there. Two changes are not named, and none is weaker: `nestedIds` reads containers in parts of 16 and also returns `Condition`, and `convergence` compares three more members. `publicWorld` leaves out the health of known portals, and a new self-test keeps every other private member in the search.
4. **Public values from the table?** Day, night, stage, wave size, archetypes, loot, prices and the reach of weapons come from the content files. Written into the driver are the 10 and 14 defenders of the farther portals, the 25 of the rally, the 2,000 ms and 30 s of a defense and the 24 u of the view. They are numbers of the specification, so a changed table makes the row red. That is right.
5. **Restored runs.** Not a subject of this lane. No headless row saves and loads a run.
6. **Wrong comments or pages.** Findings 04, 05, 07, 08, 10 and 11.

**Own questions**

- **Can a row pass although the event never came?** Yes: the refill of the plants (02), the harm by the Regular wave (04), the jump and the sprint (06), and the refusals because of the defeat (03). For the other events the row names the missing case itself: the seven kinds, a burst with a survivor beside it, a spit that hits, three corpses with one archer that shot, an exit, the kept zombie, the priority case and the dusk with a squad outside.
- **Is a limit wider than its reason?** `SeenWithinMs` is 1,500 with the reason "one near step and two reads", which is 1,200. The rest is for the real time between two reads, so I count it as a question. `HomeGapMs` (3,000, measured 911) is wide but only throws. `HarmWithinMs` (20,000) and `ReachSlack` (300) have no reason beside them. All 18 allowances follow the rule of 1.4 times the slowest pass.

#### 4. High threats

| Threat | Code | Test that fails without it |
| --- | --- | --- |
| T-08-166 | `lacks` and `judge`, `campaign-prohibitions.cjs:19-41` | `CampaignJudges_EmptyOrIncomplete_AreViolations` and one `..._Violates` test for each judge. Gaps: findings 01 to 07, 09 |
| T-08-170 | `fixture-*`, `campaign-continue` and `click-control` exist only in test builds; the driver adds no route | `CampaignFixtureTests`, the search in a release build (lane L18) |
| T-08-171 | `campaign-headless.cjs:1993-1995` (burst), 2211 (corpses), 2351 (exit) | `ContactLimits_...`, `OneHitPerSpit_...`, `EndsOf_...`. Gaps: findings 02, 04, 06, 10 |
| T-08-172 | `firstStage`, `wayOut`, `holdTime`, `loadFactor`, all from the content files | `RetreatTarget_...`, `HoldTime_...`, `SpeedOf_...` |
| T-08-176 | `RallyActions.cs:43-47`, `rules.rallyCharge` | `RallyOrderTests`, `RallyCharge_RefusedStashOrTwice_Violates`. The live wrong target is missing: finding 11 |
| T-08-177 | `placeRow`, `placeSpan`, `rules.hiddenPlace` | `HiddenPlace_UnknownPlace_Violates`, `PlaceRow_RoundedZombie_IsMeantInside` |
| T-08-181 | `hiddenFacts`, `noGuestAudit`, `searchRun` | `LanFacts_HiddenWord_NamesRoleAndWord`, `LanAudit_GuestFile_Rejected`. Gap: finding 05 |
| T-08-182 | `raceToSend` with `judgeRace` and `rallyCharge` | `LanRace_TwoSends_OneSquadOut` |
| T-08-183 | `campaign-headless-lan.cjs:481-484` (`AccessLost`, same portals) and 715-716 (Continue of a guest) | The two rows themselves. Both ask for the exact answer |
| T-08-184 | The 16 subjects | `campaign-prohibitions.test.cjs` (lane L22, not checked here) |
| T-08-SC | No package was added in the files of this lane | - |

#### 5. Edge cases

The lane has none of its own.

#### 6. Hand-off rows

- **H-17:** known. The crowd of U-66 is the reason for finding 04.
- **H-36:** looked. Broken by hand: findings 01, 04, 05, 06, 09. `waveOrder`, `returnOnce`, `outcomeOnce`, `frozen` and `throughDusk` hold for what I tried or read.
- **H-37:** true. In the baseline the `Factor` of all seven kinds is 1, so the load factor is proved only in the self-test. The page says that the shots of `retreat` never fire.
- **H-38:** right as U-70 decides. Only `border`, `tower` and `wall` are left out, only in `camp-siege`, and portals and ruins stay judged (`campaign-headless-lan.cjs:278-282`).
- **H-45, H-52:** known.
- **H-53:** right. `sameWaves` asks for exactly 1 and 4 players and one seed, and compares all waves. `rules.difficulty` in `nights` has only one run, so there only its part for the stage is used, as the page says.

#### 7. Questions and suggestions

1. `placeSpan` and `searchRun` keep only the last record of each host time. A guest gets one world for several records, so more than half of his records are not judged by `hiddenPlace` (guest-1 in `lan.waves`: 902 of 1,594). The marks differed in very few of them (at most 2 for one run). The page says "in no record". Judging each record would cost little.
2. `retreatSet` and `atDawn` look only at zombies that still have a row after the dawn. A zombie that vanishes exactly at the dawn is not named in `retreat`. `nights` finds it, so nothing is lost today.
3. `sidesBalanced` accepts marks at which nothing had to be balanced. The first run of `assault` had nine marks. One count of marks after an uneven moment would make the evidence stronger.
4. `SeenWithinMs` could name the real time between two reads as part of its reason.
5. `texts: ['record', ...]` in `placeRow` always fills the list, so the judge cannot notice that a record has no text at all.

#### 8. Checks

| Check | Result |
| --- | --- |
| `node --test campaign-drivers.test.cjs` | 122 of 122 pass |
| `node --test camp-drivers.test.cjs survivors-drivers.test.cjs` | 590 of 590 pass |
| Own script with broken samples for `oneHitPerSpit`, `revealed`, `borderFallback`, `walkOf` with `waveWalks`, `frozen`, `hiddenFacts`, `behindBarrier`, `contactLimits` | Results in the findings |
| All frame records of the solo process (18 game runs) | Plants, poses, heights, money and places at the end of each run |
| All frame records of host, guest-1 and guest-3 | Counts of zombies, records with one host time, money and places |
| The 18 evidence files of the baseline | `steps`, `most`, `variants`, `refused`, `bursts`, harm lists |

My scripts are in `.local/temp/review-round-1/L21-try/`.

**Not looked at:** the older parts of the five files of `dev`; the window drivers; whether `acidSample` would explain away a small acid loss beside a real blow in the recorded fight (`hitsOn` is a generous upper bound, and in the baseline eight of nine exposed survivors lost no health); the `NearStepMs` flight of `flownSpits` with real records. No row was run again, and no game was started.

## Lane L22: judges of the campaign and prohibitions

#### 1. Scope

- Commit under review: `8bea977d26d82b14d203f50d7691c26270dd0677` (base `f52d3ca0`). HEAD is `b57a98f7`, which only changes `.planning/`.
- Files of the lane: 19. Read completely: 17.
- Not read completely: `campaign-prohibitions/hidden-place.good.json` and `hidden-place.bad.json` (1,623 lines each). Read: head, tail and the full difference of both. My script read all 201 records in them. Reason: the records repeat.
- Also read, because the judges are there: `campaign-headless-lan.cjs` completely, and `campaign-headless.cjs` except lines 850 to 1160 (entering, walking, shooting). Those belong to L21.
- My scripts are in `.local/temp/review-round-1/L22-try/`: `mutate.cjs`, `confirm.cjs`, `leak.cjs`, `last.cjs`, `peers.cjs`, `live.cjs`, `rec.cjs`, `keys.cjs`. Run them with `node`. They only read.

All paths below are in `src/godot-game/tests/scenarios/` unless another path is given.

#### 2. Findings

No P0. No P1. 3 x P2, 7 x P3. In no finding did I see a fault of the game. Each one is a fault that the check would miss.

##### R1-L22-01 (P2, confirmed): the rule for hidden places does not see corpses, piles, spits, zombie arrows, impacts and targets

- **Where:** `campaign-prohibitions.cjs:77-97` (rule and comment), `campaign-headless.cjs`, `placeRow` (4014 to 4022).
- **Condition:** a guest gets a public row on unexplored ground that is not a marker, a portal, a living zombie or a text with "portal".
- **Consequence:** the row passes. The comment says "Nothing that a player gets names a place outside the ground that was explored". A spit, a zombie arrow or a target ID tells of a live enemy, which is the subject of prohibition 8. U-53 hides exactly these rows, but no live row judges them.
- **Authority:** AC-51, prohibition 8 (R20), U-53, T-08-181 (high), hand-off row H-23.
- **Steps:** `leak.cjs` takes 1,558 real records of guest-1 from run `b619d299` and adds one thing at 200 u, where the known ground ends at 44.952 u. A living zombie is refused (control). A corpse in `Bodies`, a pile in `Loot`, a spit, a zombie arrow, an impact and a guard with `TargetId` of a hidden zombie all pass. `hiddenFacts` finds none of them either.
- **What softens it:** the C# tests prove these filters at the border: `CampaignWireTests.Hostiles_AtTheEdge_FollowTheGround`, `Spits_AndImpacts_AreSplitAndFiltered` and `Hidden_Facts_AreInNoByte`. So the hole is in the live proof only.
- **Repair:** let `placeRow` also give the places of `Bodies`, piles, `Spits`, `Impacts` and zombie arrows, and let the rule judge them. Arrows of survivors are public everywhere and must stay out.

##### R1-L22-02 (P2, confirmed): the two rules for silence read only a few chosen fields of a record

- **Where:** `campaign-headless.cjs:74-81` (`quietRow`), used by `defenderCue` and `retaliationNotice` (`campaign-prohibitions.cjs:119-149`).
- **Condition:** a warning reaches the player through a sound that is not a camp cue, a world cue, the HUD block, the run menu or a new member of `campaign`.
- **Consequence:** both rules pass. The comment says "Between a hit and the first defender a player hears, reads and sees nothing new". Prohibition 4 names "audio or HUD warnings".
- **Authority:** AC-23, AC-25, prohibitions 4 and 5.
- **Steps:** `last.cjs` changes a real record. `sounds.Played`, `campWorldCues.Visible`, `hud`, `runMenu` and a new text `campaign.Notice` change nothing in the result of `quietRow`. `campCues` and `Rally.Message` do (controls).
- **Repair:** compare all texts of `hud`, `campaign`, `campWorldCues` and `runMenu` with the record before the event, and the sound names in `sounds.Played` without the steps and work sounds. `textsOf` already collects all texts of a record. If this is too wide, say in the comments and on the page what is not read.

##### R1-L22-03 (P2, confirmed): the comparison of four peers leaves out five public members, and the page says that the public world is compared

- **Where:** `campaign-headless-lan.cjs:187-198` and `202-225`. Wrong text: comment at line 191 ("What every player sees of the campaign and the camp") and `08-SCENARIOS.md:117` ("The public world ... must be the same").
- **Condition:** a guest shows other `Loot`, `Actors`, `Defenses`, `Arrows` or `Corpses` than the host (also `CampLeft`, `CampRight`).
- **Consequence:** `agreement` passes. Lost or doubled piles on one guest, or a wall that lives only there, would not be found by the only live comparison of four processes.
- **Authority:** AC-56 ("Compare all clients with the host"), rule of the page.
- **Steps:** `last.cjs` gives the guest no loot, no actors, no defenses, one extra arrow and one extra corpse. Result: passes.
- **Is it possible to compare them?** Yes. `peers.cjs` compared host and guest-1 in the real run. In the middle part of the file 787 host times were common and only 1 differed (in `Actors` and `People`, two records with one host time). `Loot`, `Defenses` and `Arrows` were equal there.
- **Repair:** add the members to `publicMembers`, or name on the page what is not compared and why.

##### R1-L22-04 (P3, confirmed): `retaliationNotice` never judges the music, and one record is enough for it

- **Where:** `campaign-prohibitions.cjs:134-149`.
- **Condition and consequence:** (a) The shape requires `music`, but the rule never uses it. With `music.tension` in every record it passes, although `defenderCue` refuses the same thing. In the live run the music was always `music.day`, so the comparison would have passed (solo row, 294 records). (b) `during` with a single record passes. `defenderCue` has `covers` for this, `retaliationNotice` has only the start. The solo row waits 10 s and the LAN row 12 s, but the rule does not know it. (c) With `near: true` the comment says that the portal is heard once. If it is never heard, the rule passes. No live row has `near: true`: solo and all four LAN peers gave `false`.
- **Authority:** AC-25, AC-26, T-08-171.
- **Steps:** `confirm.cjs`, lines "retaliation: ...". `CampaignSoundTests` proves the sound of a near portal in C#.
- **Repair:** compare the music as `defenderCue` does while no zombie is near, give the rule an end time for `covers`, and write in the comment that hearing is allowed but not required. In LAN a zombie near the scout may start danger music by right (`MusicDanger.cs`), so judge the music there only for the others.

##### R1-L22-05 (P3, confirmed): `defenderCue` accepts one record for two silent seconds, and a repeated cue

- **Where:** `campaign-prohibitions.cjs:59-68` and `120-131`.
- **Condition:** `covers` allows 1,000 ms at each end, and the silent span has 2,000 ms. So one record in the middle covers everything. Cues are compared by name, so a cue with a name that already sounded before the hit is not new.
- **Consequence:** a cue in the other 1,999 ms is missed when the records are few. A warning that uses an old cue again is missed always.
- **Steps:** `confirm.cjs`, "one record in the middle" and "same cue again": both pass. The live row had many records and an empty `before.cues`, so the baseline result is good.
- **Repair:** use a small slack, for example 100 ms, or ask for the largest gap between two records. Compare camp cues by their number and name, and allow only the known work sounds.

##### R1-L22-06 (P3, confirmed): `oneHitPerSpit` does not see one spit with two victims in the same moment

- **Where:** `campaign-headless.cjs:340-356` and the reader `combatSpan` (`told.impacts.set(Id + ' ' + At, ...)`, line 1345).
- **Condition:** one spit hits a survivor and a wall, or two survivors, at one equal time.
- **Consequence:** both entries have the same key, so one replaces the other and the rule passes. With 1 ms between them it is refused. The exact tie is the case that AC-15 names ("An exact collision tie ... never damages two targets"). The comment "the same spit and time is one impact" hides it.
- **Steps:** `confirm.cjs`, first three lines. C# proves the tie: `SpitAndAcidTests.Phase08_E045` and `E047`.
- **Repair:** add `Kind` and `TargetId` to both keys.

##### R1-L22-07 (P3, confirmed): `outcomeOnce` accepts a victory after a defeat

- **Where:** `campaign-headless.cjs:3590-3608`.
- **Condition:** the swapped order: defeat at 900, victory at 2,000, one cue for each.
- **Consequence:** the rule passes. A defeat ends the run, so a victory after it is a fault of the game (section 2.3 of the specification, AC-45, AC-48). Only the same moment is refused.
- **Steps:** `confirm.cjs`, "defeat first, victory later". `OutcomePrecedenceTests` proves the rule in C#.
- **Repair:** refuse a row in which `Victory.At` is later than `Defeat.At`. Add this sample to the self-test.

##### R1-L22-08 (P3, confirmed): `livingCount` passes when no zombie was kept

- **Where:** `campaign-prohibitions.cjs:152-164`, live use `campaign-headless.cjs:1894-1897`.
- **Condition:** every zombie of `kept.before` died before the end.
- **Consequence:** the second half of prohibition 6 (living enemies and their things stay) is then judged on nobody, and the row is green without a word. T-08-171 asks for a named failure in such a case. In the baseline 16 zombies were in the first list, and 5 of them were still there to be compared, so this time it was seen.
- **Steps:** `confirm.cjs`, "livingCount: all died".
- **Repair:** answer "no zombie was kept" when nobody of `before` lives. Then `kept.after` needs no `mayBeEmpty`.

##### R1-L22-09 (P3, confirmed): `deathLoot` accepts any loss of condition

- **Where:** `campaign-prohibitions.cjs:183-203`.
- **Condition:** death sets the condition of every item to 0.
- **Consequence:** the rule passes. AC-11 asks for the same contents in the corpse. Prohibition 1 says that death must not reset the condition. The comment allows wear in a fight, but `living` is the last audit row, at most about 100 ms before the death, so only the last hit can wear something.
- **Steps:** `confirm.cjs`, "deathLoot: every condition 0".
- **Repair:** allow a loss only up to the wear of the last hits, or for armor and weapons only and up to a named limit.

##### R1-L22-10 (P3, confirmed by reading): the comment of `stillRecords` is wrong about the health

- **Where:** `campaign-headless.cjs:3691-3704`.
- **Fault:** the comment says "everybody with his place and his health in each complete record". The health of people and zombies comes from one audit row and is put into all records of the call. Only buildings have a health of each record. So `frozen` cannot find healing or damage of a person between two records of one call. A change is found only between the two calls (lines 3712 and 3733).
- **Authority:** question 6. AC-08, AC-44 (a lost run stands still).
- **Repair:** correct the comment, or take the audit row that belongs to each record.

#### 3. Answers

##### The six questions for every lane

1. **Can a judge pass without having seen a case?** Yes, in the cases of R1-L22-04, 05 and 08. All other judges refuse an empty main list. In addition the live rows ask for a number of cases, for example `Needed` corpses at `campaign-headless.cjs:2209` and one burst with a survivor at line 1993.
2. **Does a guest get a hidden fact?** I found none in the records of the baseline. My real records of guest-1 pass `hiddenPlace` and `hiddenFacts`. The live check is not complete, see R1-L22-01.
3. **Is each changed `dev` test in the table and none weaker?** The lane has only new files. I read the later changes of the judges and their data: `2c4aeaf1`, `ef474af9`, `5c81663a`, `cb866a83`. `2c4aeaf1` makes the check stronger (one shot explains one spit, a limit for the gap at the dawn). `5c81663a` and `cb866a83` only read the moment better. `60fa2e48` moves the readers to one shared reader that still fails on a missing record, and it raises the limit at the dawn to 3,000 ms. So a zombie up to about 8 u from its portal can count as gone home, for a measured gap of 0.9 s. The page names this case, and I accept it. No judge itself is weaker.
4. **Is each public value of a table read from the table?** Yes for the judges. `variantTraits`, `contactLimits`, `nightWaves` and `spawnLoot` get their numbers from the content files or from constants of the specification. `effectLife` (240, 600 and 20,000 ms, `campaign-headless.cjs:360`) are fixed numbers with a comment.
5. **Does a restored run go on the same?** The judges of this lane do not touch a restored run. The C# tests own it.
6. **Is a comment, name or page wrong?** Yes: R1-L22-01, 02, 03, 06 and 10.

##### Own questions of the lane

- **Empty list, missing member, swapped order: which judge still passes?**
  - 45 judges, all in the table of the self-test, none forgotten.
  - Empty list: none passes, except the lists that `mayBeEmpty` names. Of these, only `kept.after` of `livingCount` is a fault (R1-L22-08).
  - Missing member: none passes.
  - Swapped order: `outcomeOnce` with the defeat before the victory (R1-L22-07), and `together` with the host not in the first place. The caller always puts the host first, so the second is no fault. In most other judges the order has no meaning, or they sort.
  - Only one record left: `retaliationNotice` and `defenderCue` pass (R1-L22-04 and 05).
- **Do the live rows and the samples use the same judge?** Yes. The live rows call the same function objects `rules.*` (`campaign-headless.cjs:1697, 1804, 1853, 1897, 1990, 2201, 3071, 4142` and `campaign-headless-lan.cjs:299, 464, 595, 637`). The files go through the same table `byName` (`campaign-prohibitions.cjs:276-291`). `sameWaves` uses the same `unequalWaves` (`campaign-headless-lan.cjs:77-79`).

#### 4. High threats

| Threat | Code | Test that fails | Answer |
| --- | --- | --- | --- |
| T-08-166 rows without proof | `lacks` and `judge`, `campaign-prohibitions.cjs:18-41` | `CampaignJudges_EmptyOrIncomplete_AreViolations`, `campaign-drivers.test.cjs:741` | Good for empty and incomplete samples |
| T-08-170 fixture actions outside tests | The drivers send only `fixture-portal-attack`, `fixture-structure-attack`, `fixture-attack` and `fixture-step` (`campaign-headless.cjs:47, 3311, 3685, 3801`) | `CampaignFixtureTests.ReleaseBuild_HasNoFixtureAndNoAudit` | Good |
| T-08-171 a judge that sees no case | Smallest numbers in the live rows and in the judges | The self-test of each judge | Holds for the cases that the plan names. Holes in the older rules: R1-L22-04, 05, 08 |
| T-08-172 expected values from the judged game | `campaignContent`, tables given to the judges | Samples with a changed table value | Good |
| T-08-176 old price, wrong target, repeated send | `rallyCharge`, `campaign-prohibitions.cjs:103-115` | Prohibition `rally-charge`, self-test of the judge | Good. The rule itself passes without an accepted send, but the live rows check the status `Accepted` on their own |
| T-08-177 unknown portals or zombies in public rows | `hiddenPlace`, `campaign-headless.cjs:4142` | Prohibition `hidden-place` | Good for portals, marks, texts and living zombies. Hole: R1-L22-01 |
| T-08-181 hidden facts in guest data | `searchRun`, `hiddenFacts`, `noGuestAudit`, `campaign-headless-lan.cjs:142-160, 279-303` | `campaign-drivers.test.cjs:1598-1607, 1693-1697`, and `CampaignWireTests.Hidden_Facts_AreInNoByte` | Same hole, R1-L22-01 |
| T-08-182 two sends at one rally | `raceToSend`, `campaign-headless-lan.cjs:515-546`, `rallyCharge` with all purses and the stash | Live row `lan.orders`, prohibition `rally-charge` | Good |
| T-08-183 guest closes the card or uses a host action | `campaign-headless-lan.cjs:481` (`AccessLost`) and `716-718` | Live rows `lan.waves` and `lan.outcomes`, `CampaignFixtureTests.PortalAttack_FromGuest_TravelsAndIsRefused` | Good |
| T-08-184 a red proof for the wrong reason | One changed place, exact text, `Subject_Unreadable_IsNoProof` at `campaign-prohibitions.test.cjs:96` | The same file | Good. All 8 bad files differ from the good ones in one place and give the text of their `note` |

#### 5. Edge cases

The lane has none of its own.

#### 6. Hand-off rows

- **H-36** (judges never red first): done. I broke each of the 45 judges by script. Every empty list and every missing member is refused. What still passes and matters is R1-L22-04 to 09.
- **H-37** (load factor only in the self-test): right. In the baseline the recorded factor of all seven variants is 1. The load factor of `variantTraits` has no live proof. I agree with the row, no new finding.
- **H-38** (marks of the own camp in `camp-siege`, U-70): I agree with the reason. The prohibition is about portals and live enemies. Only `border`, `tower` and `wall` are left out, and only in this mode. Portals, ruins and zombies are still judged there.

#### 7. Questions and suggestions

- `contactLimits` (`campaign-headless.cjs:329-337`) asks for two attackers at a structure but for nothing at a survivor. In the baseline the most at one survivor was 1, so the limit of three was never near. C# proves it (`ZombieTargetTests.Slot_ManyTargetsTogether_KeepsEachLimit`). The page could say so.
- `revealed` (`campaign-headless.cjs:3969`) compares only the first and the last border. A hole in the known ground that is there from the first record on passes. The live rows compare the ground with the audit, and `ExplorationTests` owns the rule.
- Prohibition 3 says that more players must not raise the difficulty. `sameWaves` compares the waves, but no live row compares the health of zombies for one and four players. One more line with `Archetype` and `Maximum` from both audits would close it.
- `hiddenMembers` (`campaign-headless-lan.cjs:125`) does not know the later audit names `Mode`, `DestinationId`, `Warriors`, `LastZombie` and `LastOrder`. The guest refuses unknown members of zombie rows (`HostileRowsTests`, "Extra"), so this is only a second fence.
- `CampaignJudges_EmptyOrIncomplete` asks only for a smallest number of judges. A new judge that nobody puts into the table is not noticed. My script compares the source with the table, which is a few lines. Today none is missing.
- One self-test accepts any answer (`/./`, in the test of the taken member, `campaign-drivers.test.cjs` line 1653). The exact text would be better.

#### 8. Checks run

- `node --test campaign-prohibitions.test.cjs`: 19 of 19 passed.
- `node --test campaign-drivers.test.cjs`: 122 of 122 passed, 10.7 s.
- `mutate.cjs`: 45 judges, 0 not in the table.
- `confirm.cjs`, `leak.cjs`, `last.cjs`, `peers.cjs`, `live.cjs`: results as written above. Real records of run `b619d299-34a1-4cd6-9ca3-666bca62cfcd` were read and not changed.
- Not run: C# tests, engine tests, the game, any build. The C# tests named above were read, not run.
- Not looked at: `campaign-headless.cjs` lines 850 to 1160, most of the driver code of the live rows (L21), and the window judges in `campaign-window.cjs`.
- The working tree has no changed tracked file.

## Review round 1, lane L23: window drivers

#### 1. Lane

- Reviewed commit `8bea977d`, base `f52d3ca0`. The branch head is now `b57a98f7`, which changes only planning pages.
- The lane has 9 files. Read completely: the seven `.cjs` files.
- Not read line by line:
  - `campaign-window/draws.json` and `rows.json`: recorded samples, read by script and through the tests, not line by line.
- Also read: the callers `scenario-group.cjs`, `lan-checks/rendered.cjs`, `windows-input.ps1`, `foreground.cjs`, `processes.cjs`, and the parts of the game that write the draw record.

#### 2. Findings

##### R1-L23-01 (P1) The night picture passes when not one zombie is drawn

- **Place:** `src/godot-game/tests/scenarios/campaign-solo.cjs:240`. The same rule is in `campaign-lan.cjs:102`. The cause is `zombiesInView` (`campaign-window.cjs:583-587`) together with `builtAppearance` (`survivors-rendered.cjs:134-142`).
- **Condition:** The state has three zombies in the view, but the game shows no figure for them, for example after a fault in the rigs, the pool or the camera budget.
- **Fault:** The rule counts places in `World.Hostiles`, which is state and not picture. The rule for a settled view looks only at `World.Actors` and `World.Corpses`, but zombies are in `Hostiles` and dead ones in `Bodies`. `FoundationDrawObserver` (loop over `"Actors", "Corpses", "Arrows"`) does not report them either.
- **Consequence:** `campaign-night-crowd` and `campaign-lan-night-crowd` pass on an empty night. The page asks for "at least three zombies in the dark". H-40 says that every nearer figure must still have a rig, and for zombies nothing checks this. The frame times "with a crowd" could also be measured without a crowd.
- **Confirmed:** A recorded draw of the night with three zombies in the view, no `appearance` entry and `Crowd.Built` 0 gives: zombies in view 3, `settledView` true, `behind` 0, moon. The same draw with one survivor without a figure gives `settledView` false. So the gap is only for zombies.
- **Repair:** The record already has `campaign.Crowd.Built`. Smallest step: refuse the picture when `Crowd.Built` is less than all near figures of `Actors`, `Corpses`, `Hostiles` and `Bodies`. Better: the observer also reports `Hostiles` and `Bodies`, and `builtAppearance` judges them. Add a bad sample to the self-test.

##### R1-L23-02 (P2) Six loops have no limit

- **Place:** `campaign-solo.cjs:517` (the work begins), `:559` (a member leaves the camp), `:564` (the way home), `:683` (three zombies); `campaign-lan.cjs:384` (the way home), `:385` (the squad gets ready).
- **Condition:** The wanted state never comes. Examples: a member of the squad dies on the way home, so the rally stays at seven ready (`:385` waits until `Reason` is empty, whatever the reason is); the work on the left wall ends before the loop looks (`:517`); the archers kill the defenders one by one (`:683`).
- **Consequence:** Each step in the loop succeeds, so no limit of `render.until` works. The row goes on until the camp falls or the whole group is killed, and it never says what it waited for. The windows hold the desktop for that time.
- **Rule:** 08-SCENARIOS.md line 39, "Every wait has a limit and says what it waited for". T-08-195.
- **Confirmed** for the missing limit: the real `campaign.solo.victory` body with stubs, in which three zombies never come, made 50,001 steps (25,000 s of host time) until my script stopped it. The other five loops have the same form. The triggers in the real game are **assumed**; only a window run would show them.
- **Repair:** Use a helper with a limit of host time, as `settle` in `campaign-headless.cjs` or `waitWorks` do. `campaign-lan.cjs:385` should also stop at once for a reason that time does not cure.

##### R1-L23-03 (P2) The limit of a row does not exist; one slow row loses the results of the whole group

- **Place:** `src/godot-game/tests/scenarios/campaign-solo.cjs:902` and `campaign-lan.cjs:541` (`budgetMs`), used by `tools/game-tests/scenario-group.cjs` (`runScenarios`, `main`).
- **Condition:** A row runs longer than its limit, for example by finding 02.
- **Fault:** `caseAllowanceMs` is only added up for the group. Nothing stops a row at 240 or 420 s. The group process is killed at the sum plus 5 minutes, which is up to 39 minutes for `campaign.solo`.
- **Consequence:** `results.json` is written only at the end. So after the kill all rows of the group are "blocked: Scenario group timed out", also those that had passed. `unlock` does not run either, so the desktop lock file stays and each next window run stops with `DESKTOP_LOCKED` until somebody removes it. Keys or a mouse button that were down at that moment get no release.
- **Rule:** 08-SCENARIOS.md section "Budgets": "The limit of a row counts from its start." T-08-190: "Limits per row and group".
- **Confirmed** by reading all places that use `caseAllowanceMs` in this lane and the runner. I did not run a kill, because that needs the runner.
- **Note:** The runner is older than this phase. The wrong promise is new.
- **Repair:** Give the peers of a row a deadline (`render.until` already asks `peer.budget`), so the row fails by itself, the reset runs and the next row starts. Or correct the page and the threat table, and write the results after each row.

##### R1-L23-04 (P3) A hurt player waits in front of the wall, and the wait can fail for no reason

- **Place:** `campaign-solo.cjs:304`.
- **Condition:** `watch(CrowdUntil)` ends early because the health is below 50 (`:260-261`) or because all pictures are there. It can end up to 16 s before `CrowdUntil`.
- **Consequence:** The next wait has the default limit of 12 s of real time, so it can stop with `RENDERED_DEADLINE` although the game is right. The rule "stop when hurt" also protects nobody: the player stays 3 u in front of the wall until 1,541 s. The LAN row gives the right limit (`campaign-lan.cjs:213-214`).
- **Confirmed** by the numbers in the code (16 s against 12 s). **Assumed** that the health falls below 50 in the first 4 s.
- **Repair:** Pass `CrowdUntil - now() + 10_000`, and walk behind the wall first when the player is hurt.

##### R1-L23-05 (P3) The clip of the falling portal can pass without a picture

- **Place:** `campaign-solo.cjs:399-413` (`followClip`).
- **Condition:** The PC is slow and each picture is late ("changed before its image" or "stale draw").
- **Consequence:** These errors are ignored and nobody counts the pictures. The row passes with 0 of about 37 pictures. Then "the fall of the portal without a jump between two pictures" was not seen. `quietDestruction` still checks the stages in the record, but not the picture.
- **Confirmed:** The real function with a `shot` that is always late asked for 37 pictures, kept 0 and gave no error.
- **Repair:** Ask for a least number, for example 20, and a largest gap between two pictures.

##### R1-L23-06 (P3) The scenario page puts the roster at the wrong side

- **Place:** `.planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md:470`: "The roster at the top left".
- **Consequence:** The person who looks at `campaign-lan-together` would report a right picture as wrong. The recorded roster stands at x 1096 of 1280, and the code says "at the upper right".
- **Confirmed** from `campaign-window/draws.json`, sample `lanGuestCard`.

##### R1-L23-07 (P3) A comment stands above the wrong function

- **Place:** `campaign-window.cjs:545`.
- **Fault:** "The draws of a peer from a mark in their file on, one by one, because a long span does not fit into one text." describes `drawsSince` (line 557), but stands above `nightSound`, together with its comment.
- **Confirmed** by reading. Move the line down.

#### 3. Answers to the questions

1. **Can a judge pass without having seen a case?** Yes, two: the crowd picture (finding 01) and the clip (finding 05). The others refuse an empty record, each with a bad sample in `campaign-window.test.cjs`. I also gave `markersOf` and `tokensSpread` pictures in one colour, and they refused all of them.
2. **Does a guest get a hidden fact?** No finding. `finish` in `campaign-lan.cjs:52-64` searches every draw of each guest with `lan.hiddenFacts`, asks for more than zero draws, and calls `lan.noGuestAudit`.
3. **Is each changed test of `dev` in the table and none weaker?** Yes for this lane. Only `builtAppearance` (`survivors-rendered.cjs:134`) got looser, for figures at 27 u or more. U-50 decides that and the table has it. The other changes in `camp-solo.cjs`, `camp-lan.cjs` and `survivors-rendered.cjs` add checks or are as strict as before.
4. **Is each public value read from the table?** Prices, damage and times of attacks come from the content (`campaign-window.cjs` `buyWarriors`, `campaign-solo.cjs:739`). Constants that the driver copies from the view are compared with the source only for the maps (`MapNumbers_Judge_AreThoseOfTheView`); see the suggestions.
5. **Does a restored run go on the same way?** Not a subject of this lane; no window row saves or restores.
6. **Is a comment, a name or a page wrong?** Yes: findings 03 (limit of a row), 06 and 07.
7. **Which wait can never end?** The six loops of finding 02. All other loops have a limit of time, number or host time.
8. **Which judge can pass on an empty picture?** The crowd (01). The pictures of a portal and of the acid ask the view (`campaign.Portal`, `campaign.Effect`), so they are better protected.
9. **Is an older window check weaker than in `dev`?** Only `builtAppearance`, see 3.
10. **Can a click go to another window?** I found no way. `windows-input.ps1` checks the window in front and the owner of the point before each click, and keys need an own window in front.
11. **Do processes stay open after a failure?** Not after a normal failure: `open` closes on an error, `closeCampaign` closes also after a failed reset, and `render.close` kills after its limit. After a kill of the group the tree goes too, but the lock file stays (finding 03).

#### 4. High threats

| Threat | Code | Test that would fail without it |
| --- | --- | --- |
| T-08-186, input to a window of the user | `windows-input.ps1`: own PIDs, window in front, owner of the point. `run.focus` before each part | No self-test in this lane removes this guard. It is older code that window rows of earlier phases have used |
| T-08-187, long texts in the worktree | Path test in `prepareExpanded` and `prepareFrames` (`campaign-window.cjs:697-727`) | `ExpandedText_MissingRow_IsRefused`, `PrepareFrames_BothModes_StayInTheRunFolder` |
| T-08-188, a judge that accepts everything | Good and bad samples for each judge | `campaign-window.test.cjs`, but no sample for the crowd rule and none for the clip (findings 01 and 05) |
| T-08-191, input to the wrong one of two windows | `turn`, `run.focus`, `pressOffer` (`campaign-lan.cjs`) | `ContestedSend_TwoPlayers_PressInAFixedOrder`: "only the window in front takes a key" |
| T-08-192, hidden facts in draws of a guest | `finish` (`campaign-lan.cjs:52-64`) | The rule has samples in the headless tests. That `finish` calls it is tested by no self-test |
| T-08-194, a guest who can go on | `guestCard` (`campaign-window.cjs:1258`) | `GuestCard_ContinueButton_IsAViolation` |
| T-08-SC, new packages | No package or lock file in the diff against the base | `git diff --stat` shows none |

#### 5. Edge cases

The lane has none of its own.

#### 6. Hand-off rows

- **H-39:** Looked at. The two pictures that allow any delay (`campaign-lan.cjs`, `refused` and `back`) judge only the prompt, so U-73 is right. The first run stays for 08-42; repair 01 to 03 before it.
- **H-40:** Survivors nearer than 27 u still need a figure. Zombies never did: finding 01.
- **H-54:** Stays for 08-42. Too few pictures stop the row with `CAMPAIGN_FRAMES`, so it does not pass by mistake.

#### 7. Questions and suggestions

- `campaign-lan.cjs:404` asks that the guest is away and back in less than 6 s. Between the two moments are a saved picture, the reading of the draws, a change of focus and two walks. This can be too slow in a real window. Assumed; look at `awayMs` in the first run.
- `campaign-solo.cjs:170-173`: when the night row fails with an open map or panel, Escape closes that and the sound stays off for the later rows of the process. The records of the sounds do not change, so this is only a suggestion: turn it on after the reset.
- When the focus goes away while the mouse button is down, the release is refused (`DRIVER_MOUSE_FOCUS`), and the button of the desktop stays down until the driver closes. The code is older than this phase. A release could be allowed always, as for keys.
- `offersOf`, `SplashMs`, `BurstMs` and `RefusalMs` are copies of numbers of the view. A test like the one for the maps would keep them equal.

#### 8. Checks that I ran

- `node --test campaign-window.test.cjs`: 96 of 96 passed.
- `node --test` with `camp-drivers.test.cjs`, `survivors-drivers.test.cjs` and `campaign-drivers.test.cjs`: 712 of 712 passed.
- Four small Node scripts: the crowd rule (01), the loop of the victory row (02), the clip (05), and pictures in one colour for `markersOf` and `tokensSpread` (refused). I deleted them after use; their results are above.
- Not done: no game, no driver in a window, no build, no `check.cjs`. So nothing here says how long a row needs in a real window, and real focus changes and clicks are only read, not seen.
