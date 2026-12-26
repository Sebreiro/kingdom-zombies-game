# Phase 8 plan outline

This page fixes everything that two plans could disagree about. The authors of `08-01-PLAN.md` to `08-42-PLAN.md` work in parallel from it. The detail of each piece is in the research; it is not repeated here.

Inputs, strongest first: [08-SPEC.md](08-SPEC.md), [08-CONTEXT.md](08-CONTEXT.md), [08-DECISIONS.md](08-DECISIONS.md) (U-01 to U-49 and later entries), [08-UI-SPEC.md](08-UI-SPEC.md), [08-RESEARCH.md](08-RESEARCH.md) with its [core](08-RESEARCH-CORE.md), [client](08-RESEARCH-CLIENT.md) and [test](08-RESEARCH-TESTS.md) appendices, [08-PATTERNS.md](08-PATTERNS.md), [08-VALIDATION.md](08-VALIDATION.md).

**Phase story.** **As a** solo or LAN player, **I want to** defend the camp against the full zombie campaign and destroy the six portals myself or with paid warrior squads, **so that** the run ends in a clear shared victory, continued play or defeat.

The ROADMAP goal is not written as a story. This one restates it and adds nothing. Every plan puts it at the top of its objective.

**Shape: 44 plans in 20 waves.** 42 have the numbers of the research; 08-43 was added after 08-01 missed the morning target and runs right after it (U-26). 08-44 was added after 08-23 missed the target with real zombies (U-45). It runs right after 08-23 and before 08-13, 08-24 and all other client plans; its wave 10 follows only from the dependency. The two pairs that could merge stay apart:

- 38 with 39 would be nine scenario rows in one plan. In Phase 7 the plan with the most rows was the worst one.
- 25 with 26 would be seven pieces of work and two test classes.

Executors run one after another in this project. Plans of one wave can run in any order.

## Paths

| Short | Path |
| --- | --- |
| `core/` | `src/godot-game/core/` |
| `F/` | `src/godot-game/game/foundation/` |
| `D/` | `src/godot-game/game/content/` |
| `V/` | `src/godot-game/tests/verification/` |
| `S/` | `src/godot-game/tests/scenarios/` |
| `T/` | `src/godot-game/tools/` |
| `P8/` | `.planning/phases/08-zombie-campaign-and-outcomes/` |

A plan writes full paths in its front matter.

## 1. Plans

- **Requirements:** "Owns" names the plan that closes the requirement. "Helps" names requirements that the plan only supports. The front matter field `requirements` lists both.
- **Acceptance:** a check can appear in several plans. The first plan proves the rule in Tier 1, later ones prove its view or its scenario.
- **Edges:** each edge has exactly one owner. The owner writes the test `Phase08_E###_...` and lifts the edge into `must_haves.truths`.

| Plan ID | Objective | Wave | Depends On | Requirements | Acceptance | Edges |
| --- | --- | --- | --- | --- | --- | --- |
| 08-01 | **Step cost.** Item index in the inventory; rest and reservation fixes; shared haul choices; cost test for one night and one morning (U-09) | 1 | — | Helps ZOMB-07 | AC-28 | — |
| 08-02 | **Inspection rows.** Driver for the 11 hand-off rows of key 8, its self-tests, activation, catalog tests | 1 | — | Helps WORLD-01, ZOMB-01 | AC-57 | — |
| 08-03 | **Campaign data and specification.** Amendment of the game specification, assets note, REQUIREMENTS, ROADMAP; tables without caps, warnings and "every portal"; map key M; both gate scripts; documentation of DT-15 moved so that the file fits the limit; hash chain and bindings (U-10) | 2 | 08-01 | Helps ZOMB-03, ZOMB-04, ZOMB-06, WORLD-03, ARMY-02 | AC-17, AC-18 | — |
| 08-43 | **Cheaper camp questions.** Fit question of the gatherers without a new inventory, stash items from the index, a cost check that does not depend on other programs (U-26) | 2 | 08-01 | Helps ZOMB-07 | AC-28 | — |
| 08-04 | **Load the campaign tables.** Typed readers for DT-12 to DT-15 and the unread campaign fields; refusal of the retired values; errors with file, field, value and reason | 3 | 08-03 | Owns ZOMB-03 | AC-17, AC-18 | E051-E053, E055, E056 |
| 08-05 | **Campaign text.** All new strings of the UI contract; plural forms for `campaign.` IDs; new placeholder types; generated content and bindings; count of required texts (U-18) | 3 | 08-03 | Helps ARMY-02, RUN-05, RUN-06, WORLD-03 | AC-52, AC-53 | E147 |
| 08-06 | **Campaign root.** Aggregate with all sections, moment and frame types, every call place with empty rules, snapshot section with its checks; clock markers and stage; end-of-run gate; a paid action keeps the campaign | 4 | 08-01, 08-04, 08-43 | Owns WORLD-03 | AC-06, AC-07 | E016-E022 |
| 08-07 | **Belongings.** Pure generator with guarantees and the load check; one short random stream per zombie; batch insert into the inventory | 4 | 08-01, 08-04, 08-43 | Owns ZOMB-02 | AC-11, AC-12 | E030-E035 |
| 08-08 | **Wire format.** One cached public world per revision; `Hostiles` and `Bodies` chunks; send by size, encode once, check once; next protocol number with its pinned test (U-19); size and build-time test (U-14) | 4 | 08-04 | Helps ZOMB-01, ZOMB-07 | AC-28 | — |
| 08-09 | **Client frame.** `RootCampaign`, composite input owner, M opens and closes the map frame; one empty class per view of wave 10; art loader; one observation object; controls line with its pinned tests (U-18) | 4 | 08-05 | Helps WORLD-01, RUN-06 | AC-08, AC-52 | E144, E150 |
| 08-10 | **Actor profiles.** Health, speed, stamina, fists and factors per role; hostile contacts follow the actor; restore limits that do not depend on the tables | 5 | 08-06, 08-08 | Helps ZOMB-01 | AC-09 | E027 |
| 08-11 | **Warrior sides.** Side per warrior and the 20 s mark; post at the border or the refuge; 15 u and 16 u ranges; guard-post tests changed for R14 (U-15) | 5 | 08-06 | Owns ARMY-01 | AC-35, AC-36 | E094-E100 |
| 08-12 | **World proof and exploration.** Map proof with one and four players; explored spans from every living camp survivor; a spectator reveals nothing | 5 | 08-06 | Owns WORLD-01 | AC-01, AC-02, AC-03, AC-50, AC-51 | E001-E008, E136-E143 |
| 08-13 | **Many actors on screen.** Body by archetype, spit pose; settled bodies, near rigs only, hand-over at death; crowd turns; first frame-cost number | 5 | 08-08, 08-09 | Helps ZOMB-01 | AC-09 | — |
| 08-14 | **Portals as targets.** Arrow and melee hits; health and destruction; barrier and site gates in play; restore; the new impact kind in the client | 6 | 08-10, 08-13 | Owns WORLD-02 | AC-03, AC-04, AC-05 | E009-E015 |
| 08-15 | **Queue and regular waves.** Release loop, priority, dawn expiry, source loss; nightfall sources; spawner with belongings; inputs by value | 6 | 08-06, 08-07, 08-10 | Owns ZOMB-04, ZOMB-07 | AC-17 (living state), AC-19, AC-20, AC-21, AC-22, AC-27, AC-28, AC-29 | E036, E054, E058-E064, E080-E086 |
| 08-16 | **Zombie movement.** Goal, wall blocking and stop position; target search with stable ties | 6 | 08-10 | Helps ZOMB-01 | AC-10 | E025 |
| 08-17 | **Defenders and retaliation.** Real damage only, two silent seconds, 30 s cooldown, stage at the hit; one distinct retaliation per destruction after all destruction | 7 | 08-14, 08-15 | Owns ZOMB-05, ZOMB-06 | AC-19, AC-23, AC-24, AC-25, AC-26 | E065-E079 |
| 08-18 | **Zombie melee.** Structure hits and wear; contact limits six and three; tower memory; defender priority | 7 | 08-14, 08-16 | Owns ZOMB-01 | AC-10 | E023, E024, E026, E028, E029 |
| 08-19 | **Rally: send.** Action kinds, statuses and activities in all lists; offer, selection and payment; way out and fight at the portal; fallback without arrows | 7 | 08-11, 08-12, 08-14 | Owns ARMY-02 | AC-37, AC-38, AC-39, AC-40, AC-41 | E101-E107 |
| 08-20 | **Outcomes.** Both defeat causes, victory, defeat before victory; end of play; host-only dismissal | 7 | 08-14 | Owns RUN-05, RUN-06, RUN-07 | AC-08, AC-44, AC-45, AC-46, AC-47, AC-48, AC-49 | E115-E135 |
| 08-21 | **Bows, refill and spit.** Zombie bows through the shared attack; refill and fallback; spit as a projectile type with ground contact and an end row (U-13) | 8 | 08-18 | Owns COMBAT-04, COMBAT-07 | AC-09, AC-13, AC-14, AC-15, AC-16 | E037-E050 |
| 08-22 | **Rally: recall and return.** Recall, success and obsolete target; one return; slot reuse; loss of members | 8 | 08-19 | Owns ARMY-03 | AC-42, AC-43 | E108-E114 |
| 08-23 | **Dawn retreat and exit.** Orders, exit with belongings, dusk; removal of leavers and of finished corpses (U-08); cost test with real zombies | 9 | 08-15, 08-18, 08-20, 08-21 | Owns ZOMB-08 | AC-07, AC-30, AC-31, AC-32, AC-33, AC-34 | E087-E093 |
| 08-44 | **Cheaper morning step with real zombies.** Danger stops, routes, haul sources and arrows skip far things before the exact calculation; proofs at the borders; checks that fail when a cost comes back (U-45) | 10 | 08-23 | Helps ZOMB-07 | AC-28 | — |
| 08-24 | **Campaign facts on the wire.** The whole list "Values the host sends"; portals and zombies filtered by explored ground; host-only Continue call; tests that read six public portals (U-15) | 9 | 08-08, 08-09, 08-12, 08-13, 08-17, 08-20, 08-21, 08-22 | Helps ZOMB-03, WORLD-01, ARMY-02, ARMY-03, RUN-07 | AC-18, AC-26, AC-49, AC-51 | E057 |
| 08-25 | **Spit and acid effects.** Flight, splash once, burst and 20 s stain, limits | 10 | 08-09, 08-13, 08-24 | Helps COMBAT-07 | AC-15, AC-16 | — |
| 08-26 | **Portal view.** Damage steps, hit flash, destruction clip and ruin by time; proof that no warning state is drawn | 10 | 08-09, 08-24 | Helps WORLD-02 | AC-05, AC-26 | — |
| 08-27 | **Sky and clock.** Backdrop with parallax, sun, moon and light; clock text without a countdown, its two text rows and its pinned tests (U-02, U-15); clock and strip for spectators | 10 | 08-05, 08-09, 08-13, 08-24 | Helps WORLD-03 | AC-06, AC-52 | — |
| 08-28 | **Maps.** Shared marker model, minimap strip, expanded map | 10 | 08-05, 08-09, 08-24 | Helps WORLD-01 | AC-26, AC-50, AC-51, AC-52 | — |
| 08-29 | **Rally prompt.** Offer state and E order, panel and banner, send, recall and reasons | 10 | 08-05, 08-09, 08-24 | Helps ARMY-02, ARMY-03 | AC-37, AC-38, AC-43, AC-52 | E145, E146 |
| 08-30 | **Outcome surfaces.** Victory card, defeat screen, new run, message for a guest whose host left; clicks and drags on the card never reach the world or a panel; what still acts after a defeat | 10 | 08-05, 08-09, 08-24 | Helps RUN-05, RUN-06, RUN-07 | AC-44, AC-46, AC-48, AC-49, AC-53 | E148, E149, E151 |
| 08-31 | **Fixtures and audit read.** Portal damage action, two start modes, host-only read of hidden facts; test zombies stay passive | 10 | 08-17, 08-20, 08-21, 08-22, 08-23, 08-24 | Helps ZOMB-05, ZOMB-06, RUN-06 | AC-56 | — |
| 08-32 | **Sounds and observations.** Spit, burst, destruction, victory and defeat cues; forbidden sounds are tested to be absent; campaign block, smaller frame log, audit file, Continue request | 11 | 08-25, 08-26, 08-27, 08-28, 08-29, 08-30, 08-31 | Helps ZOMB-05, ZOMB-06, COMBAT-07, RUN-05, RUN-06 | AC-23, AC-25, AC-53 | — |
| 08-33 | **Coherence and convergence.** All capture points, malformed sections, identities, four peers, edge census | 11 | 08-23, 08-24, 08-29, 08-30, 08-31 | Helps all | AC-54, AC-55, AC-56 | E152-E164 |
| 08-34 | **Headless scenarios 1.** Group, procedures page, impact entries, reset helper; `.nights`, `.sources`, `.defenders`, `.retaliation` | 12 | 08-02, 08-32, 08-33 | Helps WORLD-03, ZOMB-03, ZOMB-04, ZOMB-05, ZOMB-06, ZOMB-07 | AC-06, AC-07, AC-19, AC-20, AC-21, AC-22, AC-23, AC-24, AC-25, AC-26, AC-27, AC-28, AC-29, AC-56 | — |
| 08-35 | **Headless scenarios 2.** `.archetypes`, `.belongings`, `.retreat`, `.barriers` | 13 | 08-34 | Helps WORLD-01, WORLD-02, ZOMB-01, ZOMB-02, ZOMB-08, COMBAT-04, COMBAT-07 | AC-02, AC-03, AC-04, AC-05, AC-09, AC-10, AC-11, AC-12, AC-13, AC-14, AC-15, AC-16, AC-30, AC-31, AC-32, AC-56 | — |
| 08-36 | **Headless scenarios 3.** `.assault`, `.returns`, `.defeat`, `.victory`, `.exploration` | 14 | 08-35 | Helps ARMY-01, ARMY-02, ARMY-03, RUN-05, RUN-06, RUN-07 | AC-08, AC-35, AC-36, AC-37, AC-38, AC-39, AC-40, AC-41, AC-42, AC-43, AC-44, AC-45, AC-46, AC-47, AC-48, AC-50, AC-51, AC-56 | — |
| 08-37 | **Headless LAN and prohibitions.** Five rows with a host and three guests; eight judges, 16 subjects, one target | 15 | 08-36 | Helps WORLD-01, ZOMB-02, ZOMB-03, ZOMB-05, ZOMB-06, ZOMB-07, ARMY-02, RUN-07, COMBAT-07 | AC-01, AC-18, AC-20, AC-25, AC-38, AC-41, AC-43, AC-46, AC-48, AC-49, AC-50, AC-51, AC-56 | — |
| 08-38 | **Solo window drivers.** Seven rows and their self-tests; no window is opened | 16 | 08-37 | Helps WORLD-03, ARMY-02, RUN-05, RUN-06 | AC-52, AC-53, AC-56 | — |
| 08-39 | **LAN window drivers.** Three rows, three planned four-player rows, self-tests; no window is opened | 17 | 08-38 | Helps ZOMB-04, ARMY-03, RUN-07 | AC-49, AC-50, AC-53, AC-56 | — |
| 08-40 | **Whole-phase review.** New headless drivers and the older no-window suites once; measurements; review by a fresh agent; fixes; edge census; documentation pages | 18 | 08-33, 08-39 | Helps all | AC-57 | — |
| 08-41 | **Bindings.** Merge of `dev`, content hash chain, bindings, hash cases | 19 | 08-40 | Helps all | AC-57 | — |
| 08-42 | **Phase end.** New window cases first, full selection, repair cycle, evidence, cleanup, pull request | 20 | 08-41 | Helps all | AC-57 | — |

