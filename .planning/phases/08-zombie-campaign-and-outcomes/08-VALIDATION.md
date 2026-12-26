---
phase: "08"
slug: "zombie-campaign-and-outcomes"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
status: validated
nyquist_compliant: true
wave_0_complete: true
created: "2026-12-22"
---

# Phase 08 — Validation Strategy

This page says how the phase is tested while it is built. It follows [08-RESEARCH.md](08-RESEARCH.md), section "Validation Architecture", and the plan list of [08-PLAN-OUTLINE.md](08-PLAN-OUTLINE.md). The rules for local tests are in the [local testing strategy](../../../docs/workflow/local-testing.md).

**Closed on 2026-12-26.** All 44 plans are done. Every planned test exists and is green: the pure tests in `basic.pure` (2,891 of 2,891 on `fd93aa4e`), and each scenario row on the commit that [08-RENDERED-EVIDENCE](08-RENDERED-EVIDENCE.md), "Final run", names. The rest of the page is the plan as it was written. Two things differ from it: after the last repair the creator chose a short rerun instead of the whole selection, and `verification.rules` never ran completely.

The creator's pace for this phase: a build after every plan, only the plan's own and directly affected tests, and one full run at the end. No game window opens before the review of the whole phase is clean.

---

## Test Infrastructure

