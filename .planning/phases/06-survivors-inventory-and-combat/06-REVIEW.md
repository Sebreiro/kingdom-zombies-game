---
phase: 06-survivors-inventory-and-combat
reviewed: 2026-11-28T03:25:28Z
depth: deep
revision: f0890cab1a02f80371a8dc52a8fc67fbb0ce8fe6
base_revision: a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d
files_reviewed: 78
files_reviewed_list:
  - docs/code/engine-generated-spans.json
  - docs/code/generated-callsite-adaptations.json
  - docs/content/fields.md
  - docs/workflow/foundation-checks.md
  - src/godot-game/core/CharacterPresentation.cs
  - src/godot-game/core/KingdomZombies.Core.csproj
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
  - src/godot-game/game/foundation/FoundationCoordinator.GuestPublication.cs
  - src/godot-game/game/foundation/FoundationCoordinator.RunWire.cs
  - src/godot-game/game/foundation/FoundationCoordinator.cs
  - src/godot-game/game/foundation/FoundationDiagnostics.cs
  - src/godot-game/game/foundation/FoundationDrawObserver.cs
  - src/godot-game/game/foundation/FoundationHud.Live.cs
  - src/godot-game/game/foundation/FoundationInventoryGrid.cs
  - src/godot-game/game/foundation/FoundationInventoryInteraction.cs
  - src/godot-game/game/foundation/FoundationInventoryWorkspace.External.cs
  - src/godot-game/game/foundation/FoundationInventoryWorkspace.Input.cs
  - src/godot-game/game/foundation/FoundationInventoryWorkspace.Layout.cs
  - src/godot-game/game/foundation/FoundationInventoryWorkspace.cs
  - src/godot-game/game/foundation/FoundationRoot.cs
  - src/godot-game/tests/scenarios/phase06-drivers.test.cjs
  - src/godot-game/tests/scenarios/phase06-headless.cjs
  - src/godot-game/tests/scenarios/phase06-inspection.cjs
  - src/godot-game/tests/scenarios/phase06-lan.cjs
  - src/godot-game/tests/scenarios/phase06-packaged.cjs
  - src/godot-game/tests/scenarios/phase06-rendered.cjs
  - src/godot-game/tests/scenarios/phase06-solo.cjs
  - src/godot-game/tests/verification/CharacterBowTests.cs
  - src/godot-game/tests/verification/CharacterPresentationTests.cs
  - src/godot-game/tests/verification/ConsumerCompilation.cs
  - src/godot-game/tests/verification/CurrentReplayTests.cs
  - src/godot-game/tests/verification/EngineAccessPolicy.cs
  - src/godot-game/tests/verification/EngineGeneratedTests.cs
  - src/godot-game/tests/verification/ExemptionTests.cs
  - src/godot-game/tests/verification/ExemptionValidator.cs
  - src/godot-game/tests/verification/FoundationLanInputTests.cs
  - src/godot-game/tests/verification/FoundationLanLifecycleTests.cs
  - src/godot-game/tests/verification/FoundationLanPermissionTests.cs
  - src/godot-game/tests/verification/FoundationLinkedSources.cs
  - src/godot-game/tests/verification/FoundationPermissionTests.cs
  - src/godot-game/tests/verification/Phase06BowTests.cs
  - src/godot-game/tests/verification/Phase06ExternalInteractionTests.cs
  - src/godot-game/tests/verification/Phase06FixtureTests.cs
  - src/godot-game/tests/verification/Phase06InventoryInteractionTests.cs
  - src/godot-game/tests/verification/Phase06PopulationTests.cs
  - src/godot-game/tests/verification/Phase06PublicationTests.cs
  - src/godot-game/tests/verification/Phase06SnapshotTests.cs
  - src/godot-game/tests/verification/Phase06StashTests.cs
  - src/godot-game/tests/verification/Phase06UiStateTests.cs
  - src/godot-game/tests/verification/RestoreMutationProof.cs
  - src/godot-game/tools/README.md
  - src/godot-game/tools/asset-pipeline/cases/census.cjs
  - src/godot-game/tools/asset-pipeline/cases/runner.cjs
  - src/godot-game/tools/asset-pipeline/content.cjs
  - src/godot-game/tools/asset-pipeline/required-cases.json
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tools/game-tests/runner.test.cjs
  - src/godot-game/tools/game-tests/scenario-group.cjs
  - src/godot-game/tools/game-tests/suites.cjs
  - src/godot-game/tools/gameplay-checks/check.cjs
  - src/godot-game/tools/gameplay-checks/rendered.cjs
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/gameplay-checks/runner-fixture.cjs
  - src/godot-game/tools/lan-checks/scenarios.cjs
  - src/godot-game/tools/verification/ac08-bindings.cjs
  - src/godot-game/tools/verification/bindings.test.cjs
  - src/godot-game/tools/verification/current-replay.cjs
  - src/godot-game/tools/verification/required-cases.json
findings:
  critical: 0
  warning: 0
  info: 3
  total: 3
  necessity: 0
status: clean
rereview_files_reviewed: 29
rereview_delta: 62952c3..f0890ca
prior_review:
  reviewed: 2026-11-24T21:42:39Z
  depth: deep
  revision: 17fb851c2bfd81ba050fa094527ef21d7707690c
  initial_review_revision: d05115541a751c574b1dde3b70bc42a8a5a347fe
  base_revision: b9aaa2b951e6f5dc128a17c7d58e0d17ffe10cb6
  files_reviewed: 121
  files_reviewed_list:
    - src/godot-game/core/CharacterPresentation.cs
    - src/godot-game/core/FoundationHeldIntent.cs
    - src/godot-game/core/FoundationParticipantState.cs
    - src/godot-game/core/FoundationSession.cs
    - src/godot-game/core/KingdomZombies.Core.csproj
    - src/godot-game/core/RunCombat.cs
    - src/godot-game/core/RunCombatDefinitions.cs
    - src/godot-game/core/RunCombatFixture.cs
    - src/godot-game/core/RunDamage.cs
    - src/godot-game/core/RunDeathAndLoot.cs
    - src/godot-game/core/RunDefinitions.cs
    - src/godot-game/core/RunExternalAccess.cs
    - src/godot-game/core/RunFood.cs
    - src/godot-game/core/RunInventory.cs
    - src/godot-game/core/RunInventoryRules.cs
    - src/godot-game/core/RunItemActions.cs
    - src/godot-game/core/RunItemTransfer.cs
    - src/godot-game/core/RunLocomotion.cs
    - src/godot-game/core/RunPopulation.cs
    - src/godot-game/core/RunProjectiles.cs
    - src/godot-game/core/RunProjections.Hud.cs
    - src/godot-game/core/RunProjections.cs
    - src/godot-game/core/RunQuickReferences.cs
    - src/godot-game/core/RunSavedLayout.cs
    - src/godot-game/core/RunSnapshotCodec.cs
    - src/godot-game/core/RunSnapshotDocument.cs
    - src/godot-game/core/RunStash.cs
    - src/godot-game/core/RunSuccession.cs
    - src/godot-game/core/RunVitals.cs
    - src/godot-game/core/RunWorld.cs
    - src/godot-game/core/RunWorldGeometry.cs
    - src/godot-game/game/content/pack-index.json
    - src/godot-game/game/foundation/FoundationActorArt.cs
    - src/godot-game/game/foundation/FoundationActorNode.cs
    - src/godot-game/game/foundation/FoundationAppearance.cs
    - src/godot-game/game/foundation/FoundationAppearanceAssets.cs
    - src/godot-game/game/foundation/FoundationAutomation.cs
    - src/godot-game/game/foundation/FoundationCoordinator.Admission.cs
    - src/godot-game/game/foundation/FoundationCoordinator.GuestPublication.cs
    - src/godot-game/game/foundation/FoundationCoordinator.Lifetime.cs
    - src/godot-game/game/foundation/FoundationCoordinator.RunWire.cs
    - src/godot-game/game/foundation/FoundationCoordinator.cs
    - src/godot-game/game/foundation/FoundationDiagnostics.cs
    - src/godot-game/game/foundation/FoundationDrawObserver.cs
    - src/godot-game/game/foundation/FoundationEnvelope.cs
    - src/godot-game/game/foundation/FoundationEquipmentProjection.cs
    - src/godot-game/game/foundation/FoundationHud.Live.cs
    - src/godot-game/game/foundation/FoundationHud.cs
    - src/godot-game/game/foundation/FoundationHudState.cs
    - src/godot-game/game/foundation/FoundationInput.cs
    - src/godot-game/game/foundation/FoundationInventoryArt.cs
    - src/godot-game/game/foundation/FoundationInventoryGrid.cs
    - src/godot-game/game/foundation/FoundationInventoryInteraction.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.External.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.Input.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.Layout.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.cs
    - src/godot-game/game/foundation/FoundationMenu.cs
    - src/godot-game/game/foundation/FoundationPeerBinding.cs
    - src/godot-game/game/foundation/FoundationProtocol.cs
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/game/foundation/FoundationRunFrame.cs
    - src/godot-game/game/foundation/FoundationRunReadback.cs
    - src/godot-game/game/foundation/FoundationRunView.cs
    - src/godot-game/game/foundation/FoundationSpectator.cs
    - src/godot-game/game/foundation/FoundationSpectatorPanel.cs
    - src/godot-game/game/foundation/FoundationView.cs
    - src/godot-game/game/foundation/FoundationViewInbox.cs
    - src/godot-game/game/foundation/FoundationWorldInput.cs
    - src/godot-game/game/inspection/CharacterPreview.cs
    - src/godot-game/game/inspection/CorpsePreview.cs
    - src/godot-game/tests/scenarios/phase06-headless.cjs
    - src/godot-game/tests/scenarios/phase06-inspection.cjs
    - src/godot-game/tests/scenarios/phase06-lan.cjs
    - src/godot-game/tests/scenarios/phase06-packaged.cjs
    - src/godot-game/tests/scenarios/phase06-rendered.cjs
    - src/godot-game/tests/scenarios/phase06-solo.cjs
    - src/godot-game/tests/verification/BuildFixture.cs
    - src/godot-game/tests/verification/ContentNativePermissionTests.cs
    - src/godot-game/tests/verification/EngineAccessPolicy.cs
    - src/godot-game/tests/verification/FoundationHarnessConnection.cs
    - src/godot-game/tests/verification/FoundationLanAuthorityTests.cs
    - src/godot-game/tests/verification/FoundationLanInputTests.cs
    - src/godot-game/tests/verification/FoundationLanLifecycleTests.cs
    - src/godot-game/tests/verification/FoundationLanOrderingTests.cs
    - src/godot-game/tests/verification/FoundationLanPermissionTests.cs
    - src/godot-game/tests/verification/FoundationLanProtocolTests.cs
    - src/godot-game/tests/verification/FoundationLinkedSources.cs
    - src/godot-game/tests/verification/FoundationServiceSubstitutionProof.cs
    - src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj
    - src/godot-game/tests/verification/Phase06AccessTests.cs
    - src/godot-game/tests/verification/Phase06AppearanceTests.cs
    - src/godot-game/tests/verification/Phase06BowTests.cs
    - src/godot-game/tests/verification/Phase06DeathTests.cs
    - src/godot-game/tests/verification/Phase06ExternalInteractionTests.cs
    - src/godot-game/tests/verification/Phase06FixtureTests.cs
    - src/godot-game/tests/verification/Phase06InventoryInteractionTests.cs
    - src/godot-game/tests/verification/Phase06InventoryTests.cs
    - src/godot-game/tests/verification/Phase06LoadTests.cs
    - src/godot-game/tests/verification/Phase06MeleeTests.cs
    - src/godot-game/tests/verification/Phase06MovementTests.cs
    - src/godot-game/tests/verification/Phase06NestingTests.cs
    - src/godot-game/tests/verification/Phase06PopulationTests.cs
    - src/godot-game/tests/verification/Phase06PublicationTests.cs
    - src/godot-game/tests/verification/Phase06RecoveryTests.cs
    - src/godot-game/tests/verification/Phase06SnapshotTests.cs
    - src/godot-game/tests/verification/Phase06StashTests.cs
    - src/godot-game/tests/verification/Phase06SuccessionTests.cs
    - src/godot-game/tests/verification/Phase06UiStateTests.cs
    - src/godot-game/tests/verification/Phase06WorldTests.cs
    - src/godot-game/tools/asset-pipeline/content.cjs
    - src/godot-game/tools/asset-pipeline/export.cjs
    - src/godot-game/tools/asset-pipeline/scenarios.cjs
    - src/godot-game/tools/game-tests/basic.cjs
    - src/godot-game/tools/game-tests/catalog.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/tools/game-tests/headless.cjs
    - src/godot-game/tools/lan-checks/network.cjs
    - src/godot-game/tools/lan-checks/rendered.cjs
    - src/godot-game/tools/lan-checks/windows-input.ps1
  findings:
    critical: 0
    warning: 0
    info: 0
    total: 0
    necessity: 0
  status: clean
---

# Phase 06 Code Review

