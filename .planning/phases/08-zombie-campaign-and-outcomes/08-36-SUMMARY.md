---
phase: 08-zombie-campaign-and-outcomes
plan: "36"
subsystem: campaign-scenarios
status: complete
tags: [scenarios, headless, assault, returns, defeat, victory, exploration, judges]
requires: ["08-35"]
provides: [campaign.headless.assault, campaign.headless.returns, campaign.headless.defeat, campaign.headless.victory, campaign.headless.exploration, readySide, clearForMain, rules.rallyCharge, rules.hiddenPlace]
affects: ["08-37", "08-38", "08-39"]
tech-stack:
  added: []
  patterns:
    - an order that must end inside the border is sent before anybody of that side was outside
    - each record is judged with the ground that was known in its own moment
key-files:
  created: []
  modified:
    - src/godot-game/tests/scenarios/campaign-headless.cjs
    - src/godot-game/tests/scenarios/campaign-drivers.test.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/core/projections/CampaignAudit.cs
    - src/godot-game/game/foundation/automation/FoundationAutomation.cs
    - src/godot-game/tests/verification/CampaignFixtureTests.cs
    - src/godot-game/tests/verification/CampaignConvergenceTests.cs
    - .planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md
decisions: []
requirements-completed: [ARMY-01, ARMY-02, ARMY-03, RUN-05, RUN-06, RUN-07]
metrics:
  completed: 2026-12-24
actuals:
  tokens: 33600
  tasks: 4
  commits: 8
plan_head_before: 18e2cd32b248ddfe475bae8018eb7d57be7893b3
plan_head_after: 9172ee13e1ec7c52770eb4e6532a02f5a0fb7a79
---

# Phase 8 Plan 36: Assault, returns, defeat, victory and exploration Summary

**The last five solo scenarios run in the headless game and pass. A squad of ordinary recruits takes the first portal, squads are called back, two runs are lost, one run is won and lost later, and the map grows with a hunter. The solo group is complete with 13 rows. No fault of the game was found.**

| Commit | Content |
| --- | --- |
| `eb02b1b5` | The audit of test builds shows the money in the stash |
| `b9e98982` | Task 1: first run of `assault` |
| `f852dca0` | Task 2: second run of `assault`, and `returns` |
| `5b2a4a64` | Task 3: `defeat`, `victory`, and the test that the campaign rows cover all 19 requirements |
| `bb5fa679` | Task 4: `exploration` |
| `cc38bc6d` | The squad of the second run of `assault` is called back with the key E |
| `a3168e8a` | Real requests after a defeat, also a Respawn request |
| `9172ee13` | Task 4: limits from measurement |

## Final run

Run `72bed9d9-6875-49b5-8da1-a04a8eec167f`, revision `9172ee13e1ec7c52770eb4e6532a02f5a0fb7a79`, clean tree, started 2026-12-24T10:32:31Z, 17 min 28 s with the build: **13 of 13 passed**.

| Row | This run | Slowest pass | Allowance |
| --- | ---: | ---: | ---: |
| `campaign.headless.nights` | 117.8 s | 120.7 s | 170 s |
| `campaign.headless.sources` | 71.6 s | 86.0 s | 130 s |
| `campaign.headless.defenders` | 13.0 s | 15.1 s | 60 s |
| `campaign.headless.retaliation` | 24.5 s | 24.9 s | 60 s |
| `campaign.headless.archetypes` | 161.7 s | 178.4 s | 250 s |
| `campaign.headless.belongings` | 110.0 s | 115.8 s | 170 s |
| `campaign.headless.retreat` | 244.8 s | 246.2 s | 350 s |
| `campaign.headless.barriers` | 62.7 s | 64.1 s | 90 s |
| `campaign.headless.assault` | 86.4 s | 96.9 s | 140 s |
| `campaign.headless.returns` | 30.7 s | 33.4 s | 60 s |
| `campaign.headless.defeat` | 26.4 s | 28.2 s | 60 s |
| `campaign.headless.victory` | 19.6 s | 22.5 s | 60 s |
| `campaign.headless.exploration` | 11.6 s | 13.2 s | 60 s |

