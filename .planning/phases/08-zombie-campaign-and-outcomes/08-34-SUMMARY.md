---
phase: 08-zombie-campaign-and-outcomes
plan: "34"
subsystem: campaign-scenarios
status: complete
tags: [scenarios, headless, waves, defenders, retaliation, nights, judges]
requires: ["08-02", "08-31", "08-32", "08-33"]
provides: [campaign.headless, resetRun, closeCampaign, walk, moreDefenders, fightTo, campaign judges, 08-SCENARIOS.md]
affects: ["08-35", "08-36", "08-37", "08-38", "08-39"]
tech-stack:
  added: []
  patterns:
    - a judge has a good sample in one table, and one self-test damages it in every way
    - host time goes on in near steps while a zombie lives, with the audit read after each step
key-files:
  created:
    - src/godot-game/tests/scenarios/campaign-headless.cjs
    - .planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md
  modified:
    - src/godot-game/tests/scenarios/campaign-drivers.test.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
decisions: []
requirements-completed: [WORLD-03, ZOMB-03, ZOMB-04, ZOMB-05, ZOMB-06, ZOMB-07]
metrics:
  completed: 2026-12-24
actuals:
  tokens: 31700
  tasks: 4
  commits: 5
plan_head_before: 796a9441aa1180f0d9c565e31bedc17cf77dd5cd
plan_head_after: 61b046d6d4aa0e53318c070926dc1cf8aacbaac8
---

# Phase 8 Plan 34: First real campaign waves Summary

**Four scenarios run real campaign waves in the headless game and pass. They show quiet and scheduled nights, the choice of sources, silent defenders and immediate retaliation. No fault of the game was found, and no C# file changed.**

| Commit | Content |
| --- | --- |
| `c644ef65` | Task 1: the group, `resetRun`, waits, audit reader, scenario page, catalog |
| `cef891dc` | Task 2: `defenders` and `retaliation` with five judges |
| `68383cda` | Task 3: `nights` and `sources` with four judges |
| `87ded69f` | Task 4: limits from measurement, two source checks |
| `61b046d6` | Task 4: more time for `sources` after a slower pass |

## Final run

Run `569e5583-368f-4b34-89a0-18aa37959aca`, revision `61b046d6d4aa0e53318c070926dc1cf8aacbaac8`, clean tree, started 2026-12-24T03:48:00Z: **4 of 4 passed**, 5 min 9 s with the build.

| Row | This run | Slowest pass | Allowance |
| --- | ---: | ---: | ---: |
| `campaign.headless.nights` | 120.6 s | 120.7 s | 170 s |
| `campaign.headless.sources` | 72.3 s | 86.0 s | 130 s |
| `campaign.headless.defenders` | 13.1 s | 15.1 s | 60 s |
| `campaign.headless.retaliation` | 24.8 s | 24.8 s | 60 s |

Other checks on `87ded69f`, which differs only in one limit: `basic.strict-build` and `basic.repository` passed, and so did `camp-drivers.test.cjs` with `catalog.test.cjs` (441 of 441). `campaign-drivers.test.cjs` passed on `61b046d6` (59 of 59).

## What the first real waves showed

- Every wave started at the exact time of the rule. No spawn was early, and none was seen later than the tolerance of 1,500 ms.
- At a busy portal the defense started before the retaliation that was ready earlier, at T0 + 60,000 and T0 + 70,000.
- The rest of a destroyed source never came. Its living zombies kept their items.
- The defense that waited over the dawn of day 4 kept stage 0. Three zombies lived over the dawn and kept their kind, health and items.
- With 16 warriors the camp holds three nights.
- **A Regular wave of stage 0 is weak against archers.** It sends one zombie each 15 s. Archers fire at 16 u and usually kill it 5 to 10 u before it meets a warrior. This follows the rules, so it is a balance remark and no fault.

## Faults of the scripts, found and repaired

| Fault | Repair |
| --- | --- |
| Near steps are faster than the audit, which reads at most every 100 ms. The driver missed spawns | `watchTo` and `fightTo` read the audit after each step |
| Recruits in the order melee, archer gave one side almost only archers, because new warriors go to the sides in turn | `moreDefenders` buys two of each in turn |
| In a step of 500 ms a warrior meets and kills a zombie, and no record shows the meeting | Steps of 150 ms while a zombie is within 45 u of the main building, in `nights` only |
| `nights` passed once and then failed with `never arrived`: whether a zombie met a warrior on the right side was chance | See the first deviation |
| The hit before the dawn came 549 ms late, because reading the audit takes host time | The last step ends 100 ms before the hit, with no read between them |

## Helpers for the later plans

All are in `helpers` of `src/godot-game/tests/scenarios/campaign-headless.cjs`, except `rules` and `judges`.

