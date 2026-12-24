---
phase: 08-zombie-campaign-and-outcomes
plan: "37"
subsystem: campaign-scenarios
status: complete
tags: [scenarios, headless, lan, prohibitions, judges, convergence]
requires: ["08-36"]
provides: [campaign.headless.lan, campaign-prohibitions, session, hiddenFacts, noGuestAudit, together, leaveByCard, searchRun, clickOn]
affects: ["08-38", "08-39"]
tech-stack:
  added: []
  patterns:
    - one rule for each prohibition judges live rows and recorded subjects
    - a LAN row waits for what all four peers show, never for a guessed time
key-files:
  created:
    - src/godot-game/tests/scenarios/campaign-headless-lan.cjs
    - src/godot-game/tests/scenarios/campaign-prohibitions.cjs
    - src/godot-game/tests/scenarios/campaign-prohibitions.test.cjs
    - src/godot-game/tests/scenarios/campaign-prohibitions/ (16 subjects)
  modified:
    - src/godot-game/tests/scenarios/campaign-headless.cjs
    - src/godot-game/tests/scenarios/campaign-drivers.test.cjs
    - src/godot-game/tools/game-tests/basic.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/game/foundation/automation/FoundationAutomation.cs
    - src/godot-game/game/foundation/network/ProtocolFrame.cs
    - src/godot-game/game/foundation/session/FoundationFixtureEntry.cs
    - src/godot-game/tests/verification/CampaignFixtureTests.cs
    - .planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md
decisions: []
requirements-completed: [WORLD-01, ZOMB-02, ZOMB-03, ZOMB-05, ZOMB-06, ZOMB-07, ARMY-02, RUN-07, COMBAT-07]
metrics:
  completed: 2026-12-24
actuals:
  tokens: 89800
  tasks: 4
  commits: 9
plan_head_before: dd48ff6bf3e2246e22cc196400805bec0f1c877b
plan_head_after: ebcfee4b8dddc415b5603e0383f3b957d7c45912
---

# Phase 8 Plan 37: Four peers in one campaign, and the proofs of the eight prohibitions Summary

**One host and three guests play whole campaign situations in four processes without a window, and all four show the same. Each of the eight prohibitions of the specification has one rule that judges live rows and one good and one bad subject. The group `campaign.headless` is complete with 18 rows. No fault of the game was found.**

| Commit | Content |
| --- | --- |
| `8d7acb94` | Task 1: the driver for four peers, and `waves` |
| `418e3889` | Task 2: the eight rules, their target and 16 subjects |
| `b087ea73` | Task 3: `start`, `orders`, `outcomes`, `exploration` |
| `43ba8f49` | Task 4: limits of the LAN group, page |
| `df5e39fe` | `belongings`: the waiting player stays out of the reach of bows |
| `77aaddeb` | Limits of `nights`, `belongings` and `retreat` from slower passes |
| `e29f6eaf` | The LAN rows do not depend on a calm machine any more |
| `f0c109cd` | Limit of `start` from measurement |
| `ebcfee4b` | `archetypes`: the player shoots standing spitters while others still walk |

## Final run

Run `e394a345-46ac-4380-b6dc-fb303b04e66c`, revision `ebcfee4b8dddc415b5603e0383f3b957d7c45912`, clean tree, started 2026-12-24T14:58:26Z, 21 min 15 s with the build: **18 of 18 passed**. The shared helpers changed, so all rows ran, not only the twelve of the plan.

