---
phase: "08"
slug: "zombie-campaign-and-outcomes"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-12-22"
---

# Phase 08 — Validation Strategy

This page says how the phase is tested while it is built. It follows [08-RESEARCH.md](08-RESEARCH.md), section "Validation Architecture", and the plan list of [08-PLAN-OUTLINE.md](08-PLAN-OUTLINE.md). The rules for local tests are in the [local testing strategy](../../../docs/workflow/local-testing.md).

The creator's pace for this phase: a build after every plan, only the plan's own and directly affected tests, and one full run at the end. No game window opens before the review of the whole phase is clean.

---

## Test Infrastructure

| Property | Value |
| --- | --- |
| **Framework** | xUnit v3 with Shouldly (Tier 1); Node scenario drivers on the shared runner (Tier 2 without a window, Tier 3 with one) |
| **Config file** | `src/godot-game/tools/game-tests/catalog.json`, read by `catalog.cjs` in the same folder |
| **Quick run command** | One test class of the built assembly, see "One test class" below |
| **Full suite command** | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 8 --review .local/temp/campaign-review.json`, once, by 08-42 |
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
- **Before the review (08-40), once:** `campaign.headless`, `gameplay-checks` and `lan-checks` without a window, `verification.state`, `basic.pure`, and the edge census for 06, 07 and 08.
- **Phase gate (08-42):** clean review first (U-16), then the new window rows, then the full selection. After a repair the full selection runs again.
- **Max feedback latency:** 120 seconds for a task (build and one class).

No command uses a watch mode.

---

## Per-Task Verification Map

The plans are not written yet. This table has one row per plan. When the plans exist, each row is split into one row per task (`08-NN-MM`) with the same commands.

"Class" in the command column means the class command above. All test files of this phase are new, except where the row says "exists".

| Plan | Wave | Requirement | Threat Ref | Secure Behavior | Test Type | Automated Command | File Exists | Status |
| --- | ---: | --- | --- | --- | --- | --- | --- | --- |
| 08-01 | 1 | ZOMB-07 | — | N/A | unit, measurement | Class `CampaignCostTests` | ❌ W0 | ⬜ pending |
| 08-02 | 1 | R23 | — | N/A | self-test | Catalog tests, driver self-tests | ❌ W0 | ⬜ pending |
| 08-03 | 2 | ZOMB-03 | T9 | Retired values are gone from every source | content | Content cases, bindings | ✅ | ⬜ pending |
| 08-04 | 3 | ZOMB-03 | T9 | A bad table is refused before play with file, field, value and reason | unit | Classes `CampaignDefinitionsTests`, `CampDefinitionsTests` (exists), `CampGuardTests` (exists) | ❌ W0 | ⬜ pending |
| 08-05 | 3 | R21 | — | N/A | unit, content | Classes `CampaignHudTests`, `CampCopyTests` (exists); content cases, bindings | ❌ W0 | ⬜ pending |
| 08-06 | 4 | WORLD-03 | T8 | A changed snapshot is refused and changes nothing | unit | Classes `CampaignClockTests`, `CampaignRootTests`, `CampCoherenceTests` (exists), `CampSeamTests` (exists) | ❌ W0 | ⬜ pending |
| 08-07 | 4 | ZOMB-02 | T9 | Mandatory gear that cannot fit is refused at load | unit | Class `ZombieLoadoutTests` | ❌ W0 | ⬜ pending |
| 08-08 | 4 | ZOMB-07 | T6, T7 | Malformed chunks are refused; the last world stays; size stays inside the limits | unit, measurement | Classes `HostileRowsTests`, `CampWireTests` (exists), `FoundationLanProtocolTests` (exists), `FoundationWireFrameTests` (exists), `SurvivorsPublicationTests` (exists) | ❌ W0 | ⬜ pending |
| 08-09 | 4 | R21 | — | N/A | unit, self-test | Class `CampaignHudTests`; older camp driver self-tests | ❌ W0 | ⬜ pending |
| 08-10 | 5 | ZOMB-01 | — | N/A | unit | Class `ZombieArchetypeTests` | ❌ W0 | ⬜ pending |
| 08-11 | 5 | ARMY-01 | — | N/A | unit | Classes `WarriorAllocationTests`, `CampRolesTests` (exists) | ❌ W0 | ⬜ pending |
| 08-12 | 5 | WORLD-01, R20 | — | N/A | unit | Classes `CampaignMapTests`, `ExplorationTests` | ❌ W0 | ⬜ pending |
| 08-13 | 5 | ZOMB-01 | — | N/A | unit, measurement | Classes `CrowdBudgetTests`, `RigMotionTests` (exists) | ❌ W0 | ⬜ pending |
| 08-14 | 6 | WORLD-02 | — | N/A | unit | Class `PortalBarrierTests` | ❌ W0 | ⬜ pending |
| 08-15 | 6 | ZOMB-04, ZOMB-07 | — | N/A | unit | Classes `RegularWaveTests`, `ReleaseQueueTests`, `ZombieLoadoutTests`, `CampaignDefinitionsTests` | ❌ W0 | ⬜ pending |
| 08-16 | 6 | ZOMB-01 | — | N/A | unit | Class `ZombieTargetTests` | ❌ W0 | ⬜ pending |
| 08-17 | 7 | ZOMB-05, ZOMB-06 | — | N/A | unit | Classes `PortalDefenseTests`, `RetaliationTests` | ❌ W0 | ⬜ pending |
| 08-18 | 7 | ZOMB-01 | — | N/A | unit | Class `ZombieTargetTests` | ❌ W0 | ⬜ pending |
| 08-19 | 7 | ARMY-02 | T1, T2 | Reach, side, price, target and money are checked at commit; one order per side | unit | Classes `RallyOrderTests`, `CampWireTests` (exists), `CampTabTests` (exists), `CampPaymentTests` (exists) | ❌ W0 | ⬜ pending |
| 08-20 | 7 | RUN-05, RUN-06, RUN-07 | T3 | Only the host can close the shared card | unit | Classes `CampDefeatTests`, `CampVictoryTests`, `OutcomePrecedenceTests` | ❌ W0 | ⬜ pending |
| 08-21 | 8 | COMBAT-04, COMBAT-07 | — | N/A | unit | Classes `ZombieAmmunitionTests`, `SpitAndAcidTests` | ❌ W0 | ⬜ pending |
| 08-22 | 8 | ARMY-03 | T1 | A late recall never calls back a newer squad | unit | Classes `AssaultReturnTests`, `RallyOrderTests` | ❌ W0 | ⬜ pending |
| 08-23 | 9 | ZOMB-08 | — | N/A | unit, measurement | Classes `ZombieRetreatTests`, `CampaignCostTests` | ❌ W0 | ⬜ pending |
| 08-24 | 9 | ZOMB-03, R20 | T3, T4, T5 | Hidden portals, zombies, waves and the seed are never in a guest's bytes; guest progression data is refused | unit | Classes `CampaignWireTests`, `CampaignDefinitionsTests`, `CampWireTests` (exists), `CampFixtureTests` (exists), `CampSeamTests` (exists) | ❌ W0 | ⬜ pending |
| 08-25 | 10 | COMBAT-07 | — | N/A | unit | Class `EffectLedgerTests` | ❌ W0 | ⬜ pending |
| 08-26 | 10 | WORLD-02 | — | N/A | unit | Class `PortalStageTests` | ❌ W0 | ⬜ pending |
| 08-27 | 10 | WORLD-03, R21 | — | N/A | unit, content, scenario | Classes `CampaignHudTests`, `CampClockTests` (exists), `CampCopyTests` (exists); content cases; `--case camp.headless.clock` | ❌ W0 | ⬜ pending |
| 08-28 | 10 | R20 | T10 | Player names are shown, never used as keys | unit | Class `MapViewTests` | ❌ W0 | ⬜ pending |
| 08-29 | 10 | ARMY-02, ARMY-03 | — | N/A | unit | Classes `RallyPromptTests`, `CampInteractionTests` (exists) | ❌ W0 | ⬜ pending |
| 08-30 | 10 | RUN-05, RUN-06, RUN-07 | T3 | A guest has no Continue and no New run | unit | Class `OutcomeCardTests` | ❌ W0 | ⬜ pending |
| 08-31 | 10 | R23 | T11 | Fixtures and audit exist in DEBUG builds only | unit | Class `CampaignFixtureTests` | ❌ W0 | ⬜ pending |
| 08-32 | 11 | ZOMB-05, ZOMB-06 | T11 | A guest never writes an audit file | unit | Classes `CampaignSoundTests`, `CampAudioTests` (exists) | ❌ W0 | ⬜ pending |
| 08-33 | 11 | R22, R23 | T8, T10 | Every malformed section is refused | unit | Classes `CampaignCoherenceTests`, `CampaignConvergenceTests`; edge census | ❌ W0 | ⬜ pending |
| 08-34 | 12 | R23 | — | N/A | scenario | `--case` with the four rows; catalog tests; self-tests | ❌ W0 | ⬜ pending |
| 08-35 | 13 | R23 | — | N/A | scenario | `--case` with the four rows; catalog tests; self-tests | ❌ W0 | ⬜ pending |
| 08-36 | 14 | R23 | — | N/A | scenario | `--case` with the five rows; catalog tests; self-tests | ❌ W0 | ⬜ pending |
| 08-37 | 15 | R23 | T5 | The judges find a hidden fact in guest data | scenario, prohibition | `--case` with the five LAN rows; self-tests and prohibitions | ❌ W0 | ⬜ pending |
| 08-38 | 16 | R23 | — | N/A | self-test | Catalog tests; self-tests | ❌ W0 | ⬜ pending |
| 08-39 | 17 | R23 | — | N/A | self-test | Catalog tests; self-tests | ❌ W0 | ⬜ pending |
| 08-40 | 18 | all | all | Review of every mitigation | review, all no-window suites | See "Before the review" | — | ⬜ pending |
| 08-41 | 19 | all | — | N/A | content | Bindings, content cases, strict build | ✅ | ⬜ pending |
| 08-42 | 20 | all | — | N/A | phase end | Full suite command | — | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

T1 to T11 are the threats of the research. The plans give them their own IDs; the rule is in [08-PLAN-OUTLINE.md](08-PLAN-OUTLINE.md), section 2.10.

---

## Requirement to Test Map

Edge tests are named `Phase08_E###_...`. Scenario names are short: `.nights` means `campaign.headless.nights`, "solo" means `campaign.solo`, "LAN" means `campaign.lan`.

