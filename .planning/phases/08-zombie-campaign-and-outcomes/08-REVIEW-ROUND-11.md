# Review round 11: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `a78d3d1e57095fe8613f6a1681e3a7fcdc2174c7`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 11, lane L01: new pictures in the window drivers

#### 1. Lane, commit and files

Scope `9497f3f4..647331ac` (commits 2425a055, 63fcb1c4, d786513c, 647331ac), read from a copy of commit 647331ac.

Read completely: the diff (6 files), `campaign-solo.cjs`, `campaign-window.cjs`, `survivors-rendered.cjs`, `tools/lan-checks/rendered.cjs`, `PortalFlash.cs`, `PortalView.cs`, `PortalStage.cs`, `RallyPrompt.cs`, `RallyView.cs`, `RallyPanel.cs`, `RallyReach.cs`, `FoundationRunRequests.cs`, `FoundationRunRouter.cs`, `FoundationRunPublisher.cs`, `FoundationViewInbox.cs`, `CampWindowRequests.cs`, `RunMenuControlsPane.cs`, `RunMenuPanel.cs`, `RunMenuModel.cs`, `ControlsPageModel.cs`, `ControlsPageSpot.cs`, `FoundationCrosshair.cs`.

Read in part: `campaign-lan.cjs` (lines 1-480 of 611; the outcomes row not), `camp-solo.cjs` (the helpers and the night row), `campaign-window.test.cjs` (only the diff), `FoundationDrawObserver.cs`, `CampCombatFixture.cs`, `RunMenuObservation.cs`, `RallyActions.cs`, `RallyText.cs`, `EnetConnectionService.cs`, `campaign-headless.cjs`, `08-UI-SPEC.md`, `08-SCENARIOS.md`.

#### 2. Findings

##### R11-L01-01, P2: the night picture of the badly damaged portal is taken inside the flash of the hit
`src/godot-game/tests/scenarios/camp-solo.cjs`, lines 2107-2108 (`damagedAtNight`).
- **Trigger:** always, on a normal PC. The step sends the hit and asks for the picture as soon as a draw shows the new stage. There is no wait between them.
- **Numbers:** a portal that loses health brightens for 150 ms (`PortalFlash.FlashMilliseconds`, contract line 488), with a bright copy that starts at 0.6 opacity (`PortalView.GlowAlpha`). This path takes the picture 1 or 2 draws after the hit, so about 17-50 ms after it. The bright copy is then 53-40 percent opaque. The flash step of `campaign.solo.rally` uses the same path on purpose, to catch the flash within 110 ms. The two steps cannot both be right.
- **Consequence:** the step passes, but its picture shows the flash and not the dark loop at 50 percent. It is the only proof of "4 night readable" for a badly damaged portal (`08-SCENARIOS.md` line 601), and that proof is a picture for the eye. The judge `stageLook` does not know the flash, so nothing reports it. A new picture needs a new run.
- **Fix:** take the draw that first shows the loss as the hit time and accept the picture only from hit + 600 ms to hit + 1,900 ms. The defenders come at 2,000 ms. For example, wait with `run.committed(peer, row => world(row).Elapsed >= hitAt + 600, ...)` before `shot`. Then the flicker is back in the picture as well.
- **State:** confirmed from the code and from the recorded draw times of the same capture path (run 5e347262). The step itself never ran.

##### R11-L01-02, P3: a slow judge runs while the clip of the destruction plays
`src/godot-game/tests/scenarios/campaign-solo.cjs:638`.
- **Trigger:** `requireRule('flashSeen', ...)` runs right after the lethal hit and before the wait for the beam. It decodes two pictures and loads the artwork, and blocks the driver.
- **Numbers, measured on this PC:** one picture 320-340 ms, the first load of the artwork about 740 ms. That is about 0.7 s in the whole group and 1.4 s when the row runs alone. The first beam picture then comes at about 1.5-1.6 s and not at 1.3 s.
- **Consequence:** here the row still passes, because the judge accepts pictures up to 3,143 ms. On a PC that is twice as slow or busy, the first picture goes toward the time of the second one. The second one has only 286 ms (2,857-3,143 ms) and no second try. A red row costs a whole run.
- **Fix:** move line 638 down to the `beamRight` line, after the ruin picture. No other line changes.
- **State:** the delay is confirmed by measurement. A red row because of it is assumed; a run on a busy PC would prove it.

No P0 and no P1.

#### 3. Answers to the questions of the lane