| Row | This run | Slowest pass | Allowance |
| --- | ---: | ---: | ---: |
| `campaign.headless.nights` | 118.1 s | 129.4 s | 190 s |
| `campaign.headless.sources` | 73.5 s | 86.0 s | 130 s |
| `campaign.headless.defenders` | 13.3 s | 15.1 s | 60 s |
| `campaign.headless.retaliation` | 24.6 s | 24.9 s | 60 s |
| `campaign.headless.archetypes` | 157.9 s | 178.4 s | 250 s |
| `campaign.headless.belongings` | 110.8 s | 127.1 s | 180 s |
| `campaign.headless.retreat` | 255.3 s | 255.3 s | 360 s |
| `campaign.headless.barriers` | 60.6 s | 64.1 s | 90 s |
| `campaign.headless.assault` | 95.6 s | 96.9 s | 140 s |
| `campaign.headless.returns` | 30.4 s | 36.0 s | 60 s |
| `campaign.headless.defeat` | 26.6 s | 28.2 s | 60 s |
| `campaign.headless.victory` | 19.8 s | 22.5 s | 60 s |
| `campaign.headless.exploration` | 12.8 s | 13.2 s | 60 s |
| `campaign.headless.lan.start` | 89.0 s | 103.0 s | 150 s |
| `campaign.headless.lan.waves` | 11.5 s | 17.6 s | 60 s |
| `campaign.headless.lan.orders` | 21.4 s | 28.5 s | 60 s |
| `campaign.headless.lan.outcomes` | 28.7 s | 34.6 s | 60 s |
| `campaign.headless.lan.exploration` | 18.3 s | 27.7 s | 60 s |

The sum of all limits is 2,020 s for the solo rows and 710 s for the LAN rows. The runner allows 60 minutes for each group. Beside ten busy threads the LAN rows took up to 133 s (`start`) and 71 s (`outcomes`); these times are not in the table.

**Chance.** Three complete runs found a fault of the scripts: `c0f104d2` (`belongings`), `fcc904d3` (`start` and `outcomes`, while a program that is not mine used about six cores) and `a2226b6b` (`archetypes`). All are explained and repaired, see below. In its last form, from `e29f6eaf` on, each of the five LAN rows passed four of four: `16cf6b20` beside ten busy threads, `b8528cae`, `a2226b6b` and the final run. `outcomes` got one more change after `16cf6b20`; its first pass is `032a468e`, also beside ten busy threads. Before that the LAN rows had passed four complete groups (`22f51fd3`, `789c331f`, `c0f104d2`, `d6c84152`). `belongings` passed five of five with its repair, and `archetypes` five of five with its own.

**Other checks.** `campaign-drivers.test.cjs`, `campaign-prohibitions.test.cjs` and `catalog.test.cjs` pass. `CampaignFixtureTests` 51 of 51. `ArchitectureRuleTests` and `NamespaceRuleTests` 18 of 18, alone, on the final C# code. `basic.pure` passes on `f0c109cd` in 190.4 s of the allowed 240 s, 240.0 s for the whole call; after that only drivers and the page changed. No rule of the game changed, so `CampaignCostTests` and the 23 digests were not run.

**`basic.repository`.** Before this plan the whole call took about 95 s (run `1ab6c85c`, `dd48ff6b`; read from the times of the call, because its record is deleted). At the end it took 82.9 s (run `52045756`, `ebcfee4b`): 46.3 s preparation and 36.3 s for the checks. The new target alone needs 0.3 s.

**Release.** A real `ExportRelease` build was made once. The game DLL has none of the names of the test actions (`fixture-portal-attack`, `fixture-structure-attack`, `click-control`, `campaign-continue`, `camp-siege`).

## What the four peers showed

| Row | What all four had in common |
| --- | --- |
| `start` | Eight survivors with the same IDs, 2,000 money, 24 kinds of items, main building tier 1, 22 empty sites, six portals with 2,500 health. The same start and the same waves with one and with four players on seed 1583758744: night 2 has two waves of six |
| `waves` | The host destroys an unknown portal. One retaliation wave comes on each side at once, and no peer gets a cue or a notice. The zombies of the known portal are on all four peers with the same IDs and places, those on unknown ground on none. A guest who asks for `fixture-portal-attack` gets `AccessLost`, and no portal loses health |
| `orders` | Eight ready on the left side from 17 warriors. guest-1 and guest-2 press E in one moment. One of them sends the squad and pays 25, from 500 to 475. The other one gets `SquadOut` and keeps his 500. Both guests have won this race in some run. guest-3 joins while the squad is out and takes over `survivor-04`; seven stay and nobody replaces him. The refused guest calls the squad back, free |
| `outcomes` | The victory card on all peers. Continue of a guest closes nothing. The host closes the card, and it is gone on all in one moment. The defeat names `MainDestroyed` and the victory of day 1. One cue for each end on each peer. A later join is refused with `Ended: the run of this session is lost.` |
| `exploration` | The same ground from -101,093 to 101,179 on all peers. The dead player watches three teammates. The fall of an unknown portal gives no mark, cue or notice for 10 s |

