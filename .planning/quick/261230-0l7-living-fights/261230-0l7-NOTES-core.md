# Quick task 261230-0l7: notes of the core steps for the steps after them

## Step 1: force and weight (commits `f9372b61`, `a1547a0d`)

- Numbers: `ImpactReader`, `ImpactDefinition`, `HeavyBlowDefinition`, `ShoveDefinition` in `core`; a zombie archetype
  has `Weight`, `WindUp` (milliseconds) and `UnarmedForce`.
- State of `RunSurvivor`, in memory only: `LastHit` (a `BodyHit`), `StaggerUntil`, `DownAt`, `ActsAt`, and
  `IsDown(now)`.
- The rule: `core/combat/RunImpact.cs` (`Act`, `Noted`), `RunLocomotion.Push`, `ActorProfile.WeightOf`. A caller must
  use `CombatCandidate.World`, because a push changes the world.
- **The gate for every new action:** `RunImpact.Refusal(survivor, now)`: null means free, `Cooldown` means
  staggered, `Rejected` means down.
- New tests: `ImpactDefinitionTests`, `FightImpactTests`, `FightDownTests`, helper `FightDriver`. Direct runs of
  unit tests need `KZ_PROOF_ROOT` set to the worktree.
- Decisions of the step: a lethal blow only writes the record; a blow without damage writes nothing; both hands
  hit before the pushes apply and the record merges them; at the same place the push follows the attacker's look;
  a jump while down answers `Airborne`, other actions `Rejected`; a staggered person may draw a bow or hold a
  shield; moving items in the inventory stays allowed while down; a worker that is down earns no work; a zombie
  that is down does not leave by its portal.
- Existing tests changed for the pushes and states: `SurvivorsMeleeTests` E095, `PortalBarrierTests`
  (Melee_BodyInReach, E012), `CampRolesTests.Approach`, `ExplorationTests` Spectator, `CampaignCoherenceTests` E152
  and E155. The wind-up will probably change E152 again.

## Open after step 1

- **Two unit test cases fail until step 9** adds the rows `weight`, `windUpSeconds` and `unarmedForce` to
  `game/content/schema/fields-zombies.json`: `CampaignTableLimitsTests.DocumentedLimit_IsTheLimitOfTheLoader`
  (zombies.json) and `CampaignTableExtremesTests.LowestAndHighestValue_PlayAndLoad` (zombies.json, archetypes).
- The shove needs its own path: `RunImpact.Act` expects a loss of health and has no way to leave the knockdown out.
- Zombie contacts are granted at the start of a step, so a zombie that acts later in the step can still hit someone
  who was pushed away in that step. The landing check of step 2 must ask for the reach at the moment of landing.