1. **Left portal after the squad story.** Nothing disturbs it. In the recorded run the row ended at host time 150.8 s with 0 zombies and 100 health. The walk adds about 31 s, so the step plays at 182-190 s; the night begins at 600 s. The portal falls 0.3-0.5 s after the first hit. Defenders come after 2,000 ms and only from a living portal. Zombies of the retaliation start at -190 u and +100 u, the player stands at -93 u for about 10 s. The next row starts a new run. The row needs about 40 s of 420 s.
2. **Flash.** Expected age of the picture 17-50 ms, limit 110 ms. One picture takes about 54 ms, but the drawn state is fixed before that. The hit time comes from the first draw with less health, which is the time when the flash starts, so the age is right. Three tries are enough; red needs frames of more than about 55 ms three times in a row. The judge accepts a painted flash at 17, 40, 80 and 110 ms on the real picture and rejects a picture without a flash.
3. **Beam.** The rocks are gone at 1,000 ms, the first picture comes from 1,286 ms. All trees and props near the portal stand behind the clip. The judge accepts recorded pictures from 1,434 to 3,085 ms and painted ones at the left portal from 1,290 to 3,140 ms. See R11-L01-02 for the timing.
4. **Controls page.** The driver uses only Enter, Down and Escape, no wheel, so no binding and no slider changes. The pointer waits at (120, 400), outside the card. About 7 of the 15 rows fit, so 2-3 pictures of at most 4. Escape goes back to the main page with the focus on Controls. No recorded run holds a draw of this page, so the number of rows is my calculation.
5. **Pointer over the card.** The new pictures only look at two places that the row used before: (304, 412) beside the card and a free place on the card. No click comes with them, and the card takes no hover. The recorded run already shows the cross at the first place and none at the second. On a recorded card picture `crossAt` finds the cross exactly once, at the pointer.
6. **LAN refusal.** The step should pass.
   - The guest starts at about -18.7 u and must reach +3.5 u from the rally, so he walks 2.2 u in about 0.7 s (limit 3 s). The host refuses beyond 3 u.
   - A guest does not wait for answers before he sends the next move or E, so holding the road does not block him.
   - His window keeps the old offer, because the camp scope is held too. `recalling` shows until the road opens.
   - The states that show him away and the answer use the same reliable order, and the panel reads the offer before the answer. So the refusal goes to the notice slot and not to the prompt.
   - The hold is about 1-1.5 s. The game ends a silent connection after 10 s. ENet needs at least 5 s.
   - The squad has 60 u to walk and is still out about 7 s after it left.
   - `uncovered` is loosened only for `RunHud/` texts inside (24, 55)-(628, 112) and only for the notice. I put a notice into a recorded draw: 330 and 580 wide pass; 620 wide is rejected because it covers `Hint`. Health, clock and roster stay protected.
7. **`camp.solo.night`.** The damage 1,625 of 2,500 gives 35 percent, so the stage is right, and `row.campaign.Portal` exists in this mode. Host time is about 625 s, the night lasts until 900 s. The player stands 12 u away and the row ends before the defenders come. The next row is a new run, so no stones stay. The row took 52 s of 300 s. The picture itself has the defect R11-L01-01.

#### 4. High threats

- A guest reads hidden facts: the LAN row still searches every draw of the guest from the start to its end, and the new step lies before that search (`finish` in `campaign-lan.cjs`).
- A refused recall costs money or ends the squad: code `RallyActions.Recall` refuses before any change; the step checks both purses and `State === 'Out'`.

#### 5. Edge cases

- Hold between 5 and 6 s: ENet may drop the guest before the relay reports its own limit of 6,000 ms, so the error text would name the wrong cause. The host wait of 3 s makes this unlikely. No finding.
- A third flash try comes near the 2,000 ms of the defenders. The lethal hit still removes their source.

#### 6. Hand-off rows

No change of the case list. The page `08-SCENARIOS.md` names the new pictures. The text "1.3 s" for the first beam picture is exact only after R11-L01-02.

#### 7. Questions and suggestions

- In `uncovered` (`campaign-window.cjs:168-170`) the comment about the map stands before the branch of the notice slot. Only the order of the comments is confusing.

#### 8. Checks and limits

- `node --test` in the copy for `campaign-window`, `campaign-drivers`, `camp-drivers` and `survivors-drivers`: 914 of 914 pass.
- Own Node scripts on the recorded runs 5e347262 (solo), 10790e6e (LAN) and 8a3e9e14 (camp), with painted flashes, beams and notices.
- Not done: no game, no engine, no window, no `check.cjs`, no build. No new step was seen in a real run. The outcomes row in `campaign-lan.cjs` was not read. The four-player variants were not followed. The controls page has no recorded draw. Package 18, which changes files on disk now, was not reviewed.

