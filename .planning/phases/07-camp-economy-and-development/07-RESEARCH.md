# Phase 7: Camp economy and development - Research

**Researched:** 2026-11-30 (Europe/Paris), refresh against the delivered tree
**Domain:** Host-authoritative Godot 4.7.2/C# camp simulation on the delivered Phase 6 single writer, physical economy, autonomous NPC jobs, three-tier development, and Phase 5 shared-runner verification
**Confidence:** HIGH for delivered seams and testing model (read this session with file:line); MEDIUM for the recommended extension design (derived, not compiled); LOW items are listed in the Assumptions Log

**Supersedes** the 2026-11-18 research entirely. That file was written against a movement-only `FoundationSession`, pre-consolidation paths and a per-phase runner; none of its validation, sampling, command or path sections apply. Domain analysis that survived re-verification is carried forward below with fresh citations. All paths are repository-relative; `core/`, `game/`, `tests/` and `tools/` abbreviate `src/godot-game/core/`, `src/godot-game/game/`, `src/godot-game/tests/` and `src/godot-game/tools/` only where a table says so.

<user_constraints>
## User Constraints (from CONTEXT.md)

Copied verbatim from [07-CONTEXT.md](07-CONTEXT.md). D-01 to D-21 and 07-SPEC.md are locked.

### Locked Decisions

#### Main-building navigation

- **D-01:** Use one tabbed camp window with **Stash**, **People**, **Food sales**, and **Main building**. Open on Stash every time. The Stash tab incorporates the Phase 6 equipment, carried storage, and shared stash workspace with its existing paging, item access, and transfer rules.
- **D-02:** Make the camp window almost full screen and semi-transparent. Carry forward the wooden frames and dark interiors. Keep the active world and warning cues visible. Each selected tab gets the entire workspace, so the equipment and storage grids appear only on Stash.
- **D-03:** Use the inventory input rules for all camp tabs. Block movement, attacks, quick-food keys, and world clicks while the window is open. Time, work, and threats continue, and Escape handles the active panel before the run menu.
- **D-04:** Leaving Stash closes open bag windows and remembers their positions for this session. Returning to the tab leaves them closed until manually reopened. Apply normal inventory cancellation and access rules to any unfinished interaction.
- **D-05:** Keep the camp window open on nonlethal damage and show the damage cues over it. Death or loss of main-building access closes the window.

#### People and role assignment

- **D-06:** Use one scrollable roster grouped by current job, with a heading and count for each role. Include the survivor's current job and activity, including equipment waiting.
- **D-07:** Keep the roster visible while the selected survivor's status, role choices, prices, and gear requirements appear to its right.
- **D-08:** For a survivor who is away or under player control, show the job choices disabled with the specific reason. Keep prices and gear requirements visible and update availability as the survivor's state changes.
- **D-09:** Put **Buy recruit**, its carried-money price, and both the fireside and total population counts in a fixed header above the roster. Keep these visible while scrolling or inspecting a survivor. Show which limit or other eligibility rule is blocking recruitment.

#### Purchases and food sales

- **D-10:** Let players type an exact whole-number sale quantity or adjust it with +/−. **Max** selects the current available quantity of the chosen food.
- **D-11:** Show current stash stock, selected quantity, unit price, total proceeds, and resulting stash money before **Sell**. The button submits the visible quote directly, including a quantity selected with Max.
- **D-12:** Submit recruitment, paid role changes, clearing, construction, upgrades, repairs, and rebuilding directly from their explicitly priced buttons. The visible price and action are the purchase step. Use the existing current-state eligibility and no-charge rules.
- **D-13:** Refresh the food-sale view and quote as current stock and prices arrive. If the available stock falls below the selected amount before Sell is pressed, reduce the amount to the available stock and update the displayed proceeds. At zero stock, the sale action is unavailable. A sale still needs an explicit Sell click.
- **D-14:** Evaluate the submitted sale against the quantity and price shown when the player pressed Sell. When the host rejects a changed quote or otherwise stale action, show the current values and explain the rejection. Preserve food and money on the rejected request and require a new click for any revised sale.

#### Work and safety feedback

- **D-15:** As a player approaches a site with a paid order, show a small work bar or waiting marker in the world. The site panel shows the full paid progress and current state.
- **D-16:** Mark the nearby repair bar as paid repair and show current health against full health. The bar can move down after further damage during the paid order and back up as workers restore health.
- **D-17:** When a nearby civilian stops work because of danger or nightfall, show a brief marker identifying that cause, then let the retreat animation carry the action. Keep the current activity and reason in the People tab.
- **D-18:** Keep the nearby site waiting marker compact. Put the specific waiting reason in the site panel, such as no eligible worker, danger, or nightfall.

#### Creator decisions after the predecessor delivery (2026-11-30)

- **D-19:** The 2026-11-18 Phase 7 plans are superseded. Phase 7 is replanned against the delivered Phase 5 runner and catalog and the delivered Phase 6 code, with the 56 findings in [07-REVIEWS.md](07-REVIEWS.md) as binding input. D-01 to D-18 and the 07-SPEC.md requirements, acceptance checks and edges stay locked. The research and pattern map are refreshed first; where this file's code insights below disagree with the delivered code, the delivered code and the refreshed research govern.
- **D-20:** The 12 release-acceptance rows that the shared catalog assigns to Phase 7 are carried by Phase 10 release acceptance with no Phase 7 credit; their catalog owner stays 7. This follows the Phase 6 precedent D-50.
- **D-21:** The UI contract [07-UI-SPEC.md](07-UI-SPEC.md) records creator decisions UA-1 to UA-13. UA-1 is rejected: the HUD action row stays visible and usable while the camp window or a site panel is open, so the camp window uses the delivered Phase 6 workspace frame. UA-2 to UA-13 are accepted as written.

**In scope / out of scope (spec lock):** A playable working camp on both sides, authored work, food and wildlife areas, and representative active and destroyed portal barriers; authoritative day/night, finite resources, once-per-day events and live borders with refuge fallback; the 22 Phase 7 requirements; physical payments, food sales, recruitment limits, autonomous roles, equipment, food and ammunition, safety, hauling and shared paid work; three tiers for main building, walls and towers with damageable frames, full-health completion and one flat-fee repair to full health; basic nearest-wall/refuge guarding and structural tower attacks; working camp panels, produced art and sound, configuration, coherent snapshots and repeatable solo/host/guest scenarios. **Out:** Phase 8 full six-portal map, campaign, exploration/minimap, zombie roster and waves, warrior allocation/rally/recall, outcomes; Phase 9 saves, load, reconnection, late join, changed-configuration behavior; Phase 12 stash filtering; direct NPC task/target commands, crafting, shops, alternate repair billing, runtime donor-folder dependence; physical mixed-OS LAN, display, hardware, endurance and release balance.

### Claude's Discretion

Research and planning can choose exact panel dimensions, responsive layout and scroll behavior, roster ordering within each role, cue range and duration, marker art, short labels, and display precision. Preserve the selected transitions, visibility, interaction, and live-update behavior. Use authoritative committed state for costs, ownership, progress, and feedback. Existing architecture, content identities, and verification procedures apply.

### Deferred Ideas (OUT OF SCOPE)

No new backlog items came out of the discussion. Later-phase owners are listed in the specification boundary.

**Creator rules carried by the orchestrator:** the developer inspection hub stays after release and no plan may schedule its removal; D-01–D-21 and 07-SPEC.md stay locked.
</user_constraints>

<phase_requirements>
## Phase Requirements

Statements quoted from `.planning/REQUIREMENTS.md:147-185` [VERIFIED: read this session]. "Spec R" is the locked 07-SPEC requirement that maps the ID.

| ID | Description | Spec R / ACs | Research support (sections below) |
|----|-------------|--------------|-----------------------------------|
| WORLD-05 | Completed living outer walls define camp borders, with inner-wall/refuge fallback and danger-aware safe-work conditions. | R02; AC-03/04/07 | Delivered `RunWorld.Borders()`/`Safety()` reused (F-2); world extent, portal blockers, routes (F-1, F-3) |
| ECON-01 | Players pay for actions using accessible physical money in their own carried inventory, with current-state validation and no charge on failed or duplicate actions. | R03; AC-05/07 | Payment helper on `CarriedBy`, camp receipt journal (Seam recipe S-1, S-5; F-7) |
| ECON-02 | Players can sell only actual shared-stash food, receiving physical proceeds in that stash rather than an automatic carried wallet. | R04; AC-06/07 | Stash minting helper, private `camp` scope (stash privacy), quote rule (F-7, Pitfall 6) |
| ECON-03 | Gatherers collect finite plant food into real inventories, with each plant refilled to its configured limit once per dawn. | R05; AC-02/08 | Clock/dawn events, plant section, carried minting (Pattern 2, F-7) |
| ECON-04 | Hunters consume real ammunition to hunt rabbits and deer and collect their existing meat inventory. | R06; AC-09 | Wildlife target kind in projectiles, meat location (F-5) |
| ECON-05 | Wildlife batches respect daily identities and living caps while preserving animals left from earlier days. | R07; AC-02/10 | Separate wildlife collection + own replay stream (F-5) |
| NPC-01 | Players can buy recruits only at the main building, receiving the basic outfit without replenishing money, food, weapons, or starting supplies. | R08; AC-11 | `RunPopulation.Add`, recruit ID counter, outfit minting, `RunSuccession.Settle` on publish (F-7) |
| NPC-02 | Recruitment obeys separate fireside and total-population limits, completed-tier capacity, and non-destructive temporary-control overflow rules. | R09; AC-12/13 | Ordinary-survivor filter excluding `Hostile`; main tier from structure state (F-6) |
| NPC-03 | Players can assign gatherer, hunter, melee-warrior, and warrior-archer roles to living uncontrolled NPCs returned to the main building, with specified costs, same-role behavior, cargo/obsolete-gear deposit before new duties, and visible missing-equipment waiting. | R10; AC-14/15/16 | `Survivor.Role` single authority; NPC activity record (F-3, B-10) |
| NPC-04 | NPCs safely acquire and upgrade real equipment from the stash while preserving replaced gear and container contents. | R11; AC-17/18 | Pure Phase 6 transfer ops inside the camp tick (Pattern 3) |
| NPC-05 | NPCs restock actual food/ammunition and safely stow or drop unusable gear without creating or deleting items. | R12; AC-18/19/20 | `FoodAvailableAt` shared timestamp, NPC refill op beside `RunCombat` (F-3; COMBAT-04 stays Phase 8) |
| NPC-06 | Every civilian job may work outside camp in reachable, zombie-clear daylight territory; civilians abandon unsafe work and flee with cargo, fight only when escape is blocked, and retreat from exterior work at night. | R13; AC-04/21/22 | Routes, portal blockers, stand-in hostiles, clock (F-1, F-3, F-4) |
| NPC-07 | Unassigned workers alone automatically select and perform shared paid construction, repair, and clearing under configured priorities; replacement builders preserve the same payment and completed progress. | R14; AC-23/24 | One order slot per site, worker-second accrual in the camp tick (F-6) |
| NPC-08 | Eligible non-busy ordinary NPCs can reserve, collect, and deliver loot within capacity while retaining their role; carrier death leaves cargo on the carrier's corpse. | R15; AC-25/26 | Reservations by item ID; delivered `MoveToCorpse` moves equipment-rooted cargo (F-3) |
| BUILD-01 | Players can pay workers to clear required trees and unlock reachable building sites without producing a wood resource. | R16; AC-27/29 | Site/clearing section, portal-state fixtures (F-1, F-6) |
| BUILD-02 | Players can build and upgrade the main building, walls, and towers through three tiers with completed-main-tier prerequisites. | R17; AC-12/28/31 | Structure state keyed to `RunWorld.Defense` ids; main health (F-6) |
| BUILD-03 | Accepted work orders commit once, preserve progress on interruption, and supply no completed benefits while a new frame remains unfinished. | R18; AC-24/29/30/32 | Frames as `Living && !Completed` defenses; arrows hit frames (F-6) |
| BUILD-04 | An old tier remains functional during an upgrade; valid construction, rebuild, and upgrade completion restores full destination-tier health at the original price/work quantity, while destruction retains the specified last-completed-tier behavior. | R19; AC-31/32 | Order slot separate from completed tier (Pattern 5) |
| BUILD-05 | One fixed repair fee of 50% of current-tier full build valuation, rounded up with a minimum of one and independent of missing health, buys worker repairs to full health including damage during that active order; no extra fee is charged, and damage after closure requires a new purchase. | R20; AC-33/34/35 | Repair order = full-health target, 10 hp/s per worker (Pattern 5) |
| BUILD-06 | Players can rebuild a destroyed defense at its last completed tier while retaining useful inner walls. | R21; AC-36 | Last-completed-tier field on structure state (F-6) |
| BUILD-07 | Standalone tower tiers provide one, two, and three structural archers with no survivor inventory, population use, corpse, or transferable loot. | R22; AC-37/38 | Arrow source discriminator + codec validation (F-8) |
| BUILD-08 | The tier-three main building provides exactly two single-archer level-one attack profiles sharing the main building's health. | R23; AC-39 | Same structural slot model, main attachments (F-8) |

Spec R01 (time/dawn), R24 (interfaces) and R25 (authority/snapshots/config/proof) are delivery obligations without separate IDs; they are covered by Patterns 1–2, the UI binding section and Validation Architecture.
</phase_requirements>

## Summary