Notes:

- 08-03 needs nothing from 08-01. The dependency keeps it in wave 2, so `dev` is fetched once more before the content chain starts. 08-03 and #36 change the same data files.
- 08-06 is the largest plan: four tasks and many small files. Task 1 must run end to end: new run, one step, capture, restore, equal bytes. Rules stay empty there and are filled by the owners below.
- R20 to R23 have no ID in REQUIREMENTS. Their owners are: R20 08-12 (core), 08-24 (wire), 08-28 (view); R21 08-05, 08-09, 08-25 to 08-30, 08-32; R22 08-33; R23 08-31 to 08-42.

### Decisions and their plans

| Decision | Plans | Decision | Plans |
| --- | --- | --- | --- |
| D-01 sources | 03, 15, 17 | D-07 dawn and dusk | 23 |
| D-02 no caps | 03, 04, 15 | D-08 immediate retaliation | 17, 32 |
| D-03 silent defenders | 03, 17, 32 | D-09 destruction feedback | 26, 28, 32 |
| D-04 releases | 15 | D-10 map, clock, sky | 05, 09, 12, 24, 27, 28 |
| D-05 squad | 19 | D-11 rally | 05, 19, 22, 24, 29 |
| D-06 return | 22 | D-12 outcomes | 05, 20, 24, 30 |

| U-decision | Plans | U-decision | Plans |
| --- | --- | --- | --- |
| U-02 no countdown | 27 | U-11 test scope | 02, 34 to 39 |
| U-03 #36 | merged, see section 4 | U-12 presentation | 26, 28, 30, 32 |
| U-04 squad and target | 19 | U-13 spit ground contact | 21 |
| U-05 free portal | 15 | U-14 world build | 08 |
| U-06 ranges | 16, 18 | U-15 changed pins | 04, 11, 13, 19, 24, 27 |
| U-07 after defeat | 20 | U-16 clean review | 40 |
| U-08 dead zombies | 23 | U-17 UI choices | 09, 27 to 30 |
| U-09 step cost | 01, 43, 23, 44 | U-18 changed pins | 05, 09 |
| U-10 data shape | 03 | U-19 protocol pin | 08 |

U-20 and all later entries came after this table. Each entry of [08-DECISIONS.md](08-DECISIONS.md) names its plans.

### UI considerations and their plans

Each plan lifts the rows of the UI contract section "UI Considerations" that name its element into `must_haves.truths`.

| Rows | Plan |
| --- | --- |
| Both maps, strip, player names and Unicode names | 28 |
| Rally rows, a changed offer, access lost during a request | 29 |
| Clock and sky | 27 |
| Card, defeat screen, host leaves after a defeat | 30 |
| Portal steps | 26 |
| Three backstop rows (HUD at 1280×720, four tokens, expanded catalog) | Written by the view plan as a backstop truth, proved by 08-38, looked at in 08-42 |

## 2. Contracts between plans

**Contract** means: use exactly this name and shape. **Suggestion** means: a good name; the owning plan may choose another one before a later plan depends on it.

If an owner must change a contract, it changes this page in the same commit and says so in its summary.

### 2.1 Core state (contract, all files by 08-06)

Namespace `KingdomZombies.Core.Campaign`, then `.Definitions`, `.Portals`, `.Waves`, `.Loadout`, `.Zombies`, `.Army`, `.Discovery`, `.Outcome`. Folder `core/campaign/` with the same names in lower case. No type is called `Campaign` or `Surfaces`.

`RunCampaign` is sealed and immutable. Its shape follows `RunCamp`: a private `Copy` returns the same instance when nothing changed. A run without an authored camp has an empty campaign, and every rule returns its input for it.

| Member of `RunCampaign` | Type | Meaning |
| --- | --- | --- |
| `Secret`, `RuntimeContract` | `string`, `string` | Source of every derived random stream (U-96) |
| `NextTrigger` | `long` | Next trigger number; gives waves their order |
| `LastZombie`, `LastOrder` | `long` | Highest issued numbers; they never go down |
| `LastNightDay`, `LastDawnDay` | `int` | Boundaries that already acted |
| `LastMark` | `long` | Last 20 s allocation mark |
| `Portals` | `CampaignPortal[6]` | `Id`, `Health` (decimal), `DestroyedAt?`, `LastDefenseAt?`, `Defenses` |
| `Waves` | `CampaignWave[]` | `Id`, `Kind`, `SourceId`, `Trigger`, `TriggeredAt`, `ReadyAt`, `Inputs`, `StartedAt?`, `Released` |
| `Zombies` | `ZombieRecord[]` | `Id`, `WaveId`, `SourceId`, `Mode`, `DestinationId?`, `TargetId?`, `Direction`, `StopX?` |
| `Warriors` | `WarriorSide[]` | `SurvivorId`, `Side` |
| `Orders` | `AssaultOrder[0..2]` | `Id`, `Side`, `PortalId`, `Phase`, `Members`, `Payer`, `StartedAt` |
| `Explored` | `ExploredSpan[]` | `From`, `To` in subunits on the axis of `TerritoryPortal.X`; sorted, inclusive, never touching |
| `Outcome` | `CampaignOutcome` | `VictoryAt?`, `VictoryDay?`, `Dismissed`, `DefeatAt?`, `DefeatDay?`, `MainDestroyed`, `NoSurvivors` |

- `WaveInputs`: `Stage`, `Count`, `WindowMs`, `Weights` (seven integers in archetype order), `Quality`. Stored by value.
- Enums: `WaveKind { Defense, Retaliation, Regular }` (the order is the priority), `ZombieMode { Attack, Retreat }`, `AssaultPhase { Outbound, Returning }`.
- All lists are `ImmutableArray`, stored in ordinal ID order. Times are whole milliseconds of run time, except the time of a hit, which is a decimal.
- `TerritoryPortal.Active` stays the only flag for "closed to survivors". Destruction sets it to false and sets `DestroyedAt` in one publication.
- Derived and never stored: stage, known portals, contact slots, stationed and ready counts, rally position.

Identities, compared ordinally:

| Thing | ID |
| --- | --- |
| Regular wave | `wave.regular.{day}.{portal}` |
| Defense wave | `wave.defense.{portal}.{n}` |
| Retaliation | `wave.retaliation.{destroyed}.{source}` |
| Zombie | `zombie-{number:D6}` |
| Squad order | `assault.{left or right}.{n}`, `n` from `LastOrder` |
| Dawn work | `dawn.{day}.{event}` (exists) |
| Portal, rally | `left.portal.1` to `right.portal.3`, `left.rally`, `right.rally` (exist in DT-09) |