## Review round 11, lane L02: package 18

Commit a78d3d1e, scope 41bc7e1b..a78d3d1e (12 commits, 44 files). Result: P0 0, P1 0, P2 1, P3 1.

Read completely: the whole diff, `PortalStage`, `PortalView`, `FoundationCampWorld`, `CampWorldGroups`, `RallyPrompt`, `RallyOfferView`, `RallyRow`, `RallyOffer`, `AssaultProgress`, `SideAllocation`, `RootCampaign`, `FoundationWorld.tscn`.
Read in part (what touches the diff): `RallyText`, `RallyPanel`, `RallyBanner`, `SplashView`, `FoundationAppearance`, `RootScene`, `ControlCopy`, `ControlNames`, `HudRunScene`, `HudPaneVitals`, `FoundationCoordinator`, `CampMapView`, `campaign-solo.cjs`, `campaign-lan.cjs`, `campaign-window.cjs`, `camp-solo.cjs`, `survivors-rendered.cjs`, `lan-checks/rendered.cjs`, `campaign-headless.cjs`, `ui-camp.cjs`, the changed tests.

#### 1. The nine findings

| ID | Result | Would its test fail on the old code? |
| --- | --- | --- |
| R10-L01-01 | Accepted. No no-break space is left, and every reader of the exact text has the fixed break. | Yes, exact text in three test files |
| R10-L01-02 | Accepted for the reported case (late world after the message). One order of events is left: R11-L02-02. | Yes, "all are home" and "the next one is out" |
| R10-L01-03 | The record (7) is right. The new judge is NOT accepted: R11-L02-01. | Yes, the old sample is refused |
| R10-L01-04 | Accepted. | Comment only |
| R10-L02-01 | Accepted. Loop and rocks both have 2 empty rows and both boxes end at 0, so both end at row -2. With -68 both move. | Yes, by 2 rows |
| R10-L02-02 | Accepted. Order at a ruin below. | Yes, 3 is not below 1 |
| R10-L02-03 | Accepted. `layouts.map-warnings` now asks for z 6 above z 5. | Yes, source text |
| R11-L01-01 | Accepted. Picture only from 600 to 1,900 ms after the first draw with less health. | The judge yes. No test sees whether `camp-solo.cjs` calls it |
| R11-L01-02 | Accepted. No picture is decoded before the ruin picture. | No. The self-test replaces the judges, so the old order passes too |

#### 2. New findings

##### R11-L02-01, P2, confirmed: the judge of the sum fails on a correct game when the sides are shared out during the trip
- Place: `src/godot-game/tests/scenarios/campaign-window.cjs:513-520` (`wholeSide`), called at `campaign-solo.cjs:587` and `campaign-lan.cjs:431-435`.
- Condition: a multiple of 20 s of host time falls between the send and the return. `SideAllocation.Rebalance` then moves free warriors to the emptier side. With the squad out, the left has 0 or 1 at home and the right 7 or 8, so 3 warriors change to the left.
- The sum of ONE side is therefore not constant. The comment "Nobody of the side may be lost or bought then" does not know this.
- Consequence: a red row on a correct game, "the side has 8 warriors, and the state Out says 3 stationed, 8 out, 0 on the way". It costs a whole run of `campaign.solo.rally` or the LAN rally row.
- Proof:
  - 12 places in the recorded audits of 3 runs on this PC show the side growing at a mark while its squad is out, for example 8 -> 11 and 8 -> 12 (`L02-try/marks.cjs`).
  - The judge refuses exactly these numbers (`L02-try/straddle.cjs`).
- How likely:
  - Solo: the trip took 3.0 s in the recorded run (140,905 to 143,894 ms), so about 15 percent for a random start. LAN: 1.7 s, about 9 percent.
  - Both recorded sends came only about 1 s after a mark (0.9 s and 1.06 s). A run that reaches the send 1 to 3 s earlier fails.
- Not seen: a red row itself. Neither recorded trip crossed a mark.
- Repair: compare the sum of BOTH sides. `survivors.World.Rallies` of each draw has both rows, and sharing out moves a warrior only from one to the other. The fault N2 still breaks that sum. Take the shown side from `campaign.Rally` and the other one from the world, so that the prompt is still checked. Add a good sample with a sharing in the middle.
- Waiting for the first seconds after a mark before the send would also work, but it costs up to 20 s.