Latest review: see [Orchestrator acceptance (2026-11-28)](#orchestrator-acceptance-2026-11-28) at the end of this file. Its status is `clean`: the orchestrator accepted the open RR repair review findings RR-06 to RR-08 (all P3) as non-blocking for the focused attempt Run 2a. They, and two older known failures, are deferred to the next repair round before the 06-15 final run. The underlying review is [RR repair review (2026-11-28)](#rr-repair-review-2026-11-28).

**Reviewed revision** `17fb851c2bfd81ba050fa094527ef21d7707690c`

**Target revision** `b9aaa2b951e6f5dc128a17c7d58e0d17ffe10cb6` (`origin/dev`)

**Depth** Deep

**Status** Clean independent source review. The phase still requires rendered evidence.

## Final disposition

The independent reviewer cleared every original blocker and warning on the final source revision. The review covers the cumulative Phase 6 changes against `origin/dev`, with the original 121-file review inventory retained above and subsequent repair revisions listed below.

| Reviewed source | Result |
| --- | --- |
| `d051155` | Seven blockers and four warnings in the initial whole-phase review. |
| `176e1298` | The first repair kept post-impact recovery ahead of early hits and could hide every nearby target in a sufficiently crowded run. |
| `8c948bb` | Impact chronology and nearby target paging fixed. Oversized loose loot and stash-effect messages could still revoke valid recipient views. Open bag capacity needed explicit handling. |
| `5b41a04` | Bounded loose-item pages, exact stash changed-cell encoding, maximum-size escaped target IDs and explicit window capacity verified. An off-page authorized bag window still closed. |
| `8d0cc81` | A selected bag and its descendants survived page navigation and closed on real transfer. A later review reproduced a gap on an unrelated multipart inventory refresh and a focus change to the wrong bag. |
| `f642777` | Clean game code. The host retains the previous coherent view when its new capture confirms the same recipient scope. A changed token, container, target, ground placement or control epoch revokes the affected view. A delayed revoked part cannot reopen it. The workspace restores focus to the exact control path. |
| `17fb851` | Clean. The saved LAN scenario waits for the first equipment-window response and confirms paging preserves the exact owned rows and revision. This source change is confined to the scenario driver. |

The original public view, movement predicate, saved cues, native appearance selection, combat range, bow release, camera evidence, exact package crops and nearby outline findings remain closed. The inventory refresh and focus repair changed six files. The reviewer checked the host/guest publication boundary, the exact focus path and the focused native and wire receipts. The staged RED receipts reproduced both final findings. The staged GREEN `ffdd9c6d-48c4-4c59-873d-4c131f0b53b3` passed 204 pure tests and the native host-plus-three-guest case. The earlier clean asset replay `1dc1a810-ed21-4906-af64-6c8166508e73` passed all four repaired rows on `8d0cc81`, including all 180 source obligations across 19 native cohorts. Rendered outcomes belong to the phase evidence.

## Original review record

The original observations below refer to `d05115541a751c574b1dde3b70bc42a8a5a347fe`. Their closed dispositions are recorded above.

## Summary

The review compared the complete changed source and verification scope against the target revision and traced the boundaries between run authority, inventory and transport, native input and appearance, snapshots, and the verification drivers. The normal start kit, production transactions, scoped fixture, and local Windows package have supporting source or no-window evidence. The public LAN feed, passive nearby discovery, snapshot action continuity, projectile timing and test selection have concrete defects. A required rendered movement case also contains an impossible predicate.

## Narrative Findings (AI reviewer)

### Critical Issues

#### CR-01 — Oversized public state freezes guest world updates

**Severity** BLOCKER · P1

**File** `src/godot-game/game/foundation/FoundationCoordinator.cs:390-402`

A valid public world that exceeds the application byte budget is sent as a roster-only state. The public projection includes all current actors, corpses, loot anchors and arrows (`core/RunProjections.cs:48-74`). Explicit drops allocate a pile at each distinct ground position and nonempty piles remain indefinitely (`core/RunDeathAndLoot.cs:46-49,66-80,121-137`). Neither the projection nor pile lifetime limits the accumulated public state to one frame. The available starting quantities can be split and dropped into separate piles. Larger configurations accepted by the same authority make the boundary easier to reach.

The guest accepts the new roster revision, sets its world to null and skips the public control observation (`FoundationCoordinator.GuestPublication.cs:85-93`). Existing appearance keeps the last frame and stops following committed world changes (`FoundationAppearance.cs:43-59`). A fresh peer has no authored world projection, while an existing peer can see old positions, corpses, arrow sprites and equipment indefinitely. Successor presentation requires the current survivor's public pose. Reliable private status and scope revocation can still arrive, so those paths cannot supply the missing world state. The 06-09 summary records the fallback. AC-25, AC-28 and AC-33 still require a live guest world.

**Fix** Transmit byte-bounded public parts or another complete bounded world representation and install the world and matching roster coherently. Preserve the last complete public state while a newer publication is incomplete, and fence control changes independently from oversized world data. Exercise actual encoded guest state with a legal public world over the frame cap and prove both current world convergence and private isolation.

#### CR-02 — Guest nearby inventories remain stale after crossing range

**Severity** BLOCKER · P1

**File** `src/godot-game/game/foundation/FoundationCoordinator.RunWire.cs:427-444`

The host includes the `own` view only when the control epoch, selected target token or inventory identity changes, or a correction forces a refresh. The fence has no nearby-set input (`core/FoundationSession.cs:80-89`), and Nearby and Availability appear only in the own header (`core/RunProjections.cs:303-325`). After a fresh guest walks into an unselected stash, NPC or loot target's range, ordinary movement leaves all three values unchanged. The periodic status publications contain no new selection list. The production selector consumes only the cached own header and refuses to select a target absent from it (`FoundationInventoryWorkspace.External.cs:62-105`). A legal interaction can stay unavailable until an unrelated inventory action refreshes the projection. The commit path still validates range, so a stale list does not grant remote inventory mutation.

**Fix** Publish scoped nearby metadata when authoritative reachability changes, including the empty-to-nonempty and nonempty-to-empty transitions without a selection. Keep unrelated private rows independently fenced. Add a guest scenario that approaches and leaves a target before selecting anything, observing both the visible list and the permission result. AC-01, AC-15, AC-33.

#### CR-03 — A successful sprint always times out the required rendered case

**Severity** BLOCKER · P1

**File** `src/godot-game/tests/scenarios/phase06-solo.cjs:49-53`

The movement driver waits for `Movement === 'sprint'`. The sprint transition sets `MovementPose = "faster"` (`core/RunLocomotion.cs:93-101`), the public projection sends that pose unchanged (`core/RunProjections.cs:248-249`), and appearance accepts `idle`, `walk`, `faster` and `jump` (`game/foundation/FoundationEquipmentProjection.cs:91`). A healthy production sprint cannot meet the saved predicate, so its screenshot and remaining movement steps cannot pass. AC-05, AC-37.

**Fix** Match the production pose and also assert motion over an elapsed interval and a committed stamina change. Exercise the predicate against real-shaped pre-render state so an invalid pose cannot recur.

#### CR-04 — Run snapshot drops active motion and combat cue state

**Severity** BLOCKER · P2

**File** `src/godot-game/core/RunSnapshotCodec.cs:846-884`

The survivor snapshot captures jump, rest and cooldown timestamps but leaves out `MovementPose`, `MovementAt`, `StrikeAt`, `StrikeAim` and `FlinchAt` from `RunPopulation.Survivor` (lines 176–180). The public view uses those fields directly (`RunProjections.cs:239-254`). Capturing during a walk/sprint, accepted bow or melee action, or live flinch and then restoring to the same authoritative elapsed value changes what the world publishes immediately. The cooldown and arrow can survive while the associated action pose and aim disappear. AC-30 explicitly requires motion/action state continuity.

**Fix** Encode and validate the missing active state or derive equivalent values from complete saved authoritative facts. Compare pre-capture and immediate restored projections and confirm that restoring cues never repeats damage, ammo spending or other accepted actions.

#### CR-05 — Projectile hits change with elapsed-step grouping during jumps

**Severity** BLOCKER · P1

**File** `src/godot-game/core/RunProjectiles.cs:125-138`

The survivor collision code linearly interpolates between the two positions surrounding an entire authority step. Locomotion uses a parabola during jumps and can switch from air motion to ground motion within that same step (`RunLocomotion.cs:48-76`). For a step spanning a full jump, the survivor begins and ends at ground height. A near-ground arrow crossing the survivor at the jump apex can hit that interpolated collider. Dividing the same elapsed interval around the apex produces airborne endpoints and misses. The normal native update passes its elapsed interval directly through the coordinator to `FoundationSession.Step`, which advances the whole population before tracing arrows once (`FoundationSession.cs:250-266`, `game/foundation/FoundationRoot.cs:129-143`). Hit and death results can change with frame timing. AC-05, AC-22, AC-39.

**Fix** Sweep against the authoritative movement trajectory or use a deterministic simulation partition independent of render frames, including jump and landing transitions. Compare hit identity, timestamp, health and spent-arrow outcomes for equivalent whole and partitioned intervals with airborne and landing targets.

#### CR-06 — Phase-end impact selection skips affected native appearance cases

**Severity** BLOCKER · P2

**File** `src/godot-game/tools/game-tests/catalog.cjs:15-25,240-258`

The affected source appearance cases lack input declarations for the Core and Godot code they execute. `animation.bow` uses `bow-work.cjs` and the `animation.cjs` source set and native harness. `appearance.corpses` directly loads and exercises `CorpsePreview` and its character composition. This revision changes `CharacterPresentation.cs`, `CharacterPreview.cs` and `CorpsePreview.cs`. The case rows are active-source and their asset-source/group tags do not match a changed inspection or Core path. Catalog tests cover the 18 relocated rendered cases and distinguish the exact support-stamp edit but never exercise these native source dependencies. The exact branch-versus-target selection omits both cases. The focused runs retained in the 06-10 summary identify an earlier revision. AC-36 and the current local testing policy require affected active rows regardless of ownership or importance.

**Fix** Declare the actual live inputs for the affected native cases and inspect adjacent animation and corpse consumers for the same dependency gap. Prefer exact input edges to broad asset tags. Add a selector regression covering both omissions, keep the original owners, and run the selected checks on the repaired candidate.

#### CR-07 — A valid combat interval can fail production scene presentation

**Severity** BLOCKER · P2

**File** `src/godot-game/core/RunDefinitions.cs:451-456`

The typed combat loader accepts an attack interval up to 600 seconds through `Milliseconds` (lines 253–255). `CharacterPresentation` rejects the same authored attack above 60 seconds (`CharacterPresentation.cs:41-45`). Production uses both consumers on the same `DT-05` bytes (`game/foundation/FoundationAppearanceAssets.cs:49-55`). A present, syntactically valid 61-second interval can enter authority and then fail character construction. This is a disagreement inside Phase 06's authored configuration path.

**Fix** Unify the supported range in the two consumers or make the earlier typed load reject unsupported presentation data with the ordinary startup diagnostic. Test both sides of the shared upper bound through normal scene entry.

### Warnings

#### WR-01 — A fired bow never enters the authored release and recovery presentation

**Severity** WARNING · P2

**File** `src/godot-game/game/foundation/FoundationActorArt.cs:108-135`

Accepted shots have an authoritative strike timestamp and aim. On a fresh shot this consumer resets the visual action, sets the presentation arrow count to zero while the strike aim is present, and advances the track. There is no production call to `CharacterPresentation.TryRelease` or equivalent transition. `BowStage` returns the unloaded aim branch when the bow has no visual arrow and no release flag (`core/CharacterPresentation.cs:525-539`). The projectile still flies and inventory spends the arrow, but loaded-to-fired art switches directly to the same visual state as an empty held aim. The saved combat row checks expenditure and crosshair but would also pass with this missing firing cue.

**Fix** Drive the non-authoritative release/recovery animation from the accepted strike identity once without spending inventory again. Prove the release cue on the first shot and the quiet unchanged unloaded aim on the subsequent empty press.

#### WR-02 — Rendered succession predicates do not prove a camera hold

**Severity** WARNING · P2

**File** `src/godot-game/tests/scenarios/phase06-lan.cjs:114-137`

The saved case requires the death and follow-loss camera holds. The predicates only require a finite camera value and no followed teammate. The follow checks compare the teammate identity with no deliberate movement separating the views. A camera snap at loss, drift after loss, or a followed camera that never moves with its subject can meet those predicates. The pure camera tests check model transitions, which leaves the actual native camera path unproved.

**Fix** Separate camera poses through actual teammate movement and compare the current draw camera before and after death/follow loss over distinct committed draws. Check that the selected teammate subsequently moves the camera. Exercise explicit near-smooth and distant-cut handover observations where required by the approved UI spec.

#### WR-03 — Package gameplay marker does not identify exact loaded artwork

**Severity** WARNING · P2

**File** `src/godot-game/tests/scenarios/phase06-packaged.cjs:46-67,253-257`

The marker checks eight child nodes and three nonempty icon rectangles from one atlas path, plus a crown atlas path. It does not verify any expected body texture or exact icon/crown rectangles. A wrong valid crop in the correct atlas can pass this probe, as can a body node lacking its intended texture. The manifest and PCK byte comparisons establish that the shipped resources are present. They do not establish which exact regions the native consumer selected.

**Fix** Assert each applicable composed node's expected pack identity and atlas rectangle against independently read authored definitions. Add a negative control for a wrong but otherwise valid rectangle or identity. Label the release-versus-companion observations distinctly.

#### WR-04 — Game target selection supplies a marker without the required outline

**Severity** WARNING · P2

**File** `src/godot-game/game/foundation/FoundationInventoryWorkspace.External.cs:19-45`

The target update creates and moves the gold `NearbySelection` polygon. The appearance projection has no selected-subject input and the old roster outline is unrelated to nearby selection. This implements the selection marker portion of the UI contract. The steady target-local outline requested by the UI spec at line 124 is absent when the player picks an overlapping NPC, corpse or pile.

**Fix** Project a steady outline onto the same currently permitted subject as the marker, and clear both on deselection, lost access or loss of control. Capture the production selection design on overlapping targets.

## Verification and evidence limits

- Independently ran `node --test --test-isolation=none src/godot-game/tools/game-tests/catalog.test.cjs` with 15 passes and zero failures or skips. The initial default isolation attempt encountered sandbox `spawn EPERM`. The regular exact selector's Git child was likewise denied in this review session. The two concrete missing input edges were verified against the manifest and harness sources, and the orchestrator independently reported those same omissions from the exact selector.
- `git diff --check origin/dev HEAD` reported eight new blank lines at EOF in the phase documents/scenario drivers. These were outside the actionable findings.
- Inspected the existing exact-revision Windows shared PR report `537f7c8a-bdc2-4324-bdb8-c75f8d6e1cc6` with four passes, including strict build, repository checks, 191 pure tests with zero failures or skips, and the PR no-window solo smoke. Its successful pure and repository proof does not cover the missing public/nearby scenarios. Inspected the 06-13 edge census and phase summaries as supporting historical evidence. Those summaries do not replace current source review or a newly selected result.
- Inspected exact-revision package invocation `7b3faf5f-5aca-43d4-9e35-d510a26e91a3` and inner proof `8b0a990d-0f4e-434a-9c42-7a53df42540b`. The clean Windows package case passed. Untouched release PCK `1e3c1868e770ea9e1fc4e0ef1b7dd4f0334ba71f723e88491c80cc79a0571513` booted the Foundation menu in PID 7328. Partner package PID 4900 exercised production Start, movement, starting inventory theme/icons/crown and ordinary Quit. Its differing members were `project.binary`, the UID cache and added probe resources. Managed/runtime members and gameplay content matched the release build. The missing and duplicate-key configuration variants, PIDs 7352 and 38204, produced the `bytes` and `id` diagnostics. This is a headless companion gameplay observation and an unmodified release boot.
- The source review traced immutable inventory candidates, stable path stamps, access and control checks at commit, recipient-only view publication, combat spending and corpse retention, snapshot validation before replacement, guarded engine integration, debug fixture ownership, and scenario transport and screenshot checks. Positive atomicity and privacy evidence exists for named tested paths. The exact public oversized case, passive nearby change, animated active snapshot restore and nonlinear collision cross-checks are missing.
- The 18 handoff IDs match the Phase 06 ownership list and have driver recipes. This review did not launch any rendered game or inspection window. Current production visual judgments, actual four-role rendered input and images, all inspection checkpoints, human qualitative review, hosted/platform acceptance and the final complete phase-end result remain open.

_Reviewer: independent GSD code reviewer_

## Gap-repair review (2026-11-26)

**Reviewed revision** `0e8b8596307fe909f2851c3af4dc679409fad4d8` (clean tree)

**Base revision** `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d` (run-1 revision; the workflow diff base `70723ba` differs from it only in `.planning/`)

**Depth** Deep. The reviewer followed the changed C# to its call sites (`FoundationRoot` input and world projection, coordinator receipts, HUD, workspace and draw observer) and the changed tools to the runners and catalogs that load them (`game-tests/suites.cjs`, `scenario-group.cjs`, `gameplay-checks/check.cjs`, `lan-checks/scenarios.cjs`, `lan-checks/network.cjs`, `lan-checks/rendered.cjs`, `verification/check.cjs` caller stages and `ExemptionTests` theory rows).

**Status** Issues found: 0 P0/P1, 2 P2, 7 P3. All findings are open for the orchestrator to route to fixes. Summaries were treated as narration only.

**Reviewer** gsd-code-reviewer, independent of the repair executor.

### Files reviewed (73)

The files are exactly `git diff --name-only a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d..0e8b8596307fe909f2851c3af4dc679409fad4d8`, excluding `.planning/`.

- `docs/code/engine-generated-spans.json`
- `docs/code/generated-callsite-adaptations.json`
- `docs/content/fields.md`
- `src/godot-game/core/CharacterPresentation.cs`
- `src/godot-game/core/KingdomZombies.Core.csproj`
- `src/godot-game/game/content/fixtures/crowds.json`
- `src/godot-game/game/content/pack-index.json`
- `src/godot-game/game/content/packs/compatibility.json`
- `src/godot-game/game/content/packs/delivery.json`
- `src/godot-game/game/content/packs/player-identities.json`
- `src/godot-game/game/content/packs/text-data.json`
- `src/godot-game/game/content/packs/ui-camp.json`
- `src/godot-game/game/content/packs/ui-identity.json`
- `src/godot-game/game/content/packs/ui-inventory.json`
- `src/godot-game/game/content/packs/ui-legacy-stash.json`
- `src/godot-game/game/content/packs/ui-map-warnings.json`
- `src/godot-game/game/foundation/FoundationCoordinator.GuestPublication.cs`
- `src/godot-game/game/foundation/FoundationCoordinator.RunWire.cs`
- `src/godot-game/game/foundation/FoundationCoordinator.cs`
- `src/godot-game/game/foundation/FoundationDiagnostics.cs`
- `src/godot-game/game/foundation/FoundationDrawObserver.cs`
- `src/godot-game/game/foundation/FoundationHud.Live.cs`
- `src/godot-game/game/foundation/FoundationInventoryGrid.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.External.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.Layout.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.cs`
- `src/godot-game/game/foundation/FoundationRoot.cs`
- `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`
- `src/godot-game/tests/scenarios/phase06-headless.cjs`
- `src/godot-game/tests/scenarios/phase06-inspection.cjs`
- `src/godot-game/tests/scenarios/phase06-lan.cjs`
- `src/godot-game/tests/scenarios/phase06-packaged.cjs`
- `src/godot-game/tests/scenarios/phase06-rendered.cjs`
- `src/godot-game/tests/scenarios/phase06-solo.cjs`
- `src/godot-game/tests/verification/CharacterBowTests.cs`
- `src/godot-game/tests/verification/CharacterPresentationTests.cs`
- `src/godot-game/tests/verification/ConsumerCompilation.cs`
- `src/godot-game/tests/verification/CurrentReplayTests.cs`
- `src/godot-game/tests/verification/EngineAccessPolicy.cs`
- `src/godot-game/tests/verification/EngineGeneratedTests.cs`
- `src/godot-game/tests/verification/ExemptionTests.cs`
- `src/godot-game/tests/verification/ExemptionValidator.cs`
- `src/godot-game/tests/verification/FoundationLanInputTests.cs`
- `src/godot-game/tests/verification/FoundationLanLifecycleTests.cs`
- `src/godot-game/tests/verification/FoundationLanPermissionTests.cs`
- `src/godot-game/tests/verification/FoundationLinkedSources.cs`
- `src/godot-game/tests/verification/FoundationPermissionTests.cs`
- `src/godot-game/tests/verification/Phase06BowTests.cs`
- `src/godot-game/tests/verification/Phase06ExternalInteractionTests.cs`
- `src/godot-game/tests/verification/Phase06FixtureTests.cs`
- `src/godot-game/tests/verification/Phase06InventoryInteractionTests.cs`
- `src/godot-game/tests/verification/Phase06PopulationTests.cs`
- `src/godot-game/tests/verification/Phase06PublicationTests.cs`
- `src/godot-game/tests/verification/Phase06SnapshotTests.cs`
- `src/godot-game/tests/verification/Phase06StashTests.cs`
- `src/godot-game/tests/verification/Phase06UiStateTests.cs`
- `src/godot-game/tests/verification/RestoreMutationProof.cs`
- `src/godot-game/tools/README.md`
- `src/godot-game/tools/asset-pipeline/cases/census.cjs`
- `src/godot-game/tools/asset-pipeline/content.cjs`
- `src/godot-game/tools/asset-pipeline/required-cases.json`
- `src/godot-game/tools/asset-pipeline/scenarios.cjs`
- `src/godot-game/tools/game-tests/runner.test.cjs`
- `src/godot-game/tools/game-tests/scenario-group.cjs`
- `src/godot-game/tools/game-tests/suites.cjs`
- `src/godot-game/tools/gameplay-checks/check.cjs`
- `src/godot-game/tools/gameplay-checks/rendered.cjs`
- `src/godot-game/tools/gameplay-checks/required-cases.json`
- `src/godot-game/tools/lan-checks/scenarios.cjs`
- `src/godot-game/tools/verification/ac08-bindings.cjs`
- `src/godot-game/tools/verification/bindings.test.cjs`
- `src/godot-game/tools/verification/current-replay.cjs`
- `src/godot-game/tools/verification/required-cases.json`

### Results of the eight required checks

| # | Check | Result |
| --- | --- | --- |
| 1 | F1 preparation keeps evidence bound to current source | **Pass, with a stated limit.** `lan-checks/network.cjs:30-48` copies `project.godot`, `assets`, `content`, `foundation`, `inspection`, `proofs` and the built `.godot/mono/temp/bin/Debug` into the run directory. It filters every `.import` file and copies no `.godot/imported` cache, then runs a fresh headless editor import with its own user data and fails on import errors. `gameplay-checks/rendered.cjs` `prepareRenderedProject` requires the copy to be owned by the invocation directory and its two game assemblies to equal the checkout build. `phase06-rendered.cjs` `open` repeats that check for the scenario groups. One copy serves each invocation. In the phase-end path, `game-tests/suites.cjs:224-255` runs `basic.strict-build` first and rebuilds whenever `runtimeBuildIdentity` changes before a tier-2+ group. That binds the copied assemblies to the current source. The copy-versus-checkout comparison on its own proves only the copy step (Question Q5). |
| 2 | Receipt observation does not change input routing | **Pass.** `FoundationRoot._Input` (`FoundationRoot.cs:75-84`) now increments `_inputEvents` and calls `FoundationDiagnostics.RecordInput` before `_inventory.Input`. `RecordInput` only assigns `_lastInput` (`FoundationDiagnostics.cs:28-31`). No branch of `_Input`, `_Process`, the workspace or world input reads either value. The inventory-first order, the popup, world-key, Escape and menu-activation branches and every `SetInputAsHandled` call are unchanged. The four consumers of the counter (`lan-checks/rendered.cjs` `nativeKey`, `lan-checks/evidence.cjs:148`, `game-tests/headless.cjs:264` and `gameplay-checks/rendered.cjs:285`) compare monotonic increases or the same counter's acknowledgement, so counting workspace-consumed keys keeps them valid. |
| 3 | F13 receipts matched exactly, without retries | **Pass for the reproduced cause, with P3 gaps.** `RunActionFeedback` now carries the action kind on every producer: host dispatch, guest `action-result`, respawn and the DEBUG fixture path. Diagnostics publish `kind` and `replayed`. `phase06-headless.cjs` `receipt()` reads every retained frame since submission and accepts only the first non-replayed receipt of the submitted kind with a newer sequence. It records other receipts as `interleaved` and never resubmits. The drivers test reproduces the 45 ms `place` Applied receipt followed by workspace Ready. Gaps: the match is not bound to the submitted sequence (GR-04), interleaved receipts leak across cases (GR-05), and the frame reader can drop rows (GR-03). |
| 4 | ExportDebug does not leak DEBUG into Release | **Pass.** `KingdomZombies.Core.csproj:11-13` appends `DEBUG` only when `'$(Configuration)' == 'ExportDebug'`. `Debug` gets `DEBUG` from the SDK. `Release` and `ExportRelease` do not. The game project removes `FoundationAutomation.cs` and `FoundationNativeRegression.cs` outside Debug and ExportDebug (`game/KingdomZombies.csproj:14-16`). The gameplay (release) export publishes `ExportRelease` (`asset-pipeline/export.cjs:541`). |
| 5 | Rebound pins derived, not hand-edited | **Pass.** `ac08-bindings.cjs --check` re-derived and matched the ac-08 repository stages, all six callers' hashes, stages and `overallMs`, and the `ExemptionTests` theory rows. `current-replay.cjs --check` re-derived `currentProducerReplay` in `engine-generated-spans.json` exactly. Recomputed SHA-256 values matched every pin in the cascade: `player-identities.json`, `ui-identity.json`, `text-data.json`, `crowds.json`, `fields.md`, the test project and `FoundationRoot.cs` (23601 bytes, `bab43117…5f21`). Their pins appear in `pack-index.json`, `delivery.json`, `compatibility.json`, `crowds.json`, `player-identities.json`, the `ui-*.json` packs, `asset-pipeline/content.cjs`, `generated-callsite-adaptations.json` and `fields.md`. The 34 `moduleSha256` rows in `asset-pipeline/required-cases.json` equal the SHA-256 of `cases/census.cjs`. `asset-bindings.cjs --check` was not run. |
| 6 | Census count matches the reviewed tuples | **Pass.** `ContentNativePermissionTests.cs` has exactly 252 `[InlineData]` rows above `Check_PresenterNative_RequiresExactGuardedMember`, and the file is unchanged in the range. `census.cjs:747-749` requires 252 tests, 252 distinct uids and 252 distinct testUids. The new `CharacterPreview.DrawComposition(JsonElement,JsonElement,JsonElement,int,JsonElement)` tuple is present (line 857) and matches `CharacterPreview.cs:479`. |
| 7 | UI fixes against 06-UI-SPEC, D-08/D-14/D-37 and E068/E126/E128 | **Mostly consistent. GR-07 and GR-08 are open.** The equipment columns sit at x 16 and 208 around the 80 px silhouette at x 120, which matches the UI-SPEC 96/80/8 px allocation. With Liberation Sans advance widths at 16 px, only "Torso clothing" (≈100.5 px) exceeds the 88 px label width. The left column then ends at y 448, above the quick slots moved to y 464, and the two-line label (≈41 px) fits its 46 px region. The world help wraps to four lines (≈87 px) in its 91 px interior. D-08: default focus now lands on the headwear slot, whose button has no `Pressed` action. Space therefore no longer activates *Close inventory*, consistent with UI-SPEC line 132 ("Enter and Space activate the focused control"). The headless case asserts every committed frame stays open and grounded for 250 ms. D-14: the driver's Escape order (drag/split, item menu, nearby list, bag window, workspace, menu) matches `FoundationInventoryWorkspace.Escape()` at `Input.cs:423-453`. D-37/E068/E128: panel-first routing is unchanged. E126: empty equipment slots show an explicit *Empty* marker and tooltip, and empty HUD tiles read "{title} / empty". |
| 8 | New predicates reject unsettled, clipped or single-draw evidence | **Partial. GR-01 and GR-02 are P2, GR-03 is P3.** Every solo picture goes through `shot()` and `settledView`, and the drivers test enforces this. `cameraHold` needs at least two distinct committed draws, a constant camera and a minimum teammate displacement. `respawnGate` checks the exact one-second gate over committed frames. `drag` and `withdraw` frame-separate press, threshold and click. Five LAN picture sites skip `settledView`, and the clipped gate ignores four observed text layers. |

### Findings

#### GR-01 — LAN pictures bypass the settled-view gate

**Severity** WARNING · P2 · **Disposition** open

**File** `src/godot-game/tests/scenarios/phase06-lan.cjs:36-39,123-124,164-167,255-260,267-270`

**Trigger** `allPictures` passes the case condition straight to `run.picture`. The `conflict-original` (each guest's stash plus own inventory), `conflict-revoked`, `conflict-current`, `succession-transfer` and `succession-current` pictures never apply `run.settledView`. Only `population` and five succession pictures use it.

**Consequence** A LAN image can be accepted while carried containers still read "Opening inventory…" or "Opening stash page…", or while HUD or workspace text is clipped. The `conflict-original` pictures show exactly the inventory and stash surfaces where run 1 captured the pending "Opening inventory…" rows (06-RENDERED-EVIDENCE qualitative findings). The 06-24 Task 2 requirement that the drivers reject unsettled evidence is not met for these cases.

**Rule** 06-24-PLAN Task 2 check 8. UI-SPEC lines 57 and 180. `docs/workflow/code-review.md` step 3 (false-positive passes).

**Fix** Apply the settled gate inside `allPictures` and at the two direct `run.picture` calls, for example `(row, draw) => run.settledView(draw) && condition(row, draw, peer)`. Extend the drivers test the way it already asserts solo coverage, so every `run.picture` call in `phase06-lan.cjs` goes through the settled wrapper.

#### GR-02 — The clipped-text gate ignores the world help, roster and spectator layers

**Severity** WARNING · P2 · **Disposition** open

**File** `src/godot-game/tests/scenarios/phase06-rendered.cjs:24,33`. The observer side is `src/godot-game/game/foundation/FoundationDrawObserver.cs:60-64,183-200`.

**Trigger** `textLayers = /^(?:RunHud|InventoryWorkspace)\//`. The observer also reports `clipped` for `Hint`, `Roster/Header`, `Roster/Player1-4`, `Roster/Waiting` and every Label or Button under `SpectatorCard` and `ControlTransferred`. These are visible in the solo world and life pictures and the LAN population and succession pictures. `settledView` never examines them.

**Consequence** A picture with cut-off world help still counts as settled. Run 1 recorded exactly that defect: help text cut off at "Rest is unsafe with an enemy nearby". The same applies to a clipped roster row or a truncated "Control transferred · {id}" notice. The repair moved and restyled the help (`FoundationHud.Live.cs:128-136`), but no objective predicate guards it.

**Rule** 06-24-PLAN Task 2 check 8. UI-SPEC line 57 ("Wrap help, errors and item details on a stable backplate").

**Fix** Gate every visible observed text control, or at least extend the pattern to `^(?:RunHud|InventoryWorkspace|SpectatorCard|ControlTransferred)\/|^(?:Hint|Roster\/[^/]+)$`. Add drivers-test rows for a clipped `Hint` and a clipped `SpectatorCard` label.

#### GR-03 — Frame and draw spans can silently skip rows

**Severity** INFO · P3 · **Disposition** open

**File** `src/godot-game/tests/scenarios/phase06-headless.cjs:178-214,327-342`, `src/godot-game/tests/scenarios/phase06-lan.cjs:111-114,278-285,304-311`. The shared input is `src/godot-game/tools/lan-checks/rendered.cjs:22`, which is unchanged in the range.

**Trigger** `lines()` keeps only the latest 256 rows per stream and splices older rows on each read. `receipt()`/`receiptsAfter()`, `jumpWhileBrowsing()`, `recorder()` (death, transfer and loss spans) and `quick()` read whatever rows are retained. Their comments claim "every frame written since submission" and "every row seen". Headless peers are not frame-capped (`project.godot` sets no `max_fps`), and lan-privacy rows exceed 32 KB. More than 256 rows can therefore pass between two reads, for example during an `inject` acknowledgement or a guest-side wait.

**Consequence** A dropped receipt row turns into a 15 s timeout, which is the F13 symptom shape. A dropped span can let `jumpWhileBrowsing`, `cameraHold` or the `laterReceipts` denial check judge an incomplete interval and pass.

**Rule** 06-24-PLAN Task 2 checks 3 and 8.

**Fix** Fail closed on gaps. Diagnostics write `frame = ++_frame` and the observer writes `drawFrame = ++_frame`, so require consecutive values from the reference row through the last judged row and throw `FRAME_SPAN_GAP` otherwise. Alternatively, read from a recorded byte offset rather than the shared rolling buffer.

#### GR-04 — The receipt match is not bound to the submitted request's sequence

**Severity** INFO · P3 · **Disposition** open

**File** `src/godot-game/tests/scenarios/phase06-headless.cjs:178-199`, as used by `action()`, the inventory and combat receipts and `phase06-lan.cjs:136,147`

**Trigger** A receipt is accepted when `kind` matches, `replayed === false` and its sequence exceeds the last *received* receipt in `before`. It is not compared with the sequence of the request the driver submitted. A same-kind request still in flight from earlier in the case would satisfy the wait.

**Consequence** Today's cases submit distinct kinds or wait for each receipt before the next submission, so this is latent. The check is still weaker than the "exact receipt of each submitted request" the F13 repair claims.

**Rule** 06-24-PLAN Task 2 check 3.

**Fix** Have the DEBUG `phase06-action` handler write the sequence it allocated (`FoundationCoordinator.cs:249` or the guest `SubmitRunAction` result) into `input.ack`, and match `entry.sequence === submitted`.

#### GR-05 — Interleaved receipts from a failed case are attributed to the next case

**Severity** INFO · P3 · **Disposition** open

**File** `src/godot-game/tests/scenarios/phase06-headless.cjs:155-157,165-171,180`

**Trigger** `receipt()` appends to `state.interleaved`, and only `evidence()` drains it. A case that fails before writing its evidence leaves its entries in place. Neither the headless `reset` nor `run.reset` clears them, and the entries carry no case id.

**Consequence** The next passing case's evidence file lists receipts that belong to a different case. That misattributes the evidence the F13 repair added for diagnosis.

**Rule** `docs/workflow/code-review.md` step 5 (accurate evidence). 06-24-PLAN check 3.

**Fix** Clear `state.interleaved` at the start of each case or in both resets, and record the case id with each entry.

#### GR-06 — The contested withdrawal decides "stale" from a draw sampled before the pointer moves

**Severity** INFO · P3 · **Disposition** open

**File** `src/godot-game/tests/scenarios/phase06-lan.cjs:142-151,99-108`

**Trigger** `staleCell` is computed from `before = run.last(second)` before `withdraw()` moves the pointer. If the host's correction reaches guest 2 between that draw and the click, the click lands on an empty cell. No quick request is sent, but `native.receipt(... 'quick' ...)` still waits and fails with `SUBJECT_TIMEOUT contested withdrawal denial`.

**Consequence** The rendered conflicts case can fail with a deadline, which was its run-1 failure shape (F12), even though the game behaved correctly.

**Rule** `docs/workflow/local-testing.md` (no flaky saved scenarios). 06-24-PLAN check 8.

**Fix** Return the `resting` draw from `withdraw()` and decide `staleCell` from it. Alternatively, wait for either a quick receipt newer than `before` or a corrected view with no quick receipt, then branch on which one occurred.

#### GR-07 — World-help visibility has two writers through a re-entrant signal

**Severity** INFO · P3 · **Disposition** open

**File** `src/godot-game/game/foundation/FoundationHud.Live.cs:128-136,255-277`, `src/godot-game/game/foundation/FoundationRoot.cs:415-418`

**Trigger** On every frame `ShowWorld` sets `hint.Visible = CanDrive`. While browsing, the HUD's `VisibilityChanged` handler immediately sets it back to false from inside the engine's visibility notification. `_browsing` is refreshed only in `UpdateActions`, which is skipped when the status view is momentarily absent and `Current` is unchanged (`Live.cs:44-53`).

**Consequence** Two components own one property. The help toggles visible and hidden twice per browsing frame through nested notifications, and a stale `_browsing` can hide the help after the workspace closes. The D-08 intent ("hide help while any inventory surface captures the world") belongs to the single writer.

**Rule** `docs/code/review-checklist.md` (cohesion and ownership). UI-SPEC line 114.

**Fix** Compute the value once in the root: `hint.Visible = _spectator.State.CanDrive && !_inventory.CapturesWorld;`. Then remove `KeepHintClosed`, its subscription and unsubscription, `_browsing`, and its `EngineAccessPolicy` row.

#### GR-08 — Equipment slot buttons lost their text name

**Severity** INFO · P3 · **Disposition** open

**File** `src/godot-game/game/foundation/FoundationInventoryWorkspace.cs:312-330`

**Trigger** The slot label moved from `Button.Text` into a mouse-ignored child `Label`. The button now has no text, and an occupied slot's tooltip carries only item details, not the slot name. The project sets no `AccessibilityName` anywhere.

**Consequence** Focus traversal and assistive technology now meet an unnamed button for each of the eleven own slots and the nearby/corpse slots. UI-SPEC line 132 requires accessible names for icon-only controls.

**Rule** UI-SPEC lines 118 and 132.

**Fix** Give each slot button an explicit name, for example `AccessibilityName = label + (item is null ? " empty" : " · " + itemName)`, or keep the label in `TooltipText` with the item details.

#### GR-09 — New blank line at end of file

**Severity** INFO · P3 · **Disposition** open

**File** `src/godot-game/tests/scenarios/phase06-drivers.test.cjs:715`

**Trigger and consequence** `git diff --check` reports a new blank line at EOF.

**Fix** Remove the trailing blank line.

### Questions (not defect findings)

- **Q1** `FoundationDrawObserver` flags a Button whose full text exceeds its room as clipped, including deliberate `TrimEllipsis` rows such as `NearbyChoice_*`. UI-SPEC line 57 permits ellipsis in compact rows. Conversely, an autowrapping Label that grows past its allotted rect through its minimum size is never flagged, so overlap with neighbouring controls goes undetected. Is that the intended clip semantics?
- **Q2** In `asset-pipeline/scenarios.cjs:996-1001,1018-1025`, if the native side never answers an abandoned request, each later response of the same type is consumed by the older abandoned entry and discarded. Every following request of that type then times out until `RENDERED_NATIVE_BACKLOG`. Can the inspection handler drop a reply? If so, correlate responses with a request id.
- **Q3** The population targets are 1500 subunits apart, but `spread` requires 1000 subunits (16 px). A relative key-release overshoot above 500 subunits, about 167 ms at 3 u/s, would fail the picture. Is that margin enough for guest round trips?
- **Q4** The solo `stash-withdrawal` picture (`phase06-solo.cjs:182`) still matches `runAction.status === 'Applied'` without `kind === 'quick'`. Its state predicates guard it, but the kind is now available.
- **Q5** `prepareRenderedProject` compares the copied assemblies with the checkout build, not with a build of the current source. Direct standalone invocations of `gameplay-checks/check.cjs` or `lan-checks` therefore rely on whatever the checkout last built. The phase-end path through `game-tests` is bound by its strict build.

### Checks actually run

| Command | Result |
| --- | --- |
| `node --test --test-isolation=none src/godot-game/tests/scenarios/phase06-drivers.test.cjs` | 60 pass, 0 fail, 0 skip |
| `node --test --test-isolation=none src/godot-game/tools/verification/bindings.test.cjs` | 21 pass, 0 fail |
| `node --test --test-isolation=none src/godot-game/tools/game-tests/runner.test.cjs` | 9 pass, 0 fail |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings 0e8b8596307f rows=612 checked=301 sourceStages=19 callers=6 repositorySha256=ee8b61987aae5b0277f9049b507dc10dd9524a1f755aa78b500e886a8d74230a` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` (read-only, beyond the listed checks) | `PASS current-replay 57 historical, 22 changed, 22 added; sourceInputsSha256 482fcebf635c8103c0582dcd79b33cfb8f095f61f172b475ea98ee2d53f6f8e8` |
| `git diff --check a9ac95f..HEAD -- . ':!.planning'` | One new blank line at EOF (GR-09) |
| `sha256sum` and `wc -c` over the clean tree | Every pin listed in check 5 matches |
| Manual count of `[InlineData]` rows above `Check_PresenterNative_RequiresExactGuardedMember` | 252 |

### Evidence limits

- No Godot process, build, xUnit run, rendered, LAN, inspection or packaged run was launched. C# behavior was judged from source and its callers. The new and renamed xUnit tests were read but not executed.
- `asset-bindings.cjs --check` was not run. The asset cascade was checked by recomputing the individual hashes.
- The text-fit numbers in check 7 are estimates from Liberation Sans advance widths and the theme's line spacing, not rendered measurements. Final layout, overlap and readability judgments belong to the rendered run and the P1–P4 human review.
- The Task 1 no-window results were not re-run here. This review does not replace the phase-end rendered evidence or the human qualitative components.

_Reviewer: gsd-code-reviewer (independent; spawned fresh by the /gsd-code-review workflow; did not author the repairs)_

## Gap-repair re-review (2026-11-27)

**Reviewed revision** `860bb9348054077ac7a647cfb5661ed71046dbbf` (clean tree)

**Fix-delta range** `25470d0..860bb93`. The cumulative base stays `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d`. `25470d0` differs from the earlier reviewed source `0e8b859` only in `.planning/`.

**Depth** Deep. The reviewer followed every changed symbol to its callers and consumers, including some outside the 28 files:

- the `input.ack` writer and its only reader (`lan-checks/network.cjs`), and every driver that goes through it (`game-tests/headless.cjs`, `phase06-headless/-lan/-packaged`, `lan-checks/scenarios.cjs`)
- the coordinator's host and guest sequence allocation and receipt echo (`FoundationCoordinator.RunWire.cs`, `.GuestPublication.cs`, `.cs`)
- the diagnostics and draw-observer frame counters and the shared 256-row reader (`lan-checks/rendered.cjs` `lines()`)
- the observer's control paths and clip rule, and every `settledView` and `run.picture` caller (solo and LAN)
- the `EngineAccessPolicy` `_presenters` set against `ContentNativePermissionTests` and `asset-pipeline/evidence.cjs`
- the `FoundationLanPermissionTests` native tuple list
- the scenario-group case invocation and the `catalog.test.cjs` key checks
- the GodotSharp 4.7.2 API docs and the banned-symbol lists

**Status** Issues found: 0 P0/P1/P2 and 2 new P3 findings, both open. All nine GR findings are resolved. Deviations D1–D4 are acceptable. Fixer commit messages were read as narration only. Every claim was checked against the current source.

**Reviewer** gsd-code-reviewer (fresh and independent). This reviewer did not author the repairs and did not perform the review of `0e8b859`.

### Files reviewed (28)

These are exactly the files from `git diff --name-only 25470d0..860bb93`, excluding `.planning/`:

- `docs/code/engine-generated-spans.json`
- `docs/content/fields.md`
- `src/godot-game/game/content/fixtures/crowds.json`
- `src/godot-game/game/content/pack-index.json`
- `src/godot-game/game/content/packs/compatibility.json`
- `src/godot-game/game/content/packs/delivery.json`
- `src/godot-game/game/content/packs/player-identities.json`
- `src/godot-game/game/content/packs/text-data.json`
- `src/godot-game/game/content/packs/ui-camp.json`
- `src/godot-game/game/content/packs/ui-identity.json`
- `src/godot-game/game/content/packs/ui-inventory.json`
- `src/godot-game/game/content/packs/ui-legacy-stash.json`
- `src/godot-game/game/content/packs/ui-map-warnings.json`
- `src/godot-game/game/foundation/FoundationAutomation.cs`
- `src/godot-game/game/foundation/FoundationHud.Live.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.cs`
- `src/godot-game/game/foundation/FoundationRoot.cs`
- `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`
- `src/godot-game/tests/scenarios/phase06-headless.cjs`
- `src/godot-game/tests/scenarios/phase06-lan.cjs`
- `src/godot-game/tests/scenarios/phase06-rendered.cjs`
- `src/godot-game/tests/verification/EngineAccessPolicy.cs`
- `src/godot-game/tests/verification/FoundationLanPermissionTests.cs`
- `src/godot-game/tools/asset-pipeline/content.cjs`
- `src/godot-game/tools/asset-pipeline/required-cases.json`
- `src/godot-game/tools/gameplay-checks/required-cases.json`
- `src/godot-game/tools/lan-checks/network.cjs`
- `src/godot-game/tools/verification/required-cases.json`

### Dispositions of GR-01..GR-09

| ID | Disposition | Fix commit(s) | Evidence at `860bb93` |
| --- | --- | --- | --- |
| GR-01 | **Resolved** | 760e71f | `phase06-lan.cjs:37-43` adds the `shot` wrapper, which calls `run.settledView(draw)` before the case predicate. `allPictures` maps every peer through `shot`. `run.picture(` now appears once, inside the wrapper. `conflict-original` (:131), `conflict-revoked` (:177), `conflict-current` (:179), `succession-transfer` (:267) and `succession-current` (:279) now pass through the gate, along with the five succession pictures that already used it. `phase06-drivers.test.cjs:276-285` pins the single `run.picture` call, the wrapper shape, `allPictures` and the seven direct labels. |
| GR-02 | **Resolved** | f9e61fd | `phase06-rendered.cjs:26` changes `textLayers` to `^(?:(?:RunHud\|InventoryWorkspace\|SpectatorCard\|ControlTransferred)(?:\/\|$)\|Hint$\|Roster\/[^/]+$)`. That pattern covers every run text path the observer emits: the fixed paths `Hint` and `Roster/*` (`FoundationDrawObserver.cs:60-64`) and every Label, Button or LineEdit under the `SpectatorCard` and `ControlTransferred` layers (:183-200). `DamageTint` carries no text. `phase06-drivers.test.cjs:254-268` rejects a clipped `Hint`, `Roster/Header`, `Roster/Player1`, `SpectatorCard/FollowStatus`, `SpectatorCard/Respawn` and `ControlTransferred`, and it accepts the unclipped set. |
| GR-03 | **Resolved** (listed sites). One site of the same class remained outside the reviewed range (NR-01). | 1ed3aa5, af69841 | `phase06-headless.cjs:189-204` adds `contiguous()` and `framesAfter()`, which collect rows across reads and throw `FRAME_SPAN_GAP` on any missing number, including a missing first row. `receipt()` reads through it (:214-218). The food receipt (:349-353) and the empty-ammo receipt (:394-397) are collected from their reference frames, and so is `jumpWhileBrowsing` (:368-376). In LAN, `withdraw` polls the reader at every drawn step (:105-114). The winner and loser receipts and `quick()` use gap-free readers (:143-146, :154-170). The death, loss and transfer spans use `native.contiguous` (:192-196, :205, :263). The counters are per process and consecutive: `frame = ++_frame` (`FoundationDiagnostics.cs:73`) and `_frame++` with an unconditional `Write` (`FoundationDrawObserver.cs:71,259`). They never reset in a scenario. The root scene is never reloaded. `ReturnToMenu`, rejoin and reset keep the process. `network.launch` creates the role directory without `recursive` (`network.cjs:50`), so a restarted process cannot append to an old stream. A gap check therefore cannot fire on a legitimate counter reset. |
| GR-04 | **Resolved**. The physical-input residual is accepted as D1. | 1ed3aa5, bc1fce6, ec42745 | `FoundationAutomation.cs:91-97` writes `"<request>[ <allocated>]\n"`. `Deliver` returns the sequence that `SubmitPhase06` allocated (:162-167, :178-192). The host allocates the sequence and stores the same number in `RunActionFeedback` (`FoundationCoordinator.RunWire.cs:32,52`). The guest echoes the host's `action-result` under the guest's own envelope sequence (`FoundationCoordinator.GuestPublication.cs:146-149`). `network.cjs:83-85` returns that number. `action()` requires a safe integer above the baseline and passes it as `submitted` (`phase06-headless.cjs:252-260`). `matches()` then accepts only `entry.sequence === submitted` (:235-236). `phase06-drivers.test.cjs:406-416` shows that the earlier same-kind receipt is rejected and that an unmatched sequence times out. `FoundationLanPermissionTests.cs:141-147` stubs `long` with `return 0;`. |
| GR-05 | **Resolved** | 1ed3aa5 | `begin()` resets `state.interleaved` and sets `state.case` (`phase06-headless.cjs:167-174`). Every headless and LAN case runs through `tracked()`, at :637 and `phase06-lan.cjs:342`. Both resets clear the list (`phase06-headless.cjs:177`, `phase06-rendered.cjs:219`). Each entry carries `case` (:223), and `evidence()` writes only entries whose `case` equals its id (:156). Every headless and LAN `evidence`/`run.finish` id equals its case key. `catalog.test.cjs:41` still sees the same ordered keys. Solo cases are not wrapped and call no `receipt()`, so they record nothing. `phase06-drivers.test.cjs:447-471` proves the isolation. |
| GR-06 | **Resolved**. A residual of about one frame is accepted as D2. | 1ed3aa5 | `withdraw` returns the `resting` draw, the one drawn with the pointer on the cell (`phase06-lan.cjs:105-115`). `staleCell` is decided from that draw (:158), after the pointer moves, not from `before`. `phase06-drivers.test.cjs:425-430` pins this. |
| GR-07 | **Resolved** | 798ee3e | `FoundationRoot.cs:417` is now the only per-frame writer: `hint.Visible = _spectator.State.CanDrive && !_inventory.CapturesWorld`. `FoundationHud.Live.cs` no longer has `_hint`, `_browsing`, `KeepHintClosed` or any `VisibilityChanged` subscription; `Build` only styles and places the label (:120-127). The other remaining writer is the menu teardown at `FoundationRoot.cs:473`, which hides the hint. The `KeepHintClosed()` row left `EngineAccessPolicy._presenters` (373 → 372 rows). That row was never one of the 252 `ContentNativePermissionTests` `[InlineData]` tuples, so the census and its subset relation still hold. |
| GR-08 | **Resolved** | 27cc231 | `FoundationInventoryWorkspace.cs:316-322` gives every slot button an `AccessibilityName`: "{slot} empty", or "{slot} · {item name}". Occupied slots also put the slot name ahead of the item details in the tooltip (:357). `DrawSlot` serves own, nearby and corpse slots. |
| GR-09 | **Resolved** | cab791f | `phase06-drivers.test.cjs` ends with a single `});\n` (810 lines). `git diff --check 25470d0..HEAD -- . ':!.planning'` prints nothing. |

### Verdicts on fixer deviations

| ID | Verdict | Reason |
| --- | --- | --- |
| D1: exact binding only for injected `phase06-action` | **Acceptable** | A physical Ctrl+click, food key or attack click allocates its sequence inside the game, and no observation exposes that number, so the driver cannot bind it exactly. The remaining match is still strict. `receiptsAfter` needs a frame and a sequence after the baseline (`phase06-headless.cjs:240-249`) and excludes replays. The span is gap-free. Each physical wait follows exactly one request of its kind: one food tap per wait (:352-356), one second shot (:396-397) and one Ctrl+click per peer (`phase06-lan.cjs:144-146,155-160`). A stray same-kind receipt fails the status assertion that follows (`Consumed`, `EmptyAmmo`, `Applied`, or `AccessLost`/`StaleItem`). It cannot produce a false pass. Q1 describes how to close this gap. |
| D2: GR-06 race window of about one frame | **Acceptable residual** | The window now lies between the resting draw and the game's handling of the click. Before the fix it ran from a draw sampled before the focus switch and the pointer move. Guest 2's correction comes from the host publication that the winner has already shown (`phase06-lan.cjs:149-150`), so it normally lands before guest 2 is even focused. If the race does occur, the case fails loudly with `SUBJECT_TIMEOUT contested withdrawal denial`. It does not pass falsely: `laterReceipts` still rejects any `Applied`, and `observedStale \|\| !staleCell` still holds. Q1 names a deterministic alternative. |
| D3: the project's first `AccessibilityName` | **Acceptable** | The project pins `Godot.NET.Sdk/4.7.2` (`game/KingdomZombies.csproj:1`, `project.godot` features `4.7`). GodotSharp 4.7.2 documents `P:Godot.Control.AccessibilityName` as "The human-readable node name that is reported to assistive apps" (`GodotSharp.xml:84165`). `docs/workflow/engine-defects.md` has no accessibility entry. `build/BannedSymbols*.txt` bans no `Control` or accessibility member. `DrawSlot` is already a guarded presenter row (`EngineAccessPolicy.cs:226`), so the property set adds no new engine-access surface. The `_art?.Name(item) ?? item.Definition` fallback matches existing uses (`FoundationInventoryWorkspace.External.cs:389`, `.Input.cs:255,266`). |
| D4: `input.ack` = `"<request>[ <allocated>]\n"` | **Acceptable** | A repository-wide search finds one reader: `network.cjs:83-85`. All drivers reach it through `network.input`/`key`/`activate`, including `game-tests/headless.cjs:9,119,139,196`, `phase06-headless.cjs:33` and `lan-checks/scenarios.cjs` through `net`. Callers other than `action()` ignore the new return value. The writer always ends the line with `\n` (`FoundationAutomation.cs:95-97`), and the reader's regular expression `^(\d+)(?: (\d+))?\n$` requires it, so the reader never accepts a partial write. `WriteAllText` truncates and then writes. A stale earlier line cannot match the new request sequence. `stop()` still treats process exit as the acknowledgement (`network.cjs:104-112`). The DEBUG-only writer is not built into Release or ExportRelease. No evidence validator or copied artifact parses `input.ack`. |

### New findings

#### NR-01: The solo handover spans still read the rolling draw buffer

**Severity** INFO · P3 · **Disposition** open

**File** `src/godot-game/tests/scenarios/phase06-solo.cjs:278-282`, used at `:258` (near handover, `travelled`) and `:291-293` (distant handover, `cut`). This code is pre-existing and unchanged in `25470d0..HEAD`, but it belongs to the class of defect the GR-03 repair claims to close.

**Trigger** `handover()` filters the shared 256-row `draws(peer)` buffer once, after the `life-transfer` or `life-distant-cut` picture returns, from `gate.draw.drawFrame` or `dead.draw.drawFrame`. Nothing polls the stream while the Respawn click, the handover and the picture capture run. Rendered draws follow the monitor refresh rate. At 144–240 Hz, that interval plus the capture can exceed 256 draws. The function has no contiguity check.

**Consequence** The earliest transfer draws can be missing without any error. `farHandover` asserts "distant handover cuts on the first committed draw without an intermediate position" through `cut[0]` and `cut.every(...)`. If the first transfer draws, including any smoothed intermediate one, were dropped, the check passes over the remaining tail. That is the false pass GR-03 described, and `travelled` can likewise be judged over a partial span.

**Rule** 06-24-PLAN Task 2 check 8 (predicates must reject incomplete evidence). This is the same rule as GR-03.

**Fix** Before `run.choose(state, peer, named('Respawn'))`, create `const after = native.contiguous(() => draws(peer), 'drawFrame', previous.drawFrame + 1)`, using the `phase06-headless.cjs` helpers. Poll it in the `life-transfer` and `life-distant-cut` `shot` predicates, as LAN `transferring` does (`phase06-lan.cjs:263-267`). Build `handover` from `after().filter(draw => draw.drawFrame <= last.drawFrame)`. Add a drivers-test source assertion like the LAN one.

#### NR-02: `SubmitPhase06` and `Tick` misdescribe the guest workspace acknowledgement

**Severity** INFO · P3 · **Disposition** open

**File** `src/godot-game/game/foundation/FoundationAutomation.cs:178` (also the `Tick` summary at `:58-61`)

**Trigger** The summary says "otherwise the allocated run-action sequence, or 0 for a host workspace". The `Tick` summary says the acknowledgement names "the run-action sequence a DEBUG phase06 action submitted, if any". On a guest, `RequestRunWorkspace` submits a `workspace` run action and allocates a sequence (`FoundationCoordinator.RunWire.cs:138-142`). `SubmitPhase06` turns the bool into `0` (`:183-185`), so the acknowledgement omits a sequence the game did allocate.

**Consequence** The documented contract differs from the actual behavior. A future driver that relies on it to bind a guest workspace receipt would read `null`. It would then either fall back to kind matching or fail its `Number.isSafeInteger` precondition. No current caller is affected, because `phase06-headless.cjs:339,520` ignores the workspace result.

**Rule** `docs/code/review-checklist.md` (comments and contracts describe actual behavior). `docs/workflow/code-review.md` step 5 (accurate evidence).

**Fix** Either reword both summaries ("0 for any workspace request; its window sequence is not reported"), or have `RequestRunWorkspace` return the guest's allocated sequence as `long?` and pass it through.

### Re-confirmed 06-24 Task 2 checks touched by the delta

| # | Check | Result |
| --- | --- | --- |
| 3 | F13 receipts matched exactly, without retries | **Pass.** Injected actions bind to the exact allocated sequence. Physical inputs bind to the first non-replayed receipt of their kind after the baseline, read over a gap-free span (D1). `receipt()` never resubmits. Interleaved receipts are recorded per case. |
| 5 | Rebound pins derived, not hand-edited | **Pass.** `ac08-bindings.cjs --check`, `current-replay.cjs --check` and `asset-bindings.cjs --check` all pass on HEAD. Recomputed SHA-256 values match every pin of the changed files: `FoundationRoot.cs` `5149af83…0193` (23630 bytes, in `pack-index.json`, `ui-identity.json`, `content.cjs:348`, verification `required-cases.json` and `engine-generated-spans.json`), plus `FoundationAutomation.cs`, `FoundationHud.Live.cs`, `FoundationInventoryWorkspace.cs`, `player-identities.json`, `ui-identity.json`, `text-data.json`, `crowds.json`, `fields.md`, `delivery.json` and `compatibility.json`. No previous hash of the four changed game sources remains anywhere under `src/` or `docs/`. The spans registry SHA-256 `21e51b9b…01b1` appears three times in verification `required-cases.json`. The 34 `moduleSha256` rows still equal `cases/census.cjs`. The `content.cjs:348` literal is a checked constant, enforced by `SUPPORT_SOURCE_IDENTITY` and `asset-bindings --check`. |
| 8 | Predicates reject unsettled, clipped or single-draw evidence | **Pass for the delta, with NR-01 open.** Every solo and LAN picture goes through `settledView`. The clip gate covers every observed run text layer. Headless and LAN spans fail closed on gaps. The solo handover span still reads the rolling buffer (NR-01). |

### Questions (not defect findings)

- **Q1** D1 and D2 could both be closed if diagnostics published the local run-action sequence the game last allocated, per kind, as a read-only observation. A physical Ctrl+click, food key or attack would then bind exactly. The contested withdrawal could also branch on whether guest 2 actually submitted a request instead of inferring it from the resting draw. Is that worth adding?
- **Q2** The guest installs an `action-result` only when its sequence is at least the current feedback's (`FoundationCoordinator.GuestPublication.cs:146-149`). If the result of a later workspace request arrived before a submitted action's result, the exact receipt would never appear, and the driver would time out rather than mismatch. Does the host guarantee that results arrive in submission order on one connection?
- **Q3** GR-08 names the equipment slots. Grid item buttons, quick slots and HUD tiles are also icon-only and still have only tooltips. Does UI-SPEC line 132 require an `AccessibilityName` on them too, or does Godot 4.7's tooltip fallback meet it?
- **Q4** Gap margins: the retained headless streams in `.local/runs/game-tests/069f23d0…` and `045430ad…` show about 115–160 rows/s and no frame gaps. The 256-row buffer therefore holds about 1.6 s headless, or about 1 s at a 240 Hz rendered refresh. The longest unpolled waits in the delta are a few input acknowledgements, so a `FRAME_SPAN_GAP` should not fire spuriously. If one ever does, read from recorded byte offsets instead of enlarging the timeouts.

### Checks actually run

| Command | Result |
| --- | --- |
| `node --test --test-isolation=none src/godot-game/tests/scenarios/phase06-drivers.test.cjs` | 70 pass, 0 fail, 0 skip |
| `node --test --test-isolation=none src/godot-game/tools/verification/bindings.test.cjs` | 21 pass, 0 fail |
| `node --test --test-isolation=none src/godot-game/tools/game-tests/runner.test.cjs` | 9 pass, 0 fail |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings 860bb9348054 rows=612 checked=301 sourceStages=19 callers=6 repositorySha256=88a5db9885effea21a17273beff4b69cec535d06577145c2526ba7d63c5c6c29` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 22 changed, 22 added; sourceInputsSha256 d58431d3d7716635892c30c54af80000f87cd3cb4d2268f57c249e7672e46eab` |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| `git diff --check 25470d0..HEAD -- . ':!.planning'` | No output |
| SHA-256 and byte counts (Node `crypto`) over the clean tree, plus a pin-location search under `src/` and `docs/` | Every pin listed in check 5 matches. No stale previous hash of the changed game sources remains. |
| `_presenters` count against `ContentNativePermissionTests` `[InlineData]` (Node parse of base and HEAD) | 373 → 372 presenter rows (only `KeepHintClosed()` removed). 252 inline rows, all still present in the policy set. |
| Retained headless frame streams (read-only) | About 115–160 rows/s, no frame-number gaps |

### Evidence limits

- No Godot process, build, xUnit, rendered, LAN, inspection or packaged run was launched. The C# changes were judged from source, their callers and the GodotSharp 4.7.2 XML docs. That the code compiles is inferred from the fixer's game-tests history in the commit messages, which the reviewer did not re-run. The `FoundationLanPermissionTests` switch and the `AccessibilityName` setter were not executed.
- The frame-rate margins in Q4 come from retained earlier runs on this machine. The rendered refresh rate depends on the display.
- The D2 likelihood is a judgment from the scenario order, not a measured distribution.
- This re-review does not replace the phase-end rendered evidence or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or the review of 0e8b859)_

## Gap-repair re-review 2 (2026-11-27)

**Reviewed revision** `607ce09b6d4350abd64c2d55801e59fdf82d833d` (clean tree)

**Fix-delta range** `f177954..607ce09`. The cumulative base stays `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d`. `f177954` is the commit that recorded the re-review of `860bb93`. The four fixer commits are 24d7de9 (NR-01), d5b2566 (NR-02), 9285731 (current-replay rebind) and 607ce09 (ac-08 rebind).

**Depth** Deep. The reviewer followed every changed symbol to its callers and consumers, including some outside the 6 files:

- `native.contiguous` / `contiguous()` and `framesAfter()` in `phase06-headless.cjs:185-204`, and how solo now gets `native` (`phase06-solo.cjs:5`, the module that `phase06-rendered.cjs:9` already loads; there is no require cycle)
- the shared 256-row reader `lines()`/`draws()` and `until()` (`lan-checks/rendered.cjs:9-32`), and `capture()` (`:68-82`)
- `run.picture`, `committed`, `after`, `choose`, `control`, `click` and `settledView` (`phase06-rendered.cjs:32-46,71-138,243-257`), which decide when a `shot` predicate, and so the span poll, runs
- the draw observer's numbering and write order (`FoundationDrawObserver.cs:67-80,254-261`): `_frame++` on every draw, the `draws.ndjson` row appended before the capture JSON is published
- the LAN `transferring` span used as the model (`phase06-lan.cjs:263-275`)
- `Tick`, `Deliver` and `SubmitPhase06` (`FoundationAutomation.cs:58-98,120-193`), `SubmitRunAction` and `RequestRunWorkspace` (`FoundationCoordinator.RunWire.cs:19-57,123-143`), the only `input.ack` reader (`lan-checks/network.cjs:79-86`) and its injected-action caller `action()` (`phase06-headless.cjs:252-260`), plus the workspace callers (`:339`, `:520`)
- the game-tests catalog wiring of `phase06.solo.*` (`game-tests/catalog.json:29-256`, `catalog.test.cjs`), the drivers test's helper-definition check (`phase06-drivers.test.cjs:153-170`)
- the pin consumers `ac08-bindings.cjs`, `current-replay.cjs` and `asset-bindings.cjs`, and every pin location of the changed sources under `src/` and `docs/`
- the R-10 line-length rule (`docs/code/rule-matrix.md:25`, `tools/code-rules/LineLengthAnalyzer.cs`)

**Status** Issues found: 0 P0/P1/P2 and 1 new P3 finding (NR-03), open. NR-01 and NR-02 are resolved. Deviations (a), (b), (c) and (d) are acceptable. Fixer commit messages were read as narration only. Every claim was checked against the current source.

**Reviewer** gsd-code-reviewer (fresh and independent). This reviewer did not author the repairs and did not perform any earlier review in this file.

### Files reviewed (6)

These are exactly the files from `git diff --name-only f177954..607ce09`, excluding `.planning/`:

- `docs/code/engine-generated-spans.json`
- `src/godot-game/game/foundation/FoundationAutomation.cs`
- `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`
- `src/godot-game/tests/scenarios/phase06-solo.cjs`
- `src/godot-game/tools/gameplay-checks/required-cases.json`
- `src/godot-game/tools/verification/required-cases.json`

### Dispositions of NR-01 and NR-02

| ID | Disposition | Fix commit(s) | Evidence at `607ce09` |
| --- | --- | --- | --- |
| NR-01 | **Resolved** | 24d7de9 | `since()` (`phase06-solo.cjs:283-287`) builds `native.contiguous(() => draws(peer), 'drawFrame', previousDraw.drawFrame + 1)`, so the span starts on the frame after the reference draw, and a missing first row throws `FRAME_SPAN_GAP` (`phase06-headless.cjs:189-200`). It reads once at once, while the reference is still in the 256-row buffer. The near span is anchored on `gate.draw` (:255) and the distant span on `dead.draw` (:300), both before `run.choose(... 'Respawn')` (:256, :301). `nearSpan()` / `farSpan()` is the first conjunct of the `life-transfer` and `life-distant-cut` predicates (:257, :302), so `after()` polls it on every latest draw it evaluates during the Respawn, handover and match wait (`phase06-rendered.cjs:71-80`). `picture()` polls it once more after the capture (:251), and `handover()` polls it a final time (:291). `until()` does not catch predicate errors (`rendered.cjs:27-32`), so a gap fails the case. The upper bound is correct: the observer appends the `draws.ndjson` row before it publishes the capture JSON (`FoundationDrawObserver.cs:259-261`), so when `capture()` returns, the row for `lastDraw.drawFrame` is already in the file, and `handover()` keeps `drawFrame <= lastDraw.drawFrame` (:291). The span is therefore gap-free from reference+1 through the captured draw, or the case fails. `phase06-drivers.test.cjs:432-447` pins the `+ 1` anchor, the initial read, the order "span, then Respawn, then the shot", the span as the first predicate conjunct, the `<= lastDraw.drawFrame` bound, and the absence of any `draws(peer).filter`. A mutation run of those assertions against eight altered copies of the solo source killed all eight: no `+ 1`, no initial read, poll moved behind other conjuncts, span created after Respawn, no upper bound, wrong reference, rolling-buffer read, tail slice. A behavioral run of the extracted `since`/`handover` over synthetic buffers confirmed the start frame, the bound, and `FRAME_SPAN_GAP` on a dropped first row and on a roll-over between polls. |
| NR-02 | **Resolved** at the two cited summaries. A sibling comment in the only reader still states the older wording (NR-03). | d5b2566 | `Tick` (`FoundationAutomation.cs:58-61`) now says the line carries "the sequence a DEBUG phase06 run action allocated, if any; never for a workspace request, even a guest's". `SubmitPhase06` (:178) says "Null when refused; else the allocated run-action sequence, or 0 for any workspace request." Both match the code. `phase06-action` returns `SubmitRunAction(...)?.sequence` (:188-191). That value is always `++_sequence` > 0, on host and guest (`RunWire.cs:32,54,58`), and `Tick` writes it as the second number (:95-97). `phase06-workspace` returns `0` whenever `RequestRunWorkspace` succeeds, on host (`RunWire.cs:131-136`) and on guest, where a `workspace` run action is allocated but not reported (:138-142). So `Tick` writes the request sequence alone. A refusal (`null`) falls through to `DRIVER_ACTION` (:164-171), and no ack is written. Other actions return 0. The change touches only two `///` lines (git diff), and both are 120 characters or fewer (118 max). |

### Verdicts on fixer deviations

| ID | Verdict | Reason |
| --- | --- | --- |
| (a) Shared `since()` that reads once immediately and fails closed with `FRAME_SPAN_GAP` | **Acceptable** | The immediate read is needed. `contiguous()` keeps only rows it has seen. Without that first read, the span would begin collecting only at the first predicate evaluation, after the `choose` lookup and the click acknowledgement, and the earliest rows could already be gone. With the read, the rows are captured while the reference is still buffered, and a lost row surfaces as a gap error rather than a short span. One helper serves both handovers, so the two cannot drift. It matches the LAN pattern (`phase06-lan.cjs:263`), and the drivers test pins its exact shape. |
| (b) A capture longer than the 256-row buffer fails loudly (`FRAME_SPAN_GAP`) instead of passing falsely; LAN `transferring` has the same exposure | **Acceptable** | The unpolled windows are: `choose` (a lookup of the already-visible Respawn button plus one acknowledged click), any draws where `settledView` or the `World` precondition stops `after()` before the predicate, and `capture()` (one main-thread `SavePng` plus PNG validation). They are short compared with the buffer, which lasts about 1 s at a 240 Hz refresh (re-review Q4). If one ever overflows, the case fails with a named error; it cannot judge a partial span. LAN `transferring` (`phase06-lan.cjs:263-267`) behaves the same way. Q1 below names the structural fix if the error ever fires. |
| (c) NR-02 comment-only: guest workspace sequences are still not reported in `input.ack` | **Acceptable** | NR-02 offered that option. No caller needs the number: `phase06-headless.cjs:339,520` ignore the workspace result, and `action()` is the only consumer of a reported sequence (:252-260). The writer contract now states the behavior exactly. Reporting the guest number later would be an additive change to an optional field the reader already parses (`network.cjs:84`). The remaining gap is the reader's own comment (NR-03). |
| (d) Pre-existing lines over 120 characters left alone; new lines are 120 characters or fewer | **Acceptable**, with one correction to the narration | Both halves hold. Comparing HEAD with `f177954` line by line, every line over 120 is unchanged: `phase06-solo.cjs:164,213,232` (121, 121, 123), and also `phase06-drivers.test.cjs:139,206,311,313,661` (125, 121, 126, 126, 121), which the fixer did not mention. The fixer cited 164, 213 and 232 for both files, but those are the solo lines only. The added lines are at most 115 characters (solo), 120 (drivers) and 118 (`FoundationAutomation.cs`). The project's only enforced length rule is R-10 / SCR0007, a Roslyn analyzer for "Project-owned C# and configuration" (`rule-matrix.md:25`, `LineLengthAnalyzer.cs:9-19`). `.editorconfig` sets no limit for `.cjs`. The long `.cjs` lines break no enforced rule, and the C# change stays within SCR0007. |

### New findings

#### NR-03: The `input.ack` reader still states the acknowledgement contract that NR-02 corrected

**Severity** INFO · P3 · **Disposition** open (not accepted: a one-line fix, and it is the consumer side of the contract NR-02 just corrected)

**File** `src/godot-game/tools/lan-checks/network.cjs:82`. This line is pre-existing and outside the delta, but it is the only reader of the contract the delta corrected.

**Trigger** The comment above the only `input.ack` parser says: "The ack line names this request's sequence, then the run-action sequence a DEBUG phase06 action submitted, if any." That is word for word the `Tick` wording NR-02 found misleading. A guest `phase06-workspace` request does submit a `workspace` run action and allocate a sequence (`FoundationCoordinator.RunWire.cs:138-142`), but the ack never reports it (`FoundationAutomation.cs:181-186`). The writer summary (:58-61) now says so explicitly. The reader comment does not.

**Consequence** The writer and the reader document different contracts. Someone extending a driver reads `network.cjs`, not the C# summary, and may expect `input()` to return the guest workspace sequence. They would get `null`, which `action()`-style checks reject with `Number.isSafeInteger`, or they would fall back to kind matching. No current caller is affected.

**Rule** `docs/code/review-checklist.md:7` (comments explain intent and describe actual behavior). `docs/workflow/code-review.md` step 5 (accurate evidence). This is the same rule as NR-02.

**Fix** Reword `network.cjs:82` to match the writer, for example: `// The ack line names this request's sequence, then the sequence an injected phase06-action allocated, if any; never one for phase06-workspace, even a guest's.` Then rerun `ac08-bindings.cjs --write`/`--check` if the repository digest covers the file.

### Re-confirmed 06-24 Task 2 checks touched by the delta

| # | Check | Result |
| --- | --- | --- |
| 3 | F13 receipts matched exactly, without retries | **Pass (unchanged).** The delta changes no executable code on the receipt path. `Deliver`/`SubmitPhase06` are byte-identical apart from the two summaries. |
| 5 | Rebound pins derived, not hand-edited | **Pass.** `ac08-bindings.cjs --check`, `current-replay.cjs --check` and `asset-bindings.cjs --check` all pass on HEAD. The recomputed SHA-256 of `FoundationAutomation.cs` is `718cee23…8e40` (8539 bytes). It appears once in verification `required-cases.json` and twice in `engine-generated-spans.json`: the hashed input list and the current `sourceSnapshots` row, whose `contentBase64` decodes byte-for-byte to the current file. The other `FoundationAutomation.cs` snapshot (`f08fd4ab…`) is a historical cohort row, unchanged by the delta. The spans registry hash `5764ed51…4ad9` equals the recomputed file hash and appears 3 times in verification `required-cases.json`. The repository digest `3c65f396…8924` appears 5 times there and once in gameplay-checks `required-cases.json`, matching the `ac08-bindings --check` output. `sourceInputsSha256` `d004298d…8463` matches the `current-replay --check` output. `sourceSetSha256` `3f36a2e8…5375` appears once. No previous value remains anywhere under `src/` or `docs/`: `FoundationAutomation.cs` `d195ee73…d702`, solo `84e5c238…5cad`, drivers `e83c68c5…07a6`, spans `21e51b9b…01b1`, repository `88a5db98…6c29`, inputs `d58431d3…6eab`, source set `0cd001eb…58e2`. `phase06-solo.cjs` and `phase06-drivers.test.cjs` have no hash pin (the solo row is `outside-validator` with `sha256: null`, `required-cases.json:4074-4077`). Their change reaches the pins only through the repository digest, which 607ce09 rebound after both source commits. |
| 8 | Predicates reject unsettled, clipped or single-draw evidence | **Pass.** Every solo picture still goes through `shot` → `settledView` (`phase06-solo.cjs:13-14`). Both solo handover spans are now gap-free from the reference draw through the captured draw, or they fail with `FRAME_SPAN_GAP` (NR-01). The near handover still needs at least two monotone intermediate draws (:264-268), and the distant cut is judged from the first committed transfer draw of a complete span (:304-307). Headless and LAN spans are unchanged. |

### Questions (not defect findings)

- **Q1** Both rendered handover spans (solo here, LAN `transferring`) depend on in-process polling staying ahead of a 256-row window. If a `FRAME_SPAN_GAP` ever fires on a fast display, would you rather read `draws.ndjson` from a recorded byte offset, which is bounded by file size rather than row count, than enlarge the shared buffer?
- **Q2** `handover()` keeps only draws that already show `TransferNotice` in the new epoch (`phase06-solo.cjs:292-293`, pre-existing). If the epoch changed one draw before the notice appeared, a smoothed first draw of the new epoch would be filtered out instead of failing the distant "cuts on the first committed draw" assertion. Does the spectator publish `TransferNotice` in the same snapshot that raises the epoch? If so, no change is needed.
- **Q3** The new drivers test reads the raw solo source and does not strip comments first, unlike the helper-definition test (`phase06-drivers.test.cjs:154`), so a commented copy of the pinned shape would also satisfy it. Should it use `stripped()` for consistency?

### Checks actually run

| Command | Result |
| --- | --- |
| `git rev-parse HEAD`; `git status --short` | `607ce09b6d4350abd64c2d55801e59fdf82d833d`; clean |
| `node --test --test-isolation=none src/godot-game/tests/scenarios/phase06-drivers.test.cjs` | 71 pass, 0 fail, 0 skip (70 before, plus `SoloHandover_Spans_ReadWithoutGaps`) |
| `node --test --test-isolation=none src/godot-game/tools/verification/bindings.test.cjs` | 21 pass, 0 fail |
| `node --test --test-isolation=none src/godot-game/tools/game-tests/runner.test.cjs` | 9 pass, 0 fail |
| `node --test --test-isolation=none src/godot-game/tools/game-tests/catalog.test.cjs` | 16 pass, 0 fail |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings 607ce09b6d43 rows=612 checked=301 sourceStages=19 callers=6 repositorySha256=3c65f396053327b0887116cffe58159d5da571e130188bb6be09ded4bc7a8924` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 22 changed, 22 added; sourceInputsSha256 d004298da3da1358bdcd060fe2bfe8fc94bf055abd46b3cae424530547068463` |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| `git diff --check f177954..HEAD -- . ':!.planning'` | No output, exit 0 |
| Load check: `require('phase06-solo.cjs')` | Six case keys load; `helpers.contiguous` is a function |
| SHA-256 and byte counts (Node `crypto`) of the six changed files at HEAD and the three changed sources at `f177954`, plus a pin search of every old and new value under `src/` and `docs/` | Results as listed in check 5 |
| Decode the `engine-generated-spans.json` `FoundationAutomation.cs` snapshots | The current row equals the file byte-for-byte |
| Line-length comparison of HEAD against `f177954` for the three changed sources | As listed in deviation (d) |
| Behavioral run of extracted `since`/`handover` over synthetic buffers, and a mutation run of the new drivers-test assertions (scratch scripts outside the repository, deleted afterward) | All behavioral assertions hold; 8/8 mutants killed |

### Evidence limits

- No Godot process, build, xUnit, rendered, LAN, inspection or packaged run was launched. The span polling was judged from source, a synthetic behavioral run and the observer's write order. It was not observed on a real rendered stream.
- That the comment-only C# change still compiles and passes SCR rules is inferred from its being confined to two `///` lines of 118 characters or fewer. No build was run.
- Whether polling keeps ahead of the 256-row window on a given display (deviation (b)) depends on the refresh rate and capture time. The about 1 s margin comes from the earlier re-review's Q4 measurements, not from a new run.
- This re-review does not replace the phase-end rendered evidence or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or any earlier review in this file)_

