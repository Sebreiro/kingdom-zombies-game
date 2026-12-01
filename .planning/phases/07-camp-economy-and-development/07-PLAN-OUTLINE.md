# Phase 7 plan outline — full replan (D-19)

**Inputs:** 07-CONTEXT (D-01–D-24), 07-SPEC (R01–R25, AC-01–AC-48, E001–E168, 0 prohibitions), 07-RESEARCH (refreshed 2026-11-30, recommended decomposition), 07-PATTERNS (refreshed), 07-REVIEWS (56 binding findings, REVIEWS sha d0eaf2d), 07-UI-SPEC (approved, UA-1 rejected, UA-2–UA-13 accepted), 07-VALIDATION (refreshed), Phase 6 plan shape.

**Shape:** 31 plans in 11 waves. It starts from the research's 18-plan decomposition, in the same order: seams, foundations, features, hardening, catalog and scenarios, review, phase end. These changes were needed:
- D-22, D-23 and D-24 add work. D-23 gets a dedicated copy-catalog plan (07-03). D-24 moves the six UIH rows to the inspection hub (07-04). D-22 is covered in 07-05 and 07-18.
- The research's economy, structures, camp-window, world and scenario plans are each split to stay within 2–4 tasks and ≤5 files per task.
- Clearing and worker dispatch are separated from structures, so that 07-17 owns 14 edges instead of 28.
- Bindings run once, late (07-30), so that no two same-wave plans write generated binding files.

**Path abbreviations** (all git-tracked or new under existing folders, so no `SELECTION_UNKNOWN_IMPACT`): `core/` = `src/godot-game/core/`, `gf/` = `src/godot-game/game/foundation/`, `tv/` = `src/godot-game/tests/verification/`, `ts/` = `src/godot-game/tests/scenarios/`, `gt/` = `src/godot-game/tools/game-tests/`, `content/` = `src/godot-game/game/content/`, `tools/` = `src/godot-game/tools/`, `P7/` = `.planning/phases/07-camp-economy-and-development/`. `(N)` = file first created by that plan.

**Column rules:**
- "Requirements" names the one owning plan for each ID (`Owns`). Contract-only plans list `Contributes` IDs so that their frontmatter `requirements` field is not empty. Credit stays with the owner (A-19; see note 7).
- "Owned findings" lists the plan-specific owners. Cross-cutting findings are listed once in note 5.
- "Shared files modified" lists every existing predecessor file plus every phase-shared new file. Plan-private new files (own `tv/Phase07*Tests.cs`) are omitted.