Archetype IDs, in this order everywhere, also as codes 0 to 6 on the wire: `shambler`, `runner`, `brute`, `armored`, `spitter`, `archer`, `bloater`.

A real zombie is a hostile `RunSurvivor` whose `Role` is an archetype ID, plus a `ZombieRecord`. A test stand-in keeps the role `hostile`, has no record, never moves by itself and stays in the `Actors` rows.

### 2.2 Settle and call places (contract, all by 08-06)

`RunCampaign.Settle(CampaignMoment moment)` returns a `CampaignFrame`. Both types carry `RunCampaign Campaign`, `CampBundle Candidate` and `LootState Loot`. The moment also has `RunPublication Previous` and `CampInterval Interval`; its `PortalHits` are read from the candidate's combat state. A test can build a moment by hand.

| Order | Rule (type and method) | Filled by |
| ---: | --- | --- |
| 1 | `Portals.PortalDamage.Apply`: all hits of the moment, then destruction and loss of that source's waves | 14 |
| 2 | `Zombies.ZombieExit.Apply`: exits, new destination, end of all retreat | 23 |
| 3 | `CampaignClock.Cross`: for each boundary first the due releases, then `RegularWaves.Nightfall`, `RegularWaves.Dawn`, `DawnRetreat.Order`, `DawnRetreat.End` | 06, 15, 23 |
| 4 | `Waves.PortalDefenders.Provoke`, then `Waves.PortalRetaliation.Commit` | 17 |
| 5 | `Waves.ReleaseQueue.Release` | 15 |
| 6 | `Outcome.OutcomeRules.Judge`: defeat before victory | 20 |
| 7 | `Army.SideAllocation.Settle`, `Army.AssaultProgress.Settle`, `Discovery.ExploredGround.Reveal`, `Zombies.ZombieTargets.Choose` | 11, 19, 12, 16 |

- An interval is (previous, now]. A command passes an empty interval. A step of 0 ms and settling twice change nothing.
- After a defeat step 7 does nothing.
- Every rule is a static method with a `CampaignFrame` parameter and result; the frame keeps its moment as `Moment`. The four boundary rules of `RegularWaves` and `DawnRetreat` also take `int day, long at`, and `ReleaseQueue.Release` takes `long until, bool inclusive`. Its file exists from 08-06 on, so later plans never edit `RunCampaign.cs` or `SessionRevisions.cs`.

Call places that 08-06 adds to the session, because it is the last writer of `SessionRevisions`:

| Place | Call |
| --- | --- |
| `FinishStep`, after the camp tick, before the loot reconcile | `RunCampaign.Settle` |
| `TryPublish(..., RunCampaign? campaign = null)` | `RunCampaign.Settle` with an empty interval |
| `ActCamp`, after `CampActionPhase.Act`, **before** the death check | `Zombies.ZombieStrikes.Act(RunPublication root, CampInterval interval)`, returns `CampBundle` (18, 21) |
| `MovementControl`, `AdvancePopulation` | `Zombies.ZombieMovement.Control(RunPublication current, RunSurvivor survivor)`, returns intent, generation and stop position (16) |
| After movement, before the camp tick | `Zombies.HostileContacts.Follow`: contacts in `World.Hostiles` follow the actor (10) |
| `FinishStep` and `TryPublish`, directly after `RunSuccession.Settle`, before `RunCamp.Reconcile` | `Army.AssaultProgress.ReleaseControlled(RunCampaign campaign, RunPopulation population)`, returns `RunCampaign`: a squad member who got a player leaves the order in the same publication (19) |
| `AdvanceCamp` | The interval of the camp tick carries `Campaign` of the current root (`SessionRevisions.TickInterval`), for the camp duties (11, 19) |
| `Step`, first line | Keeps the last root when `RunCampaign.Ended` is true |

Other shared changes:

- `RunPublication.Campaign` is a required constructor argument, so the compiler finds all six places. `RunCampPolicy.Frame` carries it.
- `CampCandidate(..., RunCampaign? campaign = null)`. `RunCampPayment.Charge` builds a new candidate and must pass the member on. 08-06 changes that line and tests that a paid action keeps the campaign.
- `CampBundle` gets no new member.
- `RunLocomotion.Advance` and `Trace` get `decimal? stopX = null`. Blocking stays in `RunLocomotion.Bound` only. `RunProjectiles` gets the stop from its control function and hands it to `Trace`.
- `CombatState.PortalHits`: `PortalHit(string portalId, string sourceId, DamageSourceKind sourceKind, decimal damage, decimal at)`. Arrows, players, squads and the fixture add hits here; zombies never strike portals. `Settle` consumes them. A published root and a snapshot never hold one.
- Walls, towers and the main building stay `WorldDefense` rows. Zombie strikes change them inside `ZombieStrikes.Act`.
- Validation failures use the prefix `RUN_SNAPSHOT_CAMPAIGN_`. The campaign check runs after the camp check. A changed table is never a reason to refuse a snapshot.

### 2.3 Core rules used by several plans

| Name | Shape | Owner | Used by | Status |
| --- | --- | --- | --- | --- |
| `RunDefinitions.Campaign` | `RunCampaignDefinitions` with `Progression`, `Zombies`, `Loot`, `Portals`, `Assault`. Times in milliseconds, distances in subunits, archetypes keyed by ID | 04 | 06, 07, 10 to 24 | contract |
| `CampaignStage.Of(definitions, day)` | Stage index, 0 to the last row of the stage table (4 in the packed table) | 06 | 15, 17, 24 | contract |
| `ActorProfile.Of(definitions, survivor)` | `MaximumHealth`, `WalkSpeed`, `SprintSpeed`, `MaximumStamina`, `StaminaPerSecond`, `StaminaDelay`, `Fists`, `WeaponFactor`. An unknown role gets today's values | 10 | 14, 16, 18, 21 | contract |
| `SpawnRandom.For(secret, contract, waveId, index)` | A new `ReplayRandom` for one zombie | 07 | 15, 33 | contract |
| `ZombieBelongings.Generate(definitions, archetypeId, quality, random, zombieId)` | Items with locations; first the archetype and quality, then the items | 07 | 15 | contract |
| `InventoryBatch.Insert(inventory, lots, definitions, population)` | One list of items per zombie; one check over the new items only | 07 | 15 | suggestion |
| `ZombieSpawner.Spawn(frame, due)` | Every due zombie of one call, in the given order: row, record, contact, belongings | 15 | 17, 31 | suggestion |
| `NearestPortals.Of(campaign, territory, mainX)`, `.On(campaign, territory, side, x)`, `.Home(campaign, territory, mainX, x, sourceId)` | `Of`: zero, one or two living portals, one per side, nearest first, ties by ID. `On`: the closest one of a side to `x`, or null. `Home`: the portal a retreating zombie goes to, or null | 15, 23 (`Home`) | 17, 23 | suggestion |
| `KnownPortals.Next(campaign, territory, side)` | Next living portal of a side and whether it is explored | 12 | 19, 24 | suggestion |
| `RallyOffer.For(root, side)` | Position, counts, squad, target, price, status. The eligibility row, the command and the public row all read it | 19 | 22, 24 | contract |
| `ProjectileKind.Portal` | Appended last | 14 | 21, 24 | contract |
| `ProjectileType { Arrow, Spit }` | Member `Type` on `ProjectileArrow`, `ProjectileImpact` and `ProjectileMark` | 21 | 24, 25 | contract |
| End rows of projectiles | They exist: `ProjectileMark` in `CombatState.Marks`, public as `Impacts` with `Id, X, Y, VelocityX, VelocityY, Kind, TargetId, At`; at most 24, 1 s, 3 s in terrain. 08-21 adds `Type` in the core, 08-24 on the wire. Until 08-24 `RunProjections.Public` leaves spits out of `Arrows` and `Impacts` | 21 | 24, 25 | contract |

### 2.4 Rally actions, statuses and activities (contract, all lists in 08-19)

| Kind | Request |
| --- | --- |
| `camp-assault` | `Rally`, `Price`, `Target` |
| `camp-recall` | `Rally`, `Order` |

- The kind is the action whose offer was on the screen. The host never turns one kind into the other.
- A send with a different price or target gives `StaleQuote` and costs nothing.
- `Order` is the ID of the shown order. A recall for an order that is returning or gone answers `SquadReturning`, so a late recall never calls back a newer squad.
- The prompt waits 1 s after the offer changed between Send and Recall (UI contract, "One press, one command"). That rule is client only.
- Both kinds enter `RunCamp.ActionKinds`, `RunCampActions`, `RunActionDispatch` and `FoundationCampProtocol.ActionKinds` in 08-19. Until 08-22 the recall answers `Unavailable`.
- One squad order per side. One receipt per sequence, as for every camp action.

`CampActionStatus`, appended in this order: `SquadReturning`, `SquadOut`, `NoTarget`, `NotEnoughReady`. The host reports the first reason that fits, in this order: reach, returning, squad out, terms, target, ready, money.

| Status | Text |
| --- | --- |
| `SquadReturning` | `campaign.rally.blocked.returning`; as the answer to a recall `campaign.rally.recall-late` |
| `SquadOut` | `campaign.rally.blocked.out` |
| `NoTarget` | `campaign.rally.blocked.target`; the same answer for an unknown and for no portal |
| `NotEnoughReady` | `campaign.rally.blocked.ready`; with zero ready `campaign.rally.blocked.none` |
| `InsufficientMoney` | `camp.money.need` |
| `StaleQuote` | `campaign.rally.blocked.changed` |
| `OutOfReach` | `campaign.rally.blocked.reach` |
| Any other | `campaign.rally.blocked.unavailable` |

`CampActivityKind`, appended: `Assaulting` (`camp.activity.assaulting`), `AssaultReturning` (`camp.activity.assault-returning`). The pinned count of 19 becomes 21 (U-15).

### 2.5 End of the run (contract)

- `RunCampaign.Ended` is true from the defeat on. The session stays open, keeps its last root and goes on publishing it. No command changes anything; each answers with an existing refusal of its own type. Leaving and closing work.
- `FoundationSession.DismissVictory(string bindingId)` returns `bool`. It accepts only the host's binding, needs no living survivor, repeats without effect and sets `Outcome.Dismissed`. 08-20 adds it, 08-24 adds the coordinator call.
- `FoundationSession.ReadCampaignAudit()` is DEBUG only and added by 08-31. These two are the last free methods of `FoundationSession`. No other plan adds one.
- A guest has no message for Continue, stage, waves or exploration. It only reads the result in the public world.

### 2.6 Wire (contract)

**Protocol number.** It is 5, and 4 is refused. 08-08 raised it once, from 3 to 5, because #36 used 4 for another format. The discovery text is `KZ5?`. The number, the refused previous number, the discovery text and the pin in `V/CampWireTests.cs` belong together. 08-24 adds fields and does not raise it again.