| Property | Value |
| --- | --- |
| **Framework** | xUnit v3 with Shouldly (Tier 1); Node scenario drivers on the shared runner (Tier 2 without a window, Tier 3 with one) |
| **Config file** | `src/godot-game/tools/game-tests/catalog.json`, read by `catalog.cjs` in the same folder |
| **Quick run command** | One test class of the built assembly, see "One test class" below |
| **Full suite command** | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 8 --review .local/temp/campaign-review.json`. 08-42 runs the same selection in parts with `--case` and `--group`, so that no passed row starts twice |
| **Estimated runtime** | Strict build about 55 s; one class 3 to 10 s; all pure tests about 170 s on a busy PC; phase end 2 to 2.5 h |

### Commands

Every command that builds, tests or runs the game needs `KZ_GODOT=<path of the Godot console executable>` in front of it.

| Purpose | Command |
| --- | --- |
| Strict build | `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` |
| Repository and links | `node src/godot-game/tools/game-tests/check.cjs --case basic.repository` |
| One test class | `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && KZ_PROOF_ROOT="$PWD" dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll --filter-class KingdomZombies.Verification.Tests.<Class> --no-ansi --progress off` |
| All pure tests | `node src/godot-game/tools/game-tests/check.cjs --case basic.pure` |
| One scenario | `node src/godot-game/tools/game-tests/check.cjs --case campaign.headless.<name>` |
| All headless campaign rows | `node src/godot-game/tools/game-tests/check.cjs --group campaign.headless` |
| Driver self-tests and prohibitions | `node --test src/godot-game/tests/scenarios/campaign-drivers.test.cjs src/godot-game/tests/scenarios/campaign-prohibitions.test.cjs` |
| Older camp driver self-tests | `node --test src/godot-game/tests/scenarios/camp-drivers.test.cjs` |
| Catalog tests | `node --test src/godot-game/tools/game-tests/catalog.test.cjs` |
| Edge census | `node src/godot-game/tools/game-tests/edge-check.cjs 08`, also with `06` and `07` |
| Bindings | `node src/godot-game/tools/verification/asset-bindings.cjs --check` |
| Content cases | `node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.data.foundation,asset-pipeline.data.items-combat,asset-pipeline.data.zombies,asset-pipeline.data.remaining,asset-pipeline.data.economy,asset-pipeline.data.world,asset-pipeline.text.catalog,asset-pipeline.text.compatibility,asset-pipeline.text.support-catalog,asset-pipeline.text.support-native,asset-pipeline.layouts.camp,asset-pipeline.layouts.map-warnings,asset-pipeline.content.census` |

Checked on 2026-12-22: the class command ran `CampClockTests` (12 passed), the bindings check passed, and the edge census reports every edge of this phase as missing, as expected before the work starts. The other commands come from the research.

---

## Sampling Rate

- **After every task:** strict build and the test class of the task.
- **After every plan:** strict build, `basic.repository`, the plan's new and directly affected test classes, and `node --test` for changed drivers. Not all of Tier 1, no whole group.
- **After a plan that writes a headless driver (08-34 to 08-37):** each new row once on the final code of the plan. In Phase 7 drivers that had never run caused 19 of the 23 failures of the first full run.
- **After every wave:** `basic.pure` once, to measure its time. The limit of 240 s stays. No new test may take several seconds.
- **During every run** nobody changes a file of the tree, also no page: the runner compares the tree before and after and refuses the run. The 13 content cases run while no other session loads the PC, because `asset-pipeline.text.compatibility` needs almost its whole limit of 60 s.
- **Before the review (08-40), once:** `campaign.headless`, `survivors.headless`, `camp.headless`, `survivors.packaged` (an exported game without a window), `gameplay-checks` and `lan-checks` without a window, `verification.state`, `basic.pr`, `basic.pure`, the 13 content cases, and the edge census for 06, 07 and 08.
- **Phase gate (08-42):** clean review first (U-16). Before each window run the other sessions that share the desktop are asked, and their answer is there. Then all checks without a window, the new window rows, and the rest of the selection. After a repair in the last part the whole selection runs again. The review file is written again after each commit; for a documentation commit only when nothing outside `.planning/` changed since the reviewed revision.
- **Max feedback latency:** 120 seconds for a task (build and one class).

No command uses a watch mode.

---

## Per-Task Verification Map

The 44 plans are written. The table has one row per task, with the ID `08-NN-MM` (plan and task). The commands come from the `<automated>` parts of the plans; when a plan and this table differ, the plan counts. 146 tasks have a command, 3 tasks are gates of the orchestrator.

"Class" in the command column means the class command above, "Case" and "Group" mean `check.cjs --case` and `check.cjs --group`, "Self-tests" means `node --test`. "the 13 content cases" are those of the command table. ✅ in "File Exists" means that all named tests exist today; ❌ W0 meant that this phase writes at least one of them. All of them exist since 2026-12-26.

Each plan also has the threat `T-08-SC`: it installs no package.

| Task ID | Plan | Wave | Requirement | Threat Ref | Secure Behavior | Test Type | Automated Command | File Exists | Status |
| --- | --- | ---: | --- | --- | --- | --- | --- | --- | --- |
| 08-01-01 | 08-01 | 1 | ZOMB-07 | T-08-01 to 05 | N/A | unit | Class `CampaignCostTests` | ✅ | ✅ green |
| 08-01-02 | 08-01 | 1 | ZOMB-07 | T-08-01 to 05 | N/A | unit | Classes `CampaignCostTests`, `CampSafetyTests`, `CampEquipmentTests`, `CampHuntTests`, `SurvivorsDeathTests`, `SurvivorsInventoryTests` | ✅ | ✅ green |
| 08-01-03 | 08-01 | 1 | ZOMB-07 | T-08-01 to 05 | N/A | unit | Classes `CampaignCostTests`, `CampHaulTests`, `CampRolesTests`, `CampWorkerTests`, `CampGatherTests`, `CampMovementTests`, `CampCoherenceTests`, `CampSeamTests` | ✅ | ✅ green |
| 08-43-01 | 08-43 | 2 | ZOMB-07 | T-08-43 | N/A | unit | Classes `CampaignCostTests`, `CampGatherTests`, `CampEquipmentTests`, `CampRolesTests`, `CampHaulTests`, `CampCoherenceTests`, `SurvivorsInventoryTests` | ✅ | ✅ green |
| 08-43-02 | 08-43 | 2 | ZOMB-07 | T-08-43 | N/A | unit | Class `CampaignCostTests`, ten runs | ✅ | ✅ green |
| 08-02-01 | 08-02 | 1 | WORLD-01, ZOMB-01 | T-08-06 to 10 | N/A | self-test | Self-tests `catalog.test.cjs`, `campaign-drivers.test.cjs` | ✅ | ✅ green |
| 08-02-02 | 08-02 | 1 | WORLD-01, ZOMB-01 | T-08-06 to 10 | N/A | self-test | Self-tests `campaign-drivers.test.cjs` | ✅ | ✅ green |
| 08-02-03 | 08-02 | 1 | WORLD-01, ZOMB-01 | T-08-06 to 10 | N/A | self-test | Self-tests `catalog.test.cjs`, `campaign-drivers.test.cjs`, `camp-drivers.test.cjs` | ✅ | ✅ green |
| 08-03-01 | 08-03 | 2 | ZOMB-03, ZOMB-04, ZOMB-06, WORLD-03, ARMY-02 | T-08-11 to 15 | Retired values are gone from every source | content | Case `asset-pipeline.data.foundation`; bindings | ✅ | ✅ green |
| 08-03-02 | 08-03 | 2 | ZOMB-03, ZOMB-04, ZOMB-06, WORLD-03, ARMY-02 | T-08-11 to 15 | as 08-03-01 | content | Cases `asset-pipeline.data.zombies`, `asset-pipeline.data.economy`, `asset-pipeline.data.world`, `asset-pipeline.text.catalog`; bindings | ✅ | ✅ green |
| 08-03-03 | 08-03 | 2 | ZOMB-03, ZOMB-04, ZOMB-06, WORLD-03, ARMY-02 | T-08-11 to 15 | as 08-03-01 | content | the 13 content cases; bindings | ✅ | ✅ green |
| 08-04-01 | 08-04 | 3 | ZOMB-03 | T-08-16 to 20 | A bad table is refused before play with file, field, value and reason | unit | Classes `CampaignDefinitionsTests`, `CampDefinitionsTests` | ✅ | ✅ green |
| 08-04-02 | 08-04 | 3 | ZOMB-03 | T-08-16 to 20 | as 08-04-01 | unit | Classes `CampaignDefinitionsTests`, `CampDefinitionsTests`, `CampGuardTests`, `CampWorldTests`, `CampTerritoryTests` | ✅ | ✅ green |
| 08-04-03 | 08-04 | 3 | ZOMB-03 | T-08-16 to 20 | as 08-04-01 | unit | Classes `CampaignDefinitionsTests`, `CampDefinitionsTests`, `CampGuardTests`, `SurvivorsLoadTests`, `CampSeamTests` | ✅ | ✅ green |
| 08-05-01 | 08-05 | 3 | ARMY-02, RUN-05, RUN-06, WORLD-03 | T-08-21 to 25 | N/A | unit | Class `CampaignHudTests` | ✅ | ✅ green |
| 08-05-02 | 08-05 | 3 | ARMY-02, RUN-05, RUN-06, WORLD-03 | T-08-21 to 25 | N/A | unit | Classes `CampaignHudTests`, `CampCopyTests` | ✅ | ✅ green |
| 08-05-03 | 08-05 | 3 | ARMY-02, RUN-05, RUN-06, WORLD-03 | T-08-21 to 25 | N/A | content | the 13 content cases; bindings | ✅ | ✅ green |
| 08-06-01 | 08-06 | 4 | WORLD-03 | T-08-26 to 30 | A changed snapshot is refused and changes nothing | unit | Classes `CampaignRootTests`, `CampSeamTests`, `CampTerritoryTests`, `CampClearingTests`, `SurvivorsSnapshotTests` | ✅ | ✅ green |
| 08-06-02 | 08-06 | 4 | WORLD-03 | T-08-26 to 30 | as 08-06-01 | unit | Classes `CampaignRootTests`, `CampCoherenceTests`, `CampSeamTests`, `CampPaymentTests`, `CampMovementTests`, `SurvivorsMovementTests`, `CampaignCostTests` | ✅ | ✅ green |
| 08-06-03 | 08-06 | 4 | WORLD-03 | T-08-26 to 30 | as 08-06-01 | unit | Classes `CampaignClockTests`, `CampClockTests` | ✅ | ✅ green |
| 08-06-04 | 08-06 | 4 | WORLD-03 | T-08-26 to 30 | as 08-06-01 | unit | Classes `CampaignRootTests`, `CampaignClockTests`, `CampCoherenceTests`, `CampSeamTests`, `CampTerritoryTests`, `CampClearingTests`, `SurvivorsSnapshotTests` | ✅ | ✅ green |
| 08-07-01 | 08-07 | 4 | ZOMB-02 | T-08-31 to 35 | Mandatory gear that cannot fit is refused at load | unit | Class `ZombieLoadoutTests` | ✅ | ✅ green |
| 08-07-02 | 08-07 | 4 | ZOMB-02 | T-08-31 to 35 | as 08-07-01 | unit | Class `ZombieLoadoutTests` | ✅ | ✅ green |
| 08-07-03 | 08-07 | 4 | ZOMB-02 | T-08-31 to 35 | as 08-07-01 | unit | Classes `ZombieLoadoutTests`, `CampaignDefinitionsTests` | ✅ | ✅ green |
| 08-08-01 | 08-08 | 4 | ZOMB-01, ZOMB-07 | T-08-36 to 40 | Malformed chunks are refused; the last world stays; size stays inside the limits | unit | Classes `HostileRowsTests`, `SurvivorsPublicationTests`, `CampWireTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-08-02 | 08-08 | 4 | ZOMB-01, ZOMB-07 | T-08-36 to 40 | as 08-08-01 | unit | Classes `HostileRowsTests`, `CampWireTests`, `CampCoherenceTests`, `CampConvergenceTests`, `SurvivorsPublicationTests`, `FoundationLanProtocolTests`, `FoundationLanAuthorityTests`, `FoundationLanLifecycleTests`, `FoundationLanAdmissionTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-08-03 | 08-08 | 4 | ZOMB-01, ZOMB-07 | T-08-36 to 40 | as 08-08-01 | unit | Classes `HostileRowsTests`, `FoundationWireFrameTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-09-01 | 08-09 | 4 | WORLD-01, RUN-06 | T-08-41 to 45 | N/A | headless start | Cases `basic.strict-build`, `basic.headless` | ✅ | ✅ green |
| 08-09-02 | 08-09 | 4 | WORLD-01, RUN-06 | T-08-41 to 45 | N/A | unit | Class `CampaignHudTests`; Cases `basic.strict-build`, `basic.headless` | ✅ | ✅ green |
| 08-09-03 | 08-09 | 4 | WORLD-01, RUN-06 | T-08-41 to 45 | N/A | unit | Class `CampaignHudTests`; Cases `basic.strict-build`, `basic.headless` | ✅ | ✅ green |
| 08-09-04 | 08-09 | 4 | WORLD-01, RUN-06 | T-08-41 to 45 | N/A | self-test | Self-tests `camp-drivers.test.cjs`; Cases `basic.strict-build`, `basic.headless`, `basic.repository` | ✅ | ✅ green |
| 08-10-01 | 08-10 | 5 | ZOMB-01 | T-08-46 to 50 | N/A | unit | Class `ZombieArchetypeTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-10-02 | 08-10 | 5 | ZOMB-01 | T-08-46 to 50 | N/A | unit | Classes `ZombieArchetypeTests`, `SurvivorsMovementTests`, `SurvivorsMeleeTests`, `SurvivorsBowTests`, `CampMovementTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-10-03 | 08-10 | 5 | ZOMB-01 | T-08-46 to 50 | N/A | unit | Classes `ZombieArchetypeTests`, `SurvivorsSnapshotTests`, `SurvivorsRecoveryTests`, `CampSafetyTests`, `CampGuardTests`, `CampaignRootTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-11-01 | 08-11 | 5 | ARMY-01 | T-08-51 to 55 | N/A | unit | Classes `WarriorAllocationTests`, `CampaignRootTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-11-02 | 08-11 | 5 | ARMY-01 | T-08-51 to 55 | N/A | unit | Classes `WarriorAllocationTests`, `CampaignRootTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-11-03 | 08-11 | 5 | ARMY-01 | T-08-51 to 55 | N/A | unit | Classes `WarriorAllocationTests`, `CampaignRootTests`, `CampRolesTests`, `CampHaulTests`, `CampEquipmentTests`, `CampSafetyTests`, `CampReservesTests`, `CampRefillTests`, `CampCoherenceTests`, `CampConvergenceTests`, `CampClearingTests`, `CampWorkerTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-12-01 | 08-12 | 5 | WORLD-01 | T-08-56 to 60 | N/A | unit | Classes `ExplorationTests`, `CampaignRootTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-12-02 | 08-12 | 5 | WORLD-01 | T-08-56 to 60 | N/A | unit | Classes `ExplorationTests`, `CampaignRootTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-12-03 | 08-12 | 5 | WORLD-01 | T-08-56 to 60 | N/A | unit | Classes `CampaignMapTests`, `ExplorationTests`, `CampaignRootTests`, `CampTerritoryTests`, `CampDefinitionsTests`, `CampClearingTests`, `CampCoherenceTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-13-01 | 08-13 | 5 | ZOMB-01 | T-08-61 to 65 | N/A | unit | Classes `RigMotionTests`, `RigFightTests`, `AppearanceCastTests`, `HostileRowsTests`; Cases `basic.strict-build`, `basic.headless` | ✅ | ✅ green |
| 08-13-02 | 08-13 | 5 | ZOMB-01 | T-08-61 to 65 | N/A | unit, self-test | Classes `CrowdBudgetTests`, `RigMotionTests`, `RigFightTests`, `AppearanceCastTests`, `AppearanceTimelineTests`; Self-tests `survivors-drivers.test.cjs`; Cases `basic.strict-build`, `basic.headless` | ✅ | ✅ green |
| 08-13-03 | 08-13 | 5 | ZOMB-01 | T-08-61 to 65 | N/A | unit | Class `CrowdBudgetTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-14-01 | 08-14 | 6 | WORLD-02 | T-08-66 to 70 | N/A | unit | Class `PortalBarrierTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-14-02 | 08-14 | 6 | WORLD-02 | T-08-66 to 70 | N/A | unit | Classes `PortalBarrierTests`, `SurvivorsMeleeTests`, `SurvivorsBowTests`, `CampGuardTests`, `CampWildlifeTests`, `CampHuntTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-14-03 | 08-14 | 6 | WORLD-02 | T-08-66 to 70 | N/A | unit | Classes `PortalBarrierTests`, `CampTerritoryTests`, `CampClearingTests`, `CampMovementTests`, `CampaignRootTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-15-01 | 08-15 | 6 | ZOMB-03, ZOMB-04, ZOMB-07 | T-08-71 to 75 | N/A | unit | Class `RegularWaveTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-15-02 | 08-15 | 6 | ZOMB-03, ZOMB-04, ZOMB-07 | T-08-71 to 75 | N/A | unit | Classes `RegularWaveTests`, `ReleaseQueueTests`, `CampaignClockTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-15-03 | 08-15 | 6 | ZOMB-03, ZOMB-04, ZOMB-07 | T-08-71 to 75 | N/A | unit | Classes `RegularWaveTests`, `ReleaseQueueTests`, `CampaignDefinitionsTests`, `ZombieLoadoutTests`, `CampWildlifeTests`, `CampClockTests`, `CampCoherenceTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-16-01 | 08-16 | 6 | ZOMB-01 | T-08-76 to 80 | N/A | unit | Class `ZombieTargetTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-16-02 | 08-16 | 6 | ZOMB-01 | T-08-76 to 80 | N/A | unit | Classes `ZombieTargetTests`, `CampMovementTests`, `SurvivorsMovementTests`, `SurvivorsBowTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-16-03 | 08-16 | 6 | ZOMB-01 | T-08-76 to 80 | N/A | unit | Classes `ZombieTargetTests`, `ZombieArchetypeTests`, `CampSafetyTests`, `CampCoherenceTests`, `CampaignRootTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-17-01 | 08-17 | 7 | ZOMB-05, ZOMB-06 | T-08-81 to 85 | N/A | unit | Class `PortalDefenseTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-17-02 | 08-17 | 7 | ZOMB-05, ZOMB-06 | T-08-81 to 85 | N/A | unit | Classes `PortalDefenseTests`, `PortalBarrierTests` | ✅ | ✅ green |
| 08-17-03 | 08-17 | 7 | ZOMB-05, ZOMB-06 | T-08-81 to 85 | N/A | unit | Classes `RetaliationTests`, `PortalDefenseTests`, `RegularWaveTests`, `ReleaseQueueTests`, `CampaignRootTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-18-01 | 08-18 | 7 | ZOMB-01 | T-08-86 to 90 | N/A | unit | Classes `ZombieTargetTests`, `SurvivorsMeleeTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-18-02 | 08-18 | 7 | ZOMB-01 | T-08-86 to 90 | N/A | unit | Classes `ZombieTargetTests`, `SurvivorsDeathTests`, `CampStructureTests`, `CampRepairTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-18-03 | 08-18 | 7 | ZOMB-01 | T-08-86 to 90 | N/A | unit | Classes `ZombieTargetTests`, `CampGuardTests`, `CampSafetyTests`, `CampCoherenceTests`, `CampaignRootTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-19-01 | 08-19 | 7 | ARMY-02 | T-08-91 to 95 | Reach, side, price, target and money are checked at commit; one order per side | unit | Classes `RallyOrderTests`, `CampaignRootTests`, `CampWireTests`, `CampTabTests`, `CampSeamTests`, `CampAttachmentTests`, `CampConvergenceTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-19-02 | 08-19 | 7 | ARMY-02 | T-08-91 to 95 | as 08-19-01 | unit | Classes `RallyOrderTests`, `CampPaymentTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-19-03 | 08-19 | 7 | ARMY-02 | T-08-91 to 95 | as 08-19-01 | unit | Classes `RallyOrderTests`, `CampaignRootTests`, `CampRolesTests`, `CampReservesTests`, `CampRefillTests`, `SurvivorsSuccessionTests`, `PortalBarrierTests`, `WarriorAllocationTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-19-04 | 08-19 | 7 | ARMY-02 | T-08-91 to 95 | as 08-19-01 | unit | Classes `RallyOrderTests`, `CampWireTests`, `CampTabTests`, `CampPaymentTests`, `CampSeamTests`, `CampAttachmentTests`, `CampConvergenceTests`, `CampCoherenceTests`, `CampClearingTests`, `CampOrderTests`, `CampRecruitTests`, `CampSitePanelTests`, `CampHaulTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-20-01 | 08-20 | 7 | RUN-05, RUN-06, RUN-07 | T-08-96 to 100 | Only the host can close the shared card | unit | Classes `CampDefeatTests`, `SurvivorsSuccessionTests`, `CampWildlifeTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-20-02 | 08-20 | 7 | RUN-05, RUN-06, RUN-07 | T-08-96 to 100 | as 08-20-01 | unit | Classes `CampVictoryTests`, `CampDefeatTests`, `PortalBarrierTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-20-03 | 08-20 | 7 | RUN-05, RUN-06, RUN-07 | T-08-96 to 100 | as 08-20-01 | unit | Classes `OutcomePrecedenceTests`, `CampVictoryTests`, `CampDefeatTests`, `CampRebuildTests`, `CampRepairTests`, `CampStructureTests`, `CampAttachmentTests`, `CampConvergenceTests`, `CampCoherenceTests`, `CampScenarioFixtureTests`, `CampFixtureTests`, `SurvivorsPublicationTests`, `SurvivorsAccessTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-21-01 | 08-21 | 8 | COMBAT-04, COMBAT-07 | T-08-101 to 105 | N/A | unit | Classes `SpitAndAcidTests`, `SurvivorsBowTests`, `SurvivorsSnapshotTests`, `CampHuntTests`, `CampWildlifeTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-21-02 | 08-21 | 8 | COMBAT-04, COMBAT-07 | T-08-101 to 105 | N/A | unit | Classes `SpitAndAcidTests`, `ZombieTargetTests`, `PortalBarrierTests` | ✅ | ✅ green |
| 08-21-03 | 08-21 | 8 | COMBAT-04, COMBAT-07 | T-08-101 to 105 | N/A | unit | Classes `ZombieAmmunitionTests`, `SpitAndAcidTests`, `ZombieTargetTests`, `CampRefillTests`, `CampGuardTests`, `CampAttachmentTests`, `SurvivorsBowTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-22-01 | 08-22 | 8 | ARMY-03 | T-08-106 to 110 | A late recall never calls back a newer squad | unit | Classes `AssaultReturnTests`, `RallyOrderTests`, `CampSeamTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-22-02 | 08-22 | 8 | ARMY-03 | T-08-106 to 110 | as 08-22-01 | unit | Class `AssaultReturnTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-22-03 | 08-22 | 8 | ARMY-03 | T-08-106 to 110 | as 08-22-01 | unit | Classes `AssaultReturnTests`, `RallyOrderTests`, `CampaignRootTests`, `WarriorAllocationTests`, `CampRolesTests`, `CampWireTests`, `CampSeamTests`, `CampConvergenceTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-23-01 | 08-23 | 9 | ZOMB-08 | T-08-111 to 115 | N/A | unit | Classes `ZombieRetreatTests`, `CampGuardTests`, `SurvivorsSnapshotTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-23-02 | 08-23 | 9 | ZOMB-08 | T-08-111 to 115 | N/A | unit | Classes `ZombieRetreatTests`, `CampVictoryTests`, `RegularWaveTests`, `CampaignClockTests`, `CampaignRootTests` | ✅ | ✅ green |
| 08-23-03 | 08-23 | 9 | ZOMB-08 | T-08-111 to 115 | N/A | unit | Classes `ZombieRetreatTests`, `ZombieTargetTests`, `SpitAndAcidTests`, `ZombieAmmunitionTests`, `SurvivorsDeathTests`, `SurvivorsSuccessionTests`, `SurvivorsSnapshotTests`, `CampCoherenceTests`, `CampGuardTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-23-04 | 08-23 | 9 | ZOMB-08 | T-08-111 to 115 | N/A | unit | Classes `CampaignCostTests`, `ZombieRetreatTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-44-01 | 08-44 | 10 | ZOMB-07 | T-08-44 | N/A | unit | Classes `FarCrowdTests`, `CampaignCostTests`, `SurvivorsRecoveryTests`, `CampSafetyTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-44-02 | 08-44 | 10 | ZOMB-07 | T-08-44 | N/A | unit | Classes `FarCrowdTests`, `CampaignCostTests`, `CampHaulTests`, `CampMovementTests`, `CampSafetyTests`, `CampGatherTests`, `CampRolesTests`, `CampCoherenceTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-44-03 | 08-44 | 10 | ZOMB-07 | T-08-44 | N/A | unit | Classes `FarCrowdTests`, `CampaignCostTests`, `TrajectoryTests`, `ArrowPathTests`, `ArrowTrailTests`, `StuckArrowsTests`, `SurvivorsBowTests`, `SurvivorsPostureTests`, `ZombieAmmunitionTests`, `SpitAndAcidTests`, `CampaignRootTests`, ten runs of the first two; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-24-01 | 08-24 | 9 | ZOMB-03, WORLD-01, ARMY-02, ARMY-03, RUN-07 | T-08-116 to 120 | Hidden portals, zombies, waves and the seed are never in a guest's bytes; guest progression data is refused | unit | Classes `CampaignWireTests`, `CampWireTests`, `CampFixtureTests`, `CampSeamTests`, `HostileRowsTests`, `WorldProportionTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-24-02 | 08-24 | 9 | ZOMB-03, WORLD-01, ARMY-02, ARMY-03, RUN-07 | T-08-116 to 120 | as 08-24-01 | unit | Classes `CampaignWireTests`, `CampWireTests`, `CampWorldCueTests`, `FoundationLanProtocolTests`, `AppearanceTimelineTests`, `StuckArrowsTests`, `BowSoundTests`, `SurvivorsPostureTests`, `SpitAndAcidTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-24-03 | 08-24 | 9 | ZOMB-03, WORLD-01, ARMY-02, ARMY-03, RUN-07 | T-08-116 to 120 | as 08-24-01 | unit | Classes `CampaignWireTests`, `CampaignDefinitionsTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-24-04 | 08-24 | 9 | ZOMB-03, WORLD-01, ARMY-02, ARMY-03, RUN-07 | T-08-116 to 120 | as 08-24-01 | self-test, scenario | Self-tests `camp-drivers.test.cjs`, `survivors-drivers.test.cjs`; Cases `camp.headless.clearing`, `camp.headless.lan.orders`, `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-25-01 | 08-25 | 10 | COMBAT-07 | T-08-121 to 125 | N/A | unit | Class `EffectLedgerTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-25-02 | 08-25 | 10 | COMBAT-07 | T-08-121 to 125 | N/A | unit | Class `EffectLedgerTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-25-03 | 08-25 | 10 | COMBAT-07 | T-08-121 to 125 | N/A | unit | Class `EffectLedgerTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-26-01 | 08-26 | 10 | WORLD-02 | T-08-126 to 130 | N/A | unit | Class `PortalStageTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-26-02 | 08-26 | 10 | WORLD-02 | T-08-126 to 130 | N/A | unit | Classes `PortalStageTests`, `CampWorldCueTests`, `WorldProportionTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-26-03 | 08-26 | 10 | WORLD-02 | T-08-126 to 130 | N/A | unit | Class `PortalStageTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-27-01 | 08-27 | 10 | WORLD-03 | T-08-131 to 135 | N/A | unit, self-test, content | Classes `CampClockTests`, `CampCopyTests`, `CampaignHudTests`; Self-tests `camp-drivers.test.cjs`; Case `basic.strict-build`; bindings | ✅ | ✅ green |
| 08-27-02 | 08-27 | 10 | WORLD-03 | T-08-131 to 135 | N/A | unit | Classes `CampaignHudTests`, `SurvivorsUiStateTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-27-03 | 08-27 | 10 | WORLD-03 | T-08-131 to 135 | N/A | unit | Class `CampaignHudTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-27-04 | 08-27 | 10 | WORLD-03 | T-08-131 to 135 | N/A | unit, scenario | Class `CampaignHudTests`; Cases `basic.strict-build`, `basic.repository`, `camp.headless.clock` | ✅ | ✅ green |
| 08-28-01 | 08-28 | 10 | WORLD-01 | T-08-136 to 140 | Player names are shown, never used as keys | unit | Class `MapViewTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-28-02 | 08-28 | 10 | WORLD-01 | T-08-136 to 140 | as 08-28-01 | unit | Class `MapViewTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-28-03 | 08-28 | 10 | WORLD-01 | T-08-136 to 140 | as 08-28-01 | unit | Classes `MapViewTests`, `CampaignHudTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-28-04 | 08-28 | 10 | WORLD-01 | T-08-136 to 140 | as 08-28-01 | unit | Class `MapViewTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-29-01 | 08-29 | 10 | ARMY-02, ARMY-03 | T-08-141 to 145 | N/A | unit | Classes `RallyPromptTests`, `CampInteractionTests`, `CampSitePanelTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-29-02 | 08-29 | 10 | ARMY-02, ARMY-03 | T-08-141 to 145 | N/A | unit | Class `RallyPromptTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-29-03 | 08-29 | 10 | ARMY-02, ARMY-03 | T-08-141 to 145 | N/A | unit | Class `RallyPromptTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-29-04 | 08-29 | 10 | ARMY-02, ARMY-03 | T-08-141 to 145 | N/A | unit | Classes `RallyPromptTests`, `CampaignHudTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-30-01 | 08-30 | 10 | RUN-05, RUN-06, RUN-07 | T-08-146 to 150 | A guest has no Continue and no New run | unit | Class `OutcomeCardTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-30-02 | 08-30 | 10 | RUN-05, RUN-06, RUN-07 | T-08-146 to 150 | as 08-30-01 | unit | Classes `OutcomeCardTests`, `SurvivorsInventoryTests`, `WorldInputPolicyTests`, `CampaignHudTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-30-03 | 08-30 | 10 | RUN-05, RUN-06, RUN-07 | T-08-146 to 150 | as 08-30-01 | unit | Class `OutcomeCardTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-30-04 | 08-30 | 10 | RUN-05, RUN-06, RUN-07 | T-08-146 to 150 | as 08-30-01 | unit | Classes `OutcomeCardTests`, `RunMenuModelTests`; Cases `basic.strict-build`, `basic.headless`, `basic.repository` | ✅ | ✅ green |
| 08-30-05 | 08-30 | 10 | RUN-05, RUN-06, RUN-07 | T-08-212 | A player who joins a lost run is refused with its reason | unit | Classes `CampaignSurfaceTests`, `CampDefeatTests`, `FoundationLanAdmissionTests`, `SurvivorsDeathTests`, `CampaignHudTests`; Cases `basic.strict-build`, `basic.headless`, `basic.repository` | ✅ | ✅ green |
| 08-31-01 | 08-31 | 10 | ZOMB-05, ZOMB-06, RUN-06 | T-08-151 to 155 | Fixtures and audit exist in DEBUG builds only | unit | Classes `CampaignFixtureTests`, `CampFixtureTests`, `CampScenarioFixtureTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-31-02 | 08-31 | 10 | ZOMB-05, ZOMB-06, RUN-06 | T-08-151 to 155 | as 08-31-01 | unit | Class `CampaignFixtureTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-31-03 | 08-31 | 10 | ZOMB-05, ZOMB-06, RUN-06 | T-08-151 to 155 | as 08-31-01 | unit | Classes `CampaignFixtureTests`, `CampFixtureTests`, `CampScenarioFixtureTests`, `SurvivorsFixtureTests`, `CampDefeatTests`, `CampVictoryTests`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-32-01 | 08-32 | 11 | ZOMB-05, ZOMB-06, COMBAT-07, RUN-05, RUN-06 | T-08-156 to 160 | A guest never writes an audit file | unit | Classes `CampaignSoundTests`, `CampAudioTests`; Cases `basic.strict-build`, `basic.headless` | ✅ | ✅ green |
| 08-32-02 | 08-32 | 11 | ZOMB-05, ZOMB-06, COMBAT-07, RUN-05, RUN-06 | T-08-156 to 160 | as 08-32-01 | unit | Classes `CampaignSoundTests`, `CampAudioTests`, `CharacterSoundTests`, `BowSoundTests`, `SoundMixTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-32-03 | 08-32 | 11 | ZOMB-05, ZOMB-06, COMBAT-07, RUN-05, RUN-06 | T-08-156 to 160 | as 08-32-01 | unit | Classes `CampaignSoundTests`, `CampaignFixtureTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-32-04 | 08-32 | 11 | ZOMB-05, ZOMB-06, COMBAT-07, RUN-05, RUN-06 | T-08-156 to 160 | as 08-32-01 | unit, scenario | Classes `CampaignSoundTests`, `CampaignHudTests`; Cases `basic.strict-build`, `basic.repository`, `basic.headless`, `camp.headless.clock` | ✅ | ✅ green |
| 08-33-01 | 08-33 | 11 | all 19 | T-08-161 to 165 | Every malformed section is refused | unit | Class `CampaignCoherenceTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-33-02 | 08-33 | 11 | all 19 | T-08-161 to 165 | as 08-33-01 | unit | Classes `CampaignCoherenceTests`, `CampCoherenceTests`, `SurvivorsSnapshotTests`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-33-03 | 08-33 | 11 | all 19 | T-08-161 to 165 | as 08-33-01 | unit | Classes `CampaignConvergenceTests`, `CampaignCoherenceTests`, `CampConvergenceTests`, `CampaignWireTests`; Cases `basic.strict-build`, `basic.repository`; edge census | ✅ | ✅ green |
| 08-34-01 | 08-34 | 12 | WORLD-03, ZOMB-03, ZOMB-04, ZOMB-05, ZOMB-06, ZOMB-07 | T-08-166 to 170 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs`; Cases `basic.strict-build`, `campaign.headless.defenders` | ✅ | ✅ green |
| 08-34-02 | 08-34 | 12 | WORLD-03, ZOMB-03, ZOMB-04, ZOMB-05, ZOMB-06, ZOMB-07 | T-08-166 to 170 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`; Cases `campaign.headless.defenders`, `campaign.headless.retaliation` | ✅ | ✅ green |
| 08-34-03 | 08-34 | 12 | WORLD-03, ZOMB-03, ZOMB-04, ZOMB-05, ZOMB-06, ZOMB-07 | T-08-166 to 170 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`; Cases `campaign.headless.nights`, `campaign.headless.sources` | ✅ | ✅ green |
| 08-34-04 | 08-34 | 12 | WORLD-03, ZOMB-03, ZOMB-04, ZOMB-05, ZOMB-06, ZOMB-07 | T-08-166 to 170 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs`; Case `basic.repository`; Group `campaign.headless` | ✅ | ✅ green |
| 08-35-01 | 08-35 | 13 | WORLD-01, WORLD-02, ZOMB-01, ZOMB-02, ZOMB-08, COMBAT-04, COMBAT-07 | T-08-171 to 175 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs`; Cases `basic.strict-build`, `campaign.headless.belongings` | ✅ | ✅ green |
| 08-35-02 | 08-35 | 13 | WORLD-01, WORLD-02, ZOMB-01, ZOMB-02, ZOMB-08, COMBAT-04, COMBAT-07 | T-08-171 to 175 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`; Case `campaign.headless.archetypes` | ✅ | ✅ green |
| 08-35-03 | 08-35 | 13 | WORLD-01, WORLD-02, ZOMB-01, ZOMB-02, ZOMB-08, COMBAT-04, COMBAT-07 | T-08-171 to 175 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`; Cases `campaign.headless.retreat`, `campaign.headless.barriers` | ✅ | ✅ green |
| 08-35-04 | 08-35 | 13 | WORLD-01, WORLD-02, ZOMB-01, ZOMB-02, ZOMB-08, COMBAT-04, COMBAT-07 | T-08-171 to 175 | N/A | scenario | Cases `campaign.headless.archetypes`, `campaign.headless.belongings`, `campaign.headless.retreat`, `campaign.headless.barriers`, `basic.repository` | ✅ | ✅ green |
| 08-36-01 | 08-36 | 14 | ARMY-01, ARMY-02, ARMY-03, RUN-05, RUN-06, RUN-07 | T-08-176 to 180 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs`; Cases `basic.strict-build`, `campaign.headless.assault` | ✅ | ✅ green |
| 08-36-02 | 08-36 | 14 | ARMY-01, ARMY-02, ARMY-03, RUN-05, RUN-06, RUN-07 | T-08-176 to 180 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`; Cases `campaign.headless.assault`, `campaign.headless.returns` | ✅ | ✅ green |
| 08-36-03 | 08-36 | 14 | ARMY-01, ARMY-02, ARMY-03, RUN-05, RUN-06, RUN-07 | T-08-176 to 180 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs`; Cases `campaign.headless.defeat`, `campaign.headless.victory` | ✅ | ✅ green |
| 08-36-04 | 08-36 | 14 | ARMY-01, ARMY-02, ARMY-03, RUN-05, RUN-06, RUN-07 | T-08-176 to 180 | N/A | self-test, scenario | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs`; Cases `campaign.headless.assault`, `campaign.headless.returns`, `campaign.headless.defeat`, `campaign.headless.victory`, `campaign.headless.exploration`, `basic.repository` | ✅ | ✅ green |
| 08-37-01 | 08-37 | 15 | WORLD-01, ZOMB-02, ZOMB-03, ZOMB-05, ZOMB-06, ZOMB-07, ARMY-02, RUN-07, COMBAT-07 | T-08-181 to 185 | The judges find a hidden fact in guest data | self-test, scenario | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs`; Cases `basic.strict-build`, `campaign.headless.lan.waves` | ✅ | ✅ green |
| 08-37-02 | 08-37 | 15 | WORLD-01, ZOMB-02, ZOMB-03, ZOMB-05, ZOMB-06, ZOMB-07, ARMY-02, RUN-07, COMBAT-07 | T-08-181 to 185 | as 08-37-01 | self-test, prohibition | Self-tests `campaign-prohibitions.test.cjs`, `campaign-drivers.test.cjs`; Case `basic.repository` | ✅ | ✅ green |
| 08-37-03 | 08-37 | 15 | WORLD-01, ZOMB-02, ZOMB-03, ZOMB-05, ZOMB-06, ZOMB-07, ARMY-02, RUN-07, COMBAT-07 | T-08-181 to 185 | as 08-37-01 | self-test, scenario | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs`; Cases `campaign.headless.lan.start`, `campaign.headless.lan.orders`, `campaign.headless.lan.outcomes`, `campaign.headless.lan.exploration` | ✅ | ✅ green |
| 08-37-04 | 08-37 | 15 | WORLD-01, ZOMB-02, ZOMB-03, ZOMB-05, ZOMB-06, ZOMB-07, ARMY-02, RUN-07, COMBAT-07 | T-08-181 to 185 | as 08-37-01 | scenario | Cases `campaign.headless.lan.start`, `campaign.headless.lan.waves`, `campaign.headless.lan.orders`, `campaign.headless.lan.outcomes`, `campaign.headless.lan.exploration`, `campaign.headless.nights`, `campaign.headless.defenders`, `campaign.headless.retaliation`, `campaign.headless.archetypes`, `campaign.headless.belongings`, `campaign.headless.assault`, `campaign.headless.exploration`, `basic.repository` | ✅ | ✅ green |
| 08-38-01 | 08-38 | 16 | WORLD-03, ARMY-02, RUN-05, RUN-06 | T-08-186 to 190 | N/A | self-test | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs`; Case `basic.strict-build` | ✅ | ✅ green |
| 08-38-02 | 08-38 | 16 | WORLD-03, ARMY-02, RUN-05, RUN-06 | T-08-186 to 190 | N/A | self-test | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs` | ✅ | ✅ green |
| 08-38-03 | 08-38 | 16 | WORLD-03, ARMY-02, RUN-05, RUN-06 | T-08-186 to 190 | N/A | self-test | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs` | ✅ | ✅ green |
| 08-38-04 | 08-38 | 16 | WORLD-03, ARMY-02, RUN-05, RUN-06 | T-08-186 to 190 | N/A | self-test | Self-tests `campaign-drivers.test.cjs`, `camp-drivers.test.cjs`, `survivors-drivers.test.cjs`, `catalog.test.cjs`; Case `basic.repository` | ✅ | ✅ green |
| 08-39-01 | 08-39 | 17 | ZOMB-04, ARMY-03, RUN-07 | T-08-191 to 195 | N/A | self-test | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs` | ✅ | ✅ green |
| 08-39-02 | 08-39 | 17 | ZOMB-04, ARMY-03, RUN-07 | T-08-191 to 195 | N/A | self-test | Self-tests `campaign-drivers.test.cjs`, `catalog.test.cjs` | ✅ | ✅ green |
| 08-39-03 | 08-39 | 17 | ZOMB-04, ARMY-03, RUN-07 | T-08-191 to 195 | N/A | self-test, prohibition | Self-tests `campaign-drivers.test.cjs`, `campaign-prohibitions.test.cjs`, `camp-drivers.test.cjs`, `catalog.test.cjs`; Cases `basic.strict-build`, `basic.repository` | ✅ | ✅ green |
| 08-40-01 | 08-40 | 18 | all 19 | T-08-196 to 200 | Review of every mitigation | self-test, scenario | Self-tests `survivors-drivers.test.cjs`; Case `basic.pure`; Group `campaign.headless`; edge census | ✅ | ✅ green |
| 08-40-02 | 08-40 | 18 | all 19 | T-08-196 to 200 | as 08-40-01 | build | Cases `basic.repository`, `basic.strict-build` | ✅ | ✅ green |
| 08-40-03 | 08-40 | 18 | all 19 | T-08-196 to 200 | as 08-40-01 | gate | No command: the orchestrator answers the gate in the plan | — | ✅ green |
| 08-40-04 | 08-40 | 18 | all 19 | T-08-196 to 200 | as 08-40-01 | build | edge census; checks of a pull request (`--pr`) | ✅ | ✅ green |
| 08-41-01 | 08-41 | 19 | all 19 | T-08-201 to 205 | N/A | self-test, prohibition | Self-tests `campaign-drivers.test.cjs`, `campaign-prohibitions.test.cjs`, `camp-drivers.test.cjs`; checks of a pull request (`--pr`) | ✅ | ✅ green |
| 08-41-02 | 08-41 | 19 | all 19 | T-08-201 to 205 | N/A | content | the 13 content cases; Case `basic.strict-build`; bindings | ✅ | ✅ green |
| 08-41-03 | 08-41 | 19 | all 19 | T-08-201 to 205 | N/A | gate | No command: the orchestrator answers the gate in the plan | — | ✅ green |
| 08-42-01 | 08-42 | 20 | all 19 | T-08-206 to 211 | N/A | scenario | Cases `basic.strict-build`, `basic.repository`, `basic.pure`; Group `campaign.headless` | ✅ | ✅ green |
| 08-42-02 | 08-42 | 20 | all 19 | T-08-206 to 211 | N/A | scenario | Cases `campaign.solo.map`, `campaign.solo.night`, `campaign.solo.portal`, `campaign.solo.rally`, `campaign.solo.victory`, `campaign.solo.defeat`, `campaign.solo.expanded`, `campaign.lan.night`, `campaign.lan.rally`, `campaign.lan.outcomes` | ✅ | ✅ green |
| 08-42-03 | 08-42 | 20 | all 19 | T-08-206 to 211 | N/A | phase end | the rest of the selection with `--case`; the command only reads the reports of the final pass | ✅ | ⚠️ partial: short rerun, `verification.rules` open |
| 08-42-04 | 08-42 | 20 | all 19 | T-08-206 to 211 | N/A | gate | No command: the orchestrator answers the gate in the plan | — | ⚠️ partial: verification done, waits for the creator; the pull request is the step of the orchestrator |