| Plan ID | Objective | Wave | Depends On | Requirements | Owned edges (E-ids) | Owned findings (review IDs) | Shared files modified |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 07-01 | **Camp root seam.** One immutable `RunCamp` aggregate on `FoundationSession.RunPublication`: all 4 construction sites, `TryPublish(camp:)`, a fixed-order camp tick in `FinishStep` with no publish inside `Step`, a `MovementControl` NPC-intent hook for unleased survivors only, and a camp receipt journal with capture and install. The snapshot gets a required `Camp` and `CampReceipts` (version stays 1, A1). Pre-declared section and action-stub files hold complete state schemas, section-local DTO/capture/restore/validate, typed public/private row records, eligibility stubs and the committed one-shot event journal. Records the baseline `check.cjs --pr` on the starting revision and opens the draft PR to `dev` (D-19). | 1 | — | Owns: —. Contributes: ECON-01, BUILD-03 (duplicate/commit-once receipts) | — | A-06, A-14 (draft PR), A-19, B-01, B-02, C-01 (root half), C-03 (tick hook), C-14 (one activity record, one structure record); planning-pass ledger: A-16, A-17, A-18, A-20, B-20, C-15 | core/FoundationSession.cs; core/RunSnapshotDocument.cs; core/RunSnapshotCodec.cs; (N) core/RunCamp.cs, core/RunCampClock.cs, core/RunCampTerritory.cs, core/RunCampSites.cs, core/RunCampPeople.cs, core/RunCampResources.cs, core/RunCampGuards.cs, core/RunCampActions.cs, core/RunCampActions.Economy.cs, core/RunCampActions.Build.cs, core/RunCampActions.Clear.cs |
| 07-02 | **Camp configuration seam.** Extends the delivered `RunDefinitions` (`DocumentPaths` plus Core csproj embedding) with the typed DT-01 Phase 7 fields and DT-02, DT-07, DT-08 (all), DT-09, DT-10 and DT-11 in `RunCampDefinitions`. Each duplicated value gets one authority or a startup equality check: caps, initial role, hauling thresholds against load thresholds. Validates ranges and relationships (AC-42). No content edits. | 1 | — | Owns: —. Contributes: NPC-02, ECON-05 (cap equality) | — | B-06, C-08, A-19 | core/RunDefinitions.cs; core/KingdomZombies.Core.csproj; (N) core/RunCampDefinitions.cs |
| 07-03 | **TXT-01 camp copy (D-23).** Every 07-UI-SPEC Copywriting Contract string, including `Survivor {ordinal}` (D-22) and plural/quantity forms, goes through the delivered chain: `text-data.cjs` COPY map → `--author` (en.json, expanded.json) → `--author-documentation` → `asset-bindings.cjs --write`. Adds an engine-free `FoundationCampCopy` lookup/format with a guarded packaged-text loader. Confirms the Phase 7 config fields are documented (AC-42 documentation half); this is the only Phase 7 content editor. | 1 | — | Owns: —. Contributes: ECON-02, NPC-03 (player-facing copy) | — | C-13, A-12 (content chain) | tools/asset-pipeline/cases/text-data.cjs; content/text/en.json; content/text/expanded.json; content/packs/text-data.json; docs/content/fields.md; content/pack-index.json; content/packs/delivery.json; content/packs/compatibility.json (asset-bindings outputs; fields-economy/world schemas only if a documentation gap is found); tv/EngineAccessPolicy.cs; tv/KingdomZombies.Phase1.Tests.csproj; (N) gf/FoundationCampCopy.cs |
| 07-04 | **Phase 4 handoff activation in the inspection hub (D-24).** Generalizes `assetRows` beyond `originalOwner === 6` into an owner → group/driver map. The six `asset-pipeline.UIH.UI-FORMS-CONTROLS.*` rows become required owner-7 rows in run group `phase07.inspection`. They are run in the kept hub by `phase07-inspection.cjs` with their original 04-SCENARIOS procedures and a measured `budgetMs`, with no renaming or duplication. | 1 | — | Owns: —. Contributes: ECON-02, NPC-03 (form/control states; note 7) | — | A-05, C-12 (handoff half) | gt/catalog.json; gt/catalog.cjs; gt/catalog.test.cjs; (N) ts/phase07-inspection.cjs, ts/phase07-drivers.test.cjs |
| 07-05 | **Camp wire contract, protocol v3.** The complete public camp header and collections: clock, sites, plants, wildlife, portals, people (with the D-22 ordinal derived from the stable ID) and committed one-shot events. A private, reach-gated `camp` scope: stash food stock and money, carried money, per-action eligibility and reason. All camp action kinds route `RunProjections.Dispatch` → the session camp command. Adds DEBUG automation kinds, a `fixture-structure-attack` route and stub, and the `FoundationCampProtocol` field tables, then bumps the pinned version tests. | 2 | 07-01, 07-02 | Owns: —. Contributes: ECON-01, ECON-02 (guest command path, private scope) | — | B-03, C-01 (wire half), C-02, A-19 | core/RunProjections.cs; core/RunCombatFixture.cs; gf/FoundationProtocol.cs; gf/FoundationPublicWorld.cs; gf/FoundationViewInbox.cs; gf/FoundationCoordinator.RunWire.cs; gf/FoundationAutomation.cs; gf/FoundationRunReadback.cs (if the camp scope joins the readback); tv/KingdomZombies.Phase1.Tests.csproj; tv/Phase06PublicationTests.cs; tv/FoundationLanProtocolTests.cs; (N) core/RunProjections.Camp.cs, gf/FoundationCampProtocol.cs |
| 07-06 | **Physical payments and stash food sales.**<br>• Carried IT-01 payment: stacks in stable-ID order, change stays in the original stacks; stash, NPC, corpse and other-player money is never used.<br>• Stash, carried and equipment minting helpers (stack-first, new pages).<br>• Food sale transaction with D-14 stale-quote rejection; terms are checked against current state, not the inventory fence.<br>• Sale eligibility. | 2 | 07-01, 07-02 | Owns: ECON-01, ECON-02 | E012–E025 | C-09, B-10 (`Hud.Money` single authority) | core/RunStash.cs; core/RunCampActions.Economy.cs; (N) core/RunCampPayment.cs |
| 07-07 | **Recruitment, population limits and role-change transaction.**<br>• Buy recruit: 12 money, basic outfit only, a recruit ordinal counter. The recruit is committed through publish so that `RunSuccession.Settle` serves queued Respawn requests.<br>• Ordinary-survivor filter: excludes Hostile, wildlife and guards.<br>• Fireside 8/12/16 by completed main tier; total cap 100; overflow preserved.<br>• Paid role change: requires local presence (A6), same role is free, voluntary unassignment is fireside-checked.<br>• Survivor IDs beyond 99 keep ordinal order (Pitfall 8). | 3 | 07-06 | Owns: NPC-01, NPC-02 | E047–E060 | B-17, B-15 (tier-dependent fireside cases are seeded and re-verified by 07-17) | core/RunPopulation.cs; core/RunCampPeople.cs; core/RunCampActions.Economy.cs |
| 07-08 | **World extent and authored camp.**<br>• One travel limit from the DT-09 edges (±320 u) across locomotion, snapshot validators, hostile placement and `FoundationSnapshot`.<br>• Camera clamp and ground extent; 8 px/u art at scale 2 within 16 px/u (A3).<br>• Seeds active portal blockers on both sides, unbuilt wall and tower sites, and clearings from DT-09.<br>• Borders reuse `RunWorld.Borders()`.<br>• Updates the pinned tests, re-targets `rendered.world` at the portal blocker, and updates the LAN evidence bound. | 3 | 07-01, 07-02 | Owns: WORLD-05 | E005–E011 | B-07, C-07 (bounds and scale), B-10 (borders reuse) | core/RunWorld.cs; core/RunLocomotion.cs; core/FoundationSnapshot.cs; core/RunSnapshotCodec.cs; core/FoundationSession.cs; core/RunCampTerritory.cs; core/RunCampSites.cs; gf/FoundationView.cs; gf/FoundationSpectator.cs; gf/FoundationWorld.tscn; gf/FoundationNativeRegression.cs; tools/gameplay-checks/rendered.cjs; tools/lan-checks/evidence.cjs; tv/FoundationMovementTests.cs; tv/Phase06SnapshotTests.cs; tv/FoundationLanProtocolTests.cs |
| 07-09 | **Day/night clock, dawn events, HUD clock and committed-event audio.**<br>• Core clock: DT-02 600/300 s from host elapsed time, split at boundaries. Dawn events run in DT-02 order and record processed event IDs; the plant and wildlife hooks are called. `update-stage`, `retreat-eligible-zombies` and `autosave` are recorded but not performed.<br>• HUD clock (UA-5), moved world hint, 30 s night warning, AU-20 once.<br>• `FoundationCampAudio` holds the complete AU cue map (12/13/14/16/17/20/25/26), keyed by committed event IDs. | 3 | 07-01, 07-02, 07-03, 07-05 | Owns: — (R01). Contributes: ECON-03, ECON-05 (dawn identities) | E001–E004, E165, E166 | A-15 (AU-20 once per event, no listening claim) | core/RunCampClock.cs; gf/FoundationHud.Live.cs; gf/FoundationHudState.cs; gf/Foundation.tscn; gf/FoundationRoot.cs; tv/EngineAccessPolicy.cs; tv/KingdomZombies.Phase1.Tests.csproj; (N) gf/FoundationCampAudio.cs |
| 07-10 | **NPC movement, routes, portal blocking, activity policy and civilian safety.**<br>• Blocker collision at all jump heights.<br>• Route reachability: no active portal crossed, no hostile within 12 u of the route or the work spot.<br>• NPC intent table and the single activity record.<br>• DT-07 override-priority dispatcher with one duty stub file per later owner; walk and deposit primitives.<br>• Flee with cargo, self-defense only while escape is blocked, nightfall retreat, committed interruption events (D-17).<br>• Leased survivors are skipped; their unused reservations are released. | 4 | 07-08, 07-09 | Owns: NPC-06 | E082–E088 | B-09, C-03 | core/RunLocomotion.cs; core/RunCampTerritory.cs; core/RunCampPeople.cs; (N) core/RunCampPolicy.cs, core/RunCampSafety.cs, core/RunCampDuty.Roles.cs, core/RunCampDuty.Upkeep.cs, core/RunCampDuty.Gather.cs, core/RunCampDuty.Hunt.cs, core/RunCampDuty.Haul.cs, core/RunCampDuty.Build.cs |
| 07-11 | **Camp DEBUG fixtures.** Modes `camp`, `camp-breach` and `camp-portal` place stationary bow and melee stand-in hostiles at authored positions. Adds the destroyed-portal variant and implements `fixture-structure-attack`. Nothing reaches ordinary startup. Evidence rule: fixture worlds run under production combat rules count for Phase 7 rule acceptance; zombie AI stays with Phase 8 (A7). | 4 | 07-05, 07-08 | Owns: —. Contributes: NPC-06, BUILD-03, BUILD-07 | — | B-08, C-05 | core/RunCombatFixture.cs |
| 07-12 | **Persistent daily wildlife.**<br>• A separate wildlife collection with its own persisted replay stream.<br>• DT-08 species speed, health and 8 u detection; flee behavior.<br>• Dawn batch per zone: 2 rabbits and 1 deer, living cap 24; skipped and partial batches stay processed.<br>• Meat is minted at admission into a new animal-owned location kind (A4) and moves to a carcass pile at death.<br>• Friendly-arrow wildlife contacts.<br>• Wildlife is excluded from control, succession, recruit counts, danger sources and tower targets. | 4 | 07-08, 07-09 | Owns: ECON-05 | E040–E046 | C-04 | core/RunCampResources.cs; core/RunInventory.cs; core/RunInventoryRules.cs; core/RunSnapshotDocument.cs; core/RunSnapshotCodec.cs; core/RunProjectiles.cs; core/RunCombat.cs (target predicate only if needed) |
| 07-13 | **Camp window frame, Stash tab and input routing** (D-01–D-05, D-21; UA-1 rejected, UA-2, UA-3).<br>• The camp window owns the `WorkspaceInput` slot and embeds the inventory workspace in the Phase 6 frame (24, 112, 1232, 528).<br>• Tab strip and **Close camp** in the Stash header row; E at the main building opens on Stash; I/Escape order.<br>• Leaving Stash closes and remembers bag windows.<br>• The HUD action row stays visible; **Open inventory** is disabled with its reason.<br>• Death or loss of access closes the window; spectators have no window.<br>• Extracted shared layout helper and the engine-free `FoundationCampInteraction`.<br>• Updates the Phase 6 headless driver. | 4 | 07-03, 07-05, 07-09 | Owns: — (R24). Contributes: ECON-02, NPC-01 | E156, E168 | B-12, B-13 | gf/FoundationRoot.cs; gf/FoundationWorldInput.cs; gf/FoundationInventoryWorkspace.cs; gf/FoundationInventoryWorkspace.Layout.cs; gf/FoundationInventoryWorkspace.External.cs; gf/FoundationInventoryWorkspace.Input.cs; gf/FoundationHud.Live.cs; gf/FoundationCoordinator.cs (main-building hint); gf/FoundationAutomation.cs (only if the headless stash path needs it); tv/EngineAccessPolicy.cs; tv/KingdomZombies.Phase1.Tests.csproj; ts/phase06-headless.cjs; ts/phase06-drivers.test.cjs; (N) gf/FoundationCampWindow.cs, gf/FoundationCampLayout.cs, gf/FoundationCampInteraction.cs |
| 07-14 | **Roles, cargo-first job change and basic guarding.** After a legal change, collected cargo and obsolete role gear reach the stash before new duties. Missing essentials give "Waiting for equipment" with no substitute created. Warriors guard the nearest completed living wall, or the refuge, engage local threats with real equipment, and follow destruction without teleporting. | 5 | 07-07, 07-10 | Owns: NPC-03 | E061–E067 | B-10 (`Survivor.Role` single authority) | core/RunCampDuty.Roles.cs |
| 07-15 | **NPC equipment upgrades, food and ammunition.**<br>• Equipment: safe stash visit, at most one decision per 20 s, DT-07 ranking, Phase 6 transfer rules preserving descendants.<br>• Food: 3 items kept; eat at ≤ 60% health or ≤ 30% stamina; 6 s NPC cooldown on the shared `FoodAvailableAt`.<br>• Arrows: 30/60 carried; NPC refill and fallback beside `RunCombat` (COMBAT-04 credit stays with Phase 8); stow or drop gear before freeing a hand; 5 s calm before restocking. | 5 | 07-07, 07-10 | Owns: NPC-04, NPC-05 | E068–E081 | B-19, B-10 (`FoodAvailableAt`), C-09 (NPC transfers in a validated candidate) | core/RunCampDuty.Upkeep.cs; core/RunFood.cs; (N) core/RunCombatRefill.cs |
| 07-16 | **Finite plants and gathering.** Seeds DT-09 plants (stock 8/6). Dawn refills to the limit through the 07-09 hook. Gatherers spend 3 s per item into real carried storage; stock is consumed only on a successful collection; food is delivered to the stash; an empty plant yields nothing. | 5 | 07-06, 07-09, 07-10 | Owns: ECON-03 | E026–E032 | — | core/RunCampResources.cs; core/RunCampDuty.Gather.cs |
| 07-17 | **Structures, tiers, frames and construction orders.**<br>• Extends `RunWorld.Defense` (kind, tier, maximum, frame) as the single health authority; the main building gets a structure row with health.<br>• Frames start at 25% and are damageable (arrow filter `Living`).<br>• One order-slot type with a kind discriminator and captured terms.<br>• Prerequisite: wall and tower tier ≤ completed main tier.<br>• Completed benefits are granted only at completion.<br>• Worker-second accrual counts working activity records. | 5 | 07-06, 07-08 | Owns: BUILD-02, BUILD-03 | E110–E123 | B-11, B-16 (order type), B-10 (`Defense`) | core/RunWorld.cs; core/RunProjectiles.cs; core/RunSnapshotDocument.cs; core/RunSnapshotCodec.cs; core/RunCampSites.cs; core/RunCampActions.Build.cs |
| 07-18 | **People and Food sales tabs** (D-06–D-14, D-22 display; UA-8–UA-12).<br>• People: fixed recruit header with counts and blocking reason; grouped roster; detail with job buttons, prices, requirements and live disabled reasons; `Survivor {ordinal}` names with a `· {n}` suffix.<br>• Food sales: typed, ± and Max quantity; live clamp to stock; Sell submits the visible quote; stale-sale copy.<br>• Pending, rejection and success feedback through TXT-01.<br>• The inspection sale sample is left unchanged. | 5 | 07-07, 07-13 | Owns: — (R24). Contributes: NPC-01, NPC-02, NPC-03, ECON-01, ECON-02 | E153, E154 | C-16, B-15 (sole D-09 header owner) | gf/FoundationCampWindow.cs; gf/FoundationCampInteraction.cs; tv/EngineAccessPolicy.cs; tv/KingdomZombies.Phase1.Tests.csproj; (N) gf/FoundationCampWindow.People.cs, gf/FoundationCampWindow.Food.cs, gf/FoundationCampQuote.cs |
| 07-19 | **Hunting and hauling.**<br>• Hunting: usable bow and real hand/reserve arrows, at or within 60 u beyond the live border, no portal crossing; meat is picked up from the carcass and delivered.<br>• Hauling: reservations by item ID, validated on restore; DT-07 priority order; returns at 80% of the soft load (16 kg); carriers keep their role and reserves.<br>• A carrier's death leaves its cargo on the corpse. | 6 | 07-10, 07-12, 07-15 | Owns: ECON-04, NPC-08 | E033–E039, E096–E102 | — | core/RunCampPeople.cs; core/RunCampDuty.Hunt.cs; core/RunCampDuty.Haul.cs |
| 07-20 | **Upgrades, flat-fee repair and rebuild.**<br>• Upgrade: the old tier works until completion; completion restores full destination health once, at the original price and work. Destruction forfeits the upgrade and keeps the last completed tier; no resurrection.<br>• Repair: fee max(1, ceil(0.5 × valuation)) charged once; the target is full health, covering damage during the order; 10 hp/s per worker; closes at full health.<br>• Rebuild: at the last completed tier, under the frame rules. | 6 | 07-17 | Owns: BUILD-04, BUILD-05, BUILD-06 | E124–E138, E167 | B-16 (order kinds) | core/RunCampSites.cs; core/RunCampActions.Build.cs; core/RunWorld.cs (only for a repair-health helper) |
| 07-21 | **Paid clearing and site unlocks.** Clearing costs 15/25/35 money and 30/45/60 worker-seconds per side through the shared order type. The matching site pair unlocks only when intervening portals are passable, proven with representative portal-state fixtures. No wood is produced and plants remain. | 6 | 07-10, 07-17 | Owns: BUILD-01 | E103–E109 | — | core/RunCampTerritory.cs; core/RunCampActions.Clear.cs |
| 07-22 | **Unassigned worker dispatch.** Only unassigned NPCs work. DT-07 priority (main repair > outer-wall repair > other repair > construction/upgrade > clearing > corpse hauling > idle), then nearest reachable, then stable ID; at most 3 contributors; override priorities apply; a replacement keeps the order and its progress. Tier-1 seeds repair and clearing orders directly (B-15); 07-27 headless rows re-verify the production priority. | 6 | 07-10, 07-17 | Owns: NPC-07 | E089–E095 | — | core/RunCampDuty.Build.cs |
| 07-23 | **Structural tower guards and main attachments.**<br>• Arrow/hit source discriminator (survivor or structure slot), validated by the codec.<br>• Towers field 1/2/3 archers (20/24/28 u, 14/20/26 damage, 1.4 s) from DT-11 sockets converted to world units.<br>• Targeting: nearest zombie, then an attacker of the defended structure, then stable ID; never wildlife or portals.<br>• No inventory, population, corpse or loot.<br>• The tier-3 main building has two tier-1 attachments sharing its health. | 6 | 07-17 | Owns: BUILD-07, BUILD-08 | E139–E152 | C-06, C-07 (socket and origin conversion) | core/RunProjectiles.cs; core/RunDamage.cs; core/RunSnapshotDocument.cs; core/RunSnapshotCodec.cs; core/RunCampGuards.cs |
| 07-24 | **Main building tab and site panel** (D-12; panel half of D-15, D-16, D-18; UA-4, UA-6).<br>• Status column with the paid-work block; Orders column with priced blocks and specific disabled reasons.<br>• Right-docked site panel with a site selector.<br>• E priority: main building > site > Phase 6 nearby targets. **Close site**, I and Escape close the panel; **Open inventory** shows its reason.<br>• Repair shows the fixed fee and the full-health goal; there are no top-up controls. | 6 | 07-17, 07-18 | Owns: — (R24). Contributes: BUILD-01–BUILD-06 | — | — | gf/FoundationCampWindow.cs; gf/FoundationCampInteraction.cs; gf/FoundationRoot.cs; gf/FoundationWorldInput.cs; gf/FoundationHud.Live.cs; gf/FoundationCoordinator.cs (site hint); tv/EngineAccessPolicy.cs; tv/KingdomZombies.Phase1.Tests.csproj; (N) gf/FoundationCampWindow.Main.cs, gf/FoundationSitePanel.cs |
| 07-25 | **World presenters, work cues and committed-event audio.**<br>• Produced art: main, wall and tower tiers, frames and ruins, plants, wildlife and carcasses, portals, work animations.<br>• Within 20 u (UA-7): work and paid-repair bars, waiting marker.<br>• 2 s Danger/Nightfall cue once per committed event; cue-box clamp.<br>• AU-12/13/14/16/17/25/26 from committed events; nothing replays on republish. | 7 | 07-19, 07-20, 07-21, 07-22, 07-23, 07-24 | Owns: — (R24). Contributes: NPC-06, NPC-07, BUILD-05 | E155 | A-15 (remaining cues) | gf/FoundationRoot.cs; gf/FoundationView.cs; gf/FoundationCampAudio.cs; tv/EngineAccessPolicy.cs; tv/KingdomZombies.Phase1.Tests.csproj; (N) gf/FoundationCampWorld.cs, gf/FoundationCampCues.cs, gf/FoundationCampCueState.cs |
| 07-26 | **Camp coherence hardening (R25).**<br>• Whole-camp snapshot round trips through the internal capture/restore, with no Phase 9 claim. Restoring never heals, refills, charges, rerolls or completes anything.<br>• Config changes keep accepted terms (AC-44).<br>• Exact-ID, Unicode, malformed and duplicate inputs reject; numeric validation.<br>• Four-participant concurrency (E164).<br>• Host snapshot and guest projection convergence are proven separately.<br>• Measured public-world size of a 100-survivor camp against `MaximumRows`, `MaximumParts` and 32 768 B. | 7 | 07-14, 07-15, 07-16, 07-19, 07-20, 07-21, 07-22, 07-23 | Owns: — (R25). Contributes: all 22 | E157–E164 | B-18, C-10, A-02 (E164 lives in an implementation plan) | Fix-only, if a coherence test exposes a defect: core/FoundationSession.cs; core/RunSnapshotDocument.cs; core/RunSnapshotCodec.cs; core/RunProjections.cs; core/RunProjections.Camp.cs; core/RunCamp.cs and the core/RunCamp*.cs section, duty and action files; core/RunCampDefinitions.cs. Never core/RunCombatFixture.cs, gf/, ts/ or gt/. |
| 07-27 | **Phase 7 scenarios, catalog and headless drivers.**<br>• `07-SCENARIOS.md` with every group's procedures, including rendered and hub.<br>• All `phase07.*` groups and runGroups, and `impact.phase07`.<br>• `phase07.headless` rows.<br>• `phase07.headless.lan` four-peer rows: AC-07/AC-47 races, the E164 multi-peer form, spectator denial.<br>• Drivers stepping ≤ 1 s around transitions (Pitfall 4).<br>• A-IDs appear only as `sourceIds` (D-20); `phaseEnd` is set deliberately (OQ5). | 7 | 07-04, 07-11, 07-13, 07-14, 07-15, 07-16, 07-19, 07-20, 07-21, 07-22, 07-23 | Owns: — (AC-47 rows). Contributes: all 22 | — | A-04, A-08 (headless four-peer), A-13 (`sourceIds` only), B-14 (headless races) | P7/07-SCENARIOS.md (N); gt/catalog.json; gt/catalog.test.cjs; ts/phase07-drivers.test.cjs; core/RunCombatFixture.cs; gf/FoundationAutomation.cs; (N) ts/phase07-headless.cjs, ts/phase07-headless-lan.cjs |
| 07-28 | **Rendered drivers.** `phase07.solo` (1280×720) and `phase07.lan` rows and drivers; rendered LAN is host plus one guest (D-49), and each driver times itself with `budgetMs`. The generated `<id>.four-player` variants stay planned with owner 11. The Phase 6 rendered drivers move to **Close camp** and the Stash tab, recorded as changed regressions (Pitfall 2). | 8 | 07-25, 07-27 | Owns: —. Contributes: all 22 | — | A-08 (rendered), B-14, C-11 | gt/catalog.json; gt/catalog.test.cjs; ts/phase07-drivers.test.cjs; ts/phase06-solo.cjs; ts/phase06-lan.cjs; ts/phase06-drivers.test.cjs; P7/07-SCENARIOS.md; (N) ts/phase07-solo.cjs, ts/phase07-lan.cjs |
| 07-29 | **Whole-phase code review and fixes.** An independent review against `docs/workflow/code-review.md` is recorded in `07-REVIEW.md` (P0–P3). Fixes and re-review happen before any game window. Then `--tier 1`, `edge-check.cjs 7` (168/168), the strict build and the touched Tier-2 groups. | 9 | 07-26, 07-28 | Owns: —. Contributes: all 22 | — (runs the full edge census; owns no edge) | A-07 (review, steps 1–2), A-02 (census) | Any file, fix-only (sole plan in its wave); (N) P7/07-REVIEW.md |
| 07-30 | **Binding rederivation.** Each step is its own commit after the code: `current-replay.cjs --write`, then `asset-bindings.cjs --write` (plus `text-data.cjs --author-documentation` if FoundationRoot or content pins changed), then `ac08-bindings.cjs --write` last. All three `--check` modes pass. | 10 | 07-29 | Owns: —. Contributes: all 22 | — | A-12 | docs/code/engine-generated-spans.json; content/pack-index.json; content/packs/delivery.json; content/packs/compatibility.json; content/packs/text-data.json; docs/content/fields.md; ac-08 binding outputs (sole plan in its wave) |
| 07-31 | **Phase-end run, repairs, evidence and PR readiness.**<br>• Declares the known pre-existing failures first.<br>• Writes the ignored `.local/temp/phase07-review.json` at HEAD and runs `--phase-end --phase 7`; records P1–P4 if the hub smoke is selected.<br>• Repair cycle: `--failed` plus a rebind; records `07-RENDERED-EVIDENCE.md`.<br>• Owner-7 reconciliation: the six UIH rows; the 12 A-rows go to Phase 10 (D-20).<br>• Local `--pr` plus hosted Basic game checks; the same PR is marked ready with a How to reproduce section.<br>• Task-end cleanup and worktree removal. | 11 | 07-30 | Owns: — (AC-48). Contributes: all 22 | — | A-07 (steps 3–7), A-09 (task end), A-11, A-12 (known failures), A-13, A-14 (ready, hosted checks), A-15 (no listening claim), C-12 | Any file, repair-only (sole plan in its wave); (N) P7/07-RENDERED-EVIDENCE.md |

