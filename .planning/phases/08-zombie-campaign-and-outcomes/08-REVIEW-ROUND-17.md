# Review round 17: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `b4dc72b23c1560221e86b99c82275b8c1c2143d4`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 17, lane L01: the repair b4dc72b2 and the two rally rows to their end

Commit b4dc72b2, parent 2c02a516. Result: **accepted. No finding (P0 0, P1 0, P2 0, P3 0).** No judge on the way contradicts the present game.

Read completely: the diff, `rallyCase` and `leftPortal`, `contestedSend`, `refusedAway`, `oneSquad`, `openRoad`, the judges they use, `RallyText`, `RallyPrompt`, `RallyPanel`, `PortalFlash`, `PortalStage`, the diff of `RallyOffer`. In part: `campaign-window.cjs`, `campaign-window.test.cjs`, `campaign-headless-lan.cjs`, `survivors-rendered.cjs`, `RallyActions`, `PortalView`. The four-player variants were not read.

#### 1. The repair

- Right: `promptNames` takes the lines from the same rule as `promptState`, and the game leaves out exactly these two lines (`RallyText.View`: `Portal` and `Squad` are null in Returning).
- Nothing is lost: `rallyReason` is wanted whenever the record has a reason, as before. In `expanded` the names are the same six as before.
- Replay on the draws of the present game: every prompt draw of the left rally in 0205b48a and fae2e528 passes `promptFits` (no message at any state change), so do the 6 saved rally pictures of the solo run. The expanded picture passes `textFits` with the new names.
- No other user of `rallyTexts` is left.
- The self-test can fail. Broken copies: old rule (all five lines) red, without `textFits` red, without the offer red. **Without `promptState` in `promptFits` all 176 tests stay green**; see suggestion 1.

#### 2. Solo row from the red step

| Step | Evidence | Would a correct game pass? |
| --- | --- | --- |
| Picture `returning` | 72 of 72 draws of the return pass | yes, replayed |
| `warriorsCounted` | 331 draws, from the offer to after the return, null; 3 warriors changed the side in it. One warrior too many is refused | yes, replayed |
| Main building, prompt gone, camp window | same steps passed in 5e347262; the code of the steps did not change | yes, by the old recording |
| Walk, picture `intact` | 22 draws near the first left portal (from -72.6 u): `stageLook`, `uncovered`, `settledView` pass, stage Intact, no zombie | yes, replayed |
| Flash: state | 45 draws within 150 ms after a hit at the right portal: `stageLook` null in all. The glow is another node than `Rocks`, so `Rocks` stays 0 | yes, replayed on the other portal |
| Flash: picture | 1 damage starts a full flash. The rest of the game between flashes is 500 ms, the driver waits 600 ms. Two real pictures without a flash are refused (1.10 instead of 1.40) | yes, by code and round 11; no real picture of a flash exists |
| Beam | 9 of 9 real clip pictures from 1,446 to 3,062 ms pass `beamRight` with the real ruin; 1,246 and 3,261 ms are refused | yes, replayed at the right portal |
| Beam at the left portal | the picture at 1,286 ms is 545 art pixels wide and goes from -21 to 524; the view needs 184 | yes, computed |
| Ruin | 407 draws of clip and ruin pass `stageLook`; gaps of draws 17 ms, at most 50 ms, against 286 ms of room for the second beam picture | yes, replayed |

#### 3. LAN row from the red step

