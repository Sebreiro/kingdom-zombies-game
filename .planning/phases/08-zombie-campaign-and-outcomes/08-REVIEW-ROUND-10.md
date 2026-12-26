# Review round 10: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `9497f3f4124572d6cf772849f71f9f6c49f24ecc`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Round 10, lane L01: numbers, texts, figures, drivers

Commit 9497f3f4124572d6cf772849f71f9f6c49f24ecc, scope 9e3b815b..9497f3f4.

Read completely: `RallyOffer`, `RallyActions` (send, recall, eligibility), `AssaultProgress`, `SideAllocation`, `AssaultDuty`, `RallyText`, `RallyPrompt`, `RallyPanel`, `RallyOfferView`, `RallyRow`, `RallyLayout`, `CrowdBudget`, `FrameLogRule`, all diffs of the lane.
Read in parts (the diff and the functions that touch it): `ControlCopy`, `CampaignProtocol`, `RunCampaign`, `SessionRevisions`, `FoundationAppearanceCrowd`, `camp-solo.cjs`, `camp-headless.cjs`, `campaign-solo.cjs`, `campaign-lan.cjs`, `campaign-window.cjs`, `campaign-headless.cjs`, `hub-smoke.cjs`, `suites.cjs`, `text-data.cjs`. They are large and mostly unchanged.

#### Findings (4, all P3)

##### R10-L01-01, P3: the no-break space does not hold in an exported game
`src/godot-game/game/foundation/controls/ControlCopy.cs:156-161`, setting missing in `src/godot-game/game/project.godot`.
- Condition: the game runs from an export, not from the editor binary.
- Why: Godot breaks lines with ICU data. Only an editor build has that data built in (`modules/text_server_adv/SCsub`: `ICU_STATIC_DATA` only with `env.editor_build`). An export gets it only with `internationalization/locale/include_text_server_data=true`. The default is false, and neither `project.godot` nor `export_presets.cfg` nor `export.cjs` sets it. Without the data, `_shaped_text_update_breaks` uses its fallback, which allows a break after every `is_whitespace(c)`, and `core/string/char_utils.h` counts U+00A0 as whitespace.
- Consequence: a player with the exported game still sees "M:" and "Map." on two lines (N4). The window rows start the project with the editor binary, so their pictures will show it repaired. No check can see the difference.
- Authority: 08-UI-SPEC.md line 164 (a no-break space stands inside each of the two pieces).
- State: the cause is confirmed in the engine source of the tag `4.7-stable` (the pin is 4.7.2). The picture in an export is assumed; one exported start with the default keys would prove it.
- Repair: set `include_text_server_data=true` (about 4 MB) and pin the setting with a test. Another space character does not help, because the fallback treats all of them as whitespace.

##### R10-L01-02, P3: the message of a recall can stay after everybody is home
`src/godot-game/game/foundation/campaign/RallyText.cs:120` (`Outdated`, case `Recalled`).
- Condition: a guest's world is more than 1 s late after an accepted recall. `Settle` then gives up waiting and shows the message while the shown state is still `Out`. The next world already says `None`, because the squad was at or near the border. The rule asks for `before == Returning`, and that state was never shown.
- Consequence: "Squad recalled. 8 warriors are returning." stands above "Send squad", for up to 2 s in all. The same happens when the next world shows a new order (`Out` to `Out`).
- Authority: U-108 and 08-UI-SPEC.md line 454 (the message goes with the first world that no longer agrees).
- State: confirmed with the built code (`L01-try/app`): recall at 0 ms, same world at 1000 ms, `None` at 1100 ms; the message is still there at 1100 and 2900 ms.
- `Message_SideDoesSomethingElse_GoesAtOnce` has a late case for the send only.
- Repair: end `Recalled` when the state is `None`, or when the order is no longer the recalled one. Do not end it on `Out` with the same order, that is the late picture itself. Add the late case to the test.

##### R10-L01-03, P3: the hand-edited draw `lanReturning` shows numbers that the game no longer makes
`src/godot-game/tests/scenarios/campaign-window/draws.json:864`.
- The record says `Stationed 1`, `Out 0`, `OnTheWay 2` for a squad of eight whose side had 1 + 8 warriors (`lanRecall`: Stationed 1, Out 8). By U-111 the game now gives `Stationed 7`. The edit removed the message and the right column, but kept exactly the number that J repaired, in the record and in the text "Stationed 1 · Ready 0".
- Consequence: the sample for a good draw is the old fault N2. `promptState` accepts it, because it compares the text only with the record. No window driver checks that stationed, out and on the way are the whole side, so N2 could come back in a window row unseen; only the C# tests would notice.
- State: confirmed (record and judge read; the self-test passes with it).
- Repair: set 7 in the record and in the text. Better also: let the LAN and solo rally rows compare the sum before the send, while out and while returning.

