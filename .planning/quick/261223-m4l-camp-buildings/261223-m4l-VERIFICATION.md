---
phase: quick-261223-m4l
verified: 2026-12-25
verified_commit: b530ab76
base: f52d3ca0
method: reading only (code, data, tests, records); the verifier ran no test, no build and no game
status: human_needed
score: 18/19 truths verified by reading
final_pass: pending
behavior_unverified: 1
overrides_applied: 0
gaps: []
behavior_unverified_items:
  - truth: "A guest in a LAN game sees the same camp as the host, in time"
    test: "Run camp.lan, survivors.lan and lan-checks G2 to G4 with a window on the final commit"
    expected: "All pass, camp.lan.purchase too: new survivors are drawn on the guest without a long wait"
    why_human: "camp.lan.purchase failed in the only window run (20a0b330). Its repair 33b3b2bb has .NET tests, but no window case has run since"
warnings:
  - "The final pass of 157 cases has not run (U-52). The status rests on it"
  - "verification.rules has never run to its end on this branch"
  - "origin/dev is one commit ahead (3efe6510, #48) and changes two files that this branch changes too"
  - "PROJECT.md line 66 and REQUIREMENTS.md line 284 still exclude crafting and raw materials without a note"
  - "Decisions U-07 and U-10 say the opposite of what the code does"
human_verification:
  - test: "Listen to the four new sounds: camp.bell, saw.stroke (five variants), workshop.work, forage.dig"
    expected: "Each fits what it stands for, and the saw does not get on your nerves over a whole day"
    why_human: "The creator said he listens once before the merge; no test can judge a sound"
  - test: "Look at the bell line of a destroyed main building"
    expected: "The button is off, and the line 'The main building is destroyed. Its bell cannot ring.' is whole and readable"
    why_human: "No window case and no hub sample shows it (U-45)"
  - test: "Play with two computers: stand as a guest at the sawmill, then ring the bell near and far from the main building"
    expected: "The guest hears the saw without obvious holes, and the bell is loud enough near and far"
    why_human: "A late world makes a stroke silent on purpose (SoundCamp.cs line 116); the real network decides"
  - test: "Play one full day with about 40 people in a normal window"
    expected: "It feels smooth, also in the alarm and with the People tab open"
    why_human: "Measured once in a Debug build on 5fe5ce2f; the slowest 5 percent of frames were over 16.7 ms there"
  - test: "Decide whether a camp of at most 40 people is enough"
    expected: "Yes, or more places, or a second barracks site"
    why_human: "The specification names 60 to 100 people elsewhere (U-03, section 17.9 line 1160)"
---

# Quick task 261223-m4l: camp buildings. Verification

**The code delivers what the creator asked for, as far as reading can show it.** No stub, no dead rule and no balance number in the rule code was found. The three buildings, the three jobs, the night, the bell, foraging, the job list and the tooltip are wired from the configuration to the screen. **The proof by running is not complete:** the final pass did not run, and no case with a game window ran after the last repairs. So the status is `human_needed` and rests on that pass.

Paths: `core/` and `game/` stand for `src/godot-game/core/` and `src/godot-game/game/`. Test classes are in `src/godot-game/tests/verification/`.

## Observable truths

"Verified" means: read in code, data, wiring and tests. The .NET tests named here last passed on `27538724` (2121 of 2121). `b530ab76` differs from it only in three files under `.planning/`. They did not run on `b530ab76` itself.