08-24 owns the complete list "Values the host sends" of the UI contract. A guest never reads one of these values from its own configuration. The UI contract leaves the names open; this table fixes them.

| Collection or field | Row | Plan |
| --- | --- | --- |
| `Hostiles`, `Bodies` | Chunks of at most 128: `Id`, `Ids`, `X` in steps of 10 subunits, `Bits`, `Looks`, sparse `Strikes`, `Flinches`, `Heights`. A row of `Strikes` has six values: index, since, until, aim X, aim Y and the number of the strike (U-33). `Bodies` also has the death time. Bodies replace corpse rows and their `Loot` rows | 08 |
| `Clock.Stage` | Integer in the clock header | 24 |
| `Explored` | One row `Id` = `explored`, `Spans` = from, to, from, to | 24 |
| `Portals` | `Id`, `X`, `Health`, `Maximum`, `DestroyedAt`; explored ones only; `Active` goes away | 24 |
| `Rallies` | Two rows: `Id`, `Side`, `X`, `Stationed`, `Ready`, `Needed`, `Melee`, `Archers`, `Unarmed`, `Next`, `State` (`None`, `Out`, `Returning`), `Order`, `Target`, `Out`, `OnTheWay` | 24 |
| `Spits` | Fields of `Arrows` | 24 |
| `Impacts` | Section 2.3. The collection exists; 24 adds `Type` | 24 |
| `Outcome` in the header | The fields of `CampaignOutcome`, or null before any outcome | 24 |
| Private `camp` scope | Eligibility rows for both rally kinds, only for the rally in reach: `Kind`, `TargetId` = rally ID, `Price` (also when Send is blocked), `Status` | 19, 24 |

- `Needed` is the required squad size. `Out` is the number of living members of an order that is on its way out. `OnTheWay` is the same for a returning order. `Melee`, `Archers` and `Unarmed` describe the squad that would go now and add up to at most `Needed`.
- `Next` is the next living portal of the side, or null when there is none or it is not explored. It is the term of a send. `Order` and `Target` are the ID and the target of the current order, or null.
- Zombies, their corpses, spit, arrows of zombies, generated piles and impacts are sent only on explored ground. A target ID that names something hidden, or a zombie that left the run, is null. Survivors and test stand-ins stay in `Actors`.
- Side and number of a portal come from its ID.
- Never on the wire: secret and seeds, waves, queues, defender delay, retaliation, unexplored portals, hidden zombies.
- `F/inventory/FoundationEquipmentProjection.cs` is the only place that expands the chunks. All views use its typed frame.

### 2.7 Client frame (contract, created by 08-09)

| Type | File | Rule |
| --- | --- | --- |
| `RootCampaign` | `F/RootCampaign.cs` | Owned by `RootScene`. Holds and calls every view of wave 10. No later plan edits it |
| `CampaignWorkspace` | `F/campaign/CampaignWorkspace.cs` | An `IInputWorkspace` between the in-run menu, which stays the outermost one, and the bag. Knows defeat, map, panel and card, in the order of the UI contract section "Order of input owners" |
| `CampaignWorld` | `F/campaign/CampaignWorld.cs` | Typed reader of the public world, `Read(readback, binding)`. It gives the time, the world origin, the camp borders, the sites (`CampaignSite`) and the players with a living survivor (`CampaignPlayer`). Missing rows give empty values. 08-24 adds the campaign rows |
| `CampaignViewFrame` | `F/campaign/CampaignViewFrame.cs` | What a view gets per frame: `Equipment` (the drawn state, `FoundationAppearance.Drawn`), `Elapsed` (its time), `World` (the newest state), local survivor and slot, host or guest, spectator, camera, viewport width |
| `CampaignObservation` | `F/campaign/CampaignObservation.cs` | One object for the drivers, see below |
| `CampaignArt` | `F/campaign/surfaces/CampaignArt.cs` | Loads the packed pictures |
| Views | `F/campaign/surfaces/` | `BackdropView`, `MapStrip`, `MapWindow`, `PortalView`, `SplashView`, `RallyBanner`, `RallyPanel`, `OutcomeCard`, `DefeatScreen`. Each has `Observe(CampaignViewFrame frame)`, `Reset()` and `Dispose()` |

- Files in `F/campaign/` are pure and testable without the engine. Files in `F/campaign/surfaces/` touch Godot and are left out of the test project with one pattern.
- `InputWorkspaceCommand.Map` is the new command, `Key.M` its key.
- `FoundationSpectatorPanel.Covered` hides the spectator card while the map or the defeat screen is open. 08-09 adds it, so 08-28 and 08-30 do not edit that file.
- The reason beside the disabled **Open inventory** goes through the existing `capture` argument of the HUD.
- A view is a function of state and time. It keeps no history that a late guest would miss.
- Look (U-49, section 17.6 of the specification): a surface takes `Theme` of a `FoundationInventoryArt` that it creates and frees itself, colours from `StylePalette` and decoration from `StyleDecor`. No campaign surface loads `InspectionTheme.tres`; `MapWindow` of 08-09 still does, and 08-28 changes it.
- `CampaignViewFrame.PanelOpen` is true also while the inventory or the camp window covers the screen. The strip is hidden then (08-28), the prompt too (08-29).

**Observation.** `FoundationDiagnostics.Observe` already has 25 parameters. 08-09 adds the property `FoundationDiagnostics.Campaign` and no parameter. The frame record gets one block `campaign`:

Each part is a small record in its own file `F/campaign/<Part>Report.cs`. 08-09 writes all of them with all fields. A map marker has its own record `MapMarkerReport`. A view returns its part from the property `Report`, so no view plan edits `CampaignObservation.cs`. 08-32 adds `Crowd` and `Wire`.

| Part | Fields | Filled by |
| --- | --- | --- |
| `Map` | `Open`, `Explored`, `Markers` with `Kind`, `Id`, `X` | 28 |
| `Rally` | Null without a prompt; `Id`, `Action`, `State`, `Stationed`, `Ready`, `Needed`, `Melee`, `Archers`, `Unarmed`, `Out`, `OnTheWay`, `Price`, `Next`, `Order`, `Target`, `Reason`, `Message` | 29 |
| `Outcome` | `Card`, `Screen`, `Day`, `Causes`, `EarlierVictoryDay`, `MayContinue` | 30 |
| `Sky` | `Body` (`sun` or `moon`), `X`, `Y` | 27 |
| `Portal` | One row per drawn portal: `Id`, `Stage` (`Intact`, `Damaged`, `BadlyDamaged`, `Destroying`, `Ruin`) | 26 |
| `Effect` | Counts `Spits`, `Splashes`, `Bursts`, `Stains` | 25 |
| `Crowd` | Counts `Built`, `Animated`, `Settled`, `Pooled` | 13, 32 |
| `Wire` | `Parts`, `AgeMilliseconds` | 32 |

The cue list and the notices stay in every record, also in the smaller log. The judges need them to prove silence.

### 2.8 Text (contract)

- 08-05 adds every new row of the UI contract and all `camp.activity.*` rows. New IDs start with `campaign.`; `T/asset-pipeline/cases/text-data.cjs` makes plural forms for `count.` and `camp.` only, and `camp.` rows get the same text three times. 08-05 teaches it real forms for `campaign.` rows with `{count}`.
- Exception: the two rows `camp.clock.day` and `camp.clock.night` lose `{remaining}` and get `{stage}`. The strict formatter refuses a row whose placeholders do not match its caller. So 08-27 changes the two rows, the view and the pinned tests in one commit and regenerates the text once.
- The count of required texts in `V/CampCopyTests.cs` is raised by 08-05 to the exact new number.
- The controls line is in code. 08-09 changes it in `F/hud/FoundationHud.cs` and `F/Foundation.tscn`, with the exact pins in `T/game-tests/headless.cjs` and `S/camp-drivers.test.cjs`.

### 2.9 Fixtures, audit and drivers (contract)

| Name | Meaning | Owner |
| --- | --- | --- |
| Action `fixture-portal-attack` with `Target`, `Damage` | A hit through the normal attack path | 31 |
| Mode `camp-last-portal` | Five portals destroyed without events, the sixth alive | 31 |
| Mode `camp-siege` | Walls, one tower and several armed warriors at the start | 31 |
| `ReadCampaignAudit` | Secret, trigger number, waves, zombies with records, all six portals, explored spans, orders with members, outcome | 31 |
| `campaign-audit.ndjson` | One audit row per change, in the host's observation folder only. A guest that writes one is a failure | 32 |
| Input action `campaign-continue` | DEBUG request that calls the same host method as the button | 32 |
| `resetRun` in `S/campaign-headless.cjs` | The only place that knows how a campaign driver gets back to the menu. It uses `endRun` and adds the map and the defeat screen; window drivers pass their own `io` with `menu` of `S/survivors-rendered.cjs` | 34 |
| `closeCampaign`, `walk` (34), `shootAt` (35), `clearForMain`, `readySide` (36), `leaveByCard` (37), `buyWarriors`, `shootMain` (38) | Shared driver helpers | 34 to 38 |

Mode names have at most 16 characters. Everything here is inside `#if DEBUG`.

| Group and run group | Case IDs | Roles | Plan |
| --- | --- | --- | --- |
| `campaign.headless`, run group `campaign.headless` | `campaign.headless.nights`, `.sources`, `.defenders`, `.retaliation` | solo | 34 |
| `campaign.headless`, run group `campaign.headless` | `campaign.headless.archetypes`, `.belongings`, `.retreat`, `.barriers` | solo | 35 |
| `campaign.headless`, run group `campaign.headless` | `campaign.headless.assault`, `.returns`, `.defeat`, `.victory`, `.exploration` | solo | 36 |
| `campaign.headless`, run group `campaign.headless.lan` | `campaign.headless.lan.start`, `.waves`, `.orders`, `.outcomes`, `.exploration` | host, guest-1, guest-2, guest-3 | 37 |
| `campaign.solo`, run group `campaign.solo` | `campaign.solo.map`, `.night`, `.portal`, `.rally`, `.victory`, `.defeat` | solo | 38 |
| `campaign.solo`, run group `campaign.solo.expanded` | `campaign.solo.expanded`, in its own process, because the game reads its texts once at start | solo | 38 |
| `campaign.lan`, run group `campaign.lan` | `campaign.lan.night`, `.rally`, `.outcomes` | host, guest-1 | 39 |
| `campaign.lan`, run group `campaign.lan.four-player` | `campaign.lan.night.four-player`, `.rally.four-player`, `.outcomes.four-player` | planned, owner 11 | 39 |
| `campaign.inspection`, run group `campaign.inspection` | The 11 `asset-pipeline.UIH.*` rows of key 8, through `handoffActivations` | inspection hub | 02 |

- Rows have `owner: 8`, importance High and the tag `campaign`. Never the tag `camp`: the `CampCatalog_*` tests take every `camp` row and expect owner 7.
- `impact.campaign` selects the campaign rows for changes in the game code and `D/world/`. A second entry selects the `asset-data` cases for config, schema and the specification (U-11). 08-34 writes both.
- The content and checks of each row are in [08-RESEARCH-TESTS.md](08-RESEARCH-TESTS.md), section 7.4.