##### R10-L01-04, P3: a comment still gives the old rule
`src/godot-game/game/foundation/campaign/RallyRow.cs:14`: "Gets the number of living warriors of this side that are on no order." Since U-111 members of a returning order who are home count too. `RallyOffer` and the contract were changed, this reader of the same number was not. Confirmed.

#### Own questions

1. **J.**
   - A second squad cannot start: `Status` depends on the order itself, not on the counts, and `Ready` and the squad still come only from warriors without an order.
   - Stationed + out + on the way is the whole side. `back` and `OnTheWay` are complements of one list, `Rebalance` never moves a member, and `Leave` and `ReleaseControlled` drop dead, controlled and re-roled members before a root is published, also after a defeat.
   - Border: a member exactly on it is back (`>=`, `<=`). When a wall falls, he moves from stationed to on the way in the same root, and the sum stays.
   - A recall during the way out that finds everybody inside closes the order in the same command.
   - The wire accepts the numbers; it only checks each count.
   - Guarding: a returning member walks to the guard post of his side and fights a threat in reach, but he is not moved by the rebalance. The People tab says "Returning from the assault" for a person whom the prompt counts as stationed. U-111 and the contract (lines 424 and 474) decide that.
2. **E.**
   - Yes, a message can go before it was read, when a squad comes home at once or another player recalls it. U-108 wants that. It does not come back.
   - A refusal is never ended by a state; it stays 6 s. A new command clears it.
   - Late picture: the send is right, the recall is finding 02.
3. **L.**
   - The three fonts have U+00A0. Names with spaces ("Middle mouse") are joined too.
   - The whole-line search in `headless.cjs` was changed. The other drivers look for other parts of the hint. The recorded hints still have the plain space and an older sentence, but no judge reads those words.
   - Exported game: finding 01.
4. **O.**
   - Only the order changes. The time limit is checked before each further figure, so it holds with four players; with a slow PC the other three come one per frame.
   - Bodies have no binding, so a dead player takes no early place. A player who is gone is not in the frame. One beyond 28 u is filtered before the order.
5. **A.**
   - All callers in the window drivers use `bowReady` and `bowRequest`; the headless drivers have their own checked receipts.
   - The time is bound to the session through `previousSession`, so a new `enter` starts without it. After "New run" in `campaign.solo.defeat` nobody shoots, so the old time cannot hurt.
   - A real cooldown fault still fails, now also for walls and the main building, as `CAMP_BOW_COOLDOWN`. A bow that is ready too early was not caught before and is not caught now.
   - Short records without a world do no harm: `waitCamp` skips them, and draws always have a world.
6. **G.** The outer limit of the hub row is 150 minutes, and each preparation command has at most 60 s, so the comment is true. The raised inspection allowances are at least 1.4 times the measured passes. The minutes in `local-testing.md` fit the notes.

#### Would the new tests fail on the old code?
By reasoning with the old rules: J yes (Stationed was 8, not 15; and the sum breaks as soon as one member is home). E yes (portal and squad were texts; the message stayed; "1 archers"). L yes (plain space). O yes (the nearest zombie came first). A yes (the request was sent at 45,867 ms). None of them was run against the old build.

#### Texts and bindings
All 583 rows of `expanded.json` match `en.json`, plural forms included. No row uses a placeholder that it does not declare. No reference to the removed ID `source.3a1855a843578c773e12` is left.

#### Suggestions (no finding)
- "Host connection lost after10seconds" (`content/ui/session-save-outcomes.json:337`) has the same missing space as the text repaired in F. It is older than this change. Repair it in the same way, or add it to the issues of U-112.
- The head of `campaign-window.test.cjs` says that the draws were recorded by the real game. Since this change some are edited by hand; one sentence should say so, or they should be recorded again.

#### Checks
- Built tests `RallyPromptTests`, `AssaultReturnTests`, `CrowdBudgetTests`, `ControlBindingsTests`, `MapControlTests`, `CampaignHudTests`: 155 of 155 pass (run at normal, not BelowNormal, priority; 6 s).
- `node --test` of `camp-drivers`, `campaign-drivers`, `campaign-window`: 689 of 689 pass. They read the files on disk; the worktree was clean at the start.
- Own console project for finding 02; its `bin` and `obj` are deleted.
- Own scripts for the texts, the fonts and the recorded draws.
- Engine source read from the public repository, tag `4.7-stable`.