The sum of all limits is 1,980 s, so 33 minutes of the 60 that the runner allows.

**Chance.** In its last form each of the five new rows passed 5 of 5, the final run included. `returns` failed once in an earlier form, see the faults of the scripts.

**Broken on purpose.** Rules were broken in the game for a moment, and the rows saw it. A squad for 26 money: `returns` failed at `rallyCharge`. A side that does not answer `SquadReturning`: `returns` failed at that answer. A post that is not named at a wall: the second run of `assault` failed at `borderFallback`. A wrong cause of the defeat: `defeat` failed. A victory with five portals: `victory` failed. A view of 25 u: `exploration` failed at `revealed`. All of this is taken back.

Other checks: `campaign-drivers.test.cjs`, `camp-drivers.test.cjs` and `catalog.test.cjs` 547 of 547. `basic.strict-build` and `basic.repository` pass. `CampaignFixtureTests` and `CampaignConvergenceTests` 57 of 57. `ArchitectureRuleTests` and `NamespaceRuleTests` 18 of 18, alone, on the final C# code. The edge census is 164. No rule of the game changed, so `CampaignCostTests` and the 23 digests were not run.

## What the rows showed

### The first real squad

| What | Final run |
| --- | --- |
| Seven ready on the left side | 13 warriors, at 8,078 ms |
| Eight ready | 15 warriors, at 65,791 ms. Most of this time is the walk to the portal and back |
| Money | About 256 of the 7,000 in `camp-siege`, the 25 for the squad included |
| Sent with the key E | 590,131 ms, 10 s before the night |
| First zombie hit | 602,444 ms, at -70.8 u |
| First damage to the portal by the squad | 615,248 ms |
| Portal destroyed | 630,703 ms |
| Everybody home | 650,671 ms |
| Dead | The four melee warriors of the squad. The four archers came home |

Six wrong requests cost nothing: `NoTarget`, `NotEnoughReady`, `InsufficientMoney`, `StaleQuote`, `OutOfReach` and `SquadOut`.

### The other rows

- **Second run of `assault`.** A wounded survivor with bare fists filled the eighth place. Melee warriors answered at 14.98 to 14.99 u, archers at 15.98 to 15.99 u. Border, rally and post went from 25, 20 and 22 u to 12, 9 and 9 u in the record of the fall, and back after the rebuild.
- **`returns`.** One order ended inside the border at once. One squad was called back half way with the key E, and one turned back because its portal fell. Eight others were ready while the side still answered `SquadReturning`.
- **`defeat`.** 28 arrows destroyed the main building while eight people lived. In the other run eight people died one after the other, and Respawn worked seven times. After each end nothing moved in about 130 records. A job, a recruit and a squad got `AccessLost`, and the Respawn request got `Defeated`.
- **`victory`.** The sixth portal fell with three living zombies. The card came on day 1, the three went on with their attack over the dawn, and the defeat of day 2 named the victory of day 1.
- **`exploration`.** The hunter stood at 27.8 u while the player was at the fire, and the ground ended at 51.8 u. 1,582 records were judged by `rules.hiddenPlace`. At the end four zombies of the retaliation lived outside the known ground, and no record showed them.

### The key E and the four ways out

- **Key E.** The squad of the first run of `assault` leaves with E. The squad of its second run and one squad of `returns` are called back with E. This closes the open point of 08-29 and 08-34.
- **`resetRun`** left each surface in a real run: the open inventory at the end of `returns`, the defeat screen in `defeat` (twice) and at the end of the first run of `victory`, the victory card at the end of the second run of `victory`, and the open map at the end of `exploration`. Each time the row checks the surface before and the main menu after.

## Faults of the scripts, found and repaired