*Status: ✅ green · ⚠️ partial. Green means that the command passed in its plan, by the summary of that plan, and that its tests have a pass in the runs of 08-42. For the three gates it means that the orchestrator answered them.*

T1 to T11 are the threats of the research. The plans give them their own IDs; the rule is in [08-PLAN-OUTLINE.md](08-PLAN-OUTLINE.md), section 2.10.

---

## Scenario Rows and Run Groups

One run group is one set of processes. A row runs with its run group or alone with `--case`.

| Run group | Rows | Peers | Window | Plan | First real run |
| --- | --- | --- | --- | --- | --- |
| `campaign.headless` | `.nights`, `.sources`, `.defenders`, `.retaliation` | solo | no | 08-34 | 08-34 |
| `campaign.headless` | `.archetypes`, `.belongings`, `.retreat`, `.barriers` | solo | no | 08-35 | 08-35 |
| `campaign.headless` | `.assault`, `.returns`, `.defeat`, `.victory`, `.exploration` | solo | no | 08-36 | 08-36 |
| `campaign.headless.lan` | `.lan.start`, `.lan.waves`, `.lan.orders`, `.lan.outcomes`, `.lan.exploration` | host and three guests | no | 08-37 | 08-37 |
| `campaign.solo` | `.map`, `.night`, `.portal`, `.rally`, `.victory`, `.defeat` | solo | yes | 08-38 | 08-42 |
| `campaign.solo.expanded` | `campaign.solo.expanded`, in its own process, because the game reads its texts once at start | solo | yes | 08-38 | 08-42 |
| `campaign.lan` | `.night`, `.rally`, `.outcomes` | host and one guest | yes | 08-39 | 08-42 |
| `campaign.lan.four-player` | the three LAN rows with four windows | planned, owner 11 | yes | 08-39 | Phase 11 |
| `campaign.inspection` | the 11 `asset-pipeline.UIH.*` rows | inspection hub | yes | 08-02 | 08-42 |