### 2.10 Threat IDs

Plan number `p` uses `T-08-(5p−4)` to `T-08-5p`: 08-01 has T-08-01 to T-08-05, 08-42 has T-08-206 to T-08-210. Added later, outside this rule: T-08-211 in 08-42 and T-08-212 in 08-30. The next free ID is T-08-213. `T-08-SC` is reserved; the phase installs no package. The threats T1 to T11 of the research map to these plans:

| Research threat | Plans | Research threat | Plans |
| --- | --- | --- | --- |
| T1 old price, repeats | 19, 22 | T7 full message queue | 08 |
| T2 order from afar or dead | 19 | T8 changed snapshot | 06, 33 |
| T3 guest closes the card | 20, 24, 30 | T9 bad table | 04, 07 |
| T4 guest sends progression | 24 | T10 names as keys | 28, 33 |
| T5 hidden facts reach a guest | 24, 37 | T11 fixtures in a release build | 31, 32 |
| T6 malformed chunks | 08 | | |

## 3. Files

The front matter of a written plan is newer than this table. Where they differ, the plan wins.

"Changes" lists files that exist today or come from an earlier plan. "Creates" lists new files. A plan may add small private types beside its own files. Any other extra file must not belong to another plan of the same wave; if it does, the plan runs after that plan and says so in its summary.

