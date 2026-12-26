---
phase: 08-zombie-campaign-and-outcomes
plan: "10"
subsystem: campaign-core
status: complete
tags: [zombies, combat, movement, stamina, snapshot]
requires: ["08-04", "08-06"]
provides: [ActorProfile.Of, ActorProfile.HealthLimit, ActorProfile.StaminaLimit, RunCombat.MeleeReach, HostileContacts.Follow, ZombieArchetypeTests.Zombie]
affects: ["08-14", "08-16", "08-18", "08-21", "08-23"]
tech-stack:
  added: []
  patterns: [one lookup for every number that differs between bodies]
key-files:
  created:
    - src/godot-game/core/campaign/zombies/ActorProfile.cs
    - src/godot-game/tests/verification/ZombieArchetypeTests.cs
  modified:
    - src/godot-game/core/campaign/definitions/ZombieReader.cs
    - src/godot-game/core/campaign/definitions/ZombieSettings.cs
    - src/godot-game/core/campaign/zombies/HostileContacts.cs
    - src/godot-game/core/combat/RunCombat.cs
    - src/godot-game/core/population/RunVitals.cs
    - src/godot-game/core/session/SessionAuthority.cs
    - src/godot-game/core/snapshot/SnapshotHistoryValidation.cs
    - src/godot-game/core/snapshot/SnapshotPopulationValidation.cs
    - src/godot-game/core/world/RunLocomotion.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 14600
  tasks: 3
  commits: 3
plan_head_before: e49ec9a139733918879d51a9b0301c5cb70b034c
plan_head_after: c901b6a44628a346d7324d3bc620c7bdd846aad8
---

# Phase 8 Plan 10: Numbers for each zombie type Summary

**Every body reads its health, speed, stamina, fists and weapon factor from one lookup. Zombies play with their DT-12 row, everybody else keeps the numbers of before, and the camp sees each hostile where it stands.**

| Commit | Content |
| --- | --- |
| `9e58dfb0` | Profile, own fists, contacts that follow, restore limits |
| `bdadc99e` | Speed, stamina, weapon factor, `MeleeReach` |
| `c901b6a4` | Updates of the vitals, limit of a restored hit, last tests |

## ActorProfile

`ActorProfile.Of(RunDefinitions definitions, RunSurvivor survivor)` is in `KingdomZombies.Core.Campaign.Zombies`. It allocates nothing.

| Member | Unit | Zombie | Everybody else |
| --- | --- | --- | --- |
| `MaximumHealth` | health | DT-12 row | 100 |
| `WalkSpeed` | units per second, the same number as subunits per ms | DT-12 row | 3 |
| `SprintSpeed` | units per second | Its `WalkSpeed` | 5 |
| `MaximumStamina` | stamina | 100 | 100 |
| `StaminaPerSecond` | stamina per second | 12 | 14 |
| `StaminaDelay` | ms after the last spend | 500 | 500 |
| `Fists` | `AttackDefinition`: ms and subunits | DT-12 row, reach 1,100, cost 3 | DT-05 |
| `WeaponFactor` | factor on a held weapon and its arrow, never on fists | DT-12 row | 1 |

- A zombie is a hostile row whose role is an archetype ID, compared exactly. A person with the role `brute` and a stand-in with the role `hostile` count as everybody else.
- `HealthLimit(definitions, survivor)` and `StaminaLimit(definitions, survivor)` are for restore only. A zombie gets 1,000,000 (`ZombieReader.MaximumHealth`, now internal) and 10,000 (`CampaignFields.MaximumCount`), the ends of the ranges a table can have. The present table is not used, because a changed table must never refuse a saved run.
- The backward speed stays a common value of the locomotion settings. A zombie has no look, so it never walks backward.

## Other rules

- `RunCombat.MeleeReach(definitions, inventory, survivor)` returns `decimal?`: the shortest reach of the hands that would strike, or null. **A bow with an empty other hand gives 1,100**, because the empty hand strikes, as in the rule of before. `AttackUncontrolled` still answers `EmptyAmmo` for such a zombie, because the bow counts first. 08-16 and 08-18 must decide what this zombie does.
- `HostileContacts.Follow` replaces each contact that differs from its living hostile body. Rows are not added, removed or moved. Without a difference the same candidate comes back.
- `ZombieSettings.Fists` holds one ready `AttackDefinition` for each archetype.

## Test helper

`ZombieArchetypeTests.Zombie(FoundationSession session, string archetype, decimal x, decimal? health = null, string? wave = null, string? source = null)` returns the ID `zombie-NNNNNN`.

- The session must be an authored one, for example `CampaignRootTests.Authored()`.
- `x` has the coordinates of `PositionSubunitsExact`: world X minus `World.Origin.X`.
- In `CampaignRootTests.Authored()` the origin is at 8,000, so the main building and all survivors have `x` = -8,000.
- The zombie looks at the main building, has full stamina and empty hands. The source is the nearest living portal of its side, the wave is `wave.regular.2.{source}`.
- Its record has the mode `Attack`, direction 0, no stop and no target.

## Checks on `c901b6a4`