That makes 18 headless rows, 7 solo and 3 LAN window rows, and 11 inspection rows. The group `campaign.headless` holds the first two run groups, the group `campaign.solo` the two solo window ones.

**Rules for every row** (written in 08-34, valid for all drivers):
- A judge fails on an empty log and on a missing record or field. One self-test makes these samples for every judge.
- The page `08-SCENARIOS.md`, which 08-34 creates, states the calculated times on which a row depends. A row outside its times fails; it does not pass by chance.
- A row that needs a rare zombie sends more waves within a limit, so a fixed seed without it in the first wave does not make the row fail for ever. The plan names the small chance that is left.

---

## Requirement to Test Map

Edge tests are named `Phase08_E###_...`. Scenario names are short: `.nights` means `campaign.headless.nights`, "solo" means `campaign.solo`, "LAN" means `campaign.lan`.

| Requirement | Acceptance | Tier 1 class | Edges | Scenario rows |
| --- | --- | --- | --- | --- |
| WORLD-01 (R01) | AC-01 to AC-03 | `CampaignMapTests` | E001-E008 | `.barriers`, `.lan.start` |
| WORLD-02 (R02) | AC-04 (own side of a portal), AC-05 | `PortalBarrierTests`, also the far side of AC-04 | E009-E015 | `.barriers`, solo `.portal` |
| WORLD-03 (R03) | AC-06 to AC-08 | `CampaignClockTests` | E016-E022 | `.nights`, solo `.map` |
| ZOMB-01 (R04) | AC-09, AC-10 | `ZombieArchetypeTests`, `ZombieTargetTests` | E023-E029 | `.archetypes`, solo `.night` |
| ZOMB-02 (R05) | AC-11, AC-12 | `ZombieLoadoutTests` | E030-E036 | `.belongings` |
| COMBAT-04 (R06) | AC-13, AC-14 | `ZombieAmmunitionTests` | E037-E043 | `.belongings` |
| COMBAT-07 (R07) | AC-15, AC-16 | `SpitAndAcidTests` | E044-E050 | `.archetypes`, solo `.night` |
| ZOMB-03 (R08) | AC-17 to AC-19 | `CampaignDefinitionsTests` | E051-E057 | `.defenders`, `.lan.start` |
| ZOMB-04 (R09) | AC-20 to AC-22 | `RegularWaveTests` | E058-E064 | `.nights`, `.sources` |
| ZOMB-05 (R10) | AC-23, AC-24 | `PortalDefenseTests` | E065-E071 | `.defenders`, solo `.portal` |
| ZOMB-06 (R11) | AC-25, AC-26 | `RetaliationTests` | E072-E079 | `.retaliation`, `.lan.waves` |
| ZOMB-07 (R12) | AC-27 to AC-29 | `ReleaseQueueTests` | E080-E086 | `.sources`, `.retaliation` (both with a defense that overtakes an earlier retaliation) |
| ZOMB-08 (R13) | AC-30 to AC-34 | `ZombieRetreatTests` | E087-E093 | `.retreat` (AC-30 to AC-32) |
| ARMY-01 (R14) | AC-35, AC-36 | `WarriorAllocationTests` | E094-E100 | `.assault` run A (AC-35) and run B (AC-36 with one wall) |
| ARMY-02 (R15) | AC-37 to AC-41 | `RallyOrderTests` | E101-E107 | `.assault` run A (AC-37 to AC-39) and run B (AC-40), `.lan.orders` (AC-38, AC-41), solo and LAN `.rally` |
| ARMY-03 (R16) | AC-42, AC-43 | `AssaultReturnTests` | E108-E114 | `.returns`, `.lan.orders` |
| RUN-05 (R17) | AC-44, AC-45 | `CampDefeatTests` | E115-E121 | `.defeat`, solo `.defeat` |
| RUN-06 (R18) | AC-46, AC-47 | `CampVictoryTests` | E122-E128 | `.victory`, solo `.victory` |
| RUN-07 (R19) | AC-48, AC-49 | `OutcomePrecedenceTests` | E129-E135 | `.victory`, `.lan.outcomes` |
| R20 | AC-50, AC-51 | `ExplorationTests` | E136-E143 | `.exploration`, `.lan.exploration` |
| R21 | AC-52, AC-53 | `CampaignHudTests`, `MapViewTests`, `RallyPromptTests`, `OutcomeCardTests` | E144-E151 | all window rows |
| R22 | AC-54, AC-55 | `CampaignCoherenceTests` | E152-E158 | Tier 1 only |
| R23 | AC-56, AC-57 | `CampaignConvergenceTests` | E159-E164 | all headless LAN rows, phase end |

