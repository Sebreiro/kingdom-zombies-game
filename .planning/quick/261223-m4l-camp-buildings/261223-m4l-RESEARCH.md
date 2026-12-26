# Quick Task 261223-m4l: Camp buildings and jobs (simulation and network half) - Research

**Researched:** 2026-12-23
**Domain:** Godot/C# camp simulation (`core`), snapshot and LAN wire (`game/foundation`)
**Confidence:** HIGH for the code facts on `dev`; MEDIUM for the design (not built or run); balance numbers are placeholders

Paths are relative to `src/godot-game/` unless they start with `.planning`, `docs` or `specs`. `P8` means the branch `origin/feature/08-zombie-campaign-and-outcomes` (tip 5468384e), read with `git show` / `git diff` only. Tags: `[VERIFIED: path:lines]` = file read in this session after the context summary, quote beside it; `[READ: path:lines]` = file read in this session before the summary, line numbers may be off by a few; `[ASSUMED]` = not verified.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

Decisions marked **(creator)** were answered by the creator on 2026-12-23 and are locked. The others are Claude's discretion and may be corrected in review.

#### Places are a population limit
- **(creator)** "Cannot be more NPC than sleeping places. So 5 NPC and player at the beginning. Guards included too in this. It is not like sleeping places it is like a population." The places of the main building and the barracks limit the whole population: survivors of every job, guards included, plus the players.
- **(creator)** Main building: 6 / 8 / 10 places at levels 1 / 2 / 3. Barracks: 10 / 20 / 30. Every number is in the configuration.
- **(creator)** A new run starts with 5 survivors and the player.
- **(creator)** Each player in the game takes one place. The place is only reserved: players play the night as today and do not go inside.
- A player is never refused. When players join, or a building with places is destroyed, and the population is above the places, nobody is removed. Recruiting is blocked until a place is free.

#### Night
- **(creator)** During the night, survivors who are not guards go to the main building or the barracks and stay inside. Each building shows how many people are inside.
- Inside means: not drawn in the world and not attackable. If the building is destroyed, everyone inside is put outside. Guards stay on duty as today. They come out at dawn.

#### Bell
- **(creator)** The main building has an option to ring a bell. All survivors who are not guards leave the buildings and defend the camp. They return when there is no threat.
- **(creator)** Weapons: each takes a free club, or a bow with arrows, from the stash on the way out and puts it back when the threat is gone. If none is left, workers use the hammer, lumberjacks the axe and the others their fists.
- Any player at the main building can ring it, at any time of day. The alarm ends by itself after a configured calm time with no hostile near the camp.

#### Sawmill
- **(creator)** Stands inside the first wall, on the right side, further right than the workshop and before the tower. The exact place is set so that the drawings fit.
- **(creator)** Three levels with 2 / 4 / 6 lumberjacks. Lumberjacks need an axe. They go inside in the morning and produce wood during the day. The work has a sound and an animation.
- **(creator)** The sawmill has its own store that holds only wood. Its size grows with the level.
- **(creator)** In the evening the lumberjacks carry the wood to the main stash.

#### Workshop
- **(creator)** Stands on a predefined place inside the first wall, right of the main building. One level, one worker (the master).
- **(creator)** It consumes wood and produces axes, hammers, bows, arrows and wooden weapons for guards.
- **(creator)** Its interface lists the products. One click adds a product to the queue.
- **(creator)** The master takes wood from the stash into the workshop and fetches more when it is used up. Work happens only during the day. Products stay in the workshop's inventory, and the master carries them to the stash at the end of the day.

#### Worker job
- **(creator)** New job Worker. Only workers build and repair. A worker takes a hammer from the stash.
- **(creator)** A new run has 10 hammers and 10 axes in the stash.
- Workers also do the clearing work. Unemployed survivors keep the idle hauling.

#### Unemployed
- **(creator)** Making someone unemployed costs nothing.

#### Gatherers
- **(creator)** Besides berries, gatherers go outside the camp and search the ground. They bring small amounts of potatoes, arrows, metal scraps and wood, so that they have work during the day when there are no berries.

### Claude's Discretion
- Morning is dawn. Evening is a configured time before nightfall, so that the carrying is done before the night.
- The stores of sawmill and workshop are simple counted stores shown in the building's panel. Goods become normal stash items when they are carried over.
- Prices, build times, health, production times, recipes, store sizes, foraging amounts and job prices: balanced by Claude and kept in the configuration.
- Barracks, sawmill and workshop are paid with money and built by workers, like walls and towers.
- Wood and metal scraps have no further use in this task than the ones named above. Potatoes are a food.
- The work is split into several plans that run one after another on one branch and one pull request.

### Deferred Ideas (OUT OF SCOPE)
None listed in CONTEXT.md. Specifics that bind the work: the spec change is amendment section **17.9**; pictures, animations and sounds are generated in the repository; Phase 8 (PR 37) edits `game/foundation/camp/cues/FoundationCampWorld.cs`, `CampArtCatalog.cs`, `FoundationCampInteraction.cs`, `CampWindowSignal.cs`, `camp/tabs/FoundationCampWindow.cs`, `RootScene.cs`, `FoundationRoot.cs`, the HUD clock and vitals, `content/text/en.json`, `expanded.json` with its hash chain, and the specification, so changes there stay small and local.
</user_constraints>

## Summary

The camp already has every mechanism this task needs: tiered structures with paid orders and worker credit (`core/camp/sites`), data-driven role work lists, a policy with override slots and duty hooks, an essentials and stash-return path for role gear, a cargo deposit helper, deterministic keyed randomness, and strict snapshot and wire validation. The task is mostly "more kinds of the same thing" plus one new camp section. The hard constraint is not the design but the enforced type limits: `RunCamp`, `CampEconomyActions` and `RunCampSupplies` are already at 20 methods, and `RunCampPolicy`, `UpkeepDuty`, `CampStructuresReader`, `CampWorldReader` and `FoundationCampProtocol` are at 19. New behavior must therefore live in new types, with one-line hooks in the existing ones.

Two findings change the obvious design. First, a player never adds a body: a joining player leases an existing survivor, and the population count already includes controlled survivors, so "each player takes one place" holds without counting leases. Second, the essentials path detects a missing hammer or axe but no code moves a non-weapon essential from the stash to the survivor, so a small tool branch in the equipment plan is required.