| Plan | Changes | Creates |
| --- | --- | --- |
| 08-01 | `core/inventory/RunInventory.cs`, `core/inventory/RunInventoryRules.cs`, `core/combat/RunDeathAndLoot.cs`, `core/population/RunVitals.cs`, `core/camp/RunCampLoot.cs`, `core/camp/duty/HaulDuty.cs`, `core/camp/RunCampEquipment.cs`, `core/camp/RunCampPolicy.cs`, `core/camp/CampPolicyContext.cs`, `core/session/SessionRevisions.cs` | `core/inventory/ItemIndex.cs`, `core/camp/duty/HaulBoard.cs`, `V/CampaignCostTests.cs` |
| 08-02 | `T/game-tests/catalog.cjs`, `T/game-tests/catalog.test.cjs` | `S/campaign-inspection.cjs`, `S/campaign-drivers.test.cjs` |
| 08-03 | `specs/0.1/initial-spec.md`, `specs/0.1/assets-and-resources.md`, `.planning/REQUIREMENTS.md`, `.planning/ROADMAP.md`, `D/config/run.json`, `D/config/time.json`, `D/config/zombie-progression.json`, `D/config/portals-assaults.json`, `D/config/presentation.json`, `D/config/survivors.json`, `D/config/local-preferences.json`, `D/config/jobs.json`, `D/schema/fields-foundation.json`, `D/schema/fields-zombies.json`, `D/schema/fields-items-combat.json`, `D/schema/fields-economy.json`, `D/schema/fields-world.json`, `T/asset-pipeline/cases/data-campaign.cjs`, `T/asset-pipeline/cases/data-foundation.cjs`, `T/asset-pipeline/cases/data-camp.cjs`, `T/asset-pipeline/cases/text-data.cjs`, `D/text/en.json`, `D/text/expanded.json`, `D/packs/text-data.json`, `D/packs/delivery.json`, `D/packs/compatibility.json`, `D/pack-index.json`, `docs/content/fields.md` | — |
| 08-43 | `core/combat/RunCombatRefill.cs`, `core/inventory/ItemIndex.cs`, `core/inventory/RunInventory.cs`, `core/inventory/RunStash.cs`, `core/camp/RunCampEquipment.cs`, `core/camp/duty/RoleEssentials.cs`, `core/camp/duty/GatherDuty.cs`, `V/CampaignCostTests.cs` | — |
| 08-04 | `core/content/RunDefinitions.cs`, `core/content/CombatDefinitionsReader.cs`, `core/content/JsonFields.cs`, `core/camp/definitions/CampWorldReader.cs`, `core/camp/definitions/RunCampDefinitions.cs`, `core/camp/definitions/MapPortal.cs`, `core/camp/definitions/SiteMap.cs`, `core/KingdomZombies.Core.csproj`, `V/CampDefinitionsTests.cs`, `V/CampGuardTests.cs`, `S/survivors-packaged.cjs` | `core/campaign/definitions/RunCampaignDefinitions.cs`, `core/campaign/definitions/ProgressionReader.cs`, `core/campaign/definitions/ZombieReader.cs`, `core/campaign/definitions/ZombieLootReader.cs`, `core/campaign/definitions/PortalReader.cs`, in the same folder `CampaignFields.cs`, `WeightTable.cs`, `ProgressionSettings.cs`, `StageSettings.cs`, `ZombieSettings.cs`, `ArchetypeSettings.cs`, `SpitSettings.cs`, `ZombieLootSettings.cs`, `QualitySettings.cs`, `LootRoll.cs`, `PortalSettings.cs`, `PortalProfile.cs`, `AssaultSettings.cs`; `V/CampaignDefinitionsTests.cs` |
| 08-05 | `T/asset-pipeline/cases/text-data.cjs`, `D/text/en.json`, `D/text/expanded.json`, `D/packs/text-data.json`, `D/packs/delivery.json`, `D/packs/compatibility.json`, `D/pack-index.json`, `docs/content/fields.md`, `F/camp/FoundationCampCopy.cs`, `V/CampCopyTests.cs` | `V/CampaignHudTests.cs` |
| 08-06 | `core/session/RunPublication.cs`, `core/session/SessionRevisions.cs`, `core/session/SessionOpening.cs`, `core/session/SessionPersistence.cs`, `core/session/SessionCommands.cs`, `core/camp/CampCandidate.cs`, `core/camp/CampInterval.cs`, `core/camp/RunCampPayment.cs`, `core/camp/RunCampPolicy.cs`, `core/combat/CombatState.cs`, `core/combat/RunProjectiles.cs`, `core/world/RunLocomotion.cs`, `core/snapshot/RunSnapshotDocument.cs`, `core/snapshot/RunSnapshotCodec.cs` | `core/combat/PortalHit.cs`, `core/campaign/RunCampaign.cs`, `core/campaign/CampaignData.cs`, `core/campaign/CampaignChecks.cs`, `core/campaign/CampaignMoment.cs`, `core/campaign/CampaignFrame.cs`, `core/campaign/CampaignClock.cs`, `core/campaign/CampaignStage.cs`, `core/campaign/portals/CampaignPortal.cs`, `core/campaign/portals/PortalDamage.cs`, `core/campaign/waves/CampaignWave.cs`, `core/campaign/waves/WaveInputs.cs`, `core/campaign/waves/WaveKind.cs`, `core/campaign/waves/RegularWaves.cs`, `core/campaign/waves/PortalDefenders.cs`, `core/campaign/waves/PortalRetaliation.cs`, `core/campaign/waves/ReleaseQueue.cs`, `core/campaign/zombies/ZombieRecord.cs`, `core/campaign/zombies/ZombieMode.cs`, `core/campaign/zombies/ZombieExit.cs`, `core/campaign/zombies/DawnRetreat.cs`, `core/campaign/zombies/ZombieTargets.cs`, `core/campaign/zombies/ZombieMovement.cs`, `core/campaign/zombies/ZombieStrikes.cs`, `core/campaign/zombies/HostileContacts.cs`, `core/campaign/army/WarriorSide.cs`, `core/campaign/army/SideAllocation.cs`, `core/campaign/army/AssaultOrder.cs`, `core/campaign/army/AssaultPhase.cs`, `core/campaign/army/AssaultProgress.cs`, `core/campaign/discovery/ExploredSpan.cs`, `core/campaign/discovery/ExploredGround.cs`, `core/campaign/outcome/CampaignOutcome.cs`, `core/campaign/outcome/OutcomeRules.cs`, `V/CampaignClockTests.cs`, `V/CampaignRootTests.cs` |
| 08-07 | — | `core/campaign/loadout/ZombieBelongings.cs`, `core/campaign/loadout/SpawnRandom.cs`, `core/campaign/loadout/LoadoutRolls.cs`, `core/campaign/loadout/RollKind.cs`, `core/campaign/loadout/WeightedPool.cs`, `core/inventory/InventoryBatch.cs`, `V/ZombieLoadoutTests.cs` |
| 08-08 | `core/projections/RunProjections.cs`, `core/projections/ViewProjections.cs`, `core/session/SessionAuthority.cs`, `F/network/FoundationProtocol.cs`, `F/network/ProtocolFrame.cs`, `F/network/LanDiscoveryService.cs`, `F/session/FoundationPublicWorld.cs`, `F/session/FoundationRunPublisher.cs`, `F/session/FoundationGuestReplica.cs`, `F/session/FoundationCoordinator.cs`, `F/inventory/FoundationEquipmentProjection.cs`, `V/CampWireTests.cs`, `V/CampCoherenceTests.cs`, `V/CampConvergenceTests.cs`, `V/FoundationLanProtocolTests.cs`, `V/FoundationWireFrameTests.cs`, `V/SurvivorsPublicationTests.cs`, `S/survivors-headless.cjs` | `core/projections/HostileProjections.cs`, `F/network/HostileRows.cs`, `V/HostileRowsTests.cs` |
| 08-09 | `F/RootScene.cs`, `F/Foundation.tscn`, `F/InputWorkspaceCommand.cs`, `F/world/FoundationWorldInput.cs`, `F/hud/FoundationHud.cs`, `F/hud/FoundationSpectatorPanel.cs`, `F/automation/FoundationDrawObserver.cs`, `F/automation/FoundationDiagnostics.cs`, `V/KingdomZombies.Verification.Tests.csproj`, `V/CampaignHudTests.cs`, `T/game-tests/headless.cjs`, `S/camp-drivers.test.cjs`, `F/world/FoundationAppearance.cs`, `F/inventory/FoundationBagWorkspace.cs` | `F/RootCampaign.cs`, `F/campaign/CampaignWorkspace.cs`, `F/campaign/CampaignWorld.cs`, `F/campaign/CampaignViewFrame.cs`, `F/campaign/CampaignObservation.cs`, `F/campaign/MapReport.cs`, `F/campaign/RallyReport.cs`, `F/campaign/OutcomeReport.cs`, `F/campaign/SkyReport.cs`, `F/campaign/PortalReport.cs`, `F/campaign/EffectReport.cs`, `F/campaign/CrowdReport.cs`, `F/campaign/WireReport.cs`, `F/campaign/surfaces/CampaignArt.cs`, `F/campaign/surfaces/BackdropView.cs`, `F/campaign/surfaces/MapStrip.cs`, `F/campaign/surfaces/MapWindow.cs`, `F/campaign/surfaces/PortalView.cs`, `F/campaign/surfaces/SplashView.cs`, `F/campaign/surfaces/RallyBanner.cs`, `F/campaign/surfaces/RallyPanel.cs`, `F/campaign/surfaces/OutcomeCard.cs`, `F/campaign/surfaces/DefeatScreen.cs`, `F/campaign/CampaignRequest.cs`, `F/campaign/surfaces/SurfaceContext.cs` |
| 08-10 | `core/campaign/definitions/ZombieReader.cs`, `core/campaign/definitions/ZombieSettings.cs`, `core/world/RunLocomotion.cs`, `core/population/RunVitals.cs`, `core/combat/RunCombat.cs`, `core/session/SessionAuthority.cs`, `core/snapshot/SnapshotPopulationValidation.cs`, `core/snapshot/SnapshotHistoryValidation.cs`, `core/campaign/zombies/HostileContacts.cs` | `core/campaign/zombies/ActorProfile.cs`, `V/ZombieArchetypeTests.cs` |
| 08-11 | `core/camp/duty/RoleDuty.cs`, `core/camp/RunCampPolicy.cs`, `core/campaign/army/SideAllocation.cs`, `V/CampRolesTests.cs`, `V/CampHaulTests.cs`, `V/CampEquipmentTests.cs` | `V/WarriorAllocationTests.cs` |
| 08-12 | `core/campaign/discovery/ExploredGround.cs` | `core/campaign/discovery/KnownPortals.cs`, `core/campaign/discovery/KnownPortal.cs`, `V/CampaignMapTests.cs`, `V/ExplorationTests.cs` |
| 08-13 | `F/world/FoundationAppearance.cs`, `F/world/FoundationActorArt.cs`, `F/rig/RigActor.cs`, `F/rig/RigBodies.cs`, `F/rig/RigMotion.cs`, `F/inventory/FoundationEquipmentProjection.cs`, `V/RigMotionTests.cs`, `F/world/AppearanceCast.cs`, `F/world/AppearanceTimeline.cs`, `V/AppearanceCastTests.cs`, `V/AppearanceTimelineTests.cs`, `V/HostileRowsTests.cs`, `F/inventory/EquipmentProjectionZombies.cs`, `S/survivors-rendered.cjs`, `S/survivors-drivers.test.cjs` | `F/world/FoundationAppearanceCrowd.cs`, `F/campaign/CrowdBudget.cs`, `V/CrowdBudgetTests.cs` |
| 08-14 | `core/combat/RunCombat.cs`, `core/combat/RunProjectiles.cs`, `core/combat/ProjectileKind.cs`, `core/snapshot/SnapshotHistoryValidation.cs`, `core/camp/territory/RunCampTerritory.cs`, `core/campaign/portals/PortalDamage.cs`, `F/inventory/FoundationEquipmentProjection.cs`, `F/sound/characters/SoundBows.cs`, `V/BowSoundTests.cs` | `V/PortalBarrierTests.cs` |
| 08-15 | `core/campaign/waves/RegularWaves.cs`, `core/campaign/waves/ReleaseQueue.cs`, `V/ZombieLoadoutTests.cs`, `V/CampaignDefinitionsTests.cs` | `core/campaign/waves/ZombieSpawner.cs`, `core/campaign/waves/DueSpawn.cs`, `core/campaign/waves/NearestPortals.cs`, `V/RegularWaveTests.cs`, `V/ReleaseQueueTests.cs` |
| 08-16 | `core/world/RunLocomotion.cs`, `core/camp/sites/RunCampSites.cs`, `core/campaign/zombies/ZombieMovement.cs`, `core/campaign/zombies/ZombieTargets.cs` | `core/campaign/zombies/NearThreats.cs`, `core/campaign/zombies/ZombieGoal.cs`, `V/ZombieTargetTests.cs` |
| 08-17 | `core/campaign/waves/PortalDefenders.cs`, `core/campaign/waves/PortalRetaliation.cs` | `V/PortalDefenseTests.cs`, `V/RetaliationTests.cs` |
| 08-18 | `core/combat/RunCombat.cs`, `core/combat/RunCombatDefinitions.cs`, `core/content/CombatDefinitionsReader.cs`, `core/camp/guards/RunCampGuards.cs`, `core/campaign/zombies/ZombieStrikes.cs`, `core/campaign/zombies/ZombieTargets.cs`, `V/ZombieTargetTests.cs` | `core/campaign/zombies/ContactSlots.cs` |
| 08-19 | `core/camp/RunCamp.cs`, `core/camp/actions/RunCampActions.cs`, `core/camp/CampActionStatus.cs`, `core/camp/people/CampActivityKind.cs`, `core/camp/actions/CampActionEligibility.cs`, `core/camp/duty/UpkeepDuty.cs`, `core/camp/RunCampPolicy.cs`, `core/camp/CampActionPhase.cs`, `core/projections/RunActionDispatch.cs`, `core/campaign/army/AssaultProgress.cs`, `F/camp/FoundationCampProtocol.cs`, `F/camp/CampRosterReader.cs`, `F/camp/CampRosterWording.cs`, `V/CampWireTests.cs`, `V/CampTabTests.cs`, `V/CampSeamTests.cs`, `V/CampAttachmentTests.cs` | `core/campaign/army/RallyOffer.cs`, `core/campaign/army/RallyActions.cs`, `core/campaign/army/AssaultDuty.cs`, `V/RallyOrderTests.cs` |
| 08-20 | `core/session/FoundationSession.cs`, `core/session/SessionCommands.cs`, `core/session/SessionAuthority.cs`, `core/session/SessionPostures.cs`, `core/campaign/outcome/OutcomeRules.cs` | `core/campaign/outcome/VictoryDismissal.cs`, `V/CampDefeatTests.cs`, `V/CampVictoryTests.cs`, `V/OutcomePrecedenceTests.cs` |
| 08-21 | `core/combat/RunCombat.cs`, `core/combat/RunProjectiles.cs`, `core/combat/ProjectileArrow.cs`, `core/combat/ProjectileImpact.cs`, `core/combat/ProjectileMark.cs`, `core/combat/CombatState.cs`, `core/projections/RunProjections.cs`, `core/snapshot/SnapshotCombatRecords.cs`, `core/snapshot/SnapshotArrowData.cs`, `core/snapshot/SnapshotImpactData.cs`, `core/snapshot/SnapshotHistoryValidation.cs`, `core/campaign/zombies/ZombieStrikes.cs`, `core/campaign/zombies/ZombieTargets.cs` | `core/combat/ProjectileType.cs`, `core/campaign/zombies/ZombieShots.cs`, `V/ZombieAmmunitionTests.cs`, `V/SpitAndAcidTests.cs` |
| 08-22 | `core/campaign/army/RallyOffer.cs`, `core/campaign/army/RallyActions.cs`, `core/campaign/army/AssaultDuty.cs`, `core/campaign/army/AssaultProgress.cs` | `core/campaign/army/RallyState.cs`, `V/AssaultReturnTests.cs` |
| 08-23 | `core/inventory/RunInventory.cs`, `core/camp/guards/RunCampGuards.cs`, `core/snapshot/SnapshotHistoryValidation.cs`, `core/snapshot/SnapshotPopulationValidation.cs`, `core/campaign/zombies/ZombieExit.cs`, `core/campaign/zombies/DawnRetreat.cs`, `core/campaign/zombies/ZombieTargets.cs`, `core/campaign/zombies/ContactSlots.cs`, `core/campaign/zombies/ZombieStrikes.cs`, `core/campaign/waves/NearestPortals.cs`, `core/campaign/CampaignChecks.cs`, `V/CampaignCostTests.cs`, `V/ZombieTargetTests.cs`, `V/CampaignDefinitionsTests.cs` | `core/campaign/zombies/FallenRows.cs`, `V/ZombieRetreatTests.cs` |
| 08-44 | `core/population/RunVitals.cs`, `core/camp/RunCampLoot.cs`, `core/camp/duty/HaulDuty.cs`, `core/camp/RunCampSafety.cs`, `core/combat/RunTrajectoryContact.cs`, `V/CampaignCostTests.cs` | `V/FarCrowdTests.cs` |
| 08-24 | `core/projections/CampProjections.cs`, `core/projections/RunProjections.cs`, `F/camp/FoundationCampProtocol.cs`, `F/network/FoundationProtocol.cs`, `F/network/ProtocolFrame.cs`, `F/session/FoundationPublicWorld.cs`, `F/session/FoundationCoordinator.cs`, `F/inventory/FoundationEquipmentProjection.cs`, `F/camp/cues/CampArtCatalog.cs`, `F/camp/cues/FoundationCampWorld.cs`, `F/campaign/CampaignWorld.cs`, `V/CampWireTests.cs`, `V/CampFixtureTests.cs`, `V/CampaignDefinitionsTests.cs`, `S/camp-headless.cjs`, `S/camp-headless-lan.cjs`, `S/camp-lan.cjs`, `S/camp-solo.cjs`, `core/projections/HostileProjections.cs`, `F/inventory/EquipmentProjectionArrow.cs`, `F/inventory/EquipmentProjectionImpact.cs`, `F/world/AppearanceTimeline.cs`, `F/world/StuckArrows.cs`, `F/world/FoundationAppearance.cs`, `F/sound/characters/SoundBows.cs`, `V/HostileRowsTests.cs`, `V/WorldProportionTests.cs`, `V/AppearanceTimelineTests.cs`, `V/StuckArrowsTests.cs`, `V/BowSoundTests.cs`, `S/camp-drivers.test.cjs`, `S/survivors-headless.cjs`, `S/survivors-drivers.test.cjs`, `core/campaign/definitions/ProgressionReader.cs` | `core/projections/CampaignProjections.cs`, `F/campaign/CampaignProtocol.cs`, `V/CampaignWireTests.cs`, `F/campaign/PortalRow.cs`, `F/campaign/RallyRow.cs`, `F/campaign/OutcomeRow.cs` |
| 08-25 | `core/campaign/definitions/ZombieReader.cs`, `F/campaign/surfaces/SplashView.cs` | `F/campaign/EffectLedger.cs`, `F/campaign/EffectKind.cs`, `F/campaign/EffectSource.cs`, `F/campaign/EffectPicture.cs`, `V/EffectLedgerTests.cs` |
| 08-26 | `F/campaign/surfaces/PortalView.cs`, `F/camp/cues/FoundationCampWorld.cs` | `F/campaign/PortalStage.cs`, `F/campaign/PortalLook.cs`, `F/campaign/PortalFlash.cs`, `V/PortalStageTests.cs` |
| 08-27 | `F/campaign/surfaces/BackdropView.cs`, `F/hud/FoundationHudState.cs`, `F/hud/HudStateClockView.cs`, `F/hud/HudPaneVitals.cs`, `F/hud/HudPaneCover.cs`, `F/hud/HudRunScene.cs`, `F/automation/FoundationDiagnostics.cs`, `T/asset-pipeline/cases/text-data.cjs`, `D/text/en.json`, `D/text/expanded.json`, `D/packs/text-data.json`, `D/packs/delivery.json`, `D/packs/compatibility.json`, `D/pack-index.json`, `docs/content/fields.md`, `V/CampaignHudTests.cs`, `V/CampClockTests.cs`, `V/CampCopyTests.cs`, `S/camp-headless.cjs`, `S/camp-solo.cjs`, `S/camp-drivers.test.cjs` | `F/campaign/SkyCycle.cs`, `F/campaign/SkyLook.cs` |
| 08-28 | `F/campaign/surfaces/MapStrip.cs`, `F/campaign/surfaces/MapWindow.cs` | `F/campaign/MapModel.cs`, `F/campaign/MapContent.cs`, `F/campaign/MapMarker.cs`, `F/campaign/MapToken.cs`, `F/campaign/MapLayout.cs`, `V/MapViewTests.cs` |
| 08-29 | `F/camp/FoundationCampInteraction.cs`, `F/camp/CampWindowSignal.cs`, `F/camp/tabs/FoundationCampWindow.cs`, `F/campaign/surfaces/RallyPanel.cs`, `F/campaign/surfaces/RallyBanner.cs` | `F/campaign/RallyPrompt.cs`, `F/campaign/RallyReach.cs`, `F/campaign/RallyOfferView.cs`, `F/campaign/RallyText.cs`, `F/campaign/RallyView.cs`, `V/RallyPromptTests.cs` |
| 08-30 | `F/FoundationRoot.cs`, `F/menu/FoundationMenu.cs`, `F/world/FoundationWorldInput.cs`, `F/inventory/FoundationInventoryWorkspace.cs`, `F/campaign/surfaces/OutcomeCard.cs`, `F/campaign/surfaces/DefeatScreen.cs`, `F/RootScene.cs`, `F/menu/FoundationRunMenu.cs`, `F/menu/RunMenuModel.cs`, `V/RunMenuModelTests.cs`, `F/campaign/surfaces/CampaignArt.cs`, `F/session/FoundationHostAdmission.cs`, `F/FoundationCopy.cs`, `core/population/RunSuccession.cs`, `core/session/SessionRevisions.cs`, `V/CampDefeatTests.cs` | `F/campaign/OutcomeState.cs`, `V/OutcomeCardTests.cs`, `V/CampaignSurfaceTests.cs`, `F/campaign/OutcomeView.cs`, `F/campaign/OutcomeChoice.cs`, `F/campaign/OutcomeLayout.cs`, `F/campaign/OutcomePointer.cs` |
| 08-31 | `core/session/FoundationSession.cs`, `core/projections/RunActionDispatch.cs`, `core/combat/RunCombatFixture.cs`, `core/combat/CampCombatFixture.cs`, `F/automation/FoundationAutomation.cs` | `core/projections/CampaignAudit.cs`, `V/CampaignFixtureTests.cs` |
| 08-32 | `F/camp/audio/FoundationCampAudio.cs`, `F/camp/audio/CampAudioPlayer.cs`, `F/automation/FoundationAutomation.cs`, `F/automation/FoundationDiagnostics.cs`, `F/automation/FoundationDrawObserver.cs`, `F/campaign/CampaignObservation.cs`, `F/camp/audio/CampAudioRoute.cs`, `F/sound/characters/SoundBows.cs`, `F/sound/characters/SoundStrikes.cs`, `F/sound/characters/SoundTerrain.cs`, `F/network/HostileRows.cs`, `F/session/FoundationFixtureEntry.cs`, `F/sound/characters/SoundWall.cs`, `F/sound/characters/SoundWalls.cs`, `V/CharacterSoundTests.cs`, `V/BowSoundTests.cs` | `F/campaign/CampaignSounds.cs`, `F/automation/CampaignAuditFile.cs`, `V/CampaignSoundTests.cs`, `F/campaign/WireReport.cs`, `F/automation/FrameLogRule.cs`, `F/automation/FrameBrief.cs`, `V/CampaignFixtureTests.cs` |
| 08-33 | `core/campaign/CampaignChecks.cs` | `V/CampaignCoherenceTests.cs`, `V/CampaignConvergenceTests.cs` |
| 08-34 | `T/game-tests/catalog.json`, `T/game-tests/catalog.test.cjs`, `S/campaign-drivers.test.cjs` | `P8/08-SCENARIOS.md`, `S/campaign-headless.cjs` |
| 08-35 | `T/game-tests/catalog.json`, `T/game-tests/catalog.test.cjs`, `S/campaign-drivers.test.cjs`, `S/campaign-headless.cjs`, `P8/08-SCENARIOS.md` | — |
| 08-36 | `T/game-tests/catalog.json`, `T/game-tests/catalog.test.cjs`, `S/campaign-drivers.test.cjs`, `S/campaign-headless.cjs`, `P8/08-SCENARIOS.md` | — |
| 08-37 | `T/game-tests/catalog.json`, `T/game-tests/catalog.test.cjs`, `T/game-tests/basic.cjs`, `S/campaign-drivers.test.cjs`, `S/campaign-headless.cjs`, `P8/08-SCENARIOS.md` | `S/campaign-headless-lan.cjs`, `S/campaign-prohibitions.cjs`, `S/campaign-prohibitions.test.cjs`, `S/campaign-prohibitions/acid-effect.bad.json`, `S/campaign-prohibitions/acid-effect.good.json`, `S/campaign-prohibitions/death-loot.bad.json`, `S/campaign-prohibitions/death-loot.good.json`, `S/campaign-prohibitions/defender-cue.bad.json`, `S/campaign-prohibitions/defender-cue.good.json`, `S/campaign-prohibitions/difficulty.bad.json`, `S/campaign-prohibitions/difficulty.good.json`, `S/campaign-prohibitions/hidden-place.bad.json`, `S/campaign-prohibitions/hidden-place.good.json`, `S/campaign-prohibitions/living-count.bad.json`, `S/campaign-prohibitions/living-count.good.json`, `S/campaign-prohibitions/rally-charge.bad.json`, `S/campaign-prohibitions/rally-charge.good.json`, `S/campaign-prohibitions/retaliation-notice.bad.json`, `S/campaign-prohibitions/retaliation-notice.good.json` |
| 08-38 | `T/game-tests/catalog.json`, `T/game-tests/catalog.test.cjs`, `S/campaign-drivers.test.cjs`, `S/survivors-rendered.cjs`, `P8/08-SCENARIOS.md` | `S/campaign-solo.cjs` |
| 08-39 | `T/game-tests/catalog.json`, `T/game-tests/catalog.test.cjs`, `S/campaign-drivers.test.cjs`, `P8/08-SCENARIOS.md` | `S/campaign-lan.cjs` |
| 08-40 | `core/docs/README.md`, `src/godot-game/game/docs/README.md`, `V/docs/README.md`, `docs/workflow/local-testing.md`, `core/camp/CampActionPhase.cs`, `V/WarriorAllocationTests.cs`, `V/ZombieTargetTests.cs`, `S/survivors-drivers.test.cjs`; fixes in any file | `P8/08-REVIEW.md` |
| 08-41 | `P8/08-REVIEW.md`, `D/pack-index.json`, `D/packs/delivery.json`, `T/asset-pipeline/required-cases.json`; conflicts of the `dev` merge | — |
| 08-42 | Repairs only | `P8/08-RENDERED-EVIDENCE.md` |

