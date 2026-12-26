---
phase: 08-zombie-campaign-and-outcomes
plan: "27"
subsystem: clock-and-sky-on-screen
status: complete
tags: [clock, hud, sky, backdrop, client]
requires: ["08-05", "08-09", "08-13", "08-24"]
provides: [clock without a remaining time, clock for spectators, SkyCycle, SkyLook, SkyKey, SkyLayer, "filled BackdropView"]
affects: ["08-28", "08-32", "08-38", "08-39", "08-42"]
tech-stack:
  added: []
  patterns: [one pure rule for the sky and the backdrop that only takes the published phase]
key-files:
  created:
    - src/godot-game/game/foundation/campaign/SkyCycle.cs
    - src/godot-game/game/foundation/campaign/SkyKey.cs
    - src/godot-game/game/foundation/campaign/SkyLayer.cs
    - src/godot-game/game/foundation/campaign/SkyLook.cs
  modified:
    - src/godot-game/game/foundation/campaign/CampaignWorld.cs
    - src/godot-game/game/foundation/campaign/surfaces/BackdropView.cs
    - src/godot-game/game/foundation/hud/FoundationHudState.cs
    - src/godot-game/game/foundation/hud/HudStateClockView.cs
    - src/godot-game/game/foundation/hud/HudPaneVitals.cs
    - src/godot-game/game/foundation/hud/HudPaneCover.cs
    - src/godot-game/game/foundation/hud/HudRunScene.cs
    - src/godot-game/game/foundation/automation/FoundationDiagnostics.cs
    - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 21551
  tasks: 4
  commits: 5
plan_head_before: 243cfd8b2668c8a0049bec2ea30aa883f0f2b6ce
plan_head_after: 1b5a164c21d721baa973d6736c693710ab14dcf8
---

# Phase 8 Plan 27: Clock, sky and backdrop Summary

**The clock says day, phase and stage, and nothing on the screen says how many minutes are left. The sun and the moon show it instead, from the published phase. Behind the world stand clouds, hills and two forests, and the night darkens the world but no name and no marker.**

| Commit | Content |
| --- | --- |
| `4e5512ff` | Task 1: the clock text, its record and its checks |
| `3b1ec672` | Task 1: the content bindings, written on the committed tree |
| `d233dbbc` | Task 2: the plate that grows, and the clock for spectators |
| `07796549` | Task 3: sun, moon and the colour of the sky |
| `1b5a164c` | Task 4: the layers and the light |

The first two are the text change. After a merge that touches the texts, generate the files again with the text tool and write the bindings on a committed tree.

WORLD-03 is helped, not completed by this plan. 08-06 has its rules.

## Names for later plans

| Name | Meaning |
| --- | --- |
| `HudStateClockView.Stage`, `campClock.Stage` | The stage as the host sent it. The remaining time is gone from both |
| `FoundationHudState.ClockPlate(lines)` | Height of the plate (24 px for each line) and the top of the hint (12 px below) |
| `FoundationHudState.CoveredClockTop(...)` | Top of the plate under a full screen. It ends 2 px above the edge of the window |
| `FoundationHudState.ShowsPart(living, part)` | Which direct children of `RunHud` show. A spectator sees only `ClockBackplate` |
| `CampaignWorld.Night`, `PhaseStartedAt`, `PhaseEndsAt` | The published phase |
| `SkyCycle.At`, `Keys`, `Repeat`, `Tinted` | The look at a time, the packaged light keys, the places of a repeated row, and which children of `World` take the light |
| `BackdropView.Report` | `Body`, `X` and `Y`, in the frame record as `campaign.Sky` |

- A new direct child of `World` gets darker at night. One that must stay bright needs an exception in `SkyCycle.Tinted`.
- `RunHud` is now visible for a player without a survivor. A check that took it as a sign of a living player must look at its other parts.
- The layers are in the node `Sky/Backdrop`. It enters the scene with the first frame of the first run.
- The placeholder type `countdown` stays in the formatter, but no row uses it. Only tests do.

## The layers as built, for 08-42

All stand on y 540 and draw without smoothing.

| Layer | Pictures | Scale | Period | Share of the camera | Colour |
| --- | --- | --- | --- | --- | --- |
| Clouds | 4, at x 60, 380, 700, 1020 and y 180 to 210 | 2 | none | 0 | (0.80, 0.85, 0.85) |
| Sun | Disc of 64 px `#FFF3C4`, ring of 2 px `#4A3218` | 1 | none | 0 | |
| Moon | Packaged part `moon`, 42 px | 2 | none | 0 | |
| Hills | `hill` | 3 | 2688 px | 0.12 | (0.65, 0.70, 0.66) |
| Middle forest | Birch at 0, oak at 150 authored px | 1.5 | 450 px | 0.35 | Trunks (0.42, 0.49, 0.47), leaves (0.47, 0.54, 0.49) |
| Near forest | Birch at 0, oak at 280 authored px | 2 | 1120 px | 0.7 | (0.30, 0.36, 0.34) |

## Tests that changed

Decisions: U-02 (no remaining time) and U-15 (the stage in the clock).