## Gap-repair re-review 3 (2026-11-27)

**Reviewed revision** `0ae513a926a0a5d78a6c7a170cd0848635de52d5` (clean tree)

**Fix-delta range** `a80595e..0ae513a`. The cumulative base stays `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d`. `a80595e` is the commit that recorded gap-repair re-review 2. The only fixer commit is 0ae513a (NR-03). It changes only `src/godot-game/tools/lan-checks/network.cjs` (`git diff --stat`: 1 file, 2 insertions, 1 deletion).

**Depth** Deep. The reviewer compared the new reader comment with every writer-side statement of the same contract and with the code behind it, and followed the reader's return value to its callers:

- the reader itself: the `input.ack` regex `/^(\d+)(?: (\d+))?\n$/` and the `{submitted: null | Number}` return (`network.cjs:79-87`)
- the writer: the `Tick` summary and the ack write (`FoundationAutomation.cs:58-61,91-97`), the `Deliver` summary and branches (`:112-175`, including the refusal fall-through to `DRIVER_ACTION` at `:169-171`), and the `SubmitPhase06` summary and body (`:177-192`)
- `SubmitRunAction` (`FoundationCoordinator.RunWire.cs:19-57`), where every non-null result carries `checked(++_sequence)` (`:32`), and `RequestRunWorkspace` (`:123-142`): it returns `true` without allocating a sequence on the host (`:131-136`), and on a guest it allocates one through `SubmitRunAction(kind: "workspace", ...)` but returns only `.HasValue` (`:138-142`)
- the callers of `input()`: `inject` (`phase06-headless.cjs:33`), `action()` (`:252-260`, the only consumer of a reported sequence, which requires `Number.isSafeInteger(submitted)`), the two `phase06-workspace` callers that ignore the result (`:339`, `:520`), the receipt-matching comment (`:206-213`), and the `network.cjs` callers `key`, `activate`, `stop`, which ignore it
- every pin that could cover `network.cjs`: `ac08-bindings.cjs`, `current-replay.cjs`, `asset-bindings.cjs`, both `required-cases.json` files, and a search of `src/` and `docs/` for the old and new file hashes

**Status** Issues found: 0 P0/P1/P2 and 1 new P3 finding (NR-04), open. NR-03 is resolved. The delta introduces no defect and no executable change. Fixer commit messages were read as narration only. Every claim was checked against the current source.

**Reviewer** gsd-code-reviewer (fresh and independent). This reviewer did not author the repairs and did not perform any earlier review in this file.

### Files reviewed (1)

This is exactly the file from `git diff --name-only a80595e..0ae513a`:

- `src/godot-game/tools/lan-checks/network.cjs`

### Disposition of NR-03

| ID | Disposition | Fix commit | Evidence at `0ae513a` |
| --- | --- | --- | --- |
| NR-03 | **Resolved** | 0ae513a | The reader comment (`network.cjs:82-83`) now says: "The ack line names this request's sequence, then the run-action sequence a DEBUG phase06 run action allocated, if any; never for a workspace request, even a guest's." That matches the `Tick` summary (`FoundationAutomation.cs:59-60`) almost word for word and matches the code. (1) **When the second number appears.** `Tick` writes `sequence + " " + submitted` only when `submitted > 0`, else the sequence alone, always ending with `\n` (`:95-97`). That is the shape the regex accepts. (2) **Which requests produce it.** `submitted` is non-zero only from the `#if DEBUG` `phase06-action` branch (`:162-167`). `SubmitPhase06` returns `SubmitRunAction(...)?.sequence` (`:188-190`), which is `++_sequence` > 0 on host and guest (`RunWire.cs:32,41,54,58`). Every other action returns 0 (`:147`, `:152`, `:174`). A release build has no such branch, which the comment's "DEBUG" covers. (3) **Workspace requests never produce it.** `phase06-workspace` maps a successful `RequestRunWorkspace` to `0` (`:180-185`), on the host (no sequence allocated, `RunWire.cs:131-136`) and on a guest (a `workspace` sequence is allocated but dropped by `.HasValue`, `:138-142`). "even a guest's" names exactly that case. (4) **Refusal.** A refused request (`SubmitPhase06` returns `null`, or `SubmitRunAction` returns `null`) falls through to `DRIVER_ACTION` (`:169-171`). `Tick` propagates the throw from `Deliver` (`:91`) before `File.Delete` and the ack write (`:92-97`), so no ack line exists. The comment, which describes the ack line, makes no claim about that case, and "if any" claims nothing false. The reader then times out with `SUBJECT_TIMEOUT input ack <role>` or fails on the child's exit (`network.cjs:74-78`). (5) **Reader's own return.** `match[2]` absent gives `submitted: null`, else `Number(match[2])` (`:85`), which matches "then ..., if any". The writer never writes `0` as the second number, so no caller can see `0`. The callers' use agrees: `action()` relies on the number for `phase06-action` (`phase06-headless.cjs:254-256`), and both workspace callers discard the result (`:339`, `:520`). |

### New findings

#### NR-04: The `Deliver` summary still says it returns the run-action sequence it submitted

**Severity** INFO · P3 · **Disposition** open (not accepted: it is the last comment that still states the contract NR-02 and NR-03 corrected; see the cost note under Fix)

**File** `src/godot-game/game/foundation/FoundationAutomation.cs:112`. This line is pre-existing (1ed3aa5) and outside this delta and outside the one-file review scope. It is reported because NR-03's disposition required a comparison with the writer, and this is the writer's middle layer between `SubmitPhase06` and `Tick`. Neither NR-02 nor re-review 2 named it.

**Trigger** The summary says: "Delivers one request; returns the run-action sequence it submitted, or 0 for none." For a guest `phase06-workspace` request, `Deliver` does submit a run action: `RequestRunWorkspace` calls `SubmitRunAction(kind: "workspace", ...)`, which allocates `++_sequence` and sends it (`FoundationCoordinator.RunWire.cs:32,57-58,138-142`). But `SubmitPhase06` maps the result to `0` (`FoundationAutomation.cs:180-185`), so `Deliver` returns `0` (`:162-166`), which its summary defines as "none". The two summaries around it, `Tick` (`:59-60`) and `SubmitPhase06` (`:178`), and now the reader (`network.cjs:82-83`), all say a workspace request never reports a sequence. `Deliver` says the opposite.

**Consequence** The documentation is now consistent everywhere except at the function that actually returns the value. A maintainer who reads `Deliver` to extend the driver would believe a guest workspace already returns its sequence, or that a `0` from `Deliver` means no run action was sent. No current caller is affected: `Deliver` is `private`, and its only caller `Tick` documents and implements the actual behavior.

**Rule** `docs/code/review-checklist.md:7` (comments explain intent; the qualitative review checks that comments describe actual behavior). `docs/workflow/code-review.md:33` (P3, a minor actionable issue). This is the same rule as NR-02 and NR-03, reported once for the one remaining site.

**Fix** Reword `:112` to match `:178`, within the 120-character SCR0007 limit, for example:

```csharp
    /// <summary>
    /// Delivers one request; returns the sequence a DEBUG phase06 run action allocated, else 0, always for a workspace.
    /// </summary>
```

Cost: `FoundationAutomation.cs` is hash-pinned (verification `required-cases.json` and the `engine-generated-spans.json` `sourceSnapshots` row), so the change needs the same rebinding as d5b2566: `ac08-bindings.cjs --write` / `current-replay.cjs --write`, then `--check`. If that cost is judged out of proportion for a `private` summary, accepting NR-04 explicitly as non-blocking is a reasonable alternative. The reviewer leaves that decision to the phase owner and records it as open.

### Questions (not defect findings)

- **Q1** A refused DEBUG phase06 request produces no ack line at all. `Tick` throws `DRIVER_ACTION` and leaves `input.request` in place, so the reader waits until its deadline (`SUBJECT_TIMEOUT input ack <role>`), unless the throw ends the child first. The new comment is accurate, because it describes only the ack line. Would you like the reader comment, or the `Tick` summary, to also say "a refused request is never acknowledged", so a driver author expects a timeout rather than `null`? This is optional and not a defect.

### Checks actually run

| Command | Result |
| --- | --- |
| `git rev-parse HEAD`; `git status --porcelain` | `0ae513a926a0a5d78a6c7a170cd0848635de52d5`; clean (no output) |
| `git log --oneline a80595e..HEAD`; `git diff --stat a80595e..HEAD`; `git diff a80595e..HEAD` | One commit, 0ae513a. One file, `network.cjs`, 2 insertions and 1 deletion. The only change is the `//` comment at `:82` becoming `:82-83`. |
| `git diff --check a80595e..HEAD` | No output, exit 0 |
| `node --check src/godot-game/tools/lan-checks/network.cjs`; `require()` of the module | Syntax OK; 15 exports load, `input` is a function |
| Comment-stripped comparison (Node) of `network.cjs` at `a80595e` and HEAD, with every whole-line `//` comment removed | Identical (stripped SHA-256 prefix `daccb3f4bf0dfc26`). The file SHA-256 changed from `285b89d6…2de9` (28386 bytes) to `2259e22c…7bc9` (28442 bytes). |
| Line lengths (Node) | New `:82` is 115 characters, new `:83` is 59 (the old `:82` was 119). The file has 36 lines over 120 before and after the delta, and none is new. R-10 / SCR0007 is a Roslyn analyzer for project-owned C# and configuration (`docs/code/rule-matrix.md:25`), so it does not apply to `.cjs`. Observation only. |
| Pin search: `grep -rl` of both `network.cjs` hash prefixes under `src/` and `docs/`; reading the verification `required-cases.json` row | No match. The row (`required-cases.json:5931-5935`) is `kind: outside-validator`, `sha256: null`, so no hash pin covers the file. |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings 0ae513a926a0 rows=612 checked=301 sourceStages=19 callers=6 repositorySha256=3c65f396053327b0887116cffe58159d5da571e130188bb6be09ded4bc7a8924`. This is the same repository digest as at `607ce09`, so the digest does not cover `network.cjs` and nothing needed rebinding. |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 22 changed, 22 added; sourceInputsSha256 d004298da3da1358bdcd060fe2bfe8fc94bf055abd46b3cae424530547068463` (unchanged) |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| `node --test --test-isolation=none src/godot-game/tests/scenarios/phase06-drivers.test.cjs` (loads `network.cjs`) | 71 pass, 0 fail, 0 skip |
| `git blame -L 112,112` and `-L 58,61` of `FoundationAutomation.cs` | `:112` comes from 1ed3aa5, unchanged by d5b2566, which rewrote only `:60` (and `:178`) |
| Read-only searches of `//` comments that mention sequence or ack in `FoundationAutomation.cs`, `FoundationCoordinator.RunWire.cs`, `phase06-headless.cjs` and `network.cjs` | `:112` is the only remaining statement that disagrees with the corrected contract |

The scratch copy of the pre-delta `network.cjs` was written outside the repository and deleted afterward.

### Evidence limits

- No Godot process, build, xUnit, rendered, LAN, inspection or packaged run was launched. The writer behavior was judged from source only.
- What happens to the child process after `Tick` throws `DRIVER_ACTION` (logged or fatal) was not traced beyond `Tick`. Q1 and the refusal part of the NR-03 evidence rely only on the ack not being written, which is visible in `Tick`.
- The fixer's reported runs at 0ae513a (101/101 node tests, game-tests `ebdc80a0` 21/21 no-window with nested lan-checks `969d44dd` 20/20) were not repeated, apart from the drivers test above. They are narration, not evidence used here.
- This re-review does not replace the phase-end rendered evidence or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or any earlier review in this file)_

## Gap-repair re-review 4 (2026-11-27)

**Reviewed revision** `ad960f33e223da15e75fcda294c3cb57114fc51c` (clean tree)

**Fix-delta range** `5f7ca93..ad960f3`. The cumulative base stays `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d`. `5f7ca93` is the commit that recorded gap-repair re-review 3. The fixer commits are 1e8c124 (NR-04, `FoundationAutomation.cs` only: 5 insertions, 1 deletion), 898a85d (current-replay rebind: `engine-generated-spans.json` and verification `required-cases.json`) and ad960f3 (ac-08 rebind: both `required-cases.json` files).

**Depth** Deep. The reviewer compared the two new summaries with the code behind every branch they describe and searched the whole tree for other statements of the same contract:

- the writer: `Tick` (`FoundationAutomation.cs:58-99`), `Deliver` (`:113-179`), `SubmitPhase06` (`:181-196`), and the only caller of `Tick`, `FoundationRoot._Process` (`FoundationRoot.cs:137-143`, DEBUG only)
- every sequence allocation reachable from `Deliver`: `SubmitRunAction` (`FoundationCoordinator.RunWire.cs:19-57`, `checked(++_sequence)` at `:32`), `RequestRunWorkspace` (`:123-142`), `ObserveLethalAttack` and `FixtureAction` (`FoundationCoordinator.cs:216-254`, allocations at `:221` and `:249`), and the counter's only reset (`FoundationCoordinator.Lifetime.cs:150`)
- the reader and its callers: `input()` (`lan-checks/network.cjs:79-87`), `stop()` (`:106-113`), `action()` and `receipt()` (`phase06-headless.cjs:206-260`), the fixture callers (`phase06-headless.cjs:400-423`, `phase06-solo.cjs:236-298`, `phase06-lan.cjs:199`) and `game-tests/headless.cjs:196` (`spectator-proof-lethal`)
- the pins: the decoded `engine-generated-spans.json` snapshot rows, every occurrence of each old and new hash under `src/` and `docs/`, and the three `--check` tools

**Status** Issues found: 0 P0/P1/P2 and 1 new P3 finding (NR-05), open. NR-04 is resolved. The delta changes no executable code, and every re-derived hash matches its check. Fixer commit messages were read as narration only. Every claim was checked against the current source.

**Reviewer** gsd-code-reviewer (fresh and independent). This reviewer did not author the repairs and did not perform any earlier review in this file.

### Files reviewed (4)

These are exactly the files from `git diff --name-only 5f7ca93..ad960f3`:

- `docs/code/engine-generated-spans.json`
- `src/godot-game/game/foundation/FoundationAutomation.cs`
- `src/godot-game/tools/gameplay-checks/required-cases.json`
- `src/godot-game/tools/verification/required-cases.json`

### Disposition of NR-04

| ID | Disposition | Fix commit(s) | Evidence at `ad960f3` |
| --- | --- | --- | --- |
| NR-04 | **Resolved** for its trigger. A wider wording gap shared by the same contract statements remains (NR-05). | 1e8c124, rebound by 898a85d and ad960f3 | The `Deliver` summary (`FoundationAutomation.cs:113-116`) now says: "returns the run-action sequence a DEBUG phase06 run action allocated, else 0, also for every workspace request, even a guest's; a refused request throws DRIVER_ACTION." (1) **Non-zero return.** Only the `phase06-action` branch can return non-zero (`:166-171`). `SubmitPhase06` returns `SubmitRunAction(...)?.sequence` (`:192-195`), which is `checked(++_sequence)` > 0 (`RunWire.cs:32`; `_sequence` starts at 0 and is only reset to 0, `FoundationCoordinator.Lifetime.cs:150`). (2) **Workspace.** A successful `phase06-workspace` maps to `0` (`:185-190`), on the host (no allocation, `RunWire.cs:131-136`) and on a guest (a `workspace` sequence is allocated and dropped by `.HasValue`, `:138-142`). "also for every workspace request, even a guest's" states exactly that, which was the NR-04 trigger. (3) **Refusal.** A `null` from `SubmitPhase06`, a `false` from `ObserveLethalAttack` or `FixtureAction`, an unknown action and a release build all fall through to `throw new InvalidOperationException("DRIVER_ACTION")` (`:173-176`). The summary now agrees with the `Tick` summary (`:59-60`), the `SubmitPhase06` summary (`:182`) and the reader (`network.cjs:82-83`) on the workspace case. The new `Tick` clause (`:61`), "A refused request throws DRIVER_ACTION before any ack is written and stays in input.request", is accurate: `Deliver` runs at `:92` before `File.Delete` (`:93`) and the ack write (`:96-98`), so a throw leaves the file in place and writes nothing. This answers re-review 3 Q1, with the qualification in Q1 below. Both summaries sit outside member bodies, and the changed lines are 118, 118, 100, 17, 116, 88 and 18 characters long (SCR0007 limit 120). |

### New findings

#### NR-05: The ack contract names the workspace request as the only unreported allocation, but `fixture-attack` and `spectator-proof-lethal` also allocate a run-action sequence that `Deliver` drops

**Severity** INFO · P3 · **Disposition** open (not accepted; a phase-owner acceptance is a reasonable alternative, see the cost note under Fix)

**File** `src/godot-game/game/foundation/FoundationAutomation.cs:59-60` and `:114-115`, `src/godot-game/tools/lan-checks/network.cjs:82-83`, and `src/godot-game/tests/scenarios/phase06-headless.cjs:207-208`. The `:114-115` wording is new in 1e8c124. The others are pre-existing (d5b2566, 0ae513a, 1ed3aa5), but they state the same contract that 1e8c124 says it swept.

**Trigger** All four comments define the reported sequence as the one "a DEBUG phase06 run action allocated" (or "a DEBUG phase06 action", headless `:207-208`), and the three writer and reader comments name the workspace request as the only exception. Two other DEBUG branches of `Deliver` also allocate a run-action sequence and then return `0`:

- `fixture-attack` is gated by `OwnedPhase()`, which requires `KZ_PHASE06_OWNED` (`FoundationAutomation.cs:20-30,153-157`). `FixtureAction` allocates `checked(++_sequence)`, dispatches it through `DispatchBoundRunAction` with the run key `(survivor, generation, sequence)` and publishes it as `RunActionFeedback` (`FoundationCoordinator.cs:249-253`). `Deliver` then returns `0` (`:156`), so the ack carries the request sequence alone.
- `spectator-proof-lethal` allocates `checked(++_sequence)` for a `proof-lethal` run action through `session.DispatchRunAction` (`FoundationCoordinator.cs:216-222`), and `Deliver` returns `0` (`:151`). It is not phase06-gated, so it falls outside "phase06" but not outside "run action".

Read literally, "returns the run-action sequence a DEBUG phase06 run action allocated, else 0" is false for `fixture-attack`: it is a DEBUG, phase06-owned run action, it allocated a sequence, and `Deliver` returned `0`. The intended meaning, which every earlier review used, is "the `phase06-action` request branch". The text never names that branch.

**Consequence** The comments describe a different contract from the code for one phase06 action. A driver author who passes the `input()` result of a `fixture-attack` as `submitted` to `receipt()` gets `null`. `receipt()` then silently falls back to kind matching (`phase06-headless.cjs:235-236`) instead of exact-sequence matching, which is the F13 interleaving risk that the exact-sequence path exists to avoid. No current caller is affected: every `fixture-attack` and `spectator-proof-lethal` caller discards the result (`phase06-headless.cjs:400,409`, `phase06-solo.cjs:236,249,298`, `phase06-lan.cjs:199`, `game-tests/headless.cjs:196`).

**Rule** `docs/code/review-checklist.md:7` (comments explain intent; the qualitative review checks that comments describe actual behavior). `docs/workflow/code-review.md:33` (P3, a minor actionable issue). This is the same rule as NR-02, NR-03 and NR-04.

**Fix** Name the request action instead of describing it, at all four sites at once, within the 120-character SCR0007 limit for the C# lines. For example:

```csharp
    /// Delivers one owned input request and acknowledges it with one newline-terminated line: the request's sequence,
    /// then the sequence an injected phase06-action allocated, if any; never for any other action, even one that
    /// allocates a sequence (a guest's phase06-workspace, fixture-attack, spectator-proof-lethal).
```

```csharp
    /// <summary>
    /// Delivers one request; returns the sequence an injected phase06-action allocated, else 0, also when another
    /// action allocated one (a guest's phase06-workspace, fixture-attack, spectator-proof-lethal).
    /// </summary>
```

Apply the same wording to `network.cjs:82-83` and change "a DEBUG phase06 action names it" to "an injected phase06-action names it" at `phase06-headless.cjs:207-208`. Cost: `FoundationAutomation.cs` is hash-pinned, so the change needs the same `current-replay.cjs` / `ac08-bindings.cjs` rebinding as 898a85d and ad960f3. If the phase owner judges that out of proportion for a DEBUG driver comment with no affected caller, an explicit acceptance of NR-05 as non-blocking is reasonable. The reviewer records it as open.

### Questions (not defect findings)