**Privacy.** No guest folder has an audit. No guest frame or record has the seed, a queue, a defender delay, a retaliation, an unknown portal or a hidden zombie. The check is not blind: a temporary build with the seed in the rally row failed with `CAMPAIGN_LEAK guest-1 Seed`.

**Held key press of a guest (U-63).** `start` holds Enter on the tab People while the host takes one stack of money, so the inventory of the guest is drawn again during the press. After the release the tab opens once. With the repair `HeldPress` taken out for one build the row failed with `SUBJECT_TIMEOUT the held tab opens`. Only Enter was tried, not the left mouse button.

**Broken on purpose.** With a squad that keeps the taken survivor, `orders` failed with `takenOver: the order still names survivor-04`. With everything visible, `exploration` failed at `both portals on all peers`. All of this is taken back.

## Proofs of the eight prohibitions

`gsd-tools check prohibition-enforcement` is green for all eight. Without a subject the target ends with 0.

| Rule | Good | Bad | Answer to the bad subject |
| --- | --- | --- | --- |
| `death-loot` | 0 | 1 | `zombie-000006 item 266 IT-02 grew from 27 to 28` |
| `acid-effect` | 0 | 1 | `exposed survivor-05 lost 5 health, explained 0` |
| `difficulty` | 0 | 1 | `4 players have other waves than 1 with seed 7` |
| `defender-cue` | 0 | 1 | `cue 35615:Campaign:portal.warning at 35615` |
| `retaliation-notice` | 0 | 1 | `text A portal was destroyed at 7962` |
| `living-count` | 0 | 1 | `spawn 1 of 6 came 5078 ms after the start, due at 0` |
| `rally-charge` | 0 | 1 | `order 1 (send, NotEnoughReady) took 25 from solo, not 0` |
| `hidden-place` | 0 | 1 | `solo record 101 marks portal right.portal.2 at 190000` |

The rules moved out of the solo driver. Twelve old records and 3,865 damaged samples gave the same result before and after the move.

## Faults of the scripts, found and repaired

| Fault | Repair |
| --- | --- |
| `belongings` lost its player once (run `c0f104d2`). Four zombie archers stood at 39 u and shot the wall at 25 u down, and then the player at 22 u, who had waited for a zombie without a bow. The records show each arrow, and the game is right | The waiting place counts 26 u from everybody who shoots, with or without a wall |
| `start` failed once with `FRAME_SPAN_GAP`. After the two nights the driver read three guests for the first time in minutes, some 400 MB at once. The shared reader keeps only the newest 256 records, so records of the host were lost for the driver. The files of all four peers were complete | The campaign drivers read on in the file from where they stopped, and the waits read all peers. A number that is missing in the file still fails. The new test `CampaignReading_ManyRecordsAtOnce_KeepsAll` gives 700 records at once |
| `archetypes` failed once, at `a burst with a survivor beside it was judged`. Its seed gives one bloater. Two spitters stood at 43 u and spat at the wall for 40 s, out of the reach of all warriors. The player shoots standing zombies, but only when none moves, so he came too late, and they barred his way into the stain for its 20 s. The records show that the game is right | A standing zombie that shoots is shot also while others walk far away. In three of four runs after that the bloater reached the wall, and in all four 9 to 12 bodies and buildings were judged at its burst |
| `outcomes` failed once. The other survivors came to the fire in long steps, stopped at -1.6 u in the way of the arrows, and the row waited 28 s. Then a zombie killed three players at -15 u, and the row waits for players who live. The game is right | They come in steps of 250 ms. The players wait at -30 u, and guest-3 goes back there after he has joined again |
| The run could end between the look of the driver and its next arrow, and the refusal stopped the host. The same chance was in the solo rows `defeat` and `victory` | The refusal is acknowledged in test builds, and the row accepts it only when the audit has the defeat |
| A zombie at 101,175.4 is shown as 101,180, because public places are rounded. The rule took it for a zombie outside the ground of 101,176. Solo `exploration` could fail the same way | The reader undoes the rounding, at most 5 subunits |
| `readySide` did not count the players' own warriors | It plans one more for each |
| `outcomes`: a test press on a card button did nothing, because the UI specification gives these buttons only to the mouse | New test action `click-control`, a real press of the left button |
| The host player died while he waited on the side of the zombies | All players wait on the other side |
| The spectator follows a teammate only after the button `NextTeammate` | The row presses it |
| The count of the stash left the host on its last page, and one helper added all frames again and again | Page selected again, frames read once |