Not checked: no engine, no window, no exported game; the layers and pictures of L02; the pack hashes (`asset-bindings --check`); the stones and rocks judge against real pictures; line widths of long key names on the screen.

## Review round 10, lane L02: layers and pictures

Commit `9497f3f4124572d6cf772849f71f9f6c49f24ecc`, scope `9e3b815b..9497f3f4`, letters B, C, D, I, K, N, F.

Result: P0 0, P1 0, P2 0, P3 3.

Read completely: `PortalStage`, `PortalView`, `PortalFlash`, `EffectLedger`, `SplashView`, `RallyBanner`, `BackdropView`, `SkyCycle`, `MapLayout`, `MapWindow`, `CampArcher`, `CampArcherArt`, `CampArtSprite`, `CampWorldGroups`, `CampWorldScene`, `FoundationCampWorld`, `FoundationAppearance`, `HudPaneCover`, `SurfaceContext`, `CampaignViewFrame`, `RootCampaign`, `FoundationWorld.tscn`.
Read only as the diff or in the parts that matter: `PortalNodes`, `PortalLook`, `PortalReport`, `RallyFlag`, `HudRunScene` (from line 225), `CampArtCatalog` (portal, animal, carcass), `CampArtLayout` (nodes), `FoundationAppearanceCrowd` (from line 60), `FoundationStuckArrows`, `CampMapView`, `CampLayouts`, `ResourceLibrary`, `FoundationRoot`, `FoundationDrawObserver`, `CampWildlifeResources`, the tests (diffs), the drivers (diffs at the commit), `08-UI-SPEC.md` (lines 27-33, 249-300, 474-500, and all lines that name a layer).

#### 2. Findings

##### R10-L02-01 (P3, confirmed): the loop of an intact portal sticks out below its rocks
- Place: `src/godot-game/game/foundation/campaign/PortalStage.cs:119` (`Foot` adds `PictureMargin` for the loop too), against `PortalStage.cs:36-37` (`Rocks` at -70).
- Condition: every living portal above 75 % health, until the authored rocks move to -68. From 75 % on the stones cover the place.
- Consequence: the loop went down by 2 authored rows, but the rocks did not. The loop now ends at row -1 and the rocks at row -3. A purple strip shows under the foot of the rocks: 18 columns by 2 rows, about 90 x 10 px on the screen. At `9e3b815b` both ended on the same row.
- Confirmed: I put the packed pictures together with the numbers of the commit (`L02-try/portal.png`, first picture) and counted pixels. With margin 0, 0 pixels of the loop lie below the rocks in all 16 pictures. With margin 2 it is 36 pixels, x -17 to 2, in all 16.
- Authority: U-107 says that the rocks stay until #44. It does not say that the loop leaves them. No test compares the loop with the rocks.
- Repair: tie the loop to the rocks, for example `loop ? 70 + Rocks[0].y : PictureMargin`. It is 0 now and becomes 2 by itself with -68. Clip, ruin and stones stay as they are. Or merge #44 first and set `Rocks` to -68 in the same merge.

##### R10-L02-02 (P3, confirmed by numbers, not seen in a window): the stones hide a carcass and an animal at a ruin for ever
- Place: `src/godot-game/game/foundation/campaign/surfaces/PortalView.cs:109` (`DebrisZ` 3) against `camp/cues/CampArtSprite.cs:10` (animals and carcass piles on layer 1).
- Condition: a deer or a rabbit stands or dies within about 3 u of a destroyed portal. An animal flees in front of the player up to the travel limit (`CampWildlifeResources.Flee`, lines 245-248) and a ruin does not stop it. The run pictures show a deer about 7 u beside portal 1 (`draw-campaign-portal-last-11.png`).
- Consequence: the pile of 13 stones is 14 to 32 authored px high from x -32 to 35. A deer carcass is 19 x 6 authored px at its factor 0.625, so it is completely invisible from about -2.8 u to +3.2 u. A rabbit is hidden too, and a living deer (about 20 high) is mostly hidden. Before U-107 only the narrow ruin stood there, on layer 1. The pile can still be selected, but the player does not see his meat.
- Authority: package 16, C3: the debris "hides nothing that a player needs".
- Repair: put animals and carcasses on layer 4. #44 does exactly that (`CampWorldLayer.Ground` = 4), so the fault ends with that merge. A test should then say that `DebrisZ` is below the layer of a carcass.