| Requirement | Acceptance | Tier 1 class | Edges | Scenario rows |
| --- | --- | --- | --- | --- |
| WORLD-01 (R01) | AC-01 to AC-03 | `CampaignMapTests` | E001-E008 | `.barriers`, `.lan.start` |
| WORLD-02 (R02) | AC-04, AC-05 | `PortalBarrierTests` | E009-E015 | `.barriers`, solo `.portal` |
| WORLD-03 (R03) | AC-06 to AC-08 | `CampaignClockTests` | E016-E022 | `.nights`, solo `.map` |
| ZOMB-01 (R04) | AC-09, AC-10 | `ZombieArchetypeTests`, `ZombieTargetTests` | E023-E029 | `.archetypes`, solo `.night` |
| ZOMB-02 (R05) | AC-11, AC-12 | `ZombieLoadoutTests` | E030-E036 | `.belongings` |
| COMBAT-04 (R06) | AC-13, AC-14 | `ZombieAmmunitionTests` | E037-E043 | `.belongings` |
| COMBAT-07 (R07) | AC-15, AC-16 | `SpitAndAcidTests` | E044-E050 | `.archetypes`, solo `.night` |
| ZOMB-03 (R08) | AC-17 to AC-19 | `CampaignDefinitionsTests` | E051-E057 | `.defenders`, `.lan.start` |
| ZOMB-04 (R09) | AC-20 to AC-22 | `RegularWaveTests` | E058-E064 | `.nights`, `.sources` |
| ZOMB-05 (R10) | AC-23, AC-24 | `PortalDefenseTests` | E065-E071 | `.defenders`, solo `.portal` |
| ZOMB-06 (R11) | AC-25, AC-26 | `RetaliationTests` | E072-E079 | `.retaliation`, `.lan.waves` |
| ZOMB-07 (R12) | AC-27 to AC-29 | `ReleaseQueueTests` | E080-E086 | `.defenders`, `.sources`, `.retaliation` |
| ZOMB-08 (R13) | AC-30 to AC-34 | `ZombieRetreatTests` | E087-E093 | `.retreat`, `.lan.waves` |
| ARMY-01 (R14) | AC-35, AC-36 | `WarriorAllocationTests` | E094-E100 | `.assault` |
| ARMY-02 (R15) | AC-37 to AC-41 | `RallyOrderTests` | E101-E107 | `.assault`, `.lan.orders`, solo and LAN `.rally` |
| ARMY-03 (R16) | AC-42, AC-43 | `AssaultReturnTests` | E108-E114 | `.returns`, `.lan.orders` |
| RUN-05 (R17) | AC-44, AC-45 | `CampDefeatTests` | E115-E121 | `.defeat`, solo `.defeat` |
| RUN-06 (R18) | AC-46, AC-47 | `CampVictoryTests` | E122-E128 | `.victory`, solo `.victory` |
| RUN-07 (R19) | AC-48, AC-49 | `OutcomePrecedenceTests` | E129-E135 | `.victory`, `.lan.outcomes` |
| R20 | AC-50, AC-51 | `ExplorationTests` | E136-E143 | `.exploration`, `.lan.exploration` |
| R21 | AC-52, AC-53 | `CampaignHudTests`, `MapViewTests`, `RallyPromptTests`, `OutcomeCardTests` | E144-E151 | all window rows |
| R22 | AC-54, AC-55 | `CampaignCoherenceTests` | E152-E158 | Tier 1 only |
| R23 | AC-56, AC-57 | `CampaignConvergenceTests` | E159-E164 | all headless LAN rows, phase end |

