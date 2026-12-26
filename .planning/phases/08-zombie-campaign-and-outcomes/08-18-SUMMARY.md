---
phase: 08-zombie-campaign-and-outcomes
plan: "18"
subsystem: campaign-core
status: complete
tags: [zombies, melee, contact-limits, defenders, guards]
requires: ["08-06", "08-14", "08-16", "08-17"]
provides: [ZombieStrikes.Act, ContactSlots.Grant, RunCombat.StrikeAt, RunCampGuards.Struck, PortalDefenders.WavePrefix]
affects: ["08-19", "08-20", "08-21", "08-23", "08-31", "08-33", "08-34"]
tech-stack:
  added: []
  patterns: [contact slots that are computed again in each step and never stored]
key-files:
  created:
    - src/godot-game/core/campaign/zombies/ContactSlots.cs
  modified:
    - src/godot-game/core/campaign/zombies/ZombieStrikes.cs
    - src/godot-game/core/campaign/zombies/ZombieTargets.cs
    - src/godot-game/core/campaign/zombies/NearThreats.cs
    - src/godot-game/core/campaign/waves/PortalDefenders.cs
    - src/godot-game/core/campaign/CampaignChecks.cs
    - src/godot-game/core/combat/RunCombat.cs
    - src/godot-game/core/combat/RunCombatDefinitions.cs
    - src/godot-game/core/content/CombatDefinitionsReader.cs
    - src/godot-game/core/camp/guards/RunCampGuards.cs
    - src/godot-game/core/camp/guards/GuardAttacker.cs
    - src/godot-game/tests/verification/ZombieTargetTests.cs
    - src/godot-game/tests/verification/RegularWaveTests.cs
    - src/godot-game/tests/verification/ZombieArchetypeTests.cs
decisions: []
requirements-completed: [ZOMB-01]
metrics:
  completed: 2026-12-23
actuals:
  tokens: 25400
  tasks: 3
  commits: 5
plan_head_before: 4c1750ec1c7ab404a3f066f87e8cc3f27a33d6c4
plan_head_after: a3cdb2a2e2d071d87ff3a0840c04ad153ffa8dc0
---

# Phase 8 Plan 18: Melee strikes of zombies Summary

**Zombies strike people, walls, towers and the main building with their own hands and weapons. At most six strike one structure and at most three strike one person. Defenders go for people near their portal first, and a struck tower remembers who struck it.**

**One sentence of the plan was not built as written: a tower does not aim at a farther zombie that struck it.** See deviation 1.

| Commit | Content |
| --- | --- |
| `539562b1` | Task 1: one strike at a named target, and `ZombieStrikes.Act` |
| `3ce8bc91` | The held-out test E026 |
| `2d628cab` | Task 2: limits, ties, E023, E024, E028, E029 |
| `182a120a` | Task 3: defenders, memory of towers and main building |
| `a3cdb2a2` | Two tests of this phase follow the new rule (U-43) |

## Signatures

```csharp
// RunCombat
internal static (CombatStatus status, CombatCandidate? candidate, decimal structureDamage) StrikeAt(
        RunPublication current, RunSurvivor attacker, string targetId)
// ContactSlots
internal static ImmutableArray<(string zombieId, string targetId)> Grant(RunPublication root)
// RunCampGuards
internal static CampGuardsState Struck(CampGuardsState state, string structureId, string survivorId, decimal at)
```

## Rules

- **`StrikeAt`** turns the attacker, pays stamina, cooldown and wear, and hits with every hand that can strike. A missing, dead or allied target costs nothing. Only a hostile can hit a structure. The caller takes `structureDamage` from the structure. Bows are ignored here, so `EmptyAmmo` never appears.
- **`Grant`** sorts all pairs in reach: the zombie's own target, the shorter way, the lower zombie ID, a person before a structure, the lower target ID. A zombie that cools down keeps its place. The limits come from `contactLimits` in the combat table. The result is in zombie ID order.
- **Reach** is inclusive. To a person it is the way between both contacts, with height, and terrain stops it. To a structure it is the way on the ground to the near side.
- **`Act`** does nothing for an empty interval or an ended campaign. A later zombie sees what the earlier ones did, so a dead target costs the second one nothing.
- **How the wave kind is read:** only from the start of `ZombieRecord.WaveId`, compared ordinally with `PortalDefenders.WavePrefix` (`wave.defense.`). The wave itself is gone after its last release. The rule ends in the moment in which the source portal is destroyed.
- **Memory:** `Struck` is called for a tower or the main building with damage above 0. The guards of the step have fired already, so it works from the next step on.

## Held-out test

`Phase08_E026_ShuffledTargetsGiveTheSameRun` **passed at its first run**, on the code of task 1.

- I had read `ZombieTargets.cs` for task 1 before I wrote the test. So the test is written from the specification text, but not by somebody who did not know that file. `ContactSlots` had no limits and no ties at that time.
- The restore sorts most rows by ID. So the test also changes the order in the live root. Campaign records are not permuted, because the restore refuses another order.
- A broken tie between people is caught by E026. A broken tie between towers is caught only by `Choice_ShuffledRows_StaysTheSame`, because towers come in the order of the table.

## Time of one `Act`