## Notes

### 1. Wave rationale

- **W1.** Starts the two seams that have no predecessor: root (01) and config (02). Alongside them run two independent tracks that touch no seam file: TXT-01 copy (03, D-23) and the hub handoff activation (04, D-24). Under D-24, 04 needs no Phase 7 code.
- **W2.**
  - The wire contract (05) needs 01's section row records, action router and receipts, plus 02's typed config.
  - Payments and sales (06) need the receipts, the router and the prices. Its Tier-1 tests call the internal session camp command directly, so 06 does not wait for 05.
- **W3.**
  - Recruitment (07) needs 06's payment and minting helpers.
  - World (08) could start in W2 by its dependencies, but it shares `tv/FoundationLanProtocolTests.cs` with 05: 05 updates the version pin and 08 updates the `59001` bound.
  - The clock (09) needs the public header (05) and the copy reader (03).
- **W4.**
  - NPC movement (10), the camp fixtures (11) and wildlife (12) need 08's widened bounds and seeded portals; 10 and 12 also need 09's clock, phase and dawn hooks.
  - The camp window (13) is the next Godot plan after 09.
- **W5.**
  - Duty plans (14, 15, 16) fill the duty stubs that 10 created.
  - Structures (17) needs 08's seeding and 06's payment, but would collide with 12 on `RunProjectiles.cs` and the snapshot document/codec in W4.
  - People/Food (18) follows the camp window.
