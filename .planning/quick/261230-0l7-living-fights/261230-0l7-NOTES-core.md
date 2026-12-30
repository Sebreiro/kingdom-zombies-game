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

## Step 3a: heavy blow and shove

**Requests** (`RunActionDispatch`; both go through `SessionCommands.Lead` and share the sequences of attacks):

- `attack {AimX, AimY, Hand, Heavy}`: `Heavy` is optional and false at first. `Heavy` without `Hand` is `InvalidAction`.
  In code: `session.Attack(..., hand, heavy: true)`, `RunCombat.Prepare(..., heavy: true)`.
- `shove {AimX, AimY}`: both numbers are required and nothing else is allowed. In code: `session.Shove`,
  `RunShove.Prepare`. The dispatch of the core knows it; `ProtocolFrame.KnownAction` does not know it yet.

**Answers** (names of `CombatStatus`):

| Status | Heavy blow | Shove |
| --- | --- | --- |
| `Accepted` | paid, lands later, no hits in the outcome | also when it hits nobody |
| `Cooldown` | the hand waits, another heavy blow is in the air, or the survivor staggers | its wait runs, or the survivor staggers |
| `InsufficientStamina` | less than the price of the heavy blow | less than its price |
| `HandsBusy`, `BrokenWeapon`, `EmptyAmmo`, `IncompatibleHands` | as for a normal press of the hand | never |
| `Rejected` | down, inside, no player, no named hand | down, inside, no player |
| `InvalidAim`, `StaleRequest`, `AccessLost` | as for an attack | as for an attack |

`FoundationHudState.BlockedNotice` has words for the kind `attack` only. The kind `shove` needs its own rows for
`Cooldown` and `InsufficientStamina`. A refused heavy blow arrives as kind `attack`.

**State of `RunSurvivor`, in memory only:**

- `LandsAt`: when the heavy blow lands, the same field as for zombies. `HeavyHand`: the hand of the last heavy blow. It is
  in the air only while `LandsAt` is set, and `HeavyHand` stays after the landing or a cancel.
- `LeftStrike` / `RightStrike` (`HandStrike`) have `Heavy`. `At` is the beginning of the blow and `ReadyAt` the end of the
  wait of 1.5 intervals, so the HUD tile already gets the right wait. `Heavy` also stays after a cancel.
- `ShoveAt`: the last shove. `RunShove.ReadyAt(definitions, survivor)` is the end of its wait.
- `BodyHit.Heavy`: the hit was a heavy blow. A shove writes `BodyHit.By` = `RunImpact.Kick`, with effect `None` when the
  body is too heavy or lies, and never sets `FlinchAt`.

**To publish:**

- For everybody: `HeavyHand` with `LandsAt` while it is set, whether the shown strike is heavy (`Heavy` of the
  `HandStrike` of the shown hand), `ShoveAt`, and `BodyHit.Heavy` if a picture or a sound needs it.
- `StrikeAt`, `StrikeHand` and `StrikeUntil` show the last strike that began. When the other hand strikes during a
  wind-up they name that hand, so the rig must take the heavy arm from `HeavyHand`, not from `StrikeHand`. The
  beginning of the heavy blow is `At` of that hand.
- Today the public state shows a heavy blow as a normal strike at its beginning. That is so until the rig and the sound
  step follow the landing. A cancel is only known from `LandsAt` that is gone before its time.
- For the player: `ReadyAt` of the shove, `LandsAt` and `HeavyHand`.

**What the input step has to respect:**

- The core answers each request and never repeats one. `FoundationHandInput.Swing` repeats a held button: after a heavy
  blow it sees a new strike of its hand and asks again at `ReadyAt`. A press that began as a heavy blow must end this
  repeating (`_swinging`), otherwise a held button makes a strike after each heavy blow, or a heavy one each time.
- A press that is refused with `Cooldown` is asked again by the same code when the hand is ready. For a heavy press it
  should not be.
- Send `Heavy` only for `HandUse.Strike`. A bow hand that is asked for a heavy blow shoots a normal arrow at once.
- An accepted shove lets the string down. A bow button that is still held must not draw again without a new press, as
  after "Cancel shot". A draw request with an older sequence than the shove is stale.

**Order in a step:** `RunHeavyBlow.LandAll` runs in `SessionRevisions.ActCamp` after the movement and before the people
and the zombies. So a heavy blow that lands in the same step as the blow of a zombie comes first and can cancel it.

**Decisions of the step:**

- During the wind-up the survivor walks, turns, jumps and shoves freely. The side at the landing counts, not the side of
  the aim. A shove does not cancel the own heavy blow.
- A lost connection cancels the blow too (`RunPosture.Rest`), not only a handover.
- A heavy blow and a strike of the other hand within 50 ms never join to one blow of both hands.
- The hand of a blow in the air waits until the landing also when its interval would be shorter.
- An attack of the whole body answers `Cooldown` while a heavy blow is in the air.
- A refused shove changes nothing, so a drawn bow stays drawn. A refused attack still lets the string down, as before.
- A shove also reaches a body that lies; it only gets the record.
- A shove hits no portal.

**Tests:** new `FightHeavyBlowTests` and `FightShoveTests`. No existing test was changed.