E026, E057, E099 and E161 are held-out tests. Their authors write them from the specification text and not from the code.

**What only Tier 1 proves.**
- The bounds and seeds of AC-12, AC-17, AC-33, AC-34, AC-54 and AC-55, the exact ties of AC-48 and the counts above 300 of AC-28.
- Exhausted reserves and broken weapons (AC-13), the exact ties of a spit (AC-15), and 23.999 u against 24.001 u (AC-51), because a driver cannot place these states exactly.
- Two destructions in one moment with their four commitments (AC-25): each fixture request is a moment of its own. `RetaliationTests`, `Phase08_E073_` and `Phase08_E078_`.
- The fall of a second, inner wall and a wall that is finished while the warriors walk (AC-36). Wall 2 needs a clearing beside the stand-ins, where no worker goes, and a wall takes longer to build than the walk of about 3,300 ms. `WarriorAllocationTests`, `Phase08_E095_WallLostAndRebuilt_MovesThePostAtOnce`.
- The choice of armed warriors when more than eight are ready (AC-40). `RallyOrderTests`, `Offer_InjuredOrUnarmed_FillVacanciesOnly`.
- The approach of a survivor from the far side of a living portal (AC-04). The only way to the far side leads through that portal, its blocker covers every jump height, a destroyed portal never comes back, recruits appear at the main fire, and no campaign fixture places a survivor. Zombies cross a living portal from the far side in every row with a wave.
- A squad member that a player draws after a death (AC-41). The live row shows the take-over by a joining player, which gets the free survivor with the lowest ID.
- The start of the stages 2 to 4. `.nights` crosses the start of stage 1 at 2,700 s; stage 2 begins at 5,400 s, which is too long for a scenario. Zombies of stage 1 and 2 come from hits on the farther portals.