- **W6.** Everything that extends structures runs here: 20, 21, 22 and 23. So do hunting and hauling (19), which need wildlife (12) and NPC ammunition upkeep (15), and the site panel (24).
- **W7.**
  - Presenters (25) need every world fact: wildlife, plants, structures, orders, workers, guard shots and interruption events.
  - Hardening (26) and the headless scenarios (27) need every Core feature.
- **W8.** The rendered drivers (28) need 25's presenters and 27's groups and procedures.
- **W9–W11.** Review, then bindings, then the phase end (A-07, A-12). Bindings come after the review fixes, so the review JSON's HEAD is the final code.
- **Critical path.** The single-writer Godot chain on `tv/EngineAccessPolicy.cs` and the test csproj: 03 (W1) → 05 (W2, csproj only) → 09 → 13 → 18 → 24 → 25 → 28. Core feature waves finish by W6, inside that chain.

### 2. Same-wave disjointness check

Every wave below was compared plan by plan on the "Shared files modified" column. No file appears in two plans of the same wave.

| Wave | Plans | Overlaps checked and why there are none |
| --- | --- | --- |
| 1 | 01, 02, 03, 04 | 01 owns the three snapshot/session hubs and the `RunCamp*.cs` seam files named in its row, not `RunCampDefinitions.cs`. 02 owns `RunDefinitions.cs`, the Core csproj and `RunCampDefinitions.cs`. 03 owns content, `text-data.cjs`, EngineAccessPolicy and the test csproj. 04 owns gt/ and two new ts/ files. |
| 2 | 05, 06 | 05 owns `RunProjections*`, `RunCombatFixture.cs`, the gf/ wire files, the test csproj and two pinned tests. 06 owns `RunStash.cs`, `RunCampActions.Economy.cs` and `RunCampPayment.cs`. |
| 3 | 07, 08, 09 | 07 owns `RunPopulation.cs`, `RunCampPeople.cs` and `RunCampActions.Economy.cs`. 08 owns `RunWorld.cs`, `RunLocomotion.cs`, `FoundationSnapshot.cs`, the codec, `FoundationSession.cs`, `RunCampTerritory.cs`, `RunCampSites.cs`, the view/spectator/`FoundationWorld.tscn`/native-regression files, `rendered.cjs`, the LAN evidence and three pinned tests. 09 owns `RunCampClock.cs`, the HUD files, `Foundation.tscn`, `FoundationRoot.cs`, EngineAccessPolicy, the test csproj and `FoundationCampAudio.cs`. `Foundation.tscn` and `FoundationWorld.tscn` are different files. |
| 4 | 10, 11, 12, 13 | 10 owns `RunLocomotion.cs`, `RunCampTerritory.cs`, `RunCampPeople.cs` and its new policy and duty files. 11 owns `RunCombatFixture.cs`. 12 owns `RunCampResources.cs`, `RunInventory*.cs`, the snapshot document and codec, `RunProjectiles.cs` and `RunCombat.cs`. 13 owns only gf/, tv/ policy/csproj and the phase06-headless driver files. |
| 5 | 14, 15, 16, 17, 18 | Each duty plan owns a distinct duty file. 15 adds `RunFood.cs` and `RunCombatRefill.cs`; 16 adds `RunCampResources.cs`. 17 owns `RunWorld.cs`, `RunProjectiles.cs`, the snapshot document and codec, `RunCampSites.cs` and `RunCampActions.Build.cs`. 18 is the only Godot plan. |
| 6 | 19, 20, 21, 22, 23, 24 | 19 owns `RunCampPeople.cs` and the Hunt and Haul duties. 20 owns `RunCampSites.cs`, `RunCampActions.Build.cs` and `RunWorld.cs`. 21 owns `RunCampTerritory.cs` and `RunCampActions.Clear.cs`. 22 owns the Build duty. 23 owns `RunProjectiles.cs`, `RunDamage.cs`, the snapshot document and codec, and `RunCampGuards.cs`. 24 is the only Godot plan. Order accrual is 17/20 code; 22 edits only the dispatch file. |
| 7 | 25, 26, 27 | 25 touches only gf/ and tv/ policy/csproj. 26 touches only core/ (fix-only list, excluding `RunCombatFixture.cs`) and its own test class. 27 owns `07-SCENARIOS.md`, gt/, ts/phase07-*, `RunCombatFixture.cs` and `FoundationAutomation.cs`. |
| 8–11 | 28, 29, 30, 31 | One plan per wave. |

