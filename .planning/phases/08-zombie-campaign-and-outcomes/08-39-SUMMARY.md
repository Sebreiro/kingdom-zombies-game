---
phase: 08-zombie-campaign-and-outcomes
plan: "39"
subsystem: campaign-scenarios
status: complete
tags: [scenarios, window, lan, judges, pictures, dry-run]
requires: ["08-38"]
provides: [campaign.lan, campaign.lan.four-player, campaign-lan, tokensSpread, rosterFits, mapKept, refusedInPrompt, guestCard, cardBesideSpectator, cardBelowNotice, spectatorFocus, present]
affects: ["08-40", "08-42"]
tech-stack:
  added: []
  patterns:
    - a picture of a guest waits until his figures show the present
    - a relay on this PC holds the messages of the host, so an old offer does not depend on the speed of the network
key-files:
  created:
    - src/godot-game/tests/scenarios/campaign-lan.cjs
  modified:
    - src/godot-game/tests/scenarios/campaign-solo.cjs
    - src/godot-game/tests/scenarios/campaign-window.cjs
    - src/godot-game/tests/scenarios/campaign-window.test.cjs
    - src/godot-game/tests/scenarios/campaign-window/draws.json
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/game/foundation/campaign/CrowdReport.cs
    - src/godot-game/game/foundation/world/FoundationAppearanceCrowd.cs
    - src/godot-game/game/foundation/session/FoundationGuestReplica.cs
    - src/godot-game/tests/verification/CampaignHudTests.cs
    - src/godot-game/tests/verification/CampDefeatTests.cs
    - .planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-24
actuals:
  tokens: 49400
  tasks: 3
  commits: 8
plan_head_before: bbf9901524dd5394e6f6008c82a1527ef5cd5b7a
plan_head_after: e3ecbecbf2c76e16b9f9f5bc55263c5a1928995e
---

# Phase 8 Plan 39: Three window rows for two players Summary

**The three rows of the group `campaign.lan` are written, with procedures, limits and tested judges. No window row has run yet, and this plan opened no window. Each row went through three times or more in its last form in real games without a window, with a host and one guest. On the way a fault of the game came up: a guest lost the connection ten seconds after a defeat. It is repaired. The rows run in a window for the first time in 08-42.**

| Commit | Content |
| --- | --- |
| `b7e25a50` | The crowd of `campaign.solo.night` has a clear margin |
| `bffa48b3` | A draw record holds the host time of the drawn figures |
| `d9c3a561` | Fault of the game: a guest stays connected on the defeat screen |
| `e75b1f04` | Tasks 1 and 2: the three LAN rows, their planned forms for four players, judges, check table |
| `b07c59b4` | `campaign.solo.portal` watches 200 ms before the fall |
| `760e1bf2` | Task 3: limits, selection, ownership, the list of window rows for 08-42 |
| `77fa0194` | The night and rally rows are safe on a slow PC; `nightSound`; the map beside four names |
| `e3ecbecb` | The test of the connection also covers a guest who watches |

ZOMB-04, ARMY-03 and RUN-07 are not marked complete here, because their window rows have not run.

## The three rows

| Row | Dry run | Limit | Pictures |
| --- | --- | --- | --- |
| `campaign.lan.night` | 164 to 181 s | 360 s | 10: together, apart, map, warning and crowd, each on both screens |
| `campaign.lan.rally` | 32 to 66 s | 360 s | 8: ready, out and returning on both screens, refused and back on the guest |
| `campaign.lan.outcomes` | 80 to 95 s | 360 s | 9: victory and defeat on both, camp, watching on both, transfer, map |

The group adds 180 s for the session and 30 s for each reset. All three in one process took 320 s with the start of the games and wrote 3.5 GB.

Not every dry run passed. These stopped after the first full pass of the row, and none is hidden here:

| Row | Stop | Cause | Answer |
| --- | --- | --- | --- |
| outcomes | the guest lost the connection | fault of the game, see below | repaired |
| night | `CAMPAIGN_FRAMES 118 of 120` | both games drew only 12 to 30 pictures per second for some time; the run before had 60. What loaded the PC is not known | none; the limit stays. This can come again in 08-42 |
| night | the sound of nightfall was missing | the script noted the old sounds 1 s before nightfall, and on the slow PC the new sound was already among them | the note comes 14 s earlier, and the new judge `nightSound` also refuses a sound before nightfall |