Phase 5 and Phase 6 are merged and verified (`16163c9`, 06-VERIFICATION `status: passed`). Phase 7 therefore extends a **real, closed production authority**, not a movement tracer. `FoundationSession` is the only production writer; its immutable `RunPublication` has exactly nine members and is replaced only by `TryPublish`, `PublishInventory` and `Step`/`FinishStep`. The snapshot document is a strict closed v1 schema, the LAN protocol is a strict v2 exact-shape allowlist, Godot reaches Core only through `FoundationCoordinator.SubmitRunAction`/`ReadRunRender`, and no Core gameplay type is public. Nothing in this architecture has an extension registry: every camp feature must edit the same ten-odd predecessor files unless the plans first build a **camp seam** that those files reference once. [VERIFIED: core/FoundationSession.cs:1034-1060, :958-993, :995-1015, :260-280; core/RunSnapshotCodec.cs:84-90; game/foundation/FoundationProtocol.cs:18, :295-306]

The delivered world cannot host the authored camp yet. Actors are clamped to ±59 u in six code sites and the camera to ±320 px (±20 u at 16 px/u), while DT-09 places wall pairs at ±25/±75 u, active portals at ±100 u and map edges at ±320 u (authored at 8 px/u). There is no NPC movement (unleased survivors get a null intent), no route or movement-blocking model, no wildlife actor or faction beyond a binary `Hostile` flag, no structure damage source in production (only DEBUG stationary fixture hostiles), no non-survivor arrow source (the codec rejects it), no production audio player, no survivor display names and no camp configuration in `RunDefinitions`. These are Phase 7-owned foundations and must land before the features that need them. [VERIFIED: core/RunLocomotion.cs:119,190,237; core/RunSnapshotCodec.cs:173; core/RunWorld.cs:44-46,169; core/FoundationSession.cs:522,928-939; game/foundation/FoundationView.cs:89; game/content/config/map-sites.json]

Testing is the Phase 5 shared model: Tier-1 xUnit tests per task, touched Tier-2 groups per plan, the 168 edges as `Phase07_E###_…` Tier-1 methods checked by `edge-check.cjs 7`, Phase 7 rows added only to `tools/game-tests/catalog.json` with drivers under `tests/scenarios/` and procedures in `07-SCENARIOS.md`, rendered LAN as host plus one guest (D-49), the six `UIH.UI-FORMS-CONTROLS.*` handoff rows activated for owner 7, and one `--phase-end --phase 7` run after the whole-phase review. A dry selection evaluated this session already picks 84–89 rows before any Phase 7 row exists. [VERIFIED: tools/game-tests/catalog.cjs select(); docs/workflow/local-testing.md; docs/workflow/shared-game-tests.md]

**Primary recommendation:** Plan a **foundation-first, seam-first** sequence. Wave 1 adds one `RunCamp` aggregate with pre-declared per-feature section files to `RunPublication`, the snapshot, the step pipeline and `RunDefinitions`; wave 2 adds the complete camp wire contract (protocol v3) derived from 07-UI-SPEC; waves 3–4 deliver world extent, portal blockers, NPC movement, clock and camp fixtures. Feature plans then edit only their own section files, so same-wave plans never collide on shared predecessor files. Catalog rows, drivers and `07-SCENARIOS.md` come in one late plan with a single writer.

## Architectural Responsibility Map

KingdomZombies has no web tiers; the equivalent tiers are the enforced projects [VERIFIED: docs/architecture/README.md index; core/KingdomZombies.Core.csproj:15 `InternalsVisibleTo Include="KingdomZombies.Phase1.Tests"`].

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Money, sales, recruitment, role changes, paid orders | Core authority (`FoundationSession` + internal `RunCamp*`) | Godot adapter submits JSON via `SubmitRunAction` | One commit joins eligibility, physical item effects and result; Core types stay internal (R-34) |
| Clock, dawn events, borders, safety, NPC policy, work accrual, wildlife, structural archers | Core step pipeline (`Step`/`FinishStep` camp tick) | Godot supplies only elapsed time (`FoundationCoordinator.Update`) | Host elapsed time is the only clock; views cannot advance work |
| Item ownership, fit, load, food, arrows, damage, death, succession | Delivered Phase 6 Core operations | — | Reused as pure functions on candidate roots; never duplicated |
| Public camp state (sites, plants, wildlife, roster, clock) | Core `RunProjections.Public` → `FoundationPublicWorld` | Godot presenters | Same bytes for every peer; no private item data |
| Viewer-specific camp data (stash stock/money quote, eligibility, carried money) | Core `RunProjections.Private` new `camp` scope | Godot camp window | Stash contents are private to reachable viewers (Phase 6 P02) |
| Tabs, selection, typed quantity, scroll, bag positions, input capture | Godot engine-free interaction model | Godot presenters | View state never enters the host root or snapshot (B-12, UI-SPEC) |
| Wire validation and versioning | Godot `FoundationProtocol` | `FoundationPublicWorld`, `FoundationViewInbox` | Exact-shape allowlists reject unknown fields |
| Definitions | Core `RunDefinitions` (strict typed loader) | Godot native reader via `RequiredRunResources` | One loader, embedded for tests, read natively in game |
| Art and audio playback | Godot presenters under `game/foundation/` | Packaged Phase 4 content | Engine calls only in registered guarded tuples |
| Scenarios and evidence | Shared runner `tools/game-tests/` | Drivers in `tests/scenarios/` | No per-phase runner (D-35/D-41) |

## Project Constraints (from AGENTS.md)

No `CLAUDE.md` and no `.claude/skills` exist for this project; AGENTS.md is the rule index [VERIFIED: AGENTS.md read this session]. Directives the planner must honor:

- Follow [phase branch and PR rules](../../../docs/workflow/ai-collaboration.md#phase-branches-and-pull-requests) before starting and finishing: work stays on `feature/07-camp-economy-and-development`; open a **draft PR to `dev`** at the first implementation push; keep its description current (scope, completed/pending verification, branch, worktree path); mark the same PR ready only after required checks; never merge. Every PR description has a **How to reproduce** section. [VERIFIED: docs/workflow/ai-collaboration.md:7-21]
- Follow [workspace cleanup](../../../docs/workflow/cleanup.md): check free space (checkout drive ≥ 20 GiB, profile drive ≥ 10 GiB) with `node src/godot-game/tools/workspace-cleanup.cjs` before every heavy step; after each plan, wave or repair iteration record evidence, then delete only the bulky payload of superseded runs with `workspace-cleanup.cjs --apply --path <entry>`; keep reports until task end; at task end clean up, stop owned processes and build servers, check user `PATH`, and remove the worktree after push. [VERIFIED: docs/workflow/cleanup.md:13-56,92-101]
- All game code, tests and tools live under `src/godot-game/`; tool folders are named by responsibility, never by phase. [CITED: docs/architecture/repository-layout.md:5-9]
- C# rules are executable: strict analyzers, named arguments, method bodies ≤ 60 lines (`private const int MaxLines = 60;`), R-34 public-type allowlist, engine-access tuples. [VERIFIED: tools/code-rules/BodyLengthAnalyzer.cs:44; docs/code/README.md]
- Implement the whole phase without real game windows; review and fix the whole phase before rendered tests; rendered tests on the development OS at 1280×720 without a VM. [VERIFIED: docs/workflow/local-testing.md:13-21]
- Keep the inspection hub (creator rule; `game/inspection/` stays buildable and its samples unchanged). [CITED: .planning/PROJECT.md:179 via 07-REVIEWS C-16]
- Known engine defects in [engine-defects.md](../../../docs/workflow/engine-defects.md) apply to harness changes (Windows editor import race; item preview handle retention). [VERIFIED: docs/workflow/engine-defects.md:7-10]

## Standard Stack

### Core

No new package, engine, framework or service is introduced. The toolchain is the pinned project toolchain [VERIFIED: probes this session: `node --version` → `v24.22.1`; `dotnet` present at `/c/Program Files/dotnet/dotnet`].

| Component | Version | Purpose | Why standard |
|-----------|---------|---------|--------------|
| Godot .NET | 4.7.2 (pinned) | Native scene, controls, ENet transport, presenters | Delivered; Phases 1–6 build on it |
| C# / .NET | net10.0, LangVersion 14.0 | Core simulation and Godot composition | Delivered strict build |
| xUnit v3 / Shouldly | pinned in `Directory.Packages.props` | Tier-1 tests in `tests/verification/KingdomZombies.Phase1.Tests.csproj` | The only verification project; no sixth project |
| Node.js | 24.22.1 | Shared runner, drivers, binding tools | Delivered Phase 5 runner |

### Supporting (delivered in-repo, reuse instead of building)

| Facility | Location | Use in Phase 7 |
|----------|----------|----------------|
| Shared runner and catalog | `tools/game-tests/check.cjs`, `catalog.cjs`, `catalog.json` | All test selection and phase-end runs |
| Edge census | `tools/game-tests/edge-check.cjs` | `edge-check.cjs 7` at integration and phase end |
| Scenario group adapter | `tools/game-tests/scenario-group.cjs` | Drivers export `open/cases/reset/close/budgetMs` |
| Binding chain | `tools/verification/current-replay.cjs`, `asset-bindings.cjs`, `ac08-bindings.cjs`; `tools/asset-pipeline/cases/text-data.cjs` | After C#, content or catalog/driver changes |
| Cleanup | `tools/workspace-cleanup.cjs` | Free space checks and `--path` deletion |
| Replayable random | `core/ReplayRandom.cs` (`MaxDrawPosition = 1_000_000`) | Second stream for wildlife placement |

### Alternatives Considered

| Instead of | Could use | Tradeoff / decision |
|------------|-----------|---------------------|
| One `RunCamp` aggregate with section files | A new member on `RunPublication` per feature | Rejected: every feature would edit `FoundationSession.cs`, the codec and the protocol (B-02, B-05, C-01) |
| Extending `RunDefinitions` | A second `CampConfiguration` loader (old 07-22) | Rejected (B-06, C-08): duplicate strict loader, late consumers |
| Widening the world to DT-09 units | Mapping DT-09 into ±59 u | Rejected: changes authored distances (12 u danger, 60 u hunting, 20–28 u tower ranges) |
| Behavior trees/ECS for NPCs | Explicit priority policy in Core | Keep explicit priorities from DT-07 `work.overridePriority`/`unassignedPriority` |

**Installation:** none.

## Package Legitimacy Audit

Not applicable: this phase installs no external package (npm, NuGet or other). No `package-legitimacy` check was run because there is nothing to check. A plan that later proposes a dependency must stop for a `checkpoint:human-verify`.

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| (none) | — | — | — | — | — | — |

**Packages removed due to [SLOP] verdict:** none. **Packages flagged as suspicious [SUS]:** none.

## Delivered Architecture the Plans Build On

Every value quoted here was read this session.

### D-1. `FoundationSession` is the single production writer

- Class doc still reads `"Owns identified participants and the sole intent and elapsed movement authority."` (`core/FoundationSession.cs:12`); it is public and allow-listed in `docs/code/visibility-exemptions.json`. Every mutation runs under `private readonly Lock _gate = new();` (`:703`).
- The root is the nested internal class with this exact constructor [VERIFIED: core/FoundationSession.cs:1036-1038]:

```csharp
internal RunPublication(FoundationSnapshot snapshot, RunWorld world, long elapsedMilliseconds,
        RunDefinitions definitions, RunPopulation population, RunInventory inventory, RunCombat.State combat,
        RunDeathAndLoot.State loot, RunSuccession.State succession)
```

- It is constructed in exactly four places: `FoundationSession.cs:373` (constructor), `:874` (`FinishStep`), `:983` (`TryPublish`) and `RunSnapshotCodec.cs:51` (`Decode`) [VERIFIED: grep this session].
- `TryPublish(participants, world, population, inventory, combat, loot, succession)` (`:958-993`) re-runs `RunDeathAndLoot.Reconcile`, `RefreshRest` when the world changed, and `RunSuccession.Settle` on **every** publish, then increments the roster revision. `PublishInventory` (`:995-1015`) adds `ValidInventory` (identity keeping, `RunInventoryRules.IsValid`, saved-layout continuation) and quick-reference invalidation.
- `Step(long elapsedMilliseconds)` (`:260-280`) captures `RunPublication current = _publication;`, runs `RunProjectiles.Advance` with `AdvancePopulation` and `MovementControl` callbacks, then **assigns** `_publication = FinishStep(...)`. Any publish made by a callee inside `Step` is overwritten (C-03).
- `MovementControl` (`:928-939`) returns an intent only for a survivor with a live lease and a current controller; every other survivor gets `(null, 0)`. NPCs never move today.
- Receipt journals are private dictionaries (`_intents`, `_foodRequests`, `_attackRequests`, `_respawnReceipts`, item receipts; `:704-714`) captured by hand in `CaptureRunDocument` (`:716-746`) and installed in `InstallRunDocument` (`:748-770`).
- Reusable internal seams: `AttackUncontrolled(survivorId, sequence, aim)` (`:489-504`, unleased living attacker), `TryAddHostile(id, position, facing, health)` (`:517-541`, DEBUG fixture only), `TryReplaceRunWorld` (`:670-677`), `TryEditInventory(edit, out change, drop)` (`:684-701`). All of them **publish**, so they may be called between Steps but never from inside the step pipeline.
- Starting position: `internal const long StartingPosition = -8000;` (`core/RunPopulation.cs:10`); the main building and stash anchor are at the origin: `RunWorld.Foundation` = `new(origin: default, groundContactSubunits: 0, mainBuilding: default, ranges: DefaultRanges, defenses: [], blockers: [], hostiles: [], anchors: [new Anchor(id: StashId, contact: default, kind: Access.Stash)])` (`core/RunWorld.cs:44-46`), `internal const string StashId = "foundation.stash";` (`:15`), `DefaultRanges = new(refugeUnits: 12, dangerUnits: 12, localUnits: 3, stashUnits: 4)` (`:41-42`).

### D-2. Snapshot: `RunSnapshotDocument` / `RunSnapshotCodec` (strict v1)

- Top-level members are all `required` (`core/RunSnapshotDocument.cs:6-21`): `Version, SessionId, Revision, Elapsed, Participants, World, Population, Inventory, Combat, Loot, Succession, Intents, FoodReceipts, AttackReceipts, RespawnReceipts, ItemReceipts`.
- `internal enum LocationKind { Equipment, CorpseEquipment, Ground, Stash, Container }` (`:23`).
- Codec options [VERIFIED: core/RunSnapshotCodec.cs:84-90]: `private const int Version = 1;`, `AllowDuplicateProperties = false`, `RespectNullableAnnotations = true`, `UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow`. Decode rejects `document.Version != Version` (`:34-37`), rejects null array entries, restores against the **live** `RunDefinitions` (definitions are not in the snapshot), and runs `ValidateRun` (`:111-122`).
- Precedent for safe optional members: `public string MovementPose { get; init; } = "idle";` and four nullable members without `required` (`RunSnapshotDocument.cs:130-134`), added in Phase 6 (`16163c9`).
- Validators that Phase 7 must extend: `ValidSurvivor` (`:167-188`, position `survivor.PositionSubunitsExact is >= -59000 and <= 59000` at `:173`, role `ValidId`, sprint fence `stamp.generation >= 1 && stamp.generation <= root.Population.LastControlGeneration`), `ValidMotion` (`:190-199`, `MovementPose is "walk" or "faster"` when moving else `"idle"`), `ValidateCombat` (`:305-339`, arrow source must be a survivor with `shooter.Hostile == arrow.Hostile`), `ValidImpact` (`:341-354`, kinds `Survivor`, `Terrain`, `Defense`), `ValidHit` (`:356-366`, source and target must both be survivors of opposite factions).
- No game code captures or restores a snapshot: `CaptureRunSnapshot`/`TryRestoreRunSnapshot` (`FoundationSession.cs:407-444`) are internal and only `tests/verification/Phase06SnapshotTests.cs` calls them [VERIFIED: grep of `game/` and `core/` returned no other caller]. Phase 9 owns saves, load and late join.
- `Phase06_E122` rejects a document edited to `root["Version"] = 2` (`tests/verification/Phase06SnapshotTests.cs:208`).

### D-3. Protocol: `FoundationProtocol` v2 exact-shape allowlists

[VERIFIED: game/foundation/FoundationProtocol.cs]

- Constants (`:16-21`): `internal const int MaximumBytes = 32768;`, `internal const int Version = 2;`, `internal const int MaximumWindowSelectors = 16;`, `internal const int MaximumViewRows = 4096;`, `internal const int MaximumViewParts = 256;`. The hello envelope carries `ProtocolVersion` checked by `Compatible(... expected: Version)` (`:73`).
- Action allowlist (`:295-300`):

```csharp
return action is "move" or "attack" or "food" or "select" or "browse" or "close" or "drop" or "quick"
        or "place" or "merge" or "respawn" or "window" or "assign" or "workspace" or "nearby-page"
        or "external-items-page";
```

- Scope allowlist (`:302-306`): `scope is "status" or "nearby" or "own" or "external"` or a window scope `own.1`–`own.16` / `external.1`–`external.16`.
- World body shape (`:44-45`): `["Elapsed", "OriginX", "Ground", "CampLeft", "CampRight", "Actors", "Defenses", "Loot", "Arrows", "Corpses"]`; public part header (`:547`): `["Elapsed", "OriginX", "Ground", "CampLeft", "CampRight"]`.
- Public row shapes (`:560-567`): `"Actors" => ["Id", "X", "Y", "Facing", "Hostile", "BindingId", "Equipment", "Movement", "StrikeAt", "StrikeUntil", "AimX", "AimY", "FlinchAt", "ArrowReady"]`, `"Corpses" => ["Id", "SurvivorId", "X", "Y", "Facing", "Hostile", "At", "Equipment"]`, `"Defenses" => ["Id", "X", "Y", "Living", "Completed", "IsWall"]`, `"Loot" => ["Id", "X", "Y", "Kind"]`, `"Arrows" => ["Id", "X", "Y", "VelocityX", "VelocityY"]`; anything else throws `"WIRE_PUBLIC_COLLECTION"`.
- `Shape(value, names)` (`:652-665`) throws `"WIRE_SHAPE"` on any missing, duplicate or extra property. Actors carry no role, kind or activity; defenses carry no health or tier; arrows carry no source.
- The Phase 6 version bump to 2 is pinned by `Phase06PublicationTests.GameplayVersion_CurrentEpoch_IdentifiesScopedPublicationFrames` (`.ShouldBe(expected: 2)`, `tests/verification/Phase06PublicationTests.cs:36`) and `FoundationLanProtocolTests` (`"\"ProtocolVersion\":2"` → `1` rejection, `:179`).
- Public world assembly: `internal const int MaximumParts = 2048;`, `internal const int MaximumRows = 262144;` (`game/foundation/FoundationPublicWorld.cs:14-15`), `private static readonly string[] _collections = ["Actors", "Corpses", "Defenses", "Loot", "Arrows"];` (`:83`), header copier `Header(JsonElement world)` (`:121-131`).

### D-4. The only Godot → Core path

[VERIFIED: game/foundation/FoundationCoordinator.RunWire.cs:19-98, :236-298; game/foundation/FoundationCoordinator.cs:86-127, :225-241]

- `SubmitRunAction(string kind, JsonElement request)` → host: `DispatchBoundRunAction` → `FoundationSession.DispatchRunAction(identity, (survivor, epoch, sequence), kind, request)` (`FoundationSession.cs:104-125`), which returns `"AccessLost"` for a stale/absent living lease (blocks spectators) and then calls `RunProjections.Dispatch` (`core/RunProjections.cs:141-173`). Guest: envelope to host → `ReceiveRunAction` (`:236`, per-peer sequence/replay fence) → `DispatchPeerAction` (`:285`). Feedback to Godot is only `RunActionFeedback (sequence, kind, status, replayed)` (`:15`).
- `ReadRunRender()` (`:69-95`) pairs `ReadRunPublic()` and `ReadBoundRunViews(...)` at the same revision into a `FoundationRunReadback`; guests read `_guestRunReadback`. `RequestRunWindows(ownGrid, externalGrid)` (`:97`) requests private windows.
- `FoundationCoordinator.Update(elapsed)` calls `_session.Step(elapsedMilliseconds)` every frame and broadcasts at ≥ 16 ms (`FoundationCoordinator.cs:86-127`).
- DEBUG headless time skip: `FixtureAction("fixture-step")` with `if (elapsed is <= 0 or > 180000)` (`FoundationCoordinator.cs:232-241`).
- `RunProjections.Dispatch` routes `"move"`, `"attack"`, `"food"`, DEBUG `"proof-lethal"`/`"fixture-attack"`, and everything else to `ItemAction(... ReadItemAction(root, kind, request))`; JSON/InvalidData failures return `"InvalidAction"` (`core/RunProjections.cs:141-173`). Strict request options are `_strict` (`:175-180`).

### D-5. R-34 public-type allowlist and engine access

- Core is internal except types listed in `docs/code/visibility-exemptions.json` (rule `"R-34"`); `tests/verification/ArchitectureRuleTests.cs:40-50` (`Scan_ProductionVisibility_RejectsUnregisteredPublicType`) rejects any unregistered public type [VERIFIED]. Phase 6 added no public Core type; Phase 7 must not either. A new public type needs a registry row and human approval (`docs/architecture/boundaries.md:15` per C-02).
- Engine calls are legal only in exact `file|type|method` tuples listed in `EngineAccessPolicy._presenters` (`tests/verification/EngineAccessPolicy.cs:127`, matched at `:950`), each opening with a captured `MainThreadGateway.RequireThread()` guard; 127 foundation tuples exist today [VERIFIED: grep count].
- `tools/asset-pipeline/evidence.cjs:765-794` (`guardedHostTuples`) accepts presenter tuples only under `src/godot-game/game/inspection/` and `src/godot-game/game/foundation/` ("A presenter in any other file fails closed"). **Put every Phase 7 Godot file in `game/foundation/`** (also required by catalog impact, see V-6).
- Engine-free Godot models are compiled into the test project by explicit `<Compile Include=... Link=...>` rows (`tests/verification/KingdomZombies.Phase1.Tests.csproj:10-49`), e.g. `FoundationInput.cs`, `FoundationInventoryInteraction.cs`, `FoundationHudState.cs`, the coordinator partials and `FoundationProtocol.cs`.

### D-6. `RunDefinitions` configuration loading

[VERIFIED: core/RunDefinitions.cs:15-19, :51-52, :73-94, :116-142, :289-306, :355-375; core/KingdomZombies.Core.csproj:16-17; game/foundation/FoundationRoot.cs:272; tests/verification/BuildFixture.cs:38]

- `internal const int MaximumDurationSeconds = 600;`, `internal const int MaximumDocumentBytes = 65536;`, `internal const int MaximumStartingStacks = 512;`.
- `DocumentPaths = [InventoryPath, SurvivorsPath, ItemsPath, RunPath, CombatPath, FoodPath]` with paths `"content/config/inventory.json"`, `"content/config/survivors.json"`, `"content/config/items.json"`, `"content/config/run.json"`, `"content/config/combat.json"`, `"content/config/food-wildlife.json"`.
- `Read<T>` checks size, strict UTF-8, `MaxDepth = 16`, unique properties, the `"id"` header and `"version"` = 1, and wraps failures as `"RUN_DEFINITION_INVALID " + path`.
- `ReadFood` reads only the three `food` rows (`Require(condition: rows.Count == 3, field: "food")`); `ReadStart` reads `startingSurvivors` (8..8), `playerLimit` (4..4), `initialUncontrolledRole` (`"unassigned"`), outfit, stash and succession, and ignores `recruitedSurvivorCap`, `livingWildlifeCap`, `initialDay`, `initialPhase`, `initialMainTier`, `initialSiteState`.
- Embedding: `<EmbeddedResource Include="../game/content/config/run.json;../game/content/config/survivors.json;../game/content/config/items.json;../game/content/config/inventory.json;../game/content/config/combat.json;../game/content/config/food-wildlife.json" LogicalName="content/config/%(Filename)%(Extension)" />`. The native reader iterates `FoundationSession.RequiredRunResources` (`FoundationRoot.cs:272`) and the build fixture copies the same paths (`BuildFixture.cs:38`), so **adding a path to `DocumentPaths` plus the csproj include is the whole loading change**; export already includes `*.json` (`game/export_presets.cfg:9`).
- The Phase 7 documents fit the loader: `map-sites.json` 19 287 B depth 6, `structures.json` 14 173 B depth 5, `towers.json` 4 000 B depth 7, `jobs.json` 8 885 B depth 4, `time.json` 678 B depth 2 [VERIFIED: node probe this session]. `world/map.json` is presentation data and need not enter Core.

### D-7. `RunProjections` and `FoundationPublicWorld`

- `RunProjections.Public(root)` (`core/RunProjections.cs:31-78`) builds one anonymous object (`Elapsed`, `OriginX`, `Ground`, `CampLeft = world.CampBorders.left`, `CampRight`, `Actors`, `Corpses`, `Defenses`, `Loot`, `Arrows`) serialized to a `JsonElement`. The actor row builder is `Actor(root, actor, gear)` (`:274-300`).
- `RunProjections.Private(...)` (`:80-139`) returns the `status` scope plus nearby/own/external windows for a living controller.
- `FoundationPublicWorld.Encode` splits all `_collections` rows into `world-part` frames; `FoundationViewInbox` (`game/foundation/FoundationViewInbox.cs`) assembles and fences private scopes by name.
- Stash contents are private: a remote or blocked stash cannot be inspected and private items never appear in public bytes (06-VALIDATION P02, enforced by `Phase06PublicationTests`).

### D-8. Godot composition, workspace slot and input

[VERIFIED: game/foundation/FoundationRoot.cs:20-32,220; FoundationInput.cs:16-19,101-112; FoundationWorldInput.cs:100-166,215-245; FoundationInventoryWorkspace.Layout.cs:32-160]

- `FoundationRoot : Control` is the only production node script; presenters are plain composed classes. One slot: `internal FoundationInput.IWorkspace? WorkspaceInput { get; set; }` (`FoundationRoot.cs:220`), set to `_inventory` at `:32`.
- `IWorkspace { bool CapturesWorld { get; } bool Handle(WorkspaceCommand command); }` with `WorkspaceCommand { Interact, Inventory, Escape }`; gameplay is `WorldAllowed(alive, focused, popup, panel, guiFocused)`. `FoundationWorldInput.HandleKey` routes Escape/E/I to `HandleWorkspace`, which asks the slot first and otherwise calls `SelectNearby()` for E.
- Layout helpers named by 07-UI-SPEC (`Surface`, `Flow`, `Compact`, `Caption`, `ScrollFlow`, `ButtonAt`, `LabelAt`, `TextLine`, `Bounds`) are **private instance methods of the partial class `FoundationInventoryWorkspace`** (`FoundationInventoryWorkspace.Layout.cs:32-160`). `Bounds()` = `new Model.Rect(x: 24, y: 112, width: Math.Max(val1: 320, val2: (int)size.X - 48), height: Math.Max(val1: 240, val2: (int)size.Y - 192))`.
- Production copy is hard-coded English (`game/foundation/FoundationCopy.cs`); production code does not read the TXT-01 catalog (only `core/ContentPack.cs` for the inspection hub).
- No production audio playback exists; `AudioStreamPlayer` appears only in `game/inspection/AudioPreview.cs` and `InspectionShell.cs` [VERIFIED: grep].
- Camera: `world.Position = new Vector2(x: 640 - Math.Clamp(value: camera, min: -320, max: 320), y: 0);` (`FoundationView.cs:89`) and `Math.Clamp(value: value, min: -320, max: 320)` (`FoundationSpectator.cs:356`); actors draw at `PositionSubunits * 16f / 1000` (`FoundationView.cs:52,78`); aim converts with `localX * 1000 / 16` (`FoundationInput.cs:53`). The placeholder ground polygon spans x −960…960 px (`FoundationWorld.tscn`).

## File-Touch Matrix (shared predecessor files)

"Seam" = the wave-1/2 seam plans in the recommended decomposition (see last section). After the seams, feature plans should touch only the cells marked.

| Shared file | Why it must change | Recommended owner |
|-------------|--------------------|-------------------|
| `core/FoundationSession.cs` | `RunPublication` member, 4 construction sites, `TryPublish(camp:)`, camp tick hook in `FinishStep`, NPC intent in `MovementControl`, camp receipt journal capture/install | Core seam only (+ one bounds edit at `:522` by the world plan) |
| `core/RunSnapshotDocument.cs` | `required CampData Camp`, `CampReceipts`, new `LocationKind` value for animal meat, arrow source kind | Core seam (Camp section); wildlife plan (`LocationKind`); structural-guard plan (arrow source) |
| `core/RunSnapshotCodec.cs` | Capture/Decode/Validate camp; position bound `:173`; `ValidImpact` wildlife kind; arrow/hit source validation | Core seam; world plan (`:173`); wildlife plan; structural-guard plan — one per wave |
| `core/RunDefinitions.cs`, `core/KingdomZombies.Core.csproj` | DT-01 Phase 7 fields, DT-02/07/08(all)/09/10/11 typed sections, embedding | Core seam only (all six documents at once) |
| `core/RunProjections.cs` | Public camp collections/header, private `camp` scope, `Dispatch` → camp actions | Wire seam only |
| `core/RunWorld.cs` | Travel limit, authored sites/portal blockers, `Defense` tier/maximum/frame, main-building health | World plan; structures plan |
| `core/RunLocomotion.cs` | Travel limit, blocker collision for survivors | World plan; NPC movement plan (sequential) |
| `core/RunProjectiles.cs`, `core/RunCombat.cs`, `core/RunDamage.cs` | Frames damageable, wildlife contacts, structure-sourced arrows/hits, target predicate | Wildlife plan; structures plan; structural-guard plan (sequential) |
| `core/RunStash.cs`, `core/RunPopulation.cs` | Minting helpers; ordinary-survivor filter, recruit add | Economy plan |
| `core/RunCombatFixture.cs` (DEBUG) | Camp fixture modes, structure-attack trigger, destroyed-portal variant | NPC movement/safety plan |
| `game/foundation/FoundationProtocol.cs`, `FoundationPublicWorld.cs`, `FoundationViewInbox.cs`, `FoundationCoordinator.RunWire.cs` | v3, camp actions, collections, header, `camp` scope | Wire seam only |
| `game/foundation/FoundationAutomation.cs` | DEBUG camp action kinds, fixture modes | Wire seam (kinds); NPC/fixture plan (modes) |
| `game/foundation/FoundationRoot.cs`, `FoundationWorldInput.cs`, `FoundationInventoryWorkspace*.cs` | Camp window slot, E routing, Stash tab header, helper extraction | Camp window plan; site panel plan (sequential) |
| `game/foundation/FoundationHud.Live.cs` | Clock, hint move, Open inventory disable reason | Clock plan; camp window plan (different waves) |
| `game/foundation/FoundationView.cs`, `FoundationSpectator.cs`, `FoundationWorld.tscn` | Camera clamp, ground extent | World plan |
| `tests/verification/EngineAccessPolicy.cs`, `KingdomZombies.Phase1.Tests.csproj` | New presenter tuples, engine-free model links | One Godot plan per wave |
| `tests/verification/Phase06SnapshotTests.cs`, `Phase06PublicationTests.cs`, `FoundationLanProtocolTests.cs`, `FoundationMovementTests.cs` | Pinned version/bounds values | The seam or world plan that changes the pinned value |
| `tools/gameplay-checks/rendered.cjs` | `rendered.world` asserts the ±59000 clamp (`:260-278`) | World plan |
| `tests/scenarios/phase06-*.cjs` | Stash opening path changes (Close camp, Stash tab) | Camp window plan (headless) and scenarios plan (rendered) |
| `tools/game-tests/catalog.json`, `catalog.cjs`, `catalog.test.cjs`, `tests/scenarios/phase07-*.cjs`, `07-SCENARIOS.md` | Rows, impact, owner-7 handoff activation, drivers | Scenarios plan only |
| `game/content/**` (config, text, schema), `docs/content/fields.md`, packs, `pack-index.json` | Only if a content value or field changes | Avoid in Phase 7; if unavoidable, one plan with the full binding chain |

## Extension Recipes (how to add camp state without collisions)

### S-1. Camp core seam (one aggregate, pre-declared sections)

Add one immutable `RunCamp` aggregate and pass it through the root exactly once:

1. `RunPublication` gains `RunCamp camp` (`Camp` property). Update the four construction sites (`FoundationSession.cs:373, :874, :983`, `RunSnapshotCodec.cs:51`). `TryPublish` gains an optional `RunCamp? camp = null` defaulting to `current.Camp`.
2. Create `RunCamp` with **one property per feature section, each a record in its own file**, all present from day one with an empty/initial state: clock/events, territory (sites, portals, clearings), structures and orders, people (recruit counter, NPC activity records, reservations), resources (plants), wildlife (animals, random stream), structural guards, quote/receipt data as needed. Feature plans then fill in their section file only.
3. The seam defines the **camp tick contract** once: `FinishStep` calls one `RunCamp.Advance(...)` that invokes each section's `Advance` in a fixed order (clock and dawn events → territory/safety → orders/work accrual → resources/wildlife → structural guards → NPC policy decisions for the next step). Sections receive and return a candidate bundle (population, inventory, world, combat, camp) built with pure Phase 6 operations; the bundle is validated once with the same `ValidInventory` rule before `FinishStep` constructs the root.
4. `MovementControl` consults a camp-owned NPC intent table for survivors **without a lease** (leased survivors keep their player intent). NPCs walk only (no sprint), so `SprintFence` stays null and passes `ValidSurvivor`; work and retreat poses live in the camp activity record, never in `MovementPose`.
5. Snapshot: add `public required CampData Camp { get; init; }` and a camp receipt array to `RunSnapshotDocument`; each section supplies its own nested `Data` DTO, capture, restore and validate functions in its own file, called from the codec once. **Recommended version policy:** keep `Version = 1` and make `Camp` required. No persisted v1 document exists outside tests (no game caller of capture/restore), Phase 9 owns save compatibility, and bumping to 2 would invert `Phase06_E122`'s assertion that `Version = 2` is rejected. If the planner prefers a bump, it must edit `Phase06SnapshotTests.cs:208` in the same task and record why. Never use a non-required member as a "maybe absent" camp: a restored run without camp data must reject, not silently start an empty camp. [ASSUMED: policy choice; evidence for its premises is VERIFIED above]
6. Commands that need idempotency (purchases, sales, role changes, orders) use one camp receipt journal keyed like `_foodRequests` (binding, generation → sequence, status), captured into the document. Duplicate sequence returns the recorded status with `replayed: true` and no second charge.
7. `RunDefinitions` gains one `Camp` member built from DT-01's Phase 7 fields and DT-02, DT-07, all of DT-08, DT-09, DT-10, DT-11 — all six paths added to `DocumentPaths` and the csproj include in the same task. Duplicated values get one authority or a startup equality check: DT-01 `recruitedSurvivorCap` 100 vs DT-07 `recruitment.populationCap` 100; DT-01 `livingWildlifeCap` 24 vs DT-08 `wildlife.livingCap` 24; DT-01 `initialUncontrolledRole` vs DT-07 `recruitment.initialRole`; DT-03 `load.softKilograms` vs DT-07 `hauling.softLoadKilograms` 20/`returnKilograms` 16 (C-08). The 600 s duration cap fits DT-02 (`"daylightSeconds": 600`, `"nightSeconds": 300`).

### S-2. Camp wire seam (complete contract first, protocol v3)

07-UI-SPEC fixes every displayed value, so the wire contract can be written once:

1. **Public** (all peers): a header extension (`Day`, `Phase`, `PhaseRemaining`, recruit price and population counts) and new collections such as `Sites` (id, kind, side, tier, health, maximum, frame/destroyed state, order kind, progress, workers, waiting reason), `Plants` (id, stock), `Wildlife` (id, species, X, Y, alive), `Portals` (id, active) and `People` (id, label, role, activity, reason, at-main, controlling slot). Add them to `RunProjections.Public`, `FoundationProtocol.ValidateWorld`/`ValidPublicPart`/`ValidatePublicRow`, `FoundationPublicWorld._collections` and `Header`.
2. **Private** `camp` scope (requested only while a camp window or site panel is open, and only answered while the viewer is in reach): stash food stock per food, stash money, the viewer's carried money, per-action eligibility and blocking reason. Stash data **must not** go public (D-7). Add the scope to `ValidScope`/`ValidScopeBody`, `FoundationViewInbox`, `ReadBoundRunViews`/`ReadRunRender` and `RequestRunWindows`.
3. **Actions**: add all camp kinds at once to `KnownAction` and `RunProjections.Dispatch` (for example `camp-recruit`, `camp-role`, `camp-sell`, `camp-order`), routed to one internal `RunCampActions` dispatcher that returns `"Unavailable"` for not-yet-implemented kinds. Requests are strict JSON (`_strict`). Rejections are status codes; current values arrive through the projections (C-02).
4. To keep feature plans out of `FoundationProtocol.cs`, put the camp field lists in a separate engine-free `FoundationCampProtocol` table file whose per-section arrays the hub references; feature plans edit only their own section's arrays. [ASSUMED: structuring choice]
5. Bump `FoundationProtocol.Version` to **3** (Phase 6 precedent: v2 in `16163c9`), updating `Phase06PublicationTests.cs:36` and `FoundationLanProtocolTests.cs:179`. Guests and hosts must run the same build; the hello check already rejects a mismatch.
6. DEBUG automation: extend the kind whitelist at `FoundationAutomation.cs:191-192` (`return kind is "select" or "browse" or "quick" or "place" or "merge" or "drop" or "assign" or "food" or "close"`) with the camp kinds so headless drivers can submit them through `SubmitRunAction`.
7. Measure the public world for a 100-survivor, many-site camp against `MaximumRows`/`MaximumParts` and the 32 768-byte message limit (C-10); an oversized world publication is skipped for that tick (06-09-SUMMARY), which would stall guests silently.

### S-3. Adding a feature after the seams

A feature plan edits: its section file(s) in `core/` (state, Advance, capture/restore/validate, projection rows, action handler), its `FoundationCampProtocol` arrays, its Tier-1 test class(es) `tests/verification/Phase07<Feature>Tests.cs` with `[Trait("Tier", "1")]`, and — only if it renders — its presenter in `game/foundation/` plus `EngineAccessPolicy` tuples and csproj links. It never edits `FoundationSession.cs`, the codec hub, `RunProjections.cs` or `FoundationProtocol.cs`.

## Missing Foundations and How to Build Them

### F-1. World extent, scale and authored camp geometry

**Delivered:** ±59 000 subunits in `RunLocomotion.cs:119,190,237`, `RunSnapshotCodec.cs:173`, `RunWorld.cs:169` (`const long ActorTravelLimit = 59000;`), `FoundationSession.cs:522`, `FoundationSnapshot.cs:68` (public type), `FoundationNativeRegression.cs:263`; tests `FoundationMovementTests.cs:78,85`, `Phase06SnapshotTests.cs:48,60`, `FoundationLanProtocolTests.cs` (`"59001"` invalid); rendered regression `tools/gameplay-checks/rendered.cjs:260-278` (`requireTrue(right.actor.PositionSubunits===59000 && ...,'RIGHT_CLAMP')`, case `gameplay-checks.rendered.world`, required, owner 2). Camera ±320 px.

**Authored (DT-09, `game/content/config/map-sites.json`):** `"pixelsPerUnit": 8`, `edges` `[-320, 320]`; portals `left/right.portal.1–3` at ±100/±190/±280 with `"blocker":{"rect":[-1,-64,2,70],"blocks":["survivor"],"passes":["zombie"],"extendsAllJumpHeights":true}`; walls ±25 (`.1`), ±75 (`.2`, clearing 1), ±155 (`.3`, clearing 2, requires portal 1 destroyed), ±245 (`.4`); towers ±21/±71/±151/±241; clearings ±50/±125/±215; plants berry ±10, ±50 and fruit ±16 (`dawnStock` 8/6); wildlife zones ±45/±130/±230, width 15, batch `{"rabbit":2,"deer":1}`. Rules: `"activePortal": "uncrossable-survivor-boundary-all-jump-heights"`, `"firstSitePairs": "available-without-clearing"`, `"outerSites": "associated-clearing-and-all-intervening-portals-destroyed"`. `"initialSiteState": "unbuilt"`, `"initialMainTier": 1` (DT-01).

**Recommendation:** keep Core units (`SubunitsPerUnit = 1000`) and the runtime 16 logical px per unit; use DT-09 positions as gameplay truth (×1000 subunits). Replace every ±59 000 literal with one constant derived from or checked against DT-09 `edges` (±320 000). Seed the production world from DT-09: active portal blockers on both sides (production starts with all portals active; Phase 8 destroys them), unbuilt wall/tower sites as camp structure records (not `Defense` rows until a frame exists), clearings, plants and wildlife zones. Widen the camera clamp to `edge × 16 − 640` px and extend the ground. Draw 8 px/u authored map art at integer scale 2 so it aligns with 16 px/u gameplay. Update the pinned tests and `rendered.world` in the same plan (the case should clamp at the active left/right portal blocker instead of ±59 000). [ASSUMED: art scale 2 and the exact rendered.world rewrite — verify against Phase 4 art bodies before execution]

### F-2. Borders, safety and danger (reuse, do not duplicate)

`RunWorld.Borders()` (`core/RunWorld.cs:199-223`) already returns the outermost `IsWall && Completed && Living` defense per side, else `MainBuilding.X ± RefugeUnits × 1000`; towers, unfinished and destroyed walls are excluded. `Safety(actor)` (`:78-83`) is inclusive Euclidean against `RunWorld.Hostiles` within `DangerUnits`. These satisfy AC-03 and the 12 u cutoff; Phase 7 adds **route** safety (no hostile within 12 u of any point of the route and work location; no active portal crossed) as a new function, and keeps exterior-work permission distinct from `SafeGroundRest` natural recovery (`DT-07 safety.exteriorNaturalHealing: false`). `RunWorld.Hostiles` are points independent of population positions; if a stand-in hostile ever moves, the point must be updated in the same candidate.

### F-3. NPC movement, routes, activity and autonomous actions

- **Movement:** camp NPC intent table → `MovementControl` for unleased survivors (S-1.4). The world is one horizontal line; a route from x₁ to x₂ is reachable iff no active survivor-blocking portal lies strictly between them and both lie within the travel limit. Add blocker collision to `RunLocomotion` for survivors (stop at the blocker face at every height, because `extendsAllJumpHeights`), which also stops players. Wildlife and zombies are not survivors and are unaffected.
- **Activity record (single owner, C-14):** one record per survivor ID (activity, target ID, stage, reason, cargo item IDs, last-decision time for the 20 s equipment interval) in the people section. Role stays on `Survivor.Role` (validated by `ValidId` at `RunSnapshotCodec.cs:172`). Cargo is item IDs only; ownership stays in `RunInventory`.
- **Discrete NPC actions inside the tick:** use pure operations on the candidate (`RunItemTransfer.Move/Split/Merge/RemoveOne`, `RunStash.Deposit/WithdrawToCarried`, `RunFood.Prepare(current, survivor, …)`, `RunCombat.Prepare(current, attacker, aim)`), building an intermediate `RunPublication` where an operation requires one. Never call `TryPublish`, `PublishInventory`, `TryEditInventory` or `AttackUncontrolled` from inside `Step`.
- **Control changes:** `RunSuccession.Settle` can lease any NPC on any publish. The policy must skip leased survivors, release their reservations and keep their cargo; a returned survivor resumes from its record.
- **Hauling death:** `RunInventory.MoveToCorpse` moves only Equipment-rooted items (`core/RunInventory.cs:71-79`); cargo carried in equipped bags or hands is Equipment-rooted, so carrier death leaves it on the corpse without new code.
- **Food:** NPC eating writes the shared `Survivor.FoodAvailableAt`; the player cooldown is DT-03 2 s, the NPC cooldown DT-08 `"cooldownSeconds": 6`. Decide explicitly that the timestamp is set with the NPC value when an NPC eats and the player value when a controlled survivor eats (B-10). NPC arrow refill/fallback is new Core work beside `RunCombat`; COMBAT-04 credit stays with Phase 8 (B-19).

### F-4. Structure damage source and stand-in hostiles

Production has no hostiles or defenses; DEBUG `RunCombatFixture` creates stationary hostile survivors via `TryAddHostile` and only for modes `if (mode is not ("field" or "bow" or "life" or "far" or "wire"))` (`core/RunCombatFixture.cs:22-25`); `fixture.request` is 1–16 bytes (`FoundationAutomation.cs:42-50`); attacks fire only on the local-binding DEBUG `fixture-attack` trigger. Hostile arrows already damage defenses (`RunProjectiles.cs:159-170`, `Apply` `:189-201`). **Recommendation:** add a DEBUG camp fixture family (for example `camp`, `camp-breach`, `camp-portal`) that seeds authored camp state, places stationary hostile bowmen and melee stand-ins at authored positions, and a `fixture-structure-attack` trigger that makes a named stand-in fire at a named structure. Phase 7 rule acceptance may count fixture hostiles that use production combat rules, exactly as Phase 6 did; zombie AI, pursuit and waves stay Phase 8. The "attacker of the defended structure" fact for AC-37 is derivable from recorded defense impacts (`RunProjectiles.Impact` with `Kind.Defense`, target ID and the arrow's `SourceId`).

### F-5. Wildlife actors, faction, meat, corpses and daily identities

Recommended representation: **a separate wildlife collection in the camp aggregate**, not population rows. Population rows would leak into successor candidates (`RunPopulation.Candidates()`, `:131-136`), NPC inventory targets (`RunExternalAccess.Nearby`, `:20-35`), recruitment counts and the `Hostile` faction test (`RunCombat.cs:213`, `RunProjectiles.cs:174`). Consequences to plan:

- Per-species speed and health from DT-08 `prey` (`rabbit` 15 HP, 4 u/s, 2 meat; `deer` 40 HP, 4.5 u/s, 5 meat), detection `"dangerDistanceUnits": 8` from camp characters, `"hunterBeyondBorderUnits": 60`, `"activePortalCrossing": false`.
- Hunter arrows: add a wildlife contact pass and an `Impact` kind for wildlife in `RunProjectiles` and `ValidImpact`; only friendly arrows may hit wildlife; towers never target wildlife (`towers.json targeting.wildlife: false`).
- Meat: mint real IT-10 items at admission into a new non-accessible location (for example an animal-owned location kind added to `RunInventory`, `RunInventoryRules`, `RunSnapshotDocument.LocationKind` and the codec), and move the same items at death into a `Ground(pileId)` carcass pile that hauling and players can loot. Identity is created once; death and pickup never reroll (AC-09). [ASSUMED: "existing meat inventory" interpreted as items minted at admission; an integer-on-record alternative would mint at death]
- Daily identity: processed event IDs such as `dawn.{day}.introduce-wildlife.{zone}` committed with the admissions; animal IDs derived from zone, day and ordinal; skipped/partial batches still mark the event processed (AC-10, E165).
- Randomness: a second persisted `ReplayRandom` stream (seed + draw position) in the camp, so `RunSuccession`'s stream stays unchanged.

### F-6. Structures, orders, frames and main-building health

- `RunWorld.Defense` is `{Id, Contact, Completed, Living, IsWall, Health}` with `health = 100` default and no tier or maximum (`core/RunWorld.cs:249-267`); arrows hit only `defense is { Completed: true, Living: true }` (`RunProjectiles.cs:161`); the main building is a point with no health (`:33`).
- **Single authority (B-10):** keep health in `RunWorld.Defense` (projectiles already damage it) and extend it with kind, tier, maximum health and frame state; keep last completed tier and the order in the camp structure record keyed by the same ID. Give the main building a `Defense`-like structure row (not a wall, never a border) so damage, repair and destruction use the same path.
- **Frames:** a new or rebuilt frame is `Living && !Completed` at 25% of destination maximum (DT-10 `"unfinishedHealthFraction": 0.25`); change the arrow filter to `Living` so frames are damageable while borders still require `Completed`. An upgrading structure stays `Completed` at its old tier.
- **One order slot per structure/site (B-16):** one order type with a kind discriminator (clearing, construction, upgrade, repair, rebuild), paid terms captured at acceptance (price, worker-seconds, or full-health target), progress, and contributor IDs. A second paid request rejects without charge.
- **Workers:** unassigned only, priority per DT-07 `"unassignedPriority": ["paid-main-repair","paid-outer-wall-repair","other-paid-repair","paid-construction-upgrade","paid-clearing","corpse-hauling","fireside-idle"]`, `"maximumWorkers": 3`, tie `"nearest-reachable-eligible"` then stable ID; repair `"healthPerWorkerSecond": 10`.
- **Configured tiers** [VERIFIED: structures.json via node probe]: main 600/1400/3200 HP, price 0/200/500, work 0/90/150 s, valuation 100/300/800, fee 50/150/400, fireside 8/12/16; wall 250/900/2200 HP, price 20/60/140, work 20/35/50, rebuild 20/80/220, fee 10/40/110, requires main 1/2/3; tower 300/800/1600 HP, price 40/90/180, work 30/45/60, rebuild 40/130/310, fee 20/65/155; clearing prices 15/25/35, work 30/45/60.

### F-7. Item creation helpers, payments and NPC transfer paths

- `RunStash.AddStartingStack` creates a **new** item without merging and throws `"RUN_STARTING_STASH_FIT"` when no cell fits (`core/RunStash.cs:23-31`); `FindStashCell` already opens a new page when every page is full (`:158-175`); `Deposit` merges stack-first but requires an existing non-stash path (`:33-61`); `PlaceInStorage` and `FindStashCell` are private. Add internal helpers for minting into the stash stack-first (sale proceeds, recruit-free) and into a survivor's carried storage (gathered food; recruit outfit into equipment slots), owned by the economy plan and reused by gathering, wildlife and recruitment.
- Payment: carried money is `inventory.CarriedBy(survivorId).Where(item => item.DefinitionId is "IT-01")` (same rule as `Hud.Money`, `core/RunProjections.Hud.cs:30`). Spend exact integer amounts from stacks in stable item-ID order, leaving change in the original stacks (DT-07 `"change": "original-stacks"`); never touch stash, NPC, corpse or other players' money.
- Recruits: `RunPopulation.Add(survivor)` exists (`:125-129`); IDs today are `survivor-{ordinal:D2}` from `Create` (`:28-32`). Persist a next-ordinal counter in the camp; do not call `CreateInitialInventory` (it rebuilds the starting stash). Commit through a normal publish so `RunSuccession.Settle` serves queued Respawn requests (AC-11). Fireside and total counts exclude `Hostile` rows (fixture hostiles are population entries).
- Food sale quote: validate the submitted food, quantity and unit price against current stash stock and configured price; reject unchanged with current values when stock < quantity or the price differs (D-14). Do not use `ReadRunViewFence`'s inventory version, which changes on any inventory change (C-09). [ASSUMED: no extra revision token is needed for D-14]

### F-8. Non-survivor arrow sources (towers and main attachments)

`RunProjectiles.Launch(current, RunPopulation.Survivor shooter, aim, damage)` takes origin, `SourceId` and faction from a survivor (`core/RunProjectiles.cs:11-33`); the codec requires `survivors.TryGetValue(key: arrow.SourceId, ...)` and `shooter.Hostile == arrow.Hostile` (`RunSnapshotCodec.cs:314-315`) and `ValidHit` requires a survivor source (`:360`). Add an arrow-source discriminator (survivor or structure slot) to `RunProjectiles.Arrow`, `RunDamage.Hit` and their DTOs; validate structure sources against the camp's structural slots (`{structureId}.archer.{n}`; main attachments `guard-left`/`guard-right`); origins from DT-11 `sockets[].projectileOrigin` and `mainAttachments[].position` converted to world units. Profiles: towers 1/2/3 archers, 20/24/28 u, 14/20/26 damage, 1.4 s; main tier 3: two attachments at the tier-1 profile sharing main health (`towers.json`). One plan owns these edits; the main-attachment work reuses them.

### F-9. Production presentation gaps

- **Audio:** no production player exists; add one `game/foundation/` cue presenter that plays committed one-shot events once per event ID (AU-12/13/14/16/17/20/25/26) and never on republish or reinstall (AC-41). Listening verdicts remain Phase 9.
- **Survivor display names:** production survivors have IDs only; Phase 6 labels NPCs `"Survivor"` (`FoundationInventoryWorkspace.External.cs:602`). The People roster and copy (`{name} joined the camp.`) need a label rule (see Open Question 1).
- **World art:** structures (`content/packs/main-buildings.json`, `defenses.json`, `guards.json`), wildlife (`corpses-wildlife.json`), work animations (`content/animation/work-special.json`) and portals (`effects-portals.json`) are packaged; production loads packs directly through `Godot.FileAccess` as `FoundationAppearanceAssets` does (`:28-117`). Do not reference `game/inspection/` types from production.

## Architecture Patterns

### System Architecture Diagram

```mermaid
flowchart TD
    P[Player click or key in camp window / site panel] --> V[Engine-free camp interaction model]
    V --> S[FoundationCoordinator.SubmitRunAction kind+JSON]
    G[Guest peer] -->|action envelope| R[ReceiveRunAction sequence fence]
    S --> D[FoundationSession.DispatchRunAction lease check]
    R --> D
    D --> Q{Camp receipt: duplicate?}
    Q -->|yes| RR[Recorded status, replayed]
    Q -->|no| A[RunCampActions handler on current root]
    A --> E{Range, funds, caps, target state, quote valid?}
    E -->|no| X[Status code, nothing changed]
    E -->|yes| C[Pure candidate: payment, items, population, camp]
    C --> TP[TryPublish / PublishInventory: validate, Reconcile, Settle]
    T[Host elapsed: Coordinator.Update] --> ST[Step: projectiles + movement with NPC intents]
    ST --> CT[Camp tick: clock/dawn events, safety, work, wildlife, guards, NPC actions]
    CT --> FS[FinishStep: one validated RunPublication]
    TP --> PUB[RunPublication incl. Camp]
    FS --> PUB
    PUB --> PJ[RunProjections.Public + private camp scope]
    PJ --> W[FoundationPublicWorld / view parts, protocol v3]
    W --> RD[ReadRunRender on host and guests]
    RD --> UI[Camp window, site panel, HUD clock, world cues, audio once per event]
    PUB --> SNAP[CaptureRunSnapshot (tests only; Phase 9 saves)]
```

### Recommended Project Structure

```
src/godot-game/
├── core/
│   ├── RunCamp.cs                 # aggregate + tick order (seam)
│   ├── RunCamp<Section>.cs        # one file per section: Clock, Territory, Structures, Orders,
│   │                              #   People (activity, reservations, recruits), Plants, Wildlife, Guards
│   ├── RunCampActions*.cs         # command handlers (per feature partial files)
│   ├── RunCampDefinitions.cs      # typed DT-02/07/08/09/10/11 + DT-01 fields, built by RunDefinitions
│   └── (edited) FoundationSession, RunSnapshot*, RunProjections, RunWorld, RunLocomotion, RunProjectiles…
├── game/foundation/
│   ├── FoundationCampProtocol.cs  # camp wire field tables (engine-free, linked into tests)
│   ├── FoundationCampInteraction.cs # tab/selection/quantity view state (engine-free, linked)
│   ├── FoundationCamp*.cs         # camp window, site panel, world cues, structure/wildlife presenters, audio
│   └── (edited) FoundationRoot, FoundationWorldInput, FoundationInventoryWorkspace*, FoundationHud.Live…
├── tests/verification/Phase07*Tests.cs   # Tier-1, Phase07_E###_ methods
└── tests/scenarios/phase07-*.cjs         # one driver per run group + phase07-drivers.test.cjs
```

All names are proposals; the planner names types (07-UI-SPEC: proposed class names are not binding).

### Pattern 1: One current-state transaction with exact terms

The request carries the visible terms (target, price or quantity and unit price). The handler resolves the acting survivor from the trusted lease, checks range (main building 4 u = `StashUnits`; sites `interactionRadius` 3), funds, caps, target state and terms, prepares every item and state change on a candidate, validates once, then commits once. Rejections return a reason code and change nothing; the client shows current projected values. (Carried forward from the old research; re-grounded on `DispatchRunAction` and `PublishInventory`.)

### Pattern 2: Explicit time with individually committed dawn events

Advance phase time from host elapsed only; at a boundary inside the step interval, process transition events in DT-02 order (`"dawnEvents": ["advance-day", "update-stage", "refill-plants", "introduce-wildlife", "retreat-eligible-zombies", "autosave"]`) and record each processed ID in the same candidate. Phase 7 implements `advance-day`, `refill-plants` and `introduce-wildlife`; it records but does not perform `update-stage`, `retreat-eligible-zombies` and `autosave` (Phase 8/9) and must not claim them. `"activeGamePauses": false`: menus never pause. Loading is not dawn (AC-02). Within one `Step`, movement is integrated once; the camp tick must apportion work and timers to the part of the interval in which they apply (for example stop exterior work at the nightfall instant). Declare the equivalence tolerance for "1 × N ms vs N × 1 ms" (AC-01) in the tests.

### Pattern 3: Interruptible NPC policy over real operations

Order each NPC's decision as DT-07 `"overridePriority": ["safety-escape","immediate-self-defense","necessary-food","essential-restocking"]`, then role duty, then optional hauling. A role is not an activity: an assigned hunter waiting for gear stays a hunter (`missingEquipment: "Waiting for equipment"`). Release only unused reservations on interruption; collected cargo stays with the carrier. Decisions read the start-of-step root; effects are applied in the tick.

### Pattern 4: Reservations protect selection; transfers establish ownership

Reserve by item ID and quantity without moving the item. At pickup recheck source, fit, load, safety and existence, then transfer once with the pure operations. Snapshot restore validates reservations against actual sources and carriers and rejects contradictions atomically.

### Pattern 5: Completed structure state separate from the paid order

Completed tier and benefits change only at validated completion; completion sets full destination health once; destruction ends the order without refund and cannot be undone by later work. A repair order is a full-health target, not purchased health: further damage during the order is covered, the order closes at full health, later damage needs a new purchase, and the D-16 bar shows current/maximum health.

### Anti-Patterns to Avoid

- **Publishing from inside `Step`:** `_publication = FinishStep(...)` overwrites it (C-03).
- **Parallel facts:** a second border, role, food cooldown, structure health or money field next to the delivered one (B-10).
- **View state in the root:** tabs, selection, typed quantity, bag positions (B-12).
- **Stash data in the public world:** breaks Phase 6 privacy (P02).
- **Public Core types or direct adapter→Core links:** violates R-34 (C-02).
- **New folders outside `game/foundation/` or a phase-named tool folder:** fails `evidence.cjs` and throws `SELECTION_UNKNOWN_IMPACT` (verified dry run).
- **Copying the inspection sale behavior:** the sample has `"sampleDataOnly": true` and a confirmation modal; production follows D-10–D-14 and leaves `game/inspection/CampLayouts.cs` and `content/ui/camp-panels.json` unchanged (C-16).

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| NPC inventory edits, deposits, withdrawals | Parallel NPC bag or wallet | `RunItemTransfer`, `RunStash`, `RunInventoryRules.IsValid`, `ValidInventory` | Identity, fit, rotation, nesting and load rules already proven by Phase 6 edges |
| NPC/structure hits | New damage/faction code | `RunCombat.Prepare`, `RunProjectiles`, `RunDamage` with a source discriminator | Armor, friendly pass-through, terrain and death attribution |
| Control after recruitment | Own successor picker | `RunSuccession.Settle` on publish | FIFO waiting, replay random, receipts |
| Death and corpses | Custom cargo transfer | `RunDeathAndLoot.ApplyDeaths`/`MoveToCorpse` | Equipment-rooted cargo already moves |
| Config parsing | Second loader | `RunDefinitions.Read<T>` helpers | Size, UTF-8, depth, unique-key and header checks |
| Test selection, evidence, timeouts | Phase 7 runner/manifest | `tools/game-tests/check.cjs`, catalog, `scenario-group.cjs` | D-35/D-41; AC-39 of 05-SPEC |
| Edge census | Per-edge catalog cases | `edge-check.cjs 7` + Tier-1 methods | Census fails on missing/duplicate/unexpected IDs |
| UI row layout | Hand-written widths | Delivered `Flow`/`Caption` rules (extract to a shared helper) | 06-26 layout repairs |

**Key insight:** the new work is policy and camp state; ownership, combat, control, transport, lifetime and test accounting stay shared.

## Runtime State Inventory

Not a rename/migration phase. The bounds widening and protocol bump change no stored runtime data: there are no persisted saves (Phase 9), no external service configuration, no OS registrations, no secrets and no installed artifacts carrying these values. Build outputs (`bin/`, `obj/`, `.godot/`) regenerate. None found — verified by the absence of any game caller of snapshot capture/restore and by the Phase 6 save boundary.

## Common Pitfalls

### Pitfall 1: Shared-file collisions between same-wave plans
**What goes wrong:** two plans both edit `FoundationSession.cs`, the codec, `RunProjections.cs` or `FoundationProtocol.cs`. **Avoid:** seams first (S-1, S-2), then section files only; one Godot plan per wave touching `EngineAccessPolicy.cs`/test csproj; one catalog writer. **Warning sign:** a plan's `files_modified` lists a hub file outside the seam plans.

### Pitfall 2: Phase 6 regressions broken by the camp window
**What goes wrong:** UA-2/UA-3 make E at the main building open the camp window and replace **Close inventory** with **Close camp** on the Stash tab, but Phase 6 drivers navigate `InventoryWorkspace/InventoryPanels/CloseInventory` and open the stash with E (`tests/scenarios/phase06-solo.cjs:165,197`, `phase06-lan.cjs:198`, `phase06-headless.cjs:493`, `phase06-drivers.test.cjs`). These rows are `phaseEnd: true` and always selected. **Avoid:** the camp window plan updates the headless driver and its driver tests; the scenarios plan updates the rendered drivers; record each as a changed regression.

### Pitfall 3: World-bounds widening breaks pinned cases
`gameplay-checks.rendered.world`, `FoundationMovementTests`, `Phase06SnapshotTests`, `FoundationLanProtocolTests` and `FoundationNativeRegression` pin ±59 000; the camera clamp hides anything beyond ±60 u. Change them in the bounds task, not later.

### Pitfall 4: Long steps hide transitions
`fixture-step` accepts up to 180 000 ms; one `Step` integrates movement once, so NPCs would walk through nightfall or into danger without re-deciding. Drivers should step ≤ 1 s around observed transitions, and the tick must split time-based accruals at phase boundaries.

### Pitfall 5: Duplicate irreversible effects
Retries charging twice, a second recruit, dawn replay after restore, completion cue replay. Camp receipts and processed event IDs live in the same candidate as the effect; one-shot audio keys on committed event IDs.

### Pitfall 6: Stash privacy in the Food sales tab
Stash stock and money belong in the private `camp` scope for reachable viewers only.

### Pitfall 7: Snapshot validators reject NPC state
`ValidSurvivor` requires `SprintFence.generation ≥ 1` and `MovementPose` in `walk`/`faster`/`idle`; NPCs must not sprint with generation 0 or carry work poses there.

### Pitfall 8: Survivor ID ordering beyond 99
`survivor-{ordinal:D2}` yields `survivor-100`, which sorts ordinally before `survivor-11`. Ties use ordinal ID order (AC-45), which stays deterministic but is not numeric; state it in tests and the roster sort.

### Pitfall 9: Wildlife leaking into survivor systems
If wildlife became population rows it would be a successor, an NPC inventory target and a recruitment count. Keep it a separate collection (F-5).

### Pitfall 10: Binding chain and phase-end cost
Any game C# change requires `current-replay.cjs --write` (writes `docs/code/engine-generated-spans.json`), which selects the `verification.rules`/`engine`/`register` groups (dry run: +3 rows; Phase 6 paid 4 153 s for `verification.rules`). Content/text edits select 23 asset rows (dry run) and Phase 6 saw nine known failing rows reselected after pack-index/delivery rebinding. Budget the phase end accordingly and avoid content edits.

### Pitfall 11: Copy source
Production copy is hard-coded English today; 07-UI-SPEC says copy goes through TXT-01, whose catalog has none of the Phase 7 strings (`"Buy recruit"` 0 occurrences in `content/text/en.json`). Resolve before UI plans (Open Question 2).

## Code Examples

### Commit seam a camp action must reuse (verbatim)

```csharp
// Source: src/godot-game/core/FoundationSession.cs:995-1014
private bool PublishInventory(RunPublication current, RunInventory candidate, RunPopulation population,
        out RunItemTransfer.Change? change, RunDeathAndLoot.DropSite? drop = null)
{
    change = null;
    if (!_active || !ReferenceEquals(objA: current, objB: _publication)
            || ReferenceEquals(objA: candidate, objB: current.Inventory)
            || !ValidInventory(current: current, candidate: candidate, population: population))
    {
        return false;
    }

    RunInventory updated = RunQuickReferences.Invalidate(inventory: candidate, definitions: current.Definitions);
    if (!TryPublish(participants: current.Snapshot.Participants, population: population, inventory: updated,
            world: drop?.World, loot: drop?.Loot))
    {
        return false;
    }

    change = new RunItemTransfer.Change(before: current.Inventory, after: updated);
    return true;
}
```

### The step overwrite that forbids publishing inside the tick (verbatim)

```csharp
// Source: src/godot-game/core/FoundationSession.cs:266-278
RunPublication current = _publication;
long elapsed = checked(current.ElapsedMilliseconds + elapsedMilliseconds);
RunProjectiles.Frame flight = RunProjectiles.Advance(current: current, now: elapsed,
        advance: (frame, from, to) => AdvancePopulation(current: current, frame: frame,
                previous: from, elapsed: to),
        control: survivor => MovementControl(current: current, survivor: survivor));
// ... participants ...
_publication = FinishStep(current: current, snapshot: snapshot, flight: flight, elapsed: elapsed);
```

### Idempotent receipt pattern to copy for camp commands (verbatim)

```csharp
// Source: src/godot-game/core/FoundationSession.cs:601-608
if (_foodRequests.TryGetValue(key: lease.BindingId,
        value: out (long generation, long sequence, RunFood.Status status) previous)
        && previous.generation == lease.Generation && sequence <= previous.sequence)
{
    bool replayed = sequence == previous.sequence;
    return new RunFood.Result(status: replayed ? previous.status : RunFood.Status.StaleRequest,
            survivor: survivor, replayed: replayed);
}
```

## State of the Art (old research vs delivered tree)

| Old claim (2026-11-18) | Delivered fact | Impact |
|------------------------|----------------|--------|
| Movement-only `FoundationSession` (189 lines) | 1 061 lines; `RunPublication` single writer | Extend it; do not "avoid substituting" it (B-01) |
| Unnamed "delivered root/codec" | `RunPublication`, `RunSnapshotDocument`, `RunSnapshotCodec` v1 strict | S-1 |
| 32 768-byte frame is the payload risk | Multipart world (2 048 parts, 262 144 rows) and view parts; the binding constraint is the exact-shape allowlist | S-2 |
| Reuse Phase 6 reachability and threats | Local access only; threats are DEBUG fixtures | F-3, F-4 |
| Per-phase runner and per-edge cases | Shared runner; edges are Tier-1 methods | Validation Architecture |
| Host plus three rendered guests | Host plus one guest (D-49) | Validation Architecture |
| `src/core/`, `tests/phase1/`, `tools/phase7/` | `src/godot-game/core/`, `tests/verification/`, no phase tool folder | All plans |

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | Keep snapshot `Version = 1` and add a required `Camp` member | S-1.5 | Low; alternative bump needs a Phase 6 test edit |
| A2 | Separate `FoundationCampProtocol` table file reduces collisions | S-2.4 | Low; otherwise serialize feature plans on `FoundationProtocol.cs` |
| A3 | Draw 8 px/u map art at scale 2 within 16 px/u gameplay; `rendered.world` re-targets the portal blocker | F-1 | Medium; misaligned art or a failing Phase 2 regression |
| A4 | Wildlife meat minted at admission into a new non-accessible location | F-5 | Medium; alternative mints at death |
| A5 | D-14 needs no quote revision token (terms equality + stock check) | F-7 | Low |
| A6 | NPC "returned to main building" = within the 4 u main-building range | Pattern 1 | Medium; no authored fireside area exists |
| A7 | Camp fixture modes count for Phase 7 rule acceptance (Phase 6 precedent) | F-4 | Medium; needs plan wording, not creator approval, per C-05 |
| A8 | Survivor display label "Survivor {ordinal}" | F-9 | Needs creator confirmation (Open Question 1) |

## Open Questions

1. **Survivor display names (needs creator).** What we know: production survivors have only IDs; 07-UI-SPEC shows names, ellipsis and ` · {n}` suffixes. Unclear: whether a name pool is wanted (content change + bindings) or an ID-derived label. Recommendation: `Survivor {ordinal}` from the stable ID, no content change.
2. **Copy through TXT-01 now or Phase 9 (needs creator).** What we know: 07-UI-SPEC (approved) says all strings go through TXT-01; Phase 6 production hard-codes English; the catalog lacks the Phase 7 strings; adding them triggers `text-data.cjs --author` and the asset binding chain (23+ asset rows reselected). Recommendation: one engine-free copy class with the exact UI-SPEC strings now, catalog integration with Phase 9 language UX (AC-46 keeps full language UX in Phase 9).
3. **Where the six `UIH.UI-FORMS-CONTROLS.*` rows run.** Phase 6 ran its handoff rows in the inspection hub (`phase06-inspection.cjs`, `/root/Inspection`); 07-UI-SPEC asks to observe them "on the production camp surfaces" and A-05 asks for "the current camp forms and controls". Recommendation: a production-rendered driver on the camp window and site panel, with the 04-SCENARIOS stimuli mapped per row; record the deviation from the hub procedure.
4. **E priority between a site and a Phase 6 nearby target (corpse/pile/NPC).** UA-3 fixes main building over sites only. Recommendation: main building > site in reach > Phase 6 nearby selector; confirm in plan review.
5. **`phaseEnd: true` on Phase 7 rows.** Every such row runs in every later phase end (Phase 6 set it on 34 rows). Recommendation: set it on the headless rows and a small rendered core, not on every row.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| Node.js | Runner, drivers, binding tools | ✓ | v24.22.1 | — |
| .NET SDK | Strict build, Tier 1 | ✓ (`/c/Program Files/dotnet/dotnet`; pinned SDK via setup) | not probed (no build per instruction) | Run setup isolation first |
| Pinned Godot 4.7.2 .NET | Tier 2/3 runs | Shared root (not probed) | — | Setup/bootstrap |
| GitHub CLI | Draft PR, hosted checks | ✓ (`/c/Program Files/GitHub CLI/gh`) | — | — |
| Worktree `.local/` | Isolated builds | ✗ (absent in this worktree) | — | `node src/godot-game/tools/workspace-paths.cjs --print-env …` creates it |
| Free space | Heavy steps | Checkout drive 122.9 GiB ✓; profile drive 13.1 GiB (just above the 10 GiB minimum) | — | Clean before the phase end |

**Missing dependencies with no fallback:** none. **With fallback:** `.local/` isolation must be created before the first build.

## Validation Architecture

`workflow.nyquist_validation` is `true` in `.planning/config.json` [VERIFIED]. This section is the source of 07-VALIDATION.md.

### Test Framework

| Property | Value |
|----------|-------|
| Framework | xUnit v3 + Shouldly in `src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj`; Node scenario drivers on the Phase 5 shared runner |
| Config file | `src/godot-game/tools/game-tests/catalog.json` (+ `catalog.cjs` merge rules) |
| Strict build | `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` |
| Quick run (per task) | `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07<Feature>Tests` (after the strict build) |
| Tier 1 (all pure) | `node src/godot-game/tools/game-tests/check.cjs --tier 1` |
| Per plan (touched Tier 2) | `node src/godot-game/tools/game-tests/check.cjs --group <group>` or `--case <id>[,<id>]` |
| Edge census | `node src/godot-game/tools/game-tests/edge-check.cjs 7` |
| PR checks | `node src/godot-game/tools/game-tests/check.cjs --pr` (hosted: `Basic game checks` on `windows-2025` and `ubuntu-24.04`) |
| Phase end | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 7 --review .local/temp/phase07-review.json` |
| Repair | `node src/godot-game/tools/game-tests/check.cjs --failed .local/runs/game-tests/<invocation>/summary.json --review .local/temp/phase07-review.json` plus `--case` for newly affected rows |
| Driver/catalog self-tests | `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs src/godot-game/tools/game-tests/catalog.test.cjs` |

Flags that exist: `--list|--pr|--full|--phase-end|--case|--group|--tier|--failed` with `--review`, `--base`, `--phase` [VERIFIED: tools/game-tests/check.cjs:13-15]. `--headless`, `--rendered`, `--required` and `--selection` do not exist. `--review FILE` requires a clean tree and `revision` equal to the tested `HEAD` (A-07), so the review JSON lives in ignored `.local/temp/`.

### Edge tests

- One Tier-1 method per edge, named to match `'^Phase' + phase + '_(E[0-9]{3,})_[A-Za-z0-9_]+$'` in a class with `[Trait("Tier", "1")]` [VERIFIED: tools/game-tests/edge-check.cjs:34, :56]. `07-SPEC.md ## Edge Coverage` has 168 rows, all `resolved` (E001–E168), so the census passes only when all 168 exist; run it at integration and phase end, not per plan.
- No edge has a catalog row, case ID, command or evidence file (local-testing.md:52; D-41).

### Phase Requirements → Test Map (edge ownership by recommended plan)

| Spec R | IDs | Edges | Tier-1 owner (recommended plan) | Tier-2/3 witness |
|--------|-----|-------|---------------------------------|------------------|
| R01 time/dawn | (delivery) | E001–E004, E165, E166 | Clock plan | phase07.headless clock/dawn row |
| R02 borders | WORLD-05 | E005–E011 | World plan | headless territory row |
| R03 payments | ECON-01 | E012–E018 | Economy plan | headless + solo purchase rows |
| R04 sales | ECON-02 | E019–E025 | Economy plan | solo sale row; LAN race row |
| R05 gathering | ECON-03 | E026–E032 | Resources plan | headless gathering row |
| R06 hunting | ECON-04 | E033–E039 | Hunting/hauling plan | headless hunting row |
| R07 wildlife | ECON-05 | E040–E046 | Resources plan | headless dawn wildlife row |
| R08 recruits | NPC-01 | E047–E053 | Economy plan | solo recruit row |
| R09 limits | NPC-02 | E054–E060 | Economy plan | headless limits row |
| R10 roles/guards | NPC-03 | E061–E067 | NPC roles plan | solo People row |
| R11 equipment | NPC-04 | E068–E074 | NPC roles plan | headless equipment row |
| R12 food/ammo | NPC-05 | E075–E081 | NPC roles plan | headless reserves row |
| R13 civilian safety | NPC-06 | E082–E088 | NPC movement/safety plan | headless danger/night row |
| R14 workers | NPC-07 | E089–E095 | Structures plan | headless work row |
| R15 hauling | NPC-08 | E096–E102 | Hunting/hauling plan | headless hauling row |
| R16 clearing | BUILD-01 | E103–E109 | Structures plan | headless clearing/portal-state row |
| R17 tiers | BUILD-02 | E110–E116 | Structures plan | solo Main building row |
| R18 orders/frames | BUILD-03 | E117–E123 | Structures plan | headless frame row |
| R19 upgrades | BUILD-04 | E124–E127 | Upgrade/repair/rebuild plan | headless upgrade row |
| R20 repair | BUILD-05 | E128–E131, E167 | Upgrade/repair/rebuild plan | solo site repair row |
| R21 rebuild | BUILD-06 | E132–E138 | Upgrade/repair/rebuild plan | headless rebuild row |
| R22 towers | BUILD-07 | E139–E145 | Structural guards plan | headless tower row |
| R23 main attachments | BUILD-08 | E146–E152 | Structural guards plan | headless main tier-3 row |
| R24 interfaces | (delivery) | E153–E156, E168 | Camp window plan (engine-free model) | rendered solo/LAN UI rows, six UIH rows |
| R25 authority/snapshot/config/proof | (delivery) | E157–E164 | Coherence hardening plan | headless four-peer convergence row |

E164 (concurrency) is a Tier-1 test in the hardening plan; its multi-peer form may also appear as a headless four-peer row and a two-player rendered row (A-02, A-08).

### Sampling Rate

- **Per task:** strict build + that task's focused Tier-1 class (or `--tier 1`).
- **Per plan:** only the Tier-2 groups the plan touched (for example `phase06.headless` when it changes delivered Phase 6 behavior such as the protocol, bounds or E routing; `phase07.headless` once those rows exist) plus `node --test` for any driver/catalog change. No rendered runs, no whole-selection rerun, no rule-suite groups.
- **Integration (end of implementation):** `--tier 1` and `edge-check.cjs 7`.
- **Phase gate:** whole-phase review clean, then one `--phase-end --phase 7` run; repairs via `--failed`; a clean initial run is final.

### Scenario groups (recommended)

| Run group | Tier | Roles | Content |
|-----------|------|-------|---------|
| `phase07.headless` | 2 | solo (fixture or normal start) | Clock/dawn, territory, economy, NPC jobs, structures, guards — headless production authority with DEBUG camp fixtures |
| `phase07.headless.lan` | 2 | host + three guests (headless, four peers) | AC-07/AC-47 races and convergence, E164 |
| `phase07.solo` | 3 | solo, 1280×720 | Camp window tabs, People, Food sales, site panel, world cues, HUD clock, damage/night over panels |
| `phase07.lan` | 3 | host + one guest (D-49) | Guest purchase/sale, host/guest convergence, spectator denial |
| `phase07.lan.four-player` | 3, planned owner 11 | host + three guests | `<id>.four-player` variants, no Phase 7 credit |
| `phase07.forms` (or `phase07.inspection`) | 3 | solo | The six `asset-pipeline.UIH.UI-FORMS-CONTROLS.*` rows (see Open Question 3) |

Each row: `owner: 7`, requirements, `sourceIds` (A-IDs), importance with consequence rationale, tags, tier, run group and order, setup, production actions, expected results, reset, roles, evidence, `freshProcessReason` when needed, `procedure` = `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md`, `driver` = `src/godot-game/tests/scenarios/phase07-<group>.cjs` (one per run group, `budgetMs(ids)` when it times itself, ≤ 60 min). A new required Critical row must join the fixed smoke set (`'gameplay-checks.rendered.tracer'`, `'lan-checks.rendered.walkers'`, `catalog.cjs:54-57`) within its 2-minute budget or carry `smoke: true`; otherwise use High.

### Impact entries

Add `impact.phase07` covering the Phase 7 paths and `07-SCENARIOS.md`, and tag rows `phase07`. Existing `impact.phase06` already covers `src/godot-game/core/`, `game/foundation/`, `game/content/config/` and `tests/scenarios/` [VERIFIED: catalog.json]. A file in a new folder such as `src/godot-game/game/camp/` throws `SELECTION_UNKNOWN_IMPACT` [VERIFIED: dry `select()` this session].

### Phase 4 handoff rows (owner 7)

| Declared asset ID | Exact shared catalog ID | Original native group/order | Current status |
|-------------------|-------------------------|-----------------------------|----------------|
| `UIH.UI-FORMS-CONTROLS.empty` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.empty` | G1-hub / 1061 | planned, owner 7 |
| `UIH.UI-FORMS-CONTROLS.loading` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.loading` | G1-hub / 1062 | planned, owner 7 |
| `UIH.UI-FORMS-CONTROLS.error` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.error` | G1-hub / 1063 | planned, owner 7 |
| `UIH.UI-FORMS-CONTROLS.partial` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.partial` | G1-hub / 1064 | planned, owner 7 |
| `UIH.UI-FORMS-CONTROLS.overflow` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.overflow` | G1-hub / 1065 | planned, owner 7 |
| `UIH.UI-FORMS-CONTROLS.long-text` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.long-text` | G1-hub / 1066 | planned, owner 7 |

[VERIFIED: tools/asset-pipeline/handoff.json key "7"; tools/asset-pipeline/required-cases.json; catalog loadCatalog()] Activation needs `assetRows` in `catalog.cjs:251-278` generalized from `const phase06 = originalOwner === 6;` to an owner→group/driver map, with `catalog.test.cjs` assertions; activate only once the forms exist.

### Release-acceptance rows (D-20)

`A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25, A-29` are `planned`, owner 7, group `release.acceptance` [VERIFIED: loadCatalog()]. They stay planned, appear as Phase 7-owned pending procedures in the omissions, and receive no Phase 7 credit; Phase 10 carries them.

### Known pre-existing failures to pre-declare

If the binding chain touches packaged content, Phase 6 observed these required owner-4 rows failing on the relocated tree: `asset-pipeline.runner.prelaunch-source` (expected-blocked, D-46) and `asset-pipeline.audio.feasibility`, `media.conversion`, `media.scale`, `bodies.b-wide`, `bodies.complete-fit`, `buildings.defense-state`, `export.profile`, `export.layout` [CITED: 06-RENDERED-EVIDENCE.md:407-420]. The phase-end `fails_when` names them as the only tolerated failures and fails on any other failed or blocked row.

### Baseline selection scale

A dry `select({mode:'phase-end', value:7})` evaluated this session with typical Phase 7 changes selected 84 rows (38 phase baseline, 44 affected, 2 Critical smoke), 87 with `docs/code/engine-generated-spans.json` (adds `verification.rules`, `engine`, `register`), and 89 with text/pack changes (23 asset rows). Phase 6 Run 3 took 16 988 s for 164 checks [CITED: 06-RENDERED-EVIDENCE.md:819-822]. Plan the Phase 7 phase end on that scale plus the new Phase 7 rows.

### Wave 0 Gaps

- [ ] Planning baseline: record `check.cjs --pr` on the starting revision (not run in this research, per instruction).
- [ ] `.local/` isolation in the worktree before the first build.
- [ ] `tests/verification/Phase07*Tests.cs` classes are created by the plans that implement each behavior (no separate Wave 0 scaffold needed).
- [ ] `07-SCENARIOS.md`, `phase07-*.cjs` drivers, `phase07-drivers.test.cjs`, catalog rows and `impact.phase07` come from the scenarios plan.

## Security Domain

`security_enforcement: true`, ASVS level 1 [VERIFIED: .planning/config.json]. No authentication, sessions or cryptography are added; the LAN admission model is Phase 3's.

### Applicable ASVS Categories

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no | Existing LAN admission (Phase 3) unchanged |
| V3 Session Management | no | Existing binding/lease generations |
| V4 Access Control | yes | Living lease check in `DispatchRunAction`; range checks (main 4 u, sites 3 u); spectators get `AccessLost`; private `camp` scope only for reachable viewers |
| V5 Input Validation | yes | Strict JSON (`_strict`, `Disallow`), exact-shape protocol allowlists, integer/finite/overflow checks before mutation (AC-45) |
| V6 Cryptography | no | — |
| V11 Business Logic | yes | Receipts against replay/duplicate charge, atomic candidate commit, no-charge rejection, one order per site |
| V8 Data Protection | yes | No stash or private item data in public world bytes (P02) |

### Known Threat Patterns

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Replayed/duplicated purchase envelopes | Tampering | Per-binding camp receipt journal; guest sequence fence in `ReceiveRunAction` |
| Forged guest sale with altered quantity/price | Tampering | Host evaluates submitted terms against current state; reject unchanged |
| Remote stash inspection via camp scope | Information disclosure | Scope answered only in reach; projection tests on encoded bytes |
| Oversized world publication stalls guests | Denial of service | Measured size test against `MaximumRows`/`MaximumParts`/32 768 B |
| Spectator or dead controller purchases | Elevation of privilege | Lease generation check returns `AccessLost` |

## Recommended Decomposition (suggestion for the planner)

**Headline:** 18 plans, seams first, then parallel feature waves that touch disjoint files; one catalog writer; review and phase end last.

| Wave | Plan | Scope | Owns (shared files) | Edges |
|------|------|-------|---------------------|-------|
| 1 | 07-01 Camp core seam | `RunCamp` + all section skeletons, `RunPublication` member, camp tick and NPC-intent hooks, camp receipts, snapshot `Camp`, `RunDefinitions` for DT-01 fields + DT-02/07/08/09/10/11, embedding | `FoundationSession.cs`, `RunSnapshotDocument.cs`, `RunSnapshotCodec.cs`, `RunDefinitions.cs`, Core csproj | — |
| 2 | 07-02 Camp wire seam | Public collections/header, private `camp` scope, camp action kinds, protocol v3, `FoundationCampProtocol`, inbox, readback, DEBUG kinds, pinned-version tests | `RunProjections.cs`, `FoundationProtocol.cs`, `FoundationPublicWorld.cs`, `FoundationViewInbox.cs`, `FoundationCoordinator.RunWire.cs`, `FoundationAutomation.cs` | — |
| 3 | 07-03 World extent and authored camp | Travel limit, DT-09 seeding, portal blockers as data, camera/ground, pinned tests, `rendered.world` | `RunWorld.cs`, `RunLocomotion.cs` (limit), codec `:173`, `FoundationSession.cs:522`, `FoundationSnapshot.cs`, `FoundationView/Spectator`, `FoundationNativeRegression.cs`, `gameplay-checks/rendered.cjs` | E005–E011 |
| 3 | 07-04 Clock, dawn events, HUD clock, audio cue player | Clock section, boundary splitting, processed IDs, HUD clock and hint move, AU-20 | `FoundationHud.Live.cs`, `EngineAccessPolicy.cs` | E001–E004, E165, E166 |
| 4 | 07-05 NPC movement, routes, safety and camp fixtures | Blocker collision, routes, NPC intent table, activity record, danger/night retreat, self-defense, camp fixture modes and structure-attack trigger | `RunLocomotion.cs` (blockers), `RunCombatFixture.cs`, `FoundationAutomation.cs` (modes) | E082–E088 |
| 4 | 07-06 Economy core | Payment, minting helpers, recruitment, caps/overflow, role-change transaction, food sale | `RunStash.cs`, `RunPopulation.cs` | E012–E025, E047–E060 |
| 5 | 07-07 Camp window, Stash/People/Food tabs | Workspace slot, E routing, helper extraction, Stash header changes, People and Food sales, Open inventory disable, Phase 6 headless driver update | `FoundationRoot.cs`, `FoundationWorldInput.cs`, `FoundationInventoryWorkspace*.cs`, `FoundationHud.Live.cs`, `EngineAccessPolicy.cs`, test csproj, `phase06-headless.cjs` | E153–E156, E168 |
| 5 | 07-08 NPC roles, equipment, food and ammunition | Duties, cargo-first, waiting for equipment, 20 s upgrades, reserves, refill/fallback, basic guards | section files; new op beside `RunCombat` | E061–E081 |
| 5 | 07-09 Plants, gathering and wildlife | Plant stock/refill, gatherer job, wildlife admission/flee/meat/carcass, wildlife arrow contacts | `RunProjectiles.cs` (wildlife), codec (`ValidImpact`, `LocationKind`), `RunInventory*.cs` | E026–E032, E040–E046 |
| 6 | 07-10 Structures, orders, clearing, construction, workers | Structure state, `Defense` extension, frames damageable, main health, one order slot, worker dispatch, clearing/site unlocks | `RunWorld.cs` (Defense), `RunProjectiles.cs` (filter), codec (Defense data) | E089–E095, E103–E123 |
| 6 | 07-11 Hunting and hauling | Hunter policy, real arrows, meat pickup, reservations, delivery, carrier death | section files only | E033–E039, E096–E102 |
| 7 | 07-12 Upgrades, repair, rebuild | Old tier functional, full-health completion, flat-fee full-health repair, last-tier rebuild | structure/order section files | E124–E138, E167 |
| 8 | 07-13 Structural guards | Arrow source discriminator, tower archers, main attachments, targeting ties | `RunProjectiles.cs`, `RunDamage.cs`, codec | E139–E152 |
| 8 | 07-14 Site panel, Main building tab, world cues, world presenters | Right-docked site panel, Main building tab, work bars/waiting/interruption cues, structure/plant/wildlife/portal presenters, AU-12/13/14 | `FoundationRoot.cs`, `FoundationWorldInput.cs`, `EngineAccessPolicy.cs`, test csproj | — |
| 9 | 07-15 Coherence hardening | Whole-camp snapshot round trips, config change (AC-44), Unicode/IDs, four-peer convergence, projection size | tests + section files | E157–E164 |
| 10 | 07-16 Scenarios, catalog, drivers and bindings | `07-SCENARIOS.md`, catalog rows + `impact.phase07`, drivers + driver tests, owner-7 handoff activation, Phase 6 rendered driver updates, binding chain | `catalog.json`, `catalog.cjs`, `catalog.test.cjs`, `tests/scenarios/*` | — |
| 11 | 07-17 Whole-phase review and fixes | Independent review (`07-REVIEW.md`), fixes, `--tier 1`, `edge-check.cjs 7`, touched Tier-2 groups | — | census |
| 12 | 07-18 Phase-end run, repairs, evidence, PR | `--phase-end --phase 7`, repair cycle, `07-RENDERED-EVIDENCE.md`, hosted checks, PR ready, cleanup | — | — |

Wave checks for collisions: 07-03 ∥ 07-04 share no file; 07-05 ∥ 07-06 share none; 07-07 is the only Godot plan in wave 5 and 07-08 ∥ 07-09 touch different Core files (07-09 alone edits `RunProjectiles.cs` and the codec in wave 5); 07-10 ∥ 07-11 (07-11 touches only section files); 07-13 (Core) ∥ 07-14 (Godot). Every rule-suite, binding and catalog cost lands in 07-16–07-18.

## Sources

### Primary (HIGH confidence, read this session)
- `src/godot-game/core/`: FoundationSession.cs, RunSnapshotDocument.cs, RunSnapshotCodec.cs, RunProjections.cs, RunDefinitions.cs, RunWorld.cs, RunLocomotion.cs, RunPopulation.cs, RunStash.cs, RunProjectiles.cs, RunCombat.cs, RunExternalAccess.cs, RunCombatFixture.cs, ReplayRandom.cs, KingdomZombies.Core.csproj
- `src/godot-game/game/foundation/`: FoundationProtocol.cs, FoundationPublicWorld.cs, FoundationViewInbox.cs, FoundationCoordinator.cs, FoundationCoordinator.RunWire.cs, FoundationAutomation.cs, FoundationRoot.cs, FoundationInput.cs, FoundationWorldInput.cs, FoundationInventoryWorkspace.Layout.cs, FoundationView.cs, FoundationSpectator.cs, FoundationCopy.cs, FoundationWorld.tscn
- `src/godot-game/game/content/config/`: time.json, run.json, map-sites.json, structures.json, towers.json, jobs.json, food-wildlife.json; `content/text/en.json`
- `src/godot-game/tests/verification/`: Phase06SnapshotTests.cs, Phase06PublicationTests.cs, FoundationLanProtocolTests.cs, ArchitectureRuleTests.cs, EngineAccessPolicy.cs, KingdomZombies.Phase1.Tests.csproj; `tests/scenarios/phase06-*.cjs`
- `src/godot-game/tools/game-tests/`: check.cjs, catalog.cjs (`loadCatalog`/`select` evaluated), catalog.json, edge-check.cjs; `tools/asset-pipeline/handoff.json`, `required-cases.json`, `evidence.cjs`; `tools/gameplay-checks/rendered.cjs`; `tools/README.md`
- `docs/workflow/`: local-testing.md, shared-game-tests.md, cleanup.md, ai-collaboration.md, code-review.md, engine-defects.md; `docs/code/README.md`, `visibility-exemptions.json`
- `.planning/`: 07-CONTEXT.md, 07-SPEC.md, 07-REVIEWS.md, 07-UI-SPEC.md, REQUIREMENTS.md, ROADMAP.md, STATE.md, config.json; 06-CONTEXT.md (D-49, D-50), 06-VALIDATION.md, 06-SCENARIOS.md

### Secondary (MEDIUM)
- 07-REVIEWS.md auditor line citations not re-opened individually (for example `06-RENDERED-EVIDENCE.md` timing figures, `05-CONTEXT.md` D-35–D-46 line numbers)

### Tertiary (LOW)
- None; no web sources were needed (no external package or API in scope)

## Metadata

**Confidence breakdown:**
- Delivered seams and testing model: HIGH — every cited value was read this session; selection behavior evaluated with the catalog's own pure functions.
- Extension design and decomposition: MEDIUM — derived from the delivered code; not compiled (no build per instruction).
- Pitfalls: HIGH for code-pinned items (bounds, drivers, versions); MEDIUM for timing/cost estimates.

**Research date:** 2026-11-30
**Valid until:** until the next merge to `dev` that touches `core/`, `game/foundation/` or `tools/game-tests/` (re-verify line numbers then)
