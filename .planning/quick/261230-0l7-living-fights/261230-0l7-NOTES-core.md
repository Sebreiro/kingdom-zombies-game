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

## Step 2: wind-up of zombie blows

- **State:** `RunSurvivor.LandsAt`, in memory only: when the blow in the air lands, or null. `StruckId` names its target
  and `StrikeAt` is its beginning. After the landing or a cancel `LandsAt` is null and `StruckId` stays (contact place).
- **Functions:** `core/combat/RunWindUp.cs`: `Begin` (gate, pay, turn, name the target) and `Land` (hit or miss). They
  replace `RunCombat.StrikeAt`. `ZombieStrikes.Act` first lands every due blow in ordinal ID order (`LandAll`), then
  grants contacts and begins new blows. `ActorProfile.WindUpOf` gives the time, `MeleeTargets.Reaches` is the check of
  side, reach and terrain. `Strike` is now a class of its own, and `PayStrikes`, `HandStrikes`, `Hit` and `WearHand` of
  `RunCombat` are open to the core, so the heavy blow and the shove can use them.
- **Landing time for a client:** `StrikeAt` + `windUpSeconds` of the kind, but only while the blow is not cancelled,
  and only for a melee blow (`StrikeAim` is null). The blow lands in the first step at or after that time. A cancel is
  only known from `LandsAt`, so step "public state" should publish `LandsAt` itself (or a bit) and not only the sum.
- **Cancel:** `RunImpact` clears `LandsAt` at a stagger and a fall, `RunDamage.Apply` at death. `Land` also asks
  `RunImpact.Refusal`.
- **Waiting:** `RunHands.Cooling` for the whole body is true while `LandsAt` is set, so contacts, shots, spits and weapon
  changes wait, also when the interval is shorter than the wind-up. `ZombieMovement.Control` stands still meanwhile.

Decisions of the step:

- A blow hits only the target that it named, never somebody else who stands in the way.
- The hands count as they are at the landing. A blow whose zombie has no hand left to strike with misses.
- Blows that land in the same step follow each other: a brute can push a person out of reach of the next blow.
- A zombie at its portal lands its blow before it leaves. It leaves in the step of the landing, also when a short
  interval already began the next blow.
- The archers of a tower or the main building remember the attacker from the landing on, not from the beginning.
- The target of a zombie's record may change during the wind-up; the zombie follows it after the landing.
- `AttackUncontrolled` stays instant. It is a command of tests and debug fixtures; no zombie of a run strikes with it.
- A person who walks or flees is often missed now. That is the rule of the design; watch it in the balance.

Tests:

- New: `FightWindUpTests`, and `ZombieRetreatTests` Exit_WithABlowInTheAir and Exit_BlowAfterBlow. `FightDriver` has
  `WindUp` and `Strike` (begin and land without a step), and its `Throw`, `Stagger` and `Calm` end a blow in the air.
- `CampOrderTests.Seed` and `RoundTrip` load the run, so they take a blow out of the air. Use `FightDriver.Change` to
  move a body during a wind-up.
- Wait for the landing: `ZombieTargetTests` (Strike_Tracer, Strike_Weapon, Strike_EmptyBow, Strike_MainBuilding, E023,
  E024, E028, Slot_OfADeadStriker, Slot_OfAZombieThatTurnsAway, Slot_AfterTheStruckTargetIsGone, Slot_FullTarget,
  Strike_WithoutStamina, Tower_StruckByAZombie, Memory_MainBuildingAndWall), `ZombieRetreatTests` Retreat_RangedZombie,
  `ZombieAmmunitionTests` Contact_BrokenWeapon, `SpitAndAcidTests` Spitter_TargetInContact, `FightDownTests`
  Zombie_HeldByAState_DoesNotStrike and Spitter_HeldByAState (name of the function), `FightImpactTests`
  ZombieFists, `CampDefeatTests` E117 and E118.
- Other results of the new rule: `ZombieTargetTests` E029 (the second zombie paid and misses), Strike_SplitTime (load
  when no blow is in the air, the last blow does not land any more) and Slot_PersonWhoWalks (a blow in the air holds its
  place); `ZombieRetreatTests` Retreat_SurvivorInContact (the zombie stops to strike); `CampaignCoherenceTests` E152,
  three rows "stage change".
- A fleeing victim lies on the ground first: `ZombieRetreatTests` FallenRow_CorpseGone, `SavedCounterTests`.
- Short states end before a run is compared with its loaded copy: `PortalDefenseTests` tracer,
  `CampaignTableExtremesTests`.

**Open for the sound step:** `CampaignSoundTests.Blow_OfARealZombie_IsHeardOnTheWall` (three cases) fails. The game's
sound rule looks for the lost health of a wall right after `StrikeAt`, and it now comes at the landing. The test is right
and was not changed; the sound has to follow the landing.
