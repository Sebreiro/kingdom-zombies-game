# Phase 8 research appendix: authoritative core simulation

The open questions in section 13 are answered in [08-DECISIONS.md](08-DECISIONS.md). [08-RESEARCH.md](08-RESEARCH.md) is the summary, and its plan list replaces section 12.

Read on 2026-12-22, branch `feature/08-zombie-campaign-and-outcomes` at `d48b9028`. No tracked file was changed.

How to read these notes:

- Paths are relative to `src/godot-game/`. A reference such as `core/x.cs:10-20` is current code.
- `[ASSUMED]` marks what I inferred and did not check. **Proposal** marks design advice, not existing behaviour. Everything else was read or measured.
- Line numbers are those of `d48b9028`. Pull request #36 will move many of them (1.14).
- 1 u = 1000 subunits. Time is in whole milliseconds. A speed in u/s is the same number in subunits per ms.
- Area B is the client and LAN protocol ([08-RESEARCH-CLIENT.md](08-RESEARCH-CLIENT.md)). Area C is content data, tests and tools ([08-RESEARCH-TESTS.md](08-RESEARCH-TESTS.md)). Seams to them are named, not solved.
- Cost numbers come from a scratch benchmark that is not in the repository. Section 8.6 says how to rerun it.

## 0. The short version

1. **The step is far too slow for this phase and must be fixed first.** One 16 ms step with 100 survivors and 300 walking zombies takes 84 ms. A morning with 100 corpses takes 2,100 ms per step. Most of it is repeated scanning of the item list. A scratch prototype (one lookup index, two small fixes) brought the same cases to 9.5 ms and 6 ms, with byte-identical snapshots in four compared runs. See section 8.
2. **Use a separate campaign aggregate** (`core/campaign/`), a new member of `RunPublication`. `RunCamp` is at the 20-method limit, and camp people rows reject hostile survivors.
3. **One resolved gameplay moment = one committed publication.** That is one `Step`, or one accepted command between steps. Player melee is a command, so the campaign must settle in both paths (`SessionRevisions.FinishStep` and `TryPublish`).
4. **A new shared `Settle` gives all precedence rules one place:** destruction, then exits, then clock boundaries, then new provocations, then releases, then the outcome (defeat before victory), then the next intents.
5. **Zombies stay `RunPopulation` rows.** Combat, items, corpses and loot then work unchanged. The campaign adds one record per zombie. Rows without a record (test stand-ins) stay passive.
6. **Global survivor limits block the roster.** Maximum health 100, one speed, one stamina rate and one fists rule are used for everyone, also in snapshot checks. Brute (240), bloater (180) and armored (120) are rejected today.
7. **Portals have no health and cannot be hit.** Arrows and melee know no portal target. Wildlife hits are the exact pattern to copy.
8. **Walls block nobody.** `BlocksZombies` is read from the data and never used. Wall blocking, structure melee, contact limits and spit are all new.
9. **Four campaign tables are not loaded.** DT-15 is 99,384 bytes and the limit is 65,536. The waves, stage and grace fields of DT-02 are not read either.
10. **A squad needs eight warriors of its own side.** With an even split a camp needs about 15 available warriors before the first rally works. The authored samples show it that way (12 stationed, 8 ready). Record it as a known pacing effect.
11. **Pull request #36 changes the same core files while this phase runs.** It makes every arrow fall, adds ground contact for all projectiles and a short list of impacts for the client. Do not build those again. Eight of the plans in section 12 touch files that it changes (1.14, 12.2).

## 1. Architecture map

### 1.1 One writer, one immutable root

- `core/session/FoundationSession.cs:18` is the public facade. One lock (`_gate` 227) and one volatile root (`_publication` 237).
- `core/session/RunPublication.cs:12-40` is the root: Snapshot (roster and revision), World, ElapsedMilliseconds, Definitions, Population, Inventory, Combat, Loot, Succession, Camp.
- The root constructor derives the portal barriers every time: `World = RunCampTerritory.WithBarriers(...)`. So flipping a portal's `Active` opens the way with the next publication, with no second state to keep in step.
- Complete list of places that build a root: `core/camp/RunCampPolicy.cs:171`, `core/session/SessionOpening.cs:83`, `core/session/SessionRevisions.cs:97,153,193`, `core/snapshot/RunSnapshotCodec.cs:64`. No test builds one.
- Every step and every accepted command builds a complete new root and swaps it in one assignment. A throw before that assignment leaves the old root.

### 1.2 One step, in order (`core/session/SessionRevisions.cs`)

| # | Work | Lines |
| --- | --- | --- |
| 1 | `RequireActive` (throws on a closed session), reject negative time | 26-46 |
| 2 | `RunProjectiles.Advance`: moves the whole population in slices between arrow contacts, applies hits and lethal deaths at the contact time | 34-37, `core/combat/RunProjectiles.cs:71-123` |
| 3 | Participants follow their survivors, snapshot revision + 1 | 38-44 |
| 4 | `FinishStep`: check a changed inventory (throws `RUN_PROJECTILE_INVENTORY`), drop stale quick references | 123-138 |
| 5 | `AdvanceCamp`: `RunCamp.Advance`, then `ActCamp` (`CampActionPhase.Act`, then deaths of the new fatal hits); throws `RUN_CAMP_INVENTORY` | 158-187, 190-207 |
| 6 | `RunDeathAndLoot.Reconcile`: corpse and pile anchors, empty-loot timer | 141-142 |
| 7 | `RefreshRest` over all rows whenever the world instance changed | 143-144, 209-218 |
| 8 | `RunSuccession.Settle`: leases, respawns, successors | 145-146 |
| 9 | `RunCamp.Reconcile`: drop rows of dead, leased or missing people | 153-154 |
| 10 | New `RunPublication` | 155-157 |

- Movement uses intents decided at the **end of the previous step**: `MovementControl` 241 reads a held player intent for a leased row, else `current.Camp.IntentFor` with no sprint. Zombies fit the same rule.
- A camp strike happens after movement, at `interval.Now`, at most once per attacker per step (`core/camp/CampActionPhase.cs:55-79`).

### 1.3 Commands between steps

- `TryPublish` (70-107) is the one commit path of all commands. It validates the world, reconciles loot, rest, succession and camp, then swaps the root. `InvalidDataException` and `OverflowException` give `false`.
- **Player melee is its own revision between steps**: `SessionCommands.PublishAttack` (`core/session/SessionCommands.cs:257-273`) applies hits and deaths and calls `TryPublish`. A fists or knife hit can therefore destroy a portal outside any step.
- Camp actions: `ApplyCampAction` 147, `CommitCamp` 297, `PublishCamp` 319. A living lease, a known kind (`RunCamp.ActionKinds`), a sequence above 0, replay and stale rules, at most once per sequence.
- Receipts live beside the root and are part of the snapshot: `Intents` 197, `FoodRequests` 202, `AttackRequests` keyed by (id, generation) 207, `CampRequests` 212, `RespawnReceipts` 217 (all in `FoundationSession.cs`).
- NPC attacks do not use `AttackRequests`. They call `RunCombat.Prepare` directly.

Not allowed inside a step: reading any clock, unseeded randomness, publishing a part of the change, depending on the order of a hash set or an `ImmutableDictionary`, and changing anything on a zero-length step.

### 1.4 Camp aggregate and its tick order

- `core/camp/RunCamp.cs` (243 lines, **exactly 20 methods, the limit of SCR0013**).
- `Advance` 52-69: prune events → clock → territory → site orders → resources → guards → people (policy). `Reconcile` 71, `Capture` 88, `Restore` 107, `Validate` 119.
- Events are kept 10 s, at most 256 (`EventRetentionMilliseconds`, `MaximumEvents`).
- Candidates: `CampBundle` (Camp, Population, Inventory, World, Combat; no Loot) and `CampCandidate` (Camp and optional parts). `new CampBundle(` appears at about 20 core sites and 7 test sites. Do not add a required member. Pass the campaign beside the bundle, and give only `CampCandidate` an optional last parameter for rally orders.
- `CampActionPhase.Act` 24-49 does nothing for an unauthored territory. The campaign needs the same gate.

### 1.5 Clock and dawn

- `core/camp/clock/RunCampClock.cs`. State: Day, Night, PhaseStartedAt, PhaseEndsAt, Processed. Boundaries are exact instants, also when one step crosses several.
- `Segments` 81-111 splits (previous, now] at every boundary, in order, with day and phase. The campaign should use it and not compute boundaries again.
- `Dawn` 183-208 runs the authored events in order and records each as `dawn.{day}.{event}`. **Only `refill-plants` and `introduce-wildlife` act. `update-stage`, `retreat-eligible-zombies` and `autosave` are recorded, not performed** (201). These are the hooks left for this phase. The autosave trigger that Phase 9 needs therefore exists already.
- `Processed` is emptied at each dawn. The opening dawn of day 1 runs on the first step.
- `Skip` 257-277 jumps over whole cycles when one step crosses more than 128 of them.
- `core/camp/definitions/RunCampDefinitions.cs:54-69` does **not** read `openingWaveFreeDays`, `firstScheduledNight`, `escalationIntervalDays`, `stageOriginDay` and `regularWavesPerLivingPortalPerNight`.

### 1.6 Randomness and replay

- `core/ReplayRandom.cs`: contract `dotnet-10.0.15/next-int64-v1` (25), at most 1,000,000 draws (27). The constructor replays all earlier draws (30-51), so its cost grows with the stored position.
- A stream is a seed (FNV-1a of a name and the session key) plus a position. Models: `RunCampResources.Initial` 21-31 (`"camp.wildlife:" + sessionKey`) and `RunSuccession.Start`.
- **Proposal:** do not keep one long campaign stream. Derive one short stream per zombie from the campaign seed, the wave entry ID and the spawn index. Then no position is stored, no replay cost grows, and one zombie's rolls never depend on another's.

### 1.7 Identity

- `core/StableIdentity.cs`: 1 to 128 UTF-16 units, compared ordinally. Display names are never keys.
- Population rows are kept in ordinal ID order (`RunPopulation.Admit` 155-165). Survivors are `survivor-NN` (42-52).
- `RunWorld.Validate` (`core/world/RunWorld.cs:69-88`) needs one shared unique ID space for defenses, blockers, hostiles, anchors and barriers.
- Item IDs come from `NextItemId` and are never reused.

### 1.8 Configuration

- `core/content/RunDefinitions.cs`: 11 documents (58-62), 65,536 bytes each (23), `Load` 84-116, header and unique properties 146-172, errors `RUN_DEFINITION_INVALID path: field`.
- A new document also needs an `EmbeddedResource` line in `core/KingdomZombies.Core.csproj` and a longer list in `tests/verification/CampDefinitionsTests.cs:39-49` (it pins the exact 11 paths).
- `core/content/CombatDefinitionsReader.cs:17-37` skips `spitter.spit`, the `spit` projectile and `contactLimits` of DT-05.
- `core/content/JsonFields.cs:19` accepts at most 600 s for a time field. All campaign times fit.

### 1.9 Snapshots