- **Q1** The new `Tick` clause is accurate, but "refused" applies to one delivery only. `Tick` runs on every DEBUG `_Process` frame (`FoundationRoot.cs:141-143`). Nothing in `src/` installs an exception handler (no `UnhandledException` hook), and the Godot .NET glue logs an exception thrown from `_Process` and keeps calling it. So the request that stays in `input.request` is re-delivered on every later frame. That has two effects. First, a transient refusal (for example `Ready` false, or generation 0 in `SubmitRunAction`, `RunWire.cs:21-30`) is acknowledged later, once a re-delivery succeeds. Re-review 3 Q1's premise, "the reader waits until its deadline", holds only for a permanent refusal. Second, `FixtureAction` and `ObserveLethalAttack` refuse after they have allocated and dispatched (`FoundationCoordinator.cs:218-222,249-253`). A refused `fixture-attack` therefore allocates and dispatches a new sequence and overwrites `RunActionFeedback` on every frame until the driver gives up. Should the clause say "and is re-delivered every frame", and should those two branches refuse before they allocate? The Godot behavior is inferred from the engine's .NET glue, not observed in a run.
- **Q2** Both summaries name `DRIVER_ACTION` as the refusal. Three other throws also leave no ack and keep the request: `DRIVER_NONCE` (`:87-90`), `DRIVER_FOCUS <target>` from a failed `phase06-focused` probe (`:158-165`), and `System.Text.Json` / `KeyNotFoundException` errors from a malformed request. No driver matches on the error name, so this is optional. Would "throws (DRIVER_ACTION for a refusal)" be clearer?

### Checks actually run

| Command | Result |
| --- | --- |
| `git rev-parse HEAD`; `git status --short` | `ad960f33e223da15e75fcda294c3cb57114fc51c`; clean (no output) before this file was edited |
| `git log 5f7ca93..ad960f3`; `git diff --stat 5f7ca93..ad960f3`; `git show --stat` of each commit | Three commits: 1e8c124 (`FoundationAutomation.cs`, +5/-1), 898a85d (spans +4/-4, verification `required-cases.json` +2/-2), ad960f3 (gameplay-checks +1/-1, verification +8/-8). Four files, 20 insertions and 16 deletions. The fixer's "swept every comment" is narration: no other source file changed. |
| `git diff --check 5f7ca93..ad960f3` | No output, exit 0 |
| Comment-stripped comparison of `FoundationAutomation.cs` at `5f7ca93` (scratch copy) and HEAD, with every `///` line removed | Identical (stripped SHA-256 `e9a79f94d58f518a98155d2c71536b2f9a20e386fd90092be00affb5972ddff8`). File SHA-256 `718cee23…8e40` (8539 bytes) became `70354e2c…cc6f` (8773 bytes). No CR characters. No line over 120. |
| `git diff --word-diff=porcelain` of the three JSON files | Only hash strings changed: the `FoundationAutomation.cs` source hash (spans x2, verification x1), the spans `contentBase64` snapshot, `sourceInputsSha256` (spans x1), `sourceSetSha256` (verification x1), the spans registry hash (verification x3: the source-set `bindings` row and both `registries.spans.sha256` rows) and `repositorySha256` (verification x5, gameplay-checks x1). |
| `sha256sum docs/code/engine-generated-spans.json` | `b663e054cebe59a3a16f1bd8e78c143eab796c482b4394df5e86da2223cfc80b`, equal to the three verification rows |
| Decode (Node, scratch script) of every `FoundationAutomation.cs` `contentBase64` row in the spans registry | `currentProducerReplay.sourceSnapshots[2]` decodes byte-for-byte to the current file (`70354e2c…`). `producerSources[4]` (`f08fd4ab…`) is the historical row, unchanged by the delta. |
| Pin search (`grep -r`) under `src/` and `docs/` | No occurrence of any old value (`718cee23…`, `5764ed51…`, `3c65f396…`, `d004298d…`, `3f36a2e8…`). New values: `70354e2c…` 3, `b663e054…` 3, `cba40be7…` 6, `8a25b7c0…` 1, `4efa0d9b…` 1. |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings ad960f33e223 rows=612 checked=301 sourceStages=19 callers=6 repositorySha256=cba40be7b2a54da393c65e9e41aede9da13d70cbc3695b92c035cb5fcbf96e51` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 22 changed, 22 added; sourceInputsSha256 8a25b7c0f301a2510752bd4c71488df2cc2ebbebf22b1395256758021395226f` |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| `node --test --test-isolation=none src/godot-game/tests/scenarios/phase06-drivers.test.cjs` | 71 pass, 0 fail, 0 skip |
| `git grep -n -i -E 'input\.ack\|input ack\|run-action sequence\|returns the run\|sequence it submitted\|acknowledg' -- src docs` (JSON excluded), plus a read of every hit on the `input.ack` path | The only statements of the ack and sequence contract are `FoundationAutomation.cs:59-61,114-115,182`, `network.cjs:82-83` and `phase06-headless.cjs:207-208,256`. `:182` and `:256` match the code. The other four carry NR-05. `network.cjs:109` (exit before the ack on Quit) is hedged with "can", and `stop()` does not wait for that ack. The other hits are unrelated acknowledgements (native input, quit, baseline, capture publication). |
| `git blame` of `FoundationAutomation.cs:148-157` and `phase06-headless.cjs:206-209` | The `fixture-attack` and `spectator-proof-lethal` branches (9f3c923, cc7a890) and their `return 0` (1ed3aa5) predate the delta. The headless wording comes from 1ed3aa5. |

The scratch copy of the pre-delta `FoundationAutomation.cs` and the decode script were written outside the repository and deleted afterward.

### Evidence limits

- No Godot process, build, xUnit, rendered, LAN, inspection or packaged run was launched. The writer behavior was judged from source only.
- That the comment-only C# change still compiles and passes the SCR rules is inferred from the identical comment-stripped file and the line lengths. No build was run.
- The per-frame re-delivery in Q1 relies on the Godot .NET glue logging and continuing after an exception thrown from `_Process`. It was not observed in a run.
- The fixer's reported runs were not repeated, apart from the checks above. They are narration, not evidence used here.
- This re-review does not replace the phase-end rendered evidence or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or any earlier review in this file)_

## Gap-repair re-review 5 (2026-11-27)

**Reviewed revision** `c2d24563389c22628deb301dda4f4d2a8e791997` (clean tree)

**Fix-delta range** `ab9df14..c2d2456`, source commit c2d2456. The cumulative base stays `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d`. `ab9df14` is the commit that recorded gap-repair re-review 4. The three fixer commits are:

- 3470f15 (NR-05): rewrites the `Tick` summary (`FoundationAutomation.cs:58-63`) and the `Deliver` summary (`:114`, now one line), the reader comment in `lan-checks/network.cjs:82-84`, and the receipt comment in `phase06-headless.cjs:207-208`. Only comment lines change.
- 2b2cd34 (current-replay rebind): `engine-generated-spans.json` (the `FoundationAutomation.cs` source hash twice, the `currentProducerReplay.sourceSnapshots` `contentBase64` row, `sourceInputsSha256`) and verification `required-cases.json` (the source hash row, `sourceSetSha256`, the spans registry hash in the source-set `bindings` row and both `registries.spans.sha256` rows).
- c2d2456 (ac-08 rebind): `repositorySha256` in both `required-cases.json` files (verification x5, gameplay-checks x1, including the `core.permissions` caller row).

`git diff --stat ab9df14..c2d2456`: 6 files, 25 insertions, 26 deletions.

**Depth** Deep. The reviewer checked every clause of the four rewritten comments against the code behind it, and searched `src/` and `docs/` for any other statement of the `input.request` / `input.ack` contract:

- the writer, in execution order: `Tick` (`FoundationAutomation.cs:64-100`), with the early returns (`:69-84`, including the `IOException` swallow in `ReadRequest`, `:102-112`), `JsonDocument.Parse` (`:86`), the nonce check that throws `DRIVER_NONCE` (`:88-91`), `Deliver` (`:93`), `File.Delete` (`:94`), the `sequence` read (`:95-96`) and the ack write (`:97-99`)
- every `Deliver` branch (`:115-177`): the plain native actions that fall through to `return 0` (`:120-144,176`), `spectator-proof-lethal` (`:146-150`), `fixture-attack` / `fixture-step` (`:151-155`), `phase06-focused` and its `DRIVER_FOCUS` throw (`:156-163`), `phase06-action` / `phase06-workspace` (`:164-169`) and the `DRIVER_ACTION` fall-through (`:171-174`); and `SubmitPhase06` (`:180-194`)
- every sequence allocation those branches reach: `SubmitRunAction` (`FoundationCoordinator.RunWire.cs:19-59`, `checked(++_sequence)` at `:32`, returned at `:54` on the host and `:58` on a guest), `RequestRunWorkspace` (`:123-143`), `ObserveLethalAttack` (`FoundationCoordinator.cs:216-223`, allocation at `:221`) and `FixtureAction` (`:225-254`, allocation at `:249`)
- the reader and its callers: `input()` (`lan-checks/network.cjs:79-88`), `stop()` (`:107-115`), `receipt()`, `matches()` and `action()` (`phase06-headless.cjs:206-260`), and every caller that sends `phase06-action`, `phase06-workspace`, `fixture-attack`, `fixture-step` or `spectator-proof-lethal` (`phase06-headless.cjs:254,339,400-423,520`, `phase06-solo.cjs:236-298`, `phase06-lan.cjs:199`, `game-tests/headless.cjs:196`)
- the pins: a decode of each `FoundationAutomation.cs` `contentBase64` row, every occurrence of each old and new hash under `src/` and `docs/`, the pin rows of `network.cjs` and `phase06-headless.cjs`, and the three `--check` tools

**Status** Clean: 0 P0/P1/P2/P3 findings open. NR-05 is resolved, and the delta introduces no defect. Every GR-* and NR-* finding in this file is now resolved or explicitly accepted: GR-01 to GR-09 in re-review 1 (with residuals accepted as D1 and D2), NR-01 and NR-02 in re-review 2, NR-03 in re-review 3, NR-04 in re-review 4 and NR-05 here. The delta changes no executable code, and every re-derived hash matches its check. Fixer commit messages were read as narration only. Every claim was checked against the current source.

**Reviewer** gsd-code-reviewer (fresh and independent). This reviewer did not author the repairs and did not perform any earlier review in this file.

### Files reviewed (6)

These are exactly the files from `git diff --name-only ab9df14..c2d2456`:

- `docs/code/engine-generated-spans.json`
- `src/godot-game/game/foundation/FoundationAutomation.cs`
- `src/godot-game/tests/scenarios/phase06-headless.cjs`
- `src/godot-game/tools/gameplay-checks/required-cases.json`
- `src/godot-game/tools/lan-checks/network.cjs`
- `src/godot-game/tools/verification/required-cases.json`

### Disposition of NR-05

| ID | Disposition | Fix commit(s) | Evidence at `c2d2456` |
| --- | --- | --- | --- |
| NR-05 | **Resolved** | 3470f15, rebound by 2b2cd34 and c2d2456 | All four comments now name the request action (`phase06-action`) instead of describing it as "a DEBUG phase06 run action", and the writer and reader comments list `fixture-attack` and `spectator-proof-lethal` with `phase06-workspace` as requests whose ack carries their own sequence alone. Clause by clause: (1) **"Delivers one input.request, deletes it and writes one newline-terminated input.ack line: the request's sequence"** (`FoundationAutomation.cs:59`). `Deliver` (`:93`), then `File.Delete` (`:94`), then the request's `sequence` formatted with the invariant culture (`:95-96`), written to `input.ack` and ending with `"\n"` (`:97-99`). (2) **"then, for a phase06-action request only, a space and the sequence that request allocated"** (`:60`). The second number is written only when `submitted > 0` (`:97-98`). Only the `phase06-action` / `phase06-workspace` branch can return a non-zero value (`:164-169`). Every other branch that returns does so with `0` (`:149`, `:154`, `:176`). Within that branch, `phase06-workspace` maps success to `0` (`:183-188`). `phase06-action` returns `SubmitRunAction(...)?.sequence` (`:190-193`). That value is the `checked(++_sequence)` allocated for this request (`RunWire.cs:32`) and returned at `:54` on the host and `:58` on a guest, so it is always > 0. A `null` (refused, or a kind outside the list) fails the `is { } submitted` pattern and falls through to `DRIVER_ACTION` (`:171-174`), so a reported second number always belongs to a `phase06-action` request. (3) **"Every other request, including phase06-workspace, fixture-attack and spectator-proof-lethal requests, acks its own sequence alone"** (`:60-61`). A guest `phase06-workspace` allocates a `workspace` sequence, which `.HasValue` drops (`RunWire.cs:138-142`). `FixtureAction` allocates at `FoundationCoordinator.cs:249` and `ObserveLethalAttack` at `:221`. `Deliver` returns `0` for all three (`FoundationAutomation.cs:149`, `:154`, and `:168` with the `0` from `SubmitPhase06` `:187`). This is the NR-05 trigger, and the comment now states it correctly. (4) **"An error thrown before Deliver returns (for example DRIVER_ACTION) leaves the request in place, with no ack"** (`:62`). Every throw that can happen before `Deliver` returns comes before `File.Delete` (`:94`): `JsonDocument.Parse` (`:86`), the `nonce` read and `DRIVER_NONCE` (`:88-91`), and inside `Deliver` the `GetProperty` / `GetNode` / `Deserialize` errors, `DRIVER_FOCUS` (`:161`) and `DRIVER_ACTION` (`:173`). None of them touches the file. The fixer's stated reason for the "before Deliver returns" limit also holds: the `sequence` property is first read at `:95`, after `File.Delete` at `:94`, so a missing or non-integer `sequence` would throw after the request was deleted. The clause therefore does not claim more than is true. "for example" also resolves re-review 4 Q2, which noted that only `DRIVER_ACTION` was named. (5) **`Deliver` summary** (`:114`): "returns the sequence a phase06-action request allocated, else 0." This matches (2) and (3). It no longer mentions the throw, but that is an omission, not a false statement. (6) **`network.cjs:82-84`** repeats (2) and (3) in reader terms. That matches the regex `/^(\d+)(?: (\d+))?\n$/` and the `submitted: null` / `Number(match[2])` return (`:85-86`). (7) **`phase06-headless.cjs:207-208`**, "(only a phase06-action request's input ack names it)", matches `action()`, the only caller that passes `submitted` (`:252-260`), and `matches()` (`:235-236`). The other comments on the contract are unchanged and correct: `SubmitPhase06` (`FoundationAutomation.cs:180`), `action()`'s assertion message (`phase06-headless.cjs:256`) and `stop()` (`network.cjs:110`). The changed C# lines are 120, 118, 117, 116 and 113 characters long (SCR0007 limit: at most 120, `LineLengthAnalyzer.cs:8,32`). They are all `///` lines outside member bodies, and the file has no `//` or `/* */` comment. |

### New findings

None.

### Questions (not defect findings)

- **Q1** The `Tick` summary covers errors thrown before `Deliver` returns, but not the three statements after it. If `File.Delete` throws (`:94`), the request has already taken effect, stays in place and is delivered again on the next frame, with no ack. If the `sequence` read (`:95-96`) or `File.WriteAllText` (`:97-99`) throws, the request is gone and no ack is written, so the reader times out. No current writer can cause the `sequence` case: `input()` always writes `sequence: ++peer.sequence` (`network.cjs:80-81`), and `stop()` writes a numeric one (`:113-114`). No caller passes a top-level `sequence` that the `...request` spread could override (`phase06-headless.cjs:254,339,400-423,520`, `phase06-solo.cjs:236-298`, `phase06-lan.cjs:199`, `game-tests/headless.cjs:196`). The comment states nothing false about these cases. Would you like `Tick` to read `sequence` before `Deliver`, so that only the I/O calls can fail after delivery? This is optional and not a defect.
- **Q1 of re-review 4** (a refused request stays in `input.request` and is delivered again on every frame) still applies unchanged. It is a question, not a finding.

### Checks actually run

| Command | Result |
| --- | --- |
| `git rev-parse HEAD`; `git status --short` | `c2d24563389c22628deb301dda4f4d2a8e791997`; clean (no output) before this file was edited |
| `git log --oneline ab9df14..c2d2456`; `git diff --stat ab9df14..c2d2456`; `git show 3470f15` | Three commits: 3470f15, 2b2cd34, c2d2456. 6 files, 25 insertions and 26 deletions. 3470f15 changes only comment lines in its three source files. |
| `git diff --check ab9df14..c2d2456` | No output, exit 0 |
| Comment-stripped comparison (Node, scratch script) of each source file at `ab9df14` (scratch copy) and HEAD. `///` lines were removed for C#, whole-line `//` comments for `.cjs` | `FoundationAutomation.cs` identical (stripped SHA-256 prefix `e9a79f94d58f518a`, the same prefix re-review 4 recorded). `network.cjs` identical (`daccb3f4bf0dfc26`, the same as re-reviews 3 and 4). `phase06-headless.cjs` identical (`ef60b559a50b3317`). |
| `node --check` of `network.cjs` and `phase06-headless.cjs` | Syntax OK |
| Line lengths (awk and Node) | `FoundationAutomation.cs` has no line over 120, and no CR or non-ASCII character. Changed lines: `:59` 120, `:60` 118, `:61` 117, `:62` 116, `:114` 113. `network.cjs:82-84`: 115, 117, 33. `phase06-headless.cjs:206-208`: 115, 115, 119. SCR0007 does not apply to `.cjs`. |
| `git diff --word-diff=porcelain ab9df14..c2d2456` of the three JSON files, tokens counted per file, and a filter for any changed token that is not a 64-hex hash or a base64 string | Only hash strings changed. Spans: `70354e2c…` → `73fd9078…` x2, `8a25b7c0…` → `3673e23d…` x1, `contentBase64` x1. Verification: `70354e2c…` → `73fd9078…` x1, `4efa0d9b…` → `6ace63da…` x1 (`sourceSetSha256`), `b663e054…` → `d3dc8550…` x3 (`:6216` source-set row, `:18636` and `:19697` `registries.spans.sha256`), `cba40be7…` → `a3390f2a…` x5. Gameplay-checks: `cba40be7…` → `a3390f2a…` x1 (`core.permissions` caller row, `:43`). The non-hash filter printed nothing. |
| `sha256sum` of `engine-generated-spans.json`, `FoundationAutomation.cs`, `network.cjs`, `phase06-headless.cjs` | `d3dc8550fc15b2aef5a561075f98adcd64ecc2e766555dac00125759648445aa` (equal to the three verification rows); `73fd907845107aabcb599fe8decfc1c8f878b4b0e44762f41d9d84c9f7af89ca` (8780 bytes, equal to the three source-hash rows); `3d8c430c…a328`; `d9d23bc9…7a5c` |
| Decode (Node, scratch script) of every `FoundationAutomation.cs` `contentBase64` row in the spans registry | `currentProducerReplay.sourceSnapshots[2]` decodes byte-for-byte to the current file (`73fd9078…`, 8780 bytes, `equalsCurrent=true`, and its `sha256` field agrees). `producerSources[4]` (`f08fd4ab…`, 3143 bytes) is the historical row, unchanged by the delta. |
| Pin search (`grep -r`) under `src/` and `docs/` | No occurrence of any old value (`70354e2c…`, `8a25b7c0…`, `cba40be7…`, `4efa0d9b…`, `b663e054…`), and none of the old or new `network.cjs` / `phase06-headless.cjs` file hashes (`2259e22c…`, `5a99c645…`, `3d8c430c…`, `d9d23bc9…`). Both files are `kind: outside-validator`, `sha256: null` (verification `required-cases.json:4044-4047,5932-5935`). New values: `73fd9078…` 3, `3673e23d…` 1, `a3390f2a…` 6, `6ace63da…` 1, `d3dc8550…` 3. |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings c2d24563389c rows=612 checked=301 sourceStages=19 callers=6 repositorySha256=a3390f2a554ee0d51b5346e94ecd8a710a233a89a335ecd4ceff88d10d33e90b` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 22 changed, 22 added; sourceInputsSha256 3673e23d6bfe262a005a0c9ea4495197416bceacbe79906bf14b0f544f8fb2b8` |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| `node --test --test-isolation=none src/godot-game/tests/scenarios/phase06-drivers.test.cjs` | 71 pass, 0 fail, 0 skip |
| `git grep -n -i -E 'input\.ack\|input\.request\|input ack\|run-action sequence\|acknowledg\|DRIVER_ACTION\|DRIVER_NONCE' -- src docs ':!*.json'`; a `git grep` of comments mentioning `ack`, `submitted` or `sequence` in the scenario, lan-checks, game-tests and foundation sources; a `git grep` of `docs/` and `*.md` for `phase06-action`, `phase06-workspace`, `fixture-attack`, `spectator-proof-lethal` and `driver ack` | The only statements of the ack and sequence contract are `FoundationAutomation.cs:59-62,114,180`, `network.cjs:82-84,110` and `phase06-headless.cjs:207-208,256`. All of them match the code. No document under `docs/` describes the contract. Outside `.planning/`, the other hits are unrelated acknowledgements: native input, quit, baseline, capture publication, respawn receipts and the Windows `DRIVER_ACTION` in `lan-checks/windows-input.ps1:244`, which is a different helper's error. |
| `git blame -L 58,63 -L 114,114 -L 180,180` of `FoundationAutomation.cs` | `:59-62` and `:114` come from 3470f15. `:180` comes from d5b2566 and is unchanged. |

The scratch copies of the pre-delta sources, the word diff and the decode and strip scripts were written outside the repository and deleted afterward.

### Evidence limits

- No Godot process, build, xUnit, rendered, LAN, inspection or packaged run was launched. The writer behavior was judged from source only.
- That the comment-only C# change still compiles and passes the SCR rules is inferred from the identical comment-stripped file and the line lengths. No build was run.
- Q1's statements about what happens after `Deliver` returns are read from source order. No failing `File.Delete` or malformed `sequence` was produced in a run.
- The fixer's reported runs were not repeated, apart from the checks above. They are narration, not evidence used here.
- This re-review does not replace the phase-end rendered evidence or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or any earlier review in this file)_

## Run 2 repair review (2026-11-27)

**Reviewed revision** `ea3e2ad9ff8312eea5ae3a10bbe7390e085bbdfe` (clean tree, pushed)

**Fix-delta range** `784a0c5..ea3e2ad`, source commit ea3e2ad. The cumulative base stays `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d`. The delta repairs the Run 2 failures R2-1, R2-2/R2-5, R2-3 and R2-7 recorded in `06-RENDERED-EVIDENCE.md` (invocation `a0e0ad44-adde-4344-b584-75e7f99bc5e3`). The repair commits are:

- a3769d3 (E, R2-7): `rendered.cjs` calls `validateReferences(foundation, current ? [...foundation, ...inspection] : foundation)`. The creator approved this widening of the Phase 2 resource-isolation proof. A new rejection control in `runner-fixture.cjs` strips the theme from the historical Foundation copy, and `foundation-checks.md` is updated.
- 25b5357 (C, R2-3): `FoundationDrawObserver.cs:75` looks up `WorldInput/Aim` instead of `Aim`.
- c1ac475 (D, R2-1): the inventory projection fingerprint moves into the engine-free model as `Model.Version`, `Projected` and `Stale(...)`. Each draw records its version, and close/reset clears it.
- 58c3749 (B, R2-2/R2-5): an item press counts as modified when `mouse.CtrlPressed`/`ShiftPressed` is set or `Godot.Input.IsKeyPressed(Key.Ctrl/Shift)` reports the key held (the new `Modifier`). The cause is inferred, not observed.
- 2b30e5e, ea3e2ad: mechanical rederivations (current-replay spans, the two producer `registries.spans.sha256` rows, and the ac-08 bindings including the gameplay-checks `core.permissions` caller row).

`git diff --stat 784a0c5..ea3e2ad`: 11 files, 147 insertions, 49 deletions.

**Depth** Deep.

**Status** Issues found: 0 P0/P1, 1 P2 (RR-01) and 4 P3 (RR-02 to RR-05, one of them a necessity finding), all open. The R2-1, R2-3 and R2-7 repairs hold when traced against source. The R2-2/R2-5 repair is the weak point: nothing in source or evidence shows it addresses the observed failure. Every re-derived hash matches its check. Commit messages were read as narration only. Every claim was checked against the current source.

**Reviewer** gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow at deep depth). This reviewer did not author the repairs and did not perform any earlier review in this file. Severity mapping: Critical = P0/P1, Warning = P2, Info = P3.

### Files reviewed (11)

These are exactly the files from `git diff --name-only 784a0c5..ea3e2ad`:

- `docs/code/engine-generated-spans.json`
- `docs/workflow/foundation-checks.md`
- `src/godot-game/game/foundation/FoundationDrawObserver.cs`
- `src/godot-game/game/foundation/FoundationInventoryInteraction.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.Input.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.cs`
- `src/godot-game/tests/verification/Phase06InventoryInteractionTests.cs`
- `src/godot-game/tools/gameplay-checks/rendered.cjs`
- `src/godot-game/tools/gameplay-checks/required-cases.json`
- `src/godot-game/tools/gameplay-checks/runner-fixture.cjs`
- `src/godot-game/tools/verification/required-cases.json`

### Per-commit verification

**a3769d3 (R2-7).**

- The declared, byte-identical copy rule still holds. `inspection` (`rendered.cjs:341-343`) is part of `inputs` (`:344`) whenever `current` is true. Every input is copied into `isolated-input` and hashed (`:348-357`), `validateReferences` reads the isolated copies (`:360`), and the copy hashes are re-checked at `:372-374`. The theme's own dependencies are still checked against `inspection` at `:371`.
- The historical path still rejects the theme. When `current` is false, `inspection` is `[]` and the declared set is `foundation`. The only static `res://` literals in `game/foundation/` are `Foundation.tscn:3`, `FoundationNativeRegression.cs:70`, `FoundationRoot.cs:378` and `FoundationInventoryArt.cs:31` (the theme), so the theme is the only undeclared literal and the new control's exact-message expectation (`runner-fixture.cjs:57-58`) is deterministic. The control rewrites the literal only in the temporary isolated copy (`:59-62`).
- The widening admits nothing outside the declared inspection list, but it admits the whole eight-entry list (including `inspection/Inspection.tscn` and `inspection/InspectionRoot.cs`), not only the theme. See RR-03.
- `foundation-checks.md:22` and the new comment at `rendered.cjs:366-368` are true: `current` is keyed on the `run/main_scene.asset_inspection` role (`:322`). The PASS line's "three undeclared resource controls" count is right, and its consumer (`asset-pipeline/cases/runner.cjs:81`) matches the unchanged prefix.

**25b5357 (R2-3).**

- `WorldInput/Aim` is the right node. `FoundationWorldInput.AttachWorld` (`FoundationWorldInput.cs:35-45`) adds the `WorldInput` Control to the FoundationRoot and `Aim` under it. The observer's `_root` is the same node (`FoundationRoot.cs:65`, `FoundationDiagnostics.cs:19`). `Aim` has lived under `WorldInput` since 729d651, so the bare lookup could never resolve, matching "false in all 2619 solo draws".
- The semantics match D-41. The observer reports `IsVisibleInTree()`, not existence. `WorldInput` is never hidden, so the value equals `Aim.Visible`, which `Point()` (`:172-191`) sets true only in gameplay with IT-07 in a hand, and which `Refresh` (`:117-120`), `LoseFocus` (`:89`) and `DetachWorld` clear.

**c1ac475 (R2-1).**

- Pre-repair cause confirmed from source: `_version` was updated only in `Observe` and never cleared on close, so a reopen through `Handle` drew without recording a version, and byte-identical returning windows matched the stale value.
- `Draw` now records `Projected(Version(_readback))` on every successful draw (`FoundationInventoryWorkspace.cs:221`), `Model.Close` clears it (`FoundationInventoryInteraction.cs:37`), as do `Reset` and `Release`, and `Observe` redraws on `_dirty || Stale(...)` (`:91`).
- Traces of a normal reopen, a same-frame close and reopen on the host, and a guest with a lagging readback found no missed or extra redraw. `Version` is a verbatim move of `Fingerprint`. A `Draw` that throws never records, and its `Close` clears the record. `AccessLost` does not close the model. No dangling reference to the removed helper remains.
- The new tests fail on the pre-repair tree only by not compiling. See RR-02.

**58c3749 (R2-2/R2-5).**

- D-21 placement is unchanged: `Model.Quick`, the `External is { } target && (external || Kind is "Stash")` gate and the `Send(...)` call are byte-identical. Only the modifier predicate changed.
- The engine-access policy is met: `Godot.Input.IsKeyPressed` is called inside `ItemInput`, which is registered in `EngineAccessPolicy.cs:235-236` and begins with `_gateway.RequireThread()` (`Input.cs:45`). `Modifier` is engine-free.
- No realistic new false positive was found. Godot releases pressed keys on focus-out (engine knowledge, not read from the pinned engine source). Each LAN peer is its own process with its own `Input` state. No other Ctrl binding exists in `game/`. Shift is the sprint key, but a physically held Shift already set `ShiftPressed` before this change.
- The cause remains unproven. See RR-01.

**2b30e5e, ea3e2ad (rederivations).** The word diff over the three JSON files shows only SHA-256 tokens and the four `currentProducerReplay.sourceSnapshots[].contentBase64` values. Each new hash equals the working-tree bytes (`FoundationDrawObserver.cs` `ff74fee8…`, `FoundationInventoryInteraction.cs` `bd93a079…`, `FoundationInventoryWorkspace.Input.cs` `7104189f…`, `FoundationInventoryWorkspace.cs` `dcc81383…`, `Phase06InventoryInteractionTests.cs` `b6cc48a7…`, `engine-generated-spans.json` `ba95a5a4…`), and all four decoded snapshots equal the files on disk. The historical `producerSources` rows are unchanged. No pre-delta hash of the changed files is still referenced at HEAD outside `.planning/`. The aggregates (`sourceInputsSha256`, `sourceSetSha256`, six `repositorySha256` caller rows) are confirmed by the check tools below.

### Findings

| ID | Severity | File:line | Problem | Fix |
| --- | --- | --- | --- | --- |
| RR-01 | P2 (Warning) | `src/godot-game/tests/verification/Phase06InventoryInteractionTests.cs:193-196`; `src/godot-game/game/foundation/FoundationInventoryWorkspace.Input.cs:46-68` | False statement and unobserved repair. The test summary states as fact that the rendered Ctrl-click carries no modifier flag, which was never observed (R2-2/R2-5 say the cause is not proven). Source points the other way: the driver sends Ctrl through `SendInput` (`lan-checks/windows-input.ps1:46-56`), which updates the OS key state, so `mouse.CtrlPressed` would normally already be true. `ItemInput` has four other silent no-request exits that match the symptom and are not recorded: `_pending.HasValue`, a stale drawn token against `External?.Token` (`:46`, plausible given the R2-1 stale projection in the same run), `External` null or unauthorized, and `Kind` not `Stash` (`:59`). The next run can tell neither which predicate carried a passing click nor which guard dropped a failing one. | Reword the summary to state only the rule ("A held Ctrl or Shift counts even when the click event carries no modifier flag"). Add a read-only record of the last item press, taken inside the guarded `ItemInput` and exposed to the `phase06` sample of `FoundationDrawObserver`: `{ctrlFlag, ctrlHeld, shiftFlag, shiftHeld, external, drawnToken, currentToken, pending, externalKind, branch}`, with `branch` one of `pending`, `token`, `quick`, `press`, `menu`, `no-external` or `kind`. Have the stash and conflicts scenarios report or assert it. |
| RR-02 | P3 (Info) | `src/godot-game/tests/verification/Phase06InventoryInteractionTests.cs:145-191`; wiring at `src/godot-game/game/foundation/FoundationInventoryWorkspace.cs:91,221` | The reopen tests call `workspace.Projected(...)` themselves, so they assume the Draw-time recording whose absence caused R2-1. Deleting `_model.Projected(...)` from `Draw` (`:221`) or moving it back under `Observe` leaves every test green. The tests drive the host/solo coordinator only; the guest `_guestRunReadback` path is not exercised. "Reproduce the rendered reopen" overstates what they bind. | Soften the summary to "models the reopen contract", or add a source-structure (Roslyn method-body) assertion that `Draw` records `_model.Projected(version: Model.Version(readback: _readback))` and `Observe` uses `_model.Stale(...)`, as `FoundationLanPermissionTests` already does elsewhere. Optionally add a guest-coordinator variant. |
| RR-03 | P3 (Info) | `src/godot-game/tools/gameplay-checks/rendered.cjs:369`; `src/godot-game/tools/gameplay-checks/runner-fixture.cjs:56-62` | No control shows the widened current path still rejects a Foundation `res://` literal outside the Foundation and inspection sets (for example `res://assets/ui/kingdom-zombies-icon.png`), so a further widening would pass unnoticed. The widening admits all eight inspection entries, not only the theme. The new control's only caller (`asset-pipeline/cases/runner.cjs:77`) sits after the pre-existing `rejectsMissingCompletion` break, so it does not currently run. | Add a current-path rejection control that injects `res://assets/ui/kingdom-zombies-icon.png` into the isolated `FoundationInventoryArt.cs` and expects `UNDECLARED_RESOURCE assets/ui/kingdom-zombies-icon.png`. Optionally narrow `:369` to `current ? [...foundation, 'assets/ui/InspectionTheme.tres'] : foundation`; the theme's fonts are already checked at `:371`. |
| RR-04 | P3 (Info, necessity) | `src/godot-game/game/foundation/FoundationInventoryInteraction.cs:43` | `_projected = Open ? version : null` guards a state no caller can produce: the only caller, `Draw` (`FoundationInventoryWorkspace.cs:221`), returns early unless `_layer` exists (`:197`), and `_layer` exists only while the model is open. The guard is cheap and pinned by `ProjectionVersion_Closed_RecordsNothing`. | Human scope decision: keep it as a documented model invariant, or drop the conditional together with the first two assertions of `ProjectionVersion_Closed_RecordsNothing`. |
| RR-05 | P3 (Info) | `src/godot-game/game/foundation/FoundationInventoryInteraction.cs:64-74` | The `Version` summary says it hashes views "by scope, token, header and committed row stamps", but `nearby` rows contribute their full `GetRawText()` (`:72-73`) and the `status` view is excluded (`:68`). The exclusion matters: status changes alone never cause a redraw. | Reword, for example: "Identifies the drawn views except status, by scope, token, header and committed row stamps (full rows for nearby)." |

### Notes and questions (not findings)

- **N1** The creator approved the R2-7 widening. The code widens to the whole inspection list, including the inspection scene and script, not only the theme the commit names. Confirm the approval covers that, or narrow as in RR-03.
- **N2** Foundation also loads `"res://" + path` dynamically (`FoundationAppearanceAssets.cs:71,117`, `FoundationInventoryArt.cs:97,107,125`, `FoundationRoot.cs:274`). The static literal scan cannot see these. This predates the delta.
- **N3** The new code uses `Godot.Input.IsKeyPressed` (logical keycode), while `FoundationRoot.PollKeys` and `FoundationLanPermissionTests` use `IsPhysicalKeyPressed`. For Ctrl and Shift the two agree, and `Key.Ctrl` matches either Ctrl key.
- **N4** `draw.crosshair` proves visibility only. A scenario that wants the crosshair at the cursor would also need `Aim.Position` against the cursor.
- **N5** Project rules: no changed C# line exceeds 120 characters; no comments inside member bodies (the new XML docs sit on members); new calls use named arguments; the new test names follow Method_State_Expected; `ItemInput` stays under the body-length limit.
- **Modifier observation.** The brief asked whether a read-only observation of the item-press modifier state should be added so the next on-screen run proves the cause. The reviewer judged that it should and made it part of the RR-01 fix.

### Checks actually run