## Fault of the game

None found.

## Deviations from the plan

1. **`difficulty` is used only in part in `start`.** No stage begins there. The row checks the number of players, and `nights` checks the rest.
2. **In `camp-siege` the marks of the own camp are not judged as hidden places.** Border, tower and wall belong to the camp.
3. **The prompt record holds the ID of the text.** The row checks `campaign.rally.send-failed`. The sentence itself is proved in `RallyPromptTests`.
4. **New test actions:** a guest can ask for `fixture-portal-attack`, and `click-control`. The names stand in `_testOnly` of `CampaignFixtureTests`, which this phase created (U-43).
5. **The solo driver changed**, see the faults. The player of `belongings` and of `archetypes` acts in another way than 08-35 describes. What these rows prove is the same.
6. **Four limits grew**, `nights`, `belongings`, `retreat` and `start`, because passes were slower than before. The factor of 1.4 is the same.
7. **The rule tests were not red first.** They were written with their rules, and each refuses damaged samples.

## Helpers for the later plans

| Name | Use |
| --- | --- |
| `session` | One host and three guests, with the mode and the seed |
| `hiddenFacts`, `noGuestAudit` | What a guest must never have |
| `together`, `sameStart`, `sameWaves`, `takenOver` | What all peers must share, for one host time |
| `stream`, `framesAfter` | Records of a peer without a gap, also when the driver was away. Use these and not those of `camp-headless.cjs` |
| `gather` | Everybody comes to the fire in short steps |
| `raceToSend` | Two peers press E in one moment, at most three rounds. Not exported yet |
| `leaveByCard`, `clickOn` | Leave a run with the mouse on the end card |
| `rules` in `campaign-prohibitions.cjs` | The eight rules for any records |

## What four local processes do not prove

- Two computers, a real network, loss and delay. The physical LAN check of the release has to show them.
- Linux, and a visible window. The windowed LAN rows belong to later plans.
- The left mouse button for the held press of a guest.

## Remarks on the balance, for the creator

- Four zombie archers at 39 u destroyed a small wall at 25 u in about 6 s, and no warrior behind it answered, because the warriors' bows reach 16 u from their place. A player behind the wall can then die from four arrows at once.
- Two spitters at 43 u spat at the wall at 25 u for 40 s, and no warrior went for them. This is the same as the remark of 08-35. A camp needs a tower or the player for them.
- 17 warriors gave eight ready ones on one side.

## Points for later plans

- The solo row `victory` still lets its player wait at -15 u. A zombie can kill him there. The row takes both causes of a defeat, so it does not fail then.
- `stream` and `framesAfter` of `camp-headless.cjs` and `survivors-headless.cjs` still lose records after more than 256 at once. Those rows were not changed.
- The host writes a warning that a state of 2,319 bytes is sent unreliably above the packet size of 1,392 bytes. This is older than this plan and was not touched.
- The wait for a race is not a promise that both presses are in one moment. `raceToSend` proves it from the records and tries again.

## Not checked

- Everything of the section about four local processes.
- `basic.repository` on a fresh clone: the hosted run of the push shows it.

## Self-Check: PASSED

The files above exist, and the commits are on the branch.
