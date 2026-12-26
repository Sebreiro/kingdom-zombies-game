---
phase: 08-zombie-campaign-and-outcomes
plan: "29"
subsystem: rally
status: complete
tags: [rally, prompt, banner, hud, camp-window, client]
requires: ["08-05", "08-09", "08-24"]
provides: [RallyReach, RallyPrompt, RallyOfferView, RallyText, RallyView, RallyLayout, RallyFlag, "CampWindowSignal.Rally", "filled RallyPanel", "filled RallyBanner"]
affects: ["08-32", "08-37", "08-38", "08-39", "08-42"]
tech-stack:
  added: []
  patterns: [one pure rule for the target of E that the prompt and the camp window share, one pure prompt that gets its time as an argument]
key-files:
  created:
    - src/godot-game/game/foundation/campaign/RallyFlag.cs
    - src/godot-game/game/foundation/campaign/RallyLayout.cs
    - src/godot-game/game/foundation/campaign/RallyOfferView.cs
    - src/godot-game/game/foundation/campaign/RallyPrompt.cs
    - src/godot-game/game/foundation/campaign/RallyReach.cs
    - src/godot-game/game/foundation/campaign/RallyText.cs
    - src/godot-game/game/foundation/campaign/RallyView.cs
    - src/godot-game/tests/verification/RallyPromptTests.cs
  modified:
    - src/godot-game/game/foundation/camp/CampWindowSignal.cs
    - src/godot-game/game/foundation/camp/FoundationCampInteraction.cs
    - src/godot-game/game/foundation/camp/tabs/FoundationCampWindow.cs
    - src/godot-game/game/foundation/campaign/surfaces/RallyBanner.cs
    - src/godot-game/game/foundation/campaign/surfaces/RallyPanel.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 27800
  tasks: 4
  commits: 4
plan_head_before: cd757bf99ca0b7df2f3c62a9d7038c61f5800970
plan_head_after: b0f83ab8ace28f8a8407d867039b71a0574f724d
---

# Phase 8 Plan 29: Rally prompt and banner Summary

**At the banner one press of E sends the shown squad for the shown price, or calls it back for free. A blocked offer shows its one reason and sends nothing. Of the rally, a building site and the main building only one answers E.**

| Commit | Content |
| --- | --- |
| `ed8ccb81` | Task 1: who gets E, the offer, the first prompt |
| `1eb463bc` | Task 2: the text of every state |
| `1d0896c5` | Task 3: the wait after a change, one request at a time, messages and the notice |
| `b0f83ab8` | Task 4: the layout, the panel, the banner and the report |

ARMY-02 and ARMY-03 are helped, not completed by this plan. The rendered rows are in 08-38 and 08-39.

## Names for later plans

| Name | Meaning |
| --- | --- |
| `RallyReach.Winner(readback, epoch, survivor)` | The rally that E uses, or null |
| `CampWindowSignal.Rally` | The same ID in the signal of the camp window. The site hint and the site panel stay silent while it is set |
| `RallyOfferView.Read(world, readback, epoch, survivor, rally)` | What the host says: public row, price, both answers, carried money. `CanSend`, `CanRecall`, `Terms()` |
| `RallyPrompt` | `Observe`, `Resolve`, `Show`, `Press`, `Track`, `Notice`, `DropNotice`, `Report`, `Reset` |
| `RallyText.View`, `Reason`, `Refused`, `Done` | All words of the prompt |
| `RallyLayout.Of`, `RallyLayout.Reason` | Places from line counts |
| `RallyFlag.Read(world)` | Place and picture of each banner |
| `campaign.Rally` in the frame record | The shown prompt, or null when none shows |

**The report.** `Action` is `Recall` while a squad is out and `Send` in every other state, also for `Returning`. `Reason` is `camp.money.need` or `campaign.rally.blocked.target`, `.ready`, `.none`, `.unavailable`. `Message` is `campaign.rally.sent`, `.recalled`, `.send-failed` or `.recall-failed`. The other reasons appear only inside the text of a message.

**The camp window.** `FoundationCampWindow.Observe` passes `survivor: _coordinator()?.LocalRunControl?.survivorId` to `Model.Read`. The file still has 497 lines.

## Nodes, for 08-38 and 08-39

| Path | What |
| --- | --- |
| `RallyPanel` | Child of the root, z 15, (320, 544, 640, 96), or (320, 520, 640, 120) with a message of one line |
| `RallyPanel/RallyName`, `RallyPortal` | First row: side, next portal or target |
| `RallyPanel/RallyCounts`, `RallySquad` | Second row |
| `RallyPanel/RallyMessage` | Only while a message shows |
| `RallyPanel/RallyAction` | The box of the action line, without text |
| `RallyPanel/RallyOffer`, `RallyReason` | The texts of the action line. `RallyReason` exists only with a reason |
| `RallyNotice` | Child of the root, z 52, at (24, 76), at most 580 wide |
| `World/RallyBanners/left_rally`, `right_rally` | One banner each with `Pole` and `Flag`, layer z 1 |

