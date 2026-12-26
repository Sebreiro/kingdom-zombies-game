---
phase: 08-zombie-campaign-and-outcomes
plan: "09"
subsystem: campaign-client
status: complete
tags: [map-key, input-owner, views, frame-record]
requires: ["08-05"]
provides: ["CampaignWorkspace", "RootCampaign with nine views", "CampaignViewFrame", "CampaignWorld", "CampaignArt", "the block campaign of the frame record"]
affects: ["08-13", "08-24", "08-25", "08-26", "08-27", "08-28", "08-29", "08-30", "08-32"]
tech-stack:
  added: []
  patterns: [pure files in campaign/ and Godot files in campaign/surfaces/, a view gets one frame object and gives one report]
key-files:
  created:
    - src/godot-game/game/foundation/RootCampaign.cs
    - src/godot-game/game/foundation/campaign/CampaignWorkspace.cs
    - src/godot-game/game/foundation/campaign/CampaignWorld.cs
    - src/godot-game/game/foundation/campaign/CampaignViewFrame.cs
    - src/godot-game/game/foundation/campaign/CampaignObservation.cs
    - src/godot-game/game/foundation/campaign/surfaces/CampaignArt.cs
    - src/godot-game/game/foundation/campaign/surfaces/MapWindow.cs
  modified:
    - src/godot-game/game/foundation/RootScene.cs
    - src/godot-game/game/foundation/hud/FoundationSpectatorPanel.cs
    - src/godot-game/game/foundation/world/FoundationWorldInput.cs
    - src/godot-game/tools/game-tests/headless.cjs
    - src/godot-game/tests/verification/CampaignHudTests.cs
decisions: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 23000
  tasks: 4
  commits: 5
plan_head_before: cd93e9fd946720b1294356aa5cddc6d548e1c02d
plan_head_after: ded17632ee2d59b21ef48221ae6b6a702a16f5d2
---

# Phase 8 Plan 09: Client frame of the campaign Summary

**M opens and closes an empty map frame for a living player and for a spectator, each key has one owner in every state, and all nine campaign views exist, get each frame and report into the block `campaign`.**

Four of the five commits belong to this plan. `21481a39` is a tracking commit of the orchestrator between them.

## Members

| Type | Members |
| --- | --- |
| `SurfaceContext` | `Root`, `Gateway`, `Art`, `Copy`, `Coordinator` (function), `Workspace`, `Sounds`, `World()`, `KeepInFront(surface)` |
| `CampaignViewFrame` | `World`, `Equipment`, `Readback`, `Elapsed`, `Survivor`, `Generation`, `Slot`, `Hosting`, `Lan`, `Spectator`, `Connected`, `Camera`, `ViewportWidth`, `Now`, `MapOpen`, `PanelOpen` |
| `CampaignWorld` | `Exists`, `Elapsed`, `Origin`, `Borders`, `Sites` (`CampaignSite`), `Players` (`CampaignPlayer`), `Defeated`, `VictoryShown`, `Read(readback, binding)` |
| `CampaignWorkspace` | `CapturesWorld`, `Handle`, `MapOpen`, `Defeated`, `CardShown`, `Covers`, `CaptureId`, `Changed`, `Interact`, `Observe`, `PanelsConnected`, `CloseMap`, `Ask`, `TakeRequest`, `Reset` |
| `CampaignArt` | `World`, `Identities`, `Effects` (pack names), `Part(pack, key)`, `Place(pack, key)`, `Root(pack)` |

- `Survivor` is null and `Generation` is 0 for a spectator. `Camera` is in subunits and counts from the same zero as every X.
- `RootScene` calls `RootCampaign.Judge` before the panels and `RootCampaign.Observe` after the camera and the characters. `RootCampaign` fills `Elapsed`, `Camera`, `ViewportWidth` and `MapOpen`.
- `RootScene.TakeRequest()` empties the mailbox. Nobody calls it yet; 08-30 does.

## Node names

`CampaignMap` with `Close` and `Title` exists. The views to come use `MapStrip`, `RallyPanel`, `OutcomeCard` and `DefeatScreen`; the draw observer already lists all five.

## Tight files

The limits are 500 lines, 20 methods and 15 fields.

| File | Lines | Methods | Fields |
| --- | --- | --- | --- |
| `RootScene.cs` | 299 | 19 | 14 |
| `FoundationSpectatorPanel.cs` | 358 | 18 | 15 |
| `RootCampaign.cs` | 145 | 7 | 10 |

`RootScene` has room for one method and one field, and the spectator panel has room for no field.

## Results

| Check | Result |
| --- | --- |
| `basic.strict-build` | PASS |
| `basic.repository` | First run FAIL, second run PASS on the same files |
| `basic.headless` | PASS on the final code; the first of three runs failed |
| `CampaignHudTests` | 18 of 18 |
| `BagOpeningTests`, `CampInteractionTests`, `CampSitePanelTests`, `WorldInputPolicyTests` | 12, 15, 23 and 15, all passed |
| `camp-drivers.test.cjs` | 362 of 362 |

- `basic.headless` took 20 to 22 seconds before this plan and 22.0 seconds on the final code. One run in between took 33 seconds. The import is not in these numbers.
- The case now opens the map while a survivor walks and while he is dead.
- Six rules were broken on purpose in one build: the stop of the bag, the lost connection on defeat, the closed hook while a panel is open, the map that closes at death, the used Escape on defeat, and the own player. Seven tests failed. The files were restored.

### Two failures that passed on a second run

Another session used the computer at the same time. No file was changed between the runs, and neither place was changed by this plan.

1. `basic.headless`: `EBUSY` on `preferences.json`. The driver reads the file in a loop while the game replaces it (`headless.cjs`, "the settled volume is saved"). This is a race in the driver and can come back.
2. `basic.repository`: the self-test "a late response to an abandoned native request is discarded" in `survivors-drivers.test.cjs` did not reach its condition in 5 seconds. The file alone then passed 172 of 172. Load is the likely cause, but it is not proven.

## Open

- `ArchitectureRuleTests` and `NamespaceRuleTests` did not run; the orchestrator had closed them for this time. The numbers of the tight files are counted by hand.
- No code sets `Defeated` or `VictoryShown` yet, so defeat and the card are proven only by unit tests. 08-24 reads the rows.
- No test covers these points: the map stays open when the window loses the focus (no code closes it there), and the spectator card gets its focus back after the map closes.
- The start of a run now loads three packs. The error for a broken pack is not tested, because the loader needs the engine.

## Known Stubs

These are planned. Each view has its place, its report with empty values and no text on the screen.

| View | Filled by |
| --- | --- |
| `SplashView` | 08-25 |
| `PortalView` | 08-26 |
| `BackdropView` | 08-27 |
| `MapStrip`, `MapWindow` (frame only) | 08-28 |
| `RallyBanner`, `RallyPanel` | 08-29 |
| `OutcomeCard`, `DefeatScreen` | 08-30 |
| `CrowdReport`, `WireReport` | 08-13, 08-32 |

## Deviations from Plan

- Three more files: `MapMarkerReport.cs`, `CampaignSite.cs` and `CampaignPlayer.cs`, because each type needs its own file.
- `CampaignWorld.Read` also takes the binding of the player, and the world has `Origin`. Section 2.7 of the outline names both additions now.
- While the client waits for the host, M does nothing.

## Self-Check: PASSED