300 shamblers in contact with the main building, 200 samples after 20 for warm-up, optimized build, three runs for each row. The PC was almost idle; one reading at the start of a run showed 100 %.

| Scene | Strikes | `Act` median | `Act` p95 | Part of `Grant`, median |
| --- | --- | --- | --- | --- |
| 1 person | 9 | 1.0 to 1.1 ms | 1.4 to 1.5 ms | 0.9 ms |
| 12 people | 42 | 1.6 to 1.9 ms | 5.1 to 5.4 ms | 1.4 to 1.6 ms |
| 12 people, first process alone | 42 | 3.7 to 3.9 ms | 5.1 to 6.0 ms | 3.3 to 3.4 ms |

- The last two rows are the same scene. In the second row the scene with 1 person ran before it in the same process. I think the runtime had optimized the code by then, but I did not prove it.
- Almost all of the time is `Grant`, not the strikes. I did not look for the part of `Grant` that costs most, and I changed nothing.
- The full step with 300 zombies is measured in 08-23. The build was Debug with `Optimize=true`, because the tests do not compile in Release.

## Changed tests (U-43)

Both files were created on this branch and are not on `origin/dev`.

- **`ZombieArchetypeTests.ZombieTracer_Brute_StrikesFollowsAndRestores` (08-10):** the test gives the attack commands itself, but now the brute also strikes by itself in a step. The first step is 0 ms instead of 100 ms, and the target is moved away before the last cooldown ends. Every expected value is the same. The test still fails when `HostileContacts.Follow` is taken out of the step.
- **`RegularWaveTests.NightTwo_Tracer_ReleasesOneWavePerSide` (08-15):** the first zombies fight at the camp before 90 s, so they are not rested and their weapons are worn. Each pair is now checked 15 s after its release instead of all at the end. Type, belongings, health and stamina stay exact. At 90 s the test still checks mode, place and contact of all twelve.

## Checks

Debug, on `a3cdb2a2`, if nothing else is said.

| Check | Result |
| --- | --- |
| `ZombieTargetTests` | 77 passed |
| `ZombieTargetTests`, `CampGuardTests`, `CampSafetyTests`, `CampCoherenceTests`, `CampaignRootTests` | 171 passed on the code of `182a120a`; the last four are not edited |
| `SurvivorsMeleeTests`, `SurvivorsDeathTests`, `CampStructureTests`, `CampRepairTests` | Passed, not edited |
| 91 classes that use a session, a root or tables, in one process | 1,376 tests, 1,372 passed, **4 failed**: exactly the four of U-40 |
| Digests of `CampaignCostTests`, full worlds | All 20 equal the list in `08-12-SUMMARY.md`, on the code of `182a120a` |
| `basic.strict-build` | Passed after each task and at the end |
| `basic.repository` | Passed, with this summary in the index |

- **The call in the step (carry-over of 08-06):** without `ZombieStrikes.Act` in `ActCamp` four tests fail, also the tracer.
- **Rules broken one at a time, then restored.** In the end a test failed for each. Four breaks passed at first, and I added checks for them: terrain, height, dead structures, and "the nearest to the zombie" among people near the portal. Some breaks did not compile at first and ran again in another form.
- **Not run:** `ArchitectureRuleTests`, `NamespaceRuleTests`, `check.cjs --pr`, whole groups, the headless cases, any window. `camp.headless.walls` (U-42) was not run.

## Deviations from Plan

1. **A nearer hostile stays the target of a tower.** The plan says that the slot aims at the farther zombie when that one strikes the tower. The specification 8.1, AC-37 of phase 7 and `CampGuardTests.Phase07_E142_TargetsFollowDistanceAttackerAndIdentity` say: the nearest first, and an attacker wins only at the same distance. I kept that rule. `Tower_StruckByAZombie_AnswersNextStep` proves the tie from the next step on, and that a nearer hostile stays the target.
2. **The held-out test came before task 2** and not before task 3. So it also guards the new limits and ties.
3. **More files than planned:** `NearThreats.cs` (people in reach, the box of a structure, the attackers near a portal), `PortalDefenders.cs` and `CampaignChecks.cs` (one constant for the start of the wave ID), `GuardAttacker.cs` (comments), and the two changed tests.

## For later plans

- **08-20:** kills and a destroyed main building of a step are in the root before `Settle`. A structure that a strike destroyed keeps its order and tier until the next step, where `CampSiteOrders.Destroy` cleans it. That revision restores.
- **08-21:** a zombie with a bow in one hand and arrows in the other gets no place in `Grant`. With two broken weapons a zombie stands at its target and does nothing. With an empty bow and a free hand it uses its fist. The plan 08-21 brings the fallback for the first two.
- **08-23:** `Grant` does not look at the mode, so a zombie in `Retreat` would still strike. Its cost is the first thing to look at when the step with 300 zombies is too slow.
- **08-19, 08-31, 08-34:** a zombie in contact strikes in the first step above 0 ms. A test that wants a quiet zombie needs a step of 0 ms or a distance above its reach. A zombie from the helper has no own target before its first step.
- **Living frames:** a frame that is not finished can be struck, as with hostile arrows. A ruin cannot.

## Known Stubs

None. There is no new security surface outside the plan's threat model.
