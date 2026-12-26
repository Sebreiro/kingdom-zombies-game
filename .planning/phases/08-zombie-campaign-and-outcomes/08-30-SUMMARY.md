---
phase: 08-zombie-campaign-and-outcomes
plan: "30"
subsystem: outcome
status: complete
tags: [victory, defeat, menu, input, respawn, admission, client]
requires: ["08-05", "08-09", "08-24"]
provides: [OutcomeState, OutcomeView, OutcomeLayout, OutcomePointer, OutcomeChoice, CampaignPack, "filled OutcomeCard", "filled DefeatScreen", "RunMenuModel.ShowLeave", "FoundationMenu.DefeatDay"]
affects: ["08-36", "08-37", "08-38", "08-39", "08-42"]
tech-stack:
  added: []
  patterns: [one pure rule for the owner of a point that all readers of the raw mouse ask, one pure object that starts a new run only after the old session closed]
key-files:
  created:
    - src/godot-game/game/foundation/campaign/CampaignPack.cs
    - src/godot-game/game/foundation/campaign/OutcomeButton.cs
    - src/godot-game/game/foundation/campaign/OutcomeChoice.cs
    - src/godot-game/game/foundation/campaign/OutcomeLayout.cs
    - src/godot-game/game/foundation/campaign/OutcomePointer.cs
    - src/godot-game/game/foundation/campaign/OutcomeState.cs
    - src/godot-game/game/foundation/campaign/OutcomeView.cs
    - src/godot-game/game/foundation/campaign/surfaces/OutcomeRows.cs
    - src/godot-game/tests/verification/CampaignSurfaceTests.cs
    - src/godot-game/tests/verification/OutcomeCardTests.cs
  modified:
    - src/godot-game/core/population/RunSuccession.cs
    - src/godot-game/core/session/SessionRevisions.cs
    - src/godot-game/game/foundation/FoundationCopy.cs
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/game/foundation/RootCampaign.cs
    - src/godot-game/game/foundation/RootScene.cs
    - src/godot-game/game/foundation/campaign/surfaces/CampaignArt.cs
    - src/godot-game/game/foundation/campaign/surfaces/DefeatScreen.cs
    - src/godot-game/game/foundation/campaign/surfaces/OutcomeCard.cs
    - src/godot-game/game/foundation/inventory/FoundationInventoryWorkspace.cs
    - src/godot-game/game/foundation/menu/FoundationMenu.cs
    - src/godot-game/game/foundation/menu/FoundationRunMenu.cs
    - src/godot-game/game/foundation/menu/RunMenuModel.cs
    - src/godot-game/game/foundation/session/FoundationHostAdmission.cs
    - src/godot-game/game/foundation/world/FoundationWorldInput.cs
    - src/godot-game/tests/verification/CampDefeatTests.cs
    - src/godot-game/tests/verification/RunMenuModelTests.cs
    - src/godot-game/tests/verification/SurvivorsInventoryInteractionTests.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 25700
  tasks: 5
  commits: 5
plan_head_before: ad6c37d788854f8998eacfbd1c300ed45b89960b
plan_head_after: 2197b9d044d144d56ea8c1b63e0783351a2087f4
---

# Phase 8 Plan 30: Victory card and defeat screen Summary

**A victory shows a card that stops nobody and that only the host closes. A defeat shows its day and causes over everything, and leads to the menu or to a new run in the same mode. No click or drag on the card reaches what lies below it.**

| Commit | Content |
| --- | --- |
| `eb0a0296` | Task 1: the card with its texts and buttons |
| `686d0b3a` | Task 2: the places, and who owns a point of the card |
| `a0a497cc` | Task 3: the defeat screen |
| `1628d3ae` | Task 4: leave question, main menu, new run, host that leaves first |
| `2197b9d0` | Task 5: join of a lost run, waiting respawns, checks of the picture packs |

The view halves of RUN-05, RUN-06 and RUN-07 are done. The rendered rows are in 08-38 and 08-39.

## Names for later plans

| Path | What |
| --- | --- |
| `OutcomeCard` | Child of the root, z 56. (424, 160, 432, 192) alone, 216 high in LAN, (512, 160, 416, 216) for a spectator |
| `OutcomeCard/Continue`, `OutcomeCard/MainMenu` | The buttons. A guest has only `MainMenu`. They take no focus |
| `DefeatScreen` | Child of the root, z 59, full view. `DefeatScreen/Surface` is the steel, at most (344, 204, 592, 312) with the usual texts |
| `DefeatScreen/NewRun`, `DefeatScreen/MainMenu` | The buttons. A guest has only `MainMenu`. Disabled for 500 ms, then the first one has the focus |
| `Title`, `Text1`, `Text2`, … | The texts of both, in their order |

Both nodes exist after their first use and are hidden later, not removed.

| Name | Meaning |
| --- | --- |
| `OutcomeState.Of(frame, copy)` | The card, the screen or an empty view |
| `OutcomeState.Guard`, `Request`, `Farewell`, `DefeatDay` | The 500 ms, what a press asks for, the menu text after the host left, the day it names |
| `OutcomeCard.Covers(root, point)` | Whether the shown card owns a point |
| `OutcomeChoice.Step`, `AsksFirst` | New run waits for the closed session. Only Main menu before a defeat asks first |
| `campaign.Outcome` in the frame record | `Causes` holds `MainDestroyed` and `NoSurvivors`, the main building first |
| `CampaignPack.Read(pack, data, size)` | The checks of a picture pack without the engine |

**A refused join of a lost run, for 08-37.** The host sends the reason "Ended: the run of this session is lost." The guest reads "The camp has fallen. Only the host can start a new run." A profile that is already connected still gets its own text first.