| Step | Evidence | Would a correct game pass? |
| --- | --- | --- |
| Picture `returning` | host 56 of 56, guest 64 of 64 | yes, replayed |
| `converge` while they walk | 831 common moments of host and guest, 64 of them Returning: the public world is equal in all | yes, replayed |
| Purses | host always 215, guest 500 then 475, over the whole trip | yes, replayed |
| `warriorsCounted` | first draw is the offer of the host as in the row: host 729 draws null, guest 831 draws null; broken numbers refused | yes, replayed |
| The squad gets ready | 9 stationed and 8 ready in the first draw after the return, the key works 1.0 s later. The wait passes at once because no reason shows in this second; `contestedSend` then waits for the key itself | yes, replayed |
| Contested send, `refused` | draws of 10790e6e: Out, "Squad not sent: ...", `promptFits` null. A refusal is no message that a new world ends (`Outdated` gives false) | yes, old draws with the new judge, and code |
| Away and back | the prompt is gone 310 ms and back 580 ms after the word (limit 6,000 ms); without a message, `promptFits` null | yes, replayed |
| `refusedAway`: way | the guest stops at -18.69 u, the limit is -16.5 u, so 2.2 u in a limit of 3 s. `look` moves only the pointer. The road was never frozen long enough for the 10 s limit of the game | yes, computed |
| `refusedAway`: answer | `RallyActions.Recall` asks for the reach before the order, so OutOfReach. The panel reads the offer before the answer, so the text goes to the slot | yes, by code |
| `refusedAway`: slot | "Squad not recalled: You are out of reach." put into a real settled draw of the guest of fae2e528 with widths 330, 480 and 580: `settledView`, `screenKept`, `uncovered`, `refusedInSlot` pass | yes, with an inserted notice |
| Squad still out | it has 55 u to go at 3 u/s and left about 6 s before | yes, computed |

The road runs in the process of the driver. While the driver reads a long file, the guest gets nothing. The new `warriorsCounted` reads only the draws of the trip for each player. I estimate less than the 1.5 s that the guest already stood still at the end of the row in 10790e6e (not measured). I see no danger.

#### 4. Suggestions (no finding)

1. One line in `PromptFits_EachState_WantsTheLinesThatShow` with a wrong word, for example `at(rallyCounts).text = 'x'` and "says". Today nobody would notice if `promptFits` lost `promptState`. The code is right now, so this does not have to come before the window run.

#### 5. Checks

- `node --test campaign-window.test.cjs`: 176 of 176. The same file with four broken copies in memory.
- `replay4.cjs` and own scripts in `L01-try` over 0205b48a, fae2e528, 10790e6e and 5e347262.
- Not done: no game, no window, no build, no `check.cjs`. Nobody has yet seen a real picture of the flash, of the beam at the left portal or of the refusal in the notice slot. The load of the PC in the next pass cannot be judged from here.

## Review round 17, lane L02: judges that contradict the changed game

HEAD b4dc72b2. Compared with 420ea248, the commit of the first window pass. Read-only: no tracked file changed, no build, no engine, no window.

#### Result

**No finding.** No further driver, recipe, required case or judge was found that still wants the old picture. IDs R17-L02-01 and up are not used.

This rests mostly on reading. Replays on recorded draws cover the parts named under "Checks run". Three parts have no window evidence with the present code (see "Questions and suggestions").

#### Changes since 420ea248 and their readers