- `core/snapshot/RunSnapshotDocument.cs:8-25`: version 1, every section `required`.
- `RunSnapshotCodec.cs`: Encode 27, Decode 32, Capture 74. `ValidateRun` 130-142 checks in this order: population → loot → combat → succession → `RunCamp.Validate` → receipts → quick references. Campaign validation belongs after the camp.
- Install is atomic: a rejected document changes nothing (`SessionPersistence.cs:39,132`).
- Bounds use ceilings that do not depend on the configuration, so a save stays valid after a price or limit change. Follow this for zombie health, wave counts and order sizes.
- A dead structure row is always legal (`core/camp/sites/CampSiteValidation.cs:77-90`). So a wall that a zombie breaks in the act phase can be published and captured before the next tick ends its order.

### 1.10 Projection and pump (seam to B)

- `core/projections/RunProjections.cs:39-94` publishes **all** living actors, hostile ones too, and all six portals (`CampProjections.cs:63-68`) without any exploration filter.
- `ViewProjections.cs:119-149` (Actor) and 151-169 (Corpse) carry **no role**. The client cannot draw an archetype today.
- `game/foundation/FoundationRoot.cs:129-142` turns frame time into whole ms with a carried remainder. `game/foundation/session/FoundationCoordinator.cs:137` calls `Step` once per rendered frame, unclamped, sometimes with 0 ms. A slow step therefore makes the next step longer.

### 1.11 Extension points for the campaign

| Need | Place |
| --- | --- |
| Root member | `RunPublication.cs:12-40` and the six construction places in 1.1 |
| First state | `SessionOpening.StartCamp` 88-113, only when `authoredCamp` |
| Settle in a step | `SessionRevisions.FinishStep` 123, right after `AdvanceCamp` and before loot reconcile |
| Settle for a command | `SessionRevisions.TryPublish` 70, same place in the order, empty interval |
| Zombie movement | `SessionRevisions.MovementControl` 241: a hostile row reads the campaign intent |
| Zombie strikes | `SessionRevisions.ActCamp` 190, after `CampActionPhase.Act`, before `ApplyDeaths` |
| Portal hits by arrows | `RunProjectiles` `CanApply` 153, `Trace` 211, `Apply` 270 (copy the wildlife branch) |
| Portal hits by melee | `RunCombat.StrikeTargets` 178, `PickTarget` 213 |
| Portal opens | `TerritoryPortal.Active` in `core/camp/territory/` (barrier and site gates follow by themselves) |
| Rally actions | three lists: `RunCamp.cs:25-29`, `RunCampActions.cs:54`, `core/projections/RunActionDispatch.cs:41-43`. Restored receipts check the first (`SnapshotHistoryValidation.cs:154-160`) |
| Payment | `core/camp/RunCampPayment.cs:54-78` `Charge` |
| Snapshot | `RunSnapshotDocument.cs:8-25`, `RunSnapshotCodec.cs:74` and 130-142 |
| Definitions | `RunDefinitions.cs:58-62,84-116`, the Core project file, `CampDefinitionsTests.cs:39-49` |
| Host-only Continue | a new method on `FoundationSession` (18 of 20 methods used) |

### 1.12 Separate aggregate or part of the camp

**Proposal: separate**, folder `core/campaign/`, namespace `KingdomZombies.Core.Campaign`, type `RunCampaign`.

- `RunCamp` cannot take another method (1.4).
- `CampPeopleValidation.cs:33-46` rejects a hostile survivor in people rows (`PEOPLE_HOSTILE`). Zombies need their own rows and intents.
- Waves, zombies, orders, exploration and outcomes must settle after deaths and structure damage of the act phase. The camp tick runs before them.
- A command must be able to settle the campaign without running the camp tick.
- Keep these in the camp: `TerritoryPortal.Active` (the only truth for barrier and site gates), the clock, structures, warriors' activities, payment.
- The campaign exists only when the territory is authored (`RunCampTerritory.Authored`). Plain test sessions keep their behaviour.

### 1.13 Limits that shape the files

File 500 lines, type 500 lines, 20 methods (constructors count), 15 fields, complexity 25. One type per file, private nested types only. `RunCamp` and `FoundationSession` were counted by hand. The others were counted with a script and can be off by one:

- 20 methods: `RunCamp`, `RunCampSupplies`, `CampEconomyActions`. 19: `RunCampPolicy`, `UpkeepDuty`, `SessionCommands`, `SessionCalls`, `JsonFields`, `RunItemActions`, `CampWorldReader`, `CampStructuresReader`. 18: `RunCampClock`, `RunCampSites`, `RunCombatRefill`, `RunStash`, `SessionAuthority`, `FoundationSession`.
- Long files: `HuntDuty` 456, `UpkeepDuty` 451, `CampBuildActions` 445, `RunCampPolicy` 442.
- New rules for these areas need new classes, not new methods.

### 1.14 Parallel work: pull request #36

Quick task 261222-q4v, a creator request, still a draft. I read the branch `feature/261222-q4v-living-characters` at `affe4f4d` with `git diff` from this worktree. Its second branch (`feature/261222-q4v-menu`, `b0947eb0`) changes no core file. A third branch, `feature/261222-i0x-inventory-redesign`, has no commit yet. By its name it may touch `core/inventory/`, which K2, K5 and K10 need `[ASSUMED]`.

| Change on the branch | Meaning for this phase |
| --- | --- |
| Arrows fall at 11.2 u/s² and live 4 s. A new `Trajectory` type holds the flight | A projectile now has its own gravity. DT-05 gives spit gravity 0 there, so spit flies straight |
| `RunProjectiles.Trace` reads one list of boxes, and the open ground is a terrain box named `ground` | Spit gets its ground contact from there. A portal is one more row of that list |
| Everybody who is not a player shoots at full draw along the low arc through the aim point | Zombie archers and squad archers only pass an aim to `RunCombat.Prepare` |
| `Prepare` turns the attacker to the aim by itself | No separate turn before a shot |
| `CombatState.Marks`: the last 24 projectile ends with place, speed and time, kept 1 s (3 s in terrain), public as `Impacts`, not in snapshots | This is the impact list that the client needs for the splash. It lacks only the projectile type |
| `FinishStep` and `TryPublish` call `RunPosture.Settle` between succession and camp reconcile | The campaign settle goes into the same two methods |
| `RunLocomotion` splits facing from travel and takes its speed from `WalkingSpeed` | The place for the archetype's speed |
| New snapshot fields (gravity, look, eating, reaching), new actor fields, new requests `draw` and `bag` | Still no role in the public rows |

The box of a defense (±0.25 u × 2.5 u), the contact order and the rounding to 6 decimals stay as they are.

## 2. What exists per requirement (core half)

| R | Exists | Hook or stand-in | Missing |
| --- | --- | --- | --- |
| R01 world | Almost all: `SessionOpening.cs:55-113`, `CampWorldReader.cs`, authored sites, plants, wildlife, edges ±320 u | none needed | Rallies, reveal radius, spawn offset and projectile box are in DT-09 but the core does not read rallies |
| R02 passage | `RunLocomotion.Bound` 149-162 stops living survivors, passes hostile rows. `RunCampTerritory.Passable` 65, `Barriers` 96, `RunCampSites.Access` 204 | `destroyedPortals` seed at opening | Portal health, destruction during play |
| R03 clock | Day, night, exact boundaries, once-only dawn identities | Three recorded, unperformed dawn events | Stage, grace fields, nightfall action, retreat order |
| R04 roster | Shared melee, bows, armour, wear, weight for hostile rows | `TryAddHostile`, role `"hostile"` | Archetype stats, behaviour, targets, spit, limits, structure attacks, wall blocking |
| R05 belongings | Real items, nested storage, corpse transfer `RunInventory.MoveToCorpse` 73 | `RunCombatFixture.Equip` 129 | Loot tables, generator, batch creation with chosen count and condition |
| R06 ammo | `RunCombatRefill.cs` refill, fallback, stow, drop. It knows nothing about the camp, so zombies can use it | none | Zombie use. Assault members need a wider trigger (section 5) |
| R07 spit | First hit wins, stable ties, terrain boxes | none | Projectile type, spit rules, ground contact. Acid needs no core state |
| R08 progression | Loader pattern | none | Reader, stage, wave inputs |
| R09 regular | `CampEventKind.Nightfall`, `Segments` | none | Everything |
| R10 defenders | Wildlife hit pattern | none | Everything |
| R11 retaliation | none | none | Everything |
| R12 queue | No living limit is enforced anywhere in core today | none | Everything |
| R13 retreat | Hostile rows pass portals | `dawn.{day}.retreat-eligible-zombies` | Orders, exit, removal of a living row |
| R14 allocation | `RoleDuty.GuardPost` 80-98, `Guard` 224, `Engage` 249, `DefenseSlot` 332 | none | Sides, 20 s rebalance, 15 u and 16 u ranges |
| R15 rally | `Charge`, action dispatch, receipts, readiness `RoleEssentials.Missing` 56 | none | Order, selection, portal as a target, action kinds |
| R16 recall | none | none | Everything |
| R17 defeat | `RunSuccession.Defeated` 265-268 is only a view word. `CampSiteOrders.Destroy` 81 has no defeat effect | none | Outcome state, end of play |
| R18 victory | none | none | Everything |
| R19 precedence | Atomic publication | none | One settle point |
| R20 exploration | none in core | none | Everything |
| R21 presentation | Clock header (`RunCampClock.Header`) | none | Rows for B: stage, role, rally, outcome, known portals, spit |
| R22 snapshot | Codec, validators, coherence tests | none | Campaign section, row pruning rules |
| R23 proof | DEBUG fixtures `RunCombatFixture.cs`, `CampCombatFixture.cs` | same | Campaign fixtures, host-only audit |

## 3. Hostiles and shared combat

### 3.1 How a hostile works today

- A hostile is a `RunSurvivor` with `Hostile = true` (`core/population/RunSurvivor.cs`). `EligibleForControl` is `!Hostile && Health > 0`.
- The only way in is `SessionAuthority.TryAddHostile` (`core/session/SessionAuthority.cs:173-198`): role `"hostile"`, health up to the global 100 (180), stamina 100, plus a `WorldHostile` row with its contact (193).
- It never moves and never attacks by itself. Tests and fixtures use it as a passive target. **It must stay passive.**
- `WorldHostile.Contact` is written once. Nothing updates it when the actor moves. It is removed on death (`RunDeathAndLoot.cs:112`).
- Readers of `World.Hostiles`: `RunCampSafety.cs:61,174`, `RunVitals.cs:111`, `RunWorld.cs:79,93,107,181`, `WorldValidation.cs:31`, `SnapshotWorldRecords.cs:39,54`, copies in `SessionOpening.cs:42` and `CampCombatFixture.cs:70`. Towers read the population instead (`RunCampGuards.Target` 39-70).
- Some tests set `World.Hostiles` without a population row (`CampMovementTests`, `CampSafetyTests`).
- **Proposal:** once per step, after movement, rewrite the contacts of hostile rows that have a living population row. Leave other rows alone. Do it before `RunCamp.Advance`, so the camp sees true distances.

### 3.2 Death, corpse, loot

- `RunDeathAndLoot.ApplyDeath` 92-123: corpse `run.corpse.{n}`, all worn items move to it unchanged with their contents, a lease is released, the hostile world row goes.
- The dead population row, the `LootDeath` and the fatal hit **stay for the whole run**. `SnapshotHistoryValidation.cs:71-106` demands one death per fatal hit and equal counts.
- A corpse goes only when it is empty for the configured delay (`Reconcile` 30-68). A corpse with items never expires. So a run collects hundreds of corpses. Section 8 uses 500 for this reason.
- **Proposal:** when a zombie's corpse is gone, drop its population row, its death and its fatal hit together. Safe for respawn logic: `RunSuccession.LatestDeath` 258-263 reads only deaths with a lease. Arrows and impacts that name a dropped or departed zombie must stay valid: accept a source ID of the form `zombie-N` with N up to the issued counter.