**Primary recommendation:** add three structure kinds on the existing site/order machinery, one new camp section `works` (alarm, sawmill store, workshop store and queue, forage counter), one survivor field `InsideId` as the single "inside" truth, five new activity kinds decided by five new duty types, and one new public wire collection `Works`; bump `FoundationProtocol.Version` to 6 and `RunSnapshotCodec.Version` to 2 in the first plan that changes either format.

## Phase 8 facts (checked read-only on P8)

| Fact from the caller | Result |
|---|---|
| `FoundationProtocol.Version` 5 on P8, 4 on dev | Confirmed. dev: `internal const int Version = 4;` `[VERIFIED: game/foundation/network/FoundationProtocol.cs:22]`; P8: `internal const int Version = 5;` (same file, :22). This task takes 6. |
| `RunSnapshotCodec.Version` 1, required `Campaign` section | Confirmed. `private const int Version = 1;` on dev `[VERIFIED: core/snapshot/RunSnapshotCodec.cs:103]` and on P8 (:106); P8 adds `public required CampaignData Campaign { get; init; }` to `RunSnapshotDocument`. |
| Cost budget of the P8 cost tests | Partly confirmed. P8 `tests/verification/CampaignCostTests.cs:518-521` asserts "at most ten times the cost target of 16 ms as processor time" for 100 survivors, 300 zombies, 500 corpses. The 11-13 ms measured figure is not in the code; see Open Questions. |
| People and Guards rows changed | Confirmed. P8 maps `TargetId` through `CampaignProjections.Target`, moves `Portals` to `CampaignProtocol`, adds `Stage` to the clock header, adds activities `Assaulting`, `AssaultReturning`, actions `camp-assault`, `camp-recall`, statuses `SquadReturning`, `SquadOut`, `NoTarget`, `NotEnoughReady` (diff of `CampProjections.cs`, `FoundationCampProtocol.cs`). |
| Warriors are placed by `core/campaign/` | Confirmed. `SideAllocation.IsWarrior` = `EligibleForControl && !IsCivilian(role)`; zombies target people, exposed towers, the first wall and the main building only (`core/campaign/zombies/ZombieTargets.cs`, `NearThreats.cs`). |

P8 does **not** touch `CampSiteOrders.cs`, `CampSiteValidation.cs`, `CampBuildActions.cs`, `CampEconomyActions.cs`, `CampJobsReader.cs`, `CampStructuresReader.cs`, `RunCampPeople.cs`, `RunCampClock.cs`, `BuildDuty.cs`, `RunSurvivor.cs` (not in `git diff --stat origin/dev...P8 -- core/camp core/population`). Put as much of this task as possible into those files and into new files.

## Architectural Responsibility Map

| Capability | Primary tier | Secondary | Rationale |
|---|---|---|---|
| Structure kinds, orders, places, jobs, shelter, alarm, production, foraging | `core` (host simulation) | - | All rules are host-authoritative and deterministic; `core` has no Godot reference. |
| New numbers | `game/content/config/*.json` read by `core/camp/definitions` | - | Creator: "All numbers should be in configs". |
| Persistence | `core/snapshot` + per-section `Capture`/`Restore`/`Validate` | - | Strict snapshot, unknown members disallowed. |
| Wire rows and validation | `core/projections` (rows) | `game/foundation/camp` (vocabularies, validators) | Values travel as IDs, numbers and enum names only (`core/projections/CampProjections.cs:22-23`). |
| Hiding inside people, counts in panels, bell button, queue UI | `game/foundation/camp` | - | Content/UI half; this half only publishes the data. |

## Recommended design (one answer per focus point)

### 1. Structure kinds

- Append `Barracks, Sawmill, Workshop` to `SiteKind` (`internal enum SiteKind { Main, Wall, Tower, Clearing }` `[VERIFIED: core/camp/sites/SiteKind.cs:3]`) and to `StructureKind` (`Main, Wall, Tower` `[VERIFIED: core/camp/definitions/StructureKind.cs:4-13]`). Enums are stored in the snapshot as numbers (no string converter in the codec options, `[VERIFIED: core/snapshot/RunSnapshotCodec.cs:104-109]`; `public required SiteKind Kind { get; init; }` in `CampStructureData.cs:6`), so append only, never insert.
- Buildings are ordinary `CampStructure` records with a non-wall `WorldDefense` row, so frame health, damage, repair, destroy and rebuild in `CampSiteOrders` work unchanged. The restore rule already allows it: `defense.IsWall == (structure.Kind == SiteKind.Wall)` `[VERIFIED: core/camp/sites/CampSiteValidation.cs:33-34]`. Buildings add no blocker and do not move the camp borders (borders come from walls).
- Places to change, all small:
  - Seeding: `RunCampSites.Authored` builds records only from `map.Walls` and `map.Towers` `[VERIFIED: core/camp/sites/RunCampSites.cs:35-44]`; add the building sites.
  - Lookup: `SiteOf` searches `map.Walls.Concat(second: map.Towers)` `[VERIFIED: core/camp/sites/RunCampSites.cs:109-115]` and `CampSiteValidation.Sited` accepts only main or a `SiteOf` hit `[VERIFIED: core/camp/sites/CampSiteValidation.cs:67-71]`; let `SiteOf` also search the building sites (P8 rewrites `SiteOf` into a loop with a private `Find`; trivial merge).
  - `KindOf` maps only Main/Wall/Tower `[VERIFIED: core/camp/sites/RunCampSites.cs:85-94]`; add three arms.
  - Per-kind highest tier: `internal const int HighestTier = 3;` `[VERIFIED: core/camp/sites/RunCampSites.cs:24]` is used in `TierOf` (`tier is < 1 or > HighestTier`, :101), in `TierRequirement` `[READ: :182-198]`, in `CampSiteValidation`, and in `CampBuildActions` (`structure.CompletedTier >= RunCampSites.HighestTier` `[VERIFIED: core/camp/actions/CampBuildActions.cs:390]`). Replace these uses with `definitions.Camp.Structures.HighestTier(kind)` (number of tier rows of the kind: 3 for all but Workshop = 1). Keep the constant as the wire maximum.
  - Build action: `structure is not { Kind: SiteKind.Wall or SiteKind.Tower }` rejects everything else `[VERIFIED: core/camp/actions/CampBuildActions.cs:33]`; the same pattern is in `BuildEligibility` `[READ: :192-206]` and `RebuildRows` `[READ: :363-379]`. Replace the pattern with one helper `Buildable(kind)` (not Main, not Clearing).