| Check | Result |
| --- | --- |
| `basic.strict-build` | PASS, 1 of 1 |
| `basic.repository` with this summary | PASS, 1 of 1 |
| `ZombieArchetypeTests` | 22 passed |
| Classes of task 2 with `ZombieArchetypeTests` | 104 passed, 0 failed |
| Classes of task 3 with `ZombieArchetypeTests` | 113 passed, 0 failed |
| `CampaignCostTests` | 36 passed, 0 failed |
| 32 more classes that use hostiles, combat or the campaign, one after another | All passed |
| `ArchitectureRuleTests` | **Not finished.** It starts builds of its own and was stopped after about six minutes, because no long run was allowed |
| `EngineBoundaryTests` | 1 passed |
| `NamespaceRuleTests` | Not run, it starts builds too |

- No existing test file changed.
- 23 rules were broken one at a time, and each time a test failed in the end. The call of `HostileContacts.Follow` in `SessionRevisions` is one of them: without it the tracer fails. One break first survived, a wrong sprint speed in `Trace`. The test now checks every traced slice.

## Digests of CampaignCostTests

The list in section 8 of `08-MERGE-NOTES.md` is out of date for three scenes. Their stand-ins walk, and now their contacts follow. The scene `morning-small` has standing ones and is equal. Proof: with only `Follow` switched off, all 20 digests equal the old list. So nothing else of this plan changed people or stand-ins. **New list:**

```text
dusk-small 1 dd83b028bf521d1b2423f36b184349cb4df250b7b4bb9282fb3a5013d3962cfa
dusk-small 100 6a460ca59c4cc4036ccb1fed394ea3a74e3687e3d98aee04d32982394fe7cdbf
dusk-small 150 b966f00b5282adde3adb48b8a1150d3d7e74bb2bf21a8154703a1eb145104836
dusk-small 200 3931554782c49bf70197e984492a979de1009b5be5de89e8ce839bdbb7f6bc39
dusk-small 50 fe1ac81da3d374272f3cf3a0fb0cf05b28f5fae7603f46f18fafd57fc439d6c9
morning-small 1 a9f8657ab3988e46e64b8ab2b0f089c480d91dbbcbfff5c9e29f817e9a5e2b1e
morning-small 100 ba673f8c702ba521e1a2e3676bf274dfdc95df0cf293ab5a373beda30b345a2b
morning-small 150 2f03122ce135f87dcdb7f6759f14610c4238a68e061c795f9e358f3e7fc96174
morning-small 200 f6ecf4233399668c54e9d2dc9077e9155ebab0f602e5a40b746d0dc45c000e5a
morning-small 50 058e3b10eef19fe1c909c6fb89c34c5547e934926d2383c4672c17ff2004563e
night 1 f75c85fd3e43a13000cf16ebba607497f6db2819de4c088b3c881c2fad321637
night 15 49446ac783a8fb057e8f505dc8961c1ff0e1c212c3e9c3016f8dcc5992ef85bc
night 30 aea52812779c498f7ea74c54375e2a158fee797e2399df911d75e80e25c21c1e
night 45 3798a66074a3d4d01890b5dc6ccace6207983c80abbcf51318c002cbd957cae5
night 60 160b0df611bcb97b80afee29d0716db06bdc4b791bb2fcaeb2c251bc92761757
night-corpses 1 8a5a72e9e5cffff801013fb6ef9f677a327d0e67d298eef58e00d05d1fcbeeee
night-corpses 10 dee8f06896618dc830cc318348f8609b357f5a7e0bca2303b183f58bfdd23d5c
night-corpses 15 b1884942f48e208150faa83dc3e7855d1c9b93a472b35013faedad9171c70c82
night-corpses 20 0fbb4ce36d40b19e57e58461476ce651ee6634e4534e4872d387a94a69918f46
night-corpses 5 fefed85d8c20421b96c1a5fdcad2a8fc5de1e6c302cdae497a01dd621004fe1f
```

## Deviations from Plan

1. **Two more files.** `ZombieSettings` got `Fists`, so that a lookup allocates nothing. The health limit in `ZombieReader` is internal now, so that the number exists once. The outline names both files and the two added members of the profile.
2. The raw damage of a strike is computed in `Strikes` and not in `StrikeTargets`. The result is the same.
3. The helper `Zombie` adds the body and its contact with `TryAddHostile` and edits the rest in a snapshot.
4. The tests of task 1 were written together with its code. For tasks 2 and 3 the tests failed first.
5. Three added tests: the load factor on the speed of a zombie, the common numbers for everybody else, and the limit of a restored hit on a stand-in.

## Other uses of the common maximum

The search over `src/godot-game/core` found one that a zombie can reach and that is in no file of this plan: `Fatigue` in `ViewProjections` divides the stamina of every shown body by the maximum of a person. Both are 100 today and the result is clamped, so nothing is wrong now. The others are for people only: food, supplies, recruiting, the start population, the view of the local player, healing and the DEBUG fixtures.

## Open points

- **A table can now produce damage above the limit of a save.** The loader accepts a weapon factor up to 100, and the snapshot checks accept a raw damage up to 10,000. A weapon with more than 100 damage and factor 100 would make a run that cannot be restored. The highest value of today is 43.2. Recommendation: let the loader refuse a table whose highest product is above 10,000.
- The step cost was not measured in the Release build, because another session uses the PC. While hostiles walk, the world changes in every step now, so the rest of each person is checked again in every step. 08-42 or the next measurement should look at the scene `night`.
- `ArchitectureRuleTests` and `NamespaceRuleTests` must run once when long runs are free again.
- ZOMB-01 is not complete: 08-18 owns it.

## Known Stubs

None. There is no new security surface outside the plan's threat model.

## Self-Check: PASSED

All files above exist, and the three commits are in the branch.