### 3. Shared-file sequencing (writer order across waves)

| File | Writers in wave order |
| --- | --- |
| core/FoundationSession.cs | 01 (W1) → 08 (W3, hostile-placement bound) → 26 (W7, fix-only) |
| core/RunSnapshotDocument.cs, core/RunSnapshotCodec.cs | 01 (W1) → 08 (W3, codec bound only) → 12 (W4, meat location kind, wildlife impact) → 17 (W5, `Defense` data) → 23 (W6, arrow/hit source) → 26 (W7, fix-only) |
| core/RunProjectiles.cs | 12 (W4) → 17 (W5) → 23 (W6) |
| core/RunWorld.cs | 08 (W3) → 17 (W5) → 20 (W6, only if needed) |
| core/RunLocomotion.cs | 08 (W3, limit) → 10 (W4, blocker collision) |
| core/RunProjections.cs, core/RunProjections.Camp.cs | 05 (W2) → 26 (W7, fix-only) |
| core/RunCombatFixture.cs | 05 (W2, trigger stub) → 11 (W4) → 27 (W7, extra modes) |
| gf/FoundationAutomation.cs | 05 (W2) → 13 (W4, if needed) → 27 (W7) |
| core/RunCampClock.cs | 01 → 09 |
| core/RunCampTerritory.cs | 01 → 08 → 10 → 21 |
| core/RunCampSites.cs (structure records and the one order-slot type) | 01 → 08 → 17 → 20 |
| core/RunCampPeople.cs (recruit counter, activity records, intents, reservations) | 01 → 07 → 10 → 19 |
| core/RunCampResources.cs (wildlife and its stream, plants) | 01 → 12 → 16 |
| core/RunCampGuards.cs | 01 → 23 |
| core/RunCampActions.Economy.cs | 01 → 06 → 07 |
| core/RunCampActions.Build.cs | 01 → 17 → 20 |
| core/RunCampActions.Clear.cs | 01 → 21 |
| core/RunCampDuty.{Roles, Upkeep, Gather, Hunt+Haul, Build}.cs | 10 (stubs) → 14 / 15 / 16 / 19 / 22 respectively |
| tv/EngineAccessPolicy.cs | 03 → 09 → 13 → 18 → 24 → 25 |
| tv/KingdomZombies.Phase1.Tests.csproj | 03 → 05 → 09 → 13 → 18 → 24 → 25 |
| gf/FoundationRoot.cs (hashed by pack-index; rebound in 30) | 09 → 13 → 24 → 25 |
| gf/FoundationHud.Live.cs | 09 → 13 → 24 |
| gf/FoundationCoordinator.cs | 13 → 24 |
| gf/FoundationWorldInput.cs | 13 → 24 |
| gf/FoundationCampWindow.cs, gf/FoundationCampInteraction.cs | 13 → 18 → 24 |
| gf/FoundationCampAudio.cs | 09 → 25 |
| gf/FoundationView.cs | 08 → 25 |
| tv/FoundationLanProtocolTests.cs | 05 (version pin) → 08 (`59001` bound) |
| gt/catalog.json, gt/catalog.test.cjs, ts/phase07-drivers.test.cjs | 04 → 27 → 28 |
| ts/phase06-drivers.test.cjs | 13 → 28 |
| P7/07-SCENARIOS.md | 27 → 28 |
| content text/packs/pack-index, docs/content/fields.md | 03 → 30 |

