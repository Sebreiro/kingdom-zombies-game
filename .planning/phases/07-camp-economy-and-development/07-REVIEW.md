---
phase: 07-camp-economy-and-development
status: clean
depth: deep
revision: bb626d4b7e2b10f6610102b149cc06a8e7cfb080
previous_revision: 54f1965b345c7294a1fa82719c0ae8f235fadfa9
base_revision: c012a6c61a92c899384c9d49ddd3c6c96fdfa445
reviewed: 2026-12-02T17:59:47Z
reviewer: gsd-code-reviewer subagents (claude-opus-5-5), fresh per lane and round, spawned by the orchestrator
rounds: 49
repair_rounds: 44
repair_range: 58d9439863dee3390026f88652034377e588a107..bb626d4b7e2b10f6610102b149cc06a8e7cfb080
repair_reviewed: 2026-12-06
files_reviewed: 205
files_reviewed_list:
  - docs/code/engine-generated-spans.json
  - docs/code/rule-matrix.md
  - docs/content/fields.md
  - docs/workflow/engine-defects.md
  - src/godot-game/core/FoundationSession.cs
  - src/godot-game/core/FoundationSnapshot.cs
  - src/godot-game/core/KingdomZombies.Core.csproj
  - src/godot-game/core/RunCamp.cs
  - src/godot-game/core/RunCampActions.Build.cs
  - src/godot-game/core/RunCampActions.Clear.cs
  - src/godot-game/core/RunCampActions.Economy.cs
  - src/godot-game/core/RunCampActions.cs
  - src/godot-game/core/RunCampClock.cs
  - src/godot-game/core/RunCampDefinitions.Jobs.cs
  - src/godot-game/core/RunCampDefinitions.Structures.cs
  - src/godot-game/core/RunCampDefinitions.World.cs
  - src/godot-game/core/RunCampDefinitions.cs
  - src/godot-game/core/RunCampDuty.Build.cs
  - src/godot-game/core/RunCampDuty.Gather.cs
  - src/godot-game/core/RunCampDuty.Haul.cs
  - src/godot-game/core/RunCampDuty.Hunt.cs
  - src/godot-game/core/RunCampDuty.Roles.cs
  - src/godot-game/core/RunCampDuty.Upkeep.cs
  - src/godot-game/core/RunCampEquipment.cs
  - src/godot-game/core/RunCampGuards.cs
  - src/godot-game/core/RunCampLoot.cs
  - src/godot-game/core/RunCampPayment.cs
  - src/godot-game/core/RunCampPeople.cs
  - src/godot-game/core/RunCampPolicy.cs
  - src/godot-game/core/RunCampResources.Plants.cs
  - src/godot-game/core/RunCampResources.Wildlife.cs
  - src/godot-game/core/RunCampResources.cs
  - src/godot-game/core/RunCampSafety.cs
  - src/godot-game/core/RunCampSites.cs
  - src/godot-game/core/RunCampSupplies.cs
  - src/godot-game/core/RunCampTerritory.cs
  - src/godot-game/core/RunCombatFixture.Camp.cs
  - src/godot-game/core/RunCombatFixture.cs
  - src/godot-game/core/RunCombatRefill.cs
  - src/godot-game/core/RunDamage.cs
  - src/godot-game/core/RunDefinitions.cs
  - src/godot-game/core/RunFood.cs
  - src/godot-game/core/RunInventory.cs
  - src/godot-game/core/RunInventoryRules.cs
  - src/godot-game/core/RunLocomotion.cs
  - src/godot-game/core/RunPopulation.cs
  - src/godot-game/core/RunProjectiles.cs
  - src/godot-game/core/RunProjections.Camp.cs
  - src/godot-game/core/RunProjections.cs
  - src/godot-game/core/RunSnapshotCodec.cs
  - src/godot-game/core/RunSnapshotDocument.cs
  - src/godot-game/core/RunStash.cs
  - src/godot-game/core/RunWorld.cs
  - src/godot-game/game/content/fixtures/crowds.json
  - src/godot-game/game/content/pack-index.json
  - src/godot-game/game/content/packs/compatibility.json
  - src/godot-game/game/content/packs/delivery.json
  - src/godot-game/game/content/packs/player-identities.json
  - src/godot-game/game/content/packs/text-data.json
  - src/godot-game/game/content/packs/ui-camp.json
  - src/godot-game/game/content/packs/ui-identity.json
  - src/godot-game/game/content/packs/ui-inventory.json
  - src/godot-game/game/content/packs/ui-legacy-stash.json
  - src/godot-game/game/content/packs/ui-map-warnings.json
  - src/godot-game/game/content/text/en.json
  - src/godot-game/game/content/text/expanded.json
  - src/godot-game/game/foundation/Foundation.tscn
  - src/godot-game/game/foundation/FoundationActorArt.cs
  - src/godot-game/game/foundation/FoundationAppearance.cs
  - src/godot-game/game/foundation/FoundationAppearanceAssets.cs
  - src/godot-game/game/foundation/FoundationAutomation.cs
  - src/godot-game/game/foundation/FoundationCampAudio.Player.cs
  - src/godot-game/game/foundation/FoundationCampAudio.cs
  - src/godot-game/game/foundation/FoundationCampCopy.Load.cs
  - src/godot-game/game/foundation/FoundationCampCopy.cs
  - src/godot-game/game/foundation/FoundationCampCueState.cs
  - src/godot-game/game/foundation/FoundationCampCues.cs
  - src/godot-game/game/foundation/FoundationCampInteraction.cs
  - src/godot-game/game/foundation/FoundationCampLayout.cs
  - src/godot-game/game/foundation/FoundationCampProtocol.cs
  - src/godot-game/game/foundation/FoundationCampQuote.cs
  - src/godot-game/game/foundation/FoundationCampRoster.cs
  - src/godot-game/game/foundation/FoundationCampSites.cs
  - src/godot-game/game/foundation/FoundationCampWindow.Food.cs
  - src/godot-game/game/foundation/FoundationCampWindow.Main.cs
  - src/godot-game/game/foundation/FoundationCampWindow.People.cs
  - src/godot-game/game/foundation/FoundationCampWindow.cs
  - src/godot-game/game/foundation/FoundationCampWorld.cs
  - src/godot-game/game/foundation/FoundationCoordinator.GuestPublication.cs
  - src/godot-game/game/foundation/FoundationCoordinator.Lifetime.cs
  - src/godot-game/game/foundation/FoundationCoordinator.RunWire.cs
  - src/godot-game/game/foundation/FoundationCoordinator.cs
  - src/godot-game/game/foundation/FoundationDiagnostics.cs
  - src/godot-game/game/foundation/FoundationDrawObserver.cs
  - src/godot-game/game/foundation/FoundationHud.Live.cs
  - src/godot-game/game/foundation/FoundationHudState.cs
  - src/godot-game/game/foundation/FoundationInventoryInteraction.cs
  - src/godot-game/game/foundation/FoundationInventoryWorkspace.External.cs
  - src/godot-game/game/foundation/FoundationInventoryWorkspace.Layout.cs
  - src/godot-game/game/foundation/FoundationInventoryWorkspace.cs
  - src/godot-game/game/foundation/FoundationNativeRegression.cs
  - src/godot-game/game/foundation/FoundationPeerBinding.cs
  - src/godot-game/game/foundation/FoundationPresentation.cs
  - src/godot-game/game/foundation/FoundationProtocol.cs
  - src/godot-game/game/foundation/FoundationPublicWorld.cs
  - src/godot-game/game/foundation/FoundationRoot.cs
  - src/godot-game/game/foundation/FoundationSitePanel.cs
  - src/godot-game/game/foundation/FoundationSpectator.cs
  - src/godot-game/game/foundation/FoundationView.cs
  - src/godot-game/game/foundation/FoundationViewInbox.cs
  - src/godot-game/game/foundation/FoundationWorld.tscn
  - src/godot-game/game/inspection/BuildingPreview.cs
  - src/godot-game/game/inspection/CampLayouts.cs
  - src/godot-game/game/inspection/CharacterPreview.cs
  - src/godot-game/game/inspection/CorpsePreview.cs
  - src/godot-game/game/inspection/CrowdPreview.cs
  - src/godot-game/game/inspection/HubResources.cs
  - src/godot-game/game/inspection/IdentityKit.cs
  - src/godot-game/game/inspection/InspectionRoot.cs
  - src/godot-game/game/inspection/InventoryLayouts.cs
  - src/godot-game/game/inspection/SessionLayouts.cs
  - src/godot-game/game/inspection/WorldPreview.cs
  - src/godot-game/tests/scenarios/phase06-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase06-headless.cjs
  - src/godot-game/tests/scenarios/phase06-lan.cjs
  - src/godot-game/tests/scenarios/phase06-rendered.cjs
  - src/godot-game/tests/scenarios/phase06-solo.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-headless-lan.cjs
  - src/godot-game/tests/scenarios/phase07-headless.cjs
  - src/godot-game/tests/scenarios/phase07-inspection.cjs
  - src/godot-game/tests/scenarios/phase07-lan.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
  - src/godot-game/tests/verification/EngineAccessPolicy.cs
  - src/godot-game/tests/verification/FoundationLanProtocolTests.cs
  - src/godot-game/tests/verification/FoundationLinkedSources.cs
  - src/godot-game/tests/verification/FoundationMovementTests.cs
  - src/godot-game/tests/verification/HubResourceRetentionTests.cs
  - src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj
  - src/godot-game/tests/verification/Phase06PublicationTests.cs
  - src/godot-game/tests/verification/Phase06SnapshotTests.cs
  - src/godot-game/tests/verification/Phase07AttachmentTests.cs
  - src/godot-game/tests/verification/Phase07CampAudioTests.cs
  - src/godot-game/tests/verification/Phase07CampCopyTests.cs
  - src/godot-game/tests/verification/Phase07CampDefinitionsTests.cs
  - src/godot-game/tests/verification/Phase07CampFixtureTests.cs
  - src/godot-game/tests/verification/Phase07CampInteractionTests.cs
  - src/godot-game/tests/verification/Phase07CampSeamTests.cs
  - src/godot-game/tests/verification/Phase07CampTabTests.cs
  - src/godot-game/tests/verification/Phase07CampWireTests.cs
  - src/godot-game/tests/verification/Phase07ClearingTests.cs
  - src/godot-game/tests/verification/Phase07ClockTests.cs
  - src/godot-game/tests/verification/Phase07CoherenceTests.cs
  - src/godot-game/tests/verification/Phase07ConvergenceTests.cs
  - src/godot-game/tests/verification/Phase07EquipmentTests.cs
  - src/godot-game/tests/verification/Phase07GatherTests.cs
  - src/godot-game/tests/verification/Phase07GuardTests.cs
  - src/godot-game/tests/verification/Phase07HaulTests.cs
  - src/godot-game/tests/verification/Phase07HuntTests.cs
  - src/godot-game/tests/verification/Phase07MintingTests.cs
  - src/godot-game/tests/verification/Phase07MovementTests.cs
  - src/godot-game/tests/verification/Phase07OrderTests.cs
  - src/godot-game/tests/verification/Phase07PaymentTests.cs
  - src/godot-game/tests/verification/Phase07PopulationTests.cs
  - src/godot-game/tests/verification/Phase07RebuildTests.cs
  - src/godot-game/tests/verification/Phase07RecruitTests.cs
  - src/godot-game/tests/verification/Phase07RefillTests.cs
  - src/godot-game/tests/verification/Phase07RepairTests.cs
  - src/godot-game/tests/verification/Phase07ReservesTests.cs
  - src/godot-game/tests/verification/Phase07ReviewTests.cs
  - src/godot-game/tests/verification/Phase07RoleChangeTests.cs
  - src/godot-game/tests/verification/Phase07RolesTests.cs
  - src/godot-game/tests/verification/Phase07SafetyTests.cs
  - src/godot-game/tests/verification/Phase07SaleTests.cs
  - src/godot-game/tests/verification/Phase07ScenarioFixtureTests.cs
  - src/godot-game/tests/verification/Phase07SerialGroup.cs
  - src/godot-game/tests/verification/Phase07SitePanelTests.cs
  - src/godot-game/tests/verification/Phase07StructureTests.cs
  - src/godot-game/tests/verification/Phase07UpgradeTests.cs
  - src/godot-game/tests/verification/Phase07WildlifeTests.cs
  - src/godot-game/tests/verification/Phase07WorkerTests.cs
  - src/godot-game/tests/verification/Phase07WorldCueTests.cs
  - src/godot-game/tests/verification/Phase07WorldTests.cs
  - src/godot-game/tests/verification/RegisterSizeLimitTests.cs
  - src/godot-game/tests/verification/RegisterValidator.cs
  - src/godot-game/tests/verification/RunnerContractTests.cs
  - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
  - src/godot-game/tools/asset-pipeline/content.cjs
  - src/godot-game/tools/asset-pipeline/required-cases.json
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tools/game-tests/catalog.cjs
  - src/godot-game/tools/game-tests/catalog.json
  - src/godot-game/tools/game-tests/catalog.test.cjs
  - src/godot-game/tools/game-tests/headless.cjs
  - src/godot-game/tools/game-tests/runner.test.cjs
  - src/godot-game/tools/game-tests/suites.cjs
  - src/godot-game/tools/gameplay-checks/check.cjs
  - src/godot-game/tools/gameplay-checks/rendered.cjs
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/lan-checks/evidence.cjs
  - src/godot-game/tools/lan-checks/network.cjs
  - src/godot-game/tools/verification/ac08-bindings.cjs
  - src/godot-game/tools/verification/bindings.test.cjs
  - src/godot-game/tools/verification/check.cjs
  - src/godot-game/tools/verification/required-cases.json
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
findings_all_rounds:
  p0: 0
  p1: 0
  p2: 11
  p3: 38
  total: 49
  gate_raised_p2: 2
findings_repair_rounds:
  p0: 0
  p1: 1
  p2: 14
  p3: 70
  total: 85
  open: 0
---

# Phase 7 whole-phase code review

This file records the independent review of every Phase 7 source change (07-29, A-07 steps 1 and 2) before any game window opens. Fresh gsd-code-reviewer subagents, spawned by the orchestrator, write every finding, severity, adjudication and lane status. The 07-29 executor writes only the brief, the ledger, the baseline, the round requests, the dispositions of findings and the final record, and copies each lane's output verbatim.

## Review brief

### Authorities

The authorities of [docs/workflow/code-review.md](../../../docs/workflow/code-review.md):

| Review subject | Authority |
| --- | --- |
| Required game behavior and exclusions | [Version 0.1 specification](../../../specs/0.1/initial-spec.md), [asset/resource plan](../../../specs/0.1/assets-and-resources.md), [approved requirements](../../REQUIREMENTS.md), relevant phase context |
| C# formatting, naming, APIs and executable rules | [Code index](../../../docs/code/README.md), [rule register](../../../docs/code/register.json), [current mechanism/proof matrix](../../../docs/code/rule-matrix.md) |
| Compiler/analyzer policy and banned APIs | [Workspace build policy](../../../src/godot-game/build/README.md), [shared properties](../../../src/godot-game/Directory.Build.props), [targets](../../../src/godot-game/Directory.Build.targets), [editor configuration](../../../.editorconfig) |
| Exact permitted exceptions | [Exemptions](../../../docs/code/exemptions.json), generated/engine permission references selected by the [code index](../../../docs/code/README.md) |
| Dependencies, state, services and engine ownership | [Architecture index](../../../docs/architecture/README.md), [boundaries](../../../docs/architecture/boundaries.md), [layout policy](../../../docs/architecture/repository-layout.md), applicable architecture decisions |
| Judgment about design and meaning | [Qualitative checklist](../../../docs/code/review-checklist.md), [fourteen exact obligations](../../../docs/code/review.md) |
| Test selection, execution and evidence limits | [Verification](../../../docs/workflow/verification.md), [local testing strategy](../../../docs/workflow/local-testing.md), [setup](../../../docs/workflow/setup.md) |

Phase 7 authorities:

- [07-CONTEXT.md](07-CONTEXT.md) decisions D-01 to D-27 (D-25 to D-27 are the creator's 2026-12-02 decisions: idle survivors wait at the fire, take no stash upkeep, and Phase 7 tests two players only);
- [07-SPEC.md](07-SPEC.md): R01 to R25, AC-01 to AC-48 and the resolved edges E001 to E168;
- [07-UI-SPEC.md](07-UI-SPEC.md) (the camp window, site panel, world cues and copy contract);
- [07-SCENARIOS.md](07-SCENARIOS.md) (headless and rendered rows);
- [REQUIREMENTS.md](../../REQUIREMENTS.md) (WORLD-05, ECON-01 to ECON-05, NPC-01 to NPC-08, BUILD-01 to BUILD-08);
- the plan SUMMARY files of this folder, which record what was delivered and every deviation.

### Phase 7 obligations

O-01. **Authority and the single writer** (B-01 to B-03, C-01, C-02, C-15; ledger K-16). FoundationSession is the only writer, nothing publishes inside Step, and the camp tick order is fixed. Guest camp commands go only through RunProjections.Dispatch to the session camp command. Godot reaches Core only through SubmitRunAction, ReadRunRender, RequestRunCamp and RequestRunWindows, and Godot uses no public Core type.

O-02. **Guest input and privacy** (ledger K-20). IDs compare ordinally, and case, normalization and full-width variants reject. Numbers are range-checked with checked arithmetic, and spectators are denied. The camp scope is reach-gated and sent only to its requester, OutOfReach rows are never sent, (Kind, TargetId) pairs are unique, and stash values never enter the public world. Display-only reach holds on a guest (07-27 finding 4 and its clearing note) never widen what the host accepts.

O-03. **Money and possessions** (ECON-01, ECON-02, C-09; D-12, D-14). Payment comes only from carried IT-01 stacks in stable-ID order, change stays in the original stacks, and stash, NPC, corpse and other players' money is never used. Each receipt charges at most once, and a rejected or stale request changes nothing. The host rejects a stale quote against the quantity and price that were submitted. Minting fills existing stacks first. NPC transfers, hauling, deaths and role changes never create or lose an item.

O-04. **Snapshot and configuration** (R25, AC-43 to AC-46, B-18; ledger K-11, K-14). The snapshot is strict v1, with section-local capture, restore and validation, and atomic rejection. Restore never heals, refills, charges, rerolls or completes. Restore bounds use configuration-independent ceilings, following 07-32's AC-44 decisions. Codec round-trip claims and guest projection claims stay separate. 07-32's new rules (STRUCTURE_SITE, ascending ORDER_CONTRIBUTORS, PEOPLE_ROLE, capture-side cargo order, the Fetch threshold return and the RUN_SNAPSHOT_DOCUMENT prefix) are reviewed against their exposing methods.

O-05. **Protocol and size** (C-10, B-12, B-13). Protocol v3 keeps exact-shape allowlists. The multipart world stays within MaximumParts, MaximumRows and MaximumBytes, and view parts within their limits. View-only window state never enters the authoritative snapshot.

O-06. **Time and committed events** (R01, A-15; ledger K-22). Host elapsed time drives the clock, and phase boundaries are split. Each dawn event runs once through processed IDs, and camp events fire once. Each AU cue plays once per committed event, nothing replays on republish, and the sound ledger and the visual cue share one freshness window. No listening claim is made.

O-07. **NPC policy and safety** (NPC-03 to NPC-08; D-17, D-25, D-26; ledger K-04, K-07). Leased survivors are skipped; hostile stand-ins and wildlife are never driven by NPC policy; autonomy runs only in authored camps. DT-07 priorities apply, routes are reachable and active portals block them, and the danger radius is 12 u. Civilians flee with their cargo, retreat at nightfall, and record committed interruption events. An NPC reservation never blocks a player. One essentials derivation (RunCampDuty.Roles) serves Roles and Upkeep.

O-08. **Structures, orders and guards** (BUILD-01 to BUILD-08; ledger K-06, K-17). RunWorld.Defense is the single health authority; frames start at 25 % and can be damaged; a wall or tower tier is at most the completed main tier; benefits arrive only at completion. Upgrade, repair and rebuild follow their rules, one order per structure, with worker-second accrual. Guards target zombies first, then attackers of the defended structure, and never wildlife or portals. Attachments share the main building's health. One site waiting rule (RunCampDuty.Build.Waiting) and one clearing reach (RunCampTerritory.ReachSubunits) serve every caller.

O-09. **Godot layer and UI** (D-01 to D-18, D-21 to D-23, 07-UI-SPEC; ledger K-10, K-19, K-20). EngineAccessPolicy and the linked sources are respected, and engine access stays on the main thread. The camp window frame and input order follow D-01 to D-05. UA-1 is rejected: the HUD action row stays visible, and **Open inventory** is disabled with its reason (D-21). E-key priority is main building, then site, then Phase 6 nearby targets. People and Food sales follow D-06 to D-14, and the site panel and world cues follow D-15 to D-18. Survivors are named `Survivor {ordinal}` (D-22), and all copy goes through FoundationCampCopy and TXT-01, with no hard-coded English (D-23). AU-26 plays on every camp window control, including the Food and People rows.

O-10. **Inspection hub and handoff rows** (D-24, A-05). The six UIH rows run in phase07.inspection in the kept hub, and the hub is never removed.

O-11. **Tests and edges** (A-02, R-48; ledger K-01, K-05, K-07, K-08, K-09). Each of E001 to E168 is exactly one Tier-1 `Phase07_E###_` method that asserts its edge's resolved behavior and could fail. Names follow R-48, and no test is skipped. Moved assertions keep their owning plan's truth: the 07-26 move record (K-08), the 07-32 move record (K-14), 07-21's E087 edit (K-05), 07-22's watch-list seeds (K-07), 07-11's fixture assertions (K-09) and 07-29's moves (K-21, K-22).

O-12. **Scenarios and tooling** (A-01, A-04, A-08, A-13, B-14, C-11; D-20, D-27; ledger K-09, K-10, K-21). Every Phase 7 row has owner 7, and A-IDs appear only in `sourceIds`; `phaseEnd` is set deliberately. Headless and rendered LAN rows run a host and one guest (D-27); four-player forms are owner-11 variants or Phase 10 hand-offs with no Phase 7 credit. Driver preconditions and contest judges make no 250 ms assumption. The FoundationDrawObserver change is read-only and limited to observation, and the phase06-rendered.cjs `stash`, `escapeOrder` and `settledView` changes are as 07-28 describes (K-10). Fixture triggers are DEBUG-only (K-09). No per-phase runner, manifest or negative-control suite exists.

O-13. **07-32 items** (K-14). Each fix-only hunk is checked against its exposing method, along with the ceilings and AC-44 decisions and the TargetId conventions.

O-14. **Not findings.** These are not defects in this review:
- stale generated bindings (`docs/code/engine-generated-spans.json`, pack-index digests, ac-08 binding outputs), which 07-30 regenerates after this review;
- the nine known pre-existing owner-4 failures (06-RENDERED-EVIDENCE);
- formatting already settled by the analyzers and .editorconfig;
- rendered evidence that has not run yet (07-31).

### Finding format

- **ID and heading.** Finding IDs are `{round}{lane}-{CR|WR|IN}-{NN}`, for example `1B-WR-04` or `2R-IN-01`. The heading is `### {ID}: [P{n}] {title}`. P0 and P1 map to CR (critical), P2 to WR (warning) and P3 to IN (info) in the front matter counts. Regular expression: `\d+[A-Z]\d?-(?:CR|WR|IN)-\d{2}`.
- **Content.** Each finding states the file and line, its triggering conditions, its concrete consequence (the player or session consequence for game or LAN code), the rule or requirement link, whether it is confirmed or assumed, and a suggested correction.
- **One finding per underlying defect.**
- **Sections.** Questions go in `### Questions (not defect findings)`. Each lane also has `### Checks actually run` and `### Evidence limits`.
- **Re-review rounds.** An `### Adjudication` table `| ID | accepted or rejected | reason |` covers every ID in the lane's `adjudicate` list, and each rejected disposition is raised again as a new finding that names the old ID.

### Evidence limits

The review supplies no rendered, LAN window, platform or human pass. The human qualitative components of docs/code/review.md stay Pending. No merge is authorized.

## Hand-off ledger

Every line that names 07-29 in a committed 07-NN-PLAN.md or 07-NN-SUMMARY.md (07-29, 07-30 and 07-31 excluded) is cited in exactly one row's Sources cell or more. The final dispositions are Fixed, Reviewed, Closed upstream, Not a hand-off, Rejected and Later owner.

| K | Sources | Item | Disposition | Evidence |
| --- | --- | --- | --- | --- |
| K-01 | 07-01-PLAN.md:489, 07-02-PLAN.md:415, 07-05-PLAN.md:498, 07-06-PLAN.md:401, 07-07-PLAN.md:464, 07-08-PLAN.md:568, 07-09-PLAN.md:602, 07-09-PLAN.md:639, 07-10-PLAN.md:631, 07-11-PLAN.md:431, 07-12-PLAN.md:540, 07-12-PLAN.md:578, 07-13-PLAN.md:663, 07-14-PLAN.md:506, 07-15-PLAN.md:551, 07-16-PLAN.md:516, 07-16-PLAN.md:558, 07-17-PLAN.md:620, 07-18-PLAN.md:692, 07-19-PLAN.md:653, 07-19-PLAN.md:699, 07-20-PLAN.md:474, 07-21-PLAN.md:444, 07-22-PLAN.md:472, 07-23-PLAN.md:558, 07-24-PLAN.md:689, 07-25-PLAN.md:520, 07-26-PLAN.md:568, 07-27-PLAN.md:287 | Full edge census (A-02): `edge-check.cjs 7` over the 168 resolved edges | Closed upstream | `edge-check.cjs 7` exit 0, `expected` 168, no EDGE_ message at the Task 1 baseline (427f77d, whose tests equal PLAN_START's) and again at every candidate gate (see Baseline and Round 1 request). |
| K-02 | 07-05-PLAN.md:216, 07-05-PLAN.md:560, 07-05-SUMMARY.md:55, 07-05-SUMMARY.md:147, 07-05-SUMMARY.md:238, 07-06-SUMMARY.md:91, 07-06-SUMMARY.md:168, 07-26-SUMMARY.md:186 | Private StashStock fallback folded into `RunStash.StashQuantity` (B-10; WINDOWS 39) | Closed upstream | At PLAN_START `grep -c "RunStash.StashQuantity(" src/godot-game/core/RunProjections.Camp.cs` printed 2 and `grep -c "StashStock(" …` printed 0 (07-32 8a999d7, `Convergence_StashStock_UsesStashQuantity`). |
| K-03 | 07-06-PLAN.md:389, 07-06-SUMMARY.md:158 | The text is threat ID T-07-29 | Not a hand-off | Threat register ID, not a plan reference. |
| K-04 | 07-15-PLAN.md:499, 07-15-PLAN.md:608, 07-15-SUMMARY.md:182, 07-15-SUMMARY.md:192, 07-32-PLAN.md:520, 07-32-SUMMARY.md:67 | `RunCampEquipment.MissingEssentials` and `StashSupplies` duplicate `RunCampDuty.Roles.Missing` and `Supplies` (H-22, J-08) | Fixed | 4297cc8 changes src/godot-game/core/RunCampEquipment.cs only: MissingEssentials calls `RunCampDuty.Roles.Missing(`, StashSupplies calls `RunCampDuty.Roles.Supplies(`, and the duplicate group derivation and its private `Open` are removed. No differing input: both used the same group rule and the same usable test (`Quantity >= 1` and null or positive Condition). Phase07RolesTests, EquipmentTests, ReservesTests and RefillTests 67/67 after the fold; no test changed. |
| K-05 | 07-21-PLAN.md:403, 07-21-PLAN.md:410, 07-21-SUMMARY.md:147, 07-21-SUMMARY.md:190, 07-26-PLAN.md:321, 07-26-PLAN.md:497, 07-26-SUMMARY.md:174 | Review 07-21's E087 Contributors edit against 07-10's retained-progress intent and 07-17's Contributors semantics | Reviewed | Round 1, lane D2: the 07-21 edit is correct (07-17 Contributors are the workers counted in the latest tick, and 07-22 counts no fleeing worker); finding 1D2-IN-02 (E087 asserted only WorkDone of the kept order) Fixed in 31b5718. |
| K-06 | 07-22-PLAN.md:7, 07-22-PLAN.md:417, 07-22-PLAN.md:424, 07-22-SUMMARY.md:262, 07-22-SUMMARY.md:269, 07-26-SUMMARY.md:178, 07-32-PLAN.md:524, 07-32-SUMMARY.md:71 | One site waiting rule: fold 07-21's clearing-row Waiting into `RunCampDuty.Build.Waiting` (H-28, J-12, D-18) | Fixed | 427f77d changes src/godot-game/core/RunCampTerritory.cs and src/godot-game/core/RunCampDuty.Build.cs: ClearingRows builds each row with Waiting null and takes Waiting from `RunCampDuty.Build.Waiting(root, row)`; the private clearing Waiting is removed; Build.Waiting's summary names it the single rule. The two rules agreed on every input (no Destroyed clearing exists, Workers equals the Contributors length). Phase07ClearingTests, WorkerTests, ConvergenceTests and SitePanelTests 64/64 with no test changed. |
| K-07 | 07-10-SUMMARY.md:192, 07-22-PLAN.md:426, 07-22-PLAN.md:439, 07-22-PLAN.md:469, 07-22-PLAN.md:531, 07-22-SUMMARY.md:190, 07-22-SUMMARY.md:271, 07-22-SUMMARY.md:291 | 07-22 watch-list failures, including the `SafetyTracer_DistantThreat_LeavesTheWorkerAlone` seed | Closed upstream | Fixed by 07-22 98c27a2 (the worker's record seeded at Stage 1; reviewed and kept by 07-26). Phase07SafetyTests passes in the Tier-1 baseline (793/793). |
| K-08 | 07-26-PLAN.md:525, 07-26-PLAN.md:552, 07-26-SUMMARY.md:236, 07-26-SUMMARY.md:325 | Review 07-26's move record against each owning plan's truth | Reviewed | Round 1, lanes D1 (CampSeam, CampWire) and D2 (Population E055): every moved seed keeps its owning plan's claim; finding 1D1-IN-04 (RejectEdit never pinned the CLOCK_PROCESSED diagnostic) Fixed in b9aff63. |
| K-09 | 07-27-PLAN.md:542, 07-27-PLAN.md:704, 07-27-PLAN.md:759, 07-27-SUMMARY.md:109, 07-27-SUMMARY.md:304, 07-27-SUMMARY.md:385 | 07-11 CampFixture assertions changed by `camp-works` and the camp trigger names | Closed upstream | 07-27 recorded Phase07CampFixtureTests 42/42 and Phase06FixtureTests 9/9 with no 07-11 assertion failing; both pass in the Tier-1 baseline. The trigger's DEBUG scope is reviewed under O-12 in round 1. |
| K-10 | 07-28-PLAN.md:137, 07-28-PLAN.md:792, 07-28-SUMMARY.md:165, 07-28-SUMMARY.md:183, 07-27-SUMMARY.md:469 | Review the FoundationDrawObserver change, the phase06-rendered.cjs helper changes (`stash`, `escapeOrder`, `settledView`), the rendered drivers' preconditions and contest judges, `hintFits`, `equipBag`, the `contest` signature with `corrected`, the 40 ms frame puller in `record()`, and 07-27's open-site hold (finding 4); rendered runs stay forbidden until clean | Reviewed | Round 1, lanes C1 (FoundationCampSites open-site hold kept; lane D2 question 1 ruled), C2 (FoundationDrawObserver read-only, no finding) and E (phase06-rendered helpers and the rendered drivers): findings 1E-WR-03, 1E-IN-06, 1E-IN-07 and 1E-IN-08 Fixed in 734c1fa. |
| K-11 | 07-26-PLAN.md:552, 07-32-PLAN.md:469, 07-32-PLAN.md:537, 07-32-SUMMARY.md:84 | Rules rejected by 07-26's guard, with breaking seeds and seed edits (J-25) | Rejected | The only rule 07-26 rejected ("an animal with Day equal to the clock day requires its processed ID") contradicts edge E045: `Phase07_E045_RestoredDawnAdmitsOnce` restores a day-2 snapshot without `dawn.2.introduce-wildlife` while day-2 animals remain (07-26-SUMMARY.md rule table). No other rule was handed over. |
| K-12 | 07-32-PLAN.md:119, 07-32-PLAN.md:241, 07-32-PLAN.md:329, 07-32-PLAN.md:409, 07-32-PLAN.md:457, 07-32-PLAN.md:539, 07-32-SUMMARY.md:209 | Core defects outside 07-26's and 07-32's files, and Godot defects (rule N5, J-27) | Closed upstream | 07-32's hand-off table records no open Core defect (J-27 "None recorded"; failing methods at close "None"). Its only Godot defect, H-46, is K-22. |
| K-13 | 07-32-PLAN.md:120, 07-32-PLAN.md:454, 07-32-PLAN.md:513, 07-32-PLAN.md:514 | Tail classes beyond 07-32's slot, such as Phase07MintingTests (J-01, J-02) | Closed upstream | 07-32 J-01: Payment and Minting pass; Gather took the slot. Every Phase07 class passes in the Tier-1 baseline (793/793), so no tail class remains. |
| K-14 | 07-32-PLAN.md:545, 07-32-SUMMARY.md:230 | Review 07-32's fix-only hunks and new restore rules (STRUCTURE_SITE, ascending Contributors, PEOPLE_ROLE, cargo capture order, Fetch threshold return, RUN_SNAPSHOT_DOCUMENT prefix), ceilings and AC-44 decisions, move record and TargetId convention table; rerun the census | Reviewed | Round 1, lanes A (RUN_SNAPSHOT_DOCUMENT prefix and StashQuantity fold match their methods), B (07-32 fix-only hunks: no defect), D1 (findings 1D1-WR-01 to 1D1-WR-04 and 1D1-IN-03, Fixed in 309848b) and D2 (finding 1D2-IN-04, Fixed in 31b5718 and b06037c). |
| K-15 | 07-32-PLAN.md:53, 07-32-PLAN.md:251, 07-32-PLAN.md:337, 07-32-PLAN.md:422, 07-32-PLAN.md:426, 07-32-PLAN.md:475, 07-32-PLAN.md:477, 07-32-PLAN.md:481, 07-32-PLAN.md:485, 07-32-PLAN.md:488, 07-32-PLAN.md:594, 07-32-PLAN.md:600, 07-32-PLAN.md:601, 07-32-PLAN.md:619, 07-32-PLAN.md:677 | Failing methods at 07-32's close and census messages naming edges other than E157 to E164 | Closed upstream | 07-32 close: `--pr` 1e872869 exit 0, 4/4; `edge-check.cjs 7` 168/168. Task 1 baseline: Tier-1 793/793, census 168, no EDGE_ message. |
| K-16 | 07-26-PLAN.md:531, 07-28-PLAN.md:7, 07-28-PLAN.md:730, 07-28-PLAN.md:835, 07-28-PLAN.md:843, 07-32-PLAN.md:103, 07-32-PLAN.md:105, 07-32-PLAN.md:215, 07-32-PLAN.md:505, 07-32-PLAN.md:560, 07-32-PLAN.md:562, 07-32-PLAN.md:564, 07-32-PLAN.md:608, 07-32-PLAN.md:632, 07-32-PLAN.md:671 | Sequencing statements: 07-29 is the fix-only wave-9 reviewer that runs before the bindings and the phase end | Reviewed | Round 1: seven fresh gsd-code-reviewer lanes (A, B, C1, C2, D1, D2, E) reviewed all 164 Phase 7 paths before any game window opened; no rendered, LAN window or binding-writer command ran in 07-29. Findings: 0 P0/P1, 10 P2, 29 P3, every one dispositioned for round 2. |
| K-17 | 07-22-PLAN.md:308, 07-22-PLAN.md:532 | One clearing reach: DT-09 `ExtentSubunits` in `RunCampDuty.Build.Tasks` against 07-21's `RunCampTerritory.ReachSubunits` | Closed upstream | Step 0: `grep -c "RunCampTerritory.ReachSubunits(" src/godot-game/core/RunCampDuty.Build.cs` printed 1 and the non-comment `ExtentSubunits` count printed 0, so 07-22 took 07-21's branch (07-22 Task 2 clearing-reach branch). |
| K-18 | 07-05-SUMMARY.md:18, 07-06-SUMMARY.md:14, 07-07-SUMMARY.md:14, 07-10-SUMMARY.md:17, 07-14-SUMMARY.md:16, 07-15-SUMMARY.md:17, 07-16-SUMMARY.md:16, 07-19-SUMMARY.md:17, 07-21-SUMMARY.md:27, 07-22-SUMMARY.md:30, 07-23-SUMMARY.md:33, 07-25-SUMMARY.md:14, 07-26-SUMMARY.md:25, 07-27-SUMMARY.md:18, 07-28-SUMMARY.md:17, 07-32-SUMMARY.md:9 | Front matter `affects:` lists naming 07-29 | Not a hand-off | Dependency metadata; every item those plans handed to 07-29 has its own row. |
| K-19 | 07-25-SUMMARY.md:264 (names 07-26 or the orchestrator; orchestrator instruction of 2026-12-02) | AU-26: the Food rows (`Food_<id>`) and People rows (`Survivor_<id>`) play no confirm sound | Fixed | 12b7a54 changes src/godot-game/game/foundation/FoundationCampWindow.Food.cs and src/godot-game/game/foundation/FoundationCampWindow.People.cs: `Sounds.Add(key: "ui-confirm")` at the start of SelectFood and SelectSurvivor. Godot node code: proved by the strict build; 07-31 exercises it in the rendered sales and roster rows (phase07.solo.*, phase07.lan.sales). |
| K-20 | 07-27-SUMMARY.md:469 | A guest whose site panel is open on a clearing when it completes gets the scope (no row) before the world (not yet cleared) and closes with `camp.access.site` instead of silently | Fixed | 1346ca0 changes src/godot-game/game/foundation/FoundationCampSites.cs: InReach keeps the open ordered Clearing that the world still shows uncleared while the camp scope revision is newer than the public world revision; the panel then closes silently when the world shows it cleared. Regression `Phase07ReviewTests.ClearingPanel_ScopeAheadOfWorld_ClosesSilentlyOnCompletion` (src/godot-game/tests/verification/Phase07ReviewTests.cs) failed before (InReach empty) and passes after; Phase07SitePanelTests passes unchanged. |
| K-21 | 07-CONTEXT.md D-27 (orchestrator instruction of 2026-12-02) | 07-27's headless LAN rows `phase07.headless.lan.races`, `.orders` and `.spectator` ran four peers; D-27 limits Phase 7 to a host and one guest | Fixed | 17ae509, 2a1c0ef and fa63d19 change src/godot-game/tests/scenarios/phase07-headless-lan.cjs, src/godot-game/tools/game-tests/catalog.json and src/godot-game/tools/game-tests/catalog.test.cjs. Kept claims: every race (fireside, stale sale with the live clamp, role, site, repair) between the host and guest-1 with one winner charged once and the loser unchanged; the host's out-of-reach repair pays nothing; guest-1's site panel stays open after its order (finding 4); dip, one completion, money conservation; spectator denial and respawn; two-peer convergence. Dropped four-peer claims are Phase 10 hand-offs with no Phase 7 credit (07-29-SUMMARY.md). Allowances recalibrated from 6e1e755a and 1026ba1c. |
| K-22 | 07-26-SUMMARY.md:184, 07-26-SUMMARY.md:310, 07-32-SUMMARY.md:90, 07-32-SUMMARY.md:215 | H-46 (WINDOWS 57): the sound ledger plays an event first seen exactly 2000 ms after its At, while E155 and the visual cue treat 2000 ms or more as late | Fixed | 1346ca0 changes src/godot-game/game/foundation/FoundationCampAudio.cs (`elapsed - at >= FreshMilliseconds`) and src/godot-game/tests/verification/Phase07CampAudioTests.cs (move: `CampAudioLedger_RestoredOrStaleEvents_NeverReplay` fresh step 2000 → 1999 ms, so its `late` ledger now asserts silence at exactly 2000 ms; the assertion count is unchanged). Regression `Phase07ReviewTests.CampAudio_EventSeenAtTwoSeconds_PlaysNoSound` failed before (one play at 2000 ms) and passes after. |
| K-23 | 07-32-SUMMARY.md:89 | H-45: optional publish-time guard-slot pruning (07-23) | Not a hand-off | 07-23 offered it as an optional change; no method, edge or requirement needs it, and Reconcile already prunes on Step. |
| K-24 | 07-32-SUMMARY.md:91 | H-47: Recruit's `MainTier` seed (a Main record without a Defense, an Upgrade order with null WorkTotal) shared with Upgrade, Rebuild and Repair | Closed upstream | It passes 07-17's Validate and every sharing class passes at PLAN_START (Tier-1 793/793). |
| K-25 | 07-32-SUMMARY.md:64, 07-32-SUMMARY.md:75, 07-32-SUMMARY.md:218, 07-32-SUMMARY.md:219 | E164 Room rows for the guest pickup race against an NPC hauler reservation, and the host-side wall destruction during a race exchange | Later owner | Phase 10 (07-CONTEXT.md D-27; 07-32-SUMMARY.md "Phase 10 hand-offs"). The pickup race is covered at session level by Phase07HaulTests.PlayerFirst. *Correction (2026-12-07, repair43R-IN-02):* Phase 11 since 07-CONTEXT D-45 (2026-12-07); 07-32-SUMMARY.md "Phase 11 hand-offs" (the heading was renamed); ROADMAP Phase 11 criterion 10. The original disposition above is kept as recorded. |
| K-26 | 07-26-SUMMARY.md:299 | The dawn event names `refill-plants` and `introduce-wildlife` are spelled in RunCampClock.Dawn and as private constants in RunCampResources.cs ("07-29 or 07-32 may fold them") | Not a hand-off | An optional permission, not a defect: both spellings are the DT-02 IDs listed in RunCampDefinitions.cs, and CLOCK_PROCESSED_ID rejects any processed ID outside that list. |
| K-27 | 07-CONTEXT.md D-30 (creator decision of 2026-12-02; round-1 lane C2 question 3, round-2 lane R1 question 1) | E at the main building before the first camp scope arrives delegated to the Phase 6 workspace; D-30 makes it open the camp window in its opening state, and only while the peer has a live session | Fixed | 1fd0474 changes src/godot-game/game/foundation/FoundationCampInteraction.cs, src/godot-game/game/foundation/FoundationCampWindow.cs and src/godot-game/tests/verification/Phase07ReviewTests.cs (regression `CampWindow_ScopeNotYetArrived_OpensInOpeningState`, RED first). ed944d4 changes src/godot-game/game/foundation/FoundationCampInteraction.cs and src/godot-game/tests/verification/Phase07ReviewTests.cs (`Decide` takes the world path only while connected; regression `CampWindow_PeerDisconnected_KeepsTheWindowClosed`, RED first). Reviewed: round 2 lane R1 reviewed 1fd0474 at 27c8ef9 with no objection to the C2 rulings and raised the live-session question; round 3 lane R accepted ed944d4 and the ruling (Adjudication rows "D-30 fix ed944d4" and "Round-2 R1 question 1 ruling"). Fix-only: no snapshot, protocol, wire, action, catalog row or public type. |
| K-28 | 07-CONTEXT.md D-27 (creator decision of 2026-12-02; round-1 lane D1 question 1) | Three-participant Tier-1 methods (`Phase07_E004_PeersConvergeOnOneHostClock`, Phase07CampWireTests `OpenGuestCamp`) after D-27 limited Phase 7 to a host and one guest | Fixed | b06037c changes src/godot-game/tests/verification/Phase07ClockTests.cs, src/godot-game/tests/verification/Phase07CampWireTests.cs and src/godot-game/tests/verification/Phase07WorkerTests.cs (the last for 1D2-IN-04): E004's one guest requests its scope and submits the command; OpenGuestCamp joins one guest, proves it received no camp frame before its request, and the host's own readback holds no camp view. MOVE_GUARD_OK holds (no E method lost, no Assert or Should count fell, no Skip). Reviewed: round 2 lane R2 reviewed `git diff 7e314a6 27c8ef9` over these test files with two-peer coverage following D-27, raised no finding on them, and accepted 1D2-IN-04 (31b5718, b06037c); no later round raised a finding on them. |

## Baseline

- PLAN_START: 4047b237b428103db073f7d70991c1f59fa188ba
- BASE: c012a6c61a92c899384c9d49ddd3c6c96fdfa445 (`git merge-base origin/dev HEAD` after `git fetch origin dev`)
- Source at PLAN_START equals 07-32's tested plan-close revision 74a9f8521c9f2df73f5f6060daf9470e487e3310: `git diff --name-only 74a9f85 HEAD` listed only .planning/ROADMAP.md, .planning/STATE.md, 07-32-SUMMARY.md and 07-CONTEXT.md. The baseline gates are therefore cited from 07-32: `check.cjs --pr` 1e872869-a86b-4602-9e8a-782396b06800 exit 0, PASS 4/4; `--group phase06.headless` c8d25b5e-b2f8-4db3-9338-566b7c81ef11 PASS 6/6; `--group phase07.headless` 396706e2-8da0-44ce-b76d-8ff6e34fc9e3 PASS 15/15; `--group phase07.headless.lan` b6618f1d-8228-4058-a200-51c3e948be4a PASS 3/3.
- F0 table: empty. The DLL run `--filter-trait Tier=1` (PHASE1_ROOT = the worktree) gave 793 total, 0 failed, 0 skipped at 427f77d, which differs from PLAN_START only by the K-06 fold; 07-32's basic.pure (the whole Tier-1 selection) passed at the identical PLAN_START source.
- Census: `edge-check.cjs 7` exit 0, `expected` 168, no EDGE_ message.
- Step 0 counts: `private const int Version = 1;` 1; `internal const int Version = 3;` 1; `RunCampSafety.Permit(` in RunCampTerritory.cs 1 (after K-06: 0); `RunCampDuty.Build.Waiting(` in RunCampTerritory.cs 0 (after: 1); `RunCampDuty.Roles.Missing(` in RunCampEquipment.cs 0 (after K-04: 1); `RunCampTerritory.ReachSubunits(` in RunCampDuty.Build.cs 1; non-comment `ExtentSubunits` in RunCampDuty.Build.cs 0; `RunStash.StashQuantity(` in RunProjections.Camp.cs 2; `StashStock(` 0.

## Rounds

### Round 1 request

- Base: c012a6c61a92c899384c9d49ddd3c6c96fdfa445 (merge-base with origin/dev). Scope: `git diff --name-only --no-renames --diff-filter=d {BASE} HEAD` without .planning/ paths, 164 paths.
- Lane rule (07-29-PLAN.md `<interfaces>`): A is src/godot-game/core/ outside lane B; B is src/godot-game/core/ files whose name starts with RunCampDuty, RunCampPolicy, RunCampSafety, RunCampResources, RunCampGuards, RunCampEquipment, RunCampSupplies, RunCampLoot, RunCampPeople, RunCampSites, RunCampTerritory, RunCombat, RunLocomotion, RunWorld, RunProjectiles, RunDamage, RunInventory or RunFood; C is src/godot-game/game/, src/godot-game/tools/asset-pipeline/ and docs/; D is src/godot-game/tests/verification/Phase07*; E is every other path. Paths are in ordinal order; a lane above 40 paths is split into the fewest consecutive equal lanes.
- Lanes: A 21, B 28, C1 25, C2 25, D1 21, D2 20, E 24 (C 50 and D 41 split).
- Candidate gates at fa63d194859f674eee17f3a4a47c2b0ad0d834ed (the last source revision; later commits change only .planning/): `check.cjs --pr` cbbcebd7-a262-47c8-9592-729b2d303b24 exit 0, PASS 4/4 (basic.pure 795/795); `--group phase06.headless` 519ad606-034f-4057-a6df-4eae91b6dcab PASS 6/6; `--group phase07.headless` 3feb6efa-b8bd-46ea-a825-82e9258d6e1f PASS 15/15 (run groups phase07.headless 12 and phase07.headless.lan 3); `edge-check.cjs 7` exit 0, expected 168, no EDGE_ message; `node --test` phase07-drivers, phase06-drivers and catalog 306/306; `check.cjs --list` exit 0.
- Awaiting adjudication: none (round 1). Review rows for round 1: K-05, K-08, K-10, K-14 and K-16.
- Request file: .local/temp/phase07-review/round-1/request.json (ignored), revision = the commit that records this request.

### Round 1 — lane A (21 files, reviewer model claude-opus-5-5)

# Phase 7 round 1, lane A: Core seam, actions, payment, clock, definitions, projections and codec

## Summary

Lane A covers the camp aggregate and its single-writer seam (FoundationSession, RunCamp), the eight paid camp commands and their eligibility rows (RunCampActions*), the payment and stash minting helpers (RunCampPayment, RunStash), the day clock (RunCampClock), the DT-01/02/07/08/09/10/11 loaders (RunCampDefinitions*, RunDefinitions), the public and private camp projections (RunProjections*) and the snapshot codec/document.

The main obligations hold in the code I traced:
- O-01: every camp command goes through `ApplyCampAction` under `_gate`. `PublishCamp` commits only against the unchanged `_publication` with the same `ValidInventory` rule. Step does not publish. The tick order Clock → Territory → Sites → Resources → Guards → People → Policy.Act matches 07-RESEARCH §camp tick contract.
- O-02: site, role and sale IDs use ordinal lookups. Spectators get AccessLost. Sale numbers are range-checked with checked proceeds. The private scope adds stash values only at the main building and drops OutOfReach rows.
- O-03: payment takes only the actor's carried IT-01 stacks in ascending ID order and reduces the last stack in place. Every block returns before `Charge`. Minting tops up existing full-condition stacks before using free cells.
- O-04 (07-32 items in this lane): the RUN_SNAPSHOT_DOCUMENT prefix and the StashQuantity fold match their exposing methods.

Four defects were found. One is P2: the 256-event cap is not maintained by the step's own policy phase or by camp commands, so a valid E157-boundary camp yields an unrestorable capture after one accepted action. The other three are P3: the restore rule and the public projection disagree on survivor ID form; `initialDay` is loaded and range-checked but never used; and two stub helpers from 07-01 are dead.

## Warnings

### 1A-WR-01: [P2] The camp event cap is applied before the policy phase and never on commands, so a valid 256-event camp produces unrestorable snapshots

**File:** `src/godot-game/core/RunCamp.cs:37-62` (cap), `src/godot-game/core/RunCamp.cs:114` (restore rule), `src/godot-game/core/FoundationSession.cs:1011-1026` (ActCamp after the cap), `src/godot-game/core/FoundationSession.cs:648-683` with `RunCampPayment.cs:69`, `RunCampActions.Economy.cs:85,128,259`, `RunCampActions.Build.cs:49,240`, `RunCampActions.Clear.cs:48` (command events)

**Triggering conditions:**
- `RunCamp.Advance` trims `Events` to `MaximumEvents` (256) at its end. `FoundationSession.FinishStep → AdvanceCamp → ActCamp` then runs `RunCampPolicy.Act`, which appends `InterruptedDanger`/`InterruptedNightfall` events (RunCampPolicy.cs:417-420) after the trim. This contradicts the summary of `Advance`, which says the sections run between the prune and the cap.
- Every accepted camp command commits between steps through `TryPublish` without any cap. A paid command appends 2 events (Payment plus OrderAccepted, Recruited or JobAssigned), and a sale appends SaleProceeds.
- Restore (`RunCamp.Validate`) requires `Events.Length <= 256`. Neither path ever runs this rule on the live state.

**Consequence:** This is confirmed by code reading and not executed. E157 (`Phase07CoherenceTests.Phase07_E157_BoundaryCampsRestoreOrRejectWhole`) declares a 256-event camp valid and restores it. From that restored session, a single accepted `camp-sell` raises the camp to 257 events, and a recruit raises it to 258. The next `CaptureRunSnapshot` writes a document that `TryRestoreRunSnapshot` rejects with `RUN_SNAPSHOT_CAMP_EVENTS`. A step in which any civilian is interrupted has the same effect. This breaks AC-43's coherent round trip and the O-04 "atomic rejection only of malformed documents" contract: a state the host itself produced cannot be loaded. In live play the trigger needs about 256 events inside the 10 s retention window, for example many civilians interrupted at nightfall plus purchases. That is plausible with a large population but was not demonstrated. The E157 path is deterministic.

**Rule/requirement:** AC-43, AC-45 ("duplicate event IDs do not replay effects"; one cap rule), O-04, O-06; the summary of `RunCamp.Advance`.

**Suggested correction:** Enforce one cap rule at every commit point. One way is to make `WithEvent` drop the oldest event beyond `MaximumEvents`, or to apply the same trim in `ActCamp` after `RunCampPolicy.Act` and in `PublishCamp` before `TryPublish`. The cap logic should live in one helper on `RunCamp`. Add a regression: restore the E157 boundary, submit one accepted camp command, capture and restore.

## Info

### 1A-IN-01: [P3] Restore accepts survivor IDs that the public projection rejects, so every later public read throws RUN_CAMP_ORDINAL

**File:** `src/godot-game/core/RunProjections.Camp.cs:73-86,111-124`; `src/godot-game/core/RunSnapshotCodec.cs:172-175` (survivor ID rule is `ValidId` only); cross-lane `src/godot-game/core/RunCampPeople.cs:123-125,299-305` (lane B)

**Triggering conditions:** A snapshot contains a living non-hostile survivor whose ID is not the canonical `survivor-` plus a D2 ordinal. Examples are `survivor-1`, `survivor-001` or `ally`. `ValidSurvivor` accepts any `ValidId`. `RECRUIT_ORDINAL` uses the lenient `RunCampPeople.Ordinal`, which parses `survivor-1` and `survivor-001` and ignores non-prefixed IDs, so the document restores. After that, `RunProjections.CampPeople` calls `SurvivorOrdinal` for every `Population.Ordinary()` row. `SurvivorOrdinal` requires the exact D2 form and throws `InvalidDataException("RUN_CAMP_ORDINAL")`.

**Consequence:** This is confirmed by code reading. `ReadRunPublic` and therefore `ReadRunRender` throw on every frame after such a restore, so the restored session cannot be published. That violates AC-46 ("malformed snapshots ... reject atomically with actionable diagnostics"). Production code paths only create canonical IDs (`RunPopulation.SurvivorId`, hostiles are excluded). Snapshot restore is not yet wired to Godot (only tests call `TryRestoreRunSnapshot`), which is why this is P3.

**Rule/requirement:** AC-46, O-04 (validation must match what the exposing projection requires), D-22.

**Suggested correction:** Choose one canonical-ID rule and use it in both places. Make restore require `SurvivorOrdinal`'s exact form for every non-hostile survivor, for example a shared `RunPopulation.TryOrdinal(id)` used by both `RunCampPeople.Validate` and `RunProjections.SurvivorOrdinal`. Alternatively, keep the projection total over restorable IDs.

### 1A-IN-02: [P3] DT-01 `initialDay` is loaded and range-checked (1–10000) but never used; the clock always starts on day 1

**File:** `src/godot-game/core/RunCampDefinitions.cs:43,47,93,101`; `src/godot-game/core/RunCampClock.cs:17-20`

**Triggering conditions:** `run.json` sets `initialDay` to any value from 2 to 10000. The loader accepts it, as `Phase07CampDefinitionsTests` line 28 shows by reading it back. `RunCampClock.Initial()` takes no definitions and hard-codes `day: 1`. A repository-wide grep finds no other reader of `Opening.InitialDay`.

**Consequence:** This is confirmed by grep. A validated tunable silently has no effect. That contradicts AC-42 ("All new definitions and tunables have ... validated ranges/relationships"). It also contradicts the RunCampDefinitions summary, which says every value has one read point. With the shipped value of 1 there is no player-visible difference today.

**Rule/requirement:** AC-42, the RunCampDefinitions class summary.

**Suggested correction:** Either seed `RunCampClock.Initial(definitions)` with `Camp.Opening.InitialDay` (and the matching processed-ID day), or pin the loader to `minimum: 1, maximum: 1` until another day is supported.

### 1A-IN-03: [P3] 07-01's stub helpers `RunCampActions.NotImplemented` and `Unavailable` are dead code

**File:** `src/godot-game/core/RunCampActions.cs:66-78`

**Triggering conditions:** All eight camp kinds now have real handlers, and `Dispatch` no longer routes any kind to a stub. A grep of `core` and `tests` finds no caller of either private method. The only consumers of the stub behaviour are the seam tests that filter on `Phase07CampSeamTests.StubKinds`, which is now always empty (Phase07CampSeamTests.cs:916-918, lane D). Those tests assert over an empty set.

**Consequence:** This is confirmed by grep. Unreachable code keeps `RunCamp.Status.Unavailable` looking reachable from Core. `_ = request.ValueKind` exists only to silence unused-parameter analysis. Reviewers and tests can believe a stub path still exists.

**Rule/requirement:** R-34 (API necessary and minimal), docs/code/review-checklist.md (names, cohesion, API need).

**Suggested correction:** Delete both helpers. Lane D should retire or repoint the two vacuous `StubKinds` seam methods in the same change.

### Questions (not defect findings)

- `RunSnapshotDocument` gains the required members `Camp`, `CampReceipts`, `SourceKind` and `Maximum`, but `RunSnapshotCodec.Version` stays 1. Phase 6 v1 documents therefore fail with a `RUN_SNAPSHOT_DOCUMENT` System.Text.Json message instead of `RUN_SNAPSHOT_VERSION_OR_CLOCK`. Is "strict v1, no cross-phase compatibility before Phase 9" the intended decision (07-32 J-21 "Version = 1 still printed once")? If so, recording it as an explicit decision would make the diagnostic expectation reviewable.
- `RunProjections.CampSites` special-cases `Clearing` to use `row.Waiting` while other rows call `RunCampDuty.Build.Waiting`. After the K-06 fold, `ClearingRows` already sets `Waiting` from `Build.Waiting`, so both branches compute the same value. Is the branch kept on purpose, for example to avoid computing the value twice?

### Checks actually run

- `git diff c012a6c6..7e314a62 -- <each lane-A file>`. I read the full current text of RunCamp.cs, RunCampActions*.cs, RunCampPayment.cs, RunStash.cs, RunCampClock.cs, RunProjections.Camp.cs and RunCampDefinitions.cs, plus the changed regions of FoundationSession.cs, RunProjections.cs, RunSnapshotCodec.cs, RunSnapshotDocument.cs, RunDefinitions.cs, RunPopulation.cs, FoundationSnapshot.cs, the csproj, RunCampDefinitions.Jobs/Structures/World.cs (loader bodies) and run/jobs/structures/towers/time/map-sites config.
- Cross-file traces:
  - RunCampSites (`Find`, `InReach`, `TierRequirement`, `Destroy`, `ValidSource` via RunCampGuards) and RunCampTerritory (`WithBarriers`, `Barriers`).
  - RunCampPeople (`Rows`, `Validate`, `NextRecruit`, `Initial`, `Ordinal`) and RunCampPolicy event emission.
  - RunProjectiles (`HitsWildlife`, contact tracing) against the new codec impact and hit rules.
  - RunInventoryRules.KeepsIdentities, RunProjections.Hud money, and the Godot CampEvents/CampScope readers, for consumer limits.
- Greps: InitialDay readers, `Unavailable(`/`NotImplemented(` callers, `WithEvent(` emitters, `Population.Add`/`Admit`, `ReadRunPublic`/`TryRestoreRunSnapshot` callers, `MaximumEvents` uses in tests.
- Tests: the prebuilt `KingdomZombies.Phase1.Tests.dll` (built 2026-12-02 14:29, after the last core commit at 14:14) was run without building, with `--filter-class` for Phase07PaymentTests, ClockTests, RecruitTests, SaleTests and CoherenceTests. Result: 53/53 passed, 0 skipped. The results directory was in the session scratchpad and the worktree status stayed clean. No new test was written, so 1A-WR-01 and 1A-IN-01 are static traces and were not executed.

### Evidence limits

- This is an AI static review of lane A only. It includes no rendered, LAN-window, platform or human pass, and the human qualitative components of docs/code/review.md stay Pending.
- The P2 trigger is traced through code, not reproduced. Its live-play reachability (about 256 events within 10 s) is an assumption. Only the E157-boundary path is deterministic.
- RunCampDefinitions loader validation was checked for internal consistency and price minima, not field-by-field against every DT schema row.
- O-14 exclusions apply (generated bindings, the known owner-4 failures, analyzer-settled formatting, rendered evidence not yet run). This review authorizes no merge.

### Round 1 — lane B (28 files, reviewer model claude-opus-5-5)

# Phase 7 round 1, lane B: Core camp duties, resources, sites and combat seams

Scope: the 28 lane-B paths of `.local/temp/phase07-review/round-1/request.json`, diffed `c012a6c..7e314a6` (8 330 insertions, 70 deletions). Twenty files are new and were read in full. For the eight modified files (RunCombatFixture, RunDamage, RunFood, RunInventory, RunInventoryRules, RunLocomotion, RunProjectiles, RunWorld) I read the hunks in the context of their callers. Obligations checked here are O-01, O-02, O-03, O-04, O-06, O-07, O-08, O-12 (fixture DEBUG scope, K-09) and O-13/K-14 (07-32's fix-only hunks in RunCampSites, RunCampResources(.Plants), RunCampDuty.Haul and RunCampPeople).

### 1B-WR-01: [P2] A gathered unit merges into the gatherer's personal reserve food stack, which then joins the cargo and goes to the stash

- **File and line:** `src/godot-game/core/RunCampResources.Plants.cs:205-214` (the `Collect` loop) and `:234-261` (`Place` and `Received`). The merge happens in `src/godot-game/core/RunStash.cs:184-188` and `:260-284` (`PlaceNewCarried` → `TopUp`). The deposit happens in `src/godot-game/core/RunCampPolicy.cs:68-106` (`Deposit`), which `RunCampDuty.Gather.Trip.Deliver` calls at `RunCampDuty.Gather.cs:73-74`.
- **Triggering conditions:**
  1. A gatherer carries reserve food of the same definition as the plant it works, with the same Condition, in a container cell and below MaxStack. This is the normal case. `RunCampSupplies.TopUp` (`RunCampSupplies.cs:160-169`) withdraws the stash's lowest-ID food stacks of every DT-08 food definition. The plant foods IT-08 and IT-09 are DT-08 foods (`content/config/food-wildlife.json` lines 6, 13, 55 and 60), and earlier deliveries put them in the stash.
  2. `Place` calls `RunStash.PlaceNewCarried`. Its `TopUp` first tops up *any* carried container-cell stack of that definition in ascending ID order, with no regard to cargo.
  3. `Received` then returns the ID of the stack whose quantity rose, and line 214 appends that ID to the activity's cargo.
- **Consequence:** The whole reserve stack (for example 3 reserve berries plus the gathered units) becomes cargo. At the stash, `RunCampPolicy.Deposit` deposits the whole stack. Each gathering trip therefore moves the gatherer's NPC reserve into the stash. The reserve comes back only if `Upkeep.Stock` runs while the gatherer is still at the stash and `RunCampSupplies.Calm` holds (5 s of rest, no recent flinch). Otherwise the gatherer goes back out with no reserve.
  - Players see stash food counts swing by the reserve amount on each delivery.
  - The gatherer's "reserve before cargo" meal rule (`RunCampSupplies.MealItem`) no longer separates personal food from delivered food.
  - No item is created or lost.
- **Rule or requirement:**
  - AC-26: "Deposit cargo while keeping personal equipment/reserves".
  - AC-19: NPCs keep up to 3 actual food items.
  - O-03.
  - The shared loot rule in `RunCampLoot.cs:141-146` / `MergeIntoCargo` (`:240-274`) merges only into cargo stacks, "never a personal stack". Gathering breaks that rule.
- **Confirmed or assumed:** Confirmed by reading the code; not executed. The Tier-1 gather fixture avoids this path on purpose: `Phase07GatherTests.Gatherer` (`tests/verification/Phase07GatherTests.cs:1005-1020`) gives the gatherer "the three-IT-10 food reserve that no plant yields". The production case, a reserve of the gathered food, has no test.
- **Suggested correction:** Make the gathering placement cargo-only, mirroring `RunCampLoot.MergeIntoCargo`:
  1. Top up only stacks whose ID is already in the activity's cargo, with the same definition and Condition.
  2. Otherwise mint a new stack into a free carried cell.

  Use the same rule in `RunCampDuty.Gather.Trip.Fits`. Add a Tier-1 case: an IT-08 reserve plus a berry plant. Assert that the reserve ID never enters `Cargo` and stays carried after delivery.

### 1B-IN-01: [P3] Restore does not cross-check a structure record against its Defense row, so a paid order can be stranded

- **File and line:** `src/godot-game/core/RunCampSites.cs:341-362` (`Validate`), together with `:457-474` (`ValidKind`), `:521-528` (`Accrue` guard), `:560-567` (`AccrueRepair` guard) and `RunCampDuty.Build.cs:225-233` (`StructureWork`).
- **Triggering conditions:** A snapshot whose structure record and Defense row disagree but still passes every current rule. The only record/row rule checked today is `STRUCTURE_DEFENSE` (IsWall agrees). Examples:
  - (a) `right.wall.1` with `CompletedTier 0`, `LastCompletedTier 0` and a Construction order with a WorkTotal, but no Defense row (or a completed one).
  - (b) A Repair order on a structure whose Defense row has `Maximum: null`.
  - (c) `CompletedTier 2` with a frame (`Completed: false`) Defense row.
- **Consequence:**
  - In (a), `Accrue` returns early because no living Defense exists. `Build.StructureWork` offers no task. The paid order never progresses or ends, and the one-order-per-site rule blocks any new purchase there.
  - In (b), `AccrueRepair` returns early forever, so the paid repair never closes.
  - In (c), the row reports Frame at tier 2. An upgrade bought there can reach its work total but never completes (`Accrue` line 537 requires `defense.Completed`).

  In each case the restored session keeps the money that was paid and the site stays unusable.
- **Rule or requirement:**
  - AC-46: malformed snapshots reject atomically with actionable diagnostics.
  - AC-43: paid flags, progress and full-health targets survive a coherent round trip.
  - O-04: strict v1 validation.
- **Confirmed or assumed:** Confirmed that the code accepts these states. Assumed reachable only through a corrupt or hand-edited snapshot: the host's own capture does not produce them. Saves and late join belong to later phases.
- **Suggested correction:** Add a configuration-independent `STRUCTURE_STATE` rule. Enumerate the legal (record, row) pairs:
  - Unbuilt: no row, CompletedTier 0, LastCompletedTier 0, no order or none.
  - Frame: living, not completed, Construction or Rebuild order.
  - Completed: living, completed, CompletedTier ≥ 1, Maximum present.
  - Destroyed: not living, CompletedTier 0, LastCompletedTier ≥ 1.

  Require a Maximum for any Repair order.

### 1B-IN-02: [P3] Activity stage validation bounds only Hunting and Hauling, so restored stages outside the defined ones change duty behavior

- **File and line:** `src/godot-game/core/RunCampPeople.cs:131` (`activity.Stage >= 0`) and `:257-262` (`PEOPLE_HAUL_STAGE` covers only Hunting ≤ 2 and Hauling ≤ 1). The stage-dependent readers are `RunCampDuty.Upkeep.cs:327` (`stash = Kind != CollectingEquipment || Stage == 0`), `:368-371` (`Meal` = RestockingFood Stage 1) and `:47-48`.
- **Triggering conditions:** A snapshot with `RestockingFood` at Stage 2 on an unassigned survivor, or `CollectingEquipment` at Stage 2 or more, or `Gathering` at Stage 5. The host only ever writes 0 or 1 for these kinds.
- **Consequence:**
  - A RestockingFood Stage 2 record is not a D-26 meal trip (`Meal` false) and is not `Waits`. At the stash, `Upkeep.Stock` runs a full `TopUp` (3 food plus arrows) for an unassigned survivor, contrary to D-26's "one food item at a time".
  - A CollectingEquipment Stage 2 record executes as an in-place plan in `Equip` without passing the 20 s `Open` gate once (AC-17).
  - Gathering at Stage 5 is silently rewritten on the next decision.
- **Rule or requirement:** O-04 (strict v1; restore never changes behavior through accepted malformed state), AC-46, D-26.
- **Confirmed or assumed:** Confirmed by reading the code; reachable only through a malformed snapshot.
- **Suggested correction:** Replace the Hunting/Hauling-only switch with a per-kind maximum stage. Hunting 2. Hauling, Gathering, RestockingFood and CollectingEquipment 1. Every other kind 0. Reject anything else under `PEOPLE_HAUL_STAGE` or a renamed `PEOPLE_STAGE`.

### 1B-IN-03: [P3] Duplicated duty helpers, one with a divergent fallback, weaken the single-authority pattern

- **File and line:**
  - **`StashX`** has three copies:
    - `RunCampDuty.Roles.cs:414-418` and `RunCampSupplies.cs:108-112`: these fall back to x 0 (the default struct `Anchor`) when the stash anchor is missing.
    - `RunCampDuty.Gather.cs:190-203`: this one falls back to `MainBuilding.X`.
  - **`AtStash`:** `RunCampDuty.Roles.cs:241-245` and `RunCampSupplies.cs:115-119`, plus inline copies at `RunCampDuty.Gather.cs:70-71` and `RunCampPolicy.cs:73-74`.
  - **Nearest living hostile:** `RunCampPolicy.cs:439-451` (`NearestHostile`) and `RunCampDuty.Roles.cs:328-340` (`Nearest`) are line-for-line identical.
  - **`Usable`:** `RunCampDuty.Roles.cs:357-360` and `RunCombatRefill.cs:240-243`.
  - **`Leased`:** private copies in `RunCampPolicy.cs:460`, `RunCampDuty.Roles.cs:445`, `RunCampDuty.Upkeep.cs:445` and `RunCampDuty.Build.cs:334`, and inline in `RunCampResources.Plants.cs:129-130` and `RunCampDuty.Hunt.cs:87-88`.
- **Triggering conditions:** Any future change to one copy, for example the stash anchor rule, the usable test or the defend-target choice.
- **Consequence:** No player-visible effect today, because the authored session always has the stash anchor. Gatherers and the other duties already disagree on where "the stash" is when the anchor is absent. Phase 7 has spent several fold-ups (K-04, K-06, K-17) removing exactly this kind of drift.
- **Rule or requirement:** O-07's "one essentials derivation" principle and C-08 single authority; R-63/R-83 qualitative cohesion (docs/code/review.md).
- **Confirmed or assumed:** Confirmed (code reading).
- **Suggested correction:** Keep one internal helper for each of these (`RunCampSupplies.StashX`/`AtStash`, `RunCombatRefill.Usable`, one `NearestHostile`, one `Leased` on `RunPopulation`) and call it everywhere. Pick a single fallback for a missing stash anchor.

### 1B-IN-04: [P3] Animal positions use origin-relative x while every other DT-09 position uses world x

- **File and line:**
  - Animals: `src/godot-game/core/RunCampResources.Wildlife.cs:260-263` stores DT-09 zone positions as `Animal.X`. `:72` (`Box`), `RunCampDuty.Hunt.cs:126-129` (`AnimalX`) and `RunCampResources.cs:121` treat `Animal.X` as relative to `world.Origin`. `RunCampResources.Wildlife.cs:190` compares it with `PositionSubunitsExact`.
  - Everything else: plants (`RunCampResources.Plants.cs:39`, `:138-141`), structures (`RunCampSites.cs:29-31`, `:235-236`), portals and clearings (`RunCampTerritory.cs:35`, `:40`, `:96-98`) store the same DT-09 `XSubunits` and compare it with world x (`RunCampSafety.ContactX` = Origin.X + position).
- **Triggering conditions:** An authored camp world whose `Origin.X` is not 0.
- **Consequence:** Today none. `RunWorld.Foundation` and every camp fixture use origin (0, 0). With a non-zero origin, animals would spawn, flee, take arrows and drop carcasses offset by `Origin.X` from their DT-09 zones, while plants and sites stayed put.
- **Rule or requirement:** C-07 (shared DT-09 map geometry); R-63.
- **Confirmed or assumed:** Confirmed inconsistency; the consequence is latent (assumed) until the origin can be non-zero.
- **Suggested correction:** Store animals in world x like the other DT-09 rows: drop the `Origin.X +` in `Box` and `AnimalX`, and compare with `ContactX` in `Flee`. Alternatively, document and pin `Origin.X == 0` for authored camps at session start.

### 1B-IN-05: [P3] The fixture's aim-height comment names the wrong file

- **File and line:** `src/godot-game/core/RunCombatFixture.Camp.cs:72` ("Half the 2 500-subunit contact height that RunProjections gives a defense for hostile arrows").
- **Triggering conditions:** A reader follows the comment.
- **Consequence:** The 2 500-subunit defense box is in `RunProjectiles.Trace` (`RunProjectiles.cs:211-213`), not RunProjections. If that box changes, nobody will think to update `StructureAimHeight`. DEBUG-only fixture code; no player impact.
- **Rule or requirement:** R-83 (accurate, useful names and comments).
- **Confirmed or assumed:** Confirmed.
- **Suggested correction:** Name `RunProjectiles.Trace`, or derive the aim height from a shared constant beside the defense box.

### Questions (not defect findings)

1. **AC-17 and in-place equipment changes.** `RunCampDuty.Upkeep.Equipment` (`RunCampDuty.Upkeep.cs:144-150`) and `Equip` (Stage 1, `:327-345`) rearrange gear the NPC already carries without any stash visit (07-15 interpretation, 07-15-SUMMARY.md:176). AC-17 says "NPC equipment changes require a safe physical stash visit". Is the 07-15 reading (the stash visit applies only to stash gear) accepted for Phase 7?
2. **Returning workers and corpse hauling.** An unassigned worker that is `Returning` to the fireside never considers hauling until it reaches the stash. `Build.Home` keeps the Returning record (`RunCampDuty.Build.cs:310-315`), and `Haul.Decide` claims only Idle, Hauling and Guarding (`RunCampDuty.Haul.cs:29-30`). AC-23 ranks corpse hauling above idle. It is still eventually honoured, from the stash. Is this delay intended?
3. **Zero-length steps.** `Haul.Decide` and `Hunt.Decide` explicitly decide nothing on a zero-length step. `Gather.Decide`, `Build.Decide`, `Roles.Decide` and the Upkeep hooks still decide on one, and `Gather.Trip.Deliver` deposits. Is the asymmetry intended?

### Checks actually run

- **Brief and authorities read:** the request JSON, `07-REVIEW.md` (brief, obligations, ledger), `docs/workflow/code-review.md`, `docs/code/review-checklist.md` and `docs/code/review.md`. Read selectively: 07-SPEC.md (R10, R13, R18, R22 and AC-04 to AC-46), the 07-15, 07-26 and 07-32 SUMMARY sections that name lane-B files, the 07-32 ceilings table and the TargetId convention table.
- **Diffs:** `git diff --stat c012a6c 7e314a6` over the lane. Full hunks for RunWorld, RunDamage, RunFood, RunInventory, RunInventoryRules, RunProjectiles, RunLocomotion and RunCombatFixture.
- **Full reads:** all 20 new lane-B files.
- **Cross-file reads (deep):**
  - FoundationSession `Step`, `AdvanceCamp`, `ActCamp` and `CreateFromResources`.
  - RunCamp `Advance`, `Validate` and `Reconcile`.
  - RunStash `PlaceNewCarried`/`TopUp`.
  - RunPopulation `Ordinary` and `EligibleForControl`.
  - RunCampClock `Segments`.
  - The RunProjections dispatch: the fixture triggers sit inside `#if DEBUG`, so K-09 holds for the core side.
  - RunInventoryRules `IsPileId` and `StableIdentity`.
  - RunTrajectoryContact (the survivor box).
  - RunSnapshotCodec, checked for extra stage, cargo and Defense validation (none found).
  - ReplayRandom `Draw` (non-negative).
  - Content: `content/config/jobs.json` (roles and equipment) and `food-wildlife.json` (plant and meat item refs).
- **Ordinal-comparison scan:** Grep over the lane's Run*/RunCamp* files for string ordering or `Contains` without an ordinal comparer. The only unordered keys are `long` item IDs, and every string set is built with `StringComparer.Ordinal`.
- **Ledger rows checked in lane B code:**
  - K-04: `MissingEssentials` and `StashSupplies` delegate to `RunCampDuty.Roles`.
  - K-06: `ClearingRows` uses `RunCampDuty.Build.Waiting`.
  - K-17: `ClearingWork` uses `RunCampTerritory.ReachSubunits`.
  - K-14: the 07-32 hunks are ORDER_CONTRIBUTORS ≤ 100 before the strict-ascending check; STRUCTURE_SITE via `Sited`; PEOPLE_ROLE limited to authored maps; capture-side `Cargo.Order()`; PLANT_STOCK/PLANT_HARVEST ceilings; `AdvanceGathering` capping restored progress at one per-item time; `Haul.Fetch` returning at the current threshold. Each matches its exposing method as described in 07-32-SUMMARY.md:146-152, and I found no defect in these hunks.
- **Not run:** no build, test, edge census or game run. The instruction "no build-write" rules out a build, and the Tier-1 DLL would need one. Every finding above comes from reading the code.

### Evidence limits

- This review supplies no rendered, LAN window, platform or human pass. The human qualitative components of docs/code/review.md stay Pending, and no merge is authorized.
- Findings are confirmed by reading the code at 7e314a6, not by executing it. 1B-WR-01 still needs an executing regression test to confirm its consequence.
- 1B-IN-01 and 1B-IN-02 are reachable only through malformed snapshots. 1B-IN-04 is latent while authored worlds keep origin (0, 0).
- Lane-A, C, D and E files were read only where lane-B code depends on them. No finding is made about those files.
- O-14 exclusions were respected: stale generated bindings, the nine owner-4 failures, analyzer-settled formatting and unrun rendered evidence.

### Round 1 — lane C1 (25 files, reviewer model claude-opus-5-5)

# Phase 7 round 1, lane C1

Scope: the 25 lane C1 paths of `.local/temp/phase07-review/round-1/request.json`, each read in full at 7e314a6 and diffed against c012a6c. Callers and callees outside the lane were followed where a finding depends on them: Core reach rules (RunCampSites, RunCampDuty.Build, RunCampPolicy, RunCampTerritory, RunProjections.Camp, RunCampActions.Economy), FoundationRoot, FoundationCampWindow.cs, FoundationCampWorld, FoundationViewInbox and FoundationCoordinator(.RunWire).

Obligations covered in this lane: O-02 (camp scope validation, digit-only quantity input), O-03 (sale, order, recruit and job terms are built only from the visible price and quantity), O-05 (FoundationCampProtocol exact-shape allowlists), O-06 (the K-22 ledger fix and the visual cue window), O-09 (copy, frame, E-key and close rules on the engine-free models, Food and Main partials, AU-26), O-12 (the `fixture-structure-attack` automation path stays inside `#if DEBUG`), and K-10, K-19, K-20 and K-22 as they touch this lane.

Reviewed and kept, not findings:
- K-22: `FoundationCampAudio.Ledger.Take` marks an event handled before the freshness test and skips it at `elapsed - at >= FreshMilliseconds` (FoundationCampAudio.cs:423). `FoundationCampCueState.Interrupts` treats `elapsed - item.At < CueMilliseconds` as fresh (FoundationCampCueState.cs:350). The two boundaries now agree at exactly 2000 ms. See 1C1-IN-02 for the remaining duplicated constant.
- K-20 and 07-27 finding 4: `FoundationCampSites.InReach` (FoundationCampSites.cs:143-164) widens only the guest's display list. Host acceptance still runs through `RunCampActions.*` reach checks. The `ahead` test compares camp-view and public-world revisions from the same session counter (FoundationViewInbox.ObservePublic compares them directly). On a consistent readback it is false, so host behavior is unchanged. O-02's limit holds.
- K-19: `SelectFood` queues `ui-confirm` (FoundationCampWindow.Food.cs:240). The hover half of AU-26 is still missing on these rows; see 1C1-IN-01.
- O-12: FoundationAutomation.cs:152-153 routes `fixture-structure-attack` inside the `#if DEBUG` block (lines 146-171). The camp action kinds route inside the DEBUG block at lines 180-198.
- Copy (D-23): no hard-coded English UI string appears in the lane's C# (grep for literal `Text =`/`TooltipText =` and capitalised phrases). The 165 `camp.*` rows exist in both en.json and expanded.json with identical placeholder names, types and plural shape. The bold copy of 07-UI-SPEC lines 96-175 matches en.json texts (only partial-sentence fragments did not match whole rows).

## Findings

### 1C1-WR-01: [P2] Main-building workers never take the Build or Repair work pose: WorkAction uses a fixed 3 u reach, but the host's main-building work reach is 4 u

- **File:** `src/godot-game/game/foundation/FoundationCampCueState.cs:28` (`ReachSubunits = 3000`), `:141-166` (`WorkAction`, Building and Repairing arms at `:157-159`). The consumer is `FoundationAppearance.Works` (FoundationAppearance.cs:96-116) → `FoundationActorArt.Apply`/`WorkSample`.
- **Trigger:** a main-building Upgrade or Repair order (or a Construction/Rebuild on main) with unassigned workers who walk in from more than 4 u away. Examples: a worker leaving another site, or one returning from gathering or hauling.
- **Mechanism (confirmed by code reading):**
  - The host gives the main building a work reach of `world.Settings.StashUnits * 1000` (RunCampSites.cs:141-148). StashUnits is `mainBuildingUnits: 4` (content/config/inventory.json:32). 07-20-PLAN/SUMMARY also state "4 u of main".
  - `RunCampDuty.Build.StructureWork` hands that reach to the policy (RunCampDuty.Build.cs:243-246).
  - `RunCampPolicy.Walk` stops the NPC as soon as `|offset| <= reachSubunits` (RunCampPolicy.cs:54-60). An NPC arriving from outside therefore stops just inside 4 u, in the band (4 u minus one step, 4 u].
  - It is counted as a contributor and accrues work there. `WorkAction` returns "Build"/"Repair" only within the hard-coded 3 u. Walls and towers match only because their map.json `interactionRadius` happens to be 3.
- **Consequence:** while the camp window shows main-building work progressing with workers listed, those workers stand in their idle or locomotion pose with no hammer. This breaks AN-12 ("left/right work poses … tool props") for the most common structure order (main-building upgrade or repair), and the Repair arm likewise. Clearing (`ClearingExtent`) and Gather (`PlantReach`) already read the authored reach. Only the structure arms use the constant.
- **Rule/requirement:** specs/0.1/assets-and-resources.md AN-12; O-09 (presentation matches committed state); the WorkAction summary says "within 3 u of the target site", which is wrong for Main.
- **Status:** the host reach, the policy stop point and the Godot threshold are confirmed in code. The visual result is inferred, because no rendered run has been done (07-31). Survivors that start inside 3 u, such as fireside idlers, do pose. This narrows but does not remove the defect.
- **Suggested correction:** give `WorkAction` the per-site reach the host uses. That is 4 u (`mainBuildingUnits`, available from the packaged inventory.json or carried in the Art catalog) for Kind "Main", and the map.json site `interactionRadius` for walls and towers (parse it in `Art.ReadMap` the way plants' `interactionRadius` already is). Add a Phase07WorldCueTests case with a Building survivor 3.5 u from the main building that expects "Build".

### 1C1-IN-01: [P3] AU-26 hover never plays on the Food rows (or on the other hand-built toggle buttons): only `ButtonAt` buttons wire `MouseEntered`

- **File:** `src/godot-game/game/foundation/FoundationCampWindow.Food.cs:82-90` (the `Food_<id>` rows are created with `new Button` and get only `Pressed += SelectFood`). Compare `FoundationCampLayout.ButtonAt` (FoundationCampLayout.cs:170-175), which adds `Confirm` and `Hover`.
- **Trigger:** pointer enters a Food row.
- **Consequence:** the Food rows play `ui-confirm` (the K-19 fix) but never `ui-hover`, while the steppers, Sell and order buttons in the same window hover. AU-26 must be "consistent throughout all new screens" (assets-and-resources.md:436), and 07-UI-SPEC says "AU-26 for tab and button interaction". The same underlying gap exists, outside this lane, on the People rows (FoundationCampWindow.People.cs:252), the camp tabs (FoundationCampWindow.cs:432-440) and the site-panel rows (FoundationSitePanel.cs:344). It contradicts the `Sounds` summary at FoundationCampWindow.cs:91-92 ("every ButtonAt press and mouse entry of the window, its tabs and the site panel").
- **Rule/requirement:** O-09 (AU-26 on every camp window control, including the Food and People rows); AU-26.
- **Status:** confirmed by code reading (no hover subscription exists on these buttons). That it is inaudible is inferred, since no listening claim is made.
- **Suggested correction:** add `row.MouseEntered += () => Sounds.Add(key: "ui-hover");` to the Food rows, or better, expose one `FoundationCampLayout.Sound(Button)` helper that wires Confirm and Hover and use it for every hand-built camp button (tabs, Food rows, People rows, site rows). A test can enumerate camp buttons and assert both subscriptions.

### 1C1-IN-02: [P3] The sound ledger and the visual cue still keep separate 2000 ms freshness constants, so the H-46 drift can recur

- **File:** `src/godot-game/game/foundation/FoundationCampAudio.cs:22` (`FreshMilliseconds = 2000`, used at `:423`) and `src/godot-game/game/foundation/FoundationCampCueState.cs:21` (`CueMilliseconds = 2000`, used at `:350`).
- **Trigger:** any future edit to one window and not the other.
- **Consequence:** O-06 requires the sound ledger and the visual cue to "share one freshness window". Today they agree by coincidence of two literals plus two independently written comparisons. K-22 (H-46) was exactly a disagreement between these two rules (`>` against `>=`). A one-sided change would again play a sound for an event whose cue is suppressed, or the reverse. Phase07ReviewTests pins both values at 2000 ms, so a test would catch a value change but not a deliberate re-tune that updates one test.
- **Rule/requirement:** O-06; K-22.
- **Status:** confirmed duplication; no current behavioral defect.
- **Suggested correction:** delete one constant and reference the other, for example `internal const long FreshMilliseconds = FoundationCampCueState.CueMilliseconds;`. Better, add one shared `IsFresh(elapsed, at)` predicate that both `Ledger.Take` and `Interrupts` call.

### 1C1-IN-03: [P3] `FoundationCampCueState.Art.Reset` has no caller; the Art presentation memory is never reset

- **File:** `src/godot-game/game/foundation/FoundationCampCueState.cs:1038-1045`.
- **Trigger:** none in production or tests. `grep` finds no call to `Art.Reset` in src/godot-game/game or src/godot-game/tests/verification. FoundationRoot.ReturnToMenu resets `_campAudio` and `_campCues` but disposes `_appearance` (and with it the cached Art) instead of resetting it.
- **Consequence:** dead internal API (R-34: every API necessary and minimal). Its summary implies a reset path ("Forgets falling clearings, moving animals and seen arrows") that does not exist. A reader may assume `_ordered`, `_animals` and the `_arrows` FIFO are session-scoped, like the cue state's and the ledger's session-ID resets. In fact they live as long as the FoundationAppearance. There is no player-visible defect today, because the appearance is recreated per run.
- **Rule/requirement:** docs/code/review.md R-34, R-63 (comments state actual invariants).
- **Status:** confirmed (no callers).
- **Suggested correction:** remove `Art.Reset`. Alternatively, call it from `FoundationAppearance.Project` when `readback.Roster.SessionId` changes, matching `FoundationCampCueState.Build`, and state the lifetime in the Art summary.

### Questions (not defect findings)

1. FoundationCampRoster.Order (FoundationCampRoster.cs:160-164) sorts labels with `StringComparer.InvariantCulture`. With the D-22 names, a camp with ten or more survivors lists "Survivor 1, Survivor 10, Survivor 11, Survivor 2 …" inside a group. UA-8 specifies invariant-culture name order, so this follows the text. Does the creator want ordinal-number order (numeric-aware compare, or ordering by People `Ordinal`) instead?
2. FoundationCampAudio.Ledger.Keys plays `complete-wood`/`complete-metal` for every non-clearing `OrderCompleted`, including a completed Repair. 07-UI-SPEC lists "AU-14 for order start and completion" without excluding repair. Confirm a repair completion is meant to sound like a tier completion.
3. FoundationCampInteraction.Resolve (FoundationCampInteraction.cs:415-425) clears the in-flight request without feedback when a newer sequence's feedback arrives first. On the Food tab, that also skips `Settle`, so `FoundationCampQuote.Sold()` is not called. The accepted sale's stock drop would then show as the clamp line. This needs an unrelated, newer run action to be resolved in the same readback before the sale's own result. Lane C2 or the creator should decide whether a guest can submit one while a camp request is in flight (for example from the Stash tab after switching tabs).

### Checks actually run

- `git diff c012a6c61a92c899384c9d49ddd3c6c96fdfa445 7e314a621ea02c014c9aa50fccc8f251c9c6ff7c -- <path>` (stat and content) for all 25 lane paths. Every new C# file was read in full at 7e314a6.
- `grep` traces:
  - callers of `Art.Reset`, `Falling`, `Animal`, `Released`, `Observe`/`ObserveWork`/`Interface`, `FreshMilliseconds`/`CueMilliseconds`;
  - DEBUG guards in FoundationAutomation.cs;
  - Core reach sources (`RunCampSites.ReachSubunits`, `RunCampPolicy.Walk`, `RunCampDuty.Build.StructureWork`, `RunCampTerritory.ReachSubunits`, `mainBuildingUnits`, map.json `interactionRadius`/`extent`);
  - `RunProjections.Camp.CampView` row shapes and `RunCampActions.Economy.AtMainBuilding`;
  - camp-scope publication in FoundationCoordinator.RunWire.cs and FoundationViewInbox.cs;
  - hover/confirm wiring across FoundationCampWindow*.cs and FoundationSitePanel.cs.
- `node -e` cross-checks (read-only):
  - en.json and expanded.json `camp.*` rows: count 165 = 165, same placeholder names and types, same plural shape;
  - every `Text(id:)` in FoundationCamp*.cs names an existing placeholder-free row;
  - `Format(id:)` calls checked against the declared placeholders (the regex flagged only multi-line and variable-argument calls, which were then checked by hand and match);
  - 07-UI-SPEC copy-contract bold strings compared with en.json texts.
- No build, test or game run was executed. Building writes bin/obj, which this lane is not allowed to write. The candidate gates cited in the request (`check.cjs --pr` cbbcebd7, phase06/phase07 headless groups, `edge-check.cjs 7`) were not re-run here.

### Evidence limits

- This is static review only. No rendered, LAN-window, platform, audio-listening or human pass was supplied or performed. 1C1-WR-01's on-screen consequence and 1C1-IN-01's audible consequence are inferred from code, not observed.
- pack-index.json, compatibility.json, delivery.json and text-data.json digest/byte bindings were not verified against the content bytes (O-14: 07-30 regenerates them).
- The human qualitative components of docs/code/review.md stay Pending. This AI review does not grant them and authorizes no merge.

### Round 1 — lane C2 (25 files, reviewer model claude-opus-5-5)

# Phase 7 round 1, lane C2

Scope: the 25 lane C2 paths of `.local/temp/phase07-review/round-1/request.json`. Each was diffed against c012a6c, and the four new C# files (FoundationCampWindow.cs, FoundationCampWindow.People.cs, FoundationCampWorld.cs, FoundationSitePanel.cs) were read in full at 7e314a6. Where a conclusion depended on code outside the lane, I followed it:
- engine-free models: FoundationCampInteraction (Observe, Decide, DecideSite, NeedsRequest, Accepts, Track, Resolve), FoundationCampLayout, FoundationCampAudio.Requests and the ui-identity.json status glyph table;
- coordinator paths: FoundationCoordinator.GuestPublication (action-result handling), FoundationCoordinator.Lifetime, FoundationWorldInput (HandleKey, HandleWorkspace);
- Core entry points: FoundationSession.ReadRunViews, RunProjections.Private, WithCamp and CampView.

Obligations covered in this lane:
- O-01 (Godot reaches Core only through SubmitRunAction, ReadRunRender, RequestRunCamp and RequestRunWindows/ReadRunViews);
- O-02 (camp-view input, spectator denial, camp scope sent only to its requester, (Kind, TargetId) identity);
- O-05 (protocol v3, public world collections and multipart limits);
- O-09 (window frame, header, tabs, input order, Escape steps, HUD clock, UA-1/D-21 Open inventory reason, E priority, site panel);
- O-12 (K-10 FoundationDrawObserver change);
- K-19 (People rows confirm sound).

Reviewed and kept, not findings:
- **O-01.** FoundationCampWindow submits only through `FoundationCoordinator.SubmitRunAction` (FoundationCampWindow.cs:509) and requests the scope only through `RequestRunCamp` (:173). No `KingdomZombies.Core` type is referenced in the lane's new C#. `ReadLocalRunViews` (FoundationCoordinator.RunWire.cs:215-224) is the old `ReadBoundRunViews(sender: 0, …)` call with only `includeCamp` added, so it is behaviorally identical.
- **O-02, guest input.** `ChangeCampView` (RunWire.cs:344-363) accepts exactly `{ "Open": true|false }`. It runs only after `MatchesActionControl` (RunWire.cs:421-427), which requires the frame's Epoch and Survivor to equal the bound control. A spectator's generation 0 therefore stores `CampEpoch = 0`, and `PublishPeerRunViews` includes the camp scope only for `CampEpoch > 0 && CampEpoch == fence.epoch` (RunWire.cs:578-583). The scope travels only to its own sender. Stash money and food stock are gated on `atMain` in Core (RunProjections.Camp.cs:133-145). `FoundationViewInbox.Identity` keys camp rows by `Kind|TargetId` (FoundationViewInbox.cs:317-321).
- **O-02, scope lifetime.** A death or respawn drops the guest scope, and no stale rows survive: `CampEpoch` resets when the fence epoch changes (RunWire.cs:578), and the guest inbox clears `camp` on every generation reset (FoundationViewInbox.cs:91, 126, 195).
- **O-05.** `FoundationProtocol.Version` is 3, and `ValidateWorld`/the public header now require `Clock` and the seven camp collections by exact shape (FoundationProtocol.cs:44-58, 576-577). Every camp collection row carries `Id` (FoundationCampProtocol.cs:20-31), so the WIRE_PUBLIC_ID uniqueness loop is well defined. FoundationPublicWorld encodes the same collection list inside the delivered MaximumParts/MaximumRows bounds.
- **O-09, frame and input order.**
  - The window wraps the delivered workspace in the single IWorkspace slot (FoundationRoot.cs:37, 90).
  - E/I/Escape keys skip the router while a LineEdit is editing (FoundationWorldInput.cs:212-216).
  - Escape on non-Stash tabs leaves the editing field before closing (FoundationCampWindow.cs:324-345).
  - The site route is decided before the window route (FoundationCampWindow.cs:31-46). Together with `DecideSite` opening only when `AtMainBuilding` is false, this gives main building, then site, then Phase 6 nearby, as UA-3 requires.
  - Bag windows and item menus clamp to `StashLimit` = (24, 160, 1232, 480) (FoundationInventoryInteraction.cs:345-371, FoundationInventoryWorkspace.Layout.cs:108), and `Close()` clears `Limit`.
  - The moved layout helpers in FoundationInventoryWorkspace.Layout.cs are byte-for-byte the same logic as FoundationCampLayout's Bounds, Surface, Put, Flow, Caption, ScrollFlow, ButtonAt, LabelAt and Retire.
- **O-09, HUD.**
  - The Open inventory tooltip and accessibility description take `_camp.CaptureReason` only while browsing (FoundationHud.Live.cs:281-284).
  - The clock sits at (636, 8, 290, 24) and the hint at y 36.
  - The warning applies only to daylight with 0 < remaining <= 30 000 ms (FoundationHudState.cs:386).
  - The `!` glyph is the packaged UI-04 `status.warning` text glyph: ui-identity.json `glyph: 8` maps to `!` in the hub's glyph table (inspection/IdentityKit.cs:335).
- **K-19.** `SelectSurvivor` queues `ui-confirm` (FoundationCampWindow.People.cs:361). The missing AU-26 hover on the People rows, the camp tabs (FoundationCampWindow.cs:432-440) and the site-panel order buttons (FoundationSitePanel.cs:344-353) is the same underlying defect as **1C1-IN-01**, which already names these lane C2 call sites. It is not raised again here, per the one-finding-per-defect rule.
- **K-10 / O-12.** The FoundationDrawObserver change adds three layer names to the traversal roots and one read of `control.TooltipText` (FoundationDrawObserver.cs:205-206, 234). It is read-only and limited to observation.
- **Camera and travel limit.** `CameraLimitPixels` = 320 000 × 16 / 1000 − 640 = 4 480, computed in integer arithmetic before conversion. The camera range ±4 480 plus the 640 px half viewport exactly spans the new ±5 120 px ground in FoundationWorld.tscn. The native regression edge cases moved to ±TravelLimitSubunits, and markers are clamped by `FoundationPresentation.MarkerOffset`.
- **TXT-01 tooling.**
  - `CAMP_COPY` in text-data.cjs equals the shipped en.json `camp.*` rows: 165 ids, none missing, none different, none extra.
  - Every placeholder used has a `TYPES` entry.
  - The `required-cases.json` module digests equal the current files: `73782f7b…` = sha256 of cases/text-data.cjs, and `10e3e155…` = sha256 of check.cjs.

## Findings

### 1C2-IN-01: [P3] A guest camp request in flight is silently dropped when the Stash tab's automatic `select` result lands in the same readback; the window lets the guest switch to Stash while a camp request is in flight

- **File:**
  - `src/godot-game/game/foundation/FoundationCampWindow.cs:294-321` (`SelectTab` reopens the Stash workspace without consulting `_model.InFlight`);
  - `src/godot-game/game/foundation/FoundationInventoryWorkspace.cs:121-136, 287-303` (`OpenCamp` → `SelectStash` immediately sends a `select` run action, and `RefreshWindows` may send a `workspace` action);
  - interacting with `FoundationCampInteraction.Resolve` (FoundationCampInteraction.cs:415-425; lane C1) and the guest's single-slot `RunActionFeedback` (FoundationCoordinator.GuestPublication.cs:146-149).
- **Trigger:** a guest presses a priced camp button, for example **Sell** on Food sales, a job, a recruit or a Main building order. Before that result is shown, the guest clicks the **Stash** tab. The tab's `select` (sequence N+1) and the camp request (sequence N) results are then applied in the same guest frame. For example, the host processed both in one tick after a host hitch, or ENet delivered them together.
- **Mechanism (code-confirmed):**
  - `RunActionFeedback` keeps only the newest sequence (GuestPublication.cs:146-149).
  - `Resolve` treats any feedback with `sequence > InFlight.Sequence` as "superseded" and clears the request with no outcome (FoundationCampInteraction.cs:415-425).
  - So `Settle`/`Reject` (FoundationCampWindow.cs:524-531, 571-578) never run for the camp request.
  - `Accepts` gates only further camp submissions. Tab selection, and the Phase 6 workspace actions it triggers, are not gated.
- **Consequence:** for a stale-quote or other rejected request, the D-14 explanation ("show the current values and explain the rejection") and the AU-25 `rejected` cue are lost. For an accepted sale, `FoundationCampQuote.Sold()` is skipped, so the next Food view shows the clamp line ("Stash stock changed to N. Quantity reduced to N.") for a sale that succeeded. No money or item is affected, because the host stays authoritative. This also answers lane C1 Question 3: yes, the lane C2 wiring lets a guest submit another run action while a camp request is in flight.
- **Rule/requirement:** D-14; 07-UI-SPEC "Transactions, pending and live updates" (rejections stay in the panel's feedback line); AU-25; O-09.
- **Status:** the code path is confirmed by reading. The same-frame arrival is **assumed**: it needs two results applied between two `Observe` calls, which is rare at human click spacing on a LAN. No LAN window run was performed.
- **Suggested correction:** either keep the camp request's own result rather than relying on the latest feedback slot (for example, have the coordinator record per-sequence results for camp action kinds, or have `Resolve` look up `submission.Sequence` in a small result map), or defer `SelectTab`'s tab change while `_model.InFlight` is set. A Phase07CampTabTests case can feed a readback whose feedback is `N+1` while `N` is in flight and assert that the camp outcome is still reported.

### 1C2-IN-02: [P3] `RequestRunCamp(open: false)` and the guest `camp-view` close/revoke path have no production caller, and the summary names a caller that does not exist

- **File:** `src/godot-game/game/foundation/FoundationCoordinator.RunWire.cs:159-178` (`RequestRunCamp`, whose summary says "the camp window and the site panel call it") and `:359-362` (`ChangeCampView` close branch with `RevokeRunView(scope: "camp")`).
- **Trigger:** none in production. The only production call is `FoundationCampWindow.Observe` → `RequestRunCamp(open: true)` (FoundationCampWindow.cs:172-176). FoundationSitePanel never calls it. `open: false` appears only in Phase07CampWireTests.cs:461 and :511.
- **Consequence:**
  - The camp scope, once requested, is published to the guest for the whole living epoch every ~100 ms, whether or not any camp surface is open. That is a deliberate design: the site reach list and hint need it.
  - The documented open/close lifecycle and the guest revoke branch are therefore test-only protocol surface.
  - A reader trusting the summary would expect closing the window or panel to stop the scope, and would also expect FoundationSitePanel to be a second requester. It is not, which contradicts FoundationCampWindow's own "single requester" summary (FoundationCampWindow.cs:16).
- **Rule/requirement:** docs/code/review.md R-34 (every API necessary and minimal) and R-63/R-83 (comments describe actual behavior).
- **Status:** confirmed by grep (`RequestRunCamp(` callers).
- **Suggested correction:**
  - Correct the summary to "FoundationCampWindow keeps the request open for each living epoch; the site panel reads the same scope". Either remove the `open: false` branch with its guest revoke and the two test uses, or document that it is kept only for the protocol's revoke contract.
  - If the scope is meant to stop when no surface needs it, call `RequestRunCamp(open: false)` from `Release`.

### Questions (not defect findings)

1. 07-UI-SPEC line 187 says "Death or loss of main-building access closes the window **and shows the access-closed copy** in the HUD notice slot". FoundationCampWindow.Observe and FoundationCampInteraction.Observe close **silently** on death (an epoch change gives `Closing.Silent`, FoundationCampWindow.cs:178-181). D-05 and 07-SPEC line 13 require only that death close the window. The `camp.access.main` copy ("Main building out of reach. Move closer …") would read oddly after death. Is the silent close on death the intended reading?
2. Inside the camp window, the Stash tab's delivered workspace controls are created through a `FoundationCampLayout` built without sound requests (FoundationInventoryWorkspace.cs:64; compare FoundationCampWindow.cs:85). These are the NearbyTarget, pager, transfer and bag buttons, and they play no AU-26 hover or confirm, while every other tab's ButtonAt controls do. These are Phase 6 controls, but O-09 says "AU-26 plays on every camp window control". Should AU-26 extend to the Stash tab content, for example by passing the window's `Sounds` to the workspace layout while in camp mode?
3. Before the current epoch's camp scope first arrives (≤ one publish after a respawn at the fire), `Current` is null. **E** at the main building then follows `Route.Delegate` and opens the Phase 6 nearby workspace (normally on the stash) instead of the camp window (FoundationCampInteraction.Decide; FoundationCampWindow.cs:46-64). Is this transient acceptable, or should E be consumed while the scope is pending?

### Checks actually run

- `git diff --stat` and `git diff c012a6c61a92c899384c9d49ddd3c6c96fdfa445 7e314a621ea02c014c9aa50fccc8f251c9c6ff7c -- <path>` for all 25 lane paths. Full reads of FoundationCampWindow.cs, FoundationCampWindow.People.cs, FoundationCampWorld.cs and FoundationSitePanel.cs at 7e314a6.
- `grep`/Read traces:
  - callers of `RequestRunCamp`, `NeedsRequest`, `CampEpoch` and `_localCamp`;
  - `RunActionFeedback` writers;
  - `MatchesActionControl`, `PublishPeerRunViews` and `RevokeChangedItemViews`;
  - `MouseEntered`/`ui-hover` wiring;
  - `ButtonAt` against hand-built `new Button` in FoundationCampWindow*.cs and FoundationSitePanel.cs;
  - Core `WithCamp`/`CampView` stash gating;
  - `RunWorld.Origin` initialisation (default 0, so `Scene.Local(0)` anchoring is consistent);
  - `RunPopulation.SurvivorId` format (`survivor-NN`, valid in node names);
  - FoundationWorldInput key routing;
  - ui-identity.json `statuses` and IdentityKit's glyph table.
- `sha256sum` of src/godot-game/tools/asset-pipeline/cases/*.cjs and *.cjs against the changed `moduleSha256` values in required-cases.json: both changed digests match current files.
- `node -e` (read-only):
  - `CAMP_COPY` compared with en.json `camp.*` rows (165/165, 0 missing, 0 different, 0 extra);
  - all camp placeholders listed and checked against `TYPES`;
  - `{count}`-bearing camp strings listed to judge the identity plural forms (all number-neutral).
- No build, test or game run was executed. Building writes bin/obj, which this lane may not write. The request's candidate gates (`check.cjs --pr` cbbcebd7, phase06/phase07 headless groups, `edge-check.cjs 7`, `node --test` 306/306) were not re-run here.

### Evidence limits

- This is static review only. No rendered, LAN-window, platform, audio-listening or human pass was supplied or performed. The UI layout, focus order, capture-layer behavior over the HUD action row and every sound claim are inferred from code, not observed (rendered evidence is 07-31).
- The FoundationNativeRegression edge-marker and camera-recovery checks were read, not run.
- Stale generated bindings (pack-index and other digests regenerated by 07-30) were not judged (O-14). Only the two required-cases.json module digests were checked.
- The human qualitative components of docs/code/review.md stay Pending. This AI review grants none of them and authorizes no merge.

### Adjudication

None: round 1, and lane C2's `adjudicate` list is empty.

### Round 1 — lane D1 (21 files, reviewer model claude-opus-5-5)

# Phase 7 round 1, lane D1: code review

**Scope.** The 21 lane-D1 files of request.json, all new in `git diff c012a6c..7e314a6`. They were reviewed against 07-REVIEW.md (O-01 to O-14, with O-11 and the K-08, K-14 and K-22 move rows as the main lens), 07-SPEC edges, 07-CONTEXT D-27 and the 07-26 and 07-32 move records. Helpers in other classes were followed where a D1 method depends on them (Phase07PaymentTests.Carried, FoundationCoordinator.RunWire/GuestPublication feedback, RunCampActions.Economy, jobs.json).

**Assessment.** No finding is P0 or P1, and no production defect was found through these tests. The defects are in the tests themselves:

- one edge's stated coverage is false (E160);
- one E164 race can pass without the guest ever getting an answer;
- an E164 claim is never exercised;
- one wall-clock assertion gates Tier 1;
- some assertions cannot fail.

The K-08, K-14 and K-22 moves in this lane match their owning plans' truths. Notes are under "Ledger rows reviewed in this lane".

## Warnings

### 1D1-WR-01: [P2] E160's "supplementary-plane" spelling is the ASCII text `U0001F600`, so no supplementary-plane ID is ever tested

- **File:** `src/godot-game/tests/verification/Phase07CoherenceTests.cs:1400` (`Spellings`), used by E160 at lines 270-274 (snapshot) and 1355-1387 (`Actions`: camp-build and camp-sell).
- **Trigger:** `Spellings` returns `real + "U0001F600"`. The literal has no backslash. The bytes were checked with `od -c`: `"   U   0   0   0   1   F   6   0   0   "`. The fifth spelling is therefore `left.wall.1U0001F600`, `left.wall.3U0001F600` or `IT-08U0001F600`, a plain ASCII suffix. Line 1415 of the same file writes `\U0001F600` correctly.
- **Consequence:** E160 claims that "supplementary-plane variants never match a real ID, in a snapshot (reject) or in a camp action" (method summary, lines 251-253). Its resolved behaviour (07-SPEC E160, AC-45/46) is checked for only four of the five variants. 07-32-SUMMARY "E160 action statuses" records "appended U+1F600 … NotEligible ×5", but that input never reached the session. A host that accepted or crashed on a non-BMP character in a camp ID or a camp-build/camp-sell request would pass this method. This also weakens O-02 evidence: ordinal IDs that reject Unicode variants.
- **Related weakness (same method):** the three encoding cases (lines 263-268) and the spelling cases discard the error string (`_ = Rejects(...)`). Every encoding case inserts its bytes inside `"Id":"left.wall.1"`. A lenient decoder (for example U+FFFD replacement) would still be rejected later by STRUCTURE_SITE, so the method cannot tell "invalid UTF-8 rejects" from "ID mismatch rejects".
- **Rule:** O-11 (each edge method asserts its edge's resolved behaviour), O-02, K-14 (E160 is an exposing method of STRUCTURE_SITE).
- **Status:** the literal defect is confirmed. How production behaves with a real U+1F600 is assumed, and this lane did not run it.
- **Fix:**

  ```csharp
  (char)(first + 0xFEE0) + real[1..], real + "\U0001F600",
  ```

  Pin the diagnostics:
  - for the encoding cases, `Rejects(...).ShouldStartWith("RUN_SNAPSHOT_DOCUMENT")` or the JSON-decode diagnostic the session actually reports;
  - for the snapshot spellings, `RUN_SNAPSHOT_CAMP_STRUCTURE_SITE` or the ValidId problem.

  Then re-run E160 and correct 07-32-SUMMARY's evidence if the statuses change.

### 1D1-WR-02: [P2] E164 `Contest` reads a stale `RunActionFeedback`, so the camp-clear race passes even if the host never answers the guest

- **File:** `src/godot-game/tests/verification/Phase07ConvergenceTests.cs:390-394` (`Contest`), reached from E164 lines 83-87.
- **Trigger:** `Contest` discards the `(sequence, status)` that `guest.SubmitRunAction` returns. It then asserts only `guest.RunActionFeedback.status == loser`. A guest submit does not reset `RunActionFeedback` (FoundationCoordinator.RunWire.cs:46-58). The field changes only when an `action-result` arrives (FoundationCoordinator.GuestPublication.cs:145-151). The camp-build race leaves `(seq, "camp-build", "OrderInProgress", false)` in the field. The camp-clear race expects the same status `"OrderInProgress"`.
- **Consequence:** the guest's camp-clear might be dropped, never answered, or answered with any status that fails the `CurrentReceipt` filter. The stale camp-build feedback would still satisfy the assertion. The E164 claim that "the loser gets its specific status" is then unproven for camp-clear. The host-money and guest-money checks still pass, because a dropped request charges nothing. In a LAN session, a guest whose camp-clear is silently lost would see no feedback, and this test would not catch it.
- **Rule:** O-11, O-03 (a rejected request answers once with its status), AC-07.
- **Status:** confirmed by reading the code. It cannot fail today only because the host does answer.
- **Fix:**

  ```csharp
  (long sequence, _) = guest.SubmitRunAction(kind: kind, request: request).ShouldNotBeNull();
  ...
  room.Exchange(sender: 2, guest: guest);
  guest.RunActionFeedback.ShouldBe(expected: (sequence, kind, loser, false), customMessage: kind);
  ```

  `Lost` at line 452 should use the same form.

### 1D1-WR-03: [P2] E164's "race exchange across dawn" contains no race

- **File:** `src/godot-game/tests/verification/Phase07ConvergenceTests.cs:85` and `Dawn` at lines 416-433. The method summary is at lines 58-63.
- **Trigger:** `Dawn` steps the host to 899 500 ms and syncs. It then runs one 1 000 ms `room.Exchange` across 900 000 ms with no pending guest or host submission. Only after that does it check `Processed` and the single Dawn event.
- **Consequence:** the 07-32 plan truth for E164 says "A race exchange that crosses the 900 000 ms dawn processes each dawn event once". The method summary repeats it ("a race exchange across dawn processes each dawn event once"). What actually runs is a plain dawn Step, which E001 and E003 already cover. The interaction under test is untested: a contested purchase committed in the same host frame as dawn processing, where dawn refill, wildlife and NPC decisions run next to a camp command. A double dawn or a double charge in that frame would pass.
- **Rule:** O-11, O-06 (each dawn event runs once), R25 and AC-07.
- **Status:** confirmed.
- **Fix:** step to 899 500 ms and fund both participants. Have the guest submit the contested action, for example the camp-clear race or a recruit for a freed fireside place. Have the host submit locally, then run the single 1 000 ms exchange that crosses 900 000. Assert:
  - one commit and one charge;
  - the loser's exact feedback (see 1D1-WR-02);
  - `Processed` holds the six `dawn.2.*` IDs exactly once;
  - exactly one Dawn event.

### 1D1-WR-04: [P2] A wall-clock budget (`Stopwatch` median ≤ 16 ms) gates the Tier-1 and `--pr` selection

- **File:** `src/godot-game/tests/verification/Phase07ConvergenceTests.cs:96-121` (assertion at line 120) and `Frame` at lines 460-471.
- **Trigger:** `Convergence_HundredSurvivorScope_FitsFrameBudget` is in a `[Trait("Tier", "1")]` class. basic.pure runs it (basic.cjs:149, `--filter-trait Tier=1`) with xUnit's default parallel collections, and no parallelism limit exists in the project. The method times 36 real host readbacks and roster rebuilds and fails when the median exceeds 16 ms.
- **Consequence:** the outcome depends on machine speed and on load from the other Tier-1 classes running at the same time, for example the 100-survivor Coherence populations. Evidence of variance on one machine:
  - this lane's isolated class run measured `median_ms=3.409`;
  - 07-32's full parallel run measured 7.588 ms.

  Load alone gave a 2.2× spread. A slower Linux VM (the platform rule), a Debug build on a loaded runner, or Phase 11 hosted runners can push this over 16 ms and fail `--pr` with no product change. The pass is also not a meaningful C-10 proof: it is a Debug, in-process, non-engine timing, not a frame of the game.
- **Rule:** docs/workflow/verification.md and local-testing.md (deterministic Tier-1 selection; evidence limits), C-10, and the review checklist on reproducible proofs. The tests' banned-symbol list allows Stopwatch, so no analyzer flags this.
- **Status:** the flake is assumed, not observed. The variance is confirmed.
- **Fix:** keep the size checks (rows ≤ MaximumViewRows, parts ≤ MaximumViewParts) in Tier 1. Move the timing to a separately traited measurement case outside the Tier-1 gate that only logs `C10_SCOPE`, or to a rendered/perf row, and keep the recorded measurement in the SUMMARY. If it must stay in Tier 1, put it in a non-parallel collection and justify the margin in the plan.

## Info

### 1D1-IN-01: [P3] Tautological Sites-row assertions compare a row with itself

- **Files:** `src/godot-game/tests/verification/Phase07OrderTests.cs:208-209` (E123) and `src/godot-game/tests/verification/Phase07ClearingTests.cs:603-604` (E109). The same copied line is in lane D2 at Phase07RebuildTests.cs:398, Phase07RepairTests.cs:748 and Phase07UpgradeTests.cs:333. A token scan found these five and no others in Phase07*.
- **Trigger:** `Row(session, id).GetRawText().ShouldBe(expected: Row(session, id).GetRawText())` reads the same public row twice from the same publication.
- **Consequence:** the assertion cannot fail. Its only effect is the `Single` lookup inside `Row`. The race methods look as if they check a converged public row (presumably the published row against a restored twin or a peer projection), but nothing of the kind is checked.
- **Rule:** O-11.
- **Status:** confirmed.
- **Fix:** compare against an independent read. Options are `Phase07OrderTests.RoundTrip` and then the row, a twin session's row, or a guest projection. Otherwise delete the line. Apply the same fix to the D2 copies, owned by lane D2.

### 1D1-IN-02: [P3] E145 and E152 thread races collect `orders` but assert nothing about them

- **Files:** `src/godot-game/tests/verification/Phase07GuardTests.cs:517-556` (line 556) and `src/godot-game/tests/verification/Phase07AttachmentTests.cs:301-343` (line 342).
- **Trigger:** each round adds a bool to `orders` that records which host order won the `Task.Run` race. The only check is `orders.ShouldNotBeEmpty()`, which is true after any round.
- **Consequence:** the edges claim that both host orders converge ("commit in one host order and resolve once"; "converges on no attachments"). Thread scheduling decides which orders run, and usually the same order wins all six rounds. The losing order may never execute, and the vacuous `orders` check gives a misleading impression that both were covered.
- **Rule:** O-11.
- **Status:** confirmed that the assertion is vacuous. Coverage of only one order is likely but was not measured.
- **Fix:** keep the threaded smoke test. Add two deterministic sequences without threads: attack then Step, and Step then attack. Run the same post-conditions on each, and either drop `orders` or assert `orders.Count == 2` over the deterministic pair.

### 1D1-IN-03: [P3] E164 `Lost`: the no-charge assertions cannot fail

- **File:** `src/godot-game/tests/verification/Phase07ConvergenceTests.cs:439-457`.
- **Trigger:** the guest submits `camp-recruit` at `Price = 13`, but the DT-07 recruitment price is 12 (jobs.json:36). A living survivor's request would therefore be `StaleQuote` and never charged. The last check, `sum(IT-01 in host.Inventory) >= money`, compares the money total of every holder, including the host's own purse, against the guest's carried money. A charge of 13 could not break it.
- **Consequence:** the "AccessLost without charge" half of E164 rests on the status alone. If the death check moved after the charge, the test would still pass whenever the quote is stale.
- **Rule:** O-03, O-11.
- **Status:** confirmed.
- **Fix:** fund and submit at the current price, 12, with a free fireside place. The recruit then really would commit without the death. Assert that the dead survivor's money stacks (now on the corpse) and the total IT-01 quantity are exactly unchanged, and that no Payment event was added.

### 1D1-IN-04: [P3] `RejectEdit` never checks the diagnostic, so the K-08 move record's "still reject with CLOCK_PROCESSED" is not proven

- **Files:** `src/godot-game/tests/verification/Phase07CampSeamTests.cs:792-803` (`RejectEdit`), used by `CampSeam_MalformedSites_RejectAtomically` (324-360, the moved Processed edits at 336-339), `CampSeam_MalformedPeopleAndResources_RejectAtomically` (461-498) and E151's forged arrow sources (Phase07AttachmentTests.cs:289-293).
- **Trigger:** `RejectEdit` asserts only `false`, a non-empty error and an unchanged publication. 07-26-SUMMARY's move record says the two reworked Processed edits "both still reject with CLOCK_PROCESSED", but the method would equally pass if a different rule rejected them.
- **Consequence:** these methods cannot catch a regression that removes the intended rule while another rule happens to reject the same edit. The rules that get removed or narrowed this way are the kind 07-26 and 07-32 tightened (CLOCK_PROCESSED_ID, PEOPLE_ROLE and similar). The K-08 claim stays documentation only.
- **Rule:** O-04 (section-local validation), K-08.
- **Status:** confirmed. No current mis-attribution was found. The ANIMAL day check, for example, still runs before WILDLIFE_ID (RunCampResources.cs:108-113 against 230-231).
- **Fix:** give each edit its expected problem and use the existing `RejectFor` (lines 1068-1079), which pins `RUN_SNAPSHOT_CAMP_<problem>`. Start with the moved Processed edits.

## Questions (not defect findings)

1. **D-27 and three-participant Tier-1 methods.**
   - `Phase07_E004_PeersConvergeOnOneHostClock` (Phase07ClockTests.cs:216-232) joins guests 2 and 3.
   - Phase07CampWireTests `OpenGuestCamp` (line 594) joins guest 3 as the non-requesting peer for `CampScope_GuestRequest_ConvergesWithHostProjection`, `CampScope_GuestClose_RevokesStaleScope` and `CampScope_DeathOrForgedRequest_GivesNothing`.

   D-27 says "Phase 7 tests two players only (host plus one guest)". 07-32 reduced its own methods and proved the non-requesting half sequentially on the one guest. K-21 reduced only the scenario rows. Should these methods drop to one guest, or be recorded as keeping three-participant coverage with no Phase 7 credit? E004's claim does not need the third peer.
2. **`Convergence_RosterTargets_ResolveEveryActivity`** (Phase07ConvergenceTests.cs:146-147) claims that "the target-bearing kinds" resolve, but it requires only Gathering, Building and Guarding in `seen`. Repairing is target-bearing (07-18 TargetId table) and was observed in this lane's run (`ROSTER_SEEN …Repairing…`), but no assertion requires it. Should `seen` be required to contain Repairing?
3. **`Coherence_LayoutOrIntervalChange_RejectsWhole`** accepts either outcome for the moved zone center (lines 469-470, `?? "restores whole"`). The summary admits this ("restores whole or rejects whole"). Is the case meant as a Phase 9 record only, with no Phase 7 assertion?

## Ledger rows reviewed in this lane

- **K-08 (07-26 move record; CampSeam, CampWire).** Every moved seed and assertion keeps its owning plan's claim:
  - SeedSites `dawn.1.advance-day` and its assertion (07-09 E166 subset form);
  - the MalformedSites Processed pair, still a duplicate and a misordering;
  - SeedPeople's six DT-09 plants at PlantDay 1 with left.berry.1 at Stock 3;
  - the canonical deer `left.wildlife.1.d1.deer.1` in zone `left.wildlife.1`;
  - slot `left.tower.1.guard-0`;
  - CampWire's shared seeds and raw rows;
  - the 600-rabbit large world with `parts > 1` kept.

  The 07-26 null `PhaseEndsAt` case is now in `RejectEveryCampMember` and in `CampSeam_PhaseEndNotAfterElapsed_RejectsAtomically`, with both halves pinned by code. The one weakness is 1D1-IN-04 (the move record's diagnostic claim is not asserted).
- **K-14 (07-32; Coherence, Convergence, Gather).** Each fix-only hunk has a method that fails without it:
  - ORDER_CONTRIBUTORS: E157 and RestoreCeilings (100 copies reject as ORDER, 101 as ORDER_CONTRIBUTORS);
  - ascending Contributors and cargo capture order: E161's KEPT_ORDER guard;
  - STRUCTURE_SITE: E160 and E163 malformed 7;
  - PEOPLE_ROLE: E163 malformed 5;
  - the Fetch threshold return: ChangedLimits `HaulerReturns`;
  - the RUN_SNAPSHOT_DOCUMENT prefix: E163's `ShouldStartWith("RUN_SNAPSHOT")` on Paid 2 147 483 648;
  - the StashStock fold: `Convergence_StashStock_UsesStashQuantity`.

  The ceilings match the loader ranges both ways: workers 100/101, dawnStock 10 000/10 001, secondsPerItem 600/600.001, Stock 10 000/10 001 and progress 599 999/600 000. The Gather move to 10 001 and 600 000 keeps 07-16's rejection claim at the new ceilings. The defects found are 1D1-WR-01, -02, -03 and -04 and 1D1-IN-03.
- **K-22 (CampAudio).** `CampAudioLedger_RestoredOrStaleEvents_NeverReplay`:
  - plays at 1 999 ms after the Nightfall;
  - stays silent at exactly 2 000 ms, twice on the same ledger;
  - keeps its assertion count.

  This agrees with the `elapsed - at >= FreshMilliseconds` rule.

## Checks actually run

- `git diff --stat c012a6c..7e314a6 -- src/godot-game/tests/verification/`: all 21 D1 files are additions. I read the edge methods and their helpers. Fully read: Convergence, CampAudio, Minting, Clock, Coherence (all of it), CampSeam lines 150-1161 and CampWire lines 140-954. Targeted reads: Attachment, Order, Clearing, Gather, Guard, Haul, CampInteraction and CampTab, each read around its E methods.
- Greps over Phase07*Tests.cs for skips, Stopwatch/DateTime/Random/Environment, threads (`Task.Run`), bounded loops without a final assertion, `#if`, three-peer joins and weak `>= 0` checks.
- A Node token scan (scratchpad script `taut.js`) for `X.ShouldBe(expected: X)` tautologies: five hits, two in D1.
- `od -c` on Phase07CoherenceTests.cs:1399-1400 (1D1-WR-01).
- Read the guest feedback path (FoundationCoordinator.RunWire.cs:20-58, GuestPublication.cs:135-151), RunCampActions.Economy.cs's sale proceeds and status order, RunCampResources.cs's validation order, jobs.json's recruitment price, and the banned-symbol scopes in Directory.Build.targets and BannedSymbols.txt.
- Ran `dotnet KingdomZombies.Phase1.Tests.dll --filter-class *Phase07ConvergenceTests` with `PHASE1_ROOT` set to the worktree and the working directory in the scratchpad. The DLL dates from 14:29:44, after the last source commit fa63d19 at 14:25:26, whose later commits change only .cjs and .planning. Result: 7/7 passed in 5.4 s, `C10_SCOPE rows=506 parts=2 largest=32702 median_ms=3.409`, ROSTER_SEEN as quoted in Question 2.
- Not run: the full Tier-1 suite, `edge-check.cjs 7`, a strict build, or any headless, rendered or LAN group. I did not change any test to prove the fixes RED or GREEN.

## Evidence limits

- This is an AI lane review of test source. It supplies no rendered, LAN window, platform or human pass. The human qualitative components of docs/code/review.md stay Pending, and no merge is authorized.
- The production behaviour for a real U+1F600 ID (1D1-WR-01) and for a race committed in the dawn frame (1D1-WR-03) is not executed here. Those consequences are stated as assumptions.
- The timing flake (1D1-WR-04) is inferred from the measured spread between an isolated and a parallel run, not observed as a failure.
- Lane D2 owns the D2 copies named in 1D1-IN-01. They are cited only to show the pattern.

_Reviewed: 2026-12-02_
_Reviewer: Claude (gsd-code-reviewer), lane D1_
_Depth: deep_

### Round 1 — lane D2 (20 files, reviewer model claude-opus-5-5)

# Phase 7 round 1, lane D2: code review

All 20 files are new in the diff against the base (`git diff --numstat c012a6c 7e314a6`). All of them are Tier-1 verification classes.

## Summary

The lane holds 94 of the 168 `Phase07_E###_` edge methods: E005–E025, E040–E067, E075–E095, E110–E116, E124–E138, E155 and E167. It also holds the two 07-29 regressions in `Phase07ReviewTests` and the ledger rows this lane must review: K-05 (E087), K-08 (Population E055), K-14 (Worker Probes), K-20 and K-22.

I read every edge method in the lane against its SPEC row and acceptance criteria, along with the helpers those methods depend on.

- **Edge methods (O-11).** Each one has a name that follows R-48 and is not skipped. Each asserts its resolved behaviour, and each contains at least one assertion that a real defect would break. I found no wrong expectation and no method that cannot fail as a whole.
- **Defects found.** Every finding concerns test quality, and all are P3:
  - one recurring tautological assertion in the race helpers;
  - two places where a ledger item's own boundary is asserted only partly or only outside its edge method (K-05, K-22);
  - one moved seed that relies on a geometry the authored map cannot produce (K-14).
- **No production defect.** No production defect was confirmed from inside this lane. Two cross-lane questions (lanes C1 and A/B) are listed below.

Ledger rows reviewed in this lane:

| K | Outcome |
| --- | --- |
| K-05 (07-21's E087 Contributors edit, Phase07SafetyTests.cs:629) | **The edit is correct.** 07-17 defines Contributors as "the workers counted in the latest tick" (07-17-SUMMARY.md:167; RunCampSites.cs:652). 07-22 counts only a worker whose Reason is null and who is not threatened (07-17-SUMMARY.md:271). So the only worker fleeing gives `[]`. The companion `SafetyTracer_DistantThreat_LeavesTheWorkerAlone` (line 89) still asserts `[Worker]` for an unthreatened worker, so the two methods together pin the semantics. Retained progress (WorkDone 2.5) is still asserted. The paid identity of the kept order is not; see 1D2-IN-02. |
| K-08 (Population E055 seed move, 07-26 Deviation 2) | **Accepted.** Slot `left.tower.1.guard-0` is `SlotId(structure, socket)` with the DT-11 socket `guard-0` (config/structures.json:291). That is the form GUARD_SLOT_SOURCE rule (a) requires. ReadyAt 250.5 is within the interval ceiling. The claim and the assertions are unchanged: (Fireside, Population) = (4, 7), seven People rows, the animal and the slot excluded. |
| K-14 (07-32 Worker `Probes` move) | **Accepted with 1D2-IN-04.** 07-22's claim (equal rank: nearest first, then target ID) and its two assertions are unchanged. The seed geometry is not an authored one. |
| K-20 (`ClearingPanel_ScopeAheadOfWorld_ClosesSilentlyOnCompletion`) | **The regression can fail and matches production.** Its `Observe` helper computes `cleared` exactly as `FoundationCampWindow.ObserveSite` does (FoundationCampWindow.cs:597-602). Its scope and roster revisions are both `Snapshot.Revision` values, so they are comparable. It covers both the gap case and the consistent case. One design question about the scope of the hold is listed under Questions. |
| K-22 (`CampAudio_EventSeenAtTwoSeconds_PlaysNoSound`) | **The regression can fail.** It asserts a play at 1999 ms and silence at exactly 2000 ms. However, E155 itself still checks audio only at 2001 ms; see 1D2-IN-03. |

## Info

### 1D2-IN-01: [P3] Race helpers compare a public Sites row with itself, an assertion that can never fail

- **File:**
  - `src/godot-game/tests/verification/Phase07RepairTests.cs:748-749` (the `Race` helper of E131)
  - `src/godot-game/tests/verification/Phase07RebuildTests.cs:398-399` (E138)
  - `src/godot-game/tests/verification/Phase07UpgradeTests.cs:333-334` (the `Race` helper of E127)
  - The same pattern is in lane D1 at `Phase07OrderTests.cs:208-209` (E123) and `Phase07ClearingTests.cs:603-604` (E109). It is reported here once, as one underlying defect.
- **Triggering conditions:** every run. The statement is:

  ```csharp
  Phase07OrderTests.Row(session: session, id: RightWall).GetRawText().ShouldBe(
          expected: Phase07OrderTests.Row(session: session, id: RightWall).GetRawText());
  ```

  Both sides call the same deterministic `ReadRunPublic()` projection with no state change in between (`Phase07OrderTests.Row`, line 603), so the comparison is always true.
- **Consequence:** test quality only. The line reads as a convergence or projection check for the concurrency edges, but it proves nothing. E131's summary says "never repairing the dead row". The neighbouring Living/Health assertions do hold that claim, so none of the three methods becomes unfailable. Nothing compares the public row with an independent expectation or with a second participant's view (AC-07, "all participants converge"; O-11, "asserts its edge's resolved behavior").
- **Rule:** O-11; docs/code/review-checklist.md (assertions explain intent).
- **Status:** confirmed. A node scan for `X.ShouldBe(expected: X)` statements over `Phase07*.cs` found exactly these four. The Order case is split across two lines in the source, and I confirmed it by reading.
- **Suggested correction:** delete the line, or replace it with a real expectation. For example:
  - in E131 and E127 assert `Phase07RepairTests.Line(session, RightWall).state == "Destroyed"` with `health == 0m`;
  - in E138 compare against the row captured before an idle `Step(0)` or a `RoundTrip`;
  - to keep a convergence intent, compare the host row with a guest coordinator's readback row at the same revision, as `WildlifeProjection_HostAndGuest_MatchAtSameRevision` does.

### 1D2-IN-02: [P3] E087 asserts only WorkDone for the kept clearing order, not that it is the same paid order (K-05)

- **File:** `src/godot-game/tests/verification/Phase07SafetyTests.cs:626-629`, with the seed at lines 842-846 (`{"Kind":4,"TargetTier":1,"Paid":5,"WorkTotal":20,"WorkDone":2.5,...,"AcceptedAt":500}`).
- **Triggering conditions:** the order part of E087 checks the kept order in three ways:
  - `Order.ShouldNotBeNull()`;
  - `WorkDone == 2.5m`;
  - `Contributors` empty.

  Paid, WorkTotal, TargetTier, Kind and AcceptedAt are never compared. 07-21-SUMMARY.md:147 records that Paid and AcceptedAt were already unasserted before the edit.
- **Consequence:** suppose an interruption path rebuilt or replaced the clearing order with the same WorkDone but different terms, such as Paid 0, a new AcceptedAt or another WorkTotal. E087 would still pass, although AC-21 and AC-24 require that danger "preserves the same paid order and actual progress".
- **Rule:** O-11 (K-05, moved assertions keep the owning plan's truth: 07-10's retained-progress intent); AC-21, AC-24.
- **Status:** confirmed by reading. No defect was observed; this is an assertion gap.
- **Suggested correction:** assert the full terms, for example:

  ```csharp
  Phase07OrderTests.Terms(order: kept).ShouldBe(expected: (RunCampSites.OrderKind.Clearing, 1, 5, (decimal?)20m, 2.5m, string.Empty, 500L));
  ```

  This keeps 07-21's Contributors expectation (`string.Empty`) and adds 07-10's same-order truth.

### 1D2-IN-03: [P3] E155 checks the audio ledger only at 2001 ms, so its own method passed with the H-46 defect (K-22)

- **File:** `src/godot-game/tests/verification/Phase07WorldCueTests.cs:267-274`.
- **Triggering conditions:**
  - At line 267 the world is stepped to exactly 2000 ms after the event. The visual cue is asserted late there (lines 268-271).
  - At line 272 the test steps 1 ms more, and only then does a fresh `Audio.Ledger` assert silence (lines 273-274), at 2001 ms.

  Before 1346ca0 the ledger used `elapsed - at > FreshMilliseconds`, so it played at exactly 2000 ms, and E155 still passed.
- **Consequence:** test quality only. The production fix (FoundationCampAudio.cs `>=`) is correct and is guarded by `Phase07ReviewTests.CampAudio_EventSeenAtTwoSeconds_PlaysNoSound`. However, O-06's rule that the sound ledger and the visual cue share one freshness window is held only by a non-edge method. The E155 method, which owns the "never replay" edge, does not test the shared boundary it documents ("an event first seen 2 s late is handled silently").
- **Rule:** O-06, O-11; K-22.
- **Status:** confirmed by reading and against the 1346ca0 diff.
- **Suggested correction:** in E155, take a fresh `Audio.Ledger` on the same 2000 ms world used for the `late` visual check, before `session.Step(1)`, and assert it is empty. The 2001 ms check can then be dropped or kept.

### 1D2-IN-04: [P3] 07-32's moved `Probes` seed puts right.tower.1 at −18 000 on the left side, a geometry the authored map cannot produce (K-14)

- **File:**
  - `src/godot-game/tests/verification/Phase07WorkerTests.cs:1175-1187` (`Probes`, used by E093 and `Priority_EqualRank_NearestThenTargetId`);
  - `Phase07WorkerTests.cs:1110-1120` (`Probe`);
  - `Phase07WorkerTests.cs:726-730` (`NearProbe = "right.tower.1"`, `FarProbe = "left.tower.2"`).
- **Triggering conditions:**
  - `Probe` replaces the authored record of `right.tower.1` with a frame at x −18 000. `Phase07OrderTests.Place` derives Side Left from a negative x (Phase07OrderTests.cs:467-472).
  - It also replaces `left.tower.2` with a frame at x 2 001, on the Right side.
  - The authored sites are `right.tower.1` at x 21 (right side) and `left.tower.2` at x −71 (left side) (config/map-sites.json:407-470).
  - The restore accepts this only because STRUCTURE_SITE checks the ID alone: `Sited` → `SiteOf(definitions, structure.Id) is not null` (RunCampSites.cs:357-358, 445-449).
- **Consequence:** the 07-22 claim (equal rank, nearest first, then target ID) and both assertions are kept, so the move keeps the owning plan's truth. But the claim is now proven on a state production can never reach: towers on the opposite side at unauthored positions. The test will also break as soon as STRUCTURE_SITE binds Side or X to DT-09 (see Question 2), and it would then look like a regression in dispatch.
- **Rule:** O-11 (K-14 move record), O-13 (07-32 seed conventions).
- **Status:** confirmed by reading.
- **Suggested correction:** use authored geometry and move the deciding survivors instead:
  - Seed frames on `left.tower.1` (−21 000) and `right.tower.1` (+21 000) at their authored X and Side.
  - Put the first deciding survivor at +1 subunit. Its nearer target, `right.tower.1`, is the ordinally larger ID, which proves distance beats ID.
  - Show the ID tiebreak with a survivor at exactly 0, where the tie must resolve to `left.tower.1`.

## Questions (not defect findings)

1. **K-20 hold scope (lane C1, `FoundationCampSites.InReach`, FoundationCampSites.cs:155-158).**
   - The new `ahead` clause keeps the open ordered Clearing in reach at any distance while the camp scope revision is newer than the public world revision.
   - In contrast, the finding-4 hold for Walls and Towers is limited to 3 u, as pinned by `SiteReach_OpenSiteWithoutRow_HoldsOnlyWithinThreeUnits`.
   - The K-20 regression pins the unlimited form: in its gap case the actor stands 18 u away, outside the hold radius, and the clearing still stays.
   - If a guest's public world lags its scope for longer than one exchange, for example while a multipart world waits up to PartTimeout (5 s), a guest that has walked away keeps the clearing panel open until the world catches up.
   - This is display-only and widens nothing on the host (O-02).
   - Is the clause meant to be bounded by the clearing's reach (`RunCampTerritory.ReachSubunits`)?
2. **STRUCTURE_SITE strength (lanes A/B, RunCampSites.cs:357-358, 445-449).**
   - The restore rule binds only the structure ID to a DT-09 site.
   - Kind, Side and X are validated only for range and enum membership, not against the site definition. 1D2-IN-04's seed shows that a snapshot can place `right.tower.1` at x −18 000 on the left side.
   - I did not trace whether the matching World Defense contact is bound to the site, which would decide whether a forged snapshot could move a border.
   - Is ID-only the intended 07-32 rule under O-04's strict restore? Or should Side, X and Kind match the DT-09 record?

## Adjudication

None. Round 1 has no `adjudicate` list for lane D2.

## Checks actually run

- `git diff --numstat c012a6c 7e314a6 -- src/godot-game/tests/verification/`: all 20 lane files are additions. `git diff --stat fa63d19 HEAD`: no source change after the last source revision, only planning files.
- I read every `Phase07_E###_` method in the lane and the helpers it uses. I checked each against 07-SPEC.md rows E005–E167 and AC-01 to AC-48. Spot checks of data dependencies:
  - IT-09 starting stock of 10 (E019's stock+1 boundary);
  - the DT-10 repair fee table (E128);
  - the rebuild and upgrade price and work tables (E125, E132);
  - authored tower sites (1D2-IN-04);
  - the `guard-0` socket (K-08).
- Ledger reviews: K-05 against 07-17-SUMMARY.md:167,271 and 07-21-SUMMARY.md:147. K-08 against 07-26-SUMMARY.md:232,294-296. K-14 against 07-32-SUMMARY.md:162. K-20 and K-22 against the 1346ca0 diff and FoundationCampWindow.cs:597-602.
- Tautology scan: a node script, kept in the session scratchpad, that looks for `X.ShouldBe(expected: X)` and `X.ShouldBeSameAs(expected: X)` statements over `src/godot-game/tests/verification/Phase07*.cs`.
- Grep for `Skip`, `#if DEBUG`, `catch` and `.All(...).ShouldBeTrue()` patterns in the lane:
  - No skipped test.
  - The fixture-trigger tests (`Phase07ScenarioFixtureTests`) are not `#if DEBUG`-guarded. This matches the precedent of `Phase06FixtureTests`, and the Core triggers are `#if DEBUG` (RunCombatFixture*.cs:1, FoundationSession.cs:331/350/401, RunProjections.cs:156).
- Executed the lane's 20 classes from the existing Debug build:
  - `KingdomZombies.Phase1.Tests.exe --filter-class <20 classes> --results-directory <session scratchpad>` with `PHASE1_ROOT` set to the worktree.
  - The DLL is timestamped 2026-12-02 14:29:44 +0100, after the last source commit fa63d19 at 14:25:26.
  - Result: total 272, failed 0, skipped 0. `git status --short` afterwards was empty.
- `node src/godot-game/tools/game-tests/edge-check.cjs 7`: exit 0, `"expected": 168`, no `EDGE_` message.

## Evidence limits

- I did not rebuild. The test run used the existing Debug build, and its match to HEAD is inferred from timestamps and the empty source diff after fa63d19, not from a fresh strict build.
- No mutation testing was done. "Could fail" was judged by reading, apart from the confirmed tautologies.
- Non-edge helper methods in SitePanel, WorldCue, Roles, Reserves and Worker were reviewed at a skim level, with less depth than the edge methods.
- No rendered, LAN window, platform or human pass was supplied or claimed. The human qualitative components of docs/code/review.md stay Pending. No merge is authorized.

### Round 1 — lane E (24 files, reviewer model claude-opus-5-5)

## Lane E: Round 1 findings

Scope: the 24 lane-E paths, each read as `git diff c012a6c…7e314a6 -- <file>` plus the surrounding current source. I followed callers and shared helpers where needed: `phase07-headless.cjs` helpers (`press`, `campAction`, `stream`, `sample`, `waitCamp`, `volley`), `tools/lan-checks/rendered.cjs lines()`, `FoundationCampCopy.cs` (Value, Hundredths, Countdown, PluralIndex, Substitute), `FoundationCoordinator.FixtureAction`, `RunLocomotion.BarrierFace`, `map-sites.json`, `jobs.json`, and the catalog `select()` impact logic. Ledger rows reviewed in this lane: K-10 (the rendered drivers and the phase06-rendered helper changes), K-21 (the two-peer headless LAN rows), and O-12 in full.

### 1E-WR-01: [P2] Phase 7 rendered and hub rows have no phaseEnd, and their declared impact misses most of their real inputs

- **File:** `src/godot-game/tools/game-tests/catalog.cjs:251-257` (owner-7 `handoffActivations` declares only `inputs: [phase06-inspection.cjs]`). Also `src/godot-game/tools/game-tests/catalog.json:2332` (the `impact.phase07` list), the `phase07.solo.*` and `phase07.lan.*` rows from `catalog.json:1653`, and `catalog.test.cjs:631-632`. That test pins "a later phase end that touches no Phase 7 input runs none of them".
- **Trigger:** OQ5 deliberately leaves the 11 rendered rows and the six `phase07.inspection` rows without `phaseEnd`. A later phase end therefore reselects them only through `owner`, `inputs` or tag impact, and their tags are `['phase07','rendered']` and `['phase4-handoff','inspection','asset-rendered']`. I ran `select(catalog, {mode:'phase-end', value:8, changes:[f]})` for each file below. Each one selects **0** rows of `phase07.solo` and `phase07.lan`, or of `phase07.inspection` where noted:
  - `game/project.godot` and `game/KingdomZombies.csproj`;
  - `game/assets/*`;
  - `game/content/packs/delivery.json`, `compatibility.json` and `pack-index.json`, plus by the same rule the audio, defense, main-building and guard packs. The rendered rows judge AU route entries and `campArt` from these packs, for example `wall-1-ruin` and `wood-complete`.
  - `multiplayer-abstractions/*`, which the LAN rows use;
  - `tools/gameplay-checks/rendered.cjs`, which supplies `command` and `killTree` through `lan-checks/rendered.cjs`, and `ownedInput` and `decodePng` to `phase07-inspection.cjs`. This file changed in this very phase.
  - `tools/asset-pipeline/evidence.cjs` and `content.cjs`, which `phase07-inspection.cjs` requires directly (0 inspection rows).
  - The Phase 6 analogs don't have this gap only because they carry `phaseEnd: true`.
- **Consequence:** a later phase can change the camp art or audio packs, the engine project, the LAN abstractions or the rendered tooling, and its phase-end selection will not rerun any Phase 7 rendered or hub row. A regression in the camp window, site panel, cues or the UIH forms rows then goes undetected until a `full` run. This is a selection false negative in the runner manifest, and docs/workflow/code-review.md step 3 asks reviewers to check for exactly that ("Review … test, runner, manifest … changes for bypasses or false-positive passes").
- **Rule:** O-12 (`phaseEnd` set deliberately; tooling), docs/workflow/verification.md selection.
- **Status:** Confirmed (select probes above).
- **Fix:** do one of the following:
  - declare the real inputs on the Phase 7 rows: an `inputs` list with `src/godot-game/tools/gameplay-checks/rendered.cjs`, the asset-pipeline `evidence.cjs`/`content.cjs` for the hub rows, `game/content/packs/`, `game/assets/`, `game/project.godot` and `multiplayer-abstractions/`;
  - or add `foundation` (and `lan` for the LAN rows) to their tags so `impactsByTag` reaches them;
  - or widen `impact.phase07`.
  Add a catalog test that a change to each of these paths selects the rows.

### 1E-WR-02: [P2] K-21 races put the host into panel-press races, a failure mode the same file documents

- **File:** `src/godot-game/tests/scenarios/phase07-headless-lan.cjs:148-149` (fireside `RecruitButton`), `:184-185` (stale-sale `SellButton`), `:223-224` (site `Order_camp-build`); the file's own explanation is at `:287-291`.
- **Trigger:** since 17ae509, every race is host versus guest-1 through `press()`, which activates a window control and then waits for the next receipt of that kind (`phase07-headless.cjs:364-371`). The host's press commits locally and publishes. If that state reaches guest-1 before guest-1 processes its own activation, guest-1's control is already disabled: Recruit at a full fireside, Sell after the clamp to stock 0, or the order button gone once the order is accepted. Guest-1 then submits nothing, and `receipt()` times out. The orders case states this failure mode explicitly ("A panel press races badly with a wire request: the losing panel's priced button disappears with the accepted order, so its press submits nothing") and therefore uses `campAction` wire requests for its repair race. In the four-peer form, two of the three races were guest-versus-guest over the wire, so neither racer had a local commit advantage. The site race was already host versus guest.
- **Consequence:** `phase07.headless.lan.races` fails non-deterministically with a receipt timeout instead of a judged CAMP_RACE outcome. Each `phaseEnd` gate run can then go red without any product defect. The host's local commit advantage also means the host-loses path (the host seeing `camp.food.stale`) is practically never exercised, although the catalog row claims both orders.
- **Rule:** O-12 ("Driver preconditions and contest judges make no 250 ms assumption"), B-14.
- **Status:** Assumed. The 3feb6efa, 6e1e755a and 1026ba1c gate runs passed, and the failure depends on delivery timing.
- **Fix:** do one of the following:
  - send both racers' requests with `campAction(...)` (the wire form already used for the role and repair races), keeping the panel purchase covered elsewhere as the orders comment does;
  - or judge an unsent press as phase07-lan's `contest()` does: read the resting control state first, and accept "unsent + corrected view" for the loser.

### 1E-WR-03: [P2] The rendered recorder's `state.streamError` is never cleared, so one case's stream failure is rethrown in later cases

- **File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:531-549` (`record`, `stopRecording`).
- **Trigger:** the 40 ms timer pulls every open stream, including the internal streams of `camp7.waitCamp`, and stores the first exception in `state.streamError ??= error`. Every later recorder call rethrows it. `stopRecording` clears the interval and stops the streams but leaves `state.streamError` set. The `state` object lives for the whole group: `recorded(...)` in phase07-solo and `try/finally stopRecording` in phase07-lan `cases` both reuse it across cases. Repository grep shows no other assignment to `streamError`.
- **Consequence:** suppose a FRAME_SPAN_GAP or a pid/nonce assertion is raised during case N, for example from a long `run.after` wait that exceeds the shared 256-row reader window. Then the first `rows.host()` or `rows()` call of every later case in that 07-31 group throws the stale error. Correct cases are recorded as failed under the wrong identity, which corrupts the rendered evidence that docs/workflow/code-review.md requires to "preserve historical failures and report identities".
- **Rule:** docs/workflow/code-review.md (evidence identity); O-12.
- **Status:** Confirmed by code reading. The failure needs a stream error in an earlier case.
- **Fix:** reset the error with the recorder:
  ```js
  function stopRecording(state) {
    if (state.pulling) clearInterval(state.pulling);
    state.pulling = null;
    state.streamError = null;
    for (const stream of [...(state.streams ?? [])]) stream.stop();
  }
  ```
  Alternatively, keep the error per recorder and not on `state`.

### 1E-IN-01: [P3] The `phase07.headless.lan.races` catalog row claims corrected loser views that only the stale-sale race asserts

- **File:** `src/godot-game/tools/game-tests/catalog.json:1547` against `phase07-headless-lan.cjs:150-153, 208-211, 225-228`.
- **Issue:** the expected text says "the loser keeps its money and sees corrected contents and reasons". The driver judges the fireside, role and site losers only by status and unchanged carried money. Only the stale-sale loser is sampled for `camp.food.stale` and the current stock (`:190-191`).
- **Consequence:** the row's evidence claims more than it proves.
- **Status:** Confirmed.
- **Fix:** either sample each loser's corrected view and feedback (for example, `FiresideFull` copy with Recruit disabled, the order in progress on the site panel), or narrow the expected text.

### 1E-IN-02: [P3] The spectator "closed within one host step of death" check compares two polled samples, not the death frame

- **File:** `src/godot-game/tests/scenarios/phase07-headless-lan.cjs:377-382`.
- **Issue:** `seen` and `closed` are both `sample()` results, the newest matching frame at poll time. `seen` can be arbitrarily later than the first corpse frame. `closed` usually equals `seen` or the next frame, so `elapsedOf(closed) - elapsedOf(seen) <= NearStepMs` almost always holds. It would not catch a window or camp scope that stays open for most of a second after death, nor any frame between death and `seen` that still showed the window.
- **Status:** Confirmed by reading.
- **Fix:** stream guest-1 frames from before the lethal shot. Find the first frame whose World has the corpse, and assert that every frame at or after `death + NearStepMs` has no window or scope. Also assert that no frame after the corpse frame shows `campWindow.Open`.

### 1E-IN-03: [P3] `Phase07Catalog_Impact_SelectsOnlyPhase07Rows` asserts nothing for six of its paths

- **File:** `src/godot-game/tools/game-tests/catalog.test.cjs:515-519`.
- **Issue:** for `RunCampDuty.Build.cs`, `FoundationCampWindow.cs`, `Phase07CampSeamTests.cs`, `phase07-headless-lan.cjs`, `en.json` and `text-data.cjs`, the test only checks `assert.doesNotThrow(() => pick(...))`. It never checks what is selected. Under its name, the reader expects proof that these paths select the Phase 7 rows. `tools/asset-pipeline/cases/text-data.cjs` is not under `impact.phase07` at all.
- **Fix:** assert the selected Phase 7 ids for each path, or remove the loop.

### 1E-IN-04: [P3] Comments still describe the K-21 driver as four-peer

- **File:** `src/godot-game/tests/scenarios/phase07-headless.cjs:4-5` ("Shared helpers serve the four-peer driver phase07-headless-lan.cjs"), `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:396` ("The four-peer headless driver") and `:415` ("Four peers' frames").
- **Issue:** after 17ae509, D-27 limits the driver to a host and one guest. Comments that describe the actual implementation are part of review obligation R-83.
- **Fix:** say "two-peer" (host and guest-1).

### 1E-IN-05: [P3] `recruitPrice` silently falls back to 12

- **File:** `src/godot-game/tests/scenarios/phase07-headless.cjs:539`.
- **Issue:** `config.jobs.recruitment?.price ?? 12` hides a renamed or missing `jobs.json` key. The race judges and `purchase` (`phase07-lan.cjs:149`) would then charge-check against a hard-coded constant, not configuration.
- **Fix:** read the key strictly and throw CAMP_PRECONDITION when it is absent.

### 1E-IN-06: [P3] The rendered contest cases crash with a TypeError when no click was accepted

- **File:** `src/godot-game/tests/scenarios/phase07-lan.cjs:266-269` (sales) and `:330-333` (sites).
- **Issue:** when `statuses.indexOf('Accepted')` is −1, `clicks[1 - winnerIndex]` is `clicks[2]`, which is `undefined`. `loser.sent` then throws a TypeError before `contest()` can report `CAMP_CONTEST 0 winners`. The run still fails, but its evidence carries the wrong diagnosis.
- **Fix:** call `contest` (or check `accepted.length === 1`) before deriving `loser`.

### 1E-IN-07: [P3] The "stand-in corpses hold only their own kit" check passes vacuously

- **File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:1363-1369`.
- **Issue:** the loop checks corpse kits only if some stand-in corpse exists. Nothing in the case waits for the tower archer to kill a stand-in, so `kits` can be empty and the comment's claim is unproven. The catalog row makes no such claim.
- **Fix:** wait for at least one stand-in corpse and assert `kits.length > 0`, or drop the claim from the comment.

### 1E-IN-08: [P3] The driver's `copy()` number format can disagree with `FoundationCampCopy.Hundredths`

- **File:** `src/godot-game/tests/scenarios/phase06-rendered.cjs:34-38`, compared with `src/godot-game/game/foundation/FoundationCampCopy.cs:447-461`.
- **Issue:**
  - **C#** truncates `(decimal)value * 100`.
  - **JS** first rounds with `toFixed(8)` and then truncates.
  - **Probe:** `copy('camp.site.health', {current: 0.999999999, maximum: 249.999999996})` returns `Health 1 / 250`; production shows `Health 0.99 / 249.99`.
  - **Second source:** a decimal health such as `249.9999999999999999` also becomes `250` once JSON parses it into a JS double.
- **Consequence:** a `shot` predicate that compares a site or main-health line can wait out its deadline even though the screen is correct. This fails closed and does not produce a false pass.
- **Fix:** truncate from the decimal string of the received number, or compare against the observed text with a hundredths-truncation helper that does not round first.

### Questions (not defect findings)

1. `phase06.headless.lan-privacy` still runs four peers (`host`, `guest-1..3`) and is a Phase 6 `phaseEnd` baseline in the Phase 7 gate. This phase added new camp-window claims to it (`phase06-headless.cjs:481-494, 511-514, 615-622`): E opens the camp window on Stash, People closes the workspace, I closes the camp window, and E reopens it on Stash. Does D-27 ("Phase 7 tests two players only") allow Phase 7 camp claims to rest on a four-peer row? Or should those steps also run in a two-peer Phase 7 row?
2. `tools/lan-checks/evidence.cjs:8,47` widens `STOP_POSITION_BOUNDS` from ±59 000 to ±320 000 (the travel limit). In an authored camp, the active portal survivor barriers keep survivors within ±99 000 (`RunLocomotion.BarrierFace`). Is the looser sanity bound intended, or should it follow `portalFaces()`?
3. The rendered LAN four-player variants remain owner 11 and cite 06-CONTEXT D-49 (`phase07-lan.cjs:3-4`, catalog rationale), while D-27 names Phase 10 as their tester. The brief accepts "owner-11 variants or Phase 10 hand-offs". Please confirm that no row, comment or evidence should name Phase 10 for them.

### Checks actually run

- `git diff c012a6c61a92c899384c9d49ddd3c6c96fdfa445 7e314a621ea02c014c9aa50fccc8f251c9c6ff7c -- <file>` for all 24 lane-E paths, plus `git show` of the K-21 commits 17ae509, 2a1c0ef and fa63d19.
- `node --test tests/scenarios/phase07-drivers.test.cjs tests/scenarios/phase06-drivers.test.cjs tools/game-tests/catalog.test.cjs` (from `src/godot-game`): 306 tests, 306 pass, 0 fail, 0 skipped. Afterwards `git status --porcelain` was empty.
- Catalog `select()` probes (phase-end 8, single changed path) over the 1E-WR-01 path set, per run group `phase07.solo`, `phase07.lan`, `phase07.inspection` and `phase07.headless`.
- A catalog row dump of every Phase 7 row: owner, group, runGroup, tier, `sourceIds`, roles, `phaseEnd`, status and requirements. Result: every Phase 7 row has owner 7 except the three owner-11 planned `.four-player` variants. A-IDs appear only in `sourceIds`. Headless rows carry `phaseEnd: true`; rendered and hub rows carry none (OQ5). All headless and rendered LAN rows use `['host','guest-1']`.
- A scratch script resolving all 475 `EngineAccessPolicy._presenters` signatures to declared methods in their files: 0 missing.
- A `copy()` probe for 1E-IN-08.
- Cross-checks against configuration and production source:
  - `map-sites.json` portal blockers, so that `portalFaces()` gives ±99 000 as its comment states;
  - `RunWorld.TravelLimitSubunits = 320 000` against `FoundationSpectator.CameraLimitPixels` (4 480);
  - the `en.json` hint copy against the `headless.cjs` expectation;
  - `jobs.json` `recruitment.price` = 12;
  - `FoundationCampInteraction` routing I to Close (the `leaveWorkspace` change).
- K-10 items reviewed:
  - the `copy()`, `settledView` and `pendingCopy` changes, the camp `textLayers`, the `stash()` main-building precondition and the E168 `escapeOrder` steps;
  - `hintFits`, `equipBag`, `contest` with `corrected`, and the 40 ms puller (finding 1E-WR-03).
  The FoundationDrawObserver and FoundationCampSites parts of K-10 belong to lane C.

### Evidence limits

- No game window, rendered, LAN window, platform or human pass was run or claimed. Rendered rows wait for 07-31.
- 1E-WR-02 is a timing hypothesis grounded in the driver's own documented failure mode. It was not reproduced, and the cited gate runs passed.
- `equipBag`'s drag target, the physical contested-click path and every rendered geometry or copy expectation stay unproven until 07-31.
- The human qualitative components of docs/code/review.md stay Pending. No merge is authorized.

### Answers to round 1 questions

Rulings by the 07-29 executor (technical questions) and the creator (product questions, 2026-12-02, recorded as 07-CONTEXT D-28 to D-31). Each is open for round-2 adjudication.

| Lane | Question | Ruling |
| --- | --- | --- |
| A | 1. Phase 6 v1 documents fail with RUN_SNAPSHOT_DOCUMENT, not RUN_SNAPSHOT_VERSION_OR_CLOCK, while Version stays 1 | Intended (executor). The 07-29 fix-only boundary keeps `RunSnapshotCodec.Version = 1` (D-19 locks the specification; 07-32 J-21), and no Phase 7 criterion asks a Phase 6 document to load: the snapshot is strict v1 with the camp members required (O-04), and cross-phase save compatibility belongs to Phase 9. Recorded here as the explicit decision; no change. |
| A | 2. RunProjections.CampSites keeps a Clearing branch that reads `row.Waiting` | Kept on purpose (executor). `RunCampTerritory.ClearingRows` already carries the single `RunCampDuty.Build.Waiting` value (K-06), so recomputing it for clearing rows would only repeat the same rule; no change. |
| B | 1. AC-17 and in-place equipment changes without a stash visit | The 07-15 reading stands (executor): AC-17's safe stash visit governs taking gear from the stash; moving gear the survivor already carries between its own slots needs none (07-15-SUMMARY.md:176). No change. |
| B | 2. A Returning worker considers hauling only after it reaches the fire | Intended (executor): D-25 sends an idle, unassigned survivor to the fire first; Haul.Decide claims Idle survivors, so AC-23's rank applies at the survivor's next decision there. The corpse is still hauled; no change. |
| B | 3. Zero-length steps: Haul and Hunt decide nothing, Gather, Build, Roles and Upkeep still decide | Intended (executor): time-based work and movement accrue nothing on a zero-length step in every duty, and an instantaneous decision or deposit is legal on any step; Haul and Hunt skip a zero-length step to keep reservations and shots keyed to elapsed time. No change. |
| C1 | 1. People roster name order | D-28 (creator): text (ordinal string) order as UA-8 reads it; no change. |
| C1 | 2. A completed repair plays the completion sound | D-31 (creator): same completion sound as other finished paid work; no change. |
| C1 | 3. A newer non-camp result hides the camp request's own result | Answered by finding 1C2-IN-01, Fixed (1ccfa2a, 8a0336d). |
| C2 | 1. Silent close on death against 07-UI-SPEC's access-closed copy | D-29 (creator): the camp window and the site panel close silently on the controller's death; 07-UI-SPEC's rule is updated and keeps the access-closed copy for every other loss of access. |
| C2 | 2. AU-26 on the Stash tab's delivered Phase 6 controls | No change (executor): the Stash tab hosts the delivered Phase 6 workspace unchanged (D-01, D-04), whose controls play no interface sound anywhere; O-09's "every camp window control" is read as every control the camp window adds (tabs, Close camp, rows, steppers, order buttons), which 1C1-IN-01 now covers. |
| C2 | 3. E at the main building before the first scope arrives delegates to the Phase 6 workspace | D-30 (creator): it opens the camp window in its opening state. Fixed in 1fd0474 (Phase07ReviewTests.CampWindow_ScopeNotYetArrived_OpensInOpeningState, RED first). |
| D1 | 1. Three-participant Tier-1 methods under D-27 | Reduced to a host and one guest (b06037c): E004's one guest requests its scope and submits the command; CampWire's OpenGuestCamp joins one guest, proves it received no camp frame before its request, and the host's own readback holds no camp view. |
| D1 | 2. Repairing among the required target-bearing kinds | Yes (executor): `Convergence_RosterTargets_ResolveEveryActivity` now requires Repairing (309848b). |
| D1 | 3. `Coherence_LayoutOrIntervalChange_RejectsWhole` accepts either outcome | Intended (executor): the Phase 7 claim is wholeness (restores whole or rejects whole, never partially, AC-44 under 07-32's decisions); which outcome a layout change takes belongs to Phase 9 saves. No change. |
| D2 | 1. K-20's hold keeps the open clearing in reach at any distance while the scope is newer than the world | Kept (executor): the hold is display-only, widens nothing on the host (O-02), and lasts only until the public world catches up (at most one multipart PartTimeout); the panel then closes silently or with access lost by the delivered rule. No change. |
| D2 | 2. STRUCTURE_SITE binds only the ID | ID-only stays (executor): 1B-IN-01's STRUCTURE_STATE now binds each order to its body; binding Kind, Side and X to DT-09 would reject the shared 07-09 seeded witnesses (SeedSites) for a state the host never writes, and 1D2-IN-04's seed no longer relies on unauthored positions. No change. |
| E | 1. `phase06.headless.lan-privacy` keeps four peers with Phase 7 camp-window steps | No change (executor): it is a Phase 6 phase-end baseline (06-CONTEXT) whose camp-window steps are Phase 6 regression checks of the E route at the stash; Phase 7 credit rests on the two-peer Phase 7 rows (D-27). |
| E | 2. STOP_POSITION_BOUNDS widened to ±320 000 | Intended (executor): the bound is the world-wide travel limit (RunWorld.TravelLimitSubunits) that holds for every world, including fixture worlds without portal barriers; it is a sanity invariant, not an authored-camp rule. No change. |
| E | 3. Four-player variants name owner 11 | Phase 10 (creator, D-27): the three variants are owner 10 with D-27 in their rationale (263f816), the driver header names Phase 10 (734c1fa), and 07-SCENARIOS.md is updated. |

### Round 2 request

- Previous revision: 7e314a621ea02c014c9aa50fccc8f251c9c6ff7c (round 1). Scope: `git diff --name-only --no-renames --diff-filter=d 7e314a6 HEAD` without .planning/ paths, 61 paths, split in ordinal order into lane R1 (31: src/godot-game/core/ and src/godot-game/game/foundation/) and lane R2 (30: src/godot-game/tests/ and src/godot-game/tools/game-tests/).
- Round-1 fixes: 27 commits f59d9ee to d0f6fc5 (07-29-SUMMARY.md "Round 1 fixes"), every one naming its finding IDs; 22 RED-first regressions or node tests and 7 recorded test mutations.
- Creator decisions recorded for this round: 07-CONTEXT D-28 to D-31 (2026-12-02); 07-UI-SPEC's death rule follows D-29; 07-SCENARIOS.md and the catalog name Phase 10 for the four-player variants (D-27).
- Candidate gates at d0f6fc5d071f6478b11a5913c6cfbb068aa7e339 (the last source revision; later commits change only .planning/): `check.cjs --pr` 33015012-16bc-440f-9170-c54c7ed9f46d exit 0, PASS 4/4 (basic.pure Tier-1 805); `--group phase06.headless` d066aa3c-54fb-4b2d-988c-062a4545c552 PASS 6/6; `--group phase07.headless` 7396679b-6a55-4abf-baf9-c4aaf175dc72 PASS 15/15 (lan.races 27 203, lan.orders 41 347, lan.spectator 8 104 ms); `edge-check.cjs 7` exit 0, expected 168, no EDGE_ message; `node --test` phase07-drivers, phase06-drivers and catalog 310/310; `check.cjs --list` exit 0; MOVE_GUARD_OK 19. The earlier `--pr` 0e00d3da-4162-451e-a39b-ef9affc942a3 failed basic.repository and basic.headless; both failures are the gate-raised rows 1G-WR-01 and 1G-WR-02.
- Awaiting adjudication: every Dispositions row (41). Lane R1: 1A-WR-01, 1A-IN-01, 1A-IN-02, 1A-IN-03, 1B-WR-01, 1B-IN-01, 1B-IN-02, 1B-IN-03, 1B-IN-04, 1B-IN-05, 1C1-WR-01, 1C1-IN-01, 1C1-IN-02, 1C1-IN-03, 1C2-IN-01, 1C2-IN-02, 1D2-IN-01, 1G-WR-01. Lane R2: 1D1-WR-01, 1D1-WR-02, 1D1-WR-03, 1D1-WR-04, 1D1-IN-01, 1D1-IN-02, 1D1-IN-03, 1D1-IN-04, 1D2-IN-02, 1D2-IN-03, 1D2-IN-04, 1E-WR-01, 1E-WR-02, 1E-WR-03, 1E-IN-01, 1E-IN-02, 1E-IN-03, 1E-IN-04, 1E-IN-05, 1E-IN-06, 1E-IN-07, 1E-IN-08, 1G-WR-02. The round-1 question rulings above are open for review in both lanes.
- Request file: .local/temp/phase07-review/round-2/request.json (ignored), revision = the commit that records this request.

### Round 2 — lane R1 (31 files, reviewer model claude-opus-5-5)

# Phase 7 round 2, lane R1: Core and Godot foundation fixes

Scope: the 31 lane-R1 paths of `.local/temp/phase07-review/round-2/request.json`, reviewed as `git diff 7e314a6 27c8ef9 -- <lane files>` (381 insertions, 245 deletions), with the current text at 27c8ef9 read wherever a ruling or a new finding depended on it. Callers and callees outside the lane were followed where needed: RunCampActions.Build/Economy (order acceptance, eligibility blocks), RunCampDuty.Haul, RunProjectiles.Trace, RunCampSafety, FoundationCampWorld.Scene, FoundationCampProtocol, the Phase07OrderTests.RoundTrip helper, content/world/map.json, content/config/map-sites.json and content/config/inventory.json.

Summary: every one of the 18 round-1 IDs this lane adjudicates is resolved by the code at 27c8ef9, and the adjudication accepts all 18. The fixes add no P0, P1 or P2 defect. Two P3 findings are new. The first is three XML doc comments that the inserted members split, plus one stale summary. The second is the duplicated lease and main-building-reach rules that the 1B-IN-03 fold left behind; D-30 now depends on two of those copies agreeing.

## Adjudication

| ID | accepted or rejected | reason |
| --- | --- | --- |
| 1A-WR-01 | accepted | Resolved. `RunCamp.WithEvent` (RunCamp.cs:155-162) is the only append path (grep: the only other `WithEvents` caller is the retention prune in `Advance`). Beyond `MaximumEvents` it drops the oldest events and keeps ascending sequences, so steps, `ActCamp`'s policy events and every accepted command leave at most 256 events and still satisfy the `EVENTS`/`EVENT` restore rules (RunCamp.cs:109-116). The cap block at the end of `Advance` is gone and its summary is corrected. Regression `CampEvents_CommandAfterFullJournal_CaptureRestores` passes. |
| 1A-IN-01 | accepted | Resolved. `RunPopulation.Ordinal` (RunPopulation.cs:50-58) is the single canonical rule. `RunProjections.SurvivorOrdinal` delegates to it, and `RECRUIT_ORDINAL` (RunCampPeople.cs:123-126) now requires a canonical ordinal below NextRecruitOrdinal for every `Ordinary()` survivor, the same population the projection reads. The lenient private `Ordinal` is removed. The only survivor-creating paths (RunPopulation.cs:30, RunCampPeople.cs:178) mint canonical IDs, and the hostile stand-ins (FoundationSession.cs:547) are not ordinary. |
| 1A-IN-02 | accepted | Resolved. `ReadOpening` pins `initialDay` to 1..1 (RunCampDefinitions.cs:43), and `RunCampClock.Initial(definitions)` reads `Camp.Opening.InitialDay`, so the tunable now has one read point and can hold no unused value. |
| 1A-IN-03 | accepted | Resolved. `NotImplemented` and `Unavailable` and the unused `using System` are deleted from RunCampActions.cs. The strict build passed at the gate. |
| 1B-WR-01 | accepted | Resolved. `RunStash.PlaceNewCarried` takes `topUp`, which limits top-up to the listed stacks (RunStash.cs:192-193). `RunCampResources.Plants.Collect` passes the running cargo, updated per unit (Plants.cs:198-215), and `RunCampDuty.Gather.Trip.Fits` checks capacity under the same rule, keyed by (food, cargo) (Gather.cs:164-187). A reserve stack of the plant's food can therefore neither receive a unit nor be returned by `Received`. Regression `GatherCargo_ReserveOfPlantFood_StaysPersonal` passes. |
| 1B-IN-01 | accepted | Resolved. `STRUCTURE_STATE` with `Bodied` (RunCampSites.cs:361-362, 453-469) binds each order to its body on authored maps. Construction and Rebuild need a living frame. Upgrade and Repair need a completed row with a Maximum. A completed tier is never drawn by a living frame, and a dead row stays legal for the next tick's `Destroy`. I checked that the host's own states pass: Construction and Rebuild create the frame in the accepting candidate (`RunCampSites.StartFrame`, RunCampActions.Build.cs:45, 285). Upgrade and Repair eligibility block a missing Defense. The main building is seeded with a completed Defense row (RunCampSites.cs:52-54). Clearing orders live in RunCampTerritory, not in Structures. All three round-1 examples now reject. |
| 1B-IN-02 | accepted | Resolved. `PEOPLE_STAGE` uses `MaximumStage` (RunCampPeople.cs:262-280). I checked it against every host stage write: Build.Decide 0/1 for Building, Repairing and Clearing; Gather 0/1; Delivering 0; Hauling 0/1; Hunting 0..2; RestockingFood 0/1 (D-26 `Waits`); CollectingEquipment 0/1; RestockingArrows 0 (Upkeep.cs:87); Guarding 0 (Roles.cs:291); the safety kinds 0 (RunCampPolicy.cs:441). No host capture can now fail the rule, and the round-1 RestockingFood 2, CollectingEquipment 2 and Gathering 5 cases reject. |
| 1B-IN-03 | accepted | Resolved for every site the finding cites. The duties now share one `RunPopulation.Leased`, one `RunCampSupplies.StashX` (main-building fallback), one `RunCampSupplies.AtStash`, `RunCombatRefill.Usable` and one `RunCampPolicy.NearestHostile`. The private copies in Policy, Roles, Upkeep and Build and the inline ones in Plants, Hunt, Gather and Policy are gone. The fold left some uncited copies; see 2R1-IN-02. |
| 1B-IN-04 | accepted | Resolved. Animal X is now world x everywhere: `Box`, the carcass pile anchor and the Hunt `AnimalX`/`StanceX`/`Huntable` paths no longer add `Origin.X`, and `Flee` measures against `RunCampSafety.ContactX`. This matches the Godot side, which already drew every row with `Scene.Local(x) = x - OriginX` (FoundationCampWorld.cs:488-491). Regression `Wildlife_ShiftedOrigin_StaysInsideItsDt09Zone` passes. |
| 1B-IN-05 | accepted | Resolved. The comment names `RunProjectiles.Trace`, whose defense box rises 2 500 subunits (RunProjectiles.cs:213). |
| 1C1-WR-01 | accepted | Resolved. `WorkAction` uses `Art.StructureReach`: inventory.json `ranges.mainBuildingUnits` (4 u) for a Sites row of Kind "Main", the map.json wall and tower `interactionRadius` otherwise, and 3 u when unauthored. That matches the host's `RunCampSites.ReachSubunits`: StashUnits for Main and the DT-09 radius for walls and towers. I compared map.json and map-sites.json: all 16 wall and tower radii are equal (3) at the same x. The comparison is `<=`, like `RunCampPolicy.Walk`'s stop. Regression `WorkPose_MainBuildingWork_UsesTheHostReach` passes. One residual divergence: the unauthored fallback is 3 u in Godot but `LocalUnits` on the host. It cannot occur in an authored camp, so it is not raised. |
| 1C1-IN-01 | accepted | Resolved. `FoundationCampLayout.Hovered` wires `ui-hover` on the Food rows, the People rows, the four tabs and the site-panel order buttons. Each of those buttons is created once per draw, so it gets exactly one subscription, and its press handler already queues `ui-confirm` (SelectFood, SelectSurvivor, SelectTab; the order path through PlaceSiteOrder). The site panel shares the window's sound-bearing layout (FoundationCampWindow.cs:87-88). 1G-WR-02 covers the engine-access entry. |
| 1C1-IN-02 | accepted | Resolved. `FoundationCampCueState.Fresh` is the one predicate: `Interrupts` and `Ledger.Take` both call it, and `FreshMilliseconds` is deleted. |
| 1C1-IN-03 | accepted | Resolved. The dead `Art.Reset` is deleted, and the strict build has no caller. |
| 1C2-IN-01 | accepted | Resolved. The coordinator keeps `CampActionFeedback`, the newest result of an `ActionKinds` command only. Host-local submissions (RunWire.cs:60) and guest `action-result` envelopes (GuestPublication.cs:146-156) both fill it, the guest slot no longer behind the "newer than RunActionFeedback" gate. The slot is reset with the session (Lifetime.cs:145). The window resolves both the tab and the site requests from it (FoundationCampWindow.cs:545, 618). A newer Stash `select` or `workspace` result no longer supersedes the camp request. `camp-view` is not in ActionKinds, so the scope request cannot supersede it either. Regression `GuestCampResult_NewerActionSameFrame_StaysResolvable` passes. |
| 1C2-IN-02 | accepted | Resolved (documentation). The `RequestRunCamp` summary now names its one production caller, the epoch-long scope, and the close branch kept for the camp-view revoke contract. This matches the code. |
| 1D2-IN-01 | accepted | Resolved (with 1D1-IN-01, 44ead0f). E131, E138 and E127, like E123 and E109, now compare the published row with the row published after `Phase07OrderTests.RoundTrip`, which asserts the restore succeeds and the recapture is byte-identical (Phase07OrderTests.cs:651-656). The assertion can fail on any projection or codec drift. |
| 1G-WR-01 | accepted | Resolved. `content/config/inventory.json` is both read through `Required` for `CampArt` and listed in the appearance metadata allow-list (FoundationAppearanceAssets.cs:113, 166), which clears RUN_APPEARANCE_RESOURCE. The cited `--pr` 33015012 passed basic.headless. |

Round-1 question rulings in this lane's files (A 1-2, B 1-3, C1 1-3, C2 1-3, D2 2): I have no objection to any of them. The D-28 to D-31 rulings are creator decisions and are not reviewed.

## Info

### 2R1-IN-01: [P3] Inserted members split three existing XML doc comments, and one cache summary is stale

- **File and line:**
  - `src/godot-game/core/RunPopulation.cs:165-175`: the summary of `Ordinary()` ("Lists living, non-hostile survivors …") now sits above the new `Leased` summary. `Leased` has two `<summary>` elements, and `Ordinary()` has none.
  - `src/godot-game/core/RunCampPeople.cs:250-274`: `ValidateLoot`'s summary (the PEOPLE_HAUL_STAGE / PEOPLE_STAGE / reservation rules) is now attached to `MaximumStage` together with that method's own summary. `ValidateLoot` at :274 has none.
  - `src/godot-game/game/foundation/FoundationCampWindow.cs:714-725`: `PlaceSiteOrder`'s summary ("Submits exactly the visible priced block of the open site (D-12: no confirmation)") now sits above the new `CampFeedback` summary, and `PlaceSiteOrder` has none.
  - `src/godot-game/core/RunCampDuty.Gather.cs:51`: the Trip summary still says "capacity checks cached per food". The cache is now keyed by (food, cargo) (:123, 164-187).
- **Triggering conditions:** every reader, IDE tooltip or generated documentation of these members. The 1B-IN-03, 1B-IN-02 and 1C2-IN-01 commits inserted each new member between an existing summary and the member it documented.
- **Consequence:** no runtime effect. The rules that review obligation R-83 relies on are now misdocumented in two ways. First, `MaximumStage` claims to reject reservations, which it does not. Second, two of these members are on the paths this review just fixed: the snapshot restore rules and the camp-result slot. Two members that callers rely on lose their contracts: `Ordinary()` is "the single ordinary filter" and `PlaceSiteOrder` carries D-12. The C# compiler does not flag duplicate `<summary>` elements, which is why the strict build passed.
- **Rule:** docs/code/review.md R-63 and R-83 (comments describe actual invariants and behavior).
- **Status:** confirmed by reading 27c8ef9.
- **Suggested correction:** move each displaced summary back onto its member: `Ordinary()`, `ValidateLoot` and `PlaceSiteOrder`. Leave one summary on `Leased`, `MaximumStage` and `CampFeedback`, and change the Trip summary to "cached per food and cargo".

### 2R1-IN-02: [P3] The 1B-IN-03 fold left inline copies of the lease rule and the main-building reach rule; D-30 now relies on two reach copies agreeing

- **File and line:**
  - **Lease rule:** `RunPopulation.Leased` (RunPopulation.cs:167-173) is documented as "the one leased rule every camp duty skips". Inline `Leases.Any(…SurvivorId…)` copies remain in `src/godot-game/core/RunCampSites.cs:267-268`, the Contributors rule that decides who accrues paid work, and in `src/godot-game/core/RunCampPeople.cs:199-201`, the fireside count behind FiresideFull. A third is in RunCampActions.Economy.cs:175-176, outside this lane.
  - **Main-building and stash reach:** `RunCampSupplies.AtStash` (RunCampSupplies.cs:126-133) is documented as "the one stash-reach test". `RunCampActions.Economy.AtMainBuilding` (Economy.cs:12-16) spells the same expression. Inline copies remain in `src/godot-game/core/RunCampPeople.cs:161-162` (the public People row `AtMainBuilding`) and `src/godot-game/core/RunProjections.Camp.cs:122-123` (the camp scope header `AtMainBuilding`).
- **Triggering conditions:** any later change to one copy only. Examples: a lease grace rule, or a main-building range that differs from the stash anchor range (07-20 already distinguishes "4 u of main" from the stash anchor in prose).
- **Consequence:** none today, because every copy has the same expression. D-30 (1fd0474) has made the drift player-visible, though. `FoundationCampInteraction.Decide` now opens the camp window from the public People row's `AtMainBuilding` (RunCampPeople.cs:161) until the scope arrives. Then `Observe` closes it with the access-lost copy if the scope header's `AtMainBuilding` (RunProjections.Camp.cs:122) says false. Purchases are gated by a third copy (Economy.AtMainBuilding). If one copy diverges, E opens a window that immediately closes with `camp.access.main`, or offers prices the host rejects as NotAtMainBuilding. A Contributors lease copy that diverges from the duties' `Leased` would credit or deny paid work to a controlled survivor. This is the kind of drift that 1B-IN-03, K-04, K-06 and K-17 removed.
- **Rule:** O-07/C-08 single authority; R-63 (one invariant, one rule).
- **Status:** the duplication is confirmed by grep. The divergence is assumed, not present.
- **Suggested correction:** have RunCampSites.Contributors, RunCampPeople.Counts and RunCampActions.Economy.TargetStatus call `RunPopulation.Leased`. Make `RunCampActions.AtMainBuilding` (or `RunCampSupplies.AtStash`) the single main-building reach rule, and call it from `RunCampPeople.Rows` and `RunProjections.CampView`.

### Questions (not defect findings)

1. D-30 (`FoundationCampInteraction.Decide`, FoundationCampInteraction.cs:235) also takes the world path when `Current` is null because the peer is disconnected (`Observe` sets `Current` to null when `!connected`). E pressed at the main building while a guest is disconnected then opens the window from the last cached readback, and the next `Observe` closes it silently. Should the world path also require `connected`, for example by passing the connection state into `Decide`? This would be a one-frame flicker with no state change, so it is not raised as a defect.

### Checks actually run

- Read every file in `requiredReading`: 07-REVIEW.md in full; code-review.md, review-checklist.md, review.md and 07-CONTEXT.md in full. The SPEC, UI-SPEC, SCENARIOS, REQUIREMENTS and 07-26/28/32 SUMMARY files were consulted only where a ruling needed them.
- `git diff --stat` and full `git diff 7e314a6 27c8ef9` for the 31 lane paths; `git log 7e314a6..27c8ef9`; `git show 44ead0f` for 1D2-IN-01.
- Greps over src/godot-game/core:
  - event append paths (`WithEvents(`, `Events.Add`);
  - every non-zero activity `stage:` write;
  - `Leases.Any`, inline `Access.Stash` reach copies, `StashX(`, `bool Usable(` and `NearestHostile`;
  - remaining `Origin.X` uses;
  - survivor creation paths (`new Survivor(`, `Admit(`, `SurvivorId(`);
  - `StartFrame` and order kinds.
- Greps over src/godot-game/game/foundation:
  - `OriginX` consumers;
  - `RunActionFeedback`/`CampActionFeedback` writers and resets;
  - `ActionKinds`;
  - `Sounds.Add` and `Hovered` call sites;
  - the site panel's layout source.
- A `node -e` comparison of wall and tower `interactionRadius` and x in content/world/map.json against content/config/map-sites.json (16/16 equal). Read inventory.json `ranges.mainBuildingUnits` (4).
- Tier-1 run from the existing Debug build: `dotnet KingdomZombies.Phase1.Tests.dll --filter-class` for Phase07ReviewTests, GatherTests, WorldCueTests, CampSeamTests, WildlifeTests, HuntTests and CampTabTests, with `PHASE1_ROOT` set to the worktree and results in the session scratchpad. The DLL is timestamped 2026-12-02 16:46:42, after the last source commit d0f6fc5 at 16:42:55. Result: 124 total, 0 failed, 0 skipped. `git status --short` afterwards was empty.
- Not run: a strict build, the full Tier-1 suite, `edge-check.cjs`, and any headless, rendered or LAN group.

### Evidence limits

- This is an AI review of lane R1 at 27c8ef9 only. It supplies no rendered, LAN window, platform, audio-listening or human pass. The human qualitative components of docs/code/review.md stay Pending, and no merge is authorized.
- The Godot-side rulings (1C1-WR-01 pose, 1C1-IN-01 hover, 1C2-IN-01 window resolution, 1G-WR-01) rest on code reading, the cited `--pr` 33015012 and the Tier-1 regressions. The on-screen pose and the audible hover stay unobserved until 07-31.
- The test run used the existing Debug build, matched to the source by timestamp and not by a fresh build. No mutation testing was done.
- O-14 exclusions were respected: stale generated bindings, the known owner-4 failures, analyzer-settled formatting and unrun rendered evidence.

_Reviewed: 2026-12-02_
_Reviewer: Claude (gsd-code-reviewer), lane R1, round 2_
_Depth: deep_

### Round 2 — lane R2 (30 files, reviewer model claude-opus-5-5)

# Phase 7 round 2, lane R2: code review

**Scope.** The 30 lane-R2 paths of `.local/temp/phase07-review/round-2/request.json` (tests, scenario drivers and the game-tests catalog tools), reviewed as `git diff 7e314a6 27c8ef9 -- <lane files>`, with the current text read wherever context was needed. Revision under review: 27c8ef9f1391bc5bbdeb39e65a9abe0d6206602a. Depth: deep. Where a lane-R2 test depends on a helper or production rule in another lane, I followed that dependency: RunCampActions dispatch and request records, FoundationSession.ApplyCampAction/CommitCamp, FoundationCampLayout.Hovered, catalog `select()`, and basic.cjs test options. D-01 to D-31 are treated as settled, and two-peer coverage follows D-27.

## Summary

- **Adjudication.** 22 of the 23 round-1 IDs in this lane are accepted. 1E-IN-07 is rejected: its fix deleted the vacuous check but left the claim in the comment and the `kits` reference in the evidence object. The case now ends in a guaranteed ReferenceError (raised again as 2R2-WR-01).
- **New defects.**
  - **P2 (one):** 2R2-WR-01, above.
  - **P3 (five), all in tests or drivers:**
    - a renamed seam test that cannot fail when routing breaks;
    - comments that point to coverage that no longer exists after 1E-WR-02;
    - two helpers inserted between a doc comment and the member it documents;
    - one stale-sale assertion that became a tautology;
    - one remaining catalog impact gap for the Phase 7 hub rows.
- **No production defects found.** No production defect was found from inside this lane.

## Adjudication

| ID | accepted or rejected | reason |
| --- | --- | --- |
| 1D1-WR-01 | accepted | `Spellings` now ends `real + "\U0001F600"` (Phase07CoherenceTests.cs:1405), which is a real surrogate pair. In the snapshot, each spelling must give exactly `RUN_SNAPSHOT_CAMP_STRUCTURE_SITE` (lines 274-279). The three encoding cases are inserted after the first `"Camp":{` and must start with `RUN_SNAPSHOT_DOCUMENT` and contain `Path: $.Camp.` (263-271), so a lenient decoder falling through to STRUCTURE_SITE now fails. My serial Tier-1 run printed `E160_STATUSES` NotEligible ×10, so all five spellings (supplementary-plane included) reach both camp-build and camp-sell. |
| 1D1-WR-02 | accepted | `Contest` keeps the guest's own `sequence` and asserts `RunActionFeedback == (sequence, kind, loser, false)` (Phase07ConvergenceTests.cs:392, 401). `Lost` does the same with `camp-recruit`/`AccessLost`. A stale camp-build answer has a different sequence and kind, so it no longer satisfies the camp-clear race. |
| 1D1-WR-03 | accepted | `Dawn` now runs the camp-clear `Contest` at 899 500 ms. It asserts day 1 before the exchange, then the single 1 000 ms exchange crosses dawn. In that frame it asserts the loser's own answer, one charge and an unchanged guest purse. It also asserts that `Processed` equals the DT-02 `dawn.2.*` IDs with no duplicates, and that there is exactly one Dawn event (433-444). The winner commits locally on day 1 and the dawn frame carries the losing request. This is the sequence the finding asked for. |
| 1D1-WR-04 | accepted | The class is in `Phase07SerialGroup` (DisableParallelization), which was the round-1 option "non-parallel collection and justify the margin". Note: basic.pure already passes `--parallel none` (basic.cjs:12, unchanged since Phase 5), so the collection changes only direct DLL runs, not the gate. My measurements were a median of 3.831 ms for the class run alone and 1.799 ms inside a serial 805-test Tier-1 run like basic.pure's. Against 16 ms, the risk that remains is machine speed, which the round-1 finding itself rated assumed. The SerialGroup summary quotes an isolated 3.4 ms as the margin. It does not quote 07-32's recorded 7.588 ms, so the rationale overstates the margin, but the comment does not change any behavior. |
| 1D1-IN-01 | accepted | The five sites (Order:208-210, Clearing:603-605, Rebuild:398-400, Repair:748-750, Upgrade:333-335) now compare the published row with the row published after `RoundTrip` (capture/restore/capture equality). That comparison can fail if restore changes the public projection. It is a weak but independent check and one of the round-1 options. |
| 1D1-IN-02 | accepted | `ShotRound`/`DestructionRound` add one deterministic round per host order and assert `(true, false)` (GuardTests:530, AttachmentTests:314-315), so both orders run on every execution. The `orders.ShouldNotBeEmpty()` left at GuardTests:529 and AttachmentTests:313 is still vacuous but is now redundant. |
| 1D1-IN-03 | accepted | `Lost` funds the DT-07 price. It asserts the recruit eligibility is Accepted before the death, then compares every IT-01 stack `(Id, Quantity)` exactly and checks that no Payment event was added (453-477). |
| 1D1-IN-04 | accepted | `RejectEdit` takes the exact problem and asserts `error == problem`. Every MalformedSites edit, every MalformedPeopleAndResources edit and E151's forged arrow sources pin their own rule (CLOCK_PROCESSED for the two moved Processed edits). See 2R2-IN-03 for the doc comment the fix displaced. |
| 1D2-IN-02 | accepted | E087 asserts `(Kind, TargetTier, Paid, WorkTotal, AcceptedAt) == (Clearing, 1, 5, 20, 500)` together with WorkDone 2.5 and empty Contributors (Phase07SafetyTests.cs:628-632). |
| 1D2-IN-03 | accepted | E155 takes a fresh `Audio.Ledger` on the world stepped to exactly 2000 ms and asserts it is empty (Phase07WorldCueTests.cs:272-273). Earlier in the same method a fresh ledger plays `complete-wood` for the same event, so the empty result is not vacuous. |
| 1D2-IN-04 | accepted | `Probed` seeds frames on both authored towers and asserts X = (21 000, −21 000). It moves survivor-02 to +1 and 0 and calls `Build.Decide` directly. Distance beats the ordinally larger ID, and the exact tie goes to `left.tower.1`. The second-claimant split dropped from `Probes` is still covered by `Towers()` (Phase07WorkerTests.cs:1149-1154). |
| 1E-WR-01 | accepted | Probe (`select` phase-end 8, one changed path): `game/project.godot`, `game/KingdomZombies.csproj`, `game/assets/*`, `content/packs/delivery.json`, `tools/gameplay-checks/rendered.cjs`, `tools/lan-checks/*` and `multiplayer-abstractions/*` each select 8/8 `phase07.solo` and 3/3 `phase07.lan`. `tools/asset-pipeline/evidence.cjs`, `rendered.cjs`, `native-observer.cjs`, `rendered-process.cjs` and the packs select 6/6 `phase07.inspection`. The node test `Phase07Catalog_RenderedInputs_ReselectRows` pins these. One gap remains outside the round-1 list: 2R2-IN-05. |
| 1E-WR-02 | accepted | All four races in `races()` now send `campAction` wire requests from both peers (phase07-headless-lan.cjs:149-150, 187-188, 200-201, 226-227). No race waits on a panel receipt that a disabled control never sends. The comments and one assertion that the change left stale are 2R2-IN-02 and 2R2-IN-04. |
| 1E-WR-03 | accepted | `stopRecording` sets `state.streamError = null` (phase07-solo.cjs:550). Every recorded solo case (555) and every LAN case (phase07-lan.cjs:412) calls it in `finally`. The node test `Phase07Drivers_StopRecording_ClearsTheStreamError` pins the reset. |
| 1E-IN-01 | accepted | The expected text of `phase07.headless.lan.races` (catalog.json:1547) now claims only the following, and the driver judges all of it: the loser's own status, unchanged money, StaleQuote and the corrected stock for the stale-sale loser. Cross-lane question 1 notes that 07-SCENARIOS.md still describes the old form. |
| 1E-IN-02 | accepted | `g1Frames` streams guest-1 from before the first lethal shot. The first frame with the corpse is taken as the death frame, and every streamed frame at or after death + NearStepMs must show neither `campWindow.Open` nor the camp view (phase07-headless-lan.cjs:372-395). |
| 1E-IN-03 | accepted | For each of the five Phase 7 paths, the test asserts the selected `phase07`-tagged IDs equal every required Phase 7 row. It also asserts that `text-data.cjs` selects none (catalog.test.cjs:517-526). |
| 1E-IN-04 | accepted | phase07-headless.cjs:4-5 and phase07-drivers.test.cjs:396-397 now say "two-peer". At 416-417 the fake-frame helper explains why it still uses four roles. |
| 1E-IN-05 | accepted | `recruitPrice` throws `CAMP_PRECONDITION jobs.json recruitment.price` for any missing price, any non-integer and any price below 1 (phase07-headless.cjs:539-544). |
| 1E-IN-06 | accepted | `winnerIndexOf` throws `CAMP_CONTEST n winners` before a loser is derived. Both contest cases use it (phase07-lan.cjs:274, 338), and a node test pins it. See 2R2-IN-03 for the displaced `contest` comment. |
| 1E-IN-07 | **rejected** | The vacuous loop was deleted, but two things remain. The step-5 comment still claims "stand-in corpses hold only their own kit" (phase07-solo.cjs:1354). The `run.finish` evidence object still lists `kits` (1370), and its declaration was deleted. Raised again as 2R2-WR-01. |
| 1E-IN-08 | accepted | `hundredths()` truncates from the number's own shortest decimal spelling, exponent form included. I traced 0.999999999 → 0.99, 62.5 → 62.5, 1e-7 → 0 and 1.5e-7 → 0. The node test pins the round-1 probe (`Health 0.99 / 249.99`). The comment states that a literal with more digits than a double holds is still limited by the double. |
| 1G-WR-02 | accepted | EngineAccessPolicy.cs:465-466 lists `FoundationCampLayout|Hovered(Button)` in ordinal place. The method exists with that signature (FoundationCampLayout.cs:184) and calls `_gateway.RequireThread()`. Serial Tier-1: 805/805, GraphTests included. |

## Warnings

### 2R2-WR-01: [P2] phase07.solo.repairs ends in a ReferenceError: the 1E-IN-07 fix deleted `const kits` but the evidence object still names `kits` (re-raises 1E-IN-07)

- **File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:1370` (the `run.finish(..., {..., guard, kits, steps: state.steps}, ...)` evidence object) and `:1354` (the step-5 comment). The fix is commit 734c1fa.
- **Triggering conditions:** every run of `phase07.solo.repairs`. 734c1fa deleted lines 1364-1369 at 7e314a6, which included `const kits = world(run.last(peer).input).Corpses...`. The shorthand property `kits` at the end of `repairsCase` was kept. `grep -n "\bkits\b" phase07-solo.cjs` now matches only line 1370. `kits` is not a parameter, a module binding or a global, so evaluating the object literal throws `ReferenceError: kits is not defined`.
- **Consequence:** the case does all of its rendered work first: wall build, repair, ruin, rebuild, tower order and the archer shot (a 420 000 ms allowance). It then fails at `run.finish` with a JavaScript ReferenceError, not a judged result. The required owner-7 row therefore cannot pass in 07-31 under any product state. That costs a rendered run and records a driver crash as the row's failure identity. No node test executes `repairsCase`, so `node --test` (310/310) and the round-2 candidate gates could not catch it. In addition, the step-5 comment still claims "stand-in corpses hold only their own kit", which no code now checks. That claim was the substance of 1E-IN-07.
- **Rule:** O-12 (scenarios and tooling), docs/workflow/code-review.md step 3 (runner/driver changes that break or bypass a check), R-83 (comments describe the implementation).
- **Status:** confirmed by reading and grep. I did not execute it, because rendered runs are forbidden in this round.
- **Fix:** remove `kits` from the evidence object and the kit claim from the step-5 comment:

  ```js
  // 5. The tower archer targets stand-ins, never wildlife.
  ...
      rebuildPrice, rebuilt: camp7.site(rebuilt, wall), tower: towerBuild.charged, guard, steps: state.steps},
  ```

  Consider a node smoke test that loads each rendered case body against a stub `run` and catches unbound identifiers. A lint pass with `no-undef` over `tests/scenarios/*.cjs` would also catch this whole class of error.

## Info

### 2R2-IN-01: [P3] `CampSeam_EveryActionKind_RoutesToItsHandler` cannot fail when a kind stops reaching its handler

- **File:** `src/godot-game/tests/verification/Phase07CampSeamTests.cs:521-537` (the replacement written for 1A-IN-03). It interacts with `src/godot-game/core/RunCampActions.cs:52-63` (Dispatch default arm) and the request records at `RunCampActions.Economy.cs:358-376`, `RunCampActions.Build.cs:434-437` and `RunCampActions.Clear.cs:112-115`.
- **Triggering conditions:** the test submits `{}` for every kind. It asserts that the status is not Unavailable and not Accepted, that the request is not replayed, and that the publication is unchanged.
  - Every handler's request record has only `required` members, so `Parse<T>` throws `JsonException` on `{}`. `CommitCamp` (FoundationSession.cs:1182-1185) maps that to `InvalidAction`.
  - The `Dispatch` default arm also returns `InvalidAction`, and so does `ApplyCampAction` for an unknown kind (FoundationSession.cs:660-663).
  - The test therefore sees `(InvalidAction, false)` for each kind whether it is routed to its own handler, to another kind's handler, or to no handler.
- **Consequence:** the test's name and summary claim "every camp kind routes to its own handler". If a `Dispatch` arm were deleted or swapped (for example `"camp-repair" => Upgrade(...)`), the test would still pass. Per-kind behavior is still covered by the economy, order, repair, upgrade, rebuild and clearing tests, so this is test quality only.
- **Rule:** O-11 (methods assert their claim and can fail); docs/code/review-checklist.md (names and intent).
- **Status:** confirmed by reading.
- **Fix:** give each kind a well-formed request that only its own handler refuses with a kind-specific status. For example, use an out-of-reach real site for the site kinds (`OutOfReach`), `Price` 0 for recruit (`StaleQuote`), and an unknown survivor for role. Assert that exact status per kind. Alternatively, rename the test to what it proves: "every kind is refused without effect on an empty request".

### 2R2-IN-02: [P3] After 1E-WR-02, two driver comments name coverage that does not exist

- **File:** `src/godot-game/tests/scenarios/phase07-headless-lan.cjs:141-143` and `:290-294`.
- **Triggering conditions:**
  - The fireside comment says "the panel purchase is covered by phase07.headless.people". No such row exists: the catalog's headless IDs are clock, sales, roles, gathering, hunting, safety, hauling, walls, repairs, main-tiers, guards and clearing. The `RecruitButton` panel purchase is in `phase07.headless.sales` (phase07-headless.cjs:624, 650).
  - The orders comment still says "the panel purchase is covered by guest-1's construction above and the site race of the races row". Since 4d3acd9, the site race sends `campAction` wire requests (lines 226-227), so it presses no panel.
- **Consequence:** a reader who relies on these comments will either look for a row that does not exist or believe the contested site panel press is still exercised headlessly. It is not: only the rendered `phase07.lan.sites` contest (07-31) presses two panels.
- **Rule:** R-83 (comments describe the actual implementation), O-12.
- **Status:** confirmed by reading.
- **Fix:** name `phase07.headless.sales` in the fireside comment. In the orders comment, keep only "guest-1's construction above", and add that the contested panel press is judged by the rendered `phase07.lan.sites` contest.

### 2R2-IN-03: [P3] Two inserted helpers split a doc comment from the member it documents

- **Files:**
  - `src/godot-game/tests/verification/Phase07CampSeamTests.cs:1089-1097`. `RejectFor`'s summary ("Rejects the edit atomically like RejectEdit, naming the problem it reports") now sits on top of the new `Problem` method, which therefore carries two `<summary>` elements. `RejectFor` (1097) has no documentation.
  - `src/godot-game/tests/scenarios/phase07-lan.cjs:46-57`. The three-line description of `contest` ("The Phase 6 resting-draw rule for one contested purchase ... fails with CAMP_CONTEST") now directly precedes `winnerIndexOf`'s own comment, and `contest` (57) has no comment.
- **Triggering conditions:** commit b9aff63 inserted `Problem` and commit 734c1fa inserted `winnerIndexOf`, each between an existing comment and its member.
- **Consequence:** IDE and doc tooling attach the wrong text to `Problem`, and two summaries are merged on one member. A reader of `winnerIndexOf` sees `contest`'s rule as if it described the index helper. The build stays clean because no analyzer requires documentation on private test members. `RejectFor` and `RejectEdit(problem:)` now also do nearly the same thing.
- **Rule:** R-83; docs/code/review-checklist.md (comments explain intent).
- **Status:** confirmed by reading.
- **Fix:** move each comment back to its member: put `RejectFor`'s summary above `RejectFor`, and the resting-draw rule above `contest`. Optionally fold `RejectFor` into `RejectEdit(problem: Problem(code))`.

### 2R2-IN-04: [P3] The stale-sale race's "all meat sold" assertion became a tautology

- **File:** `src/godot-game/tests/scenarios/phase07-headless-lan.cjs:186` and `:197`.
- **Triggering conditions:**
  - Before 4d3acd9, `rest` was read from the accepted press's window quantity (`sale.find(...).before.campWindow.Quantity`). Now it is the constant `stock - 3`.
  - The driver reaches line 197 only if the host's first sale was exactly 3 units, because the live-clamp sample at 179 waits for `stock - 3`. So `quantity === 3` there, and `quantity + rest === stock` cannot fail.
- **Consequence:** test quality only. The amount actually sold is still proven elsewhere: the `foodStock === 0` sample (194) and the stash-money equation (198), which is now `stock × meatPrice`. The assertion's label suggests an observed check that no longer exists.
- **Rule:** O-11 (assertions can fail), O-12.
- **Status:** confirmed by reading.
- **Fix:** delete the assertion. If an observed quantity is wanted, assert the accepted request's SaleProceeds amount from the host's `CampEvents`, or the stash `IT-10` count before and after.

### 2R2-IN-05: [P3] The `phase07.inspection` hub rows are still not reselected by `game/project.godot` or `game/KingdomZombies.csproj`

- **File:** `src/godot-game/tools/game-tests/catalog.cjs:256-260` (owner-7 `handoffActivations`: tags `phase4-handoff`, `inspection`, `asset-rendered`; no `phaseEnd`) with `catalog.json` `impact`/`impactsByTag` (2364-2382).
- **Triggering conditions:** my `select(catalog, {mode: 'phase-end', value: 8, changes: [f]})` probe. For `f` = `src/godot-game/game/project.godot` or `src/godot-game/game/KingdomZombies.csproj` it selects 0/6 `phase07.inspection` rows, while it selects 8/8 `phase07.solo` and 3/3 `phase07.lan`. These two paths map only to the `foundation` tag. Its consumers (`solo-rendered`, `lan`, `headless`) do not reach the `inspection` tag. The hub rows run the same engine project and compile the inspection code from the same csproj.
- **Consequence:** a later phase that changes engine settings (window stretch, rendering, theme defaults) or the game csproj will not re-run the six UIH forms rows at its phase end. A regression in the kept hub (D-24, O-10) would go unnoticed until a `full` run. This is the 1E-WR-01 defect class for the one input set round 1 did not list for the hub. The owner-5 `asset-pipeline.rendered` hub row has the same gap (0/1), so this may be a deliberate catalog-wide choice. The `phaseEnd: true` Phase 6 hub rows are unaffected.
- **Rule:** O-12, docs/workflow/verification.md (selection), docs/workflow/code-review.md step 3 (selection false negatives).
- **Status:** the selection gap is confirmed by the probe. Whether such a change would regress the hub is assumed.
- **Fix:** do one of the following, and extend `Phase07Catalog_RenderedInputs_ReselectRows` to cover these two paths for `phase07.inspection`:
  - add `src/godot-game/game/project.godot` and `src/godot-game/game/KingdomZombies.csproj` to the owner-7 activation `inputs`;
  - or make `foundation` (or `build`) a consumer of `inspection` in `impactsByTag`.

### Questions (not defect findings)

1. **07-SCENARIOS.md drift (out of lane, planning file).** The catalog `procedure` of the three headless LAN rows points to 07-SCENARIOS.md. Its rows 62 and 64 and note 71 still describe the pre-K-21 form: three guests, `RecruitButton` and Sell presses by guest pairs, `camp.food.stale` on the loser, and "the four peers' public camp collections are equal". The driver and the catalog `expected` text now describe a host and one guest racing over the wire. Should 07-SCENARIOS.md be brought in line in this plan, since 07-REVIEW records it as updated for the four-player variants?
2. **1A-WR-01 regression scope (lane R1 adjudicates).** `CampEvents_CommandAfterFullJournal_CaptureRestores` (Phase07ReviewTests.cs:85-98) exercises only the command commit point, through one `camp-sell`. Round 1 also named the policy phase: `RunCampPolicy.Act` appending interruption events after the step's cap. No test in this lane drives a 256-event camp through a step that interrupts a civilian. Lane R1 should confirm whether the production fix covers that path and whether a test pins it.

### Checks actually run

- `git diff 7e314a6 27c8ef9 -- <each of the 30 lane-R2 paths>`, with current text read for:
  - E160 and its helpers;
  - E164 `Contest`/`Dawn`/`Lost`;
  - the CampSeam seam tests and `RejectEdit`/`RejectFor`;
  - E145/E152 round helpers;
  - E087, E155, the Worker `Probes`/`Probed` and `DecideNow`;
  - all of `Phase07ReviewTests` and the `races`/`orders`/`spectator` functions of phase07-headless-lan.cjs;
  - `campAction`/`press`/`judgeRace`/`settle`, `repairsCase` step 5, the phase07-lan contest helpers and `hundredths()`;
  - catalog.cjs `affected`/`select`, and the catalog `impact` and `impactsByTag` blocks.
- Cross-lane reads: RunCampActions.cs `Dispatch` and the request records (Economy, Build, Clear), FoundationSession.cs `ApplyCampAction` (648-683) and `CommitCamp` (1174-1194), FoundationCampLayout.cs `Hovered`, FoundationCoordinator `RunActionFeedback`, and basic.cjs `testOptions`.
- `node --test tests/scenarios/phase07-drivers.test.cjs tests/scenarios/phase06-drivers.test.cjs tools/game-tests/catalog.test.cjs` (from `src/godot-game`): 310 tests, 310 pass, 0 fail.
- Catalog selection probes (scratchpad scripts `probe.cjs` and `probe2.cjs`): `select` phase-end 8 for 15 single changed paths, per Phase 7 run group, and the hub-row selection for `project.godot` and the csproj (2R2-IN-05, 1E-WR-01 ruling).
- Test DLL (Debug, built 2026-12-02 16:46:42, after the last source commit d0f6fc5 at 16:42:55; later commits change only `.planning/`), `PHASE1_ROOT` = the worktree, working directory in the scratchpad:
  - `--filter-class KingdomZombies.Phase1.Tests.Phase07ConvergenceTests --parallel none`: 7/7, `C10_SCOPE rows=506 parts=2 largest=32702 median_ms=3.831`;
  - `--filter-trait Tier=1 --parallel none --timeout 60s` (basic.pure's options): 805 total, 805 succeeded, 0 failed, 35 s. Output included `median_ms=1.799` and `E160_STATUSES` with NotEligible ×10.
- `grep` for undeclared and stale identifiers (`kits`, `phase07.headless.people`) and for leftover four-peer wording in the lane drivers.
- `git status --short` was empty before and after.

### Evidence limits

- No rendered, LAN window, platform or human pass was run or claimed. 2R2-WR-01 is confirmed by reading only; the rendered row was not executed.
- No strict build was run in this round; I used the existing Debug DLL. Its match to 27c8ef9 is inferred from timestamps and the absence of later source commits.
- No mutation testing beyond reading. Where a round-1 fix cites a recorded mutation (07-29-SUMMARY), I checked that the assertion could fail, but I did not re-run the mutation.
- The C-10 timing ruling rests on two local measurements (3.831 ms isolated, 1.799 ms serial Tier-1) and 07-32's recorded 7.588 ms. Behavior on a slower Linux VM is not measured.
- The human qualitative components of docs/code/review.md stay Pending. No merge is authorized.

_Reviewed: 2026-12-02_
_Reviewer: Claude (gsd-code-reviewer), lane R2_
_Depth: deep_

### Answers to round 2 questions

Merge note (executor): neither round-2 lane file carries YAML front matter, so Task 4 Step 0's front-matter check (status, per-tier counts) has nothing to read; the executor wrote no status for them. Each body is merged verbatim above, both bodies report findings, and their finding headings match the ID format with this round and lane (`2R1-`, `2R2-`). The orchestrator directed the merge and the fixes (2026-12-02); round-3 lanes are asked to write front matter again.

| Lane | Question | Ruling |
| --- | --- | --- |
| R1 | 1. D-30 opens the camp window from the cached People row while the peer is disconnected, and the next Observe closes it | Defect within D-30's intent (orchestrator ruling, 2026-12-02): the window must not open while the peer has no live session. Fixed test-first in ed944d4: `FoundationCampInteraction.Model` keeps the last observation's connection state, and `Decide` takes the world path only while connected. Regression `Phase07ReviewTests.CampWindow_PeerDisconnected_KeepsTheWindowClosed` (RED: Route.Open while disconnected). Fix-only: no snapshot, protocol, wire, action, catalog row or public type. Open for round-3 adjudication. Accepted in round 3 (lane R adjudication). |
| R2 | 1. 07-SCENARIOS.md rows 62 and 64 and note 71 still describe the pre-K-21 form | Updated in this plan (.planning only): a round-2 amendment under the D-27 amendment states that every contested purchase is a `campAction` wire request from both racers, that each race is judged on the loser's own status, unchanged loser money and one winner charge (no `camp.food.stale` copy judged headlessly), and where the single and contested panel presses are covered (phase07.headless.sales, guest-1's construction, rendered phase07.lan.sites). Accepted in round 3 (lane R adjudication). |
| R2 | 2. 1A-WR-01's regression drives only the command commit point, not a policy step that interrupts a civilian | Covered by the production fix (executor): `RunCamp.WithEvent` is the only event append path, and `ActCamp`'s policy events go through it, so every append trims to `MaximumEvents` (lane R1's 1A-WR-01 adjudication confirms this by grep). No separate regression drives a 256-event camp through an interrupting step; the command-path regression fails on the same single append rule. Open for round-3 adjudication. Accepted in round 3 (lane R adjudication). |

### Round 3 request

- Previous revision: 27c8ef9f1391bc5bbdeb39e65a9abe0d6206602a (round 2). Scope: `git diff --name-only --no-renames --diff-filter=d 27c8ef9 HEAD` without .planning/ paths, 16 paths, one lane R (src/godot-game/core 6, game/foundation 2, tests/scenarios 4, tests/verification 2, tools/game-tests 2).
- Round-2 fixes: 8 commits febfdec to a179421, every one naming its finding IDs (07-29-SUMMARY.md "Round 2 fixes"); RED-first regressions or node tests for 2R2-WR-01, 2R2-IN-05 and the D-30 ruling, and one recorded test mutation (2R2-IN-01).
- Adjudication: 1E-IN-07 is superseded by 2R2-WR-01; the other 40 round-1 rows were accepted in round 2.
- Candidate gates at a179421 (the last source revision; later commits change only .planning/): `check.cjs --pr` 2eccd29a-c254-4090-8540-32f0823d9e6b exit 0, PASS 4/4; `--group phase06.headless` 84d087e9-b477-45f9-8a5d-dd4e73e7cbdb PASS 6/6; `--group phase07.headless` 33c55ff7-8421-46da-8f5c-390bdc3938d8 PASS 15/15 (lan.races 27 096, lan.orders 41 367, lan.spectator 8 038 ms); `edge-check.cjs 7` exit 0, expected 168, no EDGE_ message; `node --test` phase07-drivers, phase06-drivers and catalog 313/313; `check.cjs --list` exit 0; MOVE_GUARD_OK 19. An earlier `--pr` ac4dcfae-936f-4ba7-a48a-1550877c6432 failed 0/4 with "Source changed during execution" because .planning/ files were edited while it ran; it carries no result.
- Awaiting adjudication (lane R): 2R1-IN-01, 2R1-IN-02, 2R2-WR-01, 2R2-IN-01, 2R2-IN-02, 2R2-IN-03, 2R2-IN-04, 2R2-IN-05, plus the round-2 question rulings above (the D-30 live-session fix in ed944d4 and the 07-SCENARIOS.md amendment).
- Request file: .local/temp/phase07-review/round-3/request.json (ignored), revision = the commit that records this request. Lane files are asked to carry the reviewer front matter (`status`, findings counts) again.

### Round 3 — lane R (16 files, reviewer model claude-opus-5-5)

# Phase 7 round 3, lane R: round-2 fixes

**Scope.** The 16 lane-R paths of `.local/temp/phase07-review/round-3/request.json`, reviewed as `git diff 27c8ef9 d02cc8c -- <lane paths>` (8 fix commits, febfdec to a179421). Where a ruling depended on it, I read the current text at d02cc8c. I followed these callers, consumers and shared inputs read-only: `RunCampSupplies.AtStash`/`StashX`, every `AtMainBuilding(` caller, the remaining `Leases.*` and `Access.Stash` sites in core, `RunCamp.WithEvent` and its callers, `FoundationCampWindow.Handle`/`Observe`/`Release`, `FoundationRoot._Process`/`ShowWorld`/`ReturnToMenu`, `FoundationWorldInput.HandleWorkspace`, catalog `select()`, and 07-SCENARIOS.md (the round-2 amendment). D-01 to D-31 are settled. Two-player coverage follows D-27.

## Summary

- **Adjudication.** All 8 request IDs are accepted, and so are the D-30 live-session fix (ed944d4) and the three round-2 question rulings. Every Fixed row matches its commit. Each row that has a regression either passes or was shown to fail without its fix (details in the table).
- **New defects.** None at P0, P1 or P2. One P3 (3R-IN-01): the new finish-evidence guard for 2R2-WR-01 misses an undeclared identifier that is followed by ` :`, for example a ternary consequent. A synthetic probe confirms this. The guard still catches the 2R2-WR-01 shape.
- **Production code.** The production changes are behavior-preserving. The 2R1-IN-02 fold and the 2R1-IN-01 doc moves change no behavior. The D-30 change narrows exactly one path. I found no production defect.

### Adjudication

| ID | accepted or rejected | reason |
| --- | --- | --- |
| 2R1-IN-01 | accepted | 3309bf4 moves each displaced summary back onto its member. `Ordinary()` has its summary again (RunPopulation.cs:174) and `Leased` keeps one. `ValidateLoot` has its summary again (RunCampPeople.cs:265-271), so `MaximumStage` keeps only its own. `PlaceSiteOrder` has its summary again (FoundationCampWindow.cs:724), so `CampFeedback` keeps only its own. The Trip summary says "cached per food and cargo" (RunCampDuty.Gather.cs:51-53). My scratchpad scan of core, game and tests/verification for one `///` block with two `<summary>` elements finds nothing outside the string literals of ContinuationIndentAnalyzerTests, which are embedded test inputs. |
| 2R1-IN-02 | accepted | c5389ef makes `RunCampActions.AtMainBuilding` delegate to `RunCampSupplies.AtStash`. The expression is identical, so the change is behavior-preserving. The People row (RunCampPeople.cs:161), the scope header (RunProjections.Camp.cs:122) and all eight purchase and eligibility checks in Economy now call it. `Contributors` (RunCampSites.cs:267), `Counts` (RunCampPeople.cs:199), `TargetStatus` (Economy.cs:178) and `Candidates` (RunPopulation.cs:183-184) call `RunPopulation.Leased`. A grep for `Leases.Any`/`Access.Stash` in core leaves only Phase 6 sites (FoundationSession, RunExternalAccess, RunItemActions) and lookups of the lease slot or binding (`FirstOrDefault`), which test no rule. `NewRecruit` (Economy.cs:97-99) still looks up the stash anchor with no main-building fallback, but `AtStash` already requires that anchor, so it cannot diverge. D-30's two reach copies are now one rule. |
| 2R2-WR-01 | accepted | febfdec removes `kits` from the `repairsCase` evidence and the stand-in-kit claim from the step-5 comment. No `kits` remains in phase07-solo.cjs, and catalog.json makes no kit claim. The guard `RenderedDrivers_FinishEvidence_NamesDeclaredValues` can fail: I re-ran its logic in the scratchpad over `git show 27c8ef9:…/phase07-solo.cjs` and it reports `["repairsCase:kits"]`. The current phase07-solo.cjs (8 finishes) and phase07-lan.cjs (3) report none. The array-destructuring addition to `declaredNames` (0c9a442) adds real declarations only. One precision gap remains in the guard (3R-IN-01). It does not affect this row. |
| 2R2-IN-01 | accepted | e949f4e adds `RouteRequests` (Phase07CampSeamTests.cs:949-984). It sends each kind's distinguishing request under all 8 kinds. It asserts that `status == expected` holds exactly when the kind is the request's own, with no replay, and that the publication is the same object. The route kinds must equal `RunCamp.ActionKinds`. A deleted arm turns the own kind's answer into InvalidAction. A swapped arm makes another kind return the own status, or the own kind return a different one. Either fails. This matches the recorded mutation (`camp-upgrade request under camp-repair: StaleQuote`). A lenient `Parse` would make recruit answer StaleQuote to the site requests, so the passing test also shows that the request records reject unknown members. Tier-1 run: passes. |
| 2R2-IN-02 | accepted | 1bb83cd changes the fireside comment (phase07-headless-lan.cjs:141-143) to name `phase07.headless.sales`, whose `RecruitButton` presses are at phase07-headless.cjs:624, 650. The orders comment (290-294) keeps guest-1's construction, which is a panel `press` on `orderControl('camp-build')` at :270. The contested panel press is now attributed to the rendered `phase07.lan.sites` case (`sites()`, phase07-lan.cjs:307, `contest` at :345). |
| 2R2-IN-03 | accepted | e949f4e moves `RejectFor`'s summary back above `RejectFor`, and `Problem` keeps one summary. 0c9a442 moves the resting-draw rule back above `contest` (phase07-lan.cjs:54-57), and `winnerIndexOf` keeps its own comment. |
| 2R2-IN-04 | accepted | 1bb83cd removes the tautology and asserts `stashAfter - stashBefore === stock * meatPrice` (phase07-headless-lan.cjs:197-198). `stashBefore` is sampled before the host's first sale and `stashAfter` after both sales, so this can fail if either sale books the wrong quantity or price. No purchase between those samples moves stash money. `quantity` is still used by the increase loop, and `rest` by the wire requests. |
| 2R2-IN-05 | accepted | a179421 adds `game/project.godot` and `game/KingdomZombies.csproj` to the owner-7 activation `inputs` (catalog.cjs:255-262), and the node tests pin both. Hub rows are generated at load time, so catalog.json holds no stale copy. My probe (`select` phase-end 8) picks 6/6 hub rows for each path, and for `game/inspection/*`, `content/pack-index.json` and `game/assets/*`. A change under `game/foundation/*` picks 0/6, which is consistent with the hub not running foundation code. |
| D-30 fix ed944d4 (`CampWindow_PeerDisconnected_KeepsTheWindowClosed`) | accepted | `Observe` records `Connected` (FoundationCampInteraction.cs:210). `Decide` takes the world path only when `Current is null && Connected && worldAtMainBuilding` (:240). The window passes `connected = CanDrive && !WaitingForHost` (FoundationRoot.cs:406-407), so a disconnected, waiting or spectating peer never opens from the cached row. The regression (Phase07ReviewTests.cs:373-384) fails at its first `Decide` without `&& Connected`, which matches the recorded RED, and it checks that a reconnect restores the path. I checked one residue. `Reset` (via `Release` in `ReturnToMenu`) clears `Current` but not `Connected` or the window's `_readback`. This is unreachable: `Observe` runs in the same `_Process` in which the coordinator first reports Ready (FoundationRoot.cs:155, 175-178), and E reaches the window only after `ShowWorld` has attached the world (`_identity`, FoundationWorldInput.cs:221). So it is not raised. |
| Round-2 R1 question 1 ruling (D-30 needs a live session) | accepted | Implemented exactly as the ruling states. Fix-only: no snapshot, protocol, wire, action, catalog row or public type changes (the diff touches only the model and one test). |
| Round-2 R2 question 1 ruling (07-SCENARIOS.md amendment) | accepted | The round-2 amendment (07-SCENARIOS.md:60) matches the driver. Both racers send wire requests. Each race is judged on the loser's status, unchanged loser money and one winner charge. The stale-sale loser sees stock 0. No `camp.food.stale` copy is judged headlessly. It names the single and contested panel-press coverage that 2R2-IN-02 now names in the driver. |
| Round-2 R2 question 2 ruling (1A-WR-01 policy path) | accepted | `RunCamp.WithEvent` (RunCamp.cs:155-162) is the only append path. Its private `WithEvents` is used only by the retention prune. The policy interruptions (RunCampPolicy.cs:434-436), the dawn events (RunCampClock.cs:242), the site, territory and payment events and every command go through it. So the command-path regression fails on the same single cap rule. |

## Info

### 3R-IN-01: [P3] The finish-evidence guard skips any identifier followed by ` :`, so a ternary consequent can still name an undeclared value

- **File and line:** `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:751-756` (`evidenceReads`). The test is `RenderedDrivers_FinishEvidence_NamesDeclaredValues` (:759), added by febfdec for 2R2-WR-01.
- **Triggering conditions:** `evidenceReads` keeps a free identifier only when it is not followed by optional whitespace and a colon (`(?![\w$])(?!\s*:)`). That rule is meant to drop object keys. It also drops a ternary consequent (`cond ? kits : null`), a `case` label and a nested key-value operand. Probe: in the scratchpad I re-ran the test's own `stripped`, `declaredNames`, `callArguments` and `evidenceReads` over a synthetic driver whose finish evidence is `{shots, kit: shots > 0 ? kits : null, steps: state.steps}`, with `kits` declared nowhere. The result was `missing []`.
- **Consequence:** test quality only. The comment above the test (:757-758) says "every evidence identifier must be declared". A case that reintroduces the 2R2-WR-01 defect inside a conditional evidence value would pass `node --test` and the candidate gates. It would then throw a ReferenceError only at `run.finish`, after its full rendered run in 07-31. That is the cost 2R2-WR-01 described. The current drivers have no such instance, and the exact 2R2-WR-01 shape (a shorthand property) is caught.
- **Rule:** O-11 (a guard asserts its claim and can fail), O-12 (driver checks have no false-positive pass), docs/workflow/code-review.md step 3.
- **Status:** the false negative is confirmed by a synthetic probe. No current driver triggers it.
- **Suggested correction:** drop only object keys. First remove each key that directly follows `{` or `,`, for example `text.replace(/([{,]\s*)[A-Za-z_$][\w$]*\s*:/g, '$1')`. Then match free identifiers without the `(?!\s*:)` lookahead. A ternary consequent (`? kits :`) is then kept, and so is a shorthand property. Add a node case with a ternary consequent to pin it.

### Questions (not defect findings)

None.

### Checks actually run

- Read `request.json`, 07-REVIEW.md (brief, the round-1 and round-2 rulings, the round-2 lane bodies, the round-3 request and the dispositions), code-review.md, review-checklist.md, review.md and 07-CONTEXT.md in full. I read 07-SCENARIOS.md's headless LAN section and amendments. I read the 07-29-SUMMARY "Round 2 fixes", RED outputs, mutation record and move record. I consulted the SPEC, UI-SPEC, REQUIREMENTS and the 07-26/28/32 SUMMARY files only where a ruling needed them; no ruling here depended on them beyond D-27 and D-30.
- `git log 27c8ef9..d02cc8c`, `git diff --stat`, and the full `git diff 27c8ef9 d02cc8c` for the 16 lane paths and 07-SCENARIOS.md. I compared commit times with the test DLL time.
- Greps over core and game:
  - `Leases.(Any|FirstOrDefault|…)`, `Access.Stash` and `AtMainBuilding(`;
  - `WithEvent(`/`WithEvents(`;
  - `.Observe(`/`.Decide(`/`Connected`;
  - `kits`/`own kit` in phase07-solo.cjs and catalog.json;
  - `RecruitButton` in phase07-headless.cjs.
- Scratchpad scripts:
  - `stacked.cjs`: a scan for stacked `<summary>` elements;
  - `red.cjs`: re-runs the finish-evidence guard logic, extracted from the test file, over the 27c8ef9 phase07-solo.cjs (`["repairsCase:kits"]`), the current solo and LAN drivers (none) and `probe-driver.cjs` (3R-IN-01: none, a false negative).
- Catalog probes with `node -e` (`select` phase-end 8): hub-row selection for project.godot, the csproj, `game/inspection/InspectionHub.cs`, `content/pack-index.json`, `game/assets/*` and two `game/foundation/*.cs` paths.
- `node --test tests/scenarios/phase07-drivers.test.cjs tests/scenarios/phase06-drivers.test.cjs tools/game-tests/catalog.test.cjs` (from src/godot-game): 313 tests, 313 pass, 0 fail.
- Tier-1 from the existing Debug DLL, built 2026-12-02 17:27:28, after the last source commit a179421 at 17:21:32. `PHASE1_ROOT` was the worktree, the working directory was the scratchpad, and the options were `--filter-class *Phase07CampSeamTests --filter-class *Phase07ReviewTests --parallel none`. Result: 40 total, 40 succeeded, 0 failed, 0 skipped.
- `git status --short` was empty after the checks.
- Not run: the strict build, the full Tier-1 suite, `edge-check.cjs`, any headless, rendered or LAN group, and the recorded 2R2-IN-01 mutation (verified by reading only).

### Evidence limits

- This is an AI review of lane R at d02cc8c only. It supplies no rendered, LAN window, platform or human pass. The human qualitative components of docs/code/review.md stay Pending, and no merge is authorized.
- The test DLL was matched to the source by timestamp, not by a fresh build.
- I did not re-run 2R2-IN-04's headless run or the cited gates (`--pr` 2eccd29a…, `phase07.headless` 33c55ff7…); they are quoted from 07-REVIEW.md.
- `phase07.solo.repairs` and the `phase07.lan.sites` contest that 2R2-IN-02 now cites remain unexecuted until 07-31.
- The ruling that the `Reset`/`Connected` residue cannot be reached rests on reading the Godot frame order (`_Input` before `_Process`, coordinator Ready and `Observe` in the same `_Process`). It was not observed in a running game.
- O-14 exclusions were respected.

_Reviewed: 2026-12-02_
_Reviewer: Claude (gsd-code-reviewer), lane R, round 3_
_Depth: deep_

### Round 3 merge record

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, matching its one `3R-IN-` heading. MERGED_OK 3 1; the body above is verbatim.
- Adjudication copied into Dispositions: the 8 round-2 rows read "Accepted in round" 3. The D-30 live-session fix (ed944d4) and the three round-2 question rulings were accepted in round 3 (see "Answers to round 2 questions").
- Lane R asked no questions. Review rows K-05, K-08, K-10, K-14 and K-16 stay Reviewed from round 1; no round-3 finding names them.
- 3R-IN-01 (P3) is Fixed test-first in bf29554 (Dispositions).

### Round 4 request

- Previous revision: d02cc8c7a03e4d8d58ccc07ce2733ed71b22b6f8 (round 3). Scope: `git diff --name-only --no-renames --diff-filter=d d02cc8c HEAD` without .planning/ paths, 1 path, one lane R (src/godot-game/tests/scenarios/phase07-drivers.test.cjs).
- Round-3 fix: bf29554 (3R-IN-01), RED-first node test RenderedDrivers_EvidenceReads_KeepTernaryConsequent.
- Candidate gates at bf29554 (the last source revision; later commits change only .planning/): `check.cjs --pr` a117ba61-5744-489c-a9c0-7f9987c34de3 exit 0, PASS 4/4; `--group phase06.headless` 3387a330-fe27-4a89-936c-15a131178327 PASS 6/6; `--group phase07.headless` c3da1416-e640-42a0-ad97-fc3cac120c6e PASS 15/15; `edge-check.cjs 7` expected 168, no EDGE_ message; `node --test` phase07-drivers, phase06-drivers and catalog 314/314; `check.cjs --list` exit 0; MOVE_GUARD_OK 19.
- Awaiting adjudication (lane R): 3R-IN-01.
- Request file: .local/temp/phase07-review/round-4/request.json (ignored), revision = the commit that records this request. Lane files must carry the reviewer front matter (`status`, findings counts), which the close path reads.

### Round 4 — lane R (1 file, reviewer model claude-opus-5-5)

# Phase 7 round 4, lane R: round-3 fix

**Scope.** The one lane-R path of `.local/temp/phase07-review/round-4/request.json`, reviewed as `git diff d02cc8c cfcc9bc -- src/godot-game/tests/scenarios/phase07-drivers.test.cjs`. The only source commit in the range is bf29554; cfcc9bc changes only .planning/. I read the current `stripped`, `declaredNames`, `callArguments`, `evidenceReads`, `RenderedDrivers_EvidenceReads_KeepTernaryConsequent` and `RenderedDrivers_FinishEvidence_NamesDeclaredValues` (phase07-drivers.test.cjs:70-74, 669-805). I followed these consumers and shared inputs read-only: every `run.finish(` call in phase07-solo.cjs (8) and phase07-lan.cjs (3), and `finish(state, id, peers, start, observations, pictures)` in phase06-rendered.cjs:414. D-01 to D-31 are settled.

## Summary

- **Adjudication.** 3R-IN-01 is accepted. bf29554 removes only a key that directly follows `{` or `,`, then reads every free identifier. The new node test pins the ternary consequent and fails on the d02cc8c `evidenceReads`. The 2R2-WR-01 shape (`repairsCase:kits` in the 27c8ef9 phase07-solo.cjs) is still caught.
- **Forms the drivers use.** I checked each form against the guard's own extracted code, with one undeclared name per probe. These are all caught: a shorthand property, `key: value`, a member read, a ternary consequent, a ternary alternate, a ternary inside a nested object, a nested object (key or shorthand), the first or second call argument, an arrow body, an evidence array, a comparison, `?.`, `??`, `.length` and a plain pictures-array element. Over the current drivers the guard reports no name: solo 8/8 finishes clean, LAN 3/3 clean. So it does not falsely flag the current drivers.
- **Template literals.** These are not checked, because `stripped` replaces a whole template literal, including `${…}`, with `''`. The drivers use no template literal in code: every backtick in phase07-solo.cjs and phase07-lan.cjs is in a comment. So this is not raised.
- **New defect.** One P3 (4R-IN-01). A spread operand (`...name`) is never read, because of the `(?<![\w$.])` lookbehind that bf29554 kept. The drivers do use this form: 4 of their 11 finish calls spread a name into the pictures argument.

### Adjudication

| ID | accepted or rejected | reason |
| --- | --- | --- |
| 3R-IN-01 | accepted | bf29554 (phase07-drivers.test.cjs:753-754) applies `text.replace(/([{,]\s*)[A-Za-z_$][\w$]*\s*:/g, '$1')` and then matches free identifiers without the `(?!\s*:)` lookahead, as the round-3 correction suggested. **Regression:** `RenderedDrivers_EvidenceReads_KeepTernaryConsequent` (:759-763). I ran the d02cc8c `evidenceReads`, extracted from `git show d02cc8c:…`, over the test's inputs. It drops `kits` from `shots > 0 ? kits : null`, and `b` from `{first: a ? b : c, …}`. So both assertions fail before the fix, which matches the recorded RED. Both pass after it. **Still catches 2R2-WR-01:** the current guard, run over `git show 27c8ef9:…/phase07-solo.cjs`, reports `["repairsCase:kits"]`. **No false drops in valid JS:** the key strip can drop only an identifier that directly follows `{` or `,` and is followed by `:`. In an expression, that is only an object key or a destructuring key, because a ternary consequent follows `?` and a conditional operand cannot contain a bare comma. **No false flags:** current drivers report `missing []`, and `node --test` passes 314/314. |

## Info

### 4R-IN-01: [P3] The finish-evidence guard never reads a spread operand, and the drivers spread names into 4 of their 11 finish calls

- **File and line:** `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:754` (`evidenceReads`, the lookbehind `(?<![\w$.])` in `/(?<![\w$.])([A-Za-z_$][\w$]*)(?![\w$])/g`). Consumer: `RenderedDrivers_FinishEvidence_NamesDeclaredValues` (:767-790), which checks `parts.slice(1)`, that is, both the observations and the pictures arguments.
- **Triggering conditions:**
  - The lookbehind rejects an identifier preceded by `.`, so that property names are skipped. It also rejects the operand of the spread `...`, whose last character is `.`.
  - The current drivers spread a local into the pictures argument of `run.finish` at phase07-solo.cjs:946 (`...recruitPictures`), phase07-lan.cjs:222 (`...full`), :301 (`...pictures`) and :377 (`...opened, ...finals`).
  - The guard's `reads` output for peopleCase leaves out `recruitPictures`, although `final` and `headerShot` from the same array are kept.
  - **Probe:** I extracted the guard functions from the current file into the scratchpad and ran the guard's own loop over a synthetic case in which `kits` is declared nowhere. The guard reports nothing (`MISSED`) for `[shot, ...kits]`, `{withdrawn, ...kits}` and `[shot, ...kits.map(x => x)]`. It reports `kits` for `[shot, kits]`.
- **Consequence:** test quality only. The names the drivers spread today are all declared (solo:854; lan:200, 297, 331, 373). A rename or misspelling of one of them is a realistic edit, for example a renamed `recruitPictures` or `finals`. It would pass `node --test` and the candidate gates. Evaluating the `run.finish` arguments would then throw a ReferenceError, only after the whole rendered case has run in 07-31. 2R2-WR-01 named exactly this cost, and the test comment (:765-766) and the `evidenceReads` comment (:750, "every free identifier") claim to prevent it.
- **Rule:** O-11 (a guard asserts its claim and can fail), O-12 (driver checks have no false-positive pass), docs/workflow/code-review.md step 3.
- **Status:** the false negative is confirmed by a synthetic probe. The drivers use this form, but no current driver triggers the defect.
- **Suggested correction:** turn spreads into whitespace before matching, while still skipping a single-dot property access. For example, `const values = text.replace(/([{,]\s*)[A-Za-z_$][\w$]*\s*:/g, '$1').replace(/\.\.\./g, ' ');`. A scratchpad check of this form gives `['shot', 'kits']` for `[shot, ...kits]` and `['a', 'kits', 'c']` for `{a, ...kits, b: c.d}`, and leaves the 3R-IN-01 inputs unchanged. Add a case such as `evidenceReads(' [shot, ...kits]')` to `RenderedDrivers_EvidenceReads_KeepTernaryConsequent`, or to a sibling test, to pin it.

### Questions (not defect findings)

None. I note one accepted precision limit here, not as a finding. `declaredNames` is scope-insensitive within a case function. A name that is declared only in a sibling block, for example a `const` inside a loop body, satisfies the guard even when the finish call cannot see it (probe: `MISSED`). Closing this would need a real parser rather than a regex, and the 2R2-WR-01 defect class (a name declared nowhere) is caught. I record it as a limit of the guard, not as a defect.

### Checks actually run

- Read `request.json`. Read the round-3 R.md, and the review brief of 07-REVIEW.md: authorities, O-01 to O-14, finding format and evidence limits. Read the round-3 lane body, merge record, round-4 request and Dispositions rows, and the 07-29-SUMMARY "Round 3" section (RED output, candidate gates). Read docs/workflow/code-review.md, docs/code/review-checklist.md and docs/code/review.md. Read the 07-CONTEXT decision list (D-20 to D-31). The SPEC, UI-SPEC, SCENARIOS, REQUIREMENTS and the 07-26/28/32 SUMMARY files have no bearing on this one test-file guard, and no ruling here depends on them.
- `git log --oneline d02cc8c..cfcc9bc` (bf29554, cfcc9bc), `git diff --stat`, and `git diff d02cc8c cfcc9bc` for the lane path and the two .planning files.
- Greps:
  - `run.finish`, spread operands and backticks in phase07-solo.cjs and phase07-lan.cjs;
  - the declarations of the spread names;
  - `finish` in phase06-rendered.cjs.
- Scratchpad scripts (`r4/extract.cjs` and `r4/probe.cjs`). They extract `stripped`, `declaredNames`, `keywords`, `callArguments` and `evidenceReads` from a given test-file revision, then apply the guard's own finish loop:
  - over the current solo and LAN drivers, printing every finish's arguments and reads: missing `[]`, `[]`;
  - over `git show 27c8ef9:…/phase07-solo.cjs`: `["repairsCase:kits"]`;
  - over 22 synthetic evidence forms, against the d02cc8c and the cfcc9bc guard. The ternary-consequent forms change from MISSED to caught. The spread, template-literal and block-scope forms are MISSED in both.
- An inline `node -e` check of the suggested spread correction.
- `node --test tests/scenarios/phase07-drivers.test.cjs tests/scenarios/phase06-drivers.test.cjs tools/game-tests/catalog.test.cjs` (from src/godot-game): 314 tests, 314 pass, 0 fail.
- Not run: the strict build, Tier-1, `edge-check.cjs`, `check.cjs`, and any headless, rendered or LAN group. The 07-29-SUMMARY candidate gates at bf29554 are quoted, not re-run.

### Evidence limits

- This is an AI review of lane R at cfcc9bc only. It supplies no rendered, LAN window, platform or human pass. The human qualitative components of docs/code/review.md stay Pending, and no merge is authorized.
- The guard probes run code extracted from the test file, not the `node --test` harness. The current-driver results match the passing harness run.
- No rendered case has run (O-14, 07-31). So the ReferenceError consequence in 4R-IN-01 is inferred from JavaScript evaluation order, not observed.
- `escape` in windowCase's evidence is filtered as a global (`entry in globalThis`). This is correct for this guard's purpose, because an undeclared global name would not throw.
- O-14 exclusions were respected.

_Reviewed: 2026-12-02_
_Reviewer: Claude (gsd-code-reviewer), lane R, round 4_
_Depth: deep_

### Round 4 merge record

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, matching its one `4R-IN-` heading. MERGED_OK 4 1; the body above is verbatim.
- Adjudication copied into Dispositions: 3R-IN-01 reads "Accepted in round" 4.
- Lane R asked no questions; its one noted precision limit (`declaredNames` is scope-insensitive within a case function) is recorded by the lane as an accepted limit, not a finding. Review rows K-05, K-08, K-10, K-14 and K-16 stay Reviewed from round 1; no round-4 finding names them.
- 4R-IN-01 (P3) is Fixed test-first (Dispositions). By orchestrator direction the fix replaces the regular-expression guard with a small tokenizer, so that one fix covers every identifier-reading form of a finish evidence expression rather than one form per round.

### Round 5 request

- Previous revision: cfcc9bcd2c284207953a46d7a403c2ddfa0d903e (round 4). Scope: `git diff --name-only --no-renames --diff-filter=d cfcc9bc HEAD` without .planning/ paths, 1 path, one lane R (src/godot-game/tests/scenarios/phase07-drivers.test.cjs).
- Round-4 fix: 181ecdc (4R-IN-01). By orchestrator direction it replaces the regular-expression guard with a small tokenizer (`tokenize`, a token `callArguments` and `tokenReads`), so that one fix covers every identifier-reading form of a finish evidence expression: spread operands, template interpolations, computed keys, shorthand, `key: value`, ternaries, calls, member roots and arrow bodies. RED-first node test RenderedDrivers_FinishEvidence_ReadsEveryForm (36 forms; 13 of the 35 present at RED failed on the cfcc9bc guard).
- Candidate gates at 181ecdc (the last source revision; later commits change only .planning/): `check.cjs --pr` 4471e32f-547a-442d-b6ec-300fb17c4070 exit 0, PASS 4/4; `--group phase06.headless` d021002e-4174-4d3d-a24d-96e8e3ec055d PASS 6/6; `--group phase07.headless` 4b03c283-3ebf-4352-bbac-1911f68b2f0b PASS 15/15; `edge-check.cjs 7` expected 168, no EDGE_ message; `node --test` phase07-drivers, phase06-drivers and catalog 351/351; `check.cjs --list` exit 0; MOVE_GUARD_OK 19.
- Awaiting adjudication (lane R): 4R-IN-01.
- Request file: .local/temp/phase07-review/round-5/request.json (ignored), revision = the commit that records this request. Lane files must carry the reviewer front matter (`status`, findings counts), which the close path reads. Round 5 is the last round the plan allows (Task 4 Step 2).

### Round 5 — lane R (1 file, reviewer model claude-opus-5-5)

# Phase 7 round 5, lane R: round-4 fix (tokenizing finish-evidence guard)

**Scope.** This review covers the one lane-R path of `.local/temp/phase07-review/round-5/request.json`, reviewed as `git diff cfcc9bc 54f1965 -- src/godot-game/tests/scenarios/phase07-drivers.test.cjs`. The only source commit in the range is 181ecdc18720ff19780856ec18b3658338919d06. It changes only this file. 54f1965 changes only `.planning/`.

I read the new `operators`, `regexAfter`, `closers`, `tokenize`, token `callArguments`, `notReads`, `blockAfter`, `tokenReads`, `evidenceReads` and `finishEvidence`, and the tests `RenderedDrivers_FinishEvidence_NamesDeclaredValues` and `RenderedDrivers_FinishEvidence_ReadsEveryForm` (phase07-drivers.test.cjs:731-995). I also read the unchanged shared inputs `stripped` (:70-74), `declaredNames` and `keywords` (:669-686).

I followed these consumers and inputs read-only:
- every `run.finish(` in phase07-solo.cjs (8) and phase07-lan.cjs (3);
- `finish` in phase06-rendered.cjs;
- the 27c8ef9 phase07-solo.cjs.

## Summary

- **Adjudication.** 4R-IN-01 is accepted. The guard now tokenizes the driver source. Spread operands are read (`recruitPictures`, `full`, `pictures`, `opened` and `finals` now appear in the reads of the four spread finishes), and so are template interpolations. The new 36-row test fails on the cfcc9bc guard exactly as the 07-29-SUMMARY RED record says, and it passes now.
- **Honesty.**
  - The guard still reports `["repairsCase:kits"]` on the 27c8ef9 phase07-solo.cjs.
  - It reports nothing on the current drivers: solo `{"count":8,"missing":[]}`, LAN `{"count":3,"missing":[]}`.
  - Each of 10 one-name mutations of the current drivers' evidence is reported exactly once, under the right case. These include renamed spread operands, a member root, an optional-chain root, an arrow callee root, a ternary consequent and a template interpolation.
- **Tokenizer and reads checked against a real parser.**
  - Over all 54 `.cjs` files under tests/scenarios, tools/game-tests, tools/gameplay-checks and tools/lan-checks, `tokenize` gives exactly the name and keyword tokens of Node's bundled acorn 8.18.0, at the same source offsets, with no divergence. That includes the regex-heavy test files.
  - For each of the 28,022 call arguments in those files, `tokenReads` over that argument's tokens equals acorn's identifier references, counted with multiplicity: 0 missed, 0 extra.
  - So no form the drivers use, or the forms used across the repository's own JavaScript, is misread.
- **New defects.** None. The only remaining misreads I could build need forms that no driver uses and that a driver author would not realistically put in evidence: a postfix `++ /` division, a class body, a block after optional `catch {`, and a property named like `.in` followed by a division. The brief excludes these.

### Adjudication

| ID | accepted or rejected | reason |
| --- | --- | --- |
| 4R-IN-01 | accepted | **Fix (181ecdc).** It replaces the regular-expression `evidenceReads` with `tokenize` (phase07-drivers.test.cjs:740-829), a token `callArguments` (:832-849) and `tokenReads` (:858-886). The spread `...` is now one punct token, so the following name is read: the lookbehind that caused the defect is gone. **Regression:** `RenderedDrivers_FinishEvidence_ReadsEveryForm` (:946-995) has 36 rows. I extracted the cfcc9bc `stripped`, `declaredNames`, `keywords`, `callArguments` and `evidenceReads` from `git show cfcc9bc:…`. With the cfcc9bc finish loop, 13 of the 35 RED-time rows fail on them. Missed reads: the 4 spreads and 4 template rows. False reads: arrow block body (`const`), block comment, line comment, regular expression and method name. This matches 07-29-SUMMARY.md:351. All 36 rows pass on the current guard, and the 36th row also passes on the old guard. **Still catches 2R2-WR-01:** the current `finishEvidence` over `git show 27c8ef9:…/phase07-solo.cjs` reports `["repairsCase:kits"]`. **Renamed spread operand:** it reports `peopleCase:recruitPicturez`, `sites:finalz`, `purchase:fulls` and `sales:stashAfters`. **No false flags:** the current drivers report `missing []`. `node --test` passes 351/351 on the request's three files and 372/372 on every `*.test.cjs` in tests/scenarios and tools/game-tests. |

### Questions (not defect findings)

None. These are recorded as accepted precision limits, not findings:
- `tokenReads` returns binding names as well as reads: arrow parameters and `const` names inside an arrow block body. `finishEvidence` relies on `declaredNames` over the case text to cover them, as in the LAN sites finish, where `draw` is read and also declared by `draw =>`. The `tokenReads` comment says "every free identifier", which is slightly narrower than what it returns. The combined behavior is correct on every probe.
- The `typeof operand` row makes `typeof kits` count as a read, although `typeof` of an undeclared name does not throw. I accept this strictness, because such a check in a case is always a bug.
- `declaredNames` was not changed in this round. It is still scope-insensitive within a case and misses nested destructuring declarations (round-4 note). It now runs on token text, where literals become `0`. This drops false declarations from inline comments and regular expressions. I found no realistic form that it now loses.

### Checks actually run

- Read `request.json`, the round-4 R.md and the 07-REVIEW.md review brief (authorities, O-01 to O-14, finding format and evidence limits). Also read the Round 4 merge record, the Round 5 request, the Dispositions table and the 07-29-SUMMARY "Round 4 fix" and RED sections, plus docs/workflow/code-review.md, docs/code/review-checklist.md and docs/code/review.md. The 07-CONTEXT, SPEC, UI-SPEC, SCENARIOS, REQUIREMENTS and the 07-26, 07-28 and 07-32 SUMMARY files have no bearing on this test-only guard. No ruling here depends on them.
- `git rev-parse`, `git log`, `git show --stat 181ecdc` and `git show --stat 54f1965`, and `git diff cfcc9bc 54f1965` for the lane path. I confirmed that the worktree file equals 54f1965.
- Scratchpad scripts in `C:/Users/User/AppData/Local/Temp/claude/e89c243faecf3e0c/6bd47f52-555c-4a35-85da-a74a6c807a71/scratchpad/r5/`:
  - `extract.cjs` and `oldguard.cjs`: the current and the cfcc9bc guard, extracted from the committed test text.
  - `drivers.cjs`: the current, 27c8ef9 and LAN drivers, with the reads of each finish.
  - `probe.cjs`: the 36 rows plus 56 extra forms on both guards. The current guard has 0 failures.
  - `mutate.cjs`: 10 one-name driver mutations.
  - `acorn-check.cjs`, `stress.cjs` and `reads-stress.cjs`: comparisons against acorn, run with `node --expose-internals`.
- `node --test` (from src/godot-game):
  - `tests/scenarios/*.test.cjs tools/game-tests/*.test.cjs`: 372/372 pass.
  - `phase07-drivers`, `phase06-drivers` and `catalog`: 351/351 pass.
  - the guard tests by name pattern: 41/41 pass.
- Not run: the strict build, Tier-1, `edge-check.cjs`, `check.cjs`, and any headless, rendered, LAN window or binding-writer command. The 07-29 candidate gates at 181ecdc are quoted from 07-REVIEW.md, not re-run.

### Evidence limits

- This is an AI review of lane R at 54f1965 only. It supplies no rendered, LAN window, platform or human pass. The human qualitative components of docs/code/review.md stay Pending, and no merge is authorized.
- The probes run guard code extracted from the test file, not the `node --test` harness. The current-driver and row results match the passing harness run.
- The acorn comparison establishes token and read agreement on the repository's existing JavaScript and on synthetic forms. It cannot cover every JavaScript form a future driver might add.
- No rendered case has run (O-14, 07-31), so the ReferenceError the guard prevents is inferred from JavaScript evaluation order, not observed.
- O-14 exclusions were respected.

_Reviewed: 2026-12-02_
_Reviewer: Claude (gsd-code-reviewer), lane R, round 5_
_Depth: deep_

### Round 5 merge record

- Lane R's file carries reviewer front matter: `status: clean`, findings critical 0, warning 0, info 0, total 0, with no finding heading. MERGED_OK 5 1; the body above is verbatim.
- Adjudication copied into Dispositions: 4R-IN-01 reads "Accepted in round" 5.
- Lane R asked no questions. The precision limits it notes are recorded by the lane as accepted limits, not findings. Review rows K-05, K-08, K-10, K-14 and K-16 stay Reviewed from round 1; no round-5 finding names them.
- Close path (Task 4 Step 2): the one lane of round 5 is clean, every Dispositions row has an acceptance round or a superseded marker, and `git diff --name-only 54f1965b345c7294a1fa82719c0ae8f235fadfa9 HEAD` lists no path outside .planning/.

## Dispositions

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| 1A-WR-01 | P2 | Fixed | src/godot-game/core/RunCamp.cs | a2c0ad9 (test f59d9ee) | Phase07ReviewTests.CampEvents_CommandAfterFullJournal_CaptureRestores (RED: 257 events) | 2 |
| 1A-IN-01 | P3 | Fixed | src/godot-game/core/RunPopulation.cs, src/godot-game/core/RunProjections.Camp.cs, src/godot-game/core/RunCampPeople.cs | 9a9dcbc | Phase07ReviewTests.SurvivorIds_NonCanonicalOrdinal_RejectAtomically (RED: survivor-002 restored) | 2 |
| 1A-IN-02 | P3 | Fixed | src/godot-game/core/RunCampDefinitions.cs, src/godot-game/core/RunCampClock.cs, src/godot-game/core/RunCamp.cs, src/godot-game/tests/verification/Phase07CampDefinitionsTests.cs (RejectChange internal) | d8d30a2 (test 9a9dcbc) | Phase07ReviewTests.OpeningDay_OtherThanOne_RejectsTheDefinitions (RED: initialDay 2 loaded) | 2 |
| 1A-IN-03 | P3 | Fixed | src/godot-game/core/RunCampActions.cs, src/godot-game/tests/verification/Phase07CampSeamTests.cs | 777a28b | Dead code removed (strict build); CampSeam_EveryActionKind_RoutesToItsHandler and CampSeam_Eligibilities_ListNoUnavailableKind replace the two methods over the empty StubKinds | 2 |
| 1B-WR-01 | P2 | Fixed | src/godot-game/core/RunStash.cs, src/godot-game/core/RunCampResources.Plants.cs, src/godot-game/core/RunCampDuty.Gather.cs, src/godot-game/tests/verification/Phase07GatherTests.cs | f59d9ee | Phase07ReviewTests.GatherCargo_ReserveOfPlantFood_StaysPersonal (RED: cargo [reserve id]); E026 last-room seed lists its stack as cargo (move) | 2 |
| 1B-IN-01 | P3 | Fixed | src/godot-game/core/RunCampSites.cs, src/godot-game/tests/verification/Phase07CampSeamTests.cs | 5b4d08e | Phase07ReviewTests.StructureRecords_WithoutTheirBody_RejectAtomically (RED: frameless Construction restored); SeedSites gains the left.wall.1 frame (move) | 2 |
| 1B-IN-02 | P3 | Fixed | src/godot-game/core/RunCampPeople.cs | 1f10b43 | Phase07ReviewTests.ActivityStage_BeyondTheKindsStages_RejectsAtomically (RED: RestockingFood stage 2 restored) | 2 |
| 1B-IN-03 | P3 | Fixed | src/godot-game/core/RunPopulation.cs, src/godot-game/core/RunCampPolicy.cs, src/godot-game/core/RunCampDuty.Upkeep.cs, src/godot-game/core/RunCampDuty.Build.cs, src/godot-game/core/RunCampResources.Plants.cs, src/godot-game/core/RunCampSupplies.cs, src/godot-game/core/RunCampDuty.Roles.cs, src/godot-game/core/RunCampDuty.Gather.cs, src/godot-game/core/RunCampDuty.Hunt.cs, src/godot-game/tests/verification/Phase07WorkerTests.cs | 16b9a9d, ac3f932 | Refactor (one Leased, StashX with the main-building fallback, AtStash, Usable, NearestHostile); Tier-1 805/805 | 2 |
| 1B-IN-04 | P3 | Fixed | src/godot-game/core/RunCampResources.Wildlife.cs, src/godot-game/core/RunCampDuty.Hunt.cs | a390f44 | Phase07ReviewTests.Wildlife_ShiftedOrigin_StaysInsideItsDt09Zone (RED: arrow box offset by the origin) | 2 |
| 1B-IN-05 | P3 | Fixed | src/godot-game/core/RunCombatFixture.Camp.cs | a390f44 | Comment names RunProjectiles.Trace (no behavior) | 2 |
| 1C1-WR-01 | P2 | Fixed | src/godot-game/game/foundation/FoundationCampCueState.cs, src/godot-game/game/foundation/FoundationAppearanceAssets.cs, src/godot-game/tests/verification/Phase07WorldCueTests.cs | ee76a9c (and 1G-WR-01) | Phase07ReviewTests.WorkPose_MainBuildingWork_UsesTheHostReach (RED: null at 3.5 u); rendered pose in 07-31 phase07.solo.main and phase07.solo.repairs | 2 |
| 1C1-IN-01 | P3 | Fixed | src/godot-game/game/foundation/FoundationCampLayout.cs, src/godot-game/game/foundation/FoundationCampWindow.Food.cs, src/godot-game/game/foundation/FoundationCampWindow.People.cs, src/godot-game/game/foundation/FoundationCampWindow.cs, src/godot-game/game/foundation/FoundationSitePanel.cs | 8a0336d (and 1G-WR-02) | Godot node code: strict build; 07-31 rows phase07.solo.people, phase07.solo.sales and phase07.solo.sites exercise the hover | 2 |
| 1C1-IN-02 | P3 | Fixed | src/godot-game/game/foundation/FoundationCampCueState.cs, src/godot-game/game/foundation/FoundationCampAudio.cs | d58eca2 | One FoundationCampCueState.Fresh predicate; K-22 regression CampAudio_EventSeenAtTwoSeconds_PlaysNoSound and E155 pass | 2 |
| 1C1-IN-03 | P3 | Fixed | src/godot-game/game/foundation/FoundationCampCueState.cs | d58eca2 | Dead Art.Reset removed (strict build) | 2 |
| 1C2-IN-01 | P3 | Fixed | src/godot-game/game/foundation/FoundationCoordinator.RunWire.cs, src/godot-game/game/foundation/FoundationCoordinator.GuestPublication.cs, src/godot-game/game/foundation/FoundationCoordinator.Lifetime.cs, src/godot-game/game/foundation/FoundationCampWindow.cs | 1ccfa2a, 8a0336d | Phase07ReviewTests.GuestCampResult_NewerActionSameFrame_StaysResolvable (RED: no camp result kept) | 2 |
| 1C2-IN-02 | P3 | Fixed | src/godot-game/game/foundation/FoundationCoordinator.RunWire.cs | 1ccfa2a | RequestRunCamp summary names its one caller and the kept revoke branch (no behavior) | 2 |
| 1D1-WR-01 | P2 | Fixed | src/godot-game/tests/verification/Phase07CoherenceTests.cs | 309848b | E160 now spells U+1F600 and pins the diagnostics; mutation (STRUCTURE_SITE forced to accept) fails it | 2 |
| 1D1-WR-02 | P2 | Fixed | src/godot-game/tests/verification/Phase07ConvergenceTests.cs | 309848b | E164 checks (sequence, kind, status, replayed); mutation (guest drops the camp-clear result) fails it | 2 |
| 1D1-WR-03 | P2 | Fixed | src/godot-game/tests/verification/Phase07ConvergenceTests.cs | 309848b | E164 races camp-clear in the frame crossing dawn; mutation (day-2 autosave skipped) fails it | 2 |
| 1D1-WR-04 | P2 | Fixed | src/godot-game/tests/verification/Phase07ConvergenceTests.cs, src/godot-game/tests/verification/Phase07SerialGroup.cs | 309848b | Phase07ConvergenceTests runs in the non-parallel Phase07SerialGroup collection; the 07-32 16 ms C-10 truth stays in Tier 1 | 2 |
| 1D1-IN-01 | P3 | Fixed | src/godot-game/tests/verification/Phase07OrderTests.cs, src/godot-game/tests/verification/Phase07ClearingTests.cs, src/godot-game/tests/verification/Phase07RebuildTests.cs, src/godot-game/tests/verification/Phase07RepairTests.cs, src/godot-game/tests/verification/Phase07UpgradeTests.cs | 44ead0f | The published row must equal the row published after a snapshot round trip | 2 |
| 1D1-IN-02 | P3 | Fixed | src/godot-game/tests/verification/Phase07GuardTests.cs, src/godot-game/tests/verification/Phase07AttachmentTests.cs | b9aff63 | E145 and E152 add one deterministic round per host order and assert (true, false) | 2 |
| 1D1-IN-03 | P3 | Fixed | src/godot-game/tests/verification/Phase07ConvergenceTests.cs | 309848b | Lost submits at the DT-07 price with eligibility Accepted first and compares every IT-01 stack | 2 |
| 1D1-IN-04 | P3 | Fixed | src/godot-game/tests/verification/Phase07CampSeamTests.cs, src/godot-game/tests/verification/Phase07AttachmentTests.cs | b9aff63 | Exact diagnostics per edit; mutation (CLOCK for CLOCK_PROCESSED) fails it | 2 |
| 1D2-IN-01 | P3 | Duplicate of 1D1-IN-01 | as 1D1-IN-01 | 44ead0f | as 1D1-IN-01 | 2 |
| 1D2-IN-02 | P3 | Fixed | src/godot-game/tests/verification/Phase07SafetyTests.cs | 31b5718 | E087 asserts the kept order's paid terms; mutation (AcceptedAt rewritten on accrual) fails it | 2 |
| 1D2-IN-03 | P3 | Fixed | src/godot-game/tests/verification/Phase07WorldCueTests.cs | 31b5718 | E155 checks the ledger at exactly 2000 ms; mutation (ledger back to > 2000) fails it | 2 |
| 1D2-IN-04 | P3 | Fixed | src/godot-game/tests/verification/Phase07WorkerTests.cs | 31b5718, b06037c | Probes uses the authored tower X through Build.Decide; mutation (ID tiebreak reversed) fails Priority_EqualRank_NearestThenTargetId | 2 |
| 1E-WR-01 | P2 | Fixed | src/godot-game/tools/game-tests/catalog.cjs, src/godot-game/tools/game-tests/catalog.json, src/godot-game/tools/game-tests/catalog.test.cjs | 263f816 | node test Phase07Catalog_RenderedInputs_ReselectRows | 2 |
| 1E-WR-02 | P2 | Fixed | src/godot-game/tests/scenarios/phase07-headless-lan.cjs | 4d3acd9 | Wire requests for both racers; phase07.headless.lan run of the round-2 candidate gates | 2 |
| 1E-WR-03 | P2 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 734c1fa | node test Phase07Drivers_StopRecording_ClearsTheStreamError (RED) | 2 |
| 1E-IN-01 | P3 | Fixed | src/godot-game/tools/game-tests/catalog.json | 263f816 | lan.races expected text claims only what the driver judges | 2 |
| 1E-IN-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-headless-lan.cjs | 4d3acd9 | lan.spectator judges every streamed frame one host step after the death frame; phase07.headless.lan run | 2 |
| 1E-IN-03 | P3 | Fixed | src/godot-game/tools/game-tests/catalog.test.cjs | 263f816 | Phase07Catalog_Impact_SelectsOnlyPhase07Rows asserts each path's selection | 2 |
| 1E-IN-04 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-headless.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 4d3acd9, 734c1fa | Comments name the two-peer driver (no behavior) | 2 |
| 1E-IN-05 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-headless.cjs | 4d3acd9 | recruitPrice throws CAMP_PRECONDITION on a missing key | 2 |
| 1E-IN-06 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-lan.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 734c1fa | node test Phase07Drivers_ContestWithoutWinner_FailsAsCampContest (RED) | 2 |
| 1E-IN-07 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs | 734c1fa | The vacuous stand-in kit check is dropped; no catalog row claims it | superseded by 2R2-WR-01 |
| 1E-IN-08 | P3 | Fixed | src/godot-game/tests/scenarios/phase06-rendered.cjs, src/godot-game/tests/scenarios/phase06-drivers.test.cjs | 734c1fa | node test Phase06Rendered_CopyHundredths_TruncateLikeFoundationCampCopy (RED: Health 1 / 250) | 2 |
| 1G-WR-01 | P2 | Fixed | src/godot-game/game/foundation/FoundationAppearanceAssets.cs | d0f6fc5 | Gate-raised by `check.cjs --pr` 0e00d3da-4162-451e-a39b-ef9affc942a3: basic.headless SUBJECT_TIMEOUT from RUN_APPEARANCE_RESOURCE content/config/inventory.json (the CampArt read added by 1C1-WR-01); --pr 33015012-16bc-440f-9170-c54c7ed9f46d PASS 4/4 | 2 |
| 1G-WR-02 | P2 | Fixed | src/godot-game/tests/verification/EngineAccessPolicy.cs | d0f6fc5 | Gate-raised by `check.cjs --pr` 0e00d3da-4162-451e-a39b-ef9affc942a3: basic.repository GraphTests ENGINE_ACCESS FoundationCampLayout.cs(189,13) Godot.Control.MouseEntered (Hovered, 1C1-IN-01); --pr 33015012-16bc-440f-9170-c54c7ed9f46d PASS 4/4 | 2 |
| 2R1-IN-01 | P3 | Fixed | src/godot-game/core/RunPopulation.cs, src/godot-game/core/RunCampPeople.cs, src/godot-game/game/foundation/FoundationCampWindow.cs, src/godot-game/core/RunCampDuty.Gather.cs | 3309bf4 | Documentation only (strict build); a scan finds no other member with two stacked summaries in core, game or tests/verification outside 2R2-IN-03 | 3 |
| 2R1-IN-02 | P3 | Fixed | src/godot-game/core/RunCampSites.cs, src/godot-game/core/RunCampPeople.cs, src/godot-game/core/RunCampActions.Economy.cs, src/godot-game/core/RunProjections.Camp.cs, src/godot-game/core/RunPopulation.cs | c5389ef | Refactor: Contributors, Counts, TargetStatus and Candidates call RunPopulation.Leased; RunCampActions.AtMainBuilding is RunCampSupplies.AtStash and the People row and scope header call it; Tier-1 806/806 | 3 |
| 2R2-WR-01 | P2 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | febfdec, 0c9a442 | node test RenderedDrivers_FinishEvidence_NamesDeclaredValues over every run.finish of phase07-solo.cjs and phase07-lan.cjs (RED: repairsCase:kits) | 3 |
| 2R2-IN-01 | P3 | Fixed | src/godot-game/tests/verification/Phase07CampSeamTests.cs | e949f4e | CampSeam_EveryActionKind_RoutesToItsHandler sends each kind's distinguishing request under every kind; mutation (camp-repair dispatched to Upgrade) fails it | 3 |
| 2R2-IN-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-headless-lan.cjs | 1bb83cd | Comments name phase07.headless.sales and the rendered phase07.lan.sites contest (no behavior) | 3 |
| 2R2-IN-03 | P3 | Fixed | src/godot-game/tests/verification/Phase07CampSeamTests.cs, src/godot-game/tests/scenarios/phase07-lan.cjs | e949f4e, 0c9a442 | Comments back on RejectFor and contest (no behavior) | 3 |
| 2R2-IN-04 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-headless-lan.cjs | 1bb83cd | Tautology removed; the stash money must rise by stock x meat price; phase07.headless.lan run of the round-3 candidate gates | 3 |
| 2R2-IN-05 | P3 | Fixed | src/godot-game/tools/game-tests/catalog.cjs, src/godot-game/tools/game-tests/catalog.test.cjs | a179421 | node test Phase07Catalog_RenderedInputs_ReselectRows covers project.godot and KingdomZombies.csproj for phase07.inspection (RED: game/project.godot phase07.inspection); no catalog row added | 3 |
| 3R-IN-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs | bf29554 | node test RenderedDrivers_EvidenceReads_KeepTernaryConsequent (RED: `kits` dropped from a ternary consequent); evidenceReads drops only keys after `{` or `,`; RenderedDrivers_FinishEvidence_NamesDeclaredValues still fails on the 27c8ef9 phase07-solo.cjs | 4 |
| 4R-IN-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 181ecdc | node test RenderedDrivers_FinishEvidence_ReadsEveryForm, 36 forms (RED on the cfcc9bc guard: 4 spreads and 4 template interpolations missed, and false reads from comments, a regular expression, a method name and an arrow block body); the guard tokenizes; RenderedDrivers_FinishEvidence_NamesDeclaredValues still fails on the 27c8ef9 phase07-solo.cjs (repairsCase:kits) and on a renamed spread operand | 5 |

## Binding-delta check of 07-30 (C1–C6)

Recorded on 2026-12-02 by the 07-31 executor (an AI agent, claude-opus-5-5) at HEAD `547dd377a9a7188466be17ccc1c4eecfa0739173`, before any review record for the rendered gate was written. It follows the 07-30 hand-off and the 06-24 precedent: hash-only token diffs checked against recomputed values. This is a mechanical check of generated binding outputs, not a code review. It adds no finding, severity or status, and the verdict below (clean, reviewed source `54f1965b345c7294a1fa82719c0ae8f235fadfa9`) is unchanged.

`git diff --name-only 54f1965b345c7294a1fa82719c0ae8f235fadfa9 547dd377a9a7188466be17ccc1c4eecfa0739173` lists `.planning/` records and exactly the 19 files in 07-30's `files_modified`:

| C | Commit | Files | Diff shape | Recomputed at 547dd37 |
| --- | --- | --- | --- | --- |
| C1 | ab89ea4 | `docs/code/engine-generated-spans.json` (238/71), `src/godot-game/tools/verification/required-cases.json` | Current producer replay rows and the two `registries.spans` pins | `PASS current-replay 57 historical, 24 changed, 40 added; sourceInputsSha256 fa5b49fc8f4f4b544eb3ab5836d252b704afe6489f2cde1f3fbcc2a6bc1302b2`; `sha256(engine-generated-spans.json)` = `ed2b20a198e0510f4234eb4b2952787be1a85992b972ff8143faf830c4febcba`, equal to 07-30's pin |
| C2 | 276f450 | `docs/code/generated-callsite-adaptations.json` (2/2), verification `required-cases.json` | Two hash tokens: csproj `5ced3273…` → `a1a1131d…` and MTP `sourceInputsSha256` `571639…` → `2c0170…` | `sha256(src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj)` = `a1a1131d32b8e963caf80c4adf8ee3cc3bd53bcf1be54f9708eab1afffb65eac`; `sha256(generated-callsite-adaptations.json)` = `dc43a4cf774f46c635e4f5d82e393476e8a4150eaf6c46eea98bbf862d15598d`, equal to 07-30's calls pin |
| C3 | 2d4ceb1 | 13 files: `content.cjs`, `docs/content/fields.md`, `fixtures/crowds.json`, `packs/{compatibility,delivery,player-identities,text-data,ui-camp,ui-identity,ui-inventory,ui-legacy-stash,ui-map-warnings}.json`, the asset `required-cases.json` | Hash-only identity closure. `content.cjs` changes one line: the FoundationRoot.cs stamp `23679/96e0f4c4…` → `25997/2838e869…`. `fields.md` changes 8 lines, each a `Source SHA256` or `/sourceBindings/*/sha256` value | `wc -c` of `src/godot-game/game/foundation/FoundationRoot.cs` = 25997 and its SHA-256 = `2838e869f17bd8552c0d44c75cd8799ff2f667d05cfded8d57fd1248cc14595d` (both match the stamp); `ui-camp.json` `6e7c5548…` → `830767de…` and `crowds.json` `00a19d61…` → `31969132…` are single-token changes |
| C4 | 9bc78e1 | `pack-index.json` (16/16), `packs/delivery.json` | Asset cascade written by `asset-bindings.cjs --write` | `PASS asset-bindings modules=423 valid=180` |
| C5 | 7ea9bbc | `src/godot-game/tests/verification/ExemptionTests.cs` (18/0) | 18 added `[InlineData]` rows only: `repository-sources-19` to `-24`, and the same six with the `r50-` and `exempt-` prefixes. No other line changed | Strict build `1804b53f-b914-463e-809a-06065088c155` PASS 1/1 |
| C6 | 577bdd9 | `src/godot-game/tools/gameplay-checks/required-cases.json` (1/1), verification `required-cases.json` | ac-08 rows and caller stages; the gameplay caller changes only `repositorySha256` `4db3e177…` → `ccbe7834…` | `PASS ac08-bindings 547dd377a9a7 rows=710 checked=393 sourceStages=25 callers=6 repositorySha256=ccbe78343137826557cb5eb92600c436860a8e34faced419d28148f802acaca3` |

07-30's own gate lines (07-30-SUMMARY.md, "Final gate lines"): `CHAIN IN ORDER`, `HASH-ONLY CLOSURE 2d4ceb1cec0a`, `NUMSTAT OK` for C1 and C2, `MTP REBIND SAFE links=+8 surface=e076067d5288`, `REGISTRY PINS OK spans=ed2b20a198e0 calls=dc43a4cf774f csproj=a1a1131d32b8`, `NO STALE PINS 83`. `edge-check.cjs 7` at 547dd37 prints `"expected": 168` with no `EDGE_` message.

Result: the delta after the reviewed source consists of tool-written hash tokens, regenerated binding rows and the 18 theory data rows that the `AC08_THEORY` contract requires. Every recomputed value equals the committed one, so the reviewed source covers the non-planning state of 547dd37.

## Post-review environment repin

**Status: reviewed (2026-12-03).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed this delta as `git diff b8255b6 ed3f395` at deep depth. Its status is `issues_found` with one P3 (RP-IN-01), disposed below as Deferred (follow-up), accepted risk. With that disposition the reviewed source covers the non-planning state of ed3f395. The front matter binding (`revision` 54f1965) is unchanged: this entry is the authorising review of the repin delta b8255b6..ed3f395.

Recorded on 2026-12-02 by the 07-31 executor (an AI agent, claude-opus-5-5). Reason: the pinned CPython 3.12.14 and PowerShell 7 lived in a private application runtime under the user profile, which an application update deleted, so every Python asset case failed with `PYTHON_PIN missing`. No public build reproduces the old hashes. The creator approved (2026-12-02) the repin to python-build-standalone `cpython-3.12.14+20260929-x86_64-pc-windows-msvc-install_only` and PowerShell 7.6.9, both installed in the shared root's `.local/tools/`. This delta is hand-written source, not only binding outputs, so it needs a code review, not only a binding check.

| Commit | Files | Change |
| --- | --- | --- |
| c10c601 | `src/godot-game/tools/asset-pipeline/python.json`, `python.cjs`, `cases/audio-feasibility.cjs` | New executable and `python312.dll` hashes (version 3.12.14 and Pillow 13.0.0 kept), the source build, URL and archive hash; `pythonPath()` resolves the shared `.local/tools/python/3.12.14/python/python.exe` through workspace-paths, `KZ_PHASE4_PYTHON` still overrides; audio-feasibility current replay revision 3 binds the new interpreter |
| 6f65d3b | `cases/census.cjs`, new `prerequisites.test.cjs` | `powerShell()`: the shared `.local/tools/pwsh/7.6.9` install when present, otherwise `pwsh` on PATH; seven node tests (resolution, override, pin record, missing and mismatched interpreter, PowerShell fallback) |
| a5915ab | `src/godot-game/tools/game-tests/catalog.json`, `catalog.test.cjs` | `python.cjs` and `python.json` join the `asset-source` impact (without it, `--phase-end` stops with `SELECTION_UNKNOWN_IMPACT`); `prerequisites.test.cjs` is neutral |
| c317a81 | `docs/workflow/setup.md`, `docs/architecture/repository-layout.md` | Shared install location, archives, URLs, SHA-256 and manual steps; the private runtime dependency removed |
| d837c60 | asset `required-cases.json`, `packs/delivery.json`, `pack-index.json` | `asset-bindings.cjs --write` (census.cjs and audio-feasibility.cjs module hashes, then the cascade) |
| a286cc3 | gameplay-checks and verification `required-cases.json` | `ac08-bindings.cjs --write` (one new outside-validator row, `sourceSetSha256`, caller `repositorySha256`; K = 25 unchanged) |

Recomputed at a286cc3: `PASS current-replay 57 historical, 24 changed, 40 added`, `PASS asset-bindings modules=423 valid=180`, `PASS ac08-bindings a286cc311614 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=a446c6a666b91defa9d956aa06db1c5b8ab1bf4afc28f51b19a8f36c27df968f`, `REGISTRY PINS OK spans=ed2b20a198e0 calls=dc43a4cf774f csproj=a1a1131d32b8`, `IDENTITY OK 24 18 4 DOCS true`, `25 393 no theory difference`, `NO STALE PINS 89`. The replay, MTP pin and identity closure needed no write.

Source files changed after `54f1965` that are not 07-30 binding outputs (the review scope): `docs/architecture/repository-layout.md`, `docs/workflow/setup.md`, `src/godot-game/tools/asset-pipeline/cases/audio-feasibility.cjs`, `src/godot-game/tools/asset-pipeline/cases/census.cjs`, `src/godot-game/tools/asset-pipeline/prerequisites.test.cjs`, `src/godot-game/tools/asset-pipeline/python.cjs`, `src/godot-game/tools/asset-pipeline/python.json`, `src/godot-game/tools/game-tests/catalog.json`, `src/godot-game/tools/game-tests/catalog.test.cjs`.

Selection consequence for the phase end: the `asset-source` impact adds 49 tier-2 asset rows (no game window) to the 07-31 `--phase-end` selection (147 to 196 at a286cc3), because a repinned interpreter affects every Python asset case.


### Repin review, lane R (9 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repin/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: "repin"
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: ed3f395b4bb0100d8fcd5c012daeb7c963eac4a1
base_revision: b8255b69b24b7474f5d3d20a3a867ccba988e93e
files_reviewed: 9
files_reviewed_list:
  - docs/architecture/repository-layout.md
  - docs/workflow/setup.md
  - src/godot-game/tools/asset-pipeline/cases/audio-feasibility.cjs
  - src/godot-game/tools/asset-pipeline/cases/census.cjs
  - src/godot-game/tools/asset-pipeline/prerequisites.test.cjs
  - src/godot-game/tools/asset-pipeline/python.cjs
  - src/godot-game/tools/asset-pipeline/python.json
  - src/godot-game/tools/game-tests/catalog.json
  - src/godot-game/tools/game-tests/catalog.test.cjs
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 post-review environment repin, lane R

**Scope.** This review covers the nine hand-written source files of the "Post-review environment repin" entry in 07-REVIEW.md, reviewed as `git diff b8255b6 ed3f395`. The source commits are c10c601, 6f65d3b, a5915ab and c317a81. d837c60 and a286cc3 are binding outputs; I checked them only against their `--check` modes. 6b22e15 and ed3f395 change only `.planning/`. The creator's decision to repin is not re-argued here.

I also read the following unchanged code that the change relies on:
- `workspace-paths.cjs`: `roots`, `locations`, `overrideProblem` and `isolationEnv`;
- `asset-pipeline/check.cjs`: `command`, where `isPython` decides whether `verifyPython` runs;
- `content.cjs` `sharedFile`;
- `evidence.cjs` and `cases/runner.cjs`, which call `verifyPython`;
- `export.cjs` `templates()` and `phase06-packaged.cjs`, which launch PYTHON outside the asset-source rows;
- the `audio-feasibility.cjs` replay functions and the `tools` record in `extract-audio.py`;
- `game-tests/catalog.cjs` `affected` and `select`;
- `verification/rebind-gates.cjs`, whose `tests` gate runs the tools tests.

## Summary

- **Python resolution: correct.**
  - `pythonPath(env)` returns `KZ_PHASE4_PYTHON` when it is set. Otherwise it returns `locations(undefined, env).tools('python','3.12.14','python','python.exe')`.
  - In this linked worktree, with no override, the result is `D:/Work/Games/KingdomZombies/.local/tools/python/3.12.14/python/python.exe`, which is the main checkout's shared root, found through the Git common directory.
  - With `KZ_SHARED_LOCAL` set to the same root in backslash form, the result is the same.
  - `KZ_PHASE4_PYTHON` takes precedence even when `KZ_SHARED_LOCAL` names a folder that does not exist: the `||` stops before the shared root is resolved.
  - Child processes receive `KZ_SHARED_LOCAL` from `isolationEnv`, so they resolve the same file.
- **Fail-closed: confirmed by running probes.** `verifyPython` did not change. I ran it on copies of the shared install in the scratch folder:
  - the executable without its dll gives `PYTHON_PIN runtime library`;
  - the executable with a wrong `python312.dll` gives `PYTHON_PIN runtime library`;
  - the executable and dll without the standard library give `PYTHON_PIN probe`;
  - a missing executable gives `PYTHON_PIN missing`, and other bytes give `PYTHON_PIN executable` (both covered by the new tests);
  - the shared install passes: `{version 3.12.14, pillow 13.0.0}`.
  - For a wrong Pillow, the probe runs `importlib.metadata.version` under `-I`. A different version fails the `JSON.stringify` comparison. A missing Pillow raises `PackageNotFoundError`, so the probe exits non-zero. Both fail closed.
- **Recorded hashes match the actual files.** I hashed the shared `.local` files directly:
  - the CPython archive is `28728baf…a804`, the documented value;
  - the PowerShell zip is `ce748480…a94d`, the documented value;
  - `python.exe` is `4796bc18…98f9` and `python312.dll` is `20f90b7c…f5a6`, the same as `python.json`, `CURRENT_REPLAY` and the test;
  - extracting `python/python.exe` and `python/python312.dll` from the archive again gives the same hashes, and the archive has a single `python/` root, as step 2 says;
  - `pwsh.exe` (`2a6769a3…2233`) is byte-identical to the zip member, and it reports 7.6.9;
  - the interpreter reports 3.12.14 with Pillow 13.0.0;
  - UnityPy 1.23.0 and its native dependencies import from the donor folder under the new interpreter;
  - `unzip`, `tar` and `sha256sum` exist in Git Bash.
- **PowerShell fallback.** The fallback can silently choose any `pwsh` on PATH, and the shared `7.6.9` folder is trusted by its name only. The result is still not wrong, because the discovery output is checked end to end:
  - exactly 252 hex `uid`s and `testUid`s;
  - each test is then run through the hash-pinned `dotnet.exe` with `--filter-uid`, and the xunit-reported `extra.id` must equal the discovered `testUid` (`NATIVE_PERMISSIONS_EXECUTION`);
  - a pwsh that writes to stderr or lacks `-EscapeHandling` fails `NATIVE_PERMISSIONS_DISCOVERY_STDERR`.
  - What is not covered is provenance: on a fallback machine the record names only `pwsh`. See RP-IN-01.
- **Tests: they would catch a regression.** I checked each test against the change that would break it:
  - Changing the shared resolution to the checkout-local `.local`, or ignoring `env`, makes `PythonPin_Default_ResolvesSharedRootTool` fail, because the temporary `KZ_SHARED_LOCAL` root is then not used.
  - Dropping the override precedence fails `PythonPin_Override_WinsOverSharedRoot`.
  - Removing `python.cjs` or `python.json` from the impact map makes the catalog test throw `SELECTION_UNKNOWN_IMPACT`.
  - Moving either file to `neutralPaths` makes the selection equal the 72-row baseline, so the test fails.
  - Declassifying `prerequisites.test.cjs` makes the test throw.
  - The `tests` gate of `rebind-gates.cjs` (`tools/**/*.test.cjs`) runs `prerequisites.test.cjs`, so the neutral classification follows the `workspace-cleanup.test.cjs` precedent and does not orphan the test.
- **Catalog impact: complete and the right size.**
  - `--phase-end --phase 7` against the merge base c012a6c gives 196 rows.
  - If only the `python.cjs` and `python.json` changes are removed, it gives 150. The 46 added rows are all required asset-source rows on tier 2, and none needs a game window. The remaining 3 of the 147-to-196 growth come from the census and audio-feasibility module changes, which are declared inputs.
  - 32 of the 71 required asset-source rows launch PYTHON directly. Selecting all 71 is still right:
    - `asset-pipeline/check.cjs` requires `python.cjs` when it loads, and that load now resolves the shared root;
    - `evidence.cjs` folds `verifyPython()` and `python.json` into the tool identity;
    - this matches the `content.cjs` and `evidence.cjs` precedent in the same impact.
  - The only consumer outside asset-source is `phase06.packaged` (`export.cjs` `templates()` runs PYTHON). It has `phaseEnd: true` and is always selected, so nothing is under-selected.
- **Audio-feasibility revision 3: justified.**
  - `replayRuntime` rejects any executable whose hash is not pinned, so without revision 3 the case stops at `AUDIO_REPLAY_EXECUTABLE_PIN`.
  - The only interpreter-dependent field in the extracted sample is `tools.pythonExeSha256` (extract-audio.py:99). That is exactly the field `replayExpectation` rebinds.
  - Revision 2 has no other reference in the repository, and the forged-record control still uses the other pin.
  - The PCM reproduction under revision 3 has not yet run: the 07-31 run stopped at `CAPTURED_ROOT_REQUIRED`. Any difference would fail closed with `AUDIO_REPRODUCTION_MISMATCH`.
- **docs/code rules:** none broken. The Markdown anchors resolve (`#shared-python-and-powershell`, `#shared-node`), and the layout table matches the implementation.

## Info

### RP-IN-01: [P3] PowerShell is chosen by folder name or by PATH, with no identity check, so the native-permissions evidence cannot show which shell ran

- **File:** `src/godot-game/tools/asset-pipeline/cases/census.cjs:715-720` and `:748`. The documentation side is `docs/workflow/setup.md:16`.
- **Trigger:** any file at `<shared>/tools/pwsh/7.6.9/pwsh.exe` is used, whatever its bytes. If no such file exists, `pwsh` is resolved from the child PATH, with any version.
- **Consequence:**
  - Correctness is protected, because the discovery result is cross-checked by 252 executions through the pinned dotnet (see the Summary).
  - Provenance is not. The `native-permissions-discovery.command.json` record holds only the executable string, so on a fallback machine it says `pwsh`. Every other executable in `proveCompiledNativePermissions` is pinned: node by version, the SDK by version, and `dotnet.exe` and the test binaries by hash.
  - setup.md lists PowerShell as `7.6.9` in the toolchain table, and the code comment gives no reason why an unpinned shell is acceptable.
- **Status:** confirmed by reading the code. The current run used the shared install, which I verified to be byte-identical to the official 7.6.9 zip.
- **Suggested correction:** choose one.
  - Write `$PSVersionTable.PSVersion` into the discovery JSON and require 7.x (or exactly 7.6.9 for the shared install).
  - Or hash the shared `pwsh.exe` against `2a6769a3330dc1084d0154bfde7d164ab750ca7f700f313f9d417c1be78b2233`, and record the resolved path and version on fallback.
  - At least, state in the `powerShell()` comment and in setup.md that the fallback is accepted because the discovery output is checked end to end.

### Questions (not defect findings)

None. These are recorded as accepted limits:
- **No reparse check on the new paths.** The new Python and PowerShell paths are built with `locations().tools(...)` directly. They do not go through `content.cjs` `sharedFile` (`insideShared` and `PATH_REPARSE`). For Python this adds no risk: the executable and dll bytes are verified, and `KZ_PHASE4_PYTHON` already allows any location. For PowerShell, see RP-IN-01.
- **Test name.** `PythonPin_Default_ResolvesSharedRootTool` uses `KZ_SHARED_LOCAL`, not the Git-common-dir default. The default path is delegated to workspace-paths and proved by its own tests, and I also confirmed it in this worktree.
- **"Pins the build" in setup.md.** setup.md:17 says python.json "pins the build". The `source` block (build, URL and archive hash) is informational: launches verify the executable, the dll, the version and Pillow, not the archive. This is accurate enough, because the hashes of the two binaries identify the build.
- **Out of scope.** The tracked `.claude/settings.local.json` still lists the deleted `codex-runtimes` node path first in its hook commands. It falls back to `command -v node`, so it does no harm, and it is not part of this delta.

### Checks actually run

- `git diff b8255b6..ed3f395` for the nine scoped files.
- `node --test src/godot-game/tools/asset-pipeline/*.test.cjs`: 11 tests, 11 passed. `node --test src/godot-game/tools/game-tests/*.test.cjs`: 55 tests, 55 passed.
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 24 changed, 40 added; sourceInputsSha256 fa5b49fc…`.
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- `ac08-bindings.cjs --check`: `PASS ac08-bindings ed3f395b4bb0 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=a446c6a6…`.
  - These three PASS results show that d837c60 and a286cc3 are current generator output. The a286cc3 verification diff is one new outside-validator row (`prerequisites.test.cjs`), `sourceSetSha256` and six caller `repositorySha256` values.
- `game-tests/check.cjs --list`: exit 0.
- Selection through `catalog.cjs` `select` (read-only script): 196 rows at HEAD, 150 without the pin files, and the delta checked as described in the Summary. Single-file selections: python.cjs 143, python.json 143, prerequisites.test.cjs 72 (the baseline), export.cjs 72.
- `sha256sum` of the shared archives and installed binaries, the archive members extracted again, and the version reports of the interpreter and pwsh.
- `verifyPython` probes on scratch copies (scratchpad only), and the resolution with `KZ_SHARED_LOCAL` and `KZ_PHASE4_PYTHON`.

### Evidence limits

- No rendered, LAN window, platform or human pass. No game window was opened.
- The audio-feasibility PCM reproduction under revision 3 has not run (relocated-tree `CAPTURED_ROOT_REQUIRED`).
- The PowerShell PATH fallback was not exercised, because this machine has no `pwsh` on PATH.
- The human qualitative components stay Pending. No merge is authorized.

### Repin merge record and disposition

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, matching its one `RP-IN-` heading. The body above is verbatim.
- Reviewed revision ed3f395b4bb0100d8fcd5c012daeb7c963eac4a1, base b8255b69b24b7474f5d3d20a3a867ccba988e93e, 9 files. The binding outputs d837c60 and a286cc3 were checked by their `--check` modes, and 6b22e15 and ed3f395 change only `.planning/`.
- Disposition decided by the orchestrator (2026-12-03). The executor records it and writes no finding, severity or status of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| RP-IN-01 | P3 | Deferred (follow-up), accepted risk | src/godot-game/tools/asset-pipeline/cases/census.cjs, docs/workflow/setup.md | none | none (no code change) | not applicable (accepted risk) |

Justification for RP-IN-01:

- All 252 discovered tests are re-executed through the hash-pinned `dotnet.exe`, and their ids must equal the discovered `testUid`s (`NATIVE_PERMISSIONS_EXECUTION`). A different `pwsh` therefore cannot change the result.
- On this machine the shared `pwsh` 7.6.9 is present, so no fallback occurs. The 07-31 phase-end evidence records the `pwsh` path and the version it actually used (`pwsh -NoProfile -Command $PSVersionTable.PSVersion`), which proves it.
- Follow-up: a committed setup script for Python and PowerShell that pins `pwsh` by hash (`2a6769a3330dc1084d0154bfde7d164ab750ca7f700f313f9d417c1be78b2233`).

## Final disposition

Fresh gsd-code-reviewer subagents, spawned by the orchestrator for each lane and round, reviewed every Phase 7 source change against `origin/dev` (base c012a6c61a92c899384c9d49ddd3c6c96fdfa445) in round 1 and every later fix delta in rounds 2 to 5. Every finding ends Fixed or Duplicate, and a later fresh round accepted each disposition. Round 5 is clean on the reviewed source 54f1965b345c7294a1fa82719c0ae8f235fadfa9, and only .planning/ paths change after it.

| Round | Reviewed revision | Lanes | Files | P0 | P1 | P2 | P3 | Outcome |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 7e314a621ea02c014c9aa50fccc8f251c9c6ff7c | A, B, C1, C2, D1, D2, E | 164 | 0 | 0 | 10 | 29 | Issues found: 38 Fixed and 1 Duplicate, plus 2 gate-raised P2 rows (1G-WR-01, 1G-WR-02) Fixed. Round 2 accepted 40 of the 41 rows and superseded 1E-IN-07 by 2R2-WR-01 |
| 2 | 27c8ef9f1391bc5bbdeb39e65a9abe0d6206602a | R1, R2 | 61 | 0 | 0 | 1 | 7 | Issues found: all 8 Fixed, accepted in round 3 with the D-30 live-session fix |
| 3 | d02cc8c7a03e4d8d58ccc07ce2733ed71b22b6f8 | R | 16 | 0 | 0 | 0 | 1 | Issues found: 3R-IN-01 Fixed, accepted in round 4 |
| 4 | cfcc9bcd2c284207953a46d7a403c2ddfa0d903e | R | 1 | 0 | 0 | 0 | 1 | Issues found: 4R-IN-01 Fixed, accepted in round 5 |
| 5 | 54f1965b345c7294a1fa82719c0ae8f235fadfa9 | R | 1 | 0 | 0 | 0 | 0 | Clean |

All rounds: 49 reviewer findings (0 P0, 0 P1, 11 P2, 38 P3) and 2 gate-raised P2 rows; 167 files reviewed (`files_reviewed_list`).

**Evidence limits.** This review supplies no rendered, LAN window, platform or human pass, and 07-29 opened no game window. The human qualitative components of docs/code/review.md stay Pending. The review authorizes no merge. Fixes proved only by the strict build (Godot node code) name, in Dispositions, the 07-31 rendered rows that exercise them. 07-30 may change only generated binding outputs after the reviewed revision; any other source change needs a fresh review of the delta before 07-31 runs.

Verdict: clean. Reviewed source 54f1965b345c7294a1fa82719c0ae8f235fadfa9. Reviewer gsd-code-reviewer subagents (claude-opus-5-5), fresh per lane and round, spawned by the orchestrator.

## 07-31 repair round 1 review

**Status: reviewed (2026-12-03); all four dispositions accepted in repair-2 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the 07-31 Run 1 repairs (F11–F24, F26–F28, F31, F32) as `git diff 58d9439 c4e65b0` over 31 paths at deep depth. Its status is `issues_found` with four P3 findings (repair1R-IN-01 to IN-04), disposed below. The front matter binding (`revision` 54f1965) is unchanged: this entry is the review of the repair delta 58d9439..c4e65b0, and the fix delta c4e65b0..HEAD went to the repair-2 round below.

### Repair round 1, lane R (31 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-1/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-1
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: c4e65b0d311277f5814ca80e8735812620da52ec
base_revision: 58d9439863dee3390026f88652034377e588a107
files_reviewed: 31
files_reviewed_list:
  - docs/code/engine-generated-spans.json
  - docs/content/fields.md
  - src/godot-game/game/content/fixtures/crowds.json
  - src/godot-game/game/content/pack-index.json
  - src/godot-game/game/content/packs/compatibility.json
  - src/godot-game/game/content/packs/delivery.json
  - src/godot-game/game/content/packs/player-identities.json
  - src/godot-game/game/content/packs/text-data.json
  - src/godot-game/game/content/packs/ui-camp.json
  - src/godot-game/game/content/packs/ui-identity.json
  - src/godot-game/game/content/packs/ui-inventory.json
  - src/godot-game/game/content/packs/ui-legacy-stash.json
  - src/godot-game/game/content/packs/ui-map-warnings.json
  - src/godot-game/game/foundation/FoundationCampAudio.Player.cs
  - src/godot-game/game/foundation/FoundationCampAudio.cs
  - src/godot-game/game/foundation/FoundationCampCueState.cs
  - src/godot-game/game/foundation/FoundationDrawObserver.cs
  - src/godot-game/game/foundation/FoundationRoot.cs
  - src/godot-game/tests/scenarios/phase06-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase06-headless.cjs
  - src/godot-game/tests/scenarios/phase06-rendered.cjs
  - src/godot-game/tests/scenarios/phase06-solo.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-inspection.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
  - src/godot-game/tests/verification/Phase07WorldCueTests.cs
  - src/godot-game/tools/asset-pipeline/content.cjs
  - src/godot-game/tools/asset-pipeline/required-cases.json
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/lan-checks/network.cjs
  - src/godot-game/tools/verification/required-cases.json
findings:
  critical: 0
  warning: 0
  info: 4
  total: 4
  necessity: 0
status: issues_found
```

# Phase 7 repair round 1, lane R: 07-31 Run 1 repairs (F11–F24, F26–F28, F31, F32)

**Scope.** The 31 lane-R paths of `.local/temp/phase07-review/repair-1/request.json`, reviewed as `git diff 58d9439 c4e65b0` over those paths. The source commits are 4d60e3c, b190a33, 26c8995, ed5a1d3 and ae3af2b. The binding commits are 2096e21, 5342ae3, 49fd73d, 07f7488 and c4e65b0. HEAD is f548d3b. `git diff --name-only c4e65b0 f548d3b` lists only 07-31-SUMMARY.md, so the reviewed source is the source at HEAD.

I read every hand-written hunk in full. I also read the callers, consumers and shared inputs the repairs depend on:
- `render.until` (lan-checks/rendered.cjs:27; the default 12 s applies when `milliseconds` is undefined);
- `camp7.content` (phase07-headless.cjs:228) and DT-03 `survivors.json`;
- `FoundationCampCues.cs` (node naming `Cue_` + key with `:`/`.` replaced, Label children, Centre alignment);
- `FoundationCampCueState.Key` and `Progress` (a repair is `Work:<site>` with copy `camp.cue.repair` = "Paid repair");
- `FoundationInventoryWorkspace.External.DrawNearbySelector` ("Choose a nearby inventory" is drawn only by `DrawNearbyChoices`, that is only while the target list is open);
- `FoundationCampAudio.Interface` (40 ms route cooldowns in audio/events.json), `Load` (seed from `Time.GetTicksUsec`) and `Variant`;
- `ControlledInputPolicy` (RANDOM_SCOPE resolves `System.Random` symbols only);
- the complete `ShowWorld`;
- `scenarios.cjs` `reveal` and `clippingRects`;
- the `tracer` body in network.cjs.

## Summary

All five focus questions resolve without a blocking or P2 defect. Four P3 findings remain.

- **Action row (D-32).**
  - `ObserveControl` narrows only a Label whose `normal` style box is `StyleBoxEmpty` and whose alignment is not Fill. It narrows it to its visible text band (margins + lines × line height + (lines − 1) × line_spacing, capped at the rect). It then intersects the result with every Control ancestor that has `ClipContents`. A Godot 4 ScrollContainer clips by default, so the roster rows are covered.
  - Every other observed control keeps its full rect, clipped only by real clipping ancestors. The narrowing can only remove area that the engine does not draw. I checked the band arithmetic against Godot's Label layout: Centre offset (H − mT − mB − text)/2 + mT. `GetLineHeight()` is the maximum line height, so it over-estimates, which is the strict side. No theme in the game sets `paragraph_spacing`, no `LabelSettings` are used, and no `TopLevel` controls exist, so the band cannot under-cover.
  - The driver still rejects a drawn extent that crosses y 648–696, and it judges an entry without the field by its full rect. The test covers both. The default serializer emits `drawn: null`, so `Object.hasOwn` is reliable.
  - Gap: the C# band math has no executable proof (repair1R-IN-01).
- **Privacy.** `publicWorld` removes only the top-level `Health` of each `World.Sites[]` row when `Sites` is an array. Nested members, actor Health, every other collection and a non-array `Sites` are still scanned. The test proves each case. This is narrow, and 07-UI-SPEC makes site health public (site status line and UA-13 bars).
- **Walk deadline and tab sound.**
  - The deadline is |Δx| ÷ (DT-03 3 u/s), which in subunits gives ms, plus 12 s. The predicate is still arrival-based, so a longer deadline only delays a real failure. It never passes one.
  - `uiSequence` (`^(?:hover,)?route(?:,hover)?$`) is stricter than the old `≤ 1`. It now fails zero plays, a doubled click, the wrong route, two leading hovers and two trailing hovers. A trailing hover that arrives after `done` becomes the next click's optional leading hover, so the race is tolerated. The 40 ms cooldowns cannot suppress a confirm across one host round trip.
- **Random.** `Draw(seed, serial)` is a pure SplitMix64 finalizer. Its output is deterministic per (seed, serial) and nonnegative. It is presentation-only and never reaches host state or snapshots. The seed is still the pre-existing `Time.GetTicksUsec()`. It satisfies the letter of RANDOM_SCOPE (the policy resolves `System.Random` only). Whether hand-rolled presentation randomness outside ReplayRandom fits R-73's intent is a human qualitative call (Question 1). It is not a defect here.
- **ObserveCamp inlined.** The statements, their arguments and their order are identical to the removed method, and they sit at the same point in `ShowWorld` after its `RequireThread` and early return. There is no behavior change. `content.cjs` stamps FoundationRoot.cs as 25744 bytes, sha256 `fc0fe19f…2334`, which matches the file. The comment rewording is text-only.
- **Other repairs.**
  - The repair cue is now `Work:<site>` plus a drawn Label "Paid repair" at `CampCues/Cue_Work_<site>/Label`, which matches the C# names.
  - stash-first now requires the NearbyTarget button at y 158 that starts with "Stash", plus `nearby.kind === 'Stash'`. This matches `DrawNearbySelector`.
  - The tracer measures more than 300 subunits east of the guest's position at ready. P3 leftovers: repair1R-IN-02 and repair1R-IN-03.
  - UIH: `leaveFirst` adds a real transition, and `pageForm` still requires `scroll_vertical > 0` after paging. The inner-viewport reveal is unproven until a rendered run (Question 2).
- **Bindings.** The 19 binding outputs agree with their producers. All three `--check` modes pass at HEAD. The 5342ae3 closure touches the same 13 files as 07-30's 2d4ceb1, with hash-only edits plus the content.cjs stamp line.

## Info

### repair1R-IN-01: [P3] The D-32 drawn-extent computation in FoundationDrawObserver has no executable proof; only two source lines are regex-pinned

- **File:** `src/godot-game/game/foundation/FoundationDrawObserver.cs:232-252` (Label text band), with the pins at `src/godot-game/tests/scenarios/phase06-drivers.test.cjs:494-499`.
- **Defect.** D-32 says the check "stays strict: a control that really draws over the action row still fails, and a test proves it." `ActionRow_DrawnExtent_JudgedNotRect` (phase07-drivers.test.cjs:576) proves this only for the JS driver, using a hand-written synthetic `drawn` box. The C# code that produces `drawn` is not exercised by any test. That code covers the StyleBoxEmpty/Fill guard, the band height, the Top, Centre and Bottom offsets, and the `HasArea` → null rule. The phase06 pins match only the clip line and the output line.
- **Failure scenario (confirmed by reading the tests).** Suppose a later edit miscomputes the band, for example by dropping `lines *`, inverting the Centre offset or using `rect.Position.Y` for Bottom. Every window-free proof still passes (phase06 162/162, phase07 166/166, Tier-1). The rendered rows would then accept a label whose real text sits on y 648–696, and nothing would report it. The current code is correct by inspection, but no test protects it.
- **Rule.** D-32 ("a test proves it"); review brief O-11 and O-12 (each claim has a method that could fail).
- **Suggested fix.** Extract the band as a pure internal static helper. Rect2 and VerticalAlignment are plain GodotSharp values. For example: `TextBand(Rect2 rect, float top, float bottom, int lines, float lineHeight, int spacing, VerticalAlignment alignment)`. Add a Tier-1 test of each alignment, the rect cap and the ancestor-clip intersection to null. Optionally, also have the rendered `finish` evidence assert `drawn ⊆ rect` for every control.

### repair1R-IN-02: [P3] The tracer repair moves the guest to a relative baseline but still requires the host at the absolute Phase 6 spawn −8000

- **File:** `src/godot-game/tools/lan-checks/network.cjs:199` (`requireTrue(actor(agreement.host,host.profile).PositionSubunits===-8000,'HOST_UNAUTHORIZED_MOVEMENT')`). The new comment at network.cjs:142-144 states the opposite premise.
- **Defect.** The repair's own rationale is that Phase 7 spawns are no longer pinned to the Phase 6 lane, which is why the guest spawns at −4544. Yet the host's no-movement check still compares with the literal −8000, not with the host's position at the start of the hold.
- **Failure scenario (assumed, latent).** The host spawns at −8000 today (network.tracer and runner.tracer passed in 6e6984a8). Any Phase 7+ camp or spawn change that moves the host start would fail `HOST_UNAUTHORIZED_MOVEMENT` even though the host never moved. This repeats F24 and F26 for the other peer.
- **Suggested fix.** Read `hostFrom` from the host's frame at `ready` (for example `actor(frames(host).at(-1),host.profile).PositionSubunits` captured beside `from`). Then require `actor(agreement.host,host.profile).PositionSubunits===hostFrom`.

### repair1R-IN-03: [P3] `from=actor(ready,guest.profile).PositionSubunits` dereferences without a guard, so a missing guest actor becomes a raw TypeError instead of a diagnostic code

- **File:** `src/godot-game/tools/lan-checks/network.cjs:193`.
- **Defect.** `ready` is selected only by the host participant count, guest `ready` and `nativeActors===2`. `DISTINCT_BINDINGS` checks that there are two distinct PlayerIds. Neither check proves that one of them is `guest.profile`. Before the repair, `coherent`'s `!actor(...)` guard skipped such rows, and the case failed with `RENDERED`/`waitFor` 'guest movement at both peers'.
- **Failure scenario.** A profile/PlayerId mismatch, or a guest row in the ready snapshot that is not yet installed, now throws `TypeError: Cannot read properties of undefined (reading 'PositionSubunits')`. The case record loses its requireTrue code, which the lan-checks reports and known-failure signatures rely on.
- **Suggested fix.** `const mine=actor(ready,guest.profile);requireTrue(!!mine,'GUEST_ACTOR_REQUIRED');const from=mine.PositionSubunits;`

### repair1R-IN-04: [P3] `Tracer_GuestMovement_JudgedFromHoldStart` does not pin the 300-subunit boundary that the repair introduced

- **File:** `src/godot-game/tests/scenarios/phase06-drivers.test.cjs:1809-1835` (rows at Δ 244 and Δ 344 only), for `network.cjs:152` (`<=from+300`).
- **Defect.** The test does not pin the new threshold's edge cases, which are Tier-1 test material under the project's edge rule. These are exactly `from+300` (must be rejected), `from+301` (accepted) and a westward hold below `from`.
- **Failure scenario.** Mutating `<=` to `<`, or `+300` to `+250`, keeps all 162 tests passing. The tracer could then pass on spawn jitter of 250–300 subunits before any hold frame, which is the F24 false pass in a smaller form.
- **Suggested fix.** Add rows at Δ 300 (null), Δ 301 (Revision returned) and Δ −400 (null) to the existing test.

### Questions (not defect findings)

1. **R-73 intent (human component).** 26c8995 replaces `System.Random` with a hand-rolled SplitMix64 draw seeded from `Time.GetTicksUsec()`. This satisfies ControlledInputPolicy, which matches `System.Random` symbols only, and it is presentation-only (audio variant choice, not replayed state). Should the R-73 qualitative reviewer accept presentation randomness outside ReplayRandom by design? If so, record that disposition (for example in the register's qualitative note) so a later reviewer does not read the mixer as an evasion of the rule. I see no defect in the code. The test's `ShouldNotContain("Random(")` duplicates `state.random-scope` and is harmless.
2. **UIH overflow and long-text reveal.** `pageForm` now reveals through `…/Settings/Frame/Viewport` only. `reveal` pages only the scroll it is given, but `clippingRects` intersects every clipping ancestor, the outer LibraryScroll among them. If the Settings frame is ever partly outside the outer LibraryScroll's view, the inner paging cannot reveal it, and the case ends in `INSPECTION_SCROLL_REQUIRED` again. Only the next rendered run can confirm the fix for F32.
3. **Walk deadline and DT-03 load.** `walkDeadlineMs` uses the unloaded 3 u/s. DT-03 `load.minimumSpeedMultiplier` is 0.55, so a walk longer than about 44 u under severe load would time out falsely. Run 1 measured 3 000 subunits/s on F18's walk, and I found no loaded long walk among the current callers, so this is not a finding.
4. F25 (idle-poll first-frame hitch) and F29/F30 (45 s child limit) are open creator decisions in 07-31-SUMMARY.md. They were not reviewed as code.

### Checks actually run

- `node src/godot-game/tools/verification/current-replay.cjs --check` → `PASS current-replay 57 historical, 24 changed, 40 added; sourceInputsSha256 1c5a598b…`.
- `node src/godot-game/tools/verification/asset-bindings.cjs --check` → `PASS asset-bindings modules=423 valid=180`.
- `node src/godot-game/tools/verification/ac08-bindings.cjs --check` → `PASS ac08-bindings f548d3b5a4f7 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=e4af6915…`.
- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs` → 166 pass, 0 fail.
- `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs` → 162 pass, 0 fail.
- `node --test src/godot-game/tools/lan-checks/*.test.cjs` → 20 pass, 0 fail.
- `node src/godot-game/tools/game-tests/check.cjs --list` → exit 0.
- FoundationRoot.cs: 25744 bytes, sha256 `fc0fe19ff0c227217ede0637659bb6311e6afeb30a331e82e3b9f1a2085c2334`, which equals the content.cjs stamp.
- `git show --stat 5342ae3` against `2d4ceb1`: the same 13 files and 26/26 line counts. A word-diff shows hash-only changes plus the stamp line.

### Evidence limits

- I did not build or run C# Tier-1 tests (`CueAudio_PresentationDraw_SpreadsWithoutRandom` and `state.random-scope` are cited from 07-31-SUMMARY.md).
- I launched no game window, rendered run, LAN run or UIH run, so F14–F21, F24, F26, F31 and F32 have no rendered confirmation.
- The observer's Label band was checked against Godot's Label layout by reading the code, not by measuring it in an engine.
- Pre-existing and unchanged: the observer records only Button, Label and LineEdit controls plus the named custom controls. ColorRect and Panel backgrounds, such as cue backplates and bar tracks, are not judged against the action row either before or after D-32.
- The human qualitative components stay Pending. No merge is authorized.

### Repair round 1 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 4, total 4, matching its four `repair1R-IN-` headings. The body above is verbatim.
- Reviewed revision c4e65b0d311277f5814ca80e8735812620da52ec, base 58d9439863dee3390026f88652034377e588a107, 31 files. f548d3b changes only 07-31-SUMMARY.md.
- The four findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) after the creator's decisions D-33 and D-34 (07-CONTEXT.md), which close the two open decisions of the reviewer's question 4. A fresh round (repair-2) adjudicates them; the executor writes no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair1R-IN-01 | P3 | Fixed | src/godot-game/game/foundation/FoundationPresentation.cs, src/godot-game/game/foundation/FoundationDrawObserver.cs, src/godot-game/tests/verification/Phase07WorldCueTests.cs, src/godot-game/tests/scenarios/phase06-drivers.test.cjs | ce59b3a (bindings 0eb10e6, 693559b, 540ae71) | Phase07WorldCueTests.DrawnExtent_TextBand_FollowsAlignmentAndCap and DrawnExtent_Clipped_IntersectsEveryAncestor execute the observer's own arithmetic (FoundationPresentation.TextBand, Clipped): Top, Centre and Bottom offsets, margins, line spacing, the rect cap, Fill and zero lines, nested clips, disjoint and touching clips to null; the phase06 pins hold the observer's calls and its VerticalAlignment mapping | repair-2 |
| repair1R-IN-02 | P3 | Fixed | src/godot-game/tools/lan-checks/network.cjs, src/godot-game/tests/scenarios/phase06-drivers.test.cjs | 64deefa | node test Tracer_HoldStart_BothPeersRelative_MissingActorCoded (a host at -6200 is its own baseline) | repair-2 |
| repair1R-IN-03 | P3 | Fixed | src/godot-game/tools/lan-checks/network.cjs, src/godot-game/tests/scenarios/phase06-drivers.test.cjs | 64deefa | node test Tracer_HoldStart_BothPeersRelative_MissingActorCoded: GUEST_ACTOR_REQUIRED and HOST_ACTOR_REQUIRED instead of a TypeError | repair-2 |
| repair1R-IN-04 | P3 | Fixed | src/godot-game/tests/scenarios/phase06-drivers.test.cjs | 64deefa | node test Tracer_GuestMovement_JudgedFromHoldStart adds Δ 300 (null), Δ 301 (revision returned) and Δ −400 (null) | repair-2 |

Notes on the dispositions:

- **repair1R-IN-01.** The suggested helper with `Rect2` and `VerticalAlignment` parameters cannot be executed by Tier 1: the verification test project links engine-free foundation files only and has no GodotSharp reference. The arithmetic therefore moved to two engine-free static methods of the already linked FoundationPresentation.cs, with an engine-free `TextAlignment` that the observer maps from `VerticalAlignment`. No csproj link changed, so the `phase1-baseline-mtp` pin is untouched. The optional rendered `drawn ⊆ rect` assertion was not added; `Clipped` starts from the rect's own horizontal edges and a band capped at the rect height and offset inside it, and the tests check the band inside the rect for every alignment, including the capped rows.
- **repair1R-IN-02.** The host's baseline is read from the guest's ready snapshot, the same observation that gives the guest's `from`, rather than from the host's own latest frame as suggested. Both baselines then come from one revision of the authoritative state, and `agreement.host` is already required to equal the guest's snapshot at its revision. The host's own latest frame can sit at a different revision from `ready`; the host does not move in either, so the choice changes no outcome, but one instrument keeps the comparison exact.
- **D-33 and D-34 in the same delta.** 64deefa also starts `network.idle-poll`'s window at the first full frame after Host ready (D-33; node test IdlePoll_WindowFromFirstFullFrame_LaterStallFails proves that a 251 ms gap right after the first full frame, and one mid-window, still fail). 48b9697 and 909757f give the Run 1 `CHILD_TIMEOUT` cases of `verification.rules`, `verification.graph` and `state.uncontrolled` a 75 000 `childTimeoutMs`, let the staged children of `ac-08.complete` and `rules.godot-companion-negative` use it, and pin a caller's `childMs` and `overallMs` to it (D-34). RunnerContractTests `VerifyStagedChildLimits` proves every other staged child and caller plan keeps 45 s and that `callerPlan` rejects a mismatched `childMs`.
- **Question 1 (R-73).** Left to the human qualitative reviewer; the executor's reading is in the 07-31 hand-back. No rule text changed.
- **Questions 2 and 3.** Rendered-run matters (UIH reveal, loaded walk deadline); no code change.

## 07-31 repair round 2 review

**Status: reviewed (2026-12-03); its one disposition accepted in repair-3 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the repair-1 fix delta and the D-33 and D-34 implementation as `git diff c4e65b0 4fe10c1` over 12 paths at deep depth. It accepts the four repair-1 dispositions. Its status is `issues_found` with one P3 finding (repair2R-IN-01), disposed below. The front matter binding (`revision` 54f1965) is unchanged: this entry is the review of the delta c4e65b0..4fe10c1, and the fix delta 4fe10c1..HEAD goes to the repair-3 round named below.

### Repair round 2, lane R (12 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-2/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-2
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: 4fe10c1ae21d5550fc212b9ea210b502e6bf5348
base_revision: c4e65b0d311277f5814ca80e8735812620da52ec
files_reviewed: 12
files_reviewed_list:
  - docs/code/engine-generated-spans.json
  - src/godot-game/game/foundation/FoundationDrawObserver.cs
  - src/godot-game/game/foundation/FoundationPresentation.cs
  - src/godot-game/tests/scenarios/phase06-drivers.test.cjs
  - src/godot-game/tests/verification/Phase07WorldCueTests.cs
  - src/godot-game/tests/verification/RunnerContractTests.cs
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/lan-checks/network.cjs
  - src/godot-game/tools/verification/ac08-bindings.cjs
  - src/godot-game/tools/verification/bindings.test.cjs
  - src/godot-game/tools/verification/check.cjs
  - src/godot-game/tools/verification/required-cases.json
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 2, lane R: repair1R-IN-01..04, D-33 and D-34

**Scope.** The 12 lane-R paths of `.local/temp/phase07-review/repair-2/request.json`, reviewed as `git diff c4e65b0 4fe10c1` over those paths. The source commits are 64deefa, 48b9697, ce59b3a and 909757f. The binding commits are 0eb10e6, 693559b and 540ae71. 4fe10c1 is HEAD and the tree is clean.

I read every hand-written hunk in full. I also read the callers and consumers they depend on:
- `waitFor`, `frames`, `actor`, `coherent`, `lifetime` and `tracer` in network.cjs;
- `caseTimeout`, `callerPlan`, `verifyCallerResult`, `runProducerStages` and the main loop's staged branch (check.cjs:778) in check.cjs;
- `deriveCallerStages` and `check` in ac08-bindings.cjs;
- the observer's full `ObserveControl`;
- `FoundationCampAudio.Load`, `Pick`, `Chosen`, `Start` and `Played`, plus FoundationRoot's audio calls (R-73 note).

## Summary

The four repair-1 findings are fixed. D-33 and D-34 are implemented as the creator decided. One P3 test-strength gap remains.

### Adjudication of the repair-1 findings

| ID | Recorded disposition | Verdict | Basis |
| --- | --- | --- | --- |
| repair1R-IN-01 | Fixed (ce59b3a) | **Fixed** | See below. |
| repair1R-IN-02 | Fixed (64deefa) | **Fixed** | See below. |
| repair1R-IN-03 | Fixed (64deefa) | **Fixed** | See below. |
| repair1R-IN-04 | Fixed (64deefa) | **Fixed** | See below. |

**repair1R-IN-01.**
- `TextBand` and `Clipped` reproduce the removed arithmetic exactly:
  - the Fill and zero-line guards;
  - the cap at the rect height (`min(height, mT + n·lh + (n−1)·ls + mB)`);
  - the Centre offset `(H − band)/2` and the Bottom offset `top + H − band`.
- The clip fold matches `Rect2.Intersection` followed by `HasArea`. A disjoint or touching clip yields null, and later clips cannot bring the area back, because max/min keep an inverted extent inverted.
- I checked every expected value in `DrawnExtent_TextBand_FollowsAlignmentAndCap` and `DrawnExtent_Clipped_IntersectsEveryAncestor` by hand: 706.5, 813, 678/79, 756/79, the caps, the nested clips and the touching edges. They are right, so these Tier-1 tests now execute the band and clip arithmetic.
- The engine-side wiring is held by the phase06 regex pins. This wiring is the StyleBoxEmpty gate, the `VerticalAlignment` → `TextAlignment` mapping, the values passed, and the ClipContents ancestor walk. Pins are the strongest window-free proof available, because the Tier-1 project has no GodotSharp reference (07-REVIEW.md note).
- FoundationPresentation.cs is engine-free and already linked (KingdomZombies.Phase1.Tests.csproj:11).

**repair1R-IN-02.**
- `holdStart` takes `hostFrom` from the guest's ready snapshot, and network.cjs:221 compares `agreement.host` with it.
- `Tracer_HoldStart_BothPeersRelative_MissingActorCoded` proves that a host at −6200 is its own baseline.
- Limit: the comparison line itself runs only inside the process-level `tracer`. Changing it back to `-8000` would still pass every node test, so it is proven only by the next `network.tracer` run. I record this as an evidence limit, not as a new finding.

**repair1R-IN-03.** `GUEST_ACTOR_REQUIRED` and `HOST_ACTOR_REQUIRED` replace the TypeError. The node test covers a missing guest, a missing host and a missing snapshot.

**repair1R-IN-04.** The rows at Δ 300 (null), Δ 301 (revision 9) and Δ −400 (null) are present. By reading the code, I confirmed that changing `<=` to `<` fails the Δ 300 row.

### D-33 (idle-poll window)

`idleWindow` excuses exactly one gap: the gap from the first `ready` row to the next row. The judged window starts at `rows[ready+1]`, and every later gap must be ≤ 250 ms, with at least 60 rows over at least 2 s.

**Does a stall after the first frame still fail? Yes.**
- `requireTrue` throws inside the `waitFor` predicate, and `waitFor` propagates the error (network.cjs:124).
- The test fails a 251 ms gap directly after the first full frame, and one mid-window. It accepts exactly 250 ms, rejects fewer than 60 frames, and records `firstFrameMilliseconds`.
- Starting the window at `ready+2` would hide the 251 ms row, so that mutation is also caught.

**Can the "first frame" be chosen so that a real stall is hidden?**
- The first frame is not chosen by a timing heuristic. It is the first `coordinator.Ready` row (FoundationDiagnostics.cs:79) plus one.
- I replayed `idleWindow` over all six recorded `network.idle-poll/idle-host/frames.ndjson` runs (fcecaa85, 4b4a559a, 3f4a513f, 55778786, d1259758, cbc0cbb7). The excused gap is always the 315–327 ms gap into frame `ready+1`, and no other gap above 100 ms comes after it. All six recordings end before 2 s, so the function returns null on each and none can show a full pass.
- Residual, by decision: the excused gap has no ceiling. A multi-second freeze landing exactly on that one gap would pass and appear only as `firstFrameMilliseconds` evidence. D-33 says the gap is "not judged", so this is a question (Q1), not a finding.

### D-34 (75 s child limit)

**Case scope.**
- The set of cases with `childTimeoutMs: 75000` equals the set of Run 1 `CHILD_TIMEOUT` failures in `.local/runs/game-tests/40c5afc3-…/summary.json`. Both sets hold 20 cases and neither has an extra case.
- They are 7 in group `rules` (ac-08.complete was already 75 000, and rules.godot-companion-negative went from 60 000 to 75 000), 12 in `graph` and `state.uncontrolled`. `runner.process.timeout` is a passing negative control and is rightly excluded.
- Every other case keeps the 45 s default. The RunnerContractTests list pin asserts the complete `childTimeoutMs` set, and I executed it: it passes. `caseTimeout` rows show 45 s for `state.random-scope`, `R-67.negative` and `rules.godot-companion-positive`.
- Staged cases skip `caseTimeout` (check.cjs:778), so the case value reaches staged children only through `stagedChildMs`.

**Staged children.** `stagedChildMs` is a closed list of `ac-08.complete` and `rules.godot-companion-negative`. I enumerated every staged case in both catalogs:

| Case | Child limit |
| --- | --- |
| ac-08.complete | 75 s (90 s for Windows repository-auth) |
| rules.godot-companion-negative | 75 s |
| R-50.positive | 45 s (90 s for Windows repository-auth) |
| rules.exemptions | 45 s (90 s for Windows repository-auth) |
| rules.godot-companion-positive | 45 s |
| rules.godot-callsite-boundary | 45 s |
| engine.generated-origin | 45 s (90 s for Windows origin-fixed) |
| engine.generated-boundary | 45 s, although its case limit is 120 s |
| core.permissions | 45 s (90 s for Windows foundation-origin-fixed) |

The evidence supports the 75 s limit:
- In the earlier verification run fe344382, ac-08's `repository-companion-cohort-2` took 44.9 s, and the progress ends after cohort-2. This fits Run 1's ac-08 timeout coming from that companion-cohort family.
- In ded7a9d2, companion-negative's children took 35.6–58.4 s. Companion-positive's children took at most 35.5 s in fe344382, so keeping them at 45 s is consistent.

**callerPlan 45 s pin.**
- `spec.childMs !== stagedChildMs(item)` replaces the literal 45000. `overallMs` is `180000 + n·(childMs + 3000)`, and ac08-bindings derives the same formula from the catalog's `childMs`.
- For rules.godot-companion-negative: 180 000 + 7 × 78 000 = 726 000. This matches the catalog.
- The test isolation gap is repair2R-IN-01.

### R-73 note (camp audio variant pick): confirmed presentation-only

This note is for later reviewers. The pick fits R-73's intent ("controlled time/random choices fit game semantics and replay compatibility"), and it should not be re-flagged as an evasion of RANDOM_SCOPE. Evidence:
- `FoundationCampAudio.Load` seeds once from `Time.GetTicksUsec()` (FoundationCampAudio.Player.cs:79). `Draw(seed, serial)` is a pure SplitMix64 finalizer (FoundationCampAudio.cs:96).
- Its only consumer is `Pick` → `Chosen`/`Interface` → `Start`, which only selects `_streams[play.SampleId]` for a local `AudioStreamPlayer` (Player.cs:198–209, 290).
- The class only reads `FoundationRunReadback`. FoundationRoot calls just `Observe`, `ObserveWork`, `Interface`, `Reset`, `Dispose` and `Played` (FoundationRoot.cs:27, 191, 204, 438–442, 486). Nothing feeds the coordinator, commands, Core state, snapshots or replay.
- Even the diagnostic `Played` list records `eventId:kind:routeId`, not the sample id (Player.cs:295). So the random choice does not reach driver evidence either, and the replayed or authoritative state is unaffected.

### Bindings

- All three `--check` modes pass at 4fe10c1.
- The sha256 values of engine-generated-spans.json (d35fd222…), FoundationDrawObserver.cs (14aaa2a9…), FoundationPresentation.cs (1ee1f785…), Phase07WorldCueTests.cs (2de93991…) and RunnerContractTests.cs (ae1ccf52…) equal their pins in required-cases.json.
- The callers' `repositorySha256` (8b2facd5…) matches ac08-bindings `--check` in both catalogs.

## Info

### repair2R-IN-01: [P3] The D-34 "callerPlan rejects a mismatched childMs" proof does not isolate the childMs pin; deleting the pin leaves the test green

- **File:** `src/godot-game/tests/verification/RunnerContractTests.cs:606-609` (the mismatch loop in `VerifyStagedChildLimits`), for `src/godot-game/tools/verification/check.cjs:335` (`spec.childMs !== stagedChildMs(item)`).
- **Defect.** The test sets `r.callerStages.childMs` to the wrong value but leaves `overallMs` at the catalog's value. Then `spec.overallMs !== 180000 + n·(spec.childMs + 3000)` on the next line rejects with the same `CALLER_PLAN` diagnostic. The test therefore cannot tell the childMs pin from the overallMs pin. The doc comment (line 581) and 07-REVIEW.md both claim it proves that "callerPlan rejects a caller whose pinned childMs differs from its case's limit".
- **Failure scenario (confirmed by mutation).** I ran the test's exact node script against a scratch copy of check.cjs with `|| spec.childMs !== stagedChildMs(item)` deleted. The script still printed success, so the mutant survives. With that pin gone, a catalog edit that sets a caller's `childMs` and `overallMs` consistently passes `callerPlan`. One example is companion-positive at 75 000/`overallMs` 180 000 + n·78 000. `ac08-bindings --check` also passes, because `deriveCallerStages` reads `childMs` from the same catalog. Yet `runProducerStages` still runs those children at `stagedChildMs` (45 s). The pinned plan then misstates the real child limit and widens the `CALLER_AGGREGATE_DEADLINE` budget, and no test reports it. This is the D-34 "and a test proves it" clause.
- **Fix.** In the mismatch loop, set `overallMs` consistently so that only the childMs pin can reject. For example: `r.callerStages.childMs=ms;r.callerStages.overallMs=180000+r.callerStages.stages.length*(ms+3000);`. Keep the `e.diagnostic==='CALLER_PLAN'` predicate. `CALLER_PLAN` is checked before `CALLER_CATALOG_BINDING`, so the pin's own rejection is the one observed. Optionally, also assert `callerPlan(core.permissions).childMs===45000` from the gameplay-checks catalog, the one staged caller the test omits. I ran it, and it is 45 000 today.

## Questions (not defect findings)

1. **D-33 ceiling.** The excused gap into the first full frame is unbounded by design. Does the creator want a generous cap, for example ≤ 1 000 ms? With a cap, a future multi-second first-frame freeze would fail instead of appearing only as `firstFrameMilliseconds` evidence. Without a cap, the current code matches D-33.
2. **D-33 placement stability.** All six recordings put the hitch at `ready+1`, and the hitch also follows a ~440 ms gap into the ready frame itself. If a later change moved the projection one frame later, the hitch would land on a judged gap and fail. That is the strict side, so I do not raise it as a defect, but it could look like a flake.

## Checks actually run

- `node src/godot-game/tools/verification/current-replay.cjs --check` → `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 f03bd65e…`.
- `node src/godot-game/tools/verification/asset-bindings.cjs --check` → `PASS asset-bindings modules=423 valid=180`.
- `node src/godot-game/tools/verification/ac08-bindings.cjs --check` → `PASS ac08-bindings 4fe10c1ae21d rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=8b2facd5…`.
- Unit and driver tests:
  - `node --test …/phase06-drivers.test.cjs` → 164/164.
  - `phase07-drivers.test.cjs` → 166/166.
  - `bindings.test.cjs` → 21/21.
  - `lan-checks/*.test.cjs` → 20/20.
- `node src/godot-game/tools/game-tests/check.cjs --list` → exit 0.
- The node scripts embedded in RunnerContractTests ran directly, both passing:
  - the `childTimeoutMs` list pin;
  - `VerifyStagedChildLimits` → `STAGED_CHILD_LIMITS_VALIDATED`.
- Mutation of `check.cjs:335` in a scratch copy: the test script still passes (repair2R-IN-01). The scratch copy is deleted.
- Programmatic diff of the Run 1 `CHILD_TIMEOUT` set against the catalog's 75 000 set: 20 = 20, no difference.
- Replay of `idleWindow` over the six recorded idle-poll frame logs.
- sha256 of the five bound files against their pins.

## Evidence limits

- I did not build C# or run Tier-1 C# tests. Phase07WorldCueTests 24/24 and `runner.selection` come from 07-31-SUMMARY.md (ded7a9d2). I verified the new tests' expected values by hand.
- I launched no game window, LAN, rendered or phase-end run. These claims have no live confirmation:
  - D-33's pass on a real host;
  - the tracer's `hostFrom` comparison;
  - D-34's 75 s for `ac-08.complete` (not in ded7a9d2);
  - the D-32 band against a real Label.
- The human qualitative components (R-73 among them) stay Pending. The note above is AI evidence for that reviewer, not a pass. No merge is authorized.

### Repair round 2 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, matching its one `repair2R-IN-` heading. The body above is verbatim.
- Reviewed revision 4fe10c1ae21d5550fc212b9ea210b502e6bf5348, base c4e65b0d311277f5814ca80e8735812620da52ec, 12 files.
- Adjudication copied into the repair round 1 table: repair1R-IN-01, repair1R-IN-02, repair1R-IN-03 and repair1R-IN-04 read "Accepted in round" repair-2. The reviewer's evidence limit on repair1R-IN-02 (the `hostFrom` comparison line runs only inside the process-level `tracer`, so only the next `network.tracer` run proves it) is recorded as an evidence limit, not a finding.
- repair2R-IN-01 is fixed by the 07-31 executor (an AI agent, claude-opus-5-5) as the reviewer suggested. A fresh round (repair-3) adjudicates it; the executor writes no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair2R-IN-01 | P3 | Fixed | src/godot-game/tests/verification/RunnerContractTests.cs | 3bc6f3b (bindings a2978f5) | RunnerContractTests `VerifyStagedChildLimits` (case runner.selection): the mismatch loop also sets `overallMs` to 180000 + n·(wrong childMs + 3000), so only the childMs pin (check.cjs:335) can return `CALLER_PLAN`. Mutation: with `\|\| spec.childMs !== stagedChildMs(item)` deleted from check.cjs, the test's script fails (the clone reaches `CALLER_CATALOG_BINDING`); with the pin restored it prints `STAGED_CHILD_LIMITS_VALIDATED` | repair-3 |

Notes on the dispositions:

- **repair2R-IN-01, optional `core.permissions` assertion not added.** An extra `callerPlan` call for `core.permissions` hashes the caller repository once more (about 0.8 s on this machine). With it the script took 4.8 s and the test failed at the 5 s `ProofProtocol.Node` limit (runner.selection, verification run e4375c66-3e07-4488-9129-e730003edd63). Without it the script takes about 4.0 s. `core.permissions` keeps its 45 s child limit through `stagedChildMs`, which is a closed list of two cases, and `callerPlan` rejects a different pinned `childMs` when the case runs; at df8c40e no window-free test asserted it.
  - *Correction (repair3R-IN-01, repair-3).* This note first said that `ac08-bindings --check` holds the 45 s limit. It does not: `deriveCallerStages` reads `childMs` from the catalog (ac08-bindings.cjs:206), so a consistent catalog edit passes `--check`. The catalog test that pins the cases without a long limit (`VerifyCapacityDeclarations`, case runner.selection, which pins the exact `childTimeoutMs` list) does not cover it either: that list is the verification catalog's, and `core.permissions` lives in the gameplay-checks catalog with no `childTimeoutMs`. bebc5f4 adds the assertion (`callerPlan(core.permissions).childMs` = 45 000 in `VerifyStagedChildLimits`). The "about 4.0 s" figure was also too optimistic (repair3R-WR-01).
- **R-73 note (camp audio variant pick).** Recorded as the reviewer wrote it: the pick is presentation-only and should not be re-flagged as an evasion of RANDOM_SCOPE. This is AI evidence for the human qualitative reviewer, not a pass; R-73 stays Pending.
- **Question 1 (D-33 ceiling).** Recorded as a question, not a finding. The current code has no cap on the excused gap into the first full frame, which matches D-33 ("not judged"). Whether to add a generous cap (for example ≤ 1 000 ms) is the creator's decision; no code changed.
- **Question 2 (D-33 placement stability).** Recorded as a question, not a finding. A later hitch on a judged gap fails, which is the strict side; no code changed.

### Repair round 3 request

- Previous revision: 4fe10c1ae21d5550fc212b9ea210b502e6bf5348 (repair-2). Scope: the paths changed in 4fe10c1..HEAD without .planning/ paths, 3 paths, one lane R (src/godot-game/tests/verification/RunnerContractTests.cs, src/godot-game/tools/gameplay-checks/required-cases.json, src/godot-game/tools/verification/required-cases.json).
- Fix: 3bc6f3b (repair2R-IN-01). Bindings: a2978f5 (`ac08-bindings --write`: rows 711, callers 6, repositorySha256 ec08cbfe1e3f).
- Checks at a2978f5: `current-replay --check` PASS (sourceInputsSha256 f03bd65e70d3, unchanged); `asset-bindings --check` PASS modules=423 valid=180; `ac08-bindings --check` PASS rows=711 checked=393 sourceStages=25 callers=6; `check.cjs --cases runner.phase-required,runner.selection` 15417059-54ca-489b-b5d3-eaf2dc86fc16 PASS 2/2; `node --test` bindings 21/21, phase06-drivers 164/164, phase07-drivers 166/166, lan-checks 20/20; `game-tests/check.cjs --list` exit 0. No game window, rendered, LAN or phase-end run.
- Awaiting adjudication (lane R): repair2R-IN-01.
- Request file: .local/temp/phase07-review/repair-3/request.json (ignored), revision = the commit that records this request.

## 07-31 repair round 3 review

**Status: reviewed (2026-12-03); both dispositions accepted in repair-4 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the repair2R-IN-01 fix delta as `git diff 4fe10c1 df8c40e` over 3 paths at deep depth. It accepts repair2R-IN-01. Its status is `issues_found` with one P2 finding (repair3R-WR-01) and one P3 finding (repair3R-IN-01), disposed below. The front matter binding (`revision` 54f1965) is unchanged: this entry is the review of the delta 4fe10c1..df8c40e, and the fix delta df8c40e..3c385f7 went to the repair-4 round below.

### Repair round 3, lane R (3 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-3/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-3
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: df8c40eff094f069e02d89bf124cba450601f675
base_revision: 4fe10c1ae21d5550fc212b9ea210b502e6bf5348
files_reviewed: 3
files_reviewed_list:
  - src/godot-game/tests/verification/RunnerContractTests.cs
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
findings:
  critical: 0
  warning: 1
  info: 1
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 3, lane R: repair2R-IN-01

**Scope.** The 3 lane-R paths of `.local/temp/phase07-review/repair-3/request.json`, reviewed as `git diff 4fe10c1 df8c40e` over those paths. The source commit is 3bc6f3b, the binding commit is a2978f5, and the ledger commit is df8c40e. I also checked the 07-REVIEW.md merge in df8c40e. df8c40e is HEAD and the tree is clean.

I read the changed hunks in full, along with the code they depend on:
- `callerPlan`, `stagedChildMs` and `producerStageTimeout` in check.cjs:322-343 and 618-631;
- `deriveCallerStages` in ac08-bindings.cjs:206;
- the source-set validation in check.cjs:180;
- `ProofProtocol.Node` in ProofProtocol.cs:56-82.

## Summary

repair2R-IN-01 is fixed, and I confirmed this by mutation. The ac-08 rederivation is complete and consistent, and the 07-REVIEW.md merge is verbatim and accurate. I raise one test-reliability problem in the same proof:
- `VerifyStagedChildLimits` runs at about 4.1–5.6 s against a hard 5 s cap. That problem predates this delta, but the ledger now records it as "about 4.0 s".
- One ledger sentence overstates what `ac08-bindings --check` proves.

### Adjudication

| ID | Recorded disposition | Verdict | Basis |
| --- | --- | --- | --- |
| repair2R-IN-01 | Fixed (3bc6f3b, bindings a2978f5) | **Fixed** | Mutation below |

**repair2R-IN-01.**
- In the mismatch loop, the test now sets `overallMs = 180000 + n·(ms + 3000)`, so the overall-budget conjunct (check.cjs:336) holds for the wrong `childMs`.
- `||` short-circuits, so the only conjunct on line 335 or 336 that can fail is `spec.childMs !== stagedChildMs(item)`. `setupMs`, `stages` and `repositorySha256` are unchanged clone values, and the unmutated run shows that they pass.
- `CALLER_PLAN` is checked before `CALLER_CATALOG_BINDING` (check.cjs:338-339), so the pin's own diagnostic is the one observed.

**Mutation.** I ran it in a scratch copy outside the repository. The copy is check.cjs with only its three relative `require`s made absolute. I ran the test's exact script, extracted from the C# string concatenation, via `node -e` from the repository root, the same way `ProofProtocol.Node` runs it.

| check.cjs | Test script | Result |
| --- | --- | --- |
| original | fixed (df8c40e) | exit 0, `STAGED_CHILD_LIMITS_VALIDATED` |
| original | pre-fix (without the `overallMs` line) | exit 0 |
| childMs conjunct deleted | fixed | **exit 1**: `AssertionError … validation function … Received false`, `actual: Error: rules.godot-companion-negative`, `diagnostic: 'CALLER_CATALOG_BINDING'` |
| childMs conjunct deleted | pre-fix | exit 0 (the mutant survives; this reproduces repair2R-IN-01) |
| childMs conjunct deleted | fixed, companion-positive row only | **exit 1**, `diagnostic: 'CALLER_CATALOG_BINDING'` for `rules.godot-companion-positive` |

So both mismatch rows now kill the mutant on their own. The doc comment at RunnerContractTests.cs:579-584 states the strengthened claim accurately. The optional `core.permissions` assertion was left out, and the ledger records why (see IN-01 for the accuracy of that reason).

### ac-08 rederivation

- `ac08-bindings --check` → `PASS ac08-bindings df8c40eff094 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=ec08cbfe…`.
- `current-replay --check` → PASS (`sourceInputsSha256 f03bd65e…`, unchanged, as expected: RunnerContractTests is not a replay input).
- `asset-bindings --check` → `PASS modules=423 valid=180`.
- The sha256 of RunnerContractTests.cs in the working tree is `6ef080fa…`, which equals the pin at verification/required-cases.json:5895. The one `sourceSetSha256` change (line 6994) is produced by `ac08-bindings` (`sha256(JSON.stringify(sources))`, ac08-bindings.cjs:152), and `--check` re-validates it, as does `REPOSITORY_PLAN` (check.cjs:180).
- All six callers' `repositorySha256` moved from `8b2facd5…` to `ec08cbfe…`: five in verification and `core.permissions` in gameplay-checks. Nothing else in the callers changed: `childMs`, `setupMs` and `overallMs` are identical.
- A repository-wide search (excluding `.local/`) finds no remaining reference to the old hashes `ae1ccf52…`, `8b2facd5…` or `605214af…`.

### 07-REVIEW.md merge

- The repair-2 R.md front matter appears verbatim in the fenced `yaml` block. The body from `# Phase 7 repair round 2, lane R` up to `### Repair round 2 merge record` is byte-identical to R.md (13 691 characters, compared programmatically after LF normalisation).
- The heading layout matches the repair-1 merge convention.
- The repair-1 table now reads "Accepted in round" `repair-2` for IN-01..04, and the repair-1 status line was updated. That matches the repair-2 verdicts.
- The repair1R-IN-02 `hostFrom` evidence limit is recorded as a limit, not a finding.
- repair2R-IN-01 is recorded as `Fixed`, `pending (repair-3)`, with the right commits. The executor writes no acceptance of its own. The mutation claim in the Test cell matches what I observed, including the `CALLER_CATALOG_BINDING` detail.
- The R-73 note is recorded as AI evidence, and R-73 stays Pending.
- D-33 Q1 (cap) and Q2 (placement) are recorded as questions, not findings. They correctly state that the uncapped excused gap matches D-33's "not judged" (07-CONTEXT.md:104), and that the cap is the creator's decision. Q1 is still open.
- The repair-3 request block matches request.json (previous 4fe10c1, 3 paths, lane R, revision df8c40e).

## Warnings

### repair3R-WR-01: [P2] `VerifyStagedChildLimits` runs at or above the 5 s `ProofProtocol.Node` cap, so `runner.selection` can fail without any defect

- **File:** `src/godot-game/tests/verification/RunnerContractTests.cs:602-605` (four `callerPlan(find(id),root)` calls plus `callerPlan(neg,root)`), together with `src/godot-game/tests/verification/ProofProtocol.cs:74` (`WaitForExit(milliseconds: 5000)` → `TimeoutException`).
- **Trigger.** Each successful `callerPlan` hashes the whole caller repository (`digest(JSON.stringify(callerRepository(root)))`, check.cjs:337). I profiled one call at 784–956 ms. The script makes five such calls, so its runtime is about 4.0–4.3 s before Node starts up.
- **Measured.** I ran the fixed script 6 times on this 16-core machine at 7% CPU load: 5411, 4403, 5429, 4173, 4112 and 5569 ms. 3 of the 6 runs exceed 5 000 ms. The pre-fix script behaves the same (4159–5250 ms), so the overrun predates 3bc6f3b. It entered with 909757f, and repair-2 did not flag it.
- **Consequence.** `runner.selection` throws `Controlled Node child exceeded 5 seconds` with nothing wrong in the code. That is a false failure of a required runner case, and it gets worse under suite load. Run e4375c66 already shows this exact timeout at 4.8 s. The ledger note at 07-REVIEW.md:2437 says the script is now "about 4.0 s" and treats that as safe. My measurements contradict that margin.
- **Fix.** Pick one:
  - Assert the 45 s cases without re-hashing. For each of the four ids, use `a.equal(c.stagedChildMs(find(id)),45000);a.equal(find(id).callerStages.childMs,45000)`. This is exactly the conjunct `callerPlan` evaluates. Keep the single full `callerPlan(neg,root)`. That removes about 3.2 s and also leaves room for the `core.permissions` assertion.
  - Or give this proof an explicit, larger timeout through a `Node(script, timeoutMs)` overload.
  - Re-run `runner.selection` several times after the change.

## Info

### repair3R-IN-01: [P3] The ledger reason for leaving out the `core.permissions` assertion overstates `ac08-bindings --check`

- **File:** `.planning/phases/07-camp-economy-and-development/07-REVIEW.md:2437`.
- **Issue.** The note says `core.permissions` keeps 45 s "through `stagedChildMs` … and `ac08-bindings --check` re-derives its caller plan". But `deriveCallerStages` reads `childMs` from the catalog (ac08-bindings.cjs:206), as repair2R-IN-01 itself established. A consistent catalog edit to 75 000 with a matching `overallMs` would still pass `--check`. Only `callerPlan`'s runtime pin (check.cjs:335) rejects it, and that happens when `core.permissions` runs, not in any test.
- **Fix.** Reword the second clause, for example: "…and `callerPlan` rejects a different pinned `childMs` when the case runs; no window-free test asserts it". Alternatively, add the assertion after WR-01 frees the time budget.

## Checks actually run

- Mutation matrix above: original or mutant check.cjs × fixed or pre-fix script, plus the companion-positive row alone. The scratch copies were outside the repository (session scratchpad), and no tracked file was edited.
- `ac08-bindings --check`, `current-replay --check` and `asset-bindings --check` → all PASS at df8c40e.
- sha256 of RunnerContractTests.cs against its pin, and a repository-wide search for stale hashes.
- Programmatic verbatim comparison of the repair-2 merge.
- Timing: 3 + 6 wall-clock runs of the proof script, and a per-call `callerPlan` profile (×2).
- I inspected the executor's runs `.local/runs/verification/15417059…` (pass) and `e4375c66…` (contains `Controlled Node child exceeded 5 seconds`).

## Evidence limits

- I did not build C# or run Tier-1 C# tests. I ran the C# proof's node script directly, the same way `ProofProtocol.Node` runs it.
- My timings include node startup but not the .NET harness overhead. The 5 s cap applies to the node child only.
- I launched no game window, LAN, rendered or phase-end run.
- Human qualitative components (R-73 among them) stay Pending. No merge is authorized.

### Repair round 3 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 1, total 2, matching its `repair3R-WR-01` and `repair3R-IN-01` headings. The body above is verbatim.
- Reviewed revision df8c40eff094f069e02d89bf124cba450601f675, base 4fe10c1ae21d5550fc212b9ea210b502e6bf5348, 3 files.
- Adjudication copied into the repair round 2 table: repair2R-IN-01 reads "Accepted in round" repair-3.
- repair3R-WR-01 and repair3R-IN-01 are fixed by the 07-31 executor (an AI agent, claude-opus-5-5). A fresh round (repair-4) adjudicates them; the executor writes no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair3R-WR-01 | P2 | Fixed | src/godot-game/tools/verification/check.cjs, src/godot-game/tests/verification/RunnerContractTests.cs | bebc5f4 (bindings 3a6891a) | RunnerContractTests `VerifyStagedChildLimits` (case runner.selection). `callerPlan` derived the ac-08 repository plan twice per call (the repository pin and `callerExpected`), about 0.4 s each, so the script's five calls derived it ten times. It now derives it at most once per call, only after the cheaper pins hold, and takes an optional precomputed repository; `check.cjs` exports `callerRepository`. The script derives it once for the five 45 s callers; the `rules.godot-companion-negative` call keeps the two-argument path, so the fresh derivation stays exercised. Every assertion of the script is kept. Script time, 8 runs via `node -e` from the repository root: 1128, 1087, 1164, 1284, 1213, 1583, 1630 and 1115 ms (reviewer: 4112–5569 ms). The 5 s `ProofProtocol.Node` limit is unchanged | repair-4 |
| repair3R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-REVIEW.md, src/godot-game/tests/verification/RunnerContractTests.cs | bebc5f4 (ledger: this merge commit) | The repair-2 note no longer credits `ac08-bindings --check`; its correction names what held the limit at df8c40e (`stagedChildMs`'s closed list and `callerPlan`'s runtime pin, no window-free test). With the time freed by WR-01, `VerifyStagedChildLimits` now asserts `callerPlan(core.permissions).childMs` = 45 000 | repair-4 |

Notes on the dispositions:

- **repair3R-WR-01, option chosen.** The reviewer's first option (assert `stagedChildMs` and the pinned `childMs` without `callerPlan`) would drop the full `callerPlan` validation of the four 45 s callers: repository pin, catalog binding and responsibility union. Sharing one derived repository keeps that validation and removes the repeated work instead. The second option (a larger timeout) was not taken: the limit stays 5 s.
- **Mutation matrix (scratch copy of check.cjs, relative requires made absolute, the test's exact script).** Original → exit 0, `STAGED_CHILD_LIMITS_VALIDATED`. The `childMs` conjunct deleted → exit 1 (`CALLER_CATALOG_BINDING`): repair2R-IN-01's mutation is still killed. `core.permissions` added to `LONG_STAGED_CASES` → exit 1 (`CALLER_PLAN` for `core.permissions`): the new assertion pins it. The scratch copy is deleted.
- **repair3R-IN-01, the suggested catalog test.** `VerifyCapacityDeclarations` (case runner.selection) pins the exact `childTimeoutMs` list of the verification catalog, so it pins which of those cases carry a long limit. It does not pin `core.permissions`, which lives in the gameplay-checks catalog and has no `childTimeoutMs`. The correction therefore names the code paths, and the new assertion is the test.

### Repair round 4 request

- Previous revision: df8c40eff094f069e02d89bf124cba450601f675 (repair-3). Scope: the paths changed in df8c40e..HEAD without .planning/ paths, 4 paths, one lane R (src/godot-game/tests/verification/RunnerContractTests.cs, src/godot-game/tools/gameplay-checks/required-cases.json, src/godot-game/tools/verification/check.cjs, src/godot-game/tools/verification/required-cases.json).
- Fix: bebc5f4 (repair3R-WR-01, repair3R-IN-01). Bindings: 3a6891a (`ac08-bindings --write`: rows 711, callers 6, repositorySha256 f3065988903).
- Checks at 3a6891a: `ac08-bindings --check` PASS rows=711 checked=393 sourceStages=25 callers=6; `current-replay --check` PASS (sourceInputsSha256 f03bd65e70d3, unchanged); `asset-bindings --check` PASS modules=423 valid=180; `check.cjs --cases runner.phase-required,runner.selection` c8dfb6e9-80a8-4194-adbe-36d42d5ffbc7 PASS 2/2 (built and run at 3a6891a); `check.cjs --cases runner.selection` 330c84e6-e919-4f21-9a38-6057f8b4b874 and 23aae7b3-022b-4c52-9a30-dde53eba54ba PASS 1/1; `node --test` bindings 21/21, phase06-drivers 164/164, phase07-drivers 166/166, lan-checks 20/20; `game-tests/check.cjs --list` exit 0. No game window, rendered, LAN or phase-end run.
- Awaiting adjudication (lane R): repair3R-WR-01, repair3R-IN-01.
- Request file: .local/temp/phase07-review/repair-4/request.json (ignored), revision = the commit that records this request.

## 07-31 repair round 4 review

**Status: reviewed (2026-12-03); the one disposition was accepted in repair-5 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the repair3R-WR-01 and repair3R-IN-01 fix delta as `git diff df8c40e 3c385f7` over 4 paths at deep depth. It accepts repair3R-WR-01 and repair3R-IN-01. Its status is `issues_found` with one P3 finding (repair4R-IN-01), disposed below. The front matter binding (`revision` 54f1965) is unchanged: this entry is the review of the delta df8c40e..3c385f7, and the fix delta 3c385f7..HEAD goes to the repair-5 round named below.

### Repair round 4, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-4/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-4
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: 3c385f78ecc1d7077f8cb7fcce705d533c60af0d
base_revision: df8c40eff094f069e02d89bf124cba450601f675
files_reviewed: 4
files_reviewed_list:
  - src/godot-game/tests/verification/RunnerContractTests.cs
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/check.cjs
  - src/godot-game/tools/verification/required-cases.json
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 4, lane R: repair3R-WR-01 and repair3R-IN-01

**Scope.** The 4 lane-R paths of `.local/temp/phase07-review/repair-4/request.json`, reviewed as `git diff df8c40e 3c385f7` over those paths. The source commit is bebc5f4, the binding commit is 3a6891a, and the ledger commit is 3c385f7. I also checked the 07-REVIEW.md merge in 3c385f7. 3c385f7 is HEAD and the tree was clean when I started.

I read the changed hunks in full, along with the code they depend on:
- `callerRepository`, `callerExpected` and `callerPlan` in check.cjs:281-346;
- `repositoryPlan` (check.cjs:175-214) and `read` (check.cjs:16), to see whether a derived plan is cached or shared between calls;
- `stagedChildMs` and `LONG_STAGED_CASES` in check.cjs:622-625;
- every non-test caller of `callerPlan`: check.cjs:350 (`callerBindings`), 391 (`verifyCallerResult`) and 520 (`caseTimeout`), plus gameplay-checks/check.cjs:41 (`csharp`, `core.permissions`);
- `VerifyCapacityDeclarations` (RunnerContractTests.cs:528-545) and `ProofProtocol.Node` (ProofProtocol.cs:56-82).

## Summary

Both dispositions are **Fixed**:
- The shared repository copy is sound. It is derived in the same synchronous script against the same root, neither callee mutates it, and the digest pin re-validates every supplied copy.
- No assertion was dropped. The 5 s limit is unchanged.
- The script now runs in about 1.1–2.0 s, or up to 2.9 s with six copies running in parallel.
- The new `core.permissions` assertion kills both the code mutation and a catalog-shaped mutation with `CALLER_PLAN`.
- The bindings and the ledger are consistent.

I raise one P3 test gap, which predates this delta. Bebc5f4 made it more relevant: no window-free test kills deletion of `callerPlan`'s `repositorySha256` conjunct, and that conjunct is now also what validates a caller-supplied repository.

### Adjudication

| ID | Recorded disposition | Verdict | Basis |
| --- | --- | --- | --- |
| repair3R-WR-01 | Fixed (bebc5f4, bindings 3a6891a) | **Fixed** | Code trace, timing and the mutation matrix below |
| repair3R-IN-01 | Fixed (bebc5f4, ledger 3c385f7) | **Fixed** | Mutation below; corrected ledger line verified |

**repair3R-WR-01, cache correctness.**

How `callerPlan` gets the repository:
- `repository ??= callerRepository(root)` sits in the last conjunct of the `||` chain (check.cjs:340). `||` short-circuits, so either an earlier conjunct is true and `reject` throws, or the chain reaches the last conjunct and `repository` is assigned.
- `callerExpected` (check.cjs:343) is therefore never reached with `repository` undefined.
- The plan is derived at most once per call, and only after the cheaper pins hold. The doc comment at check.cjs:322-324 is accurate.

Why a shared copy cannot be mutated or stale:
- `read` does not cache (check.cjs:16-21), so every `callerRepository` call returns a fresh parse. `rep` in the test and the `required-cases.json` objects returned by `require` are distinct object graphs.
- `callerExpected` only reads `repository.stages` and `repository.cohorts` (`filter`, `map`, spread). It stores `row.rowIds` by reference inside new stage objects that are only `JSON.stringify`'d, and it mutates nothing. `callerPlan` does not mutate it either. No shared object can change between the five callers.
- A supplied copy is still checked against each caller's pin. Two script variants, each mutating `rep` right after it is derived (`rep.cohorts.pop()`, and `rep.cohorts[0].rowIds=[]`), both fail at the first caller with `CALLER_PLAN` (`R-50.positive`).
- A copy that went stale on disk after it was derived would not be re-hashed against the files. But the only supplier is one synchronous `node -e` script against an unchanged root, which is the precondition the doc comment states.

Assertions and the limit:
- Comparing the old and new script, every assertion is kept: the nine `producerStageTimeout` rows, the four 45 s `callerPlan` calls (still the full three-argument `callerPlan`, so the repository pin, catalog binding and responsibility union are still checked), `neg` at 75 000 with its `overallMs`, and both mismatch rows. `core.permissions` is the only addition.
- `ProofProtocol.Node` still has `WaitForExit(milliseconds: 5000)` (ProofProtocol.cs:74). ProofProtocol.cs is not in the diff.

Normal callers:
- The four non-test call sites pass two arguments. For them `repository` is `undefined`, so they derive exactly as before.
- The one behavioural difference is that `callerExpected` no longer derives a second, independent plan. The pin and the expected stages now come from one snapshot. That is equivalent or stricter, never weaker.
- `callerExpected` has no other caller.
- check.cjs is an `outside-validator` (required-cases.json:6910-6913, `sha256: null`), and no tracked file pins the hash of the old check.cjs (`168a6eba…`), so changing it needs no rebinding.

**repair3R-IN-01.**
- The new assertion `a.equal(c.callerPlan(perm,root,rep).childMs,45000)` reads `core.permissions` from the gameplay-checks catalog. `callerPlan` re-checks it against `spec.catalog` (`CALLER_CATALOG_BINDING`), which passes.
- Mutation results are in the matrix below. Both the code mutation (`core.permissions` added to `LONG_STAGED_CASES`) and a catalog-shaped mutation fail with `CALLER_PLAN` for `core.permissions`. The catalog-shaped mutation sets `perm.callerStages.childMs=75000` with a consistent `overallMs` (180000 + 72·78000), so only the `childMs` pin can reject it.
- The corrected line in 07-REVIEW.md is accurate on each point:
  - `stagedChildMs` is a closed list of two cases (check.cjs:622-624).
  - `callerPlan` rejects a different pinned `childMs` when the case runs (gameplay-checks/check.cjs:41 calls `baseline.callerPlan` before staging).
  - `deriveCallerStages` copies the catalog `childMs`, so `--check` does not hold the limit.
  - `VerifyCapacityDeclarations` pins only the verification catalog's `childTimeoutMs` list (RunnerContractTests.cs:533). `core.permissions` has no `childTimeoutMs` (checked: `'childTimeoutMs' in perm` → `false`).
  - "at df8c40e no window-free test asserted it" is true for that revision.

### Mutation matrix

I ran each row in a scratch copy outside the repository: check.cjs with its three relative `require`s made absolute, and the test's exact script extracted from the C# concatenation. Each row ran via `node -e` from the repository root.

| check.cjs | Script | Result |
| --- | --- | --- |
| original | as committed | exit 0, `STAGED_CHILD_LIMITS_VALIDATED` |
| `core.permissions` added to `LONG_STAGED_CASES` | as committed | **exit 1**, `CALLER_PLAN` `core.permissions` |
| `childMs` conjunct deleted | as committed | **exit 1**, `CALLER_CATALOG_BINDING` (repair2R-IN-01 is still killed) |
| original | `perm` childMs 75 000 with a consistent overallMs | **exit 1**, `CALLER_PLAN` `core.permissions` |
| original | `rep.cohorts.pop()` | **exit 1**, `CALLER_PLAN` `R-50.positive` |
| original | `rep.cohorts[0].rowIds=[]` | **exit 1**, `CALLER_PLAN` `R-50.positive` |
| `??=` replaced by `=` (shared copy ignored) | as committed | exit 0 in 4 423 ms, which confirms that the saving comes from sharing |
| `repositorySha256` conjunct deleted | as committed | **exit 0: the mutant survives** (IN-01) |

### Timing (window-free)

- Sequential, 8 runs: 1147, 1079, 1568, 2003, 1079, 1089, 1102 and 1095 ms. This agrees with the ledger's 1087–1630 ms.
- Six copies in parallel, 3 runs each (18 runs): 1535–1653 ms, and 2675–2866 ms for the later wave. All passed.
- `check.cjs --case runner.selection` (fresh build, DLL 15:33 newer than the source 15:24) → `PASS 1/1`, run `fc88ec2a-c3f6-45d1-b486-1043ffc98ace`, 32.6 s wall-clock.

### Bindings and ledger

- `ac08-bindings --check` → `PASS ac08-bindings 3c385f78ecc1 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=f3065988…`.
- `current-replay --check` → `PASS … sourceInputsSha256 f03bd65e…` (unchanged).
- `asset-bindings --check` → `PASS modules=423 valid=180`.
- `node --test bindings.test.cjs` → 21/21.
- The sha256 of RunnerContractTests.cs is `8f617b1c…`, which equals the pin at verification/required-cases.json:5895. All six callers moved from `ec08cbfe…` to `f3065988…` (five in verification and `core.permissions` in gameplay-checks). Their `childMs`, `setupMs` and `overallMs` are unchanged.
- A tracked-file search outside `.planning/` finds no remaining reference to the old hashes `ec08cbfe…`, `6ef080fa…` or `9497a98e…`.
- The repair-3 R.md body appears verbatim in 07-REVIEW.md (9 439 characters, compared programmatically after LF normalisation), and the front matter appears verbatim in its fenced `yaml` block.
- repair2R-IN-01 reads "Accepted in round" `repair-3`. Both new dispositions read `pending (repair-4)`. The repair-4 request block matches request.json (previous df8c40e, 4 paths, lane R).
- The disposition text is accurate: "derives it once for the five 45 s callers", "every assertion … is kept", the 5 s limit is unchanged, and the explanation of why option 1 was rejected (it would drop full `callerPlan` validation of the four callers) is correct.

## Info

### repair4R-IN-01: [P3] No window-free test kills deletion of `callerPlan`'s `repositorySha256` pin, and since bebc5f4 that pin is also the only check of a caller-supplied repository

- **File:** `src/godot-game/tools/verification/check.cjs:340`, `src/godot-game/tests/verification/RunnerContractTests.cs:602-609`.
- **Issue.**
  - With `|| spec.repositorySha256 !== digest(JSON.stringify(repository ??= callerRepository(root)))` replaced by `|| (repository ??= callerRepository(root), false)`, `VerifyStagedChildLimits` still prints `STAGED_CHILD_LIMITS_VALIDATED`.
  - No other test exercises the conjunct. ExemptionTests.cs:666, bindings.test.cjs:58 and rebind-gates.cjs:403 check catalog consistency, not the `CALLER_PLAN` rejection.
  - The gap predates this delta. But the new third parameter makes the conjunct the guard for a supplied `repository`. Without it, a supplied copy that differs in a field `callerExpected` does not read (for example `keys`, `bindings`, `sources[].sha256`) is accepted silently.
- **Fix.** Add a cheap negative row to the script before `const neg=`. It needs no extra derivation:
  ```js
  a.throws(()=>c.callerPlan(find('R-50.positive'),root,{...rep,keys:[]}),e=>e.diagnostic==='CALLER_PLAN');
  ```
  Verified in scratch: it passes on the original check.cjs (1 112 ms) and fails the pin-deleted mutant (`Missing expected exception`). Rederive the ac-08 bindings afterwards.

## Checks actually run

- Every row of the mutation matrix, plus the proposed IN-01 assertion against the original check.cjs and the pin-deleted mutant. Scratch copies were in the session scratchpad. No tracked file was edited.
- The three `--check` modes, `node --test bindings.test.cjs`, and `check.cjs --case runner.selection`.
- 8 sequential and 18 parallel timed runs of the extracted script.
- Hash pins, a stale-hash search, a hash search for the old check.cjs, and a programmatic verbatim comparison of the repair-3 merge.

## Evidence limits

- `runner.selection` was the only C# case I ran. I ran no other Tier-1 C# tests.
- I launched no game window, LAN, rendered or phase-end run.
- The run folder `.local/runs/verification/fc88ec2a-…` is left for task-end cleanup.
- Human qualitative components (R-73 among them) stay Pending. No merge is authorized.

### Repair round 4 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, matching its one `repair4R-IN-` heading. The body above is verbatim.
- Reviewed revision 3c385f78ecc1d7077f8cb7fcce705d533c60af0d, base df8c40eff094f069e02d89bf124cba450601f675, 4 files.
- Adjudication copied into the repair round 3 table: repair3R-WR-01 and repair3R-IN-01 read "Accepted in round" repair-4.
- repair4R-IN-01 is fixed by the 07-31 executor (an AI agent, claude-opus-5-5) with the reviewer's one-line assertion. A fresh round (repair-5) adjudicates it; the executor writes no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair4R-IN-01 | P3 | Fixed | src/godot-game/tests/verification/RunnerContractTests.cs | a8223ff (bindings df480a0) | RunnerContractTests `VerifyStagedChildLimits` (case runner.selection): before `const neg=`, the script passes `R-50.positive` a supplied repository `{...rep,keys:[]}` and expects `CALLER_PLAN`. `callerExpected` does not read `keys`, so only the `repositorySha256` conjunct (check.cjs:340) can reject it. Mutation: with that conjunct replaced by `(repository ??= callerRepository(root), false)` in check.cjs, the test's script exits 1 (`Missing expected exception`); with check.cjs restored it exits 0 and prints `STAGED_CHILD_LIMITS_VALIDATED`. Script time, 6 runs via `node -e` from the repository root: 1139–1158 ms; the 5 s `ProofProtocol.Node` limit is unchanged | repair-5 |

Notes on the dispositions:

- **repair4R-IN-01, mutation proof.** The mutant was applied in place to check.cjs after the binding commit df480a0, the script was extracted from the C# concatenation and run via `node -e` from the repository root, and check.cjs was restored with `git checkout`. The tree was clean afterwards.

### Repair round 5 request

- Previous revision: 3c385f78ecc1d7077f8cb7fcce705d533c60af0d (repair-4). Scope: the paths changed in 3c385f7..HEAD without .planning/ paths, 3 paths, one lane R (src/godot-game/tests/verification/RunnerContractTests.cs, src/godot-game/tools/gameplay-checks/required-cases.json, src/godot-game/tools/verification/required-cases.json).
- Fix: a8223ff (repair4R-IN-01). Bindings: df480a0 (`ac08-bindings --write`: rows 711, callers 6, repositorySha256 c182dda899ac).
- Checks at df480a0: `ac08-bindings --check` PASS rows=711 checked=393 sourceStages=25 callers=6; `current-replay --check` PASS (sourceInputsSha256 f03bd65e70d3, unchanged); `asset-bindings --check` PASS modules=423 valid=180; `check.cjs --cases runner.phase-required,runner.selection` 1da0601d-f36c-48e5-b895-d5a9f11546f6 PASS 2/2; `node --test` bindings 21/21, phase06-drivers 164/164, phase07-drivers 166/166, lan-checks 20/20; `game-tests/check.cjs --list` exit 0. No game window, rendered, LAN or phase-end run.
- Awaiting adjudication (lane R): repair4R-IN-01.
- Request file: .local/temp/phase07-review/repair-5/request.json (ignored), revision = the commit that records this request.

## 07-31 repair round 5 review

**Status: reviewed (2026-12-03), clean. The 07-31 repair cycle is closed.** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the repair4R-IN-01 fix delta as `git diff 3c385f7 800bbc2` over 3 paths at deep depth. It accepts repair4R-IN-01 and raises no finding (status `clean`). The front matter binding (`revision` 54f1965) is unchanged: this entry is the review of the delta 3c385f7..800bbc2. No fix delta remains, so no repair-6 round is requested.

### Repair round 5, lane R (3 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-5/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-5
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: 800bbc26692ea7653bb60a5117ddce4e4823cd6c
base_revision: 3c385f78ecc1d7077f8cb7fcce705d533c60af0d
files_reviewed: 3
files_reviewed_list:
  - src/godot-game/tests/verification/RunnerContractTests.cs
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
  necessity: 0
status: clean
```

# Phase 7 repair round 5, lane R: repair4R-IN-01

**Scope.** The 3 lane-R paths of `.local/temp/phase07-review/repair-5/request.json`, reviewed as `git diff 3c385f7 800bbc2` over those paths. The commits are a8223ff (fix), df480a0 (bindings) and 800bbc2 (ledger). I also checked the 07-REVIEW.md merge in 800bbc2. 800bbc2 is HEAD, and the tree was clean at the start and at the end.

I read the changed hunks and the code they depend on:
- `callerPlan`, `callerExpected` and `callerRepository` in check.cjs:281-346;
- `repositoryPlan` in check.cjs:175-214, to confirm that `rep.keys` is a 42-entry array, so `keys:[]` really changes the digest;
- `ProofProtocol.Node` in ProofProtocol.cs:56-82, which still has `WaitForExit(milliseconds: 5000)`.

## Summary

repair4R-IN-01 is **Fixed**. The new row is exactly the assertion proposed in repair-4, and it sits before `const neg=`. Here is why it isolates the pin:
- The other conjuncts of `callerPlan` do not read `repository`.
- `CALLER_CATALOG_BINDING` reads the catalog, not the repository.
- `callerExpected` reads only `repository.stages` and `repository.cohorts`. A spread with `keys:[]` leaves both unchanged.
- So only the `repositorySha256` conjunct (check.cjs:340) can throw `CALLER_PLAN` for this row, and the ledger's claim is accurate.

The row also kills a second mutant that was not asked about: ignoring the supplied copy (`??=` replaced by `=`). That mutant pins against a fresh derivation, accepts the altered copy, and fails with `Missing expected exception`.

The bindings and the ledger are consistent. I found no defect in the diff.

### Adjudication

| ID | Recorded disposition | Verdict | Basis |
| --- | --- | --- | --- |
| repair4R-IN-01 | Fixed (a8223ff, bindings df480a0) | **Fixed** | Mutation matrix and timing below |

### Mutation matrix

All runs used a scratch copy outside the repository:
- check.cjs had its three relative `require`s made absolute.
- The script is the test's exact script, extracted programmatically from the C# concatenation in RunnerContractTests.cs at HEAD.
- Each run used `node -e` from the repository root.

| check.cjs | Result |
| --- | --- |
| as committed (in place, not mutated) | exit 0, `STAGED_CHILD_LIMITS_VALIDATED` |
| scratch copy, unmutated | exit 0, `STAGED_CHILD_LIMITS_VALIDATED` |
| `repositorySha256` conjunct replaced by `(repository ??= callerRepository(root), false)` | **exit 1**, `Missing expected exception` at column 1416, which is the new `a.throws` (it starts at offset 1413) |
| `repository ??=` replaced by `repository =` (supplied copy ignored) | **exit 1**, `Missing expected exception` at the same row |

### Timing (window-free)

- Committed script, 4 runs: 1415, 1200, 1588 and 1245 ms.
- Unmutated scratch copy, 3 runs: 1114, 1864 and 1132 ms.
- All runs are well under the 5 s `ProofProtocol.Node` limit.
- `check.cjs --case runner.selection` → `PASS 1/1`, run `ff760cc6-4182-4e79-9630-472026465537`. The summary's `revision` is 800bbc2.

### Bindings and ledger

- `ac08-bindings --check` → `PASS ac08-bindings 800bbc26692e rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=c182dda899ac…`.
- `current-replay --check` → `PASS … sourceInputsSha256 f03bd65e…` (unchanged).
- `asset-bindings --check` → `PASS modules=423 valid=180`.
- `node --test bindings.test.cjs` → 21/21.
- The sha256 of RunnerContractTests.cs is `1b15b458…`, which equals the new pin at verification/required-cases.json:5895. `sourceSetSha256` is rederived. All six callers moved from `f3065988…` to `c182dda8…`: five in verification and `core.permissions` in gameplay-checks. Their `childMs`, `setupMs` and `overallMs` are unchanged.
- No file under `src/` or `docs/` still contains `f3065988…`, `8f617b1c…` or `05c33a84…`.
- The repair-4 R.md front matter equals the fenced `yaml` block in 07-REVIEW.md. The body equals the merged body after LF normalisation and trimming. Both were compared programmatically.
- The repair-3 rows read "Accepted in round" `repair-4`. repair4R-IN-01 reads `pending (repair-5)`.
- The repair-5 request block matches request.json: previous 3c385f7, 3 paths, lane R.
- The disposition's line reference (check.cjs:340) and its counts (rows 711, callers 6) are correct.

## Checks actually run

- The mutation matrix and the timed runs above. The scratch copies are in the session scratchpad. No tracked file was edited.
- The three `--check` modes, `node --test bindings.test.cjs`, and `check.cjs --case runner.selection`.
- Hash pins, a stale-hash search, and a programmatic verbatim comparison of the repair-4 merge.

## Evidence limits

- `runner.selection` was the only C# case I ran.
- I launched no game window, LAN, rendered or phase-end run.
- The run folder `.local/runs/verification/ff760cc6-…` is left for task-end cleanup.
- Human qualitative components stay Pending. No merge is authorized.

### Repair round 5 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: clean`, findings critical 0, warning 0, info 0, total 0, and it has no `repair5R-` heading. The body above is verbatim.
- Reviewed revision 800bbc26692ea7653bb60a5117ddce4e4823cd6c, base 3c385f78ecc1d7077f8cb7fcce705d533c60af0d, 3 files.
- Adjudication copied into the repair round 4 table: repair4R-IN-01 reads "Accepted in round" repair-5.
- No new disposition. Every repair-round finding (repair1R-IN-01 to repair4R-IN-01) now reads "Accepted in round", so the 07-31 repair cycle closed clean. Task 2 of 07-31 resumes with the focused rendered reruns.

## 07-31 repair round 6 review

**Status: reviewed (2026-12-03), `issues_found`; every disposition was accepted in repair-7 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the repair round 2 delta (Run 2 driver repairs F33–F37, F39–F42 and D-35 for F43) as `git diff 800bbc2 e4587e8` over 7 paths at deep depth. It found one P2 (repair6R-CR-01), one P3 warning (repair6R-WR-01) and two P3 infos (repair6R-IN-01, repair6R-IN-02), disposed below. The front matter binding (`revision` 800bbc2) is unchanged: this entry is the review of the delta 800bbc2..e4587e8, and the fix delta e4587e8..HEAD goes to the repair-7 round named below.

### Repair round 6, lane R (7 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-6/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-6
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: e4587e873f24d905e271056b3be054da88a11965
base_revision: 800bbc26692ea7653bb60a5117ddce4e4823cd6c
files_reviewed: 7
files_reviewed_list:
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-lan.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
  - src/godot-game/tests/verification/RunnerContractTests.cs
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/check.cjs
  - src/godot-game/tools/verification/required-cases.json
findings:
  critical: 1
  warning: 1
  info: 2
  total: 4
  necessity: 0
status: issues_found
```

# Phase 7 repair round 6, lane R: Run 2 driver repairs and D-35

**Scope.** This review covers the 7 lane-R paths of `.local/temp/phase07-review/repair-6/request.json`, as `git diff 800bbc2 e4587e8` over those paths. The commits are fd39a6a (D-35), cd9749c (F43), 6cd6d3b (F33, F40, F42), ce3b974 (F34–F37, F39, F41) and e4587e8 (bindings). I also read the 07-SCENARIOS row 5 change and the D-35 text. I checked each driver claim against the game source and against Run 2's own frames, `fd657230…/solo/frames.ndjson`, which I read without modifying it. HEAD is e4587e8, and the tree was clean at the start and at the end.

## Summary

One repair is a deterministic regression. The **F36 precondition `repairWalking` can never hold** on production state, so `phase07.solo.repairs` will now always fail with `CAMP_PRECONDITION` (repair6R-CR-01). Its tier-1 test models game behaviour the game does not have.

The other repairs fix real driver defects and do not loosen a game assertion:

| Fix | Verdict |
| --- | --- |
| F33 | Correct. The game draws `NearbyTarget` at (800, 46) window-local, which is (824, 158) on screen (UI-SPEC lines 206–212). `drawnInside` is sound because every clipping ancestor is itself judged. |
| F40 | Correct. |
| F42 | The nearest-site hint is specified: 07-24-PLAN must-have UA-6 says "camp.hint.site with the nearest in-reach site's label", and the game's `ReachId` implements it. The driver's new rule (hint = the site E opens first) is stricter, not looser. |
| F34 | The bag-equipped commit still proves the drag, so a no-op drag cannot be masked. |
| F35 | The baseline-row logic is correct, and the 64-entry slide is tested. |
| F37 | Correct. |
| F39 | Not vacuous. `CAMP_WAIT` on the first hit stays, and an unreachable stand throws. |
| F41 | Correct, but the disabled-at-stock rule is still unasserted (repair6R-WR-01). |

D-35 is exact. It adds `core.permissions` with child 75 000 ms and overall 180 000 + 72 × 78 000 = 5 796 000 ms. Windows `foundation-origin-fixed` stays at 90 000 ms and Linux moves to 75 000 ms. The four other callers stay at 45 000 ms.

## Critical Issues

### repair6R-CR-01 (P2): `repairWalking` is always false, so the repairs case always fails

**File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:1384-1386`, used at `:1432-1434`. Its test is `phase07-drivers.test.cjs:1442-1452`.

**Defect.** The predicate requires that no People row has `Activity === 'Repairing'` with `TargetId === site`. The game sets that activity as soon as it assigns the workers, while they are still walking.

Run 2 shows this in frames.ndjson:
- Frame 6390 (Elapsed 34 429) is the first frame with `Order: "Repair"`. It has `Workers: 0`, and survivor-02, 03 and 04 already have `Activity: "Repairing", TargetId: "right.wall.1"` at X 1 537.
- Frames 6390–6408 keep that state: `Workers` 0 while the actors walk to X 20 530.
- At frame 6409 (Elapsed 41 776), `Workers` becomes 3.
- Before frame 6390, `Order` is null, so the predicate is false there too.

**Failure scenario.** Every frame that `run.last` can return after `order()` makes `repairWalking` false. The case therefore always throws `CAMP_PRECONDITION the repair of right.wall.1 is already worked before the extra arrow`, so the focused attempt fails F36 again with a new signature. The unit row `'a survivor repairing' → false` encodes this non-production model, so the 205/205 pass hides the problem.

**Fix.** Judge walking by the site's present-worker count only:
```js
const repairWalking = (row, siteId) => camp7.site(row, siteId)?.Order === 'Repair'
  && !(camp7.site(row, siteId).Workers > 0);
```
Replace the test row with the Run 2 shape: `Workers` 0 and three `Repairing` rows → true.

The Run 2 walk took about 7.3 s of host time, which leaves the arrow its flight time. Consider re-checking the predicate on the `before` row that `structureAttack` returns, because its clear-line wait can add near steps.

## Warnings

### repair6R-WR-01 (P3): the F41 skip relies on "Max disabled at stock" but never asserts it

**File:** `src/godot-game/tests/scenarios/phase07-lan.cjs:251-255`

**Defect.** 07-UI-SPEC:260 says "+ and Max are disabled at the current stock". No Phase 7 driver judges this rule:
- `quoteMatches` and `quantityStep` do not judge it.
- `solo.sales` checks disabled controls only on the empty screen.

`selectMax` now skips the click whenever the quantity equals the stock, so Run 2's accidental evidence (a click that waited on a disabled control) is gone and nothing replaced it.

**Failure scenario.** A regression that leaves Max or + enabled at stock passes every rendered case.

**Fix.** In the at-stock branch, wait on a draw where `QuantityMax` and `QuantityIncrease` are visible and `disabled === true`, and record it.

## Info

### repair6R-IN-01 (P3): 07-SCENARIOS rows 2 and 3 no longer describe the drivers

**File:** `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md:119-120`

- Row 2 says "Both activate Max". After F41 the clamped guest does not.
- Row 3 says the hint uses "the panel's `SiteTitle`". After F42 it is the title of the panel E opened first, the tower, not the wall panel that the row then judges.

Row 5 was updated for F36, so these two rows are inconsistent with it. **Fix:** amend both rows and cite 07-24-PLAN UA-6 for the nearest site.

### repair6R-IN-02 (P3): the D-35 aggregate budget is larger than the suite limit

**File:** `src/godot-game/tools/gameplay-checks/required-cases.json:47` compared with `src/godot-game/tools/game-tests/suites.cjs:13`

`overallMs` is 5 796 000 (96.6 min). The game-tests limit for the whole `gameplay-checks` child is 70 min. A slow run is therefore killed as a suite timeout before `CALLER_AGGREGATE_DEADLINE` can name the case. The budget before this change, 3 636 000, fitted under the limit.

There is no current failure: Run 2 reached stage 61 of 72 in about 19 min. **Fix:** record the relationship in D-35 or raise the suite limit.

## Checks actually run

- `ac08-bindings --check` → `PASS ac08-bindings e4587e873f24 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4310478091d6…`.
- `current-replay --check` → `PASS … f03bd65e…`.
- `asset-bindings --check` → `PASS modules=423 valid=180`.
- `node --test bindings.test.cjs` → 21/21.
- `node --test phase07-drivers.test.cjs` → 205/205.
- The sha256 of RunnerContractTests.cs is `03cbe4e9…`, which equals the pin. No `3636000` is left in `src/` or `docs/`.
- I extracted the `VerifyStagedChildLimits` script programmatically from the C# and ran it with `node -e` from the repository root. Each run exited 0 with `STAGED_CHILD_LIMITS_VALIDATED`, in 1 133, 1 139 and 1 161 ms.
- Mutation matrix on scratch copies of check.cjs:

  | Mutant | Result |
  | --- | --- |
  | `core.permissions` dropped from `LONG_STAGED_CASES` | exit 1, `CALLER_PLAN` |
  | its fixed-replay 90 s branch removed | exit 1, 75000 ≠ 90000 |
  | `rules.godot-companion-positive` added to the list | exit 1 |
  | `engine.generated-boundary` added to the list | exit 1, 120000 ≠ 45000 |

- Run 2 frames.ndjson streamed read-only: the repair timeline for CR-01 and the `Defenses` shape for F39.

## Evidence limits

- I did not run the C# case `runner.phase-required` that hosts the proof. Another session's MSBuild was running, and I did not want to rebuild the shared test assembly under it.
- I launched no game window, LAN, rendered or phase-end run.
- My scratch files are in the session scratchpad. No tracked file was edited.
- Human qualitative components stay Pending. No merge is authorized.

### Repair round 6 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 1, warning 1, info 2, total 4, matching its `repair6R-CR-01`, `repair6R-WR-01`, `repair6R-IN-01` and `repair6R-IN-02` headings. The body above is verbatim.
- Reviewed revision e4587e873f24d905e271056b3be054da88a11965, base 800bbc26692ea7653bb60a5117ddce4e4823cd6c, 7 files.
- Repair-6 opened a new review cycle after the clean repair-5, so it had nothing to adjudicate.
- All four findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5). A fresh round (repair-7) adjudicates them; the executor writes no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair6R-CR-01 | P2 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | efd748b | `RepairWalking_OpenUnworkedRepair_Only` (phase07-drivers): the Run 2 shape (Order Repair, Workers 0, three Repairing survivors walking) holds; Workers 3 (frame 6409) or 1, no open repair or no such site does not. `repairWalking` judges only `Order === 'Repair'` and `!(Workers > 0)`. Following the reviewer's second point, `structureAttack` takes an optional guard judged again on the row its clear-line wait settles on; the repairs case passes `repairWalking` as that guard, and the test proves that no arrow is fired once workers arrived during the wait | repair-7 |
| repair6R-WR-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-lan.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 2a182fb | `SelectMax_AtStock_NotClicked`: `stockDisabled` requires `QuantityIncrease` and `QuantityMax` visible with `disabled === true` (07-UI-SPEC:260; the game's `Quote.Stepper` enabled rule is `Quantity < Stock`); an enabled + or Max, hidden or missing controls, or a quantity below the stock fail. `selectMax` waits on such a draw in both branches (already clamped and clicked), and the sales case records each as `maxDisabled` | repair-7 |
| repair6R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md | e56dfe2 | Documentation: row 2 says only a peer below the stock activates Max and adds the disabled-at-stock observation; row 3 names the nearest site in reach (07-24-PLAN UA-6, `left.tower.1` at the wall's stand). Row 7 (night) also follows D-36 | repair-7 |
| repair6R-IN-02 | P3 | Fixed | src/godot-game/tools/game-tests/suites.cjs, src/godot-game/tools/game-tests/runner.test.cjs, src/godot-game/tools/gameplay-checks/check.cjs, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md | 43c2e81 | `ChildLimit_GameplayChecks_CoversSelectedCaseDeadlines` (game-tests runner tests): the gameplay-checks child limit is derived as the sum of the selected cases' own deadlines (staged `setupMs + overallMs`, plain C# 180 000 ms command limit, rendered 0) plus a 5 min start margin, never below 70 min. The full headless batch is 7 236 000 ms (> core.permissions' 5 856 000); batches without core.permissions, the rendered batch and other adapters keep their base. Noted under D-35 | repair-7 |

Notes on the dispositions:

- **repair6R-IN-02, option chosen.** Raising the fixed limit to cover the worst case would also let a hung rendered gameplay child run that long. The limit is derived per batch instead, from the deadlines the gameplay-checks catalog and `gameplay-checks/check.cjs` already declare, so a later budget change moves it with no second edit.
- **Also in the repair-7 scope (not a finding): D-36 (F38).** The creator decided that F38 is a driver artifact (07-CONTEXT D-36). `phase07.solo.night` now far-steps into the evening before the hunter job, while every ordinary survivor rests at the fire, and uses steps of at most 1 000 ms after it (4be2aed, cb5c409; test `NightSteps_FarStepWhileSurvivorWalks_Rejected`).

### Repair round 7 request

- Previous revision: e4587e873f24d905e271056b3be054da88a11965 (repair-6). Scope: the paths changed in e4587e8..HEAD without .planning/ paths, 6 paths, one lane R (src/godot-game/tests/scenarios/phase07-drivers.test.cjs, src/godot-game/tests/scenarios/phase07-lan.cjs, src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tools/game-tests/runner.test.cjs, src/godot-game/tools/game-tests/suites.cjs, src/godot-game/tools/gameplay-checks/check.cjs).
- Fixes: efd748b (repair6R-CR-01), 2a182fb (repair6R-WR-01), e56dfe2 (repair6R-IN-01), 43c2e81 (repair6R-IN-02); D-36 driver for F38: 4be2aed, cb5c409. No rebinding needed.
- Checks at e56dfe2: `ac08-bindings --check` PASS rows=711 checked=393 sourceStages=25 callers=6 (repositorySha256 4310478091d6, unchanged); `current-replay --check` PASS (f03bd65e70d3); `asset-bindings --check` PASS modules=423 valid=180; `game-tests/check.cjs --case basic.strict-build,basic.pure` 5250c45c-6de6-4aac-97ac-4452df1e204c PASS 2/2; gameplay-checks headless batch `889ea49d-007f-4cdb-bd54-564e900a35e0`: child PASS 7/7 incl. all 72 `core.permissions` stages, parent `Source changed during execution` (docs edited during the run, not credited); clean rerun `7dc1a2da-083e-423a-8ba5-1b8437212aec` at 5ea6d7f PASS 7/7; `node --test` phase07-drivers 216/216, phase06-drivers 164/164, bindings 21/21, game-tests catalog 34/34, runner 19/19, basic 3/3, lan-checks 20/20. No game window, rendered, LAN or phase-end run.
- Awaiting adjudication (lane R): repair6R-CR-01, repair6R-WR-01, repair6R-IN-01, repair6R-IN-02.
- Request file: .local/temp/phase07-review/repair-7/request.json (ignored), revision = the commit that records this request.

## 07-31 repair round 7 review

**Status: reviewed (2026-12-03), `issues_found`; both dispositions were accepted in repair-8 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the repair-6 fix delta and the D-36 driver as `git diff e4587e8 ff64c4f` over 6 paths at deep depth. It accepts repair6R-CR-01, repair6R-WR-01, repair6R-IN-01 and repair6R-IN-02 and judges D-36 a real driver fix. Its status is `issues_found` with two P3 infos (repair7R-IN-01, repair7R-IN-02), disposed below. The front matter binding (`revision` 800bbc2) is unchanged: this entry is the review of the delta e4587e8..ff64c4f, and the fix delta ff64c4f..HEAD goes to the repair-8 round named below.

### Repair round 7, lane R (6 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-7/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-7
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: ff64c4f97b6d5e76ede27f436158eb7a9e8c3436
base_revision: e4587e873f24d905e271056b3be054da88a11965
files_reviewed: 6
files_reviewed_list:
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-lan.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
  - src/godot-game/tools/game-tests/runner.test.cjs
  - src/godot-game/tools/game-tests/suites.cjs
  - src/godot-game/tools/gameplay-checks/check.cjs
findings:
  critical: 0
  warning: 0
  info: 2
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 7, lane R: repair-6 fixes and D-36

**Scope.** This review covers the 6 lane-R paths of `.local/temp/phase07-review/repair-7/request.json`, as `git diff e4587e8 ff64c4f` over those paths. The commits are efd748b (CR-01), 2a182fb (WR-01), cb5c409 (D-36/F38), 43c2e81 (IN-02) and e56dfe2 (IN-01, 07-SCENARIOS). I also read the D-35 and D-36 text in 07-CONTEXT.md, the repair-round-2 section of 07-RENDERED-EVIDENCE.md, `.local/temp/f38/f38-out.txt`, and the game source each driver change depends on. I streamed Run 2's frames (`fd657230…/solo/frames.ndjson`) read-only. HEAD is ff64c4f, and the tree was clean at the start and at the end.

## Summary

All four repair-6 findings are fixed by real driver or limit changes. None of them loosens a game assertion. The night-case rework (D-36) is sound, and it still proves the hunter is exterior at nightfall. The two remaining items are documentation-grade (P3).

| Item | Verdict |
| --- | --- |
| repair6R-CR-01 | **Fixed.** See below. |
| repair6R-WR-01 | **Fixed.** See below. |
| D-36 / F38 | **Real driver fix, not a hidden game bug.** See below. |
| repair6R-IN-02 | **Fixed.** See below. |
| repair6R-IN-01 | **Fixed.** Row 2 describes the F41 skip and `maxDisabled`. Row 3 describes the nearest-site hint and cites UA-6 and F42, matching `guestSiteHint` (lan.cjs:51-58). Row 7 matches `nightCase` step for step. |

### repair6R-CR-01: fixed

In Run 2:

| Frame | Elapsed | `Order` | `Workers` | Repairing survivors |
| --- | --- | --- | --- | --- |
| 6389 | — | null | 0 | — |
| 6390 | 34 429 | Repair | 0 | 3, at X 1 537 |
| 6390–6408 | — | Repair | 0 | walking to X 23 530 |
| 6409 | 41 776 | Repair | 3 | arrived |

- The order and the money charge (180→170) commit in the same frame (6390). So the check right after `order()` sees `Order` set and holds.
- `repairWalking` (solo.cjs:1419) is true on frames 6390–6408.
- It is false at 6409 (workers arrived) and false while `Order` is null (6389). The tests cover all three cases (drivers.test:27-36).
- **Guard after the clear-line wait.** `structureAttack` re-judges the guard on `before`, the row the clear-line wait settles on (solo.cjs:896). It does so before the fixture request, so no arrow is fired once workers have arrived. The test at drivers.test:37-58 proves this.
- **The clear-line wait cannot stall here.** The stand-in is at X 40 000 and the wall at X 25 000 (Run 2 frame 6388). The workers come from the west, so `clearShot` holds throughout their walk.
- **Margin.** The arrow's flight is about 0.6 s (15 u at 25 u/s, combat.json). The workers need about 7.3 s of game time to arrive. No race is left in practice.

### repair6R-WR-01: fixed

- **It cannot pass unless both controls are disabled.** `stockDisabled` (lan.cjs:194-195) requires both `QuantityIncrease` and `QuantityMax` to be present, `visible`, and `disabled === true`.
- **The `disabled` flag is real.** `disabled` is `control is BaseButton { Disabled: true }` (FoundationDrawObserver.cs:263).
- **It matches the game rule.** The game sets both buttons' `Enabled` to `any && Quantity < line.Stock` (FoundationCampQuote.cs:280-284).
- **Both branches judge it**, through `run.after`, with `before.drawFrame - 1` as the minimum frame. A stale draw below the stock cannot satisfy `atMax`. The stub test rejects Max enabled, + enabled, hidden controls, a missing +, and below-stock draws.
- `maxDisabled` records each draw.

### D-36 / F38: real driver fix, not a hidden game bug

**Why far steps at rest are safe:**
- Wildlife moves only away from a camp character within danger distance (RunCampResources.Wildlife.cs:160-216).
- Hunger is off (`food-wildlife.json` `"hunger": false`).
- Run 2 frames 7438–7446 show every unassigned survivor Idle, at the main building, with Movement idle, up to E 378 935. They leave that state only to haul once a carcass exists.
- So nothing moves during the pre-job far steps.

**The hunter still hunts late in the day.** Hunting is blocked only by `_context.Night`, which is the clock's `Night` (RunCampDuty.Hunt.cs:239, RunCampPolicy.cs:32). The night warning does not block it.

**Resting detection.** It uses Activity Idle, `AtMainBuilding === true` and actor Movement `'idle'`, and it excludes the controlled player through `ControllerSlot`. A misdetection would be conservative: the case fails closed with `CAMP_WAIT` or `STEP_BOUNDS` and never steps far.

**The AC-09 proof is unchanged and still strict:**
- The edge must be before nightfall (new check, solo.cjs:1666-1668).
- The hunter must be more than 12 u from main and in view.
- There must be one InterruptedNightfall for the hunter, which must be Retreating with Reason Nightfall.

**Timing against Run 2:**

| Event | Time after the job commit (E 2 911) |
| --- | --- |
| Hunter beyond 12 u | 7.1 s (E 10 012) |
| Player arrives at main + 40 u | about 14.5 s |
| Kill | 15.5 s (E 18 452) |
| Estimated return inside the refuge | about 32 s |

With nightfall 20–25 s after the job, the kill wait keeps a margin of 3.5–8.5 s. At the edge the hunter is still out near the carcass (X ≈ 36–46 u, in view).

### repair6R-IN-02: fixed

- The gameplay-checks child runs its cases serially (check.cjs:105-109), so the sum of the per-case deadlines is the correct worst case.
- The derived limits are pinned by the test:

  | Batch | Limit |
  | --- | --- |
  | Full headless | 60 000 + 5 796 000 + 6 × 180 000 + 300 000 = 7 236 000 ms (120.6 min) |
  | `core.permissions` alone | 102.6 min |
  | Headless without `core.permissions` | 70 min |
  | Rendered | 70 min |
  | Other adapters | their base limits |

- `childLimit` is the only consumer of `limits`, so no other budget contradicts it.
- The D-35 sub-note records the relationship.

## Info

### repair7R-IN-01 (P3): the night-lead rationale states an unobserved Run 2 fact and contradicts itself

**File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:1614-1616` and `:1634`. Also `.planning/phases/07-camp-economy-and-development/07-CONTEXT.md:111` (D-36) and `07-RENDERED-EVIDENCE.md:443`.

**Defect.** The sources disagree:

| Source | Hunter leaves the refuge distance | Hunter is back inside |
| --- | --- | --- |
| solo.cjs:1614-1616 and RENDERED-EVIDENCE:443 | about 7 s after the job | about 32 s after it ("in Run 2") |
| solo.cjs:1634 and D-36 | about 10 s | 33 s |

The frames settle the first column. The hunter crosses X 12 000 at E 10 012, 7.1 s after the job committed at E 2 911. The second column was never observed in Run 2. The far step at frame 7443 (E 18 552 → 198 816) carried the hunter away first. The 32 s figure is an extrapolation: a 3 u/s walk to the carcass at X 47 071 and back to 12 u.

**Failure scenario.** No runtime failure: the 20–25 s lead has margin either way. However, `NightLead.max < 32_000`, the test assertion that the bound is "inside the trip", rests on a figure presented as measured. A later recalibration could trust it wrongly.

**Fix.** Make the four places say "about 7 s (Run 2 frames, E 10 012)" and "about 32 s (extrapolated from the 3 u/s walk; not observed in Run 2)".

### repair7R-IN-02 (P3): the `winnerIndexOf` comment is detached from its function

**File:** `src/godot-game/tests/scenarios/phase07-lan.cjs:46-51`

**Defect.** The comment "Finds the one accepted click of a contest, or fails with CAMP_CONTEST…" now sits directly above the `guestSiteHint` comment and function, 14 lines away from `winnerIndexOf` (line 60). It was introduced by 6cd6d3b in the repair-6 range, which inserted `guestSiteHint` between the comment and its function. The repair-6 review missed it.

**Failure scenario.** A reader takes `guestSiteHint`'s contract from the wrong comment. There is no runtime effect.

**Fix.** Move lines 46-47 down to directly above `function winnerIndexOf`.

## Checks actually run

- `ac08-bindings --check` → `PASS ac08-bindings ff64c4f97b6d rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4310478091d6…`
- `current-replay --check` → `PASS … 57 historical, 25 changed, 40 added; sourceInputsSha256 f03bd65e70d3…`
- `asset-bindings --check` → `PASS asset-bindings modules=423 valid=180`
- `node --test phase07-drivers.test.cjs` → 216/216.
- `node --test runner.test.cjs` → 19/19, including `ChildLimit_GameplayChecks_CoversSelectedCaseDeadlines`.
- Run 2 frames.ndjson, streamed read-only with scratch scripts:
  - the repair timeline, frames 6302–6412;
  - money and order alignment, frames 6386–6393;
  - the night-case hunter, player and people timeline, frames 6627–7450.

## Evidence limits

- I made no game window, rendered, LAN or phase-end run.
- I did not rerun the 120-minute headless gameplay-checks batch.
- Mutation probes were by inspection of the test stubs, not executed on mutated copies.
- No tracked file was edited. Scratch scripts are in the session scratchpad.
- Human qualitative components stay Pending. No merge is authorized.

### Repair round 7 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 2, total 2, matching its `repair7R-IN-01` and `repair7R-IN-02` headings. The body above is verbatim.
- Reviewed revision ff64c4f97b6d5e76ede27f436158eb7a9e8c3436, base e4587e873f24d905e271056b3be054da88a11965, 6 files.
- Adjudication copied into the repair round 6 table: repair6R-CR-01, repair6R-WR-01, repair6R-IN-01 and repair6R-IN-02 read "Accepted in round" repair-7.
- Both findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) with comment and documentation edits only; no behaviour changes. A fresh round (repair-8) adjudicates them; the executor writes no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair7R-IN-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md | 2917689 | Documentation: every statement uses the value the driver relies on, the measured exit about 7 s after the job (Run 2 frames, Elapsed 10 012), as the reviewer measured; the 10–33 s range in D-36 and the nightCase comment is gone. The return inside the refuge about 32 s after the job is marked extrapolated from the 3 u/s walk and not observed, in the NightLead comment, the nightCase comment, D-36, the F38 note and the drivers test name and message (`NightLead.max < 32_000` is unchanged). phase07-drivers 216/216 | repair-8 |
| repair7R-IN-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-lan.cjs | c350a95 | Documentation: the CAMP_CONTEST comment moves from above `guestSiteHint` to directly above `function winnerIndexOf` | repair-8 |

### Repair round 8 request

- Previous revision: ff64c4f97b6d5e76ede27f436158eb7a9e8c3436 (repair-7). Scope: the paths changed in ff64c4f..HEAD without .planning/ paths, 3 paths, one lane R (src/godot-game/tests/scenarios/phase07-drivers.test.cjs, src/godot-game/tests/scenarios/phase07-lan.cjs, src/godot-game/tests/scenarios/phase07-solo.cjs).
- Fixes: 2917689 (repair7R-IN-01), c350a95 (repair7R-IN-02). No rebinding needed.
- Checks at c350a95: `ac08-bindings --check` PASS rows=711 checked=393 sourceStages=25 callers=6 (repositorySha256 4310478091d6, unchanged); `current-replay --check` PASS (f03bd65e70d3); `asset-bindings --check` PASS modules=423 valid=180; `node --test` phase07-drivers 216/216, phase06-drivers 164/164, runner 19/19. No game window, rendered, LAN or phase-end run.
- Awaiting adjudication (lane R): repair7R-IN-01, repair7R-IN-02.
- Request file: .local/temp/phase07-review/repair-8/request.json (ignored), revision = the commit that records this request.

## 07-31 repair round 8 review

**Status: reviewed (2026-12-03), clean. The repair cycle of 07-31 repair round 2 is closed.** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the repair-7 fix delta as `git diff ff64c4f 5c3533a` over 3 paths at deep depth. It accepts repair7R-IN-01 and repair7R-IN-02 and raises no finding (status `clean`). No fix delta remains, so no repair-9 round is requested. The front matter now binds `revision` 5c3533a, the clean reviewed HEAD (merge record below).

### Repair round 8, lane R (3 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-8/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-8
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: 5c3533a87dadf2f6b8a09276005b457cc5b40209
base_revision: ff64c4f97b6d5e76ede27f436158eb7a9e8c3436
files_reviewed: 3
files_reviewed_list:
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-lan.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
  necessity: 0
status: clean
```

# Phase 7 repair round 8, lane R: repair-7 info fixes

**Scope.** This review covers the 3 lane-R paths of `.local/temp/phase07-review/repair-8/request.json`, as `git diff ff64c4f 5c3533a` over those paths. The commits are 2917689 (repair7R-IN-01) and c350a95 (repair7R-IN-02). I also read the matching D-36 text in 07-CONTEXT.md:111 and the F38 note in 07-RENDERED-EVIDENCE.md:443. HEAD is 5c3533a, and the tree was clean at the start and at the end.

## Summary

Both repair-7 infos are fixed. The diff changes only comments, one `t.test` title and one `assert` message. A word-level diff with comment lines removed shows only those two strings, so no behaviour changed. I found no new defect.

| Item | Verdict |
| --- | --- |
| repair7R-IN-01 | **Fixed.** See below. |
| repair7R-IN-02 | **Fixed.** See below. |

### repair7R-IN-01: fixed

All four places now give the same figures:

| Place | Hunter leaves the refuge distance | Return inside |
| --- | --- | --- |
| solo.cjs:1614-1618 (the `NightLead` rationale) | about 7 s, Elapsed 10 012 | about 32 s, extrapolated from the 3 u/s walk, not observed |
| solo.cjs:1636-1637 (the `nightCase` comment) | about 7 s | about 32 s, extrapolated, not observed |
| drivers.test:1539 and :1542 | 7 s | 32 s extrapolated |
| D-36 (07-CONTEXT.md:111) and the F38 note (07-RENDERED-EVIDENCE.md:443) | about 7 s, Elapsed 10 012 | about 32 s, extrapolated, not observed |

- The 10 s and 33 s figures are gone from all of these places.
- The kill time (Elapsed 18 452, about 15.5 s after the job) is consistent with the repair-7 timeline.
- `NightLead` and the assertion predicates are unchanged.

### repair7R-IN-02: fixed

The `winnerIndexOf` comment now sits directly above `function winnerIndexOf` (lan.cjs:58-60). `guestSiteHint` keeps only its own comment (lan.cjs:46-48).

## Checks actually run (at 5c3533a)

- `ac08-bindings --check` → `PASS ac08-bindings 5c3533a87dad rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4310478091d6…`. The hash is unchanged from repair-7, so no rebinding was needed.
- `current-replay --check` → `PASS 57 historical, 25 changed, 40 added; sourceInputsSha256 f03bd65e70d3…`
- `asset-bindings --check` → `PASS asset-bindings modules=423 valid=180`
- `node --test phase07-drivers.test.cjs` → 216/216.

## Evidence limits

- Window-free only. I made no game window, rendered, LAN or phase-end run.
- No tracked file was edited.
- Human qualitative components stay Pending. No merge is authorized.

### Repair round 8 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: clean`, findings critical 0, warning 0, info 0, total 0, and it has no `repair8R-` heading. The body above is verbatim.
- Reviewed revision 5c3533a87dadf2f6b8a09276005b457cc5b40209, base ff64c4f97b6d5e76ede27f436158eb7a9e8c3436, 3 files.
- Adjudication copied into the repair round 7 table: repair7R-IN-01 and repair7R-IN-02 read "Accepted in round" repair-8.
- No new disposition. Every repair-round finding (repair1R-IN-01 to repair7R-IN-02) now reads "Accepted in round", so the 07-31 repair cycle closed clean at the reviewed HEAD 5c3533a. Task 2 of 07-31 resumes with the focused rendered attempt.
- Front matter (07-31 Task 2 Step 6): `revision` 800bbc2 → 5c3533a (`previous_revision` 54f1965 kept), `rounds` 10 → 13, `repair_rounds` 5 → 8, `repair_range` 58d9439..5c3533a, `files_reviewed` 185 → 188 (adds the three repair-6 paths not yet listed: `src/godot-game/tools/game-tests/runner.test.cjs`, `src/godot-game/tools/game-tests/suites.cjs`, `src/godot-game/tools/gameplay-checks/check.cjs`), `findings_repair_rounds` P2 2, P3 12, total 14, open 0 (repair-6: one P2 and three P3; repair-7: two P3; repair-8: none). The union of the repair-6, repair-7 and repair-8 lanes equals `git diff --name-only 800bbc2..5c3533a` without `.planning/` (10 paths).

## 07-31 repair round 9 review

**Status: reviewed (2026-12-03), `issues_found`; every finding is fixed and was accepted in repair-10 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed repair round 3 (Run 3 driver repairs F44–F50) as `git diff 5e29d9c 5c00451` over 4 paths at deep depth. It found one P2 warning (repair9R-WR-01, necessity), one P3 warning (repair9R-WR-02) and two P3 infos (repair9R-IN-01, repair9R-IN-02), disposed below. The front matter binding (`revision` 5c3533a) is unchanged: this entry is the review of the delta 5e29d9c..5c00451, and the fix delta 5c00451..HEAD goes to the repair-10 round named below.

### Repair round 9, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-9/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-9
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: 5c00451606777adeb64fdfa48c42f5093c5e4c9e
base_revision: 5e29d9cbc85ebec50559084f9bb392e684db68a1
files_reviewed: 4
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-lan.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
findings:
  critical: 0
  warning: 2
  info: 2
  total: 4
  necessity: 1
status: issues_found
```

# Phase 7 repair round 9, lane R: repair round 3 (Run 3 F44–F50)

**Scope.** This review covers the 4 lane-R paths of `.local/temp/phase07-review/repair-9/request.json`, as `git diff 5e29d9c 5c00451` over those paths. The commits are 7d90c86 (F44), a529199 (F49), eba4c1a (F45–F48, F50) and f987037 (07-SCENARIOS row 1). I traced the changed helpers into the game source they depend on:

- `FoundationCampAudio.Player.Interface`, `FoundationRoot._Process` and `FoundationDrawObserver` (F47 clocks);
- `RunCombat.CoolingDown`/`Pay` and `RunCombatFixture.Trigger` (F48);
- `FoundationInventoryWorkspace*.cs` `ReportAction` and the placeholder labels (F50);
- `FoundationCoordinator*` `RunActionFeedback` (F50);
- `FoundationCampWindow.People` (F46);
- `phase06-rendered.cjs` `focus`/`after`/`click` (F49);
- `scenarios.cjs` `reveal`/`clippingRects`/`requireUnclipped` (F44).

I also checked the Run 3 F44–F50 records and the Repair round 3 table in 07-RENDERED-EVIDENCE.md:486-516. The tree was clean at the start and at the end.

## Summary

I found no loosened test that hides a game defect, with one exception. F48's single `Cooldown` retry can only fire on a game defect, and it then passes silently (WR-01). F49 is a necessary driver fix, but the acceptance contract still describes the old choreography (WR-02).

| F | Verdict |
| --- | --- |
| F44 | **Real fix.** `clickPoint` changes only a horizontal track that a clip cuts. I checked this by reading the code and the 1 000+ shape equivalence test. `clippingRects` now also runs for `_h_scroll`, which is only an extra read. `reveal` still stops after 20 attempts. `pointDetail` reports the point, the rect and the visible part. The cause is still a lead, as the evidence says. |
| F45 | **Real fix, spec intact.** Neither the spec nor the UI-SPEC sets which carried container a quick transfer fills. The game fills the first container with room (`TransferQuick`, automatic placement), so an empty bag window is not a game defect. Row 1 still right-clicks an item inside the equipped bag. The drag also tests deliberate placement, and the quick-slot reference still follows the stack (spec :283). `fillBag` does nothing when the bag already has contents. |
| F46 | **Terminates.** The loop is limited to 48 Tabs. Each `after` call has its deadline, and a Tab that does not move focus fails. A missing row ends in `CAMP_PRECONDITION … never focused`. Focusing a row does not select it: `Pressed` selects (People.cs:259). Doc gap: IN-01. |
| F47 | **Proven.** `nowMilliseconds` is `GetTicksMsec` at the start of `_Process` (FoundationRoot.cs:145). `Interface` plays at `GetTicksMsec` in the same `_Process` (:439, Player.cs:121). `drawMicroseconds` is `GetTicksUsec`, so all three use one clock. Plays 25–54 ms apart, measured against the authored 40 ms (`now - last < cooldown`), is consistent with the skip. A player cannot click a second, different control within 40 ms, so a real player's tab click keeps its confirm sound. Both header-click paths (`selectTab`, `closeCamp`) wait. |
| F48 | **Masking risk.** See WR-01. |
| F49 | **Real fix.** D-49 requires a focus before each peer's click. The contract text is stale. See WR-02. |
| F50 | **Real fix.** `RunActionFeedback` takes only final statuses, set from the host result (GuestPublication.cs:152, RunWire.cs:59), so a `quick` receipt that is not `Applied` is a denial. `requestPending`'s texts match Input.cs:586-589. `after` has a deadline, so the wait cannot hang. Matcher scope: IN-02. |

## Warnings

### repair9R-WR-01: the `Cooldown` retry can only pass a cooldown defect (P2)

**File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:1001-1027` (retry at :1024-1025, record only at :1919)
**Category:** necessity

**Defect.** The game rejects an attack while `ElapsedMilliseconds < AttackAvailableAt`, and accepting an attack sets `AttackAvailableAt = Elapsed + rule.Interval` (RunCombat.cs:135, :147). `aimedAttack` already waits until `Elapsed >= state.aimedAt + 1200`, where `aimedAt` is the Elapsed of the previous receipt frame. That value is not earlier than the time the attack was accepted. The danger session resets `aimedAt` (:1850) and makes no earlier stand-in attack. So in a correct game a `Cooldown` after that wait cannot happen.

**Failure scenario.** Suppose a regression makes the bow cooldown longer than authored, scaled up to 2× the interval, or leaves a stale `AttackAvailableAt`. The first request is then refused, the retry is accepted, and the case passes. The refusal lands only in `aimed`, and no assertion reads it.

**Fix.** Treat `Cooldown` after a full interval wait as a failure, for example `CAMP_BOW_COOLDOWN` with the two Elapsed values. If the receipt frame's Elapsed can come before the time of acceptance, add a one-tick margin to the wait instead. Either way, assert that every `aimed` entry is `Accepted`.

### repair9R-WR-02: the contest contract still says "same resting draws, back to back" (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md:113`, `:119`, `:120`; `src/godot-game/tests/scenarios/phase07-lan.cjs:5-6`, `:315-316`

**Defect.** `contested` (lan.cjs:151-162) now works peer by peer:

1. It focuses the peer. The focus acknowledgement is followed by a draw that shows the window focused (phase06-rendered.cjs:243-247).
2. It reads that peer's own resting draw.
3. It clicks.

As a result, the second peer's resting draw is read after the first peer's click. The contract and the comments still state that both control points come from the same resting draws, with no wait between the clicks.

**Failure scenario.** The second peer's resting draw can already show the winner's commit. That pushes runs towards the unsent/`corrected` path. `contest` accepts both paths, so this is not masking. But the rendered evidence ("which path occurred") is then judged against a choreography that the driver no longer runs.

**Fix.** Restate 07-SCENARIOS:113 and rows 2–3 as follows: the peers are focused in turn (D-49), each click follows that peer's own resting draw, and the delay is one focus round trip. Update the lan.cjs comments to match. Optionally, record each peer's resting `drawFrame` and `nowMilliseconds` in the case evidence.

## Info

### repair9R-IN-01: row 2 does not mention the Tab presses before roster clicks (P3)

**File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:865-889`; `07-SCENARIOS.md:100` (row 2)

All five `selectRow` calls (:1098, :1151, :1171, :1180, :1752) can now press Tab up to 48 times before the click. Row 2's production input says "select the controlled survivor's row" and does not mention these presses. The limit of 48 has no stated basis, such as the number of focusable controls on People. **Fix:** name the Tab-into-view step in row 2 and derive or explain the limit.

### repair9R-IN-02: `requestPending` also matches the nearby placeholder label (P3)

**File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:312-318`

Two different labels match the same pattern, the path `InventoryWorkspace/InventoryPanels/@Label@N` with the text `Opening inventory…`:

- the `ReportAction` feedback label (`_message` on `_content`, FoundationInventoryWorkspace.cs:271);
- the nearby-selector placeholder (External.cs:150, :189-193), which is not a request.

The placeholder is temporary in the camp Stash tab. If it ever persists, `dragItem` times out under the label "no pending workspace request". **Fix:** match the feedback label by its rect (336, 464), or give it a name in production.

## Checks actually run (at 5c00451)

- `node --test phase07-drivers.test.cjs` → 244/244.
- `node --test phase06-drivers.test.cjs` → 164/164.
- `ac08-bindings --check` → `PASS … 5c0045160677 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4310478091d6…`.
- `current-replay --check` → `PASS 57 historical, 25 changed, 40 added; sourceInputsSha256 f03bd65e70d3…`.
- `asset-bindings --check` → `PASS modules=423 valid=180`.

## Evidence limits

- These checks run without a game window. I made no game window, rendered, LAN or phase-end run, so none of F44–F50 is proven fixed in a run.
- F44's cause remains unproven.
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

### Repair round 9 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 2, info 2, total 4, necessity 1, matching its `repair9R-WR-01`, `repair9R-WR-02`, `repair9R-IN-01` and `repair9R-IN-02` headings. The body above is verbatim.
- Reviewed revision 5c00451606777adeb64fdfa48c42f5093c5e4c9e, base 5e29d9cbc85ebec50559084f9bb392e684db68a1, 4 files.
- Repair-9 opened a new review cycle after the clean repair-8, so it had nothing to adjudicate.
- All four findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5). A fresh round (repair-10) adjudicates them; the executor writes no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair9R-WR-01 | P2 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 6d6e118 | `AimedAttack_WithinBowInterval_WaitsAndJudgesTheStatus` (phase07-drivers): a `Cooldown` receipt after the full interval wait fails with `CAMP_BOW_COOLDOWN` naming both Elapsed values, sends no second request and leaves `aimedAt` at the last accepted request; another refusal fails as `CAMP_PRECONDITION`. `allAimedAccepted` (called where the danger case records `aimed`) fails with `CAMP_AIMED_REFUSED` on an empty list or any entry that is not Accepted. The Cooldown retry is removed | repair-10 |
| repair9R-WR-02 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md, src/godot-game/tests/scenarios/phase07-lan.cjs | a79605e | Documentation: the Contests bullet and LAN rows 2 and 3 say the peers are focused in turn (D-49), each click follows that peer's own resting draw read after its focus (the second after the first click), one focus round trip apart, and that the second resting draw may already show the winner's commit (the unsent path). The lan.cjs header, `contested` and sales comments match. `Contested_EachPeerFocusedBeforeItsClick` already pins the order | repair-10 |
| repair9R-IN-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md | 6d6e118, a79605e | `SelectRow_RowBelowTheRoster_ScrolledIntoViewFirst`: the fixed 48 is replaced by `rosterTabLimit`, the visible interactive controls of the draw before the first press (one Tab cycle; 102 for a roster at the DT-07 `populationCap` of 100 plus two controls; labels and hidden rows not counted); a Tab that returns the focus to a control already held fails at once ("not in the Tab cycle"), and the walk stops after `limit` presses ("never focused within 5 Tab presses"). Row 2 names the Tab presses before every roster-row click and their bound | repair-10 |
| repair9R-IN-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 6d6e118 | `QuickWithdraw_PendingRequest_NotDeniedAndNotPressed`: `NearbyFeedback` counts with any of the four pending texts; an unnamed direct InventoryPanels label counts only with `Moving item…` or `Consuming food…`, the texts `ReportAction` can write to the workspace feedback label (select and browse are always nearby, Input.cs `Send`). The nearby-selector placeholder (`Opening inventory…`, and a browse text on it) is not pending, alone or beside a real `NearbyFeedback` request | repair-10 |

Notes on the dispositions:

- **repair9R-WR-01, no margin.** RunCombat.cs:135 refuses while `ElapsedMilliseconds < AttackAvailableAt` and :147 sets `AttackAvailableAt = ElapsedMilliseconds + interval` on acceptance. Elapsed is a whole `long` that never decreases, and the receipt row is published after the accepted attack, so the receipt's Elapsed is not earlier than the acceptance; the bow interval is 1.2 s, exactly 1 200 ms. A request sent once a row shows `Elapsed >= aimedAt + 1200` is decided at an Elapsed of at least that, so no tick margin is justified and none was added.
- **repair9R-IN-02, Run 3 draw 898 reread.** Rereading Run 3 guest-1's draws showed that the `@Label@646` with `Opening inventory…` (x 824–1238, the nearby column) was the selector placeholder, not the workspace feedback label; the earlier test cited it as a pending request. The test now cites it as the placeholder. No pending text was matched on the workspace feedback label in Run 3; F50's pending wait rests on `NearbyFeedback` (`Moving item…`, draws 903–909), which is unchanged.
- **repair9R-IN-01, bound derived.** The observer records every visible `BaseButton` and `LineEdit` as `interactive` (FoundationDrawObserver.Interactive), roster rows scrolled out of view included, so their count bounds one Tab cycle. The cycle check also stops a walk that loops through fewer controls.

### Repair round 10 request

- Previous revision: 5c00451606777adeb64fdfa48c42f5093c5e4c9e (repair-9). Scope: the paths changed in 5c00451..HEAD without .planning/ paths, 3 paths, one lane R (src/godot-game/tests/scenarios/phase07-drivers.test.cjs, src/godot-game/tests/scenarios/phase07-lan.cjs, src/godot-game/tests/scenarios/phase07-solo.cjs). 07-SCENARIOS.md (WR-02, IN-01) is in required reading.
- Fixes: 6d6e118 (repair9R-WR-01, repair9R-IN-01, repair9R-IN-02), a79605e (repair9R-WR-02, repair9R-IN-01 row 2). No rebinding needed.
- Checks at a79605e: `ac08-bindings --check` PASS rows=711 checked=393 sourceStages=25 callers=6 (repositorySha256 4310478091d6, unchanged); `current-replay --check` PASS (f03bd65e70d3); `asset-bindings --check` PASS modules=423 valid=180; `game-tests/check.cjs --case basic.strict-build,basic.pure` 9ecb2365-415a-4b34-a2b3-8d46af8c15ec PASS 2/2; `node --test` phase07-drivers 249/249, phase06-drivers 164/164, runner 19/19, lan-checks 20/20. The affected window-free groups are recorded under "Repair round 10 window-free groups" below (a first `--group phase07.headless` run, 97f17965-022a-49dd-b9ee-93d0205de6f4, was not credited: `Source changed during execution`, a docs edit during the run). No game window, rendered, LAN or phase-end run.
- Awaiting adjudication (lane R): repair9R-WR-01, repair9R-WR-02, repair9R-IN-01, repair9R-IN-02.
- Request file: .local/temp/phase07-review/repair-10/request.json (ignored), revision = the commit that records this request.

### Repair round 10 window-free groups

- At a5399e6 on a clean tree (the source paths are those of a79605e): `--group phase07.headless` 86022f8c-13f9-4cb4-9084-60f0c8911a67 PASS 15/15 (with the three `phase07.headless.lan` rows); `--group phase06.headless` ca0a2605-9871-4bb0-97f3-6dafc5cea5f6 PASS 6/6. Their `imported-game` payloads were deleted with `workspace-cleanup.cjs`. No game window.

## 07-31 repair round 10 review

**Status: reviewed (2026-12-03), `issues_found`; all four repair-9 findings accepted, and the one new finding is fixed and was accepted in repair-11 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the repair-9 fixes as `git diff 5c00451 f01e304` over 3 paths at deep depth. It resolved repair9R-WR-01, repair9R-WR-02, repair9R-IN-01 and repair9R-IN-02 and found one P3 info (repair10R-IN-01), disposed below. The front matter binding (`revision` 5c3533a) is unchanged: this entry is the review of the delta 5c00451..f01e304, and the fix delta f01e304..HEAD goes to the repair-11 round named below.

### Repair round 10, lane R (3 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-10/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-10
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: f01e3040627790fa89e0c1bc50029e91c3da85ba
base_revision: 5c00451606777adeb64fdfa48c42f5093c5e4c9e
files_reviewed: 3
files_reviewed_list:
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-lan.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 10, lane R: repair-9 follow-ups

**Scope.** This review covers the 3 lane-R paths of `.local/temp/phase07-review/repair-10/request.json`, as `git diff 5c00451 f01e304` (commits 6d6e118 and a79605e). It also covers the 07-SCENARIOS Contests and rows 2–3 text that WR-02 and IN-01 change. I traced the changed code into the game sources:

- `RunCombat.CoolingDown`/`Pay` (:135, :147), `RunCombatFixture.Trigger`, `RunProjections` dispatch, `FoundationCoordinator.RunWire` `SubmitRunAction`/`ReadRunRender`, `FoundationDiagnostics` (WR-01);
- `phase06-rendered.cjs` `focus`/`after` (WR-02);
- `FoundationDrawObserver` control walk and `Interactive`, `FoundationCampWindow.People` (IN-01);
- `FoundationInventoryWorkspace.Input` `Send`/`ReportAction`, `.External` `DrawExternal`/`DrawNearbySelector`/`NearbyFeedback`, and `FoundationInventoryWorkspace.cs:271`, :495 and :576 (IN-02).

The tree was clean at the start and at the end.

## Adjudication

| Finding | Verdict |
| --- | --- |
| repair9R-WR-01 | **Resolved.** The no-margin claim holds. `Elapsed` is `long` (FoundationSession.cs:1256). `AttackAvailableAt = Elapsed + rule.Interval` is a decimal, and the bow interval is `1.2 s` → exactly 1 200, which matches `Math.round(1.2 * 1000)`. Solo dispatch is synchronous: `SubmitRunAction` → `DispatchBoundRunAction` sets `RunActionFeedback`, and the row then reads the session's current `ReadRunPublic`. So the receipt row's `Elapsed` ≥ the acceptance `Elapsed`. The next request is decided against a root no earlier than the observed row, which is ≥ `aimedAt + 1200`, so `Elapsed < AttackAvailableAt` is false at equality. A refused request does not move `aimedAt`. `state.aimed` is reset per session (:1889-1890), and `allAimedAccepted` gates the record (:1958). |
| repair9R-WR-02 | **Resolved.** The lan.cjs header and `contested`/`sales` comments, and the 07-SCENARIOS Contests and rows 2–3, describe the per-peer focus → resting draw → click choreography that `contested` (:152-162) runs. Row 3's "host, then guest" matches `[one, other]` = `[host, guest]` in the two-peer case (:366). No stale "same resting draws / back to back" wording remains in the current contract or drivers; only historical 07-28 plan and summary text keeps it. |
| repair9R-IN-01 | **Resolved.** *Terminates:* every press must move focus to a new observed control (`after` predicate). A repeat of any held path fails at once. `limit` is a further bound. *Covers 100:* the observer records `visible = IsVisibleInTree()`, not on-screen. `People` builds a `Button` for every survivor, so rows scrolled out of the roster are counted, and the limit ≥ 100 + header controls. Over-counting (disabled, non-focusable or other-layer buttons) only loosens the bound. *Missing row:* the deterministic Tab successor revisits a held control → `not in the Tab cycle`. Tests cover the count (including 100 rows), the closed cycle and the limit. |
| repair9R-IN-02 | **Resolved.** `Send` forces `nearby` for `select`/`browse` (Input.cs:574), so `_message` (the direct unnamed `InventoryPanels` label, :271) can only show `Consuming food…`/`Moving item…` as pending text. `NearbyFeedback` takes all four. A genuine pending request is still detected on either label. The placeholder texts (`Opening inventories…`, `No nearby…`, `Opening inventory…`, External.cs:189-191) never match. The Run 3 draw 898 rect (x 824–1238, top 207 = 112 + 95) matches the placeholder's `NearbyLeft + 16, y 95`, so the re-attribution is consistent. |

## Info

### repair10R-IN-01: `CAMP_BOW_COOLDOWN` names a wait that did not happen on the first request (P3)

**File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:1030-1053`

**Issue.** When `state.aimedAt` is undefined, the session's first aimed request is sent with no wait. A `Cooldown` on it (still a defect: the stand-in is freshly placed with no `AttackAvailableAt`) fails as `CAMP_BOW_COOLDOWN … after the accepted one at undefined and a 1200 ms wait`. That message describes a prior acceptance and a wait that did not occur, which could mislead triage of a rendered failure.

**Fix.** Branch the message on `previous === undefined`. For example: `'CAMP_BOW_COOLDOWN fixture-attack refused at Elapsed ' + elapsed + (previous === undefined ? ' on the session's first request' : ' after the accepted one at ' + previous + ' and a ' + interval + ' ms wait')`.

## Checks actually run (at f01e304)

- `node --test phase07-drivers.test.cjs` → 249/249 pass.
- `ac08-bindings --check` → `PASS ac08-bindings f01e30406277 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4310478091d6…`.
- `current-replay --check` → `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 f03bd65e70d3…`.
- `asset-bindings --check` → `PASS asset-bindings modules=423 valid=180`.

## Evidence limits

- All checks ran without a game window. I made no rendered, LAN or phase-end run, so none of the four follow-ups is proven in a run.
- The claim that `ScrollContainer`s on People are not focus stops comes from earlier runs (an unobserved stop would time out the `after` predicate). This diff does not change it.
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

### Repair round 10 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, necessity 0, matching its one `repair10R-IN-01` heading. The body above is verbatim.
- Reviewed revision f01e3040627790fa89e0c1bc50029e91c3da85ba, base 5c00451606777adeb64fdfa48c42f5093c5e4c9e, 3 files.
- Adjudication copied into the repair round 9 table: repair9R-WR-01, repair9R-WR-02, repair9R-IN-01 and repair9R-IN-02 read "Accepted in round" repair-10.
- repair10R-IN-01 is fixed by the 07-31 executor (an AI agent, claude-opus-5-5). A fresh round (repair-11) adjudicates it; the executor writes no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair10R-IN-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 98d459a | `AimedAttack_WithinBowInterval_WaitsAndJudgesTheStatus` (phase07-drivers): a `Cooldown` on the session's first aimed request (no `state.aimedAt`) fails with exactly `CAMP_BOW_COOLDOWN fixture-attack refused at Elapsed 7496 on the session's first aimed request, with no earlier acceptance and no wait`, sent without a wait, naming no acceptance, wait or `undefined`, and leaves `aimedAt` unset; after the interval wait the message is pinned exactly as `… after the accepted one at 6367 and a 1200 ms wait`; an Accepted first request is sent without a wait and sets `aimedAt`. Refusal still fails and is not retried | repair-11 |

### Repair round 11 request

- Previous revision: f01e3040627790fa89e0c1bc50029e91c3da85ba (repair-10). Scope: the paths changed in f01e304..HEAD without .planning/ paths, 2 paths, one lane R (src/godot-game/tests/scenarios/phase07-drivers.test.cjs, src/godot-game/tests/scenarios/phase07-solo.cjs).
- Fix: 98d459a (repair10R-IN-01). No rebinding needed.
- Checks at 98d459a: `ac08-bindings --check` PASS rows=711 checked=393 sourceStages=25 callers=6 (repositorySha256 4310478091d6, unchanged); `current-replay --check` PASS (f03bd65e70d3); `asset-bindings --check` PASS modules=423 valid=180; `node --test` phase07-drivers 251/251, phase06-drivers 164/164, game-tests runner 19/19, catalog 34/34, basic 3/3, lan-checks 20/20. Only the rendered solo driver's error text and its driver test changed, so no window-free group is affected. No game window, rendered, LAN or phase-end run.
- Awaiting adjudication (lane R): repair10R-IN-01.
- Request file: .local/temp/phase07-review/repair-11/request.json (ignored), revision = the commit that records this request.

## 07-31 repair round 11 review

**Status: reviewed (2026-12-03), clean. The repair cycle of 07-31 repair round 3 is closed.** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the repair-10 fix delta as `git diff f01e304 d742e0b` over 2 paths at deep depth. It accepts repair10R-IN-01 and raises no finding (status `clean`). No fix delta remains, so no repair-12 round is requested. The front matter now binds `revision` d742e0b, the clean reviewed HEAD (merge record below).

### Repair round 11, lane R (2 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-11/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-11
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-03
depth: deep
revision: d742e0b2aae66fb1c681bbe22dc1de8f78202862
base_revision: f01e3040627790fa89e0c1bc50029e91c3da85ba
files_reviewed: 2
files_reviewed_list:
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
  necessity: 0
status: clean
```

# Phase 7 repair round 11, lane R: repair-10 follow-up

**Scope.** This review covers the 2 lane-R paths of `.local/temp/phase07-review/repair-11/request.json`, as `git diff f01e304 d742e0b` (fix commit 98d459a). It also covers the 07-REVIEW.md repair-10 merge and the 07-31-SUMMARY entry from d742e0b. I traced `aimedAttack` (phase07-solo.cjs:1030-1061) and its per-session reset in `dangerCase` (:1891-1893). The tree was clean at the start and at the end.

## Adjudication

| Finding | Verdict |
| --- | --- |
| repair10R-IN-01 | **Resolved.** `previous` holds `state.aimedAt` from before the request. `dangerCase` resets it to `undefined` at the start of each session (:1892), so `previous === undefined` means exactly "the session's first request, sent without a wait" (the wait is guarded by the same condition, :1033). In that case the Cooldown message names neither an acceptance, a wait nor `undefined`. The after-wait branch keeps the earlier text, and the test now pins it exactly. A Cooldown still throws before `state.aimedAt = elapsed`, so a refusal fails, is recorded in `aimed`, does not move `aimedAt`, and is not retried (the first-request test checks `calls` has one request and `aimedAt` stays undefined). The new Accepted-first test checks that no wait is made and `aimedAt` = 7496. The `then(() => assert.fail(...), caught => caught)` form cannot hide a resolved promise: the `assert.fail` thrown in the fulfillment handler is not caught by the sibling rejection handler. Only error text and the driver test change, so the binding inputs are unaffected. |

## Merge check (07-REVIEW.md at d742e0b)

- The repair-10 front matter (fenced) and body are byte-identical to `.local/temp/phase07-review/repair-10/R.md`. I checked this by script: the fenced YAML equals the file's front matter, and the body equals the text from its H1 to EOF.
- The repair-9 status line and all four table rows now read accepted in repair-10, which matches the repair-10 adjudication. The repair-10 entry follows the earlier rounds' layout: status line, verbatim lane block, merge record, disposition table with "pending (repair-11)", and request section. Its counts (info 1, total 1) match the one heading.
- The request section's scope (2 paths, `.planning/` excluded) matches request.json. The reported check results match what I ran (below).

## Checks actually run (at d742e0b)

- `node --test phase07-drivers.test.cjs` → 251/251 pass.
- `ac08-bindings --check` → `PASS ac08-bindings d742e0b2aae6 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4310478091d6…`. This is unchanged from repair-10.
- `current-replay --check` → `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 f03bd65e70d3…`.
- `asset-bindings --check` → `PASS asset-bindings modules=423 valid=180`.

## Evidence limits

- No check needed a game window. I made no rendered, LAN or phase-end run, so the first-request Cooldown path is proven only by the stubbed driver test.
- I did not re-run phase06-drivers, game-tests or lan-checks. The diff does not touch them.
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

### Repair round 11 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: clean`, findings critical 0, warning 0, info 0, total 0, necessity 0, and it has no `repair11R-` heading. The body above is verbatim.
- Reviewed revision d742e0b2aae66fb1c681bbe22dc1de8f78202862, base f01e3040627790fa89e0c1bc50029e91c3da85ba, 2 files.
- Adjudication copied into the repair round 10 table: repair10R-IN-01 reads "Accepted in round" repair-11.
- No new disposition. Every repair-round finding (repair1R-IN-01 to repair10R-IN-01) now reads "Accepted in round", so the 07-31 repair cycle of repair round 3 closed clean at the reviewed HEAD d742e0b. Task 2 of 07-31 resumes with the focused rendered rerun.
- Front matter (07-31 Task 2): `revision` 5c3533a → d742e0b (`previous_revision` 54f1965 kept), `rounds` 13 → 16, `repair_rounds` 8 → 11, `repair_range` 58d9439..d742e0b, `files_reviewed` 188 → 189 (adds the repair-9 path not yet listed: `src/godot-game/tools/asset-pipeline/scenarios.cjs`), `findings_repair_rounds` P2 3, P3 16, total 19, open 0 (repair-9: one P2 and three P3; repair-10: one P3; repair-11: none). The union of the repair-9, repair-10 and repair-11 lanes equals `git diff --name-only 5c3533a..d742e0b` without `.planning/` (4 paths).

## 07-31 repair round 12 review

**Status: reviewed (2026-12-04), `issues_found`; every finding is fixed and was accepted in repair-13.** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed repair round 4 (Run 4 driver repairs F44, F51–F54) as `git diff 887086f a2e2cf6` over 5 paths at deep depth. It found one P2 warning (repair12R-WR-01), one P3 warning (repair12R-WR-02) and two P3 infos (repair12R-IN-01, repair12R-IN-02), disposed below. The front matter binding (`revision` d742e0b) is unchanged: this entry is the review of the delta 887086f..a2e2cf6, and the fix delta a2e2cf6..HEAD goes to the repair-13 round named below.

### Repair round 12, lane R (5 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-12/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-12
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04
depth: deep
revision: a2e2cf61cf4a76a79020074f1e0c7dcbfda14e73
base_revision: 887086fea5ce23ebc9d46d96c0688cd8ed179fd4
files_reviewed: 5
files_reviewed_list:
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-inspection.cjs
  - src/godot-game/tests/scenarios/phase07-lan.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
findings:
  critical: 0
  warning: 2
  info: 2
  total: 4
  necessity: 0
status: issues_found
```

# Phase 7 repair round 12, lane R: Run 4 driver repairs F44, F51 to F54

**Scope.** This review covers `git diff 887086f a2e2cf6` over the 5 lane-R paths in `.local/temp/phase07-review/repair-12/request.json` (fix commits ed22fbc and a0811df). I also read the 07-SCENARIOS.md, 07-RENDERED-EVIDENCE.md "Run 4" and 07-31-SUMMARY changes for consistency. I traced the calls out of the changed code: `clickControl`, `clippingRects` and `clickPoint` (scenarios.cjs), `run.focus`, `run.after` and `run.last` (phase06-rendered.cjs), `native.contiguous` (phase06-headless.cjs), and `FoundationCampSites.Priced`, `Pending` and `Feedback` and `FoundationCampQuote.Feedback` and `State` (game). I checked the claimed causes against Run 4's artifacts (`.local/runs/game-tests/7436c5e0-…/55707635-…`, the host and guest-1 `draws.ndjson` and `native-input-37708.json`). No game window was used. The tree was clean at the start and at the end.

## Verdict per repair

| F | Verdict |
| --- | --- |
| F44 | **Real driver fix, with no effect on other callers.** The only other caller that passes `scroll` (phase06-inspection.cjs:503) passes a string. For a string, `[scroll].flat()` gives `outer = []`, and `clips`, `page` and the end of the loop then behave exactly as before. `across` is true only for a node ending in `/_h_scroll`, and no existing caller clicks a horizontal bar through `scroll`. `clickControl` itself is unchanged. The nested order is sound: the inner scroll is judged by its own clips; each inner bar's 32 px end band is revealed through the outer scrolls before that bar is clicked; and the outer scroll reveals the target last. One gap remains: the nested sequence has no test that runs without a window (IN-01). |
| F51 | **Real driver fix.** `rosterNamed` requires the row itself to be drawn (`found` keeps only visible controls) and a direct child label whose text equals the name exactly. If the recruit's row is missing, the check is false and the shot deadline fails. |
| F52 | **Real driver fix, but the check is weaker than the scenario text (WR-02).** The game behaves as specified: `Priced` gives `camp.money.need` and no note when the order is not Accepted, and a null-Price HighestTier block, as in 07-24-PLAN:327. The repair quote still has to be the enabled one, at the fee and with `camp.explain.repair`. |
| F53 | **Real driver fix, matching the UI spec.** 07-UI-SPEC:134, :268 and :365 say the all-stock-zero heading appears only when every stock is 0; a selected food at 0 shows `No {food} in the stash.`. In `FoundationCampQuote.State`, `empty.selected` takes priority over the clamp line. The unsent guest has no sale result of its own, so the Feedback id is exactly `camp.food.empty.selected`. |
| F54 | **The race is handled, but the "unsent" path is now too loose (WR-01).** |

## Warnings

### repair12R-WR-01: an unsent contested click is accepted without proof that the click reached the game (P2)

**File:** `src/godot-game/tests/scenarios/phase07-lan.cjs:158-180`, `:186-194` (also the unsent branches at :371 and :439, and the AU-25 checks at :383 and :452)

**Defect.** `clickOutcome` returns `false` (unsent) on the first draw where the control is no longer enabled and shows neither the pending copy nor a newer receipt. Nothing ties that draw to the moment the click was delivered. `clickOutcome` skips any number of draws that still show the control enabled after the click, so a click the game never handled looks exactly like the late click F54 describes. Before this change, an enabled resting draw meant the click had to send a request, so a dropped click failed with `SUBJECT_TIMEOUT`.

**Evidence that this is not hypothetical.** In Run 4, guest-1's draws report `focused` true at 2052-2068, false at 2069-2070 and true again from 2071. The resting draw, 2069, was therefore drawn while the guest window reported no focus. `run.focus` (phase06-rendered.cjs:243-247) calls `after(…frame.focused…)` with no `before` bound, so draw 2068, written before the window lost focus, can satisfy it. That fits the recorded "resting draw read 1.5 ms after its focus" landing on 2069. The guest click (input seq 103, pid 14040) was delivered during this focus change. So 07-RENDERED-EVIDENCE's claim that "the click landed after [2073]" is inferred, not proven, and a click dropped during the focus change would also be classified as unsent.

**Failure scenario.** The guest's Build or Sell click is lost, either during the focus change or through a guest-side handler regression. The host's commit then removes or disables the control. `clickOutcome` returns false, `corrected` is satisfied, and `contest` records `path: 'corrected'`. The case passes without the guest ever sending its order, and the recorded result cannot show that the resting draw had the control enabled. The unsent branch also never checks that no denial receipt or AU-25 entry arrives later, so a sent request that was misread as unsent also passes.

**Fix.**
1. In `contested`, take `mark = run.last(peer).drawFrame` before `run.focus`. Then wait for `run.after(peer, d => d.focused, 'focused', mark)`, and require the resting draw to be `focused === true`.
2. After `run.click` returns, record `clickFrame = run.last(peer).drawFrame`. Accept unsent only if the control is no longer enabled by `clickFrame + 1`. A draw after that which still shows the control enabled, with no pending copy and no receipt, should throw `CAMP_CONTEST click not handled`.
3. For an unsent loser, assert that no newer `kind` receipt and no AU-25 entry appear by the convergence frame.
4. Record `enabled`, the deciding drawFrame and the resting draw's `focused` in `judged`.

### repair12R-WR-02: `repairQuote` does not require the HighestTier block that the scenario now lists (P3)

**File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:1733-1741`

**Defect.** `others.every(...)` is true for an empty list. A tier-3 Main tab with no `MainOrder_camp-upgrade` block at all would still pass. The 07-SCENARIOS row 6 change, however, requires that "the upgrade block stays, disabled and unpriced, as `camp.blocked.highest-tier` (07-24 HighestTier)", and 07-24-PLAN:327 specifies that block beside an Accepted repair.

**Failure scenario.** A regression in `FoundationCampSites.Blocks` or `Priced` drops the HighestTier block when the repair is offered (for example, by filtering null-Price rows). `phase07.solo.main` still passes, and the required observation is reported without being checked.

**Fix.** Require exactly one disabled `MainOrder_camp-upgrade` with the text `camp.blocked.highest-tier`:

```js
return priced.length === 1 && priced[0].path.endsWith('/MainOrder_camp-repair') && priced[0].text.includes(String(fee))
  && others.length === 1 && others[0].path.endsWith('/MainOrder_camp-upgrade') && others[0].disabled === true
  && others[0].text === run.copy('camp.blocked.highest-tier') && visible(draw).some(e => e.text === run.copy('camp.explain.repair'));
```

Add a driver test case in which the upgrade block is missing, and expect `false`.

## Info

### repair12R-IN-01: the nested `reveal` sequence has no test that runs without a window (P3)

**File:** `src/godot-game/tools/asset-pipeline/scenarios.cjs:1303-1343`; `phase07-drivers.test.cjs:2252-2278`

The new test covers only the pure helpers `innerClips`, `edgeBand` and `visibleSpan`. The recursion that makes up the fix is a closure inside `inspectionSession`, so it has no test: inner bar bands revealed through the outer scroll, then a final outer reveal. Its only proof will be the next rendered run, which matters because F44 has already failed three times. The LocalScroll geometry in the fixture (origin 871, width 1248) is assumed; it is not taken from Run 4. Moving `reveal` out as a function that takes `controlBounds`, `clippingRects`, `clickControl` and `act`, and simulating the Run 4 case of a Viewport inside the library scroll, would prove that it ends with the local bar clickable.

### repair12R-IN-02: a missing repair Price is reported only as a shot deadline (P3)

**File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:1781-1786`

If the `camp-repair` eligibility row is missing, `fee` is `undefined`. `topUp(…, undefined)` then withdraws nothing, and the failure appears as `RENDERED_DEADLINE solo main-repair`. The fixed-fee assert that would name the cause comes after the shot. Move `assert.equal(fee, …repairFee)` before `topUp`.

## Checks actually run (at a2e2cf6)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 263/263 pass.
- I scanned Run 4's draws without a window. Host and guest-1 `draws.ndjson` have contiguous drawFrames (1-3071 and 1-2993), so `native.contiguous` will not throw a gap. The host's camp-build receipt (seq 9) appears at draw 2131 with no pending copy, as `clickOutcome`'s receipt branch expects. In the guest's draws, Build is enabled through 2072 and gone at 2073, and the `focused` flags are as quoted in WR-01.

## Evidence limits

- I made no rendered, LAN or phase-end run, and I did not re-run the binding `--check` modes or the other node suites.
- The cross-process ordering of the guest click against draw 2073 cannot be established from the artifacts, because the draw clock is not mapped to the coordinator's hrtime. WR-01 rests on that gap.
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

### Repair round 12 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 2, info 2, total 4, necessity 0, matching its `repair12R-WR-01`, `repair12R-WR-02`, `repair12R-IN-01` and `repair12R-IN-02` headings. The body above is verbatim.
- Reviewed revision a2e2cf61cf4a76a79020074f1e0c7dcbfda14e73, base 887086fea5ce23ebc9d46d96c0688cd8ed179fd4, 5 files.
- Repair-12 opened a new review cycle after the clean repair-11, so it had nothing to adjudicate.
- All four findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5). A fresh round (repair-13) adjudicates them; the executor writes no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair12R-WR-01 | P2 | Fixed | src/godot-game/tests/scenarios/phase07-lan.cjs, src/godot-game/tests/scenarios/phase06-rendered.cjs, src/godot-game/tests/scenarios/phase06-drivers.test.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md | b7949e1 | `Contested_OrderedContest_EachOutcomeProvenFromTheDraws` (phase07-drivers, a simulated host and guest drawn frame by frame): the ordered contest passes with the guest's resting draw before the host's order and its click after a focused corrected draw; a dropped winner click fails with `CAMP_CONTEST host click not handled`, a winner control removed by another order with `… not handled at <frame>`, a stale click that sends with `CAMP_CONTEST guest-1 stale click sent at <frame>`. `Contested_Run4GuestDraws_OldPassIsNowAFailure`: on the Run 4 guest-1 draws 2068–2073, the unfocused 2069 is no resting draw, no draw with Build enabled is inert (only 2073), the old unsent outcome is a winner `decision` `{sent: false, drawFrame: 2073}` (not handled), and the real `run.focus` returns 2071, not the pre-request 2068 (mutation: without the bound it returns 2068) | repair-13 |
| repair12R-WR-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | b21fbad | `RepairQuote_DamagedTier3_OneEnabledRepairBesideTheHighestTierBlock`: a quote without the upgrade block, with two upgrade blocks, or with one not drawn as disabled is false | repair-13 |
| repair12R-IN-01 | P3 | Fixed | src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | b21fbad | `RevealNested_Run4Scene_EndsWithTheLocalBarClickable`: `clickControl` and `reveal` are module-level `controlClick` and `revealNested` over an injected geometry (the session binds its live `controlBounds`, `clippingRects` and `budget`). On a simulated library scroll holding the Settings Viewport holding LocalScroll, the nested reveal pages the library right three times and down twice to show the Viewport bar's right band, pages the Viewport right once, and the final track click reaches `LocalScroll/_v_scroll` at (1181, 514); the Viewport alone fails with exactly the Run 4 F44 message, and the library alone with `INSPECTION_SCROLL_REQUIRED … clipWidth=411` | repair-13 |
| repair12R-IN-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | b21fbad | `RepairFee_MissingOrOtherPrice_FailsWithItsCode`: `repairFee` (called before `topUp`) fails with `CAMP_REPAIR_PRICE missing camp-repair main row` for no row, another target or a null Price, and with `CAMP_REPAIR_PRICE 10 is not the fixed fee 400` for another Price | repair-13 |

Notes on the dispositions:

- **repair12R-WR-01, why the contest is reordered rather than timed.** The reviewer's steps 1, 3 and 4 are taken as given: `run.focus` now waits for a focused draw newer than its request and returns it, every resting draw must be focused and drawn at or after it, the loser's stale click is followed by a quiet window (no pending copy, no newer receipt of the kind, for 1.5 s and at least 60 draws) and no AU-25 entry, and the case result records each click's resting and focused frames, that its control was enabled, and the frames that decided it. Step 2 (accept unsent only if the control is gone by `clickFrame + 1`) cannot be made sound without a game change: a mouse click leaves no mark in the draw record (`inputEvents` counts keys only), and the draw clock is not mapped to the coordinator's. In Run 4 the guest's click was delivered between 4 217.5 and 4 236.2 ms (coordinator hrtime, last digits), while the key acknowledgements bound draw 2073 only to at most 4 238.6 ms, so which came first is undecidable. The contest therefore removes the race: both peers read the control enabled before the winner's click, the winner's click must send and be Accepted, and the loser clicks only after the coordinator has read a focused draw showing the winner's commit with no enabled control under its point. The unsent outcome is then proven by a draw read before the click was sent, a lost loser click cannot hide anything, and a lost winner click fails. Consequence: the rendered contest always takes the corrected-view path; the denied path (a sent losing request) stays covered headlessly by wire requests (07-29 round-2 amendment). 07-SCENARIOS Contests and rows 2 and 3 say so.
- **repair12R-WR-01, Phase 6 fake input.** The Phase 6 driver tests' fake input wrote no draw on a focus request, which the bounded `run.focus` would wait on; it now redraws the current scene on focus, as a live peer draws every frame (a setup change only; every Phase 6 claim is unchanged, 164/164).
- **07-RENDERED-EVIDENCE F54.** Its cause line ("the click landed after it") is an inference, as the reviewer notes; the Run 4 section now says so.

### Repair round 13 request

- Previous revision: a2e2cf61cf4a76a79020074f1e0c7dcbfda14e73 (repair-12). Scope: the paths changed in a2e2cf6..HEAD without .planning/ paths, 6 paths, one lane R (src/godot-game/tests/scenarios/phase06-drivers.test.cjs, src/godot-game/tests/scenarios/phase06-rendered.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, src/godot-game/tests/scenarios/phase07-lan.cjs, src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tools/asset-pipeline/scenarios.cjs). 07-SCENARIOS.md (WR-01) is in required reading.
- Fixes: b21fbad (repair12R-WR-02, repair12R-IN-01, repair12R-IN-02), b7949e1 (repair12R-WR-01). No rebinding needed.
- Checks at b7949e1 on a clean tree: `ac08-bindings --check` PASS rows=711 checked=393 sourceStages=25 callers=6 (repositorySha256 4310478091d6, unchanged); `current-replay --check` PASS (f03bd65e70d3); `asset-bindings --check` PASS modules=423 valid=180; `game-tests/check.cjs --case basic.strict-build,basic.pure` fccb0ef4-53ee-4fa7-ac1c-0032d5266b8f PASS 2/2; `--group phase07.headless.lan` 358882bb-63eb-4395-ad9d-3c10ebb064bb PASS 3/3; `--group phase07.headless` 45b2971d-755e-46e3-94ad-b84d8ea2194c PASS 15/15 (their `imported-game` payloads deleted with `workspace-cleanup.cjs`); `node --test` phase07-drivers 278/278, phase06-drivers 164/164, game-tests 56/56, lan-checks 20/20, asset-pipeline 11/11, bindings 21/21. No game window, rendered, LAN or phase-end run.
- Awaiting adjudication (lane R): repair12R-WR-01, repair12R-WR-02, repair12R-IN-01, repair12R-IN-02.
- Request file: .local/temp/phase07-review/repair-13/request.json (ignored), revision = the commit that records this request.

## 07-31 repair round 13 review

**Status: reviewed (2026-12-04), `issues_found`; every finding is fixed and was accepted in repair-14; the creator settled the rendered half of repair13R-IN-03 by D-37 (headless and Tier 1 evidence only).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-12 fixes as `git diff a2e2cf6 c6448dd` over 6 paths at deep depth. It accepted all four (repair12R-WR-01 closed by redesign) and found one P3 necessity warning (repair13R-WR-01) and three P3 infos (repair13R-IN-01 to repair13R-IN-03), disposed below. The front matter binding (`revision` d742e0b) is unchanged: this entry is the review of the delta a2e2cf6..c6448dd, and the fix delta c6448dd..HEAD goes to the repair-14 round named below.

### Repair round 13, lane R (6 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-13/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-13
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T00:24:51Z
depth: deep
revision: c6448dd4d9edb0b0b586b0d784b7112c8e2c0fde
base_revision: a2e2cf61cf4a76a79020074f1e0c7dcbfda14e73
files_reviewed: 6
files_reviewed_list:
  - src/godot-game/tests/scenarios/phase06-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase06-rendered.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-lan.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
findings:
  critical: 0
  warning: 1
  info: 3
  total: 4
  necessity: 1
status: issues_found
```

# Phase 7 repair round 13, lane R: adjudication of the repair-12 fixes

**Scope.** This review covers `git diff a2e2cf6 c6448dd` over the six lane-R paths in `.local/temp/phase07-review/repair-13/request.json` (fix commits b21fbad and b7949e1). I also checked the 07-SCENARIOS, 07-RENDERED-EVIDENCE, 07-31-SUMMARY and 07-REVIEW changes for consistency. I traced the calls out of the changed code: `run.after`, `run.focus`, `run.click` and `last` (phase06-rendered.cjs), `native.contiguous` and `native.receipt` (phase06-headless.cjs), `render.draws` (lan-checks/rendered.cjs), `allPlays` and `camp7.eligibility`/`tierOf` (phase07-solo.cjs, phase07-headless.cjs). On the game side I traced `FoundationDrawObserver` (`disabled` and `interactive` export, :263-265, :336-339), `FoundationCampWindow.Main.ApplyMainOrders` and `FoundationCampSites.Priced` (:651-658). No game window was used. The tree was clean at the start and at the end.

## Verdict per repair-12 finding

| ID | Verdict |
| --- | --- |
| repair12R-WR-01 | **Closed by redesign.** Residual items are WR-01, IN-01, IN-02 and IN-03 below. The ordered contest (phase07-lan.cjs:166-207) makes each judged outcome falsifiable. The winner's click must show the pending copy or a newer receipt of the kind, and then an Accepted receipt (:174-190). A dropped or misdirected winner click fails with `CAMP_CONTEST host click not handled`, proven by the `hostDrops` and `foreignOrder` subtests. The loser clicks only after a draw that is focused, corrected and `inert` (:193-194). The quiet window throws on any pending copy or newer receipt (:200, :252-261), and the AU-25 delta must be 0 (:450-451, :520-521). |
| repair12R-WR-02 | **Fixed.** `repairQuote` (phase07-solo.cjs:1736-1745) now requires exactly one block, `MainOrder_camp-upgrade`, with `disabled === true` and the text `camp.blocked.highest-tier`. This matches the game: `Priced` returns a disabled HighestTier block with no note, and `ApplyMainOrders` puts `block.Text` on the `MainOrder_<kind>` button. The `MainOrderNote_` labels do not match `/\/MainOrder_[^/]+$/`. Tests for the missing, doubled and undefined-disabled cases are present. |
| repair12R-IN-01 | **Fixed.** `controlClick`, `requireUnclipped` and `revealNested` now live at module level and take injected geometry (scenarios.cjs:1407-1476). The session binds them unchanged (:1265-1268), and the only caller is still :1330-1331. The module-level `e` (:11) is in scope. The window-free test `RevealNested_Run4Scene_EndsWithTheLocalBarClickable` has three parts. The nested sequence reveals the Viewport bar band through the library and ends with a track click on the local bar at (1181, 514). The single-Viewport case reproduces the exact Run 4 F44 message from 07-RENDERED-EVIDENCE:557. The library-only case fails with `INSPECTION_SCROLL_REQUIRED`. Limit: the maximum offsets in the simulation are assumed, so only the next rendered run can prove the live geometry. |
| repair12R-IN-02 | **Fixed.** `repairFee` (phase07-solo.cjs:1752-1758) runs before `topUp` (:1794-1798). It throws `CAMP_REPAIR_PRICE missing camp-repair main row` for an absent row or a null Price, and `CAMP_REPAIR_PRICE <fee> is not the fixed fee <fixed>` for a wrong Price. `eligibility` matches on Kind and Target with any Status (phase07-headless.cjs:333), so a row the player cannot afford (InsufficientMoney, carried 0 per F52) still yields its Price. |

## WR-01 key questions

**(1) Can the case pass when the guest's click is lost for a wrong reason?** Yes, but this is no longer a false pass. By construction the loser's click has to reach no enabled control. The case judges the state before the click: focused, corrected, nothing enabled or interactive under the point. It also judges two things after the click: nothing is sent and no AU-25 entry plays. A click that is dropped or misdirected produces the same "nothing" as an inert click, so the run cannot tell them apart. Nothing the scenario claims depends on the click being delivered, however. "Not focused" is ruled out independently: `run.focus` asserts `ack.focused`, and the driver refuses a click on a window that is not in the foreground (D-49, F49). A wrong point is not credible, because the point is the control centre from the guest's own focused draw, the same source every other click uses. The record still says `sent: false`, which means "provably could not send". It does not mean "delivered and ignored", and the 07-SCENARIOS wording ("provably reaches no enabled control") is accurate. The `focused` gate is weaker than the docs claim (IN-02), but nothing above depends on it.

**(2) Is a rendered proof of the contested-denial path required?** No. Headless and Tier 1 coverage is acceptable:
- **07-28-PLAN:70.** The acceptance truth is either/or: "a sent losing request gets its denial copy and one AU-25 entry; an unsent one shows a corrected view (D-12, D-14, AC-07 two-player form)".
- **07-SCENARIOS:60** (07-29 round-2 amendment, accepted in 07-REVIEW:1603). The amendment moved the contested denial to wire requests and assigned only the contested *panel press* to the rendered contest. Its reasoning is that a panel press loses by its control being disabled or removed, so it submits nothing. That is exactly the path the rendered contest now forces.
- **07-SCENARIOS:113** now states that "the denial path … is judged headlessly".
- **local-testing.md:5** (amendment of 2026-11-23): "Specification edge cases are unit tests carrying their IDs, not catalog scenarios."
- **Where the denial outcome is covered.** `phase07.headless.lan.races`/`orders` cover the StaleQuote and OrderInProgress statuses with no charge. Phase07CampTabTests.cs:222 and Phase07CampCopyTests.cs cover the `camp.food.stale` copy. Phase07WorldCueTests.cs:628 and :749 cover the AU-25 request on a rejected outcome.
- **AC-07** ("losing actions … receive corrected contents/reasons") is met in the rendered form by the corrected view. For sales that is stock 0, Sell disabled and `camp.food.empty.selected`; for sites it is the order in progress.

The remaining gap is about credit, not a missing requirement. verification.md:19 gives headless or synthetic results no rendered credit, so nothing renders the stale-sale copy or plays AU-25 in a live window (IN-03).

## Warnings

### repair13R-WR-01: Impossible-state guard: `winnerIndexOf` and the denial inputs of `contest` can no longer fail (P3)

**File:** `src/godot-game/tests/scenarios/phase07-lan.cjs:441`, `:444-445`, `:507`, `:512-515` (and `contest` :72-82)
**Category:** necessity
**Issue:** `contested` returns only one shape, `[{sent: true, receipt: Accepted}, {sent: false, receipt: null}]`, and throws in every other case. It throws unless the winner's click is decided as sent (:178-180) and its receipt is Accepted (:187-189). The loser record is hard-coded `sent: false, receipt: null` (:205-207). So `statuses` is always `['Accepted', null]`, and `winnerIndexOf(statuses)` at :441 and :507 cannot throw. `contest(... sent: lost.sent, receipt: statuses[1], denials: [...])` can never take its `sent` branch (:79). The `denials` lists `['StaleQuote']` and `['OrderInProgress', 'NotEligible', 'Blocked']` are never read, and the case result always records `path: 'corrected'`. A reader of sales and sites still sees a two-path judgment that no longer exists, and the bare `winnerIndexOf(statuses);` statement looks like a check.
**Fix:** Remove the `winnerIndexOf(statuses)` calls and the `statuses`/`accepted` plumbing at both sites. Pass `accepted: [won.peer.role]`, or let `contest` take the winner's receipt status. Then either drop `sent`, `receipt` and `denials` from these calls and keep `contest`'s denial branch only for its own unit test, or narrow `contest` to the corrected path. The headless `judgeRace` already owns the denial judgment.

## Info

### repair13R-IN-01: `clickOutcome` has no production caller, and its test still asserts the inference repair-12 rejected

**File:** `src/godot-game/tests/scenarios/phase07-lan.cjs:248`, `:580`; `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:2163-2200`
**Issue:** `contested` now calls `decision` directly, so `clickOutcome` remains only as an export for `ClickOutcome_DrawsAfterTheClick_DecideSent`. The comment on that test (:2163-2165) and its first subtest ("the Run 4 guest: the order arrives before the click, so it sent nothing", :2173) still present the F54 ordering as fact. 07-RENDERED-EVIDENCE's repair-12 follow-up says the same ordering is "an inference, not a proven order".
**Fix:** Delete `clickOutcome` and convert its cases to `decision` (the `{sent, drawFrame}` shape). Reword the Run 4 subtest to say that the draws decide `sent: false` at 2073 for a winner, which `Contested_Run4GuestDraws_OldPassIsNowAFailure` already does.

### repair13R-IN-02: `run.focus` is bounded by the last draw read, not by the focus request

**File:** `src/godot-game/tests/scenarios/phase06-rendered.cjs:243-252`; 07-SCENARIOS:113 ("`run.focus` waits for a focused draw newer than its request")
**Issue:** `mark` is the last draw the coordinator had read before `send`. A draw flushed after that read, but drawn before the window processes the focus change, has `drawFrame > mark` and can carry the stale `focused: true` that Run 4 recorded for guest-1 at 2052-2068 while the host held the foreground. The fake redraw and the 2068 test cover only the case where the stale draw is the mark itself. The contest's correctness does not depend on this flag (see key question 1), and a missed focus can only make a winner click fail loudly. Still, the comment, 07-SCENARIOS and the recorded `restingFocused`/`focused` frames claim more than the bound proves. Every Phase 6 and Phase 7 caller of `run.focus` inherits the same bound.
**Fix:** Take the mark after the acknowledgement (`const ack = await send(...); const mark = last(peer)?.drawFrame ?? 0;`) and require `drawFrame > mark + 1`, so the accepted draw began after the driver confirmed the foreground. Alternatively, reword the docs to "newer than the last draw read before the request". A game-side focus-in counter in the draw would make the bound exact.

### repair13R-IN-03: rendered rows 2-3 still cite D-14, but no rendered evidence of the D-14 rejection remains

**File:** `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md:119` ("Contest (D-14)"), `:90` (AU-25 in the counted plays); `src/godot-game/tests/scenarios/phase07-solo.cjs:764` (`Route.denied` unused)
**Issue:** The rendered contest now always takes the unsent path, so no rendered row covers any of the following:
- the host's D-14 rejection;
- the stale-sale copy `Sale not completed: the stash now has {stock} × {food}…`, listed in 07-UI-SPEC:136 and :370 and named in the verification handoff at :397 ("a stale-sale race");
- the OrderInProgress denial line;
- a played AU-25 entry. AU-25 is asserted only as absent, and `Route.denied` has no reader.

Under the rules cited in key question 2 this is acceptable. Under verification.md:19, however, the copy's on-screen fit at 1280×720 and the AU-25 play have no rendered credit, and the row label still reads as if D-14 were observed in the rendered run.
**Fix:** In 07-SCENARIOS row 2, cite the contest as "D-12/AC-07 corrected view; the D-14 rejection copy and AU-25 are headless or Tier 1 only (07-29 amendment)". Record the same limit in 07-RENDERED-EVIDENCE, so the 07-31 record does not credit the UI-SPEC "Stale sale" error state as rendered.

## Other checks

- **07-SCENARIOS update.** The Contests paragraph and rows 2-3 match the code: steps (1)-(4), `QuietFrames` 60 and `QuietMs` 1500, the error codes, and no AU-25 entry. The four-player wording (guest-1 and guest-2 contest) is consistent with `[one, other]`. The only remaining inaccuracies are those in IN-02 and IN-03.
- **`inert`** uses the full control rect and ignores clipping. Treating any LineEdit as enabled is conservative, and it fails closed through `RENDERED_DEADLINE` if an enabled control appears under the old point.
- **Phase 6 fake input** redraws on focus as setup only. `peer.frame` is initialised (phase06-drivers.test.cjs:27).

## Checks actually run (at c6448dd, clean tree)

- `node src/godot-game/tools/verification/ac08-bindings.cjs --check`: `PASS ac08-bindings c6448dd4d9ed rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4310478091d6…` (unchanged).
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 f03bd65e70d3…`.
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- `node --test` phase07-drivers.test.cjs: 278/278 pass. phase06-drivers.test.cjs: 164/164 pass.

## Evidence limits

- I made no rendered, LAN or headless game run and no strict build. The claims in 07-31-SUMMARY about those runs (`fccb0ef4`, `358882bb`, `45b2971d`) were not re-executed.
- The ordered contest and the nested reveal are proven only against simulations. Only the next rendered run can confirm them on live windows.
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

### Repair round 13 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 3, total 4, necessity 1, matching its `repair13R-WR-01`, `repair13R-IN-01`, `repair13R-IN-02` and `repair13R-IN-03` headings. The body above is verbatim.
- Reviewed revision c6448dd4d9edb0b0b586b0d784b7112c8e2c0fde, base a2e2cf61cf4a76a79020074f1e0c7dcbfda14e73, 6 files.
- Adjudication copied into the repair round 12 table: repair12R-WR-01 (closed by redesign), repair12R-WR-02, repair12R-IN-01 and repair12R-IN-02 read "Accepted in round" repair-13.
- All four new findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in 40b5742. A fresh round (repair-14) adjudicates them; the executor writes no acceptance of its own. The rendered half of repair13R-IN-03 is a decision for the creator (below).

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair13R-WR-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-lan.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 40b5742 | `Contest_ProvenClicks_JudgesTheMoneyOnly`: `contest({winner, loser, before, after, price})` passes the winner charged once at the price (and price 0 for a sale) with the loser uncharged, and fails with `CAMP_CONTEST loser guest-1 charged 12`, `… winner host charged 10` and `… winner host charged 0`. `winnerIndexOf`, the `statuses`/`accepted`/`corrected` plumbing and the `sent`, `receipt` and `denials` inputs are removed; the case results keep `judged` and each click's record. The 07-29 1E-IN-06 claim (no accepted winner fails with CAMP_CONTEST before a loser is judged) moves to `Contested_OrderedContest_EachOutcomeProvenFromTheDraws` "a winner request that is sent but denied fails before the loser clicks": `CAMP_CONTEST host camp-build OrderInProgress`, and no guest click | repair-14 |
| repair13R-IN-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-lan.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 40b5742 | `clickOutcome` removed (no production caller). `Decision_DrawsAfterTheClick_DecideSent` replaces `ClickOutcome_DrawsAfterTheClick_DecideSent` with the same cases on `decision`'s `{sent, drawFrame}` shape; the Run 4 case now reads "the control gone with no pending copy and no newer receipt decides unsent at that draw" (2073), and its comment calls the Run 4 click order an inference | repair-14 |
| repair13R-IN-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase06-rendered.cjs, src/godot-game/tests/scenarios/phase06-drivers.test.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md | 40b5742 | `run.focus` takes the mark as the last draw on disk after the acknowledgement and accepts only a focused draw past mark + 1 (`FoundationDrawObserver.Draw` writes one draw per frame with consecutive drawFrame, so that frame began after the acknowledgement). `Contested_Run4GuestDraws_OldPassIsNowAFailure`: "stale focused draws flushed around the request fail the focus" (2067 before, 2068 flushed before the acknowledgement, 2069 the first after the mark, both focused, then 2070 unfocused) fails with `RENDERED_DEADLINE guest-1 owned foreground`; "the first focused draw two past the mark is taken" returns 2071. Mutation: with the bound `mark` instead of `mark + 1` both fail (2069 taken). The Phase 6 fake input now draws twice after a focus acknowledgement (164/164); `contestWorld`'s focus mirrors the bound | repair-14 |
| repair13R-IN-03 | P3 | Fixed (records); rendered evidence: not required by creator decision D-37 | .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, src/godot-game/tests/scenarios/phase07-lan.cjs | 40b5742 | Documentation and comments only. 07-SCENARIOS row 2 cites "D-12 and the AC-07 corrected view; the D-14 rejection copy `camp.food.stale` and AU-25 are headless or Tier 1 only, 07-29 round-2 amendment", row 3 the same for the OrderInProgress line, and Contests states that these have no rendered credit. 07-RENDERED-EVIDENCE's repair-13 follow-up credits no rendered D-14 rejection, stale-sale error state or AU-25 play | repair-14 |

Notes on the dispositions:

- **repair13R-IN-03, rendered path.** The orchestrator asked for the stale-sale copy and a played AU-25 entry to be produced in an existing rendered case if a sound, non-racy path exists. None does without a game change. `FoundationCampQuote.Sellable` enables Sell only for a quantity from 1 to the stock the client's view shows, with the row Accepted; site orders are enabled the same way from the host's eligibility; the live clamp (D-13) and the site panel update within about a frame of the winner's commit; and the rendered rules allow only physical input plus three injected requests (`fixture-step`, `fixture-attack`, `fixture-structure-attack`), none of which can hold a guest request or freeze a view. A stale request is therefore sent only inside the one-frame window between the winner's commit and the loser's view update, the race repair12R-WR-01 removed. The options (keep the headless and Tier 1 credit as recorded; a DEBUG-only host fixture that holds guest camp requests so a guest's physical Sell is processed after the host's physical sale; or suspending the host process from the harness) go to the creator as a decision. The records above already describe the current credit accurately whichever option is chosen.
- **repair13R-IN-02, what is guaranteed.** The bound is the driver's acknowledgement, not the moment the window processed the focus change; a game-side focus-in counter in the draw would make it exact and is not added (no game change in this round). 07-SCENARIOS Contests says so.

### Repair round 14 request

- Previous revision: c6448dd4d9edb0b0b586b0d784b7112c8e2c0fde (repair-13). Scope: the paths changed in c6448dd..HEAD without .planning/ paths, 4 paths, one lane R (src/godot-game/tests/scenarios/phase06-drivers.test.cjs, src/godot-game/tests/scenarios/phase06-rendered.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, src/godot-game/tests/scenarios/phase07-lan.cjs). 07-SCENARIOS.md and 07-RENDERED-EVIDENCE.md (IN-02, IN-03) and docs/workflow/verification.md are in required reading.
- Fixes: 40b5742 (repair13R-WR-01, repair13R-IN-01, repair13R-IN-02, and the repair13R-IN-03 records). No rebinding needed.
- Checks at 40b5742 on a clean tree: `ac08-bindings --check` PASS rows=711 checked=393 sourceStages=25 callers=6 (repositorySha256 4310478091d6, unchanged); `current-replay --check` PASS (f03bd65e70d3); `asset-bindings --check` PASS modules=423 valid=180; `game-tests/check.cjs --case basic.strict-build,basic.pure` 00055c70-0fb4-4737-80f8-994f7976928e PASS 2/2; `--group phase07.headless.lan` b2569615-8bbe-46b0-beb9-b48cbff68555 PASS 3/3; `--group phase07.headless` 93989069-8849-4a06-851f-d52181106ae1 PASS 15/15 (their `imported-game` payloads deleted with `workspace-cleanup.cjs`); `node --test` phase07-drivers 274/274, phase06-drivers 164/164, game-tests 56/56, lan-checks 20/20, asset-pipeline 11/11, bindings 21/21. No game window, rendered, LAN or phase-end run.
- Awaiting adjudication (lane R): repair13R-WR-01, repair13R-IN-01, repair13R-IN-02, repair13R-IN-03.
- Awaiting the creator: the rendered half of repair13R-IN-03 (see the dispositions notes).
- Request file: .local/temp/phase07-review/repair-14/request.json (ignored), revision = the commit that records this request.

## 07-31 repair round 14 review

**Status: reviewed (2026-12-04), `issues_found`; both findings are fixed and were accepted in repair-15 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-13 fixes as `git diff c6448dd c59e250` over 4 paths at deep depth. It accepted all four (repair13R-WR-01 to repair13R-IN-03) and found two P3 infos (repair14R-IN-01, repair14R-IN-02), disposed below. The creator's decision on the rendered half of repair13R-IN-03 is recorded as 07-CONTEXT D-37. The front matter binding (`revision` d742e0b) is unchanged: this entry is the review of the delta c6448dd..c59e250, and the fix delta c59e250..HEAD goes to the repair-15 round named below.

### Repair round 14, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-14/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-14
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T00:52:36Z
depth: deep
revision: c59e2504f9ea89aa710805a97b6ff9636c218a6c
base_revision: c6448dd4d9edb0b0b586b0d784b7112c8e2c0fde
files_reviewed: 4
files_reviewed_list:
  - src/godot-game/tests/scenarios/phase06-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase06-rendered.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase07-lan.cjs
findings:
  critical: 0
  warning: 0
  info: 2
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 14, lane R: adjudication of the repair-13 fixes

**Scope.** This review covers `git diff c6448dd c59e250` over the four lane-R paths (fix commit 40b5742). I also checked the 07-SCENARIOS and 07-RENDERED-EVIDENCE changes for accuracy. I traced the following out of the changed code:
- `run.focus`, `after` and `last` (phase06-rendered.cjs).
- `render.draws`/`lines` and `render.until` (tools/lan-checks/rendered.cjs:9-33).
- `contested`, `restingDraw`, `decision` and `contest` (phase07-lan.cjs).
- On the game side, `FoundationDrawObserver.Draw` and `Write` (:27, :67-81, :360-368).
- The Tier 1 classes the new records cite, plus Phase07SitePanelTests.

No game window was used. The tree was clean at the start and at the end.

## Verdict per repair-13 finding

| ID | Verdict |
| --- | --- |
| repair13R-WR-01 | **Fixed.** `contest` (phase07-lan.cjs:66-71) takes only `{winner, loser, before, after, price}` and judges money. `winnerIndexOf`, `statuses`, `accepted`, `corrected`, `sent`, `receipt` and `denials` are gone from both call sites (sales :429, sites :495) and from the exports. No code reference remains. The case results still record each click's status through `clickRecord`. The 1E-IN-06 claim moved into `contested`: `contestWorld({hostStatus: 'OrderInProgress'})` gives the host a newer camp-build receipt that `decision` reads as sent. `native.receipt` then returns OrderInProgress, and the case fails with `CAMP_CONTEST host camp-build OrderInProgress` before any `click guest-1` (phase07-drivers.test.cjs:2095-2099). That is the real production path (lan.cjs:174-178), not a test-only helper. The `Contest_ProvenClicks_JudgesTheMoneyOnly` regexes are now anchored. |
| repair13R-IN-01 | **Fixed.** `clickOutcome` is removed. `Decision_DrawsAfterTheClick_DecideSent` keeps every case on the `{sent, drawFrame}` shape, and its comment and first subtest call the Run 4 order an inference. See IN-02 below for the renamed test that 07-28-PLAN still names. |
| repair13R-IN-02 | **Fixed. "Two past" is justified, and it cannot hang.** See the key questions below. |
| repair13R-IN-03 | **Fixed (records), with one inaccuracy (IN-01 below).** 07-SCENARIOS Contests and rows 2-3 now credit only D-12 and the AC-07 corrected view. They state that the D-14 rejection, `camp.food.stale` and its fit, the OrderInProgress line and AU-25 have no rendered credit, consistent with verification.md ("Headless or synthetic-driver results receive no rendered or physical-input credit"). The 07-RENDERED-EVIDENCE repair-13 follow-up says the same and leaves the rendered path to the creator. Its list of Tier 1 classes omits the class that actually pins the OrderInProgress line. |

## repair13R-IN-02 key questions

**Is "at least two past" justified?** Yes, from the game's writer and the reader:
- **One record per drawn frame.** `FoundationDrawObserver.Draw` is attached to `RenderingServer.FramePostDraw` (:27). It increments `_frame` once per call (:71) and writes it as `drawFrame` with a synchronous `File.AppendAllText` on the main thread (:365, `RequireThread`). Drawn frames therefore carry consecutive numbers, and each record is on disk before that iteration ends.
- **The reader sees the file as it is.** `lines` re-`stat`s the file on every call and holds an incomplete trailing line in `carry` (rendered.cjs:11-23). So `last(peer)` read after the acknowledgement is the last complete record at that moment.
- **The bound.** Record mark + 1 was not complete when the mark was read, so it completes after the read. The iteration that draws mark + 2 begins after that write, so its event processing starts after the acknowledgement. If a frame is not drawn in between, the bound only gets later.
- **The tests discriminate.**
  - "Stale focused draws flushed around the request fail the focus" (2067 before; 2068 flushed during the request; 2069 focused; 2070 not) fails under the pre-repair bound, which would take 2068. It also fails under a `> mark` bound, which would take 2069.
  - "The first focused draw two past the mark" returns 2071, not 2069.
- **The limit.** The draw's `focused` is `Window.HasFocus()` (:363). Whether Godot 4.7.2 applies the activation inside that iteration's event processing or later is not proven here. 07-SCENARIOS correctly says the bound is the acknowledgement, not the handled focus change. A later handling only delays acceptance until a focused draw, and the contest does not depend on this flag (repair-13 key question 1).

**Can it hang?** No. `after` delegates to `render.until`, which has a hard deadline (the 12 s default, cut to `peer.budget`). Every 2 ms it checks `RENDERED_PROCESS_LOST`, and on expiry it throws `RENDERED_DEADLINE <role> owned foreground`. If a peer stops drawing, for example when minimized, the result is that deadline, not a wait without end. The live cost is about two extra frames per focus. The Phase 6 fake input now writes its two redraws on `setTimeout(0)`, after the mark is read, and 164/164 tests pass. All other `run.focus` callers (phase06-lan.cjs, `turn`) ignore the return value, so returning a later frame changes nothing for them.

## Info

### repair14R-IN-01: The repair-13 evidence record cites the wrong Tier 1 classes for the OrderInProgress denial line (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:575`
**Issue:** The follow-up says the OrderInProgress denial line, the stale-sale state and AU-25 have "Tier 1 (Phase07CampCopyTests, Phase07CampTabTests, Phase07WorldCueTests) evidence". Those classes pin `camp.food.stale` (CampCopyTests:68, CampTabTests:222) and AU-25 (WorldCueTests). None of them pins the OrderInProgress line. `FoundationCampSites` maps OrderInProgress to `camp.blocked.order` (:736). The text is pinned only in `Phase07SitePanelTests.cs:557` (`"A paid order is already in progress here."`) and `:666-669` (`"Order not completed: A paid order is already in progress here. No money was spent."`, `camp.error.not-completed`). The claim of "only headless and Tier 1 evidence" holds, but a reader who follows the cited classes finds no OrderInProgress evidence.
**Fix:** Add `Phase07SitePanelTests` to the list, or attribute each item to its class. The 07-REVIEW repair-13 disposition note can stay as it is, since it lists no classes for this line.

### repair14R-IN-02: 07-28-PLAN's automated gate still requires the renamed `Contest_RestingDraw_DecidesSentOrCorrected` (P3)

**File:** `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:1256` (rename); `.planning/phases/07-camp-economy-and-development/07-28-PLAN.md:297`, `:662`, `:674`
**Issue:** 40b5742 renamed `Contest_RestingDraw_DecidesSentOrCorrected` to `Contest_ProvenClicks_JudgesTheMoneyOnly`. 07-28-PLAN Task 2 `<verify>` still fails when that test is "missing from the output" (:674), so re-running the plan's automated gate at 40b5742 or later reports a failure. The 07-REVIEW repair-13 disposition records the new name but not that the 07-28 gate now refers to a superseded test. Historical plans must not be rewritten (verification.md: "never rewrite historical records").
**Fix:** Do one of the following:
- Note the supersession in 07-31-SUMMARY or the repair-13 disposition, along the lines of: "07-28-PLAN:674 `Contest_RestingDraw_DecidesSentOrCorrected` → `Contest_ProvenClicks_JudgesTheMoneyOnly`, judging only the money after repair13R-WR-01".
- Keep the old test name.

## Other checks

- **`contested` after the removal.** The winner's non-Accepted receipt throws before the loser is touched (lan.cjs:174-178). The loser record is still hard-coded unsent. That is now honest, because `contest` no longer offers a denial branch. The sales `contest` with price 0 judges only that both peers are uncharged. The stash and the single contested SaleProceeds are asserted separately (:432-433), which is unchanged.
- **`contestWorld` focus stub** reads the mark after setting the foreground and requires `> mark + 1`. `after` steps before checking, so the stub mirrors `run.focus`.
- **07-SCENARIOS Contests** (steps 1-4, the error strings `CAMP_CONTEST <role> <kind> <status>` and `CAMP_CONTEST winner|loser <role> charged <amount>`, QuietFrames/QuietMs) and rows 2-3 match the code.

## Checks actually run (at c59e250, clean tree)

- `node src/godot-game/tools/verification/ac08-bindings.cjs --check`: `PASS ac08-bindings c59e2504f9ea rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4310478091d6…` (unchanged).
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 f03bd65e70d3…`.
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- `node --test` phase07-drivers.test.cjs: 274/274 pass. phase06-drivers.test.cjs: 164/164 pass.

## Evidence limits

- I made no rendered, LAN or headless game run and no strict build. The 07-31-SUMMARY and 07-REVIEW records of the 40b5742 headless groups were not re-executed.
- I did not run the mutation (old bound) of `run.focus`. I traced it by hand on the test inputs above.
- Engine-side focus handling timing in Godot 4.7.2 is not proven. Only the next rendered run exercises the bound on live windows.
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

### Repair round 14 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 2, total 2, necessity 0, matching its `repair14R-IN-01` and `repair14R-IN-02` headings. The body above is verbatim.
- Reviewed revision c59e2504f9ea89aa710805a97b6ff9636c218a6c, base c6448dd4d9edb0b0b586b0d784b7112c8e2c0fde, 4 files.
- Adjudication copied into the repair round 13 table: repair13R-WR-01, repair13R-IN-01, repair13R-IN-02 and repair13R-IN-03 read "Accepted in round" repair-14. The rendered half of repair13R-IN-03 is settled by the creator (D-37, below), so its disposition no longer awaits a decision.
- Both new findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in b7d36fc. A fresh round (repair-15) adjudicates them; the executor writes no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair14R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md | b7d36fc | Documentation only. The repair-13 follow-up names the Tier 1 class of each item: `camp.food.stale` Phase07CampCopyTests and Phase07CampTabTests, the OrderInProgress line Phase07SitePanelTests (`"A paid order is already in progress here."` :557, `camp.error.not-completed` :666-669), AU-25 Phase07WorldCueTests, verified by grep at b7d36fc | repair-15 |
| repair14R-IN-02 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-28-PLAN.md | b7d36fc | Documentation only. The 07-28 Task 2 `fails_when` gate names `Contest_ProvenClicks_JudgesTheMoneyOnly` and `Contested_OrderedContest_EachOutcomeProvenFromTheDraws` (both in phase07-drivers.test.cjs, verified by grep and by `node --test` 274/274) in place of `Contest_RestingDraw_DecidesSentOrCorrected`, with a note that records the rename at 40b5742. The step text at :297 and :662 keeps the name the plan was written with | repair-15 |

Notes on the dispositions:

- **Creator decision D-37 (2026-12-04).** The creator chose the first option of the repair-13 notes: the stale-sale copy `camp.food.stale` and its fit, the OrderInProgress denial line and the AU-25 denial sound of a contested sale or site order are accepted with headless and Tier 1 evidence only. No rendered evidence is required, because no rendered case can send a stale request without a timing race, and no DEBUG fixture or host-freeze harness is added. 07-CONTEXT D-37 records it, and 07-SCENARIOS (Contests, rows 2-3) and 07-RENDERED-EVIDENCE (a new follow-up) cite it where they record the missing rendered evidence.

### Repair round 15 request

- Previous revision: c59e2504f9ea89aa710805a97b6ff9636c218a6c (repair-14). Scope: the documentation paths changed in c59e250..HEAD, 5 paths, one lane R (.planning/phases/07-camp-economy-and-development/07-28-PLAN.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md, .planning/phases/07-camp-economy-and-development/07-REVIEW.md). No code path changed.
- Fixes: b7d36fc (D-37, repair14R-IN-01, repair14R-IN-02). No rebinding needed.
- Checks at b7d36fc: `ac08-bindings --check` PASS rows=711 checked=393 sourceStages=25 callers=6 (repositorySha256 4310478091d6, unchanged); `current-replay --check` PASS (f03bd65e70d3); `asset-bindings --check` PASS modules=423 valid=180; `node --test` phase07-drivers 274/274. No game window, headless, rendered, LAN or phase-end run (documentation only).
- Awaiting adjudication (lane R): repair14R-IN-01, repair14R-IN-02.
- Request file: .local/temp/phase07-review/repair-15/request.json (ignored), revision = the commit that records this request.

## 07-31 repair round 15 review

**Status: reviewed (2026-12-04), clean. The repair cycle of 07-31 repair round 4 is closed.** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-14 fixes as `git diff c59e250 4722cde` over 5 documentation paths at deep depth. It accepts repair14R-IN-01 and repair14R-IN-02, confirms the D-37 record and its citations, and raises no finding (status `clean`). No fix delta remains, so no repair-16 round is requested. The front matter now binds `revision` 4722cde, the clean reviewed HEAD (merge record below).

### Repair round 15, lane R (5 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-15/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-15
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T09:36:15Z
depth: deep
revision: 4722cde3ea23520e30fb14860d9a34865450bb10
base_revision: c59e2504f9ea89aa710805a97b6ff9636c218a6c
files_reviewed: 5
files_reviewed_list:
  - .planning/phases/07-camp-economy-and-development/07-28-PLAN.md
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-REVIEW.md
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
  necessity: 0
status: clean
```

# Phase 7 repair round 15, lane R: adjudication of the repair-14 fixes

**Scope.** This review covers `git diff c59e250 4722cde` over the five lane-R documentation paths. The fix commit is b7d36fc, and the ledger merge is 4722cde. No code path changed. I checked each changed claim against the source at 4722cde. No game window was used. The tree was clean at the start and at the end.

## Verdict per repair-14 finding

| ID | Verdict |
| --- | --- |
| repair14R-IN-01 | **Fixed.** The 07-RENDERED-EVIDENCE repair-13 follow-up (:575) now names the class for each item. I confirmed each by grep: <ul><li>`camp.food.stale` is pinned by Phase07CampCopyTests:68-70 (the full stale copy) and Phase07CampTabTests:222.</li><li>The OrderInProgress line is pinned by Phase07SitePanelTests:557 (`"A paid order is already in progress here."`) and :666-669 (`OrderInProgress` gives `"Order not completed: A paid order is already in progress here. No money was spent."`, `camp.error.not-completed`).</li><li>AU-25 is pinned by Phase07WorldCueTests:628 and :749.</li></ul>The other cited classes do not pin the OrderInProgress line. Phase07CampCopyTests:76 formats `camp.error.not-completed` with a population reason, and Phase07CampTabTests:690-692 uses a Camp unavailable reason. So Phase07SitePanelTests is correctly the only class listed for that line. The follow-up edits a historical record in place, but the new "Creator decision and repair-14 review follow-up" paragraph discloses the edit, which is what the finding's fix asked for. |
| repair14R-IN-02 | **Fixed.** 07-28-PLAN:674 `fails_when` now names `Contest_ProvenClicks_JudgesTheMoneyOnly` and `Contested_OrderedContest_EachOutcomeProvenFromTheDraws`. Both are defined in phase07-drivers.test.cjs (:1256 and :2068) and both print `✔` in `node --test` (274/274, `ℹ fail 0`). `Contest_RestingDraw_DecidesSentOrCorrected` no longer appears in any source file. It remains only in plan and ledger text. The gate's other names are unchanged. No 07-2x SUMMARY quotes the old gate text, so the edit leaves no executed record inconsistent. The note in the gate records the rename at 40b5742, and the step text at :297 and :662 keeps the original name, as the disposition says. |

## D-37 and its citations

- **07-CONTEXT D-37** (after D-36, numbered in order, and in the same `(creator, date; source)` form) records the decision in full:
  - It accepts the stale-sale state (`camp.food.stale` and its fit), the OrderInProgress denial line and the AU-25 denial sound with headless and Tier 1 evidence only. The headless cases are `phase07.headless.lan.races` and `orders`. 07-SCENARIOS:64-65 confirms that they cover `camp.food.stale`, OrderInProgress and wire requests.
  - It states that no rendered evidence is required, and why.
  - It states that no DEBUG fixture holding guest requests and no host-freeze harness is added.
  - It states that the rendered contest keeps crediting D-12 and the AC-07 corrected view only.
  
  This matches option 1 of the repair-13 disposition note (07-REVIEW:3954) and the D-14 wording "otherwise stale action", which covers site orders.
- **07-SCENARIOS:** Contests, row 2 and row 3 cite D-37 where they record the missing rendered credit. Contests adds "panel" to the Tier 1 test kinds, which is consistent with Phase07SitePanelTests.
- **07-RENDERED-EVIDENCE:** The new follow-up settles the repair-13 "open decision" by D-37 and leaves the earlier text as history.

## 07-REVIEW merge

The merge follows the ledger conventions of the repair-12 and repair-13 merges:
- The heading structure matches. The `Merged verbatim` note is present, and the reviewer front matter is in a fenced `yaml` block. A script comparison confirmed that the merged body and the front matter are byte-identical to repair-14/R.md.
- The merge record lists the counts, the revision and base, the adjudication copied into the repair-13 table (all four read `repair-14`), and the new rows `pending (repair-15)` with commit b7d36fc. It records no acceptance by the executor.
- The repair-13 status line was updated in the same way as the repair-12 one. The repair-14 request section is left as history.
- The repair-15 request scope lists exactly the five paths that `git diff --name-only c59e250 4722cde` returns.

## Checks actually run (at 4722cde, clean tree)

- `git diff c59e250 4722cde` over the five paths, including a word diff.
- Grep of `src/godot-game/tests/verification/Phase07*Tests.cs` for the pinned strings and for `OrderInProgress`, `camp.food.stale`, `camp.error.not-completed` and AU-25.
- Grep of the repository, excluding `.local`, for the three contest test names.
- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 274/274 pass, and both gate names print `✔`.
- A Node comparison script (in the session scratchpad) of the merged repair-14 body against `.local/temp/phase07-review/repair-14/R.md`.

## Evidence limits

- I did not run the full 07-28 Task 2 gate command. I ran only phase07-drivers.test.cjs, not catalog.test.cjs, phase06-drivers.test.cjs or basic.test.cjs.
- I did not run `ac08-bindings`, `current-replay` or `asset-bindings`, and I made no headless, rendered, LAN or strict build run. This was a documentation-only delta.
- That D-37 is the creator's own decision is taken from the orchestrator's record. I cannot verify it independently.
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-04T09:36:15Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 15 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: clean`, findings critical 0, warning 0, info 0, total 0, necessity 0, and it has no `repair15R-` heading. The body above is verbatim.
- Reviewed revision 4722cde3ea23520e30fb14860d9a34865450bb10, base c59e2504f9ea89aa710805a97b6ff9636c218a6c, 5 files.
- Adjudication copied into the repair round 14 table: repair14R-IN-01 and repair14R-IN-02 read "Accepted in round" repair-15.
- No new disposition. Every repair-round finding (repair1R-IN-01 to repair14R-IN-02) now reads "Accepted in round", so the 07-31 repair cycle of repair round 4 closed clean at the reviewed HEAD 4722cde. Task 2 of 07-31 resumes with the focused rendered rerun against Run 4's report.
- Front matter (07-31 Task 2): `revision` d742e0b → 4722cde (`previous_revision` 54f1965 kept), `rounds` 16 → 20, `repair_rounds` 11 → 15, `repair_range` 58d9439..4722cde, `repair_reviewed` 2026-12-04, `files_reviewed` 189 unchanged (every code path of the repair-12 to repair-14 lanes is already listed; repair-15 reviewed documentation only), `findings_repair_rounds` P2 4, P3 25, total 29, open 0 (repair-12: one P2 and three P3; repair-13: four P3; repair-14: two P3; repair-15: none). The code paths of the repair-12 to repair-14 lanes equal `git diff --name-only 887086f..4722cde` without `.planning/` (7 paths).

## 07-31 repair round 5 (Run 5 failures) and the repair round 16 request

**Status: recorded at the merge of repair-16 to repair-19 (07-31 Task 2, 2026-12-04).** The repair-15 entry above closed repair round 4 clean at 4722cde and requested no repair-16 round. The focused attempt Run 5 (`1936d9e4-fc80-443a-bf59-1166774f1d16`, revision 43b2813) then failed on F55 (`phase07.solo.people`, Tab past the camp window's last control dropped keyboard focus) and F56 (both UIH reach rows, a stall in the nested reveal); 07-RENDERED-EVIDENCE records both. The creator decided D-38 (F55 is a game fix: Tab wraps inside the camp window and the site panel) and D-39 (MSI Afterburner and RivaTuner Statistics Server may keep running), recorded in 07-CONTEXT. Repair rounds 5 to 8 recorded their requests and fixes in 07-RENDERED-EVIDENCE and 07-31-SUMMARY only; this entry and the four review entries below bring them into the ledger. The front matter binding moves only with the clean repair-19 review (merge record at the end).

### Repair round 16 request

- Previous revision: ba8842e9c75303db18c592d4564f944acf5dfacc (the Run 5 record; only `.planning/` differs from the reviewed 4722cde). Scope: 14 paths, one lane R (the 10 code paths of `git diff --name-only ba8842e..f9fe041` without `.planning/`: docs/code/engine-generated-spans.json, src/godot-game/game/foundation/FoundationHud.Live.cs, src/godot-game/game/foundation/FoundationHudState.cs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/verification/Phase07CampInteractionTests.cs, src/godot-game/tests/verification/Phase07SitePanelTests.cs, src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tools/gameplay-checks/required-cases.json, src/godot-game/tools/verification/required-cases.json; and .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, 07-UI-SPEC.md, 07-SCENARIOS.md and 07-RENDERED-EVIDENCE.md).
- Fixes: bfe02eb (F55, game, D-38: the HUD's disabled **Open inventory** is no focus stop while a camp or site capture reason is shown), 92585ae (F55, driver), ba4b98b (F56, driver). Rebinds: edc5c24 (current replay), 72da585 (ac-08), 590f96c (spans pin). Records: b44d576 (D-38, D-39), ba8842e (Run 5), f9fe041 (round 5).
- Checks at 590f96c (07-RENDERED-EVIDENCE "Repair round 5"): the three `--check` modes PASS; strict build `64513af6-…`, `basic.pure` `924aaf33-…`, `phase07.headless` 15/15 `020b53de-…`, `phase07.headless.lan` 3/3 `0486f5a6-…`, `phase06.headless` 6/6 `19048d66-…`, the ac-08 callers and spans consumers 7/7 `461620b3-…`, `gameplay-checks.core.permissions` `328e773c-…`; Tier 1 60/60; `node --test` phase07-drivers 282/282. No game window.
- Request file: .local/temp/phase07-review/repair-16/request.json (ignored), revision f9fe041252d4dd7a25f10d40377fbb12e775b824.

## 07-31 repair round 16 review

**Status: reviewed (2026-12-04), `issues_found`; all four findings are fixed and were accepted in repair-17 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed repair round 5 as `git diff ba8842e f9fe041` over 14 paths at deep depth. It found the F55 game fix sound on every close path and raised two warnings (repair16R-WR-01 P2, repair16R-WR-02 P3) and two infos (repair16R-IN-01, repair16R-IN-02), disposed below.

### Repair round 16, lane R (14 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-16/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-16
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T11:59:11Z
depth: deep
revision: f9fe041252d4dd7a25f10d40377fbb12e775b824
base_revision: ba8842e9c75303db18c592d4564f944acf5dfacc
files_reviewed: 14
files_reviewed_list:
  - src/godot-game/game/foundation/FoundationHud.Live.cs
  - src/godot-game/game/foundation/FoundationHudState.cs
  - src/godot-game/tests/verification/Phase07CampInteractionTests.cs
  - src/godot-game/tests/verification/Phase07SitePanelTests.cs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - docs/code/engine-generated-spans.json
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-UI-SPEC.md
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
findings:
  critical: 0
  warning: 2
  info: 2
  total: 4
  necessity: 0
status: issues_found
```

# Phase 7 repair round 16, lane R: review of repair round 5 (F55 under D-38, F56)

**Scope.** This review covers `git diff ba8842e f9fe041` over the 14 lane-R paths in `.local/temp/phase07-review/repair-16/request.json`. The fix commits are bfe02eb, 92585ae and ba4b98b, and the rebinds are edc5c24, 72da585 and 590f96c. I also read the 07-31-SUMMARY change for consistency. I traced these calls out of the changed code:
- `FoundationHud.Observe` and its only caller, `FoundationRoot` :440-441 (`browsing: WorkspaceInput?.CapturesWorld`, `capture: _camp.CaptureReason`);
- `FoundationCampWindow.CapturesWorld` (:22) and `CaptureReason` (:100), and `FoundationCampInteraction.CaptureId` (:58);
- `FoundationDrawObserver.Interactive` (:336-339);
- the `native.snapshot` float decoding in `native-observer.cjs` (:47);
- every `scrollPage` caller (phase06-inspection.cjs :462 and :503, phase07-inspection.cjs :251, phase5-hub.cjs :89-91, and the session `click` in scenarios.cjs :1340-1342).

No game window was used. The tree was clean at the start and at the end.

## F55 (D-38): the game fix

- **Restore on every close path.** The focus mode is recomputed on every `UpdateActions` (FoundationHud.Live.cs:284-285) from the same two inputs as the disable. `CaptureId` is non-null exactly when `Site is not null || Open`. `CapturesWorld` is `Open || Site is not null || _inventory.CapturesWorld`. So the following hold:
  - **Close.** Closing the camp window or the site panel clears both inputs in the same frame, and the next `Observe` restores `_openFocus`.
  - **Swap.** Swapping between the camp window and a site panel keeps a non-null reason, so the button stays `None`.
  - **Phase 6 workspace.** The own-inventory workspace (browsing, no reason) keeps `_openFocus` (All). This is unchanged from Phase 6.
  - **Teardown and LAN disconnect.** These take the `Hide()` path (`!visible`, `WaitingForHost`), which skips `UpdateActions`. The mode is stale only while the whole RunHud is invisible, and invisible controls are never Tab stops. The first visible `Observe` runs `UpdateActions` after `Build()`. A rebuilt HUD captures `_openFocus` again from a fresh Button.
  - **Same generation, no status view.** The early return keeps the last mode, but it keeps the stale `Disabled` too, as it did before. This is not a new state.

  I found no close path that leaves the button `None` while it is visible and enabled.
- **Godot semantics.** The Run 5 draws (07-RENDERED-EVIDENCE F55, draws 377-381) show empirically that a disabled Button with focus mode All is a Tab stop in the pinned engine. `find_next_valid_focus` tests the focus mode, not `disabled`. Setting `FOCUS_NONE` removes the button from the cycle in both directions. The draw observer's `interactive` flag is `BaseButton or LineEdit` and does not depend on the focus mode, so no other driver's interactive count changes.
- **Tier 1 adequacy.** The four tests prove the predicate `OpenFocusStop` and a hand-written list model. They do not execute `UpdateActions`, Godot's traversal, the restore, or the scene's real control order. That is acceptable under verification.md:19, because 07-RENDERED-EVIDENCE:625 credits the engine wrap only to the next rendered `phase07.solo.people`. The record does not say that the rendered case covers only part of D-38 (IN-02).

## F56: the scroll helper

- **Other callers are unchanged.** With `range` null, `handle` is null, `along` returns its old value, and `point` is never null. `x` and `y` are computed exactly as before. The only behaviour change outside the nested reveal is the extra Range snapshot in `page()`. That snapshot applies to the Phase 6 nested reveals as well, and its floats decode to plain numbers (native-observer.cjs:47), so `Number.isFinite` holds.
- **Horizontal and vertical, both directions.** The `along` branch handles both axes symmetrically. The moved point stays inside the visible track (`[handle end + 3, high − 1]` or `[low, handle start − 3]`).
- **Already at the end.** For an estimated handle longer than about 15 px, the default point falls on it, `from > to`, and the reveal fails at once with `INSPECTION_SCROLL_END`. For a shorter handle, the guard does not fire (IN-01).
- **Reproduction.** "Without the bar range" removes `scrollRange` from the geometry. That is the pre-fix code path, and the test reproduces the exact Run 5 message (2 pages, then 18 stalled clicks). The simulated handle uses the same formula as `trackHandle`, so the subtest "with the range" is consistent by construction. It does not test the margins or the minimum grabber size. Margins make the real end come earlier than the estimate, so for page-down the 3 px slack is on the safe side.
- **After the reveal.** The reveal now completes, but the click that follows lands on the library's own vertical bar (WR-01).

## Rebinds

The hashes of FoundationHud.Live.cs (`7296af67…`), FoundationHudState.cs (`ab6013c8…`), Phase07CampInteractionTests.cs (`8409fc09…`), Phase07SitePanelTests.cs (`7375d8a6…`) and engine-generated-spans.json (`bd57c7fc…`) match the new values in both required-cases.json files and in the spans snapshot. The five `repositorySha256` callers and the gameplay-checks caller all moved to `52de675f…`. The `sourceInputsSha256` (`eb90a4c8…`) matches the `current-replay --check` output. All three `--check` modes pass at f9fe041 (see below).

## Warnings

### repair16R-WR-01: The F56 reveal ends with the Viewport's vertical bar under the library's own vertical bar, so the next track click lands on the library bar (P2)

**File:** `src/godot-game/tools/asset-pipeline/scenarios.cjs:1461-1466` (`page`), `:1420-1436` (`controlClick`), `:1439-1445` (`requireUnclipped`); `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:2630`

**Issue:** The fix pages the library's horizontal bar to its end, `ox` 871. At that offset the Run 5 trace puts the Viewport's `_v_scroll` centre at x 1248 (839 + 1280 − 871, 07-RENDERED-EVIDENCE:613). That is exactly where the library's own `_v_scroll` begins: (1248, 300, 8 × 272), clip width 417 = h-bar 409 + v-bar 8. `revealColumn` judges the target against the library's clip rect. A ScrollContainer clips to its whole rect, its scrollbars included. So the reveal counts the half of the Viewport bar that lies under the library's bar as visible and stops.

`page('_v_scroll', 1)` then calls `controlClick` on `Viewport/_v_scroll`. Its point is the middle of the clip-visible columns, so the click lands at x 1248 for any bar width up to 16 px. `requireUnclipped` checks only clipping ancestors, not scrollbars of an ancestor ScrollContainer drawn over the content. The ScrollContainer's bars are internal children placed after its content, so they take the click.

I reproduced this with the test's own Run 5 geometry: `ox` 871 and `oy` 458, as the subtest "with it the third page …" ends. `controlClick(Viewport/_v_scroll, {scrollPage: 1})` returns (1248, 554) for bar widths 8, 12 and 16. Each point is inside the library's vertical bar. At `oy` 458 (its end) that bar's handle spans y ≈ 471-572, so the click starts a drag and pages nothing.

In the UIH reach rows (`phase07-inspection.cjs:251`, `formScrolls` = [Viewport, library]), every Viewport page in the vertical loop at :1479-1490 is therefore swallowed. The rows stall again and end in `INSPECTION_SCROLL_REQUIRED …/LocalScroll/_v_scroll` or the group deadline. The record lists this as "not proven" (07-RENDERED-EVIDENCE:613 and :627). However, the driver's own simulation already predicts the failure. The name of the subtest at :2630 ("… reveals the bar") claims more than the following click can deliver. Running a focused attempt now would spend a rendered run to rediscover this.

**Fix:** When a nested target is judged or clicked, subtract the visible scrollbars of each clipping ScrollContainer ancestor from that ancestor's clip rect. For example, `clippingRects` can return the container rect minus its visible `_v_scroll`/`_h_scroll`. Then `revealColumn` sees only the 4-6 px of the Viewport bar left of x 1248, and the click lands at x ≈ 1245, on the Viewport bar. Alternatively, make `requireUnclipped` reject a point inside a visible ancestor scrollbar with its own code, so the case fails at once instead of after 20 stalled pages. Add a subtest that continues the Run 5 scene to the Viewport click and asserts that the click reaches the Viewport bar.

### repair16R-WR-02: `CAMP_FOCUS` cannot fire for the regression it names; a lost focus still runs to the deadline (P3)

**File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:895-904`; `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:1886-1892`; 07-CONTEXT D-38 ("fails at once if the HUD button takes focus"); 07-SCENARIOS row 2 ("focus on a HUD control fails at once with `CAMP_FOCUS`")

**Issue:** The check requires a draw in which a `RunHud/` control is `focused`. While the camp window is open, `UpdateActions` releases the button's focus in the same `_process` (FoundationHud.Live.cs:278-281) before any draw records it. Run 5 proves this: draws 377-381 show no focused control at all, not Open inventory focused (07-RENDERED-EVIDENCE:612). The HUD's other children are mouse-ignored ColorRects and Labels, which cannot be stops.

If D-38 regresses, for example because the focus mode is not applied or is restored too early, the draws look like Run 5 again. In that case `run.after` at :895 waits for "some entry focused and not the previous one" and fails with the old `RENDERED_DEADLINE … Tab moves the camp focus`, after the full budget. The `hudControl(next)` branch is reachable only through the synthetic draw `hud(true)` in the driver test, a state the game cannot produce. So the D-38 and 07-SCENARIOS claim "fails at once" is not what the driver does.

**Fix:** Detect focus loss in the wait. After the Tab, accept a draw newer than `before.drawFrame + 1` that has no focused visible control as a terminal outcome, and throw `CAMP_FOCUS Tab left the camp window (no focus owner, D-38)`. Keep the HUD-path check only if a HUD focus can actually be drawn. Replace the driver test's `hud(true)` draw with a draw that has no focused control. If the deadline behaviour is kept instead, reword D-38 and 07-SCENARIOS.

## Info

### repair16R-IN-01: The end-of-track guard misses a handle that lies wholly beyond the default point; such a click pages backwards

**File:** `src/godot-game/tools/asset-pipeline/scenarios.cjs:1513-1518`

**Issue:** `along` moves or refuses the point only when the point falls within the handle estimate ± 3 px. For page-down, the default point is `length − 18` (or `high − 8` when the far end is clipped). If the handle lies wholly after that point, the point is returned unchanged. A Godot track click before the handle pages up, so a page-down request moves the content the wrong way.

Two conditions cause this:
- **Short handle at the end.** For example, on a 272 px bar with max 5 000 and page 272, the handle estimate is 257-272, and `clickPoint` returns y = origin + 254. I checked this in a scratch script, and max 10 000 gives the same result.
- **Clipped far end.** The far end is clipped (edgeBand only needs 16 of its 32 px visible), and the handle sits near the clip.

07-RENDERED-EVIDENCE:627 says a bar with no track beyond its handle "fails at once". That holds only when the estimated handle covers the default point. No current UIH bar is known to be this short, so this is not a present failure.

**Fix:** With a range, decide by direction. For `scrollPage > 0`, move the point whenever `point <= start + handle.end + HANDLE_SLACK`. For `scrollPage < 0`, move it whenever `point >= start + handle.start − HANDLE_SLACK`. Add the short-handle case to the "handle estimate" subtest.

### repair16R-IN-02: Only forward Tab in the camp window gets engine evidence; the record does not say that Shift+Tab, the site panel and the restore are model-only

**File:** `src/godot-game/tests/verification/Phase07CampInteractionTests.cs:282-330`, `:463-482`; `src/godot-game/tests/verification/Phase07SitePanelTests.cs:263`; 07-RENDERED-EVIDENCE:625

**Issue:** `TabStep` is documented as "the keyboard Tab order of Godot 4.7.2". It is a flat circular list that leaves out the following:
- `focus_next`/`focus_previous` overrides;
- top-level and sub-window boundaries;
- the recursive focus behaviour.

Its inputs are built by hand. The assertions labelled "without D-38" (:291-292, :307-308) hold by construction of that list. `CampFocus_WindowCloses_…` asserts `TabStep([(OpenInventory, true)], OpenInventory) == OpenInventory`, which is true for any one-stop list. No Tier 1 or headless test runs `UpdateActions` or the `_openFocus` restore.

The selected rendered `phase07.solo.people` walk exercises only forward Tab past the last job button in the camp window. Shift+Tab, the site-panel wrap and the restore after close are covered by no rendered case. Yet 07-RENDERED-EVIDENCE:625 says "the wrap in the engine itself is proven only by the next rendered `phase07.solo.people`" and lists all D-38 behaviours before that sentence.

**Fix:** In 07-RENDERED-EVIDENCE (and in the 07-31-SUMMARY row for bfe02eb), state that Shift+Tab, the site-panel wrap and the restore have model or predicate evidence only. Either accept that limit explicitly, in the manner of D-37, or add a step to a selected rendered case. Change the `TabStep` summary to "a model of …", not "the … order of Godot 4.7.2".

## Other checks

- **Documents.** D-38 (07-CONTEXT), the 07-UI-SPEC Tab-wrap bullet and HUD action row, 07-SCENARIOS row 2 and 07-RENDERED-EVIDENCE repair round 5 agree with each other and with the code, except for the "fails at once" claim in WR-02. The site-panel order in the model (`CloseSite` built first, `SiteSelector` built last by `??=`) matches FoundationSitePanel.cs:64 and :175. D-39 matches the evidence wording.
- **`rosterTabLimit`.** Excluding `RunHud/` paths is correct under D-38. Disabled job buttons stay counted, which is right, because a disabled Button is still a stop. `next` cannot be undefined at :902, because `run.after` at :895 only accepts a draw with a focused entry.
- **`OpenFocusStop`'s `!browsing` clause.** It is redundant under the current invariant (a non-null reason implies `CapturesWorld`), but it is cheap and documented. I did not report it.

## Checks actually run (at f9fe041, clean tree)

- `git diff ba8842e f9fe041` over the 14 paths and the 07-31-SUMMARY diff.
- `node src/godot-game/tools/verification/ac08-bindings.cjs --check`: `PASS ac08-bindings f9fe041252d4 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=52de675fcf19…`.
- `node src/godot-game/tools/verification/current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887…`.
- `node src/godot-game/tools/verification/asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 282/282 pass, including the three new SelectRow subtests and the four `RevealNested_Run5Scene_PagesBeyondTheHandle` subtests.
- `sha256sum` of the five rebound files, compared with both required-cases.json files and the spans registry.
- Two scratch scripts in the session scratchpad. One calls `controlClick` on `Viewport/_v_scroll` in the Run 5 end state (WR-01). The other calls `clickPoint`/`trackHandle` for short handles at the end of the track (IN-01).

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build and no Tier 1 `dotnet test`. The 07-31-SUMMARY claims for basic.strict-build, basic.pure, the headless groups and the 60/60 Tier 1 result were not re-executed.
- WR-01 rests on the Run 5 trace geometry as the driver test encodes it, and on Godot's ScrollContainer placing its bars over its content. The live library may differ by a few pixels. The conclusion holds for any Viewport bar up to 16 px wide whose centre sits at the library's v-bar edge.
- Godot's handle formula (margins, minimum grabber size) was reasoned from the engine's ScrollBar implementation, not measured.
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-04T11:59:11Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 16 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 2, info 2, total 4, necessity 0, matching its `repair16R-WR-01`, `repair16R-WR-02`, `repair16R-IN-01` and `repair16R-IN-02` headings. The body above is verbatim.
- Reviewed revision f9fe041252d4dd7a25f10d40377fbb12e775b824, base ba8842e9c75303db18c592d4564f944acf5dfacc, 14 files.
- All four findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 6. A fresh round (repair-17) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair16R-WR-01 | P2 | Fixed | src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | bebaa84 | `controlClick` reads the shown scrollbars of the node's clipping ancestors (`ancestorBars`) and retakes a point that falls on one from the part they leave uncovered (`uncoveredClips`); `requireUnclipped` refuses a point on an ancestor bar with `HUB_SMOKE_CONTROL_COVERED`, and the nested reveal pages on when a target's shown part lies wholly under an ancestor bar. `RevealNested_Run5Scene_PagesBeyondTheHandle` continues the Run 5 scene to the Viewport click for bar widths 8 to 16: the click lands at x 1 248 − width/4, y 554 and pages the Viewport; before the fix it landed on the library bar | repair-17 |
| repair16R-WR-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 815d93e | `tabMove` ends the wait at the first draw at least two frames past the last focused one with no focused visible control and fails at once with `CAMP_FOCUS Tab left the camp window (no focus owner, D-38)`; the driver test replays Run 5's frames 375–381 and fails before the fix | repair-17 |
| repair16R-IN-01 | P3 | Fixed | src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | bebaa84 | `clickPoint` decides the track point by page direction (3 px slack). Tests: max 5 000 and 10 000 on a 272 px bar give `INSPECTION_SCROLL_END` at once in both directions; a short handle with track after it moves the point to y 569 | repair-17 |
| repair16R-IN-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, src/godot-game/tests/verification/Phase07CampInteractionTests.cs, .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md | 815d93e, d35622f, f794299 | `TabStep` is described as a simplified, hand-built test model, not the engine's Tab order. The rendered `phase07.solo.people` ends with `tabCycle` (Tab once round the camp focus cycle back to the start, then Shift+Tab once round it in reverse; each press fails at once on a lost focus). The records state that only the camp window gets engine evidence and that the site-panel wrap and the restored stop after close have model or predicate evidence only | repair-17 (records; the reachability of `tabCycle` was raised as repair17R-WR-01) |

Notes on the dispositions:

- **Rebind.** `src/godot-game/tests/verification/Phase07CampInteractionTests.cs` is an ac-08 bound input; `ac08-bindings.cjs --write` moved its row and the six caller pins to repositorySha256 11810db9614d (3839f05).

### Repair round 17 request

- Previous revision: f9fe041252d4dd7a25f10d40377fbb12e775b824 (repair-16). Scope: 9 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, src/godot-game/tests/verification/Phase07CampInteractionTests.cs, src/godot-game/tools/gameplay-checks/required-cases.json, src/godot-game/tools/verification/required-cases.json; .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md, 07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md).
- Fixes: bebaa84, 815d93e, d35622f; rebind 3839f05; record f794299.
- Checks at 3839f05 (07-RENDERED-EVIDENCE "Repair round 6"): the three `--check` modes PASS; strict build `c8da4294-…`, `basic.pure` `bffb26d2-…`, `phase07.headless` 15/15 `dcf473fb-…`, `phase07.headless.lan` 3/3 `b3f96e9f-…`, `phase06.headless` 6/6 `093625e0-…`, the ac-08 callers and spans consumers 7/7 `89ad54f8-…`, `gameplay-checks.core.permissions` `7984919f-…`; Tier 1 39/39; `node --test` phase07-drivers 292/292. No game window.
- Awaiting adjudication (lane R): repair16R-WR-01, repair16R-WR-02, repair16R-IN-01, repair16R-IN-02.
- Request file: .local/temp/phase07-review/repair-17/request.json (ignored), revision f794299a75cbf04dbb74d947552a29010bdc171a.

## 07-31 repair round 17 review

**Status: reviewed (2026-12-04), `issues_found`; both findings are fixed and were accepted in repair-18 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-16 fixes as `git diff f9fe041 f794299` over 9 paths at deep depth. It accepted all four (repair16R-WR-01 to repair16R-IN-02) and found one P2 warning (repair17R-WR-01) and one P3 info (repair17R-IN-01), disposed below.

### Repair round 17, lane R (9 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-17/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-17
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T13:47:58Z
depth: deep
revision: f794299a75cbf04dbb74d947552a29010bdc171a
base_revision: f9fe041252d4dd7a25f10d40377fbb12e775b824
files_reviewed: 9
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-solo.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/verification/Phase07CampInteractionTests.cs
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 1
  info: 1
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 17, lane R: review of repair round 6 (repair-16 findings)

**Scope.** This review covers `git diff f9fe041 f794299` over the nine lane-R paths in `.local/temp/phase07-review/repair-17/request.json`. The commits are bebaa84, 815d93e, d35622f and 3839f05, plus the record commit f794299.

I traced these calls out of the changed code:
- `controlClick`, `requireUnclipped`, `coveringBar`, `uncoveredClips` and `coveredTarget` back to the session geometry (`ancestorBars`, `clippingRects`, `controlBounds`, `scrollRange`) and to `native.snapshot`. For a missing node, `nativeTargets` and `nativeValues` give `{id: null, value: null}`.
- Every caller of `controlClick`/`revealNested`: the session `click` and the four inspection drivers through it. The Phase 6 and Phase 7 driver tests build their own geometry, and without `ancestorBars` that geometry reads no bars.
- `tabMove`/`tabCycle` into `run.after` (phase06-rendered.cjs:185, which polls only the newest draw), `run.press`/`run.tap` and `key.shift` (16, phase06-rendered.cjs:12).
- The rest of `peopleCase` (`rosterScroll`, `shot`), up to the new `tabCycle`.
- `FoundationDrawObserver` (:182-205), for the order of the draw record and the controls it records.
- `FoundationCampWindow.People.ApplyRoster` and `FoundationCampRoster.Groups`, for the roster's tree order.

I also read Run 5's own draw record (`.local/runs/game-tests/1936d9e4-…/15cfc42e-…/solo/draws.ndjson`) with a scratch script. No game window was used. The tree was clean at the start and at the end.

## Verdict per repair-16 finding

| Finding | Verdict | Basis |
| --- | --- | --- |
| repair16R-WR-01 (Viewport click lands on the library's v-bar) | **Resolved** | `controlClick` reads the shown bars of the clipping ancestors (`ancestorBars`). If the first point is on one of them, it picks the point again from `uncoveredClips`. In the Run 5 end state (`ox` 871, `oy` 458), the point moves from x 1 248 to x 1 248 − w/4 for bar widths 8–16 and pages the Viewport (`vy` 300). The test's hit model checks the library's bars first, which matches Godot: the internal `INTERNAL_MODE_BACK` bars are the last children, so they are hit-tested first. `requireUnclipped` refuses a point that is still covered (`HUB_SMOKE_CONTROL_COVERED`). A reveal that sees only covered columns or rows pages on. |
| repair16R-IN-01 (short handle beyond the point pages backwards) | **Resolved** | `along` now decides by direction. For page 1 it keeps the point only if `point > start + handle.end + 3`; for page −1, only if `point < start + handle.start − 3`. Otherwise it moves the point beyond the handle, or returns null. I checked max 5 000 and 10 000 on 272 px: page 1 at the end and page −1 at the start both give null, and the `late`/`early` cases move the point correctly. |
| repair16R-WR-02 (`CAMP_FOCUS` never fires) | **Resolved** | `tabMove` takes a draw newer than `before.drawFrame + 1` that has no focused visible control as terminal, and throws `CAMP_FOCUS … (no focus owner, D-38)`. Run 5's real draws match the test fixture: 375 and 376 have `Job_warrior-archer` focused, and 377–383 have no focused control. So the first poll at or after 377 fails at once. I found no legitimate transition that draws a focus-less frame: Godot moves key focus synchronously in `_gui_control_grab_focus`. Every draw before the Tab is processed still shows the old focus. Every focus stop on the People tab is a Button, which the observer records. |
| repair16R-IN-02 (Tab-wrap evidence overstated) | **Resolved in the records.** The added rendered step cannot be reached yet (repair17R-WR-01). | 07-RENDERED-EVIDENCE (round-5 row and round-6 table), 07-31-SUMMARY (bfe02eb row, deviations, round 6) and 07-SCENARIOS row 2 agree on three points. Only the camp window gets engine evidence. The site-panel wrap and the restore have model or predicate evidence only. Engine entries stay pending until `phase07.solo.people` passes. The `TabStep` summary is reworded, but one clause still overreaches (repair17R-IN-01). |

## Scroll helper checks (no defect found)

- **Internal names.** In Godot 4.x, `ScrollContainer` creates `_h_scroll` and `_v_scroll` as `INTERNAL_MODE_BACK` children. Earlier rendered runs already paged `…/LibraryScroll/_h_scroll` and `…/Viewport/_v_scroll` through the same debugger tree, so the debugger read reaches these internal nodes. `visible` is a CanvasItem property that `scene:inspect_objects` returns.
- **Non-scroll clipping ancestor.** `X/_v_scroll` does not exist there, so the snapshot gives `value: null`, the bar is skipped and the point is unchanged. Scratch check `plain clip`: (20, 20).
- **Both bars shown.** The corner between the bars is not a bar in Godot. `coveringBar` does not flag a point there, because neither bar's rect contains it. `uncoveredClips` removes the corner only when a point is picked again, which is conservative. In the scratch check, a target in the corner at (295, 295) is clicked unchanged, and a target half under the v-bar moves to x 290.
- **RTL (bar in the left half).** The point moves right of the bar (x 110).
- **Target wholly covered.** An ordinary click fails with `HUB_SMOKE_CONTROL_COVERED`, and the test asserts the exact message. A reveal pages towards the target's centre, and a reveal at the end fails at once with `INSPECTION_SCROLL_END`.
- **Nested reveal.** `coveredTarget` gets the inner clips only (`innerClips`), and `uncoveredClips` cuts only clips that have a matching `ancestor`. So the outer library's bars do not affect how the inner Viewport is judged, which is consistent with the F44 rule.
- **Other callers.** A point that is not on a shown ancestor bar is returned unchanged. `firstRow` clicks skip the read. Geometry without `ancestorBars` reads no bars.

## tabMove and tabCycle checks (no defect in the new code)

- **Shift+Tab.** Shift down (VK 16), then the Tab tap, then Shift up in `finally`. This is the same pattern as the Ctrl+A in `typeText` (:825-827). Godot matches `ui_focus_next` and `ui_focus_prev` exactly, so Shift+Tab does not also count as Tab.
- **Closing the cycle.** The walk ends when the focus is back on `start`. It fails if the focus returns to a stop it has already visited, or if it does not return within `rosterTabLimit(first)` presses. In Run 5 draw 375 that limit is 20, and the camp window has 20 visible Buttons (4 tabs, Close camp, Recruit, 9 rows, 5 jobs). All of them are stops, so the limit is exact, not loose. The order of the roster rows is stable during the walk: rows are sorted by label within each role group, and no roles change during the walk. So the reverse-order assertion cannot fail on a re-sort.

## Rebinds

`Phase07CampInteractionTests.cs` hashes to `1b003b07…`, which is the new row value. All six caller pins have moved to `11810db9614d…`, and neither the old hash `52de675f…` nor the old file hash `8409fc09…` remains under `src` or `docs`. `phase07-solo.cjs` is an `outside-validator` input with `sha256: null`, so it needs no rebind. The spans registry, the current replay and the asset inputs did not change. All three `--check` modes pass (see below).

## Warnings

### repair17R-WR-01: `rosterScroll` fails every rendered People run before the new `tabCycle`, so the round-6 D-38 engine evidence cannot be produced (P2)

**File:** `src/godot-game/tests/scenarios/phase07-solo.cjs:1319-1341` (`rosterScroll`, unchanged since e564758), `:1307-1310` (`peopleCase`: rosterScroll, shot, then the new `tabCycle`)

**Issue:** This defect comes before the round's change, but it decides whether that change can do anything. The round makes `tabCycle` the engine evidence for Tab and Shift+Tab (07-SCENARIOS row 2, 07-RENDERED-EVIDENCE round 6 table, 07-31-SUMMARY "D-38 evidence"). `tabCycle` runs only after `rosterScroll`, and `rosterScroll` cannot pass whenever the roster overflows y 640, which it does in this case (Run 5 draw 361 has rows at y 868 and 1 068). It fails in two ways.

1. **The first click lands on an off-screen or clipped row.** `rows[0]` is taken in draw-record order. `FoundationDrawObserver` (:182-205) walks the tree with a `Stack`, so sibling order is reversed. In Run 5 draw 361 the interactive controls appear as `Job_warrior-archer … Job_unassigned, Survivor_survivor-01@1068, Survivor_survivor-06@868, … Survivor_survivor-08@304, RecruitButton, CloseCamp, CampTab_Main … CampTab_Stash`. So `rows[0]` is the last roster row in tree order: the controlled survivor, alone in the last UA-8 group. `activate` (`run.choose`) clicks the centre of its full rect. This is the F46 defect again: at y ≥ 720 the click fails with `DRIVER_ACK … DRIVER_MOUSE_BOUNDS`. Between y 640 and 720 the click falls outside the roster clip, on the HUD action band.
2. **Even with a correct start, the walk leaves the roster.** The loop presses Tab `rows.length` times (`index` runs from 1 to `rows.length`). Each press must put the focus on a `Survivor_` row. From a row at tree position p (0-based, n rows), press n − p moves past the last row to the Detail's first job button. In Run 5 the job buttons follow the roster, and `Job_warrior-archer` is the window's last stop (F55). n − p ≤ n, so the predicate of `run.after(… 'Tab moves roster focus')` always fails at some press. The run then ends with `RENDERED_DEADLINE solo Tab moves roster focus`. From `rows[0]` (p = n − 1), this happens on the first press.

No driver test calls `rosterScroll`, so the node suites pass. The next focused attempt would stop here, and as with repair16R-WR-01, a rendered run would be spent to find this. The records are honest only because they say "once `phase07.solo.people` passes".

**Fix:**
- Start from the first row in tree order: the row with the smallest drawn y, or the last `Survivor_` entry in draw order. Bring it into view with `rowInView`/`selectRow` instead of clicking its full-rect centre.
- Press Tab `rows.length − 1` times, or stop as soon as the focus leaves `RosterRows`.
- Add a driver test that replays Run 5's draw order (controls in reverse tree order, rows below 640) through `rosterScroll`, so both failures are caught without a window.

## Info

### repair17R-IN-01: The `TabStep` summary still credits the rendered People cycle with proving the engine order, but `TabStep` also backs the site-panel test, which has no rendered evidence

**File:** `src/godot-game/tests/verification/Phase07CampInteractionTests.cs:467-468`; used by `Phase07SitePanelTests.cs:281-282`

**Issue:** The reworded summary says the model "proves the predicate and the intended order, not the engine (the rendered phase07.solo.people Tab cycle does)". `SiteFocus_TabAtEitherEnd_WrapsInsideThePanel` uses the same `TabStep`. 07-RENDERED-EVIDENCE round 6 and 07-SCENARIOS row 2 both say that the site-panel wrap has model evidence only. A reader of the shared helper is told that engine proof exists for every use of it. This is the residue of repair16R-IN-02. It does not change any outcome.

**Fix:** Change the clause to "(the rendered phase07.solo.people Tab cycle does, for the camp window only; the site panel has no rendered evidence)". The file is an ac-08 bound input, so the edit needs an `ac08-bindings.cjs --write` rebind.

## Checks actually run (at f794299, clean tree)

- `git diff f9fe041 f794299` over the nine lane paths. I read the full current `controlClick`/`revealNested`/`clickPoint` region of scenarios.cjs (:1429-1600), the session geometry (:1236-1306) and `nativeObserver.snapshot`/`nativeTargets`/`nativeValues`. In phase07-solo.cjs I read `tabMove`, `rowInView`, `tabCycle`, `selectRow`, `peopleCase` and `rosterScroll`.
- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 292/292 pass.
- `node src/godot-game/tools/verification/ac08-bindings.cjs --check`: `PASS ac08-bindings f794299a75cb rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=11810db9614d…`.
- `node src/godot-game/tools/verification/current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887…`.
- `node src/godot-game/tools/verification/asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- `sha256sum Phase07CampInteractionTests.cs` = `1b003b07…`. A `git grep` found no remaining old pins.
- Scratch scripts in the session scratchpad:
  - `roster-order.cjs` prints Run 5's draws 361 and 375-383 in draw-record order (WR-01, and the WR-02 frames).
  - `bars-edge.cjs` exercises `controlClick` for a corner target, a target partly under a bar, an RTL bar, a plain clip and an inner horizontal bar under the outer vertical bar.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build and no Tier 1 `dotnet test`. The 07-31-SUMMARY round-6 claims (strict build, basic.pure, the headless groups, Tier 1 39/39) were not re-executed.
- **Godot behaviour.** The following were reasoned from the engine source, not measured in 4.7.2: Godot's hit order for ScrollContainer bars, the names of its internal children, the synchronous focus move, and the exact-match rule for the `ui_focus_*` actions. Earlier rendered runs paging `_h_scroll`/`_v_scroll` support the names.
- **WR-01 assumptions.** WR-01 rests on two things: Run 5's draw order and positions, and the current `FoundationDrawObserver` traversal. If the roster ever fits above y 640, `rosterScroll` returns `{fits: true}` and the defect does not show. It does not fit in this case's state.
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-04T13:47:58Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 17 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 1, total 2, necessity 0, matching its `repair17R-WR-01` and `repair17R-IN-01` headings. The body above is verbatim.
- Reviewed revision f794299a75cbf04dbb74d947552a29010bdc171a, base f9fe041252d4dd7a25f10d40377fbb12e775b824, 9 files.
- Adjudication copied into the repair round 16 table: repair16R-WR-01, repair16R-WR-02, repair16R-IN-01 and repair16R-IN-02 read "Accepted in round" repair-17.
- Both new findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 7. A fresh round (repair-18) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair17R-WR-01 | P2 | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 1c28093 | `rosterScroll` takes the rows by rect top (`rosterOrder`, tree order in the RosterRows VBoxContainer), brings the first row into view and clicks it through `selectRow`, and presses Tab once per remaining row; each press must focus the next row in tree order (`CAMP_FOCUS … not the next roster row`) and scroll it until wholly drawn. `RosterScroll_Run5DrawOrder_WalksTheRosterInTreeOrder` runs `rosterScroll` then `tabCycle` on Run 5's draw order; against f794299 five of its seven subtests failed. Same pattern: `bodyScroll` takes the lowest order by rect top (`BodyScroll_ReverseDrawOrder_FocusesTheLowestOrder`). The fixture's clip and scroll timing were corrected in repair round 8 (repair18R-IN-01) | repair-18 |
| repair17R-IN-01 | P3 | Fixed | src/godot-game/tests/verification/Phase07CampInteractionTests.cs | a01bb4f | Comment only: the `TabStep` summary says the rendered `phase07.solo.people` Tab cycle gives engine evidence for the camp window only, and that the site panel has model evidence only. Rebind db167d1 (repositorySha256 4fb2e769f3f8) | repair-18 |

### Repair round 18 request

- Previous revision: f794299a75cbf04dbb74d947552a29010bdc171a (repair-17). Scope: 8 paths, one lane R (src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, src/godot-game/tests/verification/Phase07CampInteractionTests.cs, src/godot-game/tools/gameplay-checks/required-cases.json, src/godot-game/tools/verification/required-cases.json; .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md, 07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md).
- Fixes: 1c28093, a01bb4f; rebind db167d1; record a938d17.
- Checks at db167d1 (07-RENDERED-EVIDENCE "Repair round 7"): the three `--check` modes PASS; strict build `82aa8792-…`; Tier 1 39/39; the ac-08 callers and spans consumers 7/7 `d950a5f2-…`; `gameplay-checks.core.permissions` `a26e11dc-…`; `node --test` phase07-drivers 301/301, phase06-drivers 164/164, game-tests catalog 34/34. No game window.
- Awaiting adjudication (lane R): repair17R-WR-01, repair17R-IN-01.
- Request file: .local/temp/phase07-review/repair-18/request.json (ignored), revision a938d176deaef6b13a7a2cffe796dc01bdcd1a1f.

## 07-31 repair round 18 review

**Status: reviewed (2026-12-04), `issues_found`; the finding and the evidence limit are fixed and were accepted in repair-19 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-17 fixes as `git diff f794299 a938d17` over 8 paths at deep depth. It accepted both (repair17R-WR-01, repair17R-IN-01), found one P3 info (repair18R-IN-01) and recorded an evidence limit on the People header judge, disposed below.

### Repair round 18, lane R (8 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-18/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-18
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T15:07:05Z
depth: deep
revision: a938d176deaef6b13a7a2cffe796dc01bdcd1a1f
base_revision: f794299a75cbf04dbb74d947552a29010bdc171a
files_reviewed: 8
files_reviewed_list:
  - src/godot-game/tests/scenarios/phase07-solo.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - src/godot-game/tests/verification/Phase07CampInteractionTests.cs
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 18, lane R: review of repair round 7 (repair-17 findings)

**Scope.** This review covers `git diff f794299 a938d17` over the eight lane-R paths in `.local/temp/phase07-review/repair-18/request.json`. The commits are 1c28093, a01bb4f and db167d1, plus the record commit a938d17.

I traced these calls out of the changed code:
- `rosterOrder`, `rosterScroll` and `bodyScroll` into `selectRow`, `rowInView`, `tabMove`, `wholeDrawn`/`drawnBox`, `headerRects`/`sameRects`, `focusOf` and `rosterTabLimit`.
- The shared harness pieces those use: `run.after`, `run.committed`, `run.click` and `run.choose`/`control` (phase06-rendered.cjs:185-291).
- The hand-off after the walk: `shot('people-roles')`, then `tabCycle`.
- The game side: `FoundationCampWindow.People` (`DrawPeople`, `ApplyHeader`, `ApplyRoster`, `SurvivorRowControls`), to get the roster's real clip, its focus stops, whether rows persist, and the effect of the hover wiring (`FoundationCampLayout.Hovered`, which only plays a sound). `FoundationSitePanel` sets `SiteBody` `FollowFocus = true`, which `bodyScroll` relies on.

I read Run 5's solo draw record (`.local/runs/game-tests/1936d9e4-…/15cfc42e-…/solo/draws.ndjson`, 1 363 draws) with scratch scripts. No game window was used. The tree was clean at the start and at the end.

## Verdict per repair-17 finding

| Finding | Verdict | Basis |
| --- | --- | --- |
| repair17R-WR-01 (`rosterScroll` took `rows[0]` in draw order and pressed Tab once too often) | **Resolved** | `rosterOrder` sorts the visible `Survivor_` rows by full-rect top. That is tree order: `RosterRows` is a VBoxContainer with 4 px separation, so two rows cannot tie. Rows scrolled out of view keep their full rect in the record. In Run 5 draw 193 they reach −136, and the sort handles negative tops. The walk starts with `selectRow(first)`: a wholly drawn first row is clicked at its drawn centre, and any other first row is Tabbed into view first. The walk then presses Tab `rows.length − 1` times, so it ends on the last row (the controlled survivor). It never reaches `Job_unassigned`. In the real flow the start is the away hunter's row, and reaching `survivor-08` from there takes at most 17 presses, within the 20 stops. With the export-only patch on f794299, 5 of the 7 `RosterScroll_Run5DrawOrder` subtests fail for behavioural reasons. Three of them fail first with `DRIVER_ACK click DRIVER_MOUSE_BOUNDS 264,1068`. `BodyScroll_ReverseDrawOrder` also fails. So the tests catch the old defect, not just a missing export. |
| repair17R-IN-01 (`TabStep` summary overstated) | **Resolved** | The summary now says that the rendered cycle gives engine evidence for the camp window only, and that the site panel has model evidence only. This matches 07-SCENARIOS row 2 and the round-6 and round-7 records. The rebind is consistent (see Rebinds). |

## Checks of the new code (no defect found)

- **Overflow rule.** `rows.every(wholeDrawn)` cannot make a roster that fits count as overflowing. If every row lies inside the clip, `drawn` equals the rect within 0.5 px (Run 5: every row inside 272–624 has an exact drawn box). The roster's v-bar only appears on overflow, and it narrows the rows rather than cutting them. The rule also catches a roster scrolled to its end, which the old `bottom > 640` test read as fitting. A draw with no roster rows returns `fits: true`, as the old code did. `rosterScroll` runs only on the drawn People tab.
- **First-row selection.** Three cases:
  - If `first` is wholly drawn, `rowInView` returns without a key, and the click falls on its drawn centre. For a wholly drawn row, that is also the rect centre.
  - If `first` is cut or out of view, Tab moves forward, wrapping under D-38, until the row is focused and wholly drawn.
  - If `first` is already selected, `committed(Selected === id)` holds at once.

  `ApplyRoster` keeps the row nodes by survivor ID and only moves them. Clicking or Tabbing never rebuilds a row, so its focus is never lost. Run 5 draw 359 shows the clicked row focused.
- **Next-row check per Tab.** `tabMove` accepts the first later draw whose focus differs, and only then is the path compared. So it cannot fail falsely when the scroll comes before, with or after the focus. A row scrolled out of view stays `visible: true` with its `focused` flag (Run 5 draws 193 and 325), so a focus on a row that is still off-screen is not read as "no focus owner". Run 5 draws 180→181, 188→189, 192→193 and 324→325 show the scroll in the same draw as the new focus. `settled` then waits from `moved.drawFrame − 1`, so it accepts that same draw or a later one. Labels and the `Highlight` Panel are not focus stops. The rows' order and groups do not change during the walk, because rows are sorted by name within their role and no role changes. So the snapshot taken before the walk stays valid.
- **"Wholly drawn" against the real clip.** The real clip is 272–624, not 216–624 (IN-01). `wholeDrawn` reads the observed `drawn` box, not a fixed clip, so the code is right for either. `ensure_control_visible` puts a 64 px row flush with the 352 px viewport (Run 5 row tops of exactly 272 and bottoms of exactly 624). The last row can be drawn whole at the maximum scroll (draw 193: `survivor-01` drawn 560–624). The judge's 160–640 band is implied by `wholeDrawn`.
- **Header judge.** `CarriedMoney`'s width depends on its text: 576–721 for 200, 188 and 105, but 576–720 for 113. The deterministic flow reaches `rosterScroll` with 105 (200 − 12 − 5 × 15 − 8), so the judge matches the header shot. This check is unchanged in substance from earlier rounds, so I record it as a limit, not a finding.
- **`bodyScroll`.** The lowest order is now taken by rect top. SiteColumn is a VBoxContainer, so tops cannot tie. `SiteBody` follows focus, so focusing the lowest order scrolls it into view. A body that overflows with no order button now fails with `CAMP_PRECONDITION` instead of a `TypeError`. No rendered run has reached this branch (Run 3: `bodyFits: true`).
- **Hand-off into `tabCycle`.** The walk ends with the focus on the last row and `survivor-08` selected. `shot` only captures a picture. `tabCycle` reads its start and its limit (20) from the newest draw. In the forward cycle, `Job_unassigned` comes right after the start. The fixture checks the stop count and that both directions close.
- **Other copies of the pattern.** In `peopleCase`, every roster click goes through `selectRow`. The other clicks are header, tab or job controls. The job buttons are at fixed `JobTop` rects inside the Detail scroll and were drawn whole in Run 5 (the Detail scroll has no `FollowFocus`, and the body's minimum size does not grow). I found no other "first" taken in draw order in the solo cases:
  - `boxes.at(-1)` at :82 indexes the fixed `tabIds`.
  - `priced[0]` and `others[0]` are guarded by length 1.
  - The other `[0]` reads index model rows or sorted lists.

  In phase07-lan.cjs, the only roster reference is a presence check (:306-308). phase07-inspection.cjs clicks through the session's `controlClick`/reveal, which repair-17 reviewed.

## Info

### repair18R-IN-01: `run5People` does not reproduce Run 5's roster clip or scroll timing, though its comment and the round-7 record say it does (P3)

**File:** `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:1961-1964, 1974`; `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:667` ("the 216–624 roster clip", "the follow one frame after the focus"); `07-31-SUMMARY.md` (1c28093 row, "Run 5's draw order and geometry")

**Issue:** The fixture claims to replay Run 5's geometry, but it differs from the real record in two ways.
1. **Clip top.** The fixture clips rows at y 216, but Run 5's roster clips at 272. `ApplyHeader` places the roster at `ReasonTop + max(48, reason height) + 8`, which is 216 + 48 + 8 = 272 when the reason is one row. It is 291 while the reason is two lines (draw 199 onwards). In Run 5 draws 185-188, `survivor-02` has rect 220–284 but is drawn 272–284. In draws 361–376, `Group_unassigned` at 228–268 is drawn `null`. So the fixture's "scroll 0" is really the roster scrolled by 44 px. Its "at its end" subtest clicks `264,248`, where the real game would click `264,304`.
2. **Scroll timing.** The comment says the roster follows the focus "in the frame after", as a "deferred ensure_control_visible" would. Run 5 shows the new focus and the new scroll in the same draw (180→181, 188→189, 192→193, 324→325).

Neither difference hides a defect in the current code: `rosterScroll` reads the observed `drawn` boxes rather than a fixed clip, and the extra frame of lag only makes the fixture stricter. But a later change that hard-codes a 216 clip, or that depends on the scroll lagging, would pass this test and fail in the real game. The record also reports a Run 5 fact that the record itself contradicts.

**Fix:** Set `clip.top` to 272 and offset the fixture's scroll by 44, so that `Group_unassigned` sits at 228–268 at scroll 0. Then update the click expectations: `264,304` at the end. Alternatively, keep the values but describe them as an approximation. Change the comment and the 07-RENDERED-EVIDENCE row to "Run 5 clips the roster at 272–624 (`ApplyHeader`: reason bottom + 8); the fixture's one-frame follow lag is stricter than Run 5, which draws the new focus and the scroll together". The test file and the records are not ac-08 bound, so no rebind is needed.

## Rebinds

`Phase07CampInteractionTests.cs` hashes to `064dc379…`, which is the new row value. The source set and all six caller pins have moved to `4fb2e769f3f8…`. `git grep` over `src` and `docs` finds no copy of the old `11810db9614d…` or `1b003b07…`. `phase07-solo.cjs` and the driver tests are `outside-validator` with `sha256: null`, so they need no rebind. All three `--check` modes pass.

## Checks actually run (at a938d17, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 301/301 pass.
- The new tests against the old driver: I used a scratch loader (`run-old.cjs`) that compiles `git show f794299:…/phase07-solo.cjs` in place of the current driver, in memory, plus an export-only patch that adds `rosterScroll`, `bodyScroll` and a draw-order `rosterOrder`. The new tests then gave `RosterScroll_Run5DrawOrder` 5 of 7 subtests failing and `BodyScroll_ReverseDrawOrder` failing, with the failure messages quoted above.
- `node src/godot-game/tools/verification/ac08-bindings.cjs --check`: `PASS ac08-bindings a938d176deae rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4fb2e769f3f8…`.
- `node src/godot-game/tools/verification/current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887…`.
- `node src/godot-game/tools/verification/asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- Scratch scripts in the session scratchpad (`scratchpad/r18/`):
  - `rows.cjs` dumps every Run 5 roster draw: row rects, drawn boxes, focus and headings. From it I took the partial and whole row positions and the 272 clip.
  - `header.cjs` lists the distinct rects of the People header and RecruitReason in Run 5.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build and no Tier 1 `dotnet test`. The round-7 claims in 07-31-SUMMARY (strict build, the 7/7 verification cases, permissions, Tier 1 39/39) were not re-executed.
- **Godot behaviour reasoned, not measured in 4.7.2.** These are reasoned or inferred, not measured: how follow-focus places a row (flush with the viewport edge), that labels and Panels are not focus stops, and that Tab order is tree order. Run 5 is consistent with all three.
- **The D-38 game wrap.** The wrap that the "at its end" path and the `rowInView` walk from a job button depend on is not rendered evidence yet. It is the game fix from round 5.
- **The header judge.** It still compares rects that depend on the text with 0.5 px slack. It passes only because the money value at the walk (105) has the same width as the header-shot value (200).
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-04T15:07:05Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 18 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, necessity 0, matching its `repair18R-IN-01` heading. The body above is verbatim.
- Reviewed revision a938d176deaef6b13a7a2cffe796dc01bdcd1a1f, base f794299a75cbf04dbb74d947552a29010bdc171a, 8 files.
- Adjudication copied into the repair round 17 table: repair17R-WR-01 and repair17R-IN-01 read "Accepted in round" repair-18.
- The finding and the header-judge evidence limit are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in 390c6d0. A fresh round (repair-19) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair18R-IN-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md | 390c6d0, bdaf08f | `run5People` reproduces Run 5's roster clip (y 272–624) and scroll timing (default scroll 44, end 520; the roster follows the focus in the same draw by default, and a `lag: 1` subtest keeps the one-frame follow covered from both starts). Against f794299, 6 of the 8 subtests and `BodyScroll_ReverseDrawOrder` fail for behavioural reasons. The round-7 record states the correction | repair-19 |
| repair-18 evidence limit (header judge) | none (not a finding) | Fixed | src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md | 390c6d0, bdaf08f | `headerKept` replaces the exact-rect `sameRects` in the recruit loop and the roster walk: every control keeps its top and bottom, the first its left, each later one the same gap after the one before, and a control whose text is unchanged keeps its width. `PeopleHeader_TextSizedControls_KeepTheirLayout` passes Run 5's 113, 0 and draw-1 135 layouts and fails the faults; on a938d17's `sameRects` the 113 walk fails with `header rect unchanged while scrolling` | repair-19 |

### Repair round 19 request

- Previous revision: a938d176deaef6b13a7a2cffe796dc01bdcd1a1f (repair-18). Scope: 5 paths, one lane R (src/godot-game/tests/scenarios/phase07-solo.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md, 07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md).
- Fixes: 390c6d0; record bdaf08f. No rebind (the driver files are `outside-validator`).
- Checks at 390c6d0 (07-RENDERED-EVIDENCE "Repair round 8"): `node --test` phase07-drivers 308/308, phase06-drivers with the game-tests catalog 198/198; the three `--check` modes PASS. No C# changed. No game window.
- Awaiting adjudication (lane R): repair18R-IN-01 and the header-judge evidence limit.
- Request file: .local/temp/phase07-review/repair-19/request.json (ignored), revision bdaf08f4facb2fc4a0f06fe53893e15b4bf5c58c.

## 07-31 repair round 19 review

**Status: reviewed (2026-12-04), clean. The repair cycle of 07-31 repair rounds 5 to 8 is closed.** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-18 fixes as `git diff a938d17 bdaf08f` over 5 paths at deep depth. It accepts repair18R-IN-01 and the header-judge evidence limit, checks the round-8 records against Run 5's draw record, and raises no finding (status `clean`). No fix delta remains, so no repair-20 round is requested. The front matter now binds `revision` bdaf08f, the clean reviewed HEAD (merge record below).

### Repair round 19, lane R (5 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-19/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-19
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T15:21:21Z
depth: deep
revision: bdaf08f4facb2fc4a0f06fe53893e15b4bf5c58c
base_revision: a938d176deaef6b13a7a2cffe796dc01bdcd1a1f
files_reviewed: 5
files_reviewed_list:
  - src/godot-game/tests/scenarios/phase07-solo.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
  necessity: 0
status: clean
```

# Phase 7 repair round 19, lane R: review of repair round 8 (repair-18 findings)

**Scope.** This review covers `git diff a938d17 bdaf08f` over the five lane-R paths in `.local/temp/phase07-review/repair-19/request.json`. The commits are 390c6d0 and the record commit bdaf08f.

I traced these calls out of the changed code:
- `headerKept` and `headerRects` into their two callers: the recruit loop in `peopleCase` (:1264) and `rosterScroll`'s `judge` (:1367). I also traced `fixedHeader` back to `peopleHeader` at the header shot (:1142-1154, :1224). That function still requires every header text to equal the camp scope and `clipped === false`.
- The game side: `FoundationCampWindow.ApplyHeader` (People.cs:175-200) and `FoundationCampLayout.Flow` (:68-80). `ApplyHeader` resets each control's width to 0 before `Flow`. `Flow` places the controls left to right from `PeopleLeft`, each at its minimum width, with an 8 px gap. It has no wrap and no right bound.
- `run5People`'s stub: `draw`, `ensureVisible`, `advance`, `moveFocus`, `click` and `tap`. I checked these against `rosterScroll`, `selectRow`/`rowInView`, `tabMove`/`settled` and `tabCycle`.

I read Run 5's solo draw record (`.local/runs/game-tests/1936d9e4-…/15cfc42e-…/solo/draws.ndjson`) with scratch scripts. No game window was used. The tree was clean at the start and at the end.

## Verdict per repair-18 item

| Item | Verdict | Basis |
| --- | --- | --- |
| repair18R-IN-01 (`run5People` clip and scroll timing differed from Run 5) | **Resolved** | See the Run 5 table below. With content positions at scroll 0 and a default scroll of 44, the fixture gives every row rect of draw 375. Its clip is 272–624, and its end scroll of 520 puts `survivor-01` at 560–624. By default the scroll comes in the same draw as the new focus: `moveFocus` sets `follow = lag + 1 = 1`, and `advance` runs `ensureVisible` before it builds that draw. The new `lag: 1` subtest covers the old timing from both starts. The comments and records now describe these values correctly. |
| repair-18 evidence limit (header judge compared text-sized widths exactly) | **Resolved** | `sameRects` is replaced by `headerKept` in both callers. On a938d17's judge, the 113 walk fails with `header rect unchanged while scrolling`. On the new judge it passes. |

### Run 5 against the fixture

| Run 5 fact (draw record) | Fixture |
| --- | --- |
| Draw 179: `Group_unassigned` at 272–312 (scroll 0). Draws 361–376: at 228–268, `drawn: null`. So the clip top is 272 and the scroll is 44. | `clip.top = 272`; rows at content y + 44 → scroll 44 |
| Draws 185–188: `survivor-02` rect 220–284, drawn 272–284 | `top = max(…, clip.top)` |
| Draw 375: `survivor-08` 272–336, `-09` 340–404, `-07` 452–516, `-02` 564–628 (drawn to 624), `-03` 632–696 … `-06` 836–900, `-01` 1 036–1 100 | Row centres 348 … 1 112 minus 44 give exactly these rects (asserted y 1 068 / 596 / 304) |
| `survivor-01` last in content (bottom 1 144 at scroll 0); viewport 352 | `maxScroll = 1 144 − 624 = 520`; the end subtest clicks `264,304` |
| Draw 193: `survivor-01` at 560–624, focused | the end state in the fixture |
| Draws 180→181, 184→185, 188→189, 192→193, 324→325: the new focus and the new scroll appear in the same draw | `lag = 0` default |
| Draw 375 order: `-01, -06, -05, -04, -03, -02, -07, -09, -08` | `[...rows].reverse()` |

In draw 193 the roster itself was at scroll 452 (`Group_unassigned` at −180), because the content then had eight rows. The "as in draw 193" in the comment and the record refers to where `survivor-01` is drawn. It does not refer to the scroll value, and the sentence says no more than that.

## `headerKept`: strictness and false-failure analysis (no defect found)

**What it catches.**
- **Wrap.** `Flow` never wraps. A wrap from any other cause, or a caption that wraps its own text, changes a top or bottom, and the judge fails on it. The test covers this with "moved down" and "shorter".
- **Overlap or reordering.** Each gap is compared with the fixed gap of 8 px, so two controls can neither overlap nor change places. The test covers this with "overlaps the population" and "gap grew".
- **A moved row.** The first control's left edge is fixed at 40, which catches a row that moves as a whole.
- **A zero-width control.** `right <= left` rejects one, for example a caption that turns on ClipText, whose minimum width is 0.
- **A drifted width.** A control whose text is unchanged must keep its width within 0.5 px.

**Why legitimate changes do not fail it.** Run 5 drew every distinct header text and rect at integer edges. Here are all of them:

| Control | Texts and rects in Run 5 |
| --- | --- |
| Money | 200, 188, 173, 158, 143 and 128 at 576–721; 113 at 576–720; 105 at 576–721; 0 at 576–699 and 587–710 |
| Fireside | "7 / 8" through "2 / 8" at 282–398; "7 / 12" and "7 / 16" at 282–409 |
| Population | 406–568, or 417–579 after the wider fireside |
| `RecruitButton` | "Buy recruit · 12 money" at 40–274, both enabled and disabled |

So the gaps stay exactly 8 and the tops stay 160–208. The same text always draws at the same width, so rounding cannot cause a false failure under the 0.5 px slack. `ApplyHeader` changes only `Modulate` for a fireside above its limit, so that state does not change any size.

The header is not an HBox and has no right-aligned or expanding control: `Flow` anchors it on the left. The left and gap rules therefore model the real layout.

**How the text is recorded.** `headerRects` reads `text` from each draw-record entry. That is the Label's text, or the Button's text for `RecruitButton`, and it is the same field `peopleHeader` compares with the camp-scope copy. Adding `text` to `fixedHeader` also changes the `header` value in the report. I found no reader of that field: nothing in `src` or `docs` other than `run.finish` consumes it.

**Limit (not a finding).** The money, fireside and population texts at the walk and after each recruit always differ from the header shot's. In practice, then, `headerKept` checks the width of `RecruitButton` only. A caption may grow without bound, and no right bound or `clipped` check applies after the header shot.

I found no concrete failure that this lets through:
- In the deterministic flow the row ends at about 721. The UI-SPEC header frame ends at 1 240, so overflowing it would take about 500 px of extra text.
- A clipping caption is either cut at the header shot, where `peopleHeader` requires `clipped === false`, or drawn 0 px wide, which `right <= left` rejects.

Checking "Text never clips" (UI-SPEC :230) on every judged draw would need a `clipped === false` check added to `headerKept`. That is optional hardening, not a defect.

## Records

- **07-RENDERED-EVIDENCE, round 8:** every Run 5 number checks out against the draw record. The test inventory matches the five subtests of `PeopleHeader_TextSizedControls_KeepTheirLayout` and the eight subtests of `RosterScroll_Run5DrawOrder`. I reproduced the f794299 counterfactual with the scratch loader: 6 of the 8 subtests fail, four of them with `DRIVER_ACK click DRIVER_MOUSE_BOUNDS 264,1068`, plus the tree-order subtest and the "at its end" subtest; `BodyScroll_ReverseDrawOrder` also fails. The a938d17 counterfactual gives the quoted `header rect unchanged while scrolling`. The scan claims match the code: `sameHeader` compares only the fixed tab and Close camp captions, and `stashLayout` reads only the NearbyTarget's left and top and the caption's left, top and right bound.
- **The round-7 row (1c28093)** now says that the original fixture used 216–624 with a one-frame lag, and that round 8 corrects it. That is accurate.
- **07-SCENARIOS row 2:** the header rule as written matches `headerKept`. "The detail its left" matches `judge`, which already compared only `DetailName`'s left, so the old text, "keep their rects", overstated the check. The assertion message `'detail rect unchanged while scrolling'` still says "rect", but this is cosmetic.
- **07-31-SUMMARY, round-8 block:** it reports 308/308, 198/198 and the three `--check` lines, and says no rebind was needed. All match my runs below. `phase07-solo.cjs` and the driver tests are `outside-validator`, and `repositorySha256` is unchanged.

## Checks actually run (at bdaf08f, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 308/308 pass.
- `node --test` phase06-drivers and game-tests catalog: 198/198 pass.
- `ac08-bindings.cjs --check`: `PASS ac08-bindings bdaf08f4facb rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4fb2e769f3f8…`.
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887…`.
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- Counterfactuals, run in memory with no tracked file changed:
  - `scratchpad/r18/run-old-roster.cjs` against `git show f794299:…/phase07-solo.cjs`: `RosterScroll_Run5DrawOrder` passes 2 of 8 subtests, and `BodyScroll_ReverseDrawOrder` fails.
  - `scratchpad/r18/run-old-header.cjs` against a938d17 (`sameRects` exported as `headerKept`): 4 of the 5 `PeopleHeader_*` subtests fail, including the 113 walk, and all `RosterScroll` subtests pass.
- Run 5 scripts:
  - `scratchpad/r18/rows.cjs` gave the row rects, drawn boxes and focus per draw.
  - `scratchpad/r19/texts.cjs` gave every distinct header text with its rect, disabled flag and clipped flag.
  - `scratchpad/r19/heading.cjs` gave the `Group_unassigned` rect and drawn box at draws 179, 193 and 361–376.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build and no Tier 1 run. No C# changed in this round.
- `headerKept` has not yet been evaluated on a rendered run. The analysis above rests on Run 5's recorded rects, which come from a938d17-era code with the same `ApplyHeader`/`Flow`.
- No tracked file was edited. Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-04T15:21:21Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 19 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: clean`, findings critical 0, warning 0, info 0, total 0, necessity 0, and it has no `repair19R-` heading. The body above is verbatim.
- Reviewed revision bdaf08f4facb2fc4a0f06fe53893e15b4bf5c58c, base a938d176deaef6b13a7a2cffe796dc01bdcd1a1f, 5 files.
- Adjudication copied into the repair round 18 table: repair18R-IN-01 and the header-judge evidence limit read "Accepted in round" repair-19.
- No new disposition. Every repair-round finding (repair1R-IN-01 to repair18R-IN-01) now reads "Accepted in round", so the 07-31 repair cycle of repair rounds 5 to 8 closed clean at the reviewed HEAD bdaf08f. Task 2 of 07-31 resumes with the focused rendered rerun against Run 5's report.
- Front matter (07-31 Task 2): `revision` 4722cde → bdaf08f (`previous_revision` 54f1965 kept), `rounds` 20 → 24, `repair_rounds` 15 → 19, `repair_range` 58d9439..bdaf08f, `repair_reviewed` 2026-12-04, `files_reviewed` 189 unchanged (every code path of the repair-16 to repair-19 lanes is already listed), `findings_repair_rounds` P2 6, P3 30, total 36, open 0 (repair-16: one P2 and three P3; repair-17: one P2 and one P3; repair-18: one P3; repair-19: none). The code paths of the repair-16 to repair-18 lanes equal `git diff --name-only 4722cde..bdaf08f` without `.planning/` (10 paths).

## 07-31 repair round 9 (Run 6 failure F57, D-40) and the repair round 20 request

**Status: recorded at the merge of repair-20 to repair-24 (07-31 Task 2, 2026-12-04).** The repair-19 entry above closed repair rounds 5 to 8 clean at bdaf08f and requested no repair-20 round. The focused attempt Run 6 (`5e2d7510-a61e-4ce6-b6c5-d743b12bfeff`, revision e3120ac) then passed `phase07.solo.people` (F55, with D-38's engine evidence for the camp window) and failed both UIH reach rows, `asset-pipeline.UIH.UI-FORMS-CONTROLS.overflow` and `long-text`, on F57 (`INSPECTION_SCROLL_END …/LibraryScroll/_h_scroll no track beyond the handle: value=871 page=409 max=1280 direction=1`); 07-RENDERED-EVIDENCE records it. The creator decided D-40 (fix the test now: the reach rows scroll the Settings form with the mouse wheel; a hub layout fix to backlog Phase 999.3), recorded in 07-CONTEXT. After the repair-21 review measured the hub headless, the creator decided D-41 (F57 was a driver geometry error; 999.3's hub layout content is withdrawn and the item rescoped to the shared click geometry). Repair rounds 9 to 13 recorded their requests and fixes in 07-RENDERED-EVIDENCE and 07-31-SUMMARY only; this entry and the five review entries below bring them into the ledger. The front matter binding moves only with the clean repair-24 review (merge record at the end).

### Repair round 20 request

- Previous revision: 9c906756066bc7de6114506e37c17985dc68c6e0 (the Run 6 record; only `.planning/` differs from the reviewed bdaf08f). Scope: 9 paths, one lane R (the 3 code paths of `git diff --name-only 9c90675..df4b4da` without `.planning/`: src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-inspection.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; and .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/ROADMAP.md, .planning/phases/999.3-hub-settings-scrollbar-reachable/.gitkeep, 07-SCENARIOS.md, 07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md).
- Fixes: 3d0af33 (F57, driver, D-40: `wheelForm` and the session's `wheel`/`wheelReveal`, the `PHASE5_PHYSICAL_INPUT` wheel actions, the failure geometry record and the Run 6 replay tests), 4fde106 (the replay's reach-step subtests report their wheel inputs and end state). Records: d1419d5 (D-40, backlog 999.3), df4b4da (round 9).
- Checks at 4fde106 (07-RENDERED-EVIDENCE "Repair round 9"): the three `--check` modes PASS with values unchanged from Run 6's launch (ac08 `repositorySha256=4fb2e769f3f8…`, current-replay `sourceInputsSha256 eb90a4c85887…`, asset-bindings 423/180), so no rebind; `node --test` phase07-drivers 322/322 and phase06-drivers 164/164, and with the asset-pipeline, lan-checks and game-tests suites 555/555. No C# changed, so the strict build, Tier 1 and the verification cases were not rerun. No game window.
- Request file: .local/temp/phase07-review/repair-20/request.json (ignored), revision df4b4daef1290d3d29b80dfcc4d46d601842f0aa.

## 07-31 repair round 20 review

**Status: reviewed (2026-12-04), `issues_found`; both findings are fixed and were accepted in repair-21 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed repair round 9 as `git diff 9c90675 df4b4da` over 9 paths at deep depth. It raised one critical issue (repair20R-CR-01, P1) and one warning (repair20R-WR-01, P2), disposed below.

### Repair round 20, lane R (9 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-20/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-20
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T16:27:30Z
depth: deep
revision: df4b4daef1290d3d29b80dfcc4d46d601842f0aa
base_revision: 9c906756066bc7de6114506e37c17985dc68c6e0
files_reviewed: 9
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-inspection.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/ROADMAP.md
  - .planning/phases/999.3-hub-settings-scrollbar-reachable/.gitkeep
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 1
  warning: 1
  info: 0
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 20, lane R: review of repair round 9 (F57, D-40)

**Scope.** This review covers `git diff 9c90675 df4b4da` over the nine lane-R paths in `.local/temp/phase07-review/repair-20/request.json`. The commits are d1419d5, 3d0af33 and 4fde106, plus the record commit df4b4da.

I traced these calls out of the changed code:
- `wheelForm` (phase07-inspection.cjs) into `driver.wheel`, then into the session's `wheel` (scenarios.cjs :1397), `wheelReveal`, `geometry.layout`, `wheelLayout`/`layoutChecks`, `wheelPoint`/`shownBand`/`uncoveredClips`, the pan path through `controlClick`, and `act`. From `act` I followed the input into `ownedInput` (gameplay-checks/rendered.cjs:78), the `PHASE5_PHYSICAL_INPUT` wrapper and `windows-input.ps1`, and checked the acknowledgement test.
- `revealFailure`/`revealGeometry` for both `click` and `wheel`, `REVEAL_FAILURE`, `writeExclusive`, and how the observed message is truncated later (scenarios.cjs :1936, :2007; game-tests/check.cjs:146).
- `native.snapshot` and `nativeTargets`/`nativeValues`: a missing node or a missing property reads `null`.
- The game side: `InspectionShell.Attach`/`Layout`, `Inspection.tscn`, `IdentityKit.ResourceView.Open`/`Build`/`BuildUi`, `SessionLayouts.ProjectSettings`/`Endpoint`/`SettingsFields`/`Bindings`/`Diagnostics`/`Label`/`Action`, `InspectionTheme.tres`, and `content/ui/settings-errors.json`.

No game window was opened, and no tracked file was edited. The tree was clean at df4b4da at the start and at the end.

## Critical Issues

### repair20R-CR-01: `wheelLayout` requires a `size` for every path segment, but four of the hub's ancestors are Node2D, so the first layout read throws `INSPECTION_LAYOUT_GEOMETRY /root/Inspection` (P1)

**File:** `src/godot-game/tools/asset-pipeline/scenarios.cjs:1764-1776` (`wheelLayout`), together with `layoutChecks` at :1752. The test that hides it is `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:3111-3114` (`run6Scene` ancestors).

**Issue.** `wheelLayout` walks every segment of the target path from `/root/Inspection` down. For each one it calls `e.need(position && size, 'INSPECTION_LAYOUT_GEOMETRY', segment)`. The hub path `/root/Inspection/Shell/Workspace/Preview/Surface/Current/ResourcePreview/Art/LibraryScroll/…` contains four Node2D nodes:
- `/root/Inspection`: `[node name="Inspection" type="Node2D"]` in `Inspection.tscn`, and `InspectionShell(Node2D root, …)`.
- `…/Surface/Current`: `new Node2D { Name = "Current" }` in `InspectionShell.cs:50`.
- `…/ResourcePreview`: `new Node2D { Name = "ResourcePreview", … }` in `IdentityKit.cs:451`.
- `…/ResourcePreview/Art`: `new Node2D { Name = "Art", … }` in `IdentityKit.cs:597`.

A Node2D has `position` and `scale` but no `size` property. `nativeValues` returns `null` for a property the inspected object lacks, so `size` is null for these segments. The loop processes the outermost segment first. The first `geometry.layout(node, over)` call in `wheelReveal` therefore throws `INSPECTION_LAYOUT_GEOMETRY /root/Inspection` before any wheel notch is sent.

`revealFailure` then writes a `-reveal-geometry.json` and the step fails. Both D-40 reach rows (`scroll-overflowed-form` and `reach-last-control`) fail this way on every rendered attempt, so F57 is not fixed. The focused rerun against Run 6's report would fail both rows with a new code instead of passing.

The old `controlBounds` path did not have this problem: it reads `global_position` and needs per-ancestor `position` only as a fallback.

**Reproduction (window-free).** `scratchpad/r20/node2d.cjs` feeds `wheelLayout` a `layoutChecks` snapshot. In it, the four Node2D segments report only `position` and `scale`, and every Control reports a size. The output is `THROWS INSPECTION_LAYOUT_GEOMETRY /root/Inspection`. If those four segments are given a size, as `run6Scene` gives them, the same call succeeds.

**Why the tests pass.** `run6Scene` gives every ancestor of the library, Node2D or not, `{position, size: [1280, 720]}` (test :3111-3114). The "real hub paths" therefore carry an invented `size`, and all 13 `WheelReveal_Run6Scene` subtests run a layout the live game can never return. 07-RENDERED-EVIDENCE ("Layout read", :791) and 07-31-SUMMARY ("The layout is read in one snapshot per action, with Control scale applied") describe a read that cannot succeed in the hub.

**Fix.**
1. Compose transforms for non-Control segments. Accept a segment with a `position` (and an optional `scale`) but no `size` as transform-only. Require `size` only for the node itself, for `over`, and for every segment whose `clip_contents` is `true`. For example:
   ```js
   const position=vector(read.get(segment+'#position')), size=vector(read.get(segment+'#size'));
   e.need(position,'INSPECTION_LAYOUT_GEOMETRY',segment);
   // … compose origin and scale as now …
   frames.set(segment,{origin,scale,width:size ? size[0]*scale[0] : null,height:size ? size[1]*scale[1] : null});
   // later: e.need(frames.get(node).width!==null && frames.get(over).width!==null && every clip frame sized, …)
   ```
2. Make `run6Scene` model `/root/Inspection`, `Current`, `ResourcePreview` and `Art` as Node2D (`position` and `scale`, no `size` or `clip_contents`), so that the replay fails on df4b4da.
3. Model `Preview/Surface` as clipping (`InspectionShell.Attach` sets `ClipContents = true`).
4. Correct the "Layout read" text in the records.

## Warnings

### repair20R-WR-01: `INSPECTION_WHEEL_TALL` compares the target with the rows shown now, not the rows the outer scrolls can show, and the replay scene's form geometry hides how close the real overflow target is to that limit (P2)

**File:** `src/godot-game/tools/asset-pipeline/scenarios.cjs:1847-1853` (`wheelReveal`, the TALL test against `shownBand(layout.clips, layout.bars)` of the current layout). The scene is `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:3098` (Viewport at Frame y 0) and :3108 (`Diagnostic6` 64 px high). The record is `07-RENDERED-EVIDENCE.md:769` ("the target is taller than the shown rows"), and 07-SCENARIOS says "a target that cannot be shown".

**Issue.** TALL is thrown on the first iteration in which the target is not whole and `target.height > band.bottom - band.top`. `band` is the intersection of the clips as they stand at that moment.

At the start of the step the library is unscrolled. The form's LocalScroll then starts below the Settings Frame's `Selectors` row (OptionButtons with a 48 px minimum height) and its `Endpoint` Label (32 px minimum). Both sit above the Viewport in the Frame VBox (`SessionLayouts.ProjectSettings`). So the shown rows are only about 396–572 (≈176 px) or 412–572 (≈160 px). Once the Viewport and library scrolls have moved, the band is the library's 300–572 (272 px).

A target whose height lies between the start band and the attainable band can be shown whole, yet it fails at once with `INSPECTION_WHEEL_TALL` and no input. This contradicts the documented meaning ("cannot be shown"). The overflow target makes this concrete:
- `Diagnostic6` of `forms.overflow` is a 992-character WordSmart Label with 250-character unbroken tokens. At the theme's 16 px LiberationSans (`InspectionTheme.tres:177`), about 7.5 px per character, in a content column of about 1 240 px, it wraps to about 7 lines.
- With the 18 px line height and the default 3 px line spacing, that is about 125–145 px before the Canvas zoom.
- That leaves about 15–50 px of margin against the start band. Nothing measured it: Run 6 recorded no rects, and the scene models the label as 64 px with the Viewport at Frame y 0.

`scratchpad/r20/layoutfit.cjs` reruns the replay scene with the Viewport moved down by the Selectors and Endpoint rows (88 or 104 px). A `Diagnostic6` of 170–200 px then fails `INSPECTION_WHEEL_TALL shown rows 396-572` or `412-572` with 0 actions. The same target passes with the Viewport at y 0, as the committed scene places it.

So the judge rejects targets it could reveal. The only test geometry for the real overflow row is about 2× too short and starts about 90 px too high. A slightly taller wrap (font fallback for `é`/`Ā`, a narrower content column, or a larger zoom) would fail the rendered row with a misleading code.

**Fix.**
- Judge TALL against the rows that can be reached: the uncovered clip of the outermost scroll container that can still move, intersected with the client. Alternatively, raise TALL only after a stall, once the outer scrolls are at their ends. Keep the immediate failure for a target taller than the outermost clip.
- In `run6Scene`, place the Viewport below the Selectors and Endpoint rows, and give `Diagnostic6` a multi-line height. Add a subtest for a target taller than the start band but shorter than the library view.

## Checks of the remaining changes (no defect found)

- **Wheel input.** The non-wheel branch of `PHASE5_PHYSICAL_INPUT` passes the action unchanged, and `windows-input.ps1` is byte-identical (`git diff --stat` over `gameplay-checks/` is empty), so the gameplay-checks and other hub inputs are unaffected.
  - For a wheel action, the wrapper runs the script's `move`, which sets the foreground and checks it, then maps and places the cursor. It requires `action === 'move'` and `focused`. It then sends `mouse_event(0x0800, 0, 0, ±120, 0)` 1–5 times, 40 ms apart, under the same per-monitor-v2 thread context that `move` used for `SetCursorPos`.
  - The acknowledgement keeps the pid, window, width and height from `move` and sets `action` to the wheel action, so the session's `RENDERED_INPUT_ACK` test (pid, focused, action, 1280×720) holds.
  - `WM_MOUSEWHEEL` goes to the foreground Godot window, which takes the position from the cursor's screen coordinates.
  - `ownedInput` holds nothing for a wheel action.
  - The non-DPI path refuses the wheel (`INSPECTION_WHEEL_INPUT`) before `windows-input.ps1`'s ValidateSet could reject it.
- **Which container scrolls.** The Settings "Viewport" is a `ScrollContainer` named `Viewport`, not a SubViewport, so no viewport input forwarding is involved. Under the wheel point the hit control is a Label (mouse filter Ignore), a Container (Pass) or a Button. Buttons do not take the wheel, and with the default `force_pass_scroll_events` the event climbs through `Canvas` (Stop), `Extent` and the `Settings` panel. So the order LocalScroll → Viewport → LibraryScroll holds.
- **The wheel point and side effects.** The `Preferences` GridContainer's captions carry `ExpandFill` and the value controls do not, so column 0 takes the width and the sliders, OptionButtons and CheckButton sit at the far right. `Bindings` holds only Labels and a Button. With the library unscrolled horizontally, as each case starts from a freshly opened resource, the point 24 px inside the form's left edge lies on captions, Labels or full-width Buttons. No setting can change.
- **Notch count, stall, oscillation and REQUIRED.** I swept the replay scene over Extent 730–1 030, a LocalScroll view of 300–1 014, content view+60 to 1 800 and Canvas scale 0.5–1, keeping the geometry consistent (`scratchpad/r20/variants.cjs`). There was no stall, no oscillation and no REQUIRED. The 20 "NOT-WHOLE" results are a float artefact of the scene's own judge at scale 0.7 (target bottom 557.6 against a clip bottom of 557.5999…). The driver's 0.5 px slack is correct there.
- **The pan path** uses the library's own `_h_scroll` through `controlClick` with its Range (the F56 handle rule). It only runs once the target's height is whole.
- **Coordinate composition**, Controls only: `origin += parentScale × position`, with each size scaled by the accumulated scale, is right for zero pivots. The 0.5 subtest's `over` (859, 304, 622 × 507) matches.
- **Failure geometry.** It is written only when the message matches `REVEAL_FAILURE`, to `<run>/<case>-<step>-reveal-geometry.json` under the run directory (`.local/runs/…`), with `writeExclusive`. A write failure is reported in the message and does not replace the original error. For other `click` callers only the message changes. Downstream text is cut at 4 096 characters, and the brief excerpt at 1 200.
- **Proof that the steps still hold.** The steps still require `scroll_vertical > 0`, the target present, and for `overflow` the selected sample. `settle` requires a transition. "Shown whole" is height-whole inside every clip minus its bars, with ≥ min(w/2, 16) px of width.
- **Counterfactual.** I extracted 9c90675's tools and tests to `scratchpad/r20/old` and ran the new test file there. Both reach-step subtests fail with exactly `INSPECTION_SCROLL_END …/LibraryScroll/_h_scroll no track beyond the handle: value=871 page=409 max=1280 direction=1`. My partial extraction adds unrelated catalog failures, so I did not reproduce the total of 16.
- **Documents.**
  - D-40 matches the implementation, apart from CR-01.
  - ROADMAP 999.3 follows the 999.1 convention (Goal/Scope/Requirements/Plans and a phase folder). 999.2 has no folder. Its claims about `IdentityKit` (a 1280×720 minimum Surface) and `ProjectSettings` (`Size = _root.Size`) are accurate.
  - 07-SCENARIOS and 04-SCENARIOS are consistent: the 04 procedure is unchanged ("physical keyboard or mouse").
  - The 07-31-SUMMARY and 07-RENDERED-EVIDENCE limits honestly state that the form geometry is assumed. The "Layout read" claim is wrong only as CR-01 shows.
- **Bindings.** The three `--check` modes pass with the values unchanged from Run 6's launch, so not rebinding was correct.

## Checks actually run (at df4b4da, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 322/322 pass.
- `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs`: 164/164 pass.
- `ac08-bindings.cjs --check`: `PASS ac08-bindings df4b4daef129 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4fb2e769f3f8…`.
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887…`.
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- Scratch scripts in `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r20\`:
  - `node2d.cjs`: CR-01.
  - `variants.cjs` and `debug1.cjs`: the geometry sweep.
  - `layoutfit.cjs`: WR-01.
  - `old/`: the 9c90675 counterfactual.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build and no Tier 1 run. No C# changed.
- The Godot 4.7.2 wheel routing (innermost ScrollContainer first, then passing outward when it is at its end) and `WM_MOUSEWHEEL` handling are taken from engine knowledge, not from a rendered observation. The wheel path has no rendered evidence.
- The Diagnostic6 height in WR-01 is an estimate from font metrics. The real Canvas zoom depends on `Endpoint`'s `available` at projection time, which I could not determine without a run.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-04T16:27:30Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_
### Repair round 20 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 1, warning 1, info 0, total 2, necessity 0, matching its `repair20R-CR-01` and `repair20R-WR-01` headings. The body above is verbatim.
- Reviewed revision df4b4daef1290d3d29b80dfcc4d46d601842f0aa, base 9c906756066bc7de6114506e37c17985dc68c6e0, 9 files.
- Both findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 10. A fresh round (repair-21) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair20R-CR-01 | P1 | Fixed | src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 8a51a8b | `wheelLayout` composes each path segment as a CanvasItem transform (`layoutFrame`); only the node, `over`, the `clip_contents` segments and the shown bars need a size, and Node2D segments compose by transform only. Unmodelled properties fail closed (`INSPECTION_LAYOUT_TRANSFORM`, `INSPECTION_LAYOUT_HIDDEN`, `INSPECTION_LAYOUT_ROTATION`). `WheelLayout_Node2DAncestors_ComposeTheirTransform` (3 subtests) accepts the hub path measured headless (Diagnostic6 at (868.511, 2 392.978), 1 026.844 × 137.644, to 0.001 px), composes a scaled and rotated Node2D chain, and fails nine changes with their own codes. The `run6Scene` replay is rebuilt from the measured hub (the four Node2D ancestors, the 0.8444 Canvas zoom, the Viewport's hidden bars). Against df4b4da's driver: 21 failures, each at the first layout read with `INSPECTION_LAYOUT_GEOMETRY /root/Inspection` or on the missing `reachableRows` | repair-21 |
| repair20R-WR-01 | P2 | Fixed | src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 8a51a8b | `reachableRows` gives the most rows the clips can ever show together, and `INSPECTION_WHEEL_TALL` fires only for a target taller than that (message: height, reachable rows, rows shown now); the pan path requires the pan container's horizontal bar to be shown. `WheelReveal_TallTarget_JudgedAgainstTheReachableRows` (6 subtests): 163 px shown and 274 px reachable at the start; a 170, 190 or 200 px last diagnostic passes with wheel notches only; 290 px fails with `INSPECTION_WHEEL_TALL … height 290 reachable rows 274 shown rows 413-576` before any input. With df4b4da's TALL judgment the 170 to 200 px subtests fail | repair-21 |

Notes on the dispositions:

- **Measured geometry.** The replay numbers come from a headless probe of the real compiled hub at 1 280 × 720 (no window), kept until phase end in `.local/temp/phase07-review/repair-21/headless/` (07-RENDERED-EVIDENCE "Repair round 10", "The hub geometry, measured headless"). The probe showed that the Settings Viewport shows no scrollbar in the reach rows' Fit-to-window state, which led to D-41 in repair round 11.
- **Bindings.** No hashed input moved; at 8a51a8b the three `--check` modes pass with values unchanged.

### Repair round 21 request

- Previous revision: df4b4daef1290d3d29b80dfcc4d46d601842f0aa (repair-20). Scope: 6 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-inspection.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md, 07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md), with the headless probe in `.local/temp/phase07-review/repair-21/headless/` as required reading.
- Fix: 8a51a8b; record bd4efa8.
- Checks at 8a51a8b (07-RENDERED-EVIDENCE "Repair round 10"): the three `--check` modes PASS with values unchanged (no rebind); `node --test` phase07-drivers 333/333, phase06-drivers 164/164, and the asset-pipeline, lan-checks and game-tests suites 69/69. No C# changed, so the strict build, Tier 1 and the verification cases were not rerun. The probe's `dotnet build` is the hub case's Debug build into ignored output; no game window.
- Awaiting adjudication (lane R): repair20R-CR-01, repair20R-WR-01.
- Request file: .local/temp/phase07-review/repair-21/request.json (ignored), revision bd4efa8235c5b42e91d9d7f1e91152090d2cf410.

## 07-31 repair round 21 review

**Status: reviewed (2026-12-04), `issues_found`; the warning is fixed and the info is tracked as backlog 999.3, both accepted in repair-22 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-20 fixes as `git diff df4b4da bd4efa8` over 6 paths at deep depth, with the headless probe. It resolved both (repair20R-CR-01, repair20R-WR-01), confirmed that F57 was a driver geometry error, and raised one warning (repair21R-WR-01, P3) and one info (repair21R-IN-01, P3), disposed below.

### Repair round 21, lane R (6 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-21/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-21
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T17:04:24Z
depth: deep
revision: bd4efa8235c5b42e91d9d7f1e91152090d2cf410
base_revision: df4b4daef1290d3d29b80dfcc4d46d601842f0aa
files_reviewed: 6
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-inspection.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 1
  info: 1
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 21, lane R: review of repair round 10 (repair20R-CR-01, repair20R-WR-01)

**Scope.** This review covers `git diff df4b4da bd4efa8` over the six lane-R paths: commits 8a51a8b (fix) and bd4efa8 (records). It also checks the headless probe in `.local/temp/phase07-review/repair-21/headless/` (`probe.gd`, `run-probe.cjs`, `rerun.cjs`, `show.cjs`, the command records, `geometry-probe.json` and `geometry-probe.txt`).

I traced these calls out of the changed code:
- `wheelReveal` into `geometry.layout`, then `native.snapshot(layoutChecks)`, `nativeTargets`/`nativeValues`, the Variant decoder (`native-observer.cjs` `decode`), `wheelLayout`/`layoutFrame`/`layoutRect`, `shownBand`, `reachableRows`/`uncoveredClips`, `wheelPoint`, and the pan path through `controlClick`/`clickPoint`/`controlBounds`.
- `revealFailure`/`revealGeometry`, and every caller of `controlBounds`.
- The game side: `SessionLayouts.ProjectSettings`/`Endpoint`/`Selector`/`SettingsFields`, `InspectionShell`, `IdentityKit`, and `CharacterPreview`'s scaled `Art`.

No game window was opened, and no tracked file was edited. The tree was clean at bd4efa8 at the start and at the end.

## Adjudication of the repair-20 findings

- **repair20R-CR-01: resolved.**
  - `layoutFrame` composes every segment from `position`, `rotation` and `scale`. `size` is required only by `layoutRect`, which runs only for the node, `over`, the `clip_contents` segments and the shown bars.
  - I decoded all 73 saved `inspect_objects` packets of Run 6 (`scratchpad/r21/props.cjs`, `counts.cjs`). The real Node2D sends `position`, `scale`, `rotation` = 0, `skew` = 0, `clip_children` = 0, `top_level` = false and `visible` = true. It sends no `size`, `clip_contents`, pivot or `offset_transform_enabled`.
  - Every Control class on the path (Control, Label, Button, OptionButton, LineEdit, ScrollContainer) sends `pivot_offset` (0, 0), `pivot_offset_ratio` (0, 0), `offset_transform_enabled` = false, `clip_children` = 0 and `top_level` = false. Each of these is sent exactly once, so `nativeValues` never returns a false null.
  - No node sends `global_position`.
  - So on the real hub path, `INSPECTION_LAYOUT_TRANSFORM`, `HIDDEN` and `ROTATION` cannot fire falsely. The only scaled segment is the Canvas (0.8444), and its pivots are zero.
  - Counterfactual (`scratchpad/r21/old`, df4b4da's tools with the new test file): 21 failures, matching the record.
- **repair20R-WR-01: resolved.**
  - `reachableRows` bounds a clip that an outer shown vertical bar can move only by its own height. It bounds the others by the band they leave together with the client. On the measured hub this gives 274, and the shown band at the start is 412.756–576 (163.2 px).
  - The measured `Diagnostic6` is 137.6 px drawn. That is below even the start band, so the review's concrete scenario (a 170–200 px wrap) does not occur in the measured hub. The new rule is still correct, and the 170/190/200 px subtests prove it.

## Warnings

### repair21R-WR-01: The disproven F57 premise is still stated as fact in the D-40 code comment this round edited, and the Run 6 F57 row has no correction marker (P3)

**File:**
- `src/godot-game/tools/asset-pipeline/scenarios.cjs:1731-1733`;
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:727` (Run 6 F57 row) and :696.

**Issue.** Repair round 10 measured that the Settings Viewport has no scrollbar in the reach rows' state, and the round-10 section says so (:973-979). The comment block that the round edited still opens with the old reading as fact:

> At the library scroll's end the Settings Viewport's vertical bar lies under the library's own bar (or past the surface the library scrolls), so no click can page it

Three lines later the same comment says that the Viewport "shows no scrollbar".

The Run 6 F57 row also still says the following, with no *Correction* pointer:
- "The repair-16 fix then refused to click the Settings Viewport's vertical bar"
- "Run 6 settles it: no click through the library can page the Viewport vertically"
- "a mouse cannot reach the Viewport's vertical bar in the hub as built"

Repair round 10 did add such a pointer to the round-9 "Layout read" text. The step's target was in fact `LocalScroll/_v_scroll` (9c90675 `pageForm`), not the Viewport's bar.

**Failure scenario.** A reader who starts from the F57 row (which D-40 and ROADMAP 999.3 cite as their evidence) or from the wheel driver's header comment is told a mechanism that the measurement disproves. ROADMAP 999.3 (a hub layout change in game code) can then be promoted on that evidence without the reader reaching the round-10 section.

**Fix.**
1. Rewrite the first sentence of the scenarios.cjs comment to the measured cause. For example: "The former track click on the form's LocalScroll bar was placed by `controlBounds` without the Canvas zoom (x 1 216–1 248 instead of the drawn 1 024–1 051) and stopped at the library's horizontal end (Run 6 F57)".
2. Append to the Run 6 F57 row (and :696) a *Correction (repair round 10)* line pointing to "A measured finding for the creator about F57 and backlog 999.3".
3. Leave D-40 and 999.3 to the creator, as the record already asks. See verdict (a).

## Info

### repair21R-IN-01: `controlBounds` still ignores every ancestor scale and rotation (the Canvas zoom included); no live rendered click is affected today (P3)

**File:** `src/godot-game/tools/asset-pipeline/scenarios.cjs:1271-1285`.

**Issue.** `controlBounds` returns `global_position` when sent, and the debugger never sends it. Otherwise it returns the sum of the ancestors' `position` with the node's unscaled `size`. Every caller inherits this:
- `controlClick`/`clickPoint`, which serves every `driver.click` in phase06-inspection.cjs and phase07-inspection.cjs;
- `revealNested`;
- `clippingRects`;
- `ancestorBars`;
- `revealGeometry`;
- `wheelReveal`'s pan click.

**Affected today.** I checked the current click targets:
- Phase 7: Category, Search, Resources, State, Details and `LibraryScroll/_h_scroll`.
- Phase 6: Character/Controls/Slots/*, `characterScroll/_v_scroll`, ResourcePreview/Controls/Step, Inventory/Scroll/_v_scroll, Toolbar/Recheck and Details.

None of them lies under a non-unit-scale ancestor:
- The probe measured scale 1 on `/root/Inspection`, `Current`, `ResourcePreview` and `Art`.
- `CharacterPreview` zooms its `Art`, which is a sibling of `Controls`.

The only live effect is that `revealGeometry` writes unscaled rects for wheel targets under the Canvas. That record is documented as such, and `wheelFailure`'s message carries the correct rects.

**Latent failure.** Any future `driver.click` or `scroll` reveal of a node under `Settings/Frame/Viewport/Extent/Canvas`, a zoomed `Art`, or the `WorldPreview` content would be misplaced by the zoom, silently. That is exactly how F57 arose.

**Fix (suggested).** Build `controlBounds` on `layoutChecks`/`layoutFrame`/`layoutRect`. At least fail closed (`HUB_SMOKE_CONTROL_GEOMETRY`) when any ancestor's `scale` or `rotation` is not the identity.

## Verdicts requested by the round

**Measured geometry: real.**
- `probe.gd` loads the real compiled hub. The command records show `dotnet build` of KingdomZombies.csproj, import, then `--headless --script res://probe.gd --resolution 1280x720`, all with exit 0 on the pinned Godot 4.7.2.
- It opens UI-27 (`forms.overflow`, surface `diagnostics`) and UI-25 (`forms.long-text`, surface `settings`) with category UI, the search text, the matching resource row and the State option. These are the recipe's resources and samples (`surfaceResources`, `settings-errors.json`). Neither sample is first on its surface, so the recipe's `leaveFirst` step does not apply to them.
- It drives these by setting values and emitting signals, not by input. The resulting Settings panel is rebuilt either way, so the state is the same.
- `listed()` filters `get_property_list()` by `PROPERTY_USAGE_EDITOR | PROPERTY_USAGE_CATEGORY`, as `SceneDebuggerObject` does. Run 6's real packets confirm the same property sets (see the repair20R-CR-01 adjudication).
- Every figure `run6Scene` cites matches `geometry-probe.json`:
  - Viewport at Frame y 96, (855, 406), 1 248 × 608, both bars hidden (Range 0–608, page 608);
  - Canvas meta zoom 0.844444;
  - Diagnostic6 1 216 × 163, 7 lines, drawn 137.644;
  - shown band 412.756–576 (163 px) and 274 px reachable;
  - LocalScroll +88 per notch to 1 972 (overflow) and 1 138 (long-text), then the library +34.25 (truncated: 34, 68, 102, 137, …) to 446.
- The new subtest asserts the probe's client rects to 0.001 px.
- I recomputed the whole condition from the probe trace. Diagnostic6 is first whole at notch 32 (library 308, top 419.7, bottom 557.4 within 302–576). Return is first whole at notch 26 (library 445, bottom 562.244 against the LocalScroll clip bottom 562.245).

**`wheelLayout` composition: correct.**
- Origin = parent origin + parent basis · position.
- Basis = parent basis · [cos·sx, −sin·sy; sin·sx, cos·sy], which is Godot's `Transform2D(rotation, scale)` with zero skew.
- A pivot is ignored only under identity rotation and scale, where it cancels.
- `size` is required only where a rect is needed.
- None of the fail-closed codes can fire on the real path (see the repair20R-CR-01 adjudication).
- Negative scale fails `ROTATION`, which is correct: fail closed.

**`reachableRows` and the TALL rule.**
- The rule is correct and errs only toward over-estimating, so it never raises a false TALL.
- It ignores the outer scroll's range. A target that the range cannot bring into view fails `STALLED` or `OSCILLATION` instead of `TALL`. My sweep (`scratchpad/r21/midform.cjs`) shows this:
  - long-text at a synthetic zoom ≥ 0.9 gives STALLED;
  - a 270 px drawn target, whose 3.8 px window is finer than a 34.25 px notch, gives OSCILLATION;
  - the mid-form `Preferences` (246.6 px drawn) gives OSCILLATION after 3 reversals, as the limits state.
- This is harmless for both real targets: 137.6 px and 40.5 px, both under even the 163 px start band, at the form's end.
- At the real zoom, Return's bottom at the library end is 561.2, against the 576 limit.
- Both pass from nine start offsets (LocalScroll 0, 500 or 1 972 × library 0, 200 or 446). Overflow also passes for drawn heights up to 236 px, and for zooms 0.5–1.0.

**Wheel step reality.**
- I found no reason for a real `WM_MOUSEWHEEL` to route differently from `root.push_input`. The Window's OS input path ends in the same `Viewport::push_input`, which runs `_input` and then GUI dispatch, as the probe exercised.
- The driver's `move` makes the Godot window foreground and checks it before the notches. The single window then receives the wheel at the cursor's client point, with factor 1 per 120-unit notch, the same as the probe's factor 1.
- `ScrollContainer` scrolls page / 8 · factor and passes the notch only when nothing moved. The hidden-bar Viewport tries its horizontal bar, which has no range, and passes the notch on.
- Under x = 892 (content x ≈ 28), only captions, Labels and full-width Buttons pass, and they forward the wheel (`force_pass_scroll_events`). The probe's 80-notch sweep at that column moved something on every notch until both scrolls ended. The sliders sit at content x 992+ (client 1 706+).
- Tooltip popups are mouse-passthrough.
- The notch counts are safe. REQUIRED counts actions, not notches: the replay needs 8 actions (32 notches) and 6 actions (26 notches) against 40. Even one notch per action would stay under 40.

**F57 reinterpretation: confirmed, within the measured model.**
- The former step was `driver.click(LocalScroll/_v_scroll, {scrollPage: 1, scroll: [Viewport, LibraryScroll]})` (9c90675).
- At the library end (871), the probe puts that bar at client x 1 895.356 − 871 = 1 024.4, 27.0 wide, inside the library view (839–1 248) and clear of the library bar (1 248–1 256). `controlBounds`' sum gives 1 216, 32 wide.
- I replayed the old step on the committed scene (`scratchpad/r21/f57.cjs`):
  - With the live, unscaled `controlBounds`, it reproduces Run 6's three `_h_scroll` clicks (1 230/1 230/1 240, 580), as six matching acks in Run 6's `input-acks.ndjson`, and the exact `INSPECTION_SCROLL_END … value=871 …`.
  - With the drawn (zoomed) rects, the same old step pages the form bar at (1 090, 543).
- F57 was a driver geometry error. The Viewport has no bar at all in the fit view.

**(a) Backlog Phase 999.3 rests on a false premise.**
- Its scope ("the `Viewport` … must show its own vertical scrollbar where a mouse can click it … no longer lies under the library scroll's own vertical bar, nor past the surface") assumes the Viewport bar exists and is unreachable. In the reach rows' Fit-to-window state, that bar is hidden: the Extent is 1 080.9 × 608 in a 1 248 × 608 Viewport. The step that failed never targeted it.
- Inference from `SessionLayouts.Endpoint` (not measured): the Viewport scrolls only in the "1:1 pan" view. Its vertical bar would then sit at Viewport x 1 216, client 2 071 − ox, so 1 200–1 232 at the library end, inside the library's view.
- 999.3 should be withdrawn or rescoped by the creator. Its stated evidence (Run 6 F57) shows no hub defect.

**(b) Yes, `controlBounds` still ignores Canvas zoom, and every other ancestor scale or rotation, in all its callers:**
- `controlClick`/`clickPoint`;
- `revealNested`;
- `clippingRects`;
- `ancestorBars`;
- `revealGeometry`;
- the wheel pan click.

No current rendered step clicks a node under a scaled ancestor, so no live step is wrong today. The only affected output is the documented unscaled failure record. The latent risk is repair21R-IN-01.

**Records.**
- 07-RENDERED-EVIDENCE rounds 9 and 10, 07-SCENARIOS and 07-31-SUMMARY are consistent with the code and the probe:
  - the measured numbers;
  - 8 and 6 actions;
  - wheel points (892, 494), (892, 443) and (892, 439);
  - 13, 3 and 6 subtests;
  - 333/164/69 passing;
  - the 21-failure counterfactual;
  - the stated limits (headless only, OSCILLATION for mid-form tall targets, estimated time per action).
- The exception is repair21R-WR-01. One soft spot: "opened … as the recipes do" means through signals, not physical input. The record does state that the wheel events were pushed rather than sent.

**Bindings: leaving them unchanged was correct.** All three checks pass with the repair-20 values. The repository hash is unchanged (`4fb2e769f3f8…`), because the bindings do not cover these driver files.

## Checks actually run (at bd4efa8, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 333/333 pass. The diagnostics show 8 actions/32 notches (overflow) and 6/26 (long-text).
- `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs`: 164/164 pass.
- `node --test` on export-guards, prerequisites, shared-files, lan-checks foreground and inherited, and game-tests catalog and runner: 69/69 pass.
- `ac08-bindings.cjs --check`: `PASS ac08-bindings bd4efa8235c5 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4fb2e769f3f8…`.
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887…`.
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- Scratch scripts in `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r21\`:
  - `props.cjs`/`counts.cjs`: the property sets and multiplicities in Run 6's packets;
  - `f57.cjs`: the old step, summed versus drawn geometry;
  - `midform.cjs`: the zoom, height, start-offset and mid-form sweep;
  - `old/`: df4b4da's tools with the new tests, 21 failures.

## Evidence limits

- No rendered, LAN or headless game run of my own, no strict build and no Tier 1 run. No C# changed.
- The geometry rests on the executor's headless probe, cross-checked against Run 6's saved packets and acks. The OS wheel path (`mouse_event`, then `WM_MOUSEWHEEL`, then DisplayServerWindows) and the time per wheel action remain unproven until the focused rendered rerun.
- The 1:1-pan bar position in verdict (a) is inferred from source, not measured.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-04T17:04:24Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_
### Repair round 21 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 1, total 2, necessity 0, matching its `repair21R-WR-01` and `repair21R-IN-01` headings. The body above is verbatim.
- Reviewed revision bd4efa8235c5b42e91d9d7f1e91152090d2cf410, base df4b4daef1290d3d29b80dfcc4d46d601842f0aa, 6 files.
- Adjudication copied into the repair round 20 table: repair20R-CR-01 and repair20R-WR-01 read "Accepted in round" repair-21.
- The creator decided D-41 on the reviewer's confirmation (07-CONTEXT): the hub layout content of backlog Phase 999.3 is withdrawn, and 999.3 is rescoped to the shared click helper's `controlBounds`. Both findings are disposed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 11. A fresh round (repair-22) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair21R-WR-01 | P3 | Fixed | src/godot-game/tools/asset-pipeline/scenarios.cjs (comment only), .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-SCENARIOS.md, 07-31-SUMMARY.md, 07-CONTEXT.md | 418caf4, 4416809 | none (comment and records). The D-40 comment above `WHEEL_NOTCHES_MAX` states the measured cause; *Correction* lines under the Run 6 header, in the F57 row and on the round-9 backlog sentence; a D-40 note; 07-SCENARIOS "Why not the scrollbar" | repair-22 (resolved as asked; the new cause text named the wrong mechanism, raised as repair22R-WR-01) |
| repair21R-IN-01 | P3 | Deferred (backlog 999.3, D-41), latent | src/godot-game/tools/asset-pipeline/scenarios.cjs (`controlBounds` and its callers); .planning/ROADMAP.md, .planning/phases/999.3-scale-aware-control-bounds/.gitkeep | 4416809 | none (no code change). 999.3 "Make the shared click helper's controlBounds account for ancestor scale, rotation and Canvas zoom" lists the callers and is marked latent: no current click target lies under a scaled ancestor | repair-22 (resolved as a backlog item; the sibling `requireColumn` raised as repair22R-IN-01) |

Notes on the dispositions:

- **Folder rename.** The backlog folder carries the item's short slug, as 999.1 does, so 4416809 renamed `999.3-hub-settings-scrollbar-reachable` to `999.3-scale-aware-control-bounds` with the title.
- **Bindings.** The comment moved no hashed input; at 418caf4 the three `--check` modes pass with values unchanged.

### Repair round 22 request

- Previous revision: bd4efa8235c5b42e91d9d7f1e91152090d2cf410 (repair-21). Scope: 7 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs; .planning/ROADMAP.md, .planning/phases/999.3-scale-aware-control-bounds/.gitkeep, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, 07-SCENARIOS.md, 07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md).
- Records and comment: 4416809 (D-41, 999.3 rescoped, folder renamed), 418caf4 (repair21R-WR-01); record 07293fc.
- Checks at 418caf4 (07-RENDERED-EVIDENCE "Repair round 11"): the three `--check` modes PASS with values unchanged (no rebind); `node --test` phase07-drivers 333/333, phase06-drivers 164/164, and the asset-pipeline, lan-checks and game-tests suites 69/69. No C# changed. No game window.
- Awaiting adjudication (lane R): repair21R-WR-01, repair21R-IN-01.
- Request file: .local/temp/phase07-review/repair-22/request.json (ignored), revision 07293fc60e535248d0a4b8dbf66930347f206432.

## 07-31 repair round 22 review

**Status: reviewed (2026-12-04), `issues_found`; both findings are disposed and were accepted in repair-23 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-21 dispositions as `git diff -M bd4efa8 07293fc` over 7 paths at deep depth, and re-ran repair-21's F57 replay with every geometry read logged. It resolved both (repair21R-WR-01, repair21R-IN-01) and raised one warning (repair22R-WR-01, P3) and one info (repair22R-IN-01, P3), disposed below.

### Repair round 22, lane R (7 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-22/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-22
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T17:28:29Z
depth: deep
revision: 07293fc60e535248d0a4b8dbf66930347f206432
base_revision: bd4efa8235c5b42e91d9d7f1e91152090d2cf410
files_reviewed: 7
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - .planning/ROADMAP.md
  - .planning/phases/999.3-scale-aware-control-bounds/.gitkeep
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 1
  info: 1
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 22, lane R: review of repair round 11 (D-41, repair21R-WR-01)

**Scope.** This review covers `git diff -M bd4efa8 07293fc` over the seven lane-R paths: commits 4416809 (D-41, ROADMAP 999.3, folder rename), 418caf4 (comment and corrections) and 07293fc (records).

I checked:
- the claims against repair-21 `R.md`, `geometry-probe.txt` and `probe.gd`;
- every mention of the old premise in `.planning`, `docs`, `specs` and `src`, including `STATE.md`. I searched for "covers the Viewport", "under the library", "999.3", "hub-settings-scrollbar", "hub layout", "Viewport's vertical bar", "covered" and "no click through the library";
- the 999.x backlog convention, and whether anything still links to the old folder;
- every caller of `controlBounds`.

I also re-ran repair-21's F57 replay (`scratchpad/r21/f57.cjs`) with logging added (`scratchpad/r22/f57log.cjs`, `f57log2.cjs`). The logging records every `controlBounds` and `scrollRange` read.

No game window was opened, and no tracked file was edited. The tree was clean at 07293fc at the start and at the end.

## Adjudication of the repair-21 findings

- **repair21R-WR-01: resolved as asked, but the new cause text is itself inaccurate (see repair22R-WR-01).**
  - These now carry the correction or a pointer:
    - the `scenarios.cjs` comment;
    - the Run 6 header (:698) and the F57 row (:729);
    - the round-9 sentence (:737) and the round-10 creator finding (:981);
    - 07-SCENARIOS :173;
    - 07-31-SUMMARY :528 and :533.
  - D-40 carries a note. Nothing else in the tree still states the covered-bar premise as current fact.
  - The remaining old statements are historical and dated, and none of them asserts the hub defect: Run 5 F56 :613, :627 and :641; the round-9 replay scene :809; 07-REVIEW repair16R-WR-01; and 07-31-SUMMARY :470.
  - `STATE.md` never named 999.2 or 999.3, so nothing there is stale.
- **repair21R-IN-01: tracked by 999.3; resolved as a backlog item.**
  - The scope is correct and marked latent. It lists the callers and the fail-closed fallback. `HUB_SMOKE_CONTROL_GEOMETRY` exists at `scenarios.cjs:1281`.
  - The callers I found at 07293fc are: the `geometry` object (:1298), `ancestorBars` (:1312), `clippingRects` (:1326), `controlClick` (:1483), `revealNested` (:1566, :1580, :1593), `revealGeometry` (:1719) and the wheel pan click (:1939). All of them are covered.
  - One sibling implementation is missing from the scope. See repair22R-IN-01.

## Warnings

### repair22R-WR-01: The corrected F57 cause names the wrong mechanism and calls a true statement false ("not the Viewport's bar") (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:729` (correction in the F57 row), :698 and :1016;
- `.planning/ROADMAP.md:748` (999.3 Evidence);
- `.planning/phases/07-camp-economy-and-development/07-CONTEXT.md:119` (D-40 note);
- `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md:173`;
- `src/godot-game/tools/asset-pipeline/scenarios.cjs:1733-1735`;
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:528`.

**Issue.** All of these give the same chain: `controlBounds` placed the form's `LocalScroll` bar at x 1 216–1 248 instead of the drawn 1 024–1 051, "so no click could land on it, and the reveal paged the library to its end" (or "so it missed the form bar", or "so the library paged to its end").

The F57 row also says that "the step's target was the form's `LocalScroll/_v_scroll` … not the Viewport's bar", and that "both layouts above are disproven". Neither the code nor the records support this:

1. **The x offset cannot cause the paging.** At the library end, 1 216–1 248 lies inside the library's view (839–1 256) and clear of the library bar (1 248–1 256). The records say the same of the drawn rect.
2. **What the replay shows.** I logged every read in repair-21's replay of the old step: 9c90675 `revealNested(LocalScroll/_v_scroll, [Viewport, LibraryScroll], edge 1)`, live unscaled geometry.
   - The form bar passes the Viewport's horizontal check.
   - The vertical check then sees the unscaled bar's bottom band (414 + 704 = 1 118) below the Viewport's clip (1 014). The drawn bottom is 1 007.2, inside it.
   - So it pages the Viewport vertically. `page('_v_scroll')` calls `revealNested(Viewport/_v_scroll, [LibraryScroll])`.
   - Every later read is `Frame/Viewport/_v_scroll` → `LibraryScroll` → `range LibraryScroll/_h_scroll`, repeated, until `INSPECTION_SCROLL_END … value=871`.
   - `scrollRange` is never read for the form bar or for any Viewport bar.
   - The Viewport's bar is hidden and not laid out. It sits at Viewport x 1 248, outside the Viewport's own clip, so no library offset shows it.
3. **The original statement was true.** "The repair-16 fix then refused to click the Settings Viewport's vertical bar … the reveal therefore asked for one more page right" describes exactly what the driver did. Run 5's F56 message in the same file (:613) also names the bar being revealed: `INSPECTION_SCROLL_REQUIRED …/Settings/Frame/Viewport/_v_scroll`.
   - What the measurement disproved is the inference drawn from it: that the hub shows an unreachable Viewport bar.
   - Repair-21 R.md's verdict carries the same error ("the step's target was in fact `LocalScroll/_v_scroll` … not the Viewport's bar"), and this round copied it.

**Failure scenario.** Someone working on backlog 999.3, or checking F57, follows the record's stated mechanism and tests only the x placement of the form bar. The hub would then still page the library to its end, because the trigger is the unscaled height, which forces a Viewport page. The second latent defect also goes unrecorded: `revealNested` pages a container through a bar it never checks is shown. `ancestorBars` checks `visible`; the `page` path at :1570-1575 does not. A target that overruns a non-scrollable container's clip therefore pages the outer scrolls to their end and reports a misleading `INSPECTION_SCROLL_END` on an outer bar. The correction also marks a true record line as disproven, so the record now contradicts its own Run 5 row.

**Fix.**
1. Replace the cause text in the places listed above with the traced mechanism. For example, F57 row: "*Correction:* the hub shows no Viewport bar in this state. Without the Canvas zoom, `controlBounds` made the form bar 704 px tall (drawn 594.5), so its bottom band seemed to overrun the Viewport's clip. The reveal then tried to page the Viewport through its hidden `_v_scroll`, which lies outside the Viewport's own clip, and paged the library to its end looking for it. F57 was a driver geometry error." Drop "not the Viewport's bar" and "both layouts above are disproven". The `scenarios.cjs` comment can say "…made the form bar's bottom seem to overrun the Viewport, so the reveal sought the Viewport's hidden vertical bar and stopped at the library's horizontal end".
2. Optionally add to 999.3: `revealNested`'s `page` should fail closed (for example `INSPECTION_SCROLL_HIDDEN <inner>/<bar>`) when the inner container's bar is not `visible`, as `ancestorBars` already reads it.
3. Correct the same sentence in the repair-21 verdict trail through the next record entry, not by editing R.md.

## Info

### repair22R-IN-01: The 999.3 scope misses the duplicate summed-position geometry in `phase06-inspection.cjs` `requireColumn` (P3)

**File:**
- `src/godot-game/tests/scenarios/phase06-inspection.cjs:160-190`;
- `.planning/ROADMAP.md:748`.

**Issue.** `requireColumn` computes origins by summing `position` along the path. Its comment says it does this "as the click driver's `controlBounds` measures it". It applies no ancestor scale, and its `bodies` option sums through `…/Art`. ROADMAP 999.3 lists only `controlBounds`' callers in `scenarios.cjs`.

Today the only `bodies` caller is `heldout.H17` `explicit-death` with `{bodies: [corpse]}`. That corpse is under `ResourcePreview/Art`, which the repair-21 probe measured at scale 1, so nothing is live.

**Latent failure.** After 999.3 makes `controlBounds` scale-aware, any column check with bodies under a zoomed `Art` would still compute the art boundary from unscaled sums. `CharacterPreview.Project` sets `art.Scale` to the zoom at `CharacterPreview.cs:897`. The column fault would then be silently wrong, while the click driver it claims to mirror would be right.

**Fix.** Add `phase06-inspection.cjs` `requireColumn` to 999.3's scope. Either reuse the scale-aware read there, or fail closed on a non-identity ancestor scale.

## Verdicts requested by the round

- **Claims against repair-21 R.md and the probe.** These match:
  - the numbers: x 1 216–1 248 summed vs 1 024.4–1 051.4 drawn, zoom 0.8444, and the Viewport's bars hidden with Range 0–608 page 608;
  - "the Viewport cannot move", and the LocalScroll then the library;
  - the 999.3 caller list;
  - the latency claim and the "only live effect".

  The exception is the causal chain in repair22R-WR-01.
- **Disproven premise still stated as fact.** No current statement asserts that the hub has a covered or unreachable Viewport bar. The remaining old wording is dated history. The new problem is the inverse: the correction marks a true line as false (repair22R-WR-01).
- **999.x convention.**
  - The entry keeps the `### Phase 999.3: … (BACKLOG)` heading, the `[Captured for future planning]` goal, `Requirements: TBD`, `Plans: 0 plans` and the promote line, as 999.1 and 999.2 do.
  - The folder holds only `.gitkeep`, as 999.1 does, and git records it as a 100% rename.
  - The only text that still mentions `999.3-hub-settings-scrollbar-reachable` is the dated round-9 commit row (:741) and the round-11 rename row (:1013). Both are history, not links.
  - `STATE.md` lists 999.1 only, as before; 999.2 was never listed either.
- **IN-01 tracked by 999.3: yes**, apart from repair22R-IN-01.
- **Bindings unchanged: correct.** Only a comment changed in `scenarios.cjs`, and the three hashes are identical to repair-21's.

## Checks actually run (at 07293fc, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 333/333 pass.
- `ac08-bindings.cjs --check`: `PASS ac08-bindings 07293fc60e53 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4fb2e769f3f8a7bf…`
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887f54e…`
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`
- The F57 replay with read logging is in `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r22\f57log2.cjs`. With the live geometry it ends with the Run 6 message after the three Run 6 clicks, and the failing reveal is `Viewport/_v_scroll`. With the drawn geometry it pages the form bar at (1 090, 543).

## Evidence limits

- No rendered, LAN or headless game run of my own, and no Tier 1 or strict build. No C# changed.
- The mechanism in repair22R-WR-01 comes from the window-free replay scene, which repair-21 rebuilt on the probe's measurements. That replay reproduces Run 6's clicks and message exactly. The position of the Viewport's hidden bar (Viewport x 1 248, client 2 103 − ox) is the probe's measurement.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-04T17:28:29Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_
### Repair round 22 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 1, total 2, necessity 0, matching its `repair22R-WR-01` and `repair22R-IN-01` headings. The body above is verbatim.
- Reviewed revision 07293fc60e535248d0a4b8dbf66930347f206432, base bd4efa8235c5b42e91d9d7f1e91152090d2cf410, 7 files.
- Adjudication copied into the repair round 21 table: repair21R-WR-01 and repair21R-IN-01 read "Accepted in round" repair-22.
- Both findings are disposed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 12. A fresh round (repair-23) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair22R-WR-01 | P3 | Fixed | src/godot-game/tools/asset-pipeline/scenarios.cjs (comment only), .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-SCENARIOS.md, 07-31-SUMMARY.md, 07-CONTEXT.md, .planning/ROADMAP.md | 0dd897e, 0c41f3c | none (comment and records); the reviewer's replay `scratchpad/r22/f57log2.cjs` was run against the tree before writing. The traced mechanism is stated everywhere the cause appears: without the Canvas zoom `controlBounds` made the form's `LocalScroll` bar 704 px tall (bottom 1 118; drawn 594.5 px, bottom 1 007.2), so it seemed to overrun the Viewport's clip at 1 014, and the reveal sought the Viewport's hidden `_v_scroll`. "Not the Viewport's bar" is removed; the repair-21 verdict's sentence is corrected in the record, not in R.md | repair-23 (resolved; one overstatement copied from repair-22's text raised as repair23R-WR-01) |
| repair22R-IN-01 | P3 | Deferred (backlog 999.3, D-41), latent | src/godot-game/tests/scenarios/phase06-inspection.cjs (`requireColumn`); .planning/ROADMAP.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md | 0c41f3c | none (no code change). 999.3 retitled "Make the shared click geometry scale-aware and shown-bar-aware (controlBounds and its callers)" and widened with two latent defects: `revealNested`'s `page` never checks that the bar it pages through is shown, and `requireColumn` sums positions with no ancestor scale while `CharacterPreview.cs:897` can zoom `Art` | repair-23 |

Notes on the dispositions:

- **Bindings.** Only a comment changed in source and it moved no hashed input; at 0c41f3c the three `--check` modes pass with values unchanged.

### Repair round 23 request

- Previous revision: 07293fc60e535248d0a4b8dbf66930347f206432 (repair-22). Scope: 6 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs; .planning/ROADMAP.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, 07-SCENARIOS.md, 07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md).
- Comment and records: 0dd897e (repair22R-WR-01), 0c41f3c (999.3 widened, repair22R-WR-01 and IN-01); record a01d346.
- Checks at 0c41f3c (07-RENDERED-EVIDENCE "Repair round 12"): the three `--check` modes PASS with values unchanged (no rebind); `node --test` phase07-drivers 333/333, phase06-drivers 164/164, and the asset-pipeline, lan-checks and game-tests suites 69/69. No C# changed. No game window.
- Awaiting adjudication (lane R): repair22R-WR-01, repair22R-IN-01.
- Request file: .local/temp/phase07-review/repair-23/request.json (ignored), revision a01d346b1dba6b1fea61ebcbb16d36f4afd13759.

## 07-31 repair round 23 review

**Status: reviewed (2026-12-04), `issues_found`; the warning is fixed and was accepted in repair-24 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-22 dispositions as `git diff 07293fc a01d346` over 6 paths at deep depth, re-running repair-22's trace with two variants of its own. It resolved both (repair22R-WR-01, repair22R-IN-01) and raised one warning (repair23R-WR-01, P3), disposed below.

### Repair round 23, lane R (6 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-23/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-23
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T18:30:00Z
depth: deep
revision: a01d346b1dba6b1fea61ebcbb16d36f4afd13759
base_revision: 07293fc60e535248d0a4b8dbf66930347f206432
files_reviewed: 6
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - .planning/ROADMAP.md
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 1
  info: 0
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 23, lane R: review of repair round 12 (repair22R-WR-01, repair22R-IN-01)

**Scope.** This review covers `git diff 07293fc a01d346` over the six lane-R paths: commits 0dd897e (comment and records), 0c41f3c (999.3 widened; D-40 note; D-41 sub-bullet) and a01d346 (records). Only records, one source comment and the backlog changed.

I checked:
- the stated mechanism, by rerunning `scratchpad/r22/f57log2.cjs` at a01d346 and running two variants of my own;
- every record, ROADMAP, CONTEXT, SCENARIOS, SUMMARY and source mention of the old mechanisms. I searched for "not the Viewport's bar", "both layouts above are disproven", "no click could land", "missed", "1 216–1 248", "x placement", "x offset", "refused to click", "repair-16 fix", "covered", "covers" and "under the library";
- D-40 and D-41 against each other, and D-41's decision line against 07293fc;
- the 999.x convention, and 999.3's scope against every reader of summed-position geometry under `src/`;
- the bindings.

The two variants are in `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r23\`:
- `bars.cjs` logs `ancestorBars` and the clips of `Viewport/_v_scroll`;
- `hybrid.cjs` uses unscaled x with drawn y and height.

No game window was opened and no tracked file was edited. The tree was clean at a01d346 at the start and at the end.

## Adjudication of the repair-22 findings

- **repair22R-WR-01: resolved, except for one overstatement copied from repair-22's own text (see repair23R-WR-01).**
  - These places now state the height mechanism:
    - the `scenarios.cjs` comment (:1733-1736);
    - 07-RENDERED-EVIDENCE :698, :729, :981, :1016 and :1027, and "Repair round 12";
    - ROADMAP 999.3;
    - the 07-CONTEXT D-40 note and D-41 sub-bullet;
    - 07-SCENARIOS :173;
    - 07-31-SUMMARY :528, :533, :578 and the round-12 entry.
  - "not the Viewport's bar" and "both layouts above are disproven" are gone. The only remaining mention is the round-12 summary noting their removal (:630).
  - The x-offset explanation is now stated as history with a correction everywhere. The round-10 text (:979, SUMMARY :578) keeps the accurate x numbers, with a pointer.
  - The replay confirms the mechanism. With live `controlBounds`, both samples fail with Run 6's exact message after Run 6's three clicks, and every read after the first vertical check is `Frame/Viewport/_v_scroll`. The numbers check out:
    - summed form bar (1 216, 414), 32 × 704, bottom 1 118;
    - drawn (1 024.4, 412.8), 27.0 × 594.5, bottom 1 007.2;
    - Viewport clip 406 + 608 = 1 014;
    - the Viewport's `_v_scroll` at client 2 103 − ox, starting exactly at the right edge of the Viewport's own clip;
    - with the drawn geometry, the form bar is paged at (1 090, 543).
  - My `hybrid.cjs` supports "the x placement does not cause the paging". With the drawn height but unscaled x, the step raises no `INSPECTION_SCROLL_END`. It fails later on a different error: "the click at 1224,543 reaches no bar".
  - Fix 2 (the shown-bar check in `page`) is now in 999.3. Fix 3 (correcting the repair-21 verdict through the record) is done in "Repair round 12".
- **repair22R-IN-01: resolved.** ROADMAP 999.3 and the D-41 sub-bullet now name `requireColumn` in `phase06-inspection.cjs`.
  - `CharacterPreview.cs:897` does set `art.Scale` to the zoom.
  - The only `bodies` caller is `phase06-inspection.cjs:386`.

## Warnings

### repair23R-WR-01: The round-12 correction calls the F57 row's "covered by the library bar" account true, but the trace shows the Viewport's own clip refused the bar, and the repair-16 check never ran (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:729`: the F57 row's round-12 correction, "The row's account of what the driver did is true".
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1065`: "So the original Run 6 line, 'the repair-16 fix then refused to click the Settings Viewport's vertical bar', is true".

**Issue.** The F57 row's account (unchanged Run 6 text in the same cell) says three things:
- "the repair-16 fix then refused to click the Settings Viewport's vertical bar";
- "with the library at its end, that bar had no part left that the library's clip shows outside the library's own vertical bar";
- "this matches the driver test case 'a target whose shown part lies wholly under the library bar is paged on, not clicked'".

The round-12 correction now calls this account true. The code and the replay contradict it:

1. **The nested reveal is `revealNested(Viewport/_v_scroll, [LibraryScroll], edge 1)`, which has no outer scroll.** So `clips()` is every clipping ancestor, the Viewport's own clip included (`scenarios.cjs:1568`).
2. **The Viewport's clip ends at 2 103 − ox, where the bar begins.** `visibleColumns` is therefore empty at every offset. `revealColumn` returns 1 directly (:1582), and `coveredTarget` (the repair-16 check, :1583) is never reached for this bar.
   - `bars.cjs` logs `ancestorBars` only for the form bar's first check and for the library `_h_scroll` click, and never for `Viewport/_v_scroll`.
   - It logs the clips at the end as `Viewport:-16-1232, LibraryScroll:839-1256`.
3. **At the library's end the bar is at 1 232–1 264, and the library's bar is at 1 248–1 256.** So 16 px of the Viewport bar (1 232–1 248) lie inside the library's clip, clear of the library's bar. That is exactly `revealColumn`'s threshold, min(32/2, 16). Without the Viewport's own clip, the bar would have counted as shown and not covered.

The true part of the row is narrower. The driver sought `Viewport/_v_scroll`, found no visible part to click, and asked for one more library page. Repair-22's R.md itself called that sentence "exactly what the driver did", and round 12 copied the overstatement into the record. The error is that review's, not the executor's.

**Failure scenario.** Someone working on 999.3's shown-bar item reads in the record that the repair-16 covered-target check, and the library bar covering the target, refused the Viewport bar. They then look at `coveredTarget`/`uncoveredClips` instead of `page` and the hidden bar outside its own container's clip. The record now affirms as current fact a mechanism, "under the library bar", that the trace rules out. The neighbouring D-40 note already says that only the covered bar was disproven.

**Fix.** Replace the two endorsements with the narrower claim:
- At :729: "The row is right that the driver sought the Settings Viewport's vertical bar, found no part of it to click, and asked for one more library page. Its reason is not right. The bar starts at the right edge of the Viewport's own clip (2 103 − ox), so the plain clip check refused it at every offset, and the repair-16 covered-target check never ran. At the library's end, 16 px of it (1 232–1 248) lie inside the library's clip, clear of the library's bar."
- At :1065: "So the original Run 6 line is true in that the driver sought the Settings Viewport's vertical bar. It was refused by the Viewport's own clip, not by the repair-16 covered-target check or the library's bar."

07-31-SUMMARY :628 ("the original 'refused to click the Settings Viewport's vertical bar' line is true; only 'the library bar covers a shown Viewport bar' was disproven") is literally accurate as worded and needs no change. The 07-CONTEXT D-40 note is also accurate.

## Verdicts requested by the round

- **Mechanism accurate: yes**, for the height chain everywhere it is stated: source comment, ROADMAP, CONTEXT, SCENARIOS, the evidence and the SUMMARY. The exception is the "row's account is true" and "repair-16 fix … is true" endorsements (repair23R-WR-01).
- **No wrong mechanism stated as current fact.** The x-offset explanation and "not the Viewport's bar" now appear only as dated history with corrections, or as the record of their removal. "Under the library bar" survives as current fact only through the endorsement in repair23R-WR-01. The other "under the library bar" texts are dated history: Run 5 F56 (:613), repair16R-WR-01 (:641) and the round-9 replay scene (:809).
- **D-40 and D-41 consistent: yes.**
  - D-41's decision line is byte-identical to 07293fc.
  - D-40's decision line and its withdrawn-backlog sub-bullet are unchanged. Only the note under D-40 changed.
  - The new D-41 sub-bullet records the 999.3 widening and agrees with the note.
- **999.x convention: followed.**
  - The entry keeps the `### Phase 999.3: … (BACKLOG)` heading, the `[Captured for future planning]` goal, `Requirements: TBD`, `Plans: 0 plans` and the promote line, as 999.1 and 999.2 do.
  - The folder `999.3-scale-aware-control-bounds` still fits as a slug.
  - `STATE.md` lists only 999.1, as before.
- **999.3 scope matches every affected caller.** Under `src/`, the only readers of summed `position` geometry are `controlBounds` (`scenarios.cjs:1271`) and `requireColumn` (`phase06-inspection.cjs:163`).
  - `controlBounds`' callers are the `geometry` object (:1298), `ancestorBars` (:1312), `clippingRects` (:1326), `controlClick` (:1483), `revealNested` (:1566, :1580, :1593) and `revealGeometry` (:1719), plus the wheel pan click. All are named.
  - `page` (:1570-1575, its two call sites :1589 and :1603) is named.
  - `coveredTarget` and `uncoveredClips` consume `ancestorBars`, so they are covered through it.
- **Bindings unchanged: correct.** The only source change is a comment in `scenarios.cjs` (4+/3−), and the three hashes match repair-22's.

## Checks actually run (at a01d346, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 333/333 pass.
- `ac08-bindings.cjs --check`: `PASS ac08-bindings a01d346b1dba rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4fb2e769f3f8a7bf…`
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887f54e…`
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`
- `scratchpad/r22/f57log2.cjs`: live geometry gives Run 6's exact message for both samples after the clicks (1 230, 580), (1 230, 580) and (1 240, 580). Drawn geometry clicks the form bar at (1 090, 543).
- `scratchpad/r23/bars.cjs` and `scratchpad/r23/hybrid.cjs`: as described above.

## Evidence limits

- No rendered, LAN or headless game run, and no Tier 1 or strict build. No C# changed.
- The mechanism rests on the window-free replay scene. That scene was built on repair-21's headless probe measurements and reproduces Run 6's clicks and message.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-04T18:30:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_
### Repair round 23 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 0, total 1, necessity 0, matching its `repair23R-WR-01` heading. The body above is verbatim.
- Reviewed revision a01d346b1dba6b1fea61ebcbb16d36f4afd13759, base 07293fc60e535248d0a4b8dbf66930347f206432, 6 files.
- Adjudication copied into the repair round 22 table: repair22R-WR-01 and repair22R-IN-01 read "Accepted in round" repair-23.
- The finding is fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 13. A fresh round (repair-24) adjudicated it; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair23R-WR-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | 83da9e2 | none (records only). The F57 row's round-12 correction and the "Repair round 12" paragraph on the original Run 6 line are narrowed in the reviewer's wording: the driver sought the Settings Viewport's vertical bar and asked for one more library page; the Viewport's own clip, which ends where the bar starts, refused it; it was not the library bar, and the repair-16 `coveredTarget` check was never reached | repair-24 |

### Repair round 24 request

- Previous revision: a01d346b1dba6b1fea61ebcbb16d36f4afd13759 (repair-23). Scope: 2 paths, one lane R (.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md).
- Records: 83da9e2 (repair round 13). No code, comment, backlog or binding change, so the executor ran no check; no game window.
- Awaiting adjudication (lane R): repair23R-WR-01.
- Request file: .local/temp/phase07-review/repair-24/request.json (ignored), revision 83da9e2dc2d8bcc3b9347b06ee430658981b2fe6.

## 07-31 repair round 24 review

**Status: reviewed (2026-12-04), `clean`.** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-23 fix as `git diff a01d346 83da9e2` over 2 paths at deep depth. It resolved repair23R-WR-01 and raised no finding.

### Repair round 24, lane R (2 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-24/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-24
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-04T19:30:00Z
depth: deep
revision: 83da9e2dc2d8bcc3b9347b06ee430658981b2fe6
base_revision: a01d346b1dba6b1fea61ebcbb16d36f4afd13759
files_reviewed: 2
files_reviewed_list:
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
  necessity: 0
status: clean
```

# Phase 7 repair round 24, lane R: review of repair round 13 (repair23R-WR-01)

**Scope.** This review covers `git diff a01d346 83da9e2` over the two lane-R paths (18+/2−). It is records only: two sentences in 07-RENDERED-EVIDENCE are narrowed, and each file gets a round-13 entry. I checked each changed claim against the trace verified in repair-22 and repair-23 R.md, and searched the current records for anything the change contradicts. I searched 07-RENDERED-EVIDENCE, 07-31-SUMMARY, 07-CONTEXT, ROADMAP and 07-SCENARIOS for "account of what", "is true", "under the library bar", "coveredTarget", "own clip" and "refused".

No game window was opened, and no tracked file was edited. The tree was clean at 83da9e2.

## Adjudication of the repair-23 finding

- **repair23R-WR-01: resolved.**
  - **07-RENDERED-EVIDENCE :729 (F57 row).** The round-12 claim "The row's account of what the driver did is true" is gone. The *Narrowed (repair round 13)* text now keeps only the true part: the driver sought the Settings Viewport's vertical bar, found no part of it to click, and asked for one more library page right. It then says "Its reason is not right": the Viewport's own clip, which ends exactly where the bar starts, refused the bar, so the bar has no visible columns at any offset. It was not the library bar, and the repair-16 `coveredTarget` check was never reached. This matches repair-23's trace: `revealNested(Viewport/_v_scroll, [LibraryScroll])` has the Viewport's own clip in `clips()`, `visibleColumns` is empty, and `revealColumn` returns before `coveredTarget`. The unchanged Run 6 text in the same cell, about the bar being covered and the "under the library bar" test case, now reads as history that the correction explicitly rejects. The rest of the round-12 correction is unchanged: the height chain (704 against 594.5, bottom 1 118 against 1 007.2, clip 1 014), the hidden `_v_scroll` at Viewport x 1 248, and the root cause. The reviewer's optional 16 px detail (1 232–1 248) was left to the R.md files. That is a choice about level of detail, not an error.
  - **07-RENDERED-EVIDENCE :1065 ("Repair round 12").** The paragraph now reads "is true only in that the driver sought the Settings Viewport's vertical bar", followed by "the bar was refused by the Viewport's own clip, not by the repair-16 `coveredTarget` check or the library's bar". This is repair-23's suggested wording. It agrees with :1061 in the same section, which says the bar is hidden at client 2 103 − ox, outside the Viewport's own clip.
- **Remaining "is true" endorsements are consistent.**
  - 07-31-SUMMARY :628 still says the original "refused to click" line "is true". Repair-23 judged it literally accurate as worded, since a refusal did happen. The round-13 summary entry records that judgment. Nothing contradicts the narrowed text.
  - 07-RENDERED-EVIDENCE :698 (the Run 6 header correction) affirms only that "the driver did seek the Viewport's vertical bar". The round-13 entry says this correctly.
  - The 07-CONTEXT D-40 note (:119) is unchanged and consistent with the narrowing.
- **Round-13 entries.** Both entries are factually accurate against repair-23 R.md: reviewed revision a01d346, depth deep, repair22R-WR-01 and IN-01 resolved, one P3 warning, and the two places narrowed. The list of places checked and left as worded is also accurate: the SUMMARY round-12 line, the D-40 note, the Run 6 header correction, Run 5 F56 at :613, repair16R-WR-01 at :641, and the round-9 replay scene at :809. All are dated history that repair-23 already accepted. The entries also say there was no code, comment, backlog or binding change, and the diff confirms this. Both end with the repair-24 next step.

## Checks actually run (at 83da9e2, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 333/333 pass.
- `ac08-bindings.cjs --check`: `PASS ac08-bindings 83da9e2dc2d8 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4fb2e769f3f8a7bf…`. The value is unchanged from repair-23.
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887f54e…`. The value is unchanged.
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build and no Tier 1 run. No C# or source changed in this round.
- The F57 mechanism still rests on the window-free replay scene built on repair-21's headless probe measurements. It was not re-traced here, because the round only narrows wording to the trace already verified in repair-22 and repair-23.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-04T19:30:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_
### Repair round 24 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: clean`, findings critical 0, warning 0, info 0, total 0, necessity 0, and it has no `repair24R-` heading. The body above is verbatim.
- Reviewed revision 83da9e2dc2d8bcc3b9347b06ee430658981b2fe6, base a01d346b1dba6b1fea61ebcbb16d36f4afd13759, 2 files.
- Adjudication copied into the repair round 23 table: repair23R-WR-01 reads "Accepted in round" repair-24.
- No new disposition. Every repair-round finding (repair1R-IN-01 to repair23R-WR-01) now reads "Accepted in round"; the two backlog dispositions (repair21R-IN-01, repair22R-IN-01) are accepted as latent backlog 999.3 items under D-41. So the 07-31 repair cycle of repair rounds 9 to 13 closed clean at the reviewed HEAD 83da9e2. Task 2 of 07-31 resumes with the focused rendered rerun against Run 6's report.
- Front matter (07-31 Task 2): `revision` bdaf08f → 83da9e2 (`previous_revision` 54f1965 kept), `rounds` 24 → 29, `repair_rounds` 19 → 24, `repair_range` 58d9439..83da9e2, `repair_reviewed` 2026-12-04, `files_reviewed` 189 unchanged (every code path of the repair-20 to repair-24 lanes is already listed), `findings_repair_rounds` P1 1, P2 7, P3 35, total 43, open 0 (repair-20: one P1 and one P2; repair-21: two P3; repair-22: two P3; repair-23: one P3; repair-24: none). The code paths of the repair-20 to repair-23 lanes equal `git diff --name-only bdaf08f..83da9e2` without `.planning/` (3 paths).

## 07-31 repair round 14 (Run 8 failures F58, F59) and the repair round 25 request

**Status: recorded at the merge of repair-25 to repair-33 (07-31 Task 2, 2026-12-05).** The repair-24 entry above closed repair rounds 9 to 13 clean at 83da9e2. The focused attempt Run 7 (`57586ad9-a960-4d41-bdca-a5a43e18f74b`, revision b2d8d76) then passed apart from the nine declared rows: both UIH reach rows passed with the D-40 wheel reveal. The fresh full selected-set run, Run 8 (`b5b65ac6-bfcd-40c4-9ef4-c05456707178`, revision 4e90e7b, `--phase-end --phase 7`), failed with 175 passed, 11 failed and 10 blocked of 196. Every Phase 7 rendered and inspection row and both Critical smoke cases passed, and the nine declared rows failed with their signatures. Two driver defects failed outside the declared table: F58 (`asset-pipeline.UIH.CHARACTER-PREVIEW.partial`, `RENDERED_NATIVE_PACKET_TOTAL`: the hub session's native observer stops at 256 MiB of debugger traffic per launch; ten later `phase06.inspection` rows were blocked) and F59 (`phase07.headless.repairs`, `the worker deposits before it works`: the rule was judged from the run start, before the worker's gatherer role). 07-RENDERED-EVIDENCE records both runs. Repair rounds 14 to 22 recorded their requests and fixes in 07-RENDERED-EVIDENCE and 07-31-SUMMARY only; this entry and the nine review entries below bring them into the ledger. The front matter binding moves only with the clean repair-33 review (merge record at the end).

### Repair round 25 request

- Previous revision: 4e90e7b12ee22358c87c1cb2b36acef9b9c56294 (the Run 7 record and Run 8's tested revision; only `.planning/` differs from the reviewed 83da9e2). Scope: 5 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-headless.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md).
- Fix: 3c92a8d (F58: `controlClick` reads its clipping ancestors once and passes them to `ancestorBars` and `requireUnclipped`; F59: `depositsBeforeWork` judges the deposit rule from the worker's gatherer role receipt and requires a Gathering before the first work; driver tests `ControlClick_OneClick_ReadsItsClipsOnce` and `DepositsBeforeWork_Run8Trail_JudgesFromTheGathererRole`). Record: 7a9f8f8 (Run 8 and repair round 14).
- Checks at 3c92a8d (07-RENDERED-EVIDENCE "Repair round 14"): `node --test` phase07-drivers 343/343, phase06-drivers 164/164, the round-14 tool set 69/69; `check.cjs --group phase07.headless` `6ff7f30c-f90f-4756-8e70-1761df7e619b` PASS 15/15; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged, so no rebind. No C# changed, so the strict build, Tier 1 and the verification cases were not rerun; no rendered window.
- Request file: .local/temp/phase07-review/repair-25/request.json (ignored), revision 7a9f8f8d580366dca333a4bf4fe649178b039d23, depth deep.

## 07-31 repair round 25 review

**Status: reviewed (2026-12-05), `issues_found`; all three findings are fixed and were accepted in repair-26 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed repair round 14 as `git diff 4e90e7b 7a9f8f8` over 5 paths at deep depth. It raised two warnings (repair25R-WR-01, P2; repair25R-WR-02, P3) and one info (repair25R-IN-01, P3), disposed below.

### Repair round 25, lane R (5 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-25/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-25
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T12:00:00Z
depth: deep
revision: 7a9f8f8d580366dca333a4bf4fe649178b039d23
base_revision: 4e90e7b12ee22358c87c1cb2b36acef9b9c56294
files_reviewed: 5
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-headless.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 2
  info: 1
  total: 3
  necessity: 0
status: issues_found
```

# Phase 7 repair round 25, lane R: review of repair round 14 (Run 8 F58, F59)

**Scope.** This review covers `git diff 4e90e7b 7a9f8f8` over the five lane-R paths: commit 3c92a8d (the driver fix and two driver tests) and 7a9f8f8 (records). I traced:
- `controlClick`, `requireUnclipped`, `coveredTarget`, `revealNested`, `wheelReveal`, `clickPoint` and the session's `geometry`, `ancestorBars` and `clippingRects` in `scenarios.cjs`;
- the hub callers in `phase06-inspection.cjs`: `click`, `option`, `select`, `transport` and `choose`, which go through `driver.click(node, {scroll})`;
- the Run 1 driver (58d9439): its `clickControl`, `requireUnclipped` and `reveal`;
- `repairs`, `trail`, `campAction` and `receipt` use in `phase07-headless.cjs`;
- the selection inputs of the hub rows in `game-tests/catalog.cjs`.

I measured the snapshot cost of a click that goes through a reveal with the real exported `revealNested` and `controlClick`. I used the counting model of `ControlClick_OneClick_ReadsItsClipsOnce`, at 7a9f8f8 and at 4e90e7b (`git show 4e90e7b:…/scenarios.cjs`, loaded from the scratchpad with the module directory set to `asset-pipeline/`). The script is `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r25\count.cjs`.

No game window was opened and no tracked file was edited. The tree was clean at 7a9f8f8 at the start and at the end.

## What holds

- **F58: click points and decisions are unchanged for identical reads.**
  - `controlClick` reads `clips` once (unless `firstRow`) and passes the same array to `ancestorBars` and `requireUnclipped`. Nothing awaits an input between the reads, so nothing stale comes from this click's own actions.
  - Every action happens outside `controlClick`:
    - the session's `click` reveals first, then calls `clickControl`, which reads fresh;
    - `revealNested.page` runs the outer reveal and `scrollRange` before its `controlClick`;
    - `wheelReveal` calls `controlClick` after its fresh `layout`.
  - With equal clip values, `clickPoint`, `coveringBar`, `uncoveredClips` and the `HUB_SMOKE_CONTROL_CLIPPED`/`COVERED` checks see the same data as before. My script gives the same point (230,150) at both revisions.
  - A first-row click passes `undefined`, not `[]`, so `requireUnclipped` still reads the live clips. That is the old behaviour.
  - A geometry without `ancestorBars` still gets `clips` in `requireUnclipped`.
  - The other test geometries (:2945, :3200) ignore the new second argument and read clips themselves, which is still correct.
- **F59: the rule is not weakened, and it is correct for every worker the scenario can pick.**
  - `roleFrames` holds a receipt frame for every `openingIds` entry, and `worker` is always one of them.
  - Roles are bought only after the "everyone at the fire" wait, so a worker's trail from its receipt cannot begin with the opening build.
  - The new `lastGather >= 0` only rejects more. It fails a trail that has a Delivering but no Gathering before the first work, which the old rule passed. A worker picked before it ever gathered fails under both rules, so the change adds no new flake.
  - The real defect the rule guards still fails: a worker unassigned with cargo goes from Gathering straight to Repairing.
  - `receipt.frame` is the same stream-row frame that `unassign.frame` already filters on.
- **Tests against the old code.**
  - `ControlClick_OneClick_ReadsItsClipsOnce` subtests 1 and 2 fail at 4e90e7b: 3 clip reads and 11/12 snapshots. My script reproduces those numbers.
  - Subtest 3 (first-row) passes at both revisions. It is a guard, not a counterfactual, and the record does not claim otherwise.
  - In `DepositsBeforeWork_Run8Trail_JudgesFromTheGathererRole`, "work after the role with no gathering fails" would hold under the old rule, because the Delivering at index 1 satisfies it. So that subtest proves the new strictness. Subtest 1 reproduces Run 8's message prefix.

## Warnings

### repair25R-WR-01: A click that goes through a reveal still costs more native snapshots than in the Run 1 driver. The records claim the opposite and misdescribe when `coveredTarget` runs (P2)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1204`: "So one click now costs fewer reads than in the Run 1 driver (7 in this model). The nested reveal's `coveredTarget` still reads `ancestorBars` without clips, because it holds only the inner scroll's clips; it runs only while a reveal pages."
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1228`: "the fix brings the per-click reads below Run 1's".
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:665`: "fewer reads per click than the Run 1 driver".
- `src/godot-game/tools/asset-pipeline/scenarios.cjs:1572`, `:1587` and `:1600` (`revealNested` → `coveredTarget` → `geometry.ancestorBars(node)` with no clips); and `:1492`, "One click reads its clipping ancestors once".

**Issue.** The per-click comparison counts only `controlClick`. The CHARACTER-PREVIEW rows, including the row that crossed the cap, and the held-out character rows make most of their clicks through `driver.click(node, {scroll: characterScroll})`: `select` and `transport` at `phase06-inspection.cjs:243-244`, through `option`/`choose` and `click`. Such a click runs `revealNested` before `controlClick`. Each axis loop of `revealNested` reads `clips()`. On the final iteration, where `direction===0`, it then calls `coveredTarget`, which calls `ancestorBars(node)` without clips and so reads `clippingRects(node)` a second time.

So `coveredTarget` runs on every reveal, once per axis, even when nothing pages. It does not run "only while a reveal pages". For a single scroll (`outer` empty, the `characterScroll` case), `shown` is the full `clippingRects(node)`, so "it holds only the inner scroll's clips" does not apply either.

Measured with the real functions on the new test's counting model (two clips, no paging):

| Driver | Reveal + click snapshots | Clip reads |
| --- | --- | --- |
| Run 1, 58d9439 (derived from its `reveal` and `clickControl`: 2 × (1 + 1 + 3) + (1 + 3 + 3)) | 17 | 4 |
| 4e90e7b | 29 (32 with a shown bar) | 7 |
| 7a9f8f8 | 23 (26 with a shown bar) | 5 |

The fix removes about 21 % of the cost of such a click, not 55 %. It still leaves such a click about 35 % costlier than in the Run 1 driver, under whose cap margin Run 1's 18-row session passed. The records give "below Run 1's" as the basis for expecting the next full 18-row session to fit, and for this click type that is not true. If the next full selected-set run (about 5.5 h) fails F58 again, the cause will already have been in the code.

**Fix.**
- Remove the remaining duplicate read in `revealNested` by passing the already-read clips to `coveredTarget` → `ancestorBars`:
  - single scroll: pass `shown`;
  - nested: keep the unfiltered `clippingRects(node)` read, filter it with `innerClips` for `shown`, and pass the unfiltered array to `ancestorBars`.
- That brings a reveal-driven click to 2 × (4 + n + b) + (3 + n + b), which is 17 at n = 2, b = 0. That equals Run 1's cost; it is not below it.
- Then extend the driver test to count one `revealNested` + `controlClick` pair.
- Correct the three record sentences: "fewer than Run 1" holds only for clicks without a reveal, and `coveredTarget` runs at the end of every reveal axis, not while paging.

### repair25R-WR-02: The F58 cause is called "proven", and the identical-clips premise is stated as fact. The record's own numbers do not support either (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1186` (F58 row, Cause): "Driver traffic, proven from the code and the session record."
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1204`: "No input runs between the three reads of one click, so they return the same clips".
- `src/godot-game/tools/asset-pipeline/scenarios.cjs:1492-1493` (same premise in the comment).

**Issue.**
1. **The cause is inferred, not proven.** By the row's own counting model, Run 1 completed 259 clicks × 7 ≈ 1 813 click snapshots under the cap, while Run 8 crossed it after 163 clicks × 11 ≈ 1 793.
   - The per-`controlClick` read count therefore does not by itself explain the crossing.
   - Other per-launch traffic must account for the rest: reveal reads (WR-01), `settle` polls every 50 ms (more polls in rows that ran 22–31 % slower), wheel `layout` polls, `scrollRange` reads, tree size, and unsolicited debugger messages counted by `received`.
   - The Limits paragraph (:1228) correctly says no byte count exists. The F58 row's "proven" contradicts it.
2. **"No input … so they return the same clips" is an assumption.** The engine keeps processing frames between debugger round trips, so the clip rects of the reads can differ even with no input (for example, while a layout settles).
   - The fix is sound in practice: the point was always computed from the first read, and clip ancestors rarely move.
   - What the fix actually changes is that the separate recheck against a fresh read is gone. "Click points are unchanged" holds only when the reads agree.

**Fix.**
- Reword the Cause cell to "inferred from the code and the session record; no byte count".
- State the premise as an assumption: "the reads are back to back with no input; the recheck against a fresh read is dropped".

## Info

### repair25R-IN-01: No test covers the session-side `ancestorBars` wiring (P3)

**File:**
- `src/godot-game/tools/asset-pipeline/scenarios.cjs:1299`: `ancestorBars:(node,clips) => ancestorBars(node,clips)`.
- `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:3551`.

**Issue.** `ControlClick_OneClick_ReadsItsClipsOnce` runs `controlClick` against a hand-written geometry. If the session lambda reverted to its pre-fix form `node => ancestorBars(node)`, the session would read the clips twice per click again, and every test would still pass. The session-side half of F58's fix rests on review only.

**Fix.** This is optional. Either add a source-level assertion that the session `geometry.ancestorBars` forwards its second argument, or note the untested wiring in the record's Limits.

## Checks actually run (at 7a9f8f8, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 343/343 pass, both new tests included.
- `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs`: 164/164 pass.
- `ac08-bindings.cjs --check`: `PASS ac08-bindings 7a9f8f8d5803 rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4fb2e769f3f8a7bf…`. The value is unchanged.
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887f54e…`. The value is unchanged.
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- `scratchpad/r25/count.cjs`: the reveal + click snapshot counts in WR-01, at 7a9f8f8 and 4e90e7b. The Run 1 figure is derived by hand from 58d9439's closure-internal `reveal` and `clickControl`, which cannot be loaded outside a session.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build and no Tier 1 run. No C# changed.
- The snapshot counts come from a counting model, not from bytes. Per-snapshot size depends on the live scene tree, so neither the 256 MiB margin nor whether the next full session fits can be judged window-free.
- I did not re-run `check.cjs --group phase07.headless`. The executor's 15/15 pass does not show which survivor built the opening wall, as the record says.
- The catalog gives the `phase06.inspection` rows no `inputs`, so a change to the shared `scenarios.cjs` does not select them. The record discloses this, and it predates this round. The full selected-set run still runs them.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T12:00:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 25 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 2, info 1, total 3, necessity 0, matching its `repair25R-WR-01`, `repair25R-WR-02` and `repair25R-IN-01` headings. The body above is verbatim.
- Reviewed revision 7a9f8f8d580366dca333a4bf4fe649178b039d23, base 4e90e7b12ee22358c87c1cb2b36acef9b9c56294, 5 files.
- The findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 15. A fresh round (repair-26) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair25R-WR-01 | P2 | Fixed | src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | f826422, 91569c0 | `revealNested` reads `clippingRects(node)` once per reveal step and hands the unfiltered read to `coveredTarget`, so its `ancestorBars(node, all)` no longer reads the clips again. `ControlClick_OneClick_ReadsItsClipsOnce` subtest 4 ("a reveal and its click cost 17 snapshots") fails with 7a9f8f8's driver (4 clip reads after the reveal). The round-14 F58 sentences are corrected in place. Parity with Run 1 held only without a shown bar; that remainder was raised as repair26R-WR-01 and fixed in repair round 16 | repair-26 |
| repair25R-WR-02 | P3 | Fixed | src/godot-game/tools/asset-pipeline/scenarios.cjs, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | f826422, 91569c0 | none (comment and records). The F58 cause reads "inferred … no byte count"; the records state that the read count alone does not explain the crossing (Run 1 about 1 813 click snapshots under the cap, Run 8 about 1 793); the identical-clips premise is an assumption in the records and the `controlClick` comment, and the separate recheck against a fresh read is dropped | repair-26 |
| repair25R-IN-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs | f826422 | `SessionGeometry_AncestorBars_ForwardsTheClips` evaluates the session `geometry` literal's `ancestorBars` entry around a spy and asserts the click's clips reach it; it fails with the pre-F58 entry `node => ancestorBars(node)`. Repair-26 raised repair26R-IN-01 for the session function's own body, fixed in repair round 16 | repair-26 |

### Repair round 26 request

- Previous revision: 7a9f8f8d580366dca333a4bf4fe649178b039d23 (repair-25). Scope: 4 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md), with repair-25 R.md as required reading.
- Fix: f826422; record 91569c0 (repair round 15).
- Checks at f826422 (07-RENDERED-EVIDENCE "Repair round 15"): `node --test` phase07-drivers 345/345, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged at f826422 (`repositorySha256=4fb2e769f3f8…`, `sourceInputsSha256 eb90a4c85887…`, `modules=423 valid=180`), so no rebind. `phase07.headless` was not rerun: C: was below its free-space minimum, and the change touches only the hub reveal path. No C# changed, so the strict build, Tier 1 and the verification cases were not rerun; no game window.
- Findings under adjudication (lane R): repair25R-WR-01, repair25R-WR-02, repair25R-IN-01. The request file's `adjudicate` list is empty; the reviewer adjudicated them from the required reading of repair-25 R.md and the records.
- Request file: .local/temp/phase07-review/repair-26/request.json (ignored), revision 91569c002ebe3b16c49a93e81101b31de7205374, depth deep.

## 07-31 repair round 26 review

**Status: reviewed (2026-12-05), `issues_found`; both findings are fixed and were accepted in repair-27 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-25 fixes as `git diff 7a9f8f8 91569c0` over 4 paths at deep depth. It resolved all three (the reveal reads its clips once per step, the wiring test fails on the defect it guards, repair25R-WR-02 is fixed), and raised one warning (repair26R-WR-01, P2) and one info (repair26R-IN-01, P3), disposed below.

### Repair round 26, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-26/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-26
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T18:00:00Z
depth: deep
revision: 91569c002ebe3b16c49a93e81101b31de7205374
base_revision: 7a9f8f8d580366dca333a4bf4fe649178b039d23
files_reviewed: 4
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 1
  info: 1
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 26, lane R: review of repair round 15 (repair25R-WR-01, WR-02, IN-01)

**Scope.** This review covers `git diff 7a9f8f8 91569c0` over the four lane-R paths: commit f826422 (the driver change and two driver tests) and 91569c0 (records). I traced:
- `revealNested`, its `clips` and `page` closures, `coveredTarget`, `uncoveredClips`, `innerClips`, `controlClick`, `requireUnclipped` and `revealGeometry` in `scenarios.cjs`;
- the session's `geometry` literal (:1298), `ancestorBars` (:1306) and `clippingRects` (:1319);
- the Run 1 driver's `clickControl`, `clippingRects`, `requireUnclipped` and `reveal` (`git show 58d9439:…/scenarios.cjs`, :1266-1335);
- the hub callers that reveal: `select`, `option` and `transport` in `phase06-inspection.cjs:242-244`, which click under `characterScroll` (`…/Character/Controls`);
- the character scroll in `CharacterPreview.cs:188-197` (a 260 × 320 `ScrollContainer`) and `InspectionShell.cs:28` (`Preview/Surface` clips);
- every test geometry that supplies `ancestorBars` (`phase07-drivers.test.cjs` :2945, :3200, :3579).

No game window was opened and no tracked file was edited. Mutations were applied to an in-memory copy of `scenarios.cjs` placed in `require.cache`. The tree was clean at 91569c0 at the start and at the end.

## What holds

- **The reveal reads its clips once per step.** Each axis iteration reads `bounds`, `controlBounds(inner)` and one `clippingRects(node)`. `coveredTarget` then passes that read to `ancestorBars(node, all)`.
  - The session's `ancestorBars` uses `clips ?? await clippingRects(node)`, so it does not read the clips again.
  - In the test's counting model the cost is 2 × (4 + n + b) + (3 + n + b): 17 snapshots and 3 clip reads at n = 2, b = 0. The test asserts exactly that, and my script (`scratchpad/r26/count.cjs`) gives the same.
- **No stale clip data.**
  - Within one step, nothing awaits an input between the `clippingRects` read and the `ancestorBars` visibility read.
  - Between steps, `page` runs after `coveredTarget`, and the next iteration reads everything fresh. A nested `page` calls `revealNested` on the bar, which has its own reads. The outer reveal at :1609 reads fresh as well.
  - A mutation that caches the first read across steps (`stale-clips`) fails 7 tests, among them the Run 4 and Run 6 nested scenes and subtest 4.
- **Nested reveals still page from the inner scroll's clips.** `shown` is still `innerClips(all, inner)`. A mutation that drops the filter (`no-inner-filter`) fails 3 tests (the Run 6 scene and the reveal-geometry record).
- **Click points and covered/clipped decisions are unchanged.**
  - `controlClick` is untouched.
  - `coveredTarget` gets the same `clips` argument (`shown`) as before.
  - Its bars come from the same full `clippingRects(node)` that `ancestorBars(node)` used to read itself.
  - The point is (230,150) at both revisions, with or without a shown bar.
- **Equivalent mutation, not a gap.** Passing `shown` instead of `all` to the bars (`shown-to-bars`) passes all 345 tests, and that is expected. `uncoveredClips(clips, bars)` keeps only bars whose ancestor is one of `clips`, so an outer scroll's bars cannot change a nested `coveredTarget` decision (except for a target under 2 px wide). No production caller passes a nested `scroll` list any more, because the UIH reach rows use the wheel under D-40, so this has no traffic effect either.
- **The tests fail on the defects they guard.**
  - With 7a9f8f8's `scenarios.cjs` (`old`), subtest 4 fails. The same happens when only `coveredTarget`'s `all` argument is dropped (`drop-all-arg`).
  - I replayed the wiring test's parser on source variants (`scratchpad/r26/wiring.cjs`):
    - the pre-F58 entry `node => ancestorBars(node)` fails, and so does `(node,clips) => ancestorBars(node)`;
    - the property shorthand `ancestorBars,` passes, which is correct because it forwards both arguments;
    - a reformatted `const geometry = {` fails loudly ("no literal"), so the test does not pass vacuously.
  - The only vacuous pass I found is a later reassignment of `geometry.ancestorBars` outside the literal. That is contrived.
- **repair25R-WR-02 is fixed.**
  - The F58 cause cell reads "inferred … no byte count".
  - The 1 813 against 1 793 comparison is stated and correct (259 × 7, 163 × 11).
  - The back-to-back premise is an assumption in the record (:1204) and in the `controlClick` comment (:1492-1494). Both say that the separate recheck against a fresh read is dropped.

## Warnings

### repair26R-WR-01: Reveal parity with Run 1 holds only for a scroll with no shown bar. The character scroll that the F58 rows reveal shows its vertical bar, so their reveal + click still costs 20 snapshots against Run 1's 17 (P2)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1252`: "A reveal-driven click now costs what it cost in the Run 1 driver, 2 × (4 + n + b) + (3 + n + b) for n clips and b shown bars, not less."
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1277`: "Click traffic is now at Run 1's level for reveal clicks and below it for plain clicks".
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1204`: "Repair round 15 brings it back to 17."
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:683` (round-15 Limits): "reveal clicks are back at Run 1's cost, not below".
- Commit subject f826422: "a click through a scroll costs 17 snapshots as in Run 1".

**Issue.**
1. **The formula does not equal Run 1's cost in general.** Run 1's reveal and click read no bars. By its code (58d9439 :1266-1335) a reveal plus click costs 2 × (3 + n) + (1 + 2 × (1 + n)) = 9 + 4n, whatever b is. The current cost is 11 + 3n + 3b. The two are equal only when n = 2 + 3b, so at n = 2 only when b = 0.

   Measured with the real `revealNested` and `controlClick` (`scratchpad/r26/count.cjs`, single scroll, no paging):

   | n, b | 91569c0 | 7a9f8f8 | Run 1 |
   | --- | --- | --- | --- |
   | 2, 0 | 17 | 23 | 17 |
   | 2, 1 | 20 | 26 | 17 |
   | 1, 0 | 14 | 18 | 13 |
   | 1, 1 | 17 | 21 | 13 |

2. **The real F58 rows have b = 1.**
   - The reveal clicks of CHARACTER-PREVIEW and the held-out rows (`select` and `transport`, `phase06-inspection.cjs:242-244`) target `…/Character/Controls/Slots/<name>/…`.
   - Their clipping ancestors are `Character/Controls`, a `ScrollContainer` whose `clip_contents` the overflow row checks as true (`phase06-inspection.cjs:461`), and `Preview/Surface` (`InspectionShell.cs:28`). That makes n = 2.
   - `Controls` is 260 × 320 (`CharacterPreview.cs:188-194`) and its selectors overflow it. Phase 6 R2a-9 needed track pages to reach `left/Select`, and the overflow row pages its `_v_scroll`. So its vertical bar is shown.
   - `Controls/_v_scroll` is not an ancestor of the target, so `ancestorBars` returns it: b = 1.
   - Each such click therefore costs 20 snapshots against Run 1's 17, about 18 % more. Before this round it cost 26, and at 4e90e7b 32.

   The record does give "26 against 20 with a shown bar" (:1256), but it never sets 20 against Run 1. Its Limits generalize the no-bar figure into "at Run 1's level for reveal clicks". That is the same kind of overclaim as repair25R-WR-01, now moved from the no-bar model to the real scene. The next full selected-set run (about 5.5 h) is the only proof of the cap, and the records give parity with Run 1 as the reason to expect it to fit.

**Fix.** Do one of the following:
- **Correct the records.** State the cost for the scene the F58 rows actually reveal (n = 2 with the character scroll's bar shown): 20 against Run 1's 17. Replace "costs what it cost in the Run 1 driver … for n clips and b shown bars" with "equals Run 1's 17 only at n = 2 and b = 0". Change both Limits lines and the 07-RENDERED-EVIDENCE :1204 sentence to match.
- **Or remove the remaining excess.**
  - When the horizontal loop breaks at attempt 0, no input has run since its reads. The first vertical iteration can reuse that `target`, `clip`, `{all, shown}` and the bars `coveredTarget` read, under the same back-to-back assumption the record already accepts.
  - This saves 4 + n + b snapshots per reveal that does not page horizontally: 13 at n = 2, b = 1, which is below Run 1.
  - Add a counting subtest with `scene(true)` that asserts the shown-bar figure.

## Info

### repair26R-IN-01: The wiring test covers the session lambda but not the session's `ancestorBars` body, which is what actually skips the read (P3)

**File:**
- `src/godot-game/tools/asset-pipeline/scenarios.cjs:1307`: `const candidates=(clips ?? await clippingRects(node))`.
- `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:3625-3660`.

**Issue.** `SessionGeometry_AncestorBars_ForwardsTheClips` proves that the geometry entry passes the clips on. Whether the session's `ancestorBars` then uses them is still untested.
- A mutation that makes that body ignore its argument (`candidates=(await clippingRects(node))`, `inner-ignores-clips`) passes all 345 tests.
- In the live session that mutation would restore one extra clip read per click and per reveal axis: 23 snapshots per reveal + click at n = 2, b = 0.
- Every hand-written test geometry has its own `ancestorBars`, and :2945 and :3200 ignore the second argument. So no test runs the session's function.

The record's Limits says "the session itself is not run window-free". The SUMMARY's "asserts the clips reach it" is accurate, so this is a residual coverage gap and not an overclaim.

**Fix.** This is optional. Extend the source-level test to the `async function ancestorBars(node,clips)` body: assert that its candidate list is built from `clips ??`. Alternatively, extract the candidate computation as a pure exported function, test that, and note the remaining gap in Limits.

## Checks actually run (at 91569c0, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 345/345 pass.
- `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs`: 164/164 pass.
- `ac08-bindings.cjs --check`: `PASS ac08-bindings 91569c002ebe rows=711 checked=393 sourceStages=25 callers=6 repositorySha256=4fb2e769f3f8a7bf…` (unchanged).
- `current-replay.cjs --check`: `PASS current-replay 57 historical, 25 changed, 40 added; sourceInputsSha256 eb90a4c85887f54e…` (unchanged).
- `asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- Mutation runs (`scratchpad/r26/mutate.cjs`, in-memory `require.cache` substitution; the tracked file was not touched):

  | Mutation | Result |
  | --- | --- |
  | `none` | 345/345 pass |
  | `old` (7a9f8f8) | 2 fail (subtest 4 and its parent) |
  | `drop-all-arg` | 2 fail |
  | `stale-clips` | 7 fail |
  | `no-inner-filter` | 3 fail |
  | `shown-to-bars` | 0 fail (equivalent, see above) |
  | `inner-ignores-clips` | 0 fail (IN-01) |

- `scratchpad/r26/count.cjs`: the snapshot table in WR-01, at 91569c0 and 7a9f8f8. The Run 1 column is derived by hand from 58d9439's closure-internal code, which cannot be loaded outside a session.
- `scratchpad/r26/wiring.cjs`: the wiring test's parser replayed on the source variants listed above.

The scratchpad is `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r26\`.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build and no Tier 1 run. No C# changed.
- I did not re-run the acceptance-criteria command, so "the same 29 rows as round 14" is the executor's.
- b = 1 for the character Select clicks is inferred from the scene code, the overflow row and Phase 6 R2a-9; no window-free read of the live bar exists.
- The snapshot counts are a counting model, not bytes, so whether a full 18-row hub session fits the 256 MiB cap is shown only by the next full selected-set run.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T18:00:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 26 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 1, total 2, necessity 0, matching its `repair26R-WR-01` and `repair26R-IN-01` headings. The body above is verbatim.
- Reviewed revision 91569c002ebe3b16c49a93e81101b31de7205374, base 7a9f8f8d580366dca333a4bf4fe649178b039d23, 4 files.
- Adjudication copied into the repair round 25 table: repair25R-WR-01, repair25R-WR-02 and repair25R-IN-01 read "Accepted in round" repair-26.
- Both findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 16. A fresh round (repair-27) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair26R-WR-01 | P2 | Fixed | src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | 3f559eb, 7dc8979 | A horizontal reveal step that pages nothing hands its reads (target, scroll, clips and the ancestor bars, read at most once and only when `coveredTarget` needs them) to the first vertical step; after any page every step reads afresh. Two counting subtests in `ControlClick_OneClick_ReadsItsClipsOnce` ("a reveal that pages nothing and its click cost 11 snapshots, Run 1 17"; "with the scroll bar shown a reveal and its click cost 13 snapshots, Run 1 17") fail with 91569c0's driver; a third ("after a horizontal page the vertical step reads afresh") asserts the clip reads `[row, _h_scroll, row, row]`. The round-14 and round-15 "at Run 1's level" sentences are corrected in place, and the f826422 subject's overstatement is recorded. Follow-ups repair27R-WR-01, IN-01 and IN-03 were fixed in repair round 17 | repair-27 |
| repair26R-IN-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 3f559eb | `SessionAncestorBars_GivenClips_DoesNotReadThemAgain` cuts the session's `async function ancestorBars(node,clips)` out of `scenarios.cjs`, runs it with spies and asserts that given clips are not read again; it fails when the session body ignores its clips | repair-27 |

### Repair round 27 request

- Previous revision: 91569c002ebe3b16c49a93e81101b31de7205374 (repair-26). Scope: 4 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md), with repair-25 and repair-26 R.md as required reading.
- Fix: 3f559eb; record 7dc8979 (repair round 16).
- Checks at 3f559eb (07-RENDERED-EVIDENCE "Repair round 16"): `node --test` phase07-drivers 350/350, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged at 3f559eb (`repositorySha256=4fb2e769f3f8…`, `sourceInputsSha256 eb90a4c85887…`, `modules=423 valid=180`), so no rebind. Mutation runs as tabled in the record. No rendered, headless or LAN run: C: was below its free-space minimum. No C# changed, so the strict build, Tier 1 and the verification cases were not rerun; no game window.
- Findings under adjudication (lane R): repair26R-WR-01, repair26R-IN-01 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-27/request.json (ignored), revision 7dc897923afda2e03b9f7ad7fb65cc291afffd24, depth deep.

## 07-31 repair round 27 review

**Status: reviewed (2026-12-05), `issues_found`; all four findings are fixed and were accepted in repair-28 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-26 fixes as `git diff 91569c0 7dc8979` over 4 paths at deep depth. It resolved both (the counting claims hold for a reveal that pages nothing, repair26R-IN-01 is fixed), and raised one warning (repair27R-WR-01, P2) and three info items (repair27R-IN-01 to IN-03, P3), disposed below.

### Repair round 27, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-27/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-27
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T21:00:00Z
depth: deep
revision: 7dc897923afda2e03b9f7ad7fb65cc291afffd24
base_revision: 91569c002ebe3b16c49a93e81101b31de7205374
files_reviewed: 4
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 1
  info: 3
  total: 4
  necessity: 0
status: issues_found
```

# Phase 7 repair round 27, lane R: review of repair round 16 (repair26R-WR-01, IN-01)

**Scope.** This review covers `git diff 91569c0 7dc8979` over the four lane-R paths: commit 3f559eb (the driver change and its tests) and 7dc8979 (records). I traced:
- `revealNested`, its new `read` closure, the `unpaged` hand-off and the per-step `bars` cache;
- `coveredTarget`, which is now synchronous, and its two callers;
- `controlClick`, `requireUnclipped`, `uncoveredClips` and `innerClips`;
- the session's `geometry` literal, `ancestorBars(node,clips)` and `clippingRects` (`scenarios.cjs:1297-1330`);
- the Run 1 driver's `clickControl`, `requireUnclipped` and `reveal` (`git show 58d9439:…/scenarios.cjs`, :1266-1336);
- the hub reveal callers `select` and `transport` under `characterScroll` (`phase06-inspection.cjs:107, 242-244, 460-462`);
- Phase 6 R2a-9 (`06-RENDERED-EVIDENCE.md:308`).

No game window was opened, and no tracked file was edited. Mutations were applied to an in-memory copy of `scenarios.cjs`, put in `require.cache`. `fs.readFileSync` was patched for the source-reading test. The tree was clean at 7dc8979 at the start and at the end.

## What holds

- **The hand-off is sound in every case I could construct.**
  - The horizontal loop leaves only through `break` on `direction===0` or by throwing at attempt 20. So `unpaged` is set only when attempt 0 paged nothing, and then no `act` ran since that step's reads.
  - The horizontal step reads exactly what a fresh vertical step reads: the same `edgeBand(controlBounds(node), edge, across)`, `controlBounds(inner)`, `clippingRects(node)` and `innerClips` filter. So the vertical step lacks no data.
  - When `unpaged` is set, `step.bars()` has always been awaited, because `direction===0` short-circuits into `coveredTarget`. The vertical step's `bars()` is therefore the cached read, as the comment says.
  - A nested `page` recurses into a separate `revealNested` call with its own `unpaged`. The outer reveal after the inner one (:1617) reads afresh. `budget()` is not an input.
- **Click points and covered/clipped decisions are unchanged whenever the reused reads agree with fresh ones.**
  - `coveredTarget(target,shown,across,bars)` gets the same `shown`, and its bars come from the same unfiltered `all` as at 91569c0.
  - A geometry without `ancestorBars` gives `[]`, and `!bars.length` returns false, as the old early return did.
  - `controlClick` is untouched. The point is (230,150) in every counting case.
  - `coveredTarget` is not exported and has no other callers.
- **The counting claims are right for a reveal that pages nothing.** `scratchpad/r26/count.cjs`, run against 7dc8979 with the real `revealNested` and `controlClick`, gives these results; each has 2 clip reads and point (230,150):

  | n, b | 7dc8979 |
  | --- | --- |
  | 2, 0 | 11 |
  | 2, 1 | 13 |
  | 1, 0 | 9 |
  | 1, 1 | 11 |

  This matches the record's table (:1293-1299), with Run 1 at 9 + 4n.
- **The claim also holds for vertically paging reveals, which the F58 rows mostly are** (`scratchpad/r27/paging.cjs`). I used two clips, b = 1, `scrollRange` as one snapshot, and Run 1 derived from 58d9439:

  | Vertical pages k | 0 | 1 | 2 | 3 |
  | --- | --- | --- | --- | --- |
  | 7dc8979 | 13 | 25 | 35 | 45 |
  | Run 1 | 17 | 27 | 37 | 47 |

  So "below Run 1" survives vertical paging. A reveal that pages horizontally (31/42/53 against 27/37/47) stays above Run 1. The records do not claim otherwise ("costs what it cost at 91569c0"), and no F58 row pages horizontally.
- **repair26R-IN-01 is fixed.** `SessionAncestorBars_GivenClips_DoesNotReadThemAgain` cuts the real `async function ancestorBars(node,clips)` out of the source and runs it with spies.
  - Two mutations each fail the new subtest and its parent: `inner-ignores-clips` (`candidates=(await clippingRects(node))`) and `inner-reads-and-uses-clips` (an unconditional `clippingRects` read whose result is unused when clips are given).
  - The test cannot pass vacuously:
    - a missing or duplicated header fails its `assert.notEqual` or `assert.equal`;
    - a new free variable in the body raises a ReferenceError;
    - the snapshot assertion proves that the candidates come from the given clips.
- **The new counting subtests fail on the defects they guard.**
  - 91569c0's `scenarios.cjs` (`prev`) fails both counting subtests and their parent.
  - A per-call bars read (`bars-uncached`) fails the same three.
  - Reuse after any break (`always-reuse`) and setting `unpaged` before the covered check and the page (`set-before-cover`) both fail the freshness subtest.
  - The subtests are not vacuous. `act` throws, so the counting subtests prove that no page ran. `scene(true)` returns a real shown bar (b = 1) that does not cover the row.
- **The round-14 and round-15 corrections are accurate.**
  - At :1204, :1228, :1252 and :1277, and in SUMMARY :683, the f826422 figures (17 without a bar, 20 with one, against 17) are correct.
  - The "n = 2 + 3b" equality condition is correct.
  - Run 1's "with or without a shown bar" is correct, because 58d9439 reads no bars.
  - Every new correction is marked "corrected in repair round 16", and the f826422 commit subject is corrected in the record rather than rewritten.

## Warnings

### repair27R-WR-01: The hand-off's reset after the first vertical step is untested. Dropping `unpaged=null` passes all 350 tests, yet it turns every reveal that pages only vertically, the F58 character-selector path, into 20 track clicks and `INSPECTION_SCROLL_REQUIRED` (P2)

**File:**
- `src/godot-game/tools/asset-pipeline/scenarios.cjs:1610-1611`: `const step=unpaged ?? await read(), …; unpaged=null;`
- `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:3629-3648`: the only freshness subtest, which pages horizontally.
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1289` and `:1312`.

**Issue.**
1. **The new state has an unguarded exit.** `unpaged` is consumed by the first vertical iteration. If the reset at :1611 is lost or moved (for example, folded into the `??` expression, or into the `direction===0` branch), every later vertical iteration reuses the pre-page read. The target then still looks below the view, so the reveal pages again for each of its 20 attempts and throws.
2. **I confirmed this with the real driver** (`scratchpad/r27/probe.cjs`). The scene is a row 300 px below the view, no horizontal page needed, and an `act` that scrolls it into view:
   - at 7dc8979: 1 page, point (230,240);
   - with the reset removed (`keep-unpaged`): 20 pages, then `INSPECTION_SCROLL_REQUIRED /root/Hub/Outer/Inner/Row clipHeight=300 centerFromClipTop=440down,440down,…`.
3. **No test catches it.** `keep-unpaged` passes 350/350 (`scratchpad/r27/mutate.cjs`).
   - Every existing test that pages vertically (the Run 4, Run 5 and Run 6 scenes) pages horizontally first, so `unpaged` is never set there.
   - The new freshness subtest also pages horizontally.
4. **This is the production path this round optimizes.** The F58 rows' `select` and `transport` reveal under `Character/Controls`, which only pages vertically. Phase 6 R2a-9 reached `Ammunition` and `BowSubject` by vertical track pages.
5. **The record overstates the coverage.**
   - It says "After any page every step reads afresh" (:1289).
   - It lists "the vertical step reuses the horizontal reads after a page too → 2 fail" (:1312) as if freshness were covered.
   - Only freshness after a horizontal page is proven.

**Fix.**
- Add a subtest next to "after a horizontal page the vertical step reads afresh". Put the row below the scroll (for example `rect(130, 430, 200, 40)`), and have `act` move it into view after one `_v_scroll` click. Assert:
  - one page;
  - clip reads `[row, '/root/Hub/Outer/_v_scroll', row]`, where the first read is shared by both axes and the last is the fresh read after the page;
  - the click point.
- Add `keep-unpaged` to the record's mutation table, and scope the freshness sentence to what the tests prove until then.

## Info

### repair27R-IN-01: The corrected sentences give the no-page figure as the F58 rows' cost without saying "pages nothing" (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1204`: "Repair round 16 brings it to 11 without a shown bar and 13 with one".
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1228`, the same sentence.
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1297`: the "2, 1 (the F58 rows) | … | 13" row.
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:694`: "one shown bar (the F58 rows) … now 13".

**Issue.**
- The F58 rows' Select reveals usually page vertically (R2a-9), so 13 is their floor and not their cost. That is 25, 35 or 45 at 1, 2 or 3 pages (`paging.cjs`).
- "Below Run 1" still holds there: Run 1 costs 27, 37 and 47. So this is imprecise wording, not a false conclusion.
- The Limits at :1331 and the commit subject do say "pages nothing". The four places above do not.

**Fix.**
- Add "for a reveal that pages nothing" to the four places.
- Optionally add the vertical-paging comparison (for the character scroll, whose bar has two clips and no other shown bar: 11k + 15 against 12k + 17 for k pages, by hand from the session costs; the model scene in `paging.cjs`, whose bar has one clip, gives 10k + 15 against 10k + 17), and the fact that a horizontally paging reveal stays above Run 1.

### repair27R-IN-02: The record says `ControlClick_OneClick_ReadsItsClipsOnce` "now has five subtests"; it has six (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1305`.

**Issue.** Three click subtests were kept. The round-15 reveal subtest was replaced by three new ones (two counting subtests and one freshness subtest). That makes six, and `node --test --test-name-pattern=ControlClick_OneClick_ReadsItsClipsOnce` lists six. The 345 to 350 total is consistent with six (−1 + 3, plus the new test and its 2 subtests).

**Fix.** Change "five" to "six".

### repair27R-IN-03: The per-step bars cache is not pinned. Hoisting `let bars` out of `read` passes all 350 tests (P3)

**File:** `src/godot-game/tools/asset-pipeline/scenarios.cjs:1574-1578`.

**Issue.** The comment says that the bars are "read on demand, at most once, from the step's unfiltered clips". The mutation `hoist-bars` moves `let bars;` from inside `read` to the enclosing function. With it, every step after a page would judge `coveredTarget` against the bars read before the page, and it passes 350/350.
- No test changes ancestor-bar geometry or visibility across a page. The Run 5 library bars are fixed.
- Today the structure keeps the cache per step, so this is a guard gap, not a defect.

**Fix.** This is optional. In the new vertical-page subtest from WR-01, count `ancestorBars` calls: 1 before the page and 1 after. Alternatively, let the scene's bar appear or move after the page and assert that the post-page decision uses it.

## Checks actually run (at 7dc8979, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 350/350 pass.
- `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs`: 164/164 pass.
- Mutation runs (`scratchpad/r27/mutate.cjs`). They use in-memory `require.cache` substitution, plus an `fs.readFileSync` patch for the source-reading test. The tracked file was not touched.

  | Mutation | Result |
  | --- | --- |
  | `none` | 350/350 pass |
  | `prev` (91569c0) | 3 fail (both counting subtests, parent) |
  | `bars-uncached` | 3 fail (same) |
  | `always-reuse` | 2 fail (freshness subtest, parent) |
  | `set-before-cover` | 2 fail (same) |
  | `inner-ignores-clips` | 2 fail (session subtest, parent) |
  | `inner-reads-and-uses-clips` | 2 fail (same) |
  | `reuse-stale-shown` (reuse at every vertical step) | 5 fail (Run 4 and Run 5 scenes) |
  | `clips-filter-dropped` | 3 fail (Run 6 scene, reveal geometry) |
  | `keep-unpaged` | 0 fail (WR-01) |
  | `hoist-bars` | 0 fail (IN-03) |
  | `bars-from-shown` | 0 fail (equivalent, as found in repair-26) |

- Snapshot and behaviour scripts:
  - `scratchpad/r26/count.cjs` gives the no-page table above.
  - `scratchpad/r27/paging.cjs` gives the paging tables; the Run 1 column is derived by hand from 58d9439's closure code.
  - `scratchpad/r27/probe.cjs` gives the vertical-only reveal at 7dc8979 and with `keep-unpaged`.

The scratchpad is `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r27\`.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build, no Tier 1 run and no `--check` binding run. No C# changed.
- I did not re-run the acceptance-criteria command, `edge-check.cjs` or the round-14 tool set, so those figures are the executor's.
- All snapshot counts come from the counting model, not bytes. b = 1 and "the F58 rows page only vertically" are inferred from the scene code, the overflow row and R2a-9. Whether a full 18-row hub session fits the 256 MiB cap is shown only by the next full selected-set run.
- The reuse rests on the stated back-to-back assumption. `Character/Controls` has `FollowFocus = true` (`CharacterPreview.cs:188-193`). A deferred follow-focus scroll from the previous click, still settling when the reveal starts, is the kind of motion that assumption excludes. Before this round the vertical step's fresh read could still observe it; it no longer can.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T21:00:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 27 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 3, total 4, necessity 0, matching its `repair27R-WR-01`, `repair27R-IN-01`, `repair27R-IN-02` and `repair27R-IN-03` headings. The body above is verbatim.
- Reviewed revision 7dc897923afda2e03b9f7ad7fb65cc291afffd24, base 91569c002ebe3b16c49a93e81101b31de7205374, 4 files.
- Adjudication copied into the repair round 26 table: repair26R-WR-01 and repair26R-IN-01 read "Accepted in round" repair-27.
- The findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 17. A fresh round (repair-28) adjudicated them; the executor wrote no acceptance of its own. The new tests pass at 3f559eb's driver, so no driver code changed.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair27R-WR-01 | P2 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs | dcd0aa9 | Subtest "a reveal that pages only vertically reads afresh after its page" in `ControlClick_OneClick_ReadsItsClipsOnce`: the row at `rect(130, 430, 200, 40)` is paged into view by one `_v_scroll` track click at (496,382); asserts the clip reads `[row, _v_scroll, row, row]` and the click point (230,150). With the `unpaged=null` reset removed (`keep-unpaged`) 3 tests fail | repair-28 |
| repair27R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | f01a678 | none (records only). 13 snapshots is the F58 rows' minimum, when nothing pages; the vertical paging figures are added and each corrected sentence is marked "corrected in repair round 17". The two-clip figures were corrected again in repair round 18 (repair28R-IN-03) | repair-28 |
| repair27R-IN-02 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | f01a678 | none (records only). The round-16 subtest count reads six, not five; with round 17's two it is eight | repair-28 |
| repair27R-IN-03 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs | dcd0aa9 | Subtest "each reveal step reads its own bars: one before the page and one after" asserts the `ancestorBars` reads `[row, _v_scroll, row, row]`; with `let bars` hoisted out of `read` (`hoist-bars`) the reads are `[row, _v_scroll, row]` and 2 tests fail | repair-28 |

### Repair round 28 request

- Previous revision: 7dc897923afda2e03b9f7ad7fb65cc291afffd24 (repair-27). Scope: 4 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md), with repair-25 to repair-27 R.md as required reading.
- Test: dcd0aa9; record f01a678 (repair round 17). `scenarios.cjs` unchanged.
- Checks at dcd0aa9 (07-RENDERED-EVIDENCE "Repair round 17"): `node --test` phase07-drivers 352/352, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged at dcd0aa9 (`repositorySha256=4fb2e769f3f8…`, `sourceInputsSha256 eb90a4c85887…`, `modules=423 valid=180`), so no rebind. Twelve mutation runs as tabled in the record. No rendered, headless or LAN run: C: was below its free-space minimum. No C# changed, so the strict build, Tier 1 and the verification cases were not rerun; no game window.
- Findings under adjudication (lane R): repair27R-WR-01, repair27R-IN-01, repair27R-IN-02, repair27R-IN-03 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-28/request.json (ignored), revision f01a6782cae678e12ceb0d39122bce625d9fa01f, depth deep.

## 07-31 repair round 28 review

**Status: reviewed (2026-12-05), `issues_found`; all three findings are fixed and were accepted in repair-29 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-27 fixes as `git diff 7dc8979 f01a678` over 4 paths at deep depth. It resolved all four (repair27R-WR-01 and IN-03 fixed with non-vacuous subtests, the figures and subtest counts right, the mutation table reproduced), and raised three info items (repair28R-IN-01 to IN-03, P3), disposed below.

### Repair round 28, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-28/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-28
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T00:25:06Z
depth: deep
revision: f01a6782cae678e12ceb0d39122bce625d9fa01f
base_revision: 7dc897923afda2e03b9f7ad7fb65cc291afffd24
files_reviewed: 4
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 3
  total: 3
  necessity: 0
status: issues_found
```

# Phase 7 repair round 28, lane R: review of repair round 17 (repair27R-WR-01, IN-01, IN-02, IN-03)

**Scope.** This review covers `git diff 7dc8979 f01a678` over the four lane-R paths: dcd0aa9 (two subtests) and f01a678 (records). `scenarios.cjs` is byte-identical at 3f559eb, 7dc8979 and f01a678, so no driver code changed. I traced:
- the two new subtests and their `belowRow` scene against `revealNested` (`scenarios.cjs:1563-1625`), `controlClick` (:1482-1508) and the per-step `read` closure (:1574-1579);
- Run 1's `clickControl`, `requireUnclipped` and `reveal` (`git show 58d9439:…/scenarios.cjs`, :1266-1339), to check the executor's correction of the horizontal-paging cost;
- which hub-session rows reveal through a scroll (`phase06-inspection.cjs:127-244, 458-505`), and the Phase 6 record of the UI-COLLECTIONS.overflow reveal (`06-RENDERED-EVIDENCE.md:423`, cause E, f403644);
- the Run 8 F58 row (`07-RENDERED-EVIDENCE.md:1186`) and the definition of "the F58 rows" (:1292).

No game window was opened, and no tracked file was edited. Mutations were applied to in-memory copies of `scenarios.cjs`, put in `require.cache`, with `fs.readFileSync` patched for the source-reading test. The tree was clean at f01a678 at the start and at the end.

## What holds

- **repair27R-WR-01 is fixed.** The subtest "a reveal that pages only vertically reads afresh after its page" fails on the defect it guards, and it is not vacuous.
  - `keep-unpaged` (the reset at :1611 removed) fails both new subtests and their parent (3). The `act` assertion `pages.length === 1` throws at the second page. Without it, the reveal would page 20 times and throw.
  - A new variant, `reset-in-return` (the reset moved into the `direction===0` branch, one of the shapes repair-27 named), also fails 3.
  - The subtest pins both halves of the hand-off:
    - `seen` = `[row, _v_scroll, row, row]` proves that the first vertical step reused the horizontal read. `no-reuse` gives an extra `row` read and fails 4 (both counting subtests, this one, and the parent).
    - The read after the page proves that the next step reads afresh.
  - I traced the assertions by hand and they hold: the page is at (496,382), because the bar is at 100 + 300 − 18 and x is 492 + 8/2. The click point is (230,150).
- **repair27R-IN-03 is fixed.** The subtest "each reveal step reads its own bars" fails 2 under `hoist-bars`. The actual reads are `[row, _v_scroll, row]`, as the SUMMARY says. A variant that hoists `bars` but clears it before each horizontal page (`hoist-bars-reset-on-hpage`) fails the same 2.
  - The subtest detects a hoist only by the number of calls: the scene shows no bar, so the stale and fresh bars are both `[]`. That is enough for this mutation.
- **The figures repair-28 asked about are accurate.** `r28/paging.cjs`, run against the f01a678 driver, gives:

  | Vertical pages k | 0 | 1 | 2 | 3 |
  | --- | --- | --- | --- | --- |
  | f01a678, one-clip bar | 13 | 25 | 35 | 45 |
  | Run 1 (10k + 17), one-clip bar | 17 | 27 | 37 | 47 |
  | f01a678, two-clip bar (`paging2.cjs`) | 13 | 26 | 37 | 48 |
  | Run 1 (12k + 17), two-clip bar | 17 | 29 | 41 | 53 |

  This matches the round-17 table (:1355-1358), the 11k + 15 against 12k + 17 sentence (:1360) and SUMMARY :710.
- **The executor's correction of the horizontal-paging cost is right.** My own repair-27 R.md was wrong here.
  - In 58d9439, `clickControl` takes `clips = firstRow || across ? [] : await clippingRects(node)` (:1275). A horizontal track click therefore costs only its bounds and the `requireUnclipped` read: 1 + (1 + n_bar) = 3.
  - Run 1's horizontal reveal plus click is then (k + 2)(3 + n) + 3k + 7 = 8k + 17. That is 25, 33 and 41 snapshots, not 27, 37 and 47.
  - The current driver costs 11k + 20: 31, 42 and 53, the same as 91569c0 (`paging.cjs` against 91569c0's copy). So the round-16 sentence "a reveal that pages horizontally costs what it cost at 91569c0" (:1301, :1333) is true.
  - The current driver is above Run 1 by 3k + 3 here: 6, 9 and 12 snapshots. See IN-01 for whether this matters to the cap.
- **The subtest counts are right.** `node --test --test-name-pattern=ControlClick_OneClick_ReadsItsClipsOnce` lists eight subtests. That is the six from round 16 plus the two new ones, which also explains the total going from 350 to 352. The record's corrections from five to six (:1305) and then to eight are correct.
- **The mutation table (:1365-1378) reproduces exactly.** Every row gives the recorded count at f01a678: none 352/352, keep-unpaged 3, hoist-bars 2, prev 4, bars-uncached 3, always-reuse 2, set-before-cover 2, inner-ignores-clips 2, inner-reads-and-uses-clips 2, reuse-stale-shown 8, clips-filter-dropped 3, bars-from-shown 0.
  - A minor wording point: the SUMMARY's "Twelve mutations rerun" (:712) counts the `none` baseline as one of them.
- **The round-16 corrections are marked as such, and none of them rewrites history.** Each place repair27R-IN-01 named (:1204, :1228, :1277, :1297 and SUMMARY :694) now says "pages nothing" or "minimum", and each is marked "corrected in repair round 17".

## Info

### repair28R-IN-01: The record says no F58 row pages horizontally, but UI-COLLECTIONS.overflow does. That row belongs to the same capped hub session, and its reveal now costs more than in Run 1. The excess is too small to matter for the cap, but the record does not say this (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1360`: "A reveal that pages horizontally stays above Run 1 … No F58 row is known to page horizontally."
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1333`: the round-16 Limits.
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:710-714`: horizontal paging is not mentioned.
- `src/godot-game/tests/scenarios/phase06-inspection.cjs:500-505`: `scroll-overflowed-inventory`, which runs `driver.click(…/Inventory/Scroll/_v_scroll, {scrollPage: 1, scroll: …/Art/LibraryScroll})`.

**Issue.**
1. **"The F58 rows" is defined narrowly.** At :1292 it means CHARACTER-PREVIEW and the held-out rows' `select` and `transport`. Under that definition, the sentence at :1360 is true.
2. **The 256 MiB cap applies to the whole `phase06.inspection` launch, though.** UI-COLLECTIONS.overflow is one of the ten rows F58 blocked in Run 8 (:1186), and the next full run must run it.
3. **That row pages horizontally.** Phase 6 recorded that its inventory bar "lay right of the library viewport: the reveal now pages a horizontal track first" (`06-RENDERED-EVIDENCE.md:423`, f403644).
4. **So the session contains at least one reveal that costs more than in Run 1.** From the code, with n clips and b shown bars for the target and b_h for the horizontal bar, the excess for k horizontal pages is k(2 + b_h) + 3b + 2 − n, plus 1 for the final track click's `scrollRange`. That is 3k + 3 in the model (n = 2, b = b_h = 1).
5. **The excess does not matter for the cap, by count.**
   - For a library shape such as n = 3, b = 2, b_h = 1 to 2 and k = 1 to 3, the excess is about 9 to 18 snapshots, once per attempt of one row.
   - Run 1's session made about 1 813 click snapshots, so the excess is under 1 %.
   - The F58 rows' many `select` and `transport` clicks, which do not page horizontally, each save at least 2 snapshots against Run 1.
   - The read count alone does not explain the Run 8 crossing (:1186). Whether the session fits is still shown only by the next full run, as the Limits already say.
6. **What is missing is honesty in the record, not a defect.** A reader of :1360 would conclude that horizontal paging has no bearing on the capped session.

**Fix.**
- At :1360, after "No F58 row is known to page horizontally", add that UI-COLLECTIONS.overflow, in the same session, does page horizontally (Phase 6 cause E).
- Give its excess over Run 1 (3k + 3 in the model, about 9 to 18 snapshots once per run with the library's likely shape).
- Say that this is small against the session's click traffic and against the vertical-reveal savings, and that the next full run remains the proof.
- Add one clause to the SUMMARY's round-17 Limits.

### repair28R-IN-02: No test checks that bars are read on demand. Reading them eagerly passes all 352 tests, and it puts a vertical reveal with three pages above Run 1 (P3)

**File:**
- `src/godot-game/tools/asset-pipeline/scenarios.cjs:1571-1579`: the comment says "The ancestor bars are read on demand, at most once".
- `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:3654-3691`: `belowRow`, which pages once.

**Issue.**
1. **The mutation passes the whole suite.** `bars-eager` replaces `let bars;` with `let bars=geometry.ancestorBars ? await geometry.ancestorBars(node,all) : [];`, so every reveal step reads its bars even when it pages. It passes 352/352.
2. **The new subtests cannot see it.** `belowRow` pages once, and the step that pages is the one handed over from the horizontal axis, which had already read its bars to judge `coveredTarget`. The extra read shows only when a step that reads afresh then pages, so at k ≥ 2 vertically or k ≥ 1 horizontally.
3. **It breaks the property the records now state.** With `bars-eager`, `paging.cjs` gives:
   - vertical: 25, 37 and 49 against Run 1's 27, 37 and 47 for 1, 2 and 3 pages;
   - horizontal: 33, 46 and 59 against 31, 42 and 53 at f01a678.
4. So the "25, 35 or 45" figures that round 17 wrote into four places hold only while no test protects the on-demand read. This is a gap in what the tests guard, not a defect at f01a678, of the same kind as repair27R-IN-03.

**Fix.** Give `belowRow` a two-page variant: the row at `rect(130, 730, 200, 40)`, and an `act` that moves it up 300 px per page. Assert:
- the bar reads `[row, _v_scroll, _v_scroll, row, row]`, so the fresh step that pages reads no bars;
- the clip reads `[row, _v_scroll, row, _v_scroll, row, row]`.

`bars-eager` then adds a `row` to the bar reads and fails. Add `bars-eager` to the mutation table.

### repair28R-IN-03: The in-place corrections give the one-clip-bar figures (25, 35, 45) as the F58 rows' cost, but by the record's own clip list the character bar has two clips (26, 37, 48 against 29, 41, 53) (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1204`, `:1228`, `:1333` and `:1358`.
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:694`.

**Issue.**
1. **Each of these places says** that a vertically paging reveal with the bar shown costs "25, 35 or 45 against Run 1's 27, 37 or 47". Those are the figures from `paging.cjs`, where the scroll's bar sits under one clip.
2. **The record's own data points to two clips.**
   - At :1292, the F58 rows' two clips are `Controls` and `Preview/Surface`.
   - The bar `Character/Controls/_v_scroll` is a child of the same `Controls` ScrollContainer (`CharacterPreview.cs:188-193`, where a ScrollContainer clips by default), so `clippingRects` finds the same two ancestors for it.
   - That is the two-clip shape: 26, 37 and 48 against 29, 41 and 53. :1360 gives these figures but hedges them as "may have".
3. **The conclusion is unchanged.** The two-clip shape is further below Run 1, not closer. This is a matter of precision only, and the Limits note that both shapes are covered.

**Fix.** In the four in-place sentences, give the two-clip figures as the likelier shape, or say "25 to 26, 35 to 37 or 45 to 48 against 27 to 29, 37 to 41 or 47 to 53, depending on the bar's clips".

## Checks actually run (at f01a678, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 352/352 pass. `--test-name-pattern=ControlClick_OneClick_ReadsItsClipsOnce` lists 8 subtests.
- `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs`: 164/164 pass.
- `cmp` of `scenarios.cjs` at 3f559eb and at 7dc8979 against the working tree: identical.
- Mutation runs (`r28/mutate.cjs` with `r28/extra.cjs`, in-memory substitution):

  | Mutation | Result |
  | --- | --- |
  | `none` | 352/352 |
  | `keep-unpaged` | 3 fail (both new subtests, parent) |
  | `reset-in-return` (new) | 3 fail (same) |
  | `hoist-bars` | 2 fail (bars subtest, parent) |
  | `hoist-bars-reset-on-hpage` (new) | 2 fail (same) |
  | `prev` (91569c0) | 4 fail |
  | `no-reuse` (new) | 4 fail (both counting subtests, the vertical subtest, parent) |
  | `bars-uncached` | 3 fail |
  | `always-reuse`, `set-before-cover` | 2 fail each |
  | `inner-ignores-clips`, `inner-reads-and-uses-clips` | 2 fail each |
  | `reuse-stale-shown` | 8 fail |
  | `clips-filter-dropped` | 3 fail |
  | `bars-from-shown` | 0 fail (equivalent) |
  | `bars-eager` (new) | 0 fail (IN-02) |

- `r28/paging.cjs` and `r28/paging2.cjs` against f01a678, 91569c0 and `bars-eager` gave the tables above. The Run 1 horizontal figures were derived by hand from 58d9439:1266-1339.

The scratchpad is `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r28\`.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build, no Tier 1 run and no `--check` binding run. No C# and no driver code changed.
- I did not re-run `edge-check.cjs`, `check.cjs --list` or the round-14 tool set, so those figures are the executor's.
- All snapshot counts come from the counting model, not bytes.
- Some inputs are inferences from the code and the Phase 6 record, not measurements:
  - that UI-COLLECTIONS.overflow pages horizontally, and how many pages it takes;
  - the n, b and b_h of the library's shape;
  - the character bar's two clips.
- Whether a full 18-row hub session fits the 256 MiB cap is shown only by the next full selected-set run.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T00:25:06Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 28 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 3, total 3, necessity 0, matching its `repair28R-IN-01`, `repair28R-IN-02` and `repair28R-IN-03` headings. The body above is verbatim.
- Reviewed revision f01a6782cae678e12ceb0d39122bce625d9fa01f, base 7dc897923afda2e03b9f7ad7fb65cc291afffd24, 4 files.
- Adjudication copied into the repair round 27 table: repair27R-WR-01, repair27R-IN-01, repair27R-IN-02 and repair27R-IN-03 read "Accepted in round" repair-28.
- The findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 18. A fresh round (repair-29) adjudicated them; the executor wrote no acceptance of its own. The new subtest passes at f01a678's driver, so no driver code changed.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair28R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | 57ba5e7 | none (records only). The round-17 paragraph, the round-16 Limits and the SUMMARY's round-17 Limits name UI-COLLECTIONS.overflow, which pages horizontally in the same capped hub session, its excess over Run 1 (3k + 3 in the model; 31, 42, 53 against 25, 33, 41; about 9 to 18 snapshots once per attempt with the library's estimated shape) and why it is immaterial to the cap | repair-29 |
| repair28R-IN-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 068842c | Subtest "a fresh step that pages reads no bars: two vertical pages": the row starts at `rect(130, 730, 200, 40)`; asserts two track clicks at (496,382), the clip reads `[row, _v_scroll, row, _v_scroll, row, row]`, the bar reads `[row, _v_scroll, _v_scroll, row, row]` and the click point (230,150). With the bars read eagerly in every step (`bars-eager`) 2 tests fail, in memory and written into the tracked driver (restored afterwards) | repair-29 |
| repair28R-IN-03 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | 57ba5e7 | none (records only). The character bar `Character/Controls/_v_scroll` has the rows' two clips; the in-place sentences give 26, 37 or 48 against Run 1's 29, 41 or 53 for 1, 2 or 3 vertical pages, and the one-clip figures stay only where labeled (rerun with `paging2.cjs` and hand-checked for k = 1) | repair-29 |

### Repair round 29 request

- Previous revision: f01a6782cae678e12ceb0d39122bce625d9fa01f (repair-28). Scope: 4 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md), with repair-25 to repair-28 R.md as required reading.
- Test: 068842c; record 57ba5e7 (repair round 18). `scenarios.cjs` unchanged.
- Checks at 068842c (07-RENDERED-EVIDENCE "Repair round 18"): `node --test` phase07-drivers 353/353, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged at 068842c (`repositorySha256=4fb2e769f3f8…`, `sourceInputsSha256 eb90a4c85887…`, `modules=423 valid=180`), so no rebind. Seventeen mutation runs as tabled in the record. No rendered, headless or LAN run: C: was below its free-space minimum. No C# changed, so the strict build, Tier 1 and the verification cases were not rerun; no game window.
- Findings under adjudication (lane R): repair28R-IN-01, repair28R-IN-02, repair28R-IN-03 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-29/request.json (ignored), revision 57ba5e72468d8a17cbd34b824dae430f24faf180, depth deep.

## 07-31 repair round 29 review

**Status: reviewed (2026-12-05), `issues_found`; the finding is fixed and was accepted in repair-30 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-28 fixes as `git diff f01a678 57ba5e7` over 4 paths at deep depth. It resolved all three (repair28R-IN-01 to IN-03 fixed, the new subtest not vacuous, the mutation table reproduced row for row), and raised one info (repair29R-IN-01, P3), disposed below.

### Repair round 29, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-29/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-29
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T02:10:00Z
depth: deep
revision: 57ba5e72468d8a17cbd34b824dae430f24faf180
base_revision: f01a6782cae678e12ceb0d39122bce625d9fa01f
files_reviewed: 4
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 29, lane R: review of repair round 18 (repair28R-IN-01, IN-02, IN-03)

**Scope.** This review covers `git diff f01a678 57ba5e7` over the four lane-R paths: 068842c (one subtest and the reshaped `belowRow`) and 57ba5e7 (records). `git diff --quiet f01a678..57ba5e7 -- scenarios.cjs` exits 0, so the driver is byte-identical and no driver code changed. I traced:
- the new subtest and the reshaped `belowRow` against `revealNested` (`scenarios.cjs:1563-1625`, the per-step `read` closure at :1571-1579) and `controlClick` (:1482-1508);
- Run 1's `clickControl`, `clippingRects`, `requireUnclipped` and `reveal` (58d9439, :1266-1339) for the two-clip and horizontal Run 1 figures;
- `CharacterPreview.cs:188-193` (`Controls` is a `ScrollContainer`) and `InspectionShell.cs:28` (`Preview/Surface` has `ClipContents = true`) for the character bar's two clips;
- `phase06-inspection.cjs:497-505` (`scroll-overflowed-inventory`), `06-RENDERED-EVIDENCE.md:423` (f403644, "pages a horizontal track first") and `07-RENDERED-EVIDENCE.md:1186` (the seven UI-COLLECTIONS rows among the ten F58 blocked) for the UI-COLLECTIONS.overflow wording;
- every remaining occurrence of the one-clip figures (25, 35, 45 / 27, 37, 47 / 10k) in both records.

No game window was opened and no tracked file was edited. Mutations ran on in-memory copies of `scenarios.cjs` placed in `require.cache`, with `fs.readFileSync` patched for the source-reading test (scratchpad `r29/`, copied from `r28/`). The tree was clean at 57ba5e7 at the start and at the end.

## What holds

- **repair28R-IN-02 is fixed, and the new subtest is not vacuous.**
  - `bars-eager` (every reveal step reads its bars) fails exactly the new subtest and its parent (2). The failure is the bar-read assertion: the actual reads gain a `row` between the two `_v_scroll` reads, as the record says.
  - `hoist-bars`, `hoist-bars-reset-on-hpage`, `keep-unpaged`, `reset-in-return`, `prev`, `no-reuse`, `reuse-target-only` and `reuse-stale-shown` also fail it, so it adds coverage beyond `bars-eager`.
  - I traced the assertions by hand. The row at y 730 is wholly below both clips (Inner 120-380, Outer 100-400), so the shared step pages without judging `coveredTarget`. The fresh step at y 430 is also wholly below, so it pages without reading bars. At y 130 the last step judges `coveredTarget` and reads them. Both track clicks are at (496,382), because the bar does not move. The clip reads `[row, bar, row, bar, row, row]` and the bar reads `[row, bar, bar, row, row]` follow.
- **The reshaped `belowRow` does not weaken the earlier subtests.**
  - With the defaults (430, 1), the `act` guard `pages.length <= 1` is equivalent to the old `pages.length === 1`, because `act` runs only after a push.
  - The relative move `origin[1] - 300` takes 430 to 130, the old absolute target.
  - Both earlier vertical subtests still fail under `keep-unpaged`, `reset-in-return`, `prev`, `no-reuse` and `reuse-target-only`, and the bars subtest still fails under both hoist variants.
- **The mutation table (`07-RENDERED-EVIDENCE.md` round 18) reproduces row for row at 57ba5e7.** The results are: none 353/353, bars-eager 2, keep-unpaged 4, reset-in-return 4, hoist-bars 3, hoist-bars-reset-on-hpage 3, prev 5, no-reuse 5, reuse-target-only 5, bars-uncached 3, always-reuse 2, set-before-cover 2, inner-ignores-clips 2, inner-reads-and-uses-clips 2, reuse-stale-shown 9, clips-filter-dropped 3 and bars-from-shown 0. The table has seventeen rows, `none` included, as the SUMMARY says.
- **repair28R-IN-03 is fixed, and the two-clip figures are right.**
  - `paging2.cjs` at 57ba5e7 gives 13, 26, 37 and 48 against Run 1's 17, 29, 41 and 53. `paging.cjs` gives the one-clip 13, 25, 35 and 45 against 17, 27, 37 and 47.
  - The hand check of k = 1 holds: 7 + (1 + 1 + 3 + 1) + 7 + (1 + 3 + 2) = 26 at 068842c, and 3 × 5 + (1 + 2 × 3) + 7 = 29 for Run 1 (58d9439 `clickControl`: bounds, `clippingRects` and `requireUnclipped`, each 1 + n_bar for the bar). 11k + 15 and 12k + 17 also hold for k = 2 and 3.
  - The justification is sound and cited. `CharacterPreview.cs:188-193` builds `Controls` as a `ScrollContainer`, which clips by default in Godot 4, and its `_v_scroll` is an internal child of `Controls`. `Preview/Surface` clips (`InspectionShell.cs:28`). The driver's `clippingRects` reads the `clip_contents` flag of every ancestor, so the bar has the rows' two clips.
  - Every in-place place repair28R-IN-03 named now gives 26, 37 or 48 against 29, 41 or 53. The one-clip figures remain only where they are labeled: `07-RENDERED-EVIDENCE.md:1204`, `:1228`, `:1333`, the round-17 table and paragraph (`:1355-1362`), round 18 (`:1415-1420`), and SUMMARY `:694`, `:710` and `:725`. I found no unlabeled 25/35/45 or 27/37/47 left in either file.
- **repair28R-IN-01 is fixed, and the UI-COLLECTIONS.overflow wording is honest and labeled.**
  - 3k + 3 matches 31, 42 and 53 against 25, 33 and 41.
  - The general excess k(2 + b_h) + 3b + 2 − n follows from both drivers. Current: k(3 + n) + k(4 + n_h + b_h) + 11 + 3n + 3b. Run 1: (k + 2)(3 + n) + k(2 + n_h) + 3 + 2n. With n = 3, b = 2, b_h 1 to 2, k 1 to 3 and the final track click's `scrollRange`, it gives 9 to 18.
  - 18 / 1 813 = 0.99 %, so "under 1 %" holds at the top of the range. The 1 813 is 259 Run 1 clicks × 7, a lower bound of session traffic, so the ratio is an upper bound.
  - The figures are marked "in the model", "estimated from the code, not measured" and "once per attempt". The round-18 Limits name the inputs as inferred.
  - "At least 2 snapshots per `select` or `transport` click" is a lower bound that is true for both bar shapes (two-clip savings are 4, 3, 4 and 5 for k = 0 to 3).
- **The corrections are consistent across both records.** The round-14 F58 paragraph and Limits, the round-16 Limits, the round-17 table and paragraph, the SUMMARY's round-16 and round-17 lines, and the new round-18 sections give the same figures. Each correction is marked "repair round 18" with its finding ID. No contradicting figure is left.
- **The counts are right.** 353/353, and `--test-name-pattern=ControlClick_OneClick_ReadsItsClipsOnce` lists nine subtests.

## Info

### repair29R-IN-01: The new subtest is justified by a one-clip figure that is not labeled as such. For the F58 rows' two-clip bar, reading bars eagerly keeps a three-page vertical reveal below Run 1 (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1413`: "with the bars read eagerly in every step (`bars-eager`), all 352 tests passed, although a vertical reveal with three pages then costs 49 snapshots against Run 1's 47 (the reviewer's `r28/paging.cjs`)".
- `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:3693-3695`: "Bars read in every step would … put a vertical reveal with three pages above Run 1."

**Issue.**
1. **The 49 against 47 comes from `paging.cjs`, the one-clip-bar model.** With the bar under two clips (`paging2.cjs` on `r28/eager.cjs`), `bars-eager` costs 26, 39 and 52 against Run 1's 29, 41 and 53, so the reveal stays below Run 1 at every k.
2. **The same round says the F58 rows' bar has two clips.** It also says that one-clip figures "stay only where they are labeled as such" (SUMMARY :725, evidence :1415). The only unlabeled one-clip figure in the new text is the rationale for the new subtest.
3. **The test comment is accurate for its own scene.** There the bar `/root/Hub/Outer/_v_scroll` sits under `Outer` alone. Read as a general statement, though, it overstates what eager reading would do to the capped session's F58 clicks.
4. **The subtest is still worth having.** Eager reading costs 2(k − 1) more snapshots with a two-clip bar, and it raises the horizontal excess (33, 46 and 59 against 31, 42 and 53). The wording came from my own repair28R-IN-02, which used the same one-clip figure.
5. **This is a precision gap in the record, not a defect.**

**Fix.**
- At :1413, label the figure: "a vertical reveal with three pages then costs 49 snapshots against Run 1's 47 with a one-clip bar (52 against 53 with the F58 rows' two-clip bar, 2(k − 1) above the on-demand read)".
- In the test comment, say "with this scene's one-clip bar, above Run 1", or state the cost as "2 snapshots more per fresh paging step".

## Checks actually run (at 57ba5e7, clean tree)

- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 353/353 pass. `--test-name-pattern=ControlClick_OneClick_ReadsItsClipsOnce` lists 9 subtests, all passing.
- `git diff --quiet f01a678..57ba5e7 -- src/godot-game/tools/asset-pipeline/scenarios.cjs`: exit 0 (byte-identical).
- Mutation runs (`r29/mutate.cjs`, `r29/runall.sh`, in-memory substitution): the seventeen rows above, each matching the record. I also printed the `bars-eager` failure detail to confirm which assertion fails.
- `r29/paging.cjs` and `r29/paging2.cjs` against 57ba5e7 and against `r28/eager.cjs`: the vertical and horizontal tables quoted above.
- Run 1's two-clip and horizontal formulas were checked by hand against 58d9439:1266-1339. The general horizontal excess was rederived from the current `revealNested` and `controlClick`.

The scratchpad is `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r29\`.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build, no Tier 1 run and no `--check` binding run. No C# and no driver code changed.
- I did not rerun `phase06-drivers`, `edge-check.cjs`, `check.cjs --list` or the round-14 tool set, so those figures are the executor's.
- I cannot verify the executor's claim that `bars-eager` was also written into the tracked `scenarios.cjs` and restored. The file is byte-identical over the range.
- All snapshot counts come from the counting model, not bytes. Run 1 figures are derived from 58d9439's code.
- Some inputs are inferred from the code and records, not measured:
  - the character bar's two clips (also an engine default: `ScrollContainer` clips);
  - UI-COLLECTIONS.overflow's horizontal paging, its page count and the library's n, b and b_h.
- Whether a full 18-row hub session fits the 256 MiB cap is shown only by the next full selected-set run.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T02:10:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 29 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, necessity 0, matching its `repair29R-IN-01` heading. The body above is verbatim.
- Reviewed revision 57ba5e72468d8a17cbd34b824dae430f24faf180, base f01a6782cae678e12ceb0d39122bce625d9fa01f, 4 files.
- Adjudication copied into the repair round 28 table: repair28R-IN-01, repair28R-IN-02 and repair28R-IN-03 read "Accepted in round" repair-29.
- The finding is fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 19. A fresh round (repair-30) adjudicated it; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair29R-IN-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | 9007125, a00137e | none (test comment and records; phase07-drivers 353/353). The round-18 paragraph gives 49 against 47 as the one-clip figure and 26, 39 and 52 against 29, 41 and 53 as the two-clip figure; the test comment says "with this scene's one-clip bar". Rerun with the reviewer's `r29/paging.cjs`, `paging2.cjs` and `r28/eager.cjs`. Repair-30 found the round-19 rationale overclaimed the horizontal figures (repair30R-WR-01, IN-01), fixed in repair round 20 | repair-30 |

### Repair round 30 request

- Previous revision: 57ba5e72468d8a17cbd34b824dae430f24faf180 (repair-29). Scope: 4 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md), with repair-25 to repair-29 R.md as required reading.
- Comment: 9007125; record a00137e (repair round 19). `scenarios.cjs` unchanged.
- Checks at 9007125 (07-RENDERED-EVIDENCE "Repair round 19"): `node --test` phase07-drivers 353/353, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged at 9007125 (`repositorySha256=4fb2e769f3f8…`, `sourceInputsSha256 eb90a4c85887…`, `modules=423 valid=180`), so no rebind. `bars-eager` 2 fail, `none` 353/353. No rendered, headless or LAN run: C: was below its free-space minimum. No C# changed, so the strict build, Tier 1 and the verification cases were not rerun; no game window.
- Findings under adjudication (lane R): repair29R-IN-01 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-30/request.json (ignored), revision a00137e7a5e6efeceb6a8b461a7e7c1f5599ac6c, depth deep.

## 07-31 repair round 30 review

**Status: reviewed (2026-12-05), `issues_found`; both findings are fixed and were accepted in repair-31 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-29 fix as `git diff 57ba5e7 a00137e` over 4 paths at deep depth. It resolved repair29R-IN-01 (fixed as requested, every figure reproduced), and raised one warning (repair30R-WR-01, P3) and one info (repair30R-IN-01, P3), disposed below.

### Repair round 30, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-30/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-30
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T00:47:00Z
depth: deep
revision: a00137e7a5e6efeceb6a8b461a7e7c1f5599ac6c
base_revision: 57ba5e72468d8a17cbd34b824dae430f24faf180
files_reviewed: 4
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 1
  info: 1
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 30, lane R: review of repair round 19 (repair29R-IN-01)

**Scope.** This review covers `git diff 57ba5e7 a00137e` over the four lane-R paths. The range has two commits:
- 9007125 changes the test comment above the two-page subtest;
- a00137e adds the round-19 sections to both records and changes the round-18 paragraph.

I traced:
- `revealNested` (`scenarios.cjs:1563-1625`): the per-step `read` closure at :1574-1579, the horizontal loop at :1588-1606 and the vertical loop at :1607-1621;
- the test scene behind `belowRow` and the horizontal subtest (`phase07-drivers.test.cjs:3629-3709`);
- the reviewer models `paging.cjs`, `paging2.cjs` and `eager.cjs`, copied from `r29/` and `r28/` into scratchpad `r30/`.

No game window was opened and no tracked file was edited. Mutations ran on in-memory copies of `scenarios.cjs` placed in `require.cache` (`r30/mutate.cjs`, extended with two axis-specific cases). The tree was clean at a00137e at the start and at the end.

## What holds

- **Only comments and records changed.**
  - 9007125 touches only `phase07-drivers.test.cjs`, with 4 insertions and 2 deletions. Every changed line is a `//` comment.
  - a00137e touches only `07-31-SUMMARY.md` and `07-RENDERED-EVIDENCE.md`.
  - `scenarios.cjs` is byte-identical over the range.
- **repair29R-IN-01 is fixed as requested.**
  - At `07-RENDERED-EVIDENCE.md:1413`, the figure "49 … against Run 1's 47" now says "with a one-clip bar". The two-clip figures 26, 39 and 52 against 29, 41 and 53 follow it, marked "corrected in repair round 19".
  - The test comment (`phase07-drivers.test.cjs:3694-3697`) says "with this scene's one-clip bar". It gives 52 against 53 for the two-clip bar and states the cost as "2 snapshots more per fresh paging step".
  - "This scene's one-clip bar" is accurate. The test bar `/root/Hub/Outer/_v_scroll` is under `Outer` only, and `paging.cjs` models that scene (n = 2, n_bar = 1).
- **Every figure in the new table and in the round-18 correction reproduces at a00137e's driver.**

  | Model | k = 1 | k = 2 | k = 3 |
  | --- | --- | --- | --- |
  | `paging.cjs`, vertical, on demand | 25 | 35 | 45 |
  | `paging.cjs`, vertical, `eager.cjs` | 25 | 37 | 49 |
  | `paging.cjs` Run 1 | 27 | 37 | 47 |
  | `paging2.cjs`, vertical, on demand | 26 | 37 | 48 |
  | `paging2.cjs`, vertical, `eager.cjs` | 26 | 39 | 52 |
  | `paging2.cjs` Run 1 | 29 | 41 | 53 |
  | `paging.cjs`, horizontal, on demand | 31 | 42 | 53 |
  | `paging.cjs`, horizontal, `eager.cjs` | 33 | 46 | 59 |

  The 2(k − 1) and 2k deltas hold. They also hold analytically for either bar shape: given the step's clips, an `ancestorBars` read costs 1 plus one bounds read per bar, whatever the bar's own clip count.
- **The test still holds.**
  - `none` passes 353/353.
  - `bars-eager` fails 2: "a fresh step that pages reads no bars: two vertical pages" and its parent. So the claim that only this subtest fails under `bars-eager` holds.
  - `--test-name-pattern=ControlClick_OneClick_ReadsItsClipsOnce` lists nine subtests, all passing.
- **No unlabeled one-clip eager figure remains.** I searched both records for `eager`, `on demand`, `above Run 1`, 39, 49, 52, 33, 46 and 59.
  - The only eager figures are at :1413 and in the round-19 table and paragraph (:1479-1490), and all are labeled by bar shape. SUMMARY :733 labels them too.
  - The round-18 mutation table (:1433) and SUMMARY :722 name `bars-eager` without a figure.
  - No figure contradicts another across the two records.
- **The Limits do not overclaim measurement.** Both new sections say the counts come from a counting model, not bytes, and that Run 1 is derived from 58d9439's code. Both name the character bar's two clips as inferred, and say that the 256 MiB question needs the next full run.

## Warnings

### repair30R-WR-01: The round-19 rationale says the subtest protects the records' horizontal figures (31, 42 and 53). A mutation that reads bars eagerly only in horizontal reveal steps changes those figures and passes all 353 tests (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1492`: "The records' snapshot figures (26, 37 and 48 vertical; 31, 42 and 53 horizontal) are computed from on-demand bar reads. If eager reading came back, the suite would not fail without this subtest, and every one of those figures … would be silently wrong."
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:740`: "the records' figures (26, 37 and 48 vertical; 31, 42 and 53 horizontal) assume on-demand bar reads. … Without it those figures could go stale without a failing test."
- `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:3697`: "The subtest still pins the on-demand read that the records' snapshot figures are computed from."

**Issue.**
1. **The subtest covers vertical reveals only.**
   - It drives `belowRow(730, 2)`, a vertical-only reveal.
   - Its bar-read assertion checks the vertical loop's fresh step (`scenarios.cjs:1607-1621`).
   - The horizontal loop (:1588-1606) has its own `read()` and its own on-demand `step.bars()`.
   - The only horizontal-paging subtest, "after a horizontal page the vertical step reads afresh" (:3629), records clip reads but not bar reads.
2. **Measured.** The new mutation `bars-eager-h` makes every horizontal step read its bars (`width=clip.width; await step.bars();`).
   - All 353 tests pass under it.
   - `paging.cjs` with that driver gives horizontal 33, 46 and 59 instead of 31, 42 and 53. The vertical figures are unchanged.
   - So the horizontal figures that the round-19 text says the subtest protects can go stale with no failing test, with or without the subtest.
   - The mirror mutation `bars-eager-v` (vertical steps only) fails the two-page subtest and its parent (2). This confirms that the subtest pins only the vertical axis.
3. **Consequence.** Only the records' coverage claim is wrong. The driver is correct at a00137e, and the records already call the horizontal excess immaterial to the cap. Still, the evidence record states a test guarantee that does not exist, and the test comment repeats it. code-review.md asks that tests and evidence be reported accurately.

**Fix.** Either:
- in :1492, SUMMARY :740 and the test comment, narrow the claim to "the vertical figures (26, 37 and 48)", and state that no test pins the horizontal ones; or
- add a horizontal assertion so that the claim holds. For example, record `ancestorBars` calls in the subtest at :3629 (or in a two-page horizontal variant), and assert that the paging horizontal step reads no bars. Then confirm that `bars-eager-h` fails it.

## Info

### repair30R-IN-01: The round-19 sentences about horizontal reveals use "against" for the on-demand baseline, and say "only at k = 3" and "two or more pages", which hold only for vertical reveals (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1490`: "… and 2k more for a horizontal one (one-clip: 33, 46 and 59 against 31, 42 and 53). Only with the one-clip bar does it pass Run 1, and only at k = 3."
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1492`: "every one of those figures for two or more pages would be silently wrong".

**Issue.**
1. **"Against" changes meaning.** Everywhere else in both records, "X against Y" compares with Run 1. Here, 31, 42 and 53 are the on-demand figures, not Run 1's. Run 1's horizontal figures are 25, 33 and 41 (:1362).
2. **"Only with the one-clip bar … only at k = 3" is false for horizontal reveals.**
   - The sentence comes right after the horizontal clause, so it reads as covering both axes.
   - Horizontal reveals are above Run 1 at every k even on demand (31, 42 and 53 against 25, 33 and 41), so eager reading also passes Run 1 at k = 1 and 2.
   - The sentence is right only for vertical reveals.
3. **"Two or more pages" is too narrow for horizontal reveals.** Eager reading adds 2k horizontally, so the horizontal k = 1 figure (31) would also change, to 33. Only the vertical k = 1 figure (26) is unaffected.
4. **No figure is wrong**, so this is a precision gap.

**Fix.**
- Write "(one-clip: 33, 46 and 59, on demand 31, 42 and 53; Run 1 25, 33 and 41)".
- Scope the next sentence: "For a vertical reveal, only with the one-clip bar does it pass Run 1, and only at k = 3; a horizontal reveal is above Run 1 either way."
- In :1492, write "every vertical figure for two or more pages and every horizontal figure".

## Checks actually run (at a00137e, clean tree)

- `git show --stat 9007125` and `a00137e`: 1 and 2 files, as above. A filter on the test-file diff left no changed line that is not a comment.
- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 353/353 pass. `--test-name-pattern=ControlClick_OneClick_ReadsItsClipsOnce`: 9 subtests pass.
- `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs`: 164/164 pass.
- `r30/runall.sh . none bars-eager bars-eager-h bars-eager-v`: 353/353; 2 fail; 353/353 (no failure); 2 fail. The 2 failures are the two-page subtest and its parent.
- `r30/paging.cjs` and `paging2.cjs` against the current driver, `r28/eager.cjs` and `r30/eager-h.cjs`: the table above, plus horizontal 33, 46 and 59 under `eager-h`.
- A grep of both records for the eager-bars terms and figures listed above.

The scratchpad is `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r30\`.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build, no Tier 1 run and no `--check` binding run. The three `PASS` binding lines, the round-14 tool set (69/69), the asset-pipeline, lan-checks and game-tests files (87/87), `edge-check.cjs 7` and `check.cjs --list` are the executor's figures, not rerun here.
- All snapshot counts come from the counting model, not bytes. Run 1 figures are derived from 58d9439's code.
- I did not measure a horizontal two-clip model, because `paging2.cjs` has no inner horizontal bar. The 2k delta for it rests on the `ancestorBars` cost argument above.
- The character bar's two clips are inferred from the scene code, not measured.
- Whether a full 18-row hub session fits the 256 MiB cap is shown only by the next full selected-set run.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T00:47:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 30 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 1, total 2, necessity 0, matching its `repair30R-WR-01` and `repair30R-IN-01` headings. The body above is verbatim.
- Reviewed revision a00137e7a5e6efeceb6a8b461a7e7c1f5599ac6c, base 57ba5e72468d8a17cbd34b824dae430f24faf180, 4 files.
- Adjudication copied into the repair round 29 table: repair29R-IN-01 reads "Accepted in round" repair-30.
- Both findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 20. A fresh round (repair-31) adjudicated them; the executor wrote no acceptance of its own. No driver code changed.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair30R-WR-01 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | 7c3c43b, e39829e | Subtest "a fresh step that pages reads no bars: two horizontal pages": the row starts at `rect(900, 130, 200, 40)` and pages to x 600, then x 130; asserts two track clicks at (474,396), the clip reads `[row, _h_scroll, row, _h_scroll, row, row]` and the bar reads `[_h_scroll, _h_scroll, row, row]`. Mutations at 7c3c43b: `none` 354/354, `bars-eager-h` 2 fail, `bars-eager` 3, `bars-eager-v` 2, `hoist-bars` 4, `no-reuse` 5. Repair-31 found the records said each subtest "guards" its axis's figures (repair31R-IN-01), fixed in repair round 21 | repair-31 |
| repair30R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | e39829e | none (records only). The round-19 paragraph labels the horizontal figures (eager 33, 46 and 59; on demand 31, 42 and 53; Run 1 25, 33 and 41, derived as 17 + 8k), limits "only with the one-clip bar, only at k = 3" to vertical reveals, and says eager reading changes the horizontal one-page figure too (31 to 33) | repair-31 |

### Repair round 31 request

- Previous revision: a00137e7a5e6efeceb6a8b461a7e7c1f5599ac6c (repair-30). Scope: 4 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md), with repair-25 to repair-30 R.md as required reading.
- Test: 7c3c43b; record e39829e (repair round 20). `scenarios.cjs` unchanged.
- Checks at 7c3c43b (07-RENDERED-EVIDENCE "Repair round 20"): `node --test` phase07-drivers 354/354, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged at 7c3c43b (`repositorySha256=4fb2e769f3f8…`, `sourceInputsSha256 eb90a4c85887…`, `modules=423 valid=180`), so no rebind. Mutation runs as tabled in the record. No rendered, headless or LAN run: C: was below its free-space minimum. No C# changed, so the strict build, Tier 1 and the verification cases were not rerun; no game window.
- Findings under adjudication (lane R): repair30R-WR-01, repair30R-IN-01 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-31/request.json (ignored), revision e39829eff360e44d88f8d97d41a75ab626697a9f, depth deep.

## 07-31 repair round 31 review

**Status: reviewed (2026-12-05), `issues_found`; both findings are fixed and were accepted in repair-32 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-30 fixes as `git diff a00137e e39829e` over 4 paths at deep depth. It resolved both (the new subtest is not vacuous, every mutation and figure in the round-20 tables reproduces, the derived horizontal Run 1 figure is right), and raised two info items (repair31R-IN-01, IN-02, P3), disposed below.

### Repair round 31, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-31/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-31
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T02:10:00Z
depth: deep
revision: e39829eff360e44d88f8d97d41a75ab626697a9f
base_revision: a00137e7a5e6efeceb6a8b461a7e7c1f5599ac6c
files_reviewed: 4
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 2
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 31, lane R: review of repair round 20 (repair30R-WR-01, IN-01)

**Scope.** This review covers `git diff a00137e e39829e` over the four lane-R paths. The range has two commits:
- 7c3c43b changes only `phase07-drivers.test.cjs`: a comment above the two-vertical-page subtest and the new subtest "a fresh step that pages reads no bars: two horizontal pages" (:3710-3742);
- e39829e corrects the round-19 paragraphs in place (07-RENDERED-EVIDENCE.md:1490, :1492; 07-31-SUMMARY.md:740) and adds the round-20 sections to both records.

`scenarios.cjs` is byte-identical from 57ba5e7 to e39829e (`git diff --stat` empty).

I traced:
- `revealNested` (`scenarios.cjs:1563-1625`): the per-step `read` closure (:1574-1579), the horizontal loop (:1588-1606) and the vertical loop (:1607-1621), step by step for the new subtest's geometry;
- 58d9439's `reveal` and `clickControl` (`git show 58d9439:…/scenarios.cjs`, identical to the reviewer copy `r30/scenarios-58d9439.cjs`), lines 1263-1340;
- the reviewer models `paging.cjs`, `paging2.cjs`, `r28/eager.cjs` and a fresh `eager-h.cjs` built with `r30/mkh.cjs` from the current driver.

No game window was opened and no tracked file was edited. Mutations ran on in-memory copies of `scenarios.cjs` placed in `require.cache` and `fs.readFileSync` (`r31/mutate.cjs`, copied from `r30/` and extended with four cases). The tree was clean at e39829e at the start and at the end.

## What holds

- **The new subtest is not vacuous.** Hand trace with `scene(false)`, the row at `rect(900, 130, 200, 40)`, the single scroll `/root/Hub/Outer` (clip x 100-500, inner clip x 120-480):
  - step 1 reads the row's clips (`seen` row); no column is visible, so `direction` is 1 and the `direction===0 &&` guard skips `step.bars()`; `page` clicks `_h_scroll` through `controlClick` (`seen` and `barReads` `_h_scroll`); `act` moves the row to x 600;
  - step 2 is the same (x 600-800 is still outside the inner clip); `act` moves the row to x 130;
  - step 3 pages nothing, reads `step.bars()` for `coveredTarget` (`barReads` row) and breaks; `attempt` is 2, so `unpaged` stays null;
  - the vertical loop reads afresh (`seen` row) and reads bars once for `coveredTarget` (`barReads` row).
  - So `seen` is `[row, _h_scroll, row, _h_scroll, row, row]` and `barReads` is `[_h_scroll, _h_scroll, row, row]`, as asserted. Under `bars-eager-h`, `barReads` becomes `[row, _h_scroll, row, _h_scroll, row, row]`, so the assertion at :3740 fails. The `assert(pages.length <= 2)` in `act` and the `pages` assertion at :3736 bound the page count.
- **Every mutation figure in the round-20 table reproduces at e39829e** (`r31/runall.sh`):

  | Mutation | Result |
  | --- | --- |
  | `none` | 354/354 pass |
  | `bars-eager-h` | 2 fail: the two-horizontal-page subtest and its parent |
  | `bars-eager` | 3 fail: both two-page subtests and their parent |
  | `bars-eager-v` | 2 fail: the two-vertical-page subtest and its parent |
  | `hoist-bars` | 4 fail: both two-page subtests, "each reveal step reads its own bars" and their parent |
  | `no-reuse` | 5 fail: the four subtests named in the record and their parent |
  | `bars-uncached` | 3 fail: both counting subtests and their parent |

- **Every figure in the round-20 table reproduces** at the current driver: `paging.cjs` vertical 25/35/45, eager 25/37/49, Run 1 27/37/47; `paging2.cjs` 26/37/48, eager 26/39/52, Run 1 29/41/53; `paging.cjs` horizontal on demand 31/42/53, eager (both `r28/eager.cjs` and a fresh `eager-h.cjs`) 33/46/59. `eager-h.cjs` leaves the vertical figures at 25/35/45.
- **The derived horizontal Run 1 figure is right.** In 58d9439 a reveal step costs target 1 + scroll 1 + `clippingRects` (1 + n) = 5 for n = 2; a horizontal track click costs `controlBounds` 1, no clips for its point (`firstRow || across ? []`, :1275), and `requireUnclipped`'s `clippingRects` of the bar, 1 + n_bar = 2, so 3; the final click costs 1 + 2(1 + n) = 7. A reveal with k horizontal pages has k + 1 horizontal steps and one vertical step: (k + 2)·5 + 3k + 7 = 17 + 8k, that is 25, 33 and 41 (and 17 at k = 0, matching the record's 9 + 4n). 58d9439 exports no `revealNested` (its `module.exports` at :1932), so the record is right that the scripts cannot run it.
- **The in-place corrections agree with every other figure in both records.**
  - :1490's horizontal triple matches the round-17 paragraph (:1362: 31, 42 and 53 against 25, 33 and 41), the round-18 paragraph (:1426) and SUMMARY :726. The 3k + 3 excess (:1333, :1362, SUMMARY :713) is 31 − 25, 42 − 33 and 53 − 41.
  - "For a vertical reveal, only with the one-clip bar does it pass Run 1, and only at k = 3" holds: 49 > 47 at k = 3, 37 = 37 at k = 2; two-clip 52 < 53. "A horizontal reveal is above Run 1 at every k" holds on demand and eager.
  - :1492's "every vertical figure for two or more pages and every horizontal figure" matches the 2(k − 1) and 2k deltas; 26 (two-clip, k = 1) is unaffected, 31 becomes 33.
  - SUMMARY :740 and :755 give the same figures and scope. The historical statements stay true at their revision: "at 9007125 … the only test that failed under `bars-eager`".
  - The subtest count of ten is right (the parent has ten `t.test` calls at :3587-3714).
- **Nothing claims bytes.** Both round-20 sections say the counts come from a counting model, that Run 1 is derived from 58d9439's code, that no horizontal two-clip model was measured, that the character bar's two clips are inferred, and that the 256 MiB question needs the next full run.

## Info

### repair31R-IN-01: The records say each two-page subtest "guards" the vertical or horizontal figures; the subtests pin only the on-demand bar read, and a different extra read per paging step changes the figures with all 354 tests passing (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1492`: "This subtest pages vertically, so it guards only the vertical figures … a second subtest, which pages horizontally twice, guards the horizontal figures".
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1528`: "The comment above the two-vertical-page subtest now says that it guards the vertical figures (26, 37 and 48), and the new one guards the horizontal figures (31, 42 and 53)."
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:748` ("A new subtest now guards the horizontal figures") and :754 (the same paraphrase as :1528).

**Issue.**
1. **The subtests assert call order, not counts.** Both two-page subtests record `clippingRects` and `ancestorBars` calls only. No subtest counts snapshots in a reveal that pages; the only count assertions are the page-nothing subtests (11 and 13).
2. **Measured.** Two new in-memory mutations add one `controlBounds(inner)` read before each page:
   - `h-page-extra` (before `page('_h_scroll', …)`): 354/354 pass; `paging.cjs` horizontal becomes 32, 44 and 56 instead of 31, 42 and 53;
   - `v-page-extra` (before `page('_v_scroll', …)`): 354/354 pass.
   - (An extra read in every step, `h-extra-read` and `v-extra-read`, is caught: 3 fail each, by the page-nothing counting subtests.)
3. **The paraphrase is stronger than the comment.** The test comment (:3697-3699) says the subtests pin "the on-demand read … which the records' vertical figures … are computed from", which is accurate. The records restate it as "it guards the vertical figures", and the record's own summary line (:1541, "each axis's on-demand read is now guarded by its own subtest") is again accurate. In the round-19 paragraph's eager-reading context the intended meaning is clear, so no figure is wrong and the driver is correct; this is a precision gap of the same kind as repair30R-WR-01, much narrower.

**Fix.** In :1492, :1528 and SUMMARY :748 and :754, write "guards the on-demand bar read that the vertical (horizontal) figures assume", or add "no test counts the snapshots of a reveal that pages". Alternatively, assert `counts.snapshots` in both two-page subtests so the figures themselves are pinned.

### repair31R-IN-02: The new test comment gives the reviewer model's figures (2 more per paging step; 33, 46 and 59 against 31, 42 and 53) as "this scene's"; in the subtest's own scene eager reading adds 1 per paging step (P3)

**File:** `src/godot-game/tests/scenarios/phase07-drivers.test.cjs:3712-3713`: "Bars read in every horizontal step would add one read before each page: 2 snapshots more per paging step, 33, 46 and 59 for one to three pages instead of 31, 42 and 53 with this scene's one-clip bar."

**Issue.**
1. The subtest builds `scene(false)` (:3715). Its `ancestorBars` returns `[]`, so one read costs 1 snapshot (the visibility read) and no bar bounds. The geometry also has no `scrollRange`.
2. 31/42/53 and 33/46/59 come from `paging.cjs`, which shows `_v_scroll` (b = 1, so 2 snapshots per bar read) and prices `scrollRange` as one snapshot.
3. **Measured** with the subtest's own geometry and the real driver (`r31/scenecount.cjs`, the row 380 px further right per page): on demand 26, 35 and 44 for k = 1 to 3; `eager-h` 27, 37 and 47, so 1 more per paging step. With the bar shown but still no `scrollRange`: 30, 40 and 50 against 32, 44 and 56.
4. The comment above the vertical subtest (:3694-3696, round 19, accepted by repair-30) uses the same "this scene's one-clip bar" wording for the model's figures. Neither comment affects the assertions.

**Fix.** Write "in the reviewers' paging model of this scene (the bar shown, `scrollRange` one snapshot): 2 snapshots more per paging step, …", in both comments, or drop the figures from the comment and point to the record.

## Checks actually run (at e39829e, clean tree)

- `git diff --stat a00137e e39829e`: 3 files (the test file and the two records). `git diff --stat 57ba5e7 e39829e -- scenarios.cjs`: empty.
- `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs`: 354/354 pass. `phase06-drivers.test.cjs`: 164/164 pass.
- `r31/runall.sh . none bars-eager-h bars-eager bars-eager-v hoist-bars no-reuse bars-uncached`: the table above.
- `r31/runall.sh . h-extra-read v-extra-read h-page-extra v-page-extra`: 3 fail, 3 fail, 354/354, 354/354.
- `paging.cjs` and `paging2.cjs` against the current driver, `r28/eager.cjs`, a fresh `r31/eager-h.cjs` and `r31/hpx.cjs` (`h-page-extra`); `r31/scenecount.cjs` for the subtest's own geometry.
- `git show 58d9439:src/godot-game/tools/asset-pipeline/scenarios.cjs` compared byte for byte with `r30/scenarios-58d9439.cjs`: identical; the Run 1 horizontal cost derived by hand above.
- A grep of both records for "guards", "protect", "k = 3", "two or more pages", "above Run 1", "below Run 1" and the subtest counts.

The scratchpad is `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r31\`.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build, no Tier 1 run and no `--check` binding run. The three `PASS` binding lines, the round-14 tool set (69/69), the asset-pipeline, lan-checks and game-tests files (87/87), `edge-check.cjs 7` and `check.cjs --list` are the executor's figures, not rerun here.
- All snapshot counts come from the counting model, not bytes. Run 1 figures are derived from 58d9439's code, not run.
- No horizontal two-clip model exists; the 2k horizontal delta for a two-clip bar rests on the `ancestorBars` cost argument of repair-30.
- The character bar's two clips are inferred from the scene code, not measured.
- Whether a full 18-row hub session fits the 256 MiB cap is shown only by the next full selected-set run.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T02:10:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 31 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 2, total 2, necessity 0, matching its `repair31R-IN-01` and `repair31R-IN-02` headings. The body above is verbatim.
- Reviewed revision e39829eff360e44d88f8d97d41a75ab626697a9f, base a00137e7a5e6efeceb6a8b461a7e7c1f5599ac6c, 4 files.
- Adjudication copied into the repair round 30 table: repair30R-WR-01 and repair30R-IN-01 read "Accepted in round" repair-31.
- Both findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 21. A fresh round (repair-32) adjudicated them; the executor wrote no acceptance of its own. No test logic and no driver code changed.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair31R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | 72e3d75 | none (records only). The round-19 paragraph, the round-20 commit row and the round-20 sentence on the comment, and the SUMMARY's round-19 line and round-20 section, say that the two-page subtests check only that a reveal step that pages reads no ancestor bars and count no snapshots in a reveal that pages; each correction is marked in place | repair-32 |
| repair31R-IN-02 | P3 | Fixed | src/godot-game/tests/scenarios/phase07-drivers.test.cjs | 26ccae0 | none (comments only; phase07-drivers 354/354). Both two-page subtest comments drop the figures; the first says both subtests check only the order of clip and bar reads and points to repair rounds 19 and 20 of 07-RENDERED-EVIDENCE, the second points to the first. Repair-32 found the round-21 record misquoted the old vertical comment (repair32R-IN-01), fixed in repair round 22 | repair-32 |

### Repair round 32 request

- Previous revision: e39829eff360e44d88f8d97d41a75ab626697a9f (repair-31). Scope: 4 paths, one lane R (src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs; .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md), with repair-25 to repair-31 R.md as required reading.
- Comments: 26ccae0; record 72e3d75 (repair round 21). `scenarios.cjs` unchanged.
- Checks at 26ccae0 (07-RENDERED-EVIDENCE "Repair round 21"): `node --test` phase07-drivers 354/354, phase06-drivers 164/164, the round-14 tool set 69/69 (all asset-pipeline, lan-checks and game-tests files 87/87); `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; the three `--check` modes PASS with values unchanged at 26ccae0 (`repositorySha256=4fb2e769f3f8…`, `sourceInputsSha256 eb90a4c85887…`, `modules=423 valid=180`), so no rebind. Mutation runs not repeated (comments only). No rendered, headless or LAN run: C: was below its free-space minimum. No C# changed, so the strict build, Tier 1 and the verification cases were not rerun; no game window.
- Findings under adjudication (lane R): repair31R-IN-01, repair31R-IN-02 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-32/request.json (ignored), revision 72e3d75e3550a4b909d4e11342a0ded0f8d4e846, depth deep.

## 07-31 repair round 32 review

**Status: reviewed (2026-12-05), `issues_found`; the finding is fixed and was accepted in repair-33 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-31 fixes as `git diff e39829e 72e3d75` over 4 paths at deep depth. It resolved both (only comments and records changed, the new comments match the subtests and the driver, no overclaim remains), and raised one info (repair32R-IN-01, P3), disposed below.

### Repair round 32, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-32/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-32
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T01:05:00Z
depth: deep
revision: 72e3d75e3550a4b909d4e11342a0ded0f8d4e846
base_revision: e39829eff360e44d88f8d97d41a75ab626697a9f
files_reviewed: 4
files_reviewed_list:
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 32, lane R: review of repair round 21 (repair31R-IN-01, IN-02)

**Scope.** This review covers `git diff e39829e 72e3d75` over the four lane-R paths. The range has two commits:
- 26ccae0 changes two comment blocks in `phase07-drivers.test.cjs` (:3693-3699 and :3710-3713);
- 72e3d75 corrects the round-19 paragraph (07-RENDERED-EVIDENCE.md:1492), the round-20 commit row (:1519) and the round-20 sentence on the comment (:1528) in place. It corrects SUMMARY :740, :748 and :754 in place and adds the round-21 sections to both records.

`scenarios.cjs` did not change (`git diff --stat e39829e 72e3d75 -- src/godot-game/tools/` is empty).

No game window was opened and no tracked file was edited. The tree was clean at 72e3d75 at the start and at the end.

## What holds

- **Only comments and records changed.** In the test file, every added or removed line of the diff is a `//` comment line. No assertion, helper or subtest name changed. At 72e3d75, phase07-drivers passes 354/354 and phase06-drivers 164/164.
- **The new vertical comment matches the subtest and the driver.** I traced `revealNested` (`scenarios.cjs:1563-1625`) for `belowRow(730, 2)`:
  - the horizontal step pages nothing and reads `step.bars()` for `coveredTarget`, which is the first `row` in `barReads`;
  - the first vertical step reuses that step (`unpaged`), and its bars are cached by `bars ??=`;
  - both paging steps skip `step.bars()` through the `direction===0 &&` guard;
  - the last step and the click read bars.

  So no vertical step that pages calls `ancestorBars`, which is what the subtest asserts (`barReads` `[node, bar, bar, node, node]`). Under `bars-eager-v` the fresh step that pages gains one `row` read. The shared step's bars are cached, so the comment's "a row read at the step between the two pages" is exact.
- **The new horizontal comment matches.** "Bars read in every horizontal step would add a row read before each page": under `bars-eager-h`, `barReads` becomes `[row, _h_scroll, row, _h_scroll, row, row]` (repair-31 trace, rerun below).
- **"Neither counts the snapshots of a reveal that pages … such as a bounds read, would not fail them" is accurate.** The two subtests assert `pages`, `seen`, `barReads` and (vertical) `point` only; neither reads `counts`. `h-page-extra` and `v-page-extra` each add one `controlBounds(inner)` read before each page, and all 354 tests pass under both (rerun below).
- **The pointer is correct.** The on-demand figures the comment refers to are in 07-RENDERED-EVIDENCE.md round 19 (:1481-1492: 25/35/45, 26/37/48 and 31/42/53) and round 20 (repair30R-IN-01). They come from the reviewers' `paging.cjs` and `paging2.cjs`, which run the real driver over a model geometry. The horizontal comment points to the vertical one, and no figure remains in either comment.
- **No overclaim remains.** A search of both records, the phase directory and the scenario tests for "guards the/only vertical/horizontal", "guarded its axis" and "guards the figures" finds only the in-place correction notes, which quote the earlier wording as history. :1541 "each axis's on-demand read is now guarded by its own subtest" names the on-demand read only, and that is accurate.
- **The corrections agree with each other and with the rest of both records.**
  - :1492, :1528, SUMMARY :740, :748 and :754 all say the same thing: each subtest checks that its axis's paging steps read no ancestor bars, and neither counts paging snapshots.
  - The round-20 row (:1519) still describes 7c3c43b correctly. That comment said "pins the on-demand read in vertical reveal steps … the next one pins it in horizontal steps".
  - :1528 and SUMMARY :754 quote 7c3c43b's comment accurately with "said, at 7c3c43b".
  - The historical statements stay true at their revision: :1479 and SUMMARY :739 describe 9007125's comment, and "at 9007125 … the only test that failed under `bars-eager`" is anchored to its revision.
- **The round-21 checks hold where I could rerun them**, at 72e3d75 with a clean tree:

  | Mutation | Result |
  | --- | --- |
  | `none` | 354/354 pass |
  | `bars-eager-h` | 2 fail: the two-horizontal-page subtest and its parent |
  | `bars-eager-v` | 2 fail: the two-vertical-page subtest and its parent |
  | `bars-eager` | 3 fail: both two-page subtests and their parent |
  | `h-page-extra`, `v-page-extra` | 354/354 pass |

- **A wording note that is not a finding.** The records' "checks only that a … reveal step that pages reads no ancestor bars" (:1492, SUMMARY :740, :762) is narrower than the assertions: the subtests also check page points and clip-read order. In :1492 and :740, "only" is scoped to the axis. The understatement claims less coverage than exists, and the test comment states the full set ("the order of clip and bar reads"). Nothing is overclaimed.

## Info

### repair32R-IN-01: The round-21 record says the old vertical comment gave "52 against 53" as "this scene's". The comment attributed it to the F58 rows' two-clip bar (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1594`. The record says: "The comment above the two-vertical-page subtest gave a vertical reveal's eager-reading costs (49 against 47; 52 against 53) as "this scene's"".

**Issue.** At e39829e the comment (`phase07-drivers.test.cjs:3695-3696`, `git show e39829e:…`) read:

> "With this scene's one-clip bar a vertical reveal with three pages would then cost 49 against Run 1's 47; with the F58 rows' two-clip bar 52 against 53, still below Run 1"

Only 49 against 47 was labelled "this scene's"; 52 against 53 was labelled as the F58 rows'. The underlying point is still true: both pairs come from the reviewers' model (`paging.cjs`, `paging2.cjs`), and the comment now drops them. But the record misquotes what it corrected. SUMMARY :762 ("The test comments gave the reviewers' paging-model figures as the test scene's") is a looser paraphrase of the same claim. It is not wrong for 49/47 or for the horizontal 33/46/59 against 31/42/53. No figure, assertion or driver behavior is affected.

**Fix.** At :1594 write: "gave a vertical reveal's one-clip eager-reading cost (49 against 47) as "this scene's" and the two-clip one (52 against 53) as the F58 rows', both from the reviewers' paging model". Alternatively, drop "(…; 52 against 53)" from the parenthesis.

## Checks actually run (at 72e3d75, clean tree)

- `git log --oneline e39829e..72e3d75`: two commits. `git diff --stat`: three files (the test file and the two records); `scenarios.cjs` unchanged.
- `git diff -U0 e39829e 72e3d75 -- phase07-drivers.test.cjs`, filtered for non-comment `+`/`-` lines: none.
- `git show e39829e:…/phase07-drivers.test.cjs` lines 3693-3700, compared with the record's quotation.
- `node --test` phase07-drivers 354/354 (inside the `none` run) and phase06-drivers 164/164.
- `r31/runall.sh . none bars-eager-h bars-eager-v bars-eager h-page-extra v-page-extra` (in-memory mutations through `require.cache` and `fs.readFileSync`; the tracked `scenarios.cjs` is never written): the table above.
- A grep of both records, the phase directory and `src/godot-game/tests/scenarios/` for the "guards"/"guarded" variants and "this scene".

The scratchpad scripts are in `C:\Users\User\AppData\Local\Temp\claude\e89c243faecf3e0c\6bd47f52-555c-4a35-85da-a74a6c807a71\scratchpad\r31\`; none were changed for this round.

## Evidence limits

- I made no rendered, LAN or headless game run, no strict build, no Tier 1 run and no `--check` binding run. These are the executor's figures, not rerun here:
  - the three `PASS` binding lines at 26ccae0;
  - the round-14 tool set, 69/69;
  - the asset-pipeline, lan-checks and game-tests files, 87/87;
  - `edge-check.cjs 7` and `check.cjs --list`.
- All snapshot counts come from the counting model, not bytes. Run 1 figures are derived from 58d9439's code, not run. No horizontal two-clip model exists.
- The character bar's two clips are inferred from the scene code, not measured.
- Whether a full 18-row hub session fits the 256 MiB cap is shown only by the next full selected-set run.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T01:05:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 32 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, necessity 0, matching its `repair32R-IN-01` heading. The body above is verbatim.
- Reviewed revision 72e3d75e3550a4b909d4e11342a0ded0f8d4e846, base e39829eff360e44d88f8d97d41a75ab626697a9f, 4 files.
- Adjudication copied into the repair round 31 table: repair31R-IN-01 and repair31R-IN-02 read "Accepted in round" repair-32.
- The finding is fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 22. A fresh round (repair-33) adjudicated it; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair32R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, 07-31-SUMMARY.md | 005481b | none (records only). The round-21 repair31R-IN-02 paragraph in 07-RENDERED-EVIDENCE and the SUMMARY's round-21 opening now quote the pre-round-21 vertical comment exactly: it gave only the one-clip figure (49 against 47) as "this scene's" and labeled 52 against 53 as the F58 rows' two-clip bar | repair-33 |

### Repair round 33 request

- Previous revision: 72e3d75e3550a4b909d4e11342a0ded0f8d4e846 (repair-32). Scope: 2 paths, one lane R (.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md and 07-31-SUMMARY.md), with repair-32 R.md as required reading.
- Records: 005481b (repair round 22). No code, comment, backlog or binding change, so the executor ran no check; no game window.
- Findings under adjudication (lane R): repair32R-IN-01 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-33/request.json (ignored), revision 005481bcd4b5fd640e198019a5a3023bc292b07e, depth standard.

## 07-31 repair round 33 review

**Status: reviewed (2026-12-05), `clean`.** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-32 fix as `git diff 72e3d75 005481b` over 2 paths at standard depth. It resolved repair32R-IN-01 and raised no finding. Its first note (not a finding) asked for the round-22 records, which are added with this merge.

### Repair round 33, lane R (2 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-33/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-33
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T02:00:00Z
depth: standard
revision: 005481bcd4b5fd640e198019a5a3023bc292b07e
base_revision: 72e3d75e3550a4b909d4e11342a0ded0f8d4e846
files_reviewed: 2
files_reviewed_list:
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
  necessity: 0
status: clean
```

# Phase 7 repair round 33, lane R: review of repair round 22 (repair32R-IN-01)

**Scope.** This review covers `git diff 72e3d75 005481b`. The range has one commit, 005481b. It changes two lines: 07-RENDERED-EVIDENCE.md:1594 (the repair31R-IN-02 paragraph) and 07-31-SUMMARY.md:762 (the round-21 section's opening paragraph). No other file and no other line changed (`git diff --stat`: 2 files, 2 insertions, 2 deletions).

No game window was opened, no test was run and no tracked file was edited. The tree was clean at 005481b at the start and at the end.

## What holds

- **The old comments, as the reference.** At e39829e, `phase07-drivers.test.cjs` read:
  - :3695-3696 (vertical): "With this scene's one-clip bar a vertical reveal with three pages would then cost 49 against Run 1's 47; with the F58 rows' two-clip bar 52 against 53, still below Run 1 (repair29R-IN-01)."
  - :3712-3713 (horizontal): "2 snapshots more per paging step, 33, 46 and 59 for one to three pages instead of 31, 42 and 53 with this scene's one-clip bar."
- **07-RENDERED-EVIDENCE.md:1594 is now accurate.**
  - "gave a vertical reveal's eager-reading cost with a one-clip bar (49 against 47) as "this scene's"" matches :3695: only the one-clip figure carried "this scene's".
  - "beside the F58 rows' two-clip figure (52 against 53), which it labeled as theirs" matches :3696.
  - "the comment above the two-horizontal-page subtest did the same for 33, 46 and 59 against 31, 42 and 53" matches :3712-3713, which attributed those figures to "this scene's one-clip bar". The comment has no F58 or two-clip horizontal figure, and the record does not claim one.
  - "Those figures come from the reviewers' paging model" is still true of all three groups. The repair-32 review traced 49/47 and the horizontal figures to `paging.cjs` and 52/53 to `paging2.cjs`.
  - The rest of the paragraph is unchanged, and it still describes 26ccae0's comments correctly.
- **07-31-SUMMARY.md:762 is now accurate.** "The test comments gave some of the reviewers' paging-model figures as the test scene's: the vertical comment its one-clip figure (49 against 47), the horizontal comment 33, 46 and 59 against 31, 42 and 53". "Some of" correctly leaves out 52/53, and each listed group is the one the comment labeled "this scene's". The paragraph's other sentences are unchanged.
- **The two records agree** with each other, with the repair-32 finding's quotation and with the round-18 and round-19 history at :1479 and SUMMARY :739. Those lines say the comment gave "with this scene's one-clip bar", which matches the e39829e text.
- **Nothing else changed.** `git log --oneline 72e3d75..005481b` lists only 005481b. `git diff --name-only` lists only the two records, and each diff hunk replaces one line.

## Notes that are not findings

- Both new sentences say "corrected in repair round 22, repair32R-IN-01", but neither record has a "Repair round 22" section yet, and the SUMMARY's round-21 heading still says "awaiting the repair-32 review". Earlier rounds put the correction commit first and then the record commit ("record repair round N … and request repair-N+1"), so this follows that pattern. The round-22 record should be added before the phase is closed.
- The record says the comment gave the *cost* as "this scene's". Strictly, the comment applied "this scene's" to the one-clip *bar* that the cost was computed for. Both records name the one-clip bar, so this paraphrase is not misleading.

## Checks actually run (at 005481b, clean tree)

- `git status --short`: empty.
- `git log --oneline 72e3d75..005481b`, `git diff --stat` and `git diff 72e3d75..005481b`.
- `git show e39829e:src/godot-game/tests/scenarios/phase07-drivers.test.cjs`, lines 3680-3725, compared with both new sentences.
- A grep of both records for "this scene", "52 against 53", "49 against 47", "repair round 22" and "repair32R".

## Evidence limits

- This is a review of wording only. I made no `node --test`, binding `--check`, rendered, LAN, headless, Tier 1 or strict-build run. The 354/354 and binding figures in the round-21 record are the executor's, and the repair-32 review last reran them at 72e3d75. 005481b does not touch code.
- The limits from repair-32 still apply: snapshot counts come from the counting model, not bytes; Run 1 is derived from code; there is no horizontal two-clip model; the full 18-row hub session is shown only by the next full selected-set run.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T02:00:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

### Repair round 33 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: clean`, findings critical 0, warning 0, info 0, total 0, necessity 0, and it has no `repair33R-` heading. The body above is verbatim.
- Reviewed revision 005481bcd4b5fd640e198019a5a3023bc292b07e, base 72e3d75e3550a4b909d4e11342a0ded0f8d4e846, 2 files, depth standard (records only).
- Adjudication copied into the repair round 32 table: repair32R-IN-01 reads "Accepted in round" repair-33.
- The reviewer's two notes are not findings. The first (no "Repair round 22" section yet, and the SUMMARY's round-21 heading still says "awaiting the repair-32 review") is resolved by this merge commit, which adds the round-22 sections to 07-RENDERED-EVIDENCE and 07-31-SUMMARY and updates that heading; records only, after the reviewed revision. The second (the record paraphrases the comment's "this scene's" as applying to the cost) needs no change, per the reviewer.
- No new disposition. Every repair-round finding (repair1R-IN-01 to repair32R-IN-01) now reads "Accepted in round"; the two backlog dispositions (repair21R-IN-01, repair22R-IN-01) stay accepted as latent backlog 999.3 items under D-41. So the 07-31 repair cycle of repair rounds 14 to 22 closed clean at the reviewed HEAD 005481b. Task 2 of 07-31 resumes with the focused rendered rerun against Run 8's report.
- Front matter (07-31 Task 2): `revision` 83da9e2 → 005481b (`previous_revision` 54f1965 kept), `rounds` 29 → 38, `repair_rounds` 24 → 33, `repair_range` 58d9439..005481b, `repair_reviewed` 2026-12-05, `files_reviewed` 189 unchanged (every code path of the repair-25 to repair-33 lanes is already listed), `findings_repair_rounds` P1 1, P2 10, P3 50, total 61, open 0 (repair-25: one P2 and two P3; repair-26: one P2 and one P3; repair-27: one P2 and three P3; repair-28: three P3; repair-29: one P3; repair-30: two P3; repair-31: two P3; repair-32: one P3; repair-33: none). The code paths of the repair-25 to repair-32 lanes equal `git diff --name-only 83da9e2..005481b` without `.planning/` (3 paths: src/godot-game/tools/asset-pipeline/scenarios.cjs, src/godot-game/tests/scenarios/phase07-headless.cjs, src/godot-game/tests/scenarios/phase07-drivers.test.cjs).

## 07-31 repair round 23 (Run 10 failure F60, D-42) and the repair round 34 request

**Status: recorded at the merge of repair-34 to repair-39 (07-31 Task 2, 2026-12-05).** The repair-33 entry above closed repair rounds 14 to 22 clean at 005481b. The focused attempt Run 9 (`a89b50c7-b096-4e01-9b20-1bcca3d63852`, revision b835899) then passed apart from the nine declared rows: F58 and F59 passed. The fresh full selected-set run, Run 10 (`89725833-3c18-49db-8b4c-bd3d7da5686c`, revision b835899, `--phase-end --phase 7`), failed with 186 passed and 10 failed of 196. The nine declared rows failed with their signatures, and one row failed outside them: F60 (`asset-pipeline.content.census`, `CENSUS_NATIVE_CONTENT en-0 []`). Every census outcome passed, but the `en-0` child's stderr holds the .NET bridge error "Handle is not initialized" from `ResourceLoader.Load<Texture2D>` in `WorldPreview.Attach()`. That is the known intermittent "Item preview managed handle failure" (docs/workflow/engine-defects.md), at a hub load site the Phase 5 workaround does not cover. Under creator decision D-42, repair round 23 extended that workaround to every hub load site (`HubResources`); under D-43 the creator accepted the hub session's memory residency. 07-RENDERED-EVIDENCE records both runs. Repair rounds 23 to 27 recorded their requests and fixes in 07-RENDERED-EVIDENCE and 07-31-SUMMARY only; this entry and the six review entries below bring them into the ledger. The front matter binding moves only with the clean repair-39 review (merge record at the end).

### Repair round 34 request

- Previous revision: 208d353bfdef20d0b668786824e5fc08195f5ed7 (the Run 9 and Run 10 record; only `.planning/` differs from Run 10's tested revision b835899). Scope: 19 paths, one lane R (src/godot-game/game/inspection/HubResources.cs, src/godot-game/game/inspection/InspectionRoot.cs, src/godot-game/game/inspection/WorldPreview.cs, src/godot-game/game/inspection/BuildingPreview.cs, src/godot-game/game/inspection/CampLayouts.cs, src/godot-game/game/inspection/CharacterPreview.cs, src/godot-game/game/inspection/CorpsePreview.cs, src/godot-game/game/inspection/CrowdPreview.cs, src/godot-game/game/inspection/IdentityKit.cs, src/godot-game/game/inspection/InventoryLayouts.cs, src/godot-game/game/inspection/SessionLayouts.cs, src/godot-game/tests/verification/HubResourceRetentionTests.cs, docs/workflow/engine-defects.md, docs/code/engine-generated-spans.json, src/godot-game/tools/gameplay-checks/required-cases.json, src/godot-game/tools/verification/required-cases.json, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md).
- Fix: daa45f6 (`HubResources` keeps every hub resource wrapper alive for the hub session: `InspectionRoot._Ready` opens the session before any selection and `_ExitTree` closes it last, and all 24 other `ResourceLoader.Load` sites in `game/inspection` pass their result to `HubResources.Keep`; Tier 1 `HubResourceRetentionTests`; engine-defects.md records the recurrence and the extended workaround). Rebind: a01a38e (current producer replay), 04a69f6 (ac-08 bindings, rows 713), 68a30a8 (both producer stages pinned to the re-derived spans registry). Decision: cd39c4a (D-42). Record: eb6a6a5 (repair round 23).
- Checks at cd39c4a and 68a30a8 (07-RENDERED-EVIDENCE "Repair round 23"): `check.cjs --case basic.strict-build,basic.pure` PASS 2/2 (`540257fd-27fa-4088-929e-bf3b2fd7d064`), Tier 1 with the four new tests; the ac-08 callers and spans consumers 7/7 (`97fa37eb-403f-4d13-bdd8-1270df1a48be`) and `gameplay-checks.core.permissions` PASS (`324949d4-d0bc-472b-9ab4-0357d9f5b63e`); the three `--check` modes PASS after the rebind; the hub-related verification classes from the test DLL 346 of 437 (the other 91 need inputs only their asset-pipeline cases provide); `node --test` drivers 518/518 and tools 195/195; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0. Counterfactual: all four Tier 1 tests fail on 208d353's production sources. No census, rendered, headless or LAN run; no game window.
- Request file: .local/temp/phase07-review/repair-34/request.json (ignored), revision eb6a6a558139db4a62362c37264050c0e53fd284, depth deep.

## 07-31 repair round 34 review

**Status: reviewed (2026-12-05), `issues_found`; all four findings are fixed and were accepted in repair-35 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed repair round 23 as `git diff 208d353 eb6a6a5` over 19 paths at deep depth. It raised one warning (repair34R-WR-01, P3) and three info items (repair34R-IN-01, IN-02, IN-03, P3), disposed below.

### Repair round 34, lane R (19 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-34/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-34
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T17:30:22Z
depth: deep
revision: eb6a6a558139db4a62362c37264050c0e53fd284
base_revision: 208d353bfdef20d0b668786824e5fc08195f5ed7
files_reviewed: 19
files_reviewed_list:
  - src/godot-game/game/inspection/HubResources.cs
  - src/godot-game/game/inspection/InspectionRoot.cs
  - src/godot-game/game/inspection/WorldPreview.cs
  - src/godot-game/game/inspection/BuildingPreview.cs
  - src/godot-game/game/inspection/CampLayouts.cs
  - src/godot-game/game/inspection/CharacterPreview.cs
  - src/godot-game/game/inspection/CorpsePreview.cs
  - src/godot-game/game/inspection/CrowdPreview.cs
  - src/godot-game/game/inspection/IdentityKit.cs
  - src/godot-game/game/inspection/InventoryLayouts.cs
  - src/godot-game/game/inspection/SessionLayouts.cs
  - src/godot-game/tests/verification/HubResourceRetentionTests.cs
  - docs/workflow/engine-defects.md
  - docs/code/engine-generated-spans.json
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 1
  info: 3
  total: 4
  necessity: 0
status: issues_found
```

# Phase 7 repair round 34, lane R: review of repair round 23 (F60, D-42)

**Scope.** This review covers `git diff 208d353 eb6a6a5` over the 19 lane-R paths. The range has six commits: daa45f6 (the fix, the Tier 1 test and engine-defects.md), a01a38e, 04a69f6 and 68a30a8 (the rebind), cd39c4a (D-42) and eb6a6a5 (the records). I traced:
- every `ResourceLoader.Load`/`GD.Load` in `game/inspection` and every other way the hub obtains a managed wrapper of a shared native resource (`.Texture` getters, `AtlasTexture.Atlas`, `GetAnimation`, theme or font getters);
- the `Dispose` calls in the hub, to check that no kept resource is ever disposed;
- `InspectionRoot`'s lifecycle (`_Ready`, `_ExitTree`, `AcceptPreview`) and `InspectionShell.Install`/`Detach`;
- how every harness creates and tears down the hub (`census.cjs`, `hub.cjs`, `audio.cjs`, `world.cjs`, `text-data.cjs`, `bodies-a.cjs`);
- the gameplay users of `CharacterPreview` (`FoundationActorArt`, `FoundationAppearanceAssets`, `FoundationInventoryArt`);
- the Run 10 stack in `census-native-en-0.stderr.log`.

No game window was opened and no tracked file was edited. The tree was clean at eb6a6a5 at the start and at the end.

## What holds

- **The F60 site and every other load site are covered.**
  - `game/inspection` has no subfolders. It has 25 `ResourceLoader.Load` calls and no `GD.Load` or fully qualified spelling.
  - 24 of them are the single `resource:` argument of `HubResources.Keep`, including both atlases in `WorldPreview.Attach` (`:222`, `:225`). The 25th is the `PackedScene` in `WorldPreview.ProjectInspectorItem` (`:776`), which the Phase 5 `ItemScenes` owner retains.
  - I counted the record's breakdown and it is right: ten theme sites, thirteen texture sites and one font site.
  - The hub calls no `Foundation*` loader.
  - `InspectionShell.Install`'s `GetAnimation` would hand out a wrapper of a scene-cached `Animation`, but only for a preview that already holds an `AnimationPlayer` when it is installed. Every current caller installs an empty root, and `InspectionRoot.AcceptPreview` has no caller. So no uncovered acquisition path is live today.
- **The holder is correct for the way it is used.**
  - `Keep` returns its argument unchanged. Null passes through to the existing `?? throw`.
  - The session counter supports nested sessions: two hubs in one process keep everything until the last one closes, and the GC test proves it.
  - No kept resource is ever disposed. Every hub `Dispose` targets an `AtlasTexture`, `StyleBox`, `AudioStreamWav` or other resource the hub created itself. So a later load of a cached resource returns the same held wrapper, and the reference-equality set grows only with distinct resources.
- **Thread safety holds by construction.** Every `Keep` call wraps a `ResourceLoader.Load`, a native call that `EngineAccessPolicy` only allows after `_gateway.RequireThread()`. So the set is only ever touched on the main thread, and the finalizer thread never touches it.
- **Session order.**
  - `Open` is the second statement of `_Ready`, before `_shell.Attach()` and `Recheck()`.
  - The constructor (`ResourceBrowser`) and field initializers load nothing.
  - `_Process` cannot run before `_Ready`.
  - Every harness frees the hub before `quit` on its normal path, so `_ExitTree` runs and the session closes. That includes `census.cjs:567`, `hub.cjs`, `audio.cjs:1510`, `world.cjs:726` and `text-data.cjs:293`.
  - Releasing the held wrappers in `_ExitTree` while the hub's nodes still exist is not the F60 window. Those natives are still referenced, so the bridge holds them with strong handles until the nodes are freed, and nothing loads them again afterwards.
- **Gameplay is unaffected while sessions are balanced.** `FoundationActorArt` → `CharacterPreview.OpenComposition` → `Texture` calls `Keep` outside any session, and `Keep` then holds nothing. No game process hosts the hub (`run/main_scene.asset_inspection` is a separate main scene).
- **Memory is bounded and acceptable for a developer hub.** The set holds at most one wrapper per distinct resource. Decoded RGBA8, all 17 PNGs under `game/assets` total about 55 MiB. The largest are `donor-kit.png` (21.6 MiB), `effects.png` (16.0) and `environment.png` (8.0). The themes and fonts are small. That ceiling is reached only if a session visits every atlas.
- **The static holder is a justified deviation.**
  - `HubResources` makes no Godot call, so it needs no `EngineAccessPolicy` row, and the strict build and the rules cases pass.
  - `ProofSequence` already uses static mutable state in the game assembly.
  - The records disclose the trade-off with threading an instance to about a dozen preview signatures (SUMMARY "Deviation", evidence "Why a static holder").
  - The cost is hidden coupling: `CharacterPreview`, which gameplay also uses, now reads process-wide hub state. The records state this.
- **The Tier 1 tests are not vacuous.**
  - `Keep_OpenHubSession_RetainsWrapperUntilLastClose` fails against a `Keep` that holds nothing (the first `IsAlive` is false). It also fails against one that never releases (the last `IsAlive` is true), and that final `false` assertion also shows that nothing else roots the stand-in.
  - The stand-in is created inside a `NoInlining` method. `HashSet<T>.Clear` clears its entry array for reference types, and xUnit runs a class's tests one after another. So the GC assertion is deterministic. Five runs of mine gave 4/4.
  - At 208d353 the two holder tests stop with `TypeLoadException`, the site test sees 24 unretained sites, and the session test fails on the `_Ready` prefix. This matches the record.
  - Loading a fresh copy of the game assembly per test is the established pattern (`AudioPresentationTests`, `CampLayoutTests`, `ContentInspectorTests` and others).
- **The rebind followed the documented procedure, and its values are honest.**
  - Order: `current-replay --write` (a01a38e), then `ac08-bindings --write` (04a69f6), then the two `registries.spans` pins (68a30a8), each in its own commit after the code commit. This is the order 590f96c set in repair round 5.
  - The pinned `3b3939ccfe9d…` equals `sha256sum docs/code/engine-generated-spans.json` at eb6a6a5. The old pin `bd57c7fc2b91…` equals the file at 208d353.
  - The registry diff contains only regenerated `currentProducerReplay` data: ten changed source hashes, `HubResources.cs` added as input 97 and as a snapshot, and the reordered snapshot list.
  - My three `--check` runs reproduce the recorded values exactly (see Checks).
- **The records mostly state their limits honestly.** engine-defects.md keeps "Working diagnosis", says the order was not traced and keeps "A passing rerun alone cannot resolve the intermittent failure". It lists the gameplay loads it does not cover. The SUMMARY's Limits says F60 has no engine evidence yet. The exception is WR-01.

## Warnings

### repair34R-WR-01: The record says a passing census, together with the Tier 1 test, "proves the fix". It also labels an untraced hypothesis as the "Cause" (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1748`: "The defect is intermittent (it passed in Runs 1 and 8 at the same code), so a passing census proves the fix only together with the Tier 1 binding."
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1719`: heading "**Cause, from the Run 10 stack.**", followed by "The bridge swaps a wrapper's GC handle when the native reference count of a cached resource changes. Each world preview held its atlas wrapper only in a field, so the wrapper became eligible for finalization when the selection retired the preview".

**Issue.**
1. **A census pass plus the Tier 1 test does not prove the fix.**
   - The Tier 1 test proves only that wrappers are retained: `Keep` holds, `Close` releases, and every load site is wrapped.
   - Whether retention removes the race is exactly what has not been traced.
   - A census pass is one sample of an intermittent failure that also passed at the unfixed code (Runs 1 and 8).
   - engine-defects.md:83, the authority this round extends, says the opposite: "Keep the workaround until engine source or a targeted trace establishes safe wrapper reuse. A passing rerun alone cannot resolve the intermittent failure."
   - If the focused attempt passes, this sentence lets the next record call F60 fixed on evidence that cannot establish it.
2. **The "Cause" paragraph states a hypothesis as fact.** The paragraph does end "The order of finalization and reuse was not traced", but the heading and the two declarative sentences present the mechanism as established. engine-defects.md calls the same reasoning a "Working diagnosis".
   - The mechanism is also simplified. While the preview's nodes and `AtlasTexture`s still reference the atlas, the bridge holds the wrapper with a strong handle. The wrapper becomes collectable only after those native users are freed and the reference count falls to 1, not "when the selection retired the preview".
   - This is the same kind of wording repair25R-WR-02 corrected for F58 ("proven" against "inferred").

**Fix.**
- :1748: "A passing census is consistent with the fix but cannot prove it: the defect is intermittent and passed at the unfixed code in Runs 1 and 8. The Tier 1 test proves only that the wrappers are retained."
- :1719: rename the heading to "Working diagnosis, from the Run 10 stack". Phrase the two sentences as the hypothesis ("consistent with …"), and say the wrapper becomes collectable once the preview's native users are freed.

## Info

### repair34R-IN-01: The session can be left open, or closed early, without any signal. `Close` is the last statement of `_ExitTree`, and an unmatched `Close` is silently ignored (P3)

**File:**
- `src/godot-game/game/inspection/InspectionRoot.cs:126-153` (`HubResources.Close()` at :152, after ten teardown calls).
- `src/godot-game/game/inspection/HubResources.cs:20-31` (`if (_sessions == 0) return;`).
- `src/godot-game/tests/verification/HubResourceRetentionTests.cs:82` (requires `_ExitTree` to *end* with `Close`).

**Issue.**
- **An exception earlier in `_ExitTree` skips `Close`.** That includes any preview's `Close`/`Detach`, `_shell.Detach()` or a `GetNode` that returns null. The process-wide counter then stays at 1 or more. Every wrapper stays held until the process exits, and any later `Keep` in that process retains as well, including gameplay `CharacterPreview`. That contradicts "Outside a hub session nothing is held" (engine-defects.md:81, SUMMARY :814, RENDERED-EVIDENCE :1721).
- **Re-adding the same root closes the session without reopening it.** If the same `InspectionRoot` is removed and added again, `_ExitTree` runs on removal but `_Ready` does not run again. The session closes, protection silently stops, and the next `_ExitTree`'s `Close` is swallowed by the guard.
- **A second hub in the same process is not protected at its first loads.** Such a hub starts right after the first session released its wrappers. Its first loads can then meet a wrapper that is being finalized, which is the window the workaround closes inside a session.
- No harness or player path does any of this today. Every harness creates one hub per process and frees it before `quit`, and re-adding already breaks the hub's own signal wiring. So the consequence is latent.
- The guard's behaviour is not asserted anywhere. `Keep_NoHubSession_RetainsNothing` calls `Close` first, but it would pass the same if `Close` let the count go to −1.

**Fix (optional).**
- Put `HubResources.Close()` in a `finally` around the teardown, or make it the first statement, and update the session test to match.
- Optionally pair `Open` with `_EnterTree` instead of `_Ready`.
- Optionally report an unmatched `Close` (for example `GD.PushError` from `InspectionRoot`), or assert it in a test, instead of ignoring it silently.

### repair34R-IN-02: "Only the wrappers' lifetime changes" understates the change. The native resources also stay resident for the whole session (P3)

**File:**
- `docs/workflow/engine-defects.md:81` ("Each load still runs on every selection, so only the wrappers' lifetime changes").
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1721` (same claim).
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:814` ("only the lifetime changes").
- `.planning/phases/07-camp-economy-and-development/07-CONTEXT.md:122` ("touches only the wrappers' lifetime").

**Issue.** A held managed wrapper holds a native reference, so each kept texture, theme and font now stays resident, decoded and cached, from its first load until the session ends. Before the change it was freed once its last preview was gone. The set is bounded, and at most about 55 MiB of decoded atlas data (see What holds) is fine for a developer hub. But the records never state this residency or size it, and "only the wrappers' lifetime" reads as if native memory were unaffected.

**Fix.** Add one clause to engine-defects.md:81 (and the evidence record if wanted): "and with them the native resources, which stay loaded for the session; all atlases together are about 55 MiB decoded".

### repair34R-IN-03: The edited status paragraph calls the original workaround "the Phase 4 workaround". engine-defects.md and the history attribute it to Phase 5 (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:7`: "a hub load site the Phase 4 workaround does not cover. Under creator decision D-42, repair round 23 extends that workaround".

**Issue.** engine-defects.md:10 ("Workaround implemented in Phase 5 …") and :74 ("The Phase 5 workaround did not cover that load site") give Phase 5. `WorldPreview.ItemScenes` first appears in b9aaa2b ("Phase 5: CI and repeatable game testing"). The defect was seen in Phase 4, but the workaround dates from Phase 5. This round edited the line, so the wording is in scope.

**Fix.** Change it to "the Phase 5 workaround" (or "the workaround of the Phase 4 defect").

## Notes that are not findings

- D-42 (07-CONTEXT.md:122) says the change follows "the existing pattern in which `InspectionRoot` owns the retention". Strictly, `InspectionRoot` owns the session, and a process-wide static owns the wrappers. The SUMMARY and the evidence record describe the deviation accurately. D-42 also classifies F60 as "the known … engine defect, … not a Phase 7 game defect". That is the creator's classification, on a diagnosis that is still untraced, and it is recorded as a decision, so I leave it.
- The site test scans only the top level of `game/inspection` and matches the `ResourceLoader.Load`/`GD.Load` spellings. That is enough today: there are no subfolders and no other spellings. The exact count of 25 forces a decision whenever a load site is added.
- The Tier 1 tests need `PHASE1_ROOT`. Run directly from the test DLL without it, all four stop with `DirectoryNotFoundException`, as the other root-relative tests do. The verification runner sets it.

## Checks actually run (at eb6a6a5, clean tree)

- `git status --short`: empty, before and after.
- `KingdomZombies.Phase1.Tests.exe --filter-class KingdomZombies.Phase1.Tests.HubResourceRetentionTests` from the existing 17:57 build. I confirmed the build contains `HubResources` in the game DLL and the new test class in the test DLL, and that it is newer than daa45f6. With `PHASE1_ROOT` set to the worktree, 5 runs all gave 4/4. Without it, 4/4 fail with `DirectoryNotFoundException` (environment only).
- `node src/godot-game/tools/verification/current-replay.cjs --check`: `PASS current-replay 57 historical, 30 changed, 41 added; sourceInputsSha256 6216b65b057a34e7…`.
- `node src/godot-game/tools/verification/ac08-bindings.cjs --check`: `PASS ac08-bindings eb6a6a558139 rows=713 checked=395 sourceStages=25 callers=6 repositorySha256=a72fae0866bb5e9c…`.
- `node src/godot-game/tools/verification/asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- `sha256sum` of `engine-generated-spans.json` at eb6a6a5 and 208d353, compared with both `registries.spans` pins.
- A structural JSON diff of the spans registry and `required-cases.json` between 208d353 and eb6a6a5 (scratchpad `jdiff.cjs`).
- A decoded-size count of every PNG under `game/assets` (scratchpad `pngdims.cjs`).
- No build was made, and no `.local/temp/build-*` entry was created.

## Evidence limits

- I made no rendered, headless, LAN or census run, no strict build, no `node --test` run and no `check.cjs` invocation. The strict-build, 7/7, permissions, 346/437 and 518/518 figures in the round-23 record are the executor's.
- I did not rebuild 208d353 to rerun the counterfactual. The "all 4 fail without the fix" result is checked by reasoning from the test code, not by execution.
- The race itself is untraced. Neither the Tier 1 test nor this review can show that retention removes F60. Only engine-source analysis or a targeted trace can, and an intermittent pass in the focused attempt cannot (WR-01).
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T17:30:22Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 34 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 3, total 4, necessity 0, matching its `repair34R-WR-01`, `repair34R-IN-01`, `repair34R-IN-02` and `repair34R-IN-03` headings. The body above is verbatim.
- Reviewed revision eb6a6a558139db4a62362c37264050c0e53fd284, base 208d353bfdef20d0b668786824e5fc08195f5ed7, 19 files.
- No earlier finding was under adjudication: repair-33 had closed the previous cycle clean.
- The reviewer's three notes are not findings and need no change: D-42's wording is the creator's decision, the site test's scope and exact count hold today, and the Tier 1 tests need `PHASE1_ROOT` like the other root-relative tests.
- All four findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 24, records only. A fresh round (repair-35) adjudicated them; the executor wrote no acceptance of its own. No C# or test code changed.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair34R-WR-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md, docs/workflow/engine-defects.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md | f39f11b | none (records only). "Not run" in repair round 23 now says the Tier 1 tests prove only that the wrappers are kept alive, a passing census rerun proves nothing about F60 (the census also passed at the unfixed code in Runs 1 and 8), and whether the fix removes F60 is unproven; "Cause" is now a "Working diagnosis" hypothesis | repair-35 |
| repair34R-IN-01 | P3 | Fixed (recorded as known limits; code unchanged) | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md, docs/workflow/engine-defects.md | f39f11b | none (records only). The four latent session limits are recorded: an earlier throw in `_ExitTree` skips `Close`; re-adding the same root closes the session without reopening it; a hub created after an earlier one closed loads unprotected at first; an unmatched `Close` is silently ignored. None occurs in a current harness or player path. Repair-35 confirmed the four limits against the code and noted limit 3 was stated too broadly, narrowed in repair round 25 | repair-35 |
| repair34R-IN-02 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md, docs/workflow/engine-defects.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md | f39f11b | none (records only). The records now say the native textures, themes and fonts also stay loaded for the whole hub session, about 55 MiB decoded if every atlas is visited. Repair-35 found the acceptance wording unrecorded (repair35R-IN-01, now D-43) | repair-35 |
| repair34R-IN-03 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md | f39f11b | none (records only). "the Phase 4 workaround" is now "the Phase 5 workaround" in the evidence status paragraph and the SUMMARY's Run 10 entry; "Phase 4 diagnosis" stays | repair-35 |

### Repair round 35 request

- Previous revision: eb6a6a558139db4a62362c37264050c0e53fd284 (repair-34). Scope: 4 paths, one lane R (docs/workflow/engine-defects.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md), with repair-34 R.md as required reading.
- Records: f39f11b (repair round 24). No C# or test code changed, so no rebind.
- Checks (07-RENDERED-EVIDENCE "Repair round 24"): the three `--check` modes PASS with unchanged values (`sourceInputsSha256 6216b65b057a…`, `rows=713 checked=395 callers=6 repositorySha256=a72fae0866bb…`, `modules=423 valid=180`); `node --test` drivers 518/518 and tools 195/195; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0. No build and no game window.
- Findings under adjudication (lane R): repair34R-WR-01, repair34R-IN-01, repair34R-IN-02, repair34R-IN-03 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-35/request.json (ignored), revision f39f11be79510fd4a9d72650be582398d6698636, depth standard.

## 07-31 repair round 35 review

**Status: reviewed (2026-12-05), `issues_found`; both findings are fixed and were accepted in repair-36 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-34 fixes as `git diff eb6a6a5 f39f11b` over 4 paths at standard depth. It resolved all four and raised two info items (repair35R-IN-01, IN-02, P3), disposed below.

### Repair round 35, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-35/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-35
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T17:40:14Z
depth: standard
revision: f39f11be79510fd4a9d72650be582398d6698636
base_revision: eb6a6a558139db4a62362c37264050c0e53fd284
files_reviewed: 4
files_reviewed_list:
  - docs/workflow/engine-defects.md
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 2
  total: 2
  necessity: 0
status: issues_found
```

# Phase 7 repair round 35, lane R: review of repair round 24 (records after repair-34)

**Scope.** This review covers `git diff eb6a6a5 f39f11b`, one commit (f39f11b) that changes only the four lane-R record files. No C#, test, tool or registry file changed. I checked every changed statement against the unchanged code it describes:
- `src/godot-game/game/inspection/HubResources.cs`
- `src/godot-game/game/inspection/InspectionRoot.cs` (`_Ready` :65-90, `_ExitTree` :126-153)
- `src/godot-game/tests/verification/HubResourceRetentionTests.cs`
- `Inspection.tscn`, `InspectionTheme.tres`, and the 25 load sites in `game/inspection`

I also checked the statements against `04-24-SUMMARY.md`, D-42 and the repair-34 R.md. No game window was opened and no tracked file was edited. The tree was clean at f39f11b at the start and at the end.

Necessity is not assessed: the change is records only, so no code guard is in scope.

## What holds

- **repair34R-WR-01 is fixed.**
  - The evidence record no longer says a passing census "proves the fix". "Not run" (:1748-1752) now says three things: the Tier 1 tests prove only that the wrappers are retained; a passing census proves nothing about F60, because the census passed at the unfixed code in Runs 1 and 8; and whether retention removes F60 is unproven.
  - "Cause" is now "Working diagnosis … This is a hypothesis; it was not traced" (:1719). It states the strong-handle period correctly: the wrapper becomes collectable only after the native users are freed and the reference count falls back to the wrapper's own reference.
  - engine-defects.md "Working diagnosis" (:76) makes the same correction. "Verification" (:90) adds that neither the Tier 1 tests nor a passing `world.replacement` or census run proves the workaround. It backs this with the five Phase 4 reruns, which 04-24-SUMMARY:110 records.
  - The D-42 note (07-CONTEXT:123) and the SUMMARY (:826) say the same.
  - A repository-wide search finds no remaining statement that F60 is fixed, resolved or proven. The only "proves the fix" left in the four files is in the round-24 bullets, which quote and retract it.
- **repair34R-IN-01 is recorded, and the four limits match the code.**
  1. `HubResources.Close()` is the last statement of `_ExitTree` (`InspectionRoot.cs:152`). A throw in the ten teardown calls or eight `GetNode` unsubscriptions before it skips the call. The static counter then stays above zero for the process, and any later `Keep` in that process retains, including gameplay `CharacterPreview` (`CharacterPreview.cs:2027`).
  2. Removing and re-adding the same root runs `_ExitTree` (`Close`, which clears the set at count 0) but not `_Ready`, because Godot calls `_Ready` once per node unless `RequestReady` is called. The next `Close` then hits the guard.
  3. A hub created after the first one closes calls `Open` only after `_held.Clear()` released the old wrappers, so its first loads have the unprotected window.
  4. The guard `if (_sessions == 0) return;` (`HubResources.cs:22-25`) is not asserted. `Keep_NoHubSession_RetainsNothing` (:43-50) calls `Close` first, and it would also pass at −1, because `Keep` retains only when `_sessions > 0`.
  - "The code is unchanged" is true: the diff touches no source.
  - The reason for no backlog entry also holds. 999.1 came from quick task 261123-ltj's context, 999.2 from the creator, and 999.3 from D-40/D-41.
- **repair34R-IN-02 is fixed.** Every place that said "only the wrappers' lifetime changes" now states the native residency: engine-defects.md:81, evidence :1721, SUMMARY :814 and the D-42 note.
  - The figure has its basis where it is first stated: "the 17 PNGs under `game/assets` total about 55 MiB decoded (RGBA8)" (:1721). engine-defects.md:81 gives the same basis without the format. The SUMMARY and CONTEXT say "about" and point to the evidence record.
  - I recomputed it from the PNG headers and got 17 files and 55.3 MiB at 4 bytes per pixel. The largest are `donor-kit.png` (21.6 MiB), `effects.png` (16.0) and `environment.png` (8.0).
  - "about" marks it as an approximation computed from image sizes, not a measurement. See IN-01 and IN-02 for the two clauses around it.
- **repair34R-IN-03 is fixed.** "Phase 5 workaround" is now used in the evidence status paragraph (:7) and in the SUMMARY's Run 10 entry (:796), matching engine-defects.md:10/:74 and D-42.
  - The only remaining "Phase 4 workaround" strings are the round-24 bullets that quote the correction.
  - "Phase 4 diagnosis" (:1719, :1754) is right: 04-24-SUMMARY:110 records the suspected finalizer race in Phase 4 and says the workaround was "not applied" there.
- **The in-place edits to the append-only evidence file are all listed in the round-24 section.**
  - Status paragraph: IN-03, plus the routine status refresh.
  - "Cause" renamed to "Working diagnosis": WR-01.
  - "Fix" residency clause: IN-02.
  - "Not run" rewrite: WR-01.
  - The inserted "Known limits of the hub session" block (:1756-1761): IN-01. That block is itself labeled "recorded in repair round 24".
  - No failure outcome, run identity or count was rewritten.
  - The SUMMARY's two in-place edits (:796 and :814) are listed in its round-24 IN-03 and IN-02 bullets.
- **No contradiction with engine-defects.md or D-42.**
  - D-42 still classifies F60 as the known engine defect. The round keeps that classification and calls only the mechanism a hypothesis.
  - D-42's original wording ("touches only the wrappers' lifetime", "`InspectionRoot` owns the retention") is left as decided, and the note under it corrects it without rewriting the decision.
  - engine-defects.md's rule "Keep the workaround until engine source or a targeted trace establishes safe wrapper reuse" is repeated in the evidence record (:1752), not weakened.
- **The checks recorded for round 24 reproduce.** The three `--check` modes at f39f11b give:
  - `PASS current-replay 57 historical, 30 changed, 41 added; sourceInputsSha256 6216b65b057a34e7…`
  - `PASS ac08-bindings f39f11be7951 rows=713 checked=395 sourceStages=25 callers=6 repositorySha256=a72fae0866bb5e9c…`
  - `PASS asset-bindings modules=423 valid=180`

  These are the recorded values, so no rebind was needed.

## Info

### repair35R-IN-01: The records say the residency "is accepted for a developer hub", including in a note under creator decision D-42. No one recorded that acceptance (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-CONTEXT.md:123` ("which is bounded and accepted for a developer hub (repair34R-IN-02)")
- `docs/workflow/engine-defects.md:81` ("This is accepted for a developer hub.")
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1721` ("It is accepted for a developer hub."), :1771
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:814`, :828

**Issue.**
- The only source for the judgment is the repair-34 review. Its "What holds" says "acceptable for a developer hub", and IN-02 says "is fine for a developer hub". That is a reviewer's opinion.
- The records turn it into the passive "accepted", with no one named as accepting it.
- In 07-CONTEXT.md, the decision register, the sentence sits under D-42 ("The decision itself stands"). There it reads as a creator acceptance of the session-long residency, but D-42 and the creator's instructions contain no such acceptance.
- No behavior depends on this, but a later round could cite it as a creator decision.

**Fix.** Name who judged it, for example "which the repair-34 review judged acceptable for a developer hub". Use the same wording in engine-defects.md:81, evidence :1721/:1771 and SUMMARY :814/:828. Alternatively, have the creator confirm it as part of D-42.

### repair35R-IN-02: The "Fix" paragraph says each resource "was freed once its last preview was gone" before the change. That is not true of the inspection theme or the donor-kit atlas it references (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1721` ("each stays loaded, decoded and cached from its first load until the session closes, where before it was freed once its last preview was gone")

**Issue.**
- `Inspection.tscn:6` declares `res://assets/ui/InspectionTheme.tres` as an external resource, and `:22`/`:57` assign it to hub nodes. So the hub scene already kept the theme loaded for the hub's whole lifetime before repair round 23.
- `InspectionTheme.tres:3` references `res://assets/common/donor-kit.png`, the largest PNG (21.6 MiB decoded). So about 40% of the quoted ~55 MiB was resident for the whole session before the change as well.
- The claim is wrong for the theme sites (ten of the 24 kept sites) and for the largest atlas, and it overstates what the change adds. The extra residency is at most about 34 MiB.
- The 55 MiB is still a correct ceiling for total residency, and the error is on the safe side.

**Fix.** Qualify the clause, for example: "where before a preview-only resource was freed once its last preview was gone (the inspection theme and its donor-kit atlas were already held by the hub scene)". Optionally say that the increase over the previous residency is at most about 34 MiB.

## Notes that are not findings

- **Limit 3 is stated more broadly than it applies.** The records say "a second hub in the same process starts loading as the first session releases". That holds only for a hub created after the first one closes. Two hubs that coexist share one counted session, so both are protected until the last closes. The wording errs on the conservative side, matches the repair-34 description, and no harness creates two hubs. I leave it.
- **One causal claim is not shown by its reason.** Evidence :1756 says every harness frees the hub before `quit`, "so `_ExitTree` runs to its end". Freeing guarantees that `_ExitTree` runs, not that it completes. That it completes rests on the hub cases' clean-stderr requirement. Limit 1 covers the other case.
- **The SUMMARY drops a qualifier.** Its round-24 IN-01 bullet (:827) leaves out "in that process" for the gameplay `CharacterPreview` consequence. The evidence record and engine-defects.md state the qualifier, and the bullet points to them.
- **One bullet compresses the load-site claim.** Evidence :1750 says "every hub load site is wrapped". The exception, the `ItemScenes` `PackedScene` site, is stated precisely in the same section's "Fix" and "Tier 1 proof" and in engine-defects.md:90.
- **The ~55 MiB is an image-data figure.** It is computed from PNG dimensions at RGBA8. It excludes mipmaps, driver overhead and any CPU-side copy, and no `.import` file is tracked to confirm the import settings. "about" and "decoded (RGBA8)" describe it adequately.

## Checks actually run (at f39f11b, clean tree)

- `git status --short`: empty, before and after.
- `git diff eb6a6a5 f39f11b` in full, and `--stat`: four `.md` files, 59 insertions, 9 deletions. No source path changed.
- `node src/godot-game/tools/verification/current-replay.cjs --check`, `ac08-bindings.cjs --check` and `asset-bindings.cjs --check`, with the results above.
- A count of decoded PNG sizes under `src/godot-game/game/assets`, using the scratchpad script `png.cjs` outside the repository.
- Text searches across `.planning`, `docs` and `src/godot-game/game` for the following:
  - "Phase 4 workaround" and "Phase 4 diagnosis";
  - overclaim phrases ("proves the fix", "F60 fixed/resolved", "removes F60");
  - "accepted for a developer hub";
  - every `HubResources.Keep` and `res://` load path in `game/inspection`;
  - the theme's external resources;
  - the origins of the 999.x backlog entries.

## Evidence limits

- I made no build, no game, rendered, headless, LAN or census run, no `node --test` run and no `check.cjs` invocation. The 518/518, 195/195, `edge-check` and `check.cjs --list` results in the round-24 record are the executor's.
- The F60 race is still untraced. Nothing in this round, or in this review, shows that retention removes it. Only engine source or a targeted trace can, as the records now say.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T17:40:14Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

### Repair round 35 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 2, total 2, necessity 0, matching its `repair35R-IN-01` and `repair35R-IN-02` headings. The body above is verbatim.
- Reviewed revision f39f11be79510fd4a9d72650be582398d6698636, base eb6a6a558139db4a62362c37264050c0e53fd284, 4 files.
- Adjudication copied into the repair round 34 table: repair34R-WR-01, IN-01, IN-02 and IN-03 read "Accepted in round" repair-35.
- Of the reviewer's five notes, three made a statement inaccurate and are fixed in repair round 25 (limit 3 narrowed to a hub created after an earlier one closed; freeing the hub guarantees only that `_ExitTree` runs; the SUMMARY's round-24 bullet says "in that process"). The other two (the "every hub load site is wrapped" bullet and the "about 55 MiB" basis) are accurate where they stand and are left; the basis is now labeled as decoded image data.
- Both findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 25, records only; repair35R-IN-01 was decided by the creator as D-43. A fresh round (repair-36) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair35R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, docs/workflow/engine-defects.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md | 9b7ea7a | none (records only). The creator decided the residency as D-43 (07-CONTEXT.md): the hub keeps the resources it loads in memory while it is open, at most about 34 MiB over the behaviour before D-42, released when the hub closes, with gameplay unaffected. Every "accepted for a developer hub" now cites D-43 | repair-36 |
| repair35R-IN-02 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, docs/workflow/engine-defects.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md | 9b7ea7a, 681213f | none (records only). "Fix" in repair round 23 says the hub scene already held the inspection theme and its `donor-kit.png` (`Inspection.tscn:6`/`:22`); about 55 MiB is the ceiling for total residency and the change adds at most about 34 MiB, decoded image data only. Repair-36 found "no `.import` file is tracked" false as written (repair36R-IN-01), fixed in 681213f | repair-36 |

### Repair round 36 request

- Previous revision: f39f11be79510fd4a9d72650be582398d6698636 (repair-35). Scope: 4 paths, one lane R (docs/workflow/engine-defects.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md), with repair-35 and repair-34 R.md as required reading.
- Records: 9b7ea7a (repair round 25, with D-43). No C# or test code changed, so no rebind.
- Checks (07-RENDERED-EVIDENCE "Repair round 25"): the three `--check` modes PASS with unchanged values, each exit 0; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0. `node --test` was not rerun, because no driver, tool or test file changed. No build and no game window.
- Findings under adjudication (lane R): repair35R-IN-01, repair35R-IN-02 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-36/request.json (ignored), revision 9b7ea7abcadb3cba6119181a35635ffa0ee73e5a, depth standard.

## 07-31 repair round 36 review

**Status: reviewed (2026-12-05), `issues_found`; the finding is fixed and was accepted in repair-37 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-35 fixes as `git diff f39f11b 9b7ea7a` over 4 paths at standard depth. It resolved both, confirmed the residency figures from the PNG headers, and raised one info item (repair36R-IN-01, P3), disposed below.

### Repair round 36, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-36/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-36
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T19:32:01Z
depth: standard
revision: 9b7ea7abcadb3cba6119181a35635ffa0ee73e5a
base_revision: f39f11be79510fd4a9d72650be582398d6698636
files_reviewed: 4
files_reviewed_list:
  - docs/workflow/engine-defects.md
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 36, lane R: review of repair round 25 (records after repair-35)

**Scope.** This review covers `git diff f39f11b 9b7ea7a`, one commit that changes only the four lane-R record files (45 insertions, 11 deletions). No C#, test, tool or registry file changed. I checked every changed statement against the unchanged code and assets it describes:
- `src/godot-game/game/inspection/HubResources.cs`
- `src/godot-game/game/inspection/Inspection.tscn`
- `src/godot-game/game/assets/ui/InspectionTheme.tres`
- the PNG headers under `src/godot-game/game/assets`
- `src/godot-game/game/project.godot`

I also checked them against the repair-35 R.md, which this round answers. No game window was opened and no tracked file was edited. The tree was clean at 9b7ea7a at the start and at the end.

Necessity is not assessed: the change is records only, so no code guard is in scope.

D-43 is a creator decision made in this session. As instructed, I checked only that it is recorded faithfully and in the project's style. I did not question the decision.

## What holds

- **D-43 is recorded faithfully and in the register's style.**
  - 07-CONTEXT.md:124 uses the same form as D-41 and D-42: `**D-43 (creator, 2026-12-05; 07-31 repair-35 review, repair35R-IN-01):**`, followed by the decision, its basis and its evidence.
  - Its content matches the stated decision. The hub keeps the resources it loads in memory while it is open. This adds at most about 34 MiB over the behaviour before D-42. The memory is released when the hub closes, and gameplay is unaffected.
  - The gameplay claim holds. The hub is hosted only through the `run/main_scene.asset_inspection` feature override (`project.godot:15`). `Keep` retains only while `_sessions > 0` (`HubResources.cs:38`).
  - The exceptions point to the known limits in engine-defects.md. The anchor `#item-preview-managed-handle-failure` is the one D-42 already uses.
- **Every acceptance wording cites D-43.**
  - In the four files, "accepted for a developer hub" now appears only where it is quoted in the round-25 bullets (SUMMARY :838, evidence :1788).
  - Each former site now names D-43:
    - the D-42 note (CONTEXT :123)
    - engine-defects.md:81, which links to the Phase 7 context
    - evidence "Fix" (:1721) and the repair34R-IN-02 bullet (:1771)
    - SUMMARY "Fix" (:814) and its repair34R-IN-02 bullet (:828)
- **The residency figures are correct.** I recomputed them from the PNG headers at 4 bytes per pixel.
  - There are 17 PNGs under `game/assets`, totalling 55.32 MiB.
  - `common/donor-kit.png` is 2048×2763, which is 21.59 MiB.
  - The remainder is 33.73 MiB. "About 55 MiB" and "at most about 34 MiB" are therefore right.
  - `Inspection.tscn:6` declares `res://assets/ui/InspectionTheme.tres`, and `:22` assigns it to `Summary` (and `:57` to `Shell`). `InspectionTheme.tres:3` references `res://assets/common/donor-kit.png`. So the hub scene held both for its whole lifetime before repair round 23, as the records now say.
  - The scene also holds `bow.png` (`Inspection.tscn:3`), and the Phase 5 `ItemScenes` owner may already hold the equipment atlases. Both only lower the real increase, so "at most about 34 MiB" stays a correct upper bound.
  - "Decoded image data only" is stated in every place that gives the figures. RGBA8 overstates any PNG that has no alpha channel, which again keeps the figure on the safe side.
- **Limit 3 is narrowed correctly.** `Open` increments `_sessions`, and only the `Close` that reaches 0 calls `_held.Clear()` (`HubResources.cs:14-31`). So two hubs that exist at the same time share one counted session and stay protected until the last one closes. Only a hub created after an earlier one has fully closed meets the unprotected window. The evidence (:1760), engine-defects.md (:87) and the SUMMARY (:827) now say this.
- **The `_ExitTree` wording is narrowed correctly.** The evidence lead sentence (:1756) now says only that `_ExitTree` runs. It says that freeing does not show `_ExitTree` runs to its end, and it points to limit 1. The lead sentence in engine-defects.md never made the stronger claim.
- **The SUMMARY's round-24 IN-01 bullet** (:827) now says "in that process", which matches the evidence and engine-defects.md.
- **The in-place edits to the append-only evidence file are listed completely.** They are the status paragraph, "Fix", the lead sentence and limit 3 of the known limits, and the repair34R-IN-02 bullet. This is exactly the set of hunks in the diff. No failure outcome, run identity or count was rewritten.
  - "Three of the five notes … are fixed; the other two are left" matches the five notes in the repair-35 R.md.
- **The recorded checks reproduce.** At 9b7ea7a:
  - `PASS current-replay 57 historical, 30 changed, 41 added; sourceInputsSha256 6216b65b057a34e7…`
  - `PASS ac08-bindings 9b7ea7abcadb rows=713 checked=395 sourceStages=25 callers=6 repositorySha256=a72fae0866bb5e9c…`
  - `PASS asset-bindings modules=423 valid=180`

  These are the recorded values, apart from the HEAD prefix, so no rebind was needed.

## Info

### repair36R-IN-01: "No `.import` file is tracked" is literally false. `src/godot-game/game/icon.svg.import` is tracked; only the PNGs have no tracked `.import` file (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-CONTEXT.md:124` (D-43: "because no `.import` file is tracked to confirm the import settings")
- `docs/workflow/engine-defects.md:81` ("mipmaps are not confirmed, because no `.import` file is tracked")
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1721`, :1789
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:839`

**Issue.**
- `git ls-files '*.import'` returns `src/godot-game/game/icon.svg.import`, so a tracked `.import` file exists.
- That file sets `mipmaps/generate=false` for the SVG icon.
- None of the 17 PNGs under `game/assets` has a `.import` file, tracked or on disk. So the intended conclusion still holds: the PNGs' mipmap setting cannot be confirmed from the repository.
- The figures are not affected. The flaw is in the sentence's stated reason, which a reader can disprove with one command.
- The wording came from the repair-35 review's own note, which said the same thing.

**Fix.** Say "no `.import` file is tracked for the PNGs" (or "for the PNGs under `game/assets`") in the five places listed. D-43's wording can be corrected the same way as the D-42 note, in a dated note under the decision, so that the decision text itself is left as recorded.

## Notes that are not findings

- The theme embeds its fallback `FontFile` sub-resources (`InspectionTheme.tres`), so the hub scene already held those fonts too. The records speak only of decoded image data when they give the 34 MiB increase, so the statement is accurate.
- The evidence status paragraph says D-43 accepts "the hub session's memory residency" without giving the figure. The figure is in "Fix" and D-43, so the summary is accurate.

## Checks actually run (at 9b7ea7a, clean tree)

- `git status --short`: empty, before and after.
- `git diff f39f11b 9b7ea7a` in full, and `--stat`.
- `node src/godot-game/tools/verification/current-replay.cjs --check`, `ac08-bindings.cjs --check` and `asset-bindings.cjs --check`, with the results above.
- A count of decoded PNG sizes under `src/godot-game/game/assets` from the IHDR headers, using an inline `node -e` script that wrote no file.
- A search for image files and `.import` files under `src/godot-game/game`, and `git ls-files '*.import'`.
- Reads of `Inspection.tscn` (:1-30, :50-60), the `InspectionTheme.tres` header and `HubResources.cs`. A search of `game` for `Inspection.tscn` hosts.
- Text searches across `.planning`, `docs` and `src/godot-game/game` for "accepted/acceptable for a developer hub", `MiB`, and the `ResourceLoader.Load` paths in `game/inspection`.

## Evidence limits

- I made no build, no game, rendered, headless, LAN or census run, no `node --test` run and no `check.cjs` or `edge-check.cjs` invocation. The `edge-check` and `check.cjs --list` results in the round-25 record are the executor's.
- The decoded figures are computed from image dimensions, not measured residency.
- The F60 race is still untraced. Nothing in this round, or in this review, shows that retention removes it.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T19:32:01Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

### Repair round 36 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, necessity 0, matching its `repair36R-IN-01` heading. The body above is verbatim.
- Reviewed revision 9b7ea7abcadb3cba6119181a35635ffa0ee73e5a, base f39f11be79510fd4a9d72650be582398d6698636, 4 files.
- Adjudication copied into the repair round 35 table: repair35R-IN-01 and repair35R-IN-02 read "Accepted in round" repair-36.
- The reviewer's two notes are not findings and need no change, per the reviewer.
- The finding is fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 26, records only. A fresh round (repair-37) adjudicated it; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair36R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md, docs/workflow/engine-defects.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md | 681213f, 43e62b5 | none (records only). Every instance now says no `.import` file is tracked "for the PNGs"; D-43 keeps its text, with a note under it. Repair-37 found the new evidence section misplaced and its sentence "only the PNGs have no `.import` file" overcorrected (repair37R-WR-01, IN-02), both fixed in 43e62b5 | repair-37 |

### Repair round 37 request

- Previous revision: 9b7ea7abcadb3cba6119181a35635ffa0ee73e5a (repair-36). Scope: 4 paths, one lane R (.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, docs/workflow/engine-defects.md), with repair-36 R.md as required reading.
- Records: 681213f (repair round 26). No C# or test code changed, so no rebind; `edge-check.cjs 7` exit 0. No build and no game window.
- Findings under adjudication (lane R): repair36R-IN-01 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-37/request.json (ignored), revision 681213ff1c1b5794082800e04ad6bd29673a3b96, depth standard.

## 07-31 repair round 37 review

**Status: reviewed (2026-12-05), `issues_found`; all three findings are fixed and were accepted in repair-38 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-36 fix as `git diff 9b7ea7a 681213f` over 4 paths at standard depth. It resolved the wording in every place repair36R-IN-01 named, and raised one warning (repair37R-WR-01, P2) and two info items (repair37R-IN-01, IN-02, P3), disposed below.

### Repair round 37, lane R (4 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-37/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-37
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T20:10:00Z
depth: standard
revision: 681213ff1c1b5794082800e04ad6bd29673a3b96
base_revision: 9b7ea7abcadb3cba6119181a35635ffa0ee73e5a
files_reviewed: 4
files_reviewed_list:
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - docs/workflow/engine-defects.md
findings:
  critical: 0
  warning: 1
  info: 2
  total: 3
  necessity: 0
status: issues_found
```

# Phase 7 repair round 37, lane R: review of repair round 26 (records after repair-36)

**Scope.** This review covers `git diff 9b7ea7a 681213f`. That is one commit, 681213f, which changes only the four lane-R record files (9 insertions, 4 deletions). No C#, test, tool or registry file changed. I checked every changed statement against `git ls-files`, the files on disk under `src/godot-game/game`, and the repair-36 R.md that this round answers. No game window was opened and no tracked file was edited. The tree was clean at 681213f at the start and at the end.

Necessity is not assessed: the change is records only, so no code guard is in scope.

## What holds

- **Every instance of the IN-01 wording is fixed.** `git ls-files '*.import'` returns only `src/godot-game/game/icon.svg.import`, and no `.import` file exists on disk under `src/godot-game/game` apart from it. Of the five places that repair36R-IN-01 named, four now say "tracked for the PNGs": engine-defects.md:81, evidence :1721 and :1789, and SUMMARY :839. The fifth, D-43, is handled by a note, as the next bullet describes. A search of `.planning` and `docs` finds no other "no `.import` file is tracked" statement.
- **D-43 keeps its text.** The only change to 07-CONTEXT.md is one added line, :125. D-43 at :124 is byte-identical to its text at 9b7ea7a. The new note follows the form of the D-42 note at :123: `*Note (repair round 26, repair-36 review):*`. The D-42 note does not give a calendar date either. The note corrects the claim accurately: `icon.svg.import` is tracked, no PNG has one, and the figures are unchanged.
- **The in-place edits in the new section are listed accurately.** Round 26 names two in-place edits to the evidence file: "Fix" in "Repair round 23" (:1721) and the repair35R-IN-02 bullet (:1789). Those are exactly the two modified hunks in the evidence file. It also names engine-defects.md, 07-31-SUMMARY and the D-43 note, and these match the other three files in the diff. No failure outcome, run identity or count was rewritten.
- **Nothing else changed.** The diff has exactly the four files and the hunks listed above. The SUMMARY edit adds "(wording corrected in repair round 26, repair36R-IN-01)", which is accurate.

## Warnings

### repair37R-WR-01: The "Repair round 26" section was inserted inside "Repair round 25", so round 25's checks, disk line and "Next" now appear under round 26 (P2)

**File:** `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1797-1808`

**Issue.**
- At 9b7ea7a, the round-25 section (`## Repair round 25`, :1784) ended with its in-place-edits bullet, then `**Window-free checks** (on the round-25 tree before the commit …)`, the `node --test` and disk line, and `Next: the repair-36 review (…/repair-36/request.json) …`.
- Round 26 was inserted after the in-place-edits bullet, before **Window-free checks**. Its heading is `### Repair round 26`. Every other round uses `##` (:1583, :1614, :1706, :1765, :1784). The `###` level makes round 26 a subsection of round 25.
- So the following lines now sit under the round-26 heading, after round 26's own paragraph:
  - :1801-1806, round 25's checks, labeled "on the round-25 tree", and its `node --test` and disk statement;
  - :1808, `Next: the repair-36 review`.
- A reader of round 26 therefore sees round 25's checks and a next step that has already happened. Round 26's next step is the repair-37 review (`.local/temp/phase07-review/repair-37/request.json` exists). Round 26 also records no checks of its own.
- This breaks the per-round structure of the append-only evidence file. A reader cannot tell which checks, disk figures and next step belong to which round.

**Fix.** Move the round-26 block after :1808, the end of round 25, and use `## Repair round 26 (2026-12-05)` like the other rounds. Give it its own closing lines. State which checks were or were not run for round 26, for example "records only, no check rerun" or the actual results. End it with `Next: the repair-37 review (.local/temp/phase07-review/repair-37/request.json), then a focused attempt against Run 10's report.`

## Info

### repair37R-IN-01: The status paragraph and 07-31-SUMMARY still say round 25 awaits the repair-36 review, and the SUMMARY has no round-26 entry (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:7` ("Repair round 25 awaits the repair-36 review.")
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:834` (heading "… repair round 25 (repair-35 review), awaiting the repair-36 review")
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:843` ("**Next:** the repair-36 review …")

**Issue.**
- The repair-36 review has been done, and its finding was fixed in round 26. These three statements are now false as current-state claims.
- Round 25 refreshed the status paragraph in the same commit as its fixes, and its in-place edits list that refresh. Round 26 did not.
- The SUMMARY records round 26 only in a parenthetical on the round-25 bullet (:839). Earlier rounds each have a "Phase-end Task 2" entry, so the SUMMARY has no section that records round 26 or says it awaits repair-37.

**Fix.** Update the status paragraph's last sentence, for example: "Repair round 26 corrects one record wording after the repair-36 review and awaits the repair-37 review." Add a short SUMMARY entry, "Phase-end Task 2 (2026-12-05): repair round 26 (repair-36 review), awaiting the repair-37 review". Point its "Next" at repair-37, and leave the round-25 heading as history. Also list the status-paragraph refresh among round 26's in-place edits.

### repair37R-IN-02: "Only the PNGs have no `.import` file" overcorrects: the fonts and WAVs have none either (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1799`

**Issue.**
- `git ls-files src/godot-game/game` lists three TTFs (`assets/ui/Fallback.ttf`, `LiberationSans.ttf`, `PerfectDOSVGA437.ttf`) and two WAVs (`assets/audio/actions.wav`, `interface-ambience.wav`).
- None of these five files has a `.import` file, tracked or on disk. The only `.import` file is `icon.svg.import`.
- "Only the PNGs have no `.import` file" is therefore false, and the hub loads the typography fonts through `HubResources.Keep`.
- The other wordings ("no `.import` file is tracked for the PNGs" in the D-43 note, :1721, :1789, engine-defects.md:81 and SUMMARY :839) are accurate. This sentence alone states the reverse generalisation.
- The figures and the conclusion are unaffected.

**Fix.** Write "No PNG has a `.import` file, so the conclusion …" or "Apart from `icon.svg`, no asset has a tracked `.import` file …".

## Checks actually run (at 681213f, clean tree)

- `git status --short`: empty, before and after.
- `git diff 9b7ea7a 681213f`, in full, with `--stat` and `--word-diff`; `git log 9b7ea7a..681213f` (one commit).
- `git ls-files '*.import'`; `find src/godot-game/game -name '*.import'`; `git ls-files src/godot-game/game` filtered to importable extensions (17 png, 1 svg, 3 ttf, 2 wav).
- `git grep` over `.planning` and `docs` for `.import` statements and for `repair-36`, `repair-37` and `round 26`.
- Reads of evidence :1780-1808 and of the section headings, 07-CONTEXT.md :122-125, SUMMARY :834-843, and engine-defects.md :78-83.

## Evidence limits

- I made no build and no game, rendered, headless, LAN or census run. I ran no `node --test`, no binding `--check` and no `check.cjs` or `edge-check.cjs`. No code, tool or test changed, and the round records no checks of its own.
- The F60 race is still untraced, and nothing in this round bears on it.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T20:10:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

### Repair round 37 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 2, total 3, necessity 0, matching its `repair37R-WR-01`, `repair37R-IN-01` and `repair37R-IN-02` headings. The body above is verbatim.
- Reviewed revision 681213ff1c1b5794082800e04ad6bd29673a3b96, base 9b7ea7abcadb3cba6119181a35635ffa0ee73e5a, 4 files.
- Adjudication copied into the repair round 36 table: repair36R-IN-01 reads "Accepted in round" repair-37.
- All three findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 26, records only. A fresh round (repair-38) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair37R-WR-01 | P2 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md | 43e62b5 | none (records only). "Repair round 26" now follows round 25's checks, disk line and Next line under a `##` heading, with its own checks, disk and Next lines; round 25's text otherwise matches 9b7ea7a | repair-38 |
| repair37R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md | 43e62b5 | none (records only). The status paragraph says round 26 awaits repair-38; the SUMMARY's round-25 heading says "reviewed in repair-36", and a round-26 entry is added | repair-38 |
| repair37R-IN-02 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md | 43e62b5 | none (records only). "No PNG under `game/assets` has an `.import` file"; the section says the TTF fonts and WAVs have none either. Repair-38 found that round 26 calls the D-43 note "dated" though it had no date (repair38R-IN-01), fixed in 69f5fe9 | repair-38 |

### Repair round 38 request

- Previous revision: 681213ff1c1b5794082800e04ad6bd29673a3b96 (repair-37). Scope: 2 paths, one lane R (.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md), with repair-37 R.md as required reading.
- Records: 43e62b5 (repair round 26, fixes for repair-37). No C# or test code changed, so no rebind; `edge-check.cjs 7` exit 0. No build and no game window.
- Findings under adjudication (lane R): repair37R-WR-01, repair37R-IN-01, repair37R-IN-02 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-38/request.json (ignored), revision 43e62b563080062bbbafb5a89024013d46feec7f, depth standard.

## 07-31 repair round 38 review

**Status: reviewed (2026-12-05), `issues_found`; the finding is fixed and was accepted in repair-39 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-37 fixes as `git diff 681213f 43e62b5` over 2 paths at standard depth. It resolved all three and raised one info item (repair38R-IN-01, P3), disposed below.

### Repair round 38, lane R (2 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-38/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-38
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T21:00:00Z
depth: standard
revision: 43e62b563080062bbbafb5a89024013d46feec7f
base_revision: 681213ff1c1b5794082800e04ad6bd29673a3b96
files_reviewed: 2
files_reviewed_list:
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 38, lane R: review of repair round 26 (fixes for repair-37)

**Scope.** This review covers `git diff 681213f 43e62b5`. That range is one commit, 43e62b5, and it changes only the two lane-R record files (21 insertions, 6 deletions). No C#, test, tool or registry file changed. I checked each changed statement against the files at 43e62b5, `git ls-files`, the files on disk under `src/godot-game/game`, 07-CONTEXT.md, and the repair-37 R.md that this round answers. I also compared round 25's text with its text at 9b7ea7a. No game window was opened and no tracked file was edited. The tree was clean at 43e62b5 at the start and at the end.

Necessity is not assessed: the change is records only, so no code guard is in scope.

## What holds

- **repair37R-WR-01 is fixed.** `## Repair round 26 (2026-12-05, repair-36 and repair-37 reviews)` is now at evidence :1806. That is after round 25's in-place-edits bullet, its **Window-free checks**, its `node --test` and disk line, and its `Next: the repair-36 review` line. The heading uses `##`, like rounds 21 to 25 (:1583, :1614, :1706, :1765, :1784). Round 26 now has its own window-free checks line, disk figures and `Next: the repair-38 review` line.
- **Round 25's text is intact.** I extracted round 25 from 9b7ea7a and from 43e62b5 and compared them. They differ only in the repair35R-IN-02 bullet, where 681213f changed "No `.import` file is tracked" to "… tracked for the PNGs", and in the blank line before the new round-26 heading. Everything in the file before round 25 matches 9b7ea7a, apart from the status paragraph (:7) and "Fix" in round 23 (:1721). Both of those are in-place edits that round 26 names.
- **repair37R-IN-02 is fixed.** The new sentence, "No PNG under `game/assets` has an `.import` file" (:1808), is accurate. Every tracked game PNG is under `src/godot-game/game/assets`. The other tracked PNGs are under `.planning/` and `src/godot-game/references/`. `find src/godot-game/game -name '*.import'` returns only `icon.svg.import`. The section's description of the earlier error is also accurate: `assets/ui` has three TTFs and `assets/audio` has two WAVs, and none of them has an `.import` file. Outside the two quotations of the corrected phrase, the records no longer contain "only the PNGs".
- **repair37R-IN-01 is fixed.** The last sentences of the status paragraph (:7) now say "Repair round 26 corrects the records after the repair-36 and repair-37 reviews and awaits the repair-38 review". This matches the state of the work. The SUMMARY heading for round 25 (:834) now says "reviewed in repair-36". That is true, and it follows the round-21 form at :760. Round 25's "**Next:** the repair-36 review" (:843) is left as history, as earlier entries do. The new SUMMARY entry (:845-851) records round 26 and points its Next line at repair-38.
- **The other statements in round 26 are accurate.** "D: 21 GiB and C: 11 GiB free" matches `df` at review time. "no C# or test code changed" matches the diffs of 681213f and 43e62b5. The binding values are inferred from round 25, not rerun, and the record says so.

## Info

### repair38R-IN-01: Round 26 calls the D-43 note "dated", but the note has no date (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1808` ("D-43 keeps its text, with a dated note under it in 07-CONTEXT.md")
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:849` ("D-43 keeps its text, with a dated note under it"), which this commit adds

**Issue.**
- The note at `07-CONTEXT.md:125` begins `*Note (repair round 26, repair-36 review):*` and gives no date. D-43 at :124 has a date, but the note under it does not.
- A reader who looks for the date of the correction will not find one. The note is identified by its round, not by a date.
- The wording first appeared in 681213f. The repair-37 review saw that the note has no calendar date but did not raise it, and 43e62b5 now repeats the wording in the SUMMARY.
- The claim is minor. It changes no figure or conclusion.

**Fix.** In both places, write "with a note under it" or "with a round-26 note under it". If a date is wanted, add "2026-12-05" to the note's label in 07-CONTEXT.md.

## Checks actually run (at 43e62b5, clean tree)

- `git status --short`: empty, before and after.
- `git log 681213f..43e62b5` (one commit); `git diff 681213f 43e62b5` in full, with `--stat`.
- I extracted round 25 and the text before it from `git show 9b7ea7a:…/07-RENDERED-EVIDENCE.md` into the session scratchpad and compared them with `diff` against 43e62b5.
- `git ls-files '*.png'`, `git ls-files '*.import'`, `find src/godot-game/game -name '*.import'`, and `git ls-files src/godot-game/game` filtered to ttf, wav and svg.
- Searches of `.planning` and `docs` for "only the PNGs", "dated note" and the `.import` wording in engine-defects.md.
- Reads of evidence :1775-1814 and the section headings, SUMMARY :760-851, and 07-CONTEXT.md :123-125.
- `df -h /c /d`: C: 11 GiB and D: 21 GiB available.

## Evidence limits

- I did not run `edge-check.cjs 7`. It launches .NET test discovery, and this review does not run game tests, so the record's "exit 0" is not independently confirmed. No binding `--check`, `node --test` or `check.cjs` was run either. No build and no game, rendered, headless, LAN or census run was made.
- The F60 race is still untraced, and nothing in this round bears on it.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T21:00:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

### Repair round 38 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, necessity 0, matching its `repair38R-IN-01` heading. The body above is verbatim.
- Reviewed revision 43e62b563080062bbbafb5a89024013d46feec7f, base 681213ff1c1b5794082800e04ad6bd29673a3b96, 2 files.
- Adjudication copied into the repair round 37 table: repair37R-WR-01, IN-01 and IN-02 read "Accepted in round" repair-38.
- The finding is fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 27, records only. A fresh round (repair-39) adjudicated it; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair38R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-CONTEXT.md | 69f5fe9 | none (records only). The round-26 note under D-43 is now labeled "2026-12-05", the date of the commit that added it, so "a dated note" in 07-RENDERED-EVIDENCE and 07-31-SUMMARY is accurate; D-43 keeps its text | repair-39 |

### Repair round 39 request

- Previous revision: 43e62b563080062bbbafb5a89024013d46feec7f (repair-38). Scope: 1 path, one lane R (.planning/phases/07-camp-economy-and-development/07-CONTEXT.md), with repair-38 R.md as required reading.
- Records: 69f5fe9 (repair round 27, one line in 07-CONTEXT.md). No code, comment or binding change, so the executor ran no check; no game window.
- Findings under adjudication (lane R): repair38R-IN-01 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-39/request.json (ignored), revision 69f5fe9f3a9aae1a240bd4ef9b3325a24e506a2f, depth standard.

## 07-31 repair round 39 review

**Status: reviewed (2026-12-05), `clean`.** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-38 fix as `git diff 43e62b5 69f5fe9` over 1 path at standard depth. It resolved repair38R-IN-01 and raised no finding.

### Repair round 39, lane R (1 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-39/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-39
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-05T21:30:00Z
depth: standard
revision: 69f5fe9f3a9aae1a240bd4ef9b3325a24e506a2f
base_revision: 43e62b563080062bbbafb5a89024013d46feec7f
files_reviewed: 1
files_reviewed_list:
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
  necessity: 0
status: clean
```

# Phase 7 repair round 39, lane R: review of the round-26 note date (fix for repair38R-IN-01)

**Scope.** This review covers `git diff 43e62b5 69f5fe9`. That range is one commit, 69f5fe9, and it changes one line in `07-CONTEXT.md` (1 insertion, 1 deletion). No C#, test, tool, registry or other record file changed. I checked the changed line against the rest of 07-CONTEXT.md, against the two records that call the note "dated", and against the commit that added the note. No game window was opened and no tracked file was edited. The tree was clean at 69f5fe9 when the review started and when it finished.

Necessity is not assessed: the change is records only, so no code guard is in scope.

## What holds

- **Only one line changed.** `git diff --name-only 43e62b5 69f5fe9` lists only `07-CONTEXT.md`. The diff changes only :125, where `*Note (repair round 26, repair-36 review):*` becomes `*Note (2026-12-05, repair round 26, repair-36 review):*`. The rest of the note is byte-identical, and so are D-43 (:124) and the round-24 note (:123).
- **The date is correct.** The note was added in 681213f, which was authored and committed on Sat Dec 5 2026 at 20:33 +0100. That is 2026-12-05, the date the note now carries. It is also the date of D-43 (:124) and of the repair-36 review that the note answers.
- **The date uses the file's format.** Every date in 07-CONTEXT.md is ISO `YYYY-MM-DD`: the decision labels (D-25 to D-43, :88-:124), the section heading at :78, and the only other dated sub-bullet, `*Suite limit (repair-6 review repair6R-IN-02, 2026-12-03):*` (:109). The two other notes (:119, :123) have no date, so there was no dated note to copy. The new note puts the date first in the parenthesis, as the decision labels do (`(creator, 2026-12-05; …)`). The :109 sub-bullet puts it last. That is a difference in placement only. It makes no statement wrong and needs no change.
- **The "dated" wording is now accurate.** 07-RENDERED-EVIDENCE.md :1808 says "D-43 keeps its text, with a dated note under it in 07-CONTEXT.md", and 07-31-SUMMARY.md :849 says "D-43 keeps its text, with a dated note under it". The note under D-43 at :125 now has a date. "D-43 keeps its text" is still true, because 69f5fe9 does not touch :124. These two records are the only places under the phase directory that call the note "dated" or refer to it by that description.
- **repair38R-IN-01 is fixed.** The fix takes the third option that the repair-38 review offered: add "2026-12-05" to the note's label. The commit message names the finding.

## Findings

None. No statement in the changed line, or in the records that describe it, is inaccurate or misleading.

## Checks actually run (at 69f5fe9, clean tree)

- `git status --short`: empty. `git rev-parse HEAD`: 69f5fe9f3a9aae1a240bd4ef9b3325a24e506a2f.
- `git diff --stat 43e62b5..69f5fe9`, `git diff 43e62b5..69f5fe9` in full, `git diff --name-only 43e62b5 69f5fe9`, and `git log --oneline 43e62b5..69f5fe9` (one commit).
- `git log -1 --format='%ad %cd' 681213f`, which gives the date the note was added.
- I searched 07-CONTEXT.md for `*Note` labels, for `(creator, YYYY-` labels, and for every `YYYY-MM-DD` date.
- I searched `.planning/phases/07-camp-economy-and-development/` for "dated note", "round-26 note" and "note under it".
- Reads of 07-31-SUMMARY.md :849 and 07-RENDERED-EVIDENCE.md :1808.

## Evidence limits

- This round touched no code, so I ran no build, test, binding `--check`, `node --test`, `check.cjs` or `edge-check.cjs`. No game, rendered, headless, LAN or census run was made.
- The F60 race is still untraced, and nothing in this round bears on it.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-05T21:30:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

### Repair round 39 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: clean`, findings critical 0, warning 0, info 0, total 0, necessity 0, and it has no `repair39R-` heading. The body above is verbatim.
- Reviewed revision 69f5fe9f3a9aae1a240bd4ef9b3325a24e506a2f, base 43e62b563080062bbbafb5a89024013d46feec7f, 1 file, depth standard (records only).
- Adjudication copied into the repair round 38 table: repair38R-IN-01 reads "Accepted in round" repair-39.
- The merge commit adds the repair round 27 sections to 07-RENDERED-EVIDENCE and 07-31-SUMMARY and moves their status lines past the repair-38 review; records only, after the reviewed revision. 07-CONTEXT.md is unchanged.
- No new disposition. Every repair-round finding (repair1R-IN-01 to repair38R-IN-01) now reads "Accepted in round"; the two backlog dispositions (repair21R-IN-01, repair22R-IN-01) stay accepted as latent backlog 999.3 items under D-41. So the 07-31 repair cycle of repair rounds 23 to 27 closed clean at the reviewed HEAD 69f5fe9. F60 itself is not shown fixed: the defect is intermittent, and only engine source or a targeted trace can settle it (engine-defects.md). Task 2 of 07-31 resumes with the focused attempt against Run 10's report.
- Front matter (07-31 Task 2): `revision` 005481b → 69f5fe9 (`previous_revision` 54f1965 kept), `rounds` 38 → 44, `repair_rounds` 33 → 39, `repair_range` 58d9439..69f5fe9, `repair_reviewed` 2026-12-05, `files_reviewed` 189 → 202 (13 code paths of the repair-34 lane added: docs/workflow/engine-defects.md, the eleven changed `src/godot-game/game/inspection` files and src/godot-game/tests/verification/HubResourceRetentionTests.cs; the other three were already listed), `findings_repair_rounds` P1 1, P2 11, P3 60, total 72, open 0 (repair-34: four P3; repair-35: two P3; repair-36: one P3; repair-37: one P2 and two P3; repair-38: one P3; repair-39: none). The code paths of the repair-34 to repair-39 lanes equal `git diff --name-only 005481b..69f5fe9` without `.planning/` (16 paths).

## 07-31 Run 11, Run 12 (F61), repair round 28 (D-44) and the repair round 40 request

**Status: recorded at the merge of repair-40 to repair-42 (07-31 Task 2, 2026-12-06).** The repair-39 entry above closed repair rounds 23 to 27 clean at 69f5fe9, and the merge commit f7d31f9 is the revision that the next two runs tested. The focused attempt Run 11 (`863e95d0-ce96-43d1-8c58-8a6d05090564`, `--failed` against Run 10's report) passed apart from the nine declared rows: the census passed, which proves nothing about the intermittent F60. Run 12 (`8bf2d27a-bcd9-4d85-9427-d607cf284102`, the 76 newly affected cases) failed with 75 passed and 1 failed: `verification.register` failed on F61, where `register.binding-precoverage`, `register.binding-index` and `register.binding-order` refused `docs/code/engine-generated-spans.json` with `JSON_SIZE_LIMIT`, because repair round 23's rebind (a01a38e) grew it from 3 739 859 to 4 100 222 bytes, past `RegisterValidator.Read`'s 4 000 000-byte limit. 7ebcfa5 recorded both runs. Under creator decision D-44 (07-CONTEXT.md), repair round 28 gave that registry alone an 8 000 000-byte limit and moved shrinking it to ROADMAP backlog 999.4. Repair rounds 28 to 30 recorded their requests and fixes in 07-RENDERED-EVIDENCE and 07-31-SUMMARY only; this entry and the three review entries below bring them into the ledger. The front matter binding moves only with the clean repair-42 review (merge record at the end).

### Repair round 40 request

- Previous revision: 7ebcfa59689f53c78eff3144f257b3c783f70e07 (the Run 11 and Run 12 record; only `.planning/` differs from their tested revision f7d31f9). Scope: 10 paths, one lane R (src/godot-game/tests/verification/RegisterValidator.cs, src/godot-game/tests/verification/RegisterSizeLimitTests.cs, docs/code/rule-matrix.md, src/godot-game/tools/gameplay-checks/required-cases.json, src/godot-game/tools/verification/required-cases.json, .planning/ROADMAP.md, .planning/phases/999.4-compact-spans-source-snapshots/.gitkeep, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md).
- Fix: b0633dc (`RegisterValidator.Read` calls `RequireSize`, which keeps the 4 000 000-byte limit for every path except the exact ordinal `docs/code/engine-generated-spans.json`, limited to 8 000 000 bytes; both throw the unchanged `JSON_SIZE_LIMIT`; Tier 1 `RegisterSizeLimitTests`, 3 tests; docs/code/rule-matrix.md documents the per-file limit). Rebind: f506ff1 (ac-08 bindings, rows 713 to 714, six caller rows). Decision and records: f835243 (D-44, backlog 999.4 and its phase folder, repair round 28).
- Checks at f506ff1 (07-RENDERED-EVIDENCE "Repair round 28"): `check.cjs --case basic.strict-build,basic.pure` PASS 2/2 (`c0e97365-8f70-4025-88c8-01d7abe2109d`), Tier 1 820/820 with the three new tests; `verification.engine` PASS (`0b28c163-4d11-4c85-8ab0-c5d4840e014e`); `verification.register` 46/46 with the three F61 obligations, docs 36/36, pins 27/27 and runner 36/36 (`236b8bef-6fca-4850-a117-58d2cfc9cd26`); 113 of the 457 `verification.rules` cases in five invocations, all passing; the three `--check` modes PASS (`rows=714 checked=396 sourceStages=25 callers=6 repositorySha256=a4fde74033cc…`); `node --test` drivers 518/518 and tools 195/195; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0. Counterfactual: `Read_SpansRegistryAtCurrentSize_Parses` fails with `JSON_SIZE_LIMIT` on 7ebcfa5's `RegisterValidator.cs`. Not run: the other 344 rules cases, the sixth rebound caller `gameplay-checks.core.permissions` (found by repair-40), and every game-window, headless, LAN or census case.
- Request file: .local/temp/phase07-review/repair-40/request.json (ignored), revision f835243fe063bf3e49ec9608f9a4f28c35f98f27, depth deep.

## 07-31 repair round 40 review

**Status: reviewed (2026-12-06), `issues_found`; all five findings are fixed (repair40R-IN-04 in the records, its doc-comment half left for backlog 999.4) and were accepted in repair-41 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed repair round 28 as `git diff 7ebcfa5 f835243` over 10 paths at deep depth. It found the fix correct and narrow, and raised one warning (repair40R-WR-01, P3) and four info items (repair40R-IN-01 to IN-04, P3), disposed below.

### Repair round 40, lane R (10 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-40/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-40
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-06T01:03:02Z
depth: deep
revision: f835243fe063bf3e49ec9608f9a4f28c35f98f27
base_revision: 7ebcfa59689f53c78eff3144f257b3c783f70e07
files_reviewed: 10
files_reviewed_list:
  - src/godot-game/tests/verification/RegisterValidator.cs
  - src/godot-game/tests/verification/RegisterSizeLimitTests.cs
  - docs/code/rule-matrix.md
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
  - .planning/ROADMAP.md
  - .planning/phases/999.4-compact-spans-source-snapshots/.gitkeep
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 1
  info: 4
  total: 5
  necessity: 0
status: issues_found
```

# Phase 7 repair round 40, lane R: review of repair round 28 (F61, D-44)

**Scope.** This review covers `git diff 7ebcfa5 f835243` over the 10 lane-R paths. The range has three commits: b0633dc (the fix, `RegisterSizeLimitTests` and the rule-matrix.md paragraph), f506ff1 (the ac-08 rebind) and f835243 (D-44, backlog 999.4 with its folder, the evidence record and the SUMMARY). I traced:
- every `RegisterValidator.Read` call site in `tests/verification` (35 calls in 12 files), including the two that take a variable path (`ExemptionValidator.AddRecords:490` and `RuleMatrix.Permissions:57`) and their callers;
- every other reader of `docs/code/engine-generated-spans.json`: `EngineGeneratedTests:554` and `:1474` (`File.ReadAllText`, no limit), `asset-pipeline/evidence.cjs:828` (`document()`, 8 MiB cap), `current-replay.cjs` and the `registries.spans` hash pin in `check.cjs:530`;
- every `RegisterValidator.Parse` caller that reads a file without going through `Read`;
- the `verification.rules` membership by test class (457 cases), to check the 113-case selection;
- the six ac-08 callers the rebind changed, in both catalogs;
- the cited verification and game-tests reports under `.local/runs`.

No game window was opened, nothing was built and no tracked file was edited. The tree was clean at f835243 at the start and at the end.

## What holds

- **The fix is correct and narrow.**
  - `Read` passes the caller's `relative` string to `RequireSize`, not the combined path, and the comparison is `StringComparer.Ordinal` against the literal `docs/code/engine-generated-spans.json`.
  - For every path except that exact string, the behaviour is unchanged: the limit is still 4 000 000 bytes, the comparison is still `>`, and the exception and message are still `InvalidDataException("JSON_SIZE_LIMIT")`.
  - The pre-existing archive-entry limit (`RegisterValidator.cs:621`, 4 000 000 per entry and 20 000 000 in total) is a separate guard and is untouched.
- **The exact-path key is robust on both platforms for every current caller.**
  - The key is compared with the caller's string before any path resolution, so the result does not depend on platform path semantics. `Path.Combine(Root, "docs/code/…")` accepts the forward slashes on Windows and Linux alike.
  - The only caller that reaches the spans registry is `RuleMatrix.Permissions:57`, which builds `"docs/code/" + file` from a fixed five-element array. That produces exactly the key on both OSes.
  - Every other spelling fails closed, with the same `JSON_SIZE_LIMIT`: backslashes, `./`, a different case (which on Windows names the same file), the bare file name, and an absolute path. A mismatch can only refuse, never widen. Because the file is already over 4 MB, a refusal shows up immediately on the development OS.
- **No other caller can reach the larger limit.**
  - `AddRecords` has three literal callers (`ExemptionValidator.cs:252-257`): generated-callsite, generated-layout and engine-adaptations.
  - Every other `Read` call names a literal file other than the registry.
  - An absolute path or `PHASE1_ROOT` redirection cannot make a different file match the key. The key selects only the registry under whichever root is configured.
- **The tests prove what they claim, and the discriminating test fails on the old code.**
  - `Read_SpansRegistryAtCurrentSize_Parses` fails at 7ebcfa5 with `JSON_SIZE_LIMIT`. The old `Read` refuses any file over 4 000 000 bytes, and the test requires the file on disk to be over that limit. This matches the executor's counterfactual.
  - The other two tests do not compile at 7ebcfa5, as the record says. What they guard against is an over-broad fix, not the regression. I checked them against the plausible wrong fixes, and each would fail:
    - 8 MB for every file fails on `register.json` at 4 000 001.
    - `OrdinalIgnoreCase` fails on the `DOCS/…` spelling.
    - A `GetFileName` match or an `EndsWith` match fails on the bare name and on `./…`.
    - Separator normalisation fails on the backslash spelling.
    - `>=` instead of `>` fails on the `NotThrow` at 4 000 000 and at 8 000 000.
    - `Read` passing the combined path to `RequireSize` fails in the first test.
  - The on-disk 4 000 001-byte `Read` checks the message exactly. A zero-filled file would otherwise fail in `JsonDocument.Parse` with a `JsonException`, so the assertion proves that the size check runs before parsing.
- **The temporary file is cleaned up.**
  - The file has a GUID name in `Path.GetTempPath()`, and `File.Delete` runs in `finally`.
  - `File.Delete` of a missing file does not throw, so a failed write still cleans up.
  - Only a killed process could leave 4 MB in `%TEMP%` (on C:).
  - I counted `register-size-*` in `%TEMP%` before and after three runs, and it was 0 both times.
- **The rebind follows the documented procedure (07-31-PLAN Step 5).**
  - The code was committed first (b0633dc), and `ac08-bindings --write` ran in its own commit (f506ff1).
  - `ac08-bindings --check --rev b0633dc` reproduces the recorded 10 differences exactly: the missing `RegisterSizeLimitTests.cs` row, the `RegisterValidator.cs` hash, `sourceSetSha256`, `stages` and six callers, `core.permissions` among them.
  - The new hashes `ea37145d…` and `a472f2aa…` equal `sha256sum` of the two files at HEAD.
  - The stage changes only move one source across each 16-file chunk boundary (repository-sources-21 to -24), so no stage id changed and the theory rows still match.
  - Step 5 says "`--check` and then `--write`" for C#. The round ran only `--check`. That is harmless: the check passed, so `--write` would have produced identical bytes. The record states it.
  - The spans registry is byte-identical (4 100 222 at both 7ebcfa5 and f835243), so neither `registries.spans` pin needed a change.
- **The figures in the records are right.**
  - The spans registry was 3 739 859 bytes at 208d353 and is 4 100 222 at eb6a6a5 and f835243.
  - It had 65 snapshots (1 708 050 bytes) and now has 71 (2 067 986 bytes).
  - Headroom: 8 000 000 − 4 100 222 = 3 899 778 bytes, or 10.8 rebinds of +360 363 bytes each.
  - The cited reports exist at f506ff1 with the recorded counts:
    - `4ab64086` passes 46/46 with no failures;
    - the five rules invocations are 3, 3, 34, 25 and 48, all passing, 113 in total;
    - `c0e97365`'s `basic.pure` discovery and `tests.json` contain the three new tests;
    - `b8bc5d11` (Run 12's register child, at f7d31f9) shows the three F61 failures with `JSON_SIZE_LIMIT`;
    - the interrupted `664d95f0` has no `summary.json`, so it is correctly not cited as evidence.
- **The 113-of-457 selection is honestly recorded and adequately justified.**
  - The behaviour change is confined to `Read` of the exact spans path.
  - The only path to it is `RuleMatrix.Permissions`, reached through `RuleMatrix.Matches` from `RuleBindingTests`, which is in the register group and ran 46/46.
  - The 113 are a superset. By class, I count `EnforcementTests` 73, `ExemptionTests` 22, `ThresholdTests` 4, `DocumentationTests` 4, `TestMethodNameTests` 2, `SuppressionTests` 2, `RunnerContractTests` 2 and `ConsumerPolicyTests` 1, plus `ac-08.complete` and the rebound callers.
  - The 344 cases that were not run are analyzer, graph, snapshot, architecture, random and adapter tests. None of them reaches `Read`, and the new file adds no assembly reference.
  - The record says plainly that the full group was not run and why (disk), and the two stopped invocations are disclaimed.
  - The criterion as written ("test classes reach `RegisterValidator` or `RuleMatrix`") does not describe the whole set. `rules.godot-callsite-boundary` (`GodotCallSiteAdapterTests`) reaches neither class; it is in the set because it is a rebound caller. See WR-01.
- **D-44, backlog 999.4 and its folder are consistent.** 999.4 has a `.gitkeep` folder as 999.3 has, and its numbers and run identity are right. D-44 states option B and option C accurately.

## Warnings

### repair40R-WR-01: The sixth rebound ac-08 caller, `gameplay-checks.core.permissions`, was not run, and the record's "Not run" list omits it (P3)

**File:**
- `src/godot-game/tools/gameplay-checks/required-cases.json:44` (`repositorySha256` `a72fae08…` → `a4fde740…`).
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1924`: the rules selection, which silently includes five of the six callers.
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1932`: "Not run".
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:879`, `:883`: "callers 6".

**Issue.**
- f506ff1 rebinds six caller rows. The executor ran five of them (`R-50.positive`, `rules.godot-callsite-boundary`, `rules.godot-companion-positive`, `rules.godot-companion-negative`, `rules.exemptions`) in the rules invocations `c2eaf084` and `c5a59c89`.
- The sixth, `gameplay-checks.core.permissions` (stage `EXACT_PRODUCTION_EVENT_GUARD`, which repeats the ac-08 repository stages), was not run.
- The "Not run" paragraph does not name it. It lists only the full rules group and "every game-window, headless, LAN or census case", and `core.permissions` is none of those.
- Every earlier ac-08 rebind in this record ran all six callers, the sixth as `--case gameplay-checks.core.permissions`:
  - repair round 5 (`328e773c`, :631);
  - its follow-up rounds (`7984919f`, `a26e11dc`, :657 and :673);
  - repair round 23 (`324949d4`, :1741).
- The SUMMARY's "callers 6" sits next to "all pass", so it reads as if all six were exercised. The only evidence for the sixth is `ac08-bindings --check`, which checks the pinned hash, not the case.
- The risk that the case fails is low. No game source changed, and `ac-08.complete` and the five rules callers pass the shared repository stages. But code-review.md requires that unexecuted checks are reported accurately, and the established per-rebind practice was dropped without saying so.
- The stated rules criterion also hides the caller rule: `rules.godot-callsite-boundary` reaches neither class and is in the set only because it is a rebound caller.

**Fix.** Either run `node src/godot-game/tools/game-tests/check.cjs --case gameplay-checks.core.permissions` at the repaired revision and record its identity, or add to :1932: "`gameplay-checks.core.permissions`, the sixth rebound ac-08 caller, was not run (disk); its binding is checked only by `ac08-bindings --check`, and it runs in Run 13." At :1924, state the criterion as "… reach `RegisterValidator` or `RuleMatrix`, plus the five rebound ac-08 callers in the group".

## Info

### repair40R-IN-01: The caller-impact argument names three `Read` call sites that do not call `Read` (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1904`: "every other `Read` call site (among them `ExemptionValidator`, `DocumentationProjects`, `SourceFileFormat` and the register, threshold, pin and runner tests) names another file".

**Issue.**
- `DocumentationProjects.cs:16`, `PinEdgeTests.cs:37` and `RunnerContractTests.cs:658`/`:676` call `RegisterValidator.Parse(File.ReadAllBytes(...))`. They bypass `Read`, and with it every size limit.
- The actual `Read` callers outside the register, threshold and rule-binding tests are:
  - `DocumentationTests:300`;
  - `EngineGeneratedTests:413`, `:414` and `:1145`;
  - `ExemptionTests`;
  - `ExemptionValidator`;
  - `GeneratedSurfaceScanner:51`;
  - `RuleMatrix:57`;
  - `SourceFileFormat:52`;
  - `TestMethodNameTests:69`;
  - `RegisterValidator:216` itself.
- The conclusion still holds, because only `RuleMatrix` reads the registry through `Read`. But the list is not the one the reviewer can check.
- Relatedly, rule-matrix.md:9 opens "Register validation reads every JSON file with a 4 000 000-byte limit". That is true only of files read through `Read`.

**Fix.** Replace the parenthesis with the actual `Read` callers, or with "every other `Read` caller passes a literal path other than the registry". At rule-matrix.md:9, say "`RegisterValidator.Read` reads each JSON file with …".

### repair40R-IN-02: D-44 calls the fix "reviewed" before its review, and "passed the general limit" reads as a pass (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-CONTEXT.md:126`: "The fix is a reviewed verification-code change in repair round 28" and "The spans registry passed the general limit at 4 100 222 bytes".
- `docs/code/rule-matrix.md:9`: "it passed the general limit at 4 100 222 bytes" and "a backlog item stores hashes or compressed text instead of the full snapshots".

**Issue.**
- D-44 was committed in f835243, before this review. The evidence record (:7) and the SUMMARY (:872) correctly say the fix "awaits the repair-40 review". D-44 is the durable decision record, and it states the review as already done.
- "Passed the limit" means "went over" here. In verification records, though, "passed" means a success, and F61 is the opposite.
- In rule-matrix.md, which is permanent project documentation, "a backlog item stores …" states in the present tense something that is not implemented.

**Fix.**
- D-44: "The fix is a verification-code change in repair round 28, with Tier 1 tests, reviewed in repair-40."
- "Passed" → "exceeded" in both files.
- rule-matrix.md: "backlog item 999.4 would store hashes or compressed text instead".

### repair40R-IN-03: Backlog 999.4 leaves out the round-28 code it makes obsolete, and its scope misdescribes the snapshots (P3)

**File:**
- `.planning/ROADMAP.md:758`.
- `src/godot-game/tests/verification/RegisterSizeLimitTests.cs:21-23`.
- `src/godot-game/tests/verification/RegisterValidator.cs:62-82`.
- `docs/code/rule-matrix.md:9`.

**Issue.**
1. **999.4 will break a test it does not name.**
   - `Read_SpansRegistryAtCurrentSize_Parses` asserts a property of today's data: the file is larger than `SizeLimit`, and `currentProducerReplay.sourceSnapshots` exists.
   - 999.4's goal is to make the first false and probably to change the second. The test will then fail on its precondition.
   - The scope names `current-replay.cjs --check` and `EngineGeneratedTests` as consumers that must keep working. It does not name `RegisterSizeLimitTests`, `RequireSize`/`SpansSizeLimit` or the rule-matrix.md paragraph, all of which should be removed or revisited there.
2. **"This item removes the growth" holds only for hashes.** The scope also allows compressed text, which still grows with every changed source, only more slowly. The doc comment at `RegisterValidator.cs:69-70` repeats the claim.
3. **The snapshots are not "the full text".** They are stored as `contentBase64` (keys `path`, `sha256`, `contentBase64`). The 2 067 986 snapshot bytes therefore include about 33 % base64 overhead. Storing UTF-8 text instead, the cheapest change and one that keeps the sources reviewable in a diff, would recover about 0.5 MB. D-44, the doc comment and rule-matrix.md say "full text" too.

**Fix.**
- Add to 999.4's scope: "remove `RegisterValidator.RequireSize`/`SpansSizeLimit`, the `RegisterSizeLimitTests` spans cases and the rule-matrix.md paragraph, or rebase them on the new size", and "the snapshots are base64 today".
- Say "slows or removes the growth" for compressed text.

### repair40R-IN-04: The 8 000 000 rationale cites an unrelated XML limit, and does not mention the other cap on the same file (P3)

**File:**
- `src/godot-game/tests/verification/RegisterValidator.cs:68-69`: "The limit matches the eight-million-character XML limit of `GeneratedSurfaceScanner`".
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:1904`, and the SUMMARY :881.

**Issue.**
- `GeneratedSurfaceScanner.ValidateEffectiveTarget:77` sets `MaxCharactersInDocument = 8_000_000` for MSBuild target XML. That is a different document, in a different unit (characters), so the equal number gives no reason for this limit. The real reason is the headroom.
- Meanwhile another reader of the same registry has its own cap, and nothing records it: `asset-pipeline/evidence.cjs:828` → `document()` → `read(..., 8 * 1024 * 1024)`, where `safeFile` requires `stat.size <= 8 388 608` (`EVIDENCE_FILE`).
- Today `RegisterValidator`'s 8 000 000 is the lower limit, so it trips first with the documented code.
- If anyone raises `SpansSizeLimit` past 8 MiB in the meantime, the asset-pipeline evidence check fails next, with an unrelated diagnostic.

**Fix.** Replace the "matches" sentence with the actual reason, for example "chosen for headroom (about ten round-23-sized rebinds), and below the 8 MiB cap of `asset-pipeline/evidence.cjs` `document()`, which also reads this file". Make the same correction in the evidence record.

## Notes that are not findings

- A future caller that builds the path with `Path.Combine("docs", "code", …)` would match the key on Linux and be refused on Windows. The failure is loud and deterministic on the development OS, and the record documents the exact-spelling rule. `JSON_SIZE_LIMIT` carries no path, which made F61 slower to attribute. That is pre-existing.
- `RequireSize` checks the length from `FileInfo`, and `ReadAllBytes` then reads whatever is on disk (time of check against time of use). This is pre-existing and irrelevant for tracked repository files.
- `5c6461f4` (the direct `--group register`) has `status: fail` because `ac-06.complete` is blocked as `IMPLEMENTATION_PENDING`. The record says so, and the credited register evidence is `4ab64086` (pass).
- STATE.md's backlog table lists only 999.1. 999.2 and 999.3 were not added either, and STATE.md is outside this range, so I leave it.
- The phase-specific link from `docs/code/rule-matrix.md` into `.planning/phases/07-…/07-CONTEXT.md` will dangle if the phase folder is archived. `review.md` already links into `.planning/phases/01-…`, so this follows existing practice.

## Checks actually run (at f835243, clean tree)

- `git status --short`: empty, before and after.
- `node src/godot-game/tools/verification/current-replay.cjs --check`: `PASS current-replay 57 historical, 30 changed, 41 added; sourceInputsSha256 6216b65b057a34e7…`.
- `node src/godot-game/tools/verification/ac08-bindings.cjs --check`: `PASS ac08-bindings f835243fe063 rows=714 checked=396 sourceStages=25 callers=6 repositorySha256=a4fde74033cc1df4…`.
- `node src/godot-game/tools/verification/ac08-bindings.cjs --check --rev b0633dc`: `FAIL … 10 difference(s)`. The list equals the record's.
- `node src/godot-game/tools/verification/asset-bindings.cjs --check`: `PASS asset-bindings modules=423 valid=180`.
- `sha256sum` of `RegisterSizeLimitTests.cs` and `RegisterValidator.cs` against the rebound rows. `git cat-file -s` of the spans registry at 208d353, eb6a6a5 and f835243. Snapshot count and key shape at 208d353 and HEAD (the scratchpad copy was deleted afterwards).
- The existing test build (`bin/Debug/net10.0`, built 00:21, after the 23:43 sources; it contains `RegisterSizeLimitTests`), with `PHASE1_ROOT` set to the worktree:
  - `--filter-class …RegisterSizeLimitTests` twice: 3/3 each time;
  - `--filter-class …RuleBindingTests`: 10/10;
  - `register-size-*` in `%TEMP%`: 0 before and 0 after.
- A read of `summary.json` for the cited verification reports `b8bc5d11`, `4ab64086`, `c2eaf084`, `c5a59c89`, `360b1cc1`, `166de0ab`, `f1bef1bf` and `5c6461f4`, and of `c0e97365`'s `basic.pure` test list.
- No build was made, no `check.cjs` was invoked, and no `.local/temp/build-*` entry was created.

## Evidence limits

- I made no strict build, no `check.cjs` run, no `node --test` run, and no rendered, headless, LAN or census run. The figures for strict build, 820/820, register 46/46, docs, pins, runner, engine, the 113 rules cases, 518/518 and 195/195 are the executor's. I confirmed only that their reports exist with those counts.
- I did not rebuild 7ebcfa5 to rerun the counterfactual. That `Read_SpansRegistryAtCurrentSize_Parses` fails without the fix is checked by reasoning from the old `Read`.
- The 344 rules cases that were not run, and `gameplay-checks.core.permissions` (WR-01), have no evidence at this revision. The fresh full selected-set run (Run 13) owns them.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-06T01:03:02Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: deep_

### Repair round 40 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 1, info 4, total 5, necessity 0, matching its `repair40R-WR-01` and `repair40R-IN-01` to `repair40R-IN-04` headings. The body above is verbatim.
- Reviewed revision f835243fe063bf3e49ec9608f9a4f28c35f98f27, base 7ebcfa59689f53c78eff3144f257b3c783f70e07, 10 files.
- No earlier finding was under adjudication: repair-39 had closed the previous cycle clean.
- The reviewer's five notes are not findings and need no change: the `Path.Combine` spelling fails loudly on the development OS, the time-of-check note and the `5c6461f4` status are pre-existing or already recorded, STATE.md's backlog table is outside the range, and the link into the phase folder follows existing practice.
- All five findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 29, in the records and by one caller run; no C# or test code changed. repair40R-IN-04's fix also asked for the `SpansSizeLimit` doc comment (`RegisterValidator.cs:68-69`) to give the real reason; round 29 left that comment, because a comment edit is an ac-08 rebind with fresh caller runs, and named it in backlog 999.4. A fresh round (repair-41) adjudicated them and accepted leaving the comment; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair40R-WR-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md | 99eee1c | `check.cjs --case gameplay-checks.core.permissions` at f835243, clean tree, PASS 1/1 (`3afc5148-e85a-4ae9-9dd6-cb9101974cc7`, stage `EXACT_PRODUCTION_EVENT_GUARD` from 72 executed stages). The round-28 commit table and "Not run" paragraph name the case; the rules criterion names `ac-08.complete`, the five rebound callers and `rules.godot-callsite-boundary`; the SUMMARY's "callers 6" says which callers ran where | repair-41 |
| repair40R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, docs/code/rule-matrix.md | 99eee1c | none (records only). The caller-impact sentence lists only the true `RegisterValidator.Read` call sites, and says that `DocumentationProjects`, `PinEdgeTests` and `RunnerContractTests` call `Parse(File.ReadAllBytes(...))`, which has no size limit; rule-matrix.md says "`RegisterValidator.Read` reads each JSON file" | repair-41 |
| repair40R-IN-02 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, docs/code/rule-matrix.md | 99eee1c, bb626d4 | none (records only). D-44 keeps its text; a dated note under it says "reviewed" was premature and "passed" means "exceeded"; rule-matrix.md says "exceeded" and "backlog item 999.4 would store". Repair-41 found the note's outcome sentence too broad (repair41R-IN-01), corrected in bb626d4 | repair-41 |
| repair40R-IN-03 | P3 | Fixed | .planning/ROADMAP.md, docs/code/rule-matrix.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md | 99eee1c | none (records only). Backlog 999.4 names `RequireSize`, `SpansRegistry`, `SpansSizeLimit` and its doc comment, the `RegisterSizeLimitTests` spans cases and the rule-matrix.md paragraph; it says hashes remove the growth while compressed text only slows it, and that the snapshots are `contentBase64` (about 33 % overhead, about 0.5 MB recoverable as UTF-8 text) | repair-41 |
| repair40R-IN-04 | P3 | Fixed in the records; doc comment left for backlog 999.4 | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md, docs/code/rule-matrix.md | 99eee1c, bb626d4 | none (records only). The 8 000 000-byte reason is the headroom (3 899 778 bytes, about ten round-23-sized rebinds) and stays below the 8 MiB cap of `asset-pipeline/evidence.cjs` `document()`; the `GeneratedSurfaceScanner` figure is recorded as a coincidence. The `SpansSizeLimit` doc comment (`RegisterValidator.cs:65-70`) still gives the old reason; repair-41 accepted leaving it and found the summary sentences overstated the repair (repair41R-IN-01), corrected in bb626d4 | repair-41 |

### Repair round 41 request

- Previous revision: f835243fe063bf3e49ec9608f9a4f28c35f98f27 (repair-40). Scope: 5 paths, one lane R (docs/code/rule-matrix.md, .planning/ROADMAP.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md), with repair-40 R.md, the `core.permissions` report and `asset-pipeline/evidence.cjs` as required reading.
- Records and caller run: 99eee1c (repair round 29). No C# or test code changed, so no rebind.
- Checks (07-RENDERED-EVIDENCE "Repair round 29"): the three `--check` modes PASS with unchanged values; `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0; `gameplay-checks.core.permissions` PASS (`3afc5148-…`). No build and no game window.
- Findings under adjudication (lane R): repair40R-WR-01, repair40R-IN-01, repair40R-IN-02, repair40R-IN-03, repair40R-IN-04 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-41/request.json (ignored), revision 99eee1c77467645fc278265cd4929b962608ce0b, depth standard.

## 07-31 repair round 41 review

**Status: reviewed (2026-12-06), `issues_found`; the finding is fixed and was accepted in repair-42 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-40 fixes as `git diff f835243 99eee1c` over 5 paths at standard depth. It resolved all five, accepted leaving the `SpansSizeLimit` doc comment for backlog 999.4, and raised one info item (repair41R-IN-01, P3), disposed below.

### Repair round 41, lane R (5 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-41/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-41
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-06T01:31:21Z
depth: standard
revision: 99eee1c77467645fc278265cd4929b962608ce0b
base_revision: f835243fe063bf3e49ec9608f9a4f28c35f98f27
files_reviewed: 5
files_reviewed_list:
  - docs/code/rule-matrix.md
  - .planning/ROADMAP.md
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 41, lane R: review of repair round 29 (repair-40 findings)

**Scope.** This review covers `git diff f835243 99eee1c`, the single commit 99eee1c. It changes only the five lane-R records. I checked each claimed fix against the code, the cited reports and the repair-40 findings. I traced:
- the `core.permissions` run report (`3afc5148-…`) and the gameplay-checks report it links to;
- every `RegisterValidator.Read` and `RegisterValidator.Parse` call site under `src/godot-game`;
- `RegisterValidator.Read`/`Parse`/`RequireSize` and the `SpansSizeLimit` doc comment;
- `RegisterSizeLimitTests`;
- `asset-pipeline/evidence.cjs` `document()`/`read()`/`safeFile()`;
- the source-set rules of `ac08-bindings.cjs`;
- the snapshot sizes in `docs/code/engine-generated-spans.json`.

No game window was opened, nothing was built, no test or check was run, and no tracked file was edited. The tree was clean at 99eee1c at the start and at the end.

Necessity is not assessed: the change is records only, so no code guard is in scope.

## What holds

- **repair40R-WR-01 is fixed, and the run record is accurate.**
  - `3afc5148-e85a-4ae9-9dd6-cb9101974cc7/summary.json` has these fields:
    - revision `f835243fe063…`, `clean: true` and `sourceChanged: false`;
    - command `check.cjs --case gameplay-checks.core.permissions`;
    - `status: pass`, no failures and `durationMilliseconds` 1 148 899. The SUMMARY's "1 149 s" is that figure rounded.
  - Its only member is `core.permissions`, with these fields:
    - diagnostic `EXACT_PRODUCTION_EVENT_GUARD`;
    - location "Aggregated complete original predicate conjunction from 72 executed stages";
    - 72 stages, all `pass`;
    - `legacyReport` `.local/runs/gameplay-checks/win32-x64/be8247b6-…/summary.json`, which exists.
  - "as repair rounds 5 and 23 did" is right. Round 5 and its follow-ups ran `--case gameplay-checks.core.permissions` (`328e773c`, `7984919f`, `a26e11dc`), and so did round 23 (`324949d4`).
  - "the result holds for the repaired revision" holds.
    - 99eee1c changes only `.planning/` files and `docs/code/rule-matrix.md`.
    - `ac08-bindings.cjs` excludes `.planning/`. It classifies `.md` files as `outside-validator`, with a `null` hash, so a record edit cannot change any binding.
    - The 72 stages are engine-generated origin/boundary stages and Godot call stages. None of them reads `rule-matrix.md`.
  - The round-28 "Not run" paragraph, its commit table and the SUMMARY's caller row now say which callers ran where. The rules criterion now names `ac-08.complete`, the rebound callers and `rules.godot-callsite-boundary`, as repair-40 asked.
- **repair40R-IN-01 is fixed.** The 13 files in the corrected list are exactly the files that call `RegisterValidator.Read` (grep over `src/godot-game`):
  - `DocumentationTests`, `EngineGeneratedTests`, `ExemptionTests`, `ExemptionValidator`, `GeneratedSurfaceScanner`, `RegisterTests`, `RegisterValidator`:216, `RuleBindingTests`, `SourceFileFormat`, `TestMethodNameTests` and `ThresholdTests`;
  - plus `RuleMatrix`:57 and `RegisterSizeLimitTests`:22/:47.

  The other claims also hold:
  - `AddRecords` has three literal callers (`ExemptionValidator.cs:252`, `:255` and `:257`).
  - `DocumentationProjects`:16, `PinEdgeTests`:37 and `RunnerContractTests`:658/:676 call `Parse(File.ReadAllBytes(...))`.
  - `Parse` (`RegisterValidator.cs:30-37`) has no size check, so rule-matrix.md's new clause is true.
- **repair40R-IN-02 is fixed, and D-44's text is unchanged.** In the diff, the D-44 bullet is an unchanged context line, and the only change in 07-CONTEXT.md is the added, dated note. The note is correct on each point:
  - D-44 was recorded before any review.
  - "passed" means "exceeded".
  - The snapshots are base64 under `contentBase64`, beside `path` and `sha256`.
  - Hashes would remove the growth, while compressed text would only slow it.

  In rule-matrix.md, "exceeded" and "backlog item 999.4 would store" are in place.
- **repair40R-IN-03 is fixed, and the figures are right.** I measured the registry at HEAD:
  - The file is 4 100 222 bytes and holds 71 snapshots with the keys `path`, `sha256` and `contentBase64`.
  - The compact snapshot array is 2 067 986 bytes.
  - The base64 content is 2 056 872 bytes and decodes to 1 542 582 bytes, a ratio of 1.3334. "About 33 %" is correct.
  - Stored as JSON-escaped UTF-8 text, the content would be 1 597 570 bytes, a saving of 459 302 bytes. "About 0.5 MB" is a fair rounding.
  - `Read_SpansRegistryAtCurrentSize_Parses` (`RegisterSizeLimitTests.cs:21`, `:23`) requires the file to be over `SizeLimit` and to hold `sourceSnapshots`, as 999.4 now says.
  - 999.4 names `RequireSize`, `SpansRegistry`, `SpansSizeLimit` and its doc comment, the spans cases and the rule-matrix.md paragraph.
- **repair40R-IN-04 is fixed in the records.**
  - `evidence.cjs:828` reads the spans registry through `document()`. `document()` (:85-86) uses `read(..., 8 * 1024 * 1024)`, and `safeFile`:62 refuses sizes over that limit with `EVIDENCE_FILE`. 8 000 000 is therefore below 8 388 608.
  - The headroom figures check out: 8 000 000 − 4 100 222 = 3 899 778, and 3 899 778 / 360 363 = 10.8 rebinds.
  - The records now call the `GeneratedSurfaceScanner` figure a coincidence, a count of characters in MSBuild target XML.
- **Leaving the stale doc comment is acceptable and is disclosed.**
  - `RegisterValidator.cs:65-70` still says "full text", "matches the eight-million-character XML limit" and "removes the growth". The "Left in code" paragraph (evidence record) and bullet (SUMMARY) quote exactly these three phrases.
  - They also state the real cost of a fix. `.cs` files are `source` rows with a bound hash in `ac08-bindings.cjs`, so a comment edit needs an ac-08 rebind and fresh caller runs.
  - Backlog 999.4 names the comment.
  - The comment is not wrong about behaviour: the limit, the key and the headroom figure are right. It also already gives the true reason, "about 3.9 MB of headroom".
  - The round-28 Fix paragraph of the evidence record also says that the comment still cites the XML limit.
  - Only some summary sentences overstate the repair; see IN-01.
- **The window-free binding checks support "no rebind needed".** `ac08-bindings --check` reads committed blobs at `HEAD`, so before the commit it checked f835243, not the edited tree. That is sufficient, because none of the round-29 edits is a bound input (see WR-01 above).

## Info

### repair41R-IN-01: Summary sentences say the repair-40 findings were all in the records and are all repaired, but repair40R-IN-04 targeted the `SpansSizeLimit` doc comment, which is left unchanged (P3)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md:7`: "found the fix correct and one warning and four info items in the records; repair round 29 repairs them".
- `.planning/phases/07-camp-economy-and-development/07-CONTEXT.md:127` (the D-44 note): "raised one warning and four info items in the records".
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:881`: the round-28 Fix bullet, "The doc comments and `docs/code/rule-matrix.md` record the limit and why it exists". The same bullet now calls the `GeneratedSurfaceScanner` equality "a coincidence (corrected in repair round 29)".
- The same "in the records" wording is in the openings of the round-29 section (`07-RENDERED-EVIDENCE.md:1938`) and of the SUMMARY's round-29 section (`07-31-SUMMARY.md:890`).

**Issue.**
- repair40R-IN-04's first file is `RegisterValidator.cs:68-69`, and its fix is "Replace the 'matches' sentence with the actual reason". repair40R-IN-03 also names `RegisterValidator.cs:62-82`. Two of the five findings therefore are not purely about the records.
- The round fixed the records half and deliberately left the comment. That is acceptable (see "What holds"), and the "Left in code" paragraph and bullet disclose it accurately.
- The top-level status paragraph and the D-44 note do not mention the comment. They describe all five findings as in the records and as repaired.
- The SUMMARY's round-28 Fix bullet still credits the doc comments with recording "why it exists", next to a sentence that calls the comment's stated reason a coincidence.
- A reader of the status paragraph or of D-44 alone would conclude that nothing from repair-40 remains open in code. Yet `SpansSizeLimit` still gives the coincidental XML limit as a reason and still says the snapshots keep "the full text".
- The impact is low. The comment does not change behaviour, and the detailed sections are correct.

**Fix.** Change the summary-level wording only, with no code change:
- At `07-RENDERED-EVIDENCE.md:7`: "…four info items, in the records and the `SpansSizeLimit` doc comment; repair round 29 repairs the records and leaves the comment to backlog 999.4, …".
- In the D-44 note and the two round-29 openings, drop "in the records" or add "(two of them also in the `SpansSizeLimit` doc comment, left for 999.4)".
- In the SUMMARY round-28 Fix bullet, end with "the `SpansSizeLimit` doc comment still gives the old reason (see repair round 29)", as the evidence record's round-28 paragraph already does.

## Notes that are not findings

- rule-matrix.md:9, "headroom for about ten more rebinds of that size": the paragraph never states the size of the round-23 rebind (+360 363 bytes), so "that size" has to be read as "that rebind's". The meaning is recoverable from the context, and the evidence record gives the figure.
- rule-matrix.md says the snapshots hold "every changed producer source". 999.4 says "changed or added" (30 changed and 41 added). This wording predates the round, and the round did not introduce it.
- The runner places `core.permissions` in run group `gameplay-checks.headless`. The round-29 statement "no … headless … run" uses "headless" for the headless game sessions, as round 23 did. The case launched no game (`launchCount: 0`, `needsGameWindow: false`).
- The ROADMAP and the D-44 note cite `.local/temp/phase07-review/repair-40/R.md`. That follows existing practice (D-43 cites repair-35), and the IDs stay resolvable once the review is merged into 07-REVIEW.md.
- 07-REVIEW.md is not updated in this range. Previous rounds merged it after the review, so I leave it.

## Checks actually run (at 99eee1c, clean tree)

- `git status --short`: empty, before and after. `git rev-parse HEAD`: 99eee1c.
- `git diff --stat` and the full `git diff f835243..99eee1c`.
- A read of `3afc5148-…/summary.json`, with a node one-liner that counts the stages, their statuses and the top-level fields. I also listed the linked gameplay-checks report folder.
- A grep for `RegisterValidator.Read(`, `RegisterValidator.Parse(` and `AddRecords(` under `src/godot-game`.
- A read of `RegisterValidator.cs:18-82`, `RuleMatrix.cs`, `RegisterSizeLimitTests.cs`, `DocumentationValidator.cs` and the source-set part of `ac08-bindings.cjs`.
- A grep of `evidence.cjs` for `document`, `read`, `safeFile` and the spans read.
- A node one-liner, in memory with no file written, that measures the snapshot count and keys and the sizes of the snapshot array, of the base64 content, of the decoded content and of the JSON-escaped text.
- A grep of 07-RENDERED-EVIDENCE.md for the earlier `core.permissions` runs.

## Evidence limits

- I ran no build, no test, no `check.cjs` and no binding `--check`. The round-29 figures for `current-replay`, `ac08-bindings`, `asset-bindings`, `edge-check.cjs 7` and `check.cjs --list` are the executor's. I confirmed only from the code that the record edits cannot change a binding.
- I cannot verify the disk figures (19.9 GiB, 23 GiB, 54 fixtures).
- The 344 rules cases that were not run, and every game-window, headless, LAN and census case, have no evidence at this revision. They belong to Run 13.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-06T01:31:21Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

### Repair round 41 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, necessity 0, matching its `repair41R-IN-01` heading. The body above is verbatim.
- Reviewed revision 99eee1c77467645fc278265cd4929b962608ce0b, base f835243fe063bf3e49ec9608f9a4f28c35f98f27, 5 files.
- Adjudication copied into the repair round 40 table: repair40R-WR-01 and repair40R-IN-01 to IN-04 read "Accepted in round" repair-41.
- The reviewer's five notes are not findings and need no change, per the reviewer.
- The finding is fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in repair round 30, records only. A fresh round (repair-42) adjudicated it; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair41R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md | bb626d4 | none (records only). The evidence status paragraph and round-29 opening, the D-44 note (corrected in place and marked; D-44's text unchanged), and the SUMMARY's round-29 opening, IN-04 bullet and round-28 Fix bullet now say that four repair-40 findings were fixed in full and IN-04 in the records only, with the `SpansSizeLimit` doc comment left for backlog 999.4 | repair-42 |

### Repair round 42 request

- Previous revision: 99eee1c77467645fc278265cd4929b962608ce0b (repair-41). Scope: 3 paths, one lane R (.planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md), with repair-40 and repair-41 R.md as required reading.
- Records: bb626d4 (repair round 30). No C# or test code changed, so no rebind.
- Checks (07-RENDERED-EVIDENCE "Repair round 30"): the three `--check` modes PASS with unchanged values; `edge-check.cjs 7` exit 0, expected 168. No test, no build and no game window.
- Findings under adjudication (lane R): repair41R-IN-01 (from the required reading; the request file's `adjudicate` list is empty).
- Request file: .local/temp/phase07-review/repair-42/request.json (ignored), revision bb626d4b7e2b10f6610102b149cc06a8e7cfb080, depth standard.

## 07-31 repair round 42 review

**Status: reviewed (2026-12-06), `clean`.** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-41 fix as `git diff 99eee1c bb626d4` over 3 paths at standard depth. It resolved repair41R-IN-01 and raised no finding.

### Repair round 42, lane R (3 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-42/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-42
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-06T01:36:20Z
depth: standard
revision: bb626d4b7e2b10f6610102b149cc06a8e7cfb080
base_revision: 99eee1c77467645fc278265cd4929b962608ce0b
files_reviewed: 3
files_reviewed_list:
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
  necessity: 0
status: clean
```

# Phase 7 repair round 42, lane R: review of repair round 30 (repair41R-IN-01)

**Scope.** This review covers `git diff 99eee1c bb626d4`, the single commit bb626d4. It changes only the three lane-R records. I checked each changed sentence against these sources:
- the repair-40 findings (`.local/temp/phase07-review/repair-40/R.md`, IN-03 and IN-04);
- the repair-41 finding (`.local/temp/phase07-review/repair-41/R.md`, IN-01);
- the current `SpansSizeLimit` doc comment (`RegisterValidator.cs:65-70`);
- `docs/code/rule-matrix.md:9`;
- backlog 999.4 in ROADMAP.md.

I also searched the records for any remaining sentence that says the comment was fixed.

No game window was opened, nothing was built, no test or check was run, and no tracked file was edited. The tree was clean at bb626d4 at the start and at the end.

Necessity is not assessed: the change is records only, so no code guard is in scope.

## What holds

- **The diff is exactly what round 30 says it changed.** It has 26 insertions and 6 deletions in three files, and every hunk is one of the listed corrections or the new round-30 section:
  - 07-RENDERED-EVIDENCE.md: the status paragraph (:7), the round-29 opening (:1938) and the new "Repair round 30" section.
  - 07-CONTEXT.md: the D-44 note (:127).
  - 07-31-SUMMARY.md: the round-28 Fix bullet (:881), the round-29 opening (:890), the round-29 IN-04 bullet (:896) and the new round-30 section.

  The round-30 list of corrected places ("the status paragraph …, the opening of 'Repair round 29' …, the D-44 note …, and in 07-31-SUMMARY the opening and IN-04 bullet of its round-29 section and the round-28 Fix bullet") matches these hunks one for one. ROADMAP.md, rule-matrix.md and the round-29 "Left in code" paragraph and bullet are untouched, as stated.
- **"Four fixed in full, IN-04 in the records only" is accurate.**
  - repair40R-IN-04's fix asks for the "matches" sentence to be replaced, and its first file is `RegisterValidator.cs:68-69`. At bb626d4, lines 68-69 still say "The limit matches the eight-million-character XML limit of `GeneratedSurfaceScanner`". The records half is done (repair-41 confirmed it), so "in the records only" is correct.
  - repair40R-IN-03 cites the comment under **File** and in its Issue items 2 and 3. Its **Fix**, however, asks only for changes to the 999.4 scope ("remove … `SpansSizeLimit` …", "the snapshots are base64 today", "slows or removes the growth"). Repair-41 confirmed that 999.4 now has all of them, so "fixed in full" holds for IN-03. Both the evidence record and the SUMMARY also say that IN-03 "also cites"/"cites too" the comment, so nothing is hidden.
  - WR-01, IN-01 and IN-02 make no claim about the comment. Repair-41 found all three fixed.
- **Each corrected sentence is accurate.**
  - Evidence status paragraph (:7): "fixed four of them in full and repair40R-IN-04 in the records only … The `SpansSizeLimit` doc comment, which IN-04 targets and IN-03 also cites, is unchanged and left for backlog 999.4". This is true. "the summary sentences that called all five repaired" describes the old ":7" wording ("repair round 29 repairs them") correctly.
  - Evidence round-29 opening (:1938): the same split, a pointer to "Left in code", and the mark "wording corrected in repair round 30, repair41R-IN-01".
  - SUMMARY round-29 opening (:890) and IN-04 bullet (:896): the same split, and "in the records, the 8 000 000-byte reason is now the headroom". The bullet's claims all concern the records, which repair-41 verified.
  - SUMMARY round-28 Fix bullet (:881): "`docs/code/rule-matrix.md` records the limit and why it exists" is true, because rule-matrix.md:9 gives the 8 000 000 limit, the headroom and the 8 MiB `evidence.cjs` cap. "The `SpansSizeLimit` doc comment records the limit but still gives the old reason, the `GeneratedSurfaceScanner` XML limit, and the 'full text' wording" also matches lines 65-70.
  - The round-30 sections in both files say "found every repair-40 fix in place and raised one info item". That matches repair-41's frontmatter (`info: 1`, `total: 1`) and its "What holds" section, which accepted leaving the comment.
  - `RegisterValidator.cs:68-69` (evidence round 30) and `:65-70` (both "Left in code" entries) are both correct at bb626d4. The first is the "matches" sentence and the second is the whole summary.
- **No record still says that the comment was fixed.** I grepped the three records, ROADMAP.md, STATE.md, rule-matrix.md and 07-REVIEW.md for `repair-40`, `repair40R`, `SpansSizeLimit`, "doc comment", "in the records" and "round 29". Every remaining mention of the comment does one of three things:
  - says it is unchanged or left for 999.4 (evidence :1938, :1946; SUMMARY :890, :897; D-44 note; status :7);
  - says it still cites the old wording (evidence round-28 Fix :1904; SUMMARY :881);
  - names it as code that 999.4 revisits (ROADMAP :758; SUMMARY :895).

  The evidence round-29 IN-04 bullet (:1944) claims the new justification only for "Repair round 28", rule-matrix.md and 07-31-SUMMARY, which are all records. Round 30's statement "No other record says that the comment was fixed" therefore holds.
- **D-44's own text is unchanged, and the note's in-place correction is marked.** In the diff, the D-44 bullet (:126) is a context line, and the only changed line in 07-CONTEXT.md is the note (:127). The note keeps its round-29 date and heading. Only the sentence about the outcome changed, from "four info items in the records (repair40R-IN-02)" to "four info items (repair40R-IN-02). Repair round 29 fixed four of them in full and repair40R-IN-04 in the records only; the `SpansSizeLimit` doc comment that IN-04 targets is unchanged and left for backlog 999.4 (corrected in repair round 30, repair41R-IN-01)". The rest of the note ("reviewed", "passed", base64, hashes against compressed text, evidence, "The decision itself stands") is byte-identical.

## Notes that are not findings

- The evidence round-28 Fix paragraph (:1904) still says that the doc comment and rule-matrix.md "record the limit, its reason and the 999.4 backlog item", and the next sentence says the comment still cites the old wording. Round 30 did not touch it. It is not misleading: the comment does state the headroom ("about 3.9 MB of headroom") and "the backlog item", and the disclaimer sits right after the sentence. Repair-41 had already accepted this paragraph.
- The SUMMARY round-29 IN-04 bullet's new label "(records only)" carries no "corrected in repair round 30" mark of its own. The round-29 opening two lines above does carry the mark, and the round-30 bullet lists this edit, so the history is recoverable.
- "no test run" (SUMMARY and evidence, round 30) sits beside the three binding `--check` modes and `edge-check.cjs 7`. These are window-free tool checks, which earlier rounds also listed separately from tests. The SUMMARY's check line omits `sourceStages=25`, which the evidence line has. Earlier rounds follow the same pattern.

## Checks actually run (at bb626d4, clean tree)

- `git status --short`: empty, before and after. `git rev-parse HEAD`: bb626d4.
- `git diff --stat`, the full `git diff 99eee1c..bb626d4`, and `--word-diff=plain` of the same range.
- A read of `RegisterValidator.cs:40-110`.
- A read of repair-40 R.md, IN-03 and IN-04 (:161-193), and of the whole of repair-41 R.md.
- A read of rule-matrix.md:9, of the evidence record at :1904 and :1942-1950, and a grep of ROADMAP.md:758.
- Greps of the records listed above for the remaining mentions of the comment and of round 29.

## Evidence limits

- I ran no build, no test, no `check.cjs` and no binding `--check`. The round-30 figures for `current-replay`, `ac08-bindings`, `asset-bindings` and `edge-check.cjs 7` are the executor's. A records-only change cannot alter a binding (see repair-41).
- The comment at `RegisterValidator.cs:65-70` is still stale. Backlog 999.4 owns it, so it is not a finding here.
- The full `verification.rules` group and every game-window, headless, LAN and census case have no evidence at this revision. They belong to Run 13.
- Human qualitative components stay Pending, and no merge is authorized.

---

_Reviewed: 2026-12-06T01:36:20Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

### Repair round 42 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: clean`, findings critical 0, warning 0, info 0, total 0, necessity 0, and it has no `repair42R-` heading. The body above is verbatim.
- Reviewed revision bb626d4b7e2b10f6610102b149cc06a8e7cfb080, base 99eee1c77467645fc278265cd4929b962608ce0b, 3 files, depth standard (records only).
- Adjudication copied into the repair round 41 table: repair41R-IN-01 reads "Accepted in round" repair-42.
- The merge commit moves the status lines of 07-RENDERED-EVIDENCE and 07-31-SUMMARY past the repair-42 review; records only, after the reviewed revision. 07-CONTEXT.md is unchanged.
- No new disposition. Every repair-round finding (repair1R-IN-01 to repair41R-IN-01) now reads "Accepted in round"; the two backlog dispositions (repair21R-IN-01, repair22R-IN-01) stay accepted as latent backlog 999.3 items under D-41, and the `SpansSizeLimit` doc comment of repair40R-IN-04 stays with backlog 999.4 under D-44. So the 07-31 repair cycle of repair rounds 28 to 30 closed clean at the reviewed HEAD bb626d4. The full `verification.rules` group and every game-window, headless, LAN and census case have no evidence at this revision; they belong to the fresh full selected-set run (Run 13). F60 is not shown fixed (engine-defects.md).
- Front matter (07-31 Task 2): `revision` 69f5fe9 → bb626d4 (`previous_revision` 54f1965 kept), `rounds` 44 → 47, `repair_rounds` 39 → 42, `repair_range` 58d9439..bb626d4, `repair_reviewed` 2026-12-06, `files_reviewed` 202 → 205 (3 code paths of the repair-40 lane added: docs/code/rule-matrix.md, src/godot-game/tests/verification/RegisterSizeLimitTests.cs and src/godot-game/tests/verification/RegisterValidator.cs; the two `required-cases.json` files were already listed), `findings_repair_rounds` P1 1, P2 11, P3 66, total 78, open 0 (repair-40: five P3; repair-41: one P3; repair-42: none). The code paths of the repair-40 to repair-42 lanes equal `git diff --name-only 69f5fe9..bb626d4` without `.planning/` (5 paths).

## 07-31 close-out (D-45, D-46) and the repair round 43 request

**Status: recorded at the merge of repair-43 and repair-44 (07-31 Task 4, 2026-12-07).** The repair-42 entry above closed repair rounds 28 to 30 clean at bb626d4, and Run 13 (`4bdc0420-5a3a-4576-9b45-c2c2f13ff3af`, revision 8910d73) is the final selected-set run. After the creator judgments (673c69c), the phase verification (b51ac9b, passed) and the advisory UI review (28581bb), the creator decided D-45 (the Phase 7 four-player tests belong to Phase 11, correcting D-27's Phase 10) and D-46 (the idle-specialist gap goes to ROADMAP backlog 999.5) on 2026-12-07. f3ff723 moved the catalog owner of the three `phase07.lan.*.four-player` rows from 10 to 11 with a rationale that cites D-27 and D-45, updated the `catalog.test.cjs` expectation and the header comments of `phase07-lan.cjs` and `phase07-headless-lan.cjs`; c4900c8 recorded D-45 and D-46 and closed 07-VERIFICATION open items 1 to 3; 50ca1d1 re-verified Phase 7 at c4900c8 (passed). f3ff723 holds the only non-planning changes after Run 13's revision. None of them changes game behaviour, the phase-end selection or a required row (07-VERIFICATION Gate 1). The entries below bring the review of this close-out into the ledger. The front matter binding stays at the clean repair-42 closure (merge record at the end).

### Repair round 43 request

- Previous revision: 28581bbba00a00cb2d9523e207cb5be5d411d314 (the Phase 7 UI review record). Scope: 16 paths, one lane R (.planning/REQUIREMENTS.md, .planning/ROADMAP.md, .planning/STATE.md, .planning/phases/07-camp-economy-and-development/07-29-SUMMARY.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md, .planning/phases/07-camp-economy-and-development/07-32-SUMMARY.md, .planning/phases/07-camp-economy-and-development/07-CONTEXT.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md, .planning/phases/07-camp-economy-and-development/07-VALIDATION.md, .planning/phases/07-camp-economy-and-development/07-VERIFICATION.md, .planning/phases/999.5-idle-specialist-return-home/.gitkeep, src/godot-game/tests/scenarios/phase07-headless-lan.cjs, src/godot-game/tests/scenarios/phase07-lan.cjs, src/godot-game/tools/game-tests/catalog.json, src/godot-game/tools/game-tests/catalog.test.cjs).
- Changes: f3ff723 (D-45 code side: catalog owner and rationale of the three four-player variants, the catalog test expectation, two driver header comments) and c4900c8 (records: D-45 and D-46, ROADMAP Phase 11 criterion 10 and backlog 999.5 with its folder, REQUIREMENTS NPC-01, NPC-02 and NPC-06, STATE, the summaries, 07-SCENARIOS, 07-RENDERED-EVIDENCE, 07-VALIDATION and the 07-VERIFICATION close-out). The four source files are `outside-validator` rows with `sha256: null`, so no rebind.
- Checks at c4900c8 (07-VERIFICATION "Re-verification", by the verifier): `edge-check.cjs 7` exit 0, expected 168; `check.cjs --list` exit 0 (351 cases, owner 7 has 32 required and 12 planned rows, the three variants owner 11 and planned); the three `--check` modes PASS with unchanged values; `verification/check.cjs --group docs` PASS 36/36; `FINAL_ACCEPTED 196 owner7=32` and `RECONCILED 47`. Hosted "Basic game checks" run 47742685526 on c4900c8 concluded `success` after the report was written. No build and no game window.
- Findings under adjudication: none (the request file's `adjudicate` list is empty; repair-42 had closed the previous cycle clean).
- Request file: .local/temp/phase07-review/repair-43/request.json (ignored), revision c4900c8e06f9a8291beca6ecbc2e236604bb28e5, depth standard.

## 07-31 repair round 43 review

**Status: reviewed (2026-12-07), `issues_found`; all six findings are fixed in the records (25f43c0) and were accepted in repair-44 (below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, reviewed the close-out as `git diff 28581bb c4900c8` over 16 paths at standard depth. It found the catalog change correct and narrow and its test discriminating, and raised three warnings (repair43R-WR-01 to WR-03, P2) and three info items (repair43R-IN-01 to IN-03, P3), disposed below.

### Repair round 43, lane R (16 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-43/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-43
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-07T03:33:50Z
depth: standard
revision: c4900c8e06f9a8291beca6ecbc2e236604bb28e5
base_revision: 28581bbba00a00cb2d9523e207cb5be5d411d314
files_reviewed: 16
files_reviewed_list:
  - .planning/REQUIREMENTS.md
  - .planning/ROADMAP.md
  - .planning/STATE.md
  - .planning/phases/07-camp-economy-and-development/07-29-SUMMARY.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
  - .planning/phases/07-camp-economy-and-development/07-32-SUMMARY.md
  - .planning/phases/07-camp-economy-and-development/07-CONTEXT.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-VALIDATION.md
  - .planning/phases/07-camp-economy-and-development/07-VERIFICATION.md
  - .planning/phases/999.5-idle-specialist-return-home/.gitkeep
  - src/godot-game/tests/scenarios/phase07-headless-lan.cjs
  - src/godot-game/tests/scenarios/phase07-lan.cjs
  - src/godot-game/tools/game-tests/catalog.json
  - src/godot-game/tools/game-tests/catalog.test.cjs
findings:
  critical: 0
  warning: 3
  info: 3
  total: 6
  necessity: 0
status: issues_found
```

# Phase 7 repair round 43, lane R: review of the close-out (D-45, D-46, open items 1 to 3)

**Scope.** This review covers `git diff 28581bb c4900c8` over the 16 lane-R paths. The range has two commits:
- f3ff723 (D-45 code side): the catalog owner, the catalog test and the two driver header comments.
- c4900c8 (records): D-45 and D-46 in 07-CONTEXT, ROADMAP Phase 11 criterion 10 and backlog 999.5, REQUIREMENTS, STATE, the summaries, 07-SCENARIOS, 07-RENDERED-EVIDENCE, 07-VALIDATION and the 07-VERIFICATION close-out.

I also read every other mention of the four-player owner in the Phase 7 folder, STATE.md and ROADMAP.md. I checked the `D-46` references in Phase 7 documents against 05-, 06- and 07-CONTEXT, and `RunCampPolicy.NightfallSlot`, `RunCampSafety.IsCivilian` and `RunCampDuty.Hunt.InRange` for the 999.5 scope. The ac-08 treatment of the four changed source files is in "What holds".

No game window was opened, nothing was built and no tracked file was edited. The tree was clean at c4900c8 when I started. By the end, `07-VERIFICATION.md` had been modified, not by this review (another agent may be rerunning verification). Every 07-VERIFICATION line number cited here refers to the committed c4900c8 text.

## What holds

- **The catalog change is correct and narrow.**
  - In catalog.json, only `owner` (10 → 11) and `rationale` change, on exactly the three `phase07.lan.*.four-player` rows.
  - `check.cjs --list` gives 351 cases. Owner 7 has 44 rows (32 required, 12 planned), the same as before. Owner 11 has 40 planned rows (37 + 3), and owner 10 has 5 (the three `release.*` rows, A-38 and A-47). This matches the "Phase 11 37, Phase 10 8" Run 13 figures in 07-RENDERED-EVIDENCE once you move 3 rows across.
  - The omission text comes from `'Phase ' + item.owner + ' owns the pending procedure'` (`catalog.cjs:614`), so it follows the owner without a separate edit.
- **The test discriminates.**
  - At 28581bb the three rows have owner 10, and their rationale matches neither `/D-45/` nor `/Phase 11/` (checked against `git show 28581bb:…/catalog.json`). So `Phase07Catalog_RenderedLan_HostAndOneGuestOnly` at c4900c8 would fail on the old catalog in both the `deepEqual` owner check and the rationale check.
  - `node --test catalog.test.cjs` passes 34/34 at c4900c8.
- **No rebinding is needed.** All four changed source files are `outside-validator` rows with `sha256: null` in `tools/verification/required-cases.json`. `ac08-bindings.cjs` excludes that kind from the hashed content (`:111`, `:140`, `:146`). No C# file changed, so `current-replay` is unaffected.
- **The 07-31 check claims follow from the check text.**
  - `FINAL_ACCEPTED` counts only `owner === 7` rows.
  - `RECONCILED` counts `owner === 7 || id.startsWith('phase07.')`, which gives 44 + 3 = 47 whatever the variants' owner is.
  - `ALLOWANCES_OK` skips ids that end in `.four-player`.
  - None of the three depends on owner 10 or 11. (I did not run them; see "Evidence limits".)
- **Phase 11 criterion 10 is accurate.**
  - It lists everything in 07-32-SUMMARY "Phase 11 hand-offs": B-18 with three guests, the five E164 items and C-10 with four peers.
  - It lists 07-29-SUMMARY K-21 and K-25: the guest-versus-guest fireside and stale-sale races, the three-way repair race with an out-of-reach requester, the pickup race and the wall destruction.
  - It lists the bystander-guest halves of E004 and CampWire.
  - The only 07-29 item it does not name separately is "four owned processes, bindings and controls in one session", which any four-peer form needs anyway. The criterion links both summaries.
- **Backlog 999.5 follows the 999.1 to 999.4 pattern.** It has the heading, "[Captured for future planning]", a Scope paragraph, "Requirements: TBD", "Plans: 0 plans", the promote line and an empty `.gitkeep` folder.
  - Its technical claims match the code. `NightfallSlot` (`RunCampPolicy.cs:409-414`) turns any civilian outside the interior at night to `Retreating` toward `Home`. A hunter is a civilian, because `IsCivilian` is false only for roles with `defend` work. `InRange` is measured from the live `CampBorders`, so a border that falls back does shrink the hunting range.
  - The scope states the recovery only as a suggestion that needs a test.
- **The REQUIREMENTS counts are right.** The traceability table has 80 Complete and 56 Pending of 136. The checkbox list has 80 `[x]` and 56 `[ ]`.
  - The NPC-01, NPC-02 and NPC-06 evidence matches 07-VERIFICATION:395, 396 and 400 word for word.
  - The 07-07 and 07-10 attributions match its open item 3.
- **D-45 and D-46 do not rewrite D-27 or D-36.** Both originals are byte-identical. Each gets one indented italic sub-bullet, as D-44's note did.
  - D-45's history is right: 07-REVIEW.md:1307 (lane E question 3) moved the variants to owner 10. 07-28-PLAN (`:30`, `:98`, `:281`) planned owner 11.
  - D-46 restates 07-VERIFICATION open item 2 faithfully.
- **Most of the 07-VALIDATION figures are backed by evidence.**
  - The verification score (5/5, 22/22, 168/168) is the 07-VERIFICATION front matter.
  - The baseline `d9838c4d` 4/4 is in 07-01-SUMMARY:125.
  - Run 13's 187/196, owner-7 32/32 and 820 Tier 1 tests are in the evidence record.
  - The Run 13 report exists. It shows `basic.headless`, `phase06.headless.inventory`, the four `asset-pipeline.text.*`/`content.census` rows and `verification.engine` as `pass`, so the "green" definition holds for the classes and rows the task map names.
  - Every Phase 7 requirement has a passing required catalog row, including NPC-04, NPC-05 and BUILD-04, whose 07-VERIFICATION rows cite edges only. The "Nyquist" sentence is therefore supported.
  - `78ddf42` ("plan check passed") and `e2171e9` exist with the messages cited.
- **The record notes are honest.** 07-RENDERED-EVIDENCE's Run 13 notes keep the historical owner-10 wording and add a dated note. 07-VERIFICATION's close-out says plainly that its fingerprint is stale.

## Warnings

### repair43R-WR-01: 07-SCENARIOS still says "Phase 10 owns them", and the close-out says 07-SCENARIOS now agrees (P2)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md:124`.
- `.planning/phases/07-camp-economy-and-development/07-VERIFICATION.md:532`.

**Issue.**
- The edited paragraph now opens "planned owner-11 rows (07-CONTEXT D-27 and D-45: four-player testing is Phase 11)".
- It still ends with the unedited 07-29 sentence: "Phase 10 owns them (D-27; 07-28 had planned them for owner 11)."
- The same paragraph therefore names two owners. The closing sentence is the one that states ownership outright, and it is now wrong.
- The 07-VERIFICATION close-out item 1 then claims: "The 07-29, 07-31 and 07-32 summaries, 07-SCENARIOS and 07-RENDERED-EVIDENCE now agree." For 07-SCENARIOS that is false.

**Fix.** Replace the last sentence of 07-SCENARIOS:124 with "Phase 11 owns them (D-45 of 2026-12-07, correcting D-27's Phase 10; 07-28 planned them for owner 11, and 07-29 round 1 had moved them to owner 10)." The close-out claim then becomes true as written.

### repair43R-WR-02: A bare "D-46" in Phase 7 records now names two decisions, and the edited Phase 11 row says D-46 goes to Phase 11 (P2)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-VALIDATION.md:443`: "… `asset-pipeline.runner.prelaunch-source` and the eight deferred recipe rows (D-46) | Phase 11". Line 440, three rows above, reads "(07-CONTEXT D-46) | ROADMAP backlog 999.5".
- `.planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md:1011`: "Phase 11 the four-player LAN, admission and timing, D-46 and the eight recipe rows". This is the line right after the edited :1010.
- The same pre-existing bare form appears at `07-VALIDATION.md:432` ("expected-blocked, D-46"), `07-RENDERED-EVIDENCE.md:37-38` and `07-VERIFICATION.md:347` ("D-43/D-46").

**Issue.**
- In these places "D-46" means **05-CONTEXT** D-46: the Phase 4 review-bound gates go to Phase 11 under TEST-12. 06-CONTEXT also has its own D-46, the HUD load display.
- Until c4900c8, 07-CONTEXT had no D-46, so the bare form was ambiguous only across phases.
- c4900c8 creates 07-CONTEXT D-46, which assigns the D-36 gap to backlog 999.5. In a Phase 7 document, the default reading of a bare D-NN is 07-CONTEXT.
- So the edited 07-VALIDATION row, and 07-31-SUMMARY:1011, now say that the idle-specialist decision belongs to Phase 11. That contradicts D-46 itself, the line-440 row and ROADMAP 999.5.
- The diff rewrote the :443 row and added the :440 row without qualifying the old reference.
- The neighbouring "D-43/D-46" has the same problem. 07-CONTEXT D-43 (inspection-hub memory) is unrelated to 05-CONTEXT D-43 (evidence policy).

**Fix.** Qualify the cross-phase references:
- "(05-CONTEXT D-46)" at 07-VALIDATION:432 and :443, and at 07-31-SUMMARY:1011;
- "05-CONTEXT D-43/D-46" at 07-RENDERED-EVIDENCE:38 and 07-VERIFICATION:347;
- "Phase 5 D-46" is already used at 07-RENDERED-EVIDENCE:37 and can stay.

### repair43R-WR-03: 07-VALIDATION marks the four-peer task rows "green" although their four-peer scope was dropped and handed to Phase 11 (P2)

**File:**
- `.planning/phases/07-camp-economy-and-development/07-VALIDATION.md:273`: 07-27-T4 "Four-peer headless LAN rows (races, orders, spectator) …" | `green`.
- `:280`: 07-32-T3 "Guest convergence with three guests (B-18), four-participant races (E164, AC-07), per-frame cost (C-10) …" | `green`.
- `:25`: "Only the statuses, the `phase07.headless.lan` roles and the sign-off are updated."

**Issue.**
- These two task titles describe exactly the work that D-27 cut to a host and one guest and that D-45 hands to Phase 11 (ROADMAP criterion 10).
- In each case, the green row is the only status attached to that title.
- The "green" definition at :170 ("the plan closed with its focused verification passing … and Run 13 passed the same classes and rows") is literally met. But the classes now prove the two-peer form: `Convergence_OneGuest_MatchesHostProjection` and `Phase07_E164_TwoParticipantRacesCommitOnce` (07-32-SUMMARY deviation 1), and the K-21 two-peer rows.
- 07-VALIDATION updated the `phase07.headless.lan` run-group row (:390) to say so, but not these task rows. A reader of the task map is told that the three-guest convergence, the four-participant races and the four-peer LAN rows are green in Phase 7.
- That claims more than the evidence shows, which is what this round asked about.

**Fix.** Set both statuses to `green (two-peer form, D-27; four-peer form handed to Phase 11, D-45)`, or add one sentence after the :170 definition naming 07-27-T4 and 07-32-T3 as green in their D-27 two-peer form only.

## Info

### repair43R-IN-01: 07-VALIDATION's updated status paragraph still says the baseline "has not been run yet" (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-VALIDATION.md:17`, and the "Baseline" bullet at :19.

**Issue.** The paragraph was rewritten to "Status: validated", but it keeps the planning-time clause "it has not been run yet" about the 07-01 Step 0 `--pr` baseline. The new bullet two lines below says that baseline ran (`d9838c4d`, 4/4).

**Fix.** Delete ", it has not been run yet", or change it to "; it ran as `d9838c4d` (4/4)".

### repair43R-IN-02: 07-REVIEW.md's K-25 disposition still names Phase 10 and a heading that no longer exists (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-REVIEW.md:347` (K-25: "Later owner | Phase 10 (07-CONTEXT.md D-27; 07-32-SUMMARY.md "Phase 10 hand-offs")").

**Issue.**
- c4900c8 renames 07-32-SUMMARY's section to "Phase 11 hand-offs" and moves K-25's two E164 items (the pickup race and the wall destruction) to Phase 11 under D-45. Phase 11 criterion 10 now names both items.
- The disposition ledger is the record a later owner searches for "later owner" rows. It still sends them to Phase 10 and cites a heading that is gone.
- 07-REVIEW.md is outside this range, and the close-out does not claim it agrees, so this is a consistency gap, not a false claim.
- The other unannotated "Phase 10" mentions are historical round-1 records: 07-REVIEW.md:1307/1313, 07-29-SUMMARY.md:138 and 07-VERIFICATION.md:291/428/479/494-495, whose verdict the close-out keeps on purpose. I accept those.

**Fix.** Append to K-25's disposition: "Phase 11 since 07-CONTEXT D-45 (2026-12-07); 07-32-SUMMARY "Phase 11 hand-offs"; ROADMAP Phase 11 criterion 10." Use the dated-note style used elsewhere.

### repair43R-IN-03: STATE.md was refreshed but still gives phase verification as the next action (P3)

**File:** `.planning/STATE.md:7-8` (`current_plan … phase verification next`, `status: ready_for_verification`, `stopped_at … phase verification next`) and `:39` ("next action: phase 7 verification").

**Issue.**
- 07-VERIFICATION passed at b51ac9b, before this range. This range closes its open items, records D-45 and D-46 in STATE's decisions (:346-347) and rewrites `last_updated` and `state_head`.
- The position fields were not touched and still point to a step that is done. The real next step, 07-31 Task 4 steps 2 to 7, is named only in 07-VALIDATION and the 07-31 SUMMARY.
- This is pre-existing since b51ac9b. 07-VERIFICATION says the orchestrator owns the STATE update.

**Fix.** When the orchestrator next writes STATE, set the position to "verification passed (b51ac9b); open items closed (D-45, D-46, NPC records); next: 07-31 Task 4 steps 2–7 (local `--pr`, hosted checks, ready transition, cleanup)".

## Notes that are not findings

- The 07-VERIFICATION deferred entry (:290-291) now has `addressed_in` Phase 11, while its `evidence` still argues from Phase 10 criterion 3. It is marked "At verification … resolved by D-45, see Close-out", so it reads as history.
- 07-RENDERED-EVIDENCE:94 ("Phase 10 8 (the three Phase 7 four-player variants, owner 11 since D-45, …)") is a Run 13 catalog figure with a dated qualifier. It is correct as labelled.
- Criterion 10 and 07-32 both say "B-18 … with three guests: two requesting guests, one non-requesting guest and one guest away from the main building". That is four roles for three guests, unless one guest is both non-requesting and away. The wording is inherited from 07-32-SUMMARY and the 07-32-PLAN truth, and it is not new here.
- STATE.md's decision line for D-45 (:346) lists the variants, B-18, E164 and C-10 but not the bystander halves. It is a one-line summary that points to the full list.
- The 999.5 title ("… back home") presumes an outcome that its own step (1) leaves for the creator. It is harmless, because the scope says to decide first.

## Checks actually run (at c4900c8, clean tree)

- `git status --short`: empty at the start. At the end it showed ` M 07-VERIFICATION.md`, written by another agent; this review edited no tracked file.
- `node --test src/godot-game/tools/game-tests/catalog.test.cjs`: 34/34 pass.
- `node src/godot-game/tools/game-tests/check.cjs --list` (exit 0). From its JSON: 351 cases, owner/status counts, the owners of the three variants, and the required rows per requirement for NPC-04, NPC-05, BUILD-04, ECON-05 and NPC-03.
- A read of `git show 28581bb:src/godot-game/tools/game-tests/catalog.json` (scratchpad copy) for the old owners and rationales.
- A read of `.local/runs/game-tests/4bdc0420-…/summary.json` for the row statuses cited by the 07-VALIDATION task map.
- A count of the traceability rows and checkboxes in REQUIREMENTS.md.
- `required-cases.json` kinds for the four changed sources, and the `outside-validator` handling in `ac08-bindings.cjs`.
- No build, no game window, no run, and no tracked-file edit.

## Evidence limits

- I did not run the 07-31 inline checks (`FINAL_ACCEPTED`, `ALLOWANCES_OK`, `RECONCILED`), `ac08-bindings --check` or `edge-check.cjs 7`, because they are outside this round's permitted commands. Their invariance under the owner change is shown by reading the check text, not by running it.
- 07-VALIDATION's "and again on 2026-12-07" `edge-check.cjs 7` result has no record that I could find. It is plausible, because no C# file changed after the verified revision.
- I cannot verify the creator's wording of D-45 and D-46 beyond the orchestrator's brief, and they match it.
- No merge is authorized.

---

_Reviewed: 2026-12-07T03:33:50Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

### Repair round 43 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 3, info 3, total 6, necessity 0, matching its `repair43R-WR-01` to `repair43R-WR-03` and `repair43R-IN-01` to `repair43R-IN-03` headings. The body above is verbatim.
- Reviewed revision c4900c8e06f9a8291beca6ecbc2e236604bb28e5, base 28581bbba00a00cb2d9523e207cb5be5d411d314, 16 files.
- No earlier finding was under adjudication: repair-42 had closed the previous cycle clean.
- The reviewer's five notes are not findings and need no change: the deferred entry and the "Phase 10 8" catalog figure are dated history, the B-18 role wording is inherited from 07-32, the STATE decision line points to the full list, and 999.5 says to decide first.
- The reviewer saw `07-VERIFICATION.md` modified in the working tree at the end of its review; that was the concurrent re-verification, committed as 50ca1d1, not an edit by the review.
- All six findings are fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in records round 31 (25f43c0), records only; no source file changed. The same commit also fixed the re-verifier's 07-SCENARIOS and 07-VALIDATION warnings and rebound the 07-VERIFICATION `covered_digest` with `gsd-tools query verification.fingerprint` (verdict unchanged, `verification.status` passed). A fresh round (repair-44) adjudicated them; the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair43R-WR-01 | P2 | Fixed | .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md | 25f43c0 | none (records only). 07-SCENARIOS :124 ends "Phase 11 owns them (D-45 of 2026-12-07, correcting D-27's Phase 10; 07-28 planned them for owner 11, and 07-29 round 1 had moved them to owner 10)"; :58 and :185 also name Phase 11, so the 07-VERIFICATION close-out claim holds | repair-44 |
| repair43R-WR-02 | P2 | Fixed | .planning/phases/07-camp-economy-and-development/07-VALIDATION.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-VERIFICATION.md, .planning/STATE.md | 25f43c0 | none (records only). The cross-phase references read "(05-CONTEXT D-46)" at 07-VALIDATION :432 and :443 and 07-31-SUMMARY :1011, and "05-CONTEXT D-43/D-46" at 07-RENDERED-EVIDENCE :38 and 07-VERIFICATION Gate 2; the two Phase 6 lines of STATE are qualified too | repair-44 |
| repair43R-WR-03 | P2 | Fixed | .planning/phases/07-camp-economy-and-development/07-VALIDATION.md | 25f43c0 | none (records only). 07-27-T4 and 07-32-T3 read green in the two-peer form only (D-27), with the four-peer parts handed to Phase 11 (D-45); the :170 status definition states the same limit | repair-44 |
| repair43R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-VALIDATION.md | 25f43c0 | none (records only). The status paragraph says the baseline "ran as `d9838c4d` (4/4)" | repair-44 |
| repair43R-IN-02 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-REVIEW.md | 25f43c0 | none (records only). K-25 keeps its disposition and gains a dated correction to Phase 11 (D-45, 07-32-SUMMARY "Phase 11 hand-offs", ROADMAP Phase 11 criterion 10) | repair-44 |
| repair43R-IN-03 | P3 | Fixed | .planning/STATE.md | 25f43c0 | none (records only). The STATE position says verification passed at b51ac9b and was re-verified at 50ca1d1, the open items are closed, and 07-31 Task 4 steps 2 to 7 are next | repair-44 |

### Repair round 44 request

- Previous revision: c4900c8e06f9a8291beca6ecbc2e236604bb28e5 (repair-43). Scope: 8 paths, one lane R (.planning/STATE.md, .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md, .planning/phases/07-camp-economy-and-development/07-32-SUMMARY.md, .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md, .planning/phases/07-camp-economy-and-development/07-REVIEW.md, .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md, .planning/phases/07-camp-economy-and-development/07-VALIDATION.md, .planning/phases/07-camp-economy-and-development/07-VERIFICATION.md), with repair-43 R.md and 05-CONTEXT as required reading.
- Records: 50ca1d1 (the re-verification at c4900c8, passed) and 25f43c0 (records round 31). No source file changed, so no rebind.
- Checks at 25f43c0: `gsd-tools query verification.status` passed with the regenerated `covered_digest`; `edge-check.cjs 7` exit 0, expected 168 (at 50ca1d1, no source change since). No build and no game window.
- Findings under adjudication (lane R): repair43R-WR-01, repair43R-WR-02, repair43R-WR-03, repair43R-IN-01, repair43R-IN-02, repair43R-IN-03.
- Request file: .local/temp/phase07-review/repair-44/request.json (ignored), revision 25f43c0cb1cab4aa332f7909aaf6541d6c7b663b, depth standard.

## 07-31 repair round 44 review

**Status: reviewed (2026-12-07), `issues_found`; the finding is fixed in the records (7265789). No further review round adjudicated that fix (merge record below).** A fresh gsd-code-reviewer subagent (claude-opus-5-5, lane R), spawned by the orchestrator, adjudicated the repair-43 fixes and the re-verification as `git diff c4900c8 25f43c0` over 8 paths at standard depth. It resolved all six repair-43 findings, confirmed the 07-VERIFICATION rebind, and raised one info item (repair44R-IN-01, P3), disposed below.

### Repair round 44, lane R (8 files, reviewer gsd-code-reviewer, model claude-opus-5-5)

Merged verbatim from `.local/temp/phase07-review/repair-44/R.md` (ignored). The reviewer front matter is kept in the fenced block, and the body follows unchanged.

```yaml
phase: 07-camp-economy-and-development
round: repair-44
lane: R
reviewer: gsd-code-reviewer (AI, lane R)
reviewed: 2026-12-07T04:05:00Z
depth: standard
revision: 25f43c0cb1cab4aa332f7909aaf6541d6c7b663b
base_revision: c4900c8e06f9a8291beca6ecbc2e236604bb28e5
files_reviewed: 8
files_reviewed_list:
  - .planning/STATE.md
  - .planning/phases/07-camp-economy-and-development/07-31-SUMMARY.md
  - .planning/phases/07-camp-economy-and-development/07-32-SUMMARY.md
  - .planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md
  - .planning/phases/07-camp-economy-and-development/07-REVIEW.md
  - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
  - .planning/phases/07-camp-economy-and-development/07-VALIDATION.md
  - .planning/phases/07-camp-economy-and-development/07-VERIFICATION.md
findings:
  critical: 0
  warning: 0
  info: 1
  total: 1
  necessity: 0
status: issues_found
```

# Phase 7 repair round 44, lane R: review of the re-verification and the repair-43 record fixes

**Scope.** This review covers `git diff c4900c8 25f43c0` over the eight lane-R paths. The range has two commits:
- 50ca1d1: the re-verification of 07-VERIFICATION at `c4900c8`.
- 25f43c0 (records round 31): record-only fixes for repair43R-WR-01 to -IN-03 and the re-verifier's 07-SCENARIOS and 07-VALIDATION warnings, plus the rebind of 07-VERIFICATION.

No source file is in the range (`git diff --stat c4900c8 25f43c0` lists only the eight planning files). No game window was opened, nothing was built and no tracked file was edited. The tree was clean at the start and at the end.

## Adjudication of the repair43R findings

| ID | Verdict | Evidence at 25f43c0 |
| --- | --- | --- |
| repair43R-WR-01 | Fixed | 07-SCENARIOS:124 now ends "Phase 11 owns them (D-45 of 2026-12-07, correcting D-27's Phase 10; 07-28 planned them for owner 11, and 07-29 round 1 had moved them to owner 10)". The re-verifier's other two passages are also fixed: :58 ("Phase 11 hand-offs … correcting D-27's Phase 10; ROADMAP Phase 11 criterion 10") and :185 ("the four-player rendered forms to Phase 11 (07-CONTEXT D-45 …)"). No four-player "Phase 10" ownership claim is left in 07-SCENARIOS; the remaining "Phase 10" at :185 is the D-20 release rows, which is correct. |
| repair43R-WR-02 | Fixed | All five places are qualified: 07-VALIDATION:432 and :443 "(05-CONTEXT D-46)", 07-31-SUMMARY:1011 "the 05-CONTEXT D-46 gates", 07-RENDERED-EVIDENCE:38 and 07-VERIFICATION Gate 2 (now :410) "05-CONTEXT D-43/D-46". 05-CONTEXT:124 (D-43, Phase 11 restores strict provenance) and :127 (D-46, Phase 4 gates to Phase 11 under TEST-12) support both qualifiers. The remaining bare 07-CONTEXT-sense uses (07-VERIFICATION :463, :497, :506, :591, :623; STATE :9, :39, :347) do mean 07-CONTEXT D-46. The bare cross-phase forms left in 07-31-PLAN, 07-03-PLAN, 07-RESEARCH and 07-REVIEWS predate 07-CONTEXT D-46 and are outside the lane. |
| repair43R-WR-03 | Fixed | 07-VALIDATION :273 and :280 now read `green (two-peer form, D-27; four-peer form handed to Phase 11, D-45)` and `green (two-peer form, D-27: one guest and two-participant races; three-guest B-18, four-participant E164 and four-peer C-10 handed to Phase 11, D-45)`. The :170 definition adds the same limit in prose. Both match 07-32-SUMMARY "Phase 11 hand-offs" (:222-228) and ROADMAP Phase 11 criterion 10 (:657-663). |
| repair43R-IN-01 | Fixed | 07-VALIDATION:17 now says "it ran as `d9838c4d` (4/4)", which agrees with the Baseline bullet at :19. |
| repair43R-IN-02 | Fixed | 07-REVIEW K-25 keeps the original disposition and appends a dated correction: Phase 11 since D-45, 07-32-SUMMARY "Phase 11 hand-offs" (heading at 07-32-SUMMARY:222), ROADMAP Phase 11 criterion 10 (which names the pickup race and the wall destruction). |
| repair43R-IN-03 | Fixed | STATE `current_plan`, `stopped_at`, "Current Plan" and the Status paragraph now say verification passed at `b51ac9b` and was re-verified at `50ca1d1`, the open items are closed, and the next action is 07-31 Task 4 steps 2 to 7. Both commits exist with those subjects. |

The re-verifier's remaining warnings (07-VERIFICATION anti-patterns and open item 6) are also addressed in the records: 07-SCENARIOS :58/:124/:185, 07-VALIDATION :17 and the two task rows, and the optional 07-32-SUMMARY J-05 (:64) and J-16 (:75), which now point to "the 07-29 hand-off table and 'Phase 11 hand-offs' below". Both sections exist (07-32-SUMMARY:209 and :222).

## Rebind of 07-VERIFICATION

- `gsd-tools query verification.status .planning/phases/07-camp-economy-and-development` returns `"status": "passed"`.
- I recomputed `gsd-tools query verification.fingerprint` over the 278 `covered_files` paths at 25f43c0. It gives `v4:sha256:8d0dcee2dddb7596dbd67eff65c24eeea5553be1c498233312892d7a1fc183cd`, the value in the front matter.
- `git diff 50ca1d1 25f43c0 -- 07-VERIFICATION.md` changes exactly three things: the `covered_digest` line, the added rebind note (:319), and the "05-CONTEXT D-43/D-46" qualifier in Gate 2. `status: passed`, the `score` line, `covered_files`, `re_verification` and `deferred` are byte-identical, and so is every verdict, table row and open item. The verdict, score and findings are unchanged, as the note says.
- The note's claim that only two covered files changed is right. Of the eight files in 25f43c0, only 07-31-SUMMARY and 07-32-SUMMARY are in `covered_files`, which lists PLAN and SUMMARY files and no other planning records.

## What holds in 50ca1d1 (the re-verification)

- "`git diff b51ac9b..c4900c8` touches 17 files. Seven are in `covered_files`" is exact. The ten others listed match `git diff --name-only`.
- The D-45 and D-46 rows, the new `deferred` entries and the closed open items 1 to 3 agree with ROADMAP Phase 11 criterion 10, backlog 999.5 and REQUIREMENTS. repair-43 checked those.
- The re-verifier's open item 6 and its anti-pattern warnings correctly described `c4900c8`. They are now fixed in the records, and the rebind note says the report still describes `c4900c8`. That is historical, not a finding.
- The 07-VALIDATION sign-off now names `c4900c8` and `50ca1d1` for the edge census. I re-ran `node src/godot-game/tools/game-tests/edge-check.cjs 7` at 25f43c0 (no source change since `50ca1d1`). It exits 0 with `"expected": 168`, 168 methods and no `EDGE_`, which agrees with the claim.

## Info

### repair44R-IN-01: 07-VALIDATION says only three parts below the summary were updated, but more were (P3)

**File:** `.planning/phases/07-camp-economy-and-development/07-VALIDATION.md:25`. The line reads: "The sections below keep the planning text of 2026-12-01. Only the statuses, the `phase07.headless.lan` roles and the sign-off are updated."

**Issue.**
- c4900c8 also rewrote other sections below that line: the Wave 0 paragraph ("It is true since …"), the D-24 run-group paragraph, and the Later Owners table, which gained the 999.5 row and the D-45 Phase 11 wording.
- 25f43c0 then edited two more places: the status-definition paragraph at :170, with its new two-peer note, and Known Pre-Existing Failures at :432 ("05-CONTEXT D-46").
- So a reader who trusts :25 would take the Later Owners table and the pre-existing-failures paragraph as 2026-12-01 planning text, when they hold 2026-12-07 decisions.
- No credit or owner is wrong. Only the description of what was edited is wrong.

**Fix.** Change the sentence to: "Only the statuses and their definition, the Wave 0 note, the run-group roles, the Later Owners table, the 05-CONTEXT D-46 qualifier and the sign-off are updated (2026-12-07)." Or drop the "Only …" sentence.

## Notes that are not findings

- STATE keeps `status: ready_for_verification` and "Phase: 07 … — EXECUTING". In this repository the GSD `status` field changes only at the phase merge; Phases 5 and 6 changed it only in their merge commits. The position text now gives the true next step. `last_updated` (03:24:16Z) and `state_head` (`f3ff723`) were not refreshed by the hand edit. These are tool-owned fields.
- 07-VERIFICATION's rebind note says "the round changed only record wording in two covered summaries". It does not list the round's edits to non-covered records (07-SCENARIOS, 07-VALIDATION, 07-REVIEW, 07-RENDERED-EVIDENCE, STATE) or to its own Gate 2 qualifier. The "covered" qualifier makes the sentence true, and the Gate 2 edit changes no finding.
- 07-REVIEW K-25's source column (07-32-SUMMARY :64, :75, :218, :219) uses the line numbers recorded at the time. The hand-off rows are now at :224-228. This is historical text.
- 07-RENDERED-EVIDENCE:94 and :142 ("Phase 10 8") are Run 13 catalog figures, and repair-43 accepted them as labelled.

## Checks actually run (at 25f43c0)

- `git status --short`: empty at the start and at the end.
- `git log --oneline c4900c8..25f43c0`, `git diff --stat`, and full diffs of every lane file, split by commit (c4900c8→50ca1d1 and 50ca1d1→25f43c0).
- `git diff --name-only b51ac9b c4900c8`: 17 files.
- `node .claude/gsd-core/bin/gsd-tools.cjs query verification.status <phase dir>`: `passed`.
- `node .claude/gsd-core/bin/gsd-tools.cjs query verification.fingerprint <phase dir> <278 covered files>`: `v4:sha256:8d0dcee2…183cd`, which matches.
- `node src/godot-game/tools/game-tests/edge-check.cjs 7`: exit 0, expected 168, 168 methods, no `EDGE_`. The output went to the session scratchpad; the tool writes no file.
- Greps over the lane files for "Phase 10" and every unqualified `D-46`. I read 05-CONTEXT D-43/D-46, 06-CONTEXT D-43/D-46, 07-32-SUMMARY's sections and ROADMAP Phase 11 criterion 10.
- `git log -G '^status: ' -- .planning/STATE.md` for the status-field convention.
- No build, no game window, no run, no tracked-file edit.

## Evidence limits

- The hosted CI result on `c4900c8` (run 47742685526, open item 7 in 07-VERIFICATION) was not checked. It, or a hosted run on the final SHA, must be green before the ready transition (07-31 Task 4).
- I did not re-run `check.cjs --list`, the binding `--check` modes or the 07-31 inline checks. No source or catalog file changed in this range, so their c4900c8 results carry over.
- No merge is authorized.

---

_Reviewed: 2026-12-07T04:05:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

### Repair round 44 merge record and dispositions

- Lane R's file carries reviewer front matter: `status: issues_found`, findings critical 0, warning 0, info 1, total 1, necessity 0, matching its `repair44R-IN-01` heading. The body above is verbatim.
- Reviewed revision 25f43c0cb1cab4aa332f7909aaf6541d6c7b663b, base c4900c8e06f9a8291beca6ecbc2e236604bb28e5, 8 files, depth standard (records only).
- Adjudication copied into the repair round 43 table: repair43R-WR-01 to WR-03 and repair43R-IN-01 to IN-03 read "Accepted in round" repair-44.
- The reviewer's four notes are not findings and need no change: the STATE `status` field changes only at the phase merge, the rebind note's "covered" qualifier makes it true, the K-25 line numbers and the "Phase 10 8" figures are dated history.
- The reviewer's evidence limit on hosted CI is settled for c4900c8 and 25f43c0: "Basic game checks" runs 47742685526 (c4900c8) and 47744319727 (25f43c0) concluded `success`. The hosted runs on the final tested SHA are in 07-RENDERED-EVIDENCE "Pull request readiness".
- The finding is fixed by the 07-31 executor (an AI agent, claude-opus-5-5) in 7265789, one sentence of 07-VALIDATION.md, records only. By orchestrator direction no repair-45 round reviewed that fix. Its acceptance is therefore not recorded here, and the executor wrote no acceptance of its own.

| ID | P | Disposition | Files | Commit | Test | Accepted in round |
| --- | --- | --- | --- | --- | --- | --- |
| repair44R-IN-01 | P3 | Fixed | .planning/phases/07-camp-economy-and-development/07-VALIDATION.md | 7265789 | none (records only). 07-VALIDATION :25 now says the sections below keep the planning text of 2026-12-01 "with these later updates": the task statuses and their status definition, the `phase07.headless.lan` roles, the Wave 0 paragraph, the D-24 run-group paragraph, the Later Owners table, Known Pre-Existing Failures and the sign-off | none (no later round; orchestrator direction) |

### Merge record of repair-43 and repair-44

- The two reviews cover the whole close-out: `git diff 28581bb 25f43c0`. The only commit after 25f43c0 before this merge is 7265789 (one records sentence, repair44R-IN-01). So no source change after Run 13's revision 8910d73 is unreviewed: the four non-planning files of f3ff723 were reviewed in repair-43, and `git diff --name-only 8910d73 HEAD` without `.planning/` lists exactly those four.
- Every repair-round finding from repair1R-IN-01 to repair43R-IN-03 reads "Accepted in round"; repair44R-IN-01 is fixed without a later round. The two backlog dispositions (repair21R-IN-01, repair22R-IN-01) stay accepted as latent backlog 999.3 items under D-41, and the `SpansSizeLimit` doc comment of repair40R-IN-04 stays with backlog 999.4 under D-44.
- Front matter: `rounds` 47 → 49 and `repair_rounds` 42 → 44; `findings_repair_rounds` P1 1, P2 14, P3 70, total 85, open 0 (repair-43: three P2 and three P3; repair-44: one P3). `files_reviewed` stays 205, because the four source paths of repair-43 were already listed. `revision`, `repair_range` and `repair_reviewed` stay at the clean repair-42 closure (bb626d4, 2026-12-06), because repair-44 did not close clean and no later round ran.
- `.local/temp/phase07-review.json` (ignored) names the final tested revision of 07-31 Task 4 (the SHA on which local `check.cjs --pr` and both hosted jobs ran), with `reviewedSource` 25f43c0 and the repair rounds repair-1 to repair-44; see 07-RENDERED-EVIDENCE "Pull request readiness".