##### R10-L02-03 (P3, confirmed): the "window for itself" branch of the hub map can never run
- Place: `src/godot-game/game/inspection/camp/CampMapView.cs:31-35, 259-260`; `CampLayouts.cs:63-67`; the text check in `campaign-drivers.test.cjs` (`'Node warnings = InPanel ? new Control'`).
- Evidence: `MapView` runs only when `_mapMode` is true. Only the constructor with `mapWarnings` sets that, and its only caller in the repository is `ResourceLibrary.cs:195`, which always sets `InPanel = true`. The full-screen fixture that the comment and the commit text name does not exist.
- Consequence: no fault for a user. The comment misleads, and the driver test pins source text of dead code.
- Repair: remove `InPanel` and the `CanvasLayer`; always make the `Control`. The driver check of `mouse_filter` on `/Surface/Warnings` stays and is the real proof.

#### 3. Own questions

##### 3.1 Layers of the world

| z | What | File |
| --- | --- | --- |
| -100 | Sky with sun, moon, clouds, hills, two forests, in this order | `Foundation.tscn:85`, `SkyCycle.Order` |
| -20, -19 | Trees of the clearings | `map.json` |
| 0 | Ground, line, main building, walls, towers, scaffold, tree mark, then stain (later child) | `FoundationWorld.tscn`, `FoundationCampWorld`, `EffectLedger.StainLayer` |
| 1 | Portal back, ruin, animals, carcasses, stumps, stuck arrows | `map.json`, `CampArtSprite`, `FoundationStuckArrows` |
| 2 | Plant base, portal loop | `map.json`, `PortalView.LoopZ` |
| 3 | Plant stock, clip, stones (stones after the clip) | `map.json`, `PortalView.DebrisZ` |
| 4 | Rally banner (first child of the world), then archers | `RallyFlag.Layer`, `CampArcher.Layer` |
| 5 | Zombies, corpses, then portal front, its fading copy and its flash | `FoundationAppearance.ActorsZ`, `map.json`, `PortalStage.Rocks` |
| 7 | Living survivors | `FoundationAppearanceCrowd.SurvivorZ` |
| 9 | Name labels | `FoundationWorld.tscn:38` |
| 10 | Work cues | `FoundationCampCues.LayerZ` |
| 14 | Arrow preview | `FoundationArrowPreview.LayerZ` |
| 45, 46 | Spit, splash, burst; arrows in flight | `SplashView.AirZ`, `FoundationAppearance.ArrowsZ` |

##### Layers of the HUD

| z | What | File |
| --- | --- | --- |
| 15 | Hint, roster (nodes of the scene, so below the others), RunHud, strip, rally prompt | `HudPaneCover.HudLayer` |
| 24 | Spectator card | `FoundationSpectatorPanel.cs:117` |
| 48, 49 | Aim cross, marker of the target | `FoundationCrosshair.cs:28`, `InventoryPaneTarget.cs:141` |
| 50 | Camp window, site panel, open map | `CampTabLayer`, `FoundationSitePanel`, `MapWindow` |
| 51 | RunHud while a full screen is open | `HudPaneCover.CoverLayer` |
| 52 | Notices | `CampNotice`, `InventoryPanePopup`, `RallyPanel.cs:288` |
| 53 | Transfer notice | `FoundationSpectatorPanel.cs:150` |
| 56, 57, 58, 59 | Victory card, in-run menu, damage tint, defeat screen | `OutcomeLayout`, `RunMenuPanel`, `HudRunScene.cs:346`, `DefeatScreen` |

- The bag screen is on 50, and its bag windows, preview, item menu and details add 2 to 5 to it (`InventoryLayers.cs`), so all lie above the hint and the roster.
- New ties: banner with archer, solved by the child order; hint and roster with RunHud, strip and prompt, whose rectangles do not meet by the contract.
- Swaps: hint and roster now lie above labels, cues and arrow preview, which is wanted. Nothing that covered them before is below 24. Under a full screen both stay transparent.
- The archer moved from behind the plants to in front of them. Nothing else moved in front of or behind him by mistake.
- No reader of the world uses a child index that the moved banner layer breaks. `BackdropView` goes through all children by name.

