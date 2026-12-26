---
phase: 08-zombie-campaign-and-outcomes
plan: "25"
subsystem: effects-on-screen
status: complete
tags: [spit, bloater, effects, client]
requires: ["08-09", "08-13", "08-24"]
provides: [EffectLedger, EffectKind, EffectSource, EffectPicture, "filled SplashView", "checked bloater.radiusUnits and bloater.lifetimeSeconds"]
affects: ["08-32", "08-35", "08-38", "08-39", "08-42"]
tech-stack:
  added: []
  patterns: [a pure list of pictures from state and time, a view that keeps one node for each picture]
key-files:
  created:
    - src/godot-game/game/foundation/campaign/EffectLedger.cs
    - src/godot-game/game/foundation/campaign/EffectKind.cs
    - src/godot-game/game/foundation/campaign/EffectSource.cs
    - src/godot-game/game/foundation/campaign/EffectPicture.cs
    - src/godot-game/tests/verification/EffectLedgerTests.cs
  modified:
    - src/godot-game/game/foundation/campaign/surfaces/SplashView.cs
    - src/godot-game/core/campaign/definitions/ZombieReader.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 12780
  tasks: 3
  commits: 3
plan_head_before: 337f7430c7cba08004dd38e3c4fbaa7ced9bf11a
plan_head_after: 7549e29ce8aa1babc9daea51fc873b5fa2e9844f
---

# Phase 8 Plan 25: Spit and acid effects Summary

**Every spit of the drawn state shows in flight, each hit gives one splash, and a dead bloater gives a burst and a stain of 20 s. All pictures follow from the drawn state and its time, so nothing plays twice, and a late guest sees only what is left.**

| Commit | Content |
| --- | --- |
| `1efefad8` | Task 1: spit in flight |
| `b1339e8b` | Task 2: splash, burst, stain, both values from the zombie table |
| `7549e29c` | Task 3: limits, packaged values |

COMBAT-07 is helped, not completed.

## Names for later plans

| Name | Meaning |
| --- | --- |
| `EffectLedger.Read(frame)` | Sources of the drawn state: spit, ends of spit, bodies of bloaters. A row with a broken number gives none |
| `EffectLedger.Show(sources, elapsed, cameraX, stain)` | The pictures at that time, after the limits, in the order of kind and ID |
| `EffectLedger.Stain(zombies)` | Lifetime in ms and radius in units from `content/config/zombies.json` |
| `EffectPicture` | `Kind`, `Id`, `X`, `Y` (subunits), `Rotation`, `Frame`, `Alpha`, `Progress`, `Radius` (pixels) |
| `SplashView.Report` | `Spits`, `Splashes`, `Bursts`, `Stains` that are drawn now. In the frame record it is `campaign.Effect` |
| Node `World/CampaignEffects` | One child for each picture, named by kind and ID, for example `Spit_7` |

- 08-32: a burst starts at the time of death of the body, and a splash at `Impact.Time`. This plan plays no sound.
- 08-35: `Report` counts after the limits. With five fresh bloaters `Bursts` and `Stains` are 4.
- A wrong radius or lifetime now stops the start of a run, with the file, the field, the value and the reason.

## Sizes to look at in 08-42

| Picture | Size and place |
| --- | --- |
| Spit | One picture of 16 × 16 px, scale 1, layer 45. The head of the drop is at the place of the spit and points along the flight |
| Splash | 20 × 20 px, scale 1, layer 45, centred on the contact |
| Burst | 6 splashes of 20 × 20 px, 60 degrees apart, the first to the right. They move out from 0 to 48 px in 600 ms and run through the eight splash pictures. The centre is on the ground line, so two of the six pass below it |
| Stain | 96 × 12 px, centred on the ground line, layer 0 |

The packed picture of the stain has only 33 drawn pixels of 400, in a ring of drops. At 96 × 12 px it is a loose pattern and not a closed puddle.

## Checks

All on `7549e29c`, the last code of this plan.

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.repository` | 2 of 2 passed. `basic.repository` ran again with this file |
| `EffectLedgerTests` | 21 of 21, 0.7 s |
| It and nine classes that read the same tables and rows | 222 of 222 |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests` | 19 of 19 |
| `basic.headless`, `survivors.headless.combat`, `camp.headless.guards` | 3 of 3 passed |
| `asset-bindings.cjs --check` | Passed, 180 bindings |

**Rules broken once:** 21 changes in `EffectLedger` and `ZombieReader`, one at a time. Each made at least one test fail: both ends of the age, the type of arrows and of impacts, the archetype, the limit of four, camera, start and ID in the order, the limit on spit, limits before the age, the turn, the fade, broken numbers, the pace of the pictures, a fixed lifetime, a fixed radius, both checks of the loader, the height of a burst.

**The view without a window:** no headless case has a spit or a bloater yet. So the view got four made-up effects every 300 ms for a moment, in `survivors.headless.combat` and `survivors.headless.lifecycle`. Both passed, with all four kinds in the frame record and no engine error. A wrong word in the shader made the first case fail, so a headless run finds such an error. Both tries are undone. The warning "6 ObjectDB instances were leaked at exit" is the same with the old empty view.

## Deviations from Plan

1. **The spit gets its colour from a small shader.** The packed picture is purple (145, 16, 100). Multiplied by the green of `spit.projectile` it would be a nearly black red (80, 10, 26), hard to see at night. The shader takes only the shape from the picture and paints it in the packed colour, like the splash.
2. **The spit picture is turned by another quarter turn.** Its drop falls down, so with the plain angle it would fly sideways. `EffectPicture.Rotation` is still the angle of the flight; only the view adds the turn.
3. **`Spit_OnAGuest_ReachesItsSplash` came with Task 2,** because it needs the splash.
4. **`EffectPicture.Radius`** is new. Without it the width of the stain could not be tested without the engine.
5. **The opacity of the burst (0.8) is a constant too,** and the test compares it with the pack.
6. **`Reset` also removes the node `CampaignEffects`,** because the world goes away right after it. The next run makes a new one.
7. **Two more tests:** broken numbers, and a stain that is over takes no place among the four.
8. The limit of 24 together cannot be reached now: three kinds of four are 12.

## Open points

- **08-42:** look at all four pictures, at the colour of the spit at night, and at the stain on the ground. Nobody has seen them drawn.
- **08-35:** the first headless case with real spitters and bloaters. Until then only unit tests join the public rows with the pictures.

## Known Stubs

None in this plan.