**Passes in the last form:** night 3 of 3, rally 3 of 3, outcomes 3 of 3. The rally and the outcomes ran before the last commit changed the sound check, which only the two night rows use. All seven solo rows passed once more after the change of `shot`, and `campaign.solo.night` once more with the new sound check.

The plan expected about 250, 220 and 250 s.

## The margin of the solo night

The row needs three zombies in view in its fullest 10 s. Before, it had 3 to 10. Now five dry runs in a row had **12, 13, 11, 12 and 13**, and a sixth in one process with the other rows passed too. The LAN night had 9 to 12 on both screens.

The number varied because warriors went out for loot before nightfall and met a crowd that came one zombie after the other, once here and once there. Now the shamblers of the three left portals reach the wall together, 38 to 47 s after nightfall, and at nightfall the first is still 80 u away. The player stands 3 u in front of the wall, where his view reaches farther than the bows. The judge and its number stayed as they were.

A second weak place came up: in about half of the runs no spit came into the view. Club warriors who lived through the crowd walked up to 75 u out and killed the spitters there. The row now buys nine archers and no more clubs, so both spitters reach the wall.

## The fault of the game

After a defeat the public state no longer changes. The host repeats it, but a guest counts only a newer state as a response. So ten seconds after every defeat each guest was thrown out of the defeat screen with "Connection lost: the host stopped responding". Now a view that the guest accepts counts as a response too: each has a new number, and the host sends one every 100 ms, also after the end.

The first try, to count the repeated state, broke `Lifetime_CleanupAndDeadline_RespectBoundaries`. That test of `dev` says on purpose that a repeated state is no response, so it stayed as it is, and the repair moved. The new test `AfterDefeat_GuestStaysConnectedUntilTheHostIsSilent` was red before. It also feeds all old packets again and shows that a silent host is still lost after exactly ten seconds.

This answers the open point of U-60 (a guest whose connection drops after the defeat) for the normal case.

## Two players at one desktop

- **Focus.** `turn` gives a player the focus before each of his own actions and waits until his draw says so. No step needs the focus in both windows. The dry-run harness threw an error for each input to a window that was not in front, and none came.
- **Order of a race.** The host presses first. The guest presses after a draw of the host shows the squad.
- **An old offer.** The guest joins over a relay on this PC, which holds the messages of the host for 0.4 s in the runs and 6 s at most. So the guest really presses at an old offer. No row says how fast a message arrives.
- **Late figures.** After a step of the host time a guest draws old figures for about 17 s, because he plays them back on his own clock. This is no fault: in a real game the time never jumps. The new record field `campaign.Crowd.Elapsed` shows it, and each picture waits until the figures are at most 300 ms behind (600 ms at the moment of the picture). The two pictures after the refusal in the rally do not wait, because the words show for 6 s only.

## Judges and samples

New in `campaign-window.cjs`: `tokensSpread`, `rosterFits`, `rosterBottom`, `mapKept`, `refusedInPrompt`, `guestCard`, `cardBesideSpectator`, `cardBelowNotice`, `spectatorFocus`, `nightSound`, `present`. `cardAbove` takes the list of buttons, because a guest has only Main menu. `uncovered` accepts a dead player who watches, and an open map over the roster rows below y 112, as 08-UI-SPEC allows.

Recorded samples: `lanGuestCard`, `lanWatching`, `lanTransfer`, `lanOffer`, `lanRefused`, `lanFourMap`. Invented ones: the rows of `mapKept`, the pictures with four or moved tokens (painted), and the small worlds of the stub tests.

## Only a window can prove

- **All rows:** pixels and colours, the physical keyboard and mouse, and that the focus really goes from one window to the other.
- **Night:** two tokens and their ticks in the real picture, that the map stays open when the window really loses the focus, readable zombies, the moon, and the frame times of two games on one graphics card.
- **Rally:** that a key press right after a change of the window arrives, and the look of the refusal.
- **Outcomes:** the name labels behind the card, the layers in the real picture, and the clicks on the cards.