| # | A player sees | Status | Evidence |
| --- | --- | --- | --- |
| 1 | The places are the only limit on people: 6/8/10 and 10/20/30 | VERIFIED | `jobs.json` 37-41, `buildings.json` 41, 56, 71; `core/camp/sites/CampBuildingSites.cs` 112; `RunCampPeople.cs` 162; `CampEconomyActions.cs` 130. Tests: `CampPlacesTests.Places_OfMainAndBarracks_AddUp`, `CampPopulationTests.Phase07_E060_MorePeopleThanPlacesKeepsEverybody` |
| 2 | A new run has 6 people and the new stash | VERIFIED | `run.json` 4, 21, 45-49. Test: `SurvivorsInventoryTests` (6 people, 29 items; summary 36) |
| 3 | Barracks, sawmill and workshop are ordered at fixed sites, built, upgraded, damaged, repaired, rebuilt | VERIFIED | Sites `buildings.json` 6-24 (-6.7, 6.6, 13.1); `CampBuildActions.cs`; panel `CampSiteFlow.cs`. Tests: `CampBuildingTests.Building_WholeLife_IsOrderedByAPlayerAndDoneByWorkers`, `Building_HitByAnArrow_LosesHealth` |
| 4 | At night everyone but guards and players is inside, safe and not drawn; labels count them | VERIFIED | `ShelterDuty.cs` 34, 59; `CampShelter.cs` 47, 76; `SessionRevisions.cs` 97, 171; `RunProjections.cs` 58; `RunCombat.cs` 225; label `CampInsideLabel.cs` 44. Tests: `CampNightTests`, `CampNightRestTests.Sleeper_ZombieBesideIt_IsNotHitAndDoesNotFight`, `CampBuildingCueTests.Label_StandsOverItsBuilding` |
| 5 | The bell calls everyone but guards; they arm, defend and go back after 20 calm seconds | VERIFIED | `CampWorkActions.cs` 29; `AlarmWatch.cs` 35, 57; `AlarmDuty.cs` 60; `AlarmBorrow.cs` 81; button `CampBellBlock.cs` 25; sign `HudPaneAlarm.cs` 48; notice `CampSiteFlow.cs` 215. Tests: `CampBellTests.Alarm_QuietCamp_EndsAfterTwentySeconds`, `CampBellWeaponTests.Bell_AtTheStash_GivesTheStrongestWeapon`, `CampBellReturnTests.AlarmEnds_BorrowedWeaponsGoBackAndOwnThingsStay` |
| 6 | Lumberjacks 2/4/6 make wood by day into the sawmill store and carry it in the evening | VERIFIED | `buildings.json` 86-119, 140-141; `CampSawmill.cs` 32, 126; `SawDuty.cs` 81, 258. Tests: `CampSawmillTests.Wood_IsMadeInSixtySecondsOfOneLumberjack`, `CampSawmillCarryTests.Carry_TwelveWood_AreThreeTrips` |
| 7 | A working sawmill shows a moving saw and sounds | VERIFIED (the sound itself: by ear) | `CampBuildingArt.cs` 81; `SoundCamp.cs` 29; `CharacterSounds.cs` 58. Tests: `CampSoundTests.Saw_EveryStroke_HasOneSound`, `CampBuildingCueTests.Saw_Picture_FollowsTheWorksRow` |
| 8 | One click queues a workshop product; the master fetches wood, works by day, carries in the evening | VERIFIED | `buildings.json` 134-177; `CampWorkActions.cs` 59, 89; `BenchWork.cs`; `CraftDuty.cs` 172, 232; `CampWorkshopPanel.cs` 187-213. Tests: `CampWorkshopQueueTests.NinthClick_IsRefusedUntilAPlaceIsFree`, `CampWorkshopTests.Night_StopsTheWorkUntilTheMorning`, `CampWorkshopCarryTests.FullDay_FiveProductsFromFifteenWood` |
| 9 | Only workers with a hammer build, repair and clear | VERIFIED | `jobs.json` 121-125, 268; `BuildDuty.cs` 47-57. Tests: `CampHammerTests` (3) |
| 10 | Making someone unemployed is free and never refused | VERIFIED | `jobs.json` 64. Test: `CampRoleChangeTests.RoleChange_ToUnemployed_IsFreeAndNeverFull` |
| 11 | A job change works wherever the person is | VERIFIED | `CampEconomyActions.cs` 219; `CampWorkStop.cs` 71; the old refusal is gone from the code. Tests: `CampJobChangeTests` (13), `CampRoleChangeTests.RoleChange_FarSurvivor_IsAccepted` |
| 12 | A gatherer with nothing to pick searches outside the camp | VERIFIED | `buildings.json` 189-218; `ForageDuty.cs` 42; `ForageSearch.cs`. Tests: `CampForagingTests.Trip_GoesOutsideTheNearerBorder`, `CampForageSearchTests.Find_ComesToTheStash` |
| 13 | Hammer (14) and axe (22) are weapons and wear only in a fight | VERIFIED | `combat.json` 84-96; `CombatDefinitionsReader.cs` 65. Test: `CampToolTests.Tool_InAFight_StrikesWithItsOwnRowAndWearsOnAHit` |
| 14 | The People tab is a job list with minus and plus | VERIFIED | `CampJobBoard.cs`; `CampJobList.cs` 179-184; `CampPeopleTab.cs` 206. Tests: `CampJobBoardTests` (5), `CampPeoplePickTests` (9) |
| 15 | The item tooltip shows damage and armor | VERIFIED | `InventoryItemFacts.cs` 42, 46; `FoundationInventoryGrid.cs` 177. Test: `InventoryItemFactsTests.Lines_WeaponOrArmor_HasItsNumber` |
| 16 | The numbers of the rules come from configuration files | VERIFIED | No balance number in the new rule files. A few presentation times are in client code, see Anti-patterns |
| 17 | A saved run keeps buildings, people inside, stores, queue and alarm; an old save is refused | VERIFIED | `RunSnapshotCodec.cs` 46, 104; `RunCampWorks.cs`. Tests: `CampWorksSnapshotTests` (3), `CampWorksRefusalTests` (8) |
| 18 | The inspection hub shows the People sample as the job list | VERIFIED | `game/inspection/camp/CampPeopleStage.cs`; `camp-panels.json`. Test: `CampPeopleSampleTests.PeopleSamples_Document_HoldsNineStates` |
| 19 | A guest sees and does the same as the host | PARTIAL | Wire: `FoundationCampProtocol.cs` 20, 45-47, 132. Tests: `CampBellTests.Ring_ByAGuest_BothPlayersGetTheAlarm`, `CampWorksWireTests`; LAN cases without a window passed on `27538724`. With a window `camp.lan.purchase` failed on `20a0b330`, and its repair has not been seen with a window |