| Command | Result |
| --- | --- |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings ea3e2ad9ff83 rows=612 checked=301 sourceStages=19 callers=6 repositorySha256=7998eb1180c9e2af3b055dc69d2daa73947e0c00440efc82bf01ed3014727ac7` (exit 0) |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 22 changed, 22 added; sourceInputsSha256 54043277453bf0fc44e9e47344d4d1a13c5d1ba3e4bfd5f02ad42fc03d3be0be` (exit 0) |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` (exit 0) |
| Scratch script: SHA-256 of the six changed bound files against every spans and cases row, and `contentBase64` decode with byte comparison | All current rows match; all four decoded snapshots equal the disk bytes |
| Scratch script: `git grep` at HEAD for the pre-delta hashes of `rendered.cjs`, `runner-fixture.cjs`, `foundation-checks.md` and `gameplay-checks/required-cases.json` | None referenced |
| `git diff --word-diff=porcelain 784a0c5..ea3e2ad` on the three JSON files | Only hash and `contentBase64` tokens changed |
| awk line-length check on the five changed C# files | No line over 120 characters |

The scratch scripts were written outside the repository and deleted afterward.

### Pre-existing break (out of scope)

`asset-pipeline.runner.prelaunch-source` fails in `rejectsMissingCompletion` (`src/godot-game/tools/asset-pipeline/cases/runner.cjs:14-21`). It spawns `tools/phase4/check.cjs`, which has not existed since 11a7ca3 (`src/godot-game/tools/phase4` is absent). This is not a finding against this delta. Its one effect on this delta is that the changed `runner-fixture.cjs` resource-roles control, called at `runner.cjs:77`, does not currently run (RR-03).

### Evidence limits

- Source review plus the three `--check` tools only. No Godot launch, build, xUnit, rendered, LAN or fixture run. The three new xUnit tests and the new runner-fixture control were not executed.
- The engine and Win32 claims (focus-out key release, `MK_CONTROL` on `SendInput` clicks) come from knowledge of the engine and platform, not from the pinned 4.7.2 engine source.
- The Run 2 artifacts under `.local/runs/game-tests/a0e0ad44-adde-4344-b584-75e7f99bc5e3/` were not reopened. Run facts come from `06-RENDERED-EVIDENCE.md`.
- This review does not replace the phase-end rendered evidence or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or any earlier review in this file)_

## RR repair review (2026-11-28)

**Reviewed revision** `f0890cab1a02f80371a8dc52a8fc67fbb0ce8fe6` (clean tree, pushed)

**Fix-delta range** `62952c3..f0890ca`, source commit f0890ca. The delta repairs the Run 2 repair review findings RR-01 to RR-05 (section "Run 2 repair review (2026-11-27)"). The repair commits are:

- 5dfe7a5 (RR-01): adds `Model.ItemPress` and `Model.PressBranch`. `ItemInput` builds a press record for every left or right press, stores it as `LastPress`, and dispatches on `Branch`. `FoundationRoot` passes `_inventory.LastPress` into `FoundationDiagnostics.Observe(itemPress:)`, and the DEBUG `phase06` sample carries it as `ItemPress`. Adds the `itemPress` and `explainPress` helpers to the stash and conflicts scenarios, a driver test, a branch unit test, and the Modifier test-summary rewording.
- 91c08ab (RR-02): adds a Roslyn source-binding test for the `Draw`/`Observe` projection wiring and rewords the reopen test summary.
- 20ee592 (RR-04): `Projected` assigns unconditionally. The closed-model test is renamed and now checks Close and Reset separately.
- 0a9355b (RR-05): rewrites the `Version` summary.
- ae3c5b0, f0890ca (RR-03): adds a current-path icon-reference rejection control to `runner-fixture.cjs` and calls `resource-roles` from the integrity mode. `asset-pipeline/cases/runner.cjs:16` is repointed to `src/godot-game/tools/asset-pipeline/check.cjs`. Adds one sentence to `foundation-checks.md`.
- 0057d41, ac8b369, 371a44b, ca17819: mechanical rebinding of the identity closure, asset bindings, current producer replay and ac-08 bindings.

`git diff --stat 62952c3..f0890ca`: 29 files, 342 insertions, 135 deletions.

**Depth** Deep.

**Status** Issues found: 0 P0/P1, 0 P2 and 3 new P3 findings (RR-06 to RR-08), all open. All five earlier findings, RR-01 to RR-05, are resolved. The RR-01 dispatch rewrite was traced branch by branch against `62952c3`. Apart from the two declared edges, it changes no outcome. Every rebound hash and byte count matches the bytes on disk. Commit messages were read as narration only, and every claim was checked against the source.

**Reviewer** gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow at deep depth). This reviewer did not author the repairs and did not perform any earlier review in this file. Severity mapping: Critical = P0/P1, Warning = P2, Info = P3.

### Files reviewed (29)

These are exactly the files from `git diff --name-only 62952c3..f0890ca`, none of which is under `.planning/`:

- `docs/code/engine-generated-spans.json`
- `docs/content/fields.md`
- `docs/workflow/foundation-checks.md`
- `src/godot-game/game/content/fixtures/crowds.json`
- `src/godot-game/game/content/pack-index.json`
- `src/godot-game/game/content/packs/compatibility.json`
- `src/godot-game/game/content/packs/delivery.json`
- `src/godot-game/game/content/packs/player-identities.json`
- `src/godot-game/game/content/packs/text-data.json`
- `src/godot-game/game/content/packs/ui-camp.json`
- `src/godot-game/game/content/packs/ui-identity.json`
- `src/godot-game/game/content/packs/ui-inventory.json`
- `src/godot-game/game/content/packs/ui-legacy-stash.json`
- `src/godot-game/game/content/packs/ui-map-warnings.json`
- `src/godot-game/game/foundation/FoundationDiagnostics.cs`
- `src/godot-game/game/foundation/FoundationInventoryInteraction.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.Input.cs`
- `src/godot-game/game/foundation/FoundationRoot.cs`
- `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`
- `src/godot-game/tests/scenarios/phase06-lan.cjs`
- `src/godot-game/tests/scenarios/phase06-rendered.cjs`
- `src/godot-game/tests/scenarios/phase06-solo.cjs`
- `src/godot-game/tests/verification/Phase06InventoryInteractionTests.cs`
- `src/godot-game/tools/asset-pipeline/cases/runner.cjs`
- `src/godot-game/tools/asset-pipeline/content.cjs`
- `src/godot-game/tools/asset-pipeline/required-cases.json`
- `src/godot-game/tools/gameplay-checks/required-cases.json`
- `src/godot-game/tools/gameplay-checks/runner-fixture.cjs`
- `src/godot-game/tools/verification/required-cases.json`

### Per-commit verification

**5dfe7a5 (RR-01).** The old `ItemInput` (`git show 62952c3:…/FoundationInventoryWorkspace.Input.cs:43-75`) was compared with the new one (`Input.cs:46-80`), branch by branch:

- **`_pending` exit.** The old code returned on any input when `_pending.HasValue`. The new code handles left and right presses as `PressBranch` → `"pending"`, its first test (`FoundationInventoryInteraction.cs:76-79`), and dispatches nothing. Key input keeps the guard inline (`Input.cs:73`). Same outcome.
- **Drawn token against `External?.Token`.** The old code had `external && token != External?.Token`. The new code tests `press.External && press.DrawnToken != press.ExternalToken` (`:81-84`), where `ExternalToken` is `target?.Token` and `target` is `External` read once (`Input.cs:51`). The lifted `long != long?` comparison is true for a null target, as before. The key path has `!external || token == External?.Token`, which is the exact De Morgan negation. Same outcome.
- **Menu.** A right click maps to `"menu"` only after the pending and token checks (`:86-89`), so a Ctrl-right-click still opens the menu. Same outcome.
- **Modifier predicate.** `Modifier(flagged: CtrlFlag, held: CtrlHeld)`, where the record reads `mouse.CtrlPressed` and `Godot.Input.IsKeyPressed(Key.Ctrl)` (`Input.cs:53-54`). `IsKeyPressed` is now also read for right presses and pending presses. It has no side effect. Same outcome.
- **D-21 quick placement.** The old gate was `External is { } target && (external || Kind is "Stash")`. The new code returns `"no-external"` when `ExternalKind` is null, which happens only when `target` is null because `Text` (`:485-488`) never returns null. It returns `"quick"` for `External || ExternalKind is "Stash"`, and `"not-stash"` otherwise (`:96-97`). `Send(command: Model.Quick(item: item, token: target.Token, deposit: !external), nearby: true)` is byte-identical (`Input.cs:65`). The added `&& target is not null` is required by nullable flow analysis, not a behavioural change.
- **Split and press start.** Every left fallback (`split`, `drag`, `no-external`, `not-stash`) creates the same `Press` with `split: press.Split`, which is `Modifier(shiftFlag, shiftHeld)` (`Input.cs:67-71`; constructor `:697`). Same outcome.
- **Middle, wheel and release events.** They match neither branch: the first pattern requires Left or Right, and the second requires `InputEventKey`. Before the change they entered the mouse branch and did nothing. Same outcome. This is declared edge (2).
- **Shift-F10 and Menu key.** The condition and `SetInputAsHandled()` are unchanged (`Input.cs:73-79`).
- **Declared edge (1) is true and safe.** With a header that has no `Kind`, the old deposit path (`!external`) called `GetProperty("Kind")` and threw `KeyNotFoundException` out of a GUI signal. An external item with Ctrl already short-circuited to quick, and still does. The new code reads `""` and falls back to a drag press (`"not-stash"`). A missing kind can never be `Stash`, so no transfer is lost. Evaluating `External`/`ExternalTarget` on more paths adds no new throw: `FoundationRoot.cs:184` already evaluates `_inventory.ExternalKind`, which runs the same `AuthorizedExternal` and `ExternalTarget` on every frame.
- **Record fields.** The record carries every field RR-01 asked for: `CtrlFlag`, `CtrlHeld`, `ShiftFlag`, `ShiftHeld`, `External`, `DrawnToken`, `ExternalToken` (current token), `Pending`, `ExternalKind` and `Branch`. It adds `Sequence`, `Item`, `Button` and `ExternalPending`. The branch names differ from the suggestion (`split`/`drag` instead of `press`, `not-stash` instead of `kind`), but they are more specific.
- **Where the record is taken.** It is built after `_gateway.RequireThread()` (`Input.cs:48`, `:52-58`) inside the registered `ItemInput(Button,Item,bool,long,InputEvent)` (`EngineAccessPolicy.cs:235-236`). The emission is DEBUG-only and phase-owned (`FoundationDiagnostics.cs:112-136`, under `#if DEBUG` and `FoundationAutomation.OwnedPhase()`). The record itself must exist in release builds, because it now drives dispatch (see RR-07). The default `JsonSerializer` keeps the `ItemPress` key in PascalCase, which matches the reader `draw?.input?.phase06?.ItemPress` (`phase06-rendered.cjs:86`).
- **Scenario helpers.** `explainPress` appends `itemPress=` to the rejected wait's message (`phase06-rendered.cjs:90-95`). It wraps the solo `stash-withdrawal` wait (`phase06-solo.cjs:183`) and the LAN `one authority withdrawal` and `contested withdrawal denial` receipts (`phase06-lan.cjs:145`, `:160`). Both cases also save the press in their observations (`solo.cjs:186,192`; `lan.cjs:147,162,185`). Failures are reported through `error.message` (`game-tests/scenario-group.cjs:35`, `report.cjs:48`), so the appended text reaches the report. The deadline `Error` (`lan-checks/rendered.cjs:32`) is mutated before anything reads its `stack`. See RR-06 for what the attached press can prove.
- **Test-summary rewording.** `Phase06InventoryInteractionTests.cs:228-231` now states the rule and calls the rendered no-flag cause an inference. This resolves RR-01's false-statement part.

**91c08ab (RR-02).** `ProjectionWiring_WorkspaceSource_RecordsEachDrawAndReprojectsStaleReadback` (`Phase06InventoryInteractionTests.cs:206-226`) parses every `FoundationInventoryWorkspace*.cs`. It requires the set of methods that call `_model.Projected` to be exactly `["Draw"]`. It requires `Draw`'s last two statements to be the `Projected` call and `_dirty = false;`. It requires `Observe`'s last top-level `if` to be `_dirty || _model.Stale(version: Model.Version(readback: _readback))` with body `Project();`.

- **The test fails on each mutation.** Removing the call gives `[]`. Moving it under `Observe` or `Project` gives `["Observe"]` or `["Project"]`. Keeping it in both gives two entries. Moving it inside a nested block breaks the `TakeLast(2)` assertion.
- **The test passes at HEAD.** `Draw` and `Observe` are unique in the four partial files, and the expected texts match `FoundationInventoryWorkspace.cs:91-94,221-222`.
- **Guest-path acceptance: accepted.** `FoundationRoot.cs:386-391` passes `_coordinator.ReadRunRender()` to the single `_inventory.Observe`. For a guest, `_session` is null and `ReadRunRender` returns `_guestRunReadback` (`FoundationCoordinator.RunWire.cs:69-74`). The wiring that R2-1 broke is therefore the same code for solo, host and guest, and the source binding covers it. A guest-coordinator variant would test lagging readback content, which is a different property.
- **Reworded reopen summary.** It now says the test "models" the contract and records each draw itself (`:148-152`). That is true.

**20ee592 (RR-04).** `Projected` assigns unconditionally (`FoundationInventoryInteraction.cs:44-47`). The new summary ("Only a draw of the open workspace records one; closing or resetting forgets it") holds:

- `Draw` is the only caller (bound by the RR-02 test).
- `Draw` runs only from `Project`, at `Handle` after `Show` and at `Observe` after the `!_model.Open` return.
- Nothing inside `Draw` closes the model.
- `Close` (`:37`) and `Reset` (via `Close`) clear the record.

`ProjectionVersion_ClosedOrReset_ForgetsDrawnVersion` (`Phase06InventoryInteractionTests.cs:184-198`) now exercises Close and Reset separately.

**0a9355b (RR-05).** The new `Version` summary (`FoundationInventoryInteraction.cs:100-103`) matches the code at `:104-113`. It names the status exclusion, scope+token+header raw text, committed `Stamp`s, and full row text for `nearby`. "A change to the status view alone never makes a projection stale" is true of `Stale`. `_dirty` is a separate trigger.

**ae3c5b0, f0890ca (RR-03).**

- **The control stays in the isolated copy.** It edits only `current.isolatedInputRoot/…/FoundationInventoryArt.cs` (`runner-fixture.cjs:53`) and restores it in `finally` (`:61-63`).
- **The exact message is deterministic.** It expects `UNDECLARED_RESOURCE assets/ui/kingdom-zombies-icon.png` (`:60`). In the current project the declared Foundation set is `[...foundation, ...inspection]` (`rendered.cjs:369`), and it does not include the `config/icon` resource. The unmodified tree passes the first `validateResources`, so the injected literal is the only undeclared one.
- **The control now runs.** `runner.cjs:16` was repointed. Running the repointed command gives exit 1 with `EVIDENCE_PATH_MISSING`, which is what `rejectsMissingCompletion` expects, so `prelaunch-source` now reaches the `resource-roles` spawn at `:77`. `integrity` also runs it (`runner-fixture.cjs:187`), and that path is reached through `FoundationRunnerTests.Evidence_InvalidRecords_CannotPass`.
- **Consumers match.** The PASS line's "four undeclared resource controls" is right: `undeclared_fixture`, `extra_icon`, `outside-inspection` and `theme-without-inspection`. Its only consumer matches the unchanged prefix `/PASS current three resource roles/` (`runner.cjs:81`).
- **Docs.** See RR-08 for the new `foundation-checks.md` sentence.

**0057d41 (identity closure).**

- **FoundationRoot pin.** `content.cjs:348` pins `FoundationRoot.cs` at 23679 bytes and `96e0f4c4…`, which equals the disk.
- **Rebound hashes.** The cascade rebinds hashes and byte counts for ui-identity, player-identities, crowds, ui-camp, ui-inventory, ui-legacy-stash, ui-map-warnings, compatibility, text-data, delivery, `fields.md` and `asset-pipeline/required-cases.json` (pinned under the legacy label `tools/phase4/required-cases.json`). Each one equals the disk; the hash results below list them all.
- **fields.md.** All 47 `Source SHA256` lines in `fields.md` equal their files on disk, including the 7 changed ones.

**ac8b369, 371a44b, ca17819 (rederivations).**

- **Changed hash tokens.** Every changed SHA-256 token resolves either to its file on disk or to an aggregate that the matching `--check` tool confirms. The aggregates are `sourceInputsSha256 9997be01…`, `sourceSetSha256 837bc469…` and six `repositorySha256 b3049f18…` rows.
- **Snapshots.** The four changed `currentProducerReplay.sourceSnapshots[].contentBase64` entries decode byte-identically to the disk. They are `FoundationDiagnostics.cs` (9324 bytes), `FoundationRoot.cs` (23679), `FoundationInventoryInteraction.cs` (28341) and `FoundationInventoryWorkspace.Input.cs` (23471).
- **Historical rows.** The historical `producerSources` rows are unchanged.

### RR-01 to RR-05 status

- **RR-01 (P2): resolved.** The false test summary is reworded. The read-only press record covers every requested field, is taken inside the guarded `ItemInput`, and is emitted to the DEBUG `phase06` sample. Both scenarios attach it to failures and save it in their observations. The dispatch rewrite preserves every outcome except the two declared edges, and both edges are safe. Residual weaknesses are filed as RR-06 and RR-07.
- **RR-02 (P3): resolved.** The source binding fails on each removal or move of the `Projected`/`Stale` wiring. Guest-path coverage through the shared `Observe` entry is accepted, because guest readback enters through the same `FoundationRoot.cs:390` call.
- **RR-03 (P3): resolved.** The icon-reference rejection control exists, edits only the isolated copy, expects the exact message, and passes when run. Its callers, `prelaunch-source` (now past the repaired `rejectsMissingCompletion`) and `runner.integrity`, both reach it. The optional narrowing of `rendered.cjs:369` was not taken; it was optional.
- **RR-04 (P3, necessity): resolved.** The unreachable guard was removed. The invariant now lives with the only caller and is bound by the RR-02 test.
- **RR-05 (P3): resolved.** The `Version` summary is now true against the code.

### Findings

| ID | Severity | File:line | Problem | Fix |
| --- | --- | --- | --- | --- |
| RR-06 | P3 (Info) | `src/godot-game/tests/scenarios/phase06-rendered.cjs:86,90-95`; callers `phase06-solo.cjs:183,186`, `phase06-lan.cjs:145,147,160,162`; `src/godot-game/game/foundation/FoundationInventoryWorkspace.Input.cs:13,58` | The scenario may report an earlier press as the press of the awaited click. `explainPress` and `itemPress` report whatever `LastPress` is in the latest draw, but `LastPress` is set only at `Input.cs:58` and never cleared, not even by `Close`, `Release` or `Reset`. If the awaited Ctrl-click never reaches `ItemInput` (one of the causes RR-01 wanted to tell apart), the failure message and the saved `press`/`winnerPress`/`loserPress` show an earlier press, possibly from an earlier case in the same game process, as if it were that click. `Sequence` exists, but no helper compares it against the value before the click, so the next run still cannot tell "press dropped by guard X" from "no press arrived". | Read `run.itemPress(run.last(peer))?.Sequence` before the click. In `explainPress` and the saved observations, report `itemPress=none-since-click` when the sequence has not advanced, or assert that it advanced (and that `Item` equals the clicked id) before trusting `Branch`. |
| RR-07 | P3 (Info) | `src/godot-game/game/foundation/FoundationInventoryInteraction.cs:673-677,714-715`; `src/godot-game/game/foundation/FoundationInventoryWorkspace.Input.cs:59-71` | The summary says "kept for read-only observation", but the record decides what a click does. `ItemPress` and its `Branch` string now drive `ItemInput`'s dispatch (`"menu"`, `"quick"`, `"split" or "drag" or "no-external" or "not-stash"`), so the summary at `:674` is false. Nothing binds the dispatch literals to `PressBranch`'s return values: `PressBranch_ObservedPress_NamesTakenBranch` tests only `PressBranch`. A renamed or added branch would silently drop the click, and a change to the observation would change input behaviour, which is the opposite of the "read-only record" RR-01 asked for. The derived `Split` and `Branch` also have `init` setters, so an object initializer or a `with` expression can make `Branch` disagree with the fields. | Make the branch an enum, for example `PressBranch { Pending, Token, Menu, Quick, Split, Drag, NoExternal, NotStash }`. Dispatch with an exhaustive `switch` whose default throws, and emit a kebab-case name only in `FoundationDiagnostics`. Make `Split`/`Branch` get-only. Reword the summary, for example: "One left or right item press as item input read it and the branch it takes; the last one is exposed for read-only observation." |
| RR-08 | P3 (Info) | `docs/workflow/foundation-checks.md:22` (new sentence); `src/godot-game/tools/gameplay-checks/runner-fixture.cjs:57-58` | False statement. The new sentence says "A Foundation reference to any other resource, even one another project role declares, is always rejected", and the control's comment says it "still rejects any other Foundation reference". The check reads only static `res://` literals (`rendered.cjs:358-365`). Foundation builds six runtime paths with `"res://" + path`, at `FoundationAppearanceAssets.cs:71,117`, `FoundationInventoryArt.cs:97,107,125` and `FoundationRoot.cs:275`. These load content packs and textures outside both declared sets and are never rejected. | Qualify both texts, for example: "A static `res://` literal in a Foundation file that names any other resource, even one another project role declares, is rejected. Paths built at runtime are outside this check." |

### Hash results

Scratch scripts compared each changed SHA-256 and byte-count token against the working tree.

- **Hash tokens.** 81 added hash tokens and 81 removed ones. Every added token resolves to a file on disk or to a check-confirmed aggregate. 54 of the rows that changed name a path, and 52 of them resolve directly and match. The other 2 (`pack-index.json` `/files/132` and `delivery.json` `/fixtureCatalog`) use the legacy label `tools/phase4/required-cases.json`. Their value `d62a67d3…` equals `src/godot-game/tools/asset-pipeline/required-cases.json` on disk.

| File | SHA-256 (disk) | Bytes | Result |
| --- | --- | --- | --- |
| `FoundationRoot.cs` | `96e0f4c449da…` | 23679 | matches `content.cjs`, `pack-index.json` (bytes too), `ui-identity.json`, spans and verification rows |
| `FoundationDiagnostics.cs` | `3fb5a32f0315…` | 9324 | matches spans and verification rows; snapshot decodes equal |
| `FoundationInventoryInteraction.cs` | `caa1c36321ae…` | 28341 | matches; snapshot decodes equal |
| `FoundationInventoryWorkspace.Input.cs` | `66d91ecd8172…` | 23471 | matches; snapshot decodes equal |
| `Phase06InventoryInteractionTests.cs` | `4cd72877e17f…` | 17453 | matches `verification/required-cases.json` |
| `engine-generated-spans.json` | `5f27d3d3c0ae…` | 2954722 | matches `verification/required-cases.json` |
| `asset-pipeline/cases/runner.cjs` | `f0b652615330…` | 87729 | matches `asset-pipeline/required-cases.json` |
| `asset-pipeline/required-cases.json` | `d62a67d34975…` | 691440 | matches `pack-index.json`, `delivery.json` |
| `crowds.json` | `bb0bd39be6f6…` | 207148 | matches `fields.md`, `pack-index.json`, `delivery.json`, `asset-pipeline/required-cases.json` (bytes too) |
| `player-identities.json` | `00a19d61448f…` | 88969 | matches `fields.md`, `crowds.json`, `pack-index.json` |
| `ui-identity.json` | `6e7c5548603b…` | 28424 | matches `fields.md`, `pack-index.json`, `delivery.json`, `player-identities.json`, four ui packs, `asset-pipeline/required-cases.json` |
| `ui-camp.json` | `b8bebd310ab2…` | 2212 | matches `fields.md`, `pack-index.json` |
| `ui-inventory.json` | `27db8db58a19…` | 2060 | matches `fields.md`, `pack-index.json` |
| `ui-legacy-stash.json` | `3116d3c44bd4…` | 2074 | matches `fields.md`, `pack-index.json` |
| `ui-map-warnings.json` | `aa301bbcacd6…` | 1603 | matches `fields.md`, `pack-index.json` |
| `compatibility.json` | `5d504c131f44…` | 1123 | matches `pack-index.json` |
| `text-data.json` | `cdb54339c69e…` | 235847 | matches `pack-index.json` (bytes too), `compatibility.json`, `delivery.json` |
| `delivery.json` | `d7a339cb351a…` | 102611 | matches `pack-index.json` (bytes too) |
| `docs/content/fields.md` | `db8622f0a73a…` | 2669521 | matches `pack-index.json`, `text-data.json` |

- **Pre-delta hashes.** None of the pre-delta hashes of the 29 changed files is still referenced at HEAD outside `.planning/`. They were computed from `git archive 62952c3`, and every tracked text file was searched.
- **pack-index.json.** All 113 resolvable `pack-index.json` `files` rows match the disk by hash and byte count. The other 20 are `production/phase4/*` rows that the scratch resolver could not map. They are outside the delta.

### Checks actually run

| Command | Result |
| --- | --- |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings f0890cab1a02 rows=612 checked=301 sourceStages=19 callers=6 repositorySha256=b3049f18bbf78b4dcde04e5ee1638c2a9e895750d05c694a16c7cef2362b56c1` (exit 0) |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 22 changed, 22 added; sourceInputsSha256 9997be01dc99a5b9ee629611e22ff7eda4fbbf40e3f82926f9520f6d2680e1cf` (exit 0) |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` (exit 0) |
| `node src/godot-game/tools/gameplay-checks/runner-fixture.cjs resource-roles` | `PASS current three resource roles, historical Foundation roles and four undeclared resource controls` (exit 0). The temporary `.local/temp/gameplay-checks/controls/ba8c92ee-…` directory it created was deleted afterward. |
| `node src/godot-game/tools/asset-pipeline/check.cjs --verify-completion .local/temp/asset-pipeline/missing-phase4-runner-negative-fixture/completion.json` | `Error: EVIDENCE_PATH_MISSING …` (exit 1), as `rejectsMissingCompletion` expects. No file was created. |
| Scratch script: word diff `62952c3..f0890ca` hash tokens against SHA-256 of all tracked files; per-row path/hash/byte checks; `contentBase64` decode | Results as listed under Hash results |
| Scratch script: all `fields.md` `Source SHA256` lines against the disk | 47 of 47 match |
| Scratch script: line lengths of the 5 changed C# files | Longest lines 117, 118, 120, 119 and 120; none over 120 |
| `git status --short` after the runs | Clean |

The scratch scripts and extracted files were written to the session scratchpad and deleted afterward.

### Project rules on changed C# lines

- **Comments.** No comments inside member bodies. All new prose is XML documentation on members.
- **Line length.** No line exceeds 120 characters (`Input.cs:49` and the test file reach exactly 120).
- **Named arguments.** Every new call uses them, including `PressBranch(press: this)`, `Modifier(flagged:, held:)`, `ReadPhase06(coordinator:, itemPress:)`, the Roslyn calls and the test `Press(...)` helper.
- **Test names.** New and renamed tests follow `Method_State_Expected`.
- **Body length.** `ItemInput`, `PressBranch`, the `ItemPress` constructor, `ReadPhase06` and the new tests are all under the 60-line limit (`BodyLengthAnalyzer.cs:44`).
- **Engine access.** All new engine use is in the registered, guarded `ItemInput`: the `MouseButton` pattern, `IsKeyPressed` and `CtrlPressed`/`ShiftPressed`. `PressBranch`, `ItemPress`, `LastPress`, the diagnostics change and the `FoundationRoot` argument are engine-free. `EngineAccessPolicy.cs` needs no change.

### Pre-existing notes (not findings)

- **`asset-pipeline.runner.prelaunch-source` fails with `SELECTION_IMPACT_MISMATCH phase2/core.unaffected` at `cases/runner.cjs:847`.** The cause is the broad `'src'` runtime prefix in `impactClosure` (`asset-pipeline/scenarios.cjs:185`), which this delta does not touch. The control at `:847` uses literal file arguments. Before this delta the case failed earlier, in `rejectsMissingCompletion` (`:14-21`). The RR-03 repoint unmasks this later failure but does not cause it.
- **`asset-pipeline.acceptance.artifacts-source` fails with `EVIDENCE_NATIVE_HOST_EXTENT`.** `evidence.cjs:782` hard-codes `tuples.length === 251` against the 372 presenter tuples. The delta changes neither `evidence.cjs` nor `EngineAccessPolicy.cs` nor `ContentNativePermissionTests.cs`, so the tuple count is unchanged by it.
- **Docs not updated for the new integrity step.** `runner.integrity` now also runs the resource-isolation controls (`runner-fixture.cjs:187`). Its `foundation-checks.md:45` row ("Empty/missing/duplicate/stale/image/path rejection") and the `FoundationRunnerTests.Evidence_InvalidRecords_CannotPass` summary do not mention this. They are incomplete, not false.
- **Temporary directories.** `run('resource-roles')` from `integrity` leaves its temporary directory under `.local/temp/gameplay-checks/controls/`, the same as the existing nested `run(...)` calls at `:231-233`. Many older directories are already there.
- **Paths in `fields.md`.** `fields.md` headings still name pre-move paths (`src/godot-game/content/...`). This predates the delta.

### Evidence limits

- This review covers source, three `--check` tools, one `resource-roles` control run and one repointed command run. There was no Godot launch, build, xUnit, rendered, LAN or fixture-suite run. The three new or renamed xUnit tests, the new driver test and `runner.integrity` were not executed. No compiler confirmed that the new C# compiles.
- The two pre-existing failures were confirmed from source only. Neither case was run.
- RR-06's scenario (an awaited click that never reaches `ItemInput`) is inferred from code paths, not observed.
- This review does not replace the phase-end rendered evidence or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or any earlier review in this file)_

## Orchestrator acceptance (2026-11-28)

**Reviewed source** `f0890cab1a02f80371a8dc52a8fc67fbb0ce8fe6`, the source reviewed in "RR repair review (2026-11-28)". Only `.planning/` paths change after it.

**Status** Clean for the focused attempt Run 2a. This is an orchestrator decision, not a new review. No source was re-read or changed for it.

The orchestrator accepts the three open P3 (Info) findings of the RR repair review as non-blocking for the focused on-screen attempt Run 2a:

| ID | Finding | Reason for acceptance |
| --- | --- | --- |
| RR-06 | A stale `LastPress` can be reported for a click that never reached `ItemInput`. | It affects only diagnostic reporting in the scenarios, not game behavior. Whoever diagnoses a Ctrl-click failure must compare `ItemPress.Sequence` across the draws before and after the click, so a stale record cannot be mistaken for the awaited press. |
| RR-07 | The enum/string dispatch and the `init` setters in `PressBranch`. | It is a robustness and wording issue. The reviewer traced the current dispatch branch by branch and found no outcome change apart from the two declared safe edges, so game behavior is unchanged. |
| RR-08 | "Always rejected" wording in `docs/workflow/foundation-checks.md:22` and `src/godot-game/tools/gameplay-checks/runner-fixture.cjs:57-58`. | It is an overstated sentence and comment. The check itself and game behavior are unchanged. |

All three will be repaired in the next repair round, before the 06-15 final run. None of them changes game behavior.

Two older known failures are deferred to the same repair round. Neither is caused by the RR delta (see "Pre-existing notes" in the RR repair review):

- `asset-pipeline.runner.prelaunch-source` fails with `SELECTION_IMPACT_MISMATCH`. The cause is the too-broad `src` prefix in `impactClosure` at `src/godot-game/tools/asset-pipeline/scenarios.cjs:185`.
- `asset-pipeline.acceptance.artifacts-source` fails with `EVIDENCE_NATIVE_HOST_EXTENT`. The cause is the hard-coded count of 251 presenter tuples at `src/godot-game/tools/asset-pipeline/evidence.cjs:782`, against the 372 tuples that exist.

This acceptance authorizes only the focused attempt. It gives no Phase 6 credit, and the fresh full selected-set run and all judgments stay with 06-15.

_Orchestrator acceptance recorded by the 06-25 executor at the orchestrator's instruction._

## Repair round 3 review (2026-11-28)

**Reviewed revision** `997c5cb85c30f32a2240641ed7225dd886f37d1d` (clean tree)

**Fix-delta range** `7eba9ad..997c5cb` (base `7eba9ade2305068f4fa3eb94bc9512f0b62ef4a4`). The delta is repair round 3 of plan 06-25. It repairs the orchestrator-accepted RR-06 to RR-08, the two older failures from "Orchestrator acceptance (2026-11-28)", and the Run 2a causes recorded in `06-RENDERED-EVIDENCE.md` ("Repair round 3 scope decisions", cause E, and "Scenario group time limits (repair round 3d)"). The repair commits are:

- f8c09f8, e12fd65 (RR-06), 7765da8 (RR-07), 95dae64 (RR-08): `Command.CarriesExternalToken`, `pressMark`/`pressSince`, the `ItemPressBranch` enum and its exhaustive dispatch, and the reworded resource-isolation texts.
- 58d8216, 8b604cf: the pre-move runtime prefixes of `impactClosure`, and the guarded-host extent derived from the presenter policy.
- 3530b6d, 190b169, a2f800e, 317f9e8, 06830fd, a8588ef: peer window slots and covering-window diagnostics, the clip check and scroll trace, the reveal rule, H18 held gear, the library controller check, and the profile version check.
- 8f0b9d1, f068b49, 328d28e, f403644 (cause E): the control column, the column check, the horizontal reveal and edge band, the menu retry in `choose`, and the H17 `eventCount` expectation.
- bc44e03, d0355b9: scenario group limits from driver budgets, and `selectedCases` in the open context.
- 6fcacdb, 8ef9e2f, 1cf4c04, 1f6edf8, c4d4528, f535d98, 222775a, b13013b, 90ca850: rederivations, plus the CR-01 fix-proof path change and its revert.

`git diff --stat 7eba9ad..997c5cb`: 31 files, 1046 insertions, 187 deletions.

**Depth** Deep.

**Status** Issues found: 0 P0/P1, 1 P2 (RR3-01) and 2 P3 (RR3-02, RR3-03), all open. RR-06, RR-07 and RR-08 are resolved. Both older failures are resolved at their reported cause. The budget-based group limit, the derived guarded-host extent, the selection impact closure and the reveal loops all fail closed. The weak point is the menu retry: it detects a wrong selection and then discards it (RR3-01). Commit messages were read as narration only, and every claim was checked against the source.

**Reviewer** gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow at deep depth). This reviewer did not author the repairs and did not perform any earlier review in this file. Severity mapping: Critical = P0/P1, Warning = P2, Info = P3.

### Files reviewed (30)

These are the files from `git diff --name-only 7eba9ad..997c5cb`, without `.planning/`. The "Repair round 3 scope decisions" subsection and the cause E and round 3d paragraphs of `06-RENDERED-EVIDENCE.md` were read for their claims about the code.

- `docs/code/engine-generated-spans.json`
- `docs/workflow/foundation-checks.md`
- `docs/workflow/shared-game-tests.md`
- `src/godot-game/game/content/pack-index.json`
- `src/godot-game/game/content/packs/delivery.json`
- `src/godot-game/game/foundation/FoundationDiagnostics.cs`
- `src/godot-game/game/foundation/FoundationInventoryInteraction.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.Input.cs`
- `src/godot-game/game/inspection/IdentityKit.cs`
- `src/godot-game/game/inspection/InspectionShell.cs`
- `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`
- `src/godot-game/tests/scenarios/phase06-inspection.cjs`
- `src/godot-game/tests/scenarios/phase06-lan.cjs`
- `src/godot-game/tests/scenarios/phase06-rendered.cjs`
- `src/godot-game/tests/scenarios/phase06-solo.cjs`
- `src/godot-game/tests/verification/Phase06InventoryInteractionTests.cs`
- `src/godot-game/tools/asset-pipeline/cases/export-profile.cjs`
- `src/godot-game/tools/asset-pipeline/cases/runner.cjs`
- `src/godot-game/tools/asset-pipeline/evidence.cjs`
- `src/godot-game/tools/asset-pipeline/required-cases.json`
- `src/godot-game/tools/asset-pipeline/scenarios.cjs`
- `src/godot-game/tools/game-tests/runner.test.cjs`
- `src/godot-game/tools/game-tests/scenario-group.cjs`
- `src/godot-game/tools/game-tests/suites.cjs`
- `src/godot-game/tools/gameplay-checks/required-cases.json`
- `src/godot-game/tools/gameplay-checks/runner-fixture.cjs`
- `src/godot-game/tools/gameplay-checks/windows-input.ps1`
- `src/godot-game/tools/lan-checks/network.cjs`
- `src/godot-game/tools/lan-checks/windows-input.ps1`
- `src/godot-game/tools/verification/required-cases.json`

### Per-area verification

**Selection impact closure (58d8216).** Before the 18e77bc consolidation, `src/` held exactly `core`, `godot-game` (the game project) and `multiplayer-abstractions` (`git ls-tree 18e77bc^:src`), and the closure read `starts('src','tools/code-rules','tests/phase1')`. The new prefixes `src/godot-game/{core,game,multiplayer-abstractions}`, `tools/code-rules` and `tests/verification` (`scenarios.cjs:187-188`) map those prefixes one to one. The `shared` list matches its pre-move counterpart. `src/godot-game/core/RunProjections.cs` and `game/foundation/FoundationRoot.cs` exist, so the two new rejection controls (`cases/runner.cjs:850-853`) select real runtime files. `network.cjs` no longer counts as runtime, which matches the unchanged `validateSelection` equality at `:847-848`. The phase-1 groups still use the broad `'src'` prefix, which errs toward selecting more cases. Scope decision 1 (the case stays expected-blocked at `EVIDENCE_GIT`) was not checked by a run.

**Guarded-host extent (8b604cf).**

- **Checked facts.** At the phase base `b9aaa2b` the policy had 251 inspection presenters and 0 Foundation presenters. HEAD has 372 entries: 252 inspection and 120 Foundation. `guardedHostTuples` now requires that the count of lines starting with `"src/` equals the number of parsed tuples, that the tuples are unique, and that every tuple is under `inspection/` or `foundation/` (`evidence.cjs:783-790`). It compares only the inspection tuples with the compiled `InlineData`, as a set. Under the old ordered `exact`, the policy order had to match; the comparison is equally strict as a set.
- **Replay.** A scratch replay of the three new controls (`cases/runner.cjs:1110-1130`) against fixture roots gave `EVIDENCE_NATIVE_HOST_EXTENT` for the outside path, `EVIDENCE_NATIVE_HOST_EXTENT` for the duplicate (the first entry is a two-line `+` literal, and it still counts once), and `EVIDENCE_SET` for the uncompiled inspection entry. The anchor occurs exactly once, and the file has LF line endings.
- **Limit.** A made-up Foundation entry passes. That is the declared design (see N1).

**Scenario group limits (bc44e03, d0355b9).**

- **Rejected budgets.** `groupLimit` rejects a non-function declaration and any budget that is not a positive safe integer or exceeds 60 minutes. A throwing `budgetMs` propagates (`scenario-group.cjs:22-30`). `scenarioGroup` computes the limit before launch (`suites.cjs:176`), and a throw there lands in `runGroups`' catch as `blocked` (`:262-263`). A timeout blocks every row (`:179-180`).
- **Child and parent agree.** The child runs the same `budgetMs` on the same id set (`phase06-inspection.cjs:48`). The allowances sum to 2 660 000 ms for the 18 handoff cases and 540 000 ms for H18, and each is about 1.4 times its measured duration, as `06-RENDERED-EVIDENCE.md` and `shared-game-tests.md` state.
- **Selection in the context.** `selectedCases` travels in a copy of the context, so the headless driver's `rendered` parameter stays at its default (`runner.test.cjs` `RunScenarios_SelectedRows_OpenContextCarriesOrderedIdsOnly`). Loading the driver in the parent runs only constant top-level code.