E026, E057, E099 and E161 are held-out tests. Their authors write them from the specification text and not from the code.

**What only Tier 1 proves.** The bounds and seeds of AC-12, AC-17, AC-33, AC-34, AC-54 and AC-55, the exact ties of AC-48, the counts above 300 of AC-28, and stages 1 to 4. Stage 1 starts after 2,700 s of run time, which is too long for a scenario.

**Speed targets**, measured in a Release build on the development PC:

| What | Target | Plans |
| --- | --- | --- |
| One step with 300 zombies, 100 survivors and 500 corpses, at night and in the morning | Median at most 16 ms (U-09) | 08-01, repeated with real zombies by 08-23 |
| One public world build at the same size, at most one per revision | Median at most 8 ms (U-14) | 08-08 |
| Frames with many rigs, wire parts and age | Recorded, no limit | 08-13, 08-40 |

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
| 4 | Provoked defenders must not create a dedicated warning cue or player alert, including audio or HUD warnings. | R10 | Cue, notice and HUD lists from the hit to the first spawn | `defender-cue.bad.json`, `defender-cue.good.json` | `.defenders` |
| 5 | Retaliation must not have a warning or advance delay. Portal destruction must not produce a separate local or camp-wide notice. | R11 | Time from destruction to readiness; cue and notice lists | `retaliation-notice.bad.json`, `retaliation-notice.good.json` | `.retaliation`, `.lan.waves` |
| 6 | Living population must not delay a ready release or delete already living enemies or their possessions. | R12 | Release times and identities below and above the retired limits | `living-count.bad.json`, `living-count.good.json` | Tier 1 rows of `ReleaseQueueTests`, `.retaliation` |
| 7 | An invalid rally order must not charge any player, and a valid purchase must not draw from the shared stash. | R15 | Carried money of all players and the stash, before and after | `rally-charge.bad.json`, `rally-charge.good.json` | `.assault`, `.lan.orders` |
| 8 | The minimap and campaign feedback must not expose unexplored portals or live enemy positions through unexplored terrain. | R20 | Markers, labels and public rows against the explored spans | `hidden-place.bad.json`, `hidden-place.good.json` | `.exploration`, `.lan.exploration` |