### 3.3 Rules that are global today and must become per actor

**Proposal:** one small lookup `ActorProfile.Of(definitions, survivor)`. Ordinary people and unknown roles get today's values. An archetype role gets its DT-12 row.

| Rule | Today | Zombie needs |
| --- | --- | --- |
| Maximum health | `definitions.MaximumHealth` in `SessionAuthority.cs:180,216`, `SnapshotPopulationValidation.cs:122`, `SnapshotHistoryValidation.cs:270`, `RunVitals.cs` | 45 to 240. The two snapshot checks need a ceiling that does not depend on the configuration |
| Walk speed | `LocomotionSettings.WalkSpeed`, used in `RunLocomotion` `Trace` and `AdvanceGround` | 1.0 to 2.7 u/s, times the normal load factor |
| Stamina rate | `RunVitals.RegenerateStamina` 20-37 | 100 stamina, 12/s after 0.5 s |
| Fists | `RunCombat.Strikes` 157-176 uses `definitions.Fists` | own damage and interval, cost 3, reach 1.1 u |
| Weapon damage | `strike.Rule.Damage` 178-211, bow damage 81-135 | times the archetype multiplier, as an exact decimal |
| Healing | `RunVitals.RestFor` 140-158 already excludes hostile rows | none |

### 3.4 Portals and structures as targets