- Config: seven tier rows in `structures.json` `tiers` (`barracks-1..3`, `sawmill-1..3`, `workshop-1`). `CampStructuresReader` has hard-coded shape: `Require(condition: indexed.Count == 9, field: "tiers");`, a loop over `[StructureKind.Main, StructureKind.Wall, StructureKind.Tower]` with `tier <= 3`, and `TierId` falling back to `"tower"` `[VERIFIED: core/camp/definitions/CampStructuresReader.cs:34-49, 86-95]`. Change these three spots in place (16 rows, a kind-to-tier-count table, six names). The existing per-row checks fit the new kinds as they are: required main tier equals the tier for non-main `[READ: :120]`, `collision.rect` required for non-main `[READ: :152-171]`, rebuild price equals valuation `[READ: :173-191]`. The reader is at 19 methods: add no method there.
- Building-only numbers (places, lumberjack slots, store sizes, recipes) and building sites go through a **new** reader `CampBuildingsReader` into a new `BuildingSettings` exposed as `RunCampDefinitions.Buildings`. Do not extend `SiteMap` or `CampWorldReader`: P8 changes the `SiteMap` constructor and adds `ReadSpawn` to `CampWorldReader`, which is at 19 methods on dev and will be at 20 after the merge.
- Sites: a new array `buildings` in `map-sites.json` (`id`, `kind`, `side`, `x`, `interactionRadius`, `collisionRect`). The side must match the sign of x (`PlaceRow`, `[READ: core/camp/definitions/CampWorldReader.cs:190]`), so the barracks is `left`. Free interior ground: main reach 4 u; plants at ±10 and ±16; towers at ±21; walls at ±25 (read from `map-sites.json`). Proposal `[ASSUMED]`: workshop +6, sawmill +13, barracks -13; the content half fixes x so the drawings fit. One-line dependency: whether `structures.json` and `map-sites.json` accept new top-level keys in the content pipeline is the content researcher's subject.

### 2. Population limit by places

- A joining player takes a lease on an existing survivor: `RunSurvivor? available = Candidates().FirstOrDefault();` then a new `ControlLease`, `survivors: Survivors` unchanged `[VERIFIED: core/population/RunPopulation.cs:92-113]`. The count is `population: ordinary.Length` over `root.Population.Ordinary()` `[VERIFIED: core/camp/people/RunCampPeople.cs:158-167]`, which includes controlled survivors. So bodies = NPCs + players already, and no lease arithmetic is needed. Adding the lease count would count players twice.
- Change exactly one expression: `populationCap: root.Definitions.Camp.Opening.PopulationCap` (same lines) becomes `Math.Min(places, Opening.PopulationCap)`, where places = main places of the completed main tier + places of each completed, living barracks tier. `Admission` (`counts.Population >= counts.PopulationCap` gives `PopulationLimit`, `[VERIFIED: core/camp/actions/CampEconomyActions.cs:120-129]`), the published `Population`/`PopulationCap` scope fields `[VERIFIED: core/projections/CampProjections.cs:150-151]` and the wire status stay as they are. Nobody is removed when a barracks dies; recruiting is simply blocked.
- Start: `startingSurvivors` is fixed by the reader, `Integer(parent: root, field: "startingSurvivors", minimum: 8, maximum: 8)` `[VERIFIED: core/content/RunDefinitions.cs:279]`; change the range and set `run.json` to 6. `RunPopulation.Create` makes `definitions.SurvivorCount` bodies and leases the first to the local player `[VERIFIED: core/population/RunPopulation.cs:29-39]`, which gives "5 survivors and the player".
- Keep `recruitedSurvivorCap` 100 as the engine ceiling. Keep the fireside cap (`unassignedCapByMainTier`, `FiresideFull`) unchanged: removing it touches `jobs.json`, two readers, the scope fields and the People tab. Flagged in Open Questions because unassigning stays blocked when the fireside is full.
- The existing refusal of a join when no living uncontrolled survivor exists (`available is null` returns null, same lines) is unrelated to places and stays.

### 3. Jobs

