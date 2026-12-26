---
phase: 08-zombie-campaign-and-outcomes
plan: "35"
subsystem: campaign-scenarios
status: complete
tags: [scenarios, headless, archetypes, belongings, retreat, barriers, judges]
requires: ["08-34"]
provides: [campaign.headless.archetypes, campaign.headless.belongings, campaign.headless.retreat, campaign.headless.barriers, shootAt, rules.deathLoot, rules.acidEffect]
affects: ["08-36", "08-37", "08-38", "08-39"]
tech-stack:
  added: []
  patterns:
    - a fight that decides itself by chance gets a stronger camp or a bigger crowd, never a weaker judge
    - a row walks, builds and shoots only with ordinary actions of the player
key-files:
  created: []
  modified:
    - src/godot-game/tests/scenarios/campaign-headless.cjs
    - src/godot-game/tests/scenarios/campaign-drivers.test.cjs
    - src/godot-game/tests/scenarios/camp-headless.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/core/campaign/zombies/ContactSlots.cs
    - src/godot-game/core/projections/CampaignAudit.cs
    - src/godot-game/tests/verification/ZombieTargetTests.cs
    - src/godot-game/tests/verification/CampaignFixtureTests.cs
    - src/godot-game/tests/verification/CampaignConvergenceTests.cs
    - .planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md
decisions: []
requirements-completed: [WORLD-01, WORLD-02, ZOMB-01, ZOMB-02, ZOMB-08, COMBAT-04, COMBAT-07]
metrics:
  completed: 2026-12-24
actuals:
  tokens: 36500
  tasks: 4
  commits: 10
plan_head_before: df750247fe062c2335b2b77ba90b87d4f2ec0e1f
plan_head_after: d610d158f4259a2ee1d0338d407b423472a94ee6
---

# Phase 8 Plan 35: Archetypes, belongings, retreat and barriers Summary

**Four more scenarios run in the headless game and pass: all seven kinds of zombie at a defended camp, their belongings up to the corpse, the retreat at dawn with one zombie kept over a dusk and two dawns, and the portal barriers. One fault of the game was found and repaired. Two weaknesses of the camp rules are open and need a decision.**

| Commit | Content |
| --- | --- |
| `56607e25` | The audit of test builds shows health and items of living people |
| `494a6268` | Repair of the game: a zombie keeps its place at a target between two strikes |
| `badb80a3` | Task 1: `belongings` |
| `1eca1767` | Task 2: `archetypes`, and the judges of task 3 |
| `8fbcb26e` | Task 3: `retreat` and `barriers` |
| `dd719d1c` | Task 4: limits from measurement |
| `c96291ec` | A repair of the judge data: a meal between two audit rows |
| `ede20d76` | Two repairs against chance: a standstill in `archetypes`, a zombie that is home at once in `nights` |
| `982babc6` | A third repair against chance: a spit that starts and ends within one step. It also raised the limit of `archetypes` to 260 s from a failed run, which was wrong |
| `d610d158` | The limit of `archetypes` is 250 s again, 1.4 times its slowest pass |

## Final run

Run `cd26e308-b2b1-4a9d-acb2-5ae1e7035c12`, revision `d610d158f4259a2ee1d0338d407b423472a94ee6`, clean tree, started 2026-12-24T07:51:12Z, 15 min 5 s with the build: **10 of 10 passed**, which are the eight rows of `campaign.headless`, `basic.strict-build` and `basic.repository`.

| Row | This run | Slowest pass | Allowance |
| --- | ---: | ---: | ---: |
| `campaign.headless.nights` | 115.5 s | 120.7 s | 170 s |
| `campaign.headless.sources` | 72.1 s | 86.0 s | 130 s |
| `campaign.headless.defenders` | 13.2 s | 15.1 s | 60 s |
| `campaign.headless.retaliation` | 24.9 s | 24.9 s | 60 s |
| `campaign.headless.archetypes` | 167.1 s | 178.4 s | 250 s |
| `campaign.headless.belongings` | 112.6 s | 115.8 s | 170 s |
| `campaign.headless.retreat` | 244.6 s | 246.2 s | 350 s |
| `campaign.headless.barriers` | 63.0 s | 64.1 s | 90 s |