**Seam contract that keeps feature plans out of the hubs:**
- 01 creates each section file complete: state record, `Initial(definitions)`, its `Advance` slot in the fixed tick order, the section-local snapshot DTO with capture/restore/validate (called once from the codec), typed public/private row records with `Rows` and eligibility stubs, and the dawn hooks (`RefillPlants`, `IntroduceWildlife`).
- 01 also creates the action router with stub handlers that return `Unavailable`, and a committed one-shot event journal on `RunCamp`.
- 05 serializes those records once. After that, only the writers listed above edit `RunProjections*`, `FoundationProtocol.cs`, `FoundationCampProtocol.cs`, `FoundationPublicWorld.cs`, `FoundationViewInbox.cs`, `RunCamp.cs` or the codec.
- 10 creates the policy dispatcher and one duty stub file per later owner.
- The proposed file names above are the binding allocation for this outline. A per-plan planner that renames a file must keep the same single-writer-per-wave property.

### 4. Ownership maps

**Requirements: exactly one owner each (22/22).**

| Owner | IDs |
| --- | --- |
| 06 | ECON-01, ECON-02 |
| 07 | NPC-01, NPC-02 |
| 08 | WORLD-05 |
| 10 | NPC-06 |
| 12 | ECON-05 |
| 14 | NPC-03 |
| 15 | NPC-04, NPC-05 |
| 16 | ECON-03 |
| 17 | BUILD-02, BUILD-03 |
| 19 | ECON-04, NPC-08 |
| 20 | BUILD-04, BUILD-05, BUILD-06 |
| 21 | BUILD-01 |
| 22 | NPC-07 |
| 23 | BUILD-07, BUILD-08 |