- Roles: extend `RoleIds` `[READ: core/camp/definitions/CampJobsReader.cs:17-18]` with `worker`, `lumberjack`, `workshop-master`. The required-items rule ends in `_ => role.RequiredItems.IsEmpty` `[VERIFIED: core/camp/definitions/CampJobsReader.cs:165-173]`; add arms for the two tool roles (`worker` = hammer, `lumberjack` = axe; master none).
- Free unemployment: `price: Integer(parent: row, field: "price", minimum: 1, maximum: 10000)` `[VERIFIED: core/camp/definitions/CampJobsReader.cs:187]` becomes `minimum: 0`. `RunCampPayment.Funds` returns `InvalidAction` for `price < 1` `[VERIFIED: core/camp/RunCampPayment.cs:31-36]` and `Charge` goes through it `[VERIFIED: :54-77]`; add `if (price == 0) return prepared;` at the top of `Charge` (no payment event). The wire already allows price 0 (`OptionalInteger(...) is < 0` is the only rejection, `[VERIFIED: game/foundation/camp/FoundationCampProtocol.cs:150]`).
- Only workers build: `RequireText(parent: value, field: "workerRole", expected: "unassigned");` `[VERIFIED: core/camp/definitions/CampJobsReader.cs:216]` becomes `"worker"`; `structures.json construction.workerRole` is cross-checked against it `[VERIFIED: core/camp/definitions/CampStructuresReader.cs:200-202]`. Two code spots test the initial role and must test `Jobs.Work.WorkerRole` instead: `BuildDuty.Worker` (`survivor.Role == definitions.InitialRole`, `[VERIFIED: core/camp/duty/BuildDuty.cs:123-128]`) and `RunCampSites.Contributors` (`[VERIFIED: core/camp/sites/RunCampSites.cs:243-244]`).
- `UpkeepDuty.Waits` reuses `BuildDuty.Worker` to mean "an unemployed survivor at the fire leaves stash gear alone" `[VERIFIED: core/camp/duty/UpkeepDuty.cs:168-176]`; inline the initial-role comparison there so the two meanings split. Role work lists: `unassigned` keeps `idle-hauling` only; `worker` gets `construction, repair, clearing, idle-hauling`. The `Duties` gate for `BuildDuty.Fireside` is `Works(..., "construction")` `[VERIFIED: core/camp/RunCampPolicy.cs:274-278]`; gate it on `idle-hauling` so both unemployed and idle workers wait at the fire.
- Tools: a required item that is not a combat weapon "forms its own group" and is reported missing `[VERIFIED: core/camp/duty/RoleEssentials.cs:36-47, 56-70]`, the survivor waits or starts a `CollectingEquipment` trip, but the plan moves hand items only for bow or melee roles: `RunCampEquipment.Hands` returns `[]` otherwise `[VERIFIED: core/camp/RunCampEquipment.cs:86-100]`, and `Equip` executes only that plan `[VERIFIED: core/camp/duty/UpkeepDuty.cs:322-362]`. **Add a third branch `ToolHand`** in `RunCampEquipment` (14 methods, room): for a role whose required items are neither a bow set nor all in the melee preference, plan one `EquipmentChange` that puts the best usable required item (condition, then ID) into a hand when none is carried. Do not add tools to `meleePreference`: `MeleeHands` would then give workers clubs and warriors hammers.
- Return of tools on a job change is free: `RoleDuty.Obsolete` lists carried items that are "some configured role's required item but not one of its current role's" `[VERIFIED: core/camp/duty/RoleDuty.cs:158-175]` and the pending-change flow deposits them.
- Vacancies: lumberjacks at most the slots of the completed living sawmill tier, one master while the workshop stands. `CampEconomyActions` is at 20 methods; put the check in a new type (`CampJobLimits.Vacancy`) called from the existing `TargetStatus` `[VERIFIED: core/camp/actions/CampEconomyActions.cs:205-220]`, with a new status `JobFull`. A lumberjack whose sawmill is gone keeps the job and falls through to idle hauling.

### 4. Inside a building

