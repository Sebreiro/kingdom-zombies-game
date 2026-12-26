# Phase 8: Zombie campaign and outcomes - Research

**Researched:** 2026-12-22, code at `d48b9028` (branch `feature/08-zombie-campaign-and-outcomes`)
**Domain:** Host-authoritative Godot 4.7.2 / C# campaign simulation, LAN projection, campaign interface and its proof
**Confidence:** HIGH for existing code and data, MEDIUM for the design proposals (no line of them was built), LOW items are in the [assumptions log](#assumptions-log)

This document is enough to plan from. Three appendices hold the detail:

| Appendix | Content |
| --- | --- |
| [08-RESEARCH-CORE.md](08-RESEARCH-CORE.md) | Core simulation: step order, wave algorithm, measurements, one row per edge and acceptance check (core side) |
| [08-RESEARCH-CLIENT.md](08-RESEARCH-CLIENT.md) | Client and LAN protocol: views, input, wire sizes, one row per edge and acceptance check (client side) |
| [08-RESEARCH-TESTS.md](08-RESEARCH-TESTS.md) | Data tables, specification lines to amend, catalog, drivers, durations, scenario list |

"Core 7.3" means section 7.3 of the core appendix. "Client" and "Tests" work the same way. Paths are relative to `src/godot-game/`, and `F/` means `game/foundation/`. Tags: `[VERIFIED: file:lines]` was read in the source, `[CITED: …]` comes from a project document, `[ASSUMED]` was not checked. Design advice is marked **Proposal**.

<user_constraints>
## User Constraints (from CONTEXT.md)

Copied word for word from [08-CONTEXT.md](08-CONTEXT.md). [08-SPEC.md](08-SPEC.md) is locked and wins over everything else.

### Locked Decisions

#### Campaign map and clock

- **D-10:** Frame the complete authored axis in the compact minimap so camp, both sides and explored landmarks stay in stable positions. Use the same shared discoveries in the expanded full-world map. Preserve the Phase 6 spectator camera rules and the specification's exploration limits.
- **D-10:** Use M to toggle the expanded map and Escape to close it. The map follows the inventory and camp input rules while open. It consumes movement, attacks, quick-food keys and world interactions while authoritative time, threats and other actors continue. Close or change focus without passing old input through to the world.
- **D-10:** Show the current day, daylight or night, and campaign stage in the HUD. Convey progress through the game background. The sun moves left to right from dawn to dusk and the moon moves left to right from dusk to dawn. Both follow authoritative campaign time. Use the sky motion in place of a countdown or progress bar.

#### Retaliation and portal destruction

- **D-08:** For each permanent portal destruction, retaliation is ready immediately once that gameplay moment is resolved. Use the selected closest surviving portal on each nonempty side and the locked per-source release rules. An active release finishes before another starts. Keep same-moment destructions distinct, the trigger-time generation inputs, the normal release window and destroyed-source cancellation. Remove the old ten-second lead and dedicated retaliation warning, banner, countdown, cue and sound.
- **D-09:** Show portal destruction through its world effect and permanent ruins and update the known map marker. The destruction emits no separate message to nearby players or the camp. Keep unknown sites hidden. The last portal still triggers the normal campaign outcome.
- The separately specified two-second defender delay remains silent. Other required critical feedback retains its own display rules.

#### Contextual rally control

- **D-11:** Give each physical rally a compact nearby prompt with one contextual action. The player approaches the desired rally and commands that rally's side. Show the side being acted on. Use one fresh activation to select and send the ready squad at the displayed carried-money price. Revalidate access, target, price, readiness and side slot when the host accepts the order.
- **D-11:** Show stationed and ready counts, the planned melee/archer composition with applicable fill-ins, the next known portal and the price. Use counts and roles in place of a named roster. Display the specific reason beside an unavailable Send action on approach.
- **D-11:** For an active assault, the same action becomes **Recall squad**. One press recalls for free. While members return, show a disabled **Returning** status and how many warriors are still on the way. A new send becomes available after the return is complete and the normal requirements are met. Existing squad, payment, and ordinary travel rules apply.

#### Victory and defeat

- **D-12:** Show a compact victory card with the result, the surviving-enemy warning and the established actions. Movement and combat remain usable outside the card when gameplay owns input. Card clicks apply only to the card. If map, inventory or a camp panel is open, place the card above it and retain that panel and its input ownership.
- **D-12:** Solo Continue closes the card locally. In LAN, the host's Continue dismisses it for everyone without pausing or restarting the run. Main menu follows the existing host and guest session behavior. Keep the award and the card's dismissal distinct so restoration or repeated updates preserve the current presentation.
- **D-12:** Defeat ends active play and presents the day, whether the main building fell, whether no living controlled or eligible recruits remained, and both causes when both apply in the same resolved moment. Show any earlier victory. Preserve the existing menu and new-run flow and Phase 9's ownership of loading earlier saves.

### Claude's Discretion

Choose the exact placement, dimensions, visual treatment and localized wording for the map, sky, rally prompt and outcome card within the selected behavior. Resolve overlapping interaction ranges through the normal targeted interaction rules, keeping the prompt and committed action bound to the same physical rally. The creator's choice specifies direct per-rally interaction. The exact tie handling was left to planning. Use safe focus transitions and an unambiguous way to show the host-only Continue action to guests.

### Deferred Ideas (OUT OF SCOPE)

No new backlog ideas were added. Durable saves, load, late join and complete settings remain under Phase 9.
</user_constraints>

<phase_requirements>
## Phase Requirements

The plan numbers are those of the [merged plan list](#merged-plan-decomposition).

| ID | Description (short) | Spec | Research support | Owning plans |
| --- | --- | --- | --- | --- |
| COMBAT-04 | NPCs and zombies use real arrows, refill from carried reserves, fall back to gear or fists | R06 | `RunCombatRefill` works on any survivor row and never looks at the stash (Core 3.8) | 21 |
| COMBAT-07 | Spit stops at the first eligible hit; bloater acid is only a picture | R07 | Contact order and ties exist; projectile type and rules are new (Core 3.5). Burst and stain come from the corpse row (Client 6.4) | 21, 25 |
| RUN-05 | Main destroyed, or no living controlled or eligible survivor: defeat | R17 | `RunSuccession.Defeated` is the exact rule but only a view word today (Core 6) | 20, 30 |
| RUN-06 | Last portal destroyed: victory, and play goes on | R18 | One outcome check per settle (Core 6) | 20, 30 |
| RUN-07 | Same moment: defeat wins; an earlier victory stays recorded | R19 | One resolved moment is one publication (Core 1.2, 7.3) | 20, 30 |
| WORLD-01 | Full authored map with six portals and all sites | R01 | Almost complete today; needs its proof (Core 2) | 12 |
| WORLD-02 | Living portals block survivors at all jump heights and let zombies through; destroyed ones open for good | R02 | Barriers follow `TerritoryPortal.Active`; destruction in play is new (Core 3.4, 4) | 14, 26 |
| WORLD-03 | 600 s day, 300 s night, opening grace, stage every three days | R03 | Clock and dawn receipts exist; stage and night actions are new (Core 1.5) | 06, 27 |
| ZOMB-01 | Seven archetypes with their own behavior and real gear | R04 | One profile per role replaces global limits (Core 3.3, 3.6) | 10, 16, 18, 21, 13 |
| ZOMB-02 | Money, clothing and guarantees before optional loot, at creation | R05 | Pure generator with a fixed roll order and one batch insert (Core 3.7) | 07 |
| ZOMB-03 | Independent editable progression, no player scaling, no change of living zombies | R08 | Reader for DT-12 to DT-15; inputs stored by value (Core 7.1, Tests 1) | 03, 04, 15 |
| ZOMB-04 | Regular wave at the nearest living portal of each side | R09 | `RunCampClock.Segments` gives exact nightfalls (Core 7.3) | 15 |
| ZOMB-05 | Damage provokes defenders after a silent delay | R10 | Portal hits copy the wildlife branch (Core 3.4, 7) | 17 |
| ZOMB-06 | One extra retaliation wave per destruction and side, at once | R11 | Sources are chosen after all destruction of the moment (Core 7.3) | 17 |
| ZOMB-07 | One release per portal, priority, expiry, no living limit | R12 | Release loop with exact times (Core 7.4) | 15 |
| ZOMB-08 | Dawn retreat with belongings, no loot on exit, ends after the last portal | R13 | Exact stop position; full removal of the row (Core 7.5, 7.6) | 23 |
| ARMY-01 | Warriors share the sides and fall back with the border | R14 | Side and rebalance mark are new state (Core 5.2) | 11 |
| ARMY-02 | Paid squad of eight against the next portal of the side | R15 | Existing payment, receipts and eligibility rows (Core 5.3, 5.4, Client 8) | 19, 29 |
| ARMY-03 | Free recall, ordinary return, slot stays busy | R16 | Order phases Outbound and Returning (Core 5.4) | 22, 29 |

Four delivery obligations have no ID of their own: R20 exploration and map (plans 12, 24, 28), R21 campaign interface (05, 09, 25 to 30, 32), R22 coherent state (33), R23 proof (31 to 42).
</phase_requirements>

## Summary

The camp of Phase 7 is a good base. One host owns one immutable state root. Each step and each accepted command replaces it in one assignment. Zombies can be ordinary survivor rows, so combat, items, corpses and loot work for them without new code. Missing are everything that makes a campaign: portal health, waves, zombie decisions, wall blocking, warrior sides, rallies, exploration and outcomes. Four data tables of the campaign (DT-12 to DT-15) are not loaded by the game at all.

Three problems decide the order of the work. **First, cost.** One 16 ms step takes 84 ms today with 100 survivors and 300 walking zombies, and 2,100 ms on a morning with 100 corpses. A scratch prototype with one item index and two small fixes brought these to 9.5 ms and 6 ms with equal snapshots in four compared runs. The host also builds the whole public world twice per frame, and that build costs about 20 ms at this size. Both must be fixed before the campaign is built on them. **Second, one content owner.** Configuration, specification text and two gate scripts check each other, so they change in one plan. **Third, a parallel pull request.** Draft #36 changes 239 files, among them combat, snapshots, protocol, the in-run menu and most drivers.

The design has one new aggregate `core/campaign/` beside the camp, one place that settles every rule about "what happens first", and one new group of client classes `F/campaign/`.

**Primary recommendation:** 42 plans in 20 waves: step cost, then data and loader, then one seam plan that creates every campaign section with empty behavior, then core rules, then the wire contract, then the client views, then fixtures and drivers in small plans, and one review and one phase-end run at the end.

## Decisions That Bind the Plan

[08-DECISIONS.md](08-DECISIONS.md) answers the open questions of the appendices. In short:

| Entry | What a planner must do |
| --- | --- |
| U-01 | Follow 08-SPEC and 08-CONTEXT. Old paths in them map to the current tree (`src/core/FoundationSession.cs` is now `core/session/FoundationSession.cs`, `content/` is `game/content/`). |
| U-02 | Remove the countdown from the HUD clock. Keep "Night is close" for the last 30 s, without a number. Change the pinned tests in the same plan and name U-02 as the reason. |
| U-03 | Do not wait for #36, do not merge its branch, do not build its features. Fetch `origin/dev` before every wave and merge it when #36 has landed. New drivers reset a run through one shared helper. |
| U-04 | Only warriors allocated to the rally's side join. Send is blocked with "No known portal on this side" while the next living portal is unexplored. |
| U-05 | A portal is free again at the end of the release window, not at the last spawn. |
| U-06 | Completed living walls block zombies. A tower is exposed when no such wall is between. A portal is threatened while a living survivor is within 16 u of it or 12 u of the defender. Bows and spit are used within 12 u; spit also reaches blocking structures and the main building up to 16 u. New numbers go into the configuration. |
| U-07 | After a defeat time stops, commands are refused, the last state is still sent, leaving works. The defeat step finishes its clock work. New run for solo and host only. |
| U-08 | Remove a dead zombie's row together with its emptied corpse. |
| U-09 | Step cost comes first. Target: median of at most 16 ms with 300 zombies, 100 survivors, 500 corpses, Release build, development PC. |
| U-10 | Move the DT-15 field documentation to the schema folder. Rename the defender field to `delaySeconds`. Remove caps, retaliation warning and "every surviving portal", and make the loader refuse them. Loader errors name file, field, value and reason. One amendment section with the next free 17.x number. Map key M. |
| U-11 | Headless LAN: host and three guests. Window LAN: host and one guest. All 11 hand-off rows become required. Impact entry for `asset-data`. Eight prohibition proofs with a bad and a good subject, and the same judges on live rows. `basic.pure` keeps its 240 s limit. |
| U-12 | Rally without a wall at ±9 u. Destruction sound only inside hearing range. No portal loop sound. No zombies on the maps. Continue is a direct host call. Escape never leaves the run while only the victory card is open. Only spit, acid burst, victory and defeat sounds are new here. |

## Architectural Responsibility Map

The project has no web tiers. Its tiers are the checked projects and folders.

| Capability | Primary tier | Secondary tier | Rationale |
| --- | --- | --- | --- |
| Clock markers, stage, waves, queues, defenders, retaliation | Core `campaign/` | — | One host clock and one settle order; guests only show results |
| Zombie decisions, movement, attacks, belongings | Core `campaign/`, `combat/`, `world/` | — | Shares combat and items with people |
| Portal health and destruction | Core `campaign/portals/` | Core `camp/territory/` | `TerritoryPortal.Active` stays the only truth for barrier and site gates |
| Allocation, rally orders, payment | Core `campaign/army/` | Core camp actions | Payment, receipts and price check exist there |
| Exploration | Core `campaign/discovery/` | Client map | The host merges what all living camp survivors see |
| Outcomes, Continue | Core `campaign/outcome/` | Client card and screen | Award and card state are two facts of the host |
| What a peer may know | Core `projections/` | `F/network/` | The filter by explored terrain must run before anything is sent |
| Maps, sky, prompt, card, effects | Client `F/campaign/` | — | Pure functions of the published state, so nothing replays |
| Prices, counts, stage and texts | Configuration and text catalog | Core readers, `FoundationCampCopy` | No number and no text in code |
| Proof | `tests/verification`, `tests/scenarios`, `tools/game-tests` | DEBUG fixtures and audit | Hidden facts are read through a host-only audit, never from the public world |

## Project Constraints

There is no `CLAUDE.md`. [AGENTS.md](../../../AGENTS.md) is the rule index. Rules that shape the plans:

- Work stays on the phase branch; the draft pull request goes to `dev`; the creator merges. [Phase branches](../../../docs/workflow/ai-collaboration.md#phase-branches-and-pull-requests).
- Size limits are build errors: `sebreiro_max_file_lines = 500`, `sebreiro_max_type_lines = 500`, `sebreiro_max_type_methods = 20`, `sebreiro_max_type_fields = 15` `[VERIFIED: ../../.editorconfig:155-158]`. Complexity above 25 also fails.
- A folder is one lowercase word and gives the namespace. It must not repeat a type name of the project or of GodotSharp ([layout policy](../../../docs/architecture/repository-layout.md#runtime-folders-and-namespaces)).
- Names say what a thing is for, never a phase number. The only exception is the method prefix `Phase08_E###_` of edge tests, and `owner: 8` in the catalog.
- Random numbers only through `ReplayRandom`. No clock is read inside a step.
- Every test passes on a fresh clone. No test, limit or tolerance is weakened to get past a game bug.
- After each plan: strict build, fast static checks and the plan's own tests. The full run happens once. No game window opens before the whole-phase review is clean ([local testing](../../../docs/workflow/local-testing.md)).
- The inspection hub and its samples stay.
- Free space before heavy steps: 20 GiB on the work drive and 10 GiB on the profile drive. The profile drive had 18 GB on 2026-12-22, so check it first.

## Standard Stack

No new package. The phase uses what the repository pins.

| Part | Version | Purpose |
| --- | --- | --- |
| Godot .NET | 4.7.2 | Engine, ENet transport, native views |
| .NET | 10, runtime contract `dotnet-10.0.15/next-int64-v1` | Core and tests |
| xUnit v3 with Shouldly | pinned in the workspace | Tier 1 tests |
| Node with `node:test` | pinned in the workspace | Runner, drivers, prohibition proofs |

**Package Legitimacy Audit:** not needed. No plan installs a package. If one turns out to need one, it must stop and report.

## Architecture

### Data flow

```text
player input ──► F/campaign workspace (map, prompt, card) ──► run action {kind, terms}
                                                              │ guest: LAN "action", host: direct
                                                              ▼
                         FoundationRunRouter ──► RunActionDispatch ──► RunCampActions
                         (binding, survivor, epoch, sequence)          (reach, price, target, receipt)
                                                              │
 elapsed ms ──► SessionRevisions.Step                         ▼
                 1 projectiles ─ 2 camp tick ─ 3 act phase   TryPublish (command, empty interval)
                                        │                     │
                                        └──────► campaign SETTLE ◄─┘
                                                 1 portal damage, destruction
                                                 2 exits of retreating zombies
                                                 3 clock boundaries, in order (dusk, dawn)
                                                 4 provocations, then retaliation
                                                 5 releases (spawn with belongings)
                                                 6 outcome: defeat before victory
                                                 7 targets and intents for the next step
                                                              │
                                                              ▼
                                      new RunPublication (one assignment)
                                       │                      │                    │
                                 snapshot codec      public world, filtered   DEBUG audit
                                 (Phase 9 proof)     by explored terrain      (host file only)
                                                              │
                                        built once per revision, shared by
                                        the host's own views and all guests
                                                              ▼
                                 clock, sky, maps, zombies, effects, portals, prompt, card
```

### Core extension points

| Need | Place |
| --- | --- |
| Root member `Campaign` | `core/session/RunPublication.cs:12-40` and six construction places (Core 1.1) |
| Settle in a step | `SessionRevisions.FinishStep`, after `AdvanceCamp` and before the loot reconcile |
| Settle for a command | `SessionRevisions.TryPublish`, same place in the order. Player melee arrives here, not in a step |
| Zombie strikes | `SessionRevisions.ActCamp`, after `CampActionPhase.Act` and before `ApplyDeaths` |
| Zombie movement | `SessionRevisions.MovementControl` reads the campaign intent; blocking only in `RunLocomotion.Bound` |
| Portal as a target | Arrows: copy the wildlife branch in `RunProjectiles`. Melee: `RunCombat.PickTarget` |
| Portal opens | `TerritoryPortal.Active`; barriers and site gates follow by themselves |
| Rally actions | Three core lists plus the client vocabulary, see [seam S7](#merged-seams) |
| Snapshot | `RunSnapshotDocument`, `RunSnapshotCodec.Capture` and `ValidateRun`, after the camp check |
| Data tables | `RunDefinitions.DocumentPaths`, the Core project file, `CampDefinitionsTests` |

### Client extension points

| Need | Place |
| --- | --- |
| Composition | New `F/RootCampaign.cs`, owned by `RootScene`. `FoundationRoot` has 19 of 20 methods |
| Panels that own input | A small composite workspace in front of the camp window. `CapturesWorld` gives held-key clearing and blocking for free |
| Map key | `InputWorkspaceCommand.Map`, `Key.M` in the poll list, in `FoundationWorldInput.HandleKey` and `HandleWorkspace` |
| Backdrop | Children of the opaque `Sky` rectangle, in tree order. Negative z inside `World` is hidden behind it |
| E order | `FoundationCampInteraction.DecideSite`: main building, then nearest of rally and site, then a single nearby target |
| Card | Layer above 58, buttons with `FocusMode` None. A visible focus owner blocks movement |
| Zombies on screen | `FoundationEquipmentProjection` is the only expander of the new rows; `RigBodies` takes the archetype |

### Folders to create

```text
core/campaign/              RunCampaign (aggregate), moment, settle, snapshot records
core/campaign/definitions/  readers for DT-12 to DT-15
core/campaign/portals/      health, destruction, defense counter
core/campaign/waves/        waves, queue, release loop, spawner
core/campaign/loadout/      belongings generator
core/campaign/zombies/      profile, targets, movement goal, strikes, retreat, exit
core/campaign/army/         sides, rally, orders, order duties
core/campaign/discovery/    explored spans
core/campaign/outcome/      victory, defeat, dismissal
F/campaign/                 pure logic, testable without the engine
F/campaign/surfaces/        Godot views (one Compile Remove pattern in the test project)
```

No type may be named `Campaign` or `Surfaces`, because a folder must not repeat a type name.

### Patterns to follow

1. **Seam first.** Plan 06 creates every section file and every call place with empty behavior. Plan 09 does the same for the client views. Later plans fill their own files. This was the lesson of Phase 7.
2. **Derive, do not store.** Stage, contact limits, known portals, ready counts and the rally position are computed. A restore then needs nothing for them.
3. **Inputs by value.** A waiting wave stores its count, window, weights and quality, not a stage number.
4. **One short random stream per zombie**, from the campaign seed, wave ID and spawn index. No stored position, no replay cost.
5. **Views are functions of state and time.** Effect = `Elapsed − DestroyedAt`. A late guest, a repeat or a restore shows the right picture and nothing replays.
6. **The host checks again at commit.** The prompt shows price and target; the order carries both; a change answers `StaleQuote` without a charge.

### Anti-patterns

- Checking wall or portal blocking anywhere except `RunLocomotion.Bound`. Arrow prediction uses the same method.
- Counting stationed warriors by position. By day they haul loot. Stationed means allocated and not on an order.
- `Active = false` after a defeat. `RequireActive` throws, and the host must keep sending.
- Reading `World.Hostiles` order for a decision. Sort by distance, then ID.
- Using a public row to prove a hidden fact. Use the audit.
- Adding a required member to `CampBundle` (about 27 construction sites).

## Merged State Model

One table for all tiers. The core state is a **proposal** (Core 7.1); identities are part of it.

| Fact | Authoritative (snapshot) | Public world (all peers) | Private or host-only | Client only |
| --- | --- | --- | --- | --- |
| Campaign seed, contract | `Seed`, `RuntimeContract` | never | audit | — |
| Trigger order, zombie counter | `NextTrigger`, `LastZombie` | never | audit | — |
| Boundaries already acted | `LastNightDay`, `LastDawnDay`, clock `Processed` | Dawn and Nightfall events (exist) | — | day and night sound |
| Stage | derived from the day | `Clock.Stage` | — | HUD text, number 0 to 4 |
| Portal | `Portals[6]` {Id, Health, DestroyedAt, LastDefenseAt, Defenses}, `TerritoryPortal.Active` | `Portals` rows with health, maximum and destroyed time, **explored ones only** | audit has all six | picture stage by health and time |
| Waves | `Waves[]` {Id, Kind, SourceId, Trigger, TriggeredAt, ReadyAt, Inputs, StartedAt, Released} | never | audit | — |
| Zombie | survivor row with `Role` = archetype ID, plus `Zombies[]` {Id, WaveId, SourceId, Mode, DestinationId, TargetId, Direction, StopX} | `Hostiles` chunks, **explored terrain only** | audit | rig, pose, crowd budget |
| Corpse | existing corpse, survivor row and death | `Bodies` chunks with archetype and time | loot through existing views | burst and stain |
| Warrior side | `Warriors[]` {SurvivorId, Side}, `LastMark` | counts in `Rallies` | audit | — |
| Order | `Orders[0..2]` {Id, Side, PortalId, Phase, Members, Payer, StartedAt} | `Rallies` {Id, X, Stationed, Ready, Melee, Archers, FillIns, State, OnTheWay, Target} | price and reason in the `camp` scope | prompt, banner |
| Exploration | `Explored[]` spans in subunits | `Explored` spans | — | both maps, map open |
| Projectiles in flight | arrow rows with a type | `Arrows`, spit in its own `Spits` | — | flight picture |
| Impacts | not in the snapshot | `Impacts` with a type | — | splash, once per ID |
| Outcome | {VictoryAt, VictoryDay, Dismissed, DefeatAt, DefeatDay, MainDestroyed, NoSurvivors} | header `Outcome` | — | card, defeat screen |

Identities: `wave.regular.{day}.{portal}`, `wave.defense.{portal}.{n}`, `wave.retaliation.{destroyed}.{source}`, `zombie-{number:D6}`, `assault.{side}.{n}`, `dawn.{day}.{event}` (exists). IDs are compared ordinally. Display names are never keys.

A real zombie has an archetype role and a campaign record. A test stand-in has the role `"hostile"` and no record; it stays passive and stays an `Actors` row, so about 25 existing test and driver lines remain valid.

## Merged Seams

One list for core, protocol, client and tests. "Producer" owns the change.

| # | Seam | Contract | Producer plan | Consumers |
| --- | --- | --- | --- | --- |
| S1 | Campaign tables | Typed readers; old cap, warning and source values are refused; errors name file, field, value and reason | 04 (data from 03) | 07, 10, 15 to 23 |
| S2 | Moment type | Previous root, candidate parts, interval, portal hits, deaths. Tests can build one by hand | 06 | 14, 15, 17, 20, 23 |
| S3 | Actor profile | `ActorProfile.Of(definitions, survivor)`: health, speed, stamina, fists, damage factor. Unknown roles get today's values | 10 | 16, 18, 21 |
| S4 | Portal hits | Arrow impacts of kind Portal and melee structure hits, with time and source | 14 | 17, 19 |
| S5 | Archetype on the wire | `Role` of the row; corpse keeps it | 08 | 13, 25 |
| S6 | Public world | One cached build per revision; filter by explored spans; protocol number raised once in 08, new fields in 24 | 08, then 24 | all views, drivers, `CampWireTests` |
| S7 | Rally actions | Kinds `camp-assault` {Rally, Price, Target} and `camp-recall` {Rally}; new statuses; new activities. Core enums and `FoundationCampProtocol` lists must change **in one plan**, because `CampWireTests` compares them | 19 | 22, 24, 29, drivers |
| S8 | Rally rows | Counts and state public, price and reason private; the host decides at commit; a mismatch is never an error | 24 | 29 |
| S9 | Projectile end list | Same shape as in #36: {Id, X, Y, VelocityX, VelocityY, Kind, TargetId, At}, plus the projectile type | 21, 24 | 25 |
| S10 | Outcome | Header block and a host-only dismiss method; no wire message for guests | 20, 24 | 30, 31, drivers |
| S11 | End of play | `Step` keeps the last root; commands get a normal refusal; publishing goes on | 20 | 30 |
| S12 | Client frame | `RootCampaign`, composite workspace, one observation object. It already calls an empty class per view, so later plans fill their own files | 09 | 25 to 30, 32 |
| S13 | Text | All strings of the phase in one early plan, from `08-UI-SPEC.md` | 05 | 27 to 30, 22 (activity names) |
| S14 | Fixtures | Modes `camp-last-portal`, `camp-siege`; action `fixture-portal-attack`. Mode names have at most 16 characters | 31 | 34 to 39 |
| S15 | Audit | Host-only DEBUG read (31) and a separate file (32): seed, queues, sources, all portals, exploration, order members. A guest that writes one is a failure | 31, 32 | 34 to 39, prohibition judges |
| S16 | Run reset | One function in `campaign-headless.cjs` that calls the shared helper. Only it changes with #36 | 34 | 35 to 39 |

`FoundationSession` has 18 of 20 methods. Continue (20) and the audit read (31) take the last two. No other plan may add a method there. The game project cannot see Core internals (`InternalsVisibleTo` names only the test project), so both must be public and join the native method inventory of `gameplay-checks`.

## Verified Values the Plans Depend On

Read in this session and quoted exactly, with line breaks removed.

| Value | Source |
| --- | --- |
| `internal const int MaximumDocumentBytes = 65536;` DT-15 has 99,384 bytes | `[VERIFIED: core/content/RunDefinitions.cs:23]` |
| `internal enum ProjectileKind { Terrain, Defense, Survivor, Wildlife }` The order is the tie order; `Portal` goes last | `[VERIFIED: core/combat/ProjectileKind.cs]` |
| `"camp-recruit", "camp-role", "camp-sell", "camp-build", "camp-upgrade", "camp-repair", "camp-rebuild", "camp-clear"` | `[VERIFIED: core/camp/RunCamp.cs:25-29]`, repeated in `F/camp/FoundationCampProtocol.cs:40-44` and in `core/projections/RunActionDispatch.cs:41-42` |
| `CampActionStatus` ends with `TierRequired, TreesBlock, PortalBlocks, OrderInProgress, FullHealth, HighestTier, Destroyed, NotEligible,` | `[VERIFIED: core/camp/CampActionStatus.cs]` |
| `CampActivityKind` has 19 values: `Idle, Returning, Depositing, WaitingForEquipment, CollectingEquipment, RestockingFood, RestockingArrows, Eating, Gathering, Hunting, Delivering, Hauling, Building, Repairing, Clearing, Guarding, Fleeing, Defending, Retreating,` | `[VERIFIED: core/camp/people/CampActivityKind.cs]`; `CampTabTests.cs:641` pins 19 |
| `internal const int MaximumBytes = 32768;` and `internal const int Version = 3;` | `[VERIFIED: F/network/FoundationProtocol.cs:21-22]` |
| `"activeLivingCap": 300`, `"priority": ["defense", "retaliation", "regular"]`, `"concurrentPerPortal": 1` | `[VERIFIED: game/content/config/zombie-progression.json:145-159]` |
| `"warningSeconds": 2`, `"releaseSeconds": 10`, `"cooldownSeconds": 30` (defense) and `"sources": "every-surviving-portal"`, `"warningTo": "all-players"`, `"warningSeconds": 10`, `"releaseSeconds": 60` (retaliation) | `[VERIFIED: game/content/config/portals-assaults.json:30-44]` |
| `"contactLimits": { "structure": 6, "survivor": 3 }` | `[VERIFIED: game/content/config/combat.json:160-163]` |
| `"price": 25`, `"squadSize": 8`, `"preferredMelee": 4`, `"preferredArchers": 4`, `"locationInsideWallUnits": 5`, `"interactionDistanceUnits": 3`, `"threatEngagementUnits": 15`, `"archerFiringUnits": 16`, `"rebalanceSeconds": 20` | `[VERIFIED: game/content/config/portals-assaults.json:63-96]` |

## Conflicts and Their Owner

The locked specification wins in every row. The full lists are in Core 11, Client 14 and Tests 12.2.

### Between code or data and the specification

| # | Conflict | Resolution | Plan |
| --- | --- | --- | --- |
| 1 | Caps 300 and 40/60/80, "every surviving portal", retaliation warning in DT-01, DT-02, DT-14, DT-15, two gate scripts, the game specification, REQUIREMENTS and ROADMAP | Remove in one plan. The gates parse the specification tables, so both sides change together (Tests 1.3, 1.4, 2) | 03 |
| 2 | DT-15 is larger than the document limit | Move `fieldDocumentation` to `fields-zombies.json`; keep the limit | 03 |
| 3 | Loader errors name only file and field | Add value and reason; keep the start of the text, because 71 calls check it | 04 |
| 4 | Map key Tab in DT-25, DT-03, specification 13.2 and two gate lists | M, changed at the source | 03 |
| 5 | HUD clock shows a countdown | U-02 | 05 (text), 27 (view and tests) |
| 6 | Maximum health 100, one speed, one fists rule for everybody, also in snapshot checks | Profile per role; a restore ceiling that does not depend on the configuration | 10 |
| 7 | `BlocksZombies` is read and never used; no melee on structures | Blocking in `Bound`, structure hits in `CombatCandidate` | 16, 18 |
| 8 | Guard-post tests pin the nearest wall and x = 0 (`CampRolesTests.cs`, list in Core 5.2) | R14 changes this rule. A specified change, not a weakened test | 11 |
| 9 | All six portals and all actors are public | Filter by explored terrain. Tests that count six public portals read the audit or explore first (Client 2.8, Tests 4.4) | 24 |
| 10 | `UpkeepDuty.Arm` falls back to melee only near a zombie | Include the assault activity, else a member without arrows stands still at the portal | 19 |
| 11 | A guard slot must name an existing hostile | An exit clears the slots that aim at the leaver, else that one revision cannot be restored | 23 |
| 12 | A zombie's body comes from a hash of its ID | Body from the archetype, also for the corpse | 13 |
| 13 | Continue needs a living survivor as a run action | Direct host call | 20, 24 |
| 14 | "Load a save" in the defeat text | New text; Phase 9 adds it back | 05 |
| 15 | Two sets of player shapes and colors | `packs/player-identities.json` is the one to use | 28 |
| 16 | The HUD is hidden for spectators | Clock and minimap get their own rule: visible while the run is on | 27 |

### Between the appendices, checked against the code

| # | Point | Finding | Settled as |
| --- | --- | --- | --- |
| A | Where the rally numbers come from | Core: DT-15 only. Tests: DT-07 is already loaded and has the same values. The code reads neither today, and the gate `ARMY_REFERENCE` keeps them equal | DT-15 is read. DT-07 `army` stays data that the gate compares |
| B | Protocol number | Client proposed 4. The branch of #36 already sets `Version = 4` and keeps the discovery text `KZ3?` | Plan 08 takes the next free number: 4, or 5 when #36 is merged. If #36 lands after plan 08, the merge raises it to 5. The discovery text changes in the same step |
| C | Impact rows | Client proposed `Impacts` {Id, Kind, X, Y, At}. #36 publishes `Impacts` {Id, X, Y, VelocityX, VelocityY, Kind, TargetId, At}, at most 24, for 1 s (3 s in terrain) | Use the #36 shape and add the type (seam S9) |
| D | Who adds the rally kinds | Core gave the dispatch list to the client plan. `CampWireTests.cs:271-280` compares every client list with the Core enums | Plan 19 changes the Core lists, `RunActionDispatch` and the lists in `FoundationCampProtocol` together. Plan 24 adds the new rows only |
| E | Escape with nothing open | Client: leaves the run. True today; #36 opens an in-run menu | U-12. Plans 09 and 30 use one rule for "nothing open" that calls the current root action |
| F | Zombie voices | Client wanted attack, hit and death sounds. #36 generates them | They belong to #36 (U-12) |
| G | Clean subject of a prohibition proof | The reference page calls it optional. The enforcing code returns "not proven" without it | Both subjects are required `[VERIFIED: .claude/gsd-core/bin/lib/prohibition-enforcement.cjs]` |
| H | Specification number | Expected 17.6. #36 has now written 17.5 (`a778eac4`), `dev` still ends at 17.4 | Next free number at the time of plan 03; refer to the section by title |
| I | Names of the same work | K1 = C2, K15 = B2, K16 = C5 with part of B13, K17 = C8, B3 = C3 | One owner each, in the merged list |

## Common Pitfalls

### 1. The campaign settles only in the step
Player melee is a command that publishes between steps. A melee kill of the last portal would give no victory until the next step. Settle in `TryPublish` too. **Check:** a test with a fists kill and no step after it.

### 2. Zombie strikes after the death check
`ActCamp` applies deaths only if strikes added a fatal hit. Strikes that run later leave rows with health 0 and no death record. Run them before that check.

### 3. Scenario drivers look for zombies in the public world
Zombies in unexplored terrain are not sent. The first waves start at ±100 u, which nobody has seen. A driver that counts `Hostiles` sees nothing. Count spawns in the audit. The same holds for portal positions: `camp.solo.night` reads `right.portal.1` from the first public frame and will stop.

### 4. Vocabulary changes in two plans
See S7. A new activity also needs a text and changes the pinned count of 19.

### 5. A campaign error in a step stops the run
`Step` lets `InvalidDataException` through and nothing catches it. The same step fails again in the next frame. `[ASSUMED]` from reading. Validate at load, not in the step.

### 6. Steps of 0 ms and settling again
Both happen. Settling twice must change nothing: `Released` counts what is done, marks run once, strikes need a non-empty interval.

### 7. Per-item inventory helpers for spawns
Today's helpers validate the whole inventory after each item. Ten items would cost 35 to 85 ms per zombie. Use one batch insert.

### 8. A new portal field blanks the camp
A row that the art catalog does not know hides the whole camp layer (`FoundationCampWorld.cs:84-90`). Change protocol and catalog in one plan.

### 9. Cues that must not exist
The packs contain portal warning, portal spawn, retaliation and portal-loss effects and sounds. The game must never bind them. The cue list stays in every logged frame, so the judges can prove silence.

### 10. Generated content by hand
Never merge `pack-index.json`, `text-data.json` or `fields.md` by hand. Regenerate them (Tests 3.2). One content owner at a time.

### 11. Untested drivers
In Phase 7 the first phase-end run had 23 failures, 19 of them in test scripts that had never run. Run every new headless driver on the final code before the review. Window drivers cannot run before it, so their judges need `node --test` cases.

### 12. Helper classes without a trait
A changed helper under `tests/verification` without a trait selects all six `verification.*` groups at phase end, more than an hour. Keep helpers inside trait-carrying files.

### 13. First squad is late
With balanced sides a camp needs about 15 available warriors before eight of one side are ready. This follows from U-04. It is a balance fact for playtests, not a bug.

## Don't Hand-Roll

| Problem | Do not build | Use instead |
| --- | --- | --- |
| Phase boundaries | New time arithmetic | `RunCampClock.Segments` |
| Randomness | Any other generator | `ReplayRandom` with a derived seed |
| Payment and duplicate orders | A second receipt list | `RunCampPayment.Charge`, `CampRequests`, eligibility rows |
| Refill and fallback of zombies | Own ammunition code | `RunCombatRefill` |
| Portal and wall blocking | A second check | `RunLocomotion.Bound` and derived barriers |
| Corpse transfer | New loot at death | `RunInventory.MoveToCorpse` |
| Falling arrows, ground contact, impact list, in-run menu, zombie voices | Any of them | Pull request #36 |
| Input blocking of panels | Own key filters | `IInputWorkspace.CapturesWorld` and `FoundationInput` |
| LAN convergence | Extra events for guests | The one public world; views derive effects from it |
| Test process control, evidence | New scripts | The shared runner and the camp driver helpers |

## Performance

### Measured

Release build, development PC, steps of 16 ms, median (Core 8.1). "Prototype" is the item index with two fixes. Zombie decisions, fights and spawns are **not** in these numbers.

| Case | Today ms | Prototype ms |
| --- | --- | --- |
| 100 survivors, night, 300 zombies walking | 83.6 | 9.5 |
| the same + 500 corpses | 488 | 8.1 |
| 100 survivors, day, 100 corpses | 2,100 | 6.0 |
| 100 survivors, day, 500 corpses | not finished | 29.8 |
| One public world build, 100 survivors, 300 zombies | 7 to 25 (single samples) | 21 to 27 (single samples) |

### Targets and where they are checked

| What | Target | Plan |
| --- | --- | --- |
| Step, 300 zombies, 100 survivors, 500 corpses | median at most 16 ms (U-09), one night case and one morning case | 01 sets the test, 23 repeats it with real zombies |
| Public world build at the same size | proposed: median at most 8 ms, see [open question 2](#open-questions) | 08 |
| Wire, 300 zombies and 300 corpses | 4 parts and about 16 ms age (model: 13 parts and 64 ms today) | 08 |
| Rigs in view | About 75 µs per animated rig and frame today; settled bodies stop, far rigs are not built | 13, first number early |

- The morning with 500 corpses took 30 ms in the prototype. It needs the shared haul choices too (Core 8.4, step 5). The target is not proven for it.
- The prototype kept reserved items in static fields. Do not copy that.
- The host pays for the step and two world builds in one frame. Plan 01 alone does not make the game playable; plan 08 belongs to the same early block.
- A Debug build is slower `[ASSUMED]`. Headless scenarios stay below about 60 living zombies; counts above 300 are proved in Tier 1.
- How to rerun the benchmark is in Core 8.6.

## Pull Request #36

State on 2026-12-22 after a fetch: open, draft, mergeable, head `909d576d`; the local branch is two commits further at `a778eac4`. 239 changed files against `4ddfe37e`. Newer than the appendices: section 17.5 is written, protocol version is 4, `Impacts` is public.

| Plans | Files that #36 also changes |
| --- | --- |
| None: 07, 11, 12, 15, 17, 22, 25, 26, 28, 29, 33 | — |
| One small place: 01, 02, 05, 19, 31 | `SessionRevisions` (another method), `catalog.json`, `text-data.cjs`, `RunActionDispatch` |
| Core: 04, 06, 10, 14, 16, 18, 20, 21, 23 | `RunDefinitions`, `CombatDefinitionsReader`, `SessionRevisions`, `SessionPersistence`, `RunLocomotion`, `RunCombat`, `RunProjectiles`, `ProjectileArrow`, `SessionCommands`, `FoundationSession`, snapshot records and checks |
| Data: 03, 41 | Specification, assets page, REQUIREMENTS, DT-03, DT-05, DT-25, both gate scripts, `fields.md`, packs |
| Wire and client: 08, 09, 13, 24, 27, 30, 32 | Projections, protocol files, `RootScene`, `FoundationRoot`, `FoundationWorldInput`, `FoundationAppearance`, `FoundationHud`, `FoundationMenu`, audio player and catalog, diagnostics |
| Drivers: 34 to 39 | `catalog.json`, camp and survivor drivers, `lan-checks`, `gameplay-checks` |

Rules:

1. Fetch `origin/dev` before every wave. When #36 has landed, merge `dev`, repeat the coherence, wire and content checks, then go on.
2. Wave 1 is almost free of its files. Plan 03 is not, but it blocks the loader and with it all core plans, so it does not wait. If #36 lands later, regenerate the content chain once.
3. In a shared file, add one call into a campaign type and keep the rest untouched.
4. Plan 21 (bows and spit) profits most from #36 and sits as late as its followers allow.
5. A third task (`feature/261222-i0x-inventory-redesign`) had no commits. Check it again before plans 07, 23 and 38.

## Merged Plan Decomposition

42 plans in 20 waves. One owner per piece. "From" names the pieces of the appendices. Executors run one after another in this project (`use_worktrees` is false). Plans of one wave share no existing file, so they can run in any order.

| Plan | Wave | Content (2 to 4 tasks) | From | Needs | Edges (Tier 1) |
| --- | --- | --- | --- | --- | --- |
| 08-01 Step cost | 1 | Item index in `RunInventory`; rest and reservation fixes; shared haul choices; cost test for night and morning | K2 | — | — |
| 08-02 Inspection hub rows | 1 | Driver for the 11 hand-off rows with self-tests; activation and catalog tests | C4 | — | — |
| 08-03 Campaign data and specification | 2 | Amendment section, tables, assets note, REQUIREMENTS, ROADMAP; config tables, map key, gates, DT-15 documentation; hash chain and bindings | C1, map key of B3 | — | — |
| 08-04 Load the campaign tables | 3 | Readers for DT-12 to DT-15 and the unread fields of DT-01, 02, 05, 09; refusal of old values; errors with value and reason | K1, C2 | 03 | E051-E053, E055, E056 |
| 08-05 Campaign text | 3 | All strings of the UI contract, activity names included; generate, bindings; copy tests | B3, C3 | 03, 08-UI-SPEC | E147 |
| 08-06 Campaign root | 4 | Aggregate, moment type, settle places, empty sections; clock markers and stage; snapshot section; end-of-run gate | K3 | 01, 04 | E016-E022 |
| 08-07 Belongings | 4 | Pure generator; guarantees and load check; batch insert | K5 | 01, 04 | E030-E035 |
| 08-08 Wire format | 4 | One cached build per revision; `Hostiles` and `Bodies` chunks; send by size, encode once, check once; size test at 300, 1,000 and 3,000 | B1 | — | — |
| 08-09 Client frame | 4 | `RootCampaign` with an empty class and its call for every view of wave 10; composite workspace, M key; art loader; observation object, draw observer, test project pattern | B4 | — | E144, E150 |
| 08-10 Actor profiles | 5 | Profile lookup; health, speed, stamina, fists and factors per role; hostile contacts follow the actor; restore ceilings | K4 | 06, 08 | E027 |
| 08-11 Warrior sides | 5 | Sides and 20 s marks; post at the border or refuge; 15 u and 16 u; guard-post tests changed with the reason | K11 | 06 | E094-E100 |
| 08-12 World proof and exploration | 5 | Map proof at one and four players; explored spans from every living camp survivor; spectator reveals nothing | K13, R01 | 06 | E001-E008, E136-E143 |
| 08-13 Many actors on screen | 5 | Body by archetype, spit pose; settled bodies, near only, build by time, hand-over at death; crowd turns; first measurement | B5, B14 | 08, 09 | — |
| 08-14 Portals as targets | 6 | Arrow and melee hits; health and destruction; barrier and site gates in play; restore | K6 | 10 | E009-E015 |
| 08-15 Queue and regular waves | 6 | Release loop, priority and expiry; nightfall sources; spawner with belongings; captured inputs | K7 | 06, 07, 10 | E036, E054, E058-E064, E080-E086 |
| 08-16 Zombie movement | 6 | Goal, wall blocking and stop position in `Bound`; target search | K8 | 10 | E025 |
| 08-17 Defenders and retaliation | 7 | Silent delay, cooldown, stage at the hit; distinct retaliation after all destruction | K7 | 14, 15 | E065-E079 |
| 08-18 Zombie melee | 7 | Structure hits and wear; limits six and three; tower memory; defender priority | K9 | 14, 16 | E023, E024, E026, E028, E029 |
| 08-19 Rally: send | 7 | Kinds, statuses, activities in all lists (S7); selection and payment; way out and fight at the portal; fallback without arrows | K12 | 11, 12, 14 | E101-E107 |
| 08-20 Outcomes | 7 | Both causes, victory, precedence; end of play; host-only dismiss | K14 | 14 | E115-E135 |
| 08-21 Bows, refill and spit | 8 | Zombie bow use through the shared path; refill and fallback; spit as a projectile type; impact type | K9 | 18 | E037-E050 |
| 08-22 Rally: recall and return | 8 | Recall, success and obsolete target; return and slot; member loss | K12 | 19 | E108-E114 |
| 08-23 Dawn retreat and exit | 9 | Orders, exit, dusk; row removal of leavers and of finished corpses; cost test with real zombies | K10 | 15, 18, 21 | E087-E093 |
| 08-24 Campaign facts on the wire | 9 | Stage, explored, filtered portals and zombies, outcome; rallies, spits, impacts; Continue call; portal test updates | B2, K15 | 08, 12, 17, 20, 21, 22 | E057 |
| 08-25 Spit and acid effects | 10 | Flight; splash once; burst and stain; limits | B6 | 09, 13, 24 | — |
| 08-26 Portal view | 10 | Health steps; destruction clip and ruin by time; no warning state | B7 | 09, 24 | — |
| 08-27 Sky and clock | 10 | Backdrop with parallax; sun, moon and light; clock text and its pinned tests; spectator rule | B8 | 05, 09, 24 | — |
| 08-28 Maps | 10 | Shared marker model; minimap; expanded map with input rules | B9 | 05, 09, 24 | — |
| 08-29 Rally prompt | 10 | Prompt state and E order; panel and banner; send, recall and reasons | B10 | 05, 09, 24 | E145, E146 |
| 08-30 Outcome surfaces | 10 | State from the host result; victory card; defeat screen, new run, guest message | B11 | 05, 09, 24 | E148, E149, E151 |
| 08-31 Campaign fixtures and audit read | 10 | `fixture-portal-attack`; two modes; host-only audit read; stand-ins stay passive | K16, C5 | 17, 21, 22, 23 | — |
| 08-32 Sounds and observations | 11 | Spit, burst, victory, defeat and destruction cues, forbidden routes tested; campaign block and smaller frame log; audit file and Continue request | B12, B13 | 25 to 31 | — |
| 08-33 Coherence and convergence | 11 | Capture points of Core 9; malformed sections; identities and four peers; edge census | K17, C8 | all core plans, 24 | E152-E164 |
| 08-34 Headless scenarios 1 | 12 | Group setup, 08-SCENARIOS, catalog, impact entries, reset helper; nights, sources, defenders, retaliation | C6a | 31, 32 | — |
| 08-35 Headless scenarios 2 | 13 | Archetypes, belongings, retreat, barriers | C6b | 34 | — |
| 08-36 Headless scenarios 3 | 14 | Assault, returns, defeat, victory, exploration | C6c | 35 | — |
| 08-37 Headless LAN and prohibitions | 15 | Five LAN rows with four peers; judges, 16 subjects, target test | C6d | 36 | — |
| 08-38 Solo window drivers | 16 | Six rows and self-tests; no window run | C7a | 37 | — |
| 08-39 LAN window drivers | 17 | Three rows, three planned four-player rows, self-tests | C7b | 38 | — |
| 08-40 Whole-phase review | 18 | All new headless drivers and the older no-window suites once; measurement of frames, parts and age; review by a fresh agent; fixes; census 06, 07, 08; docs pages | C9, B14 | 39 | — |
| 08-41 Bindings | 19 | Merge of `dev`, hash chain, bindings, hash cases | C10 | 40 clean | — |
| 08-42 Phase end | 20 | New window cases first, full selection, repair cycle, evidence, cleanup, pull request | C11 | 41 | — |

Plans 34 to 39 all write the catalog, so each has its own wave. All 164 edges have exactly one owner in the table.

If the planner wants fewer plans, these pairs can merge without a file conflict: 25 with 26, and 38 with 39. Do not merge 34 to 36: one plan with all scenarios was the worst plan of Phase 7. Do not merge 18 with 21.

### Single-writer order of the hot files

A file is written by the plans in this order and never by two plans at once.

| File | Order |
| --- | --- |
| `SessionRevisions` | 01 → 06 |
| `RunInventory` | 01 → 07 (batch insert in its own file if possible) → 23 |
| `RunVitals` | 01 → 10 |
| `RunCampPolicy` | 06 → 11 → 19 → 22 |
| `UpkeepDuty` | 19 → 22 |
| `RunLocomotion` | 10 → 16 |
| `RunCombat` | 10 → 14 → 18 → 21 |
| `RunProjectiles` | 14 → 21 |
| `SnapshotHistoryValidation` | 10 → 14 → 21 → 23 |
| `SnapshotPopulationValidation` | 10 → 23 |
| `RunCampGuards` | 18 → 23 |
| `SessionAuthority` | 08 → 10 → 20 |
| `SessionCommands` | 14 → 20 |
| `FoundationSession` | 20 → 31 |
| `RunActionDispatch` | 19 → 31 |
| `RunProjections`, `FoundationProtocol`, `ProtocolFrame`, `FoundationPublicWorld` | 08 → 24 |
| `FoundationCampProtocol` | 19 → 24 |
| `FoundationCoordinator` | 08 → 24 |
| `FoundationEquipmentProjection` | 08 → 13 → 24 |
| `CampArtCatalog`, `FoundationCampWorld` | 24 → 26 |
| `RootScene`, `FoundationWorldInput`, test project file | 09 |
| `FoundationRoot` | 09 → 30 |
| `RootCampaign` | 09 only; the views of wave 10 fill the classes it already calls |
| `HudRunScene`, `HudPaneVitals`, `FoundationHudState` | 27 |
| `FoundationDiagnostics`, `FoundationDrawObserver` | 09 → 32 |
| `FoundationAutomation` | 32 |
| `text-data.cjs`, `en.json`, `expanded.json`, packs, `fields.md` | 03 → 05 → 41 |
| `catalog.cjs`, `catalog.test.cjs`, `catalog.json` | 02 → 34 → 35 → 36 → 37 → 38 → 39 |

## Code Examples

Shapes only. The names are proposals.

### The settle call, used by a step and by a command

```csharp
// SessionRevisions.FinishStep and TryPublish call the same method. A command passes an empty interval.
CampaignFrame settled = RunCampaign.Settle(moment: new CampaignMoment(previous: current, candidate: tick,
        interval: interval, portalHits: hits));
```

### An edge test

```csharp
[Fact]
public void Phase08_E066_SecondHitJustInsideTheCooldownStartsNoWave()
```

The class has `[Trait("Tier", "1")]` and no phase number. The census accepts only the pattern `^Phase08_(E[0-9]{3,})_[A-Za-z0-9_]+$`.

### A prohibition entry in a plan's front matter

```yaml
prohibitions:
  - statement: "Provoked defenders must not create a dedicated warning cue or player alert."
    status: resolved
    verification: test
    check_kind: node-test
    check_target: src/godot-game/tests/scenarios/campaign-prohibitions.test.cjs
    check_violation_fixture: src/godot-game/tests/scenarios/campaign-prohibitions/defender-cue.bad.json
    check_clean_fixture: src/godot-game/tests/scenarios/campaign-prohibitions/defender-cue.good.json
```

## Validation Architecture

`workflow.nyquist_validation` is `true`. This section is the source for `08-VALIDATION.md`. Details are in Tests 4, 6, 7 and 11.

### Test framework

| Property | Value |
| --- | --- |
| Framework | xUnit v3 with Shouldly (Tier 1), Node scenario drivers on the shared runner (Tier 2 headless, Tier 3 window) |
| Config | `tools/game-tests/catalog.json` with `catalog.cjs` |
| Quick run | One test class of the built assembly |
| Full suite | `--phase-end --phase 8`, once, at the end |

### Commands

Prefix every runner command with `KZ_GODOT=<Godot executable>`.

| Purpose | Command |
| --- | --- |
| Strict build | `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` |
| Repository and links | `node src/godot-game/tools/game-tests/check.cjs --case basic.repository` |
| One test class | `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && KZ_PROOF_ROOT="$PWD" dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll --filter-class KingdomZombies.Verification.Tests.<Class> --no-ansi --progress off` |
| All pure tests | `node src/godot-game/tools/game-tests/check.cjs --case basic.pure` |
| Headless campaign | `node src/godot-game/tools/game-tests/check.cjs --group campaign.headless` |
| Driver self-tests and prohibitions | `node --test src/godot-game/tests/scenarios/campaign-drivers.test.cjs src/godot-game/tests/scenarios/campaign-prohibitions.test.cjs` |
| Catalog tests | `node --test src/godot-game/tools/game-tests/catalog.test.cjs` |
| Edge census | `node src/godot-game/tools/game-tests/edge-check.cjs 08` (also `06` and `07`) |
| Data gates | The 13 `asset-pipeline` cases in Tests 3.2, step 8 |
| Phase end | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 8 --review .local/temp/campaign-review.json` |

### Requirement to test map

Test classes are new files in `tests/verification/`, created by the owning plan. Scenario IDs start with `campaign.headless`, `campaign.solo` or `campaign.lan`.

| Req | Behavior | Acceptance | Tier 1 class | Edges | Scenario rows |
| --- | --- | --- | --- | --- | --- |
| WORLD-01 (R01) | Start, map, sites | AC-01 to AC-03 | `CampaignMapTests` | E001-E008 | headless `.barriers`, `.lan.start` |
| WORLD-02 (R02) | Barrier and ruins | AC-04, AC-05 | `PortalBarrierTests` | E009-E015 | headless `.barriers`, solo `.portal` |
| WORLD-03 (R03) | Clock, stage, dawn | AC-06 to AC-08 | `CampaignClockTests` | E016-E022 | headless `.nights`, solo `.map` |
| ZOMB-01 (R04) | Archetypes, targets, limits | AC-09, AC-10 | `ZombieArchetypeTests`, `ZombieTargetTests` | E023-E029 | headless `.archetypes`, solo `.night` |
| ZOMB-02 (R05) | Belongings | AC-11, AC-12 | `ZombieLoadoutTests` | E030-E036 | headless `.belongings` |
| COMBAT-04 (R06) | Arrows, refill, fallback | AC-13, AC-14 | `ZombieAmmunitionTests` | E037-E043 | headless `.belongings` |
| COMBAT-07 (R07) | Spit, acid picture | AC-15, AC-16 | `SpitAndAcidTests` | E044-E050 | headless `.archetypes`, solo `.night` |
| ZOMB-03 (R08) | Progression data | AC-17 to AC-19 | `CampaignDefinitionsTests` | E051-E057 | headless `.defenders`, `.lan.start` |
| ZOMB-04 (R09) | Regular waves | AC-20 to AC-22 | `RegularWaveTests` | E058-E064 | headless `.nights`, `.sources` |
| ZOMB-05 (R10) | Defenders | AC-23, AC-24 | `PortalDefenseTests` | E065-E071 | headless `.defenders`, solo `.portal` |
| ZOMB-06 (R11) | Retaliation | AC-25, AC-26 | `RetaliationTests` | E072-E079 | headless `.retaliation`, `.lan.waves` |
| ZOMB-07 (R12) | Queue | AC-27 to AC-29 | `ReleaseQueueTests` | E080-E086 | headless `.defenders`, `.sources`, `.retaliation` |
| ZOMB-08 (R13) | Retreat and exit | AC-30 to AC-34 | `ZombieRetreatTests` | E087-E093 | headless `.retreat`, `.lan.waves` |
| ARMY-01 (R14) | Sides and fallback | AC-35, AC-36 | `WarriorAllocationTests` | E094-E100 | headless `.assault` |
| ARMY-02 (R15) | Rally order | AC-37 to AC-41 | `RallyOrderTests` | E101-E107 | headless `.assault`, `.lan.orders`, solo and LAN `.rally` |
| ARMY-03 (R16) | Recall and return | AC-42, AC-43 | `AssaultReturnTests` | E108-E114 | headless `.returns`, `.lan.orders` |
| RUN-05 (R17) | Defeat | AC-44, AC-45 | `CampDefeatTests` | E115-E121 | headless and solo `.defeat` |
| RUN-06 (R18) | Victory | AC-46, AC-47 | `CampVictoryTests` | E122-E128 | headless and solo `.victory` |
| RUN-07 (R19) | Same moment, history | AC-48, AC-49 | `OutcomePrecedenceTests` | E129-E135 | headless `.victory`, `.lan.outcomes` |
| R20 | Exploration, map | AC-50, AC-51 | `ExplorationTests` | E136-E143 | headless `.exploration`, `.lan.exploration` |
| R21 | Campaign interface | AC-52, AC-53 | `CampaignHudTests`, `MapViewTests`, `RallyPromptTests`, `OutcomeCardTests` | E144-E151 | all window rows |
| R22 | Capture and restore | AC-54, AC-55 | `CampaignCoherenceTests` | E152-E158 | Tier 1 only |
| R23 | Evidence | AC-56, AC-57 | `CampaignConvergenceTests` | E159-E164 | headless LAN, phase end |

Scenario set: 13 headless, 5 headless LAN (host and three guests), 6 solo window, 3 LAN window (host and one guest), 3 planned four-player rows (owner 11), 11 inspection rows. Contents and time estimates are in Tests 7.4.

E026, E057, E099 and E161 are held-out tests. Write them from the specification text, not from the code.

### The eight prohibition proofs

One target file, one judge module, 16 small tracked JSON subjects (one bad and one good per rule), all by plan 37. The verifier needs a named failing test on the bad subject, a pass on the good subject and a pass without a subject, each within 30 s. The same judges run on the rows of the headless scenarios.

| # | Must not happen | R | What the judge compares | Live rows |
| --- | --- | --- | --- | --- |
| 1 | Death makes new loot, arrows or repaired gear | R05 | Item IDs, counts and condition of the last living row and the corpse | `.belongings` |
| 2 | Acid changes health, status, movement, condition or collision | R07 | Group beside the bloater and a control group | `.archetypes` |
| 3 | More players or a new stage change difficulty or living zombies | R08 | Wave counts at one and four players with one seed; living zombies around an escalation dawn | `.lan.start`, `.nights` |
| 4 | Defenders give a cue, sound or notice | R10 | Cue, notice and HUD lists from the hit to the first spawn | `.defenders` |
| 5 | Retaliation has a warning or delay; destruction gives a notice | R11 | Time to readiness; cue and notice lists | `.retaliation`, `.lan.waves` |
| 6 | Living count delays a release or removes anybody | R12 | Release times and identities below and above the old limits | Tier 1 rows, `.retaliation` |
| 7 | An invalid order costs money, or a valid one uses the stash | R15 | Carried money of all players and the stash | `.assault`, `.lan.orders` |
| 8 | Map or feedback shows an unknown portal or a hidden zombie | R20 | Markers, labels and public rows against the explored spans | `.exploration`, `.lan.exploration` |

### Sampling rate

- **Per task:** strict build and the task's own test class.
- **Per plan:** strict build, `basic.repository`, the plan's new and directly affected tests, and `node --test` for changed drivers. Not the whole of Tier 1 and no groups.
- **After each wave:** measure `basic.pure`. It used 167.5 of 240 s on a busy PC. No new test may take several seconds. Do not raise the limit.
- **Before the review:** every new headless driver, `gameplay-checks` headless, `lan-checks` headless and `verification.state`, once.
- **Phase gate:** clean review, new window cases first, then the full selection. A repair means the full selection again.

### Wave 0 gaps

- [ ] `campaign` group, run groups and impact entries, `08-SCENARIOS.md`, four drivers and self-tests: plans 34 to 39
- [ ] `campaign-prohibitions` judges, subjects and target: plan 37
- [ ] Fixtures and audit: plans 31 and 32
- [ ] Edge tests: each owning plan, 164 in total, all missing today
- [ ] Framework: nothing to install

### What Tier 1 must carry alone

AC-12 bounds and seeds, AC-17, AC-33, AC-34, AC-54, AC-55, the exact ties of AC-48, and the counts above 300 of AC-28. Stages 1 to 4 start at 2,700 s and later, so prove them in Tier 1 too. Night 2 starts at 1,500 s and is reachable in a headless run without a fixture.

## Security Domain

`workflow.security_enforcement` is `true`, ASVS level 1. The game is for friends on a LAN. The host is trusted. A guest is not: it may send wrong, old, repeated or huge messages. There are no accounts, no internet service and no secrets.

### Trust boundaries

| Boundary | Today | What Phase 8 adds |
| --- | --- | --- |
| Guest to host | `Decode` limits a message to 32,768 bytes and JSON depth to 16 and checks the exact shape `[VERIFIED: F/network/FoundationProtocol.cs:68-97]`. The router checks the ready peer, survivor, control epoch and sequence `[VERIFIED: F/session/FoundationRunRouter.cs:25-76, 243-250]`. Bodies refuse unknown and duplicate members `[VERIFIED: core/projections/RunActionDispatch.cs:61-66]` | Two action kinds. No message for Continue, stage, waves or exploration |
| Host to guest | Whole-world checks before install, limits of 2,048 parts and 262,144 rows (Client 2.1) | New chunk rows with their own checks |
| Snapshot bytes to host | Strict document, atomic install, a rejected document changes nothing (Core 1.9) | A campaign section with full validation (Core 9 lists what to refuse) |
| Configuration to game | Size, depth, unique property and range checks | Four more tables, errors with value and reason |
| DEBUG automation | Only in DEBUG builds, guarded by a nonce and an owned folder | Fixtures, audit file, Continue request; all inside `#if DEBUG` |

### Applicable ASVS categories

| Category | Applies | Control |
| --- | --- | --- |
| V2 Authentication | no | LAN admission of Phase 3, unchanged |
| V3 Session management | no | Existing bindings and control generations |
| V4 Access control | yes | Reach, side slot, living control and carried money checked at commit; Continue is host-only by design, not by a check of a message |
| V5 Input validation | yes | Exact shapes, known kinds, integer and range checks, equal chunk column lengths, unique IDs |
| V6 Cryptography | no | — |
| V8 Data protection | yes | Unexplored portals and zombies, queues, seed and audit are never in a guest's bytes |
| V11 Business logic | yes | Receipts, one order per side, stored receipts for waves and dawn |
| V12 Files | yes | The audit goes only to the owned observation folder; the drivers fail if a guest writes one |

### Threats

| # | Threat | STRIDE | Severity | Mitigation | Plan |
| --- | --- | --- | --- | --- | --- |
| T1 | A guest sends an old price or target, or repeats an order | Tampering | high | Terms compared at commit, `StaleQuote`, one receipt per sequence, one order per side | 19 |
| T2 | A guest orders a squad from far away, dead or as a spectator | Elevation of privilege | high | Router checks control; the action checks reach and side | 19 |
| T3 | A guest closes the shared card or restarts the run | Elevation of privilege | high | No wire kind exists; the host method accepts only the host's binding | 20, 24, 30 |
| T4 | A guest sends progression or wave data | Tampering | high | No message carries it; E057 proves it | 24 |
| T5 | Unexplored portals, hidden zombies, queues or the seed reach a guest | Information disclosure | high | Filter in the projection; privacy pattern of the drivers extended; prohibition 8 | 24, 37 |
| T6 | Malformed chunk rows break or freeze a guest | Denial of service | medium | Lengths, codes and IDs checked with plain loops; refused world keeps the last one | 08 |
| T7 | Zombie count fills the message queue | Denial of service | medium | Compact rows, no exception path, parts and age in the diagnostics | 08 |
| T8 | A changed snapshot gives free victory, charges or duplicate waves | Tampering | medium | Validation list in Core 9; victory needs six destroyed portals | 06, 33 |
| T9 | A bad configuration table starts a broken run | Tampering | medium | Refusal before play with file, field, value and reason; mandatory gear checked at load | 04, 07 |
| T10 | Player names used as keys or in paths | Spoofing | low | IDs only; E139 and E161 | 28, 33 |
| T11 | DEBUG fixtures in a release build | Elevation of privilege | medium | `#if DEBUG`; the packaged-game case | 31, 32 |

## Environment Availability

| Dependency | Needed by | Available | Note |
| --- | --- | --- | --- |
| Godot 4.7.2 .NET | All builds and runs | yes | Not on `PATH`; `KZ_GODOT` must be set, else `GODOT_MISSING` |
| .NET SDK and Node of the workspace | All plans | yes | Set the isolation environment before a direct `dotnet` call |
| Python | nothing | no | Use Node |
| Desktop of 2,700×1,780 or larger, unlocked, idle | Window LAN cases | shared with other sessions | Desktop lock; check before plan 42 |
| Disk | Phase end | 276 GB on the work drive, 18 GB on the profile drive | The Phase 7 full run peaked at about 29 GiB |

No missing dependency blocks the phase.

## State of the Art

| Old text or value | Current rule |
| --- | --- |
| A wave from every surviving portal | Nearest living portal of each side (D-01) |
| 300 living zombies, 40/60/80 defenders | No living limit (D-02) |
| Warned defenders, ten-second retaliation warning | Silent two seconds; retaliation at once (D-03, D-08) |
| Rally panel | One prompt with one action (D-11) |
| Tab, countdown clock | M, sky motion (D-10) |
| Test class names with phase numbers | Names by purpose; only the edge method prefix keeps the number |

## Assumptions Log

| # | Claim | Where | Risk if wrong |
| --- | --- | --- | --- |
| A1 | The step-cost change does not alter behavior. Equal snapshots in four runs support it; the repository tests never ran on it | Performance | Plan 01 finds differences in the coherence tests and needs more time |
| A2 | 16 ms holds with real zombie decisions, and for the morning with 500 corpses | Performance | More optimization before plan 24 |
| A3 | A campaign error in a step repeats every frame and stops the run | Pitfall 5 | None, the advice stays valid |
| A4 | The attempt ID can leave `world-part`, so all guests share the same bytes | Client 2.5 | Plan 08 keeps one encode per guest |
| A5 | The minimap strip at the bottom is readable | Client 4.3 | The UI contract decides; checked in the window run |
| A6 | Time estimates of scenarios and frame-log size | Tests 7 | Budgets are set from the first measured pass |
| A7 | `CampBuildActions`, `GatherDuty` and `BuildDuty` need no change | Core 14 | Small additions in plan 19 |
| A8 | Drawing many rigs is cheap enough on the graphics card | Client 6.3 | Plan 13 measures it first |
| A9 | The numbers of U-06 play well | Decisions | Configuration change after a playtest |

## Open Questions

[08-DECISIONS.md](08-DECISIONS.md) settles the questions of the appendices. These remain:

1. **What if #36 is still open when plan 21 starts?** Ground contact and the impact list are features of #36, and U-03 forbids building them twice. Without them spit has no end on the ground and no splash. *Recommendation:* build both for spit only, with the names and the shape of #36 (terrain box `ground`, `Impacts` row), so that the merge keeps one version.
2. **Target for the public world build.** U-09 names only the step. The build costs about 20 ms at 300 zombies, and it runs in the same frame. *Recommendation:* median of at most 8 ms for one build at 300 zombies, 100 survivors and 500 corpses, and exactly one build per revision.
3. **A record for tests that change on purpose.** Besides the countdown (U-02), these pins change because the specification changes: guard posts in `CampRolesTests`, six public portals in `CampFixtureTests` and `CampSeamTests`, 11 documents in `CampDefinitionsTests`, 19 activities in `CampTabTests`, the hash rule in `RigMotionTests`. *Recommendation:* one decision entry that lists them, so the review does not read them as weakened tests.
4. **Review rounds that contain only notes.** Not a project rule (Tests 9). *Recommendation:* decide for this run that such a round counts as clean.
5. **Impact list length.** #36 keeps 24 entries. A late siege with archers and spitters can exceed it, and a splash is then lost. *Recommendation:* measure in plan 23 and raise the number only if entries are dropped.

Question 1 needs an answer before wave 8, question 2 before plan 08, question 3 before plan 11.

## Sources

### Primary (HIGH)

- Current code, data and tests at `d48b9028`, with file and line references in the appendices. The values of [Verified Values](#verified-values-the-plans-depend-on) were read again for this document.
- [08-SPEC.md](08-SPEC.md), [08-CONTEXT.md](08-CONTEXT.md), [08-DECISIONS.md](08-DECISIONS.md), [version 0.1 specification](../../../specs/0.1/initial-spec.md), [asset plan](../../../specs/0.1/assets-and-resources.md)
- [Local testing](../../../docs/workflow/local-testing.md), [layout policy](../../../docs/architecture/repository-layout.md), [engine defects](../../../docs/workflow/engine-defects.md)
- Branch of pull request #36 at `a778eac4`, read with `git show` and `git diff`, not built

### Secondary (MEDIUM)

- Scratch benchmark and wire-size models on one PC (Core 8, Client 2.4)
- Phase 7 records and run times (Tests 4.3, 8, 9)

### Tertiary (LOW)

- None. No web source was needed.

## Metadata

**Confidence breakdown:**
- Existing code, data and test tooling: HIGH. Read and cross-checked.
- State model, settle order and plan list: MEDIUM. Consistent with the code and with all 164 edges and 57 checks, not built.
- Costs: MEDIUM for the step (measured prototype), LOW for real zombie decisions, rigs and Debug builds.

**Not run for this document:** no build, no test suite, no game window.
**Research date:** 2026-12-22
**Valid until:** the merge of pull request #36, or 30 days. After the merge check [Pull Request #36](#pull-request-36) and the line numbers of the appendices again.