**Chance.** The fights are not the same in every run, because real time also runs between two steps. The passes of each new row, with my own runner and with `check.cjs`: in their last form `belongings` passed 9 of 9, `retreat` 8 of 8 full runs, and `barriers` every one of at least 8. `archetypes` failed several times on its way, each time for another reason. Each reason was found in the stored run and is repaired below. In its last form it passed 6 of 6. The two runs that failed only at a judge (the meal and the spit) pass offline with the repaired reading. The run with the standstill ran out of time, so it could not be judged again, and its folder is deleted. The repaired `nights` passed 4 of 4. In the final run `zombie-000047` really went home between the two rows, so the repair was needed there and worked.

An earlier group run, `d1f902b2` on `c96291ec`, passed 8 of 10. It found the standstill in `archetypes` and the chance in `nights`. A single run of `archetypes` on `ede20d76` found the spit.

Other checks: `campaign-drivers.test.cjs`, `camp-drivers.test.cjs` and `catalog.test.cjs` 526 of 526. `ArchitectureRuleTests` and `NamespaceRuleTests` 18 of 18, alone, on the final C# code. After the repair of the game: `ZombieTargetTests`, `ZombieRetreatTests`, `ZombieArchetypeTests`, `SpitAndAcidTests`, `ZombieAmmunitionTests`, `CampaignFixtureTests`, `CampaignConvergenceTests` 232 of 232, and `CampaignCostTests` 43 of 43.

## What the seven kinds showed

- All seven come in the first waves of the two third portals of `camp-siege`. Maximum health is the table value for each, and the walk is within 0.1 percent of the table speed. The heaviest zombie carried 11.4 kg, so no load factor was needed.
- At most 6 zombies struck one structure and at most 3 one survivor. The limits were really reached.
- 8 to 39 spits flew in a run, 8 in the final one. Each ended at most once, at a survivor or a wall. 0 to 2 in a run ended without an impact.
- The bloater died beside 1 to 23 people, the player among them. Its burst and its stain took nothing from anybody: no health, no speed (3 u/s before and in the stain) and no condition. One burst was judged in each run.
- The open point of 08-25 is closed: spits, splashes, bursts and stains in `campaign.Effect` fit the public rows in every record.

### Waves of `camp-siege` for 08-38

The seed comes from the mode, so these waves are the same in every run.

| Wave | Kinds |
| --- | --- |
| `wave.defense.right.portal.3.1` | 2 shamblers, **bloater**, brute, 4 archers, 2 **spitters**, 4 armored |
| `wave.defense.right.portal.3.2` | 2 spitters, brute, 6 runners, 2 shamblers, archer, 2 armored |
| `wave.defense.right.portal.3.3` | spitter, 8 shamblers, armored, runner, 2 bloaters, archer |
| `wave.defense.right.portal.3.4` | 4 shamblers, 5 runners, 2 brutes, 2 spitters, armored |
| `wave.defense.left.portal.3.1` | 7 shamblers, archer, spitter, 3 runners, brute, armored |
| `wave.defense.left.portal.3.2` | 3 shamblers, 2 spitters, 4 armored, 3 runners, 2 archers |
| `wave.defense.right.portal.1.1` | 5 shamblers, runner |
| `wave.defense.left.portal.1.1` | 5 shamblers, runner |

The first wave of `right.portal.3` holds a spitter and a bloater together. The bloater needs about 254 s to the wall.

### Belongings, retreat and barriers

- **Belongings.** Four corpses were judged in the final run: a runner, two shamblers and an archer with 5 shots. Two hits on `right.portal.3` were enough. Four archers shot 5 to 8 times, and each arrow was paid.
- **Retreat.** Ten exits were judged in one case: three on the right side in the first run, seven in the second run. The kept zombie of `camp-portal` is `zombie-000001`, a shambler with fists and the first one of `left.portal.3`. It has the same five items from the spawn to the second dawn. The row shoots nobody, because this zombie fits.
- **Barriers.** The survivor stopped at 99,000 subunits, the face of `right.portal.1`, and never got farther in 1,743 records with a jump, a sprint and a step of 60,000 ms. After the fall of the portal the same key carried him to 320,000.

## Fault of the game, found and repaired

**A zombie lost its place at a target between two strikes.** Three zombies may strike one survivor. A place was counted only while a strike went on, so a nearer zombie took it during the pause of another one, and four zombies struck one survivor within half a second. Seen at `survivor-04` in a real siege. `ContactSlots` now keeps the place of a zombie whose interval still runs. The new test `ZombieTargetTests.Slot_OfACoolingZombie_IsNotTaken` was red before.

This changes three of the 23 digests. With the new rule switched off all 23 are as before, so it is the only cause:

| Scene | New digest |
| --- | --- |
| `retreat-morning 68` | `78b21dd8adaa75c17265c6e425dda63d8370bb537d6a4b2ec17e2f580b1baea1` |
| `siege-night 68` | `96d21564be47aa73b526c43e3fa7a0afa9776fb18632304895090316043c42c9` |
| `squad-morning 68` | `0b71ddc95dc70e3ceba74a47f45fa72dc676d04e4d49f40cf0354dc0ac218d00` |

## Open: in daylight the warriors leave the walls to carry loot

**Seen.** In one of the `archetypes` runs, at 294,000 to 335,000 ms, almost all 24 warriors of both sides and the four workers went out to the corpses on the left side at -60 to -90 u. Twelve zombies came from the right at the same time, 30 to 60 u away. Nobody stood at the right wall. The wall fell at 315,000 and the main building of tier 2 at 354,592 ms: `CAMPAIGN_RUN_ENDED MainDestroyed`. 25 people were still alive.

**Cause.** `HaulDuty` lets a warrior at its post start a trip in daylight as long as no zombie is within the local reach of 12 u. An open wave and zombies on their way do not count. So this follows the present code and `CampHaulTests.HaulWarrior_AtPost_HaulsAndReturns`. The version 0.1 specification says "Warriors defend or follow their current assault order before hauling", which reads as if it should not happen.

**Why it is not repaired here.** It needs a new rule: what counts as an attack on a side, and what a warrior does who is already on a trip. That changes the camp duties, their tests, several digests and the balance.

**Proposed U entry.** A warrior starts no hauling trip while a wave is open at a portal of its side or a zombie in Attack lives on its side. A warrior on a trip without cargo turns back then; one with cargo brings it home. Workers, gatherers and hunters stay as they are.

## Open: no warrior goes for a spitter that shoots at a wall

**Seen.** In one `archetypes` run a spitter stood at -43 u and spat at `left.wall.1` for 150 s, until the row ran out of time. No warrior went for it. I looked at eight later runs. In two of them the player shot a standing zombie, four shots each time.

**Cause.** A spitter reaches a wall from 16 u, and a warrior goes only for a zombie within 12 u of him. Both follow the rules. A wall of tier 1 falls to one spitter in about a minute, a wall of tier 3 in about nine minutes. AC-10 says that defenders prioritize nearby attackers, and a spitter at 16 u is not near by this measure.

**Proposed U entry.** A warrior on guard also goes for a zombie that has hit a structure of his side in the last 5 s. Until then the player must kill such a spitter himself, and that works: four shots from 22 u in the real game.

## Faults of the scripts, found and repaired

| Fault | Repair |
| --- | --- |
| Strikes at a structure were a matter of chance, because the warriors meet nearly every zombie first | A tower of tier 2 stands alone at the second place, and six zombies of `left.portal.1` come to it together with the seven shamblers. If still no two strike it at once, the portal is hit again, at most six times |
| The camp fell in one run, see above | Walls and main building get tier 3 before the first hit. The judges did not change |
| The player was shot while he waited | He waits between both fights, 26 u from every zombie, and crosses a stain only when no archer or spitter is near his way |
| `speedOf` measured archers that had stopped for a shot, and looked for a zombie without a target | It measures only farther out than 110 u |
| `acidEffect` took healing by rest and food for an effect, and counted one wear share for two pieces of armor | Rest, food and the share of each worn piece from the content files explain it |
| A survivor took fruit from the stash and ate it between two audit rows, so `acidEffect` saw 15 health without a cause. This failed one run | A gain is explained by rest or by one meal of the food table, any other gain is not. The stored run passes with it |
| A spit at a target close by started and ended within one step, so no record showed it in the air | `flownSpits` takes the shot of the spitter as its flight, if time and distance fit |
| A spitter kept the fight open, see above | When nobody has moved for 15 s, the player shoots the nearest zombie from 22 u |
| `nights` (08-34) failed once: a runner that came 528 ms before the dawn was already home in the next audit row, which is right | `wentHome` finds a zombie that was near enough to its portal and left no body. The others are compared as before |
| The stash reader opened more than 16 windows | It reads containers in batches of 16 |
| Belts of the dead looked like a gift of the clearing | Items that any zombie or person carried are known |
| A step got a negative size, because time went on between two reads | The rest is read once for each step |

## Helpers for the later plans

All are in `helpers` of `campaign-headless.cjs`. The judges are exported by the module, `deathLoot` and `acidEffect` in `rules`.

