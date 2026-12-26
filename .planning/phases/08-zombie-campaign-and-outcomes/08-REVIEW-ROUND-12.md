# Review round 12: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `da09c90a8e07382840418fcbc0c9cb0b1e6fc37b`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 12, lane L01: package 19

Commit da09c90a, scope 253d955c..da09c90a (6 commits, 10 files). Result: P0 0, P1 0, P2 0, P3 1 (older than the package). **Nothing here blocks the 85 window rows.**

Read completely: the whole diff, `survivors-lan.cjs`, `RallyText`, `RallyPrompt`, `RallyPanel`, `RallyOfferView`, `RallyOffer`, `RallyActions` (up to the request types), `SideAllocation`, `AssaultProgress`, `PortalStage`, `PortalView`, `WorldPortalScene`, `InventoryPanePointer`, `InventoryPaneSend`, `InventoryInputRules`, `PressRecord`, `tools/lan-checks/rendered.cjs`.
Read in part (what touches the diff): `campaign-window.cjs`, `campaign-solo.cjs`, `campaign-lan.cjs`, `survivors-rendered.cjs`, `survivors-headless.cjs`, `camp-lan.cjs` (`contested`), `RunCampaign`, `SessionRevisions`, `CampaignProjections`, `CampProjections`, `FoundationDiagnostics`, `FoundationDrawObserver`, `RootScene`, `WorldCanvas`, `WorldMapScene`, `PortalStageTests`, the changed driver tests.

#### 1. The four repairs

| Point | Result | Reason |
| --- | --- | --- |
| R11-L02-01 | Accepted | The sum covers both sides and is compared with the living warriors of the same world. Sharing out, a death and a recruit pass. The fault of U-111 fails. |
| R11-L02-02 | Accepted | A recall needs the same order. A send needs the offered portal. The two new cases must fail on the old code (read, not run on the old code). |
| Race in `survivors-lan.cjs` (`losingEnd`) | Right | Both real orders pass. A sent request without its own receipt always fails. |
| `ProjectRuin` | Right | The stones ended 27 to 30 px below the ground line, now 2 to 3 px. Two of these rows are empty, so 0 or 1 visible row is below the line, as in the game. |

#### 2. Finding

##### R12-L01-01, P3, confirmed by the numbers, older than this package: on the hub page the breaking portal hangs in the air beside its place
- Place: `src/godot-game/game/inspection/world/WorldPortalScene.cs:180-182` (`ProjectPortalClip`).
- Condition: the page `portal.destroying` of the inspection hub, all six portals. The loop of `portal.idle` has the smaller half of the fault.
- What shows: the hub uses the packed place without `PortalStage.Foot`. All values are authored pixels from the foot.

| Picture | Hub: left to right | Hub: bottom | Game: left to right | Game: bottom |
| --- | --- | --- | --- | --- |
| Destruction, first and last | -268 to -226 | -27 | -21 to 21 | 2 |
| Destruction, at 3.7 s | -268 to -52 | -27 | -21 to 195 | 2 |
| Loop | -34 to 13 | -26 | -34 to 13 | 0 |

- Consequence: the portal falls 27 px above the grass and about 247 px (31 u) to the left of its place. After 7.57 s the stones appear at the right place. Before this package both places were wrong; now the difference is plain. The page also never shows the ruin picture (`common.s0.16752`), only the stones.
- Only the developer view is concerned. No player and no window row that judges it.
- Repair: ask `PortalStage.Foot` in `ProjectPortalClip` as `PortalView.Clip` does. The constant -70 stays as it is, so #44 meets no conflict.
- Proof: `L01-try/hub.cjs`.

#### 3. Own questions