| Change in game or hub | Readers checked | Would a correct game pass? |
| --- | --- | --- |
| Rally: `Stationed` counts returned members, `OnTheWay` leaves them out (`RallyOffer.cs`) | `warriorsCounted`, `rallyCounts` (campaign-window.cjs), `notCured` (campaign-lan.cjs), campaign-headless.cjs 3253-3309, 3923, campaign-headless-lan.cjs 589-676 | Yes. Replayed for solo, host and guest |
| Rally prompt: no portal line and no squad line in the state Returning, "1 archer" | `promptLines`, `promptNames`, `promptFits`; campaign-solo.cjs 503-600 and the expanded prompt; `promptOf` in campaign-lan.cjs 358; cases/text-data.cjs 120 | Yes. Replayed for None, Out and Returning. campaign.inspection has no recipe of this state |
| Rally messages go when they are no longer true (`Outdated`, `Done`) | `refusedInPrompt`, `wordGone`, `refusedInSlot`, `refusedAway` | Yes, by reading: a refusal is not touched by `Outdated` |
| World hint with a fixed line break, hint and roster at z 15 | game-tests/headless.cjs 35, `hintFits` (camp-solo.cjs 107), `uncovered` | Yes. The box is 97 px high and uncut before and after |
| Inventory (PR #54): double click opens or uses, new key hints, smaller gaps | `bandsKept`, `vitalsKept`, `settledView`, `actionRowUncovered`, `campHeader`, `stashLayout`, `clamped`; `run.bagWindow`; survivors-rendered.cjs 575 | Yes. Replayed. No window driver opens or eats with one left click |
| `click-world` with `double` | survivors-headless.cjs only | Yes |
| Portals: stones 0/6/13/13/13, rocks fade in 1,000 ms, `Debris` and `Rocks` in the record, ruin 2 px further | `stageLook`, campaign-records.cjs 47, `damagedAtNight`, campaign-headless.cjs 4650 | Yes. Intact to ruin passed in campaign.solo.portal (0205b48a) |
| Banner, tower archers, ruin layer, map opacity, clouds, effects, order of figures | the campaign judges, `builtAppearance` | Yes. The campaign judges passed in the second pass |
| Hub: `Warnings` is a Control at z 6 that ignores the mouse | campaign-inspection.cjs 284 and 320, cases/ui-camp.cjs 174-201, required cases | Yes, by reading. The messages end at y 192 and the map begins at y 240 |
| Hub: portal stones by `PortalStage.Stone`, one more ruin sprite | rendered-contracts.cjs 100-102 (index 275), cases/world.cjs 346-348 (84 = 6 x 14) | Yes, by reading. The new sprite comes after the first stone, so 275 stays right |
| Hub sample texts "after 10 seconds" | all scripts and json searched | Yes. Nobody holds the old text or source ID |
| hub-smoke: its 180 s begin after import and build | hub-smoke.cjs 136 | Yes |

`gameplay-checks` and `lan-checks` did not change. They read no hint, no click text and no layer. `survivors-inspection.cjs` reads no text or node that changed.

#### Checks run

- `node --test` of campaign-window, campaign-drivers, camp-drivers and survivors-drivers: all pass.
- The camp judges over the full-screen draws of the second pass (0205b48a, both solo sessions, and the host of fae2e528). Header, layout and vitals hold in every draw. Single draws fail the bands, the action row, the clamping or the settled view (for example 5680 and 9610). They are one-draw changes next to good draws, and `shot` waits for a good one. The causes of these single draws were not looked up.
- `warriorsCounted` and `promptFits` over 401 prompt draws each of host and guest in fae2e528: no complaint. `replay4.cjs` on `ret2.ndjson` gives 215 good draws. On the two short LAN files it says "the first draw is not the offer before the squad goes", because these files are cut; the full draws do not have this problem.
- `stageLook` with `right.portal.1` after a hit: right in all 46 draws. They end 517 ms after the hit, so **no recorded draw is inside the span of 600 to 1,900 ms** that `damagedAtNight` wants.

#### Questions and suggestions

These are gaps in the evidence, not faults.

1. **`refusedAway` (campaign-lan.cjs, after `contestedSend`) has never run in a window.** It came after the first pass (d786513c), and the LAN rally row of fae2e528 ended before it, at "returning". `contestedSend` and the way back passed only at 420ea248. By reading it is right. Round 11 already checked that the states and the answer come in one order.
2. **`damagedAtNight` (camp-solo.cjs 2101) has never run in a window.** By reading it is right.
3. **`camp.solo.repairs` after its three arrows** (quote, dip, ruin, rebuild, tower archer) has never passed in a window with Phase 8 code. The row ended red there in 8a3e9e14. The new arrow pace itself passed in campaign.solo.defeat.

Suggestion: run `camp.solo` and the two rally rows first. A leftover of this kind is most likely there.

#### Not checked

- No row was run. camp.solo, camp.lan, survivors, both inspection groups, gameplay-checks, lan-checks and hub-navigation have no result at HEAD from this lane.
- The hub answers (index 275, count 84, mouse filter) are from the code and not from a running hub.
- The held-out, character and collection rows were only searched for changed texts and nodes.
- `clearShot` and the target of the tower guard in `repairsCase` against Phase 8 zombies.
- The hint sentence "Rest is unsafe with an enemy nearby." with the new line break: no recorded draw shows it.
- The four-player rows and Linux.