**Reveal and clip logic (190b169, a2f800e, f403644).**

- **Bounded loops.** Both reveal loops are bounded (20 pages each) and call `budget()`. They throw `INSPECTION_SCROLL_REQUIRED` with a trace.
- **Clip check.** `requireUnclipped` now checks every click point against every ancestor that has `clip_contents`. A fully clipped target falls back to its unclipped origin point and is then rejected. `visibleSpan`/`visibleColumns` place a normal click in the middle of the visible part.
- **Reveal rule.** `revealPage`'s accepted band of target centres is `H - 2m + h >= H` for `m = min(h/2, 16)`, so a page of at most `H` cannot step over it. This holds while the intersected clips are no smaller than the paged view, which is true of `characterScroll` and `Art/LibraryScroll` (both sized to the surface by `InspectionShell.Layout`).
- **Edge band.** `edgeBand` applies only vertically. The only caller with an edge (`phase06-inspection.cjs:490-491`) clicks a vertical bar.

**Menu retry in `choose` (f403644).** Two walks, each followed by a read of `selected`. A second miss returns silently. See RR3-01.

**Control column and its check (8f0b9d1, f068b49, 328d28e).** `requireColumn` sums local positions over the same ancestor chain that `controlBounds` falls back to (`scenarios.cjs:1254-1262`), and it fails with `INSPECTION_COLUMN_GEOMETRY` when a position is not a two-component vector. `InspectionShell.Layout` runs every `Tick` and now also sizes ScrollContainers under `Art`, subtracting `Art.Position`. The library check is sound. The corpse check measures against the wrong edge. See RR3-02.

**H17, H18 and the library controller (f403644, 317f9e8, 06830fd).**

- **H17.** `AppearanceState.Restore` keeps `eventCount`, and `AppearanceStateTests` asserts it, so the expectation of 1 after the silent restore is correct.
- **H18.** Held sprites are named `slot + "_" + component`, and `metadata/item` is the item id (`CharacterPreview.cs:1993,2004`), so `Art/left_held`/`right_held` with `IT-05`/`IT-06` is a real check.
- **Library controller.** `IdentityKit.cs:872-880` writes `controller = "InventoryLayouts"` into the library `Surface`'s `ui_library` metadata.

**Peer window slots (3530b6d).**

- **Slot handling.** Each claim is released on `exit` or `error`, or when the spawn throws. Headless peers get no `--position`. `launch.json` gains `windowSlot`/`windowPosition`, and `lan-checks/evidence.cjs:85-87` reads named fields only, so the new keys do not break it.
- **Diagnostics.** The two `Describe-PointWindow` helpers use only declared interop: `GetWindowLongPtr` and `GetWindowText` resolve through the A/W suffix probe.
- **Desktop size.** See RR3-03.

**RR-06 (e12fd65).** `pressMark` takes the highest `Sequence` among the 256 retained draws (`lan-checks/rendered.cjs:22`). `pressSince` returns the newest press above the mark, or `none-since-click`. Solo reads the mark before the Ctrl press (`phase06-solo.cjs:180`), and LAN reads it before each `withdraw` (`phase06-lan.cjs:144,157`). Every saved press and every `explainPress` message now uses the mark, and no caller of the old two-argument `explainPress` remains.

**RR-07 (7765da8).**

- **Dispatch.** `PressBranch` returns `ItemPressBranch`. `ItemInput` dispatches it in one `switch` whose `default` throws (`Input.cs:59-78`). The `Quick` case throws if `target` is null. That cannot happen, because `ExternalKind` is non-null only when `target` is.
- **Diagnostics names.** `FoundationDiagnostics` maps every member to the former kebab-case names, with a throwing default (`:119-131`).
- **Derived properties.** `Split` and `Branch` are get-only and derived from the fields.
- **Bound by tests.** `ItemInput_EveryPressBranch_HasDispatchCase` and `ItemPress_CopiedWithChangedFields_DerivesMatchingBranch` bind the dispatch and the derived properties.

**RR-08 (95dae64).** Both texts now limit the claim to static `res://` literals and name the runtime `"res://" + path` loads as outside the check (`foundation-checks.md:22`, `runner-fixture.cjs:56-58`).

**f8c09f8.** `PointerRelease` used to call `GetInt64()` on the JSON-null `Token` of an own-inventory drop when `_externalDestination` was false, and that threw out of the GUI handler. `CarriesExternalToken` accepts only a positive integer number. Both the behaviour test and the source-binding test cover it.

**Rederivations.** All three `--check` tools pass. The non-hash JSON changes are `contentBase64` values, the `delivery.json` byte count (102611 → 102615) and one added current-replay snapshot for `IdentityKit.cs`. The only pre-delta hash of a changed file still referenced at HEAD outside `.planning/` is `IdentityKit.cs` `cead6739…`, in historical rows under the legacy label `src/godot-game/inspection/IdentityKit.cs`. It equals the phase-base content.

### RR-06 to RR-08 and older-failure status

- **RR-06 (P3): resolved.** A press older than the click's mark is never reported as the awaited press.
- **RR-07 (P3): resolved.** Every point of its fix is implemented and bound by tests.
- **RR-08 (P3): resolved.** Both texts are now true.
- **`SELECTION_IMPACT_MISMATCH` in `prelaunch-source`: resolved at its cause.** The case stays expected-blocked under scope decision 1; this review did not run it.
- **`EVIDENCE_NATIVE_HOST_EXTENT` in `acceptance.artifacts-source`: resolved at its cause.** The scratch replay confirms the new extent and its three controls; the case itself was not run.

### Findings

| ID | Severity | File:line | Problem | Fix |
| --- | --- | --- | --- | --- |
| RR3-01 | P2 (Warning) | `src/godot-game/tests/scenarios/phase06-inspection.cjs:200-207`; pinned by `src/godot-game/tests/scenarios/phase06-drivers.test.cjs:1014`; exposed step `phase06-inspection.cjs:349` | The menu retry fails open. `choose` reads `selected` after each walk. When the second walk also misses, it leaves the loop and returns as if the row were chosen. Its comment says "the step checks still decide", but not every step pins its choice. H14 `broken-equipped-preview` chooses Condition `Broken` and checks only `sample('nocked', false)`, which already holds after `actual-empty-ammo` and the two empty-hand steps. If both walks land on another row (the 905d4778 symptom), the step passes, and its checkpoint is saved as the broken equipped preview although the condition never became Broken. A missed walk also applies the wrong row (`item_selected` fires) before the retry, and the step record does not show it. The driver test asserts this fail-open path: `run([2, 2])` expects two reads and no rejection. | After the loop, fail with the observed value, for example `assert.fail('INSPECTION_MENU_SELECTION ' + node + ' expected=' + index + ' ' + label + ' selected=' + value)`. Change the `[2, 2]` test case to expect that rejection. Optionally add `check(node, 'selected', index)` to the checks built by `option`. |
| RR3-02 | P3 (Info) | `src/godot-game/tests/scenarios/phase06-inspection.cjs:150,182`; `src/godot-game/game/inspection/IdentityKit.cs:533,1035` | The column check's "ends left of the art" compares against the `Art` node's origin, not against where the art draws. Bodies draw `BodyInset` (24 px) left of their origin, and the AN-09 companion sits a further `CompanionOffset` (120 px) left. The H17 check (`explicit-death` on the CH-13 corpse view) therefore cannot detect the overlap that 8f0b9d1's corpse shift (`IdentityKit.cs:1035`) removes. If that line regressed, `Art` would fall back to x = 280 (`ArtLeft`) and the corpse would draw from 256, over a column that ends at 272. `INSPECTION_COLUMN_LAYOUT` would still pass (272 ≤ 280). `ColumnLayout_ControlColumnAt1280x720_InsideSurfaceAndClearOfArt` passes a synthetic `art` value and models no corpse layout. The UI-library check is unaffected, because the library starts at the `Art` origin. | Compare the column's right edge with the art's drawn left edge: for example, the leftmost `Art` visual child position minus `BodyInset`, or `origin(Art).x - BodyInset - (AN-09 ? CompanionOffset : 0)`. Add a rejection control for the reverted corpse position. |
| RR3-03 | P3 (Info) | `src/godot-game/tools/lan-checks/network.cjs:49-53,74-76` | The rendered peer slots need a desktop of at least 2700×1780 physical pixels. Nothing checks this, and the requirement appears only in this comment, not in `setup.md` or `local-testing.md`. On a smaller desktop, such as 2560×1440 or 1920×1080, the second to fourth peers start partly off-screen: slot 1 spans x 1376–2656, and slots 2 and 3 span y 1000–1720. Clicks at their client points then fail with `DRIVER_MOUSE_POINT_NOT_OWNED` (`lan-checks/windows-input.ps1:186,238`), which reads as a covering window rather than a wrong desktop. Every multi-peer rendered LAN case fails on such a machine, before any game behaviour is tested. | Before the first rendered launch, read the virtual screen size (`GetSystemMetrics` `SM_CXVIRTUALSCREEN`/`SM_CYVIRTUALSCREEN` in the driver probe) and fail with a named error, for example `WINDOW_SLOT_DESKTOP required=2700x1780 actual=…`, when the slots do not fit. State the requirement in `docs/workflow/setup.md`. |

### Notes and questions (not findings)

- **N1** The extent check accepts any `src/godot-game/game/foundation/` tuple without a compiled per-host case. A scratch fixture with a made-up Foundation entry passed. The policy analyzer still requires a `RequireThread` guard for production presenters (`EngineAccessPolicy.cs:905-923`). However, `inventoryExpectation` (`evidence.cjs:830-833`) now leaves the 120 Foundation permits out of the expected native permission tuples. Confirm this scope before Phase 11 re-enables the completion path.
- **N2** `PROFILE_ENGINE_VERSION` names the console executable (`export-profile.cjs:197`), but `--version` runs the native `executable` (`:193,196`). A failure would point to the wrong binary.
- **N3** `phase06-rendered.cjs:89-90` says "a closed inventory hides the record". `ReadPhase06` (`FoundationDiagnostics.cs:110-147`) emits `LastPress` whenever the phase06 sample exists, whatever the inventory state. The statement is false but harmless, because the mark only becomes more conservative.
- **N4** `visibleSpan`/`requireUnclipped` treat the band under a scroll view's own visible horizontal bar as visible. A click accepted in the bottom few pixels of `Art/LibraryScroll` could therefore hit that bar. This is inferred from code paths. The overflow step's `scroll_vertical` check would fail rather than pass falsely.
- **N5** Project rules on the changed C# lines are met:
  - no line over 120 characters;
  - no comments inside member bodies;
  - named arguments on every new call;
  - test names follow Method_State_Expected;
  - `ReadPhase06` and `ItemInput` stay under the 60-line body limit.

### Checks actually run

| Command | Result |
| --- | --- |
| `node --test src/godot-game/tools/game-tests/*.test.cjs src/godot-game/tests/scenarios/phase06-drivers.test.cjs` | 131 tests, 131 pass, 0 fail |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings 997c5cb85c30 rows=612 checked=301 sourceStages=19 callers=6 repositorySha256=ba779f6156f65e0dc8bc831eb0aac7d89fb2008df6740d2215a890771dc94542` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 23 changed, 22 added; sourceInputsSha256 73a560953fdccce57a55c9f97b8606a1c41c2ba7f5b4d53fb15d44d11dc5c375` |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| Scratch script: `evidence.guardedHostTuples` at HEAD, and the three `nativeHostExtentControls` fixtures plus one extra Foundation entry | 252 inspection tuples of 372 entries; outside → `EVIDENCE_NATIVE_HOST_EXTENT`, duplicate → `EVIDENCE_NATIVE_HOST_EXTENT`, uncompiled → `EVIDENCE_SET`, extra Foundation entry → passes |
| `git show b9aaa2b:…/EngineAccessPolicy.cs` presenter line counts | 251 inspection, 0 Foundation |
| Scratch script: pre-delta SHA-256 of the 31 changed files against every tracked text file outside `.planning/` | Only `IdentityKit.cs` `cead6739…`, in historical legacy-label rows, equal to the phase-base content |
| Read `.local/runs/game-tests/b859ccea-3ecd-4d9f-a1d0-df01587b7f4b/summary.json` and `basic.pure/tests.json` | Revision `d0355b9…`; 11 pass rows; `basic.pure` 213 of 213 passed, including the four new `Phase06InventoryInteractionTests`. `git diff --stat d0355b9 997c5cb` changes only `06-RENDERED-EVIDENCE.md`, so the C# under test equals HEAD. |
| awk line-length check on the six changed C# files | No line over 120 characters |
| `git status --short` after the runs | Clean |

The scratch scripts and fixtures were written to the session scratchpad, outside the repository.

### Evidence limits

- This review covers source, the Node unit tests, the three `--check` tools and scratch replays. No Godot launch, rendered, LAN, inspection or asset-pipeline case was run, including `acceptance.artifacts-source` and `runner.prelaunch-source`. The xUnit result comes from the existing `b859ccea` report, not from a run by this reviewer.
- The `--position` and off-screen behaviour in RR3-03 and the scrollbar occlusion in N4 come from knowledge of the engine and platform, not from the pinned 4.7.2 engine source.
- This review does not replace the 06-15 fresh full selected-set run or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or any earlier review in this file)_

## Repair round 3 re-review (2026-11-28)

**Reviewed revision** `1cd8c2037018` (HEAD of `feature/06-survivors-inventory-and-combat`, clean tree)

**Fix-delta range** `37379fa..1cd8c20` (base `37379fa2e65859d03304663c3db7411a668aefc8`, the commit that recorded "Repair round 3 review (2026-11-28)"; `997c5cb..37379fa` changes only this file). The delta repairs RR3-01 to RR3-03 and notes N2 and N3 of that review. The commits are:

- 9443d17 (RR3-01): `choose` fails after the second missed walk, and H14 `broken-equipped-preview` checks the Condition selector.
- eaf2ace (RR3-02): `requireColumn` takes `{library, bodies}` and measures a body view from `bodyInset` left of its leftmost body. H17 `explicit-death` passes the corpse.
- b0ed757 (RR3-03): the LAN driver reports the virtual screen, `requireSlotsFit` checks every used slot in `start()`, and `local-testing.md` states the desktop requirement.
- e8b1913 (N2), a9ed0f1 (N3), 1cd8c20 (rederivation of the `export-profile.cjs` module hash and the dependent `delivery.json`/`pack-index.json` hashes).

`git diff --stat 37379fa..1cd8c20`: 11 files, 147 insertions, 32 deletions.

**Depth** Deep.

**Status** `issues_found`: 0 P0/P1, 0 P2, 1 P3 (RR3-04, open). RR3-01, RR3-02, RR3-03, N2 and N3 are resolved. The new desktop check measures the bounding rectangle of the virtual screen, so it passes some desktops on which a slot is not fully visible (RR3-04). Commit messages were read as narration only. Every claim was checked against the source.

**Reviewer** gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow at deep depth). This reviewer did not author the repairs and did not perform any earlier review in this file. Severity mapping: Critical = P0/P1, Warning = P2, Info = P3.

### Files reviewed (11)

These are the files from `git diff --name-only 37379fa..1cd8c20`. Callers and dependencies were also read: `IdentityKit.cs` (`BuildCorpse`, layout constants), `CorpsePreview.cs` (`Project`, `Outline`), `CharacterPreview.cs` (the Condition selector), `FoundationDiagnostics.cs` (`Observe`, `ReadPhase06`), `FoundationRoot.cs` (the `Observe` call), and `lan-checks/scenarios.cjs` (every `driver(...).start()` caller).

- `docs/workflow/local-testing.md`
- `src/godot-game/game/content/pack-index.json`
- `src/godot-game/game/content/packs/delivery.json`
- `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`
- `src/godot-game/tests/scenarios/phase06-inspection.cjs`
- `src/godot-game/tests/scenarios/phase06-rendered.cjs`
- `src/godot-game/tools/asset-pipeline/cases/export-profile.cjs`
- `src/godot-game/tools/asset-pipeline/required-cases.json`
- `src/godot-game/tools/lan-checks/network.cjs`
- `src/godot-game/tools/lan-checks/rendered.cjs`
- `src/godot-game/tools/lan-checks/windows-input.ps1`

### Status of the repair round 3 findings and notes

- **RR3-01 (P2): resolved.**
  - **Fail-closed retry.** `choose` keeps the last `selected` value. After the second walk it fails with `INSPECTION_MENU_SELECTION <node> expected=<index> <label> selected=<value>` (`phase06-inspection.cjs:208-217`). A missing value gives `selected=undefined` and still fails.
  - **Every caller.** `choose` is the only path for `option`, `select`, `columnOption`, `resourceStep` and the reset step (`:132,235,307`), so no step can pass on a menu that missed twice.
  - **H14.** The H14 step now also checks `Slots/Condition/Select.selected == 1` (`:360-361`). `CharacterPreview.cs:203,844-848` adds exactly `Usable` and `Broken` to one `OptionButton`, so index 1 is Broken.
  - **Tests.** `run([2, 2, 0])` can fail: a third walk would read the 0 and return, so the rejection also proves that the retry stops after two walks. `run([1, null])` covers a null read (`phase06-drivers.test.cjs:1044-1057`).
  - **Remaining gap.** The first wrong walk still applies its row before the retry, and the record does not show it. The scenario steps that this side effect could affect would fail on their own checks rather than pass falsely (H17 `restore-silent-corpse`, for example, checks `eventCount`). This is a diagnostic gap, not a fail-open.
- **RR3-02 (P3): resolved.**
  - **The new measurement.** With `bodies`, `requireColumn` reads the position chain of each body node. It takes the art edge as `min(origin(body).x) - bodyInset` (`phase06-inspection.cjs:163-190`).
  - **H17.** H17 `explicit-death` passes `resource + '/Art/Corpse'` (`:385-386`). `IdentityKit.BuildCorpse` places `Corpse` at the `Art` origin and, for CH-13, the pile at `+CompanionOffset` (`IdentityKit.cs:1035-1060`), so the corpse is the leftmost body. Its selected outline starts at local x = -24 (`CorpsePreview.cs:422`), which agrees with `BodyInset`.
  - **Regression control.** The JS `bodyInset` is bound to the C# `BodyInset`, and the `Art.Position` line is matched. The test replays the reverted placement (`Art` at `ArtLeft`), which is rejected with `Identity reaches the art at x=<surface.x + 256>`, and shows that the old Art-origin measurement passed it (`phase06-drivers.test.cjs:1143-1175`).
  - **AN-09.** AN-09, whose companion sits at `-CompanionOffset`, has no column check, so `bodies: [corpse]` is complete for the only body view that is checked.
- **RR3-03 (P3): resolved at the reported scenario.**
  - **Probe.** The driver reads `GetSystemMetrics` 76 to 79 (`SM_XVIRTUALSCREEN` to `SM_CYVIRTUALSCREEN`) after `PhysicalCoordinates()` on the same script thread (`windows-input.ps1:61,193-194`).
  - **Check.** `start()` passes every non-null `windowSlot` to `requireSlotsFit` before it returns (`rendered.cjs:56-60`). All four `start()` callers await it before the first input, and `create` closes the driver and peers when it throws (`lan-checks/scenarios.cjs:72-74`).
  - **The reported desktops.** A 2560×1440 or 1920×1080 single monitor now fails with `WINDOW_SLOT_DESKTOP … slot=1` (or `slot=2`). An unread or zero desktop fails with `WINDOW_SLOT_DESKTOP_UNREAD`.
  - **Documentation.** The requirement is stated in `local-testing.md:12`.
  - **Limit.** The bounding-rectangle measurement leaves a fail-open edge (RR3-04).
- **N2: resolved.** `PROFILE_ENGINE_VERSION` now names `executable`, which is the binary that `--version` runs (`export-profile.cjs:196-198`). The import and settings commands at `:217,230` run the same binary, so the new comment is true. The rederived `moduleSha256` `684c7d56…` equals the file's SHA-256. `required-cases.json` hashes to `b864b378…`, and `delivery.json` hashes to `605fdadd…` at 102615 bytes, which match the rederived references.
- **N3: resolved.** `FoundationRoot.cs:186` passes `_inventory.LastPress` on every observed frame. `ReadPhase06` emits `ItemPress` whenever the owned phase has a run render, with the inventory open or closed (`FoundationDiagnostics.cs:110-146`). The new comment at `phase06-rendered.cjs:89-91` is therefore true.

### Findings

| ID | Severity | File:line | Problem | Failure scenario | Fix |
| --- | --- | --- | --- | --- | --- |
| RR3-04 | P3 (Info) | `src/godot-game/tools/lan-checks/windows-input.ps1:191-193`, `src/godot-game/tools/lan-checks/network.cjs:69-79`, `docs/workflow/local-testing.md:12` | `requireSlotsFit` checks each slot against `SM_*VIRTUALSCREEN`. That value is the bounding rectangle of all monitors, including the taskbar, not the area where a window is visible and can be clicked. `local-testing.md:12` says that a desktop of at least 2700×1780 "whatever the display scaling, holds all four slots" and that a slot that does not fit "fails with `WINDOW_SLOT_DESKTOP` rather than with a later `DRIVER_MOUSE_POINT_NOT_OWNED`". Neither statement holds when part of the bounding rectangle is not usable. | (1) The documented minimum: a single 2700×1780 monitor at 150 percent or more with the default bottom taskbar (about 60–110 physical pixels high). The check passes, but the taskbar, which is always on top, covers the bottom rows of slots 2 and 3, whose client areas end at y = 1720. A click there is owned by the shell, so the driver fails with `DRIVER_MOUSE_POINT_NOT_OWNED` (`windows-input.ps1:186,238`). That is the confusing symptom RR3-03 set out to replace. (2) Two monitors: 2560×1440 at (0,0) and a portrait 1440×2560 at (2560,0). The virtual screen is 4000×2560, so the check passes. Rows 1440–1720 of slot 2 lie on no monitor, so the cursor cannot reach them. Both scenarios are inferred from the Win32 definitions of the virtual screen and the work area, and neither was run. The development desktop (one 3840×2160 monitor) is not affected. | Report each monitor's work area (`EnumDisplayMonitors` + `GetMonitorInfo` `rcWork`) instead of the virtual screen. Require each slot's outer bounds to lie inside one work area, or at least each client rectangle inside their union. Add a rejection control for a bounding rectangle with a gap and one for a taskbar-reduced work area. Reword `local-testing.md:12` to describe the area that is actually checked. |

### Notes and questions (not findings)

- **N6** The RR3-03 fix states the requirement in `local-testing.md`, not in `setup.md` as RR3-03 suggested. That finding named both files as places where the requirement was missing, so either location satisfies it.
- **N7** The H14 `selected == 1` check duplicates what `choose` now enforces. It is harmless, and it records the selection in the saved checkpoint.

### Checks actually run

| Command | Result |
| --- | --- |
| `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs src/godot-game/tools/game-tests/*.test.cjs` | 136 tests, 136 pass, 0 fail |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 23 changed, 22 added; sourceInputsSha256 73a560953fdccce57a55c9f97b8606a1c41c2ba7f5b4d53fb15d44d11dc5c375` |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings 1cd8c2037018 rows=612 checked=301 sourceStages=19 callers=6 repositorySha256=ba779f6156f65e0dc8bc831eb0aac7d89fb2008df6740d2215a890771dc94542` |
| `sha256sum` and `wc -c` of `export-profile.cjs`, `asset-pipeline/required-cases.json` and `packs/delivery.json` | `684c7d56…`, `b864b378…` (691440 bytes) and `605fdadd…` (102615 bytes), each equal to its rederived reference |
| `git status --short` before and after the runs | Clean |

### Evidence limits

- This review covers source, the Node unit tests and the three `--check` tools. No Godot launch, rendered, LAN or inspection case was run. In particular, neither H14 nor H17 nor a rendered LAN group was run against the new checks.
- `GetSystemMetrics` returning physical pixels under the per-thread PMv2 context, and the taskbar and monitor-gap behaviour in RR3-04, come from knowledge of the Win32 platform. They were not observed on this machine. Whether the pinned engine moves a window whose `--position` lies partly outside every monitor was not checked in the engine source.
- This review does not replace the 06-15 fresh full selected-set run or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or any earlier review in this file)_

## Orchestrator acceptance of the repair round 3 re-review (2026-11-28)

- **RR3-04 (P3): accepted, with a doc correction.** Local testing runs only on the development Windows desktop, a single 3840×2160 monitor, where every slot lies inside the work area. The false claims in `docs/workflow/local-testing.md` step 4 are corrected: they now state that the check uses the virtual screen and cannot see the taskbar or monitor gaps. A work-area check (`EnumDisplayMonitors`/`rcWork`) stays open for the first non-development desktop (Phase 10 Linux/other-machine rendering).
- RR3-01, RR3-02, RR3-03, N2 and N3 are resolved per the re-review. N1 (Foundation presenter entries outside compiled proof) and N4 (inferred library-bottom scrollbar click) stay open items for 06-25-SUMMARY and 06-15.
- Status: clean.

_Accepted by the orchestrator of `/gsd-autonomous --only 6`, not an independent reviewer._

## Repair rounds 4–5 review (2026-11-29)

**Reviewed revision** `238cad15923f39e138e19fcb4c5146c96c21bb03` (clean tree)

**Fix-delta range** `89f2c4f..238cad1` (base `89f2c4ff4494e621ce85ae2c53f1b816609fc687`). The delta covers repair rounds 4 and 5 of plan 06-25:

- Round 4: 5fc5ebb (R2b-1, solo pouch close and preview predicates), febc674 (R2b-2, focus sink first hide), 56b0c88 (R2b-6, named window-slot covers and challenger retirement), d061130 (R2b-3 moving host focus and window-message join, R2b-4/R2b-5 diagnostics), a417d73 (tests), c0e796b (record).
- Round 5 (creator decision D-49): 6b9b8c3 (host and one guest in the manifest, catalog and `phase06.lan`, walkers in turns, `rendered.admission` deferred, `.four-player` variants, role batches, `--failed` planned filter), 21eb98a (tests), 7697876 (D-49 docs), fa48ddf (guest1 as the lost guest), 238cad1 (record).

`git diff --stat 89f2c4f..238cad1`: 24 files, 978 insertions, 274 deletions.

**Depth** Deep.

**Status** `issues_found`: 0 P0/P1, 1 P2 (RR4-01) and 3 P3 (RR4-02 to RR4-04), all open.

- **D-49.** Every case that runs on the development PC implements it as decided. Walkers walk one at a time by focused physical input, the two-role manifest rows and catalog rows agree, and the admission case is planned.
- **Fail-closed paths.** The repair filter, slot covers, role batches, terminal validation, sink hide and pouch close all fail closed where this review could trace them.
- **Where the defects are.** The defects concern the planned Phase 11 forms and two reduced checks that can no longer fail.
- **Method.** Commit messages were read as narration only. Every claim was checked against the source.

**Reviewer** gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow at deep depth). This reviewer did not author the repairs and did not perform any earlier review in this file. Severity mapping: Critical = P0/P1, Warning = P2, Info = P3.

### Files reviewed (17)

These are the files from `git diff --name-only 89f2c4f..238cad1`, without `.planning/`. The review also read their callers and consumers:

- `game-tests/suites.cjs` (`renderedLan`)
- `game-tests/scenario-group.cjs` (`selectedCases`)
- `lan-checks/check.cjs` (`select`, `--failed`, `main`)
- `lan-checks/catalog.cjs` (`validate`)
- `lan-checks/evidence.cjs` (`reconcile`)
- `tests/scenarios/phase06-rendered.cjs` (`after`, `committed`, `choose`, `drag`, `explainPress`)

It also read the planning changes for what they claim about the code: REQUIREMENTS, ROADMAP, STATE, 03-SCENARIOS, 06-CONTEXT D-49, 06-SCENARIOS, and the "Run 2b", "Repair round 4" and "Repair round 5" sections of 06-RENDERED-EVIDENCE.

- `docs/workflow/lan-foundation-checks.md`
- `docs/workflow/local-testing.md`
- `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`
- `src/godot-game/tests/scenarios/phase06-headless.cjs`
- `src/godot-game/tests/scenarios/phase06-lan.cjs`
- `src/godot-game/tests/scenarios/phase06-solo.cjs`
- `src/godot-game/tools/game-tests/catalog.cjs`
- `src/godot-game/tools/game-tests/catalog.json`
- `src/godot-game/tools/game-tests/catalog.test.cjs`
- `src/godot-game/tools/game-tests/check.cjs`
- `src/godot-game/tools/game-tests/runner.test.cjs`
- `src/godot-game/tools/gameplay-checks/windows-input.ps1`
- `src/godot-game/tools/lan-checks/network.cjs`
- `src/godot-game/tools/lan-checks/rendered.cjs`
- `src/godot-game/tools/lan-checks/required-cases.json`
- `src/godot-game/tools/lan-checks/scenarios.cjs`
- `src/godot-game/tools/lan-checks/terminal.cjs`

### Per-area verification

- **`--failed` and the planned filter.**
  - **What is dropped.** `repairFailures` (`check.cjs:76-79`) drops a failed or blocked row only when the current catalog holds the same ID with `status: 'planned'`.
  - **What is kept.** A required case is always kept. An unknown ID is kept and then fails `select` with `SELECTION_CASE`. If every failure is planned, `select` receives an empty value and fails. No required case can be dropped silently.
  - **How the drop is recorded.** The dropped planned IDs appear in `omitted` with the generic planned reason. They are not marked as previous failures (note N1).
- **Selector and owners.** Deferred and variant rows get `owner: 11` and `status: 'planned'`, with no `acceptancePhase` (`catalog.cjs:203-209,231-245`). `select` excludes them in every mode, and case mode rejects them with `SELECTION_PLANNED`. The run orders in `lan-checks.G3.four-player` are unique (1–7), so `CATALOG_RUN_ORDER` holds.
- **Window-slot covers.**
  - **Slot choice.** `windowSlot` takes a free slot first. It then needs an integer cover in range, or it fails with `WINDOW_SLOT_EXHAUSTED` or `WINDOW_SLOT_COVER` (`network.cjs:58-63`).
  - **Cover rules.** `claimWindowSlot` refuses a third window in a slot (`:84-90`). `extra()` resolves the cover from a live peer's own `windowSlot` (`scenarios.cjs:82-83`).
  - **Retirement.** `retire()` waits for exit code 0. `close()` quits the newest extras first.
  - **Development PC.** No reachable path launches a fifth live peer. G2 has at most three peers, and G3/G4 have the host, guest1 and one replacement.
- **Role sets and set switching.**
  - **Batches.** `batches()` requires `host` first, at least two roles and distinct roles.
  - **Reuse.** A G4 batch reuses only an unclosed G3 state with the same role key whose peers are all alive. Any other new set first shuts every live set (`scenarios.cjs:408-439`).
  - **Closing.** `shut` marks a state closed before closing it, so `finally` does not close it twice. A close failure invalidates that set's results.
- **Terminal loss.** Production validation accepts only `rendered.host-loss` with `host`, or `rendered.guest-lifecycle` with `guest1` or `guest2`. It also checks the PID, nonce, declaration time and intentional kill (`terminal.cjs:17-27`). The two-role case loses `state.peers[min(2,count-1)]`, which is guest1. The replacement keeps the role `guest1` and has no expected loss.
- **Walkers in turns.**
  - **Input.** Each turn focuses the walker and holds D by physical `SendInput`. That is the default of `r.nativeKey`, which goes through `foreground.cjs`. The turn waits until the focused walker reports direction 1.
  - **Speed.** Over at least 1000 ms of actor time from its first authoritative advance, the turn requires a displacement of 2.85–3.15 subunits per ms.
  - **Other actors.** No other actor may move between the turn start and the end of the measured window.
  - **Stop and arrival.** The host must accept the walker's `Direction 0` intent, and the authoritative position must rest for 100 ms. Every peer must then show that exact position, visible and inside its camera (`scenarios.cjs:211-249`).
  - **Provenance.** `physicalInputCredit: true` is true for this path, and `simultaneousPhysicalInputCredit: false` is kept. A failed turn releases D.
- **Moving join.**
  - **Order.** The guest prepares a keyboard-focused `Browser/JoinAddress`, and the host takes the foreground. The host must be focused with direction 1 before `before` is read.
  - **Join.** The join is a window-message Enter, so the host keeps the foreground. `after > before` is read after the guest is ready (`scenarios.cjs:284-307`).
  - **Credit.** The result records `joinDelivery` with `physicalInputCredit: false`, and the movement keeps its synthetic provenance. Neither `reconcile` nor the catalog gives either one physical credit.
  - **Failure.** A lost GUI focus or an unhandled Enter times out at `moving admission`, so the case fails closed.
- **Focus sink.** The script creates the handle and calls `ShowWindow(handle, SW_HIDE)` before `Show()`. `SINK_POINT_NOT_OWNED` now reports visibility (`gameplay-checks/windows-input.ps1:120-136`). A repeated focus cycle in the same driver makes only a redundant hide. The Win32 first-`ShowWindow` substitution rests on the round-4 reproduction and was not observed again here.
- **Solo pouch close.**
  - **Close step.** `choose` clicks the single visible, enabled `CloseBag_<pouch>`. The wait reads only the latest draw, so a draw from before the click, with the pouch still open, cannot satisfy it. A missed click times out.
  - **Preview.** The new `shaped` predicate never reads the size of a missing preview, and `explainPress` reports the press on failure (`phase06-solo.cjs:140-160`).
- **Two-role reductions.**
  - **Cases checked.** The `phase06.lan` cases `population`, `conflicts` and `succession` check their reduced forms as the case inventory says. So do the lan-checks cases `browser`, `moving-join`, `walkers`, `timing` (8 rows and a 4-row stopped matrix in `reconcile`), `focus`, `guest-lifecycle`, `host-end` and `host-loss`. RR4-03 and RR4-04 are the exceptions.
  - **Headless case.** `phase06.headless.lan-privacy` still requires four participants (`phase06-headless.cjs:463`), so the relaxed `privacy` count does not weaken the headless case.

### Findings

| ID | Severity | File:line | Problem | Failure scenario | Fix |
| --- | --- | --- | --- | --- | --- |
| RR4-01 | P2 (Warning) | `src/godot-game/tools/game-tests/catalog.cjs:231-245`, `src/godot-game/tools/game-tests/suites.cjs:151,167`, `src/godot-game/tools/lan-checks/scenarios.cjs:127,143`, `src/godot-game/tools/lan-checks/required-cases.json` (`phase11Variant` blocks), `src/godot-game/tools/game-tests/catalog.test.cjs:100` | The lan-checks `.four-player` catalog rows declare four roles (or four hosts) but cannot run them. `fourPlayerRow` keeps the base row's `legacyId`, and the test at `catalog.test.cjs:100` requires that. `renderedLan` selects manifest rows by `legacyId` and maps results back by `legacyId`. No code reads `phase11Variant` outside the catalog. The lan-checks runner never sees `phase11Variant.roles`, `hosts`, `imagesByRole` or `screensByRole`. `item.hosts` is never set on a manifest row, so the `hosts>1` branch of `rendered.browser` cannot run. `phase06.lan` handles this correctly through `rolesFor`, but the lan-checks variants do not. The claim in 06-RENDERED-EVIDENCE "Repair round 5" and D-49, that each variant is "the same steps with four roles", is false for the nine lan-checks variants. | ROADMAP Phase 11 criterion 9 names these IDs as the four-player proof. When Phase 11 makes `lan-checks.rendered.timing.four-player` required, the runner dispatches `rendered.timing` with `host, guest1`. `evidence.reconcile` checks it against the two-role manifest row, which needs 8 timing rows, not 48. The `.four-player` ID then records a pass without four players. `rendered.browser.four-player` likewise passes after discovering one host, and `walkers.four-player` passes after two walkers. Nothing fails. This was inferred from the dispatch code. No Phase 11 run exists. | Give each variant its own dispatch identity, for example `legacyId: item.id + '.four-player'`. Make the lan-checks `select`/`run` path materialize `{...item, ...item.phase11Variant}` for that ID, as `phase06-lan.cjs` does with `rolesFor`. Replace the `legacyId` equality test with one that runs the variant through `select` and checks four roles, `hosts: 4` for `browser`, and the four-role `imagesByRole` for `timing`. Until then, correct the "same steps with four roles" claim. |
| RR4-02 | P3 (Info) | `src/godot-game/tools/lan-checks/required-cases.json:1478,1535`, `src/godot-game/tools/lan-checks/catalog.cjs:12`, `src/godot-game/tools/lan-checks/check.cjs:15,64`, `docs/workflow/lan-foundation-checks.md:34` | `rendered.admission` gets `deferredTo: 11` but keeps `status: "required"`. Only the game-tests catalog derivation reads `deferredTo`. The standalone Phase 3 runner still requires the case (`validate` requires `status==='required'` for every row) and selects it in `--all`, `--group rendered` and `--failed`. `--verify-completion` still requires it. `lan-foundation-checks.md:34` says that `rendered.admission` is a planned Phase 11 case. The same paragraph documents `--group rendered` as a usage. | `node src/godot-game/tools/lan-checks/check.cjs --group rendered` on the development PC runs admission. `batches()` gives it its own `G3-4-peer` set: host, guest1, guest2, guest3, then the capacity, race and duplicate challengers. That is up to seven windows, against D-49 part 2 ("every rendered on-screen LAN case on the development PC runs a host and one guest"). Its failure then fails the standalone report, and a `--failed` repair reruns it. This case fails closed. It does not pass falsely. It does contradict the decision and the documentation. | In the lan-checks `select`, exclude rows with `deferredTo` from `--all`, `--group` and `--failed`, and reject them in `--case` (or keep `status` and `deferredTo` consistent and accept `planned` in `validate`). Exclude them from `verifyCompletion`'s required set, with a stated omission. Alternatively, state in `lan-foundation-checks.md` that the standalone runner still runs admission. |
| RR4-03 | P3 (Info) | `src/godot-game/tests/scenarios/phase06-lan.cjs:253-261`, `.planning/phases/06-survivors-inventory-and-combat/06-SCENARIOS.md:38` | In the two-role `phase06.lan.succession`, the Previous and teammate-list steps cannot fail. After Next, the host already follows `order[0]`, the only teammate. `prior` waits only for a draw after the pre-click frame on which the host follows `order.at(-1)`, which is the same teammate. `chosen` passes no minimum frame, and its predicate (following `target`, Respawn enabled, `choicesMatch`) is already true before the list click is handled. The saved scenario still says "follow the only teammate via Next/Previous/list". The case inventory does not say that these two steps no longer prove anything. | A regression that makes `PreviousTeammate` or the `Teammate_<slot>` buttons do nothing in the spectator card passes `phase06.lan.succession` on the development PC. The record still holds `succession-previous` and `succession-chosen` images as if each control had acted. Only the planned Phase 11 variant, which has three teammates, can catch the regression. | Assert that each click was handled, for example by a press receipt or a follow-selection sequence that increases after the click's frame. Pass the click's frame as `chosen`'s minimum frame. Otherwise, mark both images as non-distinguishing in the two-role form and say so in 06-SCENARIOS and the case inventory. |
| RR4-04 | P3 (Info) | `src/godot-game/tests/scenarios/phase06-lan.cjs:200-201` | The new assertion "only the winner's committed total changes" cannot fail. `committed` starts each peer at `money(originals[index].draw.input)`, and only `first` is ever updated. `at(peer)` is `originals[state.peers.indexOf(peer)]`, so for every other peer the two sides are the same value from the same draw. The real check is the `final` predicate `money(row) === committed.get(peer)`. The replaced `assert.equal(committed.get(host), …)` had the same flaw. | If the guest's withdrawal also applied, `committed` would still hold its original total, so this assertion passes. Only the `final` pictures would time out. The assertion's message names a property that it does not check. A reader of the record or the test could believe the property is checked twice. | Remove the assertion, or compare each non-winner's `money` in its `final` draw with its original draw: `final[state.peers.indexOf(peer)].draw.input`. |

