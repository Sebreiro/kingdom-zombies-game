---
phase: 08-zombie-campaign-and-outcomes
plan: "11"
subsystem: campaign-core
status: partial
tags: [warriors, guard, camp, combat]
requires: ["08-06"]
provides: [SideAllocation.Allot, SideAllocation.SideOf, SideAllocation.Post, SideAllocation.Stationed, SideAllocation.Reach, SideAllocation.Threat, RoleDuty.GuardPost]
affects: ["08-19", "08-22", "08-31"]
tech-stack:
  added: []
  patterns: [one side row for each living warrior]
key-files:
  created:
    - src/godot-game/tests/verification/WarriorAllocationTests.cs
  modified:
    - src/godot-game/core/campaign/army/SideAllocation.cs
    - src/godot-game/core/camp/duty/RoleDuty.cs
    - src/godot-game/core/camp/RunCampPolicy.cs
    - src/godot-game/tests/verification/CampRolesTests.cs
    - src/godot-game/tests/verification/CampHaulTests.cs
    - src/godot-game/tests/verification/CampEquipmentTests.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 16423
  tasks: 3
  commits: 5
plan_head_before: 0eac83c32c911a240f4606b361c9808dce882c9b
plan_head_after: 843ebcb2f460e1321692543b1b6f3424f07a7df0
---

# Phase 8 Plan 11: Warrior sides Summary

**Each living warrior has a side and guards the outermost wall of that side, or the refuge 9 u from the center. Every 20 seconds free warriors even out the sides. A warrior answers a hostile at 15 u, with a bow and arrows at 16 u.**

**Four existing tests are red. R14 changes their setup, but no decision names them, so this plan left them as they are.** See "Red tests".

| Commit | Content |
| --- | --- |
| `831f5edd` | Sides, posts, new positions in the guard tests |
| `b0ed2d67` | The 20 s mark, E095 to E100 |
| `7eadc4ab` | Engagement ranges |
| `77696812` | Cheap distance check before the search for the nearest hostile |
| `843ebcb2` | Old setup again for two tests that U-23 does not name |
| `135518ed` | Later correction: the short morning scene of `CampaignCostTests` runs 2 s. See "Correction: the short morning scene" |

## Signatures

All of `SideAllocation` is in `KingdomZombies.Core.Campaign.Army`.

| Member | Returns |
| --- | --- |
| `Allot(RunDefinitions definitions, RunCampaign campaign, CampBundle candidate)` | `RunCampaign`; the same instance without a change |
| `SideOf(RunDefinitions definitions, RunCampaign? campaign, CampBundle candidate, string survivorId)` | `SiteSide?`; null for a survivor that is no living warrior |
| `Post(CampBundle candidate, SiteSide side)` | `long`, world x |
| `Stationed(RunDefinitions definitions, RunCampaign campaign, CampBundle candidate, SiteSide side)` | `ImmutableArray<RunSurvivor>` in ID order, without members of an order |
| `Reach(RunDefinitions definitions, RunInventory inventory, RunSurvivor survivor)` | `long`, subunits |
| `Threat(RunDefinitions definitions, CampBundle bundle, RunSurvivor survivor)` | `RunSurvivor?`, the nearest hostile in reach |
| `RoleDuty.GuardPost(CampSitesState sites, RunWorld world, SiteSide side)` | `WarriorPost` with the wall ID or null |

## Red tests

| Test | Why |
| --- | --- |
| `CampRefillTests.UpkeepAct_DefendingArcher_FallsBackAndPileIsAdopted` | The bow must stay on the ground for 60 s. The second hostile at -19 u kept the camp unsafe. The guard now walks to -9 u, answers at 15 u and kills it. Then it hauls the bow to the stash, which is correct. A trace of each step showed this. |
| `CampReservesTests.Phase07_E080_MealsRefillsAndDropsCommitOnce` | Same helper, `CampRefillTests.ArcherDropPersists` |
| `CampEquipmentTests.Equipment_ManualChoice_CreatesNoLock` | The guard stood beside the stash at X 0 only because the post was there |
| `CampEquipmentTests.Phase07_E074_PlayerLeaseAndManualChangesConverge` | Same helper, `ManualChoiceIsReplaced` |

A decision that names these four is needed. Proposed changes, setup only:

- `ManualChoiceIsReplaced`: start with `GuardBesideStash`. Both tests passed with this setup before the last commit.
- `ArcherDropPersists`: add a wall at -50 u, so that the archer takes the right side. **Not tried.**

## Existing tests that changed

Only positions and setup changed.

