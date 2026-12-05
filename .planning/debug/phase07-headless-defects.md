---
status: awaiting_human_verify
trigger: "07-27 headless scenarios found three defects: (1) role change on opening survivors always NotAtMainBuilding; (2) hauling loses corpse boots (Id 3), census also double-lists hauler outfit Ids 4-9; (3) hurt gatherer at 56 health (threshold 60) never eats"
created: 2026-12-02
updated: 2026-12-02
---

## Current Focus

bug_class: Bohrbug (all three deterministic)
hypothesis: D1 = target check already equals the authored 4 u fire area; opening survivors never return (07-22 decision 3) -> orchestrator decision. D2 = census missed nested contents of stash page-2 containers (no game loss). D3 = gatherer never at or below 60 % at a decision point (safe-rest regeneration through hits from beyond 12 u).
test: Tier-1 HaulCorpse_EquippedBoots_EveryItemReachesTheStash and Upkeep_ArrowHurtGatherer_EatsOnlyBelowThreshold; rows roles, hauling, gathering
expecting: D2/D3 closed by census and stimulus fixes; D1 awaits a movement decision
next_action: orchestrator decides D1 option A (Build.Home walks never-worked Idle unassigned NPCs to the fire) or B (opening NPCs start at the fire)

reasoning_checkpoint:
  hypothesis: "D2: the hauling census reported the boots missing because stash containers on page 2 were never opened; D3: two far 22-point hits leave a safely resting gatherer above 60 % at its next decision because regeneration continues"
  confirming_evidence:
    - "Tier-1 probe: boots 3 path 3<1<stash page 1 after hauling, NextItemId unchanged"
    - "run 17d1d37f views: stash PageCount 2, shirt 1 on page 2, only containers 45/46/49/50 opened"
    - "Tier-1 probe: health 61.54 at the step after the second hit, RestStartedAt unchanged, activity Gathering; third hit -> Eating"
  falsification_test: "census over every page still lacks Id 3 (D2); a gatherer at <= 60 % at a decision point keeps gathering (D3)"
  fix_rationale: "no product code is wrong for D2/D3; the scenario census and stimulus are fixed, Tier-1 tests pin the conservation and the meal"
  blind_spots: "hauled cargo can nest inside other hauled containers, and FreeCarriedCell may also place personal reserve top-ups inside a hauled container that is then deposited (not verified)"
  candidate_causes:
    - "code: haul deposit drops nested items (eliminated)"
    - "data/test: census pages (confirmed)"
    - "environment: step-size-dependent hunger sampling (explains D3 with regeneration)"
  and_gate: "D3 yes: far hits do not reset safe rest AND 1 s steps apply regeneration before the decision"

## Symptoms

expected: (1) role change accepted when player within 4 u of main building and target in its authored main-building/fireside return area; (2) all corpse items reach stash; (3) NPC below eating threshold eats carried or stash food
actual: (1) NotAtMainBuilding for opening survivors idling at -8 u; (2) boots Id 3 missing after hauling, census lists Ids 4-9 in stash and on haulers; (3) gatherer at 56 health keeps gathering, no Eating/RestockingFood
errors: NotAtMainBuilding (1); hauling row census failure (2); none (3)
reproduction: check.cjs --case phase07.headless.roles / hauling / gathering
started: delivered Phase 7 behaviour (found by 07-27)

## Eliminated

- hypothesis: D3 dispatcher order lets Gather preempt the necessary-food override
  evidence: RunCampPolicy.DecideOne runs OverridePriority (safety-escape, self-defense, necessary-food, essential-restocking) before Duties; Gather only runs when no override is Done
  timestamp: 2026-12-02
- hypothesis: D2 haul code loses or duplicates the boots
  evidence: Tier-1 probe of the scenario (camp fixture, owner killed at -27 u): boots 3 placed in hauled shirt 1's pocket, deposited with it; final path 3<1<stash page 1; NextItemId unchanged
  timestamp: 2026-12-02