**Speed targets**, measured in a Release build on the development PC:

| What | Target | Plans |
| --- | --- | --- |
| One step with 300 zombies, 100 survivors and 500 corpses, at night and in the morning | Median at most 16 ms (U-09) | 08-01 and 08-43, repeated with real zombies by 08-23 and 08-44 (U-45: aim 13 ms) |
| One public world build at the same size, at most one per revision | Median at most 8 ms (U-14) | 08-08 |
| Frames with many rigs, wire parts and age | Recorded, no limit | 08-13, 08-40 |
| Frames with a crowd in a window, and the pace of the legs at a high frame rate | Recorded, no limit. The place on the wire is rounded to 0.01 u, so slow zombies can step too fast above about 100 pictures per second | 08-42 with `frameTimes` and `legPace` of 08-38 |

---

## The Eight Prohibition Proofs

Owner: 08-37. All proofs use one target, `src/godot-game/tests/scenarios/campaign-prohibitions.test.cjs`, and one judge module beside it. Subjects are small tracked JSON files in the folder `campaign-prohibitions` next to the target, one bad and one good per rule.

The verifier starts the target three times per rule with a limit of 30 s each: with the bad subject a named test must fail, with the good subject it must pass, and without a subject it must pass. The subject comes in the variable `GSD_PROHIB_SUBJECT`. Without the good subject the rule counts as not proven.