##### 1. `warriorsCounted`
- **Prompt and world are always from one frame.** `RallyPanel.Observe` and the record run one after the other in the same frame, from the same readback. In all recorded draws of this PC with a world and a prompt (5,852) no number differs.
- **A guest between two worlds** has no `survivors` block and no prompt, so the draw is left out.
- **A prompt without a world exists in 3,520 recorded draws**, all in the LAN checks without a fixture. The rally rows always have a fixture, and a draw always gets the complete world. So this cannot make a rally row red.
- **Role change:** the warrior leaves the count of the sides, his order and the living warriors in one publication.
- **Controlled by a player:** he leaves the order in the same publication and is stationed. He still has his role, so both numbers keep him.
- **Death in a squad:** `Leave` removes him in the publication in which he dies.
- **Recruited, not equipped:** he counts by his role. Weapons do not matter on either side.
- **No side yet:** `RallyOffer.For` calls `Allot`, so nobody is without a side.
- **After a defeat** the order keeps dead members, and the sum would be wrong. The prompt is hidden then, so no judge sees it.
- **What it can no longer see:** a warrior who changes the side during the trip without a reason. That is the price of the wanted repair.

##### 2. `RallyText.Done`
- Solo and host: the answer comes at once, the message waits for the next world. The new rules change nothing there.
- **No normal message gets lost.** The host accepts a send only if the target is its own next portal. That value goes only forward (none, 1, 2, 3), so the first world with the squad shows exactly the offered portal.
- Next squad to the same portal: "Squad sent to portal 1" may stand above it. The text is true. Accepted.
- Target destroyed at once: the squad returns, so no message. If the newest world says "None" already, the message shows up to 2 s; this was accepted in round 11.
- "None, recalled, new squad" in one frame: another portal gives no message, the same portal gives the true one. For a recall the order differs, so there is none.

##### 3. `losingEnd`
- Correction first, then click: no press, empty cell, end `cell-gone`. Click first, then correction: press `quick`, and the row waits for its receipt, end `denied`.
- A sent request cannot pass as `cell-gone`. Every draw after the release already holds the press.
- The item comes to one player only: never `Applied` for the loser, the totals of both players and an empty cell for all are still asserted.
- **The row practically always ends without a denial, and did so before.** In the only recorded run on this PC the cell was gone in the first draw after the start of the loser, before Ctrl was down. This matches its procedure (`06-SCENARIOS.md`: "one denied or already-corrected action").
- **The denial is proved elsewhere:** `survivors.headless.lan-privacy` sends both requests with the same view and wants exactly one `Applied` and one `AccessLost` (`survivors-headless.cjs:789-791`). It passed in two recorded runs, both on older revisions (55d53b29, b6de22a4). It needs no window. Run it once on the final commit.
- `camp-lan.cjs` (`contested`) does not have the pattern. It clicks only after the corrected view and wants silence.

##### 4. The hub
The stones are right. The clip beside them looks wrong: R12-L01-01.

#### 4. Replay

| Run | Trip | Judge |
| --- | --- | --- |
| Solo 5e347262 | 84 draws | passes |
| LAN 10790e6e, host | with the fault of U-111 | red: "17 warriors live, and the state Returning says 1 stationed, 0 out, 2 on the way, with 8 on the other side" |
| LAN 10790e6e, guest | with the fault of U-111 | red, the same text |
| Survivors LAN 1a1f52a4 | no trip | 1,124 draws with a prompt, no difference |

- In all recorded worlds of this PC the sum is wrong only in 23 draws, all of them that fault.
- Broken numbers in the real solo trip: one lost warrior, a dead one who still counts and a prompt that is one world behind all fail.

#### 5. Suggestion (no finding)
- A click that the game swallows passes as `cell-gone` when the cell still showed at the click and goes before the first draw after the release of Ctrl, about 3 draws later (`L01-try/lost.cjs`). The old code was red there. The brief asks only for sent requests, and the winner's click takes the same path and must be `Applied`, so a broken Ctrl+click is still found. The evidence has `resting`, `staleCell` and `losingEnding`: `staleCell` true with `cell-gone` and no press is the case to look at. I would not change it before the window run.

#### 6. Checks
- Built tests RallyPrompt, PortalStage, AssaultReturn: 105 of 105. Architecture and namespace rules: 18 of 18.
- `node --test`: `campaign-window` and `campaign-drivers` without a failure, `survivors-drivers` 207 of 207.
- Own scripts in `L01-try`. No tracked file changed.

Not checked: no engine, no window, no new picture, no `check.cjs`; the hub page only by numbers; the four-player form of the conflict row; a real run that ends with `denied`; the run in which the other session saw the race.