---

## Wave 0 Requirements

Nothing has to be installed. The phase has no separate Wave 0: each plan writes its own tests in its first task and sees them fail before the rule exists. Missing today:

- [ ] 164 edge tests in new classes, each by the plan that owns the edge
- [ ] Groups `campaign.headless`, `campaign.solo`, `campaign.lan`, their impact entries and the procedures page — 08-34 to 08-39
- [ ] Driver self-tests `campaign-drivers.test.cjs` — created by 08-02, extended by 08-34 to 08-39
- [ ] Prohibition judges, subjects and target — 08-37
- [ ] Fixtures, audit read and audit file — 08-31, 08-32
- [ ] Inspection rows of the hand-off — 08-02

---

## Manual-Only Verifications

Each behavior here also has an automated part. Only the judgement is manual. An agent makes it from the captures and recordings of the window runs in 08-42. The creator reviews it at the end of the phase.

| Behavior | Requirement | Why Manual | Test Instructions |
| --- | --- | --- | --- |
| New texts, strip, prompt, cards and maps are readable and look right at 1280×720 | R21 | The drivers prove position, clipping and overlap, but not looks | Go through the list "Rendered checks" of the [UI contract](08-UI-SPEC.md) with the captures of all `campaign.solo` and `campaign.lan` rows |
| Night, spit, burst, portal damage and the destruction clip look right | WORLD-02, COMBAT-07 | No test can judge a picture | Look at the captures of solo `.night` and `.portal` |
| New sounds fit in volume and character | R21, AC-53 | The drivers prove which sound plays and when, but not how it sounds | Play solo `.portal`, `.victory` and `.defeat` with sound and listen |
| The pace of the campaign feels right, for example the first full squad at about 15 warriors | ARMY-02 | Balance is a matter of taste; the specification fixes the numbers | Play until the first assault. Report only; numbers change in a later task |

**Not in this phase:** window runs with four players are planned rows for Phase 11. Four players are covered here without windows by the five headless LAN rows.

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 120 s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