- **Arrows on portals.** Copy the wildlife branch in `RunProjectiles` (on #36 the box goes into its new list of boxes): a running health dictionary (86-88), `CanApply` 153, `Trace` 211, `Apply` 270 with an impact and no `DamageHit`. New `ProjectileKind.Portal`, last in the enum, because the enum order is the tie order (sort at 205-208).
- Only arrows with a survivor source may hit a portal. Tower arrows must pass (DT-11 says `portals: false`). `HitsWildlife` 129 has exactly this test.
- Portal box: DT-09 `projectileRect` [-1,-9,2,9] with y down. In world terms: x ±1 u, height 0 to 9 u.
- **Melee on portals.** `PickTarget` 213-232 knows only opposing survivors. Keep bodies first. Take a living portal only when no opposing body is in reach. Measure the reach to the face of the box: the barrier stops a survivor exactly 1 u from the centre, and fists reach 1 u.
- **Melee on walls, towers and the main building** does not exist. Hostile arrows already damage any living defense (`Trace` 232-243, `Apply` 286-299).
- **Proposal:** `CombatCandidate` gets a list of structure hits (target, kind, source, damage, time). Defense hits change `World.Defenses` at once. Portal hits go to the campaign settle. Weapon wear applies as for bodies.
- Tower guards prefer an attacker of their own structure on equal distance. `RunCampGuards.Remember` 238-270 learns only from hostile **arrow** impacts. Zombie melee must feed the same memory, or the DT-11 priority is wrong for melee zombies.
- The arrow box of a structure is ±0.25 u × 2.5 u. DT-09 gives walls ±2 u × 5 u and towers ±1 u × 6 u. **Proposal:** keep the arrow box (tests pin it). Use the DT-09 box for blocking and melee reach.

### 3.5 Spit

- DT-05: 12 damage, 3 s interval, 16 u, stamina 6, projectile 8 u/s, 3 s lifetime, stops at terrain and at the first eligible hit, passes allies.
- `ProjectileArrow` has no type and `Launch` 28-42 always uses the arrow definition. Add a projectile type to the arrow record, the snapshot record and `Launch`. Spit costs no item and no wear.
- Contact times are rounded to 6 decimals (`RunTrajectoryContact.cs`), order is time, arrow ID, kind, target ID. That already gives one hit per projectile and stable ties.
- **There is no ground contact on this branch.** Terrain means only `world.Blockers` (223-230) and the authored map has none. A missed shot flies on below the ground until it expires. Pull request #36 adds it for every projectile, as a terrain box named `ground`. Use that one. If spit is built before the merge, add the same box in the same place, for spit only, so that the merge keeps one version.

### 3.6 Behaviour of a zombie (proposal)

Decide once per step, at the end, for every living zombie record in ID order. Strike in the act phase of the next step with fresh positions.

1. **Nearby target:** living ordinary survivors within 12 u, and completed living towers within 12 u with no completed living wall in between. Nearest first. On a tie a body comes before a structure, then the lower ID.
2. **Defender while its portal is threatened:** attackers near that portal come first (open question 5).
3. **Blocked:** the first completed living wall between the zombie and its goal.
4. **Goal:** the main building, or the destination portal while retreating.
5. **Attack for the chosen target:** usable melee or unarmed in contact reach → bow with arrows → spit → walk closer.
6. **Retreating:** no search for targets. It strikes a survivor in contact reach or the wall in its way, then walks on.
7. **Limits** (initial spec line 233: "At most six melee zombies can strike one structure and three can strike one survivor"): derive them every step. Order the zombies whose melee reaches the target by distance, then ID. The first six or three may strike. The others wait or use another target in reach. Store nothing, so a restore needs nothing.

Read as few things as possible per zombie: sort living survivors by x once per step and search from the zombie's x. 300 zombies × 100 survivors is 30,000 distance checks, which is fine without LINQ.

### 3.7 Belongings (proposal for the generator)

- Pure function: (definitions, captured quality row, archetype, derived stream) → list of items with slot or cell, count and condition. Then one batch insert with one validation.
- **Today's helpers cannot be used per item.** `RunStash.EquipNew` 222, `PlaceNewCarried` 185 and `Mint` 279 validate the whole inventory after every item, always create quantity 1 and always full condition. At 4,155 items one validation costs 3.5 to 8.5 ms, so ten items would cost 35 to 85 ms per zombie.
- **Always draw every roll in one fixed order, also when its result cannot be used.** Then a later roll never depends on whether an earlier optional item fitted.
- Order: archetype → money count → trousers and money in their grid → archetype guarantee → weapon → arrows of a bow user → body armour and its type → helmet → shirt or coat → boots → cap, gloves, face → belt → backpack and its type → pouch → second melee → extra arrows → food → spare weapon → spare armour.
- Mandatory items are placed before the first optional one. A failed guarantee is a definition error at load, so check at load that each archetype's mandatory set fits an empty body. An optional item without a legal place is skipped.
- Archer: 24 to 48 arrows, at most 30 in the hand, the rest in the trousers. Other bow users: 15 to 30 in the hand. Armored: IT-19 or IT-20 by the plated share.
- Weighted draw: `NextInt64(0, 100)` over weights that sum to exactly 100. Condition: whole percent from the minimum to 100, times the maximum as an exact decimal.

### 3.8 Ammunition and fallback

- `RunCombatRefill` works on any survivor row and never looks at the stash, so zombies can use `Refill` 33, `Ready` 58 and `Fallback` 197 directly.
- Each successful call validates the whole inventory. Call them only when the hand is empty or the weapon is broken, not every step.
- `DropToPile` 163 creates a ground pile. A zombie that swaps a bow without room would leave its bow on the ground. That is legal (same rule as for people) and visible.
- Zombies must never reach `RunFood.Prepare` 17, `UpkeepDuty` or `RunCampSupplies`. They have no camp activity, so today's callers never pick them.

## 4. Movement, navigation and barriers

- One axis from -320 to 320 u (`RunWorld.TravelLimitSubunits`), plus jump height. No path search exists or is needed.
- Portal barriers: `RunWorld.SurvivorBarriers`, derived from active portals (`RunCampTerritory.Barriers` 96). `RunLocomotion.BarrierFace` 73-91 finds the first face in the direction of travel. A person on the face may only walk away.
- The check is on x only, so no jump height gets over it. The movement is clamped at the face, so a long step cannot tunnel.
- **`Bound` 149-162 is the one place for blocking.** Both real movement (`Advance` 45) and the arrow prediction (`Trace` 96) use it. A second check elsewhere would make arrows aim at places the target never reaches.
- Hostile rows skip the barriers (154), so zombies already walk through living portals.
- **Wall blocking for zombies (proposal):** in `Bound`, for hostile rows, the first completed living wall in the direction of travel, face at the contact ±2 u (DT-09 `collisionRect`). A zombie already inside the box may leave in either direction, as with portals. Frames do not block (DT-10: a new or rebuilt structure gives no border before it is complete).
- **Give the campaign intent a stop position.** A camp intent has only a direction (`CampIntent`), so a long step overshoots. With a stop x in `Bound`, a retreating zombie halts exactly on the portal and a fighter exactly in reach. Then `arrived` is an exact comparison, independent of the step length.
- Zombies never sprint and never jump.
- Borders: `RunWorld.Borders` 185-209 gives the outermost completed living wall per side, else ±12 u.
- People: `RunCampTerritory.Passable` 65 tests a route against active portals. A squad's route to the next living portal of its side is always free, because all nearer ones are destroyed.
- `RefreshRest` 209-218 runs over all rows whenever the world instance changes. With moving zombies that is every step. Skip hostile rows and people who are not resting: `RecheckRest` 44-50 returns the same instance for them anyway.
- `RunVitals.AddDangerStops` 106-130 computes a square root per hostile for every walker, hostile walkers included, although hostile rows never rest. Return early for hostile rows. The prototype did this with identical results.

## 5. Warriors, rally, squads

### 5.1 Today

- A warrior is a role whose work contains `defend` (`RunCampSafety.IsCivilian` 20). Roles: `melee-warrior`, `warrior-archer`.
- Post: `RoleDuty.GuardPost` 80-98 takes the living wall **nearest to the warrior**, 3 u inside it, else the main building at x = 0. No side, no balance.
- Fight: `RunCampPolicy.DefenseSlot` 332-348 switches to `Defending` when a hostile is within 12 u. `RoleDuty.Engage` 249-266 walks melee warriors to the nearest hostile. Archers stand and shoot. Comment and code agree: portals and structures are never targets.
- By day a warrior at its post also hauls loot (`HaulDuty.Decide` 27-42, pinned by `CampHaulTests.cs:124-129`). So counting warriors by position would flicker.
- Takeover and death: `RunCampPeople.Reconcile` 35-67 drops the intent and reservations of a leased row and all rows of a dead one, in the same publication.
- Role change needs the person at the main building (`CampEconomyActions.TargetStatus` 205-220), so a member on a mission cannot change role.

### 5.2 Allocation (proposal)

- State: one side per warrior, and the number of the last rebalance mark (`now / 20,000`). A mark runs once, also when one step crosses several.
- **Stationed = allocated to the side, not on an order.** Do not count by position.
- New warriors get a side at once: fewer stationed, then shorter walk to the post, then left before right.
- At a mark: while the sides differ by two or more, move the free warrior of the larger side with the shortest walk to the other post, ties by ID. Free means not controlled, not `Defending`, not on an order. An equal split moves nobody, so a repeated mark changes nothing.
- Post: the outermost completed living wall of that side, 3 u inside. Without a wall: ±9 u. That is the 12 u refuge border moved inward by the same 3 u. The authored sample has the same number for the rally (`game/content/world/map.json` `rallySamples`: refuge rallies at -9 and 9). No field in DT-09 holds it, so write the rule down.
- Ranges: warriors engage at 15 u and archers shoot up to 16 u (DT-15). `DefenseSlot` uses the civilian 12 u today. Keep 12 u for civilians.
- **Tests that pin the old post and need a justified update:** `CampRolesTests.cs:344-375,395,420,444-508,571-607,637,1104-1110`. R14 changes this rule on purpose. The orchestrator should record it as a specified change and not as a weakened test.

### 5.3 Rally position and selection

- Position: 5 u inside the outermost completed living wall of the side, else ±9 u. Reach 3 u, inclusive.
- **Pool: only warriors stationed on that side.** D-11 speaks of stationed and ready counts per rally, R15 of "a ready side squad", and the authored samples have 12 stationed and 8 ready on the left with 10 and 8 on the right.
- Consequence: with an even split the first squad needs about 15 available warriors in the camp. This is a pacing effect for the balance owner, not a reason to change the rule.
- Fit to fight: living, not controlled, on no order, not `Defending`, not owing a job change.
- Ready and armed: `RoleEssentials.Missing` 56-70 is empty. Four melee and four archers first, then other armed ones, then unarmed or injured ones who can use fists. Within a group: nearest to the rally, then ID.
- Send needs a living next portal that the camp **knows** (open question 2).

### 5.4 Order (proposal)

- One slot per side: ID `assault.{side}.{n}`, target portal, fixed member list, phase (Outbound, Returning), payer, start time.
- Commit in one publication: check side slot, target, eight members, money; `RunCampPayment.Charge` takes 25 from the carried money of the acting player; create the order. Any failure returns a reason and changes nothing.
- New action kinds `camp-assault` (rally, price, target) and `camp-recall` (rally). The client appendix uses the same names. A changed price or target gives `StaleQuote`.
- `CampActionStatus` needs new reasons: too few ready, no target, returning.
- Outbound: walk to the target. A hostile within 15 u comes first. Melee stops at the portal face, archers at up to 16 u. Night changes nothing.
- Return starts on recall, on destruction of the target by anyone, or when the target is gone. It starts once: a recall in the same moment as the destruction gives one return.
- Back means: inside the current border of the original side and not `Defending`. The slot closes when every remaining member is back, or when no member remains. Then allocation applies again.
- Dead, controlled or missing members leave the order in `Reconcile`, in the same publication, also on the command path.

### 5.5 Where the warrior code must know about orders

- `RunCampPolicy.Duties` 236-281: members skip role posts, equipment, hauling, essential restocking and stash trips. They may eat carried food.
- **`UpkeepDuty.Arm` 211-232 switches to melee or fists only when a hostile is within 12 u or the activity is `Defending`.** A member who runs out of arrows at a portal with no zombie near would stand there forever. The condition must include the new activity.
- `RunCampPolicy.Apply` 125 exempts `Guarding` and `Defending` from the daylight permit. Add the assault activities.
- New `CampActivityKind` values also need a text in the client's roster (`CampTabTests.cs:634-660` pins the list).
- Melee and shots at the portal: use the shot model of `HuntDuty.Shoot` 87-124 (turn first, then `RunCombat.Prepare` with an aim; #36 turns inside `Prepare`). Aim at the middle of the portal box.
- `UpkeepDuty` and `RunCampPolicy` have 19 of 20 methods. Put order duties into their own class under `core/campaign/army/`.

## 6. Outcomes

- Main building: structure `main` with a normal defense row (600, 1,400, 3,200 health). A dead row drops the tier to 0 in the next tick (`CampSiteOrders.Destroy` 81-107). Nothing ends the run.
- No survivors: `RunSuccession.Defeated` 265-268 is true when nobody is `EligibleForControl`. A controlled survivor counts as eligible, so this is the exact rule of R17 ("controlled or eligible"). Today it is only a word in the respawn view.
- Money, spectators, recruits that could be bought, animals and tower archers do not appear in that test, so they cannot prevent a defeat.
- **State (proposal):** first victory (time, day), card dismissed, defeat (time, day, main destroyed, no survivors). Each is written once.
- **Evaluation:** once per settle, after deaths and destruction. Both defeat causes are read together. If there is a defeat, record it and no victory. Else, if all six portals are destroyed and no victory exists, record the victory. The order of the inputs inside the moment cannot matter, because the rule reads only the final state.
- **After a defeat** `Step` keeps the last root and returns, and every command except leaving and closing is refused with a normal status. Do not use `Active = false`: `RequireActive` throws, and the host must keep sending the result.
- The step that causes the defeat still finishes its clock work. Two wildlife tests need that (section 11, row 14).
- **Continue** cannot be a run action: those need a living lease, and the host may be dead at that moment. Add one host-only session method that sets the dismissed flag. It accepts only the host's own binding, repeats without effect, and changes nothing else.
- After a victory the clock, zombies, orders and loot go on. Retreat never comes back, because no portal lives. Civilian retreat at night is camp policy and stays.

## 7. Waves, queues, defenders, retaliation (proposal)

### 7.1 State

```text
Campaign
  Seed, RuntimeContract         FNV of "campaign:" + session key; the pinned random contract
  NextTrigger                   counter, gives every wave its order
  LastZombie                    highest issued zombie number, never goes down
  LastNightDay, LastDawnDay     which boundaries already acted
  Portals[6]                    Id, Health, DestroyedAt?, LastDefenseAt?, Defenses (count)
  Waves[]                       Id, Kind, SourceId, Trigger, TriggeredAt, ReadyAt,
                                Inputs {Stage, Count, WindowMs, Weights[7], Quality}, StartedAt?, Released
  Zombies[]                     Id, WaveId, SourceId, Mode, DestinationId?, TargetId?, Direction, StopX?
  Warriors[]                    SurvivorId, Side; LastMark
  Orders[0..2]                  Id, Side, PortalId, Phase, Members[], Payer, StartedAt
  Explored[]                    merged [from, to] spans in subunits
  Outcome                       VictoryAt?, VictoryDay?, Dismissed, DefeatAt?, DefeatDay?, MainDestroyed, NoSurvivors
```

- Impacts for the client are not campaign state. Pull request #36 already keeps them (`CombatState.Marks`, 1.14). Add the projectile type to them, and check its limit of 24 against a late siege.
- Derived, not stored: stage, known portals, known defenses, contact slots, stationed and ready counts, rally position.
- `Role` of the survivor row holds the archetype ID. So the corpse still knows it after death.
- Stage = `min((day - origin) / interval, last row)`, integer division. Days 1, 4, 7, 10, 13 start stages 0 to 4.
- All times are whole milliseconds. A boundary event uses the boundary instant. A hit or a destruction uses the time of its moment (`now`). So the delay before defenders is never shorter than 2,000 ms.

### 7.2 Identities

| Event | ID | Once because |
| --- | --- | --- |
| Regular wave | `wave.regular.{day}.{portal}` | `LastNightDay` moves forward once per nightfall |
| Defense wave | `wave.defense.{portal}.{n}` | `LastDefenseAt` and `Defenses` change with the entry |
| Retaliation | `wave.retaliation.{destroyed}.{source}` | a portal is destroyed once |
| Zombie | `zombie-{number:D6}` | `LastZombie` |
| Assault | `assault.{side}.{n}` | side slot and receipt |
| Dawn work | `dawn.{day}.{event}` (exists) | clock `Processed` and `LastDawnDay` |

### 7.3 Settle, step by step

The input is the previous root, the candidate parts after the act phase and after deaths, the interval, and the portal hits of this moment (arrow impacts of kind Portal and melee hits). A command passes an empty interval.

1. **Damage and destruction.** Apply all hits per portal in (time, source ID) order. Health 0: set `Active` false, `DestroyedAt`, remove all waves of that source. Do this for all portals before anything else reads the portal set.
2. **Exits.** A retreating zombie that stands exactly on its destination leaves, if that portal still lives. A zombie whose destination died gets the next one. If no portal lives, all retreat ends here.
3. **Clock, segment by segment** (`RunCampClock.Segments`). First run the releases that are due before the boundary. Then act on it:
   - Nightfall: retreaters attack again. From `firstScheduledNight` on, one regular wave at the nearest living portal of each side.
   - Dawn: drop regular waves with unspawned work. Every living zombie with a record gets a destination, if a portal lives.
4. **New provocations.** Each hit portal that still lives and is outside its cooldown gets one defense wave, ready at `now + 2,000`. Then, per destroyed portal in ID order, one retaliation wave at the nearest living portal of each side, ready at `now`.
5. **Releases** due up to and including `now`. A free source starts a retaliation in the same moment.
6. **Outcome** (section 6).
7. **Targets and intents** for the next step. Nothing after a defeat.

How this meets the creator's rules:

- D-07: exit before dusk (2 before 3), destruction before exit (1 before 2).
- D-08: sources are chosen after all destruction of the moment (4 after 1).
- D-04: a wave in progress is never interrupted, only expired (3) or cancelled (1).
- R19: one outcome per moment (6), after everything that can cause one.

### 7.4 Releases at one source

```text
cursor = start of the interval
loop
  if a wave is active
     spawn every i from Released with  StartedAt + i * Window / Count <= until
     if StartedAt + Window > until: stop
     remove the wave, cursor = StartedAt + Window
  next = max(cursor, earliest ReadyAt of the waiting waves); stop if none or next > until
  pick among waves with ReadyAt <= next: priority (defense, retaliation, regular), then Trigger
  StartedAt = next
```

- Releases are exact for any step length: they depend only on event times, never on how the time was cut into steps. A provocation is different: its time is the end of its step (7.1), so it is up to one step late.
- Running it again for the same instant changes nothing, because `Released` counts what is done. So an empty step or a command is safe.
- Spawn times use integer division. 6 over 90 s: 0, 15, 30, 45, 60, 75 s. 14 over 10 s: 0, 714, 1,428 ms and so on.
- The finished wave stays in the list until its window ends. It is the marker that the source is busy. The next wave then starts one spacing after the last spawn, at the normal pace (open question 3).
- At dawn the limit is the dawn instant itself, exclusive: a spawn due exactly at dawn is expired.
- Living zombies are never counted. There is no input for a limit, so none can creep in.
- Spawn: portal x plus the DT-09 spawn offset (2 u on the outer side), facing the camp. A new zombie moves from the next step on.

### 7.5 Nearest portal and side

- Nearest = smallest distance from the main building's x among living portals of the authored side, ties by ID.
- Retreat destination = nearest living portal to the **zombie** on its side, else the nearest anywhere, ties by ID. Side of a zombie = sign of its distance to the main building; at exactly 0, the side of its source portal.

### 7.6 Removing a zombie that left

An exit must remove, in one publication: the survivor row, its items, its campaign record, its `World.Hostiles` row, tower memory of it. No corpse, no death, no loot.

- **Guard slots break here for one revision.** `RunCampGuards.Validate` 170-193 demands that a slot's `TargetId` names a hostile row (`GUARD_SLOT_SOURCE`). `Reconcile` 129 prunes only attackers. The slots keep the old target until the next step derives them again (`Fire` 307). So a snapshot taken right after an exit under a tower's aim could not be restored. Clear those slots with the exit, and let the coherence test capture exactly that revision.
- Arrows in flight and impacts may name the zombie as source (`ValidArrowSource` 205-216, `ValidImpact` 222-248). Accept issued numbers.
- `RunInventory` has no "remove everything of X". `KeepsIdentities` 84-103 allows items to disappear, so a removal passes the step check.
- Drops from that zombie on the ground stay.

## 8. Performance

### 8.1 Measured

Release build, .NET 10.0.15, Ryzen 7 5800H, steps of 16 ms, authored camp, five items per zombie. Zombies walk through injected intents. Median of 60 steps, except "today" with 500 corpses at night (9 steps), 25 corpses by day (16), 50 (5) and 100 (3), and "index only" with 500 corpses by day (32). Treat those five as orders of magnitude.

| Case | Today ms | Today MB/step | Index only ms | Index + 2 fixes ms | MB/step then |
| --- | --- | --- | --- | --- | --- |
| 8 survivors, day | 0.45 | 0.48 | 0.17 | 0.18 | 0.08 |
| 100 survivors, day | 13.45 | 12.3 | 3.25 | 3.40 | 0.90 |
| 100 survivors, night | 4.94 | 9.7 | 5.53 | 3.92 | 0.72 |
| 8 survivors, night, 36 zombies walking | 2.31 | 5.5 | 1.08 | 0.60 | 0.19 |
| 100 survivors, night, 300 zombies standing | 29.3 | 99.9 | 7.82 | 8.95 | 1.2 |
| 100 survivors, night, 300 walking | 83.6 | 284 | 21.1 | 9.51 | 2.4 |
| the same + 100 corpses | 106.6 | 368 | 19.0 | 8.70 | 2.7 |
| the same + 500 corpses | 488 | 732 | 25.3 | 8.06 | 3.9 |
| 100 survivors, day, 25 corpses to haul | 274 | 410 | 7.97 | 5.33 | 3.6 |
| 100 survivors, day, 50 corpses | 1,256 | 1,257 | 14.4 | 6.01 | 6.9 |
| 100 survivors, day, 100 corpses | 2,100 | 3,647 | 23.5 | 5.97 | 11.3 |
| 100 survivors, day, 500 corpses | stopped, not finished | | 123 | 29.8 | 46.6 |

What these numbers leave out:

- Zombie decisions, fights and spawns are not in it, and `World.Hostiles` stood still. The real step will be slower.
- Real zombies carry about 5 stacks at quality Q0 and about 6.6 at Q4 (sum of the DT-13 chances, before guarantees and skipped items). So late nights are heavier than this benchmark.
- Noise is visible: cases with little to gain differ by up to about 30 % between runs. Differences below that mean nothing.
- It is one machine and a Release build. The development game runs a Debug build, which is slower `[ASSUMED]`, amount not measured.

Evidence that the prototype changes no behaviour: the SHA-256 of the captured run was equal for the original and the changed code in four runs (8/36/12, 8/0/12, 30/20/10 and 40/60/20 survivors/zombies/corpses, 60 to 200 steps). That is good evidence, not a proof. The full test suite did not run on it.

### 8.2 Single calls at 100 survivors, 300 zombies, 500 corpses (4,155 items)

| Call | Today ms | With the prototype ms |
| --- | --- | --- |
| `RunDeathAndLoot.Reconcile` (every step) | 13.3 | 0.4 |
| `RunInventory.CarriedBy`, one actor | 1.65 | below 0.001 |
| `RunInventoryRules.IsValid` | 4.3 | 3.5 to 8.5 (unchanged code, noise) |
| `Population.Replace` for 400 rows | 1.2 | 1.2 |
| `RecheckRest` for all rows | 2.1 | 0.5 |
| `RunCampLoot.Available` for 50 of 500 sources, one hauler | 1,180 | 0.5 |

### 8.3 Causes

| Cause | Place | Growth |
| --- | --- | --- |
| Load of every walking actor scans and traces all items | `RunLocomotion.Load` 14, `RunInventory.CarriedBy` 54-59 | actors × items |
| Each parent lookup is a linear search | `RunInventory.Find` 37, `PathTo` | items per level |
| Loot of one corpse scans all items, each with `PathTo` | `RunCampLoot.At` 108-112, `InSource` 28 | items² per source |
| A hauler does that for every corpse, every idle person, every step | `HaulDuty.Choices` 186-199 | people × corpses × items² |
| Claimed items rebuilt per item | `RunCampLoot.Claimed` 118-134 | items × reservations |
| Empty test per loot target | `RunInventory.HasLoot` 120-128 | corpses × items |
| Slot check searches the population | `RunInventoryRules.SlotAccepts` 105 | worn items × rows |
| Square root per hostile for each walker | `RunVitals.AddDangerStops` 106-130 | walkers × hostiles |

### 8.4 The step-cost plan

1. One private lookup object inside `RunInventory`, built on first use: by ID, by (owner, slot), carried by owner, contents by corpse or pile. `Find`, `Equipped`, `CarriedBy`, `HasLoot`, `PathTo` and `RunCampLoot.At` read it. Instances are immutable, so it never goes stale. Building it twice in a race is harmless, because both results are equal.
2. Reserved items resolved once per people state. The prototype used static fields. **Do not copy that**: build it once per haul decision or keep it beside the bundle.
3. Hostile rows return early in the rest code. `RefreshRest` skips rows that cannot change.
4. A set of living IDs in `IsValid` instead of a search per worn item.
5. Haul choices computed once per bundle and shared by all idle people. The 500-corpse morning still takes 30 ms without this.
6. Guard rail: a cost test in the style of `CampConvergenceTests.cs:106-133` (median at most 16 ms), with a night case and a morning case.

This plan should run early. It changes only shared code that later plans build on, it is behaviour-neutral, and the coherence tests check exactly that. It also pays for test time: a day and night in 100 ms steps is 9,000 steps, about 21 s today and 5 s after it with 36 zombies.

### 8.5 Snapshot size

About 2.9 KB per living zombie with five items and 3.2 KB per corpse. 300 zombies with 100 survivors: 986 KB. With 500 corpses: 2.6 MB. The core codec has no size limit of its own. Pruning finished corpses (3.2) keeps the dead part from growing for ever.

### 8.6 How to rerun the measurement

The benchmark project is not in the repository. The cost test of the step-cost plan replaces it. To repeat the numbers above:

1. In `.local/temp/<name>/`, make a console project for `net10.0` (language version 14, nullable on, implicit usings and analyzers off). Compile all `src/godot-game/core/**/*.cs` except `bin` and `obj` into it, so that it can use internal types. Embed the 11 configuration documents of `RunDefinitions.DocumentPaths` as `content/config/<file>`.
2. Open a session with `new FoundationSession("bench", "host", "actor", RunWorld.Foundation, authoredCamp: true)`. Call `Step(0)`, and `Step(600_000)` for the night cases.
3. Replace `session.Publication` with a new root that has more rows:
   - Survivors: `survivor-NN` between -9 and 9 u. Roles by the number: 4 of 10 melee warriors, 3 archers, 1 gatherer, 1 hunter, 1 unassigned.
   - Zombies: hostile rows `zombie-NNNNNN` with 65 health, spread from 60 to 260 u on both sides, and one contact each in `World.Hostiles`. Each wears IT-11, IT-12, IT-17 and IT-04 and carries 3 money in the trousers.
   - Corpses: the same rows with health 0 between 20 and 140 u, a fatal hit each, sent through `RunDeathAndLoot.ApplyDeaths`.
   - "Walking": one `CampIntent` toward the camp per zombie. The zombie count in "today" and "prototype" runs must be the same.
4. Run 8 warm-up steps of 16 ms. Then time 60 steps and take the median. Build in Release.
5. For the behaviour check, compare the SHA-256 of `CaptureRunSnapshot()` after 60 to 200 steps of 100 and 250 ms, for the code before and after the change.

## 9. Snapshot proof (R22)

How the existing proof works (`tests/verification/CampCoherenceTests.cs`):

- Capture, restore, capture again: equal bytes. Then step both sessions with the same steps and compare the bytes after every step (`LockStep` 752).
- `Schedule` 771 uses steps up to 60 s, and at most 1 s near each boundary. `Instants` 568 are one before, at and one after nightfall and dawn.
- Malformed, reordered and duplicated documents: rejected with nothing changed, or restored to the canonical order (306, 345, 798).
- Changed configuration: a restored run keeps its accepted state and uses the new rules for new work (388, 410). Restore ceilings are pinned to the loader's ranges (447).
- The latest instant used is 901,000 ms, so **no existing coherence test crosses night 2** (1,500,000 ms).

What the campaign proof needs:

| Capture point | Must be equal later | Checks |
| --- | --- | --- |
| 1 ms before, at and after dawn 2 and dawn 3 | day, stage, retreat orders, animals and plants once | E152, E155, AC-54 |
| 1 ms before, at and after night 2 | same sources, same wave IDs, first spawn once | AC-20, AC-54 |
| After a hit, before and after 2,000 ms | same defense wave, same cooldown | AC-23 |
| Between destruction and the first retaliation spawn, busy and free source | same commitments, same order | AC-25, AC-54 |
| In the middle of a release | same next spawn, **same next zombie with the same items** | derived streams, AC-54 |
| With a wave that waits across a stage change | captured inputs, not the new row | AC-19 |
| After payment, on the way, on the return | one charge, same members, same slot | AC-54 |
| After victory, before and after Continue; after defeat | no second award, same card state | AC-55 |
| With fractional positions, health and arrow times | exact decimals | E156 |

Also needed:

- An empty campaign section on a new run (E154), and a run without an authored camp.
- Restore twice from the same bytes (E157), and restore with several players and receipts (E158).
- Reject: unknown portal, wave without a living source, `Released` above `Count`, weights that do not sum to 100, a zombie record without a row, a zombie number above the counter, two orders on one side, a member twice, spans that overlap, a victory with a living portal, a defeat without a cause.
- Do not reject because a table changed. Wave inputs are stored by value for exactly this case.
- Test time: use few zombies and start near the boundary with a fixture. One proof with a real large wave is enough.

## 10. Edge and acceptance mapping

Owner: `core`, `client` (B), `both`, or `C` (content, tests, tools). "Component" is the proposed core part. The exact spec text is at `08-SPEC.md:286-449` and `202-261`.

Components: World = opening, map reader, territory, sites. Movement = `RunLocomotion.Bound`. Portals = campaign portal state. Clock = `RunCampClock` and the campaign markers. Zombies = behaviour. Combat = `RunCombat`, `RunProjectiles`. Loadout = belongings. Ammo = `RunCombatRefill`, `UpkeepDuty.Arm`. Progression = table reader and stage. Waves, Retreat, Army, Outcome, Discovery, Snapshot = parts of the campaign. Rows = projection.

### 10.1 Edges

| Edge | Kind | R | Owner | Component | What it means in the core |
| --- | --- | --- | --- | --- | --- |
| E001 | boundary | R01 | core | World | Edges at ±320 u are reachable, nothing beyond. Exact IDs and signs |
| E002 | adjacency | R01 | core | World | Zones that overlap (plant, clearing, tower, wall) keep their own records |
| E003 | empty | R01 | core | World | An unbuilt site has no defense row; the border is ±12 u |
| E004 | ordering | R01 | core | World | Reordered DT-09 rows give the same first root |
| E005 | precision | R01 | core | World | Decimal units become whole subunits without loss |
| E006 | idempotency | R01 | core | World | Same input twice gives equal bytes and one kit |
| E007 | concurrency | R01 | both | Roster | Four players lease from the same eight; nobody is added |
| E008 | encoding | R01 | both | World | Ordinal IDs; mirrored prefixes stay apart; names are never keys |
| E009 | boundary | R02 | core | Movement | Stop on the face from both sides: walk, sprint, jump |
| E010 | adjacency | R02 | core | Movement | On the face only away; between two portals the first face in the direction counts |
| E011 | empty | R02 | core | Movement | No living portal, no barrier |
| E012 | ordering | R02 | core | Portals | Only the destroyed one opens, also after a restore |
| E013 | precision | R02 | core | Movement | One very long step ends on the face |
| E014 | idempotency | R02 | core | Portals | More hits on a destroyed portal do nothing |
| E015 | concurrency | R02 | core | Portals | Two in one moment: both open, each once |
| E016 | boundary | R03 | core | Clock | 1 ms before, at and after dawn, dusk and a stage change |
| E017 | adjacency | R03 | core | Clock | Dawn and dusk in one step, in order |
| E018 | empty | R03 | core | Clock | A step of 0 ms changes nothing; the opening dawn runs once |
| E019 | ordering | R03 | core | Clock | Authored order of dawn events, each once |
| E020 | precision | R03 | core | Clock | Fractional DT-02 lengths round up once; frame remainder is kept by the pump |
| E021 | idempotency | R03 | core | Clock | Processed IDs, LastNightDay and LastDawnDay survive a restore |
| E022 | concurrency | R03 | both | Clock | One host clock; guests only show it |
| E023 | boundary | R04 | core | Zombies | Reach and 12 u inclusive; 6th against 7th, 3rd against 4th attacker |
| E024 | adjacency | R04 | core | Zombies | Equal distance: body before structure, then lower ID |
| E025 | empty | R04 | core | Zombies | No target: walk to the main building |
| E026 | ordering (held out) | R04 | core | Zombies | Shuffled rows give the same choice (distance and ID only) |
| E027 | precision | R04 | core | Combat | Multipliers 0.85, 0.9, 1.35 as exact decimals |
| E028 | idempotency | R04 | core | Combat | Cooldown stops a second strike; gate zombie strikes on a non-empty interval, as the guards do |
| E029 | concurrency | R04 | core | Combat | Attackers in ID order; a dead target takes no more damage |
| E030 | boundary | R05 | core | Loadout | Lowest and highest value of every roll |
| E031 | adjacency | R05 | core | Loadout | Mandatory items first; a taken slot skips the optional item |
| E032 | empty | R05 | core | Loadout | No free cell: skip. A guarantee without a place is refused at load |
| E033 | ordering | R05 | core | Loadout | Fixed roll order; death moves the same items |
| E034 | precision | R05 | core | Loadout | Condition is an exact decimal; whole-number draws |
| E035 | idempotency | R05 | core | Loadout | A repeated death or a restore creates nothing |
| E036 | concurrency | R05 | core | Loadout | Two sources at one instant: order by source ID, item IDs follow |
| E037 | boundary | R06 | core | Ammo | Last arrow in the hand, then refill |
| E038 | adjacency | R06 | core | Ammo | Hand first, then the reserve with the lowest item ID |
| E039 | empty | R06 | core | Ammo | No arrows: carried melee, else fists |
| E040 | ordering | R06 | core | Ammo | A refused attack returns no candidate and spends nothing |
| E041 | precision | R06 | core | Ammo | Condition exactly 0 is broken |
| E042 | idempotency | R06 | both | Ammo | A replayed attack sequence returns the old status |
| E043 | concurrency | R06 | core | Ammo | Two people at the last stash stack: one gets it, in ID order |
| E044 | boundary | R07 | core | Spit | 16 u and 3 s lifetime at the limit |
| E045 | adjacency | R07 | core | Spit | Same instant: terrain, defense, survivor, then ID |
| E046 | empty | R07 | core | Spit | No target: ends at the ground or at its lifetime |
| E047 | ordering | R07 | both | Spit | One impact per projectile; the splash is only a picture |
| E048 | precision | R07 | core | Spit | Contact times with 6 decimals |
| E049 | idempotency | R07 | both | Spit | An impact is reported once; no second hit after a restore |
| E050 | concurrency | R07 | both | Spit | Two projectiles on one target: the second finds it dead and flies on |
| E051 | boundary | R08 | core | Progression | Days 1, 3, 4, 13 and later; clamp to the last row |
| E052 | adjacency | R08 | core | Progression | Stage rows without gap or duplicate |
| E053 | empty | R08 | core | Progression | Empty stages or weights are refused |
| E054 | ordering | R08 | core | Waves | Captured inputs survive a stage change |
| E055 | precision | R08 | core | Progression | Weights sum to exactly 100; draw without bias |
| E056 | idempotency | R08 | core | Progression | The stage comes from the day and is never counted |
| E057 | concurrency (held out) | R08 | both | Progression | No message carries stage or wave data from a guest |
| E058 | boundary | R09 | core | Waves | Night 1 none, night 2 one per side |
| E059 | adjacency | R09 | core | Waves | Portal lost just before nightfall: next one on that side |
| E060 | empty | R09 | core | Waves | Side without a living portal: none |
| E061 | ordering | R09 | core | Waves | Nightfall acts once; a promoted portal serves later events only |
| E062 | precision | R09 | core | Waves | Start at the boundary instant; spawn times by integer division |
| E063 | idempotency | R09 | core | Waves | One wave ID enters once |
| E064 | concurrency | R09 | core | Waves | Both sources run at the same time |
| E065 | boundary | R10 | core | Waves | 2,000 ms delay and 30,000 ms cooldown, inclusive |
| E066 | adjacency | R10 | core | Waves | 29,999 ms no, 30,000 ms yes |
| E067 | empty | R10 | core | Waves | Zero damage or a lethal hit: no defenders |
| E068 | ordering | R10 | core | Waves | One hit, one wave; a destroyed source drops it |
| E069 | precision | R10 | core | Waves | Stage is the higher of today and the portal minimum, at the hit |
| E070 | idempotency | R10 | core | Waves | More hits in the moment or cooldown: no second wave |
| E071 | concurrency | R10 | core | Waves | Two attackers in one moment: by time, then source ID; one wave |
| E072 | boundary | R11 | core | Waves | No, one or two living sides |
| E073 | adjacency | R11 | core | Waves | Two portals in one moment against two moments |
| E074 | empty | R11 | core | Waves | Final portal: no retaliation, the way opens |
| E075 | ordering | R11 | core | Waves | Sources chosen after all destruction; a running release ends first |
| E076 | precision | R11 | core | Waves | Ready at the moment itself |
| E077 | idempotency | R11 | both | Waves | DestroyedAt is set once; the effect follows the state |
| E078 | concurrency | R11 | core | Waves | One wave per pair of destroyed portal and source |
| E079 | encoding | R11 | both | Waves | Stable IDs; only known markers change |
| E080 | boundary | R12 | core | Waves | One active wave per source; 300 and 40/60/80 living change nothing |
| E081 | adjacency | R12 | core | Waves | Same priority: lower trigger number |
| E082 | empty | R12 | core | Waves | Nothing ready: the source is idle |
| E083 | ordering | R12 | core | Waves | Priority counts at the choice; nobody is removed |
| E084 | precision | R12 | core | Waves | Start = later of source free and wave ready, exact |
| E085 | idempotency | R12 | core | Waves | Released counts; settling again spawns nobody |
| E086 | concurrency | R12 | core | Waves | Sources never wait for each other |
| E087 | boundary | R13 | core | Retreat | Equal distance: lower ID; other side; none |
| E088 | adjacency | R13 | core | Retreat | Exit before dusk; destruction before exit |
| E089 | empty | R13 | core | Retreat | No living portal: all attack |
| E090 | ordering | R13 | core | Retreat | Order of the settle steps in 7.3 |
| E091 | precision | R13 | core | Retreat | Arrival is the exact stop position |
| E092 | idempotency | R13 | core | Retreat | A departed row is gone; its number stays issued |
| E093 | concurrency | R13 | core | Retreat | Killed and arrived in one moment: death wins, the corpse stays |
| E094 | boundary | R14 | core | Army | Equal counts, equal way, stable order |
| E095 | adjacency | R14 | core | Army | Outer wall lost or rebuilt: the post changes at once |
| E096 | empty | R14 | core | Army | No wall; no warriors |
| E097 | ordering | R14 | core | Army | Fighting, ordered and controlled warriors are left out |
| E098 | precision | R14 | core | Army | Marks at multiples of 20,000 ms |
| E099 | idempotency (held out) | R14 | core | Army | The same mark twice: no second move |
| E100 | concurrency | R14 | core | Army | Recruit, death and role change in one moment: counts from the final rows |
| E101 | boundary | R15 | both | Army | Seven or eight fighters; no known target |
| E102 | adjacency | R15 | both | Army | The side comes from the request and is checked for reach |
| E103 | empty | R15 | both | Army | No target, no warriors, no money: a reason, no charge |
| E104 | ordering | R15 | core | Army | Every check again at the commit |
| E105 | precision | R15 | core | Army | Exactly 25 carried is enough; the stash does not count |
| E106 | idempotency | R15 | core | Army | A replay returns the first status; one charge |
| E107 | concurrency | R15 | both | Army | Two players: the first wins, the second gets a reason |
| E108 | boundary | R16 | core | Army | One still on the way against none |
| E109 | adjacency | R16 | core | Army | Inside the own border counts as back |
| E110 | empty | R16 | core | Army | All dead: the slot closes, no refund |
| E111 | ordering | R16 | core | Army | A member leaves once; the slot closes once |
| E112 | precision | R16 | core | Army | Border and reach inclusive |
| E113 | idempotency | R16 | core | Army | A second recall changes nothing |
| E114 | concurrency | R16 | core | Army | Recall and destruction in one moment: one return |
| E115 | boundary | R17 | core | Outcome | One living recruit: no defeat, none: defeat. Main health above 0: no, 0: yes |
| E116 | adjacency | R17 | core | Outcome | Last player dies while a recruit lives: respawn, no defeat |
| E117 | empty | R17 | core | Outcome | No survivors; main destroyed |
| E118 | ordering | R17 | core | Outcome | Both causes in one record |
| E119 | precision | R17 | core | Outcome | Health exactly 0 after the clamp |
| E120 | idempotency | R17 | core | Outcome | A defeat is written once |
| E121 | concurrency | R17 | both | Outcome | Every command after the defeat is refused |
| E122 | boundary | R18 | core | Outcome | Five against six destroyed |
| E123 | adjacency | R18 | core | Outcome | Final destruction at dawn: no retreat order |
| E124 | empty | R18 | core | Outcome | No zombie alive: still victory |
| E125 | ordering | R18 | core | Outcome | Positions, items and clock unchanged |
| E126 | precision | R18 | core | Outcome | Time and day of the moment itself |
| E127 | idempotency | R18 | both | Outcome | One award; the dismissed card stays dismissed |
| E128 | concurrency | R18 | both | Outcome | Continue exists only for the host |
| E129 | adjacency | R19 | core | Outcome | One moment or two |
| E130 | empty | R19 | core | Outcome | Neither condition: no record |
| E131 | ordering | R19 | core | Outcome | Defeat first, whatever the order of the hits |
| E132 | idempotency | R19 | core | Outcome | Settling again gives the same record |
| E133 | concurrency | R19 | core | Outcome | Melee on the last portal, then a losing step: two moments |
| E134 | boundary | R19 | core | Outcome | Each cause together with the victory, then one moment apart |
| E135 | precision | R19 | both | Outcome | The host's moment decides, not the arrival |
| E136 | boundary | R20 | core | Discovery | 24 u inclusive |
| E137 | adjacency | R20 | core | Discovery | Touching spans merge |
| E138 | empty | R20 | core | Discovery | Only the start area is known |
| E139 | encoding | R20 | both | Discovery | Names are never keys |
| E140 | ordering | R20 | core | Discovery | The merge does not depend on the order |
| E141 | precision | R20 | core | Discovery | Whole subunits, rounded inward: exact for authored sites |
| E142 | idempotency | R20 | core | Discovery | Nothing new: same instance |
| E143 | concurrency | R20 | both | Discovery | Several survivors in one step |
| E144 | boundary | R21 | client | Rows | Core gives counts, price, state and reason |
| E145 | adjacency | R21 | client | Rows | Core gives reach per target |
| E146 | empty | R21 | client | Rows | Empty values are null, not missing |
| E147 | encoding | R21 | client | Rows | Core sends IDs, never text |
| E148 | ordering | R21 | both | Outcome | The host checks who may continue |
| E149 | precision | R21 | client | Rows | Whole counts and money |
| E150 | idempotency | R21 | client | Rows | Receipts answer repeats |
| E151 | concurrency | R21 | client | Rows | The status comes from the commit |
| E152 | boundary | R22 | core | Snapshot | Before, at and after every boundary |
| E153 | adjacency | R22 | core | Snapshot | Neighbouring revisions, also a command next to a step |
| E154 | empty | R22 | core | Snapshot | A campaign without waves, orders or zombies |
| E155 | ordering | R22 | core | Snapshot | Equal bytes in lock-step after a restore |
| E156 | precision | R22 | core | Snapshot | Decimals kept exactly |
| E157 | idempotency | R22 | core | Snapshot | Restored twice, nothing replayed |
| E158 | concurrency | R22 | core | Snapshot | Several players and receipts |
| E159 | adjacency | R23 | C | Fixtures | Core gives seeds and fixtures |
| E160 | empty | R23 | C | Fixtures | None in the core |
| E161 | encoding (held out) | R23 | C | Fixtures | IDs are ordinal; names are free text |
| E162 | ordering | R23 | C | Fixtures | None in the core |
| E163 | idempotency | R23 | C | Fixtures | None in the core |
| E164 | concurrency | R23 | C | Fixtures | None in the core |

### 10.2 Acceptance checks

| Check | R | Owner | Component | Core part |
| --- | --- | --- | --- | --- |
| AC-01 | R01 | both | World, Roster | Exists; test at one and four players |
| AC-02 | R01 | both | World | Positions and walkability are core |
| AC-03 | R01 | core | World | RunCampSites.Access with a portal destroyed in play |
| AC-04 | R02 | core | Movement | Barrier exists; add zombies crossing |
| AC-05 | R02 | core | Portals, Snapshot | Active flips once and stays |
| AC-06 | R03 | both | Clock, Progression | Stage and night 2 are new |
| AC-07 | R03 | core | Clock, Snapshot | Dawn identities exist; retreat is new |
| AC-08 | R03 | both | Clock, Outcome | Nothing pauses; a defeat stops |
| AC-09 | R04 | core | Loadout, Combat | Profiles per archetype; data with C |
| AC-10 | R04 | core | Zombies | Targets and limits |
| AC-11 | R05 | core | Loadout | Corpse holds the same items |
| AC-12 | R05 | core | Loadout | Seeded rolls, optional failure |
| AC-13 | R06 | core | Ammo | RunCombatRefill for zombies |
| AC-14 | R06 | core | Ammo | Zombies never reach the stash |
| AC-15 | R07 | core | Spit | First hit, ties, ground |
| AC-16 | R07 | both | Spit | Core proves that nothing changes |
| AC-17 | R08 | core | Progression | Extra stage row; living rows unchanged; data with C |
| AC-18 | R08 | core | Progression | Loader errors must name value and reason; data with C |
| AC-19 | R08 | core | Waves | Inputs by value |
| AC-20 | R09 | core | Waves | Two sources, six each, 90 s |
| AC-21 | R09 | core | Waves | Next portal, empty side |
| AC-22 | R09 | core | Waves | Cancel, never transfer |
| AC-23 | R10 | both | Waves | Timing is core, silence is client |
| AC-24 | R10 | core | Portals, Waves | Health, count and stage per portal |
| AC-25 | R11 | both | Waves | Four commitments for two portals; silence is client |
| AC-26 | R11 | both | Waves, Discovery | Cancel; only known markers |
| AC-27 | R12 | core | Waves | One release at a time, priority |
| AC-28 | R12 | core | Waves | Count living zombies in the test only |
| AC-29 | R12 | core | Waves | Dawn expiry against cancel |
| AC-30 | R13 | core | Retreat | Destination, blocked way, next dawn |
| AC-31 | R13 | core | Retreat | Exit without corpse |
| AC-32 | R13 | core | Retreat | Dusk resumes the attack in place |
| AC-33 | R13 | core | Retreat | Exit before dusk |
| AC-34 | R13 | core | Retreat | Destruction before exit |
| AC-35 | R14 | core | Army | 20 s marks |
| AC-36 | R14 | core | Army | Post follows the border; 15 u and 16 u |
| AC-37 | R15 | both | Army | Rally place, reach, own side |
| AC-38 | R15 | both | Army | Reasons are core, words are client |
| AC-39 | R15 | core | Army | Next portal, night, threats first |
| AC-40 | R15 | core | Army | Unarmed fill-in; seven refused |
| AC-41 | R15 | core | Army | Member leaves, slot stays empty |
| AC-42 | R16 | core | Army | One return, no refund |
| AC-43 | R16 | both | Army | Slot stays busy until all are back |
| AC-44 | R17 | both | Outcome | Two causes; day |
| AC-45 | R17 | both | Outcome | Respawn keeps the run alive |
| AC-46 | R18 | both | Outcome | Sixth portal; world goes on |
| AC-47 | R18 | both | Outcome, Retreat | No retreat after victory; one award |
| AC-48 | R19 | both | Outcome | Same moment and neighbouring moments |
| AC-49 | R19 | both | Outcome | Host-only Continue |
| AC-50 | R20 | both | Discovery | People reveal, also NPCs |
| AC-51 | R20 | both | Discovery | Filter in the projection |
| AC-52 | R21 | client | Rows | Stage, rally and portal rows from the core |
| AC-53 | R21 | client | Rows | Reasons from the core |
| AC-54 | R22 | core | Snapshot | Section 9 |
| AC-55 | R22 | core | Snapshot | Section 9 |
| AC-56 | R23 | C | Fixtures | Campaign fixtures and host audit from the core |
| AC-57 | R23 | C | Fixtures | None in the core |

## 11. Conflicts and pitfalls

Conflicts are decided for the locked spec, as `08-DECISIONS.md` U-01 asks. "(C)" and "(B)" mean that area owns the change. Data files are in `game/content/config/`.

### 11.1 Data and documents against the spec

| # | Conflict | Resolution |
| --- | --- | --- |
| 1 | DT-15 has 99,384 bytes, the loader takes 65,536 (`RunDefinitions.cs:23`). Without `fieldDocumentation` (from line 97) it is about 2.9 KB | Move that block to the schema folder (C). Keep the limit |
| 2 | Living limits: `run.json:7`, `zombie-progression.json:146,153`, `portals-assaults.json:13,20,27` | D-02: remove them. The core enforces none today and must read none |
| 3 | "Every surviving portal" as source: `zombie-progression.json:122`, `portals-assaults.json:41,56`; per-portal wave count `time.json:12` | D-01: the nearest per side. The new value must say so, and the loader must refuse the old one |
| 4 | Retaliation warning of 10 s to all players: `portals-assaults.json:42-43` | D-08: remove. The wave is ready at once |
| 5 | Defense `warningSeconds: 2` (`portals-assaults.json:34`) | D-03: it is the silent delay. A name such as `delaySeconds` would stop the misreading (C) |
| 6 | DT-07 `army` repeats the rally values of DT-15 | The core reads DT-15 only |
| 7 | Old wording: `.planning/ROADMAP.md:589` ("Every surviving portal", "warnings", "caps"), `.planning/REQUIREMENTS.md:196-199` | The spec itself orders this update (`08-SPEC.md`, the paragraph after D-12) |
| 8 | Initial spec §3.2, §9.4 to §9.6, A-02, A-34, A-35 | Same paragraph: amend them in this phase |
| 9 | The place of a rally without a wall is only in a pipeline sample (`map.json` `rallySamples`, ±9 u) | Refuge border 12 u minus the 3 u local range. State it in DT-09 or DT-15 |
| 10 | A loader error names file and field, AC-18 wants value and reason too | Extend `RunDefinitions` errors at least for the campaign tables. C found the same |
| 11 | Wall size: ±2 u in DT-09, ±0.25 u for arrows (`RunProjectiles.cs:236-238`) | DT-09 for blocking and melee reach. The arrow box stays, tests pin it |

### 11.2 Code against the spec

| # | Conflict | Resolution |
| --- | --- | --- |
| 12 | Maximum health 100 for everyone, also when a snapshot is checked | Profile per role; a restore ceiling from the loader's range |
| 13 | Test stand-ins (`TryAddHostile`) are hostile and must stay passive | Only rows with a campaign record act |
| 14 | Two authored wildlife tests run over night 2 with all portals alive: `CampWildlifeTests.cs:199-216,766-790` | They assert animals and the day. A step that ends in a defeat must still finish its clock work, and zombies never hurt animals. Then both stay valid |
| 15 | `RunCamp` has 20 methods | Separate aggregate |
| 16 | A step of 0 ms still runs every part | Guard strikes, spawns and marks. Settling again must change nothing |
| 17 | By day a warrior at its post hauls loot (`HaulDuty.cs:27-42`, pinned by `CampHaulTests.cs:124-129`) | "Stationed" means allocated, not standing at the wall |
| 18 | Guard-post tests pin the nearest wall and x = 0 (list in 5.2) | R14 changes the rule. Update them as a specified change and record it |
| 19 | `CampDefinitionsTests.cs:39-49` pins 11 documents | Append the new paths after `towers.json` |
| 20 | `UpkeepDuty.Arm` falls back only with a zombie within 12 u | Add the assault activity, or a member without arrows stands still at the portal |
| 21 | A guard slot must name an existing hostile row (`RunCampGuards.cs:170-193`) | An exit clears slots that aim at the leaver, else the snapshot of that one revision is refused (7.6) |
| 22 | Public rows have no role; all living actors and all six portals are public | B: role, and a filter by explored area (AC-51). `CampFixtureTests.cs:171-182` reads six public portals and needs the same treatment |
| 23 | Player melee publishes between steps | Settle in `TryPublish` too, else a melee kill of the last portal gives no victory until the next step |
| 24 | The step cost, with no living limit | The step-cost plan runs first (section 8) |
| 25 | Pull request #36 rewrites arrow flight and edits `FinishStep`, `TryPublish`, `RunCombat`, `RunProjectiles`, `RunLocomotion`, `SessionCommands` and the snapshot checks | Do not build ground contact, falling arrows or an impact list again. Merge `dev` as soon as it lands. Order in 12.2 |
| 26 | `08-SPEC.md:14` names `src/core/FoundationSession.cs` | Now `src/godot-game/core/session/FoundationSession.cs`. The rename tables are in `docs/architecture/repository-layout.md` |

### 11.3 Traps while building

- `ActCamp` applies deaths only if camp strikes added a fatal hit (`SessionRevisions.cs:198-201`). Zombie strikes must run before that check, or their kills leave rows with health 0 and no death record.
- `TryPublish` turns `InvalidDataException` into `false`, `Step` lets it through. Neither the coordinator's `Update` nor `_Process` catches it (`FoundationCoordinator.cs:137`, `FoundationRoot.cs:129-142`), so a campaign bug in a step publishes nothing and the same step fails again in the next frame. The run stands still `[ASSUMED]`: read from the code, not tried.
- A portal opened as destroyed by a fixture (`destroyedPortals`) needs health 0 and `DestroyedAt` from the start, and must not cause retaliation.
- `RunCampClock.Skip` jumps over cycles in very long steps. Waves of skipped nights do not exist. Say so in a comment.
- Two sources can spawn at the same instant. Take them in source ID order, because item and zombie numbers depend on it.
- Weights as captured inputs: store the numbers, not the stage index. A changed table must not change a waiting wave.
- Never use `World.Hostiles` order for a decision. Sort by distance, then ID.
- The public corpse row is built from the dead survivor row (`ViewProjections.cs:151-169`). So prune a dead zombie's row only when its corpse is gone.

## 12. Recommended decomposition

Lesson of Phase 7: one seam plan creates every section file and every call place with empty behaviour. Later plans fill their own files. Hub files have one writer per wave.

| # | Plan | Tasks | Changes | New | Needs |
| --- | --- | --- | --- | --- | --- |
| K1 | Campaign configuration | 3 | `content/RunDefinitions.cs`, `CombatDefinitionsReader.cs`, `camp/definitions/CampWorldReader.cs`, `RunCampDefinitions.cs`, Core project file, `CampDefinitionsTests.cs` | `campaign/definitions/` (progression, zombies, loot, portals, rally) | tables from C |
| K2 | Step cost | 3 | `RunInventory.cs`, `RunInventoryRules.cs`, `RunDeathAndLoot.cs`, `RunVitals.cs`, `RunCampLoot.cs`, `HaulDuty.cs`, `RunCampEquipment.cs`, `SessionRevisions.cs` | one lookup type, a cost test | none |
| K3 | Campaign root | 4 | `RunPublication.cs`, `SessionRevisions.cs` (settle, act, movement, end-of-run gate, portal hits in `TryPublish`), `SessionOpening.cs`, `SessionPersistence.cs`, `CampCandidate.cs`, `RunCampPolicy.cs` (`Frame`), snapshot document and codec | `campaign/` aggregate, moment type, all section files with empty behaviour (not `loadout/`) | K1, K2 |
| K4 | Actor profiles, moving hostiles | 3 | `RunLocomotion.cs`, `RunVitals.cs`, `RunCombat.cs`, `SessionAuthority.cs`, `SnapshotPopulationValidation.cs`, `SnapshotHistoryValidation.cs` | `campaign/zombies/` profile | K3 |
| K5 | Belongings generator | 3 | none | `campaign/loadout/`, batch insert in `inventory/` | K1 |
| K6 | Portals as targets, destruction | 3 | `RunCombat.cs`, `RunProjectiles.cs`, `ProjectileKind.cs`, `SessionCommands.cs`, `SnapshotHistoryValidation.cs`, `RunCampTerritory.cs` | `campaign/portals/` | K4 |
| K7 | Waves and queues | 4 | none | `campaign/waves/`, spawner | K3, K4, K5 |
| K8 | Zombie movement: goals, walls, stops | 3 | `RunLocomotion.cs` | `campaign/zombies/` | K4 |
| K9 | Zombie attacks: structures, limits, bows, refill, spit | 4 | `RunCombat.cs`, `RunProjectiles.cs`, `ProjectileArrow.cs`, `SnapshotCombatRecords.cs`, `RunCampGuards.cs` | `campaign/zombies/` | K6, K8 |
| K10 | Dawn retreat, exit, row pruning | 3 | `RunCampGuards.cs`, both snapshot validators, `RunInventory.cs` | `campaign/zombies/` | K7, K9 |
| K11 | Warrior allocation and ranges | 3 | `RoleDuty.cs`, `RunCampPolicy.cs`, guard-post tests | `campaign/army/` | K3 |
| K12 | Rally: send, squad, recall, return | 4 | `RunCamp.cs` and `RunCampActions.cs` (kinds), `CampActionStatus.cs`, `CampActivityKind.cs`, `UpkeepDuty.cs`, `RunCampPolicy.cs` | `campaign/army/` | K6, K11 |
| K13 | Exploration | 2 | none | `campaign/discovery/` | K3 |
| K14 | Outcomes, Continue | 3 | `FoundationSession.cs`, `SessionCommands.cs`, `SessionAuthority.cs` | `campaign/outcome/` | K6 |
| K15 | Rows for the client | with B | `projections/` (B writes) | campaign rows | K7, K12 to K14 |
| K16 | Fixtures and host audit | 3 | the two DEBUG fixture files | campaign fixtures | K7, K9, K12, K14 |
| K17 | Coherence proof | 4, split in two | none expected | campaign coherence tests | all |

### 12.1 Order

Waves. Plans in one line touch no common file. Executors run one after another in this project (`.planning/config.json`, `use_worktrees`), so a line means "in any order":

1. K1, K2
2. K3, K5
3. K4, K11, K13
4. K6, K7, K8
5. K9, K12, K14
6. K10, K15, K16
7. K17a, K17b

- Checked by the table: K3 and K5 share nothing. K4, K11 and K13 share nothing. K6, K7 and K8 share nothing. K9, K12 and K14 share nothing. In wave 6, K15 belongs to B, and K10 and K16 share nothing.
- K7 can be tested alone: its input is the moment type of K3, so tests can hand it hits and destructions.
- K9 and K3 are the largest. If one must be split: K9 into melee and ranged.
- Writers of hub files in order: `SessionRevisions` K2 → K3. `RunLocomotion` K4 → K8. `RunCombat` and `RunProjectiles` K6 → K9 (`RunCombat` also K4 before). `SnapshotHistoryValidation` K4 → K6 → K10. `RunCampGuards` K9 → K10. `RunCampPolicy` K3 → K11 → K12. `SessionCommands` K6 → K14. `SessionAuthority` K4 → K14.
- Tests: small steps (100 to 250 ms) near the boundaries. A full day and night costs about 5 s after K2.
- `core/projections/RunActionDispatch.cs` is B's file. K12 needs its two new kinds there, so B adds them with K12.
- **The same work has another name in the other appendices. Keep one owner each** ([08-RESEARCH.md](08-RESEARCH.md) does this): K1 = C2, K15 = B2, K16 = C5 and the audit part of B13, K17 = C8. B1 also changes `SessionAuthority.cs`, so it must not run beside K4 or K14.
- Test names and case IDs say what they check, never a phase number.

### 12.2 Order against pull request #36

- Plans that touch a file it changes: K1, K3, K4, K6, K8, K9, K14 and K15. K10 meets it in the two snapshot checks, K2 in `SessionRevisions.cs` (another method).
- Free of it: K5, K7, K11, K12, K13, K16, K17.
- [08-RESEARCH-CLIENT.md](08-RESEARCH-CLIENT.md) was written without #36. [08-RESEARCH-TESTS.md](08-RESEARCH-TESTS.md) 12.1 describes its effect on data, drivers and the interface.
- Only the creator merges, so the phase cannot wait for a date. Start with K1, K2 and K5. If #36 has landed by then, merge `dev` before K3.
- If it has not, go on. Keep each edit in those files to one call into a campaign type, and merge `dev` as soon as it lands.
- K9 profits most from it (flight, ground, arcs, impacts). Schedule K9 as late as its followers allow. If #36 is still open then, build spit on today's straight flight with the `ground` box of 3.5, and leave the splash rows to K15.
- Do not merge its branch into the phase branch before the creator has accepted it. That would put its changes into this phase's review.
- After the merge, repeat the coherence tests: arrows, intents and survivors get new snapshot fields.

## 13. Open questions, with recommendation

1. **Whose warriors may join a squad?** Only those stationed on that side (R15 "ready side squad", samples in 5.3). Effect: about 15 available warriors before the first rally. Record it as a balance fact.
2. **May a squad go to a portal nobody has seen?** No. D-11 speaks of the next *known* portal, and E101 to E103 list "no known target". The reason text must not say that an unknown portal exists.
3. **When is a source free again?** At the end of the release window, not at the last spawn. This keeps the even pace between two waves. The other reading saves one spacing (15 s for 6 zombies in 90 s).
4. **What blocks a zombie, and which tower is exposed?** Completed living walls block. A tower is exposed when no such wall stands between it and the zombie.
5. **When is a portal "threatened" for its defenders?** While a living survivor is within 16 u of it (the archers' distance) or within 12 u of the defender. The sources give no number.
6. **From where do zombies shoot?** Bows and spit at nearby targets within 12 u, spit at blocking structures and the main building up to its 16 u. The spec fixes the order of attacks and the 12 u, not this.
7. **What does the session do after a defeat?** Time stops, the last state stays readable and is still sent, commands are refused, leaving works.
8. **May dead zombie rows go?** Yes, together with their emptied corpse. Otherwise snapshots and scans grow for the whole run.
9. **Ground contact for arrows too?** Not from this phase. Pull request #36 brings it for every projectile together with its own tests.
10. **Which step cost counts as done here?** Median of at most 16 ms for 300 zombies, 100 survivors and 500 corpses in a Release build. The night case is shown to be possible (8 ms without zombie decisions). The morning case took 30 ms in the prototype and needs step 5 of 8.4, so it is not proven yet. The full stress proof (REL-04) stays with Phase 10.

## 14. What was run, and what was not checked

Run:

- Scratch benchmark (its own project, compiled from the current core sources, see 8.6): today's code and the index copy built with 0 warnings and 0 errors, and the copy with both fixes ran too. The case with 100 survivors and 500 corpses by day did not finish on today's code and was stopped.
- Snapshot digests of today's code, the index and the index with both fixes: equal in all four runs.
- A script compared section 10 with `08-SPEC.md`: all 164 edges and 57 checks have exactly one row, in the same order.
- Every `file:line` reference in all sections was printed and compared with the source at `d48b9028`.
- `git diff` of the two branches of pull request #36 against this branch, core and tests only. Read, not built.

Not run: the repository's build, its tests, the game, any renderer.

Not checked:

- The prototype never ran the repository tests. Equal digests in four runs support "no behaviour change" and do not prove it.
- Cost of a Debug build, of real zombie decisions and fights, and on Linux.
- `CampBuildActions.cs`, `GatherDuty.cs` and `BuildDuty.cs` were not read in full. Section 5 assumes that they need no change `[ASSUMED]`.
- Whether 12 u, 16 u and the squad size play well. Balance stays configurable until playtests.
- The proposals in 3.6, 3.7, 5, 6 and 7 are designs. No line of them was tried in code.