**Score: 18 of 19.** No truth failed.

## Required artifacts

All artifacts of the master plan exist and have real content, except one: `261223-m4l-SCENARIOS.md`. Its text is in `07-SCENARIOS.md`, because the catalog test accepts only that file. This is recorded (summary 34a, DECISIONS line 290), so it is no gap. `261223-m4l-SUMMARY.md`, which the draft names, does not exist yet, and `STATE.md` has no row for this task.

## Key links

| From | To | Status |
| --- | --- | --- |
| `RunCampPeople.cs` 162 | `CampBuildingSites.Places` | WIRED |
| `RunCampPolicy.cs` 212, 217, 235, 286, 302, 306 | shelter, alarm, forage, saw, craft | WIRED |
| `RunCampWorks.cs` 33-36 | alarm, sawmill, bench, forage search | WIRED |
| `RunCombat.cs` 23, 225; `RunDamage.cs` 19; `RunProjectiles.cs` 250; `RunExternalAccess.cs` 113 | people inside are out of reach | WIRED |
| `CampActionRows.cs` 17-23 | `RunCampActions.cs` 69-71, `RunActionDispatch.cs` 47-49 | WIRED (bell, craft, take back) |
| public `Works` rows | labels, panels, saw, sounds | WIRED |

## Requirements coverage

| Requirement | Status | Note |
| --- | --- | --- |
| CHAR-01 | Satisfied | Six people; note at REQUIREMENTS.md line 90 |
| NPC-02 | Satisfied | Places; note at line 168 |
| NPC-07 | Satisfied | Workers with a hammer; note at line 173 |
| BUILD-01 | Satisfied | Clearing still gives no wood; note at line 180 |

## Decisions and specification

**CONTEXT.md.** Every decision of the creator is honoured. One of Claude's own choices changed later: with nobody unemployed, a job row keeps its price and the reason stands on the Unemployed row (U-15, U-34). Backlog item 999.19 is in `ROADMAP.md` line 816.

**Section 17.9 against the code.** Fourteen rules were compared, and all agree:

| Rule | Code |
| --- | --- |
| The main building takes the rest when all is full | `CampShelter.cs` 76 |
| A destroyed main building has no bell | `CampWorkActions.cs` 234 |
| 20 calm seconds, 30 u | `AlarmWatch.cs` 35, 57 |
| A stash weapon only when it is stronger; club before bow | `AlarmBorrow.cs` 81 |
| Total cap stays above the places | `RunCampPeople.cs` 162 |
| Queue of 8 | `CampWorkActions.cs` 205 |
| An old click takes nothing else back | `CampWorkActions.cs` 89 |
| Wood is used when the product is finished | `WorkshopBench.cs` (`Finished`) |
| No recipe above the wood store | `CampBuildingRulesReader.cs` 110-111 |
| No search without room, daylight and a safe way | `ForageDuty.cs` 83 |
| Making room: not at night or in an alarm | `PackRoom.cs` 54 |
| Making room: order of the helps, hands last | `PackRoom.cs` 146-178 |
| Making room: things in the hands stay beside goods | `PackRoom.cs` 216-219 |
| A new guard at the stash puts its goods down and fights | `HandGoods.cs` 62 |