The same judges run on the live rows of the headless scenarios, so the proof covers the game and not only the judge.

| # | Statement of the specification | R | What the judge compares | Subjects | Live rows |
| ---: | --- | --- | --- | --- | --- |
| 1 | Death must not generate replacement loot, restore spent arrows or reset gear condition. | R05 | Item IDs, counts and condition of the last living row and of the corpse | `death-loot.bad.json`, `death-loot.good.json` | `.belongings` |
| 2 | Bloater acid must not alter health, status, movement, item condition or collision. | R07 | The group beside the bloater and a control group | `acid-effect.bad.json`, `acid-effect.good.json` | `.archetypes` |
| 3 | Joining players must not raise zombie difficulty, and stage advancement must not inflate living enemies. | R08 | Wave counts with one and four players and one seed; living zombies around a stage change | `difficulty.bad.json`, `difficulty.good.json` | `.lan.start`, `.nights` |
| 4 | Provoked defenders must not create a dedicated warning cue or player alert, including audio or HUD warnings. | R10 | Cue, notice and HUD lists and the danger music from the hit to the first spawn | `defender-cue.bad.json`, `defender-cue.good.json` | `.defenders` |
| 5 | Retaliation must not have a warning or advance delay. Portal destruction must not produce a separate local or camp-wide notice. | R11 | Time from destruction to readiness; cue and notice lists | `retaliation-notice.bad.json`, `retaliation-notice.good.json` | `.retaliation`, `.lan.waves` |
| 6 | Living population must not delay a ready release or delete already living enemies or their possessions. | R12 | Release times and identities below and above the retired limits | `living-count.bad.json`, `living-count.good.json` | Tier 1 rows of `ReleaseQueueTests`, `.retaliation` |
| 7 | An invalid rally order must not charge any player, and a valid purchase must not draw from the shared stash. | R15 | Carried money of all players and the stash, before and after | `rally-charge.bad.json`, `rally-charge.good.json` | `.assault`, `.lan.orders` |
| 8 | The minimap and campaign feedback must not expose unexplored portals or live enemy positions through unexplored terrain. | R20 | Markers, labels and public rows against the explored spans | `hidden-place.bad.json`, `hidden-place.good.json` | `.exploration`, `.lan.exploration` |