### 3.1 Single-writer order

A file is written in this order. Every file with two or more writers is here, except the section files under `core/campaign/`, `F/campaign/` and the plans' own test classes, whose order follows from the table above.

| File | Order |
| --- | --- |
| `core/session/SessionRevisions.cs` | 01 → 06 → 30 |
| `core/session/SessionCommands.cs` | 06 → 20 |
| `core/session/SessionAuthority.cs` | 08 → 10 → 20 |
| `core/session/FoundationSession.cs` | 20 → 31 |
| `core/inventory/RunInventory.cs` | 01 → 43 → 23 |
| `core/inventory/ItemIndex.cs`, `core/camp/RunCampEquipment.cs` | 01 → 43 |
| `core/camp/CampActionPhase.cs` | 19 → 40 |
| `V/CampaignCostTests.cs` | 01 → 43 → 23 → 44 |
| `core/camp/RunCampLoot.cs`, `core/camp/duty/HaulDuty.cs` | 01 → 44 |
| `core/content/CombatDefinitionsReader.cs` | 04 → 18 |
| `core/population/RunVitals.cs` | 01 → 10 → 44 |
| `core/world/RunLocomotion.cs` | 06 → 10 → 16 |
| `core/camp/RunCampPolicy.cs` | 01 → 06 → 11 → 19 |
| `core/camp/guards/RunCampGuards.cs` | 18 → 23 |
| `core/combat/CombatState.cs` | 06 → 21 |
| `core/combat/RunCombat.cs` | 10 → 14 → 18 → 21 |
| `core/combat/RunProjectiles.cs` | 06 → 14 → 21 |
| `core/snapshot/SnapshotHistoryValidation.cs` | 10 → 14 → 21 → 23 |
| `core/snapshot/SnapshotPopulationValidation.cs` | 10 → 23 |
| `core/projections/RunProjections.cs` | 08 → 21 → 24 |
| `core/projections/RunActionDispatch.cs` | 19 → 31 |
| `F/network/FoundationProtocol.cs`, `F/network/ProtocolFrame.cs`, `F/session/FoundationPublicWorld.cs` | 08 → 24 |

| `F/network/HostileRows.cs` | 08 → 32 |
| `core/projections/HostileProjections.cs` | 08 → 24 |
| `V/HostileRowsTests.cs` | 08 → 13 → 24 |
| `F/camp/FoundationCampProtocol.cs` | 19 → 24 |
| `F/inventory/FoundationEquipmentProjection.cs` | 08 → 13 → 14 → 24 |
| `F/sound/characters/SoundBows.cs`, `V/BowSoundTests.cs` | 14 → 24 → 32 |
| `F/camp/cues/FoundationCampWorld.cs` | 24 → 26 |
| `F/world/FoundationAppearance.cs` | 09 → 13 → 24 |
| `F/world/AppearanceTimeline.cs`, `V/AppearanceTimelineTests.cs` | 13 → 24 |
| `F/RootScene.cs`, `F/world/FoundationWorldInput.cs` | 09 → 30 |
| `F/automation/FoundationDiagnostics.cs` | 09 → 27 → 32 |
| `F/automation/FoundationDrawObserver.cs` | 09 → 32 |
| `F/automation/FoundationAutomation.cs` | 31 → 32 |
| `T/asset-pipeline/cases/text-data.cjs`, `D/text/en.json`, `D/text/expanded.json`, `D/packs/text-data.json`, `D/packs/compatibility.json`, `docs/content/fields.md` | 03 → 05 → 27 |
| `D/pack-index.json`, `D/packs/delivery.json` | 03 → 05 → 27 → 41 |
| `V/CampWireTests.cs` | 08 → 19 → 24 |
| `V/CampCopyTests.cs` | 05 → 27 |
| `V/CampaignHudTests.cs` | 05 → 09 → 27 |
| `V/CampaignDefinitionsTests.cs` | 04 → 15 → 24 |
| `V/ZombieLoadoutTests.cs` | 07 → 15 |
| `V/ZombieTargetTests.cs` | 16 → 18 → 40 |
| `V/WarriorAllocationTests.cs` | 11 → 40 |
| `V/CampDefeatTests.cs` | 20 → 30 |
| `V/CampaignFixtureTests.cs` | 31 → 32 |
| `S/camp-drivers.test.cjs` | 09 → 24 → 27 |
| `S/camp-headless.cjs`, `S/camp-solo.cjs` | 24 → 27 |
| `S/survivors-headless.cjs` | 08 → 24 |
| `S/survivors-rendered.cjs` | 13 → 38 |
| `S/survivors-drivers.test.cjs` | 13 → 24 → 40 |
| `P8/08-REVIEW.md` | 40 → 41 |
| `T/game-tests/catalog.test.cjs`, `S/campaign-drivers.test.cjs` | 02 → 34 → 35 → 36 → 37 → 38 → 39 |
| `T/game-tests/catalog.json`, `P8/08-SCENARIOS.md` | 34 → 35 → 36 → 37 → 38 → 39 |
| `S/campaign-headless.cjs` | 34 → 35 → 36 → 37 |

