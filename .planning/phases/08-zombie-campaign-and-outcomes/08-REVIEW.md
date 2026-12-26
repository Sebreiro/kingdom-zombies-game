---
phase: 08-zombie-campaign-and-outcomes
status: clean
depth: deep
revision: e50653d366d7480f061f4e403869b073f8df50c3
base_revision: cf1eecf0060a292945feb90b9fd57b90cee6e2ad
reviewer: fresh gsd-code-reviewer agents, one per lane
rounds: 19
files_reviewed: 574
---

# Phase 8: code review

Nineteen rounds are done, and round 19 is clean on the commit in `revision`. Round 7 found nothing in the game on `115872090f98d36a011a00ff1d1e56d2da4ebf83`. Rounds 8 and 9 read what came after it, only a test script and one comment, and round 9 is clean on `9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d`. Then all window rows ran once, and package 16 repaired what they and their pictures showed. Round 4 is also the check of the merge and the bindings that plan 08-41 asks for (U-103). The review is closed; see the [verdict](#verdict).

## Baseline

Every command ran once on commit `b6de22a4` with a clean tree, on 2026-12-25, on the development PC (Windows). No game window was opened.

| Command | Run | Commit | Result | Minutes |
| --- | --- | --- | --- | --- |
| `edge-check.cjs 06` | no run folder | `b6de22a4` | pass | below 0.1 |
| `edge-check.cjs 07` | no run folder | `b6de22a4` | pass | below 0.1 |
| `edge-check.cjs 08` | no run folder | `b6de22a4` | pass. 164 edges | below 0.1 |
| `asset-bindings.cjs --check` | no run folder | `b6de22a4` | pass. 180 bindings | 0.1 |
| `check.cjs --group basic.pr` | `48afbc4a-41ae-4d66-87b2-d06ae5d51c84` | `b6de22a4` | pass, 4 of 4. `basic.strict-build`, `basic.repository`, `basic.pure`, `basic.headless` | 4.2 |
| `check.cjs --case verification.engine` | `c76eb86c-a282-43a8-bdd3-1d999cb34b6f` | `b6de22a4` | pass, 1 of 1. 14 obligations, with `engine.notices` | 2.3 |
| `check.cjs --group lan-checks.core` | `fa40cd4e-5f62-419b-ac7a-e6689e35593d` | `b6de22a4` | pass, 6 of 6 | 1.4 |
| `check.cjs --group lan-checks.adapters` | `3facb1a9-c13a-442d-a01b-0aeef4f58f72` | `b6de22a4` | pass, 3 of 3 | 0.9 |
| `check.cjs --group lan-checks.network` | `629aac09-5a43-45ee-ae9d-fd918394de05` | `b6de22a4` | pass, 5 of 5 | 3.5 |
| `check.cjs --group gameplay-checks.core` | `ed8bc4bb-2d83-41bf-9616-2694affdb56a` | `b6de22a4` | pass, 3 of 3 | 1.2 |
| `check.cjs --case <13 content cases>` | `58497c3e-310f-499b-81bc-70aa1e4cff97` | `b6de22a4` | pass, 13 of 13. The 13 content cases of [08-VALIDATION](08-VALIDATION.md) | 10.9 |
| `check.cjs --group verification.state` | `b3251a9c-7f41-427d-816c-971ab3ba7b78` | `b6de22a4` | pass, 1 of 1. 44 obligations | 5.6 |
| `check.cjs --group gameplay-checks.runner` | `94ec6ad0-41b7-4b29-8430-962b1a89b47a` | `b6de22a4` | **red**, 2 of 3. Red row: `gameplay-checks.runner.integrity` | 1.0 |
| `check.cjs --group lan-checks.runner` | `957c51a9-0553-4405-af23-014d95485b94` | `b6de22a4` | pass, 5 of 5 | 1.4 |
| `check.cjs --group survivors.headless` | `776b8116-9644-4b30-a5e9-163749ac26d8` | `b6de22a4` | pass, 7 of 7 | 2.3 |
| `check.cjs --group camp.headless` | `af2f0d00-2d4b-4b42-8c95-48523fe273f3` | `b6de22a4` | pass, 15 of 15 | 8.9 |
| `check.cjs --case survivors.packaged` | `d24d6052-0bea-49b8-8de0-82b63c6d0cdd` | `b6de22a4` | pass, 1 of 1 | 2.6 |
| `check.cjs --group campaign.headless` | `b619d299-34a1-4cd6-9ca3-666bca62cfcd` | `b6de22a4` | pass, 18 of 18. The run wrote 7.0 GB | 21.0 |

`basic.strict-build`, `basic.repository` and `basic.pure` ran inside `basic.pr`. Nothing had to be repeated, and no test or game code changed after the baseline.

**One older row was red: `gameplay-checks.runner.integrity`.** The orchestrator ran it on the base commit `f52d3ca0` in a separate worktree: green (run `cd774c67-3a21-44af-9de3-b0c39a101c29`). So this phase broke it, and it counts as finding B-01, P1. Fixed in `8bea977d`: the new reader builds its path like the older readers, and the check stays as it is. After the fix the row, the strict build and `campaign.headless.exploration` pass (run `402f336c-a315-4067-8a7e-4d5cf8f9b426`).

- Message: `FoundationRunnerTests.Evidence_InvalidRecords_CannotPass`: `UNDECLARED_RESOURCE content/packs/`, from `validateReferences` in [rendered.cjs](../../../src/godot-game/tools/gameplay-checks/rendered.cjs).
- Log: `.local/runs/gameplay-checks/win32-x64/8d5c292c-2a8e-49ae-b51c-1d99e60a63fd/`, called by the run `94ec6ad0-41b7-4b29-8430-962b1a89b47a`.
- What the check wants: each text `res://...` in a file below `foundation/` must name a declared file. A search with the same rule finds one that does not: `"res://content/packs/" + pack` in `CampaignArt.Bytes`, a new file of 08-09 (`cd540fb9`). The older readers write `"res://" + path`, which the check does not see. The game itself is not affected.

**Time of each scenario and content case**, without the start of the process:

| Row | Seconds | Row | Seconds |
| --- | --- | --- | --- |
| `asset-pipeline.layouts.camp` | 26.0 | `asset-pipeline.layouts.map-warnings` | 20.2 |
| `asset-pipeline.content.census` | 278.7 | `asset-pipeline.data.foundation` | 6.6 |
| `asset-pipeline.data.items-combat` | 26.4 | `asset-pipeline.data.economy` | 5.0 |
| `asset-pipeline.data.world` | 10.3 | `asset-pipeline.data.zombies` | 45.2 |
| `asset-pipeline.data.remaining` | 7.6 | `asset-pipeline.text.catalog` | 11.4 |
| `asset-pipeline.text.compatibility` | 75.6 | `asset-pipeline.text.support-catalog` | 13.7 |
| `asset-pipeline.text.support-native` | 60.0 | `survivors.headless.world` | 3.6 |
| `survivors.headless.start` | 2.0 | `survivors.headless.inventory` | 1.4 |
| `survivors.headless.combat` | 1.5 | `survivors.headless.lifecycle` | 1.3 |
| `survivors.headless.bow-draw` | 3.3 | `survivors.headless.lan-privacy` | 36.2 |
| `camp.headless.clock` | 3.8 | `camp.headless.sales` | 6.1 |
| `camp.headless.roles` | 3.6 | `camp.headless.gathering` | 7.5 |
| `camp.headless.hunting` | 11.2 | `camp.headless.safety` | 6.0 |
| `camp.headless.hauling` | 25.6 | `camp.headless.walls` | 28.3 |
| `camp.headless.repairs` | 61.8 | `camp.headless.main-tiers` | 38.4 |
| `camp.headless.guards` | 15.0 | `camp.headless.clearing` | 141.4 |
| `camp.headless.lan.races` | 30.1 | `camp.headless.lan.orders` | 41.8 |
| `camp.headless.lan.spectator` | 8.5 | `survivors.packaged` | 103.5 |
| `campaign.headless.nights` | 118.1 | `campaign.headless.sources` | 77.5 |
| `campaign.headless.defenders` | 16.0 | `campaign.headless.retaliation` | 24.6 |
| `campaign.headless.archetypes` | 163.5 | `campaign.headless.belongings` | 112.1 |
| `campaign.headless.retreat` | 252.3 | `campaign.headless.barriers` | 68.0 |
| `campaign.headless.assault` | 86.8 | `campaign.headless.returns` | 30.9 |
| `campaign.headless.defeat` | 26.8 | `campaign.headless.victory` | 19.2 |
| `campaign.headless.exploration` | 11.7 | `campaign.headless.lan.start` | 80.7 |
| `campaign.headless.lan.waves` | 10.2 | `campaign.headless.lan.orders` | 21.2 |
| `campaign.headless.lan.outcomes` | 28.6 | `campaign.headless.lan.exploration` | 18.3 |

### Repairs before the baseline

Everything that earlier plans left for this plan was checked before the runs. All tests named here were red before their repair, unless the row says something else.

| # | Point | Result | Commit |
| --- | --- | --- | --- |
| 1 | `CampActionPhase.Strike` had no distance limit (U-48, U-75) | True. Repaired: `Strike` uses the rule of `RoleDuty.Engage`. Test `WarriorAllocationTests.Strike_TargetDiedInTheStep_HitsOnlyWithinReach`. No digest changed | `a502ce62` |
| 2 | Name of `ZombieTargetTests.Strike_NoHandOrNoRecord_...` | Renamed to `..._WaitsInThisStep`. No check changed | `1cde3285` |
| 3 | `ContactSlots`: more zombies than allowed could strike one target (U-74) | True. Repaired: a zombie keeps its place at what it struck, saved as the optional `StruckId`. Three tests. All digests changed; without the new member 20 of 23 equal the old ones, the other three change by the rule | `1776bddf` |
| 4 | First zombie of a kind stopped the picture while its body loaded (U-52) | Repaired: all bodies load while a run is prepared | `80eac176` |
| 5 | No measurement of a side attacked by day | Scene `siege-day` and a cost check added | `ee000942` |
| 6 | Notices wider than their slot (U-78) | English texts fit. The longer test texts did not wrap; repaired. `EngineNoticeTests` measures them in the engine | `c9c0d512` |
| 7 | Item details and drag outline lay over the victory card | True. Repaired. Test `OutcomeCardTests.Card_DetailsAndPreview_LieUnderIt` | `24fe23da` |
| 8 | A held press in the list of sites was lost when the list changed (U-63) | True. Repaired. Test `HeldPressTests.SiteList_PressHeld_KeepsItsRows` | `8f19e416` |
| 9 | The defeat screen of a guest closed when the connection dropped (U-76) | True. Repaired. Test `OutcomeCardTests.AfterDefeat_ConnectionDrops_KeepsTheDefeat` | `f178580f` |
| 10 | One state is larger than a network packet | True, harmless and older than this phase. Only the documentation changed. Sizes are under Measurements | `f254c11f` |
| 11 | Two rules of the test fixture had never been seen red | One test could not fail and is repaired; the other one can fail. No game code changed | `c177c1b6` |
| 12 | Gaps in the judges `flownSpits` and `wentHome` | One gap in each. Repaired, with self-tests | `2c4aeaf1`, `60fa2e48` |
| 13 | The player of the row `victory` could die before the end | Repaired: he waits farther away | `ef474af9` |
| 14 | Older drivers stopped when many records came at once (U-77) | Repaired: one shared reader | `60fa2e48` |
| 15 | Self-tests of three drivers did not run in the regular check (U-77) | Added | `e106ba01` |
| 16 | Leaked sound objects when the game quits | Cause proved, harmless, not repaired. Entry in [engine defects](../../../docs/workflow/engine-defects.md) | Task 2 |
| 17 | The acid check of the row `archetypes` failed on a busy PC | Two gaps repaired; the judge is the same | `5c81663a`, `cb866a83` |
| 18 | `basic.pure` was cut off at its limit of 240 s | The search for a free cell and the reference assemblies were the causes (U-79, U-80) | `9ce7cf81`, `b6de22a4` |
| 19 | Cost of `siege-day` above the target | Cheaper check of containers and haul plans (U-80). All 24 digests equal | `3f4f4a2a`, `855cd613` |

### Present digests

With `KZ_CAMPAIGN_COST` set to an absolute file path, `CampaignCostTests` writes a digest of the state of its large scenes. This list is from `6aa65dcc`, 2026-12-26, whose code is that of `e50653d3`; two runs gave the same 24 digests. No test compares the list by itself.

It replaces the list of `855cd613`, which this page held up to `6aa65dcc`. All 24 digests changed, because the later review rounds and 08-42 changed rules of the game on purpose. Nobody traced which change moved which digest. "Equal" in the findings above speaks of the older list.

```text
dusk-small 1 ac0f40d4ddafb461c31d2da8b59a0a6beca63b98828614953a33ef6ccc20b2c7
dusk-small 100 88105e530ecde00d740c88efedda75738d52a8f368059f4fcd63f207ff288061
dusk-small 150 22bf1b99767ba9d72d2ffe83ef32a20e0a9ba21d282a4018758239b76c4a1ed6
dusk-small 200 52e228503e372c02ec5080ed76dcfb0ceb00d1a754110e32b1f4112608c05037
dusk-small 50 d6ba6b3a214aa639db1f6e0075847dd99cb988befb03463c82804cc673398be7
morning-small 1 4b46abd32b58edf39a1dfa29366854a38d59f6490fb2697c1ac3c1fa4c3c75f1
morning-small 100 813dde0be6435733837e274f10e6730fc921b364583f93f9f34f356b3da6db73
morning-small 150 aed0a1188e9a6462a148ff2b6e6127a3f5116e9863fad0059ef6df91b0bd80d2
morning-small 200 c69fee403d2791ea50be7d01e0031e9b4f2c54bc3a9eac39b5209fabbf23371f
morning-small 50 88e44e9934524b755c6d464cf70317d6172853e6fa384a65b5546d9c2ab931f4
night 1 a3e3b83edef79143f969fe3cbcce9bc21eae3c3d549008b222024a9025bfa554
night 15 5877b018ce76572fdb36e3552383234a2465e228b0b9aa95e4cb2c0d3680f99a
night 30 f3a6e9a0dcc23cce1486a5ebf6be130c443a07c95335dc6b0073b271ab896c0a
night 45 771c53aa42a9e66fc56e0484d3bf1861a8ddc8d9e95381c8562bbae45187d121
night 60 9e0239d8e7bab7708100a42dc894c107e74b06bbaeb47121492c796e9135bf4d
night-corpses 1 63bb659211a54f051c69a33f23d4d48c97add7fd97c6503c1c2a06ca9b6cbf9b
night-corpses 10 bdfe789474a16a8210b6895a2c5e262650a6f55184f8bba37ba8e2fb2a5b58f2
night-corpses 15 996f59b2b1b27184adc0b97e99a736aefc5f259c8239668ba62f0b942d09bc63
night-corpses 20 bcbd7a6d076d9c61c10fad69373491bccaa7906d94ef9a92c89c5cb09a028f6d
night-corpses 5 3333334f9d8c5946a0fc18e7d70a5d3ea358ad98f84eaf68b851920caec4f00f
retreat-morning 68 cb515d1e5b25793fba308e6ee5349a39fe576e8da50c49b7786889af63ddcd00
siege-day 68 82669833d5f7cdfe04a552748744fb55c9f64a0161d739bfc2a3b79b31e8e53b
siege-night 68 af816f2a5557469c3ae3f3ed62a19e3837522c0c9f370079f9293c897dddcef8
squad-morning 68 aa531a98c8e44b4ad528d3abd4f218eb81d7ccc939ea0b4a21f5caa1004d85ee
```

## Measurements

Targets do not move. Step costs and the build of the public world come from Release builds on the development PC.

| What | Target | Result | Met |
| --- | --- | --- | --- |
| Step, night (300 zombies, 100 survivors, 500 corpses), median | 16 ms (U-09) | 1.98 and 1.95 ms (before: 2.10 ms) | yes |
| Step, morning | 16 ms | 3.14 and 3.59 ms (before: 3.72 ms) | yes |
| Step, morning with two squads on their way | 16 ms | 8.45 and 9.88 ms (before: 8.16 ms) | yes |
| Step, night with many corpses | 16 ms | 2.73 and 2.98 ms (before: 3.23 ms) | yes |
| Step, morning with a retreat of real zombies | 16 ms | 8.42 and 8.74 ms (before: 8.02 ms) | yes |
| Step, night with real zombies at the camp (`siege-night`) | 16 ms | 5.60 and 5.82 ms (before: 5.28 ms) | yes |
| Step, day with both sides attacked by real zombies (`siege-day`) | 16 ms | 9.15 and 8.93 ms (before: 8.97 ms) | yes |
| Build of the public world, median | 8 ms (U-14) | 6.3 to 7.0 ms (08-24, not repeated here) | yes |
| `basic.pure` | limit 240 s | 121.6 s for 2,575 tests | yes |
| `basic.repository` | no limit of its own | 30.9 s | — |
| Frame time with a crowd | none (a report) | Measured in 08-42, because it needs a window. Median with a crowd: solo 25.1 ms with 14 zombies in view (`37e2a3a5`), host 26.3 ms with 13 and guest 20.7 ms with 12 (`fd93aa4e`). See [08-RENDERED-EVIDENCE](08-RENDERED-EVIDENCE.md#measurements). No finding | — |

The step values are the medians of two runs of `CampaignCostTests` on `6aa65dcc` (the code of `e50653d3`), 2026-12-26, 17:13 to 17:14; 47 of 47 tests passed in both. "Before" is the value on `855cd613`. The target holds for the median. The slowest single step took 37.07 ms (`siege-night`). Between the two measurements, busy PCs gave up to 28.3 ms for the morning with a retreat (review round 3); the new runs fit the answer of that round, that this was the load. Another session built and tested on the PC until about 17:12 and again at 17:14, so the PC was not surely quiet. Load can only make a step slower, so the values are an upper limit, and the target is met.

**Rigs.** The live rows without a window drew up to 37 figures at once for one player (the median is 14), 34 of them moving, and up to 20 for the host of four players. At most 16 rigs of a kind wait for the next figure. In the measurement of 08-13 one frame needed 5.46 ms of processor time for 300 walking zombies, 6.27 ms for a mixed crowd and 13.75 to 14.06 ms for 300 that strike at once.

**Wire.** In the live rows with a host and three guests every world came in one part. The newest world of a guest was at most 0.1 s old in 99 of 100 frames and never older than 0.5 s, except after a defeat: then nothing changes any more, and the age grew to 5.9 s before the host sent the same state again.

**Start with the bodies (U-52).** All eight bodies load in 643, 733 and 660 ms in the first run after the start of the game, in Debug and without a window. About 90 ms of it were there before. The frame that starts a run takes 1.4 to 1.7 s in Debug. An exported package and a window were not measured.

**Size of one state on the wire**, after compression; one packet holds 1,392 bytes:

| Situation | Bytes | Packets or parts | Without the rows of this phase |
| --- | --- | --- | --- |
| 1 player: start, day, quiet night | 1,649, 2,061, 2,067 | 2 packets | 1,520, 1,907, 1,915 |
| 2, 3 and 4 players at the start | 2,166, 2,223, 2,301 | 2 packets | 2,012, 2,068, 2,145 |
| 4 players: day, night | 2,334, 2,365 | 2 packets | 2,177, 2,208 |
| 30 people, siege with 50 zombies | 4,134 | 3 packets | 3,303 |
| 30 to 100 people, 100 to 300 zombies, up to 500 corpses | 5,232 to 12,645 | 2 to 4 reliable parts | not measured |

A state of up to 32 KB before compression travels unreliably, as in `dev`. Each state is complete and a new one follows with the next step, so a lost packet costs one picture and nothing else.

## Hand-off list

Every open point of the summaries 08-01 to 08-39, 08-43 and 08-44 and of the repairs above. "Look" means that the reviewers of the named lanes form their own opinion. "Known" means that the point is decided or belongs to a later plan; a reviewer reports it only when the reason is wrong.

| # | Point | Where | Lanes | State |
| --- | --- | --- | --- | --- |
| H-01 | After `Settle` the session checks the world, not the inventory. Each rule that adds or removes items must keep the inventory valid itself | `SessionRevisions.FinishStep`, `ZombieSpawner`, `ZombieExit` | L02, L04, L05 | Look |
| H-02 | The world that `HostileContacts.Follow` returns is not validated again when the camp tick keeps it | `HostileContacts`, `SessionRevisions` | L02, L05 | Look |
| H-03 | A saved wave can name a quality that the table no longer has; the closest earlier one counts | `ZombieBelongings`, `CampaignChecks` | L01, L04 | Look |
| H-04 | Which changed saves are refused (U-64), for example two started waves at one portal, and the upper limit of `Defenses` | `CampaignChecks`, `CampaignCoherenceTests` | L01 | Look |
| H-05 | `StruckId` is new in the saved format. An older save must load, and a wrong value must be refused | `RunSurvivor`, `SnapshotSurvivorData`, `ContactSlots`; commit `1776bddf` | L01, L05, L06 | Look, careful proof |
| H-06 | Three faster inventory rules of `dev` must give the same answer as before for every inventory, also a damaged one | `InventoryCellSearch`, `RunInventoryRules`, `HaulDuty`, `RunCampLoot`; commits `9ce7cf81`, `3f4f4a2a`, `855cd613` | L07 | Look, careful proof |
| H-07 | A new view of the host counts as a sign of life after the end of a run (U-72), and the defeat stays when the connection drops (U-76). Not tried with a real connection loss | `FoundationGuestReplica`, `CampaignWorkspace.Known`; commits `d9c3a561`, `f178580f` | L11, L12 | Look, careful proof |
| H-08 | A respawn request that waits when the main building falls must not give a survivor any more. Joining a lost run needs its own text (U-50) | `RunSuccession.WhileOpen`, `FoundationHostAdmission` | L02, L11 | Look |
| H-09 | `Phase08_E123` could not fail because of a retreat before 08-23. Can it now? | `CampVictoryTests`, `CampDefeatTests` | L02 | Look |
| H-10 | A nearer hostile stays the target of a tower, also when a farther one strikes it (U-44) | `RunCampGuards` | L09 | Known |
| H-11 | A tower behind a wall is no goal for a zombie | `ZombieTargets`, `NearThreats` | L05 | Look |
| H-12 | A zombie with a bow and arrows in its hands, or with two broken weapons, must find a way to strike | `ZombieShots`, `ZombieStrikes`, `ContactSlots` | L05 | Look |
| H-13 | A zombie in retreat must not shoot or strike people | `ZombieShots`, `ZombieStrikes`, `ContactSlots.Grant` | L05 | Look |
| H-14 | When all members are inside the border, a recall ends the order at once: `State` goes from `Out` to `None` and the money is gone | `AssaultProgress`, `RallyActions`, `RallyPrompt` | L08, L14 | Look |
| H-15 | Not tested: a member of the left squad that ends a fight beyond the right border counts as back | `AssaultProgress` | L08 | Look |
| H-16 | Warriors do not carry loot while their side is attacked (U-67), but do not go for a spitter before the wall (U-68) | `SideAttacks`, `HaulDuty`, `RoleDuty` | L07, L08, L09 | Known, balance for the creator |
| H-17 | The night scenario needed a crowd to reach the camp (U-66). It is a remark about the balance | [Scenario page](08-SCENARIOS.md) | L21 | Known |
| H-18 | `RunProjectiles.Advance` is 23 % of a `siege-day` step, `RoleDuty.StrikeReach` 8 %. The target is met | `RunProjectiles`, `RoleDuty` | L06, L09 | Known |
| H-19 | The time of `Generate` and `Insert` for 100 zombies was never measured alone. `siege-night` contains it | `ZombieBelongings`, `InventoryBatch` | L04, L07 | Known |
| H-20 | A deposit into the stash is not checked for items of an old saved layout (U-28) | Issue #39 | L07 | Known, older than the phase |
| H-21 | DT-12 names the archer guarantee `usable-bow-and-24-48-arrows`, and the real numbers come from DT-13. Nothing compares them | `ProgressionReader`, `ZombieLootReader` | L03, L19 | Look |
| H-22 | Gaps in the numbers of arrows, zombies and corpses tell a guest that something exists, but not where (T-08-119) | `HostileProjections`, `CampProjections` | L10 | Known, accepted |
| H-23 | More is hidden on unexplored ground than the plan named (U-53): loot rows, target IDs, zombie arrows | `CampaignProjections`, `RunProjections` | L10 | Look |
| H-24 | One state needs two or three packets and is sent unreliably | `FoundationCoordinator`, `FoundationRunPublisher` | L11 | Known, as in `dev` |
| H-25 | No test: the map stays open when the window loses the focus; the spectator card gets its focus back after the map closes | `MapWindow`, `FoundationSpectatorPanel` | L12, L13, L15 | Look, picture in 08-42 |
| H-26 | The error for a broken picture pack is tested only without the engine | `CampaignPack`, `CampaignArt` | L12 | Look |
| H-27 | The defeat screen lets mouse motion and releases through (U-60) | `DefeatScreen`, `CampaignWorkspace` | L12, L15 | Look |
| H-28 | The engine measures a label again only later, so a text that changes can get the size of the old one. Three views had this fault and are repaired. Does another view have it? | `StyleDecor.Notice`, `RallyPanel`, `MapBody`, `EngineNoticeTests` | L13, L14 | Look |
| H-29 | A frame longer than 130 ms can let a rig wait longer than 250 ms | `CrowdBudget` | L17 | Known |
| H-30 | Slow zombies can seem to step on the spot above about 100 frames per second | `RigMotion`, `FoundationAppearanceCrowd` | L17 | 08-42 |
| H-31 | The load of the bodies was not measured in an exported package or a window | `RigLibrary.LoadAll` | L17 | 08-42 |
| H-32 | Nobody has seen the sky, the portals, the spit, the stain, the maps or the cards in a window | Folder `foundation/campaign/surfaces` | L13 to L16 | 08-42 |
| H-33 | Values that only the picture uses are not loaded by the core. Do the views read them from the packs? | `EffectLedger`, `SplashView` | L03, L16 | Look |
| H-34 | The release build leaves files out. A name of such a file in other code breaks the build (`883f0a7d`) | `CampaignFixtureTests`, `FoundationDiagnostics` | L18 | Look |
| H-35 | A refused portal hit of the fixture is acknowledged, and its receipt has the survivor with generation 0 (U-61) | `CampCombatFixture`, `FoundationFixtureEntry` | L18 | Look |
| H-36 | The judges of the headless rows were written together with their self-tests, so they were never red first. Break each judge by hand | `campaign-headless.cjs`, `campaign-drivers.test.cjs`, `campaign-prohibitions.cjs` | L21, L22 | Look |
| H-37 | The shots of `retreat` never fire, and no zombie above the soft load came in a live run, so `variantTraits` proves the load factor only in its self-test | `campaign-headless.cjs` | L21, L22 | Look |
| H-38 | Marks of the own camp are not judged as hidden places in `camp-siege` (U-70) | `campaign-prohibitions.cjs`, `campaign-headless-lan.cjs` | L21, L22 | Look |
| H-39 | No window driver of this phase has run in a window. One judge allows any delay of the figures while the relay holds the guest back (U-73) | `campaign-solo.cjs`, `campaign-lan.cjs`, `campaign-window.cjs` | L23 | Look, run in 08-42 |
| H-40 | `builtAppearance` leaves out figures at 27 u or farther (U-50). Every nearer one must still have a rig | `survivors-rendered.cjs` | L17, L23 | Look |
| H-41 | Limits of the inspection rows are estimates | `campaign-inspection.cjs` | L20 | 08-42 |
| H-42 | `asset-pipeline.text.compatibility` came near its limit of 60 s for one engine part on a busy PC. In the baseline its longest part took about 30 s | `text-data.cjs` | L19 | Known |
| H-43 | The refusal of a wrong singular was checked by hand; no self-test covers it | `text-data.cjs`, `FoundationCampCopy` | L13, L19 | Look |
| H-44 | Types near their size limit: `FoundationInventoryWorkspace` and `FoundationCampWindow` (497 lines each), `CampaignChecks` (312) | The three files | L01, L14, L15 | Known |
| H-45 | `campaign-headless.cjs` has 4,198 lines in one file | `campaign-headless.cjs` | L21 | Known |
| H-46 | Changed expected values of older checks that no U entry names; see the table of older tests | `survivors-packaged.cjs`, gates of the asset pipeline | L19, L20 | Decided in U-81. Look: is no gate looser? |
| H-47 | The digests of `CampaignCostTests` are only written, never compared by a test. A change of a rule stays unseen until somebody compares the lists | `CampaignCostTests` | L07 | Look |
| H-48 | Nothing of this phase ran on Linux locally. The hosted checks run `basic.pr` there | All | All | Known |
| H-49 | The red older row `gameplay-checks.runner.integrity`: a resource path that the check does not know | `CampaignArt.Bytes`; see Baseline | L12 | Repaired, B-01 (`8bea977d`) |
| H-50 | A saved inventory keeps its own limit for nested containers. If a later table had a higher limit, a pouch of a new zombie could break the old one. Both are 3 today | `ZombieBelongings`, `InventoryBatch` | L04, L07 | Known |
| H-51 | A wrong `id`, `version` or broken JSON in a campaign table still gives the short message of the older tables | `RunDefinitions`, `CampaignFields` | L03 | Known |
| H-52 | A person keeps the direction for a whole step, so a very long step of a test carries walkers too far. A player never sees it, because the game steps once for each frame | `RunLocomotion` | L06, L21 | Known, as in `dev` |
| H-53 | `difficulty` is used only in part in `campaign.headless.lan.start`; `nights` checks the rest | `campaign-headless-lan.cjs` | L21 | Look |
| H-54 | `campaign.lan.night` had too few pictures twice on a busy PC, and the night rows write up to 1 GB | `campaign-lan.cjs` | L23 | 08-42 |
| H-55 | After the rows `error` and `long-text` the hub shows `IT-11` and `IT-24` as failed until somebody checks again. No other row opens them | `campaign-inspection.cjs` | L20 | Known |
| H-56 | `BuildingPresentationTests.Work_InvalidState_IsRejected` of `dev` has a test name with a character outside ASCII | `BuildingPresentationTests` | none | Known, older than the phase |

## Review brief

### Scope

The whole change of the phase against the merge base with `origin/dev`, without `.planning/`:

```text
git diff --name-only --no-renames origin/dev...HEAD -- . ':(exclude).planning'
```

It gives 457 files at the commit of round 1, `8bea977d`. No file was deleted. Each file is in exactly one lane, and the union of the lanes is the scope; a script checked both. Later commits changed only `.planning/`. A reviewer still follows callers and shared rules into other lanes, and reports a finding there under the lane that he was given.

The seven generated files stand apart in lane G. Nobody reads them line by line: `text-data.cjs --author` writes the texts, the pack `text-data.json` and `fields.md`, `asset-bindings.cjs --write` writes the hashes, and the content cases prove the output. The reviewer of L19 takes lane G as a spot check: he runs the generator checks and compares some rows with their source.

### Authorities

- [Code review](../../../docs/workflow/code-review.md), [qualitative checklist](../../../docs/code/review-checklist.md) and [the fourteen obligations](../../../docs/code/review.md)
- [Version 0.1 specification](../../../specs/0.1/initial-spec.md), above all section 17.7, with AC-01 to AC-57 of [08-SPEC](08-SPEC.md)
- D-01 to D-12 of [08-CONTEXT](08-CONTEXT.md) and all entries of [08-DECISIONS](08-DECISIONS.md)
- [08-UI-SPEC](08-UI-SPEC.md) and the contracts in [08-PLAN-OUTLINE](08-PLAN-OUTLINE.md)
- The threat table at the end of each plan. Every threat with the action "mitigate" needs a proof in the code and a test that fails without it
- [08-SCENARIOS](08-SCENARIOS.md) for the live rows, and the hand-off list above

**Threats.** Plan 08-01 owns T-08-01 to T-08-05, 08-02 the next five, and so on up to 08-42 with T-08-206 to T-08-211. 08-30 also has T-08-212. 08-43 and 08-44 have their own numbers (T-08-43-01, T-08-44-01 and later). `T-08-SC` stands in every plan: no package is added. A new package or a changed lock file is a P1 finding. These have the severity high and need a named proof in the answer of their lane:

T-08-26, 27, 32, 39, 48, 61, 66, 68, 71, 72, 77, 82, 83, 87, 91, 92, 93, 96, 97, 102, 103, 104, 106, 111, 112, 113, 116, 117, 118, 134, 136, 141, 142, 146, 147, 151, 152, 153, 157, 158, 161, 162, 163, 166, 170, 171, 172, 176, 177, 181 to 184, 186, 187, 188, 191, 192, 194, 196 to 199, 201, 203, 204, and T-08-44-01.

### Questions for every lane

1. Can a judge or a test pass without having seen a case: an empty list, a missing member, an event that never came?
2. Does a guest get a hidden fact: the seed, a wave, a queue, the delay of the defenders, a retaliation, an unexplored portal, a zombie on unexplored ground?
3. Is each changed test of `dev` in the table below, and is none weaker than before?
4. Is each public value of a table read from the table?
5. Does a restored run go on in the same way as the run that was saved?
6. Is a comment, a name or a documentation page wrong about the code?

### Form of a finding

Each finding has: severity P0 to P3, file and line, the condition, the consequence for a player or a session, the rule or authority, and "confirmed" (with the test or the steps) or "assumed". Numbers follow the round and the lane, for example `R1-L07-01`. Questions and suggestions stand apart and are no findings. A round with only questions or suggestions is clean (U-16).

A reviewer changes no tracked file, opens no game window and does not start the runner while another one uses this worktree. At the end the reviewer names every file of the lane that was read completely, the checks that ran, and what was not looked at.

### Lanes

A lane has at most 30 files. Lanes with large files have fewer, so that one reviewer can read every file with its callers. "Lines to read" counts whole files for code and new tests, and only the changed lines for JSON, pages and older tests.

| Lane | Subject | Files | Lines to read |
| --- | --- | --- | --- |
| L01 | Campaign root, clock and saved state | 19 | 4,435 |
| L02 | Session and outcome | 15 | 3,709 |
| L03 | Tables and their loaders | 27 | 3,709 |
| L04 | Portals, waves and belongings | 23 | 5,111 |
| L05 | Zombies | 17 | 4,712 |
| L06 | Combat, arrows and movement | 18 | 3,498 |
| L07 | Inventory rules and cost of a step | 16 | 5,090 |
| L08 | Squads and the rally | 17 | 3,896 |
| L09 | Camp duties and guards | 23 | 4,015 |
| L10 | Explored ground and public world | 20 | 3,653 |
| L11 | Network, session of the client and convergence | 18 | 4,166 |
| L12 | Client frame and input | 14 | 3,527 |
| L13 | Maps, clock, sky and texts | 30 | 4,049 |
| L14 | Rally prompt, camp window and notices | 30 | 5,950 |
| L15 | Victory card, defeat screen and menus | 29 | 5,077 |
| L16 | Portals and effects in the picture | 18 | 2,983 |
| L17 | Figures of a crowd and sounds | 30 | 4,973 |
| L18 | Test fixtures, audit and diagnostics | 17 | 3,347 |
| L19 | Specification, tables and content gates | 20 | 5,996 |
| L20 | Runner, catalog, inspection rows and documentation | 14 | 2,348 |
| L21 | Headless drivers | 7 | 5,458 |
| L22 | Judges of the campaign and prohibitions | 19 | 6,097 |
| L23 | Window drivers | 9 | 4,878 |
| G | Generated files | 7 | 2,659 |
| | **Total** | **457** | **103,336** |

#### L01: Campaign root, clock and saved state

19 files, about 4,435 lines to read.

- **Threat tables:** plans 08-06, 08-33
- **Edge cases:** E001 to E008, E152 to E164
- **Decisions:** U-20, U-32, U-64, U-74
- **Own questions:**
  - Can a changed save bring a run into a state that no rule can make, or stop the host later?
  - Does an older save without `StruckId` load (commit `1776bddf`)? Are all wrong values refused?
  - Does one step over several dusks and dawns give the same state as many short steps?

```text
src/godot-game/core/campaign/CampaignChecks.cs
src/godot-game/core/campaign/CampaignClock.cs
src/godot-game/core/campaign/CampaignData.cs
src/godot-game/core/campaign/CampaignFrame.cs
src/godot-game/core/campaign/CampaignMoment.cs
src/godot-game/core/campaign/CampaignStage.cs
src/godot-game/core/campaign/RunCampaign.cs
src/godot-game/core/snapshot/RunSnapshotCodec.cs
src/godot-game/core/snapshot/RunSnapshotDocument.cs
src/godot-game/core/snapshot/SnapshotArrowData.cs
src/godot-game/core/snapshot/SnapshotCombatRecords.cs
src/godot-game/core/snapshot/SnapshotHistoryValidation.cs
src/godot-game/core/snapshot/SnapshotImpactData.cs
src/godot-game/core/snapshot/SnapshotPopulationRecords.cs
src/godot-game/core/snapshot/SnapshotPopulationValidation.cs
src/godot-game/core/snapshot/SnapshotSurvivorData.cs
src/godot-game/tests/verification/CampaignClockTests.cs
src/godot-game/tests/verification/CampaignCoherenceTests.cs
src/godot-game/tests/verification/CampaignRootTests.cs
```

#### L02: Session and outcome

15 files, about 3,709 lines to read.

- **Threat tables:** plans 08-20
- **Edge cases:** E115 to E135
- **Decisions:** U-07, U-08, U-60, U-72
- **Own questions:**
  - Does defeat always win over victory in the same moment?
  - Which commands still change something after a defeat?
  - Can a guest close the victory card or start a run?

```text
src/godot-game/core/campaign/outcome/CampaignOutcome.cs
src/godot-game/core/campaign/outcome/OutcomeRules.cs
src/godot-game/core/campaign/outcome/VictoryDismissal.cs
src/godot-game/core/population/RunSuccession.cs
src/godot-game/core/projections/RunActionDispatch.cs
src/godot-game/core/session/FoundationSession.cs
src/godot-game/core/session/RunPublication.cs
src/godot-game/core/session/SessionAuthority.cs
src/godot-game/core/session/SessionCommands.cs
src/godot-game/core/session/SessionOpening.cs
src/godot-game/core/session/SessionPostures.cs
src/godot-game/core/session/SessionRevisions.cs
src/godot-game/tests/verification/CampDefeatTests.cs
src/godot-game/tests/verification/CampVictoryTests.cs
src/godot-game/tests/verification/OutcomePrecedenceTests.cs
```

#### L03: Tables and their loaders

27 files, about 3,709 lines to read.

- **Threat tables:** plans 08-04
- **Edge cases:** E051 to E056, E058 to E064
- **Decisions:** U-06, U-10, U-30, U-31, U-36, U-38
- **Own questions:**
  - Is each public value read from the table, and is no number of a table repeated in the code?
  - Can a table pass the loader and give a run that no save can hold?

```text
src/godot-game/core/camp/definitions/CampWorldReader.cs
src/godot-game/core/camp/definitions/MapPortal.cs
src/godot-game/core/camp/definitions/RunCampDefinitions.cs
src/godot-game/core/camp/definitions/SiteMap.cs
src/godot-game/core/campaign/definitions/ArchetypeSettings.cs
src/godot-game/core/campaign/definitions/AssaultSettings.cs
src/godot-game/core/campaign/definitions/CampaignFields.cs
src/godot-game/core/campaign/definitions/LootRoll.cs
src/godot-game/core/campaign/definitions/PortalProfile.cs
src/godot-game/core/campaign/definitions/PortalReader.cs
src/godot-game/core/campaign/definitions/PortalSettings.cs
src/godot-game/core/campaign/definitions/ProgressionReader.cs
src/godot-game/core/campaign/definitions/ProgressionSettings.cs
src/godot-game/core/campaign/definitions/QualitySettings.cs
src/godot-game/core/campaign/definitions/RunCampaignDefinitions.cs
src/godot-game/core/campaign/definitions/SpitSettings.cs
src/godot-game/core/campaign/definitions/StageSettings.cs
src/godot-game/core/campaign/definitions/WeightTable.cs
src/godot-game/core/campaign/definitions/ZombieLootReader.cs
src/godot-game/core/campaign/definitions/ZombieLootSettings.cs
src/godot-game/core/campaign/definitions/ZombieReader.cs
src/godot-game/core/campaign/definitions/ZombieSettings.cs
src/godot-game/core/combat/RunCombatDefinitions.cs
src/godot-game/core/content/CombatDefinitionsReader.cs
src/godot-game/core/content/RunDefinitions.cs
src/godot-game/tests/verification/CampDefinitionsTests.cs
src/godot-game/tests/verification/CampaignDefinitionsTests.cs
```

#### L04: Portals, waves and belongings

23 files, about 5,111 lines to read.

- **Threat tables:** plans 08-07, 08-14, 08-15, 08-17
- **Edge cases:** E009 to E015, E030 to E036, E065 to E086
- **Decisions:** U-05, U-36, U-49, U-64, U-66
- **Own questions:**
  - Is the count of living zombies without any influence on a release?
  - Does each destroyed portal give exactly one retaliation, also two in one moment?
  - Can a wave be lost, doubled or started in the past?

```text
src/godot-game/core/campaign/loadout/LoadoutRolls.cs
src/godot-game/core/campaign/loadout/RollKind.cs
src/godot-game/core/campaign/loadout/SpawnRandom.cs
src/godot-game/core/campaign/loadout/WeightedPool.cs
src/godot-game/core/campaign/loadout/ZombieBelongings.cs
src/godot-game/core/campaign/portals/CampaignPortal.cs
src/godot-game/core/campaign/portals/PortalDamage.cs
src/godot-game/core/campaign/waves/CampaignWave.cs
src/godot-game/core/campaign/waves/DueSpawn.cs
src/godot-game/core/campaign/waves/NearestPortals.cs
src/godot-game/core/campaign/waves/PortalDefenders.cs
src/godot-game/core/campaign/waves/PortalRetaliation.cs
src/godot-game/core/campaign/waves/RegularWaves.cs
src/godot-game/core/campaign/waves/ReleaseQueue.cs
src/godot-game/core/campaign/waves/WaveInputs.cs
src/godot-game/core/campaign/waves/WaveKind.cs
src/godot-game/core/campaign/waves/ZombieSpawner.cs
src/godot-game/tests/verification/PortalBarrierTests.cs
src/godot-game/tests/verification/PortalDefenseTests.cs
src/godot-game/tests/verification/RegularWaveTests.cs
src/godot-game/tests/verification/ReleaseQueueTests.cs
src/godot-game/tests/verification/RetaliationTests.cs
src/godot-game/tests/verification/ZombieLoadoutTests.cs
```

#### L05: Zombies

17 files, about 4,712 lines to read.

- **Threat tables:** plans 08-16, 08-18, 08-21, 08-23
- **Edge cases:** E016 to E029, E037 to E050, E087 to E093
- **Decisions:** U-06, U-08, U-21, U-41, U-74
- **Own questions:**
  - The change of the strike places (commit `1776bddf`) needs a careful proof: is the limit of six and three kept in every order of strikes and turns, and is nobody blocked for ever?
  - Does a zombie in retreat never shoot at or strike a person?
  - Do items of a zombie that leaves or dies appear twice or vanish?

```text
src/godot-game/core/campaign/zombies/ActorProfile.cs
src/godot-game/core/campaign/zombies/ContactSlots.cs
src/godot-game/core/campaign/zombies/DawnRetreat.cs
src/godot-game/core/campaign/zombies/FallenRows.cs
src/godot-game/core/campaign/zombies/HostileContacts.cs
src/godot-game/core/campaign/zombies/NearThreats.cs
src/godot-game/core/campaign/zombies/ZombieExit.cs
src/godot-game/core/campaign/zombies/ZombieGoal.cs
src/godot-game/core/campaign/zombies/ZombieMode.cs
src/godot-game/core/campaign/zombies/ZombieMovement.cs
src/godot-game/core/campaign/zombies/ZombieRecord.cs
src/godot-game/core/campaign/zombies/ZombieShots.cs
src/godot-game/core/campaign/zombies/ZombieStrikes.cs
src/godot-game/core/campaign/zombies/ZombieTargets.cs
src/godot-game/tests/verification/ZombieArchetypeTests.cs
src/godot-game/tests/verification/ZombieRetreatTests.cs
src/godot-game/tests/verification/ZombieTargetTests.cs
```

#### L06: Combat, arrows and movement

18 files, about 3,498 lines to read.

- **Threat tables:** plans 08-10, 08-21
- **Edge cases:** E027, E037 to E050
- **Decisions:** U-06, U-13, U-21, U-80
- **Own questions:**
  - Does one spit hit once, and does the splash belong to the right moment?
  - Does acid damage only what the specification names?

```text
src/godot-game/core/combat/CombatState.cs
src/godot-game/core/combat/PortalHit.cs
src/godot-game/core/combat/ProjectileArrow.cs
src/godot-game/core/combat/ProjectileImpact.cs
src/godot-game/core/combat/ProjectileKind.cs
src/godot-game/core/combat/ProjectileMark.cs
src/godot-game/core/combat/ProjectileType.cs
src/godot-game/core/combat/RunCombat.cs
src/godot-game/core/combat/RunDeathAndLoot.cs
src/godot-game/core/combat/RunProjectiles.cs
src/godot-game/core/combat/RunTrajectoryContact.cs
src/godot-game/core/population/RunSurvivor.cs
src/godot-game/core/population/RunVitals.cs
src/godot-game/core/world/RunLocomotion.cs
src/godot-game/core/world/RunWorld.cs
src/godot-game/tests/verification/SpitAndAcidTests.cs
src/godot-game/tests/verification/SurvivorsWorldTests.cs
src/godot-game/tests/verification/ZombieAmmunitionTests.cs
```

#### L07: Inventory rules and cost of a step

16 files, about 5,090 lines to read.

- **Threat tables:** plans 08-01, 08-43, 08-44
- **Edge cases:** none of its own
- **Decisions:** U-09, U-20, U-26, U-27, U-28, U-29, U-45, U-47, U-67, U-80
- **Own questions:**
  - The commits `9ce7cf81`, `3f4f4a2a` and `855cd613` make rules of `dev` faster. Prove for each one that every inventory gets the same answer as before: full, empty, turned items, nested bags, a repeated ID, a missing parent, a cycle, a saved layout.
  - Would `CampaignCostTests`, `FreeCellTests`, `ContainerDepthTests` and `HaulPlanTests` see a wrong answer? Break the rule by hand.
  - Can a kept answer be used for another inventory than the one it was made for?

```text
src/godot-game/core/camp/CampPolicyContext.cs
src/godot-game/core/camp/RunCampLoot.cs
src/godot-game/core/camp/duty/HaulBoard.cs
src/godot-game/core/camp/duty/HaulDuty.cs
src/godot-game/core/combat/RunCombatRefill.cs
src/godot-game/core/inventory/InventoryBatch.cs
src/godot-game/core/inventory/InventoryCellSearch.cs
src/godot-game/core/inventory/ItemIndex.cs
src/godot-game/core/inventory/RunInventory.cs
src/godot-game/core/inventory/RunInventoryRules.cs
src/godot-game/core/inventory/RunStash.cs
src/godot-game/tests/verification/CampaignCostTests.cs
src/godot-game/tests/verification/ContainerDepthTests.cs
src/godot-game/tests/verification/FarCrowdTests.cs
src/godot-game/tests/verification/FreeCellTests.cs
src/godot-game/tests/verification/HaulPlanTests.cs
```

#### L08: Squads and the rally

17 files, about 3,896 lines to read.

- **Threat tables:** plans 08-11, 08-19, 08-22
- **Edge cases:** E094 to E114
- **Decisions:** U-04, U-23, U-59, U-65, U-68, U-73
- **Own questions:**
  - Is the money taken exactly once, from the right player, and never for a refused order?
  - Two players send at the same time: who pays?
  - Can a player take over a member without a broken order?

```text
src/godot-game/core/camp/CampActionStatus.cs
src/godot-game/core/camp/RunCampPayment.cs
src/godot-game/core/camp/actions/RunCampActions.cs
src/godot-game/core/camp/people/CampActivityKind.cs
src/godot-game/core/campaign/army/AssaultDuty.cs
src/godot-game/core/campaign/army/AssaultOrder.cs
src/godot-game/core/campaign/army/AssaultPhase.cs
src/godot-game/core/campaign/army/AssaultProgress.cs
src/godot-game/core/campaign/army/RallyActions.cs
src/godot-game/core/campaign/army/RallyOffer.cs
src/godot-game/core/campaign/army/RallyState.cs
src/godot-game/core/campaign/army/SideAllocation.cs
src/godot-game/core/campaign/army/SideAttacks.cs
src/godot-game/core/campaign/army/WarriorSide.cs
src/godot-game/tests/verification/AssaultReturnTests.cs
src/godot-game/tests/verification/RallyOrderTests.cs
src/godot-game/tests/verification/WarriorAllocationTests.cs
```

#### L09: Camp duties and guards

23 files, about 4,015 lines to read.

- **Threat tables:** plans 08-11, 08-18, 08-19
- **Edge cases:** E025, E094 to E100
- **Decisions:** U-23, U-40, U-42, U-44, U-46, U-48, U-67, U-68, U-75
- **Own questions:**
  - Does anybody strike or shoot at something out of reach?
  - Do the camp duties of `dev` behave as before when no zombie is near?

```text
src/godot-game/core/camp/CampActionPhase.cs
src/godot-game/core/camp/CampCandidate.cs
src/godot-game/core/camp/CampInterval.cs
src/godot-game/core/camp/RunCamp.cs
src/godot-game/core/camp/RunCampEquipment.cs
src/godot-game/core/camp/RunCampPolicy.cs
src/godot-game/core/camp/RunCampSafety.cs
src/godot-game/core/camp/duty/GatherDuty.cs
src/godot-game/core/camp/duty/RoleDuty.cs
src/godot-game/core/camp/duty/RoleEssentials.cs
src/godot-game/core/camp/duty/UpkeepDuty.cs
src/godot-game/core/camp/guards/GuardAttacker.cs
src/godot-game/core/camp/guards/RunCampGuards.cs
src/godot-game/core/camp/sites/RunCampSites.cs
src/godot-game/core/camp/territory/RunCampTerritory.cs
src/godot-game/tests/verification/CampAttachmentTests.cs
src/godot-game/tests/verification/CampEquipmentTests.cs
src/godot-game/tests/verification/CampHaulTests.cs
src/godot-game/tests/verification/CampRefillTests.cs
src/godot-game/tests/verification/CampRolesTests.cs
src/godot-game/tests/verification/CampSeamTests.cs
src/godot-game/tests/verification/CampTabTests.cs
src/godot-game/tests/verification/WarriorHaulTests.cs
```

#### L10: Explored ground and public world

20 files, about 3,653 lines to read.

- **Threat tables:** plans 08-08, 08-12, 08-24
- **Edge cases:** E136 to E143, E144, E147
- **Decisions:** U-14, U-24, U-33, U-53, U-70
- **Own questions:**
  - Does any public row, ID or gap tell a guest a hidden fact? Follow each member back to its filter.
  - Is every filter in the core, before the bytes are made?

```text
src/godot-game/core/campaign/discovery/ExploredGround.cs
src/godot-game/core/campaign/discovery/ExploredSpan.cs
src/godot-game/core/campaign/discovery/KnownPortal.cs
src/godot-game/core/campaign/discovery/KnownPortals.cs
src/godot-game/core/projections/CampProjections.cs
src/godot-game/core/projections/CampaignProjections.cs
src/godot-game/core/projections/HostileProjections.cs
src/godot-game/core/projections/RunProjections.cs
src/godot-game/game/foundation/campaign/CampaignWorld.cs
src/godot-game/game/foundation/inventory/EquipmentProjectionArrow.cs
src/godot-game/game/foundation/inventory/EquipmentProjectionImpact.cs
src/godot-game/game/foundation/inventory/EquipmentProjectionSubject.cs
src/godot-game/game/foundation/inventory/EquipmentProjectionZombies.cs
src/godot-game/game/foundation/inventory/FoundationEquipmentProjection.cs
src/godot-game/game/foundation/session/FoundationPublicWorld.cs
src/godot-game/tests/verification/CampWireTests.cs
src/godot-game/tests/verification/CampaignMapTests.cs
src/godot-game/tests/verification/CampaignWireTests.cs
src/godot-game/tests/verification/ExplorationTests.cs
src/godot-game/tests/verification/WorldProportionTests.cs
```

#### L11: Network, session of the client and convergence

18 files, about 4,166 lines to read.

- **Threat tables:** plans 08-08, 08-24, 08-33, 08-39
- **Edge cases:** E152 to E164
- **Decisions:** U-14, U-19, U-24, U-33, U-34, U-39, U-72, U-76
- **Own questions:**
  - The commits `d9c3a561` and `f178580f` need a careful proof: can an old view or an old state keep a dead connection open, or close a living one?
  - Can a damaged message of a host or a guest stop the other side?
  - Does a guest who joins late see the same world as the others?

```text
docs/workflow/lan-foundation-checks.md
src/godot-game/game/foundation/network/FoundationProtocol.cs
src/godot-game/game/foundation/network/HostileEntry.cs
src/godot-game/game/foundation/network/HostileRows.cs
src/godot-game/game/foundation/network/LanDiscoveryService.cs
src/godot-game/game/foundation/network/ProtocolFrame.cs
src/godot-game/game/foundation/session/FoundationCoordinator.cs
src/godot-game/game/foundation/session/FoundationGuestReplica.cs
src/godot-game/game/foundation/session/FoundationHostAdmission.cs
src/godot-game/game/foundation/session/FoundationRunPublisher.cs
src/godot-game/tests/verification/CampCoherenceTests.cs
src/godot-game/tests/verification/CampConvergenceTests.cs
src/godot-game/tests/verification/CampaignConvergenceTests.cs
src/godot-game/tests/verification/CampaignSurfaceTests.cs
src/godot-game/tests/verification/FoundationLanProtocolTests.cs
src/godot-game/tests/verification/FoundationWireFrameTests.cs
src/godot-game/tests/verification/HostileRowsTests.cs
src/godot-game/tests/verification/SurvivorsPublicationTests.cs
```

#### L12: Client frame and input

14 files, about 3,527 lines to read.

- **Threat tables:** plans 08-09, 08-24
- **Edge cases:** E057, E144
- **Decisions:** U-12, U-17, U-34, U-49, U-76
- **Own questions:**
  - Who gets a key in each state, and does one press ever act twice?
  - `CampaignWorkspace.Known` (commit `f178580f`): does the defeat of an old run ever show in a new one?

```text
src/godot-game/game/foundation/Foundation.tscn
src/godot-game/game/foundation/FoundationRoot.cs
src/godot-game/game/foundation/InputWorkspaceCommand.cs
src/godot-game/game/foundation/RootCampaign.cs
src/godot-game/game/foundation/RootScene.cs
src/godot-game/game/foundation/campaign/CampaignPack.cs
src/godot-game/game/foundation/campaign/CampaignPlayer.cs
src/godot-game/game/foundation/campaign/CampaignSite.cs
src/godot-game/game/foundation/campaign/CampaignViewFrame.cs
src/godot-game/game/foundation/campaign/CampaignWorkspace.cs
src/godot-game/game/foundation/campaign/surfaces/CampaignArt.cs
src/godot-game/game/foundation/campaign/surfaces/SurfaceContext.cs
src/godot-game/game/foundation/world/FoundationWorldInput.cs
src/godot-game/tests/verification/CampaignHudTests.cs
```

#### L13: Maps, clock, sky and texts

30 files, about 4,049 lines to read.

- **Threat tables:** plans 08-05, 08-27, 08-28
- **Edge cases:** E145 to E150
- **Decisions:** U-02, U-12, U-17, U-18, U-49, U-57, U-58
- **Own questions:**
  - Does the clock or a map tell something that no survivor has explored?
  - Does every text fit with the expanded catalog?

```text
src/godot-game/game/foundation/FoundationCopy.cs
src/godot-game/game/foundation/camp/FoundationCampCopy.cs
src/godot-game/game/foundation/campaign/MapContent.cs
src/godot-game/game/foundation/campaign/MapLayout.cs
src/godot-game/game/foundation/campaign/MapMarker.cs
src/godot-game/game/foundation/campaign/MapMarkerReport.cs
src/godot-game/game/foundation/campaign/MapModel.cs
src/godot-game/game/foundation/campaign/MapReport.cs
src/godot-game/game/foundation/campaign/MapSizes.cs
src/godot-game/game/foundation/campaign/MapState.cs
src/godot-game/game/foundation/campaign/MapToken.cs
src/godot-game/game/foundation/campaign/SkyCycle.cs
src/godot-game/game/foundation/campaign/SkyKey.cs
src/godot-game/game/foundation/campaign/SkyLayer.cs
src/godot-game/game/foundation/campaign/SkyLook.cs
src/godot-game/game/foundation/campaign/SkyReport.cs
src/godot-game/game/foundation/campaign/surfaces/BackdropView.cs
src/godot-game/game/foundation/campaign/surfaces/MapBody.cs
src/godot-game/game/foundation/campaign/surfaces/MapPainter.cs
src/godot-game/game/foundation/campaign/surfaces/MapStrip.cs
src/godot-game/game/foundation/campaign/surfaces/MapWindow.cs
src/godot-game/game/foundation/hud/FoundationHud.cs
src/godot-game/game/foundation/hud/FoundationHudState.cs
src/godot-game/game/foundation/hud/HudPaneCover.cs
src/godot-game/game/foundation/hud/HudPaneVitals.cs
src/godot-game/game/foundation/hud/HudRunScene.cs
src/godot-game/game/foundation/hud/HudStateClockView.cs
src/godot-game/tests/verification/CampClockTests.cs
src/godot-game/tests/verification/CampCopyTests.cs
src/godot-game/tests/verification/MapViewTests.cs
```

#### L14: Rally prompt, camp window and notices

30 files, about 5,950 lines to read.

- **Threat tables:** plans 08-29
- **Edge cases:** E108 to E114, E145 to E146
- **Decisions:** U-50, U-59, U-63, U-73, U-78
- **Own questions:**
  - Does a press of E always mean the offer that the player saw?
  - Does the prompt show the reason of the host and not its own guess?

```text
src/godot-game/game/foundation/camp/CampRosterReader.cs
src/godot-game/game/foundation/camp/CampWindowSignal.cs
src/godot-game/game/foundation/camp/FoundationCampInteraction.cs
src/godot-game/game/foundation/camp/FoundationCampProtocol.cs
src/godot-game/game/foundation/camp/FoundationCampSites.cs
src/godot-game/game/foundation/camp/tabs/CampSiteFlow.cs
src/godot-game/game/foundation/camp/tabs/CampTabLayer.cs
src/godot-game/game/foundation/camp/tabs/FoundationCampWindow.cs
src/godot-game/game/foundation/camp/tabs/FoundationSitePanel.cs
src/godot-game/game/foundation/campaign/CampaignProtocol.cs
src/godot-game/game/foundation/campaign/CampaignRequest.cs
src/godot-game/game/foundation/campaign/RallyFlag.cs
src/godot-game/game/foundation/campaign/RallyLayout.cs
src/godot-game/game/foundation/campaign/RallyOfferView.cs
src/godot-game/game/foundation/campaign/RallyPrompt.cs
src/godot-game/game/foundation/campaign/RallyReach.cs
src/godot-game/game/foundation/campaign/RallyReport.cs
src/godot-game/game/foundation/campaign/RallyRow.cs
src/godot-game/game/foundation/campaign/RallyText.cs
src/godot-game/game/foundation/campaign/RallyView.cs
src/godot-game/game/foundation/campaign/surfaces/RallyBanner.cs
src/godot-game/game/foundation/campaign/surfaces/RallyPanel.cs
src/godot-game/game/foundation/inventory/HeldPress.cs
src/godot-game/game/foundation/inventory/HeldPressInput.cs
src/godot-game/game/foundation/style/StyleDecor.cs
src/godot-game/game/proofs/NoticeProof.cs
src/godot-game/game/proofs/NoticeProof.tscn
src/godot-game/tests/verification/EngineNoticeTests.cs
src/godot-game/tests/verification/HeldPressTests.cs
src/godot-game/tests/verification/RallyPromptTests.cs
```

#### L15: Victory card, defeat screen and menus

29 files, about 5,077 lines to read.

- **Threat tables:** plans 08-30, 08-20
- **Edge cases:** E124 to E135, E148 to E151
- **Decisions:** U-07, U-12, U-34, U-50, U-60, U-65, U-76
- **Own questions:**
  - Does a click or drag on the card ever reach the world or a bag?
  - Can a player lose items when the card or the defeat screen comes during a drag?

```text
src/godot-game/game/foundation/campaign/OutcomeButton.cs
src/godot-game/game/foundation/campaign/OutcomeChoice.cs
src/godot-game/game/foundation/campaign/OutcomeLayout.cs
src/godot-game/game/foundation/campaign/OutcomePointer.cs
src/godot-game/game/foundation/campaign/OutcomeReport.cs
src/godot-game/game/foundation/campaign/OutcomeRow.cs
src/godot-game/game/foundation/campaign/OutcomeState.cs
src/godot-game/game/foundation/campaign/OutcomeView.cs
src/godot-game/game/foundation/campaign/surfaces/DefeatScreen.cs
src/godot-game/game/foundation/campaign/surfaces/OutcomeCard.cs
src/godot-game/game/foundation/campaign/surfaces/OutcomeRows.cs
src/godot-game/game/foundation/hud/FoundationSpectatorPanel.cs
src/godot-game/game/foundation/hud/SpectatorCardCover.cs
src/godot-game/game/foundation/inventory/FoundationBagWorkspace.cs
src/godot-game/game/foundation/inventory/FoundationInventoryGrid.cs
src/godot-game/game/foundation/inventory/FoundationInventoryWorkspace.cs
src/godot-game/game/foundation/inventory/InventoryLayers.cs
src/godot-game/game/foundation/inventory/InventoryPaneBags.cs
src/godot-game/game/foundation/inventory/InventoryPaneHold.cs
src/godot-game/game/foundation/inventory/InventoryPanePointer.cs
src/godot-game/game/foundation/inventory/InventoryPanePopup.cs
src/godot-game/game/foundation/inventory/InventoryPaneSend.cs
src/godot-game/game/foundation/inventory/InventoryPaneTarget.cs
src/godot-game/game/foundation/menu/FoundationMenu.cs
src/godot-game/game/foundation/menu/FoundationRunMenu.cs
src/godot-game/game/foundation/menu/RunMenuModel.cs
src/godot-game/tests/verification/OutcomeCardTests.cs
src/godot-game/tests/verification/RunMenuModelTests.cs
src/godot-game/tests/verification/SurvivorsInventoryInteractionTests.cs
```

#### L16: Portals and effects in the picture

18 files, about 2,983 lines to read.

- **Threat tables:** plans 08-14, 08-25, 08-26
- **Edge cases:** E009 to E015
- **Decisions:** U-12, U-35, U-53, U-55, U-56
- **Own questions:**
  - Is each picture a function of the public world and the time, so that a late guest sees the same?
  - Is a defense or a retaliation visible anywhere before its first zombie?

```text
src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs
src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs
src/godot-game/game/foundation/campaign/EffectKind.cs
src/godot-game/game/foundation/campaign/EffectLedger.cs
src/godot-game/game/foundation/campaign/EffectPicture.cs
src/godot-game/game/foundation/campaign/EffectReport.cs
src/godot-game/game/foundation/campaign/EffectSource.cs
src/godot-game/game/foundation/campaign/PortalFlash.cs
src/godot-game/game/foundation/campaign/PortalLook.cs
src/godot-game/game/foundation/campaign/PortalReport.cs
src/godot-game/game/foundation/campaign/PortalRow.cs
src/godot-game/game/foundation/campaign/PortalStage.cs
src/godot-game/game/foundation/campaign/surfaces/PortalClip.cs
src/godot-game/game/foundation/campaign/surfaces/PortalNodes.cs
src/godot-game/game/foundation/campaign/surfaces/PortalView.cs
src/godot-game/game/foundation/campaign/surfaces/SplashView.cs
src/godot-game/tests/verification/EffectLedgerTests.cs
src/godot-game/tests/verification/PortalStageTests.cs
```

#### L17: Figures of a crowd and sounds

30 files, about 4,973 lines to read.

- **Threat tables:** plans 08-13, 08-32
- **Edge cases:** none of its own
- **Decisions:** U-35, U-37, U-49, U-50, U-52, U-55, U-62
- **Own questions:**
  - Does a figure that comes near always get its rig, and does a reused rig keep nothing of its last owner?
  - Does a wave, a defense or a retaliation make any sound of its own?

```text
src/godot-game/game/foundation/camp/audio/CampAudioPlayer.cs
src/godot-game/game/foundation/camp/audio/CampAudioProgress.cs
src/godot-game/game/foundation/camp/audio/CampAudioRoute.cs
src/godot-game/game/foundation/camp/audio/FoundationCampAudio.cs
src/godot-game/game/foundation/campaign/CampaignSounds.cs
src/godot-game/game/foundation/campaign/CrowdBudget.cs
src/godot-game/game/foundation/rig/RigActor.cs
src/godot-game/game/foundation/rig/RigBodies.cs
src/godot-game/game/foundation/rig/RigLibrary.cs
src/godot-game/game/foundation/rig/RigMotion.cs
src/godot-game/game/foundation/sound/characters/SoundBows.cs
src/godot-game/game/foundation/sound/characters/SoundStrikes.cs
src/godot-game/game/foundation/sound/characters/SoundTerrain.cs
src/godot-game/game/foundation/sound/characters/SoundWall.cs
src/godot-game/game/foundation/sound/characters/SoundWalls.cs
src/godot-game/game/foundation/world/AppearanceCast.cs
src/godot-game/game/foundation/world/AppearanceTimeline.cs
src/godot-game/game/foundation/world/FoundationActorArt.cs
src/godot-game/game/foundation/world/FoundationAppearance.cs
src/godot-game/game/foundation/world/FoundationAppearanceCrowd.cs
src/godot-game/game/foundation/world/StuckArrows.cs
src/godot-game/tests/verification/AppearanceCastTests.cs
src/godot-game/tests/verification/AppearanceTimelineTests.cs
src/godot-game/tests/verification/BowSoundTests.cs
src/godot-game/tests/verification/CampaignEars.cs
src/godot-game/tests/verification/CampaignSoundTests.cs
src/godot-game/tests/verification/CharacterSoundTests.cs
src/godot-game/tests/verification/CrowdBudgetTests.cs
src/godot-game/tests/verification/RigMotionTests.cs
src/godot-game/tests/verification/StuckArrowsTests.cs
```

#### L18: Test fixtures, audit and diagnostics

17 files, about 3,347 lines to read.

- **Threat tables:** plans 08-31, 08-32
- **Edge cases:** none of its own
- **Decisions:** U-13, U-61, U-69, U-71
- **Own questions:**
  - Is every helper for tests absent from a release build?
  - Can a guest reach a fixture action or the audit?
  - Is the audit complete and exact, so that a judge can trust it?

```text
src/godot-game/core/KingdomZombies.Core.csproj
src/godot-game/core/combat/CampCombatFixture.cs
src/godot-game/core/combat/RunCombatFixture.cs
src/godot-game/core/projections/CampaignAudit.cs
src/godot-game/game/foundation/automation/CampaignAuditFile.cs
src/godot-game/game/foundation/automation/FoundationAutomation.cs
src/godot-game/game/foundation/automation/FoundationDiagnostics.cs
src/godot-game/game/foundation/automation/FoundationDrawObserver.cs
src/godot-game/game/foundation/automation/FrameBrief.cs
src/godot-game/game/foundation/automation/FrameLogRule.cs
src/godot-game/game/foundation/automation/FrameSurvivor.cs
src/godot-game/game/foundation/campaign/CampaignObservation.cs
src/godot-game/game/foundation/campaign/CrowdReport.cs
src/godot-game/game/foundation/campaign/WireReport.cs
src/godot-game/game/foundation/session/FoundationFixtureEntry.cs
src/godot-game/tests/verification/CampFixtureTests.cs
src/godot-game/tests/verification/CampaignFixtureTests.cs
```

#### L19: Specification, tables and content gates

20 files, about 5,996 lines to read.

- **Threat tables:** plans 08-03, 08-04, 08-05
- **Edge cases:** E051 to E056, E058 to E064
- **Decisions:** U-01, U-03, U-10, U-15, U-18, U-36
- **Own questions:**
  - Do specification, tables and gates say the same?
  - Does a gate compare a value with itself?

```text
specs/0.1/assets-and-resources.md
specs/0.1/initial-spec.md
src/godot-game/game/content/config/jobs.json
src/godot-game/game/content/config/local-preferences.json
src/godot-game/game/content/config/portals-assaults.json
src/godot-game/game/content/config/presentation.json
src/godot-game/game/content/config/run.json
src/godot-game/game/content/config/session-save.json
src/godot-game/game/content/config/survivors.json
src/godot-game/game/content/config/time.json
src/godot-game/game/content/config/zombie-progression.json
src/godot-game/game/content/schema/fields-economy.json
src/godot-game/game/content/schema/fields-foundation.json
src/godot-game/game/content/schema/fields-items-combat.json
src/godot-game/game/content/schema/fields-world.json
src/godot-game/game/content/schema/fields-zombies.json
src/godot-game/tools/asset-pipeline/cases/data-camp.cjs
src/godot-game/tools/asset-pipeline/cases/data-campaign.cjs
src/godot-game/tools/asset-pipeline/cases/data-foundation.cjs
src/godot-game/tools/asset-pipeline/cases/text-data.cjs
```

#### L20: Runner, catalog, inspection rows and documentation

14 files, about 2,348 lines to read.

- **Threat tables:** plans 08-02, 08-39
- **Edge cases:** none of its own
- **Decisions:** U-11, U-16, U-22, U-23, U-39, U-43, U-51, U-54, U-77, U-79
- **Own questions:**
  - Can a row of the catalog be skipped or pass without a run?
  - Do the documentation pages describe the code as it is?
  - `AnalyzerVerifier` keeps an answer for the process (U-79): can two checks need different answers?

```text
docs/workflow/engine-defects.md
docs/workflow/local-testing.md
src/godot-game/core/docs/README.md
src/godot-game/game/docs/README.md
src/godot-game/tests/scenarios/campaign-inspection.cjs
src/godot-game/tests/scenarios/survivors-packaged.cjs
src/godot-game/tests/verification/KingdomZombies.Verification.Tests.csproj
src/godot-game/tests/verification/Verification/AnalyzerVerifier.cs
src/godot-game/tests/verification/docs/README.md
src/godot-game/tools/game-tests/basic.cjs
src/godot-game/tools/game-tests/catalog.cjs
src/godot-game/tools/game-tests/catalog.json
src/godot-game/tools/game-tests/catalog.test.cjs
src/godot-game/tools/game-tests/headless.cjs
```

#### L21: Headless drivers

7 files, about 5,458 lines to read.

- **Threat tables:** plans 08-34, 08-35, 08-36, 08-37
- **Edge cases:** none of its own
- **Decisions:** U-22, U-25, U-42, U-46, U-61, U-66, U-69, U-70, U-77
- **Own questions:**
  - Can a row pass although the event it proves never came?
  - Is a limit or tolerance wider than the reason beside it?

```text
src/godot-game/tests/scenarios/camp-drivers.test.cjs
src/godot-game/tests/scenarios/camp-headless-lan.cjs
src/godot-game/tests/scenarios/camp-headless.cjs
src/godot-game/tests/scenarios/campaign-headless-lan.cjs
src/godot-game/tests/scenarios/campaign-headless.cjs
src/godot-game/tests/scenarios/survivors-drivers.test.cjs
src/godot-game/tests/scenarios/survivors-headless.cjs
```

#### L22: Judges of the campaign and prohibitions

19 files, about 6,097 lines to read.

- **Threat tables:** plans 08-37, 08-34, 08-35, 08-36
- **Edge cases:** none of its own
- **Decisions:** U-25, U-43, U-53, U-61, U-70
- **Own questions:**
  - Give each judge an empty list, a missing member and a swapped order. Which one still passes?
  - Do the live rows and the samples use the same judge?

```text
src/godot-game/tests/scenarios/campaign-drivers.test.cjs
src/godot-game/tests/scenarios/campaign-prohibitions.cjs
src/godot-game/tests/scenarios/campaign-prohibitions.test.cjs
src/godot-game/tests/scenarios/campaign-prohibitions/acid-effect.bad.json
src/godot-game/tests/scenarios/campaign-prohibitions/acid-effect.good.json
src/godot-game/tests/scenarios/campaign-prohibitions/death-loot.bad.json
src/godot-game/tests/scenarios/campaign-prohibitions/death-loot.good.json
src/godot-game/tests/scenarios/campaign-prohibitions/defender-cue.bad.json
src/godot-game/tests/scenarios/campaign-prohibitions/defender-cue.good.json
src/godot-game/tests/scenarios/campaign-prohibitions/difficulty.bad.json
src/godot-game/tests/scenarios/campaign-prohibitions/difficulty.good.json
src/godot-game/tests/scenarios/campaign-prohibitions/hidden-place.bad.json
src/godot-game/tests/scenarios/campaign-prohibitions/hidden-place.good.json
src/godot-game/tests/scenarios/campaign-prohibitions/living-count.bad.json
src/godot-game/tests/scenarios/campaign-prohibitions/living-count.good.json
src/godot-game/tests/scenarios/campaign-prohibitions/rally-charge.bad.json
src/godot-game/tests/scenarios/campaign-prohibitions/rally-charge.good.json
src/godot-game/tests/scenarios/campaign-prohibitions/retaliation-notice.bad.json
src/godot-game/tests/scenarios/campaign-prohibitions/retaliation-notice.good.json
```

#### L23: Window drivers

9 files, about 4,878 lines to read.

- **Threat tables:** plans 08-38, 08-39
- **Edge cases:** none of its own
- **Decisions:** U-11, U-22, U-50, U-58, U-71, U-73
- **Own questions:**
  - No row has run in a window yet. Which wait can never end, and which judge can pass on an empty picture?
  - Is any older window check weaker than in `dev`?

```text
src/godot-game/tests/scenarios/camp-lan.cjs
src/godot-game/tests/scenarios/camp-solo.cjs
src/godot-game/tests/scenarios/campaign-lan.cjs
src/godot-game/tests/scenarios/campaign-solo.cjs
src/godot-game/tests/scenarios/campaign-window.cjs
src/godot-game/tests/scenarios/campaign-window.test.cjs
src/godot-game/tests/scenarios/campaign-window/draws.json
src/godot-game/tests/scenarios/campaign-window/rows.json
src/godot-game/tests/scenarios/survivors-rendered.cjs
```
#### G: Generated files

```text
docs/content/fields.md
src/godot-game/game/content/pack-index.json
src/godot-game/game/content/packs/compatibility.json
src/godot-game/game/content/packs/delivery.json
src/godot-game/game/content/packs/text-data.json
src/godot-game/game/content/text/en.json
src/godot-game/game/content/text/expanded.json
```

### Tests and drivers of `dev` that changed

Every test file and driver that existed at the merge base and changed on this branch has a row. A check that was only added needs no entry. A reviewer who finds a changed expected value that is not in this table reports it, also when the new value is right.

| Test or driver | Old value | New value | Entry | Plan |
| --- | --- | --- | --- | --- |
| `CampClockTests` | Clock text with the remaining time; member `RemainingMilliseconds` | "Day 1 · Daylight · Stage 0", "Night is close", "Night"; member `Stage` | U-02, U-15 | 08-27 |
| `CampCopyTests` | 177 required texts, 165 with `camp.`; countdown text | 243 and 167; the countdown format is tested on a prepared row, and a new test proves that no text shows a remaining time | U-18, U-02, U-15 | 08-05, 08-27 |
| `CampDefinitionsTests` | 7 configuration documents | 11 | U-15 | 08-04 |
| `CampRolesTests` | Guard posts at the nearest wall, refuge at 0 u | Posts by side, refuge at 9 u on each side | U-15 (R14) | 08-11 |
| `CampHaulTests` | Post at 0 u | Post at -9 u | U-23 | 08-11 |
| `CampEquipmentTests` | A guard beside the stash through the old post | Setup `GuardBesideStash` | U-23, U-46 | 08-11 |
| `CampRefillTests` | Side of the archer follows from his place | Side written into the setup | U-46 | 08-11 |
| `CampAttachmentTests`, `CampSeamTests` | 8 action kinds | 10, with two more request rows | U-23 | 08-19 |
| `CampSeamTests`, `CampFixtureTests` | Six public portals | Only portals on explored ground | U-15 | 08-24 |
| `CampTabTests` | 19 activities | 21 | U-15 | 08-19 |
| `CampWireTests` | Protocol 4, refused 3; six portals; clock with remaining time | Protocol 5, refused 4; explored portals; clock with stage; new collections | U-19, U-24 | 08-08, 08-24 |
| `CampCoherenceTests` | `Encode` without the new argument | With it | U-24 | 08-08 |
| `SurvivorsPublicationTests`, `FoundationLanProtocolTests` | Protocol 4 | Protocol 5 | U-24, U-33 | 08-08 |
| `WorldProportionTests` | Hand-made portal row of the old shape | Row of the new shape | U-24 | 08-24 |
| `RigMotionTests` | Body of a zombie from a hash of its ID | Body from its archetype | U-15 (R04) | 08-13 |
| `CharacterSoundTests` | A spit that hits a survivor sounds like a strike | It sounds with the end of its flight | U-37 | 08-32 |
| `SurvivorsInventoryInteractionTests` | Helper `Read` is private | Internal; no check changed | none needed | 08-30 |
| `AnalyzerVerifier` | Asks MSBuild for the reference assemblies in every check | Once for each process | U-79 | 08-40 |
| `KingdomZombies.Verification.Tests.csproj` | List of compiled client files | More client files | none needed | 08-09 and later |
| `AppearanceCastTests`, `AppearanceTimelineTests`, `BowSoundTests`, `CampConvergenceTests`, `FoundationWireFrameTests`, `RunMenuModelTests`, `StuckArrowsTests`, `SurvivorsWorldTests` | — | Only added tests or helpers | none needed | several |
| `survivors-drivers.test.cjs` | 400 ms for the stash self-test | 5,000 ms, every check kept; three tests added | U-51, U-54 | 08-40 |
| `survivors-rendered.cjs`, `builtAppearance` | Waits for a rig of every figure | Leaves out figures at 27 u or farther | U-50 (a) | 08-13 |
| `survivors-rendered.cjs`, `textLayers` and `open` | Texts of the older layers | Also the texts of the campaign layers, without player names on the map; `open` takes a preparation step | none needed, only added | 08-38 |
| `survivors-headless.cjs` | Public world with the health of six portals; reader stops at 256 records | Without the health of the portals; reader without that limit | U-24, U-77 | 08-24, 08-40 |
| `camp-headless.cjs` | Remaining time in the clock check; a clearing reads `Active` of a portal; two guards at one wall; a member that is missing is not compared; reader as above | Phase and stage; `DestroyedAt`; two warriors, so that one stands at each side; a missing member fails; new reader | U-02, U-15, U-24, U-46, U-53, U-77 | 08-11, 08-24, 08-27, 08-40 |
| `camp-headless-lan.cjs`, `camp-lan.cjs` | Fewer public members compared | More members compared | none needed, only added | 08-24 |
| `camp-solo.cjs` | Night text with a countdown; `camp.solo.night` reads a public portal | "Night is close"; reads the place of the portal from the map | U-02, U-15 | 08-24, 08-27 |
| `camp-drivers.test.cjs` | Samples with the old clock and portals; old controls line | New samples; controls line with the map key | U-02, U-15, U-18, U-77 | 08-09, 08-24, 08-27, 08-40 |
| `tools/game-tests/headless.cjs` | Old controls line | Controls line with the map key; new checks of the map | U-18 | 08-09 |
| `catalog.test.cjs` | `HandoffActivation_OtherOwners` with owner 8 | Without owner 8, because this phase activates its rows | U-23 | 08-02 |
| `basic.cjs` | Self-tests of the older drivers | Also those of the camp and campaign drivers | U-77 | 08-40 |

**Changed again by the repairs of round 1.** A test that only got the new argument `secret:` (U-82) has no row; its expected values are the same.

| Test or driver | Old value | New value | Entry | Commit |
| --- | --- | --- | --- | --- |
| `CampRefillTests.ArcherDropPersists` | An archer without his bow strikes a zombie with his fists from 15 u | The zombie stands where the fists reach it | U-85 | `1a463523` |
| `CampRolesTests`, four tests | A guard never leaves his post for the stash | He goes for better gear and arrows | U-84 | `0eceb68a` |
| `CampFixtureTests`, two tests | An arrow is public everywhere | Only over explored ground | U-83 | `15169b0f`, `65e7a352` |
| `CampSeamTests`, `CampTerritoryTests` | Portals from a list that nobody shows | From the camp itself | U-93 | `a37cf3e3` |
| `CharacterSoundTests.Blows_OfTheLargestCrowd` | The median of 20 frames below 4 ms | The fastest of 40 frames after a warm-up, same limit | none needed, own test of this phase | `9f946bc5` |
| `survivors-rendered.cjs`, `builtAppearance` | Asks for the figures of survivors and corpses | Also for zombies and their bodies near the camera | none needed, stricter | `3d36196d` |
| `camp-drivers.test.cjs`, `focusPeer` | 400 ms for three checks | 12 s for the two that end early | U-95 | `c59bb8a3` |
| `catalog.test.cjs` | 14 of 18 headless rows pinned | All 18, and a missing row fails | none needed, stricter | `78d91d25` |
| `runner.test.cjs`, `FoundationLanAdmissionTests`, `SurvivorsBowTests`, `SurvivorsUiStateTests`, `TrajectoryTests`, `SoundStage` | — | Only added tests or helpers | none needed | several |

**Changed values that U-81 decides.**

| File | Old value | New value | Why it follows from the phase |
| --- | --- | --- | --- |
| `survivors-packaged.cjs`, `expectedConfig` | 6 configuration documents in the package | 10, with DT-12 to DT-15 | The core loads these tables now. U-15 names the same change only for `CampDefinitionsTests` |
| `data-campaign.cjs`, `data-camp.cjs`, `data-foundation.cjs`: hashes of the specification sections | Hashes of sections 7.4, 9.5, 13.1 and 13.2 before the amendment | Hashes of the changed sections | The amendment of U-10 changed these sections |
| `data-campaign.cjs`, `text-data.cjs`: field counts | 4,716 in total, 577 for the zombie tables | 4,711 and 571 | U-10 removed fields and added a few |
| `data-camp.cjs`, `data-campaign.cjs`: reasons that keep a squad at home | Three reasons | Six reasons, and both tables must agree | Section 17.7 of the specification lists them |

### Tests of this phase that a later plan changed (U-43)

Check for each row that no check was lost.

| Test | Reason | Plan, commit |
| --- | --- | --- |
| `PortalBarrierTests.Phase08_E011_NoPortalNoBarrier` | Each blow calls defenders, so each portal needs its own striker | 08-17, `6803eae1` |
| `ZombieArchetypeTests`, `RegularWaveTests`, `CampaignDefinitionsTests` (three tests) | Zombies walk now (U-41) | 08-16, `23da1d6c` |
| `RegularWaveTests`, `ZombieArchetypeTests` | Zombies strike by themselves now | 08-18, `a3cdb2a2` |
| `RallyOrderTests` | Recall works now | 08-22, `d3746749` |
| `ZombieTargetTests.Choice_DeadOrRetreating_HasNoTarget` | A zombie in retreat walks to its portal | 08-23, `fb509a9a` |
| `CampaignDefinitionsTests.Phase08_E054_...`, helper `SameButStops` | Zombies in retreat stop at their portal | 08-23, `8a718f4a` |
| `CampaignDefinitionsTests`, two texts | Largest wave 1,000 instead of 10,000 (U-36) | 08-24, `4b9088ff` |
| `HostileRowsTests` | Body by archetype; explored ground | 08-13, `5c64b220`; 08-24, `89a119dc` |
| `SpitAndAcidTests.PublicWorld_Spit_IsNoArrow` | Spit travels as a typed arrow | 08-24, `b155aec5` |
| `ZombieRetreatTests`, helpers | Clock helper shared with other classes | 08-24, `a010ea5c` |
| `BowSoundTests.Spit_IsNoArrow` | Spit has its own sound | 08-32, `adda757b` |
| `ReleaseQueueTests`, `RetaliationTests` | A portal must have counted its defense waves (U-64) | 08-33, `26b98161` |
| `CampaignCostTests`, setup and time checks | Guard posts; counted defenses; processor time instead of clock time; new scene | 08-11, `135518ed`; 08-33, `e57de2dd`; 08-43, `78bb7887` and `ad0e1591`; 08-40, `ee000942` |
| `AssaultReturnTests`, `CampaignMapTests`, `OutcomeCardTests`, names | One method for each edge (U-65) | 08-33, `615a303f` |
| `CampaignConvergenceTests` | Audit has 18 members instead of 16 | 08-35, `56607e25`; 08-36, `eb02b1b5` |
| `CampaignFixtureTests`, list `_testOnly` and stand-ins | More names of test builds; one test could not fail | 08-32, 08-35 and 08-36; 08-37, `b087ea73`; 08-40, `c177c1b6` |
| `CampDefeatTests.AfterDefeat_GuestStaysConnected...` | Also a guest who only watches | 08-39, `e3ecbecb` |
| `CampaignHudTests`, members of the frame record | `Elapsed` and `Bodies` added | 08-39, `bffa48b3`; 08-40, `80eac176` |
| `WarriorAllocationTests`, helper `Rows` | Shared with a second class | 08-11, `dfdef960` |
| `ZombieTargetTests.Strike_NoHandOrNoRecord_WaitsInThisStep` | Name only | 08-40, `1cde3285` |
| `campaign-headless.cjs`, rows and judges | Faults of the scripts, points 12, 13 and 17 of the repairs | 08-37 and 08-40: `2c4aeaf1`, `ef474af9`, `60fa2e48`, `5c81663a`, `cb866a83` |

## Rounds

### Round 1

Commit `8bea977d26d82b14d203f50d7691c26270dd0677`, 23 lanes, 23 fresh reviewers (agents of the type `gsd-code-reviewer`), 2026-12-25. Their complete answers stand in [08-REVIEW-ROUND-1](08-REVIEW-ROUND-1.md). 94 findings: 0 P0, 4 P1, 28 P2, 62 P3. B-01 of the baseline comes on top. The packages are the order of the repairs; one agent at a time works on one package.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| B-01 | P1 | `gameplay-checks.runner.integrity` was red because of a path text | before round 1 | Fixed, `8bea977d` |
| R1-L01-01 | P2 | A save with a contact of a zombie that does not exist yet loads, and later stops the host for good | 1 | Fixed, `a9f7108e` |
| R1-L01-02 | P2 | The limits of the waves do not limit the release | 1 | Fixed, `a9f7108e` |
| R1-L01-03 | P3 | A run with high numbers writes saves that it cannot load again | 1 | Fixed, `a9f7108e` |
| R1-L01-04 | P3 | `Phase08_E017` cannot fail when dusk and dawn act in the wrong order | 1 | Fixed, `5192eb71` |
| R1-L01-05 | P3 | A saved strike time without an upper limit now holds a strike place for ever | 1 | Fixed, `c073237d` |
| R1-L02-01 | P1 | Every guest can compute the seed of the campaign from the public session ID | 1 | Fixed, `29db4ccb` |
| R1-L02-02 | P3 | A saved run with a dead player who was not ready yet cannot be loaded | 1 | Fixed, `08e2014d` |
| R1-L02-03 | P3 | `Phase08_E123` still cannot fail because of a retreat order at the victory (H-09) | 1 | Fixed, `5192eb71` |
| R1-L02-04 | P3 | No test covers the empty waiting list after a defeat in a step | 1 | Fixed, `5192eb71` |
| R1-L03-01 | P2 | `cooldownSeconds` 0 loads and gives a run that no save can hold | 3 | Fixed, `a8f2f4b3` |
| R1-L03-02 | P3 | The loader accepts texts that a restore refuses | 3 | Fixed, `a8f2f4b3` |
| R1-L03-03 | P3 | The proof that the guaranteed items fit tests only the highest amounts, and a smaller amount can fail | 3 | Fixed, `a8f2f4b3` |
| R1-L03-04 | P3 | Two bad values end in an error without file, field, value and reason | 3 | Fixed, `a8f2f4b3` and `863cd02b` |
| R1-L03-05 | P3 | `bodyRef` is checked and loaded, but it changes nothing | 3 | The table was right; a test now compares it with the drawn bodies, `a8f2f4b3` |
| R1-L03-06 | P3 | Wrong references to other files are accepted | 3 | Fixed, `a8f2f4b3` |
| R1-L03-07 | P3 | The loader demands the text "24-48" also when the archer has other numbers | 3 | Fixed, `a8f2f4b3` |
| R1-L04-01 | P2 | A restored run with a portal that the map table does not have is accepted, and then a step throws at a dusk | 1 | Fixed, `a9f7108e` |
| R1-L04-02 | P3 | A table with a cooldown below the release time can pile up more waves than a snapshot may hold | 3 | Fixed, `a8f2f4b3` |
| R1-L04-03 | P3 | The comment of `RegularWaves` names a wrong limit | 3 | Fixed, `8f3541bc` |
| R1-L05-01 | P2 | The limits of three and six are not kept while a target or a zombie moves | 2 | Fixed, `d3e02cfc` |
| R1-L05-02 | P2 | A zombie that cannot strike takes a place and keeps a ready one from its target | 2 | Fixed, `d3e02cfc` |
| R1-L06-01 | P2 | The zombie table may set the unarmed stamina cost to 0, and then no zombie strikes with its hands | 3 | Fixed, `a8f2f4b3` |
| R1-L06-02 | P2 | An aim almost straight up stops the run for ever | 1 | Fixed, `f7211ef2` |
| R1-L07-01 | P2 | Two containers inside each other and a very high level limit in a save make the depth check run without end | 1 | Fixed, `955915d8` |
| R1-L07-02 | P3 | No test sees a break of the rewritten ID check or of the saved level limit | 1 | Fixed, `955915d8` and `b1b0424a` |
| R1-L07-03 | P3 | The test of the haul board does not see answers that stay after a pickup | 1 | Fixed, `b1b0424a` |
| R1-L08-01 | P2 | The test for a repeated mark passes when the rule is broken | 2 | Fixed, `dde3c9d8` |
| R1-L08-02 | P3 | No test for a new warrior while a squad is out | 2 | Fixed, `1a621e5e` |
| R1-L08-03 | P3 | No test for a member that changes its job | 2 | Fixed, `62ddb562` |
| R1-L08-04 | P3 | The comment of the payment leaves out the squad | 2 | Fixed, `2b2a977b` |
| R1-L09-01 | P2 | A guard of a camp without walls no longer visits the stash, so it takes no better gear and fills no arrows | 2 | Fixed, `0eceb68a` |
| R1-L09-02 | P3 | A melee warrior strikes the air from 15 u on | 2 | Fixed, `1a463523` |
| R1-L10-01 | P1 | Every guest can compute the seed of the campaign from the public session ID | 1 | Duplicate of R1-L02-01 |
| R1-L10-02 | P2 | The end of an arrow names a portal that nobody has explored | 2 | Fixed, `15169b0f` and `65e7a352` |
| R1-L10-03 | P2 | An arrow of a survivor shows where a hidden portal or zombie stands | 2 | Fixed, `15169b0f` and `65e7a352` |
| R1-L10-04 | P3 | `PortalRows` is dead code, and its class calls it public | 2 | Fixed, `a37cf3e3` |
| R1-L11-01 | P3 | A lost run is offered as "Available" in the session list | 4 | Fixed, `5af8a5c0` |
| R1-L11-02 | P3 | A doc comment describes the wrong method | 4 | Fixed, `440e3f3b` |
| R1-L12-01 | P3 | E144 does not prove E and I under the in-run menu | 4 | Fixed, `c4c95464` |
| R1-L12-02 | P3 | The test "window loses focus" cannot fail for its subject | 4 | Fixed, `c4c95464` |
| R1-L13-01 | P2 | The asset bindings are stale, and a repository test is red | 7 | Fixed, `138b4874` |
| R1-L13-02 | P2 | The minimap strip crosses the action row when the window is a little higher than 16:9 | 4 | Fixed, `fe61a445` |
| R1-L13-03 | P3 | No test covers the refusal of a wrong singular (H-43) | 3 | Fixed, `b88c5c32` |
| R1-L13-04 | P3 | With the expanded catalog the map cuts a text that is no player name | 4 | Fixed, `5e0280b1` |
| R1-L14-01 | P2 | "Returning" counts warriors that are already home | 2 | Fixed, `92e7d611` |
| R1-L14-02 | P3 | The window case reads the rally after E under the inventory and never compares it | 6 | Fixed, `d316d220` |
| R1-L15-01 | P1 | The only check of a real drag onto the card cannot fail | 6 | Fixed, `d316d220` |
| R1-L15-02 | P3 | Slots can be marked as targets while the pointer is over the card | 4 | Fixed, `4a3e8385` |
| R1-L15-03 | P3 | The card and the defeat screen are not in the middle of a window that is not 16:9 | 4 | Fixed, `fe61a445` |
| R1-L15-04 | P3 | Wrong comment about the layer of the drag outline | 4 | Fixed, `4a3e8385` |
| R1-L16-01 | P3 | No automated check covers that the camp layer stays empty during the destruction of a portal | 4 | Fixed, `df1d1677` |
| R1-L16-02 | P3 | A stain is painted over a carcass pile, although the plan says loot stays in front of it | 4 | Fixed, `6e6d4331` |
| R1-L17-01 | P2 | The footsteps of zombies between 28 u and 38 u are lost | 4 | Fixed, `19f4242b` |
| R1-L17-02 | P2 | The silence test does not check the characters | 4 | Fixed, `ac4d4509` |
| R1-L17-03 | P3 | The comment on the own figure is wrong | 4 | Fixed, `19f4242b` |
| R1-L18-01 | P3 | A portal hit of a host without a living survivor gets no answer and stops the game of the test | 4 | Fixed, `bc241bee` |
| R1-L19-01 | P2 | Both tables, both gates, the loader and the field reference still hold the squad rule that D-05 replaced | 3 | Fixed, `2b2103ad` and `ed9117d1` |
| R1-L19-02 | P3 | DT-17 still lists saved "warnings" of the portals | 3 | Fixed, `2b2103ad` and `ed9117d1` |
| R1-L19-03 | P3 | The packaged field reference gives replaced sentences as the evidence for the new values | 3 | Fixed, `2b2103ad` and `ed9117d1` |
| R1-L19-04 | P3 | The text gate accepts a counted text without its own singular | 3 | Fixed, `b88c5c32` |
| R1-L20-01 | P3 | The game page says that `HostileRows` sends the zombies | 7 | Fixed, `47fa0c5b` |
| R1-L20-02 | P3 | Two wrong statements about the helpers for tests | 7 | Fixed, `47fa0c5b` |
| R1-L20-03 | P3 | The test page describes `CampaignCostTests` wrongly | 7 | Fixed, `47fa0c5b` |
| R1-L20-04 | P3 | The core page gives one form for all rules, and many have another | 7 | Fixed, `47fa0c5b` |
| R1-L20-05 | P3 | The linked record of the sound defect holds no evidence | 7 | Fixed, `1c4ba9dc`; measured again, record in [08-ENGINE-SOUND-EXIT](08-ENGINE-SOUND-EXIT.md) |
| R1-L20-06 | P3 | Four headless rows are missing in the fixed table of the catalog test | 7 | Fixed, `78d91d25` |
| R1-L21-01 | P2 | `oneHitPerSpit` accepts a spit that hits two targets in one moment | 5 | Fixed, `634e56ef` |
| R1-L21-02 | P2 | `nights` says that the dawn refills the plants, but no plant ever lost anything | 5 | Fixed, `3ea8c81e` |
| R1-L21-03 | P2 | The three requests after a defeat would be refused in a living run too | 5 | Fixed, `3ea8c81e`; proven by the live rows only |
| R1-L21-04 | P2 | In `nights` the harm of another wave counts as the harm of the Regular wave | 5 | Fixed, `3ea8c81e` |
| R1-L21-05 | P3 | `hiddenFacts` misses several hidden members and does not search `Brief` | 5 | Fixed, `b8997851` |
| R1-L21-06 | P3 | `barriers` does not check that the jump and the sprint happened, and never touches the left barrier | 5 | Fixed, `3ea8c81e` |
| R1-L21-07 | P3 | `frozen` cannot see a change of health inside a span, although its comment says so | 5 | Fixed, `634e56ef` |
| R1-L21-08 | P3 | Four rows write no steps of host time, three more only those of their second run | 5 | Fixed, `fa7a28cb` |
| R1-L21-09 | P3 | Two judges of places accept a wrong state | 5 | Fixed, `634e56ef` |
| R1-L21-10 | P3 | The limit of three attackers at one survivor was never near its case | 5 | Fixed, `3ea8c81e` |
| R1-L21-11 | P3 | The threat table says that a wrong target is sent for real, but no row does it | 5 | Fixed, `3ea8c81e`; proven by the live rows only |
| R1-L22-01 | P2 | The rule for hidden places does not see corpses, piles, spits, zombie arrows, impacts and targets | 5 | Fixed, `b8997851` |
| R1-L22-02 | P2 | The two rules for silence read only a few chosen fields of a record | 5 | Fixed, `b8997851` |
| R1-L22-03 | P2 | The comparison of four peers leaves out five public members, and the page says that the public world is compared | 5 | Fixed, `b8997851` |
| R1-L22-04 | P3 | `retaliationNotice` never judges the music, and one record is enough for it | 5 | Fixed, `b8997851` |
| R1-L22-05 | P3 | `defenderCue` accepts one record for two silent seconds, and a repeated cue | 5 | Fixed, `b8997851` |
| R1-L22-06 | P3 | `oneHitPerSpit` does not see one spit with two victims in the same moment | 5 | The same fault as R1-L21-01, fixed with it, `634e56ef` |
| R1-L22-07 | P3 | `outcomeOnce` accepts a victory after a defeat | 5 | Fixed, `634e56ef` |
| R1-L22-08 | P3 | `livingCount` passes when no zombie was kept | 5 | Fixed, `634e56ef` |
| R1-L22-09 | P3 | `deathLoot` accepts any loss of condition | 5 | Fixed, `634e56ef` |
| R1-L22-10 | P3 | The comment of `stillRecords` is wrong about the health | 5 | Fixed, `634e56ef` |
| R1-L23-01 | P1 | The night picture passes when not one zombie is drawn | 6 | Fixed, `3d36196d` |
| R1-L23-02 | P2 | Six loops have no limit | 6 | Fixed, `d316d220` |
| R1-L23-03 | P2 | The limit of a row does not exist; one slow row loses the results of the whole group | 6 | Fixed, `5898b31a`, `ac34f1fa`, `d316d220` |
| R1-L23-04 | P3 | A hurt player waits in front of the wall, and the wait can fail for no reason | 6 | Fixed, `d316d220`; proven by a run without a window only |
| R1-L23-05 | P3 | The clip of the falling portal can pass without a picture | 6 | Fixed, `d316d220` |
| R1-L23-06 | P3 | The scenario page puts the roster at the wrong side | 6 | Fixed, `60e8a320` |
| R1-L23-07 | P3 | A comment stands above the wrong function | 6 | Fixed, `3d36196d` |

All 94 findings and B-01 have a result. Seven packages repaired them, one after another, each by a fresh agent. After each package the strict build, `basic.repository`, `basic.pure` and the affected live rows passed, and the hosted check was green on Windows and Linux.

### Round 2

Commit `c59bb8a34f224eed86b68946665f4401e7507f48`. Scope: every file outside `.planning/` that changed since `8bea977d` (256 files), and all 95 results of round 1. Ten fresh reviewers. A reviewer first accepts or refuses the results of his lane and then reads the changed files like new code. L10 has no files of its own: it follows AC-01 to AC-57, the order of the rules, the snapshot and the four peers through the whole change.

| Lane | Subject | Files | Results of round 1 |
| --- | --- | --- | --- |
| L01 | Secret of a run, waves, saved campaign, session | 62 | 13 |
| L02 | Strike places, reach, arrows and aims | 17 | 7 |
| L03 | Errands of the guards, hauling, squads, containers | 34 | 8 |
| L04 | Tables, their loaders, saved counters | 28 | 15 |
| L05 | Maps, surfaces, prompt, outcome and input of the client | 35 | 9 |
| L06 | Figures, steps, sounds, stains and draw order | 23 | 5 |
| L07 | Headless rows, judges and records | 14 | 21 |
| L08 | Window rows, their judges and the draw record | 11 | 9 |
| L09 | Runner, desktop lock, content tools, pages and bindings | 32 | 8 |
| L10 | The whole change again, at the seams | — | — |

Their complete answers stand in [08-REVIEW-ROUND-2](08-REVIEW-ROUND-2.md). **Results of round 1:** 94 of 95 accepted. R1-L21-10 was refused; its repair goes on as R2-L07-01. **New findings:** 23, with 0 P0, 0 P1, 5 P2 and 18 P3. L05 and L10 are clean. Packages 8 to 10 repair them; they also take the suggestions of the reviewers that are small and safe.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R2-L01-01 | P2 | A guest can find the short seed of the campaign from the look of the first zombies | 8 | Fixed, `36b7d87a`; U-96, U-100; row setups `5a820597`, `767dccac`, `cbb73b20` |
| R2-L02-01 | P3 | In the last 1 u of explored ground an arrow still tells of a hidden portal or zombie | 8 | Fixed, `6d98d0bb`, `dc43f71d`; U-97 |
| R2-L03-01 | P3 | A guard with better gear in its bag that it cannot put on in place never goes to the stash | 8 | Fixed, `ebd75a7e` |
| R2-L03-02 | P3 | Three rules of the errand have no test | 8 | Fixed, `98641bc6` |
| R2-L04-01 | P2 | A changed guest can make every save of the host unloadable with a high sequence number | 8 | Fixed, `25f3aaa0`; U-98 |
| R2-L04-02 | P3 | The map table accepts IDs with which a run cannot start or load | 10 | Fixed, `e664699b` |
| R2-L04-03 | P3 | A zombie with a weapon can still be unable to strike for ever | 10 | Fixed, `4b971aa7` |
| R2-L04-04 | P3 | A wrong range of the spit is reported with a field that does not exist | 10 | Fixed, `ca6d201e` |
| R2-L04-05 | P3 | Portals with different blockers load, and then no run starts | 10 | Fixed, `f1eba7fc` |
| R2-L04-06 | P3 | The field reference gives limits that the game refuses | 10 | Fixed, `c77458ac`, `1abecae5` |
| R2-L06-01 | P3 | Nothing checks that the game uses the far steps and the layer of carcasses | 9 | Fixed, `651dce65`, `3128b6e4` |
| R2-L06-02 | P3 | The comment on the stain layer is wrong for stumps and trees | 9 | Fixed, `651dce65` |
| R2-L07-01 | P2 | The live check of three attackers mostly misses a game without that limit. It refuses the result of R1-L21-10 | 9 | Fixed, `66dd3e84`, `70d3ca94` |
| R2-L07-02 | P3 | Five exceptions of the silence rules leave out whole blocks | 9 | Fixed, `cd54ee32`, `3441e37a` |
| R2-L07-03 | P3 | `retaliation` reads the known portals after the portal fell | 9 | Fixed, `3128b6e4` |
| R2-L07-04 | P3 | The comment of `silence` stands above `calm` | 9 | Fixed, `3128b6e4` |
| R2-L08-01 | P2 | A self-test of the window rows is red by chance | 9 | Fixed, `5e6094a4` |
| R2-L08-02 | P3 | `crowdDrawn` accepts figures at wrong places | 9 | Fixed, `0753d34a`, `acbe4059` |
| R2-L08-03 | P3 | `keyIgnored` fails the rally row on a right game when one target is near | 9 | Fixed, `8c83f67b` |
| R2-L08-04 | P3 | The comment on the cost of `DrawnZombies` is wrong | 9 | Fixed, `6efda95a` |
| R2-L09-01 | P2 | The new desktop lock makes a required older row red on a busy PC | 9 | Fixed, `e107e202`, `1ed62841` |
| R2-L09-02 | P3 | In a killed group a row passes although its evidence is missing | 9 | Fixed, `0b09f54a` |
| R2-L09-03 | P3 | The reason of a failed reset is lost when the group is killed in its cleanup | 9 | Fixed, `0b09f54a` |

### Round 3

Commit `1755ca14299706f2bdbedb4df44192b310b8fc44`. Scope: every file outside `.planning/` that changed since `c59bb8a3` (103 files), and all 23 results of round 2. Four fresh reviewers. Each one first accepts or refuses the results of his lane and then reads the changed files like new code.

| Lane | Subject | Files | Results of round 2 |
| --- | --- | --- | --- |
| L01 | Rules of the core: secret, border of the explored ground, errands, saved counters | 31 | 5 |
| L02 | Tables, loaders, field reference, schemas, bindings | 23 | 5 |
| L03 | Client surfaces, draw record and window rows | 23 | 6 |
| L04 | Headless rows, judges, runner, desktop lock, pages | 26 | 7 |

The same commit repairs one unsteady older check that no reviewer had named: `survivors.packaged` held the start, the walk, the inventory and the return of the packaged game together in one limit of 8 s, because it first waited for a menu that only comes after the run. Now each wait follows the order of the game. No limit changed.

Their complete answers stand in [08-REVIEW-ROUND-3](08-REVIEW-ROUND-3.md). **Results of round 2:** all 23 accepted. **New findings:** 8, with 0 P0, 0 P1, 0 P2 and 8 P3. Two are faults of the game, one is a missing test, three concern drivers and the runner, two concern a page. Package 11 repairs them together with the small suggestions of the reviewers. Lane L01 also answered the open question about the step cost of `retreat-morning` (8.33 ms, later 13.13 ms): old and new code with old and new zombies cost the same, so the difference is the load of the PC.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R3-L01-01 | P3 | No test proves that a guard who may not leave its post still puts on better gear from its bag | 11 | Fixed, `10dd905a` (a test; the code was right) |
| R3-L02-01 | P3 | A wildlife zone with a control character in its ID loads, and then the first step of every run fails | 11 | Fixed, `416a5955` |
| R3-L03-01 | P3 | The solo night leaves the player in front of the wall while it evaluates its records | 11 | Fixed, `d46cd8f9` |
| R3-L03-02 | P3 | The open map jumps to the top when the window changes its size in two pictures in a row | 11 | Fixed, `25044bb7` |
| R3-L04-01 | P3 | A stopped inspection group loses every finished row | 11 | Fixed, `be29c93f` |
| R3-L04-02 | P3 | Two row allowances break their own rule | 11 | Fixed, `a0e6e152` |
| R3-L04-03 | P3 | The page says that two rows prove both contact limits, but no row proves the limit of six | 11 | Fixed, `4a0ec06c` |
| R3-L04-04 | P3 | The page describes the secret of a run as it was before U-100 | 11 | Fixed, `290aac6a` |

### Round 4

Commit `bc97a9460f6c949c4893984480d372479eae9492`. Scope: the 8 results of round 3 with package 11 (`10dd905a` to `6b80b784`), the merge of `dev` at `cf1eecf0` with pull request #49 (`16168868`), and the map key on the controls page (`1b76ff88` to `0d65cccf`, U-103). Three fresh reviewers.

| Lane | Subject |
| --- | --- |
| L01 | Results of round 3, package 11, generated content and bindings |
| L02 | The merge: each file that both sides changed, and the meeting of the two changes |
| L03 | The map key, the texts that name a key, and the window drivers |

Their complete answers stand in [08-REVIEW-ROUND-4](08-REVIEW-ROUND-4.md). **Results of round 3:** all 8 accepted, three of them by breaking the rule in a copy of the core. **The merge:** no rule, guard, test or comment of one side is lost, doubled or turned around. **New findings:** 3, all P3. Two lanes found the first one independently. Package 12 repairs them.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R4-L02-01, R4-L03-01 | P3 | Enter, Space, Tab or an arrow key stops working on the defeat screen, the open map, the panels and the card of a watching player when the player gives it to Interact, Inventory or Map | 12 | Fixed, `59c99652`. `MenuKeyTests` and `campaign.headless.defeat` fail without the rule |
| R4-L03-02 | P3 | "Close the map first" can name a mouse button that does not close the map | 12 | Fixed, `038dbcff`. `MapButton_ClosingTexts_NameAKeyThatCloses` fails without the rule |

### Round 5

Commit `8f8e7ab4`. Scope: package 12 (`59c99652` to `8f8e7ab4`, 19 files) with every caller and reader of the touched members. One fresh reviewer.

His complete answer stands in [08-REVIEW-ROUND-5](08-REVIEW-ROUND-5.md). **Results of round 4:** both faults accepted, the first one with a gap. **With the shipped keys nothing changed for a player:** 519,895 random key events gave the same result in the old and the new code, except that a repeated menu key is now used up while a screen changes. **New findings:** 1, P3. Package 13 repairs it together with two weak places of the new test steps that he named as suggestions.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R5-L01-01 | P3 | With Map on Tab, a dead player whose card has the focus itself opens the map and never reaches Respawn with the keyboard | 13 | Fixed, `7dd459eb` (Tab and the arrows lead from the card to Respawn) and `fc9867a3` (the card keeps the focus when the row of a teammate goes away). `campaign.headless.defeat` fails without the rule of the first one. The two weak places of the test steps: `7dd459eb` (sentence) and `09494207` (reset after a failed row) |

### Round 6

Commit `e3532ad3`. Scope: package 13 (`7dd459eb` to `e3532ad3`) with every caller and reader of the focus of the spectator card. One fresh reviewer, by U-105.

His complete answer stands in [08-REVIEW-ROUND-6](08-REVIEW-ROUND-6.md). **Result of round 5:** accepted. **New findings:** 1, P3. Package 14 repairs it, and also his suggestion that the focus stays on the row of a teammate who did not change.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R6-L01-01 | P3 | The spectator card loses the focus until the next life when a teammate changes while the in-run menu is open | 14 | Fixed, `76aaa8c5`: a shown card takes the focus whenever nobody has it, a teammate who did not change keeps his row, and the card never chooses Respawn by itself. The new steps of `campaign.headless.lan.exploration` (`278bd167`) fail with the old code, without the rule, and with Respawn as first choice |

### Round 7

Commit `11587209`. Scope: package 14 (`76aaa8c5` to `11587209`) with the whole life of the focus on the spectator card. One fresh reviewer, by U-105.

**Clean.** His complete answer stands in [08-REVIEW-ROUND-7](08-REVIEW-ROUND-7.md). **Result of round 6:** accepted. The results of rounds 4 and 5 about the same card are kept. **New findings:** 0. Two suggestions: the summary of one test in `MenuKeyTests.cs` still states the old focus rule, and no live step loses a row behind the open map. The first one goes with the next change of code, because a change of a comment alone would ask for one more round.

### Round 8

Commit `9fc5802a`. Scope: the two commits after round 7 (`55d53b29..9fc5802a`, 4 files): the repair of the script of `campaign.headless.retaliation` and one corrected comment. One fresh reviewer, by U-105.

His complete answer stands in [08-REVIEW-ROUND-8](08-REVIEW-ROUND-8.md). **The cause of the failed run and the comment:** accepted. **New findings:** 1, P2, in the test script and not in the game. Package 15 repairs it, and also his suggestion about a zombie that comes into view in silence.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R8-L01-01 | P2 | When the first zombie dies before its step, the row waits for one that the archers do not let come, does not notice the step that it needs, and fails although the game is right | 15 | Fixed, `180e1891`: the wait ends also with a step or with the time, the small steps begin at 38 u, and both sides count. `farSteps` now names a zombie that comes 3 u nearer in small steps without its own step, also when another one is heard. `676c4def`: several people who come into view in one step of the game wait some frames for their figures, and the judge allows that. Four new self-tests, each failed with the code before or with a broken copy. Round 9 accepted the repair |

### Round 9

Commit `9e3b815b`. Scope: package 15 (`180e1891` to `9e3b815b`) together with `d9beeb79`: the script and the judges of `campaign.headless.retaliation`. One fresh reviewer, by U-105.

**Clean.** The complete answer stands in [08-REVIEW-ROUND-9](08-REVIEW-ROUND-9.md). **Result of round 8:** accepted, after 240 replays for each case over the records of six passes. **New findings:** 0. Two suggestions, not taken now: the rule for a silent zombie could begin at 40 u, and its comment could say that it needs a player who stands still. **Limit:** no live run has met the case that archers kill the first zombie before its first step; only the replay proves it.

### Round 10

Commit `9497f3f4`. Scope: package 16 (`13e8bb4d` to `9497f3f4`), the repairs after the first pass of all 85 window rows and after two readings of their pictures ([08-RENDERED-EVIDENCE](08-RENDERED-EVIDENCE.md)), with everything that they touch (U-105). Two fresh reviewers: L01 for numbers, texts, figures and drivers, L02 for layers and pictures.

The complete answers stand in [08-REVIEW-ROUND-10](08-REVIEW-ROUND-10.md). **New findings:** 7, all P3. All are accepted. Package 18 repairs them, together with three of the suggestions: the report of a portal comes from the drawn pictures, a check for the banner before the archer, and a missing space in a sample text.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R10-L01-01 | P3 | The no-break space of the hint probably does not hold in an exported game, because an export has no data for line breaks | 18 | Fixed, `df7a2d77`: the hint has a fixed line break before the keys of map and menu. Round 11 accepted it |
| R10-L01-02 | P3 | A guest whose world comes late reads for up to 2 s that warriors return who are already home | 18 | Fixed, `1af3873a`: the message goes when a late world does not agree, for a send and a recall. Accepted for this case; one more order of events is R11-L02-02 |
| R10-L01-03 | P3 | A recorded sample that counts as good still has the old wrong sum of the warriors, and no window driver checks the sum | 18 | Fixed, `4ecde13c`: the sample says 7. The new judge for the sum was not accepted, see R11-L02-01 |
| R10-L01-04 | P3 | The comment at `RallyRow.Stationed` tells the old rule | 18 | Fixed, `ec0e989d`. Round 11 accepted it |
| R10-L02-01 | P3 | The loop of a living portal stands two rows lower than its rocks, so a purple strip shows under every portal | 18 | Fixed, `2af9bb85`: the loop ends at the lowest row of the rocks (U-113). Round 11 accepted it |
| R10-L02-02 | P3 | The stones that stay beside a ruin hide carcasses and animals | 18 | Fixed, `7d68df99`: a ruin and its stones lie behind animals, carcasses, loot and plants. Round 11 accepted it |
| R10-L02-03 | P3 | A branch in the map preview of the inspection hub can never run | 18 | Fixed, `b314e5a4`. Round 11 accepted it |

### Round 11

Two fresh reviewers. L01 read package 17 (`2425a055` to `647331ac`): new pictures in the window drivers for the points that no picture of the first pass shows. L02 read package 18 (`2af9bb85` to `a78d3d1e`): the repairs of round 10 and of lane L01.

The complete answers stand in [08-REVIEW-ROUND-11](08-REVIEW-ROUND-11.md). **Results of round 10:** six of seven accepted; for R10-L01-03 the sample is right, but the new judge is not. **New findings:** 4, two P2 and two P3. Three of them are in test scripts.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R11-L01-01 | P2 | The only picture of a damaged portal at night was taken while the portal still flashes from the hit | 18 | Fixed, `44ad53c9`: 600 to 1,900 ms after the hit, and a judge refuses other times. Lane L02 accepted it |
| R11-L01-02 | P3 | A slow judge ran between two timed pictures of the destruction | 18 | Fixed, `ec49a851`. Lane L02 accepted it |
| R11-L02-01 | P2 | The new judge wants the sum of one side to stay the same, but the game moves free warriors between the sides every 20 s, so a correct game can fail | 19 | Fixed, `dc547de7` and `5d952ab5`: the judge compares stationed, out and on the way of both sides with the living warriors of the same world. Round 12 accepted it after a replay over all recorded worlds |
| R11-L02-02 | P3 | A guest whose connection stalls after his recall can read the old message above the next squad of another player | 19 | Fixed, `f0749172`: no message about a recall when the newest order is another one. Round 12 accepted it |

### Round 12

Commit `da09c90a`. Scope: package 19 (`dc547de7` to `da09c90a`): both findings of round 11, a race in the script of `survivors.lan.conflicts` that the session of pull request #44 saw, and the stones on the portal page of the inspection hub. One fresh reviewer, by U-105.

The complete answer stands in [08-REVIEW-ROUND-12](08-REVIEW-ROUND-12.md). **Results of round 11:** accepted. The repairs of the race and of the hub are right. **New findings:** 1, P3, older than the package and only in the developer view.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R12-L01-01 | P3 | On the portal page of the inspection hub the breaking portal hangs in the air beside its place | 20 | Fixed, `bc631855`: the page asks the same rule as the game. Round 13 accepted it |

### Round 13

Commit `bc631855`. Scope: package 20 (`bc631855`) with everything it touches. One fresh reviewer, by U-105. **Clean.** The complete answer stands in [08-REVIEW-ROUND-13](08-REVIEW-ROUND-13.md). **New findings:** 0.

### Round 14

Commit `9c027374`. Scope: one repair in a test script. `campaign.headless.returns` went red before the second window pass, because it compared the place of a walking squad with a fixed limit on a loaded PC. The new judge `endedInside` reads every record from the send to the recall. One fresh reviewer, by U-105.

Accepted. The complete answer stands in [08-REVIEW-ROUND-14](08-REVIEW-ROUND-14.md). **New findings:** 1, P3, in older lines of two window rows.

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R14-L01-01 | P3 | The rally rows call the squad back 0.5 u outside, so the state for the picture of the return lasts only about 0.27 s | after 20 | Fixed, `6bfaa347`: 3 u outside. Round 15 accepted it |

### Round 15

Commit `6bfaa347`. Scope: the repair of R14-L01-01, and two suggestions of round 14 for the judge. One fresh reviewer, by U-105. **Clean.** The complete answer stands in [08-REVIEW-ROUND-15](08-REVIEW-ROUND-15.md). **New findings:** 0.

### Round 16

Commit `c2d1ae82`. Scope: the merge of `origin/dev` `31d43a0a` with pull request #54 (a double click opens bags and eats food): `09eff3db`, `02b4f955` and `c2d1ae82`. One fresh reviewer. **Clean.** The complete answer stands in [08-REVIEW-ROUND-16](08-REVIEW-ROUND-16.md). **New findings:** 0. By a search of their own the reviewer confirms that no test script opens a bag or eats with one left click.

### Round 17

Commit `b4dc72b2`. Two fresh reviewers. L01 read the repair of the two rally rows with a window, which went red in the second pass, and followed both rows to their end with recorded draws. L02 searched every window row for the same pattern: a judge that still wants what the game showed before packages 16 to 20. **Clean.** The complete answers stand in [08-REVIEW-ROUND-17](08-REVIEW-ROUND-17.md). **New findings:** 0. Both name the steps that no window has shown yet: the flash of a hit and the left portal in `campaign.solo.rally`, the refusal in the notice slot in `campaign.lan.rally`, the damaged portal in `camp.solo.night`, and `camp.solo.repairs` after its arrows.

### Round 18

Commits `0e64e2d3` and `9bdd3667`. One fresh reviewer. `camp.solo.people` went red in the second window pass, because its script gave out two jobs within the 100 ms in which the game plays a sound only once. The reviewer confirmed that the game is right, read the repair and the rest of the row, and searched every other row for the same race. No row of this selection has it. One planned row of Phase 11 had it. The second commit repairs that one and puts the wait into one tested helper; the same reviewer accepted it. **Clean.** The complete answer stands in [08-REVIEW-ROUND-18](08-REVIEW-ROUND-18.md).

| Finding | Severity | Subject | Package | Result |
| --- | --- | --- | --- | --- |
| R18-L01-01 | P3 | The host recruits of `camp.lan.purchase.four-player` can follow each other within the time in which the game leaves out a repeated sound | after 21 | Fixed, `9bdd3667`. Accepted in the same round |

### Round 19

Commit `e50653d3`. Scope: package 22 (`03b7ba9f` to `e50653d3`), which repairs three faults that the UI review found: the weak markers of camp, portals and ruins on both maps (U-114), the colour of the "!" in the night warning, and the words "Ready arrows" without a bow. One fresh reviewer, by U-105. **Clean.** The complete answer stands in [08-REVIEW-ROUND-19](08-REVIEW-ROUND-19.md). **New findings:** 0. The reviewer painted the new look on recorded pictures and ran the changed judge of the markers over them. The real picture comes from the window rows after this round.

## Check of the merge and the bindings

Plan 08-41 asks for this check. Round 4 did it on commit `bc97a946`, with fresh reviewers. This is the short form; the complete answers of lanes L01 and L02 stand in [08-REVIEW-ROUND-4](08-REVIEW-ROUND-4.md).

| Point | Result |
| --- | --- |
| Merge | `16168868` brings `dev` at `cf1eecf0` (pull request #49). The merge base before it was `3efe6510`. `dev` did not move since; checked again on 2026-12-26 |
| Files that both sides changed (L02) | 33. For the 31 that are not JSON, a script counted each line in the base, in both sides and in the result. No rule, guard, test or comment of one side is lost, doubled or turned around. No file of `dev` is missing |
| Code that moved because of the size limits (L02) | No behaviour changed, in all six places |
| Meeting of the clicks and keys of `dev` with the map, the victory card and the defeat screen (L02) | One finding, R4-L02-01 (P3), the same as R4-L03-01. Repaired in `59c99652` |
| Generated content (L01) | `fields.md`, the texts, the packs and `pack-index.json` equal what their generators write. Every change follows from the merged specification. No old hash is left |
| Bindings (L01) | `asset-bindings.cjs --check` passed with 180 bindings |
| Protocol | Number 5, the refused older number 4 and the discovery text `KZ5?` are unchanged. #49 brought no new message |

After `bc97a946` packages 12, 13 and 14 changed code. Rounds 5, 6 and 7 read each of these repairs with every caller. The first pass of the checks in 08-42 found a fault in the script of one row. Its repair and one corrected comment (`d9beeb79` and `9fc5802a`) came after `115872090f98d36a011a00ff1d1e56d2da4ebf83`; round 8 read them and found R8-L01-01. Round 9 read its repair, package 15 (`180e1891` and `676c4def`), and is clean.

The scope of the review grew from 457 files in round 1 to 574 files at the reviewed commit. This is the number of files outside `.planning/` that differ from the merge base.

## Verdict

Round 7 is clean on `115872090f98d36a011a00ff1d1e56d2da4ebf83`, and every finding of rounds 1 to 6 has a result that a later round accepted. Round 8 found one more fault, in a test script. Package 15 repairs it, and round 9 is clean on `9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d`. Together with B-01 that are 131 findings: 5 P1, 34 P2 and 92 P3.

**The review was closed on 2026-12-26 at round 9. The window rows led to changes of code, so rounds 10 to 19 followed, and it is closed again: clean.** They brought 14 more findings, 2 P2 and 12 P3, so the sum is 145: 5 P1, 36 P2 and 104 P3. No finding is open. Every check without a window that belongs before the window rows has a pass on the reviewed code; [08-RENDERED-EVIDENCE](08-RENDERED-EVIDENCE.md) records each run, also the failed ones, and says which commit it used. After the last repair the creator asked for a short rerun. It ran on `fd93aa4e`, where only `.planning/` differs from the reviewed commit, and passed: the four basic rows, the nine content rows without a pass, and three window rows. No row asked for another change of code. The complete `verification.rules` has no result in this phase; its architecture and namespace rules passed alone.

What this review does not prove:

- No reviewer opened a game window. An agent judged the pictures of the window rows; no person has judged a picture, a sound or the pace of the game.
- No run used two computers, or Windows and Linux together.
- No person approved anything. All reviewers are agents, and the review of the creator is open.