##### R11-L02-02, P3, confirmed with the built rules, not seen in a session: "Squad recalled" can stand above the NEXT squad
- Place: `src/godot-game/game/foundation/campaign/RallyText.cs:107` (`Done`).
- Condition: a guest gets nothing for more than about 1 s after his recall. The squad was near the border, so its order ended, and another player sent the next squad. Then the answer and the newest world arrive in one frame.
- `Settle` sees another order, so it ends the wait. `Done` does not compare the order and counts the 8 warriors of the new squad. `Outdated` cannot help, because it compares only later worlds with this one.
- Consequence: "Squad recalled. 8 warriors are returning." above "Recall squad" of a squad that has just left, for the full 2 s.
- Proof: `L02-try/app` with the built DLL: the message shows at 1,500, 2,000 and 3,499 ms and is gone at 3,500 ms.
- Authority: U-108 (a message goes with the first world that does not agree with it).
- Repair: in `Done`, a recall has no message when `offer.Row.Order` is not `sent.Row.Order`. Add this case to `Message_SideDoesSomethingElse_GoesAtOnce`.

#### 3. Main questions

##### Layers at a ruin
From back to front: ground and line (0), ruin (0, node of the camp world), stones (0, later node), stain (0, latest node), stumps, animals, carcasses and stuck arrows (1), plants (2, 3), banner and archers (4), zombies and corpses (5), living people and the player (7), names (9), work cues (10), arrow preview (14), spit, splash and burst (45), arrows (46).
- The camp world is created before the portal layer in the first frame, and both go together. So the stones always lie over the ruin, as before.
- Left and right use the same code. No wall, tower, plant or tree of a clearing is nearer than 20 u to a portal, so nothing else on layer 0 meets a ruin.
- The change comes with the stage: clip and stones leave layer 3 in the same frame in which the ruin comes on layer 0. An animal behind the clip appears at once then. The brief allows that.

##### The author's four notes
1. Stain and ruin share layer 0: true. In fact the stain is always over the ruin, because its node is created later. "Over or under" is too careful, but no fault.
2. Stones of a living damaged portal stay in front of animals and carcasses until #44: true, and outside the wanted repair, which names the ruin only.
3. A send whose late world says "None" twice keeps its message up to 2 s: true. The squad was sent, and the view cannot tell this world from one that is only late. Accepted.
4. Messages of the map preview at z 6: true. They lie at y 16 to 192, and the ordinary panel starts at y 300, so the two never meet.

##### Late message, all orders
- World first, then answer: right. Answer first, then world: right, also after 1 s.
- Refusal in between: no state ends it, it stays 6 s, and a new command clears it.
- Two worlds in one frame: only the newest counts. This is right except for R11-L02-02.

##### Hint
- The shipped keys give the same number of lines as before.
- Longest names: the first line needs two or three lines, the second stays one ("Middle mouse: Map. Esc: Menu."). The label then grows below 97 px, as it did before.
- A line break in the text does not need the missing data in an export. That is from my knowledge of the engine, not tested.

##### Changed driver steps at their first real run
- `camp.solo.night`: should pass. The draw stream that the wait reads is the one that gives the hit time, so the time is always there. The window is 1,300 ms and one picture takes about 54 ms.
- `campaign.solo.rally`, left portal: should pass.
- `campaign.solo.portal`: should pass. The rocks now come as a 32-bit number, and the judge allows 0.002.
- `wholeSide` in both rally rows: see R11-L02-01. A warrior who dies or comes in would also turn it red; the recorded rows have neither during the trip.

#### 4. Suggestions (no finding)
- `RowFiles_EachJudge_IsCalled` could name `flashOver` for `camp-solo.cjs`.
- The left-portal self-test could check that no judge runs before the label `ruin`.

#### 5. Checks
- Built tests PortalStage, RallyPrompt, EffectLedger, MapControl, ControlBindings, AssaultReturn, WarriorAllocation: 180 of 180, low priority.
- `node --test` of `campaign-window`, `campaign-drivers`, `camp-drivers`: 719 of 719.
- `survivors-drivers`: in my first run, together with the others at low priority, `Menu_CampEscapeEffects_FollowE168Order` failed with a 2 s time limit. Alone it passed. Its file is not in the scope; I take it for load.
- The stored hashes of the seven changed content files are in `pack-index.json`.
- Own scripts in `L02-try`; `bin` and `obj` are deleted.

Not checked: no engine, no window, no exported game, no new picture; no `check.cjs`, so not `layouts.map-warnings` and not `asset-bindings --check`; real line widths of long key names; the hub at run time; the outcomes row of `campaign-lan.cjs`; four players.