### Notes and questions (not findings)

- **N1** The plan's `omitted` list includes a `--failed` run's dropped planned IDs, but they are not identified as previous failures. A reader of `selection.json` cannot tell from it that `lan-checks.rendered.admission` failed in `ee17949e`. The open item in "Repair round 5" already covers the effect on the 06-25 Task 2 count of 57. A `repairDeferred` list in the plan would make it explicit.
- **N2** `lostGuests` accepts guest1 and guest2 for either form. A four-player variant that wrongly killed guest1 would still validate. Only the harness declares expected losses, so the effect is limited.
- **N3** In `walkTurn`, the other actors are checked for stillness only at the two ends of the measured walk window. They are not checked during the stop and the arrival waits. If an actor moved during those waits and returned to the same position, the check would miss it. No such movement is plausible while their windows are unfocused.
- **N4** The two-role `conflicts` gives the authority host the winning withdrawal, so the loser's stale cell is likely corrected before its click (`staleCell` false, no denial receipt). The case still requires no duplicate and a corrected cell, as its saved row allows. The exact race stays with the headless companion.

### Checks actually run

| Command | Result |
| --- | --- |
| `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs src/godot-game/tools/game-tests/*.test.cjs src/godot-game/tools/lan-checks/*.test.cjs` | 174 tests, 174 pass, 0 fail |
| Node read of `game-tests/catalog.json` for the `phase06.lan` and `.four-player` rows | Two-role rows required with owner 6, four-role variants planned with owner 11 |
| `git status --short` before and after | Clean |

### Evidence limits

- This review covers source, the planning claims and the Node unit tests. No Godot launch, rendered, LAN or inspection case was run. In particular, this reviewer observed no walkers, moving-join, focus-sink or solo inventory run. The round 4–5 diagnostic runs in 06-RENDERED-EVIDENCE used a diagnostic review record and are not phase evidence.
- RR4-01 and RR4-02 are inferred from the dispatch and selection code. Neither was executed. The first-`ShowWindow` behaviour behind the sink fix rests on the round-4 reproduction.
- This review does not replace the 06-15 fresh full selected-set run or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or any earlier review in this file)_

## Repair rounds 4–5 re-review (2026-11-29)

**Reviewed revision** `0410988324482ee3a8107f69b7e2f28a72a4c6ed` (HEAD of `feature/06-survivors-inventory-and-combat`, clean tree)

**Fix-delta range** `508f0aa..0410988` (base `508f0aa5ec51eb3b459dd817c97b7222d81de03c`, the commit that recorded "Repair rounds 4–5 review (2026-11-29)"). The delta repairs RR4-01 to RR4-04 and amends 06-25-PLAN under D-49. The commits are:

- b7cca29 (RR4-01): each lan-checks `.four-player` form gets its own `legacyId` and runs with its own `phase11Variant` fields.
- 0f243cc (RR4-02): the standalone lan-checks runner leaves planned cases to Phase 11 in `--all`, `--group`, `--failed` and `--verify-completion`, and rejects them in `--case`.
- 526ccda (RR4-04): `othersUnchanged` compares each loser's final total with its total before the conflict.
- a499c44 (RR4-03): `chooseFollow` and the two-player succession order of Next, rejoin, Previous, rejoin and list.
- 0410988 (D-49 amendment of 06-25-PLAN): the two `<verify>` scripts exclude the planned D-49 run-1 ids.

`git diff --stat 508f0aa..0410988`: 17 files, 295 insertions, 58 deletions.

**Depth** Deep.

**Status** `issues_found`: 0 P0/P1, 0 P2, 1 P3 (RR4-05, open). RR4-01, RR4-02, RR4-03 and RR4-04 are resolved. D-49 was not reopened. Commit messages were read as narration only. Every claim was checked against the source.

**Reviewer** gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow at deep depth). This reviewer did not author the repairs and did not perform any earlier review in this file. Severity mapping: Critical = P0/P1, Warning = P2, Info = P3.

### Files reviewed (17)

These are the files from `git diff --name-only 508f0aa..0410988`. The review also read their callers and consumers:

- `lan-checks/scenarios.cjs` (`run`, `batches`, `take`, `g3` guest-lifecycle and host-loss)
- `lan-checks/evidence.cjs` (`reconcile`, `loadReport`)
- `lan-checks/terminal.cjs` (the allowed case IDs)
- `game-tests/check.cjs` (`repairFailures`)
- `game-tests/catalog.cjs` (`lanRows`)
- `tests/scenarios/phase06-rendered.cjs` (`last`, `control`, `click`, `choose`, `picture`)
- `game/foundation/FoundationSpectator.cs` (`Cycle`, `Follow`, `UpdateFollow`, `ReadTeammates`)
- `game/foundation/FoundationSpectatorPanel.cs` (the Previous and Next disabled state)

The files reviewed:

- `.planning/phases/06-survivors-inventory-and-combat/06-25-PLAN.md`
- `.planning/phases/06-survivors-inventory-and-combat/06-RENDERED-EVIDENCE.md`
- `.planning/phases/06-survivors-inventory-and-combat/06-SCENARIOS.md`
- `docs/workflow/lan-foundation-checks.md`
- `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`
- `src/godot-game/tests/scenarios/phase06-lan.cjs`
- `src/godot-game/tools/game-tests/catalog.cjs`
- `src/godot-game/tools/game-tests/catalog.json`
- `src/godot-game/tools/game-tests/catalog.test.cjs`
- `src/godot-game/tools/game-tests/runner.test.cjs`
- `src/godot-game/tools/game-tests/suites.cjs`
- `src/godot-game/tools/lan-checks/catalog.cjs`
- `src/godot-game/tools/lan-checks/check.cjs`
- `src/godot-game/tools/lan-checks/evidence.cjs`
- `src/godot-game/tools/lan-checks/revisions.test.cjs`
- `src/godot-game/tools/lan-checks/scenarios.cjs`
- `src/godot-game/tools/lan-checks/selection.test.cjs`

### Status of the rounds 4–5 findings

| ID | Status | Reason |
| --- | --- | --- |
| RR4-01 (P2) | Resolved | **Dispatch identity.** `fourPlayerRow` sets `legacyId: row.legacyId + '.four-player'` (`game-tests/catalog.cjs:237`). `renderedLan` selects with `{planned: true}`, and `lanOutcomes` maps each result back by its own `legacyId` (`suites.cjs:152,171-176`). <br>**Fields applied.** The lan-checks `select` resolves the ID through `expand`. `variant()` spreads `phase11Variant` over the base row, so `roles`, `hosts`, `imagesByRole`, `screensByRole` and `title` are applied (`lan-checks/catalog.cjs:32-33`). <br>**Dispatch.** `g2`/`g3` dispatch on `caseOf` (`scenarios.cjs:115-117,285-286`). So `browser.four-player` launches three extra hosts (`hosts` 4), and `batches` launches the four roles in `G3-4-peer`. <br>**Checks.** `take` captures every variant role. `terminateExpected` gets the base ID, which `terminal.cjs:23-24` accepts. `reconcile` keys the timing matrix on `caseOf` and checks `peers` against the variant's `imagesByRole`/`screensByRole`. No other `item.id` comparison exists in `reconcile`. <br>**Correction.** The "Correction (2026-11-29)" in 06-RENDERED-EVIDENCE now holds. The manifest has eight variants, not the nine RR4-01 stated. The new tests run the variants through `select` and `scenarios.run`. |
| RR4-02 (P3) | Resolved | **Selection.** `select` drops rows with `deferredTo` from `--all` and `--group`, and `--group rendered` therefore never selects `rendered.admission`. `--case` rejects them with `SELECTION_PLANNED` unless the caller passes `{planned: true}`, and only `renderedLan` does. <br>**Repair.** `repairIds` drops a deferred failure from `--failed`. It keeps an unknown ID, which then fails `select`. It fails with `NO_FAILED_CASES_BEFORE_PHASE_11` when only planned IDs failed. <br>**Completion.** `verifyCompletion` requires `runnable(...).required`, which is the saved Phase 3 selection without the planned IDs of the current manifest (`evidence.cjs:199-200`). <br>**Record.** The summary records `deferred`, and the console prints it. `lan-foundation-checks.md:34` no longer contradicts the runner for `rendered.admission`. See RR4-05 for the four-player forms. |
| RR4-03 (P3) | Resolved | **Guard.** `chooseFollow` asserts on the latest host draw that the host is spectating and does not follow the click's target. `control()` then waits for an enabled control (`phase06-rendered.cjs:117-127`). Previous and Next are disabled while `Teammates` is empty (`FoundationSpectatorPanel.cs:128-129`), so a click is never sent to a control that cannot act. Every picture after a click now waits for a draw after the click's frame. <br>**Two-player order.** `Cycle` with `Followed` null picks the first or last teammate, and `Follow` clears `FollowNotice` (`FoundationSpectator.cs:110-133`). After Next, Previous is clicked only once the rejoined teammate is ready and unfollowed. The list is clicked only after a second leave and rejoin, with the target eligible and unfollowed. So a control that does nothing leaves `follows(target)` false, and its picture times out. <br>**Preserved check.** The "rejoined teammate not yet followed" wait keeps the old property of no automatic follow after rejoin. <br>**Four-player form.** Next, Previous and the list each change the followed teammate (`order[0]`, `order[2]`, `order[1]`). <br>**Docs.** 06-SCENARIOS row 3 and the `catalog.json` action describe this order. |
| RR4-04 (P3) | Resolved | **What it compares.** `othersUnchanged` compares each non-winner's money in its own `final` picture with its own `originals` picture, which are two distinct draws in peer order. The unit test shows that the helper rejects a loser whose total changed. <br>**Redundancy.** The `final` predicate `money(row) === committed.get(peer)` already implies this assertion, so it cannot fail independently on a live run. That redundancy is the fix RR4-04 proposed, and the message now names the property that is actually enforced. No regression can pass because of it. |

### Amended `<verify>` scripts (06-25-PLAN Tasks 1 and 2)

- **Exclusion bound.** Both scripts exclude a run-1 id only when the current `loadCatalog` row exists and has `status === 'planned'`, `owner > 6` and a rationale matching `/D-49/`. A missing row, a required row, an owner of 6 or a rationale without D-49 keeps the id required.
- **Exact 57.** Both scripts check `run1.length !== 57` on the unfiltered run-1 failed or blocked list, before any exclusion. Both print the excluded ids on success.
- **Script 1, current state.** It passes with `required 56 planned under D-49 lan-checks.rendered.admission newly affected 1`.
- **Script 1, mutations.** It was run under a preload hook that removes `lan-checks.rendered.admission` from the Run 2 report. It then fails with `FAIL missing lan-checks.rendered.admission` in each of four cases: the catalog row made `required`, its owner set to 6, its rationale without D-49, or the row removed.
- **Script 2.** It fails closed (`FAIL no passing line`) because no focused pass exists yet. Its exclusion code is the same as script 1's.
- **Consistency with `--failed`.** `repairFailures` drops any planned id, and the scripts exclude only planned D-49 ids with an owner after 6. A planned id without a D-49 rationale would therefore fail the verify rather than pass silently.
- **Not pinned to one id.** The exclusion is bound to the current catalog, as the amendment states, not to the single id D-49 names. Under the same hook, a catalog edit that plans the run-1 failure `phase06.lan.succession` with a D-49 rationale passes script 1 with `required 55`. The only signal is the printed excluded list. This matches the amendment text, so it is recorded as note N1, not as a finding.

### Findings

| ID | Severity | File:line | Problem | Failure scenario | Fix |
| --- | --- | --- | --- | --- | --- |
| RR4-05 | P3 (Info) | `src/godot-game/tools/lan-checks/check.cjs:10-11,18,22-23`, `docs/workflow/lan-foundation-checks.md:34` | The comment and the doc say that `--all`, `--group` and `--failed` leave the planned cases out "and print them as deferred". The doc's planned cases are the four-player forms, the overflow hosts and `rendered.admission`; the comment covers four-player forms explicitly. But `split` runs only over `catalog.cases`, which holds no `.four-player` rows, since only `expand` creates them. `--all` and `--group rendered` therefore report `deferred: ['rendered.admission']`, as `selection.test.cjs` asserts, and never name the eight four-player forms. Only `--failed` against a report that holds a variant ID could print one. | A standalone `--all` run on the development PC writes `summary.json` with `deferred: ["rendered.admission"]` and prints "Deferred to Phase 11 (06-CONTEXT D-49), not run: rendered.admission". The doc says this list holds the planned cases. A reader who uses it to see what the standalone runner left to Phase 11 concludes that only admission is owed. The record omits the eight `.four-player` forms, including `rendered.timing.four-player`, which carries D-49's deferred timing proof. Nothing fails or passes wrongly. The record and the doc disagree. | Either have `--all`/`--group` split `expand(rows)`, so the variants appear in `deferred`, or reword the comment and doc: `deferred` names `deferredTo` cases only, and four-player forms are never selected and are listed in the shared catalog as planned owner-11 rows. |

### Notes and questions (not findings)

- **N1** The D-49 exclusion in both verify scripts reads the catalog at verify time. Any later run-1 id that a repair marks planned with an owner after 6 and a D-49-citing rationale is excluded, and is visible only in the success output. A tighter gate would also require `deferred` to equal `['lan-checks.rendered.admission']` (`required 56`). The amendment as written does not ask for that.
- **N2** In the two-player succession, the respawn now starts from a camera that follows the rejoined teammate, not from the held lost-target pose. The teammate does not move after it rejoins, so the start pose equals the old held pose, and `handover`'s expected outcome is unchanged. This rests on the persistent survivor keeping its position across rejoin, which no run has yet shown.
- **N3** RR4-04's live assertion is redundant with the `final` predicate (see the status table). The drivers test proves the helper, not an independent live check.

### Checks actually run

| Command | Result |
| --- | --- |
| `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs src/godot-game/tools/game-tests/*.test.cjs src/godot-game/tools/lan-checks/*.test.cjs` | 183 tests, 183 pass, 0 fail |
| The two 06-25-PLAN `<automated>` scripts, extracted verbatim and run from the worktree root | Script 1: exit 0, `required 56 planned under D-49 lan-checks.rendered.admission newly affected 1`. Script 2: exit 1, `FAIL no passing line` (expected; no focused pass recorded) |
| Script 1 under a preload hook (scratchpad only): admission dropped from Run 2, with its catalog row made required, given owner 6, stripped of its D-49 rationale or removed | Exit 1 with `FAIL missing lan-checks.rendered.admission` in all four cases. Planning `phase06.lan.succession` with a D-49 rationale: exit 0, `required 55` (N1) |
| Node reads of `required-cases.json`, `loadCatalog` and run `ee17949e` | Eight `phase11Variant` rows and one `deferredTo` row (`rendered.admission`). Run 1 holds 57 non-pass ids (39 fail, 18 blocked), and admission is the only one that is not required |
| `git status --short` before and after | Clean |

### Evidence limits

- This review covers source, the planning claims, the Node unit tests and the verify scripts. No Godot launch, rendered, LAN or inspection case was run.
- No run has executed the two-player succession order, the variant dispatch or the standalone deferral. RR4-01 and RR4-03 are resolved on code reading and unit tests, not on observed runs.
- This review does not replace the 06-25 focused attempt, the 06-15 fresh full selected-set run or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repairs or any earlier review in this file)_

## Orchestrator acceptance of the repair rounds 4–5 re-review (2026-11-29)

- **RR4-05 (P3): resolved in 74c1a3f.** The `lan-checks/check.cjs` comment and `docs/workflow/lan-foundation-checks.md` now say that `--all` and `--group` report only `deferredTo` rows (today `rendered.admission`) as deferred; the four-player forms are not catalog rows and are never selected there. Comment and doc only, no behaviour change. The three binding `--check` tools and `lan-checks/*.test.cjs` (20/20) pass on 74c1a3f.
- RR4-01 to RR4-04 are resolved per the re-review. Note N1 (the exclusion follows any catalog row that is planned with an owner after 6 and a D-49 rationale) matches the amendment as written; the verify scripts print every excluded id.
- Status: clean.

_Accepted by the orchestrator of `/gsd-autonomous --only 6`, not an independent reviewer._

## Repair round 6 review (2026-11-29)

**Reviewed revision** `c7f85ba8c0d4650f95ade1c76356f2080cbd675b` (HEAD of `feature/06-survivors-inventory-and-combat`, clean tree)

**Delta range** `a4e4349..c7f85ba` (base `a4e43499d065f3519f90abfbe09dd9ee1e2c8a3f`, the commit that recorded the Run 2c focused attempt). The delta applies the D-49 addendum of 2026-11-29 and moves the two-player `lan-checks.rendered.timing` case to Phase 11. The commits are:

- f68effe (R2c-1): `rendered.timing` gets `deferredTo: 11` and a `deferredReason`. `lanRows` keeps a deferred reduced case in its two-player run group (`fourParticipants`). The tests are updated.
- 2b7809e: the D-49 addendum in 06-CONTEXT, ROADMAP Phase 11 criterion 9, REQUIREMENTS, STATE, 03-SCENARIOS, `local-testing.md` and `lan-foundation-checks.md`.
- c7f85ba: the "Repair round 6" record in 06-RENDERED-EVIDENCE.

`git diff --stat a4e4349..c7f85ba`: 13 files, 64 insertions, 21 deletions.

**Depth** Deep.

**Status** `issues_found`: 0 P0/P1, 0 P2, 1 P3 (RR6-01, open). D-49 and its addendum were not reopened. Commit messages were read as narration only. Every claim was checked against the source, the run reports or a command.

**Reviewer** gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow at deep depth). This reviewer did not author the repair and did not perform any earlier review in this file. Severity mapping: Critical = P0/P1, Warning = P2, Info = P3.

### Files reviewed (13)

These are the files from `git diff --name-only a4e4349..c7f85ba`. The review also read their callers and consumers:

- `game-tests/catalog.cjs` (`select`, `validateCatalog`, `fourPlayerRow`)
- `game-tests/check.cjs` (`repairFailures`, `repairOptions`)
- `game-tests/suites.cjs` (`renderedLan`)
- `lan-checks/catalog.cjs` (`expand`, `variant`, `planned`, `runnable`)
- `lan-checks/check.cjs` (`select`, `repairIds`)
- `lan-checks/scenarios.cjs` (`g3`, `timed`, `batches`, `run`)
- `lan-checks/evidence.cjs` (`verifyCompletion`)
- the 06-25-PLAN `<verify>` scripts

The files reviewed:

- `.planning/REQUIREMENTS.md`
- `.planning/ROADMAP.md`
- `.planning/STATE.md`
- `.planning/phases/03-four-player-lan-foundation/03-SCENARIOS.md`
- `.planning/phases/06-survivors-inventory-and-combat/06-CONTEXT.md`
- `.planning/phases/06-survivors-inventory-and-combat/06-RENDERED-EVIDENCE.md`
- `docs/workflow/lan-foundation-checks.md`
- `docs/workflow/local-testing.md`
- `src/godot-game/tools/game-tests/catalog.cjs`
- `src/godot-game/tools/game-tests/catalog.test.cjs`
- `src/godot-game/tools/lan-checks/required-cases.json`
- `src/godot-game/tools/lan-checks/revisions.test.cjs`
- `src/godot-game/tools/lan-checks/selection.test.cjs`

### Does the code apply the D-49 addendum faithfully?

| Question | Answer | Basis |
| --- | --- | --- |
| Are any other cases dropped or re-grouped? | No | **Method.** The full derived catalog was dumped at base and at HEAD, and every field of all 322 rows was compared. A preload hook in the scratchpad served the base `catalog.cjs` and `required-cases.json` from `git show a4e4349:…`. <br>**Result.** Exactly four fields differ, all on `lan-checks.rendered.timing`: `status` changes from required to planned, `owner` from 3 to 11, `acceptancePhase` from 5 to undefined, and `rationale` becomes the `deferredReason`. No other row, run group or role set changes. <br>**What `fourParticipants` does.** It changes only rows that have both `deferredTo: 11` and a `phase11Variant`. Today `rendered.timing` is the only such row. `rendered.admission` has no variant and keeps `lan-checks.G3.four-player` with the challenger reason. A non-deferred reduced case was never affected by the `.four-player` suffix. |
| Does `--failed ee17949e` select exactly 55? | Yes | **Run 1.** It holds 57 non-pass ids (39 fail, 18 blocked), and every one is a catalog id. <br>**Selection.** `repairFailures` followed by `select(mode case)` selects 55 ids. It leaves out exactly `lan-checks.rendered.timing` and `lan-checks.rendered.admission`. <br>**LAN members.** The selected lan-checks ids are `core.permissions` and the ten required rendered rows: `entry`, `browser`, `join-errors`, `profiles`, `moving-join`, `walkers`, `focus`, `guest-lifecycle`, `host-end` and `host-loss`. <br>**Verify script.** The 06-25 Task 1 script prints `required 55 planned under D-49 lan-checks.rendered.timing,lan-checks.rendered.admission newly affected 1`, as the record states. |
| Are the groups right? | Yes | **Admission.** `lan-checks.rendered.admission` is in `lan-checks.G3.four-player`, order 5, with the four-participant challenger reason. <br>**Two-player timing.** `lan-checks.rendered.timing` is in `lan-checks.G3`, order 3. Its roles are `host` and `guest1`, and its reason is the play-group reason. <br>**Four-player timing.** `lan-checks.rendered.timing.four-player` is in `lan-checks.G3.four-player`, order 3. Its `legacyId` is `rendered.timing.four-player`. <br>**Collisions and selection.** No `runGroup/order` position collides. `--group lan-checks.G3` selects five rows and no timing row. `phase-end 6` and `full` do not select timing. <br>**At Phase 11.** `owner === 11` makes `phase-end 11` pick the case up. `renderedLan` passes `{planned: true}`, so the two-player and four-player timing rows can both run there. |
| Does the standalone runner agree? | Yes | **Selection.** `--all` and `--group rendered` report `deferred: ['rendered.timing', 'rendered.admission']`. `--case` rejects `rendered.timing` with `SELECTION_PLANNED`. `repairIds` defers it. <br>**Completion.** `verifyCompletion` uses `runnable`, so it no longer requires timing. <br>**Manifest validation.** `validate` still sees `status: 'required'` in the manifest row, as it does for admission. <br>**Inherited fields.** The four-player variant inherits the base `deferredReason` through `variant()`. Only `lanRows` reads `deferredReason`, and `fourPlayerRow` overrides `rationale`, so the inherited value is never shown. <br>**No dependency on timing.** `g3` reforms the peers before every non-moving-join case when they are not ready. `focus`, `guest-lifecycle`, `host-end` and `host-loss` therefore do not depend on `timed` having run. |
| Do the tests fail on the old code? | Yes | **Old `catalog.cjs`, new manifest.** `RenderedLan_DevelopmentPc_…` fails (`actual 'lan-checks.G3.four-player', expected 'lan-checks.G3'`), so the `lanRows` fix is pinned. <br>**Old manifest.** These fail: the exact-count test (`11` against `10`), `RenderedLan_…`, `RepairFailures_PlannedCaseInPreviousReport_…` and `Select_DeferredAdmissionAndTimingBeforePhase11_…`, together with the revisions fixture's `completed.deferred`. <br>**Fixture rename.** The revisions fixture renames `rendered.timing` to `runner.control-timing`. That row now carries `deferredTo` too, so its final `--all` leaves it out. The expectation `['runner.control-timing', 'rendered.admission']` is correct, and the remaining control rows still exercise completion. |
| Do the doc claims hold? | All but RR6-01 | **Run figures.** Run 2c `dfc8ed01` shows a 645.3 ms bracket and guest1 holding revision 94 from 8294 ms to 8828 ms, which is 534 ms. Diagnostic `b4063a15` passed at 116.9–148.3 ms. Run 2b `2ce08000` shows gaps up to 533 ms, and `ef271886` a 565 ms bracket. Each figure matches 06-RENDERED-EVIDENCE. <br>**Old-code claim.** The "would have moved into … `lan-checks.G3.four-player.four-player`" claim was reproduced with the base `lanRows`. <br>**No-window run.** Report `36b44096` is on `2b7809e` with `sourceChanged` false, 23 of 23 passed, from 03:52:42Z to 04:00:36Z, and its ids are the ones listed. <br>**Bindings.** The three binding `--check` modes pass (see below). <br>**Docs.** `lan-foundation-checks.md:34` now matches `split` for `--all` and `--group`. |

### Findings

| ID | Severity | File:line | Problem | Failure scenario | Fix |
| --- | --- | --- | --- | --- | --- |
| RR6-01 | P3 (Info) | `.planning/phases/06-survivors-inventory-and-combat/06-25-PLAN.md:47` | The plan's own D-49 amendment still says that `--failed` against `ee17949e` "now leaves it [`rendered.admission`] to Phase 11, so a complete focused attempt reruns 56 of the 57". After f68effe a complete attempt reruns 55, because `rendered.timing` is excluded too. The repair round 6 record lists the docs it changed and says why 06-SCENARIOS and the `check.cjs` comment did not need to change. It does not mention 06-25-PLAN, the plan that governs Run 2d. The plan's must-haves (lines 20, 107, 134, 148) and both verify scripts state the exclusion generically, so they are still correct. | The Run 2d executor reads the 06-25 objective and expects 56 run-1 ids. `--failed` selects 55, and the Run 2d record reports 55 of 55. A reader who checks the record against the plan sees a one-case shortfall. To close it, they could force `lan-checks.rendered.timing` back in (`--case` rejects it with `SELECTION_PLANNED`), or ask whether a case was silently dropped. The verify script would still pass, because it prints both excluded ids. So no gate passes wrongly. The plan and the record disagree. | Reword line 47 to say that D-49 and its addendum plan `lan-checks.rendered.admission` and `lan-checks.rendered.timing`, so a complete focused attempt reruns 55 of the 57. Alternatively, drop the count and keep the generic catalog-bound rule. |

### Notes (not findings)

- **N1** The D-49 exclusion in both verify scripts still follows any catalog row that is planned, has an owner after 6 and has a D-49 rationale (re-review N1 of rounds 4–5). The addendum relies on this. Timing qualifies because its `deferredReason` cites "06-CONTEXT D-49", and the script prints both excluded ids.
- **N2** The two-player `rendered.timing` is now the only reduced case that is itself planned. A future reduced case that gains `deferredTo` would also stay in its two-player group. No test covers a deferred reduced case in G2 or G4, and today none exists.
- **N3** No required Phase 6 rendered case now measures the 250 ms limit of 03-SPEC AC-07. This is the content of the creator decision. It is recorded here only so that 06-15 and Phase 11 do not read a Phase 6 pass as covering AC-07.

### Checks actually run

| Command | Result |
| --- | --- |
| `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs src/godot-game/tools/game-tests/*.test.cjs src/godot-game/tools/lan-checks/*.test.cjs` | 183 tests, 183 pass, 0 fail |
| The same `catalog.test.cjs`, `selection.test.cjs` and `revisions.test.cjs` under a preload hook (scratchpad only) that serves the base `catalog.cjs`, the base `required-cases.json` or both | Old `catalog.cjs`: 1 fail (the run-group assertion). Old manifest: 7 fail, including the four tests named above. Some revisions-fixture failures under this hook come from the hook serving old bytes to hash checks. With both old files: 7 fail |
| The two 06-25-PLAN `<automated>` scripts, extracted verbatim and run from the worktree root | Script 1: exit 0, `run 2 recorded a0e0ad44-… fail required 55 planned under D-49 lan-checks.rendered.timing,lan-checks.rendered.admission newly affected 1`. Script 2: exit 1, `FAIL no passing line` (expected; no focused pass is recorded yet) |
| Scratch script: `repairFailures` and `select(mode case)` against run `ee17949e`, the lan-checks row table, the run groups, and the `phase-end 6` and `group lan-checks.G3` selections | 57 non-pass ids, 55 selected, timing and admission left out. Groups as in the table above |
| Full derived-catalog field diff, base against HEAD and old `lanRows` against HEAD | Base against HEAD: 4 field differences, all on `lan-checks.rendered.timing`. Old `lanRows` against HEAD: timing's group and reason, and the `G3.four-player.four-player` group |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings c7f85ba8c0d4 rows=612 checked=301 sourceStages=19 callers=6` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 23 changed, 22 added` |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| Node read of `.local/runs/game-tests/36b44096-…/summary.json` | Revision `2b7809e`, `pass`, `sourceChanged` false, mode `case`, 23 of 23 passed |
| `git status --short` before and after | Clean |

### Evidence limits

- This review covers source, the planning claims, the Node unit tests, the verify scripts and the binding checks. No Godot launch, rendered, LAN or inspection case was run.
- No run has yet executed the 55-id `--failed` selection (Run 2d) or the standalone `--group rendered` without timing. The grouping and deferral are confirmed by code reading, derived-catalog diffs and unit tests, not by observed runs.
- The creator's 2026-11-28 chat statement quoted in the addendum was not independently available. It is taken as the recorded creator decision, as instructed.
- This review does not replace the 06-25 focused attempt, the 06-15 fresh full selected-set run or the human qualitative components.

**Status line:** `issues_found` (RR6-01, P3, open).

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the repair or any earlier review in this file)_

## Orchestrator acceptance of the repair round 6 review (2026-11-29)

- **RR6-01 (P3): resolved.** 06-25-PLAN.md's D-49 amendment paragraph now names the 2026-11-29 addendum, both excluded ids (`lan-checks.rendered.admission` and the two-player `lan-checks.rendered.timing`) and the 55-of-57 count. Planning text only; the must-haves and both verify scripts were already general and unchanged.
- The review's notes (exclusion follows any D-49-planned row; no test for a deferred four-player-variant case in G2/G4; no required Phase 6 rendered case measures the 250 ms AC-07 limit, per D-49) go to 06-25-SUMMARY open items.
- Status: clean.

_Accepted by the orchestrator of `/gsd-autonomous --only 6`, not an independent reviewer._

## Hosted CI clock fix review (2026-11-29)

**Reviewed revision** `065bf930d63846832b68cf9e878065b898527d72` (HEAD of `feature/06-survivors-inventory-and-combat`, clean tree)

**Delta range** `863bec7..065bf93`. The delta fixes the intermittent hosted CI failure of `RunGroups_LegacyAdapters_ReportNumericTiming`. The commits are:

- ae099a9: `legacy()` in `suites.cjs` takes `started` from `fileClock(context.directory)`, the mtime of an empty probe file it creates with `wx` and removes at once. Before, it used `Date.now()`. `readLegacy` and its `mtimeMs < started` guard are unchanged. `runner.test.cjs` adds the `outcomes` helper, the `legacyRun` fixture and two tests, and makes the numeric-timing assertion print each non-pass reason.
- 065bf93: the debug record `.planning/debug/runner-legacy-report-clock.md`.

`git diff --stat 863bec7..065bf93`: 3 files, 140 insertions, 2 deletions.

**Depth** Deep.

**Status** `clean`: 0 P0/P1, 0 P2, 0 P3. Commit messages and the debug record were read as narration only. Every claim was checked against the source, a command or a mutation run.

**Reviewer** gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow at deep depth). This reviewer did not author the fix and did not perform any earlier review in this file. Severity mapping: Critical = P0/P1, Warning = P2, Info = P3.

### Files reviewed (3)

These are the files from `git diff --name-only 863bec7..065bf93`. The review also read their callers and consumers:

- `game-tests/suites.cjs` (`readLegacy`, `assetResults`, `command`, `runGroups`)
- `game-tests/check.cjs` (where the invocation directory is created)
- `game-tests/report.cjs` (`reconcile`, `requiredFile`)
- `game-tests/basic.cjs` (`artifacts`, which lists files)
- `workspace-paths.cjs` (`runs`)
- `verification/required-cases.json` (the `suites.cjs` binding has no hash)

The files reviewed:

- `.planning/debug/runner-legacy-report-clock.md`
- `src/godot-game/tools/game-tests/runner.test.cjs`
- `src/godot-game/tools/game-tests/suites.cjs`

### Does the fix hold?

| Question | Answer | Basis |
| --- | --- | --- |
| Does the stale-report check still fail closed? | Yes | **Guard.** `readLegacy` still throws `Legacy report predates shared run` when the report's `mtimeMs < started`. All three `readLegacy` callers (the gameplay, lan and verification summary, the tier-3 asset smoke report and each tier-1 asset `result.json`) get the same `started`. <br>**Errors.** If `fileClock` throws, `legacy()` rejects before the child starts. The `runGroups` catch then turns the group into `blocked` rows with no artifacts. A probe failure can block a group. It cannot make a group pass. |
| Can an old report now pass? | Only within one filesystem tick before the start | **Same clock.** `check.cjs:120` creates the invocation directory with `runs('game-tests', invocation)`. Each adapter report lives under `runs(adapter)`. Both are under the same `.local/runs` of one checkout, so the probe and the report get their times from the same filesystem clock. <br>**Window.** Under that clock, a report written in an earlier tick has an mtime below the probe's and is blocked. A report written earlier in the probe's own tick has an equal mtime and passes (see N1). Under the old code a fresh report from that tick was blocked as well. That was the defect. <br>**Mutant.** With `started = 0`, the stale test fails, so the guard is pinned. |
| Is the probe removed on error paths? | Yes, where it exists | **Create fails.** If `writeFileSync(..., {flag: 'wx'})` throws (missing directory, permissions, full disk), the call is outside `try` and leaves no file. <br>**Stat fails.** If `statSync` throws, `finally` removes the probe. <br>**Remove fails.** If `rmSync` throws, the error replaces the return value, so the group is blocked (N2). <br>**Leftover.** A probe left behind by a killed process is not read later. No code lists the invocation directory. `basic.cjs` `artifacts` lists only its own case folder, and `reconcile` checks only the named artifacts. <br>**Mutant.** With the `rmSync` removed, the wall-clock test fails on its empty-directory assertion. |
| Can concurrent invocations interfere? | No | Each invocation has its own `runs('game-tests', <uuid>)` directory. Inside it, each probe is named `clock-<randomUUID>` and created with `wx`. `runGroups` runs batches one after another (`for … await`), so one invocation holds at most one probe at a time. Two invocations that share one adapter run root could still read each other's reports, but that predates this delta and `fileClock` does not change it. |
| What if the probe cannot be created? | The group is blocked | The thrown `fs` error (for example `ENOENT`) becomes the message of every row in the group. No child is launched. Before the fix, a missing invocation directory would have failed later, in `command`'s `writeJson`. |
| Do the new tests fail on the old code? | The wall-clock test does. The stale test is a guard test, as the debug record says | **Method.** A preload hook in the scratchpad swapped text in `suites.cjs` in memory and served it from `require.cache`. The source files were not changed. <br>**`started = Date.now()` (old code).** `RunGroups_WallClockAheadOfFileClock_AcceptsReportWrittenAfterStart` fails with `blocked: Legacy report predates shared run: …\.local\runs\gameplay-checks\summary.json`, the hosted failure. The other two tests pass. <br>**`started = 0`.** Only `RunGroups_LegacyReportWrittenBeforeStart_BlocksAsStale` fails. <br>**`rmSync` removed.** Only the wall-clock test fails. <br>**`<` changed to `<=`.** All three tests pass on this Windows workstation (N3). |
| Do the tests prove what their names claim? | Yes | **Wall-clock test.** It moves `Date` 60 s ahead with `t.mock.timers`. That is the "wall clock ahead of file clock" condition, made large enough to happen every time. The mocked child writes its report after the start, and the row must pass. <br>**Stale test.** It backdates the report's mtime by one hour with `utimesSync`. It asserts `blocked` and the exact `Legacy report predates shared run` message, so the row cannot be blocked for some other reason. <br>**Numeric-timing test.** `outcomes` keeps the assertion as strict as before and only adds the reason. <br>**Stability.** Ten repeats of the `RunGroups_` tests gave 0 failures. |
| Are the comments and the debug record true? | Yes | **`fileClock` comment.** It holds for one filesystem clock, which is the case here. <br>**Test comments.** They describe the fixture and the 60 s lead correctly. <br>**Debug record.** a094216 (2026-11-25) added the numeric-timing test (`git log -S`). The two mutation claims were reproduced exactly. The 185/185 regression claim matches this review's run. Run `e2da2690` exists, is on `ae099a9` and passed. Its `clean` is `false`; the record does not claim a clean tree. `readLegacy` is unchanged, as the record says. The 13 hosted run vectors and the Windows lag figures were not checked again (evidence limits). |

