---
phase: 08-zombie-campaign-and-outcomes
plan: "14"
subsystem: campaign-core
status: complete
tags: [portals, combat, barriers, snapshot, public-world]
requires: ["08-04", "08-06", "08-10", "08-16"]
provides: [ProjectileKind.Portal, PortalDamage.Apply, PortalDamage.Boxes, RunCampTerritory.WithDestroyed, "PortalHit rows of arrows and melee", PortalBarrierTests.Hurt]
affects: ["08-17", "08-19", "08-20", "08-21", "08-24", "08-31", "08-32"]
tech-stack:
  added: []
  patterns: [one list of hit boxes for arrows and melee, one writer of the closed flag]
key-files:
  created:
    - src/godot-game/tests/verification/PortalBarrierTests.cs
  modified:
    - src/godot-game/core/combat/ProjectileKind.cs
    - src/godot-game/core/combat/RunProjectiles.cs
    - src/godot-game/core/combat/RunCombat.cs
    - src/godot-game/core/campaign/portals/PortalDamage.cs
    - src/godot-game/core/camp/territory/RunCampTerritory.cs
    - src/godot-game/core/snapshot/SnapshotHistoryValidation.cs
    - src/godot-game/game/foundation/inventory/FoundationEquipmentProjection.cs
    - src/godot-game/game/foundation/sound/characters/SoundBows.cs
    - src/godot-game/tests/verification/BowSoundTests.cs
decisions: []
requirements-completed: [WORLD-02]
metrics:
  completed: 2026-12-23
actuals:
  tokens: 17800
  tasks: 3
  commits: 4
plan_head_before: de8490aef28872d3efc8903dc649f74b3ec2d58c
plan_head_after: d5bf2d698155036b2dec191388e26222022d2d29
---

# Phase 8 Plan 14: Portals as targets Summary

**Players and warriors damage portals with fists, melee weapons and arrows. A portal at 0 health opens its way for good in the same publication, and the host and every guest still read the world.**

| Commit | Content |
| --- | --- |
| `bbeacfad` | Arrows, destruction, open barrier, check of a saved end, new kind in the client |
| `9785ea2d` | Melee, joint and repeated hits |
| `b678110f` | Edges E009 to E013, dawn, restore, paired sites, route of a gatherer |
| `d5bf2d69` | One more check: a destroyed portal wears no weapon |

## Rules

- **Where hits are added:** `RunProjectiles.Apply` for an arrow, at the contact time, and `RunCombat.StrikeTargets` for a strike, at the time of the strike. Both use `CombatState.WithPortalHit`. A hit holds the full damage; the arrow's impact holds the damage that the portal really lost.
- **Where they are dropped:** `RunCampaign.Settle` drops them after its last rule, so `PortalDefenders.Provoke` (08-17) still reads them. `PortalDamage.Apply` leaves them in place.
- **`PortalDamage.Apply`** takes the sum of the hits per portal. Hits with an unknown ID, with no damage, or on a destroyed portal have no effect and never throw. `DestroyedAt` is the end of the moment. The waves of the portal go, its living zombies and their belongings stay.
- **Hit box:** `PortalDamage.Boxes(RunPublication current)` lists the living portals with left, bottom, right and top. The box is `projectileRect` of DT-09: 1,000 subunits to each side of the portal and 9,000 high above the ground. Arrows and melee use the same list.
- **Arrows:** only those for which `HitsWildlife` is true. The name stays, because `CampGuardTests` uses it. An arrow passes a portal that an earlier contact of the same step brought to 0.
- **Melee:** each strike looks for a body first. Without one it takes the nearest living portal in front of the attacker, up to the reach to the near face, inclusive. Somebody inside the box touches it from both sides. A terrain blocker stops the strike. The weapon wears as on a body. The outcome of the attack has no `DamageHit`. The lookup is `RunCombat.PickPortal`; 08-19 needs no other entry than `AttackUncontrolled` or `Prepare`.
- **`RunCampTerritory.WithDestroyed(candidate, map, portalIds)`** is the only rule that changes the `Active` flag after the start.
- **A portal that a fixture starts as destroyed** has health 0, `DestroyedAt` 0, no defense and an inactive territory row. `Phase08_E011` asserts the first two.

## For later plans

- **08-17:** in step 4 `frame.Candidate.Combat.PortalHits` can hold rows that did nothing: unknown portal, damage 0 or less, or a portal that was destroyed before. For "real damage only" compare the portal in `frame.Moment.Campaign` and `frame.Campaign`.
- **08-20, 08-31:** `PortalBarrierTests.Hurt(session, portalId, health)` is internal. The private helpers `Fell` (one real blow destroys a portal) and `Strike` can become internal when another class needs them.
- **08-21:** a spit is hostile, so it passes portals already.
- **08-24:** the public rows are not filtered yet. A guest sees the end of an arrow at an unexplored portal until that plan.
- **08-32:** an arrow at a portal sounds like metal. A blow with a melee weapon is still silent. It has no `DamageHit`.
- A stuck arrow at a portal is not drawn, because `StuckArrows` keeps arrows only for `Terrain` and `Defense`.

## Checks

Debug, on `d5bf2d69`.

| Check | Result |
| --- | --- |
| `PortalBarrierTests` | 48 passed. Slowest test: `Player_EveryAttack_DamagesThePortal`, 0.75 s, with the start of the process |
| All 100 classes that use a session, a root, tables or the projection, in one process | 1,482 tests, 1,478 passed, **4 failed: exactly the four of U-40** |
| Digests of `CampaignCostTests`, full worlds | All 20 equal the list in `08-12-SUMMARY.md` |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests` | 19 passed, 5 min 10 s |
| `basic.strict-build` | Passed |
| `basic.repository` | Passed, with this summary in the index |

- **The public world:** `PortalTracer` reads the world after the hit twice, as the host has it and after `Encode`, `Decode` and the parts of the wire. Both give one end with the kind `Portal`. Without the change in `ImpactFrom` this test fails.
- **20 rules were broken one at a time, and each time a test failed:** the kind in the reader and its sound; the flag; the barrier; the waves; destroyed twice; hits without damage; the fall at exactly 0; the boxes of destroyed portals; hostile and tower arrows; the running health; the hits in flight; a zombie's blow; the facing; the inclusive reach; the blocker; the wear; the portal, the source and the kind of source in a save.
- Not run: `check.cjs --pr`, whole groups, any window. `camp.headless.walls` (U-42) was not run and not touched.

## Deviations from Plan

1. **The plan ran before 08-13** (U-39). Nothing of 08-13 was needed. The client changes are one condition in `FoundationEquipmentProjection` and one line in `SoundBows`.
2. `PortalDamage.Boxes` is an extra internal method, so that the box exists once.
3. `PortalDamage.Apply` does not sort the hits. It uses only their sum, so an order has no effect. A test compares both orders.
4. A saved impact at a portal is also checked by its own test, `PortalImpact_ChangedSave_IsRefused` (T-08-67).
5. `PairedSites` first expects `TreesBlock` and not `PortalBlocks`: when both conditions are missing, the camp names the trees first. This is the old order of `BuildStatus`.
6. The gatherer walks from the far side to the plants of the camp, because no plant stands beyond the first portal.
7. The barriers are derived twice: by `WithDestroyed`, for the later rules of the same moment, and by the constructor of `RunPublication`, as before.
8. The tests of task 1 were written together with its code. The tests of task 2 failed first. Task 3 needed no change of the game code.

No defect of an earlier phase was found.

## Known Stubs

None. There is no new security surface outside the plan's threat model.