| Name | Arguments | Returns |
| --- | --- | --- |
| `shootAt` | `state, peer, x, height` | One full shot of the player's bow: `{status, at, from, x}`. Tried in the real game at 17 to 27 u |
| `equip` | `state, peer, definition, slot` | Nothing. Takes an item from the stash, at the main building |
| `orderSite`, `orderMain` | `state, peer, content, id, kind` and `state, peer, content, tier` | One paid order: `{Id, Kind, at, charged}` |
| `waitWorks` | `state, peer, orders, until, edges` | The time at which all are finished, else `CAMPAIGN_WORKS <sites>` |
| `combatSpan` | `state, peer, before, content` | Strikes, contacts, spits, impacts, effects, bursts and places of a fight |
| `remains`, `livesOf` | `state, peer, before` and `rows, shots` | Bodies and shots, and the life of each zombie |
| `endsOf` | `content, rows, told, older` | The end of each retreating zombie: left, killed or alive |
| `mostAttackers` | `contacts` | The highest number at a structure and at a survivor |
| `standing`, `finishOff` | `rows, now` and `state, peer, target` | Zombies that have not moved for 15 s, and one shot at one of them from 22 u |
| `wentHome` | `content, before, after, dead` | IDs of zombies that left between two rows |
| `clearWay`, `boldWay`, `postBehind`, `postBetween` | Audit rows | Where the player can walk and wait |

Judges: `contactLimits`, `oneHitPerSpit`, `effectCounts`, `variantTraits`, `arrowsFall`, `spawnLoot`, `stashKept`, `retreatSet`, `retreatTarget`, `exitClean`, `noJump`, `duskChange`, `behindBarrier`, and the calculation `holdTime`.

## Deviations from the plan

1. **Repair of the game** in `ContactSlots.cs` (rule 1), with its own test and commit.
2. **The audit of test builds has a new member `People`** with ID, health and items. Without it nobody can compare a stash or a wound. It exists only in debug builds and stands in `_testOnly` of `CampaignFixtureTests`. The count of members in `CampaignConvergenceTests` went from 16 to 17. This phase created both test files (U-43).
3. **`archetypes` builds first and hits a third portal**, see the faults of the scripts. The plan did not ask for works. The number of required kinds and all limits are those of the plan.
4. **`belongings`, step 6.** The camp events name no visit at the stash. `stashKept` checks instead where each item was: what is new came from a zombie or a person, and what is gone is with a person.
5. **`speedOf` takes the content tables**, not only the items, because the load limits stand in `survivors.json`.
6. **`nights` of 08-34 changed** in the data for its judge `difficulty`, see the faults of the scripts. The judge itself is the same.
7. **The judges of task 3 are in the commit of task 2**, because both were written together with their self-tests.
8. **The judge tests were not red first.** They were written with their judges. Each judge refuses more than four damaged samples.

## Parts that stay with Tier 1

| Part | Class |
| --- | --- |
| Bounds and seeds of the draws (AC-12) | `ZombieLoadoutTests` |
| Exhausted reserves, broken weapons, no room (AC-13) | `ZombieAmmunitionTests`, `ZombieLoadoutTests` |
| Exact tie of two targets of a spit (AC-15) | `SpitAndAcidTests` |
| An arrival or a hit exactly on dusk or dawn (AC-33, AC-34) | `ZombieRetreatTests` |
| A survivor on the far side of a living portal (AC-04) | `PortalBarrierTests` |

## Points for later plans

- **Frame files.** `retreat` alone writes 1.05 GB, a little more than the 1 GB that the plan names. `archetypes` writes 0.8 to 1.0 GB, and the whole group about 4.5 GB in one file. No proof was shortened for it.
- A row with a long daylight fight in `camp-siege` can lose its camp while the warriors carry loot. Build tier 3 first, or let the fight run at night.
- `CampEvents` are short. Read the end of works from `Sites`.
- `camp-portal` starts the player away from the stash. Call `toMain` first.

## Not checked

- The shots in `retreat` never fire, because the first zombie fits. `archetypes` fires `shootAt` in some runs. It was also tried in a probe of its own, four clear hits of eight shots at 17 to 27 u. One shot at 31 u hit nothing, and the other three are mixed with arrows of the warriors.
- No zombie above the soft load came, so the load factor of `variantTraits` is covered by its self-test only.
- No release content was touched: `CampaignAudit.cs` is a debug file and `ContactSlots.cs` is ordinary code. So no `ExportRelease` build was made.
- Linux, guests and a visible window were not used.

## Self-Check: PASSED

The files above exist, and the ten commits are on the branch.