**Acceptance criteria: exactly one primary owner each (48/48).**

| Owner | ACs |
| --- | --- |
| 02 | AC-42 |
| 06 | AC-05, AC-06 |
| 07 | AC-11, AC-12, AC-13 |
| 08 | AC-03 |
| 09 | AC-01, AC-02 |
| 10 | AC-04, AC-21, AC-22 |
| 12 | AC-10 |
| 13 | AC-41 |
| 14 | AC-14, AC-15, AC-16 |
| 15 | AC-17, AC-18, AC-19, AC-20 |
| 16 | AC-08 |
| 17 | AC-28, AC-29, AC-30 |
| 19 | AC-09, AC-25, AC-26 |
| 20 | AC-31, AC-32, AC-33, AC-34, AC-35, AC-36 |
| 21 | AC-27 |
| 22 | AC-23, AC-24 |
| 23 | AC-37, AC-38, AC-39 |
| 24 | AC-40 |
| 26 | AC-07, AC-43, AC-44, AC-45, AC-46 |
| 27 | AC-47 |
| 31 | AC-48 |

AC-45 (integers, ties, invalid input) also appears in every edge set. AC-41's sounds are completed by 09 and 25. AC-40's People and Sales half is 18.

**Edges (168/168, no duplicates).**

| Owner | Edges | Count |
| --- | --- | --- |
| 09 | E001–E004, E165, E166 | 6 |
| 08 | E005–E011 | 7 |
| 06 | E012–E025 | 14 |
| 16 | E026–E032 | 7 |
| 19 | E033–E039, E096–E102 | 14 |
| 12 | E040–E046 | 7 |
| 07 | E047–E060 | 14 |
| 14 | E061–E067 | 7 |
| 15 | E068–E081 | 14 |
| 10 | E082–E088 | 7 |
| 22 | E089–E095 | 7 |
| 21 | E103–E109 | 7 |
| 17 | E110–E123 | 14 |
| 20 | E124–E138, E167 | 16 |
| 23 | E139–E152 | 14 |
| 18 | E153, E154 | 2 |
| 25 | E155 | 1 |
| 13 | E156, E168 | 2 |
| 26 | E157–E164 | 8 |

Every edge is one Tier-1 `Phase07_E###_<Description>` method in a `[Trait("Tier", "1")]` class under tv/. No edge gets a catalog row (A-02, D-41). The E164 multi-peer forms in 27 and 28 are scenario rows, not edge rows.

**Locked decisions.**

| Decision | Plans |
| --- | --- |
| D-01–D-05 | 13 |
| D-06–D-09 | 18 |
| D-10, D-11, D-13 | 18 |
| D-12 | 18 (People/Food), 24 (orders) |
| D-14 | 06 (host rejection), 18 (UI) |
| D-15, D-16, D-18 | 24 (panel), 25 (world cue) |
| D-17 | 10 (committed interruption events and People reason), 25 (cue) |
| D-19 | 01 (all plans cite) |
| D-20 | 31 (+27 `sourceIds`) |
| D-21 | 13 (+09 hint/clock, 24) |
| D-22 | 05 (derivation and projection), 03 (copy row), 18 (display) |
| D-23 | 03 (+ every UI plan consumes it) |
| D-24 | 04 |

**UI Considerations** (07-UI-SPEC `## UI Considerations`, rows in table order; 24/24).

| # | Category | Element | Owner (contributors) |
| --- | --- | --- | --- |
| UIC-01 | empty | People roster and detail | 18 |
| UIC-02 | empty | Food sales | 18 |
| UIC-03 | empty | Site panel and Main building tab | 24 |
| UIC-04 | loading | Camp window and site panel open | 13 (24 reuses it for the site panel) |
| UIC-05 | loading | Purchases, job changes and sales | 18 (24 reuses "Placing order…") |
| UIC-06 | error | Purchase or job-change rejection | 18 |
| UIC-07 | error | Stale sale | 18 |
| UIC-08 | error | Invalid quantity | 18 |
| UIC-09 | error | Access loss or recoverable failure | 13 |
| UIC-10 | populated | All tabs and site panel at 1280×720, settled view | 13 (24 site panel; rendered proof in 28) |
| UIC-11 | populated | World cues | 25 |
| UIC-12 | partial | HUD action row | 13 |
| UIC-13 | partial | Job buttons for away or controlled survivors | 18 |
| UIC-14 | partial | Fireside overflow | 18 |
| UIC-15 | partial | Paid repair under damage | 24 |
| UIC-16 | partial | Upgrade in progress and unfinished frame | 24 |
| UIC-17 | overflow | Roster up to 100 | 18 |
| UIC-18 | overflow | Detail, site body and reasons | 18 (24 site body) |
| UIC-19 | zero-one-many | Survivors, foods and sites in reach | 24 (18 name suffix and foods) |
| UIC-20 | zero-one-many | Stock, money and counts at boundaries | 18 |
| UIC-21 | long-text | Survivor names | 18 |
| UIC-22 | long-text | Tabs, Carried storage heading and site title | 13 (24 site title) |
| UIC-23 | long-text | Reasons and expanded translation text | 13 (layout helper; 03 expanded text) |
| UIC-24 | long-text | Unicode labels | 18 (03 copy) |

**Prohibitions.** 07-SPEC lists 0, so `must_haves.prohibitions` stays empty in every plan.

### 5. Cross-cutting review findings (each listed plan records them in its ledger)

