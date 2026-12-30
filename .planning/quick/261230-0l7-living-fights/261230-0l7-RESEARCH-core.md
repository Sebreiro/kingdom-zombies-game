# Quick task 261230-0l7: research on the core fight rules

All from reading code; nothing was built or run. Paths are relative to `D:/GitWorktrees/KingdomZombies/kz-261230-0l7-living-fights/src/godot-game/`.

## 1. Order of one host tick
`game/foundation/FoundationRoot.cs:120 _Process` → `session/FoundationCoordinator.cs:115 Update` → `core/session/SessionRevisions.cs:30 Step`. The step is variable: frame time in whole ms.

1. `core/combat/RunProjectiles.cs` Advance (from ~:118). It finds arrow/spit contacts by time. Movement runs in slices between contacts (`SessionRevisions.cs:285 AdvancePopulation` → `RunLocomotion.Advance`). Shield stop :147, hit :155, projectile deaths :164.
2. `FinishStep` :170 → `AdvanceCamp` :221: `HostileContacts.Follow`, then `RunCamp.Advance` (`core/camp/RunCamp.cs:56`: tower archers :72, people's decisions :73).
3. `ActCamp` :251: `CampActionPhase.Act` (people strike), then `ZombieStrikes.Act`, then `ApplyDeaths` :266.
4. `RunCampaign.Settle` (`core/campaign/RunCampaign.cs:89`). `ZombieTargets.Choose` runs last (:110) and sets target, direction and stop for the NEXT step.
5. Loot reconcile :195, succession, `RunPosture.Settle` :210, `CampShelter`/`RunShields.Settle` :213.

Player attacks are not in the tick. They publish at once, through `TryPublish` :79.

## 2. Player strike
- `game/foundation/world/FoundationWorldInput.cs:294 Send` → `FoundationHandInput.Press` :69 / `Hold` :94 → request `attack {AimX, AimY, Hand}`.
- `core/projections/RunActionDispatch.cs:94` (DTO :311) → `SessionCommands.cs:31 Attack` → `AcceptAttack` :260 (sequence replay) → `RunCombat.Prepare` (`core/combat/RunCombat.cs:27`) → `PublishAttack` :296.
- **Repeat is on the client**: `FoundationHandInput.Swing` :224 waits for the HUD's `LeftAt/LeftReady` or `RightAt/RightReady`.
- Cooldown: `LeftStrike`/`RightStrike` are `HandStrike(At, ReadyAt, Turn, Item)`. Checked in `RunHands.Cooling` :85, written in `RunHands.Struck` :123.
- Guard: `SessionPostures.cs:68` → `RunShields.Hold` :31.
- A new kind (shove) also needs `network/ProtocolFrame.cs:104`, `session/FoundationRunRequests.cs:116,315,324`, `FoundationRunRouter.cs:295`, and `hud/FoundationHudState.cs:252,266` for notices.

## 3. NPC and zombie strikes
| Who | Decides | Executes |
|---|---|---|
| Zombie melee | `ContactSlots.Grant` :28 (reach, cooldown, stamina, 6/3 limits) | `ZombieStrikes.Act` :24 → `Strike` :77 → `RunCombat.StrikeAt` :99 |
| Zombie ranged | `ZombieShots.Act` :37 | `Prepare` (bow) or `PrepareSpit` :61 |
| Defenders, warriors | `CampActionPhase.Strike` :61, `Reaches` :105 | `Prepare` |
| Assault on portal | `campaign/army/AssaultDuty.cs:80` | `Prepare` |
| Hunters | `camp/duty/HuntDuty.cs:119` | `Prepare` |
| Tower archers | `camp/guards/RunCampGuards.cs:350` | `LaunchFrom` (no survivor body) |

Common points:
- Paying: `RunCombat.Pay` :303.
- Melee body hit: `RunCombat.Hit` :392. Projectile hit: `RunProjectiles.cs:393`. Both call `RunDamage.Apply` :15.
- Structure damage: `ZombieStrikes.Damaged` :99.

## 4. RunSurvivor timing fields (`core/population/RunSurvivor.cs`)
- `AttackAvailableAt` :33 body cooldown; `StrikeAt` :36 start of last attack; `Strikes` :39 melee counter
- `StrikeAim` :41; `StruckId` :44 named target, holds the contact slot; `FlinchAt` :46 last health loss
- `LastStaminaSpend` :27 regeneration delay; `RestStartedAt` :31; `FoodAvailableAt` :32; `JumpStartedAt` :28; `MovementAt` :35
- Not saved: `Draw` :49, `StrikeHand` :54, `LeftStrike`/`RightStrike` :59/:64, `LeftShield`/`RightShield` :72/:78, `BagAt` :90
- Gestures: `EatAt` :95, `ReachAt` :98

**Checklist for a new field X**
1. `RunSurvivor.cs`, plus its writer.
2. If saved: `SnapshotSurvivorData.cs`; `SnapshotPopulationRecords.cs` Capture :101 and Restore :134; `SnapshotPopulationValidation.cs:146-184` (past times `ValidPast`, future times `ValidReady`). An optional member, as FlinchAt is, loads old version-2 saves. Unknown members are refused, so an older build cannot read the new save.
3. If not saved: clear it in `RunPosture.Rest` :40 / `Settle` :72 and `RunPopulation.Release` :121.
4. People's public row: `ViewProjections.Actor` :119; field list `FoundationProtocol.cs:212`.
5. Zombies: `HostileProjections.cs` Hostiles :142 (sparse column like `Flinches`, or a bit in `Bits` :240); `HostileRows.cs` (`_living` :147, bit maximum 511 at :60, Read :71); `HostileEntry.cs`.
6. Own HUD, if needed: `HudProjections.LivingHud`; `ProtocolHud.cs:18,61`; `FoundationHudState.cs:133`.
7. Client: `EquipmentProjectionSubject.cs` (property and copy :113-127), `EquipmentProjectionZombies.cs:26`, `FoundationEquipmentProjection.cs:152`, `campaign/CrowdBudget.cs:101`, then rig and sound.
8. Protocol: `FoundationProtocol.Version` = 10 (:22) and `KZ10?` (`LanDiscoveryService.cs:56,189`).
9. Samples and pins: `game/inspection/camp/CampJobWire.cs:415`, `HostileRowsTests.cs:127`, `ShieldViewTests`, `SurvivorsSnapshotTests.cs:220`, `RigSamples.cs`.

## 5. Movement (`core/world/RunLocomotion.cs`)
- Position is decimal subunits; **1 u = 1000** (`RunWorld.cs:16`); limit ±320,000 (:21). u/s equals subunits/ms.
- `Advance` :52 → `Bound` :191 → `Move` :344. Speed = profile walk/sprint/backward × load.
- `Bound` clamps to the travel limit, `stopX`, survivor barriers (active portals, survivors only) and completed walls (hostiles only, `ZombieMovement.WallFace` :55). **`World.Blockers` do not limit walking**; they only stop strikes (`RunCombat.Obstructed` :200).
- Knockback: add a helper beside `Bound` that clamps with it (plus Blockers if wanted). Apply it at the hit as one instant displacement.
- Knockdown movement: return a null intent in `SessionRevisions.MovementControl` :316. It feeds both `Advance` and the arrow `Trace`, and covers players, camp people and zombies.
- Knockdown actions: gate `Prepare`, `PrepareSpit`, `StrikeAt`, `ContactSlots`, `ZombieShots.Act`/`Switch`, `RunBowDraw.Pull`, `RunShields.Hold`/`Raised`, jump in `TryAcceptMotion` (`SessionCommands.cs:84`), and food :122. Camp duties (haul, build, gather) act separately and need a decision.

## 6. Numbers
- `game/content/config/combat.json`: `attacks[]` (damage, intervalSeconds, reachUnits, staminaCost), `bowDraw`, `projectiles`, `armor`, `shields`, `contactLimits`.
- Read by `core/content/CombatDefinitionsReader.cs:18`; attack :106 → `AttackDefinition`; container `RunCombatDefinitions.cs`. `Number(min, max)` throws when out of range.
- Zombies: `zombies.json` `archetypes[]` → `ZombieReader.ReadArchetype` :96 → `ArchetypeSettings` → `ActorProfile.Of` :47. Fists come from `zombies.Fists`.
- For a new combat.json number, change: the reader and definition, `content/schema/fields-items-combat.json`, `docs/content/fields.md`, `tools/asset-pipeline/cases/data-foundation.cjs` (compares with the spec 4.3 table, :269-279), a definition test like `ShieldDefinitionTests`, and the spec.
- For a zombie number, change: `campaign-limits.json`, `fields-zombies.json`, `fields.md`, `cases/data-campaign.cjs`, `CampaignTableLimitsTests`, and the spec.
- Checksums in `content/pack-index.json` and `packs/text-data.json`: rebind with `tools/verification/asset-bindings.cjs`.

## 7. Stamina
- `RunVitals.Spend` :12 returns null if stamina < amount, else subtracts, ends rest and sets `LastStaminaSpend`. `RegenerateStamina` :21 starts after `StaminaDelay`.
- A strike that cannot be paid is refused, so attacks rarely leave exactly 0; sprinting does (:329-340). `Stamina <= 0` would almost never fire. I suggest a configured threshold, read from `target.Stamina` in `RunCombat.Hit`.

## 8. Rules for core code
- Decimal math; time only from `ElapsedMilliseconds`/`interval.Now` (a projectile hit uses `contact.At`).
- No clocks, `Random.Shared`, `new Random()`, Console or blocking waits (`build/BannedSymbols.txt`); no Godot types (`.Pure.txt`).
- Random only through owned `IRandomInput`/`ReplayRandom` streams with a saved position. Avoid randomness here.
- Immutable records with `with`; ordinal ID order; return the same instance when nothing changes.

## 9. Tests (`tests/verification`)
- Player: `SurvivorsMeleeTests` (helpers `Start` :279, `Control`, `Enemy`, `Survivor`, `Equip` :301), reused by `SurvivorsHandTests` and `SurvivorsShieldTests`. Also `SurvivorsMovementTests`, `SurvivorsDrawTests`, `HandButtonsTests`.
- Zombies: `ZombieTargetTests` (strikes and slots :504-1228), `ZombieArchetypeTests` (`Zombie` :375; brute :31), `SpitAndAcidTests`, `PortalBarrierTests`.
- `core/combat/RunCombatFixture.cs:44` is the DEBUG in-game fixture; unit tests mostly use the helpers above.
- Cost: `CampaignCostTests`.

## Open questions / traps
- **Instant strikes are assumed**: `StrikeAt` pays and damages together. Least invasive: call `Pay` and set `StruckId` at wind-up, plus a saved "lands at" time. A cooling zombie then keeps its slot (`ContactSlots.cs:75`). Landing must run before the cooling check. Decide the behaviour when wind-up ≥ interval, when the attacker dies or is staggered, and for damage and wear on a miss.
- **Many zombie tests expect immediate damage** (`ZombieTargetTests`, `ZombieArchetypeTests`). `AttackUncontrolled` goes through `Prepare`, not `StrikeAt`, so decide whether it winds up.
- **Animation and sound** expect contact about 50 ms after `StrikeAt` (`RigStrike.cs:25`, `RunHands.cs:19`) and match it with `FlinchAt` (`SoundStrikes.cs:79`).
- **Stagger by raising `AttackAvailableAt`** stretches the visible strike (`StrikeUntil`) and misses hand cooldowns, which use their own `ReadyAt`. A separate field is cleaner.
- **Flinch is not a hit signal**: `FlinchAt` is set only when health drops. A shove needs its own mark. `DamageHit` rows are kept only if lethal (`CombatState.WithHits`).
- **Knockback inside `ActCamp`** comes after `participants` were built (`SessionRevisions.cs:47`) and after `HostileContacts.Follow`. Player actor positions and `World.Hostiles` lag one step unless refreshed.
- **Projectile contacts are computed before the slices move**, so a knockback from an arrow would make later contacts of that step wrong. A knockdown that ends mid-step has the same problem; end it on a step boundary.
- **Performance**: `CampaignCostTests` allows 160 ms processor time per step with 300 zombies (`Cheap`, ~:833). `RunPopulation.Replace` per change and `RunLocomotion.Load` per check are the likely costs; batch expiries, as `AdvancePopulation` does.