| Test | Old | New | Allowed by |
| --- | --- | --- | --- |
| `CampRolesTests.Guard_NearestCompletedWall_IsTheDestination`, now `Guard_OutermostWallOfItsSide_IsTheDestination` | Nearest wall | Outermost wall of the side; the decoys stand farther out | U-15 |
| `Guard_NoWall_UsesTheRefuge` | 0 | -9,000 | U-15 |
| `Guard_WallDestroyed_WalksToTheNextPost` | 3 u inside the right wall | -9,000 on its own side | U-15 |
| `Guard_OtherDutyOrCivilian_IsLeftAlone` | `x:` in the call | `side:` | U-15 |
| `Engage_MeleeWarrior_ClosesStrikesAndReturns`, `Engage_Archer_ShootsWithoutClosing`, `Engage_BlockedOrCivilian_NeverCloses` | Post 0, hostile 10,000 | Post 9,000, hostile 19,000 | U-15 |
| `Phase07_E061` | 3,000 and -3,001 | 12,000 and -12,001 | U-15 |
| `Phase07_E062`, `E063`, `E064`, `E065` | Posts 0 and 22,000, tie between two sides | Posts -9,000 and 9,000, tie between two walls of one side | U-15 |
| `CampHaulTests.HaulWarrior_AtPost_HaulsAndReturns` | Guard at 0 and 5,000, pile at 10,000 | -9,000 and -4,000, pile at 1,000 | U-23 |
| `CampEquipmentTests` `Phase07_E068`, `E069`, `E072` | Guard and stash at 0 | Guard and stash at -9,000 | U-23 |

`E071` and `E073` are also named in U-23, but needed no change.

## Deviations

- **`definitions` is a new first parameter** of `Allot`, `SideOf` and `Stationed`. The role of a survivor is checked with it. The outline names no signature, so it needed no correction. 08-19 and 08-22 must pass it.
- **A usable bow needs arrows.** The plan wants to decide this with `StrikeReach` being null, but that is also null for a bow without arrows, for which the plan wants 15 u. `Reach` therefore also asks `RunCombatRefill.Ready`.
- **One rebalance for a step over several marks**, not a loop. After one full pass a second one in the same moment moves nobody. The comment of `Settle` gives the reason.
- **An extra commit for speed.** Every warrior searched all hostiles in each step. In Debug the camp tick of the night scene went from 3.8 to 5.8 ms; with the distance check it is 4.2 ms. The digests stayed the same.
- **Test runs together.** Two early runs put 5 classes into one process and one put 12 into it, for 10 to 23 seconds each. The special condition allowed only one class after another. All later runs followed it.

## Checks

Debug, one class after another. Each main rule was broken once and its test failed.

| Check | Revision | Result |
| --- | --- | --- |
| `WarriorAllocationTests` | `77696812` | 21 passed, 4.1 s; slowest test E099 with 0.92 s |
| `CampaignRootTests`, `CampRolesTests`, `CampHaulTests`, `CampSafetyTests`, `CampCoherenceTests`, `CampConvergenceTests`, `CampClearingTests`, `CampWorkerTests` | `77696812` | 158 passed |
| `CampReservesTests`, `CampRefillTests` | `77696812` | 26 passed, 2 failed (see above) |
| `CampEquipmentTests` | last commit | 12 passed, 2 failed (see above) |
| 20 further camp and campaign classes | `7eadc4ab` | 316 passed |
| `CampaignCostTests`, long form with a cost file | `77696812` | 36 passed |
| `CampaignCostTests`, short form of Tier 1 | `831f5edd` to `2eeaa2bc` | **1 of 36 failed.** This plan did not run this form. Corrected in `135518ed` |
| `basic.strict-build`, `basic.repository` | `7eadc4ab` | passed; run again on the commit of this summary |

Not run, because the special condition forbids it: `check.cjs --pr`, groups, headless cases, `ArchitectureRuleTests`, `NamespaceRuleTests`. `RoleDuty` and `RunCampPolicy` now use `Core.Campaign.Army`, so the two rule classes must run before the pull request.

## Correction: the short morning scene

`CampaignCost_Scenes_StepWithoutError(name: "morning-small")` failed in the short form with "nobody hauls in the morning". The hosted check runs this form. The first version of this summary said only that the class passed, which was true for the long form alone.

**The game rule works. Only the scene was too short.** A temporary trace wrote each change of each person, with the rules of before and with the new rules:

| Scene | Old post at 0 | New post at 9 u |
| --- | --- | --- |
| Short scene, 12 survivors | `survivor-10` takes its gear at the stash after 0.3 s, is at the post after 0.7 s and starts to haul after 0.8 s | The same gear after 0.3 s, at the post after 1.1 s, starts to haul after 1.2 s. The scene ended after 1.0 s |
| Short scene, continued to 90 s | 8 warriors make 14 trips | The same 8 warriors make 16 trips |
| Long scene, 20 s | 8 warriors make 12 trips, the first starts after 0.3 s | The same 8 warriors make 12 trips, the first starts after 1.1 s |
| Ordinary morning: 2 melee warriors, 2 archers, 1 gatherer, 2 without a role, real job changes, 48 stacks outside, no wall | All loot is in the stash after 100 to 105 s | After 95 to 100 s |
| The same with walls at 25 u | After 110 to 115 s | After 95 to 100 s |
| The same with walls at 75 u | 4 stacks are left after 180 s | 2 stacks are left after 180 s |

- A warrior goes to its post first, hauls, brings the loot to the stash and goes back to its post. This is R14 and section 7.3 of the version specification: warriors defend before they haul. The rule "only from the post" is from Phase 7 and did not change.
- People without a role haul as before. They have no post.
- The short morning scene now has 20 steps instead of 10. The check and the long scenes are the same.
- The check still proves the rule: when a guard at its post was never free, it failed again.

Two older facts from the trace, the same with both rules:

- In the ordinary morning the two melee warriors never haul. With the best gear of the starting stash they weigh 16.8 kg, and hauling stops at 16 kg.
- In the scenes of `CampaignCostTests` the seven starting people get their role without a job change. They keep the walk to the fire from the opening, walk past it and come within 15 u of the zombies after about 17 s. In the game a job change ends this walk (read in `RoleDuty.Act`, not traced).

## New digests of CampaignCostTests

All 20 changed, because warriors now have side rows and new posts.

| Scene | Step | Digest |
| --- | --- | --- |
| night-corpses | 1 | `0498223f1dfa6fbfa3be77c43ed4699ee5df0accd87c66def32d2540dce870b0` |
| night-corpses | 5 | `025ef282fbb983bf86d22acaba3adab560990b7945de974a719e5b28a53b4d48` |
| night-corpses | 10 | `92396d04763a61eb3c5f7c52d4a4894889f7763decc71c8a2d307f9d2c142b01` |
| night-corpses | 15 | `d6635d53675d62d7ab41bb1ced004639984230d3f20f306538509c7a42e9964b` |
| night-corpses | 20 | `39d8664e76a4a8c64c6855edbcb4ecff5c54413410b3db896cf340e6c6db0fb0` |
| dusk-small | 1 | `b84d636963557400c4e0133fae74841ecbcf8779196d30f7fc7793806bf0da2d` |
| dusk-small | 50 | `b743eaacde97d22bbc004095e197642b415dc09125be8cf4f43310d14e065c0c` |
| dusk-small | 100 | `46cd976dd5aa1785d100389e0ed51bc0d46387d0ee5841c1593e17c162ee442d` |
| dusk-small | 150 | `2ea1b42c01c118004995f0eaf4271dd136b48dd094fa8a9a8b62336888d296ae` |
| dusk-small | 200 | `2e9c608cf9f64a78c187d99eea1bf924d7707f15cd125d6ed19820ad6f0affb8` |
| night | 1 | `ba2c4a925330bf5ace57fb9f5124ec924c30f01db999d9ba240445e7ef468e20` |
| night | 15 | `6c0f4075fe2ad3362f0428ecdb08e9e316bc70f9253e221cdb4cf7fcd5a28039` |
| night | 30 | `7ecb7785a2ebdbac3e674620ccfb1ba5a42f20238227b092b70cba596e1f4a18` |
| night | 45 | `38c1ccfbc4869a30acef65dc4833f5f1c2f309660a6267cd8d76458b68c93739` |
| night | 60 | `5bcf8ed9242f9967d3bab6ca4808f0374c7c59e6d40ca7011e01846adb111d27` |
| morning-small | 1 | `12f8e29c731ac07d573f027f9d7a5e83b6ac3ed679f05e7c32ec853766534aab` |
| morning-small | 50 | `1c402f02749a39f57cfb22a22e878fc4b87abc23901c49fb28041bbf76051b73` |
| morning-small | 100 | `f1488810a2877c3662a9c1c7d964ea215f0211b75eab905ebec243b6651fb191` |
| morning-small | 150 | `bd2791c9fb782b600fa822b53ad501205df17528ebb647e51c1572afb6b9c291` |
| morning-small | 200 | `202058bb4be15a1562f83957d0f07cd0a84060e0e9b4cee4678bf90195d45c5b` |