### Findings

None.

### Notes (not findings)

- **N1** Taking the start from the probe moves the acceptance edge back to the start of the probe's filesystem tick. That is at most one tick: about 1–4 ms on Linux and up to about 15.6 ms on Windows. A stale report passes only if it was written in that tick and the new child also publishes its path. A previous child has to exit and the parent has to parse and reconcile it before the next probe, so no current path can produce this. On a filesystem with 1–2 s mtime granularity (FAT, ext3), the window would be that wide. The project's checkouts are on NTFS and ext4.
- **N2** `fs.rmSync(probe)` has no `maxRetries`. If Windows antivirus or an indexer briefly holds a new file, `EBUSY` or `EPERM` would block a whole legacy group even though the run is sound. That failure blocks; it never passes. The project retries directory removal elsewhere (`workspace-cleanup.cjs:281`), but nothing has been seen to hold a fresh empty file.
- **N3** No test pins the equal-mtime boundary. On Linux the probe and the report usually share a tick and so have equal mtimes. If the guard became `<=`, Linux CI would catch it most of the time, but Windows (100 ns file times) would not. This is a coverage limit, not a defect in the shipped code.

### Checks actually run

| Command | Result |
| --- | --- |
| `node --test src/godot-game/tools/game-tests/runner.test.cjs` | 18 tests, 18 pass |
| `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs src/godot-game/tools/game-tests/*.test.cjs src/godot-game/tools/lan-checks/*.test.cjs` | 185 tests, 185 pass, 0 fail |
| `node --require <scratch preload> --test --test-name-pattern=RunGroups_ runner.test.cjs`, with four in-memory mutants of `suites.cjs` (`Date.now()`, `started = 0`, no `rmSync`, `<=`) | The results are in the table above. Each mutant except `<=` is killed by exactly one test |
| `node --test --test-name-pattern=RunGroups_ runner.test.cjs`, 10 repeats | 0 failures |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings 065bf930d638 rows=612 checked=301 sourceStages=19 callers=6` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 23 changed, 22 added` |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| `git log -S"RunGroups_LegacyAdapters_ReportNumericTiming"` and a read of `.local/runs/game-tests/e2da2690-…/summary.json` | a094216 on 2026-11-25. Run on `ae099a9`, `status` `pass`, `clean` `false` |
| `git status --short` before and after | Clean |

### Evidence limits

- The fix has not yet run on hosted CI. Nothing here observes a Linux filesystem clock. Linux behavior is inferred from the kernel's coarse inode timestamps and from the hosted failure vectors that the debug record quotes. Neither was checked again in this review.
- The wall-clock test makes the lag happen by mocking `Date`. It does not reproduce a real coarse filesystem clock.
- This review covers only the Node runner. No Godot launch, rendered, LAN or inspection case was run, and none is affected by the delta.

**Status line:** `clean`.

_Reviewer: gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow; did not author the fix or any earlier review in this file)_

## Gap closure 06-26 review (2026-11-30)

**Reviewed revision** `441e6425467d39764e02f10bba8d9d33aca6bffb` (HEAD of `feature/06-survivors-inventory-and-combat`, clean tree)

**Delta range** `d4d26c0..441e642`. The code commits are:

- f357bcb: the settled-view gate. It covers the interactive flag, overlapping interactive siblings and the built appearance. It also adds `Obstructed` in `FoundationDrawObserver` and the driver tests.
- aa7d9c9: `Flow`, `Compact`, `Caption` and the spectator `Arrange` layouts. It also makes bag windows at least 352 px wide.
- 50310c5: pager captions are created unwrapped.
- 7dd67b9 and 66d01ce: engine access presenter permits.

The other commits are rederived bindings and planning records. `git diff --stat d4d26c0..441e642`: 18 files, 616 insertions, 64 deletions.

**Depth** Deep.

**Status** `issues_found`: 0 P0/P1, 1 P2 (GC-01) and 4 P3 (GC-02 to GC-05), all open.

- **The three repaired defects.** The pager, the spectator follow row, Close inventory and the bag headers are repaired as the plan describes. The final diagnostic records confirm it: no two interactive siblings overlap and every observed control is unclipped. The bow captures now wait for the built authored layer.
- **The remaining defect.** The new spectator `Arrange` sizes the teammate list for 30 px rows, but each row draws 42 px high. With three teammates, the list leaves the card and the screen (GC-01). Neither half of the new gate can see it.
- **Test quality.** The new driver tests fail against the old gate for the stated reasons. Two parts of the gate have no test that fails: the visible check on authored nodes in JS, and every true result of the C# `Obstructed` rule (GC-02, GC-03).
- **Method.** Commit messages and the "Gap closure 06-26" evidence section were read as narration only. Every claim was checked against the source, the recorded draws of Run 3 and of the three diagnostic runs, or a mutation run.

**Reviewer** gsd-code-reviewer (fresh and independent; spawned for the 06-26 gap closure at deep depth). This reviewer did not author the gap closure and did not perform any earlier review in this file. Severity mapping: Critical = P0/P1, Warning = P2, Info = P3.

### Files reviewed (12 source and binding files)

These are the files from `git diff --name-only d4d26c0..441e642`, without `.planning/`:

- `docs/code/engine-generated-spans.json`
- `src/godot-game/game/foundation/FoundationDrawObserver.cs`
- `src/godot-game/game/foundation/FoundationInventoryInteraction.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.External.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.Layout.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.cs`
- `src/godot-game/game/foundation/FoundationSpectatorPanel.cs`
- `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`
- `src/godot-game/tests/scenarios/phase06-rendered.cjs`
- `src/godot-game/tests/verification/EngineAccessPolicy.cs`
- `src/godot-game/tools/gameplay-checks/required-cases.json`
- `src/godot-game/tools/verification/required-cases.json`

The review also read the callers and consumers of the changed code:

- `FoundationAppearance.Project` and `FoundationView.ProjectRoster`, for the hide and show order of the authored layer. `FoundationRoot.cs:403-406` projects the appearance before the roster, so placeholder and authored bodies switch in the same frame.
- `FoundationNativeRegression.Observe`, the only non-rendered caller of `InspectControls`.
- `EngineAccessPolicy.Allowed`, `Presenter` and `CapturedGuard`.
- `phase06-solo.cjs` and `phase06-lan.cjs`, for the `shot` wrapper and the pouch close step.
- The `clipped` consumers across `src/godot-game`. Only `phase06-rendered.cjs` reads the observer's `clipped`, so the wider clip rule changes no Phase 3 or asset-pipeline gate.

It also read 06-26-PLAN and the "Gap closure 06-26" section of 06-RENDERED-EVIDENCE.

### Per-area verification

- **Layout math.**
  - **When sizes are measured.** `Flow` reads `GetCombinedMinimumSize()` after `AddChild`, and `Compact` overrides the button styleboxes before the stash `next` width is measured.
  - **Recorded rects.** The rects in `44c26c6b` match the evidence:
    - Pager: Previous 824–918, field 926–988, "of 2" 996–1023, Go to page 1031–1146, Next 1180–1238.
    - Close inventory: 1078–1248.
    - Nearby target: 158–198.
    - Bag_58 header: grip 344–549, Close bag 557–680.
    - Spectator follow row: Previous teammate 38–273, Next teammate 281–471.
  - **Gaps below the header.** The nearby target (y 46–86) ends above the non-stash rows (y 87). The pager (y 90–130) ends above the stash rows (y 132).
- **Overlap rule.**
  - **C# rule.** `Obstructed` shrinks the control's rect by 0.5 px and uses strict `Rect2.Intersects` against later siblings. A control is therefore clipped only when it overlaps a later sibling by more than 0.5 px on both axes.
  - **JS rule.** `overlapping` uses the same `> 0.5` rule, so the two halves agree.
  - **Panel rule.** The panel check uses `Encloses` on the same shrunken rect. It applies only when the direct parent is a `Panel` (see GC-01).
- **Thread guard and permits.**
  - **Guard.** `Obstructed`, `Flow`, `Compact`, `Caption` and `Arrange` each begin with `_gateway.RequireThread()`. `CapturedGuard` requires this as the first statement.
  - **Permits.** Each is permitted by exact path, type and signature. `Interactive` is static and contains only type patterns, which the policy does not count as engine operations.
  - **Breadth.** Moving `Obstructed` from the pinned production list into the presenter set does not widen any permit. `ObserveAppearance` already sits there as precedent.
- **Appearance rule.** `builtAppearance` asks for an authored node with `visible === true` for every `World.Actors` and `World.Corpses` id. When it cannot be met, a picture times out; it never passes.
  - **Run 3 records.** `combat-ready-14`, `combat-fired-15`, `inventory-equipped-4` and `nearby-outline-0-8` are rejected with 11 actors unbuilt.
  - **Final run.** All 38 `44c26c6b` captures pass `settledView`.
- **Do the new tests fail against the old code for the right reason?** Mostly yes. Seven in-memory mutants of `settledView` were run against the test file:
  - **Previous gate.** Six of the nine subtests fail: the Run 3 pager, each Run 3 pair, the Run 3 spectator row, the missing flag, the bow build-up and the corpse case.
  - **Overlap rule removed.** Exactly the three overlap subtests fail.
  - **Appearance rule removed.** The two appearance subtests fail.
  - **Flag rule, parent rule and corpse rule removed.** Each is caught by its own subtest.
  - **`art.visible === true` removed.** No subtest fails (GC-03).
  - **Pair isolation.** Each Run 3 pair inserted into the repaired layout overlaps only its partner.

### Findings

| ID | Severity | File:line | Problem | Failure scenario | Fix |
| --- | --- | --- | --- | --- | --- |
| GC-01 | P2 (Warning) | `src/godot-game/game/foundation/FoundationSpectatorPanel.cs:113-114,122,131,138,207` | **Assumed row height.** `Arrange` sizes the teammate list for "up to three teammates (30 px rows, 4 px apart)" (`ChoicesHeight = 98`). `CustomMinimumSize.Y = 30` is only a lower bound. Each `Teammate_<slot>` button draws at its themed minimum height, as the follow buttons do. The recorded `44c26c6b` LAN draw `succession-next-5` shows `SpectatorCard/Teammates/Teammate_2` at y 590–632, which is 42 px. <br>**Overflow.** The card is 378–696 and the list starts at 590. Three rows need 3 × 42 + 2 × 4 = 134 px, so the list ends at 724. The card is a plain `Panel`, so the `VBoxContainer` grows to its minimum size past the card. <br>**Gate blind spot.** The rows' parent is the `VBoxContainer`, not a `Panel`, so `Obstructed` never checks them against the card. `settledView` has no panel or viewport rule. <br>**History.** The old layout overflowed the same way (597 + 134 = 731). This plan rewrote the code and documented the wrong row height. | **Who sees it.** A 0.1 LAN session with four players where one spectates and three teammates live. 06-UI-SPEC "zero-one-many … teammates" requires that case. <br>**What they see.** The third teammate row covers the card's 4 px bottom border (692–696) and runs 4 px past the bottom of the 720 px screen. The card's own bottom margin is lost. <br>**Why nothing fails.** No current case catches it. The two-role `phase06.lan.succession` shows one teammate. The three-teammate form is the planned Phase 11 variant, whose gate would also pass it, as shown above. This result is inferred from the recorded row height and the layout code. No four-player run was made. | **Layout.** Size the list from the real row height. One way is to measure a row (`row` already holds the follow buttons' minimum height, 42): `ChoicesHeight = 3 * rowHeight + 2 * separation`, giving a card of about 354 px. Another way is to give the rows a compact stylebox so that 30 px is true. Correct the comment either way. <br>**Gate.** In `Obstructed`, use the nearest `Panel` ancestor rather than only the direct parent, or reject a visible interactive control outside the 1280×720 viewport. Add a driver or native test with three teammate rows. |
| GC-02 | P3 (Info) | `src/godot-game/game/foundation/FoundationDrawObserver.cs:225,241-263`; `src/godot-game/tests/scenarios/phase06-drivers.test.cjs:288-372` | **No test or run proves the C# rule.** The plan's must-have says `ObserveControl` "reports a button covered by a later sibling or crossing its panel as clipped". No test executes that rule. The driver tests feed hand-made `clipped`/`interactive` records to the JS gate. `FoundationNativeRegression.Observe`, the only non-rendered `InspectControls` caller, observes Menu controls without `phase06`. <br>**Runs.** All three diagnostic runs are after the repair, so no executed run saw the rule fire. A scan of every `draws.ndjson` frame in `cb25e265`, `f98b9107` and `44c26c6b` (5,907 frames) found no visible interactive run-layer control with `clipped: true`. <br>**Panel rule.** The panel-exit half exists only in C#. The JS overlap rule caught the Run 3 Close inventory only because it also overlapped the target button. | **Example.** A regression that breaks `Obstructed`, for example by checking earlier siblings or by inverting `Encloses`, would pass every no-window check. The same holds for a regression that makes it return `false` early. A button that leaves its panel without touching a sibling would then pass the settled-view gate unseen. The JS half still covers same-parent overlaps. | **Native regression.** In `FoundationNativeRegression`, build a `phase06`-sampled `InventoryWorkspace/InventoryPanels` `Panel` with three buttons. Give it two overlapping siblings and one button past the panel edge. Require `clipped` true on the earlier sibling and on the escaping button, and false on the later sibling. |
| GC-03 | P3 (Info) | `src/godot-game/tests/scenarios/phase06-rendered.cjs:55`; `src/godot-game/tests/scenarios/phase06-drivers.test.cjs:362-372` | **Untested `visible` clause.** No test pins the `art.visible === true` clause of `builtAppearance`. With the clause removed (in-memory mutant), all 18 `SettledView_` tests still pass. <br>**What the fixtures cover.** `bowDraw(3,false)` and `bowDraw(7,false)` are rejected because subjects are missing. `bowDraw(10,true)` is rejected for the same reason. No fixture has every subject built while the layer is hidden. | **Example.** The gate could be loosened to accept authored nodes that exist but are hidden, and no test would fail. `FoundationAppearance` can build every subject while `_root` is still hidden: `_root.Visible` is set only after the counts match, and `ProjectActors` skips `RetiredLocal`. Such a picture would show the placeholder. | **Test.** Add `assert.equal(run.settledView(bowDraw(11, false)), false)`. |
| GC-04 | P3 (Info) | `src/godot-game/game/foundation/FoundationInventoryWorkspace.cs:212-213,464-469` | **Width mismatch.** The right-aligned controls are positioned from their minimum width: `left = edge - 8 - GetCombinedMinimumSize().X`. `Flow` keeps `max(Size.X, minimum.X)`. `ButtonAt` first gives Close inventory 156 px and Close bag 82 px. Whenever the minimum is below that initial width, the right edge passes the 8 px margin by the difference. <br>**Inconsistency.** `DrawListPages` (`.External.cs:241`) handles the same case correctly with `Math.Max(95, …)`. <br>**Unused return.** Every call discards `Flow`'s return value (`_ =`). | **When it happens.** Not with the current theme: Close inventory measures 170 px and Close bag 123 px. A smaller font or narrower padding would make Close inventory 1–20 px too far right. The C# panel rule would then reject the picture, so it fails closed. | **Fix.** Create both buttons with width 0, as the stash pager does. Alternatively, compute `left` from `Math.Max(close.Size.X, minimum.X)`. Return nothing from `Flow`, or use its result. |
| GC-05 | P3 (Info) | `.planning/phases/06-survivors-inventory-and-combat/06-RENDERED-EVIDENCE.md:1040` | **Wrong count.** The evidence says "Seven of its subtests fail against the previous `settledView`". Against the previous gate, six of the nine subtests fail. The seventh failure in the runner output is the parent test `SettledView_OverlappingOrPlaceholder_Rejected`. | **Effect.** A reader overstates the test's discrimination by one subtest. The "repaired rows accepted" and "different parents may overlap" subtests pass against the old gate as well. That is expected for acceptance cases. | **Fix.** Change the sentence to "Six of its nine subtests (and so the parent test) fail against the previous `settledView`". |

### Notes (not findings)

- **N1 Tall label rects.** Labels created through `TextLine` and `LabelAt` still enter the tree word-wrapped. In the settled `44c26c6b` captures they keep very tall rects: the "Nearby inventories" heading spans 116–543, and the Bag_58 caption spans 266–957. They are top-aligned, so nothing is visibly wrong, and the clip measure cannot see it. `Caption` fixes only the pager captions. Its comment says the wrapped size lasts "for the frame", but these rects persist in settled pictures.
- **N2 Covering across parents.** By design, the gate does not detect one control covering another under a different parent. In `inventory-nested-5`, as in Run 3, the focused item details panel (402–690 × 296–376) covers the pouch window's `MoveBag` grip and most of its Close bag. The solo pouch close step still closed the pouch in `44c26c6b`.
- **N3 Long page numbers.** The stash page field is two characters wide (`minimum_character_width` 2), and the spec allows unlimited pages. A page number of three or more digits scrolls inside the field, and the observer does not clip-check `LineEdit` text (`_ => false`). The "of N" caption would push Go to page into Next only from about 1,000 pages.
- **N4 Draw order.** `Obstructed` treats a later sibling as drawn on top. That holds here because no sibling pair in these rows sets `ZIndex`.

### Checks actually run

| Command | Result |
| --- | --- |
| `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs src/godot-game/tools/game-tests/*.test.cjs src/godot-game/tools/lan-checks/*.test.cjs` | 194 tests, 194 pass, 0 fail |
| `node --require <scratch preload> --test --test-name-pattern=SettledView_ phase06-drivers.test.cjs` with seven in-memory mutants of `phase06-rendered.cjs` (previous gate, no overlap, no appearance, no flag, no parent rule, no `visible`, no corpses) | See "Per-area verification". Every mutant except no `visible` is killed (GC-03). The source files were not changed |
| `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` | PASS 1/1 (`427fb9c4-5dd9-497f-a143-dec7ea4f9038`) |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings 441e6425467d rows=612 checked=301 sourceStages=19 callers=6`, repositorySha256 `0b89be99…dba0bba8` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 23 changed, 22 added` |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| `node src/godot-game/tools/game-tests/edge-check.cjs 6` | `expected` 132 |
| Current `settledView` applied to every recorded `draw-*.json` of `44c26c6b` and of Run 3 `31e62718` (Run 3 `interactive` inferred from node names) | `44c26c6b`: 38 of 38 pass. Run 3: the pager, spectator, bag-header and bow captures named in the evidence fail |
| Scan of every `draws.ndjson` frame in `cb25e265`, `f98b9107` and `44c26c6b` for a visible interactive run-layer control with `clipped: true` | None (GC-02) |
| Read of the recorded rects and images `44c26c6b` `succession-next-5`, `inventory-nested-5` and `stash-first-10`, and Run 3 `inventory-nested-5` | As stated in GC-01, N1 and N2 |
| `git status --short` before and after | Clean, apart from this file |

### Evidence limits

- No Godot launch, rendered, LAN or inspection case was run for this review. The images and draws read here are the executor's diagnostic runs. They used a diagnostic review record and give no Phase 6 credit.
- GC-01 is inferred from the recorded 42 px row height and the layout code. No four-player or three-teammate session was observed.
- `basic.pure`, `basic.repository`, `verification.rules` and `verification.engine` were not rerun here. The evidence records them passing on `8406518`, and the code has not changed since.
- This review does not replace the focused rerun, the creator's image judgments or the human qualitative components.

_Reviewer: gsd-code-reviewer (fresh and independent; did not author the gap closure or any earlier review in this file)_

### Fixes applied

Applied by gsd-code-fixer on 2026-11-30 (not a review). No rendered or on-screen run was made; the re-review and the focused rerun follow.

- **GC-01** `07dc186`. The spectator list is sized for three rows of the follow row's real height plus the list separation; the three-teammate card is 342–696 with the list ending at 688. `FoundationDrawObserver.Enclosure` checks an interactive control against its nearest `Panel` ancestor through containers, within the 1280×720 screen (a `ScrollContainer` exempts its rows), and records it as `bounds`. `settledView` rejects a control outside its bounds or the screen. Test `SettledView_EscapingControl_Rejected`.
- **GC-02** `2aadb3c`. Test `SettledView_OutsidePanel_Rejected` makes the outside-panel half fire on its own and pins the C# rule it mirrors. No native regression was added.
- **GC-03** `6ded45b`. `bowDraw(11, false)` and a hidden corpse node are rejected.
- **GC-04** `4999623`. Right-aligned buttons are placed from `Math.Max(Size.X, minimum.X)`, and `Flow` returns nothing. Test `WorkspaceLayout_RightAligned_UsesFlowWidth`.
- **GC-05** `08d59f4`. The 06-RENDERED-EVIDENCE count now reads six of nine subtests.
- **Rederivations** `ffc7ab2` (current producer replay and the two producer spans rows) and `c385446` (ac-08 bindings). `asset-bindings --check` passed without a write.

## Gap closure 06-26 re-review (2026-11-30)

**Reviewed revision** `dafef1bc1234ed027545191c9c4336d1e3c9d0e4` (HEAD of `feature/06-survivors-inventory-and-combat`, clean tree)

**Delta range** `cbff84c..dafef1b`. The commits are:

- 07dc186 (GC-01): `FoundationSpectatorPanel.Arrange` sizes the teammate list from the follow row height and the list's `separation`. `FoundationDrawObserver.Enclosure` records `bounds` for each interactive control. `Obstructed` checks the control against those bounds. `settledView` gains `boundsReported` and `escaping`.
- 2aadb3c (GC-02), 6ded45b (GC-03): driver tests.
- 4999623 (GC-04): right-aligned buttons are placed from `Math.Max(Size.X, minimum.X)`, and `Flow` returns `void`.
- 08d59f4 (GC-05): the evidence count.
- ffc7ab2 and c385446: rederived pins. dafef1b: the "Fixes applied" note.

`git diff --stat cbff84c..dafef1b`: 13 files, 299 insertions, 75 deletions.

**Depth** Deep.

**Status** `issues_found`: 0 P0/P1/P2, 1 P3 (GR-01, open). GC-01, GC-03, GC-04 and GC-05 are resolved. GC-02 is partly resolved (see GR-01).

**Reviewer** gsd-code-reviewer (fresh and independent; spawned for the 06-26 gap-closure re-review at deep depth). This reviewer did not write the fixes or any earlier review in this file. Severity mapping: Critical = P0/P1, Warning = P2, Info = P3.

**Method** Commit messages, the "Fixes applied" note and code comments were read only as claims. Each claim was checked against the source, the recorded `44c26c6b` draws, or an in-memory mutation run.

### Files reviewed (11 source and binding files)

These are the files from `git diff --name-only cbff84c..dafef1b`, without `.planning/`:

- `docs/code/engine-generated-spans.json`
- `src/godot-game/game/foundation/FoundationDrawObserver.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.External.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.Layout.cs`
- `src/godot-game/game/foundation/FoundationInventoryWorkspace.cs`
- `src/godot-game/game/foundation/FoundationSpectatorPanel.cs`
- `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`
- `src/godot-game/tests/scenarios/phase06-rendered.cjs`
- `src/godot-game/tests/verification/EngineAccessPolicy.cs`
- `src/godot-game/tools/gameplay-checks/required-cases.json`
- `src/godot-game/tools/verification/required-cases.json`

It also read these planning files:

- The 06-RENDERED-EVIDENCE change (GC-05).
- The "Gap closure 06-26 review" section of this file.

The review also read the callers and consumers of the changed code:

- `FoundationNativeRegression.Observe`, which is the only non-rendered caller of `InspectControls`.
- The `Panel` and `ScrollContainer` ancestry of every observed run-layer control:
  - `Surface`, `ScrollFlow` and `Popup` in `FoundationInventoryWorkspace.Layout.cs`.
  - The bag windows.
  - `FocusedItemDetails`, which has no interactive child.
- `EngineAccessPolicy.Presenter` and `CapturedGuard`.
- Every reader of the observer's `clipped`. Only `phase06-rendered.cjs` reads it, so adding the screen check for Menu and Browser controls changes no other gate.

### Per-finding verification

| Finding | Verdict | Basis |
| --- | --- | --- |
| GC-01 | Resolved | **Height math.** `row = max(36, Previous.Y, Next.Y)` gives 42 with the packaged theme. `choicesHeight = 3 × 42 + 2 × separation`. `GetThemeConstant("separation")` resolves the `VBoxContainer` box constant because `_choices` is in the tree when `Arrange` runs. The card is `154 + 58 + 134 + 8 = 354` px, so it spans 342–696. The list spans 554–688, inside the card's 4 px border at 692 and the 720 px screen. The 06-26 card spanned 378–696, which matches `44c26c6b` `succession-next-5`: Heading at 386, Teammate_2 at 590–632. <br>**Rows.** Each row is created with `CustomMinimumSize.Y = _choiceHeight`. `_choiceHeight` is set in `Arrange`. `Build` always calls `Arrange` before `Draw` → `DrawChoices` creates a row, because `Draw` returns early while `_card` is null. So rows are created at the real height. <br>**Gate.** `Enclosure` walks every ancestor to the nearest `Panel`. For a teammate row that walk is `Teammates` (a `VBoxContainer`) and then `SpectatorCard`. The card rect is intersected with 1280×720 and recorded as `bounds`. `Obstructed` and `escaping` both reject an interactive control whose rect, shrunk by 0.5 px, is not enclosed by those bounds. `escaping` also checks the draw's screen on its own. The C# and JS rules agree: Godot `Encloses` is inclusive, so the control is clipped when `rect.left + 0.5 < region.left`, which is the JS `rect.left < region.left - 0.5`. <br>**Fail-closed edges.** A panel entirely off screen gives an empty `Intersection` and is rejected. A record without `bounds` fails `boundsReported`, so a stale observer cannot pass. The JSON property names (`left`, `top`, `right`, `bottom`) match on both sides. |
| GC-02 | Partly resolved | `SettledView_OutsidePanel_Rejected` now makes the outside-panel rule fire on its own: the Run 3 Close inventory alone is rejected, and the same control with screen bounds is accepted. Removing the bounds half of `escaping` kills it. The C# rule is still covered only by regexes over `FoundationDrawObserver.cs`. No test runs it. The fix note says so. Two C# mutants survive (GR-01). |
| GC-03 | Resolved | **New subtest.** It rejects `bowDraw(11, false)` and a hidden corpse node. <br>**Mutant.** Replacing `art.visible === true` with `true` fails exactly that subtest and its parent. |
| GC-04 | Resolved | **Right edge.** `left = edge − 8 − max(Size.X, min.X)`. `Flow` then sets `Size.X = max(Size.X, min.X)`, which is the same value, so the right edge lands exactly on the margin. <br>**Call sites.** All four right-aligned call sites use the expression. `DrawListPages` (created at 95 px) keeps its old result. `Flow` returns `void`, and no `_ = Flow(` remains. <br>**Current theme.** The change does not move anything. In `44c26c6b`, Close inventory (1078–1248) and the stash Next (1180–1238) already ended exactly at their margins, so `Size.X` equalled the minimum. |
| GC-05 | Resolved | The evidence line now reads "Six of its nine subtests (and so the parent test) fail against the previous `settledView`". The row describes `f357bcb`. The tenth subtest that 6ded45b adds came later, so "nine" is correct for that row. |

### Other probes

- **Engine access permits.** `Obstructed(Control,Rect2,Rect2?)` and `Enclosure(Control)` are exact presenter signatures. `MinimallyQualifiedFormat` renders `Nullable<Rect2>` as `Rect2?`, as the existing `Aim(Vector2?)` permit shows. Both methods begin with `_gateway.RequireThread()`. `Interactive` is static and uses only type patterns. No other permit changed. `verification.engine` passed on this revision (see the checks below).
- **Do the new tests fail against the old code for the right reason?** Yes, on the JS side. The mutants were in-memory and changed no file:
  - **Previous gate (`cbff84c` `phase06-rendered.cjs`).** Six new subtests fail. Each fails because the old gate accepts the escaping or unreported control: the three-teammate card, the teammate row inside a container, the screen edge, the Run 3 Close inventory alone, the 0.5 px boundary and the missing or malformed bounds.
  - **Narrower mutants.** Each of these is killed by its own subtest: `escaping` removed, the screen half removed, the bounds half removed, `boundsReported` removed, the tolerance changed to 0 px and the tolerance changed to 2 px.
  - **Previous sources.** The `cbff84c` `FoundationSpectatorPanel.cs` fails the spectator source pin. The `cbff84c` `FoundationDrawObserver.cs` fails the observer pin. A direct-parent-only enclosure check also fails the observer pin.
- **Recorded draws against the new rule.** The `44c26c6b` records predate `bounds`, so they now fail `boundsReported` and cannot be replayed directly. The bounds were therefore reconstructed for the panels that can be derived from the records:
  - **Reconstructed panels.** The screen, `InventoryPanels` (24–1256 × 112–640) and `ItemMenu`.
  - **Result.** None of the 518 visible interactive run-layer controls in the 38 captures escapes.
  - **Not reconstructed.** The `Bag_*` and `RunHud` ancestry cannot be rebuilt from the records (N2).

### Findings

| ID | Severity | File:line | Problem | Failure scenario | Fix |
| --- | --- | --- | --- | --- | --- |
| GR-01 | P3 (Info) | `src/godot-game/tests/scenarios/phase06-rendered.cjs:51-52,62`; `src/godot-game/game/foundation/FoundationDrawObserver.cs:246-269,277-289`; `src/godot-game/tests/scenarios/phase06-drivers.test.cjs:479-505` | **Unchecked null bounds.** `bounds: null` exempts an interactive control from both the panel check and the screen check, in C# and in JS. The JS gate accepts `null` on any path. Only the C# `Enclosure` decides when `null` is legitimate, which is under a `ScrollContainer`. <br>**No executed check.** No test runs `Enclosure` or `Obstructed`. The observer subtest pins only selected source lines by regex, so this remains the gap GC-02 described, now for both methods. <br>**Mutants.** Two mutants of the source text the tests read pass all 32 `SettledView_` and `WorkspaceLayout_` tests: (a) Enclosure's `if (!Interactive(...)) return null;` inverted, so every interactive control reports `null`; (b) `return false;` inserted after the guard in `Obstructed`. | **Example.** A later edit to `Enclosure` that returns `null` too often, for instance an inverted interactivity check or a broadened container test, silently turns off the C# panel rule and both halves of `escaping`. <br>**Consequence.** The original GC-01 card, with its third teammate row at 682–724, would then pass `settledView`. Every no-window check would also pass. <br>**Current code.** Nothing is wrong today. The risk is to the gate's ability to catch a regression. | **JS.** In `phase06-rendered.cjs`, accept `bounds === null` only on a path under one of the four scroll lists: `/(?:CarriedStorage|NearbyChoices|NearbyStorage|BagStorage)/Rows/`. Reject it elsewhere. Add a subtest in which a `SpectatorCard/Teammates/Teammate_*` row with `bounds: null` is rejected. <br>**C#.** Optionally, add the native regression GC-02 proposed. It would assert non-null card bounds for a button in a `VBoxContainer` under a `Panel` and `null` under a `ScrollContainer`. |

### Notes (not findings)

- **N1 Scroll exemption breadth.** The `ScrollContainer` exemption skips both the screen check and the panel check. No check looks at the scroll container itself.
  - **Current frames.** All four frames sit inside their panels: `CarriedStorage` at y 50–450 and `NearbyChoices` at y 85–455 in `InventoryPanels`, `NearbyStorage` ending at y 458, and `BagStorage` at 12, 76 inside its bag.
  - **Why the exemption is needed.** It is required for rows scrolled out of view. The test row at 629–669 lies below the `NearbyChoices` viewport, which ends at y 567, so it is hidden.
  - **Not covered.** A row wider than its scroll viewport, which would show a horizontal scrollbar, is still not seen. That predates the delta.
- **N2 First proof of the new rule.** The focused rerun will be the first proof that the new rule rejects no correct picture. The bounds of the `Bag_*` and `RunHud` ancestors were not reconstructed here. A wrong rejection would show as a picture timeout. It would never let a picture pass.
- **N3 Unused initializer.** The `_choiceHeight = 36` initializer is never read. `Arrange` always sets the field before any row exists.
- **N4 Viewport and screen size.** `project.godot` uses `canvas_items` stretch with `expand` aspect. A window that is not 16:9 would give a viewport taller or wider than 1280×720. The spectator card follows the viewport, but `Enclosure` and `Serialize` use a fixed 1280×720 screen. The 1280×720 size check in `Capture` already blocks such runs, so the rule is consistent within the rendered gate.

### Checks actually run

| Command | Result |
| --- | --- |
| `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs src/godot-game/tools/game-tests/*.test.cjs src/godot-game/tools/lan-checks/*.test.cjs` | 208 tests, 208 pass, 0 fail |
| `node --require <scratch preload> --test --test-name-pattern='SettledView_\|WorkspaceLayout_' phase06-drivers.test.cjs`, with 16 in-memory mutants of `phase06-rendered.cjs` and of the C# text that the tests read | See "Per-finding verification" and "Other probes". Three mutants survive: (a) and (b) in GR-01, and a `null` bounds that still gets the screen check, which is a design choice. The source files were not changed |
| `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` | PASS 1/1 (`48c808db-9f24-41a5-ac97-3e24f42ca8ef`) |
| `node src/godot-game/tools/game-tests/check.cjs --case verification.engine` | PASS 1/1 (`8d2ae802-e3c5-4d6d-91e3-1286fe8a7439`), nested `PASS 22/22 selected obligations` (`ae064fee-ce49-43a3-a22f-c68fe8ee2f1a`) |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | `PASS ac08-bindings dafef1bc1234 rows=612 checked=301 sourceStages=19 callers=6`, repositorySha256 `4db3e177…dfb76` |
| `node src/godot-game/tools/verification/current-replay.cjs --check` | `PASS current-replay 57 historical, 23 changed, 22 added`, sourceInputsSha256 `7df4e2f0…f6fec6` |
| `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings modules=423 valid=180` |
| Reconstructed screen, `InventoryPanels` and `ItemMenu` bounds applied to every `draw-*.json` of `44c26c6b` | 38 captures, 518 visible interactive run-layer controls, 0 escapes |
| `git status --short` before and after | Clean, apart from this file |

### Evidence limits

- No Godot launch, rendered, LAN or inspection case was run.
- The GC-01 layout result (card 342–696, list ending at 688) is computed from these inputs:
  - the recorded 42 px row height;
  - the default `VBoxContainer` separation of 4 px. The theme of the root `Foundation.tscn` sets no `VBoxContainer` separation, and the card does not sit under the `InspectionTheme` (8 px) that the HUD and workspace use;
  - the code.
- No three-teammate or four-player session was observed. The `bounds` field has never been recorded by a real draw.
- The rendered evidence for the repaired layout and the new gate is the job of the focused rerun. This review does not replace that rerun, the creator's image judgments or the human qualitative components.

**Status line:** `issues_found` (GR-01, P3, open). No finding is P2 or above.

_Reviewer: gsd-code-reviewer (fresh and independent; did not author the fixes or any earlier review in this file)_

## Orchestrator acceptance of the gap closure 06-26 re-review (2026-11-30)

The re-review reports GR-01 only (P3, Info), and nothing at Warning or above. GR-01 is accepted and carried forward as gate hardening, not repaired in this phase:

- The current `Enclosure` returns `null` only under a `ScrollContainer`.
- The re-review applied the gate to all 518 interactive controls in the 38 `44c26c6b` captures and found 0 escapes.
- The weakness is that a future regression in the C# side could switch the GC-01 gate off without a test failing.

The hardening is recorded in 06-VERIFICATION open items: restrict `bounds: null` to the four storage `/Rows/` paths, and add a native regression for `Enclosure`/`Obstructed`. The focused rendered rerun on this HEAD records the new `bounds` field and the repaired spectator height.