| Findings | Plans | What each plan does |
| --- | --- | --- |
| A-01, A-03, A-09, A-10, B-05, C-01 (predecessor edits listed in `files_modified`), C-15 (binding clause names `FoundationSession` as the writer to extend) | All 31 | Delivered commands only; current physical paths; cleanup paragraph; three-tier cadence; every existing file listed; same-wave disjointness from note 2 |
| A-02 | Every edge plan; 26 (E164); 29 (census) | Edges as Tier-1 methods |
| B-04, C-02 | 03, 05, 09, 13, 18, 24, 25 | Code under gf/ only; EngineAccessPolicy tuples; csproj links; adapters only through `SubmitRunAction`/`ReadRunRender`/`RequestRunWindows`; no public Core type |
| B-08 | 10, 17, 20, 22, 23 | Each names its threat or damage source (11's fixtures or internal `TryAddHostile`) and its time-advance seam |
| B-10 | 06, 08, 14, 15, 17 | Single authority |
| B-15 | 07, 18, 22 | Seeded witnesses and the plan that re-verifies them |
| B-18 | All acceptance wording; primary 26 | Codec round trip and guest projection stay separate bullets |

**Findings coverage (56/56).**
- A-01–A-20: cross-cutting, 01, 04, 09, 25, 26–31.
- B-01–B-20: 01, 02, 05, 06, 07, 08, 10, 11, 13, 15, 17, 18, 20, 26–28.
- C-01–C-16: 01, 02, 03, 04, 05, 06, 08, 10, 11, 12, 15, 18, 23, 26, 28, 31.
- Multi-owner findings, by design: A-07 (29 and 31), A-08 (27 and 28), A-12 (03, 30 and 31), A-14 (01 and 31), A-15 (09, 25 and 31), B-14 (27 and 28), B-16 (17 and 20), C-07 (08 and 23), C-12 (04 and 31).

### 6. Cadence, threats and heavy steps (for per-plan planners)

- **Per task:** strict build (`check.cjs --case basic.strict-build`), then the task's focused class via `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07<Feature>Tests`.
- **Per plan, touched Tier-2 groups only:**

  | Plans | Groups |
  | --- | --- |
  | 05, 08, 13 | `phase06.headless`; 05 also includes the lan-privacy rows |
  | 03 | the asset text, content and data cases named in C-13 |
  | 04, 27, 28 | `check.cjs --list` and `node --test …/phase07-drivers.test.cjs …/catalog.test.cjs` |
  | 27 | also `phase07.headless` and `phase07.headless.lan` |

- **Not run per plan:** rendered groups and rule suites; they run only in 31.
- **Integration (29):** `--tier 1` and `edge-check.cjs 7`.
- **Threat IDs.** Every plan has a `<threat_model>` (security_enforcement on, ASVS 1). Plan *p* numbers its threats **T-07-(5p−4) to T-07-5p** (01: T-07-01 to 05; 31: T-07-151 to 155), so plans written in parallel never reuse an ID. `T-07-SC` stays reserved; no package installs are planned.
- **Plans with network, protocol or authority surface:** 01, 05, 06, 07, 17, 20, 21, 26, and the client submit paths in 13, 18 and 24.
- **During-task cleanup** (`workspace-cleanup.cjs`, `--apply --path`) applies to plans with heavy steps: 03, 05, 08, 13, 27, 29, 30, 31.
- **Size risk.** 01, 05, 08 and 13 are at the 4-task / ≤ 5-files-per-task limit. If one cannot fit, split it into sequential a/b plans in consecutive waves. Only splitting 13 lengthens the Godot critical path, by one wave.

### 7. Items that could not be assigned to an execution plan, and orchestrator actions

**Planning-pass actions (not executor work).** Their dispositions are recorded in 07-01's Review Dispositions Ledger.
- **A-16.** Regenerate the 07-VALIDATION per-plan map, ownership tables and scenario-group table from this outline. The research numbering is superseded, and the scenario group `phase07.forms` (production surfaces) becomes `phase07.inspection` in the hub under D-24. Retire or regenerate the 2026-11-18 `07-COVERAGE.md`.
- **A-18.** Fix the garbled ROADMAP line 502 and the matching Phase 8 and 9 lines. Replace the 24-plan list with these 31 plans and 11 waves. Update STATE.
- **A-20.** Run a fresh plan check; the old `07-PLAN-CHECK.md` is already gone.
- **A-17, B-20, C-15.** Already satisfied by the 2026-11-30 research and patterns refresh.

**Requirements on contract-only plans (A-19 tension).** GSD requires a non-empty `requirements` field, but A-19 asks seam plans to list only IDs whose behavior they deliver. Plans 01–05, 09, 11, 13, 18 and 24–31 therefore carry the "Contributes" lists above, marked as contributing in each plan body; credit stays with the owners in note 4. For 04, under D-24, the UIH rows exercise hub forms rather than camp code. Its ECON-02/NPC-03 entry is the closest honest fit, and the per-plan ledger should record it as such.

**MVP user story.** The ROADMAP Goal line is not written as a user story. Phase 6 derived one story for every plan. Phase story (confirmed by the orchestrator on 2026-11-30 as a direct restatement of the ROADMAP goal): "**As a** solo or LAN player, **I want to** pay for, staff and grow a working camp with physical money, autonomous survivors and three-tier buildings, **so that** the camp keeps feeding, defending and expanding itself as safe territory changes."

**PR description upkeep (A-14) between 01 and 31.** No single plan owns it. The orchestrator refreshes the draft PR description at each wave push: scope, completed and pending verification, branch, worktree path.

**Research open questions, all resolved:**

| Question | Resolved by |
| --- | --- |
| OQ1 | D-22 |
| OQ2 | D-23 (copy goes through TXT-01 now, in 03) |
| OQ3 | D-24 (hub, in 04) |
| OQ4 | UA-3 plus 24 (main building > site > Phase 6 nearby) |
| OQ5 | 27 and 28 set `phaseEnd` deliberately |

**Known phase-end costs (declared by 31).**
- The nine known pre-existing owner-4 failures from 06-RENDERED-EVIDENCE.
- The rule-suite groups selected by the `docs/code/` rebind.
- The asset rows reselected by the D-23 content chain.

## OUTLINE COMPLETE

## Orchestrator amendment (2026-12-01): 07-26 split

The 07-26 planner found the hardening work needs about eight tasks. It is split without adding a wave:

- **07-26 (wave 7)** — restore-time tightening and moving earlier test classes to the final intended behavior (the planner's "26a"): four tasks over RunCampClock.cs, RunCampResources.cs, RunCampGuards.cs, RunCampPeople.cs and the earlier Phase 7 test classes it names. Threats T-07-126 to T-07-130.
- **07-32 (wave 8, with 07-28)** — whole-camp coherence (AC-43, E157–E163), changed configuration (AC-44), guest convergence (B-18), the E164 races, measured sizes and per-frame cost (C-10), the StashStock fold, and the last test classes; ends with `check.cjs --pr` fully green (the planner's "26b"). Depends on 07-26 and 07-24. Threats T-07-156 to T-07-160 (plan number 32 under the 5p−4 rule). 07-29 now depends on 07-32 and 07-28.
- 07-14's "Waiting for equipment: {requirement}" stays as 07-18 renders it from the role's gear requirements; no new wire field (D-07).
- 07-22's restore-time contributor cap uses the configuration-independent DT-07 ceiling, and the claim rule trims to the current cap on the next Step (AC-44).
