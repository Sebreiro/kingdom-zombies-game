---
phase: 08-zombie-campaign-and-outcomes
status: in_progress
depth: deep
revision: b6de22a493e2d958cc85cb1364294a2bb6e4d704
base_revision: f52d3ca0eb629f4a786e732564f5ddc6b0001f5e
reviewer: not started
rounds: 0
files_reviewed: 0
---

# Phase 8: code review

The baseline is done. The review brief follows in the next commit, and no review round has started.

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

**One older row is red: `gameplay-checks.runner.integrity`.** It is not repaired here. The orchestrator proves it on the base commit first.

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

With `KZ_CAMPAIGN_COST` set to an absolute file path, `CampaignCostTests` writes a digest of the state of its large scenes. On the baseline commit the list must be this one. No test compares it by itself.

```text
dusk-small 1 de91300add47c086ac043fa3f4f6659f158d68d30208a6eda79cac49921b0086
dusk-small 100 705a1f4868db84a9a504f8ee1260d7bd14b4a7921a62f03986fefad4583bdfd2
dusk-small 150 54d5801ed19eedf41d3242818f4de2726e5783b600c08018790a31e365ceb21b
dusk-small 200 53a05da04565058c723446e7259708257cd458504fa0f393f0256fabf6342d90
dusk-small 50 9addab322d6f080800acf8b3c86060442e1dc7aad9e020bb26a52e9621f3a6f5
morning-small 1 65c211a493b8cdd557174ec638b2ce8d64481149ce1c08c4fa693c2f7efe7c63
morning-small 100 dfcabc2a6f2e93095531c59a10026187420aa09a8d56b07cfc94e69ac4089620
morning-small 150 25c13c001a4a9caf90ebe6a95da3f59cef2db478a50e46fa3f931d085faf6d1d
morning-small 200 c4e35c3a23cba65300c51bbb7320f91956c7ba726bf82ddbc6008e627fd9566f
morning-small 50 8f6bd7ea65f4e4c2853ab8f246cbac379d02a489773a553430eac2f8fb11ae4f
night 1 5037d5c5413572c5adf9e9556a64936061701a58613b564223d75146f7d268f7
night 15 9cc78eb476e0ff9429c391fd4d3d1ee5cc2b52b00cb6427c5c013700d0601998
night 30 14ad0331eec965fc13d0a93f3853b8492bc5bae48fc0593fd03b196858559bc7
night 45 7abb4a8d490e7905a3571d7206d6558fa9eb8fe8ff1fdfa1faf5769b3d69e2a3
night 60 275de36b06c80078406822e85f1a65b10aa474a37382d64da28ecba6264fae40
night-corpses 1 5246ecd87a0fcde5dc18f6c52db00df90d59871930ddc4df3a6ad10a1bd1c0e7
night-corpses 10 51b7eb4b2e7031ee6987aad56031ab1aac01d5af2d0dc4347fbe48604165cc75
night-corpses 15 94f657db26d0fe682557dab13764b3727911893b6505de218d42fd53e2f451bd
night-corpses 20 0642818526700877eb797d1c1ef3a4ac1928a22916ecf1e5aeb8fbdee2c5213e
night-corpses 5 7d84470d4f14ef14e372347d786620c5e67ffb022680250c8ad6e22024f762a8
retreat-morning 68 2b20e2274ba7fa0900be0b80c91f86b3ee98a2acca5e528d17557e788ae17a75
siege-day 68 a5509559e2bd03b15ce301fd467d93dc40ca1f2c8770b937408391a0b6cb0210
siege-night 68 d20b393cfca2a455d98cd2816d3ff2816dfb502a1a3be5c2492be875be3e2fa8
squad-morning 68 599fc04c6598099407af8a6058b2277199a2c3204187f76dfe46d61d488a0295
```

## Measurements

Targets do not move. Step costs and the build of the public world come from Release builds on the development PC.

| What | Target | Result | Met |
| --- | --- | --- | --- |
| Step, night (300 zombies, 100 survivors, 500 corpses), median | 16 ms (U-09) | 2.10 ms | yes |
| Step, morning | 16 ms | 3.72 ms | yes |
| Step, morning with two squads on their way | 16 ms | 8.16 ms | yes |
| Step, night with many corpses | 16 ms | 3.23 ms | yes |
| Step, morning with a retreat of real zombies | 16 ms | 8.02 ms | yes |
| Step, night with real zombies at the camp (`siege-night`) | 16 ms | 5.28 ms | yes |
| Step, day with both sides attacked by real zombies (`siege-day`) | 16 ms | 8.97 ms | yes |
| Build of the public world, median | 8 ms (U-14) | 6.3 to 7.0 ms (08-24, not repeated here) | yes |
| `basic.pure` | limit 240 s | 121.6 s for 2,575 tests | yes |
| `basic.repository` | no limit of its own | 30.9 s | — |
| Frame time with a crowd | — | Needs a window: 08-42 | open |

The step values are from `CampaignCostTests` on commit `855cd613`. Later commits changed notices and a test helper only. The 24 digests were equal to the list above in every run.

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
| H-46 | Changed expected values of older checks that no U entry names; see the table of older tests | `survivors-packaged.cjs`, gates of the asset pipeline | L19, L20 | Orchestrator decides |
| H-47 | The digests of `CampaignCostTests` are only written, never compared by a test. A change of a rule stays unseen until somebody compares the lists | `CampaignCostTests` | L07 | Look |
| H-48 | Nothing of this phase ran on Linux locally. The hosted checks run `basic.pr` there | All | All | Known |
| H-49 | The red older row `gameplay-checks.runner.integrity`: a resource path that the check does not know | `CampaignArt.Bytes`; see Baseline | L12 | Orchestrator proves it on the base commit |
| H-50 | A saved inventory keeps its own limit for nested containers. If a later table had a higher limit, a pouch of a new zombie could break the old one. Both are 3 today | `ZombieBelongings`, `InventoryBatch` | L04, L07 | Known |
| H-51 | A wrong `id`, `version` or broken JSON in a campaign table still gives the short message of the older tables | `RunDefinitions`, `CampaignFields` | L03 | Known |
| H-52 | A person keeps the direction for a whole step, so a very long step of a test carries walkers too far. A player never sees it, because the game steps once for each frame | `RunLocomotion` | L06, L21 | Known, as in `dev` |
| H-53 | `difficulty` is used only in part in `campaign.headless.lan.start`; `nights` checks the rest | `campaign-headless-lan.cjs` | L21 | Look |
| H-54 | `campaign.lan.night` had too few pictures twice on a busy PC, and the night rows write up to 1 GB | `campaign-lan.cjs` | L23 | 08-42 |
| H-55 | After the rows `error` and `long-text` the hub shows `IT-11` and `IT-24` as failed until somebody checks again. No other row opens them | `campaign-inspection.cjs` | L20 | Known |
| H-56 | `BuildingPresentationTests.Work_InvalidState_IsRejected` of `dev` has a test name with a character outside ASCII | `BuildingPresentationTests` | none | Known, older than the phase |

## Review brief

It follows with the next commit.

## Rounds

None yet.

## Verdict

Open. The review has not started.