##### 3.2 Portal (C)
- Late joiner, unseen destruction, restore in the middle: `PortalStage.Of` uses only the public row and `Elapsed`, so all see the same.
- Victory: only a defeat ends a run (`RunCampaign.Ended`), so after the sixth portal the time goes on, and the fade and the clip finish. A defeat stops the time: a clip then stands still, half faded, behind the defeat screen.
- Fast destruction: the stages have no memory, so a jump over 75 % and 40 % is fine.
- Left side: the stones are the same six times, not mirrored.
- Cost: at most 78 stone sprites. `Drawn` skips a portal that did not change; only the fading second updates each frame.
- One owner: both layers ask `PortalStage.Of` with the time of the newest world. `ProjectPortal` leaves the row out while `Destroying`; `PortalView` has no clip in `Ruin`. Never both, never none.
- PR 44: `Flash_Copies_LieOnTheAuthoredRocks` goes red until `Rocks` says -68. Then rocks, loop, clip, ruin and stones stand on one line.

##### 3.3 Acid (D)
- A piece is never lower than 20 px above the ground, its picture never lower than 10. The place comes from the ground of the body, so a wall, a tower or the end of the map changes nothing.
- The broken rule is "the tint applies to the world". The exception holds for the whole node `CampaignEffects`: spit, splash, burst and stain, nothing else. The contract and `Tint_NamedNodes_KeepFullBrightness` name it. In the campaign code only `SplashView` uses these colours.
- The stain ends on the ground line. Its layer comment is still true.

##### 3.4 Sky (K)
- `Tinted` looks at children of the world only, so the clouds do not touch it. They keep the tint of the hour.
- By its rectangle a cloud can hide up to 84 % of the moon for a short time; the real picture hides less. The moon carries no information, and U-110 decides this.
- The three sun pictures of the map row (60, 300, 560 s) stay clear of all clouds by the numbers.

##### 3.5 Map (N)
- The steel is drawn over the opaque colour `Panel`, so 1.0 closes everything at every size. The strip, the HUD above y 112 and the action row lie outside the frame.
- The rally prompt is hidden while the map is open. The spectator card (24) lies below the map. Labels and figures were the only things that shone through.

##### 3.6 Hub (F)
- Nothing is removed or hidden. The messages lie at (24, 16) to y 192 inside the preview, above its controls, and scroll with it.

#### 4. High threats
None in this lane. The repairs touch no message, no save and no hidden fact. `PortalReport` adds two numbers that follow from public values.

#### 5. Tests: would they fail on the old code?
- C: yes for the fade, the 13 stones after the destruction, the places on the ground, the ruin and the empty rows. The numbers of the old code break each of them.
- D: yes. The old pieces went to 48 px below the feet, and the old opacity was 0.4 at 300 ms.
- K: `Sky_Layers_PutTheCloudsBeforeBothBodies` checks the list from which `BackdropView` builds its nodes, so it is a real proof. The old code had no such list.
- N: `OpenMap_Backing_IsOpaque` compares a constant with 1. It guards the number, not that the window uses it. Weak, but the use is one line.
- I: the test compares the layers. It does not notice when `MoveChild` in `RallyBanner.Layer` goes away, and then the cloth covers the archer again.
- B: the driver refuses z below 15, and its self-test has bad samples for hint and roster.

#### 6. Hand-off rows
The brief of this round names none for this lane.

#### 7. Questions and suggestions
1. `PortalReport.Debris` and `.Rocks` come from the rule, not from the nodes. If `PortalView` drew no stone, `campaign.solo.portal` would still pass. Counting the visible pieces would close this; until then the pictures must be looked at.
2. A source check for `MoveChild` of the banner, like the one for `hint.ZIndex`, would guard letter I.
3. Merge with #44: it gives the archer `CampWorldLayer.Ground` and this branch gives him `CampArcher.Layer`, both 4. Keep one constant. Barracks, sawmill and workshop will share layer 4 and be drawn after the banner, so they will cover a banner that stands before them.
4. The first picture of the clip already has the full black ruin, 117 rows high behind rocks of 70. So the top of the ruin still appears from one picture to the next. The contract says so; it is worth a look in the new window pictures.
5. `Math.Max` in `EffectLedger.Piece` can never win, because the middle of the body (20) is above half a picture (10). Harmless.

#### 8. Checks
- Built test DLL, classes PortalStage, EffectLedger, CampaignHud, RallyPrompt, MapView, PlantArt: 175 of 175 passed, 4.7 s, low priority.
- `node --test campaign-window.test.cjs` from the worktree: 145 of 145 passed. The file on disk can be newer than the commit, because another agent changes drivers.
- Own Node script on the packed pictures: portal in nine states, empty rows, outline of the stones, loop against rocks. The composed picture is my reconstruction, not a picture of the engine.
- Not done: no engine, no window, no picture of the new commit. Not looked at: the text and binding changes (L01), the hub at run time, other window sizes in a picture, the hand edits in `draws.json`.