The labels are made anew when a text changes.

**Widths in English,** measured in a headless run. The longest action line is "Send squad · 25 money" (171 px) with "No warriors are ready. A squad needs 8." (285 px). With the gap this is 472 of 592 px. The longest measured message is "Squad not sent: No warriors are ready. A squad needs 8. No money was spent." with 560 px.

## Checks

All on `b0f83ab8`, one after another.

| Check | Result |
| --- | --- |
| `basic.strict-build` | PASS |
| `RallyPromptTests` alone, with the tracer | 34 of 34, 1.7 s |
| That class with `CampInteractionTests`, `CampSitePanelTests`, `CampaignHudTests`, `CampaignWireTests`, `CampCopyTests`, `MapViewTests`, `SurvivorsUiStateTests`, `EngineBoundaryTests`, `RallyOrderTests`, `CampTabTests`, `SurvivorsPublicationTests` | 259 of 259 |
| `ArchitectureRuleTests`, `NamespaceRuleTests` | 18 of 18 |
| `basic.headless`; `camp.headless.walls`, `.repairs`, `.main-tiers`, `.guards`, `.clearing`; `camp.headless.lan.races`, `.orders`, `.spectator` | 9 of 9, no engine error in the logs |
| `basic.repository`, with this file | PASS |
| The full suite and a game window | Not run. The plan leaves them to 08-42 |

The camp cases are all headless ones that open a site panel with E. No existing test changed. One LAN run ended with "8 ObjectDB instances were leaked at exit". [08-26](08-26-SUMMARY.md) saw 6 and 8 and found sounds that still played. It was not looked at again here.

**Rules broken once.** Two builds with 13 changes: smaller ID, main building first, silent site, wait of 999 ms, wait for the world, one request, time of a refusal, reason of a status, both messages must agree, target of the command, notice, lower edge, pictures per second. In each build tests of these rules failed, 13 in the first and 7 in the second.

**The views without a window.** A throwaway probe ran inside `camp.headless.walls`. It is not in the code, and no test repeats it.

- The player walked to the left rally. The panel, its report and both banners were there. The offer was blocked for the missing portal. E opened nothing.
- Every state was drawn with the usual and with the expanded catalog. The usual texts had the frames of the contract. With the expanded one the highest panel was 480 px, and its lower edge stayed at 640.
- A real order through the key E in the running game was **not** tried. `RallyTracer_PressAtTheBanner_StartsOneOrder` sends one in a real solo session, but without the scene.

## Deviations from Plan

1. **Two more files.** `RallyLayout` and `RallyFlag` hold the pure places of the panel and of the banner. The plan wanted the layout in `RallyView`; a type of its own is easier to test, and each type needs its own file.
2. **[Rule 1 - Bug] The title was higher than its lines.** The label style of the title adds 7 px between lines, so a wrapped title ran into the next row. The probe found it. The panel sets that space to 0.
3. **[Rule 1 - Bug] A long notice did not wrap.** `StyleDecor.Notice` measures a label that the engine has not measured again. The longest refusal was 592 px wide in a slot of 580. `RallyPanel` now wraps such a text itself. `CampNotice` uses the same helper and may have the same fault with long texts; this plan does not change it.
4. **`RallyPromptTests.cs` has more than 1,000 lines.** The plan asks for one class, and the size rule does not cover test files.

## To look at in 08-42

Nobody has seen any of this drawn.

- E at the banner with a full squad: the pending text, "Squad sent to …", and the second in which Recall has no "E:".
- The accent edge of the action line, the dark box without it, and the warning colour of a reason.
- The panel over feet, loot and work cues at the banner, and next to the strip of the map.
- The banner: foot on the ground, cloth at the top of the pole, behind characters, over the camp pictures.
- One step between the rally and a tower: the prompt and the site hint change places and never show together.
- The notice after leaving during a request.

## Known Stubs

None in this plan.

## Proposals for decisions

1. **A refusal whose number no longer fits.** The host says "not enough ready", but the newest row shows enough. The message then says "The offer changed." and not "Only 8 of 8 warriors are ready." The same holds for money.
2. **The right column while a squad returns** shows the next portal and the planned squad, as at home. The contract names the target and the warriors out only for a running assault.
3. **Back within a second.** A player who steps away and returns to a changed offer within 1 s also waits the full second. So a step to the side cannot turn a press for Send into a recall.

## Self-Check: PASSED

All files and commits named here exist.