| Name | Arguments | Waits for or returns | Fails with |
| --- | --- | --- | --- |
| `enterCampaign` | `state, role, mode` | A fresh run: `{peer, first, audit}` | The label of the shared wait |
| `resetRun` | `state, peers, io` | Every process at the menu, guests first, then the owner | `CAMPAIGN_RESET <role> stayed in <surface>` |
| `closeCampaign` | `state, io, close` | `resetRun`, then the ordinary close, also after an error | The first error |
| `reading` | `peer` | `{now, brief, row, world, behind}` of the newest records | `CAMPAIGN_NO_WORLD <role>` |
| `audit`, `auditRows` | `peer` | The newest row or all rows of the present run | `CAMPAIGN_AUDIT_MISSING <role>` |
| `freshAudit` | `state, peer` | The audit after the newest record | `<role> audit read` |
| `seen` | `state, peer, predicate, label, ms` | A record, complete or short, in real time | The label |
| `waitAudit` | `state, host, predicate, label, {near, limitMs}` | An audit row, in near steps | `CAMPAIGN_WAIT <label> after <n> ms of host time` |
| `pass`, `passTo` | `state, host, size, reason` and `state, host, target, edges, options` | Host time, without reading the audit | `CAMPAIGN_RUN_ENDED <causes> at <time>` |
| `watchTo` | `state, host, target, {near}` | Host time in near steps, no audit row missed | As `pass` |
| `fightTo` | `state, host, target, edges, {near, close}` | Host time: near steps while a zombie lives or a wave is open, far steps on a quiet day | As `pass` |
| `walk` | `state, peer, x, label, done, {near, watch}` | The survivor at `x`, or `done(reading)` | `CAMPAIGN_WALK <label> stopped at <x>` |
| `portalHit` | `state, host, target, damage, expected` | The answer: `{status, at, before, audit}` | An assertion with the damage and the portal |
| `moreDefenders` | `state, peer, count, roles` | `count` armed warriors: `{warriors, at}` | `CAMPAIGN_DEFENDERS <armed> of <count>` after 180,000 ms |
| `requireTime` | `at, from, to, what` | `at` | `CAMPAIGN_TIME <what> at <ms>` |
| `silence`, `quietSpan` | `state, peer` and `state, peer, before` | What the player hears and reads after a moment | `FRAME_SPAN_GAP` |
| `chronicle` | `state, peer, before` | Camp events, harm, places of people and first contacts of zombies | `FRAME_SPAN_GAP` |
| `wavesOf`, `spawnsOf`, `nightOf`, `walkOf` | Audit rows | The data for the judges | Nothing: the judge refuses a gap |
| `requireRule` | `name, violation` | Nothing | `CAMPAIGN_RULE <name>: <violation>` |

`rules` holds `defenderCue`, `retaliationNotice`, `livingCount` and `difficulty`. The module also exports `releaseSpan`, `waveOrder`, `nightWaves`, `dawnOnce` and `waveWalks`. Each returns null or the first violation. A new judge needs an entry in the table `judges`; then the self-test empties each list and removes each field of its good sample.

**A window driver** passes its own `io` to `resetRun` and `closeCampaign`: `row(peer)`, `mainMenu(peer, state)` for the button of the defeat screen, `escape(peer, state)` for one press, and `leave(peer, state)` for the way through the in-run menu. An optional `waitMs` sets the limit for each surface.

**`walk`** puts the pointer on the side of the travel first, because a survivor who looks back walks slower. It steps host time while the way is long and lets the last part run in real time.

## Deviations from the plan

1. **`nights` has two more hits.** At 1,430,000 ms it hits `left.portal.2` and `right.portal.2` with 1 damage. Their defenders reach the camp together with the first zombies of night 2, so the archers have several targets and the arrival no longer depends on chance. After this change the arrival was proven on both sides in four of four runs. The judge did not change, and only the zombies of the Regular waves are judged. The page explains it.
2. **`nights` buys ten melee warriors** instead of five melee and five archers, for the same reason.
3. **Shapes.** `portalHit` returns an object. `quietSpan` takes `state` first. The functions of `io` get `(peer, state)`. `nightWaves` and `dawnOnce` take one record each instead of two lists. `trail` in `waveWalks` has a field `Guard`, the place of the nearest person.
4. **The judge tests were not red first.** They were written together with their judges. The self-test over all samples still found one real gap: two judges accepted a sample without the time of the record before the event. A changed expected value makes them fail: with a count of 3 instead of 2 in the sample of `releaseSpan`, two self-tests failed.

## Points for later plans

- **The order through the key E (U-61, U-63) stays open.** No row here sends a squad. Run A of `campaign.headless.assault` in 08-36 fits: it uses `camp-siege` with a full squad and money.
- **A far step carries walkers too far.** A person keeps its direction for the whole step. Soon after the start a step of 180,000 ms brought the warriors to ±99 u, just before the portals, and explored the ground up to ±123 u. Let about 30 s pass in near steps after a role or side changes, before a row depends on where people stand or on what is explored. The game steps once for each frame, so a player never sees this.
- **Archers decide small fights.** A row that must show zombies at a wall (08-35) needs a crowd, or few archers.
- **Evidence is large.** The run folder of the group has 1.5 GB, nearly all of it `frames.ndjson`. Four more rows can double that. Delete old run folders, and watch the free space.
- `CAMPAIGN_TIME` with a small tolerance: read nothing between the last step and the action.

## Not checked

- `resetRun` in the real game left only ordinary play. The defeat screen, the victory card, the map and an open panel are covered by self-tests with a fake `io`. 08-36 and 08-37 are the first to meet them live.
- No row lost a run, so `CAMPAIGN_RUN_ENDED` is covered by a self-test only.
- The rows ran on Windows. Linux, guests and a visible window were not used.
- No C# file changed, so the C# test classes, the digests and an `ExportRelease` build were not run.

## Self-Check: PASSED

The files above exist, and the five commits are on the branch.
