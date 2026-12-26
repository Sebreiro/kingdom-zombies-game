---
phase: 08-zombie-campaign-and-outcomes
plan: "26"
subsystem: portals-on-screen
status: complete
tags: [portals, effects, client]
requires: ["08-09", "08-14", "08-24"]
provides: [PortalStage, PortalLook, PortalFlash, "filled PortalView", "ruin of a portal at its portal"]
affects: ["08-28", "08-32", "08-34", "08-38", "08-42"]
tech-stack:
  added: []
  patterns: [one pure rule that two layers ask with the same time]
key-files:
  created:
    - src/godot-game/game/foundation/campaign/PortalStage.cs
    - src/godot-game/game/foundation/campaign/PortalLook.cs
    - src/godot-game/game/foundation/campaign/PortalFlash.cs
    - src/godot-game/game/foundation/campaign/surfaces/PortalClip.cs
    - src/godot-game/game/foundation/campaign/surfaces/PortalNodes.cs
    - src/godot-game/tests/verification/PortalStageTests.cs
  modified:
    - src/godot-game/game/foundation/campaign/surfaces/PortalView.cs
    - src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs
    - src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 13057
  tasks: 3
  commits: 4
plan_head_before: 5468384e45d348020917a1f2e6fd0b549312c6d3
plan_head_after: f21a7a11f59ab21aa3813f61c450dafb401cdd75
---

# Phase 8 Plan 26: Portals in the world Summary

**A portal shows its two damage steps, a short flash for a hit, its destruction by age and then its ruin. All of it follows from the public row and the time of the same world, so nothing plays twice and a late guest sees the later picture at once.**

| Commit | Content |
| --- | --- |
| `18b03ee7` | Task 1: loop, debris, brightness |
| `91d3d1f6` | Fix of an older fault: the ruin stood 31 u beside its portal |
| `21f98230` | Task 2: destruction and ruin by age |
| `f21a7a11` | Task 3: flash of a hit |

WORLD-02 is helped, not completed by this plan. 08-14 has its rules.

## Who draws what

| Layer | Draws |
| --- | --- |
| Camp layer, `FoundationCampWorld` | Back and front of a standing portal, and the ruin. Nothing while the destruction plays |
| `PortalView`, node `World/PortalEffects` | Loop, debris, flash and destruction. For a ruin only the report row |

Both ask `PortalStage.Of` with the time of the newest public world, so there is no frame with both or with neither.

## Names for later plans

| Name | Meaning |
| --- | --- |
| `PortalStage.Of(health, maximum, destroyedAt, elapsed)` | The `PortalLook`, or null for a maximum of 0 or below |
| `PortalStage.Brightness(look, elapsed, lastFlash)` | How bright the loop is, with the flicker |
| `PortalStage.Clips`, `Picture`, `Amount`, `Foot`, `Rocks` | The two allowed clips; the picture at a time; a public number as a decimal; the move of a clip onto the ground; the authored back and front |
| `PortalStage.DestructionMilliseconds` | 7571 |
| `PortalFlash.Strength`, `LastStart`, `Clear` | The flash of a hit and the time of its last start |
| `PortalView.Report` | `Id` and `Stage` of each drawn portal, in the frame record `campaign.Portal` |

- `campArt` keeps `<portal>:active` and `<portal>:common.s0.16752`. For the 7.571 s of the destruction it has no entry for this portal.
- A portal that a fixture starts as destroyed has the time of destruction 0. Its destruction plays in the first 7.571 s of the run.
- This view plays no sound. 08-32 plays the one of the destruction.

## Sizes

Lines / methods / fields: `FoundationCampWorld` 456 / 17 / 8 (446 before; no new method or field), `PortalView` 296 / 13 / 7, `CampArtCatalog` 401 lines (398 before).

## Checks

All on `f21a7a11`, the last code of this plan, Debug.

| Check | Result |
| --- | --- |
| `basic.strict-build` | Passed |
| `basic.repository` | Passed, again with this file |
| `PortalStageTests` | 22 of 22, 1.4 s with the start of the process |
| It with `CampWorldCueTests`, `WorldProportionTests`, `CampaignHudTests`, `CampaignWireTests`, `CampFixtureTests`, `EffectLedgerTests` | 157 of 157. No older test changed |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests` | 19 of 19, 8 min |
| `basic.headless`, `camp.headless.clearing`, `survivors.headless.combat` | 3 of 3 passed |
| `asset-bindings.cjs --check` | Passed, 180 bindings |

**Rules broken once:** 23 changes in `PortalStage`, `PortalFlash` and `CampArtCatalog`, one at a time. Each made at least one test fail.

**The view without a window.** Each try was undone.

- `camp.headless.clearing` has a destroyed and a living portal: 7,456 frames with `Ruin` and 1,286 with `Intact`, no engine error.
- The same case with a destruction of 400 s instead of 7.571 s: `campaign.Portal` said `Destroying` and `campArt` had no portal, then both changed to the ruin in the same frame. In 8,742 rows never both and never neither.
- `survivors.headless.combat` with three made-up portals that lost health, broke down, went away and came back: passed, no engine error.
- Some runs end with "6 ObjectDB instances were leaked at exit" (8 in one). With `--verbose` the six are sounds that still played at the exit. They are not from this view.

## Deviations from Plan

1. **[Rule 1 - Bug] The ruin and the clip stood beside the portal.** The plan takes the offset rule of the ruin. This rule was wrong: the packed place counts from the middle of a picture 624 px wide, which the beam of the clip needs. So the ruin stood 31 u to the left of its portal and 3.4 u above the ground. This is older than this phase. Now the ruin stands on the ground in the middle of the portal, and the whole clip moves by the same amount. So `CampArtCatalog.Portal` did change, by one line, with the test `Ruin_OfAPortal_StandsOnItsFoot`.
2. **The loop moves down by 26 authored pixels, onto the ground.** With the packed place it looked out over the top of the rocks. Its place from left to right is the packed one.
3. **Two more small files,** `PortalClip` and `PortalNodes`, hold the loaded clip and the nodes of one portal.
4. **`health <= maximum * 0.75` instead of `health * 100 <= maximum * 75`.** It is as exact, and a huge number from a host cannot overflow. `Amount` limits such a number too.
5. **One node shows the loop and the destruction,** because never both show.
6. **Four more tests:** huge numbers, the places of both clips, the ruin, and the copies of the rocks against the map.

## To look at in 08-38 and 08-42

Nobody has seen any of this drawn.

- The four pictures of a living portal: intact, 75 %, 40 % bright and 40 % dark. Check that the loop is visible enough: the rocks cover most of it, and it shows only at both sides.
- The debris lies at the packed places, so most of it is below the ground line, in front of the ground.
- The destruction at about 1.4 s (the beam), 4 s (the burst) and 7 s (the rocks of the ruin), and the change to the ruin without a jump.
- The beam is 68 u long and goes to the right for all six portals. At a left portal this is toward the camp, at a right portal away from it.
- The flash of a hit, by day and at night.

## Known Stubs

None in this plan.