**The panels** close on a defeat through `CampaignWorkspace.PanelsConnected` of 08-09. This plan added no code for that. The in-run menu closes in `RootScene.ProjectWorld`.

**Sizes** (lines / methods with constructors / fields):

| Type | Before | Now |
| --- | --- | --- |
| `FoundationRoot` | 477 / 18 / 14 | 489 / 18 / 15 |
| `RootScene` | 293 / 19 / 14 | 311 / 19 / 14 |
| `FoundationInventoryWorkspace` | 475 / 20 / 13 | 490 / 20 / 13 |
| `FoundationWorldInput` | 377 / 20 / 14 | 379 / 20 / 14 |
| `FoundationMenu` | 299 / 20 / 14 | 302 / 20 / 14 |
| `FoundationRunMenu` | 254 / 17 / 12 | 264 / 18 / 12 |
| `RunMenuModel` | 210 / 14 / 2 | 217 / 15 / 2 |

`FoundationRoot` has no free field left. It also uses 95 other types, and the analyzer allows no more. A later plan that needs one more type there must first remove one.

## Checks

All on the code of `2197b9d0`, one after another.

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.headless`, `basic.repository` | PASS |
| `OutcomeCardTests`, `CampaignSurfaceTests`, `CampDefeatTests`, `RunMenuModelTests`, `CampaignHudTests`, `SurvivorsInventoryTests`, `SurvivorsInventoryInteractionTests`, `WorldInputPolicyTests`, `FoundationLanAdmissionTests`, `SurvivorsDeathTests`, `SurvivorsSuccessionTests`, `SurvivorsSnapshotTests`, `SurvivorsPublicationTests`, `CampVictoryTests`, `CampaignWireTests`, `CampRecruitTests`, `MapViewTests`, `RallyPromptTests`, `EngineBoundaryTests`, `CampaignRootTests` | 338 of 338 |
| `CampaignCostTests` and `CampInteractionTests`, tier 1 | 59 of 59 |
| `ArchitectureRuleTests`, `NamespaceRuleTests` | 18 of 18 |
| `survivors.headless.lifecycle` | PASS |
| `camp.headless.lan.races`, `.orders`, `.spectator` | PASS |
| The full suite and a game window | Not run. The plan leaves them to 08-42 |

The logs have no engine error. Three runs ended with "6" or "8 ObjectDB instances were leaked at exit", as in [08-29](08-29-SUMMARY.md). No card and no defeat screen existed in them. It was not looked at again here.

**Rules broken once.** Two builds with 18 changes, among them: the wait of 499 ms, the edge of the card, Continue for a guest, the card in place of the defeat, a cause that is not true, the day of the earlier victory, the notice above the card, a new run before the old session closed, the leave question that leads to the first page, a respawn after the end, the reason of a refused join, an empty region of a picture. Tests of these rules failed: 11 in the first build, 10 in the second.

**The views without a window.** A throwaway probe ran the scene headless. It is not in the code, and no test repeats it.

- Card and defeat screen for every role, with the usual and with the expanded catalog, and with day 1234. The usual frames are those of the contract. The highest defeat with the expanded texts is 536 px. No text or button left its surface, was too small or overlapped another one.
- Real mouse and key events in a solo run and in a hosted run without guests. Continue closed the card. Main menu opened the leave question, and Escape led back to the card. The card lay over the open inventory, and its button worked there. A defeat closed the open in-run menu and the inventory. Escape, I and M did nothing after it. The arrow key moved the focus and wrapped. Enter started a new run in the same mode, and Main menu stayed in the menu.
- **Not** tried: a guest in a real session at the end of a run, and a drag of an item over the card. For both only the rules are tested.

## Deviations from Plan

1. **Three more files.** `OutcomeButton` names the buttons. `OutcomeRows` makes and measures the rows for both views. `CampaignPack` holds the checks of a picture pack: the tests do not compile the folder `surfaces`, so a method in `CampaignArt` could not be tested.
2. **The catalog is not loaded again** when the host leaves after a defeat. `RootScene.Copy` gives the one that is already there. The second loader would also have been one type too many for `FoundationRoot`.
3. **The defeat screen lets two more kinds of events through:** the motion of the mouse and the release of a button. Without them a button that was pressed never learns that the pointer left it. Nothing below reacts, because every panel is closed. Until the 500 ms are over it also takes the focus keys and Enter.
4. **`DefeatDay` keeps the day without a world.** A guest loses the world together with its host, and just then the menu needs the day. The first world of the next run empties it.
5. **`SurvivorsInventoryInteractionTests.Read`** is internal now, so the drag test can use it. No existing expectation changed.

## To look at in 08-42

Nobody has seen any of this drawn.

- The card over the inventory with a bag window below it, over the camp window, the site panel and the map.
- A drag of an item and of a bag window over the card: the preview goes away over the card, the bag window waits at the edge.
- The aim cross and the normal pointer at the edge of the card.
- The card below the transfer notice, and next to the spectator card and the roster.
- Disabled buttons of the defeat for half a second, then the focus frame on New run.
- The menu that shows for up to 1.5 s when a host with guests starts a new run.
- A window that is not 16:9: both surfaces keep their place in the 1280 × 720 frame, as the other screens do.

## Known Stubs

None in this plan.

## Observation

Found by reading, not tried: a guest whose connection drops after the defeat has no world while it waits for the host. The defeat screen would hide for that time. It comes back with the world, or the menu names the day.

## Proposals for decisions

1. **Mouse motion and releases pass the defeat screen** (deviation 3). The plan names only the events over the surface and the keys of the buttons.
2. **Longer buttons stack.** On the card and on the defeat screen both buttons take the full width as soon as one needs more than half of it.

## Self-Check: PASSED

All files and commits named here exist.