One writer only: `RootCampaign`, `FoundationHud`, `FoundationSpectatorPanel` and the test project file (09); the HUD clock files with `HudPaneCover` (27); `FoundationCoordinator` and `CampArtCatalog` (24); `FoundationCampWindow` (29); `SoundWall` and `SoundWalls` (32); `FoundationHostAdmission`, `FoundationCopy` and `RunSuccession` (30); `FoundationInventoryWorkspace`, `FoundationMenu`, `FoundationRoot`, `FoundationRunMenu` and `RunMenuModel` (30); `FoundationCampInteraction` (29); `RunCampPayment`, `CampCandidate` and `CampInterval` (06).

Differences from the order table of the research:

- `SessionCommands`, `CombatState` and `RunLocomotion` start with 08-06, because it writes `SessionRevisions` last and needs their new arguments.
- `FoundationSession` stays 20 → 31. `FoundationCoordinator` is written by 08-24 only.
- `FoundationWorldInput` and `RootScene` go to 08-30 after 08-09, for clicks and drags that start or end on the card. Only 08-30 writes `FoundationInventoryWorkspace`; it has 475 of 500 lines and no free method, so the rule "Dragging from a panel" lives in `OutcomePointer` and the file gets lines inside `Input` only.
- `FoundationDiagnostics` has 08-27 between 08-09 and 08-32, because the clock record loses its remaining time.
- The content files get 08-27 as a third writer, for the two clock rows.
- `S/camp-drivers.test.cjs` goes 09 → 27, and the older camp drivers 24 → 27.

### 3.2 Types without room

The limits are 500 lines, 20 methods with constructors, and 15 fields per type. These types take one call to a new type and nothing more. The client numbers are those of the tree with #38 and #40:

| Type | State today |
| --- | --- |
| `RunCamp`, `RunCampSupplies`, `CampEconomyActions`, `CampaignFields`, `FoundationInventoryWorkspace`, `FoundationMenu`, `CampArtCatalog` | 20 of 20 methods |
| `FoundationWorldInput` | 20 of 20 methods and 15 of 15 fields |
| `FoundationSpectatorPanel`, `InventoryPanePointer`, `FoundationCampWindow` | 15 of 15 fields |
| `RunCampPolicy`, `UpkeepDuty`, `SessionCalls`, `JsonFields`, `CampPeopleTab`, `FoundationDrawObserver`, `FoundationEquipmentProjection`, `HudRunScene`, `RootScene`, `CampaignChecks`, `FoundationCampProtocol` | 19 methods |
| `FoundationSession` | 19 methods in a debug build |
| `CampPeopleTab`, `FoundationCampWindow`, `FoundationRoot`, `FoundationInventoryWorkspace` | 499, 497, 477 and 475 lines |
| `RunSnapshotCodec.Decode` | It uses 40 other types, which is the limit |

[08-MERGE-NOTES.md](08-MERGE-NOTES.md), sections 4 and 10.4, has the numbers of all types near a limit.

## 4. Pull requests #36, #38 and #40

#36 is merged: `ef7ca704` of `dev` came into this branch with `b467f4b4`. #38 (new look of the screens inside a run, `8c05fd5b` of `dev`) is merged too. #40 (visual fixes and wall sounds, `da159fd9` of `dev`) is merged after 08-44 and before the first client plan. [08-MERGE-NOTES.md](08-MERGE-NOTES.md) has the new names, the sizes and what changed for each plan; section 10 is about #38. No plan waits for a pull request any more. These facts stay important:

| Fact | Plans |
| --- | --- |
| Arrows fall. A player shoots with the strength of the draw, everybody else at full speed on the low arc. Tests aim with `V/BowShots.cs` | 14, 17, 19, 21, 23, 33, 35, 36 |
| Ground contact and end rows exist (section 2.3). 08-14 makes the kind `Portal` valid in the client | 14, 21, 24, 25, 32 |
| `RunCombat.Prepare` turns the attacker to the aim. A hostile strike with an aim and without a bow is shown and heard as a spit, so a melee strike of a zombie has no aim | 18, 19, 21 |
| One controls line for all roles: `Move: A / D or arrows. M: Map. Esc: Menu.` | 09 |
| Input owners from the outside: in-run menu, campaign, bag, camp window, inventory | 09, 28, 29, 30 |
| With only the card open, Escape opens the in-run menu, and **Main menu** uses its question. An open menu closes on a defeat (U-34) | 30, 38 |
| A blow at a wall or a building has its sound from #40; the portal gets it in 08-32 (U-35, U-39) | 18, 32 |
| The inventory and the camp window cover the screen; the campaign surfaces take the new look, and the strip is hidden under these two (U-49) | 27 to 30, 38, 39 |
| The world shows from the first public world with the own survivor on. Characters and corpses are children of `RunAppearance` on layer 5, survivors 2 above zombies; arrows in the ground are on layer 1 (#40) | 13, 25, 26, 27, 29 |
| The notice "Control transferred" stands 8 px below the world hint (#40) | 27, 30, 39 |
| `settled(read)` in `T/game-tests/headless.cjs` is the rule for reading a file that the game writes (#40) | 34 to 39 |
| `resetRun` and the window drivers leave a run through the in-run menu (section 2.9) | 34 to 39 |
| A saved run holds no end rows, no drawn bow and no open bag | 23, 33 |

Rules for each later merge of `dev`; 08-41 plans the next one, with what `dev` got after `da159fd9`:

1. Generated data files are never merged by hand. They are generated again after the merge.
2. After the merge run the strict build, `basic.repository`, the coherence, wire and definitions classes, and the content gates if a content file changed.

The merge of #40 changes `F/RootScene.cs` and `F/inventory/EquipmentProjectionSubject.cs` on both sides, and all content hashes. So the hash chain and the bindings run again after it.

## 5. Authoring groups

Six authors write in parallel. Each reads this page, its plans' sections in the appendices, and the pattern sections for its files.

| Group | Plans | Theme | Main sources |
| --- | --- | --- | --- |
| G1 | 01, 02, 03, 04, 05, 06, 07 | Cost, data, text, root, belongings | Core 1, 3.7, 7, 8; Tests 1 to 3, 5; UI "Copywriting Contract" |
| G2 | 10, 14, 15, 16, 17, 18, 21, 23 | Zombies, portals and waves | Core 3, 4, 7 |
| G3 | 11, 12, 19, 20, 22, 31, 33 | Army, exploration, outcomes, fixtures, coherence | Core 5, 6, 9; Tests 7.3 |
| G4 | 08, 09, 13, 24, 32 | Wire, client frame, crowd, observations | Client 1, 2, 6, 10, 12; UI "Values the host sends" |
| G5 | 25, 26, 27, 28, 29, 30 | Views | Client 4 to 9; the UI contract, by heading |
| G6 | 34, 35, 36, 37, 38, 39, 40, 41, 42 | Scenarios, review, phase end | Tests 4, 6 to 9, 11; [08-VALIDATION.md](08-VALIDATION.md) |

Rules for all authors:

- The UI contract is approved (`2be34239`). Refer to its sections by heading. Do not copy its coordinates or texts into a plan; the executor reads them there.
- Every plan starts with a `type="tracer"` task that runs end to end. Two to four tasks; 08-30 has five.
- `must_haves` holds the plan's edges, its UI rows and, in 08-37, the eight prohibitions with check target and both subjects. Edges E026, E057, E099 and E161 are backstop truths; their tests are written from the specification text.
- Every plan has the section "Artifacts this phase produces" and a threat table with the IDs of section 2.10.
- Decisions are cited as D-01 to D-12 in the objective or a task.
- A changed pin of a test of `dev` names its decision: U-02, U-15, U-18, U-19, U-23, U-24, U-37 or U-46, or a later entry of the same kind. No other pin changes. A test that this phase wrote itself follows U-43.

## 6. Checks of each plan

The creator's rule: build after every plan, all tests once at the end. The commands are in [08-VALIDATION.md](08-VALIDATION.md).

| Plan | Checks |
| --- | --- |
| Every plan | Strict build; `basic.repository`; the plan's new and directly affected test classes |
| 01, 08, 13, 15, 23, 43, 44 | Also the measurement named in the plan, in a Release build |
| 02 | Also its self-tests and `catalog.test.cjs`. The hub opens a window, so its rows run first in 08-42 |
| 03, 05, 27, 41 | Also the bindings check and the 13 content cases |
| 09, 24, 27 | Also `camp-drivers.test.cjs` and, for changed headless camp rows, those rows once |
| 34, 35, 36, 37 | Also every new headless row once on the final code of the plan, `catalog.test.cjs`, the self-tests; 37 also the prohibition target with all subjects |
| 38, 39 | Also the self-tests of the judges. No window opens |
| 40 | Every new headless driver, `gameplay-checks` and `lan-checks` without a window, `survivors.packaged`, `verification.state`, all pure tests and the edge census, once |
| 42 | The phase-end run |

- No plan before 08-40 runs the full suite, a whole tier or a whole older group.
- No game window opens before the review of 08-40 is clean.
- After each wave the time of `basic.pure` is measured once. Its limit is 240 s and stays.
- New headless drivers run once when they are written, because in Phase 7 untested drivers caused 19 of the 23 failures of the first full run.

## 7. Coverage audit

| Source | Result |
| --- | --- |
| Goal and five success criteria of the ROADMAP | Covered. Criterion 3 still speaks of "every surviving portal", warnings and caps; the locked specification replaced that, and 08-03 corrects the text |
| 19 requirement IDs and R20 to R23 | Each has an owner in section 1 |
| 57 acceptance checks, 164 edges | Checked with a script: each check at least once, each edge exactly once |
| 8 prohibitions | 08-37, table in [08-VALIDATION.md](08-VALIDATION.md) |
| D-01 to D-12, U-01 to U-19 | Tables in section 1. U-01 is this outline itself. U-20 and all later entries name their plans in [08-DECISIONS.md](08-DECISIONS.md) |
| Research seams S1 to S16, threats T1 to T11 | Sections 2 and 2.10 |
| Left out on purpose | Durable saves, loading, late join, full settings and text catalog (Phase 9); four-player window runs (Phase 11); everything that #36 delivered |

## 8. Open points

| Point | Handling |
| --- | --- |
| The phase story is written here, not by the creator | It restates the ROADMAP goal. The orchestrator can change it before the plans are written |
| The step target with 500 corpses in the morning was not reached in the research prototype (29.8 ms) | 08-01 measures it. If the target is missed, the plan stops and reports. It does not move the target |