| Test | Old | New |
| --- | --- | --- |
| `ClockTracer_FreshSession_SchedulesOnFirstStep` | (1, false, 599000, false, "Day 1 · Night in 9:59") | (1, false, 0, false, "Day 1 · Daylight · Stage 0"); the third value is now the stage |
| `ClockTracer_NightfallBoundary_ReachesHudText` | "Day 1 · Dawn in 5:00" | "Day 1 · Night · Stage 0" |
| `HudClock_LastThirtySeconds_WarnsOnlyInDaylight`, 569999 | "Day 1 · Night in 0:31" | "Day 1 · Daylight · Stage 0" |
| the same, 570000 and 599999 | "Day 1 · Night in 0:30" and "… 0:01" | "Day 1 · Night is close · Stage 0" |
| the same, 600000 and 899999 | "Day 1 · Dawn in 5:00" and "… 0:01" | "Day 1 · Night · Stage 0" |
| the same, 900000 | "Day 2 · Night in 10:00" | "Day 2 · Daylight · Stage 0" |
| `CampCopyTests`, contract row of the clock | "Day 2 · Night in 0:30" | "Day 2 · Daylight · Stage 1" |
| `Format_Quantities_…`, `Format_InvalidArguments_…` | the packaged row with a countdown | the same values, on a catalog that the test gives a countdown row |
| `camp-drivers.test.cjs`, `camp.clock.day` | "Day 1 · Night in 0:26" | "Day 1 · Daylight · Stage 0" |
| the same, second row | "Day 2 · Night in 1:30" | `campaign.clock.night-close`, "Day 2 · Night is close · Stage 1" |
| the same, two sample frames | "Day 1 · Night in 9:53" and "Day 1 · Night in 0:25" | "Day 1 · Daylight · Stage 0" and "Day 1 · Night is close · Stage 0" |

`camp-headless.cjs` now compares the whole clock record with the exact row and needs all three texts in one run. `camp-solo.cjs` also needs the text "Night is close".

## Files of the outline that did not change

- `FoundationAppearance.cs`: the light falls on `RunAppearance` as a whole, so no character needs its own rule.
- `FoundationActorNode.cs`: `Player` and `Actor_…` carry the names and are exceptions of the light.
- `FoundationCampCues.cs`: the work cues and the aim cross are layers outside `World`, so the light does not reach them.
- `FoundationWorld.tscn`: all new nodes come from code, so its pinned number of nodes stays.

## Checks

All on `1b5a164c`, the last code of this plan, Debug.

| Check | Result |
| --- | --- |
| `basic.strict-build` | Passed |
| `basic.repository` | Passed, again with this file |
| `asset-bindings.cjs --check` | Passed, 180 bindings |
| The 13 content cases: `data.foundation`, `data.items-combat`, `data.zombies`, `data.remaining`, `data.economy`, `data.world`, `text.catalog`, `text.compatibility`, `text.support-catalog`, `text.support-native`, `layouts.camp`, `layouts.map-warnings`, `content.census` | 13 of 13 passed; `text.compatibility` alone |
| `CampaignHudTests` | 33 of 33 in 2.5 s |
| It with `CampClockTests`, `CampCopyTests`, `SurvivorsUiStateTests`, `CampaignWireTests`, `WorldProportionTests`, `PortalStageTests` | 126 of 126 |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests` | 19 of 19, 5.5 min |
| `camp-drivers.test.cjs`, `survivors-drivers.test.cjs`, `catalog.test.cjs` | 634 of 634 |
| `basic.headless`, `camp.headless.clock`, `survivors.headless.lifecycle`, `survivors.headless.inventory`, `camp.headless.lan.spectator` | 5 of 5, no engine error in the logs |
| The full suite, a game window, `camp-solo.cjs` in a game | Not run. The plan leaves them to 08-42 |

**Rules broken once.** Four builds with 18 changes, and one change of a text file. Each change made its own test fail: warning text, stage, missing stage, countdown placeholder, plate height, gap of the hint, covered top, parts of a spectator, length and start of the phase, body at nightfall, height of the sun, day look, blending, broken keys, gap on the left and on the right, share of the camera, exceptions of the light.

**The view without a window.** A throwaway probe wrote what the nodes had in four headless runs, all passed. It is not in the code.

- Clock texts of 1, 2 and 3 lines made a plate of 24, 48 and 72 px with the hint at 36, 60 and 84. The text needed 19, 43 and 67 px.
- Under the open inventory the plate moved up only for three lines and ended 2 px above the edge.
- After a death only `ClockBackplate` showed. After the respawn every part came back.
- The sky went through day, dusk, night and dawn. `Player` and `ArrowPreview` stayed white; every other child of `World` had the light of the sky.
- Leaving a run gave the menu its first colour, hid the layers and gave the world its full light.

## Deviations from Plan

1. **[Rule 1 - Bug] The first version of `BackdropView` stopped the start of the game.** The views are created before the scene has its sky. The headless runs found it before any commit. The layers now enter the sky with the first frame.
2. **`CampaignWorld.cs` changed too.** The view gets its world from there, and the phase was not in it.
3. **`SkyKey` and `SkyLayer` are files of their own.** The rules of the code allow one type for each file.
4. **One more test for the sky,** `Sky_BrokenLightKeys_AreRefused`: a map without a full rising cycle stops the start, not a frame.

## To look at in 08-42

Nobody has seen any of this drawn.

- The horizon as a whole: hills behind the middle forest, both forests behind the camp, and no gap at both ends of the map.
- The near forest between the authored trees of the camp. It must not look like something to cut.
- Sun and moon get darker with the light, as the plan says for every layer. At night the moon has about 60 to 75 % of its brightness. If it looks too dull, take the two bodies out of `Light`.
- The sun in front of a cloud, and the ring of the sun.
- A night fight: zombies, arrows and spit against the darker ground.
- The clock with the expanded texts in two and three lines, in the ordinary layout and under the inventory.
- A spectator who gets a survivor again: the clock can be away until the first status arrives.

## Known Stubs

None in this plan.

## Self-Check: PASSED

All files and commits named here exist.