| Fault | Repair |
| --- | --- |
| `returns` failed once: the order that should end inside the border turned to Returning. An archer who comes home stops right beside the border at -25 u, was chosen for the next squad and was outside after one step. The game is right | This order comes first now, before anybody was outside. The row checks that all eight stand at least 3 u inside |
| The plan let the wounded survivor heal only 5 s after the hit. A survivor who has rested before goes on resting, so he heals at once and is healthy after 11 s. The specification says so | The squad leaves before 10,500 ms have passed |
| The plan wanted fifteen armed warriors. The stash of `camp` arms four archers and ten others | Fourteen, and the fifteenth goes to the left side |
| `defeat`: with steps of 1,000 ms the people walked 3 u too far, into the way of the arrows | They come home in steps of 250 ms |
| `frozen` had nobody to compare after the last death | Stand-ins and buildings are compared too |

## Fault of the game

None found.

## Deviations from the plan

1. **`StashFunds` in the audit of test builds**, for `rules.rallyCharge`. It stands in `_testOnly` of `CampaignFixtureTests`, and the count of members in `CampaignConvergenceTests` is 18. This phase created both test files (U-43).
2. **The input of test builds takes the kind `respawn`**, one word in `FoundationAutomation.cs`. The request goes the same way as the button. Release builds leave this file out.
3. **`returns` has another order of its three squads**, see above. The slot that is free again is shown by the third squad.
4. **`rules.hiddenPlace` takes the explored ground from each record**, not one ground for all. It is stricter, because the ground grows while people walk.
5. **`victory` has a second short run**, so that `resetRun` leaves the open card once.
6. **In `exploration` the camera does not follow the hunter.** The spectator view follows only other players, so in a solo run it stays where the player died.
7. **The judge tests were not red first.** They were written with their judges, and each refuses several damaged samples.

## Helpers for the later plans

| Name | Arguments | Returns |
| --- | --- | --- |
| `readySide` | `state, peer, side, count` | Buys warriors until so many are ready: `{side, ready, warriors, at}`, else `CAMPAIGN_READY` |
| `rallyCommand` | `state, peer, orders, kind, request, expected, byKey` | One order with the money before and after. `byKey` uses E |
| `sendTerms`, `atRally`, `depositMoney` | see the driver | Terms of the shown offer, the walk to a rally, money back into the stash |
| `clearForMain` | a record | Whether an arrow of the stand-in at -40 u can reach the main building |
| `gather` | `state, peer` | Nothing. Everybody comes to the fire in short steps. Not exported yet |
| `placeSpan` | `state, peer, before` | What one player gets about places, with his role, for `rules.hiddenPlace` |
| `leaveFrom` | `state, peer, surface` | Leaves a run and proves the surface before and the menu after |

## Parts that stay with Tier 1

| Part | Class |
| --- | --- |
| Fall of a second, inner wall, and a wall that is finished while the warriors walk (AC-36) | `WarriorAllocationTests` |
| The choice when more than eight are ready (AC-40) | `RallyOrderTests` |
| A member that is drawn after the death of a player (AC-41) | `AssaultReturnTests` |
| Both causes in one moment, and a defeat before a victory in one moment (AC-08, AC-45) | `OutcomePrecedenceTests` |
| 23.999, 24.000 and 24.001 u (AC-26, AC-50) | `ExplorationTests` |

## Remarks on the balance, for the creator

- The first squad wins, but in each of the runs that I looked at its four melee warriors died. A portal costs 25 money and about four recruits.
- The stash of `camp` holds five bows, but its 240 arrows arm only four archers, because each takes 60.
- 13 warriors bring seven to one side, and 15 bring eight. So a player needs about 15 warriors before the first assault.

## Points for later plans

- An archer at home can stand right at the border. A row that wants a recall inside the border must send before anybody was outside, or look at the places first.
- The group writes 5.1 GB for one run now.
- After a squad has left, the prompt takes no key for 1 s. The recall with E in `assault` came 4.5 s after the send.

## Not checked

- Guests, Linux and a visible window.
- The member that becomes a player's survivor (AC-41) in a live game. 08-37 shows it.
- No `ExportRelease` build was made. Both changed game files are debug files, and no file that decides the content of a release was touched.

## Self-Check: PASSED

The files above exist, and the eight commits are on the branch.