- hypothesis: D1 target check uses a different area than the fireside return
  evidence: RoleRow and RoleTerms share TargetStatus -> AtMainBuilding = Reachable(Stash, 4 u); Build.Home (07-22 fireside-idle) goes Idle at Roles.AtStash, the same Reachable(Stash) test; DT-10 workAnchor "main-at-world-origin-shared-fire-interaction-radius-4u"; recruits spawn on the stash anchor (main-building-fire)
  timestamp: 2026-12-02

## Evidence

- timestamp: 2026-12-02
  checked: RunPopulation.StartingPosition, Build.Home, 07-22-PLAN decision 3, 07-RESEARCH A6, game spec lines 441 and 465
  found: opening survivors start at -8000 (8 u from the fire, outside 4 u); Home leaves Idle records alone ("an Idle NPC that never worked is not moved"); spec ranks fireside idle last and requires return to the main-building/fireside area
  implication: D1 is a movement/start-position gap, not a check defect; per instruction report before changing movement
- timestamp: 2026-12-02
  checked: run 17d1d37f frames (views) during the hauling census
  found: stash PageCount 2; shirt 1 and trousers 2 are on page 2; inventoryIds(stash) opened only page-1 containers 45, 46, 49, 50; a stash selection covers one page and its descendants (RunExternalAccess.Contains)
  implication: census never opened shirt 1, where the boots were nested; Ids 4-9 are not in this run's stash list (earlier observation not reproduced)
- timestamp: 2026-12-02
  checked: Tier-1 probe of the gathering stimulus (camp fixture, survivor-03 gatherer at left.berry.1, two ranged hits 2 s apart, 1 s steps)
  found: RestStartedAt stays 0 (hits from beyond 12 u do not end safe rest), regen 2 HP/s; health 79.54 after hit 1, 61.54 at the step after hit 2 (60.0 only at the hit instant); a third hit gives 43.5 -> Eating, berry eaten, FoodAvailableAt Now + 6000
  implication: the gatherer was never at or below 60 % at a decision point; "56 health" was 100 - 2 x 22 without regeneration
- timestamp: 2026-12-02
  checked: mutation (necessary-food skipped while Gathering)
  found: only the new Upkeep_ArrowHurtGatherer_EatsOnlyBelowThreshold fails (17/18 otherwise)
  implication: the new test adds the missing Gathering-NPC hunger coverage
- timestamp: 2026-12-02
  checked: gates at dd661ad (clean)
  found: --pr 8ff4eceb exit 0 (4/4, basic.pure 763/763); --group phase06.headless d59b206b 6/6; rows roles, gathering, hauling 8c1d02ab 3/3
  implication: D2/D3 closed in the scenarios

## Resolution

root_cause: "D1: no check defect; opening survivors start at RunPopulation.StartingPosition (-8 u) outside the 4 u fire area and 07-22's Build.Home leaves never-worked Idle NPCs in place; D2: census opened only stash page-1 containers while the boots rode in the hauled shirt on page 2; D3: safe-rest regeneration (2 HP/s, not reset by hits from beyond 12 u) lifts the gatherer above 60 % before each decision after two hits"
fix: "D2: phase07-headless.cjs stashIds browses every stash page before opening its containers; row asserts every corpse item in the stash. D3: row fires a third shot 3 s later and asserts the meal. D1: pending decision (no change)"
verification: "Tier-1 HaulCorpse_EquippedBoots_EveryItemReachesTheStash, Upkeep_ArrowHurtGatherer_EatsOnlyBelowThreshold; --pr 8ff4eceb; phase06.headless d59b206b; rows 8c1d02ab"
oracle_type: specified
guardrail_verdict: "accepted for D2/D3 (scenario fixes, no product change); D1 open"
files_changed: [src/godot-game/tests/scenarios/phase07-headless.cjs, src/godot-game/tests/verification/Phase07HaulTests.cs, src/godot-game/tests/verification/Phase07ReservesTests.cs]