- One truth: a new property `RunSurvivor.InsideId` (string?, the structure ID). `RunSurvivor` is a record of init properties, `Hostile` being the last one `[VERIFIED: core/population/RunSurvivor.cs:19-58]`; P8 does not change this file. Reason for a survivor field rather than "derive from the activity": the hostile target filters have only the population at hand and run in the hottest loops (300 zombies on P8), and `CampPeopleState.ActivityOf` is a linear scan.
- "Not attackable" = `InsideId is null` added to the hostile target predicates. On dev there are two: `population.Survivors.Where(predicate: target => target.Health > 0 && target.Hostile != attacker.Hostile)` `[VERIFIED: core/combat/RunCombat.cs:218]` and `if (target.Health > 0 && target.Hostile != arrow.Hostile` `[VERIFIED: core/combat/RunProjectiles.cs:250]`. At the merge with P8 the same filter goes into `NearThreats` (`_people`), `RunCombat.StrikeAt` (P8 :93-94), `PickTarget` (P8 :393) and `RunProjectiles` (P8 :212, :294).
- "Not drawn" = leave inside survivors out of the public `Actors` rows: `Actors = root.Population.Survivors.Where(predicate: actor => actor.Health > 0)` `[VERIFIED: core/projections/RunProjections.cs:57-58]`. Client readers already tolerate a People row without an actor (`CampOrderReader.Actor` returns null, `[VERIFIED: game/foundation/camp/CampOrderReader.cs:98-110]`). This also removes inside people from NPC inventory targets, which is wanted. People rows stay, so the roster still lists them.
- Policy: `RunCampPolicy.Decide` already skips leased survivors `[VERIFIED: core/camp/RunCampPolicy.cs:47-52]`. Inside survivors must skip the override slots too (otherwise `EscapeSlot` makes a sleeper flee); see point 5 for the hook.
- Invariants for `Validate` and `Reconcile` of the new section: `InsideId` set implies living, not hostile, not leased, activity `Sheltering` or `Sawing` at Stage 1 with the same `TargetId`, and the structure completed and living. `Reconcile` clears `InsideId` (and sets Idle) when the structure is destroyed or the survivor becomes leased (a dead player's succession can pick a sleeper).
- Count per building: `Population.Survivors.Count(InsideId == id)`, published in the `Works` row (point 10).

### 5. Night shelter and bell

- New activity kinds (append to `CampActivityKind`): `Sheltering` (Stage 0 walk, 1 inside), `Mustering` (walk to the stash to arm). Add both to `CampPeopleValidation.MaximumStage` `[VERIFIED: core/camp/people/CampPeopleValidation.cs:125-134]` and to the wire vocabulary.
- "Not guards" = `RunCampSafety.IsCivilian` (role work lacks `defend`, `[READ: core/camp/RunCampSafety.cs:20-24]`); P8's `SideAllocation.IsWarrior` is the exact complement.
- Hook: `RunCampPolicy` is at 19 methods (and about 470 lines after P8), so add no method. In `DecideOne`, before the override loop `[VERIFIED: core/camp/RunCampPolicy.cs:195-211]`, insert one call: `if (ShelterDuty.Early(context, survivor, activity) is { } outcome) return Apply(...)`. `Early` handles (a) an inside survivor: stay, or leave at dawn / alarm / destroyed building; (b) an active alarm for a civilian (below). Start of the night walk is an ordinary first hook in `Duties` (`ShelterDuty.Decide`, claims Idle civilians at night). The existing `NightfallSlot` keeps bringing exterior civilians home first `[VERIFIED: core/camp/RunCampPolicy.cs:350-377]`.
- Building choice: nearest of main and completed living barracks with a free place (places minus survivors already heading there or inside); when all are full, the main building takes the overflow so nobody sleeps outside. Decided once per survivor per night and stored in `TargetId`.
- Alarm state in the new section: `RungAt` (long?) and `QuietSince` (long?). Section `Advance`: while active, a hostile within the configured distance of the camp borders clears `QuietSince`, otherwise it is set once; after the configured calm time the alarm ends with event `AlarmEnded`. `world.Hostiles` and `CampBorders` are the inputs `[VERIFIED: core/world/RunWorld.cs:45-48, 90-95]`.
- Action `camp-bell`: actor at the main building (`CampEconomyActions.AtMainBuilding`), no price, status `AlarmActive` while ringing, event `AlarmRung`. New kinds go into `RunCamp.ActionKinds` `[VERIFIED: core/camp/RunCamp.cs:25-29]`, the dispatch pattern `[VERIFIED: core/projections/RunActionDispatch.cs:46-47]` and `RunCampActions.Dispatch`/`Eligibilities`.
- Fighting reuses `Defending`: the action phase strikes for every unleased `Defending` survivor "with its real equipment or fists" `[VERIFIED: core/camp/CampActionPhase.cs:24-41]`, `Apply` does not gate `Defending` `[VERIFIED: core/camp/RunCampPolicy.cs:135-136]`, and `UpkeepDuty.Arm` falls back to "a usable carried melee weapon or fists" `[VERIFIED: core/camp/duty/UpkeepDuty.cs:206-232]` through `RunCombatRefill.Fallback`, whose replacement ranks "melee preference index, unlisted after listed" `[VERIFIED: core/combat/RunCombatRefill.cs:190-196]`. So "workers use the hammer, lumberjacks the axe, others fists" needs no rule code, provided hammer and axe get melee attack rules. One-line dependency for the content half: `combat.json` attacks plus the fixed weapon list in `CombatDefinitionsReader.ReadWeapons` (`[VERIFIED: core/content/CombatDefinitionsReader.cs:63-64]`).
- Borrowing: `AlarmDuty.Act` (action phase), for a `Mustering` survivor at the stash: move the best usable stash item of `Equipment.MeleePreference` into a hand (same move as `Fallback`, :228-234), else a stash bow plus a configured number of arrows through `RunCampSupplies.Withdraw`; then the record becomes `Defending`. A civilian that already carries a usable weapon skips the trip.
- Putting back: when the alarm ends, mark every civilian with `RunCampPeople.WithJobChange` `[VERIFIED: core/camp/actions/CampEconomyActions.cs:72]`. `RoleDuty.Decide` then sees `Changing(...) && Owes(...)` and runs the existing Returning/Depositing flow `[VERIFIED: core/camp/duty/RoleDuty.cs:41-46, 179-185]`; a borrowed club, bow or arrow stack is "obsolete" for a civilian role, the worker's own hammer is not. Every record the alarm writes must carry the old `Cargo` forward and release reservations, as `Apply` does (:141-143).

### 6. Day segments

- Morning = `!Night`. Evening = `!Night && PhaseEndsAt - now <= eveningLead`. `PhaseEndsAt` is already in the clock state and header (`clock.PhaseEndsAt`, `[VERIFIED: core/projections/CampProjections.cs:29-36]`). New field `eveningLeadSeconds` in `time.json`, read in `RunCampDefinitions.ReadTime` `[VERIFIED: core/camp/definitions/RunCampDefinitions.cs:55-70]` into `TimeSettings`, required to be below `daylightSeconds` (600 today). Add one method `RunCampClock.Evening` (18 methods today; P8 does not touch the file).
- Production credit counts daylight only, by iterating `RunCampClock.Segments(state, interval)` like the plant collection does `[READ: core/camp/resources/CampPlantResources.cs:102-118]`, so a step that crosses dawn or nightfall is exact.

### 7. Sawmill

- Kind `Sawing` (Stage 0 walk, Stage 1 inside with `InsideId` = sawmill). `SawDuty.Decide`, hooked in `Duties` behind `Works(..., "saw-wood")`: by day, not evening, sawmill completed and living, axe carried (the essentials path waits otherwise), store not full: go in.
- Store in the new section: `Wood` (int) and `Work` (decimal ms). Section `Advance`: work += inside lumberjacks times daylight ms; each `secondsPerWood` gives one wood until the store size of the tier; a full store stops the credit.
- Evening carry with real items: in building reach, mint up to `carryPerTrip` wood into carried storage as cargo with `RunStash.PlaceNewCarried(... topUp: cargo)` `[VERIFIED: core/inventory/RunStash.cs:185-218]`, reduce the store, walk to the stash as the existing kind `Delivering`, and deposit with `RunCampPolicy.Deposit` `[VERIFIED: core/camp/RunCampPolicy.cs:81-118]`; repeat until the store is empty or night. Real cargo reuses job-change deposit, death loot and restore rules; a counted "load in transit" would need new state and new rules for death and restore.
- Sound and animation are content; the client can drive them from the `Works` row (`Workers > 0` by day).

### 8. Workshop

- Section state: `Wood`, `Queue` (product IDs, bounded by `queueLimit`), `Work`, `Products` (definition ID and quantity).
- Action `camp-craft` with strict request `{ Site, Product }` (the camp parser disallows unmapped members, `[READ: core/camp/actions/RunCampActions.cs]`): actor in reach of the completed living workshop (`RunCampSites.InReach`), product in the recipe table, queue not full (new status `QueueFull`). One eligibility row per product (`Kind` `camp-craft`, `TargetId` = product ID, `Price` null); pairs stay unique as the validator requires `[VERIFIED: game/foundation/camp/FoundationCampProtocol.cs:144-154]`.
- Kind `Crafting` (Stage 0 to the stash for wood, 1 back with cargo, 2 working at the workshop). `CraftDuty`: fetch with `RunCampSupplies.Withdraw` `[READ: core/camp/RunCampSupplies.cs:154]`, unload by removing the cargo stacks with `RunStash.TakeInIdOrder` `[VERIFIED: core/inventory/RunStash.cs:124-143]` and raising `Wood`; section `Advance` credits work only while the master is `Crafting` Stage 2 in reach by day; a finished recipe lowers `Wood`, raises `Products` and removes the queue head. Evening: products leave as cargo exactly like the sawmill wood. The master works standing at the workshop, visible and under the ordinary civilian rules (no `InsideId`).
- `RunCampSupplies` is at 20 methods: call its existing helpers, add none.

### 9. Foraging

- Kind `Foraging` (Stage 0 walk, 1 search). Role work entry `forage` on `gatherer`; hook after `GatherDuty` in `Duties`. `GatherDuty` already returns null for an Idle gatherer with no open plant and delivers cargo first `[VERIFIED: core/camp/duty/GatherDuty.cs:105-124]`, so `ForageDuty` only claims the Idle gap by day and the delivery leg is the existing one.
- Spot: outside the nearer camp border at a drawn distance inside a configured range, accepted only when `RunCampSafety.Permit` returns null (Night, Route, Danger in that order, `[VERIFIED: core/camp/RunCampSafety.cs:111-124]`). Trip rows in the section: `(SurvivorId, X, Work)`.
- Find: after `searchSeconds` of daylight credit, one draw picks nothing or one table row (potato, arrows, scrap, wood with a small quantity range), minted with `PlaceNewCarried` into the cargo.
- Randomness: a keyed short stream, one per draw: seed = FNV-1a of `"camp.forage:" + sessionKey` mixed with a persisted counter, `new ReplayRandom(seed, ReplayRandom.PinnedRuntimeContract, drawPosition: 0)` (`internal ReplayRandom(int seed, string runtimeContract, long drawPosition)`, `[VERIFIED: core/ReplayRandom.cs:25-35]`). Do not share the wildlife stream (`WildlifeSeed`, `WildlifeDraw`, `[VERIFIED: core/camp/resources/CampWildlifeResources.cs:327-329]`), and do not replay a long stream: the constructor replays every earlier draw. Survivors are decided in ordinal ID order, which fixes the draw order. P8's `SpawnRandom.For` is the same pattern but does not exist on dev; write a local helper and unify after the merge.

### 10. State, snapshot and wire

- New section `CampWorksState` in a new folder `core/camp/works/` (namespace `KingdomZombies.Core.Camp.Works`; no type may be named `Works`): alarm, sawmill stores, workshop, forage rows, forage seed and counter. It needs `Initial`, `Advance`, `Reconcile`, `Capture`, `Restore`, `Validate` and must be threaded through `RunCamp` and `CampData` (`public required` members, `[VERIFIED: core/camp/CampData.cs:10-19]`).
- **`RunCamp` is at exactly 20 methods** (`Initial, Advance, Reconcile, Capture, Restore, Validate, Require, ValidId, ValidX, IntentFor, WithEvent, WithClock, WithTerritory, WithSites, WithPeople, WithResources, WithGuards`, the constructor, `WithEvents`, `Copy`; `[VERIFIED: core/camp/RunCamp.cs:40-227]`). A `WithWorks` method is the 21st. Free one slot by folding the private `WithEvents` (:221, single caller at :58) into `Copy` as an optional `events` parameter.
- Section order in `RunCamp.Advance` `[VERIFIED: core/camp/RunCamp.cs:52-69]`: after `CampSiteOrders.Advance` (destroyed buildings known) and before `RunCampPeople.Advance` (decisions).
- Snapshot: `RunSnapshotCodec.Version` 1 becomes 2 (new required section, new survivor member, new enum numbers). Appended enum members collide numerically with P8's appended members, so whichever branch merges second re-appends after the other and regenerates saved fixtures.
- Wire (protocol 6), all in `FoundationCampProtocol` vocabularies `[VERIFIED: game/foundation/camp/FoundationCampProtocol.cs:19-69]`:

| Table | Add |
|---|---|
| `Collections` | `Works` |
| `SiteKinds` | `Barracks`, `Sawmill`, `Workshop` |
| `ActionKinds` | `camp-bell`, `camp-craft` |
| `Activities` | `Sheltering`, `Mustering`, `Sawing`, `Crafting`, `Foraging` |
| `EventKinds` | `AlarmRung`, `AlarmEnded` |
| `Statuses` | `JobFull`, `AlarmActive`, `QueueFull` |

- `Works` rows (one per main, barracks, sawmill, workshop): `Id, Inside, Places, Workers, WorkerLimit, Wood, WoodLimit, Queue, Products`, null where a field does not apply. Validate them in a new sibling type `CampWorksProtocol` called from one new `case "Works":` in `ValidateRow`; `FoundationCampProtocol` is at 19 methods and P8 routes its `default:` arm to `CampaignProtocol.ValidateRow`. Also add `Works` to the public body in `RunProjections.Public` `[VERIFIED: core/projections/RunProjections.cs:82-88]` and to the body shape list `[VERIFIED: game/foundation/network/FoundationProtocol.cs:48]`.
- No alarm flag on the wire: the `camp-bell` eligibility row carries `AlarmActive`, and the two events drive sound. Do not add it to the clock header; P8 adds `Stage` there.
- Site rows need no new field; `ValidateSite` already accepts tiers 0 to 3 `[VERIFIED: game/foundation/camp/FoundationCampProtocol.cs:171]`. `PopulationCap` in the private scope now means places.

### 11. Cost

- Night gets cheaper: sleepers leave `DecideOne` at the first check instead of running four override slots and seven duty hooks.
- New per-step work: alarm check O(hostiles) once; store credit O(buildings + lumberjacks); shelter choice O(population) once per survivor per night (at most 100 x 100 at nightfall); forage O(foragers). The target filter is one field read.
- Wire: at most 4 `Works` rows; the limits are 32768 bytes per frame and 4096 view rows `[VERIFIED: game/foundation/network/FoundationProtocol.cs:21-24]`.
- Avoid: `ActivityOf` inside target loops; per-step LINQ over all inventory items for stash stock (P8 adds `inventory.InStash` and a `HaulBoard` for this reason); a new field on `CampPolicyContext` (P8 changes it).

### 12. Code rules that bite

Rules: 500 lines and 20 methods per type, 15 fields, no `partial`, nested types private, named arguments, folder = one lowercase word that is not a type name, namespace = folder path (`tools/code-rules/docs/README.md`, `.editorconfig:144-162`, `docs/architecture/repository-layout.md:17-27`, read before the summary). Counts below are by a line-pattern script on dev, not by the analyzer.

| Type | Lines | Methods | Consequence |
|---|---|---|---|
| `core/camp/RunCamp.cs` | 244 | 20 | Free a slot before adding `WithWorks` (point 10). |
| `core/camp/actions/CampEconomyActions.cs` | 390 | 20 | No new method; vacancy rule in a new type. |
| `core/camp/RunCampSupplies.cs` | 275 | 20 | No new method. |
| `core/camp/RunCampPolicy.cs` | 443 | 19 | Hooks only; about 470 lines after P8. |
| `core/camp/duty/UpkeepDuty.cs` | 452 | 19 | Edit `Waits` in place only. |
| `core/camp/definitions/CampStructuresReader.cs` | 403 | 19 | Edit in place; new numbers in a new reader. |
| `core/camp/definitions/CampWorldReader.cs` | 367 | 19 | Leave alone (20 after P8). |
| `game/foundation/camp/FoundationCampProtocol.cs` | 303 | 19 | Vocabulary entries and one `case` only. |
| `core/camp/sites/RunCampSites.cs` | 283 | 18 | 19 after P8; at most one new method. |
| `core/camp/clock/RunCampClock.cs` | 302 | 18 | Room for `Evening`. |
| `core/projections/RunActionDispatch.cs` | 385 | 18 | Extend the kind pattern only. |
| `core/camp/actions/CampBuildActions.cs` | 446 | 16 | 54 lines left. |
| `core/camp/people/RunCampPeople.cs` | 218 | 17 | Edit `Counts` in place. |

New folder: `core/camp/works/` only. New duty types go into `core/camp/duty/`, actions into `core/camp/actions/`, readers into `core/camp/definitions/`.

### 13. Plan split (sequential, one branch, build after each, tests once at the end)

| # | Plan | Main files | Depends on |
|---|---|---|---|
| 1 | Definitions: config blocks and readers (`CampBuildingsReader`, roles, price 0, `workerRole`, `eveningLeadSeconds`, start values), no behavior | `core/camp/definitions/*`, `core/content/RunDefinitions.cs`, config JSON | Content half: items (wood, scrap, potato, hammer, axe, wooden weapons), spec 17.9, data cases |
| 2 | Structure kinds on the site machinery; protocol 6; snapshot 2 | `core/camp/sites/*`, `CampBuildActions.cs`, `SessionOpening.cs`, wire vocabularies | 1 |
| 3 | Jobs and places: worker split, tool hand, free unemployment, vacancies, places as cap | `BuildDuty.cs`, `RunCampSites.cs`, `RunCampEquipment.cs`, `RunCampPayment.cs`, `RunCampPeople.cs`, new `CampJobLimits` | 1, 2 |
| 4 | Section `works`, `InsideId`, night shelter, target filters, `Works` rows | `core/camp/works/*`, `RunCamp.cs`, `RunSurvivor.cs`, snapshot records, `ShelterDuty`, projections | 2, 3 |
| 5 | Bell: action, alarm state, muster, borrow, return | `AlarmDuty`, `CampWorkActions`, dispatch | 4 |
| 6 | Sawmill: `SawDuty`, store credit, evening carry | `core/camp/works/*`, `SawDuty` | 4 |
| 7 | Workshop: `camp-craft`, queue, `CraftDuty`, products | `core/camp/works/*`, `CraftDuty` | 6 (shares carry code) |
| 8 | Foraging: `ForageDuty`, keyed random, finds | `ForageDuty`, `core/camp/works/*` | 4 |
| 9+ | Client: hide, counts, bell button, workshop panel, art, sound, text | `game/foundation/camp/*` | Content half |

Plans 5 to 8 are independent of each other after 4 but edit the same section files, so run them in order.

## Don't Hand-Roll

| Problem | Use instead |
|---|---|
| Construction, damage, repair, rebuild of the new buildings | `CampSiteOrders` and `CampBuildActions` with the new kinds |
| Returning borrowed or obsolete gear | `RunCampPeople.WithJobChange` + the `RoleDuty` Returning/Depositing flow |
| Unarmed and tool fallback in a fight | `Defending` + `UpkeepDuty.Arm` / `RunCombatRefill.Fallback` |
| Carrying goods to the stash | cargo items + `RunCampPolicy.Deposit` |
| Stash to survivor withdrawal | `RunCampSupplies.Withdraw`, `RunStash.TakeInIdOrder`, `RunStash.PlaceNewCarried` |
| Daylight-only credit across a phase boundary | `RunCampClock.Segments` |
| Random finds | `ReplayRandom` keyed short stream with a persisted counter |
| Route and danger checks for outside work | `RunCampSafety.Permit` |

## Common Pitfalls

1. **Tools in the melee preference.** Workers take clubs and warriors take hammers. Keep tools out of `meleePreference`; give them attack rules only.
2. **Sleeper flees.** If the inside check sits in `Duties`, `EscapeSlot` runs first and turns a sleeper with a hostile within 12 u into `Fleeing`. The check must be before the override loop.
3. **Leased sleeper.** A dead player's succession may take control of an inside survivor; `Reconcile` must clear `InsideId`, otherwise the player is invisible and untouchable.
4. **Enum numbers.** Snapshot enums are numbers and both branches append; the second merge must re-append and raise or keep the bumped snapshot version.
5. **Wire vocabulary lag.** A new enum name that is not yet in `FoundationCampProtocol` fails every frame with `WIRE_CAMP_NAME` `[VERIFIED: game/foundation/camp/FoundationCampProtocol.cs:254-260]`. Add the name in the same plan that adds the enum member.
6. **Cargo lost on an interrupt.** Bell, nightfall and shelter records must carry `activity.Cargo` forward; the deposit flows key on it.
7. **Fixed config shapes.** `indexed.Count == 9`, the exact role-ID set, `workerRole`, `startingSurvivors` 8..8 are equality checks; each config edit needs its reader edit in the same plan or the game does not load.
8. **Method limit by accident.** A convenience method on `RunCamp`, `CampEconomyActions` or `RunCampSupplies` breaks the build (SCR0013).
9. **`UnassignedPriority` name.** `BuildDuty.Rank` uses this list for the paid work order; it now ranks the worker's tasks. Keep the key, do not rename it in this task.

## Project Constraints (from AGENTS.md)

- Follow the phase branch and pull request rules, the workspace cleanup rules, and the code rules in `docs/code/README.md` (errors, no suppressions exist).
- Architecture boundaries in `docs/architecture/`: `core` stays free of Godot; values cross to the game as IDs, numbers and enum names.
- Spec changes are dated amendments (17.9 for this task); exclusions BUILD-01 ("without producing a wood resource") and NPC-07 ("Unassigned workers alone ... perform shared paid construction") in `.planning/REQUIREMENTS.md:173, 180` are amended by the content half.
- Session memory: build after each plan, full test run once at the final review; one game-test run per worktree at a time; git commands run alone.

## Validation Architecture

| Property | Value |
|---|---|
| Framework | xUnit with Shouldly in `tests/verification` (45 `Camp*Tests.cs` files; `[Trait("Tier", "1")]`) |
| Runner | `node src/godot-game/tools/game-tests/check.cjs` (catalog `basic.pure`), `node src/godot-game/tools/verification/check.cjs --group <name>` (`tools/README.md:9-10, 36-37`) |
| Quick run | strict build of the solution after each plan (project rule: tests at the end) |
| Full run | the selected catalog once at the final review, see `docs/workflow/local-testing.md` |

| Behavior | Test type | Suggested file (new unless noted) |
|---|---|---|
| New kinds build, upgrade, repair, rebuild; workshop stops at tier 1 | unit (Tier 1) | `CampBuildingTests.cs` |
| Places cap recruiting; nobody removed when a barracks dies | unit | `CampRecruitTests.cs` (existing), `CampPopulationTests.cs` (existing) |
| Worker-only building, hammer pickup and return, free unemployment, vacancies | unit | `CampWorkerTests.cs`, `CampRoleChangeTests.cs` (existing) |
| Night shelter, inside not targeted, dawn exit, destroyed building | unit | `CampShelterTests.cs` |
| Bell: muster, borrow, fallback, calm end, return | unit | `CampAlarmTests.cs` |
| Sawmill credit and evening carry; workshop queue and products; forage determinism | unit | `CampSawmillTests.cs`, `CampWorkshopTests.cs`, `CampForageTests.cs` |
| Snapshot round trip with the new section; wire rows and vocabularies | unit | `CampWireTests.cs`, `CampConvergenceTests.cs` (existing) |

Wave 0 gaps: the eight new test files above. The inventory of existing tests that break (start count 8, role set, 9 tier rows, protocol 4) belongs to the content researcher.

## Security Domain

Host-authoritative LAN game; no accounts, no cryptography. Only V5 (input validation) applies: both new actions parse a strict request (unmapped members disallowed), check reach and current state on the host, and never trust a client price or product; the new collection gets a shape and domain validator like the others. Threat: a tampering guest spams `camp-craft`; the queue limit and the reach check bound it.

## Assumptions Log

| # | Claim | Section | Risk if wrong |
|---|---|---|---|
| A1 | `structures.json` and `map-sites.json` may take new top-level keys without breaking content checks | 1 | A new config file with its own obligation ID is needed instead |
| A2 | Site x values +6, +13, -13 leave room for the drawings | 1 | Sites move; no code impact |
| A3 | NPC carried storage can hold wood and products (item footprints) | 7, 8 | Carriers stall; a counted load in transit is needed |
| A4 | A `Works` row may hold small arrays (`Queue`, `Products`) under the frame partitioning | 10 | Queue and products move to the private scope header or to flat fields |
| A5 | Hammer and axe get melee attack rules from the content half | 5 | Tool fallback becomes fists, against a locked decision |
| A6 | Auto-properties do not count toward the 15-field limit (inferred: `RunSurvivor` has more than 15 and builds) | 4 | `InsideId` must live elsewhere |
| A7 | The method counts in point 12 match the analyzer (line-pattern script, not SCR0013 itself) | 12 | One slot more or less in the listed types |
| A8 | Lumberjacks inside the sawmill by day follow the same "inside" rule as sleepers; the master stays visible | 7, 8 | Different hiding rule for one building |
| A9 | All balance numbers (store sizes, times, recipes, forage table, calm time) | all | Tuning only |

## Open Questions

1. **What can destroy the new buildings?** On P8 zombies target only people, exposed towers, walls and the main building; hostile arrows hit any living defense (`RunProjectiles.cs:274-279` on dev). Recommendation: leave zombie targeting alone in this task; note it for Phase 8.
2. **Who adds the `InsideId` filter to P8's target code?** It can only be written at the merge. Recommendation: list the five P8 sites (point 4) in the merge checklist of whichever branch lands second.
3. **Fireside cap.** Kept unchanged, so unassigning is still refused with `FiresideFull` when 8/12/16 unemployed exist. Is that acceptable next to "making someone unemployed costs nothing"?
4. **`retreatInvulnerability: false`** is a required flag in `jobs.json` safety (`core/camp/definitions/CampJobsReader.cs:204`). Sleeping inside is a form of it; the spec amendment (content half) must say so.
5. **The 11-13 ms step cost** quoted by the Phase 8 session is not in the code; only the 16 ms target and the 10x processor-time guard are. Measure after the merge, not in this task.
6. **Bell at night with players away, re-ring during an alarm:** recommended as "refused with `AlarmActive`"; a re-ring that resets the calm timer is the close alternative.
7. **Not re-read after the summary:** `TierRequirement`, `BuildEligibility`, `RebuildRows`, `CampPlantResources.AdvanceGathering`, `RunCampSupplies.Withdraw` signature, the survivor snapshot record name in `core/snapshot`. Line numbers tagged `[READ]` should be confirmed by the planner.

## Sources

- Primary: the files cited above in the worktree (branch `feature/261223-m4l-camp-buildings`, base da159fd9), and `git show` / `git diff origin/dev...origin/feature/08-zombie-campaign-and-outcomes` for P8.
- Config read with `node -e`: `combat.json`, `map-sites.json`, `structures.json`, `time.json`, `.planning/config.json`.
- No web or library sources; no packages are installed, so there is no package audit and no environment audit.

## Metadata

- Code facts: HIGH where tagged `[VERIFIED]`, MEDIUM where tagged `[READ]`.
- Design: MEDIUM. Nothing was built or run, as instructed; the method counts and the tool-pickup gap are the two findings most worth a second look at plan time.
- Research date: 2026-12-23. Valid until Phase 8 (PR 37) merges into `dev`; recheck the P8 table and point 12 then.