---

## Wave 0 Requirements

Nothing has to be installed. The phase has no separate Wave 0: each plan writes its own tests in its first task and sees them fail before the rule exists. All of it exists now:

- [x] 164 edge tests in new classes, each by the plan that owns the edge
- [x] Groups `campaign.headless`, `campaign.solo`, `campaign.lan`, the run groups of the table above, their impact entries and the procedures page — 08-34 to 08-39
- [x] Driver self-tests `campaign-drivers.test.cjs` — created by 08-02, extended by 08-34 to 08-39
- [x] Prohibition judges, subjects and target — 08-37
- [x] Fixtures, audit read and audit file — 08-31, 08-32
- [x] Inspection rows of the hand-off — 08-02

---

## Manual-Only Verifications

Each behavior here also has an automated part. Only the judgement is manual. An agent makes it from the captures and recordings of the window runs in 08-42. The creator reviews it at the end of the phase.

| Behavior | Requirement | Why Manual | Test Instructions |
| --- | --- | --- | --- |
| New texts, strip, prompt, cards and maps are readable, look right at 1280×720 and fit the look of the inventory and the camp window (U-49) | R21 | The drivers prove position, clipping and overlap, but not looks | Go through the list "Rendered checks" of the [UI contract](08-UI-SPEC.md) with the captures of all `campaign.solo` and `campaign.lan` rows |
| Night, spit, burst, portal damage and the destruction clip look right | WORLD-02, COMBAT-07 | No test can judge a picture | Look at the captures of solo `.night` and `.portal` |
| The inventory, the camp window and the visual fixes of #40 still look right together with the campaign | R21 | Nobody has seen the fixes of #40 in a real picture | Look at the captures of the older `survivors.solo`, `survivors.lan`, `camp.solo` and `camp.lan` rows that 08-42 runs; the list of things to look at is in 08-42 |
| New sounds fit in volume and character | R21, AC-53 | The drivers prove which sound plays and when, but not how it sounds | Play solo `.portal`, `.victory` and `.defeat` with sound and listen |
| The pace of the campaign feels right, for example the first full squad at about 15 warriors | ARMY-02 | Balance is a matter of taste; the specification fixes the numbers | Play until the first assault. Report only; numbers change in a later task |

**Not in this phase:** window runs with four players are planned rows for Phase 11. Four players are covered here without windows by the five headless LAN rows.

---

## Validation Sign-Off

- [x] All tasks have `<automated>` verify or Wave 0 dependencies
- [x] Sampling continuity: no 3 consecutive tasks without automated verify
- [x] Wave 0 covers all MISSING references
- [x] No watch-mode flags
- [x] Feedback latency < 120 s for a build and one test class. The scenario rows of 08-34 to 08-42 take longer, as planned
- [x] `nyquist_compliant: true` set in frontmatter

**Approval:** validated on 2026-12-26 from the runs of 08-42 and [08-VERIFICATION](08-VERIFICATION.md). The manual points above are judged by an agent only; the review of the creator is open. No person approved this page.