**Records that contradict the code or each other**

| Record | Problem |
| --- | --- |
| U-10 | It says that the hammer is checked only when a worker is idle. The code checks it in every decision (`BuildDuty.cs` 55), and 17.9 says "also in the middle of a task". Row 15b changed it (`965f7abc`). U-10 needs a note |
| U-07 | It says "Filed, not fixed" about #45. `0d7be620` fixed it. U-07 needs a note |
| U-15 | Changed by U-34, without a note in U-15 |
| U-04 | It says that the two old words in the configuration are "named in the pull request". The draft does not name them |
| U-51 | It counts 26 other runs and names the other session as the cause. Summary K counts 22 and says that the load was not measured |
| U-43 | It calls `tools/verification/check.cjs` a shared file. The Phase 8 branch does not change it (at `cbb73b20`) |
| PROJECT.md 66, REQUIREMENTS.md 284 | Both still exclude crafting and raw materials, without a note to 17.9 |

## Claims of the pull request draft

Checked line by line. **Wrong or imprecise:**

| Draft line | Claim | Right |
| --- | --- | --- |
| 64 | "... or select a person and press plus" moves a person between jobs | Wrong. Plus takes only unemployed people (`CampJobBoard.cs` 146 and `Pick`). A selected person who has a job is not moved. It is always minus, then plus; the selection only says who goes first |
| 53 | The label over the sawmill shows the people inside and the wood | The label shows only "People inside n" (`CampInsideLabel.cs` 74-76). The wood stands in the panel of the sawmill (E) |
| 54 | "the progress bar runs" | There is no bar. The first product of the queue shows a percent number (`CampBenchLines.cs` 189-196) |
| 57 | The gatherer "brings something home" | Not each time: 7 of 19 parts of the draw are "nothing" (`buildings.json` 189-218), so about every third search is empty. It then searches again |
| 73 | Both branches change the protocol and snapshot numbers | Protocol: yes (4 on the base, 5 there, 6 here). Snapshot: only here (1 to 2); it is still 1 on Phase 8 at `cbb73b20` |
| 73 | Shared files `tools/verification/check.cjs` and `SessionPersistence.cs` | Phase 8 changes neither. The list also leaves out many files that both change, for example `RunCampPolicy.cs`, `RunCampSites.cs`, `UpkeepDuty.cs`, `HudRunScene.cs`, `FoundationCampWorld.cs`, `en.json` |
| 24 | "No behaviour changed; an independent review confirmed it" | Too strong. The review asked for stronger proof, and the work on it found one fault of the speed change: after a restore into a living session a gatherer could use an old answer. `3c348204` fixed it. No player could meet it |
| 24 | The frame times | Right, but measured on `5fe5ce2f`. Row K changed the memory of the trials afterwards and did not measure again |
| 77 | "26 runs"; "while another session built on the same PC" | Summary K: 22 other runs, load not measured |
| 28 | `261223-m4l-SUMMARY.md` | Does not exist yet |
| not in the draft | | `dev` has moved: #48 (`3efe6510`) also changes `CampArtModel.cs` and `FoundationCampWorld.cs` |

**Checked and right:** all numbers under "New in the game"; the sites; 16 places after the barracks; the button and row names; 20 seconds for the alarm and the search; queue of eight and taking back; `Damage n` and `Armor n%`; the four sound ids with five saw strokes; `generate.cjs --out`; all four commands and the shape of the review file; 157 cases with 67 in a window (computed again with the selection function of the catalog, without running a case); guards take axes before clubs; tools break; at most 40 people; the HUD tiles do not take the mouse; the hub page lists 24 items; the three equal files (U-41); #46 and #47 are open issues; four seconds of the alarm notice.

## Verification runs so far

Reports are under `.local/runs/game-tests/`. Every line is on a commit older than `b530ab76`. Only the lines on `27538724` have the same code as the head.