## Four players

One try per row without a window, with a host and three guests: night 225 s, rally 40 s, outcomes 132 s, all passed, 8.6 GB together. The first try stopped in all three rows and showed three things, which are repaired for two players too:

- The figures of a guest swing by some pictures, so a wait up to the limit of the picture was too tight. The wait now asks for 300 ms.
- The refusal shows for 6 s only, and the figures of the guest were late for longer. That picture now looks at the prompt only.
- The open map covers the lower 12 px of the fourth name in the roster. 08-UI-SPEC allows this ("roster below y 112 excepted"), so the judge allows exactly that.

This is one pass each and no proof for Phase 11.

## Which older drivers changed

None of `camp-lan.cjs`, `camp-solo.cjs`, `survivors-lan.cjs` and `survivors-rendered.cjs` changed in this plan. `survivors-rendered.cjs` changed in 08-38, so all older camp and survivors window rows are in the list for 08-42. No helper of a headless row changed. All seven solo window rows went through one more dry run, because `shot` changed.

## Selection for 08-42

39 active rows of owner 8 (18 headless, 7 solo, 3 LAN, 11 inspection), 3 planned for owner 11, 14 planned release rows. The phase-end selection against `origin/dev` has 177 rows, 85 of them with a window. No row is missing. The page [08-SCENARIOS.md](08-SCENARIOS.md) has the order, minutes, space and exact commands for all 85, about 85 minutes in nine calls; the longest needs about 30 minutes.

## Deviations from the plan

1. **Judges** are in `campaign-window.cjs` and its self-test, as in 08-38, and not in `campaign-drivers.test.cjs`.
2. **Tasks 1 and 2 share one commit**, because the three rows share one driver, and the dry runs changed them together. The check table belongs to the same commit, because its test needs it.
3. **Rally.** The plan lets the host lose the race. He cannot: he owns the state and never sees an old offer. So the host wins and the guest loses.
4. **Times of the night hits** differ from the plan: they are those of the solo night.
5. **Game files changed**: the record field, and the repair of the connection. The plan listed neither.
6. **`campaign.solo.portal`** had a race of its own from 08-38 and is repaired: it failed once, and passed four times after. **`campaign.solo.night`** got the same earlier note of the sounds as the LAN night.
7. **One new judge is looser for two pictures.** The pictures of the refusal and of the prompt after it allow any delay of the figures, because the held relay causes the delay itself.

## Checks

All on the committed code `e3ecbecb`:

| Check | Result |
| --- | --- |
| Self-tests of the window, campaign, camp and survivors drivers, the prohibitions and the catalog | 877 of 877 |
| `basic.strict-build`, `basic.repository`, `basic.pure` | passed |
| `campaign.headless.lan`, all five rows | passed |
| `camp.headless.lan.races`, `.orders`, `.spectator`, `survivors.headless.lan-privacy` | passed |
| 19 test classes for the connection, the LAN, the defeat, the crowd and the outcome | 280 of 280 |
| `ArchitectureRuleTests` and `NamespaceRuleTests`, alone | 18 of 18 |
| `check.cjs --list` | shows the three rows and their planned forms |
| The patch of the dry run | taken out; `git status` and a search find nothing of it |

Not checked: any window row, the older window rows, the headless solo rows of the campaign (nothing of them changed), and Linux.

## For the next plans

- **08-40:** look at `FoundationGuestReplica.ReceiveGuestRun`: an accepted view is a response of the host now. A guest whose connection really drops after a defeat is not tried live.
- **08-42:** run `campaign.lan.night` while nothing else loads the PC; on a loaded PC it had too few pictures twice (75 and 118 of 120). Look at the free space first. The figures of a guest, the relay and the focus are explained on the page.
- **08-42:** the host warns once per LAN run that it sends about 2,400 bytes unreliably, more than one packet (1,392). This is older behaviour and only an observation.
- **Phase 11:** the three forms for four players use the same bodies.