| Row | Commit | What ran | Result | Report |
| --- | --- | --- | --- | --- |
| 35 | `308e6ba7` | `basic.headless`; six `asset-pipeline` cases | 1/1; 6/6 | `58f7e00c`; `183117a3` |
| 36 | `80dd1931` | `--pr` (2053 pure tests); docs group; driver self-tests | 4/4; 40/40; 462/462 | `e27a9756`; `1b3739b0` |
| 37 | `962c29ad` | `survivors.headless` and `.packaged`; 24 asset cases | 8/8; 22/24, the two failed ones repaired | `802dc9a4`; `864a4582` |
| 37 | `d4757c4d` | 23 camp cases; 7 layout cases and 4 groups | 23/23; 10/11, repaired | `5795c3a8`; `4179389c` |
| 37 | `c0b7e927` | five `verification` groups; `--pr`; 25 LAN and gameplay cases | 5/5; 4/4; 25/25 | `08e0e38e`; `5fc3974c`; `add3a7e3` |
| H | `bf8f2337` | `--pr` (2067); `camp.headless`; `.lan`; self-tests | 4/4; 23/23; 3/3; 463/463 | `07c03d62`; `26cc2ae3`; `6e60020a` |
| I | `ce31a1b4` | `--pr` (2085); `camp.headless`; `.lan`; `verification.runner`; `runner.integrity` | 4/4; 23/23; 3/3; 1/1; 1/1 | `1df7af44`; `8a5c03cc`; `a659c691`; `7d03fbdc`; `94b9225e` |
| 38a | `20a0b330` | all 67 cases with a window | 65/67; failed: `camp.solo.people`, `camp.lan.purchase` | 11 reports, listed in summary 38a |
| 38a | `7e7a2e2a` | `--pr` (2091); 36 cases without a window | 4/4; 36/36, from a run that was stopped and has no final report | `c3f10b3f`; `82e6548e` |
| J | `5fe5ce2f` | `--pr` (2100); `camp.headless`; `.lan`; `survivors.headless`; six `lan-checks` | 4/4; 23/23; 3/3; 7/7; 6/6 | `e86b4a6f`; `96a93b9a`; `e004ac28`; `da97f61e`; `048bb015` |
| K | `27538724` | `--pr`, first run | 3/4: the frame budget test took 17.2 ms of 16 | `caca52ee` |
| K | `27538724` | `--pr`, second run (2121); `camp.headless`; `.lan`; self-tests | 4/4; 23/23; 3/3; 464/464 | `5d4c19f8`; `72a6c8c6`; `f6809dc6` |

**What this leaves open on the code of today:**

- No window case ran after `20a0b330`. Rows 38a, J and K changed drawn code after it. Both failed window cases have never been run again.
- `verification.rules` has no complete run at all.
- The asset cases, `survivors.packaged` and the `verification` and `gameplay-checks` groups ran only on older commits.

## Final pass

PENDING: filled by the orchestrator after the run

## Anti-patterns

| Finding | Weight |
| --- | --- |
| No TODO, FIXME, TBD or stub in the camp, sound, inventory and HUD folders, the building generator and the scenario drivers | none |
| Presentation values in client code, not in a configuration: notice 4000 ms (`CampAlarmWatch.cs` 14), quieter work in danger 0.4 and two shares (`SoundCamp.cs` 48, 55, 61), 10 s wait of the job list (`FoundationCampRoster.cs` 32). The plan says "every timing". They are no game rules | Info |
| Old words `unassignedPriority` and `eligible-unassigned-safe` in the configuration (U-04) | Info |

## Human verification

1. **Sounds by ear.** Bell, saw, workshop, digging.
2. **Bell line of a destroyed main building.** Never seen on a screen.
3. **Two computers.** Saw strokes and the loudness of the bell for a guest.
4. **40 people in a normal window.** Whether it feels smooth.
5. **40 people as the limit.** A decision of the creator (U-03).

## Gaps

No gap in the game was found by reading. Before the pull request is ready:

1. Merge `dev` (#48) first, else the final pass proves a commit that will not be merged. #48 changes how the trees of the clearings are drawn; this branch changes the draw order in the same class.
2. Commit the open planning files before the pass. The window cases refuse a tree with changes, and the review file must name the new commit (`tools/game-tests/check.cjs`, `codeReview`).
3. Run the 157 cases and fill "Final pass".
4. Correct the draft lines above, and add notes to U-07, U-10, `PROJECT.md` line 66 and `REQUIREMENTS.md` line 284.

**Not checked by reading:** whether pictures look right, the measured frame times, and whether the merge with `dev` or Phase 8 has conflicts. The fields `covered_files` and `covered_digest` are left out: the task summary is still to come and would make them stale. Write them after the final pass.
